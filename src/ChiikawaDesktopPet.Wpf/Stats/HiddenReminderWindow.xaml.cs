// src/ChiikawaDesktopPet.Wpf/Stats/HiddenReminderWindow.xaml.cs
using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ChiikawaDesktopPet.Core.Stats;

namespace ChiikawaDesktopPet.Wpf.Stats;

/// <summary>
/// Gentle Echo-style bottom-right toast reminding the user during daytime that pets are still hidden via Boss Key.
/// Never steals keyboard focus and never un-hides automatically unless the user clicks "解除封印".
/// </summary>
public partial class HiddenReminderWindow : Window
{
    private static readonly TimeSpan AutoDismissDuration = TimeSpan.FromSeconds(10);

    private readonly Action _unhideCallback;
    private readonly DispatcherTimer _autoCloseTimer;
    private bool _isClosing;

    public HiddenReminderWindow(TimeSpan hiddenDuration, Action unhideCallback)
    {
        _unhideCallback = unhideCallback ?? throw new ArgumentNullException(nameof(unhideCallback));

        InitializeComponent();

        var icon = App.GetWindowIcon();
        if (icon != null)
        {
            Icon = icon;
        }

        DurationText.Text = $"已一鍵隱藏 {HiddenReminderPolicy.FormatHiddenDuration(hiddenDuration)} · 統計暫停中";

        var avatar = TryLoadPetAvatar("hachiware");
        if (avatar != null)
        {
            AvatarImage.Source = avatar;
            AvatarImage.Visibility = Visibility.Visible;
            AvatarFallbackText.Visibility = Visibility.Collapsed;
        }

        _autoCloseTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = AutoDismissDuration
        };
        _autoCloseTimer.Tick += (_, _) => FadeOutAndClose();

        Loaded += OnWindowLoaded;
    }

    private void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        var workArea = SystemParameters.WorkArea;
        Left = Math.Max(workArea.Left + 12, workArea.Right - ActualWidth - 16);
        Top = Math.Max(workArea.Top + 12, workArea.Bottom - ActualHeight - 16);

        Opacity = 0;
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260)));
        _autoCloseTimer.Start();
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

    private void OnKeepHiddenClick(object sender, RoutedEventArgs e)
    {
        FadeOutAndClose();
    }

    private void OnUnhideClick(object sender, RoutedEventArgs e)
    {
        _autoCloseTimer.Stop();
        Close();
        _unhideCallback();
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
