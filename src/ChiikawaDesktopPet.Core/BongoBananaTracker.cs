// src/ChiikawaDesktopPet.Core/BongoBananaTracker.cs
using System;
using System.Globalization;

namespace ChiikawaDesktopPet.Core;

public enum BananaGrowthStage
{
    Empty = 0,
    Sprout = 1,
    Small = 2,
    Medium = 3,
    Ripe = 4
}

public class BongoBananaTracker
{
    public const int VkControl = 0x11;
    public const int VkLControl = 0xA2;
    public const int VkRControl = 0xA3;
    public const int VkC = 0x43;
    public const int VkV = 0x56;

    private readonly Func<DateTimeOffset> _nowProvider;

    private bool _leftCtrlDown;
    private bool _rightCtrlDown;
    private bool _genericCtrlDown;
    private bool _cDown;
    private bool _vDown;
    private int _todayBananasEaten;
    private int _todayCopyPasteCount;

    public int Threshold { get; private set; }
    public int CurrentProgress { get; private set; }
    public int TotalCopyPasteCount { get; private set; }
    public int TotalBananasEaten { get; private set; }
    public string DailyBananasEatenDate { get; private set; }

    public int TodayBananasEaten
    {
        get
        {
            EnsureCurrentLocalDate();
            return _todayBananasEaten;
        }
    }

    public int TodayCopyPasteCount
    {
        get
        {
            EnsureCurrentLocalDate();
            return _todayCopyPasteCount;
        }
    }

    public bool IsCtrlDown => _leftCtrlDown || _rightCtrlDown || _genericCtrlDown;
    public bool IsRipe => CurrentProgress >= Threshold;

    public BananaGrowthStage Stage
    {
        get
        {
            if (CurrentProgress <= 0) return BananaGrowthStage.Empty;
            if (CurrentProgress >= Threshold) return BananaGrowthStage.Ripe;

            double ratio = (double)CurrentProgress / Threshold;
            if (ratio <= 1.0 / 3.0) return BananaGrowthStage.Sprout;
            if (ratio <= 2.0 / 3.0) return BananaGrowthStage.Small;
            return BananaGrowthStage.Medium;
        }
    }

    public BongoBananaTracker(
        int threshold = 20,
        int initialProgress = 0,
        int totalCopyPasteCount = 0,
        int totalBananasEaten = 0,
        int todayBananasEaten = 0,
        string? dailyBananasEatenDate = null,
        Func<DateTimeOffset>? nowProvider = null,
        int todayCopyPasteCount = 0)
    {
        _nowProvider = nowProvider ?? (static () => DateTimeOffset.Now);
        Threshold = Math.Max(1, threshold);
        CurrentProgress = Math.Clamp(initialProgress, 0, Threshold);
        TotalCopyPasteCount = Math.Max(0, totalCopyPasteCount);
        TotalBananasEaten = Math.Max(0, totalBananasEaten);

        string today = FormatLocalDate(_nowProvider());
        DailyBananasEatenDate = today;
        bool isSameDay = string.Equals(dailyBananasEatenDate, today, StringComparison.Ordinal);
        _todayBananasEaten = isSameDay ? Math.Max(0, todayBananasEaten) : 0;
        _todayCopyPasteCount = isSameDay ? Math.Max(0, todayCopyPasteCount) : 0;
    }

    public static BongoBananaTracker FromConfig(BongoConfig config, Func<DateTimeOffset>? nowProvider = null)
    {
        ArgumentNullException.ThrowIfNull(config);
        return new BongoBananaTracker(
            threshold: config.BananaThreshold,
            initialProgress: config.BananaCopyPasteProgress,
            totalCopyPasteCount: config.TotalCopyPasteCount,
            totalBananasEaten: config.TotalBananasEaten,
            todayBananasEaten: config.DailyBananasEatenCount,
            dailyBananasEatenDate: config.DailyBananasEatenDate,
            nowProvider: nowProvider,
            todayCopyPasteCount: config.DailyCopyPasteCount);
    }

    public static string FormatLocalDate(DateTimeOffset localTime) =>
        localTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>
    /// Checks whether the user's local calendar date has changed since the last recorded date.
    /// If it has rolled over, resets TodayBananasEaten and TodayCopyPasteCount to 0 and returns true.
    /// </summary>
    public bool EnsureCurrentLocalDate() => EnsureCurrentLocalDate(_nowProvider());

    private bool EnsureCurrentLocalDate(DateTimeOffset now)
    {
        string today = FormatLocalDate(now);
        if (!string.Equals(DailyBananasEatenDate, today, StringComparison.Ordinal))
        {
            DailyBananasEatenDate = today;
            _todayBananasEaten = 0;
            _todayCopyPasteCount = 0;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Processes a key-down event. Returns true if a new (non-repeated) Ctrl+C or Ctrl+V was detected.
    /// </summary>
    public bool OnKeyDown(int vkCode)
    {
        switch (vkCode)
        {
            case VkLControl:
                _leftCtrlDown = true;
                return false;
            case VkRControl:
                _rightCtrlDown = true;
                return false;
            case VkControl:
                _genericCtrlDown = true;
                return false;
            case VkC:
                if (_cDown) return false;
                _cDown = true;
                if (IsCtrlDown)
                {
                    RecordCopyPaste();
                    return true;
                }
                return false;
            case VkV:
                if (_vDown) return false;
                _vDown = true;
                if (IsCtrlDown)
                {
                    RecordCopyPaste();
                    return true;
                }
                return false;
            default:
                return false;
        }
    }

    /// <summary>
    /// Processes a key-up event to release modifier and key-repeat latches.
    /// </summary>
    public void OnKeyUp(int vkCode)
    {
        switch (vkCode)
        {
            case VkLControl:
                _leftCtrlDown = false;
                break;
            case VkRControl:
                _rightCtrlDown = false;
                break;
            case VkControl:
                _genericCtrlDown = false;
                break;
            case VkC:
                _cDown = false;
                break;
            case VkV:
                _vDown = false;
                break;
        }
    }

    public void ResetKeyState()
    {
        _leftCtrlDown = false;
        _rightCtrlDown = false;
        _genericCtrlDown = false;
        _cDown = false;
        _vDown = false;
    }

    public void RecordCopyPaste()
    {
        EnsureCurrentLocalDate();
        TotalCopyPasteCount++;
        _todayCopyPasteCount++;
        if (CurrentProgress < Threshold)
        {
            CurrentProgress++;
        }
    }

    /// <summary>
    /// Harvests the ripe banana, resetting tree progress to 0 and incrementing both TotalBananasEaten and TodayBananasEaten.
    /// Returns false if the banana is not yet ripe.
    /// </summary>
    public bool TryHarvest() => TryHarvest(out _);

    /// <summary>
    /// Harvests the ripe banana and outputs the local timestamp when it was eaten.
    /// </summary>
    public bool TryHarvest(out DateTimeOffset harvestedAt)
    {
        if (!IsRipe)
        {
            harvestedAt = default;
            return false;
        }

        harvestedAt = _nowProvider();
        EnsureCurrentLocalDate(harvestedAt);
        CurrentProgress = 0;
        TotalBananasEaten++;
        _todayBananasEaten++;
        return true;
    }

    public BananaEatLogEntry CreateEatLogEntry(DateTimeOffset harvestedAt, string? skinKey)
    {
        return new BananaEatLogEntry
        {
            Timestamp = harvestedAt.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture),
            Date = FormatLocalDate(harvestedAt),
            TodayCount = _todayBananasEaten,
            TotalCount = TotalBananasEaten,
            TotalCopyPaste = TotalCopyPasteCount,
            Skin = skinKey ?? string.Empty
        };
    }

    public void SyncToConfig(BongoConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        EnsureCurrentLocalDate();
        config.BananaThreshold = Threshold;
        config.BananaCopyPasteProgress = CurrentProgress;
        config.TotalCopyPasteCount = TotalCopyPasteCount;
        config.TotalBananasEaten = TotalBananasEaten;
        config.DailyBananasEatenDate = DailyBananasEatenDate;
        config.DailyBananasEatenCount = _todayBananasEaten;
        config.DailyCopyPasteCount = _todayCopyPasteCount;
    }

    public string FormatTooltip(bool canEat, string? skinKey = null)
    {
        int todayCopyPaste = TodayCopyPasteCount;
        int todayEaten = TodayBananasEaten;
        bool isUsagi = string.Equals(skinKey, "usagi", StringComparison.OrdinalIgnoreCase);

        string header = isUsagi
            ? (IsRipe
                ? (canEat
                    ? "🥟 披薩饅頭湧出來了！（左鍵點擊餵烏薩奇吃）"
                    : "🥟 披薩饅頭湧出來了！（切換至烏薩奇造型即可點擊享用）")
                : "⛲ 湧泉")
            : (IsRipe
                ? (canEat
                    ? "🍌 香蕉熟成了！（左鍵點擊餵猴子吃）"
                    : "🍌 香蕉熟成了！（切換至猴子造型即可點擊享用）")
                : "🌴 香蕉樹");

        string unit = isUsagi ? "顆" : "根";

        return $"{header}\nCtrl+C / Ctrl+V：{CurrentProgress} / {Threshold}\n今日複製貼上：{todayCopyPaste} 次｜累計複製貼上：{TotalCopyPasteCount} 次\n今日吃掉：{todayEaten} {unit}｜累計吃掉：{TotalBananasEaten} {unit}";
    }
}
