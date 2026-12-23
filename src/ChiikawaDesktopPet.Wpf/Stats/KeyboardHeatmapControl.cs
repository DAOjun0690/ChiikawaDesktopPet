// src/ChiikawaDesktopPet.Wpf/Stats/KeyboardHeatmapControl.cs
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ChiikawaDesktopPet.Core.Stats;
using Point = System.Windows.Point;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using FontFamily = System.Windows.Media.FontFamily;
using Pen = System.Windows.Media.Pen;

namespace ChiikawaDesktopPet.Wpf.Stats;

/// <summary>
/// Pure WPF custom-drawn ANSI keyboard heatmap with log-scaled warm intensity and hover tooltip.
/// </summary>
public sealed class KeyboardHeatmapControl : FrameworkElement
{
    private readonly record struct KeyRect(Rect Bounds, KeyboardLayoutKey Key, long Count);

    private static readonly Typeface KeyTypeface = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly Pen KeyBorderPen = CreateFrozenPen(Color.FromRgb(0xE2, 0xD6, 0xC5), 1.0);
    private static readonly Pen HoverBorderPen = CreateFrozenPen(Color.FromRgb(0xC9, 0x5B, 0x2B), 1.8);
    private static readonly SolidColorBrush EmptyFill = CreateFrozenBrush(Color.FromRgb(0xF6, 0xF0, 0xE7));
    private static readonly SolidColorBrush DarkTextBrush = CreateFrozenBrush(Color.FromRgb(0x4A, 0x38, 0x28));
    private static readonly SolidColorBrush LightTextBrush = Brushes.White;

    private Dictionary<int, long> _countsByVk = new();
    private long _totalPresses;
    private long _maxCount;
    private readonly List<KeyRect> _renderedKeys = new();
    private int _hoveredIndex = -1;
    private readonly ToolTip _toolTip = new();

    public KeyboardHeatmapControl()
    {
        MinHeight = 230;
        ToolTip = _toolTip;
        ToolTipService.SetInitialShowDelay(this, 100);
        ToolTipService.SetShowDuration(this, 8000);
    }

    public void SetData(IReadOnlyList<KeyCountRecord> records)
    {
        _countsByVk = new Dictionary<int, long>();
        _totalPresses = 0;
        _maxCount = 0;

        if (records != null)
        {
            foreach (var r in records)
            {
                _countsByVk[r.VkCode] = _countsByVk.GetValueOrDefault(r.VkCode) + r.PressCount;
                _totalPresses += r.PressCount;
            }

            // Merge generic modifier counts (VK_SHIFT/CTRL/MENU) onto left key if present
            MergeGenericModifier(VirtualKeyCatalog.VkShift, VirtualKeyCatalog.VkLShift);
            MergeGenericModifier(VirtualKeyCatalog.VkControl, VirtualKeyCatalog.VkLControl);
            MergeGenericModifier(VirtualKeyCatalog.VkMenu, VirtualKeyCatalog.VkLMenu);

            if (_countsByVk.Count > 0)
            {
                _maxCount = _countsByVk.Values.Max();
            }
        }

        _hoveredIndex = -1;
        InvalidateVisual();
    }

    private void MergeGenericModifier(int genericVk, int leftVk)
    {
        if (_countsByVk.TryGetValue(genericVk, out long genericCount) && genericCount > 0)
        {
            _countsByVk[leftVk] = _countsByVk.GetValueOrDefault(leftVk) + genericCount;
        }
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        _renderedKeys.Clear();

        double width = ActualWidth;
        double height = ActualHeight;
        if (width <= 20 || height <= 20) return;

        var rows = VirtualKeyCatalog.AnsiRows;
        double maxRowUnits = rows.Max(r => r.Sum(k => k.WidthUnits) + (r.Count - 1) * 0.12);
        double gap = 4.0;
        double unitW = (width - 8) / maxRowUnits;
        double rowH = Math.Min(42.0, (height - (rows.Count - 1) * gap - 8) / rows.Count);
        double startY = Math.Max(4, (height - (rows.Count * rowH + (rows.Count - 1) * gap)) / 2.0);
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;

        for (int r = 0; r < rows.Count; r++)
        {
            var row = rows[r];
            double x = 4.0;
            double y = startY + r * (rowH + gap);

            foreach (var key in row)
            {
                double kw = key.WidthUnits * unitW;
                if (key.IsSpacer)
                {
                    x += kw;
                    continue;
                }

                var rect = new Rect(x, y, Math.Max(14, kw - 2), rowH);
                long count = _countsByVk.GetValueOrDefault(key.VkCode);
                int idx = _renderedKeys.Count;
                _renderedKeys.Add(new KeyRect(rect, key, count));

                double intensity = _maxCount > 0 && count > 0
                    ? Math.Log(1.0 + count) / Math.Log(1.0 + _maxCount)
                    : 0.0;

                Brush fill = GetHeatBrush(intensity);
                Pen pen = idx == _hoveredIndex ? HoverBorderPen : KeyBorderPen;
                dc.DrawRoundedRectangle(fill, pen, rect, 5, 5);

                double fontSize = Math.Clamp(rowH * 0.30, 9.0, 12.0);
                Brush textBrush = intensity > 0.62 ? LightTextBrush : DarkTextBrush;
                var ft = new FormattedText(
                    key.Label,
                    CultureInfo.CurrentUICulture,
                    System.Windows.FlowDirection.LeftToRight,
                    KeyTypeface,
                    fontSize,
                    textBrush,
                    dpi);

                double tx = rect.X + (rect.Width - ft.Width) / 2.0;
                double ty = rect.Y + (rect.Height - ft.Height) / 2.0;
                dc.DrawText(ft, new Point(tx, ty));

                x += kw + 0.12 * unitW;
            }
        }
    }

    protected override void OnMouseMove(System.Windows.Input.MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Point pos = e.GetPosition(this);
        int found = -1;
        for (int i = 0; i < _renderedKeys.Count; i++)
        {
            if (_renderedKeys[i].Bounds.Contains(pos))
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
                var item = _renderedKeys[found];
                double pct = _totalPresses > 0 ? item.Count * 100.0 / _totalPresses : 0;
                _toolTip.Content = $"按鍵：{item.Key.Label}\n次數：{item.Count:N0}（{pct:0.1}%）";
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

    private static Brush GetHeatBrush(double intensity)
    {
        if (intensity <= 0.001) return EmptyFill;
        if (intensity < 0.25) return CreateFrozenBrush(Color.FromRgb(0xFF, 0xEC, 0xC7));
        if (intensity < 0.50) return CreateFrozenBrush(Color.FromRgb(0xFF, 0xCC, 0x8F));
        if (intensity < 0.75) return CreateFrozenBrush(Color.FromRgb(0xF5, 0x93, 0x5C));
        return CreateFrozenBrush(Color.FromRgb(0xDE, 0x5B, 0x42));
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
