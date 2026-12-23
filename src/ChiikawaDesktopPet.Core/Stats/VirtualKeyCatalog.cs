// src/ChiikawaDesktopPet.Core/Stats/VirtualKeyCatalog.cs
using System;
using System.Collections.Frozen;
using System.Collections.Generic;

namespace ChiikawaDesktopPet.Core.Stats;

public sealed record KeyboardLayoutKey(int VkCode, string Label, double WidthUnits = 1.0, bool IsSpacer = false);

public static class VirtualKeyCatalog
{
    public const int VkBack = 0x08;
    public const int VkTab = 0x09;
    public const int VkReturn = 0x0D;
    public const int VkShift = 0x10;
    public const int VkControl = 0x11;
    public const int VkMenu = 0x12; // Alt
    public const int VkCapital = 0x14;
    public const int VkEscape = 0x1B;
    public const int VkSpace = 0x20;
    public const int VkPrior = 0x21; // PageUp
    public const int VkNext = 0x22;  // PageDown
    public const int VkEnd = 0x23;
    public const int VkHome = 0x24;
    public const int VkLeft = 0x25;
    public const int VkUp = 0x26;
    public const int VkRight = 0x27;
    public const int VkDown = 0x28;
    public const int VkInsert = 0x2D;
    public const int VkDelete = 0x2E;
    public const int VkLWin = 0x5B;
    public const int VkRWin = 0x5C;
    public const int VkLShift = 0xA0;
    public const int VkRShift = 0xA1;
    public const int VkLControl = 0xA2;
    public const int VkRControl = 0xA3;
    public const int VkLMenu = 0xA4;
    public const int VkRMenu = 0xA5;

    private static readonly FrozenDictionary<int, string> KeyLabels = BuildKeyLabels().ToFrozenDictionary();

    private static Dictionary<int, string> BuildKeyLabels()
    {
        var map = new Dictionary<int, string>
        {
            [VkBack] = "Backspace",
            [VkTab] = "Tab",
            [VkReturn] = "Enter",
            [VkShift] = "Shift",
            [VkControl] = "Ctrl",
            [VkMenu] = "Alt",
            [VkCapital] = "Caps",
            [VkEscape] = "Esc",
            [VkSpace] = "Space",
            [VkPrior] = "PgUp",
            [VkNext] = "PgDn",
            [VkEnd] = "End",
            [VkHome] = "Home",
            [VkLeft] = "←",
            [VkUp] = "↑",
            [VkRight] = "→",
            [VkDown] = "↓",
            [VkInsert] = "Ins",
            [VkDelete] = "Del",
            [VkLWin] = "Win",
            [VkRWin] = "RWin",
            [VkLShift] = "LShift",
            [VkRShift] = "RShift",
            [VkLControl] = "LCtrl",
            [VkRControl] = "RCtrl",
            [VkLMenu] = "LAlt",
            [VkRMenu] = "RAlt",
            [0xBA] = ";",
            [0xBB] = "=",
            [0xBC] = ",",
            [0xBD] = "-",
            [0xBE] = ".",
            [0xBF] = "/",
            [0xC0] = "`",
            [0xDB] = "[",
            [0xDC] = "\\",
            [0xDD] = "]",
            [0xDE] = "'"
        };

        for (int vk = 0x30; vk <= 0x39; vk++)
        {
            map[vk] = ((char)vk).ToString();
        }
        for (int vk = 0x41; vk <= 0x5A; vk++)
        {
            map[vk] = ((char)vk).ToString();
        }
        for (int i = 0; i < 12; i++)
        {
            map[0x70 + i] = $"F{i + 1}";
        }
        for (int i = 0; i <= 9; i++)
        {
            map[0x60 + i] = $"Num{i}";
        }
        map[0x6A] = "Num*";
        map[0x6B] = "Num+";
        map[0x6D] = "Num-";
        map[0x6E] = "Num.";
        map[0x6F] = "Num/";
        return map;
    }

    public static string GetLabel(int vkCode)
    {
        return KeyLabels.TryGetValue(vkCode, out string? label) ? label : $"VK_{vkCode:X2}";
    }

    public static bool IsCtrlKey(int vkCode) => vkCode is VkControl or VkLControl or VkRControl;
    public static bool IsAltKey(int vkCode) => vkCode is VkMenu or VkLMenu or VkRMenu;
    public static bool IsShiftKey(int vkCode) => vkCode is VkShift or VkLShift or VkRShift;
    public static bool IsWinKey(int vkCode) => vkCode is VkLWin or VkRWin;

    public static bool IsModifierKey(int vkCode) =>
        IsCtrlKey(vkCode) || IsAltKey(vkCode) || IsShiftKey(vkCode) || IsWinKey(vkCode);

    /// <summary>
    /// Normalizes a shortcut combo. Only records true shortcut combinations
    /// (requiring Ctrl, Alt, or Win) so normal uppercase typing (Shift + letter) is excluded.
    /// </summary>
    public static string? TryBuildShortcutCombo(bool ctrl, bool alt, bool shift, bool win, int vkCode)
    {
        if (IsModifierKey(vkCode)) return null;
        if (!ctrl && !alt && !win) return null;

        var parts = new List<string>(5);
        if (ctrl) parts.Add("Ctrl");
        if (alt) parts.Add("Alt");
        if (shift) parts.Add("Shift");
        if (win) parts.Add("Win");
        parts.Add(GetLabel(vkCode));
        return string.Join("+", parts);
    }

    /// <summary>
    /// Standard ANSI TKL-inspired 6-row keyboard layout for heatmap visualization.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<KeyboardLayoutKey>> AnsiRows { get; } = new KeyboardLayoutKey[][]
    {
        // Row 0: Function row
        new[]
        {
            new KeyboardLayoutKey(VkEscape, "Esc", 1.2),
            new KeyboardLayoutKey(0, "", 0.5, IsSpacer: true),
            new KeyboardLayoutKey(0x70, "F1"),
            new KeyboardLayoutKey(0x71, "F2"),
            new KeyboardLayoutKey(0x72, "F3"),
            new KeyboardLayoutKey(0x73, "F4"),
            new KeyboardLayoutKey(0, "", 0.35, IsSpacer: true),
            new KeyboardLayoutKey(0x74, "F5"),
            new KeyboardLayoutKey(0x75, "F6"),
            new KeyboardLayoutKey(0x76, "F7"),
            new KeyboardLayoutKey(0x77, "F8"),
            new KeyboardLayoutKey(0, "", 0.35, IsSpacer: true),
            new KeyboardLayoutKey(0x78, "F9"),
            new KeyboardLayoutKey(0x79, "F10"),
            new KeyboardLayoutKey(0x7A, "F11"),
            new KeyboardLayoutKey(0x7B, "F12"),
            new KeyboardLayoutKey(0, "", 0.4, IsSpacer: true),
            new KeyboardLayoutKey(VkDelete, "Del", 1.2)
        },
        // Row 1: Number row
        new[]
        {
            new KeyboardLayoutKey(0xC0, "`"),
            new KeyboardLayoutKey(0x31, "1"),
            new KeyboardLayoutKey(0x32, "2"),
            new KeyboardLayoutKey(0x33, "3"),
            new KeyboardLayoutKey(0x34, "4"),
            new KeyboardLayoutKey(0x35, "5"),
            new KeyboardLayoutKey(0x36, "6"),
            new KeyboardLayoutKey(0x37, "7"),
            new KeyboardLayoutKey(0x38, "8"),
            new KeyboardLayoutKey(0x39, "9"),
            new KeyboardLayoutKey(0x30, "0"),
            new KeyboardLayoutKey(0xBD, "-"),
            new KeyboardLayoutKey(0xBB, "="),
            new KeyboardLayoutKey(VkBack, "Bksp", 2.0),
            new KeyboardLayoutKey(0, "", 0.4, IsSpacer: true),
            new KeyboardLayoutKey(VkHome, "Home", 1.2)
        },
        // Row 2: QWERTY row
        new[]
        {
            new KeyboardLayoutKey(VkTab, "Tab", 1.5),
            new KeyboardLayoutKey(0x51, "Q"),
            new KeyboardLayoutKey(0x57, "W"),
            new KeyboardLayoutKey(0x45, "E"),
            new KeyboardLayoutKey(0x52, "R"),
            new KeyboardLayoutKey(0x54, "T"),
            new KeyboardLayoutKey(0x59, "Y"),
            new KeyboardLayoutKey(0x55, "U"),
            new KeyboardLayoutKey(0x49, "I"),
            new KeyboardLayoutKey(0x4F, "O"),
            new KeyboardLayoutKey(0x50, "P"),
            new KeyboardLayoutKey(0xDB, "["),
            new KeyboardLayoutKey(0xDD, "]"),
            new KeyboardLayoutKey(0xDC, "\\", 1.5),
            new KeyboardLayoutKey(0, "", 0.4, IsSpacer: true),
            new KeyboardLayoutKey(VkPrior, "PgUp", 1.2)
        },
        // Row 3: ASDF row
        new[]
        {
            new KeyboardLayoutKey(VkCapital, "Caps", 1.8),
            new KeyboardLayoutKey(0x41, "A"),
            new KeyboardLayoutKey(0x53, "S"),
            new KeyboardLayoutKey(0x44, "D"),
            new KeyboardLayoutKey(0x46, "F"),
            new KeyboardLayoutKey(0x47, "G"),
            new KeyboardLayoutKey(0x48, "H"),
            new KeyboardLayoutKey(0x4A, "J"),
            new KeyboardLayoutKey(0x4B, "K"),
            new KeyboardLayoutKey(0x4C, "L"),
            new KeyboardLayoutKey(0xBA, ";"),
            new KeyboardLayoutKey(0xDE, "'"),
            new KeyboardLayoutKey(VkReturn, "Enter", 2.2),
            new KeyboardLayoutKey(0, "", 0.4, IsSpacer: true),
            new KeyboardLayoutKey(VkNext, "PgDn", 1.2)
        },
        // Row 4: ZXCV row
        new[]
        {
            new KeyboardLayoutKey(VkLShift, "Shift", 2.3),
            new KeyboardLayoutKey(0x5A, "Z"),
            new KeyboardLayoutKey(0x58, "X"),
            new KeyboardLayoutKey(0x43, "C"),
            new KeyboardLayoutKey(0x56, "V"),
            new KeyboardLayoutKey(0x42, "B"),
            new KeyboardLayoutKey(0x4E, "N"),
            new KeyboardLayoutKey(0x4D, "M"),
            new KeyboardLayoutKey(0xBC, ","),
            new KeyboardLayoutKey(0xBE, "."),
            new KeyboardLayoutKey(0xBF, "/"),
            new KeyboardLayoutKey(VkRShift, "RShift", 1.7),
            new KeyboardLayoutKey(0, "", 0.4, IsSpacer: true),
            new KeyboardLayoutKey(VkUp, "↑", 1.0),
            new KeyboardLayoutKey(0, "", 0.2, IsSpacer: true),
            new KeyboardLayoutKey(VkEnd, "End", 1.0)
        },
        // Row 5: Bottom row
        new[]
        {
            new KeyboardLayoutKey(VkLControl, "Ctrl", 1.4),
            new KeyboardLayoutKey(VkLWin, "Win", 1.2),
            new KeyboardLayoutKey(VkLMenu, "Alt", 1.2),
            new KeyboardLayoutKey(VkSpace, "Space", 6.2),
            new KeyboardLayoutKey(VkRMenu, "RAlt", 1.2),
            new KeyboardLayoutKey(VkRControl, "RCtrl", 1.4),
            new KeyboardLayoutKey(0, "", 0.4, IsSpacer: true),
            new KeyboardLayoutKey(VkLeft, "←", 1.0),
            new KeyboardLayoutKey(VkDown, "↓", 1.0),
            new KeyboardLayoutKey(VkRight, "→", 1.0)
        }
    };
}
