// src/ChiikawaDesktopPet.Wpf.Tests/CharacterAssetPackageTests.cs
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Threading;
using ChiikawaDesktopPet.Wpf;
using Xunit;

namespace ChiikawaDesktopPet.Wpf.Tests;

public class CharacterAssetPackageTests
{
    private static void RunInSta(Action action)
    {
        Exception? exception = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                exception = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (exception != null)
        {
            throw new Exception("STA thread failed", exception);
        }
    }

    private static void CreateDummyPng(string path, int width = 32, int height = 32)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.FromArgb(200, 255, 100, 100));
        }
        bmp.Save(path, ImageFormat.Png);
    }

    [Fact]
    public void DirectoryCharacterAssetPackage_DiscoversAndLoadsSpritesAndFrames()
    {
        RunInSta(() =>
        {
            string tempDir = Path.Combine(Path.GetTempPath(), $"dir-asset-test-{Guid.NewGuid()}");
            Directory.CreateDirectory(tempDir);

            try
            {
                CreateDummyPng(Path.Combine(tempDir, "sprites", "spawn.png"));
                CreateDummyPng(Path.Combine(tempDir, "sprites", "shaken.png"));
                CreateDummyPng(Path.Combine(tempDir, "sprites", "jumpleft.png"));
                CreateDummyPng(Path.Combine(tempDir, "sprites", "jumpright.png"));
                CreateDummyPng(Path.Combine(tempDir, "animations", "bounce", "0-bounce.png"));
                CreateDummyPng(Path.Combine(tempDir, "animations", "dance", "0-dance.png"));
                CreateDummyPng(Path.Combine(tempDir, "animations", "dance", "1-dance.png"));

                using var package = new DirectoryCharacterAssetPackage("testchar", tempDir);

                Assert.True(package.HasSprite("spawn"));
                Assert.True(package.HasSprite("shaken"));
                Assert.False(package.HasSprite("nonexistent"));

                Assert.True(package.HasAnimation("bounce"));
                Assert.True(package.HasAnimation("dance"));
                Assert.False(package.HasAnimation("nonexistent"));

                Assert.True(package.HasDirectionalCapability("jumpleft", "jumpright"));

                var otherAnims = package.DiscoverAnimationNames(new HashSet<string>(["bounce"]));
                Assert.Contains("dance", otherAnims);
                Assert.DoesNotContain("bounce", otherAnims);

                var sprites = package.LoadStaticSprites(100, 100);
                Assert.True(sprites.ContainsKey("spawn"));
                Assert.True(sprites.ContainsKey("shaken"));

                var frames = package.LoadAnimationFrames("dance", 100, 100);
                Assert.Equal(2, frames.Count);
            }
            finally
            {
                Directory.Delete(tempDir, true);
            }
        });
    }

    [Fact]
    public void ZipCharacterAssetPackage_DiscoversAndLoadsSpritesAndFrames()
    {
        RunInSta(() =>
        {
            string tempDir = Path.Combine(Path.GetTempPath(), $"zip-asset-test-{Guid.NewGuid()}");
            Directory.CreateDirectory(tempDir);
            string tempZip = Path.Combine(tempDir, "testchar.zip");

            try
            {
                using (var fs = File.Create(tempZip))
                using (var archive = new ZipArchive(fs, ZipArchiveMode.Create))
                {
                    void AddDummyPng(string entryName)
                    {
                        var entry = archive.CreateEntry(entryName);
                        using var s = entry.Open();
                        using var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
                        using (var g = Graphics.FromImage(bmp)) g.Clear(Color.Gold);
                        bmp.Save(s, ImageFormat.Png);
                    }

                    AddDummyPng("sprites/spawn.png");
                    AddDummyPng("sprites/shaken.png");
                    AddDummyPng("sprites/jumpleft.png");
                    AddDummyPng("sprites/jumpright.png");
                    AddDummyPng("animations/bounce/0-bounce.png");
                    AddDummyPng("animations/dance/0-dance.png");
                    AddDummyPng("animations/dance/1-dance.png");
                }

                using var package = new ZipCharacterAssetPackage("testchar", tempZip);

                Assert.True(package.HasSprite("spawn"));
                Assert.True(package.HasSprite("shaken"));
                Assert.False(package.HasSprite("nonexistent"));

                Assert.True(package.HasAnimation("bounce"));
                Assert.True(package.HasAnimation("dance"));
                Assert.False(package.HasAnimation("nonexistent"));

                Assert.True(package.HasDirectionalCapability("jumpleft", "jumpright"));

                var otherAnims = package.DiscoverAnimationNames(new HashSet<string>(["bounce"]));
                Assert.Contains("dance", otherAnims);
                Assert.DoesNotContain("bounce", otherAnims);

                var sprites = package.LoadStaticSprites(100, 100);
                Assert.True(sprites.ContainsKey("spawn"));
                Assert.True(sprites.ContainsKey("shaken"));

                var frames = package.LoadAnimationFrames("dance", 100, 100);
                Assert.Equal(2, frames.Count);
            }
            finally
            {
                Directory.Delete(tempDir, true);
            }
        });
    }

    [Fact]
    public void ZipCharacterAssetPackage_FrameOrderFile_ExpandsDeduplicatedFrames()
    {
        RunInSta(() =>
        {
            string tempDir = Path.Combine(Path.GetTempPath(), $"zip-frame-order-{Guid.NewGuid()}");
            Directory.CreateDirectory(tempDir);
            string tempZip = Path.Combine(tempDir, "testchar.zip");

            try
            {
                using (var fs = File.Create(tempZip))
                using (var archive = new ZipArchive(fs, ZipArchiveMode.Create))
                {
                    void AddPng(string entryName, int size)
                    {
                        using var s = archive.CreateEntry(entryName).Open();
                        using var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
                        bmp.Save(s, ImageFormat.Png);
                    }

                    AddPng("animations/wave/1.png", 32);
                    AddPng("animations/wave/2.png", 16);
                    using var writer = new StreamWriter(archive.CreateEntry("animations/wave/frames.txt").Open());
                    writer.Write("1.png\n2.png\n1.png");
                }

                using var package = new ZipCharacterAssetPackage("testchar", tempZip);
                var frames = package.LoadAnimationFrames("wave", 100, 100);

                Assert.Equal([32, 16, 32], frames.Select(f => f.PixelWidth));
                Assert.Same(frames[0], frames[2]);
            }
            finally
            {
                Directory.Delete(tempDir, true);
            }
        });
    }

    [Fact]
    public void ZipCharacterAssetPackage_NestedSubfolderSameNamePng_DoesNotThrowAndIgnoresNested()
    {
        RunInSta(() =>
        {
            string tempDir = Path.Combine(Path.GetTempPath(), $"zip-nested-png-{Guid.NewGuid()}");
            Directory.CreateDirectory(tempDir);
            string tempZip = Path.Combine(tempDir, "testchar.zip");

            try
            {
                using (var fs = File.Create(tempZip))
                using (var archive = new ZipArchive(fs, ZipArchiveMode.Create))
                {
                    void AddPng(string entryName, int size)
                    {
                        using var s = archive.CreateEntry(entryName).Open();
                        using var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
                        bmp.Save(s, ImageFormat.Png);
                    }

                    AddPng("animations/wave/1.png", 32);
                    AddPng("animations/wave/2.png", 16);
                    AddPng("animations/wave/backup/1.png", 64);
                    using var writer = new StreamWriter(archive.CreateEntry("animations/wave/frames.txt").Open());
                    writer.Write("1.png\n2.png\n1.png");
                }

                using var package = new ZipCharacterAssetPackage("testchar", tempZip);
                var frames = package.LoadAnimationFrames("wave", 100, 100);

                Assert.Equal([32, 16, 32], frames.Select(f => f.PixelWidth));
            }
            finally
            {
                Directory.Delete(tempDir, true);
            }
        });
    }

    [Fact]
    public void DirectoryCharacterAssetPackage_FrameOrderFile_ExpandsAndReusesFrames()
    {
        RunInSta(() =>
        {
            string tempDir = Path.Combine(Path.GetTempPath(), $"dir-frame-order-{Guid.NewGuid()}");
            string animDir = Path.Combine(tempDir, "animations", "wave");
            Directory.CreateDirectory(animDir);

            try
            {
                void SavePng(string path, int size)
                {
                    using var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
                    bmp.Save(path, ImageFormat.Png);
                }

                SavePng(Path.Combine(animDir, "1.png"), 32);
                SavePng(Path.Combine(animDir, "2.png"), 16);
                File.WriteAllText(Path.Combine(animDir, "frames.txt"), "1.png\r\n2.png\r\n1.png");

                using var package = new DirectoryCharacterAssetPackage("testchar", tempDir);
                var frames = package.LoadAnimationFrames("wave", 100, 100);

                Assert.Equal([32, 16, 32], frames.Select(f => f.PixelWidth));
                Assert.Same(frames[0], frames[2]);
            }
            finally
            {
                Directory.Delete(tempDir, true);
            }
        });
    }

    [Fact]
    public void CharacterAssetPackage_Open_SelectsZipWhenDirectoryMissing()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"open-asset-test-{Guid.NewGuid()}");
        string assetsDir = Path.Combine(tempDir, "assets");
        Directory.CreateDirectory(assetsDir);
        string zipPath = Path.Combine(assetsDir, "testchar.zip");

        try
        {
            using (var fs = File.Create(zipPath))
            using (var archive = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                archive.CreateEntry("sprites/spawn.png");
            }

            using var package = CharacterAssetPackage.Open("testchar", tempDir);
            Assert.IsType<ZipCharacterAssetPackage>(package);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }
}
