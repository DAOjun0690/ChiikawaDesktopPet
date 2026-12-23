// src/ChiikawaDesktopPet.Wpf/Stats/ReportShareCardControl.cs
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ChiikawaDesktopPet.Core.Stats;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Orientation = System.Windows.Controls.Orientation;
using Size = System.Windows.Size;

namespace ChiikawaDesktopPet.Wpf.Stats;

/// <summary>
/// Warm Chiikawa-styled report card rendered in WPF and exportable to crisp 2x DPI PNG via RenderTargetBitmap.
/// </summary>
public sealed class ReportShareCardControl : Border
{
    public const double CardDesignWidth = 680;

    public ReportShareCardControl()
    {
        Width = CardDesignWidth;
        CornerRadius = new CornerRadius(18);
        Padding = new Thickness(26);
        BorderThickness = new Thickness(1.5);
        BorderBrush = new SolidColorBrush(Color.FromRgb(0xED, 0xDD, 0xC9));
        Background = new LinearGradientBrush(
            Color.FromRgb(0xFF, 0xFC, 0xF7),
            Color.FromRgb(0xFF, 0xF3, 0xE6),
            90.0);
    }

    public void BindReport(ActivityReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var root = new StackPanel { Orientation = Orientation.Vertical };

        // 1. Header with pet avatar + title + commentary
        var headerGrid = new Grid { Margin = new Thickness(0, 0, 0, 18) };
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var avatarBorder = new Border
        {
            Width = 64,
            Height = 64,
            CornerRadius = new CornerRadius(32),
            Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xE8, 0xD1)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xF2, 0xA6, 0x72)),
            BorderThickness = new Thickness(2),
            Margin = new Thickness(0, 0, 16, 0),
            ClipToBounds = true
        };

        var avatarImg = TryLoadPetAvatar(report.PetSpeakerId);
        if (avatarImg != null)
        {
            avatarBorder.Child = new System.Windows.Controls.Image
            {
                Source = avatarImg,
                Stretch = Stretch.UniformToFill
            };
        }
        else
        {
            avatarBorder.Child = new TextBlock
            {
                Text = "🐾",
                FontSize = 28,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
        }
        Grid.SetColumn(avatarBorder, 0);
        headerGrid.Children.Add(avatarBorder);

        var headerText = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        headerText.Children.Add(new TextBlock
        {
            Text = report.PeriodTitle,
            FontSize = 22,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(0x4A, 0x35, 0x25))
        });
        headerText.Children.Add(new TextBlock
        {
            Text = $"{report.PetSpeakerName}：「{report.PetHeadline}」",
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(0xD9, 0x6B, 0x38)),
            Margin = new Thickness(0, 3, 0, 2)
        });
        headerText.Children.Add(new TextBlock
        {
            Text = report.PetCommentary,
            FontSize = 12.5,
            TextWrapping = TextWrapping.Wrap,
            Foreground = new SolidColorBrush(Color.FromRgb(0x6E, 0x5A, 0x48))
        });
        Grid.SetColumn(headerText, 1);
        headerGrid.Children.Add(headerText);
        root.Children.Add(headerGrid);

        // 2. KPI 2x2 Grid
        var kpiGrid = new Grid { Margin = new Thickness(0, 0, 0, 16) };
        kpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        kpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
        kpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        kpiGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        kpiGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(10) });
        kpiGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        string activeSub = report.ActiveSecondsChangePercent.HasValue
            ? $"較前期 {(report.ActiveSecondsChangePercent.Value >= 0 ? "+" : "")}{report.ActiveSecondsChangePercent.Value:0.0}%"
            : (report.PeakHour.HasValue ? $"最活躍時段 {report.PeakHour.Value:00}:00" : "持續累積中");

        AddKpiCard(kpiGrid, 0, 0, "螢幕使用時間", ActivityReportBuilder.FormatDuration(report.TotalActiveSeconds), activeSub);
        AddKpiCard(kpiGrid, 0, 2, "鍵盤敲擊次數", $"{report.TotalKeyPresses:N0} 次",
            report.TopKeys.Count > 0 ? $"最常按鍵：{report.TopKeys[0].KeyLabel}（{report.TopKeys[0].PressCount:N0}）" : "尚無按鍵紀錄");
        AddKpiCard(kpiGrid, 2, 0, "滑鼠點擊與滾輪", $"{report.TotalClicks:N0} 次",
            $"左 {report.LeftClicks:N0} · 右 {report.RightClicks:N0} · 滾輪 {report.WheelScrolls:N0}");
        double deskLaps = report.MouseDistanceMeters / 3.0;
        AddKpiCard(kpiGrid, 2, 2, "滑鼠移動里程", ActivityReportBuilder.FormatDistance(report.MouseDistanceMeters),
            $"約繞了書桌 {deskLaps:0.1} 圈");

        root.Children.Add(kpiGrid);

        // 2b. Yearly Highlights & 12-Month Trend (Yearly report only)
        if (report.PeriodKind == ReportPeriodKind.Yearly)
        {
            root.Children.Add(BuildYearlyHighlightsSection(report));
        }

        // 3. Top Apps + Top Shortcuts two columns
        var bottomGrid = new Grid { Margin = new Thickness(0, 0, 0, 14) };
        bottomGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.3, GridUnitType.Star) });
        bottomGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
        bottomGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });

        var appsCard = CreateSectionCard("常用應用程式 Top 5");
        var appsPanel = (StackPanel)appsCard.Child;
        if (report.TopApps.Count == 0)
        {
            appsPanel.Children.Add(CreateMutedLabel("尚無應用程式使用紀錄"));
        }
        else
        {
            long maxAppSec = Math.Max(1, report.TopApps.Max(a => a.ActiveSeconds));
            foreach (var app in report.TopApps)
            {
                appsPanel.Children.Add(BuildAppBarRow(app, maxAppSec));
            }
        }
        Grid.SetColumn(appsCard, 0);
        bottomGrid.Children.Add(appsCard);

        var shortcutsCard = CreateSectionCard("熱門快捷鍵 Top 5");
        var shortcutsPanel = (StackPanel)shortcutsCard.Child;
        if (report.TopShortcuts.Count == 0)
        {
            shortcutsPanel.Children.Add(CreateMutedLabel("尚無快捷鍵紀錄"));
        }
        else
        {
            foreach (var sc in report.TopShortcuts)
            {
                var row = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
                var countText = new TextBlock
                {
                    Text = $"{sc.PressCount:N0} 次",
                    FontSize = 12,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x7A, 0x65, 0x52)),
                    VerticalAlignment = VerticalAlignment.Center
                };
                DockPanel.SetDock(countText, Dock.Right);
                row.Children.Add(countText);

                var badge = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xED, 0xDB)),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(8, 2, 8, 2),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Child = new TextBlock
                    {
                        Text = sc.Combo,
                        FontSize = 12,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = new SolidColorBrush(Color.FromRgb(0xB8, 0x52, 0x26))
                    }
                };
                row.Children.Add(badge);
                shortcutsPanel.Children.Add(row);
            }
        }
        Grid.SetColumn(shortcutsCard, 2);
        bottomGrid.Children.Add(shortcutsCard);

        root.Children.Add(bottomGrid);

        // 4. Footer
        root.Children.Add(new TextBlock
        {
            Text = $"ChiikawaDesktopPet · 本地隱私統計（只計數、不記錄輸入內容）· {DateTime.Now:yyyy/MM/dd}",
            FontSize = 11,
            HorizontalAlignment = HorizontalAlignment.Right,
            Foreground = new SolidColorBrush(Color.FromRgb(0xA6, 0x93, 0x7F))
        });

        Child = root;
    }

    public static void ExportReportToPng(ActivityReport report, string outputPath)
    {
        ArgumentNullException.ThrowIfNull(report);
        if (string.IsNullOrWhiteSpace(outputPath))
        {
            throw new ArgumentException("Output path cannot be empty.", nameof(outputPath));
        }

        var card = new ReportShareCardControl();
        card.BindReport(report);
        card.Measure(new Size(CardDesignWidth, double.PositiveInfinity));
        Size desired = new(CardDesignWidth, Math.Max(300, card.DesiredSize.Height));
        card.Arrange(new Rect(desired));
        card.UpdateLayout();

        const double scale = 2.0;
        const double dpi = 96.0 * scale;
        int pixelW = (int)Math.Ceiling(desired.Width * scale);
        int pixelH = (int)Math.Ceiling(desired.Height * scale);

        var rtb = new RenderTargetBitmap(pixelW, pixelH, dpi, dpi, PixelFormats.Pbgra32);
        rtb.Render(card);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rtb));

        string? dir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        using var fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None);
        encoder.Save(fs);
    }

    private static void AddKpiCard(Grid grid, int row, int col, string label, string value, string sub)
    {
        var border = new Border
        {
            Background = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xF0, 0xE4, 0xD6)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(14, 11, 14, 11)
        };

        var sp = new StackPanel();
        sp.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 11.5,
            Foreground = new SolidColorBrush(Color.FromRgb(0x8C, 0x77, 0x62))
        });
        sp.Children.Add(new TextBlock
        {
            Text = value,
            FontSize = 20,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(0x4A, 0x35, 0x25)),
            Margin = new Thickness(0, 2, 0, 2)
        });
        sp.Children.Add(new TextBlock
        {
            Text = sub,
            FontSize = 11,
            Foreground = new SolidColorBrush(Color.FromRgb(0xB8, 0x6B, 0x3E))
        });
        border.Child = sp;

        Grid.SetRow(border, row);
        Grid.SetColumn(border, col);
        grid.Children.Add(border);
    }

    private static Border CreateSectionCard(string title)
    {
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(0x4A, 0x35, 0x25)),
            Margin = new Thickness(0, 0, 0, 8)
        });

        return new Border
        {
            Background = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xF0, 0xE4, 0xD6)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(14, 12, 14, 12),
            Child = sp
        };
    }

    private static UIElement BuildAppBarRow(AppUsageRecord app, long maxSeconds)
    {
        var sp = new StackPanel { Margin = new Thickness(0, 3, 0, 5) };
        var topRow = new DockPanel();
        var durText = new TextBlock
        {
            Text = ActivityReportBuilder.FormatDuration(app.ActiveSeconds),
            FontSize = 11.5,
            Foreground = new SolidColorBrush(Color.FromRgb(0x7A, 0x65, 0x52))
        };
        DockPanel.SetDock(durText, Dock.Right);
        topRow.Children.Add(durText);
        topRow.Children.Add(new TextBlock
        {
            Text = app.DisplayName,
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(0x4A, 0x35, 0x25)),
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        sp.Children.Add(topRow);

        double pct = Math.Clamp((double)app.ActiveSeconds / Math.Max(1, maxSeconds), 0.04, 1.0);
        var barBg = new Border
        {
            Height = 6,
            CornerRadius = new CornerRadius(3),
            Background = new SolidColorBrush(Color.FromRgb(0xF5, 0xEC, 0xE1)),
            Margin = new Thickness(0, 3, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        var barGrid = new Grid();
        barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(pct, GridUnitType.Star) });
        barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.001, 1.0 - pct), GridUnitType.Star) });
        var barFill = new Border
        {
            CornerRadius = new CornerRadius(3),
            Background = new SolidColorBrush(Color.FromRgb(0xF2, 0x99, 0x5A))
        };
        Grid.SetColumn(barFill, 0);
        barGrid.Children.Add(barFill);
        barBg.Child = barGrid;
        sp.Children.Add(barBg);

        return sp;
    }

    private static UIElement BuildYearlyHighlightsSection(ActivityReport report)
    {
        var section = CreateSectionCard("年度足跡與月度趨勢");
        section.Margin = new Thickness(0, 0, 0, 14);
        var panel = (StackPanel)section.Child;

        var strip = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, 0, 10) };
        string mostActiveLabel = report.MostActiveDate.HasValue
            ? $"{report.MostActiveDate.Value:MM/dd}（{ActivityReportBuilder.FormatDuration(report.MostActiveDateSeconds)}）"
            : "尚無紀錄";

        strip.Children.Add(CreateMiniHighlight("活躍天數", $"{report.ActiveDays} 天"));
        strip.Children.Add(CreateMiniHighlight("最長連續活躍", $"{report.LongestStreakDays} 天"));
        strip.Children.Add(CreateMiniHighlight("最忙碌的一天", mostActiveLabel));
        panel.Children.Add(strip);

        if (report.MonthlyBreakdown is { Count: 12 })
        {
            long maxMonthSec = Math.Max(1, report.MonthlyBreakdown.Max(m => m.ActiveSeconds));
            var barsGrid = new UniformGrid { Columns = 12, Height = 72, VerticalAlignment = VerticalAlignment.Bottom };

            foreach (var m in report.MonthlyBreakdown)
            {
                var col = new Grid();
                col.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                col.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                double ratio = m.ActiveSeconds > 0
                    ? Math.Clamp((double)m.ActiveSeconds / maxMonthSec, 0.1, 1.0)
                    : 0.04;
                var bar = new Border
                {
                    Width = 18,
                    Height = Math.Max(3, 48 * ratio),
                    VerticalAlignment = VerticalAlignment.Bottom,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    CornerRadius = new CornerRadius(3, 3, 0, 0),
                    Background = m.ActiveSeconds > 0
                        ? new SolidColorBrush(Color.FromRgb(0xF2, 0x99, 0x5A))
                        : new SolidColorBrush(Color.FromRgb(0xEE, 0xE6, 0xDB))
                };
                Grid.SetRow(bar, 0);
                col.Children.Add(bar);

                var label = new TextBlock
                {
                    Text = $"{m.Month}月",
                    FontSize = 9.5,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x8C, 0x77, 0x62)),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 3, 0, 0)
                };
                Grid.SetRow(label, 1);
                col.Children.Add(label);

                barsGrid.Children.Add(col);
            }

            panel.Children.Add(barsGrid);
        }

        return section;
    }

    private static UIElement CreateMiniHighlight(string label, string value)
    {
        var sp = new StackPanel { Margin = new Thickness(0, 0, 8, 0) };
        sp.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 10.5,
            Foreground = new SolidColorBrush(Color.FromRgb(0x8C, 0x77, 0x62))
        });
        sp.Children.Add(new TextBlock
        {
            Text = value,
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(0xB8, 0x52, 0x26)),
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        return sp;
    }

    private static TextBlock CreateMutedLabel(string text) => new()
    {
        Text = text,
        FontSize = 12,
        Foreground = new SolidColorBrush(Color.FromRgb(0xA6, 0x93, 0x7F)),
        Margin = new Thickness(0, 6, 0, 6)
    };

    private static BitmapImage? TryLoadPetAvatar(string characterId)
    {
        try
        {
            string[] candidates =
            {
                Path.Combine(AppContext.BaseDirectory, "assets", characterId, "icons", "icon.png"),
                Path.Combine(AppContext.BaseDirectory, "assets", "app_icon.png")
            };

            foreach (string path in candidates)
            {
                if (!File.Exists(path)) continue;
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(path, UriKind.Absolute);
                bmp.DecodePixelWidth = 128;
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
        }
        catch
        {
            // Ignore missing or unreadable avatar
        }
        return null;
    }
}
