// src/ChiikawaDesktopPet.Wpf/SpriteLoader.cs
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ChiikawaDesktopPet.Wpf;

/// Loads and scales PNG frames, preserving aspect ratio like the original's
/// QPixmap.scaled(..., KeepAspectRatio). Assumes files are pre-optimized by
/// ChiikawaDesktopPet.AssetPipeline, so decoding at native size is cheap.
public static class SpriteLoader
{
    public static BitmapSource LoadSingle(string filePath, int maxWidth, int maxHeight)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.UriSource = new Uri(filePath, UriKind.Absolute);
        bitmap.EndInit();
        bitmap.Freeze();

        return ScaleIfNeeded(bitmap, maxWidth, maxHeight);
    }

    public static BitmapSource LoadSingle(Stream stream, int maxWidth, int maxHeight)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.StreamSource = stream;
        bitmap.EndInit();
        bitmap.Freeze();

        return ScaleIfNeeded(bitmap, maxWidth, maxHeight);
    }

    private static BitmapSource ScaleIfNeeded(BitmapSource bitmap, int maxWidth, int maxHeight)
    {
        double scale = Math.Min((double)maxWidth / bitmap.PixelWidth, (double)maxHeight / bitmap.PixelHeight);
        if (scale >= 1.0) return bitmap;

        var scaled = new TransformedBitmap(bitmap, new ScaleTransform(scale, scale));
        scaled.Freeze();
        return scaled;
    }

    public static List<BitmapSource> LoadFrames(string animationFolder, int maxWidth, int maxHeight)
    {
        if (!Directory.Exists(animationFolder)) return [];

        var files = Directory.GetFiles(animationFolder, "*.png");
        Array.Sort(files, static (a, b) => GetLeadingNumber(a).CompareTo(GetLeadingNumber(b)));

        string frameOrderPath = Path.Combine(animationFolder, "frames.txt");
        if (File.Exists(frameOrderPath))
        {
            var byName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in files)
            {
                byName.TryAdd(Path.GetFileName(file), file);
            }

            var decodedByPath = new Dictionary<string, BitmapSource>(StringComparer.OrdinalIgnoreCase);
            var orderedFrames = new List<BitmapSource>();
            foreach (var name in File.ReadAllText(frameOrderPath)
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!byName.TryGetValue(name, out var filePath)) continue;
                if (!decodedByPath.TryGetValue(filePath, out var bitmap))
                {
                    bitmap = LoadSingle(filePath, maxWidth, maxHeight);
                    decodedByPath[filePath] = bitmap;
                }
                orderedFrames.Add(bitmap);
            }

            if (orderedFrames.Count > 0)
            {
                return orderedFrames;
            }
        }

        var frames = new List<BitmapSource>(files.Length);
        foreach (var file in files)
        {
            frames.Add(LoadSingle(file, maxWidth, maxHeight));
        }
        return frames;
    }

    public static BitmapSource Mirror(BitmapSource source)
    {
        var mirrored = new TransformedBitmap(source, new ScaleTransform(-1, 1));
        mirrored.Freeze();
        return mirrored;
    }

    internal static int GetLeadingNumber(string filePath)
    {
        ReadOnlySpan<char> fileName = Path.GetFileNameWithoutExtension(filePath.AsSpan());
        int dashIndex = fileName.IndexOf('-');
        ReadOnlySpan<char> leading = dashIndex >= 0 ? fileName[..dashIndex] : fileName;
        return int.TryParse(leading, out int n) ? n : int.MaxValue;
    }
}
