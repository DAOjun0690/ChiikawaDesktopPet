// src/ChiikawaDesktopPet.Core/PetProfile.cs
using System.Collections.Generic;

namespace ChiikawaDesktopPet.Core;

public class CharacterProfileItem
{
    public string CharacterName { get; set; } = string.Empty;
    public string? DialogueText { get; set; }
    public string? DialogueAlignment { get; set; } = "Center";
    public double DialogueFontSize { get; set; } = 13.0;
    public bool AlwaysShowBubble { get; set; } = false;
    public double ScaleRatio { get; set; } = 1.0;
    public string? DefaultAnimation { get; set; }
    public bool RandomAnimationsEnabled { get; set; } = true;
    public bool JumpEnabled { get; set; } = true;
    public bool WalkEnabled { get; set; } = true;
    public double Opacity { get; set; } = 1.0;
    public bool SyncBubbleOpacity { get; set; } = true;
    public bool ClickThrough { get; set; } = false;
    public double DialogueImageMaxWidth { get; set; } = 260.0;
    public double DialogueImageMaxHeight { get; set; } = 200.0;
    public double? PositionX { get; set; }
    public string? MonitorDeviceName { get; set; }
    public double? MonitorRelativeX { get; set; }
}

public class BongoProfileState
{
    public bool IsEnabled { get; set; } = true;
    public string SkinKey { get; set; } = "chiikawa";
    public double PositionX { get; set; } = -1;
    public double PositionY { get; set; } = -1;
    public double Scale { get; set; } = 1.0;
    public bool IsLocked { get; set; } = false;
    public bool ClickThrough { get; set; } = false;
    public string? DialogueText { get; set; }
    public string? DialogueAlignment { get; set; } = "Center";
    public double DialogueFontSize { get; set; } = 13.0;
    public bool AlwaysShowBubble { get; set; } = false;
    public double DialogueImageMaxWidth { get; set; } = 260.0;
    public double DialogueImageMaxHeight { get; set; } = 200.0;
}

public class PetProfile
{
    public int Version { get; set; } = 1;
    public List<CharacterProfileItem> Characters { get; set; } = [];
    public BongoProfileState? BongoState { get; set; }
}
