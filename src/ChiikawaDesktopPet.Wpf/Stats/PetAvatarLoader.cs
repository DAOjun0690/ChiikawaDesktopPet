// src/ChiikawaDesktopPet.Wpf/Stats/PetAvatarLoader.cs
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Windows.Media.Imaging;

namespace ChiikawaDesktopPet.Wpf.Stats;

/// <summary>
/// Loads character avatar icons from either loose asset folders or packed character .zip archives,
/// falling back to assets/app_icon.png. Uses a [ThreadStatic] cache with BitmapCacheOption.OnLoad
/// and Freeze() for safe multi-STA test execution and zero repeated zip decompression.
/// </summary>
public static class PetAvatarLoader
{
    [ThreadStatic]
    private static Dictionary<string, BitmapSource?>? _cache;

    public static BitmapSource? TryLoad(string? characterId, int decodePixelWidth = 96, string? baseDir = null)
    {
        string resolvedBaseDir = string.IsNullOrWhiteSpace(baseDir) ? AppContext.BaseDirectory : baseDir;
        string normalizedId = NormalizeCharacterId(characterId);
        int width = Math.Clamp(decodePixelWidth, 32, 512);

        string cacheKey = $"{resolvedBaseDir}|{normalizedId}|{width}";
        _cache ??= new Dictionary<string, BitmapSource?>(StringComparer.OrdinalIgnoreCase);
        if (_cache.TryGetValue(cacheKey, out var cached))
        {
            return cached;
        }

        BitmapSource? loaded = LoadUncached(resolvedBaseDir, normalizedId, width);
        _cache[cacheKey] = loaded;
        return loaded;
    }

    internal static void ClearThreadCache() => _cache?.Clear();

    private static BitmapSource? LoadUncached(string baseDir, string characterId, int decodePixelWidth)
    {
        try
        {
            if (!string.IsNullOrEmpty(characterId))
            {
                // 1. Loose folder: assets/{character}/icons/icon.png
                string looseIcon = Path.Combine(baseDir, "assets", characterId, "icons", "icon.png");
                if (File.Exists(looseIcon))
                {
                    var bmp = LoadFromFile(looseIcon, decodePixelWidth);
                    if (bmp != null) return bmp;
                }

                // 2. Packed zip: assets/{character}.zip -> icons/icon.png
                string rootZip = Path.Combine(baseDir, "assets", $"{characterId}.zip");
                if (File.Exists(rootZip))
                {
                    var bmp = LoadFromZip(rootZip, decodePixelWidth);
                    if (bmp != null) return bmp;
                }

                // 3. Dev packs zip: assets/packs/{character}.zip -> icons/icon.png
                string packsZip = Path.Combine(baseDir, "assets", "packs", $"{characterId}.zip");
                if (File.Exists(packsZip))
                {
                    var bmp = LoadFromZip(packsZip, decodePixelWidth);
                    if (bmp != null) return bmp;
                }
            }

            // 4. Fallback: assets/app_icon.png
            string appIcon = Path.Combine(baseDir, "assets", "app_icon.png");
            if (File.Exists(appIcon))
            {
                return LoadFromFile(appIcon, decodePixelWidth);
            }
        }
        catch
        {
            // Fall back to emoji avatar in caller
        }

        return null;
    }

    private static BitmapSource? LoadFromFile(string filePath, int decodePixelWidth)
    {
        try
        {
            byte[] bytes = File.ReadAllBytes(filePath);
            return DecodeFrozen(bytes, decodePixelWidth);
        }
        catch
        {
            return null;
        }
    }

    private static BitmapSource? LoadFromZip(string zipPath, int decodePixelWidth)
    {
        try
        {
            using var fs = new FileStream(zipPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var archive = new ZipArchive(fs, ZipArchiveMode.Read, leaveOpen: false);

            ZipArchiveEntry? entry = FindIconEntry(archive);
            if (entry == null) return null;

            using var entryStream = entry.Open();
            using var ms = new MemoryStream();
            entryStream.CopyTo(ms);
            return DecodeFrozen(ms.ToArray(), decodePixelWidth);
        }
        catch
        {
            return null;
        }
    }

    private static ZipArchiveEntry? FindIconEntry(ZipArchive archive)
    {
        ZipArchiveEntry? fallbackSprite = null;
        foreach (var entry in archive.Entries)
        {
            string normalized = entry.FullName.Replace('\\', '/');
            if (string.Equals(normalized, "icons/icon.png", StringComparison.OrdinalIgnoreCase))
            {
                return entry;
            }
            if (fallbackSprite == null &&
                (string.Equals(normalized, "sprites/happy.png", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(normalized, "sprites/hi.png", StringComparison.OrdinalIgnoreCase)))
            {
                fallbackSprite = entry;
            }
        }
        return fallbackSprite;
    }

    private static BitmapSource? DecodeFrozen(byte[] bytes, int decodePixelWidth)
    {
        if (bytes.Length == 0) return null;
        using var ms = new MemoryStream(bytes, writable: false);
        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        bmp.StreamSource = ms;
        bmp.DecodePixelWidth = decodePixelWidth;
        bmp.EndInit();
        bmp.Freeze();
        return bmp;
    }

    private static string NormalizeCharacterId(string? characterId)
    {
        if (string.IsNullOrWhiteSpace(characterId)) return string.Empty;
        string trimmed = characterId.Trim();
        if (trimmed.Contains('/') || trimmed.Contains('\\') || trimmed.Contains(".."))
        {
            return string.Empty;
        }
        return trimmed;
    }
}
