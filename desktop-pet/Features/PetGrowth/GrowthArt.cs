using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DesktopPet.PetGrowth;

// Small vector emblems shared by the care panel and the optional desktop pin.
// The drawings are frozen and reused. Only the lightweight Image belongs to a view.
internal static partial class GrowthArt
{
    private sealed record IconCanvas(DrawingContext Dc, Brush Ink, Brush Body, Brush Paper, Brush Gold, Brush White)
    {
        private Pen Outline(double w) => new(Ink, w)
        {
            LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round
        };
        internal void Path(string shape, Brush? brush, double line = 2.6) =>
            Dc.DrawGeometry(brush, line <= 0 ? null : Outline(line), Geometry.Parse(shape));
        internal void Dot(double x, double y, double r, Brush b, double line = 0) =>
            Dc.DrawEllipse(b, line > 0 ? Outline(line) : null, new Point(x, y), r, r);
    }

    private static readonly Dictionary<(string, string), DrawingImage> Cache = new();
    internal static FrameworkElement Icon(string skinId, string key, double size)
        => new Image { Source = ImageFor(skinId, key), Width = size, Height = size, IsHitTestVisible = false, Focusable = false };

    internal static DrawingImage ImageFor(string skinId, string key)
    {
        if (!Cache.TryGetValue((skinId, key), out var art))
        {
            art = Draw(skinId, key);
            Cache.Add((skinId, key), art);
        }
        return art;
    }

    private static DrawingImage Draw(string skin, string key)
    {
        var (edge, fill, light) = skin switch
        {
            "deepseek" => ("#22447E", "#5D95ED", "#D9E9FF"),
            "gemini" => ("#58378F", "#B68AF1", "#F3E9FF"),
            "claude" => ("#873D26", "#EB9054", "#FFEBD1"),
            "gpt" => ("#664477", "#AD8DC6", "#F1E9FD"),
            "grok" => ("#55314B", "#B35C7E", "#F9E2D7"),
            "glm" => ("#343E5B", "#7783A6", "#E3E9F2"),
            "kimi" => ("#3F4484", "#8387DE", "#EBECFF"),
            "minimax" => ("#983E37", "#F78668", "#FFE7D5"),
            "qwen" => ("#264971", "#4896B6", "#DCFAFB"),
            _ => ("#345D43", "#79AF93", "#DEF2E7")
        };
        var ink = Ui.Brush(edge);
        var body = Ui.Brush(fill);
        var paper = Ui.Brush(light);
        var gold = Ui.Brush("#FFD471");
        var white = Brushes.White;
        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 64, 64));
            var c = new IconCanvas(dc, ink, body, paper, gold, white);
            void Path(string shape, Brush? brush, double line = 2.6) => c.Path(shape, brush, line);
            void Dot(double x, double y, double r, Brush b, double line = 0) => c.Dot(x, y, r, b, line);
            void Star() => Path("M32 9 L38 23 54 25 42 36 45 52 32 44 19 52 22 36 10 25 26 23 Z", gold);
            void Gem()
            {
                Path("M8 24 L20 12 H44 L56 24 32 52 Z", body);
                Path("M8 24 H56 M32 52 L23 24 32 12 41 24 32 52", null, 2);
                Path("M13 22 L21 14 27 14 21 22 Z M26 22 L32 15 38 22 Z", white, 0);
            }
            void Signature()
            {
                switch (skin)
                {
                    case "deepseek":
                        Path("M30 51 Q30 40 21 37 C11 34 9 25 7 14 Q20 12 28 21 L32 28 Q39 12 57 14 Q56 35 41 38 Q34 40 35 51 Z", body);
                        Path("M12 19 Q22 19 26 28 Q18 23 12 24 Z", white, 0);
                        Dot(37, 11, 3.3, paper, 1.8); Dot(45, 6, 2.1, body); break;
                    case "gemini":
                        Path("M12 33 L10 10 24 19 Q32 15 40 19 L54 10 52 33 Q55 52 32 53 Q9 52 12 33 Z", body);
                        Path("M32 18 Q34 31 46 34 Q34 36 32 49 Q30 36 18 34 Q30 31 32 18 Z", gold, 2); break;
                    case "claude":
                        Path("M7 16 Q19 11 32 19 Q45 11 57 16 V49 Q45 44 32 52 Q19 44 7 49 Z", white);
                        Path("M32 19 V51 M13 27 L25 30 M13 34 L25 37", null, 2);
                        Path("M39 16 V36 L44 31 49 36 V15", body, 2); break;
                    case "gpt": Gem(); break;
                    case "grok":
                        Path("M19 22 Q4 22 7 8 Q15 15 24 14 H40 Q49 15 57 8 Q60 22 45 22", gold);
                        Dot(32, 33, 20, body, 2.6);
                        Path("M24 29 C24 18 41 18 41 28 Q41 32 35 35 L32 40", null, 5);
                        Dot(32, 46, 2.6, ink); break;
                    case "glm":
                        Path("M13 11 H51 V54 H13 Z", white);
                        Path("M23 8 H41 V17 H23 Z", body);
                        Path("M19 29 L24 34 31 24 M36 29 H45 M19 43 L24 47 31 38 M36 43 H45", null, 2.8); break;
                    case "kimi":
                        Path("M38 9 A23 23 0 1 0 54 40 A19 19 0 0 1 38 9 Z", body);
                        Path("M45 12 L48 20 56 23 48 26 45 34 42 26 34 23 42 20 Z", gold, 2); break;
                    case "minimax":
                        Path("M10 23 H54 V52 H10 Z", body);
                        Path("M9 15 L52 6 54 16 11 25 Z", white);
                        Path("M18 14 L25 21 M30 11 L37 18 M41 9 L48 16", null, 2.6);
                        Path("M27 30 V45 L41 37 Z", white, 1.6); break;
                    case "qwen":
                        Path("M32 52 L6 24 Q32 -4 58 24 Z", body);
                        Path("M32 52 L17 16 M32 52 L32 11 M32 52 L47 16", null, 2);
                        Path("M20 39 Q32 26 44 39 L32 52 Z", paper, 2);
                        Dot(32, 51, 3.9, gold, 2); break;
                    default: Star(); break;
                }
            }
            bool loose = key.StartsWith("prop-", StringComparison.Ordinal);
            if (loose) key = key[5..];
            bool pin = key.StartsWith("card", StringComparison.Ordinal);
            if (pin)
            {
                Path("M15 37 L9 61 22 56 28 62 33 41 38 62 46 56 56 60 48 37 Z", body, 2);
                Dot(32, 27, 25, white, 2.3);
                Dot(32, 27, 21.7, gold);
                Dot(32, 27, 18.7, paper, 1.3);
                dc.PushTransform(new MatrixTransform(.68, 0, 0, .68, 10.24, 5.24));
            }
            else if (!loose && key != "desk") Dot(32, 32, 30, paper);
            // The album reuses the corresponding inventory illustration.
            string item = key switch
            {
                "card1" => "wish", "card2" => "drink", "card3" => "tool",
                "card5" => "wish2", "card6" => "wish3", _ => key
            };
            bool custom = item switch
            {
                "meal" or "drink" => DrawSnack(skin, item, c),
                "toy" or "pillow" or "tool" => DrawGear(skin, item, c),
                "wish2" => DrawGift(skin, 2, c),
                "wish3" => DrawGift(skin, 3, c),
                _ => false
            };
            if (!custom) switch (item)
            {
                case "desk": DrawOrnament(skin, c); break;
                case "wish" when skin == "deepseek":
                    dc.PushTransform(new ScaleTransform(.7, .7, 32, 0));
                    Signature();
                    dc.Pop();
                    Path("M8 29 H56 Q52 46 40 49 V54 H24 V49 Q12 46 8 29 Z", white);
                    Path("M12 33 Q20 29 32 35 Q43 40 52 33 Q47 47 32 47 Q18 47 12 33 Z", body, 0); break;
                case "wish" when skin == "gemini":
                    Path("M11 11 H53 V40 L40 53 H11 Z", body);
                    Path("M40 53 V40 H53 Z", white, 2);
                    Path("M18 35 L28 21 42 30 M28 21 L35 36", null, 2);
                    Dot(18, 35, 3.6, white); Dot(28, 21, 4, gold); Dot(42, 30, 3, white); Dot(35, 36, 3, gold); break;
                case "wish" when skin == "claude":
                    Path("M17 9 H47 V55 L32 45 17 55 Z", white);
                    for (int i = 0; i < 5; i++)
                    {
                        double a = Math.PI * (i * .4 - .5);
                        Dot(32 + 7 * Math.Cos(a), 27 + 7 * Math.Sin(a), 5, body, 1.5);
                    }
                    Dot(32, 27, 4, gold, 1.6); break;
                case "wish" when skin == "gpt":
                    Path("M9 30 Q7 13 16 13 H48 Q57 13 55 30 V51 H9 Z", body);
                    Path("M9 30 H55 M17 16 V48 M47 16 V48", null, 2.4);
                    Path("M23 30 L32 20 41 30 32 41 Z", gold); break;
                case "wish" when skin == "grok":
                    Path("M10 19 L40 9 53 45 23 55 Z", body);
                    Path("M20 11 H51 V51 H20 Z", white);
                    Path("M29 26 C29 15 43 15 43 25 Q43 29 37 31 L36 35", null, 4);
                    Dot(36, 42, 2.5, ink); break;
                case "wish" when skin == "glm":
                    Path("M24 32 C25 25 18 22 21 14 Q32 2 43 14 C46 22 39 25 40 32 Z", body);
                    Path("M11 41 Q11 32 20 32 H44 Q53 32 53 41 V46 H11 Z", white);
                    Path("M15 46 H49 V53 H15 Z", body); break;
                case "wish" when skin == "kimi":
                    Path("M7 48 L31 10 56 48 Z", white);
                    Path("M31 10 L37 48 H56 Z", body);
                    Path("M6 32 H26 L49 24", null, 2.6);
                    Path("M30 32 L57 33 57 41 Z", gold, 1.5); break;
                case "meal":
                    Path("M10 31 C10 20 17 18 21 18 Q32 4 43 18 Q55 19 54 31 Z", white);
                    Path("M8 30 H56 Q52 46 40 49 V54 H24 V49 Q12 46 8 30 Z", body);
                    Path("M17 35 L24 42 M21 25 L23 23 M36 20 L39 22", null, 2.4); break;
                case "drink":
                    Path("M33 28 L41 9 H50", null, 3);
                    Path("M15 22 H49 L44 55 H20 Z", white);
                    Path("M18 31 Q24 26 32 31 Q40 36 46 30 L43 53 H21 Z", body, 0);
                    Path("M14 19 H50 V24 H14 Z", gold);
                    Dot(27, 44, 3.5, paper); Dot(36, 38, 2.5, white); break;
                case "pillow":
                    Path("M11 20 Q5 8 20 14 Q32 10 44 14 Q59 8 53 20 Q58 31 53 44 Q59 56 44 50 Q32 54 20 50 Q5 56 11 44 Q6 31 11 20 Z", white);
                    Path("M16 24 Q32 16 48 24 V40 Q32 48 16 40 Z", body, 0);
                    Path("M25 26 H39 L25 38 H39", null, 3); break;
                case "toy":
                    Path("M11 27 Q14 16 25 21 L39 21 Q50 16 53 27 L57 43 Q55 55 44 45 L39 39 H25 L20 45 Q8 55 7 43 Z", body);
                    Path("M16 30 H28 M22 24 V36", null, 3.5);
                    Dot(41, 32, 3.2, white, 1.6); Dot(48, 26, 3.2, gold, 1.6); break;
                case "tool":
                    Path("M21 20 V13 Q21 10 24 10 H40 Q43 10 43 13 V20", null, 4);
                    Path("M8 19 H56 V50 H8 Z", body);
                    Path("M8 19 H56 V30 L32 36 8 30 Z", white);
                    Path("M27 30 H37 V40 H27 Z", gold, 2); break;
                case "wish2":
                    Path("M8 23 L19 36 32 13 45 36 56 23 50 49 H14 Z", gold);
                    Path("M14 43 H50", null, 2);
                    Dot(32, 31, 4, body, 2); Dot(32, 12, 3, body, 2); break;
                case "wish3":
                    Path("M32 53 Q5 38 9 22 C13 9 25 12 32 22 C39 12 51 9 55 22 Q59 38 32 53 Z", body);
                    Path("M31 22 L35 30 44 32 35 35 31 45 28 35 19 32 28 30 Z", gold, 1.6); break;
                case "card0":
                    Dot(32, 33, 20, white, 3);
                    Path("M26 8 H38 M32 19 V33 L42 39", null, 4); break;
                case "card4": Star(); break;
                case "card7":
                    Dot(32, 32, 26, gold);
                    dc.PushTransform(new ScaleTransform(.8, .8, 32, 32)); Signature(); dc.Pop(); break;
                default: Signature(); break;
            }
            if (pin) dc.Pop();
        }
        var image = new DrawingImage(group);
        image.Freeze();
        return image;
    }
}
