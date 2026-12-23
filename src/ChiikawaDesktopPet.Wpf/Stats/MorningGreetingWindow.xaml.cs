// src/ChiikawaDesktopPet.Wpf/Stats/MorningGreetingWindow.xaml.cs
using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ChiikawaDesktopPet.Core.Stats;

namespace ChiikawaDesktopPet.Wpf.Stats;

public partial class MorningGreetingWindow : Window
{
    private static readonly TimeSpan AutoDismissDuration = TimeSpan.FromSeconds(10);

    private readonly Action _openReportCallback;
    private readonly DispatcherTimer _autoCloseTimer;
    private bool _isClosing;

    public MorningGreetingWindow(MorningGreetingSummary summary, Action openReportCallback)
    {
        ArgumentNullException.ThrowIfNull(summary);
        _openReportCallback = openReportCallback ?? throw new ArgumentNullException(nameof(openReportCallback));

        InitializeComponent();

        var icon = App.GetWindowIcon();
        if (icon != null)
        {
            Icon = icon;
        }

        BindSummary(summary);

        _autoCloseTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = AutoDismissDuration
        };
        _autoCloseTimer.Tick += (_, _) => FadeOutAndClose();

        Loaded += OnWindowLoaded;
    }

    private void BindSummary(MorningGreetingSummary summary)
    {
        GreetingTitleText.Text = summary.GreetingTitle;
        SubtitleText.Text = summary.Subtitle;
        PetMessageText.Text = summary.PetMessage;
        SpeakerLabelText.Text = $"{summary.PetSpeakerName} 陪你開始今天";

        if (summary.HasYesterdayData)
        {
            MetricsContainer.Visibility = Visibility.Visible;
            YesterdayActiveText.Text = ActivityReportBuilder.FormatDuration(summary.YesterdayActiveSeconds);
            YesterdayKeysText.Text = $"{summary.YesterdayKeyPresses:N0}";
            YesterdayClicksText.Text = $"{summary.YesterdayClicks:N0}";
        }
        else
        {
            MetricsContainer.Visibility = Visibility.Collapsed;
        }

        var avatar = TryLoadPetAvatar(summary.PetSpeakerId);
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
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260)));
        _autoCloseTimer.Start();
    }

    private void PositionBottomRight()
    {
        var workArea = SystemParameters.WorkArea;
        Left = Math.Max(workArea.Left + 12, workArea.Right - ActualWidth - 16);
        Top = Math.Max(workArea.Top + 12, workArea.Bottom - ActualHeight - 16);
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

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        FadeOutAndClose();
    }

    private void OnOpenReportClick(object sender, RoutedEventArgs e)
    {
        _autoCloseTimer.Stop();
        Close();
        _openReportCallback();
    }

    private void FadeOutAndClose()
    {
        if (_isClosing) return;
        _isClosing = true;
        _autoCloseTimer.Stop();

        var anim = new DoubleAnimation(Opacity, 0, TimeSpan.FromMilliseconds(220));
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
            // Fall back to emoji avatar
        }
        return null;
    }
}
