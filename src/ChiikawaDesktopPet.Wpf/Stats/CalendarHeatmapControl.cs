// src/ChiikawaDesktopPet.Wpf/Stats/CalendarHeatmapControl.cs
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ChiikawaDesktopPet.Core.Stats;
using Point = System.Windows.Point;
using Color = System.Windows.Media.Color;
using FontFamily = System.Windows.Media.FontFamily;
using Pen = System.Windows.Media.Pen;

namespace ChiikawaDesktopPet.Wpf.Stats;

/// <summary>
/// GitHub-style 16-week activity calendar heatmap drawn purely with WPF DrawingContext.
/// </summary>
public sealed class CalendarHeatmapControl : FrameworkElement
{
    private readonly record struct CellHit(Rect Bounds, DateOnly Date, DailySummaryRecord? Record);

    private static readonly Typeface LabelTypeface = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    private static readonly SolidColorBrush LabelBrush = CreateFrozenBrush(Color.FromRgb(0x8C, 0x77, 0x62));
    private static readonly Pen HoverPen = CreateFrozenPen(Color.FromRgb(0xC9, 0x5B, 0x2B), 1.6);
    private static readonly SolidColorBrush[] LevelBrushes =
    {
        CreateFrozenBrush(Color.FromRgb(0xF3, 0xEC, 0xE2)), // 0
        CreateFrozenBrush(Color.FromRgb(0xFF, 0xE6, 0xB8)), // 1
        CreateFrozenBrush(Color.FromRgb(0xFF, 0xC4, 0x7E)), // 2
        CreateFrozenBrush(Color.FromRgb(0xF2, 0x8F, 0x52)), // 3
        CreateFrozenBrush(Color.FromRgb(0xD9, 0x57, 0x3F))  // 4
    };

    private const int WeeksToShow = 16;
    private Dictionary<DateOnly, DailySummaryRecord> _byDate = new();
    private DateOnly _endDate = DateOnly.FromDateTime(DateTime.Today);
    private long _maxActiveSeconds = 1;
    private readonly List<CellHit> _cells = new();
    private int _hoveredIndex = -1;
    private readonly ToolTip _toolTip = new();

    public CalendarHeatmapControl()
    {
        MinHeight = 148;
        ToolTip = _toolTip;
        ToolTipService.SetInitialShowDelay(this, 80);
    }

    public void SetData(IReadOnlyList<DailySummaryRecord> summaries, DateOnly endDate)
    {
        _endDate = endDate;
        _byDate = summaries?.ToDictionary(s => s.Date) ?? new Dictionary<DateOnly, DailySummaryRecord>();
        _maxActiveSeconds = _byDate.Values.Count > 0
            ? Math.Max(60, _byDate.Values.Max(s => s.ActiveSeconds))
            : 3600;
        _hoveredIndex = -1;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        _cells.Clear();

        double width = ActualWidth;
        double height = ActualHeight;
        if (width <= 60 || height <= 60) return;

        double leftMargin = 26;
        double topMargin = 20;
        double gap = 3.5;

        double cellW = (width - leftMargin - (WeeksToShow - 1) * gap - 4) / WeeksToShow;
        double cellH = (height - topMargin - 6 * gap - 4) / 7.0;
        double cellSize = Math.Clamp(Math.Min(cellW, cellH), 10.0, 20.0);
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;

        // Align grid so the rightmost column ends on the Sunday of _endDate's week
        int endDow = ((int)_endDate.DayOfWeek + 6) % 7; // Mon=0..Sun=6
        DateOnly gridEndSunday = _endDate.AddDays(6 - endDow);
        DateOnly gridStartMonday = gridEndSunday.AddDays(-(WeeksToShow * 7 - 1));

        // Weekday labels
        string[] dayLabels = { "一", "", "三", "", "五", "", "日" };
        for (int row = 0; row < 7; row++)
        {
            if (string.IsNullOrEmpty(dayLabels[row])) continue;
            var ft = new FormattedText(dayLabels[row], CultureInfo.CurrentUICulture, System.Windows.FlowDirection.LeftToRight, LabelTypeface, 10, LabelBrush, dpi);
            double y = topMargin + row * (cellSize + gap) + (cellSize - ft.Height) / 2.0;
            dc.DrawText(ft, new Point(4, y));
        }

        int lastMonthLabeled = -1;
        for (int col = 0; col < WeeksToShow; col++)
        {
            DateOnly colStart = gridStartMonday.AddDays(col * 7);
            double x = leftMargin + col * (cellSize + gap);

            if (colStart.Month != lastMonthLabeled)
            {
                lastMonthLabeled = colStart.Month;
                var mft = new FormattedText($"{colStart.Month}月", CultureInfo.CurrentUICulture, System.Windows.FlowDirection.LeftToRight, LabelTypeface, 10, LabelBrush, dpi);
                dc.DrawText(mft, new Point(x, 2));
            }

            for (int row = 0; row < 7; row++)
            {
                DateOnly cellDate = colStart.AddDays(row);
                if (cellDate > _endDate) continue;

                double y = topMargin + row * (cellSize + gap);
                var rect = new Rect(x, y, cellSize, cellSize);
                _byDate.TryGetValue(cellDate, out var rec);

                int level = ComputeLevel(rec?.ActiveSeconds ?? 0, _maxActiveSeconds);
                int idx = _cells.Count;
                _cells.Add(new CellHit(rect, cellDate, rec));

                dc.DrawRoundedRectangle(LevelBrushes[level], idx == _hoveredIndex ? HoverPen : null, rect, 3, 3);
            }
        }
    }

    protected override void OnMouseMove(System.Windows.Input.MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Point pos = e.GetPosition(this);
        int found = -1;
        for (int i = 0; i < _cells.Count; i++)
        {
            if (_cells[i].Bounds.Contains(pos))
            {
                found = i;
                break;
            }
        }

        if (found != _hoveredIndex)
        {
            _hoveredIndex = found;
            if (found >= 0)
            {
                var c = _cells[found];
                string dur = ActivityReportBuilder.FormatDuration(c.Record?.ActiveSeconds ?? 0);
                long keys = c.Record?.KeyPresses ?? 0;
                long clicks = c.Record?.TotalClicks ?? 0;
                _toolTip.Content = $"{c.Date:yyyy/MM/dd}\n螢幕時間：{dur}\n敲擊：{keys:N0} 次 · 點擊：{clicks:N0} 次";
                _toolTip.IsOpen = true;
            }
            else
            {
                _toolTip.IsOpen = false;
            }
            InvalidateVisual();
        }
    }

    protected override void OnMouseLeave(System.Windows.Input.MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoveredIndex != -1)
        {
            _hoveredIndex = -1;
            _toolTip.IsOpen = false;
            InvalidateVisual();
        }
    }

    private static int ComputeLevel(long seconds, long maxSeconds)
    {
        if (seconds <= 0) return 0;
        double ratio = (double)seconds / Math.Max(1, maxSeconds);
        if (ratio < 0.25) return 1;
        if (ratio < 0.50) return 2;
        if (ratio < 0.75) return 3;
        return 4;
    }

    private static SolidColorBrush CreateFrozenBrush(Color color)
    {
        var b = new SolidColorBrush(color);
        b.Freeze();
        return b;
    }

    private static Pen CreateFrozenPen(Color color, double thickness)
    {
        var p = new Pen(CreateFrozenBrush(color), thickness);
        p.Freeze();
        return p;
    }
}
