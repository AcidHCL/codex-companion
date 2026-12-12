using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace DesktopPet.PetGrowth;

// The room stage places its occupants in a 900 × 450 coordinate system. The
// shelf tops (164, 244) and side table (299) stay put across decor changes.
internal static class RoomArt
{
    private static readonly Dictionary<(string, bool), ImageSource> Cache = new();

    internal static ImageSource Background(string skin, bool night)
    {
        lock (Cache)
        {
            if (Cache.TryGetValue((skin, night), out var cached)) return cached;
            var room = new DrawingGroup { ClipGeometry = new RectangleGeometry(new Rect(0, 0, 900, 450)) };
            using (var dc = room.Open()) new Painter(dc, skin, night).Paint();
            var image = new DrawingImage(room);
            image.Freeze();
            return Cache[(skin, night)] = image;
        }
    }

    private sealed class Painter
    {
        private readonly DrawingContext _dc;
        private readonly string _skin, _ink, _accent, _light;
        private readonly bool _night;
        private readonly Dictionary<string, SolidColorBrush> _brushes = new();
        private const string Cream = "#FFF7DA", Gold = "#FFCC6A", Honey = "#CA874B", Dark = "#5A4764";

        internal Painter(DrawingContext dc, string skin, bool night)
        {
            _dc = dc; _skin = skin; _night = night;
            (_ink, _accent, _light) = skin switch
            {
                "gemini" => ("#6456A5", "#AC98DF", "#EAE5FF"),
                "claude" => ("#9D533D", "#EE9E63", "#FFEDD4"),
                "gpt" => ("#66417F", "#A37BC0", "#F3E8FF"),
                "grok" => ("#68394E", "#C86D78", "#FCE3D1"),
                "glm" => ("#324F70", "#789FB4", "#E4F1F2"),
                "kimi" => ("#485195", "#8D96E1", "#DFE7FF"),
                "minimax" => ("#A43A3F", "#F87D68", "#FFE2C7"),
                "qwen" => ("#315975", "#5FB0A3", "#E1F7EA"),
                _ => ("#3463A1", "#72B7DF", "#DCF3FF")
            };
        }

        private SolidColorBrush Brush(string color)
        {
            if (!_brushes.TryGetValue(color, out var result))
            {
                result = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
                result.Freeze();
                _brushes.Add(color, result);
            }
            return result;
        }

        private LinearGradientBrush Fade(string top, string bottom, double angle = 90) =>
            new(Brush(top).Color, Brush(bottom).Color, angle);
        private Pen Edge(string color, double w) => new(Brush(color), w)
        {
            StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round
        };
        private void Box(double x, double y, double width, double height, string fill, double radius = 0,
            string? border = null, double line = 3) => _dc.DrawRoundedRectangle(Brush(fill),
                border == null ? null : Edge(border, line), new Rect(x, y, width, height), radius, radius);
        private void Oval(double x, double y, double rx, double ry, string? fill, string? edge = null, double w = 3) =>
            _dc.DrawEllipse(fill == null ? null : Brush(fill), edge == null ? null : Edge(edge, w), new Point(x, y), rx, ry);
        private void Stroke(double x, double y, double x2, double y2, string color, double thickness = 3) =>
            _dc.DrawLine(Edge(color, thickness), new Point(x, y), new Point(x2, y2));
        private void Path(string data, string? fill, string? edge = null, double width = 3) =>
            _dc.DrawGeometry(fill == null ? null : Brush(fill), edge == null ? null : Edge(edge, width), Geometry.Parse(data));
        private void Glow(double x, double y, double rx, double ry, string color)
        {
            var c = Brush(color).Color;
            _dc.DrawEllipse(new RadialGradientBrush(c, Color.FromArgb(0, c.R, c.G, c.B)), null, new Point(x, y), rx, ry);
        }

        private void Spark(double x, double y, double r, string fill = Cream)
        {
            _dc.PushTransform(new TranslateTransform(x, y));
            _dc.PushTransform(new ScaleTransform(r / 10, r / 10));
            Path("M0 -12 Q1 -1 10 0 Q1 1 0 12 Q-1 1 -10 0 Q-1 -1 0 -12Z", fill);
            _dc.Pop(); _dc.Pop();
        }

        internal void Paint()
        {
            // Back wall, picture rail and paneling.
            _dc.DrawRectangle(Fade(_accent, _light), null, new Rect(0, 0, 900, 450));
            for (int i = 0; i < 900; i += 33)
                Box(i, 0, 16, 257, "#16FFFFFF");
            Box(0, 0, 900, 15, _ink);
            Box(0, 12, 900, 4, Cream);
            Box(0, 17, 900, 5, "#22453E5A");
            Box(0, 253, 900, 57, _light);
            Box(0, 248, 900, 8, _ink);
            Box(0, 247, 900, 4, Cream);
            for (int x = 0; x < 900; x += 40) Stroke(x, 258, x, 300, "#24796070");
            Box(0, 295, 900, 13, _accent);
            Box(0, 304, 900, 4, _ink);
            Floor();
            Window();
            Shelves();
            Table();
            Plant();
            Signature();
            // Cool reflected light at night; keep the warm pendant in front.
            if (_night)
            {
                Box(0, 0, 900, 450, "#6211143F");
                Glow(430, 128, 315, 250, "#254D91FF");
            }
            else
            {
                Glow(445, 307, 377, 171, "#40FFFFCF");
                Path("M302 310 H565 L445 450 H75Z", "#14FFFFFF");
            }
            Pendant();
        }

        private void Floor()
        {
            bool cool = _skin is "kimi" or "glm" or "gpt" or "gemini";
            _dc.DrawRectangle(Fade(cool ? "#BAA4C8" : "#D99B78", cool ? "#F7DDDA" : "#F7D3A6"),
                null, new Rect(0, 308, 900, 142));
            for (int i = -6; i <= 6; i++)
            {
                Stroke(450 + i * 72, 309, 450 + i * 121, 450, "#27613C55", 2);
                int d = (i + 6) % 3;
                Stroke(450 + i * (78 + d * 16), 327 + 45 * d, 450 + (i + 1) * (78 + d * 16), 327 + 45 * d, "#22613C55", 2);
            }
            Box(0, 308, 900, 7, "#22573452");
            Oval(450, 384, 317, 60, "#38664856");
            Oval(450, 380, 316, 58, _ink);
            Oval(450, 378, 314, 57, _accent);
            Oval(450, 378, 299, 52, Cream);
            Oval(450, 378, 294, 49, _light);
            Oval(450, 378, 273, 40, null, "#23796074", 2);
            for (int i = -4; i <= 4; i++)
                Spark(450 + i * 47, 431 - 0.78 * i * i, 4.3, _ink);
        }

        private void Window()
        {
            Geometry opening = _skin switch
            {
                "qwen" or "kimi" => new EllipseGeometry(new Point(450, 148), 147, 134),
                "gemini" => Geometry.Parse("M225 237 V183 C225 -34 675 -34 675 183 V237Z"),
                "gpt" => Geometry.Parse("M247 230 V109 Q262 70 324 53 Q362 65 379 87 Q387 44 450 18 Q513 44 521 87 Q538 65 576 53 Q638 70 653 109 V230Z"),
                "claude" => Geometry.Parse("M254 225 V85 Q254 39 306 39 H594 Q646 39 646 85 V225Z"),
                "minimax" => new RectangleGeometry(new Rect(211, 46, 478, 192), 12, 12),
                "grok" or "glm" => new RectangleGeometry(new Rect(242, 48, 418, 184), 8, 8),
                _ => new RectangleGeometry(new Rect(246, 50, 409, 181), 82, 82)
            };
            _dc.PushTransform(new TranslateTransform(2, 8));
            _dc.DrawGeometry(null, Edge("#34533B63", 29), opening);
            _dc.Pop();
            _dc.DrawGeometry(null, Edge(_ink, 25), opening);
            _dc.DrawGeometry(null, Edge(_skin == "gpt" ? Gold : Cream, 15), opening);
            _dc.DrawGeometry(null, Edge(_ink, 5), opening);
            _dc.PushClip(opening);
            bool space = _skin is "gemini" or "kimi";
            string sky = _night ? "#24305D" : _skin switch
            {
                "gemini" => "#6162BF", "kimi" => "#8594D6", "claude" => "#71BDD7",
                "grok" => "#BD8599", "qwen" => "#83C9CA", _ => "#64C2ED"
            };
            _dc.DrawRectangle(Fade(sky, _night ? "#8D83B7" : space ? "#FFDBED" : "#FFF1CC"), null, new Rect(206, 0, 495, 295));
            if (space || _night)
            {
                var rng = new Random(74);
                for (int i = 0; i < 62; i++)
                    Spark(rng.Next(215, 678), rng.Next(35, 182), rng.Next(1, 5));
            }
            if (_skin is not ("gemini" or "qwen"))
            {
                double x = _skin is "qwen" or "kimi" ? 529 : 572;
                double y = _skin is "qwen" or "kimi" ? 92 : 103;
                Glow(x, y, 75, 75, "#8DFFDF92");
                Oval(x, y, 26, 26, _night || space ? Cream : "#FFDC74");
                if (_night || space) Oval(x - 9, y - 8, 23, 23, _night ? "#4B507F" : "#A8A5D7");
            }
            if (!space)
            {
                Cloud(312, 88, .85);
                Cloud(503, 125, .56);
            }
            switch (_skin)
            {
                case "deepseek": case "minimax": Coast(); break;
                case "gemini": Planets(); break;
                case "glm": case "grok": Skyline(); break;
                default: Hills(); break;
            }
            Path("M226 255 L342 8 H368 L251 255Z M282 255 L399 8 H448 L330 255Z", "#1DFFFFFF");
            if (_skin is "gpt" or "glm" or "claude" or "grok")
            {
                foreach (int x in new[] { 376, 521 }) Stroke(x, 25, x, 235, Cream, 8);
                if (_skin != "gpt") Stroke(224, 108, 680, 108, Cream, 6);
                if (_skin == "grok")
                    for (int y = 46; y < 111; y += 18) Box(225, y, 450, 11, _ink);
            }
            if (_skin == "qwen")
            {
                // A passing shower over the garden bridge.
                Cloud(515, 72, .66);
                var rain = new Random(57);
                for (int i = 0; i < 36; i++)
                {
                    int x = rain.Next(312, 593), y = rain.Next(27, 196);
                    Stroke(x, y, x - 4, y + 10, "#84FFFFFF", 2);
                }
                Path("M310 188 H355 V74 H307 M307 176 H341 V97 H307 M590 188 H545 V74 H593 M593 176 H559 V97 H593", null, _ink, 5);
            }
            _dc.Pop();
            if (_skin is not ("qwen" or "kimi"))
            {
                Box(229, 234, 444, 12, _ink, 6);
                Box(229, 231, 444, 8, Cream, 4);
            }
        }

        private void Cloud(double x, double y, double scale)
        {
            _dc.PushTransform(new TranslateTransform(x, y));
            _dc.PushTransform(new ScaleTransform(scale, scale));
            Path("M-62 9 Q-63 -10 -37 -10 C-33 -38 14 -43 20 -12 Q50 -22 58 9Z", _night ? "#44568B" : "#F9F9EB");
            _dc.Pop(); _dc.Pop();
        }

        private void Coast()
        {
            _dc.DrawRectangle(Fade(_night ? "#5F77AB" : "#57BCCF", _night ? "#354B82" : "#257EB4"), null,
                new Rect(210, 150, 480, 110));
            for (int i = 0; i < 16; i++)
            {
                int x = 220 + (i * 197) % 429, y = 156 + (i * 33) % 59;
                Stroke(x, y, x + 6 + i % 5 * 5, y, "#88E6FFFF", 2);
            }
            if (_skin == "minimax")
            {
                Path("M210 178 Q258 181 343 208 T693 196 V248 H210Z", "#FFE0A6");
                Path("M650 235 Q643 140 597 113", null, "#8B6153", 13);
                Path("M597 113 Q614 69 674 101 Q625 99 597 119 Q646 110 658 152 Q629 122 596 117 Q565 131 545 170 Q548 127 590 111 Q557 106 519 126 Q537 88 590 106 Q551 98 554 67 Q590 77 597 113Z", "#318579");
                Path("M280 137 Q299 118 324 137 L324 139 H280Z", "#FF765C");
                Stroke(302, 138, 302, 183, Honey, 3);
                return;
            }
            Path("M292 153 Q322 151 350 153 L340 164 H303Z", "#D16F58");
            Stroke(318, 115, 318, 155, Dark);
            Path("M314 118 L290 148 H314Z M323 123 L343 148 H323Z", Cream);
            Path("M515 190 Q548 147 582 173 Q607 185 618 167 Q600 163 602 143 Q624 142 630 154 Q638 137 650 138 Q654 166 627 169 Q623 195 600 197Z",
                _night ? "#172D59" : "#396FA7");
            Oval(545, 180, 3, 3, Cream);
            Path("M555 156 Q550 138 539 145 M560 155 Q563 135 574 141", null, Cream, 4);
        }

        private void Planets()
        {
            _dc.PushTransform(new RotateTransform(-23, 327, 126));
            Oval(327, 126, 41, 41, "#FFC695");
            Path("M289 111 Q330 126 364 110 M292 143 Q335 156 360 143", null, "#EF987F", 7);
            Path("M286 120 C232 149 417 145 367 120", null, "#FDE9C2", 7);
            _dc.Pop();
            Path("M528 116 L561 123 L581 82 L619 135 L606 169 L550 155Z", null, "#BBDDFFFF", 1.7);
            foreach (var (x, y) in new[] { (528, 116), (561, 123), (581, 82), (619, 135), (606, 169), (550, 155) })
                Spark(x, y, 8);
            Cloud(440, 214, 1.25); Cloud(617, 224, 1.5);
        }

        private void Skyline()
        {
            var rng = new Random(923);
            for (int x = 239; x < 660; x += 40)
            {
                int y = rng.Next(111, 196);
                Box(x, y, 39, 145, _night ? "#354269" : _skin == "glm" ? "#789DB9" : "#93617C", 3);
                Stroke(x + 6, y, x + 6, y - 14, Dark, 2);
                for (int j = 0; j < 4; j++)
                    for (int k = 0; k < 3; k++)
                        Box(x + 5 + 11 * k, y + 10 + j * 18, 7, 11, rng.Next(3) == 1 ? Gold : "#51F8FFFD", 1);
            }
        }

        private void Hills()
        {
            string far = _night ? "#5B6294" : _skin switch
            {
                "qwen" => "#6FB7B4", "claude" => "#F0A66D", _ => "#A8A5DE"
            };
            Path("M207 179 Q255 118 276 124 T323 125 Q350 92 385 144 T453 142 Q467 106 489 133 T549 174 Q621 97 677 145 V241 H203Z", far);
            Path("M209 158 Q272 118 375 177 T590 174 Q644 144 679 160 V285 H206Z",
                _night ? "#434878" : _skin switch { "qwen" => "#398B87", "claude" => "#CA7450", _ => "#7073BA" });
            if (_skin == "qwen")
            {
                Path("M291 193 Q424 172 616 195 V300 H296Z", _night ? "#52619A" : "#90CDCD");
                Path("M358 210 Q442 134 535 210", null, _ink, 8);
                Path("M359 192 Q447 111 535 192", null, _ink, 3);
                for (int i = -3; i <= 3; i++) Stroke(446 + i * 22, 152 + i * i * 2.7, 446 + i * 22, 174 + i * i * 2.7, _ink, 3);
                Path("M298 185 Q379 168 392 220 Q368 238 298 226Z M600 182 Q516 171 500 218 Q539 241 600 227Z",
                    _night ? "#273A61" : "#52988B");
                Path("M399 232 H428 M449 225 H476 M471 246 H522", null, "#78ECFFFF", 3);
            }
            if (_skin == "gpt" || _skin == "claude")
                foreach (var (x, y) in new[] { (281, 126), (316, 96), (593, 155), (554, 139) })
                {
                    int height = _skin == "gpt" ? 49 : 22;
                    Box(x, y + 10, 31, 160, _night ? "#746B91" : Cream);
                    _dc.PushTransform(new TranslateTransform(x, y + 10));
                    _dc.PushTransform(new ScaleTransform(1, height / 40d));
                    Path("M-5 0 L15 -40 L36 0Z", _ink);
                    _dc.Pop(); _dc.Pop();
                    Box(x + 11, y + 20, 8, 14, Gold, 3);
                    Box(x + 11, y + 50, 8, 14, Gold, 3);
                }
            if (_skin == "claude")
                Path("M246 195 Q264 166 291 188 Q327 160 358 188 Q399 174 430 214 Q468 177 514 192 Q533 171 550 192 Q578 174 599 190 Q632 158 658 181 V227 H246Z",
                    _night ? "#453353" : "#9C5943");
        }

        private void Shelves()
        {
            Box(24, 80, 176, 186, "#2D56405A", 16);
            Box(19, 73, 179, 188, Cream, 17, _ink, 4);
            for (int row = 0; row <= 1; row++)
            {
                int y = 91 + row * 80;
                Box(31, y, 155, 74, _light, 8, _accent, 3);
                Box(32, y, 153, 11, "#17482754", 5);
                Stroke(110, y + 2, 110, y + 71, "#19482754", 2);
                Box(15, y + 73, 187, 12, _ink, 6);
                Box(15, y + 71, 187, 8, _accent, 4);
                foreach (int x in new[] { 70, 148 }) Oval(x, y + 69, 28, 3, "#3053425E");
            }
            Box(14, 68, 189, 16, _ink, 8);
            Box(14, 67, 189, 9, Gold, 5);
            Box(36, 71, 144, 3, Cream, 1);
            if (_skin == "gemini")
            {
                Path("M69 69 L71 26 L103 46 L141 26 L146 69Z", _ink, _ink);
                Oval(108, 63, 35, 25, _ink);
                Oval(95, 58, 6, 8, Cream);
                Oval(121, 58, 6, 8, Cream);
                Spark(108, 71, 6, Gold);
            }
            else
            {
                for (int i = -1; i <= 1; i++)
                {
                    int x = 108 + i * 37, y = i == 0 ? 52 : 60;
                    Oval(x, y, i == 0 ? 22 : 8, i == 0 ? 22 : 8, _ink, Cream);
                    if (i != 0) Spark(x, y, 4, Gold);
                }
                ShelfCrest();
            }
        }

        private void ShelfCrest()
        {
            switch (_skin)
            {
                case "claude":
                    for (int i = 0; i < 5; i++)
                        Oval(108 + 8 * Math.Cos(i * Math.PI * .4), 52 + 8 * Math.Sin(i * Math.PI * .4), 5, 5, Cream);
                    Oval(108, 52, 5, 5, Gold);
                    break;
                case "gpt":
                    Path("M94 45 L103 51 L108 40 L114 51 L122 45 L118 62 H98Z", Gold);
                    break;
                case "grok":
                    Oval(108, 52, 13, 13, Gold);
                    foreach (var (x, y) in new[] { (102, 46), (115, 52), (106, 59) }) Oval(x, y, 3, 3, Dark);
                    break;
                case "glm":
                    Box(98, 39, 20, 26, Cream, 3);
                    Box(102, 36, 12, 6, Gold, 2);
                    Path("M102 53 L106 58 L114 48", null, _ink);
                    break;
                case "kimi":
                    Oval(108, 52, 14, 14, Gold);
                    Oval(113, 47, 11, 11, _ink);
                    Spark(114, 48, 6);
                    break;
                case "minimax":
                    Path("M101 38 L122 52 L101 66Z", Cream);
                    break;
                case "qwen":
                    Oval(102, 48, 9, 9, Dark, Gold, 1);
                    Oval(113, 56, 9, 9, Cream, _ink, 1);
                    break;
                default:
                    Path("M108 66 Q109 55 95 52 Q90 47 92 41 Q103 40 108 49 Q113 40 125 41 Q123 53 114 54 Q111 57 113 66Z", Cream);
                    break;
            }
        }

        private void Table()
        {
            Oval(785, 373, 122, 18, "#38574159");
            foreach (int x in new[] { 715, 838 })
                Box(x, 344, 16, 30, Honey, 5, _ink);
            Box(698, 304, 172, 54, _light, 11, _ink, 4);
            for (int i = 0; i <= 1; i++)
            {
                Box(707 + i * 79, 315, 75, 34, _accent, 5, _ink);
                Box(712 + i * 79, 318, 63, 4, "#88FFFFFF", 2);
                Oval(744 + i * 79, 331, 6, 5, Gold, _ink, 2);
            }
            Box(686, 298, 195, 14, Cream, 7, _ink, 4);
            Box(693, 304, 182, 5, Gold, 2);
            Oval(781, 295, 44, 4, "#28543B5C");
        }

        private void Plant()
        {
            Oval(82, 382, 80, 12, "#38574159");
            _dc.PushTransform(new TranslateTransform(69, 340));
            foreach (int angle in new[] { -76, 65, -44, 24, -6 })
            {
                _dc.PushTransform(new RotateTransform(angle));
                Path("M0 12 Q-38 -23 0 -68 Q27 -26 0 12Z", angle < 0 ? "#3E8472" : "#69B193", "#376E6A", 2.5);
                Stroke(0, 12, -3, -46, "#C1D98C", 2);
                _dc.Pop();
            }
            Path("M-32 -6 L-26 34 Q-25 43 -10 43 H12 Q27 43 27 34 L33 -6Z", _accent, _ink, 4);
            Box(-37, -11, 74, 14, Cream, 6, _ink, 4);
            Spark(0, 23, 12);
            _dc.Pop();
        }

        private void Books(int x, int y, bool files)
        {
            for (int i = 0; i < 6; i++)
            {
                int h = files ? 54 : 34 + i * 7 % 24;
                int left = x + 16 * i;
                Box(left, y - h, 15, h, i % 3 == 0 ? _accent : i % 3 == 1 ? Cream : Gold, 3, _ink, 2);
                Box(left + 4, y - h + 6, 7, 14, files ? "#FFF4D3" : _ink, 1);
                Stroke(left + 3, y - 8, left + 12, y - 8, _ink, 2);
            }
        }

        private void Curtain(bool mirrored)
        {
            if (mirrored) _dc.PushTransform(new MatrixTransform(-1, 0, 0, 1, 900, 0));
            Path("M198 0 H360 Q325 86 234 148 Q273 176 281 260 Q239 246 207 260 L213 143Z", _accent, _ink, 4);
            Path("M220 0 L218 143 Q234 220 221 251 L207 260 L213 143 L198 0Z M297 0 Q289 87 222 148 Q263 62 255 0Z M234 148 Q268 167 281 260 L259 252 Q250 183 234 148Z", _ink);
            Path("M206 140 L237 145 L235 157 L205 152Z", Gold, Honey, 2);
            Stroke(213, 147, 198, 188, Honey, 3);
            Oval(196, 185, 5, 8, Gold, _ink, 2);
            if (mirrored) _dc.Pop();
        }

        private void Signature()
        {
            if (_skin is "gpt" or "minimax" or "grok") { Curtain(false); Curtain(true); }
            if (_skin is "gemini" or "gpt" or "minimax")
            {
                int top = _skin == "gemini" ? 216 : _skin == "gpt" ? 206 : 210;
                Box(704, top, 146, 9, _ink, 4);
                Box(711, top, 132, 3, Gold, 1);
            }
            switch (_skin)
            {
                case "gemini":
                    // Brass telescope on a tripod, aimed out of the domed window.
                    Path("M785 134 L742 216 M785 134 L827 216 M785 134 V212", null, _ink, 8);
                    _dc.PushTransform(new RotateTransform(23, 785, 130));
                    Box(718, 106, 85, 40, _accent, 8, _ink, 5);
                    Box(709, 98, 19, 55, Gold, 4, _ink, 4);
                    Box(800, 113, 36, 26, Cream, 3, _ink, 4);
                    Box(832, 110, 10, 30, _ink, 2);
                    Stroke(740, 116, 788, 116, Cream, 4);
                    _dc.Pop();
                    Oval(785, 138, 12, 12, Gold, _ink, 4);
                    Spark(708, 62, 16);
                    Spark(744, 51, 9);
                    break;
                case "claude":
                    Books(716, 207, false);
                    Box(704, 208, 139, 9, _ink, 4);
                    Path("M829 174 L784 118 Q763 76 800 48 Q829 67 826 96 L816 102 L828 103Z", Cream, _ink);
                    Stroke(797, 83, 829, 191, _ink, 3);
                    Box(813, 181, 26, 26, _ink, 5);
                    Box(811, 173, 30, 10, Gold, 4, _ink, 2);
                    for (int i = 0; i <= 4; i++)
                    {
                        double a = i * Math.PI * .4;
                        Oval(735 + 13 * Math.Cos(a), 85 + 13 * Math.Sin(a), 9, 9, Cream);
                    }
                    Oval(735, 85, 8, 8, Gold, Honey, 2);
                    break;
                case "gpt":
                    Box(718, 97, 118, 84, _ink, 25, Gold, 6);
                    Box(707, 135, 135, 71, _accent, 9, _ink, 5);
                    for (int i = 0; i < 8; i++)
                        Oval(723 + i * 15, 131 + i % 3 * 4, 9, 6, Gold, Honey, 2);
                    Box(707, 145, 135, 9, Gold, 4);
                    foreach (int x in new[] { 722, 816 }) Box(x, 151, 10, 55, Gold, 3);
                    Path("M773 154 L790 170 L773 191 L757 170Z", _ink, Cream, 3);
                    Path("M746 113 L762 95 H790 L805 113 L775 145Z", "#AA89E9", Cream);
                    Path("M746 113 H805 M775 145 L765 113 L774 95 L786 113 L775 145", null, Cream, 2);
                    Spark(753, 99, 18); Spark(804, 80, 9);
                    break;
                case "grok":
                    Box(717, 67, 119, 142, "#C78164", 7, _ink, 5);
                    foreach (var (x, y, rotation) in new[] { (724, 85, -8), (780, 78, 12), (754, 142, 6) })
                    {
                        _dc.PushTransform(new RotateTransform(rotation, x + 18, y + 22));
                        Box(x, y, 41, 49, Cream);
                        Box(x + 4, y + 4, 33, 32, Dark);
                        Oval(x + 22, y + 20, 10, 10, Gold);
                        Oval(x + 20, y + 15, 2, 2, _ink);
                        Oval(x + 26, y + 21, 2, 2, _ink);
                        Oval(x + 20, y + 25, 2, 2, _ink);
                        _dc.Pop();
                    }
                    Path("M743 87 L796 78 L773 145Z", null, "#C7314C", 2);
                    foreach (var (x, y) in new[] { (743, 87), (796, 78), (773, 145) })
                        Oval(x, y, 5, 5, _ink, Cream, 1);
                    break;
                case "glm":
                    Box(705, 66, 129, 148, _ink, 8);
                    Box(712, 73, 115, 64, _light, 4);
                    Books(718, 137, true);
                    for (int i = 0; i < 4; i++)
                    {
                        int x = 712 + i % 2 * 59, y = 143 + i / 2 * 33;
                        Box(x, y, 56, 30, _accent, 4);
                        Box(x + 13, y + 6, 30, 13, Cream, 2);
                        Box(x + 19, y + 22, 18, 4, _ink, 2);
                    }
                    break;
                case "kimi":
                    Stroke(708, 10, 708, 86, Cream, 2);
                    Cloud(712, 105, .94);
                    foreach (int x in new[] { 668, 711, 756 })
                    {
                        int y = x == 711 ? 183 : 157;
                        Stroke(x, 111, x, y, Cream, 2);
                        Spark(x, y, 15, Gold);
                    }
                    Books(123, 348, false);
                    Box(117, 347, 107, 10, _ink, 5);
                    Spark(241, 100, 18); Spark(276, 135, 9);
                    break;
                case "minimax":
                    Stroke(763, 148, 747, 210, _ink, 7);
                    Stroke(763, 148, 787, 210, _ink, 7);
                    Path("M785 125 L829 104 V157 L785 143Z", Gold, _ink, 4);
                    Box(718, 111, 78, 52, _ink, 9);
                    foreach (int x in new[] { 735, 782 })
                    {
                        Oval(x, 93, 23, 23, _accent, _ink, 4);
                        foreach (var (dx, dy) in new[] { (-9, -8), (9, -8), (-9, 8), (9, 8) })
                            Oval(x + dx, 93 + dy, 5, 5, Cream);
                    }
                    Spark(741, 138, 13, Gold);
                    break;
                case "qwen":
                    Path("M707 206 V59 M735 205 V84 M762 204 V44", null, _ink, 6);
                    for (int i = 0; i < 3; i++)
                    {
                        int x = 707 + i * 27;
                        foreach (int y in new[] { 94, 134, 174 })
                        {
                            Stroke(x - 4, y, x + 4, y, Gold, 2);
                            _dc.PushTransform(new TranslateTransform(x, y));
                            _dc.PushTransform(new RotateTransform((i + y / 40) % 2 == 0 ? -20 : 32));
                            Path("M0 0 Q22 -30 55 -11 Q30 -14 0 0Z M0 0 Q-8 -26 -36 -22 Q-15 -14 0 0Z", "#358D74");
                            _dc.Pop(); _dc.Pop();
                        }
                    }
                    Box(695, 194, 83, 20, Cream, 8, _ink);
                    break;
                default:
                    // Striped life ring and a set of soup spoons.
                    Oval(764, 110, 46, 46, Cream, _ink, 5);
                    for (int angle = 0; angle < 360; angle += 90)
                    {
                        _dc.PushTransform(new RotateTransform(angle, 764, 110));
                        Path("M750 66 Q764 62 778 66 L773 87 H755Z", "#E57058");
                        _dc.Pop();
                    }
                    Oval(764, 110, 23, 23, _light, _ink, 4);
                    Stroke(711, 168, 823, 168, _ink, 6);
                    foreach (int x in new[] { 731, 767, 804 })
                    {
                        Stroke(x, 168, x, 201, _ink, 5);
                        Oval(x, 203, x == 767 ? 11 : 7, 11, Cream, _ink, 3);
                    }
                    break;
            }
        }

        private void Pendant()
        {
            Stroke(857, 0, 857, 73, _ink, 6);
            if (_night) Glow(853, 105, 181, 201, "#89FFC057");
            if (_skin == "qwen")
            {
                Stroke(857, 96, 857, 139, Gold, 4);
                Box(850, 126, 14, 25, "#DA6653", 5);
                Oval(857, 83, 26, 35, _night ? Gold : "#DC6748", _ink, 3);
                Box(839, 44, 36, 9, _ink, 3);
                Box(839, 113, 36, 9, _ink, 3);
                return;
            }
            Oval(857, 100, 13, 13, _night ? "#FFFCD7" : Gold, Honey, 2);
            Path("M827 94 Q841 81 839 65 Q856 47 875 65 Q873 81 887 94Z", _accent, _ink, 4);
            Box(827, 91, 60, 8, _night ? Gold : Cream, 4);
            if (_night) Glow(857, 107, 48, 48, "#98FFEC91");
        }
    }
}
