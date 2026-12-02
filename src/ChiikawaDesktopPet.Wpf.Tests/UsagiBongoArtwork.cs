using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using Color = System.Windows.Media.Color;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Pen = System.Windows.Media.Pen;
using Point = System.Windows.Point;
using Size = System.Windows.Size;

namespace ChiikawaDesktopPet.Wpf.Tests;

internal static class UsagiBongoArtwork
{
    private static readonly Color InkColor = Color.FromRgb(59, 36, 26);          // #3B241A Nagano warm dark-brown ink
    private static readonly Color FurColor = Color.FromRgb(255, 244, 200);       // #FFF4C8 Usagi creamy pale yellow
    private static readonly Color InnerEarPink = Color.FromRgb(248, 196, 204);   // #F8C4CC pastel pink inner ear
    private static readonly Color CheekPink = Color.FromRgb(247, 178, 190);      // #F7B2BE soft pink blush
    private static readonly Color MouthPink = Color.FromRgb(236, 134, 146);      // #EC8692 open mouth interior
    private static readonly Color WaterFill = Color.FromRgb(138, 216, 250);      // #8AD8FA Chiikawa crystal spring blue
    private static readonly Color WaterLight = Color.FromRgb(216, 245, 255);     // #D8F5FF water highlight
    private static readonly Color WaterDeep = Color.FromRgb(88, 182, 232);       // #58B6E8 deeper water accent
    private static readonly Color BunDough = Color.FromRgb(247, 223, 178);       // #F7DFB2 pizza bun warm dough
    private static readonly Color BunShadow = Color.FromRgb(234, 200, 142);      // #EAC88E bun soft shading
    private static readonly Color SauceRed = Color.FromRgb(218, 56, 42);         // #DA382A pizza tomato sauce
    private static readonly Color CheeseGold = Color.FromRgb(255, 212, 74);      // #FFD44A melted cheese
    private static readonly Color GrassGreen = Color.FromRgb(182, 220, 146);     // #B6DC92 pastel Chiikawa grass
    private static readonly Color PebbleColor = Color.FromRgb(232, 226, 214);    // #E8E2D6 smooth spring pebble

    private static Brush CreateBrush(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    private static Pen CreatePen(Color c, double thickness, DashStyle? dash = null)
    {
        var p = new Pen(CreateBrush(c), thickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };
        if (dash != null) p.DashStyle = dash;
        p.Freeze();
        return p;
    }

    public static void DrawUsagiNormal(DrawingContext dc)
    {
        DrawStandardUsagiBase(dc, earSpread: 0, headOffsetY: 0);
        DrawArchedEyebrows(dc, cx: 160, y: 71, tiltIn: 0);
        DrawStandardEyes(dc, cx: 160, y: 88, radiusX: 6.4, radiusY: 7.0);
        DrawCheeks(dc, cx: 160, y: 100);
        DrawClassicSmileMouth(dc, cx: 160, y: 97);
    }

    public static void DrawUsagiFocused(DrawingContext dc)
    {
        DrawStandardUsagiBase(dc, earSpread: 2, headOffsetY: 2);
        // Slightly determined angled brows
        DrawArchedEyebrows(dc, cx: 160, y: 72, tiltIn: 3.5);
        DrawStandardEyes(dc, cx: 160, y: 90, radiusX: 6.6, radiusY: 6.2);
        DrawCheeks(dc, cx: 160, y: 102);
        // Tight focused omega mouth
        var inkPen = CreatePen(InkColor, 3.0);
        var mouthGeo = new StreamGeometry();
        using (var ctx = mouthGeo.Open())
        {
            ctx.BeginFigure(new Point(151, 99), false, false);
            ctx.QuadraticBezierTo(new Point(155.5, 104), new Point(160, 99), true, false);
            ctx.QuadraticBezierTo(new Point(164.5, 104), new Point(169, 99), true, false);
        }
        mouthGeo.Freeze();
        dc.DrawGeometry(null, inkPen, mouthGeo);
    }

    public static void DrawUsagiOverdrive(DrawingContext dc)
    {
        // High-energy YAHA!! shouting face (NO extra hands so it never creates 4 arms with keyboard paws)
        dc.PushTransform(new RotateTransform(-2.5, 160, 118));
        DrawStandardUsagiBase(dc, earSpread: 7, headOffsetY: -2);

        // Excited high-raised eyebrows
        DrawArchedEyebrows(dc, cx: 160, y: 65, tiltIn: -2.0);

        // Wide sparkling intense eyes
        DrawStandardEyes(dc, cx: 160, y: 84, radiusX: 7.2, radiusY: 7.8, extraSparkle: true);
        DrawCheeks(dc, cx: 160, y: 98);

        // Huge open shouting "YAHA!!" mouth
        var inkPen = CreatePen(InkColor, 3.2);
        var mouthFill = CreateBrush(MouthPink);
        var tongueFill = CreateBrush(Color.FromRgb(255, 174, 184));

        var mouthGeo = new StreamGeometry();
        using (var ctx = mouthGeo.Open())
        {
            ctx.BeginFigure(new Point(147, 94), true, true);
            ctx.QuadraticBezierTo(new Point(154, 98), new Point(160, 93), true, false);
            ctx.QuadraticBezierTo(new Point(166, 98), new Point(173, 94), true, false);
            ctx.BezierTo(new Point(174, 113), new Point(146, 113), new Point(147, 94), true, false);
        }
        mouthGeo.Freeze();
        dc.DrawGeometry(mouthFill, inkPen, mouthGeo);

        // Little pink tongue highlight at bottom of mouth
        dc.DrawEllipse(tongueFill, null, new Point(160, 107), 7.5, 3.8);

        dc.Pop();
    }

    private static void DrawStandardUsagiBase(DrawingContext dc, double earSpread, double headOffsetY)
    {
        var furBrush = CreateBrush(FurColor);
        var pinkBrush = CreateBrush(InnerEarPink);
        var inkPen = CreatePen(InkColor, 3.8);

        dc.PushTransform(new TranslateTransform(0, headOffsetY));

        // 1. Unified Fur Fill (Left ear + Right ear + Plump round head/body extending behind desk Y=126)
        var leftEarFill = CreateLeftEarGeometry(earSpread);
        var rightEarFill = CreateRightEarGeometry(earSpread);
        var headGeo = CreateHeadGeometry();

        dc.DrawGeometry(furBrush, null, leftEarFill);
        dc.DrawGeometry(furBrush, null, rightEarFill);
        dc.DrawGeometry(furBrush, null, headGeo);

        // 2. Inner Ear Pink fills
        dc.DrawGeometry(pinkBrush, null, CreateLeftInnerEarGeometry(earSpread));
        dc.DrawGeometry(pinkBrush, null, CreateRightInnerEarGeometry(earSpread));

        // 3. Hand-drawn Nagano outlines (open at ear bases for authentic organic flow)
        dc.DrawGeometry(null, inkPen, CreateLeftEarOutline(earSpread));
        dc.DrawGeometry(null, inkPen, CreateRightEarOutline(earSpread));

        // Head left curve -> bottom behind desk -> right curve (open top where ears attach)
        var headStroke = new StreamGeometry();
        using (var ctx = headStroke.Open())
        {
            // Left side of crown down to desk
            ctx.BeginFigure(new Point(136, 51), false, false);
            ctx.BezierTo(new Point(108, 56), new Point(92, 78), new Point(94, 104), true, false);
            ctx.BezierTo(new Point(96, 120), new Point(103, 132), new Point(112, 140), true, false);

            // Small crown arc between the two ears
            ctx.BeginFigure(new Point(155, 48), false, false);
            ctx.QuadraticBezierTo(new Point(161, 47.2), new Point(167, 48.5), true, false);

            // Right side of crown down to desk
            ctx.BeginFigure(new Point(185, 52), false, false);
            ctx.BezierTo(new Point(212, 57), new Point(228, 79), new Point(226, 105), true, false);
            ctx.BezierTo(new Point(224, 121), new Point(217, 132), new Point(208, 140), true, false);
        }
        headStroke.Freeze();
        dc.DrawGeometry(null, inkPen, headStroke);

        dc.Pop();
    }

    private static StreamGeometry CreateHeadGeometry()
    {
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(new Point(160, 47.5), true, true);
            ctx.BezierTo(new Point(204, 47.5), new Point(228, 72), new Point(226, 104), true, false);
            ctx.BezierTo(new Point(224, 126), new Point(214, 140), new Point(198, 142), true, false);
            ctx.LineTo(new Point(122, 142), true, false);
            ctx.BezierTo(new Point(106, 140), new Point(96, 126), new Point(94, 104), true, false);
            ctx.BezierTo(new Point(92, 72), new Point(116, 47.5), new Point(160, 47.5), true, false);
        }
        geo.Freeze();
        return geo;
    }

    private static StreamGeometry CreateLeftEarGeometry(double spread)
    {
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(new Point(139, 53), true, true);
            ctx.BezierTo(new Point(134 - spread, 34), new Point(137 - spread, 8), new Point(147 - spread * 0.8, 7), true, false);
            ctx.BezierTo(new Point(156 - spread * 0.5, 6.5), new Point(157, 29), new Point(155, 51), true, false);
        }
        geo.Freeze();
        return geo;
    }

    private static StreamGeometry CreateLeftEarOutline(double spread)
    {
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(new Point(140, 51), false, false);
            ctx.BezierTo(new Point(134 - spread, 34), new Point(137 - spread, 8), new Point(147 - spread * 0.8, 7), true, false);
            ctx.BezierTo(new Point(156 - spread * 0.5, 6.5), new Point(157, 29), new Point(154.5, 48.5), true, false);
        }
        geo.Freeze();
        return geo;
    }

    private static StreamGeometry CreateLeftInnerEarGeometry(double spread)
    {
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(new Point(144.5 - spread * 0.2, 49), true, true);
            ctx.BezierTo(new Point(140.5 - spread * 0.8, 35), new Point(142.5 - spread * 0.8, 15), new Point(147.5 - spread * 0.7, 14), true, false);
            ctx.BezierTo(new Point(151.5 - spread * 0.4, 14.5), new Point(151.5 - spread * 0.1, 33), new Point(149.5, 48.5), true, false);
        }
        geo.Freeze();
        return geo;
    }

    private static StreamGeometry CreateRightEarGeometry(double spread)
    {
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(new Point(165, 51), true, true);
            ctx.BezierTo(new Point(166 + spread * 0.3, 30), new Point(172 + spread * 0.8, 10), new Point(181 + spread, 11), true, false);
            ctx.BezierTo(new Point(189 + spread, 12.5), new Point(187 + spread * 0.5, 36), new Point(181, 54), true, false);
        }
        geo.Freeze();
        return geo;
    }

    private static StreamGeometry CreateRightEarOutline(double spread)
    {
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(new Point(166.5, 48.5), false, false);
            ctx.BezierTo(new Point(166.5 + spread * 0.3, 30), new Point(172 + spread * 0.8, 10), new Point(181 + spread, 11), true, false);
            ctx.BezierTo(new Point(189 + spread, 12.5), new Point(187 + spread * 0.5, 36), new Point(181, 52), true, false);
        }
        geo.Freeze();
        return geo;
    }

    private static StreamGeometry CreateRightInnerEarGeometry(double spread)
    {
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(new Point(170, 49.5), true, true);
            ctx.BezierTo(new Point(171 + spread * 0.3, 34), new Point(175.5 + spread * 0.8, 17.5), new Point(180 + spread * 0.9, 18.5), true, false);
            ctx.BezierTo(new Point(183.5 + spread * 0.8, 20), new Point(181.5 + spread * 0.4, 36), new Point(176, 51), true, false);
        }
        geo.Freeze();
        return geo;
    }

    private static void DrawArchedEyebrows(DrawingContext dc, double cx, double y, double tiltIn)
    {
        var browPen = CreatePen(InkColor, 2.6);
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            // Left brow
            ctx.BeginFigure(new Point(cx - 32, y + 6), false, false);
            ctx.QuadraticBezierTo(new Point(cx - 21, y - 3), new Point(cx - 12, y + 1 + tiltIn), true, false);

            // Right brow
            ctx.BeginFigure(new Point(cx + 12, y + 1 + tiltIn), false, false);
            ctx.QuadraticBezierTo(new Point(cx + 21, y - 3), new Point(cx + 32, y + 6), true, false);
        }
        geo.Freeze();
        dc.DrawGeometry(null, browPen, geo);
    }

    private static void DrawStandardEyes(DrawingContext dc, double cx, double y, double radiusX, double radiusY, bool extraSparkle = false)
    {
        var eyeBrush = CreateBrush(InkColor);
        var whiteBrush = Brushes.White;

        double leftX = cx - 19;
        double rightX = cx + 19;

        dc.DrawEllipse(eyeBrush, null, new Point(leftX, y), radiusX, radiusY);
        dc.DrawEllipse(eyeBrush, null, new Point(rightX, y), radiusX, radiusY);

        // Classic bright white catchlight dots (matching Image 1)
        dc.DrawEllipse(whiteBrush, null, new Point(leftX - 1.6, y - 2.3), 2.3, 2.3);
        dc.DrawEllipse(whiteBrush, null, new Point(rightX - 1.6, y - 2.3), 2.3, 2.3);

        if (extraSparkle)
        {
            dc.DrawEllipse(whiteBrush, null, new Point(leftX + 2.0, y + 2.5), 1.3, 1.3);
            dc.DrawEllipse(whiteBrush, null, new Point(rightX + 2.0, y + 2.5), 1.3, 1.3);
        }
        else
        {
            dc.DrawEllipse(whiteBrush, null, new Point(leftX + 1.5, y + 2.4), 1.0, 1.0);
            dc.DrawEllipse(whiteBrush, null, new Point(rightX + 1.5, y + 2.4), 1.0, 1.0);
        }
    }

    private static void DrawHappySquintEyes(DrawingContext dc, double cx, double y)
    {
        var eyePen = CreatePen(InkColor, 3.2);
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(new Point(cx - 26, y + 2), false, false);
            ctx.QuadraticBezierTo(new Point(cx - 19, y - 6), new Point(cx - 12, y + 2), true, false);

            ctx.BeginFigure(new Point(cx + 12, y + 2), false, false);
            ctx.QuadraticBezierTo(new Point(cx + 19, y - 6), new Point(cx + 26, y + 2), true, false);
        }
        geo.Freeze();
        dc.DrawGeometry(null, eyePen, geo);
    }

    private static void DrawCheeks(DrawingContext dc, double cx, double y, double spreadX = 39)
    {
        var cheekBrush = CreateBrush(CheekPink);
        var hatchPen = CreatePen(InkColor, 1.9);

        foreach (int side in new[] { -1, 1 })
        {
            double bx = cx + side * spreadX;
            dc.PushTransform(new RotateTransform(side * 12, bx, y));
            dc.DrawEllipse(cheekBrush, null, new Point(bx, y), 12.5, 7.2);

            // 4 cute diagonal Nagano blush hatch strokes
            for (int i = -1; i <= 2; i++)
            {
                double hx = bx + (i - 0.5) * 4.5;
                dc.DrawLine(hatchPen, new Point(hx + 1.4, y - 3.2), new Point(hx - 1.6, y + 3.4));
            }
            dc.Pop();
        }
    }

    private static void DrawClassicSmileMouth(DrawingContext dc, double cx, double y)
    {
        var inkPen = CreatePen(InkColor, 3.0);
        var mouthGeo = new StreamGeometry();
        using (var ctx = mouthGeo.Open())
        {
            // Left loop of 'ω'
            ctx.BeginFigure(new Point(cx - 9, y), false, false);
            ctx.BezierTo(new Point(cx - 7, y + 7), new Point(cx - 1, y + 6.5), new Point(cx, y + 1), true, false);
            // Right loop of 'ω'
            ctx.BezierTo(new Point(cx + 1, y + 6.5), new Point(cx + 7, y + 7), new Point(cx + 9, y), true, false);
            // Little cute smile tuck underneath (matching Image 1!)
            ctx.BeginFigure(new Point(cx - 4.5, y + 5.5), false, false);
            ctx.QuadraticBezierTo(new Point(cx - 4.5, y + 10.5), new Point(cx + 0.5, y + 11.5), true, false);
        }
        mouthGeo.Freeze();
        dc.DrawGeometry(null, inkPen, mouthGeo);
    }

    // =========================================================================
    // PIZZA BUN ("ピ" ピザまん) DRAWING HELPER
    // =========================================================================
    private static void DrawPizzaBun(
        DrawingContext dc,
        double cx,
        double cy,
        double scale,
        int biteStage,
        bool showSteam = false,
        double steamPhase = 0)
    {
        dc.PushTransform(new TranslateTransform(cx, cy));
        dc.PushTransform(new ScaleTransform(scale, scale));

        var doughBrush = CreateBrush(BunDough);
        var shadowBrush = CreateBrush(BunShadow);
        var inkPen = CreatePen(InkColor, 2.8);
        var sauceBrush = CreateBrush(SauceRed);
        var cheeseBrush = CreateBrush(CheeseGold);

        if (biteStage == 0)
        {
            // Whole plump steamed pizza bun
            var bunGeo = new StreamGeometry();
            using (var ctx = bunGeo.Open())
            {
                ctx.BeginFigure(new Point(-20, 6), true, true);
                ctx.BezierTo(new Point(-21, -13), new Point(-10, -18), new Point(0, -18), true, false);
                ctx.BezierTo(new Point(10, -18), new Point(21, -13), new Point(20, 6), true, false);
                ctx.BezierTo(new Point(19, 13), new Point(-19, 13), new Point(-20, 6), true, false);
            }
            bunGeo.Freeze();
            dc.DrawGeometry(doughBrush, inkPen, bunGeo);

            // Soft bottom warm shading
            dc.DrawEllipse(shadowBrush, null, new Point(0, 8), 14, 3.2);
        }
        else if (biteStage == 1)
        {
            // Bite 1: small scalloped bite taken from upper-right edge (crust)
            var bunGeo = new StreamGeometry();
            using (var ctx = bunGeo.Open())
            {
                ctx.BeginFigure(new Point(-20, 6), true, true);
                ctx.BezierTo(new Point(-21, -13), new Point(-10, -18), new Point(0, -18), true, false);
                ctx.BezierTo(new Point(7, -18), new Point(12, -16), new Point(14, -12), true, false);
                // Scalloped bite notch
                ctx.QuadraticBezierTo(new Point(9, -6), new Point(12, -1), true, false);
                ctx.QuadraticBezierTo(new Point(16, 1), new Point(19, 6), true, false);
                ctx.BezierTo(new Point(18, 13), new Point(-19, 13), new Point(-20, 6), true, false);
            }
            bunGeo.Freeze();
            dc.DrawGeometry(doughBrush, inkPen, bunGeo);
        }
        else
        {
            // Bite 2 or 3: deeper bite exposing rich tomato sauce & melted golden cheese! (Matching Image 2!)
            double biteDepth = biteStage == 2 ? 0.85 : 1.0;
            var bunGeo = new StreamGeometry();
            using (var ctx = bunGeo.Open())
            {
                ctx.BeginFigure(new Point(-20, 6), true, true);
                ctx.BezierTo(new Point(-21, -13), new Point(-10, -18), new Point(0, -18), true, false);
                ctx.BezierTo(new Point(8, -18), new Point(15, -14), new Point(17, -6), true, false);
                ctx.BezierTo(new Point(19, 2), new Point(15, 11), new Point(5, 12), true, false);
                ctx.BezierTo(new Point(-6, 13), new Point(-19, 12), new Point(-20, 6), true, false);
            }
            bunGeo.Freeze();
            dc.DrawGeometry(doughBrush, inkPen, bunGeo);

            // Exposed bite cavity on the lower-right side (matching Image 2!)
            var cavityGeo = new StreamGeometry();
            using (var ctx = cavityGeo.Open())
            {
                double x0 = 16;
                double y0 = -2;
                ctx.BeginFigure(new Point(x0, y0), true, true);
                ctx.BezierTo(new Point(6 - 3 * biteDepth, -5), new Point(1 - 3 * biteDepth, 5), new Point(5, 11), true, false);
                ctx.BezierTo(new Point(12, 12), new Point(18, 6), new Point(x0, y0), true, false);
            }
            cavityGeo.Freeze();
            dc.DrawGeometry(sauceBrush, CreatePen(InkColor, 2.2), cavityGeo);

            // Melted golden cheese swirl inside tomato sauce
            var cheeseGeo = new StreamGeometry();
            using (var ctx = cheeseGeo.Open())
            {
                ctx.BeginFigure(new Point(13, 1), true, true);
                ctx.BezierTo(new Point(7, -1), new Point(4, 5), new Point(7, 8.5), true, false);
                ctx.BezierTo(new Point(11, 9.5), new Point(15, 5), new Point(13, 1), true, false);
            }
            cheeseGeo.Freeze();
            dc.DrawGeometry(cheeseBrush, null, cheeseGeo);
        }

        // Iconic "ピ" katakana stamp on the top-left/center of the pizza bun
        DrawPiStamp(dc, x: -7.5, y: -11.5);

        // Optional rising steam wisps
        if (showSteam)
        {
            var steamPen = CreatePen(Color.FromArgb(190, 255, 255, 255), 2.4);
            var steamOutline = CreatePen(Color.FromArgb(110, 140, 130, 120), 1.4);
            double dy = Math.Sin(steamPhase) * 2.5;
            foreach (double sx in new[] { -10.0, 2.0, 12.0 })
            {
                var wisp = new StreamGeometry();
                using (var ctx = wisp.Open())
                {
                    ctx.BeginFigure(new Point(sx, -22 + dy), false, false);
                    ctx.QuadraticBezierTo(new Point(sx - 3, -27 + dy), new Point(sx + 1, -32 + dy), true, false);
                }
                wisp.Freeze();
                dc.DrawGeometry(null, steamOutline, wisp);
                dc.DrawGeometry(null, steamPen, wisp);
            }
        }

        dc.Pop();
        dc.Pop();
    }

    private static void DrawPiStamp(DrawingContext dc, double x, double y)
    {
        var stampPen = CreatePen(InkColor, 2.4);
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            // Horizontal stroke of ヒ
            ctx.BeginFigure(new Point(x, y + 3.5), false, false);
            ctx.LineTo(new Point(x + 7.5, y + 1.5), true, false);

            // Vertical + bottom curve of ヒ
            ctx.BeginFigure(new Point(x, y), false, false);
            ctx.LineTo(new Point(x, y + 8.0), true, false);
            ctx.QuadraticBezierTo(new Point(x + 0.5, y + 10.0), new Point(x + 8.0, y + 8.5), true, false);
        }
        geo.Freeze();
        dc.DrawGeometry(null, stampPen, geo);

        // Handakuten circle "゜"
        dc.DrawEllipse(null, CreatePen(InkColor, 1.8), new Point(x + 11.2, y + 1.0), 2.0, 2.0);
    }

    // =========================================================================
    // CHIIKAWA WORLD SPRING (湧泉) — 128 x 240
    // =========================================================================
    public static void GenerateUsagiSpringAssets(string usagiSkinDir, Action<string, int, int, Action<DrawingContext>> savePngSized)
    {
        const int w = 128;
        const int h = 240;

        string dir = Path.Combine(usagiSkinDir, "spring");
        Directory.CreateDirectory(dir);

        var inkPen = CreatePen(InkColor, 2.6);
        var thinInkPen = CreatePen(InkColor, 2.0);
        var grassBrush = CreateBrush(GrassGreen);
        var pebbleBrush = CreateBrush(PebbleColor);
        var waterBrush = CreateBrush(WaterFill);
        var waterLightBrush = CreateBrush(WaterLight);
        var waterDeepBrush = CreateBrush(WaterDeep);

        // Stage 0 Base: Soft Chiikawa grass mound + cute pebbles + shallow spring spot
        savePngSized(Path.Combine(dir, "spring_base.png"), w, h, dc =>
        {
            // Grassy mound at desk bottom level (Y ~ 224)
            dc.DrawEllipse(grassBrush, inkPen, new Point(64, 224), 42, 10);

            // Shallow spring basin depression
            dc.DrawEllipse(CreateBrush(Color.FromRgb(154, 198, 126)), null, new Point(64, 223), 24, 5.5);

            // Smooth pale pebbles around the spring edge
            dc.DrawEllipse(pebbleBrush, thinInkPen, new Point(36, 224), 7, 4.2);
            dc.DrawEllipse(pebbleBrush, thinInkPen, new Point(92, 225), 8, 4.5);
            dc.DrawEllipse(pebbleBrush, thinInkPen, new Point(82, 229), 5, 3.0);

            // Tiny Chiikawa grass tufts (\|/)
            var tuftPen = CreatePen(InkColor, 1.8);
            dc.DrawLine(tuftPen, new Point(22, 224), new Point(19, 217));
            dc.DrawLine(tuftPen, new Point(25, 223), new Point(25, 216));
            dc.DrawLine(tuftPen, new Point(104, 223), new Point(107, 216));
            dc.DrawLine(tuftPen, new Point(101, 222), new Point(101, 216));
        });

        // Stage 1: 左右兩滴水滴 (Two cute water droplets on left & right)
        savePngSized(Path.Combine(dir, "spring_stage_1.png"), w, h, dc =>
        {
            DrawWaterDroplet(dc, cx: 43, cy: 204, scale: 1.05, angleDeg: -14);
            DrawWaterDroplet(dc, cx: 85, cy: 204, scale: 1.05, angleDeg: 14);
        });

        // Stage 2: 地板湧出的小水花 (Small splash bubbling up from the ground)
        savePngSized(Path.Combine(dir, "spring_stage_2.png"), w, h, dc =>
        {
            // Shallow pool ripple
            dc.DrawEllipse(waterBrush, thinInkPen, new Point(64, 222), 24, 6);

            // Lively bubbling splash crown
            var splashGeo = new StreamGeometry();
            using (var ctx = splashGeo.Open())
            {
                ctx.BeginFigure(new Point(46, 220), true, true);
                ctx.BezierTo(new Point(44, 206), new Point(51, 194), new Point(55, 198), true, false);
                ctx.BezierTo(new Point(58, 186), new Point(70, 186), new Point(73, 198), true, false);
                ctx.BezierTo(new Point(77, 194), new Point(84, 206), new Point(82, 220), true, false);
                ctx.QuadraticBezierTo(new Point(64, 226), new Point(46, 220), true, false);
            }
            splashGeo.Freeze();
            dc.DrawGeometry(waterBrush, inkPen, splashGeo);

            // Inner white foam highlight
            dc.DrawEllipse(waterLightBrush, null, new Point(64, 210), 10, 7);

            // Small flying droplets
            DrawWaterDroplet(dc, cx: 39, cy: 192, scale: 0.65, angleDeg: -26);
            DrawWaterDroplet(dc, cx: 89, cy: 192, scale: 0.65, angleDeg: 26);
            DrawWaterDroplet(dc, cx: 64, cy: 176, scale: 0.55, angleDeg: 0);
        });

        // Stage 3: 再往上一點的水流 (Rising water stream / jet)
        savePngSized(Path.Combine(dir, "spring_stage_3.png"), w, h, dc =>
        {
            // Base pool
            dc.DrawEllipse(waterBrush, thinInkPen, new Point(64, 222), 28, 7);

            // Rising wavy water column (Y = 148..222)
            var streamGeo = new StreamGeometry();
            using (var ctx = streamGeo.Open())
            {
                ctx.BeginFigure(new Point(46, 221), true, true);
                ctx.BezierTo(new Point(50, 196), new Point(48, 170), new Point(52, 152), true, false);
                ctx.BezierTo(new Point(46, 146), new Point(55, 138), new Point(64, 142), true, false);
                ctx.BezierTo(new Point(73, 138), new Point(82, 146), new Point(76, 152), true, false);
                ctx.BezierTo(new Point(80, 170), new Point(78, 196), new Point(82, 221), true, false);
                ctx.QuadraticBezierTo(new Point(64, 227), new Point(46, 221), true, false);
            }
            streamGeo.Freeze();
            dc.DrawGeometry(waterBrush, inkPen, streamGeo);

            // Vertical shimmering water highlight streaks
            var streakPen = CreatePen(WaterLight, 3.0);
            dc.DrawLine(streakPen, new Point(58, 156), new Point(57, 212));
            dc.DrawLine(streakPen, new Point(69, 162), new Point(70, 210));

            // Frothy bubbling top foam (single clean closed outline)
            var foamGeo = new StreamGeometry();
            using (var ctx = foamGeo.Open())
            {
                ctx.BeginFigure(new Point(49, 149), true, true);
                ctx.BezierTo(new Point(47, 141), new Point(56, 139), new Point(59, 142), true, false);
                ctx.BezierTo(new Point(61, 136), new Point(67, 136), new Point(69, 142), true, false);
                ctx.BezierTo(new Point(72, 139), new Point(81, 141), new Point(79, 149), true, false);
                ctx.QuadraticBezierTo(new Point(73, 154), new Point(64, 152), true, false);
                ctx.QuadraticBezierTo(new Point(55, 154), new Point(49, 149), true, false);
            }
            foamGeo.Freeze();
            dc.DrawGeometry(Brushes.White, thinInkPen, foamGeo);

            // Spray droplets
            DrawWaterDroplet(dc, cx: 36, cy: 162, scale: 0.72, angleDeg: -30);
            DrawWaterDroplet(dc, cx: 92, cy: 162, scale: 0.72, angleDeg: 30);
            DrawWaterDroplet(dc, cx: 42, cy: 136, scale: 0.55, angleDeg: -16);
            DrawWaterDroplet(dc, cx: 86, cy: 136, scale: 0.55, angleDeg: 16);
        });

        // Stage 4 (Ripe): 完整湧泉 + 烏薩奇專屬「ピ」字披薩饅頭!
        savePngSized(Path.Combine(dir, "spring_stage_4.png"), w, h, dc =>
        {
            // Wide sparkling pool base
            dc.DrawEllipse(waterBrush, thinInkPen, new Point(64, 222), 34, 8);
            dc.DrawEllipse(waterLightBrush, null, new Point(64, 223), 24, 4);

            // Left & Right graceful cascading fountain arcs
            var leftArc = new StreamGeometry();
            using (var ctx = leftArc.Open())
            {
                ctx.BeginFigure(new Point(52, 126), true, true);
                ctx.BezierTo(new Point(28, 124), new Point(22, 154), new Point(28, 184), true, false);
                ctx.BezierTo(new Point(32, 160), new Point(38, 142), new Point(52, 140), true, false);
            }
            leftArc.Freeze();
            dc.DrawGeometry(waterBrush, thinInkPen, leftArc);

            var rightArc = new StreamGeometry();
            using (var ctx = rightArc.Open())
            {
                ctx.BeginFigure(new Point(76, 126), true, true);
                ctx.BezierTo(new Point(100, 124), new Point(106, 154), new Point(100, 184), true, false);
                ctx.BezierTo(new Point(96, 160), new Point(90, 142), new Point(76, 140), true, false);
            }
            rightArc.Freeze();
            dc.DrawGeometry(waterBrush, thinInkPen, rightArc);

            // Tall lush main geyser column (Y = 114..222)
            var columnGeo = new StreamGeometry();
            using (var ctx = columnGeo.Open())
            {
                ctx.BeginFigure(new Point(44, 221), true, true);
                ctx.BezierTo(new Point(48, 186), new Point(46, 150), new Point(50, 120), true, false);
                ctx.LineTo(new Point(78, 120), true, false);
                ctx.BezierTo(new Point(82, 150), new Point(80, 186), new Point(84, 221), true, false);
                ctx.QuadraticBezierTo(new Point(64, 228), new Point(44, 221), true, false);
            }
            columnGeo.Freeze();
            dc.DrawGeometry(waterBrush, inkPen, columnGeo);

            // Shimmering vertical water streaks & depth accents
            var lightStreak = CreatePen(WaterLight, 3.4);
            var deepStreak = CreatePen(WaterDeep, 2.2);
            dc.DrawLine(lightStreak, new Point(56, 128), new Point(54, 214));
            dc.DrawLine(lightStreak, new Point(71, 132), new Point(73, 212));
            dc.DrawLine(deepStreak, new Point(64, 138), new Point(64, 206));

            // Fluffy white foaming water cushion supporting the pizza bun
            dc.DrawEllipse(Brushes.White, thinInkPen, new Point(46, 122), 10, 7);
            dc.DrawEllipse(Brushes.White, thinInkPen, new Point(82, 122), 10, 7);
            dc.DrawEllipse(Brushes.White, thinInkPen, new Point(64, 120), 16, 9);
            dc.DrawEllipse(Brushes.White, null, new Point(64, 122), 18, 7);

            // Usagi's exclusive "ピ" Pizza Bun floating right on top of the spring!
            DrawPizzaBun(dc, cx: 64, cy: 100, scale: 1.18, biteStage: 0, showSteam: true, steamPhase: 0.4);

            // Flying droplets & sparkling stars around the ripe spring
            DrawWaterDroplet(dc, cx: 20, cy: 138, scale: 0.72, angleDeg: -32);
            DrawWaterDroplet(dc, cx: 108, cy: 138, scale: 0.72, angleDeg: 32);
            DrawWaterDroplet(dc, cx: 24, cy: 196, scale: 0.58, angleDeg: -18);
            DrawWaterDroplet(dc, cx: 104, cy: 196, scale: 0.58, angleDeg: 18);

            DrawSpringSparkle(dc, new Point(26, 92), 7.5);
            DrawSpringSparkle(dc, new Point(102, 86), 6.5);
            DrawSpringSparkle(dc, new Point(98, 114), 4.5);
        });
    }

    private static void DrawWaterDroplet(DrawingContext dc, double cx, double cy, double scale, double angleDeg)
    {
        dc.PushTransform(new TranslateTransform(cx, cy));
        dc.PushTransform(new RotateTransform(angleDeg));
        dc.PushTransform(new ScaleTransform(scale, scale));

        var dropGeo = new StreamGeometry();
        using (var ctx = dropGeo.Open())
        {
            ctx.BeginFigure(new Point(0, -12), true, true);
            ctx.BezierTo(new Point(6, -4), new Point(9, 2), new Point(8, 7), true, false);
            ctx.BezierTo(new Point(7, 13), new Point(-7, 13), new Point(-8, 7), true, false);
            ctx.BezierTo(new Point(-9, 2), new Point(-6, -4), new Point(0, -12), true, false);
        }
        dropGeo.Freeze();
        dc.DrawGeometry(CreateBrush(WaterFill), CreatePen(InkColor, 2.2), dropGeo);

        // Cute white glossy shine inside droplet
        dc.DrawEllipse(Brushes.White, null, new Point(-2.5, 4.5), 2.1, 3.2);

        dc.Pop();
        dc.Pop();
        dc.Pop();
    }

    private static void DrawSpringSparkle(DrawingContext dc, Point center, double r)
    {
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(new Point(center.X, center.Y - r), true, true);
            ctx.QuadraticBezierTo(center, new Point(center.X + r, center.Y), true, false);
            ctx.QuadraticBezierTo(center, new Point(center.X, center.Y + r), true, false);
            ctx.QuadraticBezierTo(center, new Point(center.X - r, center.Y), true, false);
            ctx.QuadraticBezierTo(center, new Point(center.X, center.Y - r), true, false);
        }
        geo.Freeze();
        dc.DrawGeometry(CreateBrush(Color.FromRgb(255, 245, 160)), CreatePen(InkColor, 1.4), geo);
    }

    // =========================================================================
    // USAGI PIZZA BUN EATING ANIMATION — 35 frames @ 100ms = 3.5 seconds
    // =========================================================================
    public static void GenerateUsagiEatFrames(string usagiSkinDir, Action<string, Action<DrawingContext>> savePng)
    {
        string dstEatDir = Path.Combine(usagiSkinDir, "eat");
        Directory.CreateDirectory(dstEatDir);

        const int totalFrames = 35;
        for (int f = 1; f <= totalFrames; f++)
        {
            string dstPath = Path.Combine(dstEatDir, $"eat_{f:D2}.png");
            int frame = f;
            savePng(dstPath, dc => DrawUsagiEatFrame(dc, frame));
        }
    }

    private static void DrawUsagiEatFrame(DrawingContext dc, int frame)
    {
        // Phase 1 (Frames 1..4): Holding the hot whole "ピ" pizza bun with sparkling eyes
        if (frame <= 4)
        {
            double bounce = (frame % 2 == 0) ? -1.5 : 0.5;
            DrawStandardUsagiBase(dc, earSpread: 2, headOffsetY: bounce);
            DrawArchedEyebrows(dc, 160, 69 + bounce, tiltIn: -1);
            DrawStandardEyes(dc, 160, 86 + bounce, 6.8, 7.4, extraSparkle: true);
            DrawCheeks(dc, 160, 98 + bounce);
            DrawClassicSmileMouth(dc, 160, 95 + bounce);

            // Both paws holding the steaming bun right above desk
            DrawHoldingBunAndPaws(dc, bunY: 112 + bounce, biteStage: 0, steamPhase: frame * 0.8);
            return;
        }

        // Phase 2 (Frames 5..9): Bite 1 (crust) + chewing
        if (frame <= 9)
        {
            bool isBiting = frame <= 6;
            if (isBiting)
            {
                DrawUsagiBitingFrame(dc, biteStage: 0, openAmount: frame == 5 ? 1.0 : 0.5, bunLift: frame == 5 ? 102 : 98);
            }
            else
            {
                DrawUsagiChewingFrame(dc, biteStage: 1, chewStep: frame - 7, steamPhase: frame * 0.7);
            }
            return;
        }

        // Phase 3 (Frames 10..14): Bite 2 (deeper, revealing sauce & cheese) + chewing
        if (frame <= 14)
        {
            bool isBiting = frame <= 11;
            if (isBiting)
            {
                DrawUsagiBitingFrame(dc, biteStage: 1, openAmount: frame == 10 ? 1.0 : 0.45, bunLift: frame == 10 ? 101 : 97);
            }
            else
            {
                DrawUsagiChewingFrame(dc, biteStage: 2, chewStep: frame - 12, steamPhase: frame * 0.7);
            }
            return;
        }

        // Phase 4 (Frames 15..19): Bite 3 (big bite into gooey center!) -> eyes widen in realization
        if (frame <= 19)
        {
            if (frame <= 16)
            {
                DrawUsagiBitingFrame(dc, biteStage: 2, openAmount: frame == 15 ? 1.05 : 0.4, bunLift: frame == 15 ? 100 : 96);
            }
            else
            {
                // Realizing how delicious it is! (eyes widening, mouth stuffed)
                double jitter = (frame % 2 == 0) ? -1.0 : 1.0;
                DrawStandardUsagiBase(dc, earSpread: 4, headOffsetY: -1);
                DrawArchedEyebrows(dc, 160 + jitter * 0.5, 67, tiltIn: -2);
                DrawStandardEyes(dc, 160, 86, 7.4, 8.0, extraSparkle: true);
                DrawCheeks(dc, 160, 99);
                DrawStuffedScrunchedMouth(dc, 160, 97);
                DrawHoldingBunAndPaws(dc, bunY: 114, biteStage: 3, steamPhase: frame * 0.9);
            }
            return;
        }

        // Phase 5 (Frames 20..35, 1.6s): CLIMAX — Iconic Emotional Crying / Trembling / Steaming Usagi (matching Image 2!)
        DrawUsagiClimaxCryingFrame(dc, frame - 20);
    }

    private static void DrawUsagiBitingFrame(DrawingContext dc, int biteStage, double openAmount, double bunLift)
    {
        DrawStandardUsagiBase(dc, earSpread: 3, headOffsetY: 2);
        DrawArchedEyebrows(dc, 160, 70, tiltIn: -1);
        DrawStandardEyes(dc, 160, 86, 6.6, 7.0);
        DrawCheeks(dc, 160, 98);

        // Open biting mouth
        var inkPen = CreatePen(InkColor, 3.0);
        dc.DrawEllipse(CreateBrush(MouthPink), inkPen, new Point(160, 99), 8.5, 6.5 * openAmount + 2.5);

        DrawHoldingBunAndPaws(dc, bunY: bunLift, biteStage: biteStage, steamPhase: 1.0);
    }

    private static void DrawUsagiChewingFrame(DrawingContext dc, int biteStage, int chewStep, double steamPhase)
    {
        double puffY = (chewStep % 2 == 0) ? 1.5 : -1.0;
        DrawStandardUsagiBase(dc, earSpread: 1, headOffsetY: puffY);
        DrawArchedEyebrows(dc, 160, 70 + puffY, tiltIn: 0);
        DrawHappySquintEyes(dc, 160, 88 + puffY);
        DrawCheeks(dc, 160, 99 + puffY, spreadX: chewStep % 2 == 0 ? 41 : 38);

        // Chewing stuffed mouth
        var inkPen = CreatePen(InkColor, 2.8);
        var chewGeo = new StreamGeometry();
        using (var ctx = chewGeo.Open())
        {
            double cy = 98 + puffY;
            ctx.BeginFigure(new Point(152, cy), false, false);
            ctx.QuadraticBezierTo(new Point(156, cy + (chewStep % 2 == 0 ? 4 : -1)), new Point(160, cy + 1), true, false);
            ctx.QuadraticBezierTo(new Point(164, cy + (chewStep % 2 == 0 ? 4 : -1)), new Point(168, cy), true, false);
        }
        chewGeo.Freeze();
        dc.DrawGeometry(null, inkPen, chewGeo);

        DrawHoldingBunAndPaws(dc, bunY: 114 + puffY, biteStage: biteStage, steamPhase: steamPhase);
    }

    private static void DrawHoldingBunAndPaws(DrawingContext dc, double bunY, int biteStage, double steamPhase)
    {
        DrawPizzaBun(dc, cx: 160, cy: bunY, scale: 0.96, biteStage: biteStage, showSteam: false, steamPhase: steamPhase);

        var furBrush = CreateBrush(FurColor);
        var inkPen = CreatePen(InkColor, 3.0);

        // Left & right cute little paws cradling the sides of the bun
        dc.PushTransform(new RotateTransform(-18, 136, bunY + 4));
        dc.DrawEllipse(furBrush, inkPen, new Point(136, bunY + 4), 8.5, 11.5);
        dc.Pop();

        dc.PushTransform(new RotateTransform(18, 184, bunY + 4));
        dc.DrawEllipse(furBrush, inkPen, new Point(184, bunY + 4), 8.5, 11.5);
        dc.Pop();
    }

    private static void DrawStuffedScrunchedMouth(DrawingContext dc, double cx, double y)
    {
        var inkPen = CreatePen(InkColor, 2.6);
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            // Tightly scrunched 'ω' mouth stuffed with hot pizza bun
            ctx.BeginFigure(new Point(cx - 8.5, y + 1), false, false);
            ctx.QuadraticBezierTo(new Point(cx - 4.5, y + 5.5), new Point(cx, y - 0.5), true, false);
            ctx.QuadraticBezierTo(new Point(cx + 4.5, y + 5.5), new Point(cx + 8.5, y + 1), true, false);

            // Little crinkle lines on top & bottom (matching Image 2!)
            ctx.BeginFigure(new Point(cx - 5.5, y - 2.5), false, false);
            ctx.LineTo(new Point(cx - 2.5, y + 0.5), true, false);
            ctx.BeginFigure(new Point(cx + 5.5, y - 2.5), false, false);
            ctx.LineTo(new Point(cx + 2.5, y + 0.5), true, false);
        }
        geo.Freeze();
        dc.DrawGeometry(null, inkPen, geo);

        // Tiny chin puff ticks
        var tickPen = CreatePen(InkColor, 1.8);
        dc.DrawLine(tickPen, new Point(cx - 3.5, y + 6.5), new Point(cx - 4.5, y + 8.5));
        dc.DrawLine(tickPen, new Point(cx, y + 7.2), new Point(cx, y + 9.2));
        dc.DrawLine(tickPen, new Point(cx + 3.5, y + 6.5), new Point(cx + 4.5, y + 8.5));
    }

    /// <summary>
    /// Climax crying, trembling, steaming Usagi — faithfully inspired by the user's second uploaded image!
    /// </summary>
    private static void DrawUsagiClimaxCryingFrame(DrawingContext dc, int step)
    {
        // Subtle lively trembling vibration
        double jx = (step % 2 == 0) ? -1.4 : 1.4;
        double jy = (step % 4 < 2) ? -0.9 : 0.9;

        var furBrush = CreateBrush(FurColor);
        var pinkBrush = CreateBrush(InnerEarPink);
        var inkPen = CreatePen(InkColor, 3.8);
        var thinInkPen = CreatePen(InkColor, 2.2);

        dc.PushTransform(new TranslateTransform(jx, jy));

        // 1. Ears swept gracefully toward upper-right (matching Image 2!)
        var leftEar = new StreamGeometry();
        using (var ctx = leftEar.Open())
        {
            ctx.BeginFigure(new Point(168, 52), true, true);
            ctx.BezierTo(new Point(178, 30), new Point(197, 10), new Point(208, 12), true, false);
            ctx.BezierTo(new Point(216, 14), new Point(203, 35), new Point(186, 56), true, false);
        }
        leftEar.Freeze();
        dc.DrawGeometry(furBrush, null, leftEar);

        var rightEar = new StreamGeometry();
        using (var ctx = rightEar.Open())
        {
            ctx.BeginFigure(new Point(184, 58), true, true);
            ctx.BezierTo(new Point(200, 38), new Point(219, 24), new Point(228, 28), true, false);
            ctx.BezierTo(new Point(234, 32), new Point(218, 52), new Point(198, 66), true, false);
        }
        rightEar.Freeze();
        dc.DrawGeometry(furBrush, null, rightEar);

        // Plump head tilted slightly
        dc.PushTransform(new RotateTransform(7, 160, 96));
        var headGeo = CreateHeadGeometry();
        dc.DrawGeometry(furBrush, null, headGeo);
        dc.Pop();

        // Pink inner ears (swept right)
        var leftInner = new StreamGeometry();
        using (var ctx = leftInner.Open())
        {
            ctx.BeginFigure(new Point(175, 51), true, true);
            ctx.BezierTo(new Point(184, 34), new Point(197, 19), new Point(204, 19), true, false);
            ctx.BezierTo(new Point(207, 21), new Point(197, 36), new Point(184, 53), true, false);
        }
        leftInner.Freeze();
        dc.DrawGeometry(pinkBrush, null, leftInner);

        var rightInner = new StreamGeometry();
        using (var ctx = rightInner.Open())
        {
            ctx.BeginFigure(new Point(191, 58), true, true);
            ctx.BezierTo(new Point(204, 43), new Point(216, 33), new Point(222, 34), true, false);
            ctx.BezierTo(new Point(224, 37), new Point(212, 49), new Point(197, 62), true, false);
        }
        rightInner.Freeze();
        dc.DrawGeometry(pinkBrush, null, rightInner);

        // Ear outlines
        var earOutlines = new StreamGeometry();
        using (var ctx = earOutlines.Open())
        {
            ctx.BeginFigure(new Point(170, 50), false, false);
            ctx.BezierTo(new Point(178, 30), new Point(197, 10), new Point(208, 12), true, false);
            ctx.BezierTo(new Point(216, 14), new Point(203, 35), new Point(187, 54), true, false);

            ctx.BeginFigure(new Point(188, 56), false, false);
            ctx.BezierTo(new Point(202, 38), new Point(219, 24), new Point(228, 28), true, false);
            ctx.BezierTo(new Point(234, 32), new Point(218, 52), new Point(201, 64), true, false);
        }
        earOutlines.Freeze();
        dc.DrawGeometry(null, inkPen, earOutlines);

        // Head outline (open at right-top where ears attach)
        dc.PushTransform(new RotateTransform(7, 160, 96));
        var headOutline = new StreamGeometry();
        using (var ctx = headOutline.Open())
        {
            ctx.BeginFigure(new Point(174, 49), false, false);
            ctx.BezierTo(new Point(126, 46), new Point(92, 70), new Point(94, 104), true, false);
            ctx.BezierTo(new Point(96, 120), new Point(103, 132), new Point(112, 140), true, false);

            ctx.BeginFigure(new Point(205, 62), false, false);
            ctx.BezierTo(new Point(223, 74), new Point(228, 92), new Point(225, 110), true, false);
            ctx.BezierTo(new Point(222, 124), new Point(216, 134), new Point(208, 140), true, false);
        }
        headOutline.Freeze();
        dc.DrawGeometry(null, inkPen, headOutline);

        // 2. Emotional eyebrows, glossy teary eyes + dangling tear drops!
        DrawArchedEyebrows(dc, 158, 66, tiltIn: -1.5);

        double leftEyeX = 139;
        double rightEyeX = 175;
        double eyeY = 85;
        var eyeBrush = CreateBrush(InkColor);

        // Glossy dark eyes
        dc.DrawEllipse(eyeBrush, null, new Point(leftEyeX, eyeY), 7.6, 8.2);
        dc.DrawEllipse(eyeBrush, null, new Point(rightEyeX, eyeY), 7.6, 8.2);

        // Big teary upper & lower white highlights
        dc.DrawEllipse(Brushes.White, null, new Point(leftEyeX - 1.2, eyeY - 2.4), 3.0, 2.4);
        dc.DrawEllipse(Brushes.White, null, new Point(rightEyeX - 1.2, eyeY - 2.4), 3.0, 2.4);
        dc.DrawEllipse(Brushes.White, null, new Point(leftEyeX + 1.0, eyeY + 2.6), 4.0, 1.8);
        dc.DrawEllipse(Brushes.White, null, new Point(rightEyeX + 1.0, eyeY + 2.6), 4.0, 1.8);

        // Dangling glistening tear drops (wobbling slightly!)
        double tearDropLen = (step % 3 == 0) ? 1.5 : 0;
        DrawTearDrop(dc, leftEyeX - 6, eyeY + 4, isLeft: true, extraLen: tearDropLen);
        DrawTearDrop(dc, rightEyeX + 6, eyeY + 4, isLeft: false, extraLen: tearDropLen);

        // Blushed pink cheeks + scrunched stuffed mouth
        DrawCheeks(dc, 157, 99, spreadX: 37);
        DrawStuffedScrunchedMouth(dc, 157, 94);

        // Both little paws raised up in overwhelmed joy (matching Image 2!)
        var pawLeft = new StreamGeometry();
        using (var ctx = pawLeft.Open())
        {
            ctx.BeginFigure(new Point(117, 126), true, true);
            ctx.BezierTo(new Point(111, 114), new Point(117, 102), new Point(125, 105), true, false);
            ctx.BezierTo(new Point(130, 108), new Point(127, 118), new Point(129, 126), true, false);
        }
        pawLeft.Freeze();
        dc.DrawGeometry(furBrush, CreatePen(InkColor, 3.0), pawLeft);

        var pawRight = new StreamGeometry();
        using (var ctx = pawRight.Open())
        {
            ctx.BeginFigure(new Point(182, 126), true, true);
            ctx.BezierTo(new Point(180, 114), new Point(186, 103), new Point(194, 106), true, false);
            ctx.BezierTo(new Point(200, 109), new Point(197, 120), new Point(194, 126), true, false);
        }
        pawRight.Freeze();
        dc.DrawGeometry(furBrush, CreatePen(InkColor, 3.0), pawRight);

        dc.Pop(); // end head rotation

        // 3. Manga dashed tremble lines around head & ears
        var tremblePen = CreatePen(InkColor, 1.7, new DashStyle(new[] { 2.5, 3.5 }, step % 2));
        var trembleArc = new StreamGeometry();
        using (var ctx = trembleArc.Open())
        {
            ctx.BeginFigure(new Point(92, 74), false, false);
            ctx.QuadraticBezierTo(new Point(108, 42), new Point(162, 41), true, false);

            ctx.BeginFigure(new Point(224, 66), false, false);
            ctx.QuadraticBezierTo(new Point(236, 90), new Point(230, 116), true, false);
        }
        trembleArc.Freeze();
        dc.DrawGeometry(null, tremblePen, trembleArc);

        // 4. Fluffy white steam puffs popping around Usagi (matching Image 2!)
        double puffDrift = Math.Sin(step * 0.55) * 2.5;
        DrawSteamPuff(dc, cx: 88, cy: 62 - puffDrift, scale: 0.95);
        DrawSteamPuff(dc, cx: 234, cy: 96 + puffDrift * 0.6, scale: 0.78);

        dc.Pop(); // end tremble translate

        // 5. Little white plate + half-eaten "ピ" pizza bun resting cleanly at the desk edge (Y ~ 112..125)
        dc.DrawEllipse(Brushes.White, thinInkPen, new Point(160, 121), 23, 5.5);
        DrawPizzaBun(dc, cx: 160, cy: 113, scale: 0.74, biteStage: 3, showSteam: false);
    }

    private static void DrawTearDrop(DrawingContext dc, double x, double y, bool isLeft, double extraLen)
    {
        double dir = isLeft ? -1 : 1;
        var tearGeo = new StreamGeometry();
        using (var ctx = tearGeo.Open())
        {
            ctx.BeginFigure(new Point(x, y), true, true);
            ctx.BezierTo(new Point(x + dir * 6, y + 3), new Point(x + dir * 7, y + 10 + extraLen), new Point(x + dir * 2, y + 11 + extraLen), true, false);
            ctx.BezierTo(new Point(x - dir * 2, y + 9 + extraLen), new Point(x - dir * 1, y + 4), new Point(x, y), true, false);
        }
        tearGeo.Freeze();
        dc.DrawGeometry(Brushes.White, CreatePen(InkColor, 2.0), tearGeo);
    }

    private static void DrawSteamPuff(DrawingContext dc, double cx, double cy, double scale)
    {
        dc.PushTransform(new TranslateTransform(cx, cy));
        dc.PushTransform(new ScaleTransform(scale, scale));

        var puffGeo = new StreamGeometry();
        using (var ctx = puffGeo.Open())
        {
            ctx.BeginFigure(new Point(-10, 4), true, true);
            ctx.BezierTo(new Point(-15, -3), new Point(-9, -12), new Point(-1, -10), true, false);
            ctx.BezierTo(new Point(4, -15), new Point(14, -10), new Point(11, -1), true, false);
            ctx.BezierTo(new Point(15, 5), new Point(8, 12), new Point(1, 9), true, false);
            ctx.BezierTo(new Point(-5, 12), new Point(-13, 9), new Point(-10, 4), true, false);
        }
        puffGeo.Freeze();
        dc.DrawGeometry(Brushes.White, CreatePen(InkColor, 2.0), puffGeo);

        dc.Pop();
        dc.Pop();
    }
}
