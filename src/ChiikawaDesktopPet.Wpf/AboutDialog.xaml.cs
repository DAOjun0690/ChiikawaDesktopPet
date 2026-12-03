// src/ChiikawaDesktopPet.Wpf/AboutDialog.xaml.cs
using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace ChiikawaDesktopPet.Wpf;

public partial class AboutDialog : Window
{
    private readonly AppVersionInfo _versionInfo;
    private readonly DispatcherTimer _feedbackTimer;

    public AboutDialog()
        : this(AppVersionInfo.Current)
    {
    }

    public AboutDialog(AppVersionInfo versionInfo)
    {
        InitializeComponent();
        _versionInfo = versionInfo ?? throw new ArgumentNullException(nameof(versionInfo));

        VersionValueText.Text = _versionInfo.FullDisplayVersion;
        PublishModeValueText.Text = _versionInfo.PublishModeDisplayName;
        RuntimeValueText.Text = _versionInfo.RuntimeVersion;

        LoadAppIcon();

        _feedbackTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.5) };
        _feedbackTimer.Tick += (_, _) =>
        {
            _feedbackTimer.Stop();
            FeedbackText.Visibility = Visibility.Collapsed;
        };

        Closed += (_, _) => _feedbackTimer.Stop();
    }

    private void LoadAppIcon()
    {
        try
        {
            string pngPath = Path.Combine(AppContext.BaseDirectory, "assets", "app_icon.png");
            if (!File.Exists(pngPath))
            {
                return;
            }

            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(pngPath, UriKind.Absolute);
            bitmap.EndInit();
            bitmap.Freeze();

            AppIconImage.Source = bitmap;
            AppIconImage.Visibility = Visibility.Visible;
        }
        catch (Exception ex)
        {
            CrashLogger.Log(ex, "AboutDialog.LoadAppIcon");
        }
    }

    private void OnCopyClicked(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(_versionInfo.FormatClipboardText());
            ShowFeedback("已複製版本資訊到剪貼簿！");
        }
        catch (Exception ex)
        {
            CrashLogger.Log(ex, "AboutDialog.OnCopyClicked");
            ShowFeedback("複製失敗，請稍後再試。", isError: true);
        }
    }

    private void OnGitHubClicked(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = AppVersionInfo.ReleasesUrl,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            CrashLogger.Log(ex, "AboutDialog.OnGitHubClicked");
            ShowFeedback("無法開啟瀏覽器，請手動前往 GitHub Releases。", isError: true);
        }
    }

    private void OnCloseClicked(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void ShowFeedback(string message, bool isError = false)
    {
        FeedbackText.Text = message;
        FeedbackText.Foreground = isError
            ? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xC6, 0x28, 0x28))
            : new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x2E, 0x7D, 0x32));
        FeedbackText.Visibility = Visibility.Visible;
        _feedbackTimer.Stop();
        _feedbackTimer.Start();
    }
}
