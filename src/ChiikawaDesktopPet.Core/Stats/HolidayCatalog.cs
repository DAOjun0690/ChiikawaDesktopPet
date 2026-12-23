// src/ChiikawaDesktopPet.Core/Stats/HolidayCatalog.cs
using System;
using System.Globalization;

namespace ChiikawaDesktopPet.Core.Stats;

public sealed record HolidayGreeting(
    string Id,
    string Name,
    string Emoji,
    string Message,
    string SpeakerId,
    string SpeakerName);

public static class HolidayCatalog
{
    private static readonly ChineseLunisolarCalendar LunarCalendar = new();

    public static HolidayGreeting? GetHoliday(DateOnly date)
    {
        // Solar holidays take clear, deterministic precedence when matching exact dates
        HolidayGreeting? solar = (date.Month, date.Day) switch
        {
            (1, 1) => new("new_year", "元旦", "🎉", "新年快樂！今年也和吉伊卡哇一起創造好多溫暖回憶吧！", "chiikawa", "吉伊卡哇"),
            (2, 14) => new("valentines", "情人節", "💝", "情人節快樂～記得對身邊的人，還有辛苦的自己說聲謝謝喔！", "hachiware", "小八貓"),
            (3, 14) => new("white_day", "白色情人節", "🍬", "白色情人節快樂！今天吃點甜甜的點心補充能量吧！", "chiikawa", "吉伊卡哇"),
            (4, 1) => new("april_fools", "愚人節", "🃏", "呀哈！烏薩奇沒有偷吃你的餅乾喔（大概吧）！", "usagi", "烏薩奇"),
            (10, 31) => new("halloween", "萬聖節", "🎃", "不給糖就搗蛋！小可愛們今天都戴上小披風囉！", "usagi", "烏薩奇"),
            (12, 24) => new("christmas_eve", "平安夜", "🎄", "平安夜快樂！願今晚溫暖又安心，早點休息喔！", "hachiware", "小八貓"),
            (12, 25) => new("christmas", "聖誕節", "🎅", "聖誕快樂！希望你的桌面和心情都閃閃發亮！", "chiikawa", "吉伊卡哇"),
            (12, 31) => new("new_year_eve", "跨年夜", "✨", "今年辛苦啦！倒數迎向新的一年吧！", "hachiware", "小八貓"),
            _ => null
        };
        if (solar != null) return solar;

        return TryGetLunarHoliday(date);
    }

    private static HolidayGreeting? TryGetLunarHoliday(DateOnly date)
    {
        DateTime dt = date.ToDateTime(TimeOnly.MinValue);
        if (dt < LunarCalendar.MinSupportedDateTime || dt >= LunarCalendar.MaxSupportedDateTime.AddDays(-2))
        {
            return null;
        }

        try
        {
            var (month, day, isLeap) = GetLunarMonthDay(dt);
            if (isLeap) return null;

            if (month == 1 && day == 1)
                return new("lunar_new_year", "農曆春節", "🧧", "新年快樂，恭喜發財！今天放慢腳步好好享受團圓吧！", "usagi", "烏薩奇");
            if (month == 1 && day == 15)
                return new("lantern_festival", "元宵節", "🏮", "元宵節快樂！來一碗熱騰騰的湯圓，圓圓滿滿！", "chiikawa", "吉伊卡哇");
            if (month == 5 && day == 5)
                return new("dragon_boat", "端午節", "🐉", "端午安康！吃粽子配一杯冰涼茶飲剛剛好！", "hachiware", "小八貓");
            if (month == 7 && day == 7)
                return new("qixi", "七夕", "🌌", "七夕快樂～抬頭看看夜空，願望說不定會實現喔！", "hachiware", "小八貓");
            if (month == 8 && day == 15)
                return new("mid_autumn", "中秋節", "🌕", "中秋節快樂！賞月吃月餅，記得休息一下放鬆眼睛喔！", "chiikawa", "吉伊卡哇");

            var (nextMonth, nextDay, nextIsLeap) = GetLunarMonthDay(dt.AddDays(1));
            if (!nextIsLeap && nextMonth == 1 && nextDay == 1)
            {
                return new("lunar_new_year_eve", "除夕", "🧨", "除夕快樂！這一年辛苦了，今晚好好圍爐吃頓飯吧！", "chiikawa", "吉伊卡哇");
            }
        }
        catch
        {
            // Date outside calendar bounds
        }

        return null;
    }

    private static (int Month, int Day, bool IsLeap) GetLunarMonthDay(DateTime dt)
    {
        int lunarYear = LunarCalendar.GetYear(dt);
        int rawMonth = LunarCalendar.GetMonth(dt);
        int day = LunarCalendar.GetDayOfMonth(dt);
        int leapMonth = LunarCalendar.GetLeapMonth(lunarYear);

        if (leapMonth > 0)
        {
            if (rawMonth == leapMonth)
            {
                return (rawMonth - 1, day, true);
            }
            if (rawMonth > leapMonth)
            {
                return (rawMonth - 1, day, false);
            }
        }

        return (rawMonth, day, false);
    }
}
