// src/ChiikawaDesktopPet.Wpf/Stats/TrendLineChartControl.cs
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using ChiikawaDesktopPet.Core.Stats;
using Color = System.Windows.Media.Color;
using FlowDirection = System.Windows.FlowDirection;
using FontFamily = System.Windows.Media.FontFamily;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using Pen = System.Windows.Media.Pen;
using Point = System.Windows.Point;
using ToolTip = System.Windows.Controls.ToolTip;

namespace ChiikawaDesktopPet.Wpf.Stats;

public enum TrendMetricKind
{
    ActiveMinutes,
    KeyPresses,
    MouseClicks
}

/// <summary>
/// Pure WPF custom-drawn multi-day trend line + area chart with hover tooltips.
/// </summary>
public sealed class TrendLineChartControl : FrameworkElement
{
    private readonly record struct TrendPoint(DateOnly Date, double Value, long RawSeconds, long RawKeys, long RawClicks);

    private static readonly SolidColorBrush GridBrush = CreateFrozenBrush(0xF0, 0xE6, 0xDA);
    private static readonly SolidColorBrush AxisTextBrush = CreateFrozenBrush(0x8C, 0x77, 0x62);
    private static readonly SolidColorBrush LineBrush = CreateFrozenBrush(0xE6, 0x7E, 0x45);
    private static readonly SolidColorBrush DotFillBrush = CreateFrozenBrush(0xFF, 0xFF, 0xFF);
    private static readonly SolidColorBrush HoverGuideBrush = CreateFrozenBrush(0xE6, 0xB8, 0x9C);
    private static readonly Typeface LabelTypeface = new(new FontFamily("Segoe UI, Microsoft JhengHei UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

    private static SolidColorBrush CreateFrozenBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    private readonly List<TrendPoint> _points = new();
    private TrendMetricKind _metric = TrendMetricKind.ActiveMinutes;
    private int _hoveredIndex = -1;
    private readonly ToolTip _tooltip = new();

    private Rect _plotRect;

    public TrendLineChartControl()
    {
        MinHeight = 170;
        MouseMove += OnMouseMove;
        MouseLeave += (_, _) =>
        {
            if (_hoveredIndex != -1)
            {
                _hoveredIndex = -1;
                _tooltip.IsOpen = false;
                InvalidateVisual();
            }
        };
    }

    public void SetData(
        IReadOnlyList<DailySummaryRecord> dailySummaries,
        DateOnly startDate,
        DateOnly endDate,
        TrendMetricKind metric)
    {
        _metric = metric;
        _points.Clear();
        _hoveredIndex = -1;

        var byDate = dailySummaries.ToDictionary(d => d.Date);
        if (endDate < startDate) endDate = startDate;

        int totalDays = Math.Min(366, endDate.DayNumber - startDate.DayNumber + 1);
        for (int i = 0; i < totalDays; i++)
        {
            var d = startDate.AddDays(i);
            byDate.TryGetValue(d, out var rec);
            long sec = rec?.ActiveSeconds ?? 0;
            long keys = rec?.KeyPresses ?? 0;
            long clicks = rec?.TotalClicks ?? 0;
            double val = metric switch
            {
                TrendMetricKind.KeyPresses => keys,
                TrendMetricKind.MouseClicks => clicks,
                _ => sec / 60.0
            };
            _points.Add(new TrendPoint(d, val, sec, keys, clicks));
        }

        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);

        double w = ActualWidth;
        double h = ActualHeight;
        if (w < 80 || h < 70) return;

        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;

        const double leftPad = 48;
        const double rightPad = 16;
        const double topPad = 14;
        const double bottomPad = 28;
        _plotRect = new Rect(leftPad, topPad, Math.Max(10, w - leftPad - rightPad), Math.Max(10, h - topPad - bottomPad));

        double maxVal = _points.Count > 0 ? _points.Max(p => p.Value) : 0;
        double yMax = maxVal <= 0 ? 10 : NiceCeiling(maxVal);

        // Horizontal grid lines & Y-axis labels
        var gridPen = new Pen(GridBrush, 1.0) { DashStyle = DashStyles.Dot };
        const int gridSteps = 4;
        for (int s = 0; s <= gridSteps; s++)
        {
            double frac = (double)s / gridSteps;
            double y = _plotRect.Bottom - frac * _plotRect.Height;
            dc.DrawLine(gridPen, new Point(_plotRect.Left, y), new Point(_plotRect.Right, y));

            double tickVal = yMax * frac;
            string tickLabel = FormatYAxisLabel(tickVal, _metric);
            var ft = new FormattedText(tickLabel, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, LabelTypeface, 10, AxisTextBrush, dpi);
            dc.DrawText(ft, new Point(Math.Max(0, _plotRect.Left - ft.Width - 6), y - ft.Height / 2.0));
        }

        if (_points.Count == 0)
        {
            var emptyFt = new FormattedText("尚無趨勢資料", CultureInfo.CurrentCulture, FlowDirection.LeftToRight, LabelTypeface, 12, AxisTextBrush, dpi);
            dc.DrawText(emptyFt, new Point(_plotRect.Left + (_plotRect.Width - emptyFt.Width) / 2.0, _plotRect.Top + (_plotRect.Height - emptyFt.Height) / 2.0));
            return;
        }

        // Compute screen coordinates
        var coords = new Point[_points.Count];
        for (int i = 0; i < _points.Count; i++)
        {
            double x = _points.Count == 1
                ? _plotRect.Left + _plotRect.Width / 2.0
                : _plotRect.Left + (_plotRect.Width * i / (_points.Count - 1));
            double yRatio = Math.Clamp(_points[i].Value / yMax, 0.0, 1.0);
            double y = _plotRect.Bottom - yRatio * _plotRect.Height;
            coords[i] = new Point(x, y);
        }

        // Soft area gradient under curve
        if (coords.Length >= 2)
        {
            var areaGeom = new StreamGeometry();
            using (var ctx = areaGeom.Open())
            {
                ctx.BeginFigure(new Point(coords[0].X, _plotRect.Bottom), isFilled: true, isClosed: true);
                ctx.LineTo(coords[0], isStroked: false, isSmoothJoin: false);
                for (int i = 1; i < coords.Length; i++)
                {
                    ctx.LineTo(coords[i], isStroked: false, isSmoothJoin: true);
                }
                ctx.LineTo(new Point(coords[^1].X, _plotRect.Bottom), isStroked: false, isSmoothJoin: false);
            }
            areaGeom.Freeze();

            var fillBrush = new LinearGradientBrush(
                Color.FromArgb(0x55, 0xF2, 0x99, 0x5A),
                Color.FromArgb(0x06, 0xF2, 0x99, 0x5A),
                90.0);
            dc.DrawGeometry(fillBrush, null, areaGeom);

            // Polyline
            var lineGeom = new StreamGeometry();
            using (var ctx = lineGeom.Open())
            {
                ctx.BeginFigure(coords[0], isFilled: false, isClosed: false);
                for (int i = 1; i < coords.Length; i++)
                {
                    ctx.LineTo(coords[i], isStroked: true, isSmoothJoin: true);
                }
            }
            lineGeom.Freeze();
            dc.DrawGeometry(null, new Pen(LineBrush, 2.2) { LineJoin = PenLineJoin.Round }, lineGeom);
        }

        // Data dots (show all when <= 31 points, otherwise only hovered)
        var dotPen = new Pen(LineBrush, 1.8);
        if (coords.Length <= 31)
        {
            for (int i = 0; i < coords.Length; i++)
            {
                double r = i == _hoveredIndex ? 4.5 : 2.8;
                dc.DrawEllipse(i == _hoveredIndex ? LineBrush : DotFillBrush, dotPen, coords[i], r, r);
            }
        }

        // Hover vertical guide & active dot
        if (_hoveredIndex >= 0 && _hoveredIndex < coords.Length)
        {
            Point hp = coords[_hoveredIndex];
            var guidePen = new Pen(HoverGuideBrush, 1.0) { DashStyle = DashStyles.Dash };
            dc.DrawLine(guidePen, new Point(hp.X, _plotRect.Top), new Point(hp.X, _plotRect.Bottom));
            dc.DrawEllipse(LineBrush, new Pen(DotFillBrush, 2.0), hp, 5.0, 5.0);
        }

        // X-axis date labels (auto-thinned)
        int maxLabels = Math.Max(2, (int)(_plotRect.Width / 64));
        int step = Math.Max(1, (int)Math.Ceiling((double)_points.Count / maxLabels));
        for (int i = 0; i < _points.Count; i += step)
        {
            DrawXLabel(dc, _points[i].Date, coords[i].X, _plotRect.Bottom + 6, dpi);
        }
        if (_points.Count > 1 && (_points.Count - 1) % step != 0)
        {
            DrawXLabel(dc, _points[^1].Date, coords[^1].X, _plotRect.Bottom + 6, dpi);
        }
    }

    private void DrawXLabel(DrawingContext dc, DateOnly date, double centerX, double topY, double dpi)
    {
        var ft = new FormattedText(date.ToString("MM/dd", CultureInfo.InvariantCulture),
            CultureInfo.CurrentCulture, FlowDirection.LeftToRight, LabelTypeface, 10, AxisTextBrush, dpi);
        double x = Math.Clamp(centerX - ft.Width / 2.0, _plotRect.Left - 8, _plotRect.Right - ft.Width + 8);
        dc.DrawText(ft, new Point(x, topY));
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (_points.Count == 0 || _plotRect.Width <= 0) return;

        Point pos = e.GetPosition(this);
        if (pos.X < _plotRect.Left - 10 || pos.X > _plotRect.Right + 10 ||
            pos.Y < _plotRect.Top - 10 || pos.Y > _plotRect.Bottom + 10)
        {
            if (_hoveredIndex != -1)
            {
                _hoveredIndex = -1;
                _tooltip.IsOpen = false;
                InvalidateVisual();
            }
            return;
        }

        int idx = _points.Count == 1
            ? 0
            : (int)Math.Round((pos.X - _plotRect.Left) / _plotRect.Width * (_points.Count - 1));
        idx = Math.Clamp(idx, 0, _points.Count - 1);

        if (idx != _hoveredIndex)
        {
            _hoveredIndex = idx;
            var p = _points[idx];
            string valueText = _metric switch
            {
                TrendMetricKind.KeyPresses => $"鍵盤敲擊：{p.RawKeys:N0} 次",
                TrendMetricKind.MouseClicks => $"滑鼠點擊：{p.RawClicks:N0} 次",
                _ => $"螢幕時間：{ActivityReportBuilder.FormatDuration(p.RawSeconds)}"
            };
            _tooltip.Content = $"{p.Date:yyyy/MM/dd}\n{valueText}";
            _tooltip.PlacementTarget = this;
            _tooltip.IsOpen = true;
            InvalidateVisual();
        }
    }

    private static double NiceCeiling(double value)
    {
        if (value <= 0) return 10;
        double magnitude = Math.Pow(10, Math.Floor(Math.Log10(value)));
        double normalized = value / magnitude;
        double nice = normalized <= 1.2 ? 1.2 : normalized <= 2 ? 2 : normalized <= 5 ? 5 : 10;
        return nice * magnitude;
    }

    private static string FormatYAxisLabel(double val, TrendMetricKind metric)
    {
        if (metric == TrendMetricKind.ActiveMinutes)
        {
            if (val >= 60) return $"{val / 60.0:0.#}h";
            return $"{Math.Round(val):0}m";
        }

        if (val >= 1000) return $"{val / 1000.0:0.#}k";
        return $"{Math.Round(val):0}";
    }
}
