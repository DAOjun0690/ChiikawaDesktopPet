// src/ChiikawaDesktopPet.Core/AppSettings.cs
namespace ChiikawaDesktopPet.Core;

public class AppSettings
{
    public bool SoftwareRendering { get; set; } = false;
    public bool ConfineToCurrentMonitor { get; set; } = true;
    public bool EnableWindowsNotifications { get; set; } = false;
    public bool AutoSaveProfile { get; set; } = true;
    public bool LaunchOnWindowsStartup { get; set; } = false;
    public BongoConfig Bongo { get; set; } = new();
    public ActivityStatsSettings ActivityStats { get; set; } = new();
}
