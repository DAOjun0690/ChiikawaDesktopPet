using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;

namespace ChiikawaDesktopPet.AssetPipeline;

public static class AssetPacker
{
    public sealed record PackReport(
        int TotalFiles,
        long OriginalBytes,
        long PackedBytes,
        TimeSpan Elapsed);

    public static PackReport PackAll(string sourceOptimizedDir, string sourceCoanimationsDir, string outputPacksDir)
    {
        var sw = Stopwatch.StartNew();
        Directory.CreateDirectory(outputPacksDir);

        int totalFiles = 0;
        long totalOriginalBytes = 0;
        long totalPackedBytes = 0;

        // 1. Pack individual characters in parallel
        if (Directory.Exists(sourceOptimizedDir))
        {
            var charDirs = Directory.GetDirectories(sourceOptimizedDir);
            Parallel.ForEach(charDirs, charDir =>
            {
                string charName = Path.GetFileName(charDir);
                string zipPath = Path.Combine(outputPacksDir, $"{charName}.zip");
                var report = PackDirectoryToZip(charDir, zipPath);

                Interlocked.Add(ref totalFiles, report.Files);
                Interlocked.Add(ref totalOriginalBytes, report.OriginalBytes);
                Interlocked.Add(ref totalPackedBytes, report.PackedBytes);

                double origMb = report.OriginalBytes / 1048576.0;
                double packMb = report.PackedBytes / 1048576.0;
                double ratio = report.OriginalBytes > 0 ? (1.0 - (double)report.PackedBytes / report.OriginalBytes) * 100 : 0;
                Console.WriteLine($"[Pack] {charName}.zip: {report.Files} files, {origMb:F2} MB -> {packMb:F2} MB (-{ratio:F1}%)");
            });
        }

        // 2. Pack co-animations
        if (Directory.Exists(sourceCoanimationsDir))
        {
            string coanimZipPath = Path.Combine(outputPacksDir, "coanimations.zip");
            var report = PackDirectoryToZip(sourceCoanimationsDir, coanimZipPath);

            Interlocked.Add(ref totalFiles, report.Files);
            Interlocked.Add(ref totalOriginalBytes, report.OriginalBytes);
            Interlocked.Add(ref totalPackedBytes, report.PackedBytes);

            double origMb = report.OriginalBytes / 1048576.0;
            double packMb = report.PackedBytes / 1048576.0;
            double ratio = report.OriginalBytes > 0 ? (1.0 - (double)report.PackedBytes / report.OriginalBytes) * 100 : 0;
            Console.WriteLine($"[Pack] coanimations.zip: {report.Files} files, {origMb:F2} MB -> {packMb:F2} MB (-{ratio:F1}%)");
        }

        sw.Stop();
        return new PackReport(totalFiles, totalOriginalBytes, totalPackedBytes, sw.Elapsed);
    }

    public static (int Files, long OriginalBytes, long PackedBytes) PackDirectoryToZip(string sourceDir, string targetZipPath)
    {
        string tempZip = targetZipPath + ".tmp";
        if (File.Exists(tempZip)) File.Delete(tempZip);

        int filesCount = 0;
        long origBytes = 0;
        var (duplicateFrames, frameOrders) = PlanAnimationDedupe(sourceDir);

        using (var zipStream = new FileStream(tempZip, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
        using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: false))
        {
            foreach (var filePath in Directory.EnumerateFiles(sourceDir, "*", SearchOption.AllDirectories))
            {
                filesCount++;
                var fileInfo = new FileInfo(filePath);
                origBytes += fileInfo.Length;
                if (duplicateFrames.Contains(filePath)) continue;

                string relPath = Path.GetRelativePath(sourceDir, filePath).Replace('\\', '/');
                if (frameOrders.ContainsKey(relPath)) continue;

                var entry = archive.CreateEntry(relPath, CompressionLevel.SmallestSize);

                using var entryStream = entry.Open();
                if (string.Equals(fileInfo.Extension, ".png", StringComparison.OrdinalIgnoreCase))
                {
                    using var inStream = File.OpenRead(filePath);
                    PngQuantizer.Quantize(inStream, entryStream);
                }
                else
                {
                    using var inStream = File.OpenRead(filePath);
                    inStream.CopyTo(entryStream);
                }
            }

            foreach (var (entryPath, order) in frameOrders)
            {
                using var writer = new StreamWriter(archive.CreateEntry(entryPath, CompressionLevel.SmallestSize).Open());
                writer.Write(string.Join("\n", order));
            }
        }

        if (File.Exists(targetZipPath)) File.Delete(targetZipPath);
        File.Move(tempZip, targetZipPath);

        long packedBytes = new FileInfo(targetZipPath).Length;
        return (filesCount, origBytes, packedBytes);
    }

    // 來回播放的動畫有大量逐位元相同的影格：只存第一份，另寫 frames.txt 記錄完整播放順序（約省 18% 素材包大小）
    private static (HashSet<string> DuplicateFrames, Dictionary<string, List<string>> FrameOrders) PlanAnimationDedupe(string sourceDir)
    {
        var duplicates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var frameOrders = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        string animationsDir = Path.Combine(sourceDir, "animations");
        if (!Directory.Exists(animationsDir)) return (duplicates, frameOrders);

        foreach (var animDir in Directory.GetDirectories(animationsDir))
        {
            var firstByHash = new Dictionary<string, string>();
            var order = new List<string>();
            bool hasDuplicate = false;
            foreach (var frame in FrameResampler.SortFramesByLeadingNumber(Directory.GetFiles(animDir, "*.png")))
            {
                string hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(frame)));
                if (firstByHash.TryGetValue(hash, out var first))
                {
                    duplicates.Add(frame);
                    hasDuplicate = true;
                }
                else
                {
                    firstByHash[hash] = first = Path.GetFileName(frame);
                }
                order.Add(first);
            }

            if (hasDuplicate)
            {
                string relDir = Path.GetRelativePath(sourceDir, animDir).Replace('\\', '/');
                frameOrders[$"{relDir}/frames.txt"] = order;
            }
        }

        return (duplicates, frameOrders);
    }
}
