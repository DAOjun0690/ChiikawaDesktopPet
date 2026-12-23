// src/ChiikawaDesktopPet.Wpf/Stats/HourlyBarChartControl.cs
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
/// Pure WPF 24-hour activity bar chart with hover tooltips.
/// </summary>
public sealed class HourlyBarChartControl : FrameworkElement
{
    private readonly record struct BarHit(Rect HitBounds, HourlyActivityRecord Record);

    private static readonly Typeface LabelTypeface = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    private static readonly SolidColorBrush LabelBrush = CreateFrozenBrush(Color.FromRgb(0x8C, 0x77, 0x62));
    private static readonly SolidColorBrush BarBrush = CreateFrozenBrush(Color.FromRgb(0xF2, 0x99, 0x5A));
    private static readonly SolidColorBrush BarHoverBrush = CreateFrozenBrush(Color.FromRgb(0xD9, 0x5B, 0x38));
    private static readonly SolidColorBrush EmptyBarBrush = CreateFrozenBrush(Color.FromRgb(0xF2, 0xEA, 0xDF));
    private static readonly Pen GridPen = CreateFrozenPen(Color.FromRgb(0xEE, 0xE5, 0xD8), 1.0);

    private IReadOnlyList<HourlyActivityRecord> _records = Array.Empty<HourlyActivityRecord>();
    private readonly List<BarHit> _bars = new();
    private int _hoveredIndex = -1;
    private readonly ToolTip _toolTip = new();

    public HourlyBarChartControl()
    {
        MinHeight = 140;
        ToolTip = _toolTip;
        ToolTipService.SetInitialShowDelay(this, 60);
    }

    public void SetData(IReadOnlyList<HourlyActivityRecord> records)
    {
        _records = records ?? Array.Empty<HourlyActivityRecord>();
        _hoveredIndex = -1;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        _bars.Clear();

        double width = ActualWidth;
        double height = ActualHeight;
        if (width <= 40 || height <= 40 || _records.Count == 0) return;

        double topPad = 10;
        double bottomPad = 24;
        double chartH = Math.Max(20, height - topPad - bottomPad);
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;

        // Draw subtle horizontal guide lines
        dc.DrawLine(GridPen, new Point(0, topPad), new Point(width, topPad));
        dc.DrawLine(GridPen, new Point(0, topPad + chartH * 0.5), new Point(width, topPad + chartH * 0.5));
        dc.DrawLine(GridPen, new Point(0, topPad + chartH), new Point(width, topPad + chartH));

        long maxVal = Math.Max(1, _records.Max(r => r.ActiveSeconds));
        bool useClicksFallback = _records.All(r => r.ActiveSeconds == 0);
        if (useClicksFallback)
        {
            maxVal = Math.Max(1, _records.Max(r => r.KeyPresses + r.MouseClicks));
        }

        double slotW = width / 24.0;
        double barW = Math.Max(6.0, slotW * 0.62);

        for (int i = 0; i < Math.Min(24, _records.Count); i++)
        {
            var rec = _records[i];
            long val = useClicksFallback ? rec.KeyPresses + rec.MouseClicks : rec.ActiveSeconds;
            double ratio = (double)val / maxVal;
            double barH = val > 0 ? Math.Max(4.0, ratio * chartH) : 3.0;
            double x = i * slotW + (slotW - barW) / 2.0;
            double y = topPad + chartH - barH;

            var hitRect = new Rect(i * slotW, topPad, slotW, chartH);
            _bars.Add(new BarHit(hitRect, rec));

            Brush fill = val == 0
                ? EmptyBarBrush
                : (i == _hoveredIndex ? BarHoverBrush : BarBrush);

            dc.DrawRoundedRectangle(fill, null, new Rect(x, y, barW, barH), 3, 3);

            if (i % 4 == 0 || i == 23)
            {
                var ft = new FormattedText($"{i:00}", CultureInfo.CurrentUICulture, System.Windows.FlowDirection.LeftToRight, LabelTypeface, 10, LabelBrush, dpi);
                dc.DrawText(ft, new Point(i * slotW + (slotW - ft.Width) / 2.0, topPad + chartH + 4));
            }
        }
    }

    protected override void OnMouseMove(System.Windows.Input.MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Point pos = e.GetPosition(this);
        int found = -1;
        for (int i = 0; i < _bars.Count; i++)
        {
            if (_bars[i].HitBounds.Contains(pos))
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
                var r = _bars[found].Record;
                _toolTip.Content = $"{r.Hour:00}:00 - {r.Hour:00}:59\n螢幕時間：{ActivityReportBuilder.FormatDuration(r.ActiveSeconds)}\n敲擊：{r.KeyPresses:N0} 次 · 點擊：{r.MouseClicks:N0} 次";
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
