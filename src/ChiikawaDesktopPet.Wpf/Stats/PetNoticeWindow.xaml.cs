// src/ChiikawaDesktopPet.Wpf/Stats/PetNoticeWindow.xaml.cs
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ChiikawaDesktopPet.Core.Stats;
using Brushes = System.Windows.Media.Brushes;
using Button = System.Windows.Controls.Button;
using Color = System.Windows.Media.Color;

namespace ChiikawaDesktopPet.Wpf.Stats;

/// <summary>
/// Unified non-focus-stealing bottom-right toast window for health reminders,
/// unlocked achievements, and evening wrap-up cards.
/// </summary>
public partial class PetNoticeWindow : Window
{
    private readonly DispatcherTimer _autoCloseTimer;
    private readonly double _verticalOffset;
    private bool _isClosing;

    public PetNoticeWindow(TimeSpan autoDismissDuration, double verticalOffset = 0)
    {
        _verticalOffset = Math.Max(0, verticalOffset);
        InitializeComponent();

        var icon = App.GetWindowIcon();
        if (icon != null)
        {
            Icon = icon;
        }

        _autoCloseTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = autoDismissDuration
        };
        _autoCloseTimer.Tick += (_, _) => FadeOutAndClose();

        Loaded += OnWindowLoaded;
    }

    public static PetNoticeWindow CreateForReminder(
        ReminderNotification reminder,
        Action onSnooze,
        Action onDismissToday,
        double verticalOffset = 0)
    {
        ArgumentNullException.ThrowIfNull(reminder);
        var win = new PetNoticeWindow(TimeSpan.FromSeconds(14), verticalOffset);
        win.BadgeLabelText.Text = "健康提醒";
        win.BadgeLabelText.Visibility = Visibility.Visible;
        win.TitleText.Text = reminder.Title;
        win.MessageText.Text = reminder.Message;
        win.SpeakerText.Text = $"{reminder.PetSpeakerName} 關心你";
        win.ApplyAvatar(reminder.PetSpeakerId, fallbackEmoji: "🌿");

        if (reminder.CanDismissToday)
        {
            win.AddSecondaryButton("今日略過", () =>
            {
                onDismissToday?.Invoke();
                win.CloseImmediately();
            });
        }

        if (reminder.CanSnooze)
        {
            win.AddSecondaryButton("延後 15 分", () =>
            {
                onSnooze?.Invoke();
                win.CloseImmediately();
            });
        }

        win.AddPrimaryButton("知道了", win.FadeOutAndClose);
        return win;
    }

    public static PetNoticeWindow CreateForAchievement(
        AchievementDefinition achievement,
        Action onOpenAchievementsTab,
        double verticalOffset = 0)
    {
        ArgumentNullException.ThrowIfNull(achievement);
        var win = new PetNoticeWindow(TimeSpan.FromSeconds(9), verticalOffset);

        // Warm golden highlight theme for unlocked milestones
        win.CardBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(0xEB, 0xC1, 0x5E));
        win.GradientTop.Color = Color.FromRgb(0xFF, 0xFD, 0xF0);
        win.GradientBottom.Color = Color.FromRgb(0xFF, 0xF1, 0xCC);
        win.AvatarBorder.Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xEE, 0xB8));
        win.AvatarBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xB3, 0x41));

        win.BadgeLabelText.Text = $"{achievement.BadgeEmoji} 成就解鎖！";
        win.BadgeLabelText.Foreground = new SolidColorBrush(Color.FromRgb(0xB3, 0x74, 0x0B));
        win.BadgeLabelText.Visibility = Visibility.Visible;
        win.TitleText.Text = achievement.Title;
        win.SubtitleText.Text = achievement.Description;
        win.SubtitleText.Visibility = Visibility.Visible;
        win.MessageText.Text = achievement.UnlockMessage;
        win.SpeakerText.Text = $"{achievement.SpeakerName} 恭喜你";
        win.ApplyAvatar(achievement.SpeakerId, fallbackEmoji: achievement.BadgeEmoji);

        win.AddPrimaryButton("查看成就", () =>
        {
            win.CloseImmediately();
            onOpenAchievementsTab?.Invoke();
        });
        return win;
    }

    public static PetNoticeWindow CreateForEveningWrapUp(
        EveningWrapUpSummary summary,
        Action onOpenReportTab,
        double verticalOffset = 0)
    {
        ArgumentNullException.ThrowIfNull(summary);
        var win = new PetNoticeWindow(TimeSpan.FromSeconds(12), verticalOffset);

        win.CardBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(0xD8, 0xC7, 0xEB));
        win.GradientTop.Color = Color.FromRgb(0xFC, 0xFA, 0xFF);
        win.GradientBottom.Color = Color.FromRgb(0xF2, 0xEC, 0xFA);
        win.BadgeLabelText.Text = "🌙 收工小卡";
        win.BadgeLabelText.Foreground = new SolidColorBrush(Color.FromRgb(0x6D, 0x4B, 0x99));
        win.BadgeLabelText.Visibility = Visibility.Visible;

        win.TitleText.Text = summary.Title;
        win.SubtitleText.Text = summary.Subtitle;
        win.SubtitleText.Visibility = Visibility.Visible;

        if (summary.Holiday != null)
        {
            win.HolidayBanner.Visibility = Visibility.Visible;
            win.HolidayBannerText.Text = $"{summary.Holiday.Emoji} {summary.Holiday.Message}";
        }

        win.MetricsContainer.Visibility = Visibility.Visible;
        win.Metric1Value.Text = ActivityReportBuilder.FormatDuration(summary.TodayActiveSeconds);
        win.Metric2Value.Text = $"{summary.TodayKeyPresses:N0}";
        win.Metric3Value.Text = $"{summary.CurrentStreakDays} 天";

        win.MessageText.Text = summary.PetMessage;
        win.SpeakerText.Text = $"{summary.PetSpeakerName} 陪你收工";
        win.ApplyAvatar(summary.PetSpeakerId, fallbackEmoji: "🌙");

        win.AddPrimaryButton("查看日報", () =>
        {
            win.CloseImmediately();
            onOpenReportTab?.Invoke();
        });
        return win;
    }

    private void AddPrimaryButton(string text, Action onClick)
    {
        var btn = new Button
        {
            Content = text,
            Padding = new Thickness(12, 5, 12, 5),
            Margin = new Thickness(6, 0, 0, 0),
            FontSize = 11.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White,
            Background = new SolidColorBrush(Color.FromRgb(0xE6, 0x7E, 0x45)),
            BorderThickness = new Thickness(0),
            Cursor = System.Windows.Input.Cursors.Hand,
            Template = BuildRoundedButtonTemplate()
        };
        btn.Click += (_, _) => onClick();
        ButtonsPanel.Children.Add(btn);
    }

    private void AddSecondaryButton(string text, Action onClick)
    {
        var btn = new Button
        {
            Content = text,
            Padding = new Thickness(9, 5, 9, 5),
            Margin = new Thickness(6, 0, 0, 0),
            FontSize = 11.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(0x8C, 0x62, 0x42)),
            Background = new SolidColorBrush(Color.FromRgb(0xF7, 0xEC, 0xDF)),
            BorderThickness = new Thickness(0),
            Cursor = System.Windows.Input.Cursors.Hand,
            Template = BuildRoundedButtonTemplate()
        };
        btn.Click += (_, _) => onClick();
        ButtonsPanel.Children.Add(btn);
    }

    private static ControlTemplate BuildRoundedButtonTemplate()
    {
        var borderFactory = new FrameworkElementFactory(typeof(Border));
        borderFactory.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background")
        {
            RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)
        });
        borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
        borderFactory.SetBinding(Border.PaddingProperty, new System.Windows.Data.Binding("Padding")
        {
            RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)
        });

        var presenterFactory = new FrameworkElementFactory(typeof(ContentPresenter));
        presenterFactory.SetValue(HorizontalAlignmentProperty, System.Windows.HorizontalAlignment.Center);
        presenterFactory.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
        borderFactory.AppendChild(presenterFactory);

        return new ControlTemplate(typeof(Button)) { VisualTree = borderFactory };
    }

    private void ApplyAvatar(string characterId, string fallbackEmoji)
    {
        AvatarFallbackText.Text = fallbackEmoji;
        var avatar = TryLoadPetAvatar(characterId);
        if (avatar != null)
        {
            AvatarImage.Source = avatar;
            AvatarImage.Visibility = Visibility.Visible;
            AvatarFallbackText.Visibility = Visibility.Collapsed;
        }
    }

    private void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        PositionBottomRight();
        Opacity = 0;
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(240)));
        _autoCloseTimer.Start();
    }

    private void PositionBottomRight()
    {
        var workArea = SystemParameters.WorkArea;
        Left = Math.Max(workArea.Left + 12, workArea.Right - ActualWidth - 16);
        Top = Math.Max(workArea.Top + 12, workArea.Bottom - ActualHeight - 16 - _verticalOffset);
    }

    private void OnCardMouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        _autoCloseTimer.Stop();
    }

    private void OnCardMouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_isClosing)
        {
            _autoCloseTimer.Start();
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => FadeOutAndClose();

    private void CloseImmediately()
    {
        if (_isClosing) return;
        _isClosing = true;
        _autoCloseTimer.Stop();
        try { Close(); } catch { }
    }

    private void FadeOutAndClose()
    {
        if (_isClosing) return;
        _isClosing = true;
        _autoCloseTimer.Stop();

        var anim = new DoubleAnimation(Opacity, 0, TimeSpan.FromMilliseconds(200));
        anim.Completed += (_, _) =>
        {
            try { Close(); } catch { }
        };
        BeginAnimation(OpacityProperty, anim);
    }

    protected override void OnClosed(EventArgs e)
    {
        _autoCloseTimer.Stop();
        base.OnClosed(e);
    }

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
                bmp.DecodePixelWidth = 96;
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
        }
        catch
        {
            // Fall back to emoji
        }
        return null;
    }
}
