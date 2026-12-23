// src/ChiikawaDesktopPet.Wpf/Stats/StatsDashboardWindow.xaml.cs
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ChiikawaDesktopPet.Core;
using ChiikawaDesktopPet.Core.Stats;
using Microsoft.Win32;
using Brushes = System.Windows.Media.Brushes;
using Button = System.Windows.Controls.Button;
using Color = System.Windows.Media.Color;
using MessageBox = System.Windows.MessageBox;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;
using SaveFileDialog = Microsoft.Win32.SaveFileDialog;

namespace ChiikawaDesktopPet.Wpf.Stats;

public partial class StatsDashboardWindow : Window
{
    private readonly ActivityTrackingCoordinator _coordinator;
    private readonly Action _saveSettingsCallback;
    private readonly Func<bool>? _getStartupEnabled;
    private readonly Func<bool, bool>? _setStartupEnabled;
    private readonly Action? _previewMorningGreeting;
    private readonly Action? _previewEveningWrapUp;
    private readonly Action? _previewHiddenReminder;
    private readonly Action? _previewPetReaction;

    private DateOnly _reportAnchorDate = DateOnly.FromDateTime(DateTime.Today);
    private ActivityReport? _currentReport;
    private bool _isInitializingControls = true;

    public StatsDashboardWindow(
        ActivityTrackingCoordinator coordinator,
        Action saveSettingsCallback,
        Func<bool>? getStartupEnabled = null,
        Func<bool, bool>? setStartupEnabled = null,
        Action? previewMorningGreeting = null,
        Action? previewEveningWrapUp = null,
        Action? previewHiddenReminder = null,
        Action? previewPetReaction = null)
    {
        _coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
        _saveSettingsCallback = saveSettingsCallback ?? throw new ArgumentNullException(nameof(saveSettingsCallback));
        _getStartupEnabled = getStartupEnabled;
        _setStartupEnabled = setStartupEnabled;
        _previewMorningGreeting = previewMorningGreeting;
        _previewEveningWrapUp = previewEveningWrapUp;
        _previewHiddenReminder = previewHiddenReminder;
        _previewPetReaction = previewPetReaction;

        InitializeComponent();

        var icon = App.GetWindowIcon();
        if (icon != null)
        {
            Icon = icon;
        }

        LoadSettingsControls();
        _isInitializingControls = false;

        _coordinator.TrackingStateChanged += OnCoordinatorStateChanged;
        RefreshAllViews();
    }

    protected override void OnClosed(EventArgs e)
    {
        _coordinator.TrackingStateChanged -= OnCoordinatorStateChanged;
        base.OnClosed(e);
    }

    private void OnCoordinatorStateChanged()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(UpdateTrackingStatusUi);
            return;
        }

        UpdateTrackingStatusUi();
    }

    public void SelectTab(int index)
    {
        if (index >= 0 && index < MainTabs.Items.Count)
        {
            MainTabs.SelectedIndex = index;
        }
    }

    public void RefreshAllViews()
    {
        _coordinator.Flush();
        UpdateTrackingStatusUi();
        RefreshOverviewTab();
        RefreshScreenTimeTab();
        RefreshInputStatsTab();
        RefreshReportTab();
        RefreshAchievementsTab();
        RefreshDatabaseSizeLabel();
    }

    private void UpdateTrackingStatusUi()
    {
        if (_coordinator.OpenStatus == StatsRepositoryOpenStatus.LockedOrIoError)
        {
            StatusBadge.Background = new SolidColorBrush(Color.FromRgb(0xFD, 0xEC, 0xEA));
            StatusBadgeText.Foreground = new SolidColorBrush(Color.FromRgb(0xB8, 0x3B, 0x2B));
            StatusBadgeText.Text = "● 資料庫被鎖定（唯讀）";
        }
        else if (!_coordinator.Settings.IsEnabled)
        {
            StatusBadge.Background = new SolidColorBrush(Color.FromRgb(0xF0, 0xEC, 0xE6));
            StatusBadgeText.Foreground = new SolidColorBrush(Color.FromRgb(0x7D, 0x68, 0x54));
            StatusBadgeText.Text = "● 已停用";
        }
        else if (_coordinator.IsManuallyPaused)
        {
            StatusBadge.Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xF3, 0xD6));
            StatusBadgeText.Foreground = new SolidColorBrush(Color.FromRgb(0xA6, 0x6B, 0x16));
            StatusBadgeText.Text = "● 已暫停";
        }
        else if (_coordinator.Settings.IsWhitelistEmpty)
        {
            StatusBadge.Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xF3, 0xD6));
            StatusBadgeText.Foreground = new SolidColorBrush(Color.FromRgb(0xA6, 0x6B, 0x16));
            StatusBadgeText.Text = "● 白名單為空（暫停記錄）";
        }
        else if (_coordinator.Settings.FilterMode == AppFilterMode.Whitelist)
        {
            StatusBadge.Background = new SolidColorBrush(Color.FromRgb(0xE7, 0xF6, 0xEC));
            StatusBadgeText.Foreground = new SolidColorBrush(Color.FromRgb(0x2B, 0x7A, 0x4B));
            StatusBadgeText.Text = $"● 記錄中（白名單 {_coordinator.Settings.WhitelistProcesses.Count} 項）";
        }
        else
        {
            StatusBadge.Background = new SolidColorBrush(Color.FromRgb(0xE7, 0xF6, 0xEC));
            StatusBadgeText.Foreground = new SolidColorBrush(Color.FromRgb(0x2B, 0x7A, 0x4B));
            StatusBadgeText.Text = "● 記錄中";
        }

        OverviewEmptyWhitelistBanner.Visibility =
            _coordinator.Settings.IsEnabled && _coordinator.Settings.IsWhitelistEmpty
                ? Visibility.Visible
                : Visibility.Collapsed;

        TogglePauseButton.Content = _coordinator.IsManuallyPaused ? "恢復記錄" : "暫停記錄";
        TogglePauseButton.IsEnabled = _coordinator.Settings.IsEnabled;
    }

    private void OnGoToSettingsClick(object sender, RoutedEventArgs e)
    {
        if (MainTabs.Items.Count > 0)
        {
            MainTabs.SelectedIndex = MainTabs.Items.Count - 1;
        }
    }

    private void RefreshOverviewTab()
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        var report = ActivityReportBuilder.Build(_coordinator.Repository, ReportPeriodKind.Daily, today);
        var hourly = _coordinator.Repository.GetHourlyActivity(today, today);

        OverviewPetHeadline.Text = $"{report.PetSpeakerName}：「{report.PetHeadline}」";
        OverviewPetCommentary.Text = report.PetCommentary;

        OverviewActiveTime.Text = ActivityReportBuilder.FormatDuration(report.TotalActiveSeconds);
        OverviewActiveSub.Text = report.ActiveSecondsChangePercent.HasValue
            ? $"較昨日 {(report.ActiveSecondsChangePercent.Value >= 0 ? "+" : "")}{report.ActiveSecondsChangePercent.Value:0.0}%"
            : (report.PeakHour.HasValue ? $"最活躍時段 {report.PeakHour.Value:00}:00" : "持續記錄中");

        OverviewKeyPresses.Text = $"{report.TotalKeyPresses:N0}";
        OverviewTopKeySub.Text = report.TopKeys.Count > 0
            ? $"最常按鍵：{report.TopKeys[0].KeyLabel}（{report.TopKeys[0].PressCount:N0}）"
            : "尚無按鍵資料";

        OverviewClicks.Text = $"{report.TotalClicks:N0}";
        OverviewClickSub.Text = $"左 {report.LeftClicks:N0} · 右 {report.RightClicks:N0} · 中 {report.MiddleClicks:N0}";

        OverviewDistance.Text = ActivityReportBuilder.FormatDistance(report.MouseDistanceMeters);
        OverviewWheelSub.Text = $"滾輪 {report.WheelScrolls:N0} 次";

        OverviewHourlyChart.SetData(hourly);
        RenderAppsList(OverviewTopAppsPanel, report.TopApps, showExcludeButton: false);
    }

    private void RefreshScreenTimeTab()
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        var (start, end) = ResolveSelectedRange(ScreenTimeRangeCombo.SelectedIndex, today);

        RefreshTrendChart(today);

        var calendarSummaries = _coordinator.Repository.GetDailySummaries(today.AddDays(-120), today);
        ScreenTimeCalendarHeatmap.SetData(calendarSummaries, today);

        var apps = _coordinator.Repository.GetAppUsage(start, end, limit: 30);
        var categoryBreakdown = AppCategoryCatalog.AggregateByCategory(apps, _coordinator.Settings.AppCategoryOverrides);
        ScreenTimeCategoryDonut.SetData(categoryBreakdown);
        ScreenTimeAppsHeaderText.Text = _coordinator.Settings.FilterMode == AppFilterMode.Whitelist
            ? "應用程式使用排行（白名單模式：可調整分類或將程式加入／移出白名單）"
            : "應用程式使用排行（可調整分類或點擊「排除」隱藏特定程式）";
        RenderAppsList(ScreenTimeAppsPanel, apps, showExcludeButton: true);
    }

    private void RefreshTrendChart(DateOnly today)
    {
        int days = TrendRangeCombo.SelectedIndex switch
        {
            0 => 7,
            2 => 90,
            _ => 30
        };
        var metric = TrendMetricCombo.SelectedIndex switch
        {
            1 => TrendMetricKind.KeyPresses,
            2 => TrendMetricKind.MouseClicks,
            _ => TrendMetricKind.ActiveMinutes
        };
        DateOnly trendStart = today.AddDays(-(days - 1));
        var summaries = _coordinator.Repository.GetDailySummaries(trendStart, today);
        ScreenTimeTrendChart.SetData(summaries, trendStart, today, metric);
    }

    private void OnTrendFilterChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializingControls) return;
        RefreshTrendChart(DateOnly.FromDateTime(DateTime.Today));
    }

    private void RefreshInputStatsTab()
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        var (start, end) = ResolveSelectedRange(InputStatsRangeCombo.SelectedIndex, today);

        var keyCounts = _coordinator.Repository.GetKeyCounts(start, end);
        KeyboardHeatmap.SetData(keyCounts);

        var shortcuts = _coordinator.Repository.GetShortcutCounts(start, end, limit: 15);
        RenderShortcutsList(ShortcutsRankPanel, shortcuts);

        var dailies = _coordinator.Repository.GetDailySummaries(start, end);
        long left = dailies.Sum(d => d.LeftClicks);
        long right = dailies.Sum(d => d.RightClicks);
        long middle = dailies.Sum(d => d.MiddleClicks);
        long other = dailies.Sum(d => d.OtherClicks);
        long wheel = dailies.Sum(d => d.WheelScrolls);
        double distM = dailies.Sum(d => d.MouseDistanceMeters);
        RenderMouseBreakdown(MouseBreakdownPanel, left, right, middle, other, wheel, distM);
    }

    private void RefreshReportTab()
    {
        ReportPeriodKind kind = ReportPeriodCombo.SelectedIndex switch
        {
            1 => ReportPeriodKind.Weekly,
            2 => ReportPeriodKind.Monthly,
            3 => ReportPeriodKind.Yearly,
            _ => ReportPeriodKind.Daily
        };

        TodayPeriodButton.Content = kind switch
        {
            ReportPeriodKind.Weekly => "本週",
            ReportPeriodKind.Monthly => "本月",
            ReportPeriodKind.Yearly => "今年",
            _ => "今天"
        };

        _currentReport = ActivityReportBuilder.Build(_coordinator.Repository, kind, _reportAnchorDate);
        ReportPreviewCard.BindReport(_currentReport);
    }

    private void RefreshAchievementsTab()
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        var totals = _coordinator.Repository.GetLifetimeTotals(today);
        var unlockedList = _coordinator.Repository.GetUnlockedAchievements();
        var unlockedById = unlockedList.ToDictionary(u => u.AchievementId, u => u.UnlockedAtUtc, StringComparer.Ordinal);

        AchUnlockedCountText.Text = $"{unlockedById.Count} / {AchievementCatalog.All.Count}";
        AchLifetimeKeysText.Text = $"{totals.TotalKeyPresses:N0}";
        AchStreakText.Text = $"{totals.CurrentStreakDays} / {totals.LongestStreakDays} 天";
        AchMouseDistanceText.Text = ActivityReportBuilder.FormatDistance(totals.TotalMouseDistanceMeters);

        AchievementsWrapPanel.Children.Clear();
        foreach (var def in AchievementCatalog.All)
        {
            bool unlocked = unlockedById.TryGetValue(def.Id, out string? unlockedAtUtc);
            var (ratio, progressText) = AchievementCatalog.ComputeProgress(def, totals, unlocked);

            var card = new Border
            {
                Width = 272,
                Margin = new Thickness(0, 0, 12, 12),
                Padding = new Thickness(14, 12, 14, 12),
                CornerRadius = new CornerRadius(12),
                BorderThickness = new Thickness(1.2),
                Background = unlocked
                    ? new SolidColorBrush(Color.FromRgb(0xFF, 0xFB, 0xEB))
                    : Brushes.White,
                BorderBrush = unlocked
                    ? new SolidColorBrush(Color.FromRgb(0xEB, 0xC1, 0x5E))
                    : new SolidColorBrush(Color.FromRgb(0xEF, 0xE4, 0xD6))
            };

            var stack = new StackPanel();
            var header = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
            header.Children.Add(new TextBlock
            {
                Text = def.BadgeEmoji,
                FontSize = 20,
                Opacity = unlocked ? 1.0 : 0.45,
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            });

            var titleStack = new StackPanel();
            titleStack.Children.Add(new TextBlock
            {
                Text = def.Title,
                FontSize = 13.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(unlocked ? Color.FromRgb(0x8C, 0x56, 0x0A) : Color.FromRgb(0x5E, 0x49, 0x38))
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = def.Description,
                FontSize = 11,
                Foreground = new SolidColorBrush(Color.FromRgb(0x8C, 0x77, 0x62))
            });
            header.Children.Add(titleStack);
            stack.Children.Add(header);

            var barBg = new Border
            {
                Height = 6,
                CornerRadius = new CornerRadius(3),
                Background = new SolidColorBrush(Color.FromRgb(0xF0, 0xE8, 0xDC)),
                Margin = new Thickness(0, 10, 0, 4)
            };
            var barGrid = new Grid();
            double safeRatio = Math.Clamp(ratio, unlocked ? 1.0 : 0.02, 1.0);
            barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(safeRatio, GridUnitType.Star) });
            barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.001, 1.0 - safeRatio), GridUnitType.Star) });
            var fill = new Border
            {
                CornerRadius = new CornerRadius(3),
                Background = new SolidColorBrush(unlocked ? Color.FromRgb(0xE8, 0xA8, 0x32) : Color.FromRgb(0xD8, 0xC6, 0xB2))
            };
            Grid.SetColumn(fill, 0);
            barGrid.Children.Add(fill);
            barBg.Child = barGrid;
            stack.Children.Add(barBg);

            string footerText = progressText;
            if (unlocked && DateTime.TryParse(unlockedAtUtc, out var dt))
            {
                footerText = $"已解鎖 · {dt.ToLocalTime():yyyy/MM/dd}";
            }
            stack.Children.Add(new TextBlock
            {
                Text = footerText,
                FontSize = 10.5,
                Foreground = new SolidColorBrush(unlocked ? Color.FromRgb(0xB3, 0x74, 0x0B) : Color.FromRgb(0x9A, 0x86, 0x72))
            });

            card.Child = stack;
            AchievementsWrapPanel.Children.Add(card);
        }
    }

    private static (DateOnly Start, DateOnly End) ResolveSelectedRange(int index, DateOnly today) => index switch
    {
        1 => (today.AddDays(-6), today),
        2 => (today.AddDays(-29), today),
        _ => (today, today)
    };

    private void RenderAppsList(StackPanel container, IReadOnlyList<AppUsageRecord> apps, bool showExcludeButton)
    {
        container.Children.Clear();
        if (apps.Count == 0)
        {
            container.Children.Add(new TextBlock
            {
                Text = "這段期間還沒有應用程式使用紀錄。",
                FontSize = 12.5,
                Foreground = new SolidColorBrush(Color.FromRgb(0x9A, 0x86, 0x72)),
                Margin = new Thickness(0, 8, 0, 8)
            });
            return;
        }

        long totalSec = Math.Max(1, apps.Sum(a => a.ActiveSeconds));
        long maxSec = Math.Max(1, apps.Max(a => a.ActiveSeconds));

        foreach (var app in apps)
        {
            var rowPanel = new StackPanel { Margin = new Thickness(0, 4, 0, 8) };
            var header = new DockPanel();

            if (showExcludeButton)
            {
                string proc = app.ProcessName;
                bool isWhitelistMode = _coordinator.Settings.FilterMode == AppFilterMode.Whitelist;
                bool isInWhitelist = isWhitelistMode && _coordinator.Settings.IsProcessWhitelisted(proc);

                var actionBtn = new Button
                {
                    Content = isWhitelistMode
                        ? (isInWhitelist ? "移出白名單" : "加入白名單")
                        : "排除",
                    FontSize = 11,
                    Padding = new Thickness(8, 2, 8, 2),
                    Margin = new Thickness(6, 0, 0, 0),
                    Style = (Style)FindResource("WarmButtonStyle")
                };
                actionBtn.Click += (_, _) =>
                {
                    if (_coordinator.Settings.FilterMode == AppFilterMode.Whitelist)
                    {
                        if (_coordinator.Settings.IsProcessWhitelisted(proc))
                        {
                            if (_coordinator.Settings.RemoveWhitelistProcess(proc))
                            {
                                _coordinator.NotifyFilterSettingsChanged();
                                _saveSettingsCallback();
                                RefreshAppFilterUi();
                                UpdateTrackingStatusUi();
                                RefreshScreenTimeTab();
                                MessageBox.Show($"已將 {proc} 移出白名單，之後將不再計入螢幕時間與鍵鼠統計。", "已移出白名單", MessageBoxButton.OK, MessageBoxImage.Information);
                            }
                        }
                        else if (_coordinator.Settings.AddWhitelistProcess(proc))
                        {
                            _coordinator.NotifyFilterSettingsChanged();
                            _saveSettingsCallback();
                            RefreshAppFilterUi();
                            UpdateTrackingStatusUi();
                            RefreshScreenTimeTab();
                            MessageBox.Show($"已將 {proc} 加入白名單，之後將納入螢幕時間與鍵鼠統計。", "已加入白名單", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }
                    else if (_coordinator.Settings.AddExcludedProcess(proc))
                    {
                        _coordinator.NotifyFilterSettingsChanged();
                        _saveSettingsCallback();
                        RefreshAppFilterUi();
                        MessageBox.Show($"已將 {proc} 加入排除名單，之後將不再計入螢幕時間與鍵鼠統計。", "已加入排除", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                };
                DockPanel.SetDock(actionBtn, Dock.Right);
                header.Children.Add(actionBtn);

                var currentCat = AppCategoryCatalog.ResolveCategory(proc, _coordinator.Settings.AppCategoryOverrides);
                var catCombo = new System.Windows.Controls.ComboBox
                {
                    Width = 104,
                    FontSize = 11,
                    Margin = new Thickness(8, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                int selectedIdx = 0;
                for (int cIdx = 0; cIdx < AppCategoryCatalog.All.Count; cIdx++)
                {
                    var meta = AppCategoryCatalog.All[cIdx];
                    catCombo.Items.Add(new ComboBoxItem
                    {
                        Content = $"{meta.Emoji} {meta.DisplayName}",
                        Tag = meta.Key
                    });
                    if (meta.Category == currentCat) selectedIdx = cIdx;
                }
                catCombo.SelectedIndex = selectedIdx;
                catCombo.SelectionChanged += (_, _) =>
                {
                    if (catCombo.SelectedItem is ComboBoxItem sel && sel.Tag is string key &&
                        _coordinator.Settings.SetAppCategoryOverride(proc, key))
                    {
                        _saveSettingsCallback();
                        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
                        var (sDate, eDate) = ResolveSelectedRange(ScreenTimeRangeCombo.SelectedIndex, today);
                        var updatedApps = _coordinator.Repository.GetAppUsage(sDate, eDate, limit: 30);
                        ScreenTimeCategoryDonut.SetData(
                            AppCategoryCatalog.AggregateByCategory(updatedApps, _coordinator.Settings.AppCategoryOverrides));
                    }
                };
                DockPanel.SetDock(catCombo, Dock.Right);
                header.Children.Add(catCombo);
            }

            double sharePct = app.ActiveSeconds * 100.0 / totalSec;
            var durBlock = new TextBlock
            {
                Text = $"{ActivityReportBuilder.FormatDuration(app.ActiveSeconds)} ({sharePct:0.0}%)",
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(0x7D, 0x68, 0x54)),
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(durBlock, Dock.Right);
            header.Children.Add(durBlock);

            var titleStack = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
            titleStack.Children.Add(new TextBlock
            {
                Text = app.DisplayName,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x4A, 0x35, 0x25)),
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = $"  ({app.ProcessName})",
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(0xA6, 0x93, 0x7F)),
                VerticalAlignment = VerticalAlignment.Bottom
            });
            header.Children.Add(titleStack);
            rowPanel.Children.Add(header);

            double ratio = Math.Clamp((double)app.ActiveSeconds / maxSec, 0.03, 1.0);
            var barBg = new Border
            {
                Height = 7,
                CornerRadius = new CornerRadius(3.5),
                Background = new SolidColorBrush(Color.FromRgb(0xF5, 0xEC, 0xE1)),
                Margin = new Thickness(0, 4, 0, 0)
            };
            var barGrid = new Grid();
            barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(ratio, GridUnitType.Star) });
            barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.001, 1.0 - ratio), GridUnitType.Star) });
            var fill = new Border
            {
                CornerRadius = new CornerRadius(3.5),
                Background = new SolidColorBrush(Color.FromRgb(0xF2, 0x99, 0x5A))
            };
            Grid.SetColumn(fill, 0);
            barGrid.Children.Add(fill);
            barBg.Child = barGrid;
            rowPanel.Children.Add(barBg);

            container.Children.Add(rowPanel);
        }
    }

    private static void RenderShortcutsList(StackPanel container, IReadOnlyList<ShortcutCountRecord> shortcuts)
    {
        container.Children.Clear();
        if (shortcuts.Count == 0)
        {
            container.Children.Add(new TextBlock
            {
                Text = "尚無快捷鍵紀錄（僅統計 Ctrl / Alt / Win 組合鍵）。",
                FontSize = 12.5,
                Foreground = new SolidColorBrush(Color.FromRgb(0x9A, 0x86, 0x72)),
                Margin = new Thickness(0, 6, 0, 6)
            });
            return;
        }

        foreach (var sc in shortcuts)
        {
            var row = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
            var count = new TextBlock
            {
                Text = $"{sc.PressCount:N0} 次",
                FontSize = 12.5,
                Foreground = new SolidColorBrush(Color.FromRgb(0x7D, 0x68, 0x54)),
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(count, Dock.Right);
            row.Children.Add(count);

            var badge = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xED, 0xDB)),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(9, 3, 9, 3),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
                Child = new TextBlock
                {
                    Text = sc.Combo,
                    FontSize = 12.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush(Color.FromRgb(0xB8, 0x52, 0x26))
                }
            };
            row.Children.Add(badge);
            container.Children.Add(row);
        }
    }

    private static void RenderMouseBreakdown(
        StackPanel container,
        long left,
        long right,
        long middle,
        long other,
        long wheel,
        double distM)
    {
        container.Children.Clear();

        void AddStatRow(string label, string value)
        {
            var dp = new DockPanel { Margin = new Thickness(0, 5, 0, 5) };
            var valText = new TextBlock
            {
                Text = value,
                FontSize = 13.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x4A, 0x35, 0x25))
            };
            DockPanel.SetDock(valText, Dock.Right);
            dp.Children.Add(valText);
            dp.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 13,
                Foreground = new SolidColorBrush(Color.FromRgb(0x7D, 0x68, 0x54))
            });
            container.Children.Add(dp);
        }

        AddStatRow("左鍵點擊", $"{left:N0} 次");
        AddStatRow("右鍵點擊", $"{right:N0} 次");
        AddStatRow("中鍵點擊", $"{middle:N0} 次");
        AddStatRow("側鍵點擊", $"{other:N0} 次");
        AddStatRow("滾輪滾動", $"{wheel:N0} 次");
        AddStatRow("移動總里程", ActivityReportBuilder.FormatDistance(distM));
        AddStatRow("趣味換算", $"約繞書桌 {distM / 3.0:0.1} 圈");
    }

    private void LoadSettingsControls()
    {
        var s = _coordinator.Settings;
        var r = s.HealthReminders;
        LaunchOnStartupCheck.IsChecked = _getStartupEnabled?.Invoke() ?? false;
        LaunchOnStartupCheck.IsEnabled = _setStartupEnabled != null;
        EnableMorningGreetingCheck.IsChecked = s.EnableMorningGreeting;
        EnableHiddenReminderCheck.IsChecked = s.EnableHiddenReminder;
        EnableEveningWrapUpCheck.IsChecked = r.EnableEveningWrapUp;
        EnableHolidayEasterEggsCheck.IsChecked = r.EnableHolidayEasterEggs;
        EnableAchievementsCheck.IsChecked = r.EnableAchievements;
        EnablePetReactionsCheck.IsChecked = r.EnablePetReactions;
        SuppressRemindersFullscreenCheck.IsChecked = r.SuppressInFullscreen;
        EnableSedentaryCheck.IsChecked = r.EnableSedentaryReminder;
        EnableEyeCareCheck.IsChecked = r.EnableEyeCareReminder;
        EnableLateNightCheck.IsChecked = r.EnableLateNightReminder;
        EnableTrackingCheck.IsChecked = s.IsEnabled;
        IgnoreFullscreenCheck.IsChecked = s.IgnoreIdleOnFullscreen;
        IgnoreAudioCheck.IsChecked = s.IgnoreIdleOnAudioPlayback;

        SelectComboByTag(IdleMinutesCombo, s.IdleThresholdSeconds, defaultIndex: 2);
        SelectComboByTag(HiddenReminderStartHourCombo, s.HiddenReminderDayStartHour, defaultIndex: 2);
        SelectComboByTag(HiddenReminderEndHourCombo, s.HiddenReminderDayEndHour, defaultIndex: 4);
        SelectComboByTag(HiddenReminderDelayCombo, s.HiddenReminderDelayMinutes, defaultIndex: 2);
        SelectComboByTag(EveningWrapUpHourCombo, r.EveningWrapUpHour, defaultIndex: 3);
        SelectComboByTag(SedentaryMinutesCombo, r.SedentaryIntervalMinutes, defaultIndex: 2);
        SelectComboByTag(EyeCareMinutesCombo, r.EyeCareIntervalMinutes, defaultIndex: 0);
        SelectComboByTag(LateNightHourCombo, r.LateNightStartHour, defaultIndex: 2);

        FilterModeBlacklistRadio.IsChecked = s.FilterMode == AppFilterMode.Blacklist;
        FilterModeWhitelistRadio.IsChecked = s.FilterMode == AppFilterMode.Whitelist;

        RefreshAppFilterUi();
        RefreshAppQuotasList();
    }

    private static void SelectComboByTag(System.Windows.Controls.ComboBox combo, int targetValue, int defaultIndex)
    {
        int matchedIndex = defaultIndex;
        for (int i = 0; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is ComboBoxItem item &&
                int.TryParse(item.Tag?.ToString(), out int val) &&
                val == targetValue)
            {
                matchedIndex = i;
                break;
            }
        }
        combo.SelectedIndex = matchedIndex;
    }

    private void RefreshAppQuotasList()
    {
        AppQuotasList.ItemsSource = null;
        AppQuotasList.ItemsSource = _coordinator.Settings.HealthReminders.AppDailyQuotas
            .Select(q => $"{q.ProcessName}  —  每日 {q.DailyLimitMinutes} 分鐘")
            .ToList();
    }

    private void RefreshAppFilterUi()
    {
        var s = _coordinator.Settings;
        bool isWhitelist = s.FilterMode == AppFilterMode.Whitelist;

        SettingsEmptyWhitelistBanner.Visibility = s.IsWhitelistEmpty ? Visibility.Visible : Visibility.Collapsed;
        AppFilterListHeaderText.Text = isWhitelist
            ? $"白名單（共 {s.WhitelistProcesses.Count} 項，僅統計這些程式的螢幕時間與鍵鼠輸入）："
            : $"排除名單（共 {s.ExcludedProcesses.Count} 項，列入後不統計螢幕時間與鍵鼠輸入）：";

        AppFilterList.ItemsSource = null;
        AppFilterList.ItemsSource = isWhitelist
            ? s.WhitelistProcesses.ToList()
            : s.ExcludedProcesses.ToList();

        RefreshQuickPickAppsCombo();
    }

    private void RefreshQuickPickAppsCombo()
    {
        var s = _coordinator.Settings;
        bool isWhitelist = s.FilterMode == AppFilterMode.Whitelist;
        var activeSet = new HashSet<string>(
            isWhitelist ? s.WhitelistProcesses : s.ExcludedProcesses,
            StringComparer.OrdinalIgnoreCase);

        var candidates = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // 1. Recent apps from SQLite history (last 90 days)
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        var recentApps = _coordinator.Repository.GetAppUsage(today.AddDays(-90), today, limit: 60);
        foreach (var app in recentApps)
        {
            string proc = ActivityStatsSettings.NormalizeProcessName(app.ProcessName);
            if (string.IsNullOrEmpty(proc) || activeSet.Contains(proc)) continue;
            string label = string.IsNullOrWhiteSpace(app.DisplayName) ||
                           string.Equals(app.DisplayName, proc, StringComparison.OrdinalIgnoreCase)
                ? proc
                : $"{app.DisplayName} ({proc})";
            candidates[proc] = label;
        }

        // 2. Currently running windowed processes
        try
        {
            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    if (p.MainWindowHandle == IntPtr.Zero) continue;
                    string proc = ActivityStatsSettings.NormalizeProcessName(p.ProcessName);
                    if (string.IsNullOrEmpty(proc) || activeSet.Contains(proc)) continue;
                    if (!candidates.ContainsKey(proc))
                    {
                        candidates[proc] = $"{p.ProcessName} ({proc}) [執行中]";
                    }
                }
                catch
                {
                    // Skip processes without access permission
                }
                finally
                {
                    p.Dispose();
                }
            }
        }
        catch
        {
            // Ignore process enumeration failures
        }

        QuickPickAppCombo.Items.Clear();
        if (candidates.Count == 0)
        {
            QuickPickAppCombo.Items.Add(new ComboBoxItem
            {
                Content = "（目前沒有可快速加入的應用程式）",
                Tag = string.Empty
            });
            QuickPickAppCombo.SelectedIndex = 0;
            return;
        }

        foreach (var kv in candidates.OrderBy(k => k.Value, StringComparer.OrdinalIgnoreCase))
        {
            QuickPickAppCombo.Items.Add(new ComboBoxItem
            {
                Content = kv.Value,
                Tag = kv.Key
            });
        }
        QuickPickAppCombo.SelectedIndex = 0;
    }

    private void OnTogglePauseClick(object sender, RoutedEventArgs e)
    {
        _coordinator.SetManualPaused(!_coordinator.IsManuallyPaused);
        UpdateTrackingStatusUi();
    }

    private void OnRefreshClick(object sender, RoutedEventArgs e) => RefreshAllViews();

    private void OnTabSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializingControls || e.Source != MainTabs) return;
        RefreshAllViews();
    }

    private void OnRangeFilterChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializingControls) return;
        RefreshScreenTimeTab();
        RefreshInputStatsTab();
    }

    private void OnReportSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializingControls) return;
        RefreshReportTab();
    }

    private void OnPrevPeriodClick(object sender, RoutedEventArgs e)
    {
        _reportAnchorDate = ReportPeriodCombo.SelectedIndex switch
        {
            1 => _reportAnchorDate.AddDays(-7),
            2 => _reportAnchorDate.AddMonths(-1),
            3 => _reportAnchorDate.AddYears(-1),
            _ => _reportAnchorDate.AddDays(-1)
        };
        RefreshReportTab();
    }

    private void OnTodayPeriodClick(object sender, RoutedEventArgs e)
    {
        _reportAnchorDate = DateOnly.FromDateTime(DateTime.Today);
        RefreshReportTab();
    }

    private void OnNextPeriodClick(object sender, RoutedEventArgs e)
    {
        DateOnly next = ReportPeriodCombo.SelectedIndex switch
        {
            1 => _reportAnchorDate.AddDays(7),
            2 => _reportAnchorDate.AddMonths(1),
            3 => _reportAnchorDate.AddYears(1),
            _ => _reportAnchorDate.AddDays(1)
        };
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        _reportAnchorDate = next > today ? today : next;
        RefreshReportTab();
    }

    private void OnExportPngClick(object sender, RoutedEventArgs e)
    {
        if (_currentReport == null) return;

        string defaultFileName = _currentReport.PeriodKind == ReportPeriodKind.Yearly
            ? $"chiikawa_report_{_currentReport.StartDate:yyyy}_yearly.png"
            : $"chiikawa_report_{_currentReport.StartDate:yyyyMMdd}.png";

        var dialog = new SaveFileDialog
        {
            Title = "匯出活動報告 PNG 分享卡",
            Filter = "PNG 圖片 (*.png)|*.png",
            FileName = defaultFileName
        };

        if (dialog.ShowDialog(this) != true) return;

        try
        {
            ReportShareCardControl.ExportReportToPng(_currentReport, dialog.FileName);
            MessageBox.Show($"報告卡片已匯出至：\n{dialog.FileName}", "匯出成功", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            CrashLogger.Log(ex, "StatsDashboardWindow.ExportPng");
            MessageBox.Show($"匯出 PNG 時發生錯誤：{ex.Message}", "匯出失敗", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OnSettingsChanged(object sender, RoutedEventArgs e)
    {
        if (_isInitializingControls) return;

        var r = _coordinator.Settings.HealthReminders;
        _coordinator.SetEnabled(EnableTrackingCheck.IsChecked == true);
        _coordinator.Settings.EnableMorningGreeting = EnableMorningGreetingCheck.IsChecked == true;
        _coordinator.Settings.IgnoreIdleOnFullscreen = IgnoreFullscreenCheck.IsChecked == true;
        _coordinator.Settings.IgnoreIdleOnAudioPlayback = IgnoreAudioCheck.IsChecked == true;
        r.EnableEveningWrapUp = EnableEveningWrapUpCheck.IsChecked == true;
        r.EnableHolidayEasterEggs = EnableHolidayEasterEggsCheck.IsChecked == true;
        r.EnableAchievements = EnableAchievementsCheck.IsChecked == true;
        r.EnablePetReactions = EnablePetReactionsCheck.IsChecked == true;
        r.SuppressInFullscreen = SuppressRemindersFullscreenCheck.IsChecked == true;
        r.EnableSedentaryReminder = EnableSedentaryCheck.IsChecked == true;
        r.EnableEyeCareReminder = EnableEyeCareCheck.IsChecked == true;
        r.EnableLateNightReminder = EnableLateNightCheck.IsChecked == true;
        _coordinator.Settings.EnableHiddenReminder = EnableHiddenReminderCheck.IsChecked == true;
        _saveSettingsCallback();
        UpdateTrackingStatusUi();
    }

    private void OnHiddenReminderNumericChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializingControls) return;
        var s = _coordinator.Settings;

        if (HiddenReminderStartHourCombo.SelectedItem is ComboBoxItem startItem && int.TryParse(startItem.Tag?.ToString(), out int startHour))
        {
            s.HiddenReminderDayStartHour = startHour;
        }
        if (HiddenReminderEndHourCombo.SelectedItem is ComboBoxItem endItem && int.TryParse(endItem.Tag?.ToString(), out int endHour))
        {
            s.HiddenReminderDayEndHour = endHour;
        }
        if (HiddenReminderDelayCombo.SelectedItem is ComboBoxItem delayItem && int.TryParse(delayItem.Tag?.ToString(), out int delayMin))
        {
            s.HiddenReminderDelayMinutes = delayMin;
        }
        _saveSettingsCallback();
    }

    private void OnPreviewHiddenReminderClick(object sender, RoutedEventArgs e)
    {
        _previewHiddenReminder?.Invoke();
    }

    private void OnReminderNumericChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializingControls) return;
        var r = _coordinator.Settings.HealthReminders;

        if (EveningWrapUpHourCombo.SelectedItem is ComboBoxItem wrapItem && int.TryParse(wrapItem.Tag?.ToString(), out int wrapHour))
        {
            r.EveningWrapUpHour = wrapHour;
        }
        if (SedentaryMinutesCombo.SelectedItem is ComboBoxItem sedItem && int.TryParse(sedItem.Tag?.ToString(), out int sedMin))
        {
            r.SedentaryIntervalMinutes = sedMin;
        }
        if (EyeCareMinutesCombo.SelectedItem is ComboBoxItem eyeItem && int.TryParse(eyeItem.Tag?.ToString(), out int eyeMin))
        {
            r.EyeCareIntervalMinutes = eyeMin;
        }
        if (LateNightHourCombo.SelectedItem is ComboBoxItem nightItem && int.TryParse(nightItem.Tag?.ToString(), out int nightHour))
        {
            r.LateNightStartHour = nightHour;
        }
        _saveSettingsCallback();
    }

    private void OnAddQuotaClick(object sender, RoutedEventArgs e)
    {
        string input = QuotaAppInput.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(input)) return;

        int minutes = 60;
        if (QuotaMinutesCombo.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int parsed))
        {
            minutes = parsed;
        }

        if (_coordinator.Settings.HealthReminders.SetAppQuota(input, minutes))
        {
            QuotaAppInput.Clear();
            RefreshAppQuotasList();
            _saveSettingsCallback();
        }
    }

    private void OnRemoveQuotaClick(object sender, RoutedEventArgs e)
    {
        int idx = AppQuotasList.SelectedIndex;
        var list = _coordinator.Settings.HealthReminders.AppDailyQuotas;
        if (idx < 0 || idx >= list.Count) return;

        if (_coordinator.Settings.HealthReminders.RemoveAppQuota(list[idx].ProcessName))
        {
            RefreshAppQuotasList();
            _saveSettingsCallback();
        }
    }

    private void OnPreviewEveningWrapUpClick(object sender, RoutedEventArgs e)
    {
        _previewEveningWrapUp?.Invoke();
    }

    private void OnPreviewPetReactionClick(object sender, RoutedEventArgs e)
    {
        _previewPetReaction?.Invoke();
    }

    private void OnLaunchOnStartupClick(object sender, RoutedEventArgs e)
    {
        if (_isInitializingControls || _setStartupEnabled == null) return;
        bool desired = LaunchOnStartupCheck.IsChecked == true;
        bool ok = _setStartupEnabled(desired);
        if (!ok)
        {
            _isInitializingControls = true;
            LaunchOnStartupCheck.IsChecked = _getStartupEnabled?.Invoke() ?? false;
            _isInitializingControls = false;
        }
    }

    private void OnPreviewMorningGreetingClick(object sender, RoutedEventArgs e)
    {
        _previewMorningGreeting?.Invoke();
    }

    private void OnIdleMinutesChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializingControls) return;
        if (IdleMinutesCombo.SelectedItem is ComboBoxItem item &&
            int.TryParse(item.Tag?.ToString(), out int seconds))
        {
            _coordinator.Settings.IdleThresholdSeconds = seconds;
            _saveSettingsCallback();
        }
    }

    private void OnFilterModeChanged(object sender, RoutedEventArgs e)
    {
        if (_isInitializingControls) return;
        var nextMode = FilterModeWhitelistRadio.IsChecked == true
            ? AppFilterMode.Whitelist
            : AppFilterMode.Blacklist;
        if (_coordinator.Settings.FilterMode == nextMode) return;

        _coordinator.Settings.FilterMode = nextMode;
        _coordinator.NotifyFilterSettingsChanged();
        _saveSettingsCallback();
        RefreshAppFilterUi();
        UpdateTrackingStatusUi();
        RefreshScreenTimeTab();
    }

    private void OnAddFilterAppClick(object sender, RoutedEventArgs e)
    {
        string input = AppFilterInput.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(input)) return;

        bool changed = _coordinator.Settings.FilterMode == AppFilterMode.Whitelist
            ? _coordinator.Settings.AddWhitelistProcess(input)
            : _coordinator.Settings.AddExcludedProcess(input);

        if (changed)
        {
            AppFilterInput.Clear();
            _coordinator.NotifyFilterSettingsChanged();
            _saveSettingsCallback();
            RefreshAppFilterUi();
            UpdateTrackingStatusUi();
            RefreshScreenTimeTab();
        }
    }

    private void OnQuickAddFilterAppClick(object sender, RoutedEventArgs e)
    {
        if (QuickPickAppCombo.SelectedItem is not ComboBoxItem item) return;
        string proc = item.Tag?.ToString() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(proc)) return;

        bool changed = _coordinator.Settings.FilterMode == AppFilterMode.Whitelist
            ? _coordinator.Settings.AddWhitelistProcess(proc)
            : _coordinator.Settings.AddExcludedProcess(proc);

        if (changed)
        {
            _coordinator.NotifyFilterSettingsChanged();
            _saveSettingsCallback();
            RefreshAppFilterUi();
            UpdateTrackingStatusUi();
            RefreshScreenTimeTab();
        }
    }

    private void OnRefreshQuickPickAppsClick(object sender, RoutedEventArgs e)
    {
        RefreshQuickPickAppsCombo();
    }

    private void OnRemoveFilterAppClick(object sender, RoutedEventArgs e)
    {
        if (AppFilterList.SelectedItem is not string selected) return;

        bool changed = _coordinator.Settings.FilterMode == AppFilterMode.Whitelist
            ? _coordinator.Settings.RemoveWhitelistProcess(selected)
            : _coordinator.Settings.RemoveExcludedProcess(selected);

        if (changed)
        {
            _coordinator.NotifyFilterSettingsChanged();
            _saveSettingsCallback();
            RefreshAppFilterUi();
            UpdateTrackingStatusUi();
            RefreshScreenTimeTab();
        }
    }

    private void OnExportJsonClick(object sender, RoutedEventArgs e)
    {
        _coordinator.Flush();
        var dialog = new SaveFileDialog
        {
            Title = "匯出活動統計 JSON 備份",
            Filter = "JSON 檔案 (*.json)|*.json",
            FileName = $"chiikawa_stats_backup_{DateTime.Now:yyyyMMdd}.json"
        };

        if (dialog.ShowDialog(this) != true) return;

        try
        {
            if (_coordinator.Repository.ExportAllToJson(dialog.FileName))
            {
                MessageBox.Show($"統計備份已匯出至：\n{dialog.FileName}", "匯出成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            CrashLogger.Log(ex, "StatsDashboardWindow.ExportJson");
            MessageBox.Show($"匯出 JSON 失敗：{ex.Message}", "匯出失敗", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void RefreshDatabaseSizeLabel()
    {
        long bytes = _coordinator.Repository.GetDatabaseSizeBytes();
        DbSizeStatusText.Text = $"資料庫大小：{FormatByteSize(bytes)}";
    }

    private static string FormatByteSize(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:0.1} KB";
        return $"{bytes / (1024.0 * 1024.0):0.2} MB";
    }

    private void OnImportJsonClick(object sender, RoutedEventArgs e)
    {
        if (_coordinator.OpenStatus == StatsRepositoryOpenStatus.LockedOrIoError)
        {
            MessageBox.Show("資料庫目前為鎖定唯讀狀態，無法匯入備份檔。", "無法匯入", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var dialog = new OpenFileDialog
        {
            Title = "選擇要匯入的活動統計 JSON 備份",
            Filter = "JSON 檔案 (*.json)|*.json"
        };

        if (dialog.ShowDialog(this) != true) return;

        var modeChoice = MessageBox.Show(
            "請選擇匯入方式：\n\n• 按「是 (Yes)」：與現有資料合併（保留雙方較大數值，不覆蓋其他日期）\n• 按「否 (No)」：清空現有資料後完整還原此備份\n• 按「取消 (Cancel)」：取消匯入",
            "匯入還原模式",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Question);

        if (modeChoice == MessageBoxResult.Cancel) return;
        bool replaceExisting = modeChoice == MessageBoxResult.No;

        _coordinator.Flush();
        var result = _coordinator.Repository.ImportFromJson(dialog.FileName, replaceExisting);
        if (!result.Success)
        {
            MessageBox.Show(result.ErrorMessage ?? "匯入失敗。", "匯入失敗", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        RefreshAllViews();
        MessageBox.Show(
            $"匯入完成！\n每日摘要：{result.DailySummaryCount} 天\n應用紀錄：{result.AppUsageCount} 筆\n成就紀錄：{result.AchievementCount} 項",
            "匯入成功",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void OnCompactDatabaseClick(object sender, RoutedEventArgs e)
    {
        _coordinator.Flush();
        var result = _coordinator.Repository.CompactDatabase();
        RefreshDatabaseSizeLabel();

        if (!result.Success)
        {
            MessageBox.Show(result.ErrorMessage ?? "壓縮資料庫失敗。", "維護失敗", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        MessageBox.Show(
            $"資料庫壓縮維護完成！\n維護前：{FormatByteSize(result.BytesBefore)}\n維護後：{FormatByteSize(result.BytesAfter)}",
            "資料庫壓縮完成",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void OnPruneOldDataClick(object sender, RoutedEventArgs e)
    {
        DateOnly cutoff = DateOnly.FromDateTime(DateTime.Today).AddDays(-365);
        var confirm = MessageBox.Show(
            $"確定要清理 {cutoff:yyyy/MM/dd} 以前的歷史統計紀錄並壓縮資料庫嗎？\n（已解鎖的成就徽章會永久保留，不受影響）",
            "清理舊資料確認",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes) return;

        _coordinator.Flush();
        var result = _coordinator.Repository.PruneDataOlderThan(cutoff);
        RefreshAllViews();

        if (!result.Success)
        {
            MessageBox.Show(result.ErrorMessage ?? "清理舊資料失敗。", "清理失敗", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        MessageBox.Show(
            $"已清理 {result.PrunedRowCount:N0} 筆舊紀錄並完成壓縮！\n維護前：{FormatByteSize(result.BytesBefore)}\n維護後：{FormatByteSize(result.BytesAfter)}",
            "清理完成",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void OnClearDataClick(object sender, RoutedEventArgs e)
    {
        var result = MessageBox.Show(
            "確定要永久清除所有已記錄的鍵鼠與螢幕時間統計嗎？此操作無法復原。",
            "清除確認",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes) return;

        if (_coordinator.ClearAllStatsData())
        {
            RefreshAllViews();
            MessageBox.Show("已清除所有統計紀錄與成就進度。", "完成", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
