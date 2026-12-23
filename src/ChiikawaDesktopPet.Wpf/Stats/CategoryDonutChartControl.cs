// src/ChiikawaDesktopPet.Wpf/Stats/CategoryDonutChartControl.cs
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using ChiikawaDesktopPet.Core.Stats;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using FlowDirection = System.Windows.FlowDirection;
using FontFamily = System.Windows.Media.FontFamily;
using Pen = System.Windows.Media.Pen;
using Point = System.Windows.Point;
using Size = System.Windows.Size;

namespace ChiikawaDesktopPet.Wpf.Stats;

/// <summary>
/// Pure WPF custom-drawn donut chart displaying app usage share by category with inline legend.
/// </summary>
public sealed class CategoryDonutChartControl : FrameworkElement
{
    private static readonly SolidColorBrush EmptyRingBrush = CreateFrozenBrush(0xF2, 0xEA, 0xE0);
    private static readonly SolidColorBrush PrimaryTextBrush = CreateFrozenBrush(0x4A, 0x35, 0x25);
    private static readonly SolidColorBrush MutedTextBrush = CreateFrozenBrush(0x7D, 0x68, 0x54);
    private static readonly Typeface NormalFace = new(new FontFamily("Segoe UI, Microsoft JhengHei UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    private static readonly Typeface BoldFace = new(new FontFamily("Segoe UI, Microsoft JhengHei UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

    private static SolidColorBrush CreateFrozenBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    private List<AppCategoryBreakdownRecord> _items = new();

    public CategoryDonutChartControl()
    {
        MinHeight = 160;
    }

    public void SetData(IReadOnlyList<AppCategoryBreakdownRecord> breakdown)
    {
        _items = breakdown?.Where(b => b.ActiveSeconds > 0).ToList() ?? new List<AppCategoryBreakdownRecord>();
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);

        double w = ActualWidth;
        double h = ActualHeight;
        if (w < 120 || h < 80) return;

        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        double outerRadius = Math.Clamp(Math.Min(h * 0.44, w * 0.22), 36, 72);
        double innerRadius = outerRadius * 0.58;
        var center = new Point(outerRadius + 18, h / 2.0);

        long totalSeconds = _items.Sum(i => i.ActiveSeconds);
        if (_items.Count == 0 || totalSeconds <= 0)
        {
            dc.DrawEllipse(null, new Pen(EmptyRingBrush, outerRadius - innerRadius), center, (outerRadius + innerRadius) / 2.0, (outerRadius + innerRadius) / 2.0);
            var emptyText = new FormattedText("尚無資料", CultureInfo.CurrentCulture, FlowDirection.LeftToRight, NormalFace, 11.5, MutedTextBrush, dpi);
            dc.DrawText(emptyText, new Point(center.X - emptyText.Width / 2.0, center.Y - emptyText.Height / 2.0));
            return;
        }

        if (_items.Count == 1)
        {
            Brush brush = ParseBrush(_items[0].HexColor);
            dc.DrawEllipse(null, new Pen(brush, outerRadius - innerRadius), center, (outerRadius + innerRadius) / 2.0, (outerRadius + innerRadius) / 2.0);
        }
        else
        {
            double startAngle = -90.0;
            for (int i = 0; i < _items.Count; i++)
            {
                double sweep = 360.0 * _items[i].ActiveSeconds / totalSeconds;
                if (sweep < 0.8) continue;

                var seg = BuildDonutSlice(center, outerRadius, innerRadius, startAngle, sweep - 0.6);
                dc.DrawGeometry(ParseBrush(_items[i].HexColor), null, seg);
                startAngle += sweep;
            }
        }

        // Center total duration text
        string centerPrimary = totalSeconds >= 3600
            ? $"{totalSeconds / 3600.0:0.#}h"
            : $"{Math.Max(1, totalSeconds / 60)}m";
        var ftVal = new FormattedText(centerPrimary, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, BoldFace, 16, PrimaryTextBrush, dpi);
        var ftSub = new FormattedText("總時長", CultureInfo.CurrentCulture, FlowDirection.LeftToRight, NormalFace, 9.5, MutedTextBrush, dpi);
        dc.DrawText(ftVal, new Point(center.X - ftVal.Width / 2.0, center.Y - ftVal.Height / 2.0 - 5));
        dc.DrawText(ftSub, new Point(center.X - ftSub.Width / 2.0, center.Y + 6));

        // Right-side legend
        double legendX = center.X + outerRadius + 24;
        double legendWidth = Math.Max(80, w - legendX - 8);
        double rowHeight = 26;
        double startY = Math.Max(8, (h - _items.Count * rowHeight) / 2.0);

        for (int i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            double y = startY + i * rowHeight;

            dc.DrawEllipse(ParseBrush(item.HexColor), null, new Point(legendX + 5, y + 10), 5, 5);

            var nameFt = new FormattedText($"{item.Emoji} {item.DisplayName}",
                CultureInfo.CurrentCulture, FlowDirection.LeftToRight, BoldFace, 12, PrimaryTextBrush, dpi);
            dc.DrawText(nameFt, new Point(legendX + 16, y + 2));

            string statsStr = $"{ActivityReportBuilder.FormatDuration(item.ActiveSeconds)} ({item.SharePercent:0.0}%)";
            var statsFt = new FormattedText(statsStr,
                CultureInfo.CurrentCulture, FlowDirection.LeftToRight, NormalFace, 11.5, MutedTextBrush, dpi);
            double statsX = Math.Max(legendX + 16 + nameFt.Width + 10, legendX + legendWidth - statsFt.Width);
            if (statsX + statsFt.Width <= w - 4)
            {
                dc.DrawText(statsFt, new Point(statsX, y + 3));
            }
        }
    }

    private static StreamGeometry BuildDonutSlice(Point center, double outerR, double innerR, double startDeg, double sweepDeg)
    {
        double clampedSweep = Math.Clamp(sweepDeg, 0.5, 359.5);
        double startRad = startDeg * Math.PI / 180.0;
        double endRad = (startDeg + clampedSweep) * Math.PI / 180.0;
        bool isLargeArc = clampedSweep > 180.0;

        Point outerStart = new(center.X + outerR * Math.Cos(startRad), center.Y + outerR * Math.Sin(startRad));
        Point outerEnd = new(center.X + outerR * Math.Cos(endRad), center.Y + outerR * Math.Sin(endRad));
        Point innerEnd = new(center.X + innerR * Math.Cos(endRad), center.Y + innerR * Math.Sin(endRad));
        Point innerStart = new(center.X + innerR * Math.Cos(startRad), center.Y + innerR * Math.Sin(startRad));

        var geom = new StreamGeometry();
        using (var ctx = geom.Open())
        {
            ctx.BeginFigure(outerStart, isFilled: true, isClosed: true);
            ctx.ArcTo(outerEnd, new Size(outerR, outerR), 0, isLargeArc, SweepDirection.Clockwise, isStroked: false, isSmoothJoin: true);
            ctx.LineTo(innerEnd, isStroked: false, isSmoothJoin: true);
            ctx.ArcTo(innerStart, new Size(innerR, innerR), 0, isLargeArc, SweepDirection.Counterclockwise, isStroked: false, isSmoothJoin: true);
        }
        geom.Freeze();
        return geom;
    }

    private static Brush ParseBrush(string hex)
    {
        try
        {
            var color = (Color)ColorConverter.ConvertFromString(hex);
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }
        catch
        {
            return EmptyRingBrush;
        }
    }
}
