using System;
using System.Windows;
using System.Windows.Media;

namespace DesktopPet.PetGrowth;

internal static partial class RoomPaint
{
    private static readonly Geometry Quilt = Shape("M23 103 Q72 92 121 103 L128 129 Q72 136 16 129 Z");
    private static readonly Geometry Seam = Shape("M22 109 Q72 99 122 109");
    private static readonly Geometry Leaf = Shape("M0 0 C-11 -11 -29 -13 -48 -9 L-48 43 Q-23 39 0 51Z");
    private static Brush QuiltColor(string id) => id switch
    {
        "deepseek" => Brushes.SteelBlue, "gemini" => Brushes.MediumPurple, "gpt" => Brushes.Plum,
        "grok" => Brushes.PaleVioletRed, "claude" => Brushes.SandyBrown, "minimax" => Brushes.Coral,
        "kimi" => Brushes.CornflowerBlue, "glm" => Brushes.LightSlateGray, _ => Brushes.LightSeaGreen
    };

    private static void Sleep(DrawingContext dc, RoomScene scene, double t)
    {
        string id = scene.Skin;
        double sleep = Rise(t, .1, 1) * (scene.Ambient ? 1 : 1 - Rise(t, 5, 6));
        double breath = 1.2 * Math.Cos(t * 2.7);
        Prop(dc, id, "pillow", 60, 93, 120 * sleep, -12);
        int eyes = sleep > .74 ? 4 : sleep > .38 ? 3 : 0;
        dc.PushClip(new RectangleGeometry(new Rect(0, 0, 144, 144 - 19 * sleep)));
        Image(dc, RoomFrames.Get(id, "idle", t, eyes), 72 - sleep * 6, 72 + (13 + breath) * sleep,
            144, -10 * sleep);
        dc.Pop();
        if (sleep <= 0) return;
        dc.PushOpacity(sleep);
        dc.PushTransform(new TranslateTransform(0, 26 * (1 - sleep) + breath));
        dc.DrawGeometry(QuiltColor(id), new Pen(Ink, 1.4), Quilt);
        dc.DrawGeometry(null, new Pen(Vanilla, 5), Seam);
        for (int i = 0; i < 5; i++) Spark(dc, 32 + i * 20, 117 + (i % 2) * 5, .8, false);
        dc.Pop();
        for (int i = 0; i < 3; i++)
        {
            double u = (t / 3 + i / 3.0) % 1;
            dc.PushOpacity(Math.Sin(Math.PI * u));
            double x = 111 + 6 * Math.Sin(5 * u), y = 57 - 44 * u, w = 4 + u * 6;
            foreach (var ink in new[] { Vanilla, Book })
            {
                double stroke = ink == Vanilla ? 4.5 : 2;
                Line(dc, ink, stroke, x, y, x + w, y - 1);
                Line(dc, ink, stroke, x + w, y - 1, x, y + w);
                Line(dc, ink, stroke, x, y + w, x + w, y + w - 1);
            }
            dc.Pop();
        }
        dc.Pop();
    }

    private static void Pair(DrawingContext dc, RoomScene scene, double elapsed)
    {
        var host = scene.Skin;
        var guest = scene.Guest!;
        double t = elapsed - scene.Entrance;
        double enter = scene.Arrival ? Rise(elapsed, 0, 1.28) : 1;
        double cheers = scene.Act == LifeAct.Tea ? Fade(t, .6, 1.45, 1.7, 2.41) : 0;
        double left = 450 - 138 * enter + 50 * cheers, right = 1040 - 452 * enter - 50 * cheers;
        double height = 266;
        // The host takes a step aside. The guest walks in from the door,
        // then each responds in turn, using that pet's own hand-drawn poses.
        void Pet(string id, double x, bool visitor)
        {
            double clock = t - (visitor ? 2.15 : .06);
            bool walking = t < (visitor ? -.02 : -.17);
            bool responding = clock is >= 0 and < 1.65;
            string action = walking ? "walk-left" : responding ?
                (scene.Act == LifeAct.Share && visitor ? "bashful" : "happy") : "idle";
            double lean = responding ? Math.Sin(Math.PI * clock / 1.65) : 0;
            double y = 398 - 58 * height / 144 - 8 * Math.Sin(Math.PI * cheers);
            int eyes = scene.Act == LifeAct.Tea && t is > 2.51 and < 3.23 ? 4 : -1;
            dc.DrawEllipse(Shadow, null, new Point(x, 395), 86, 12);
            Image(dc, RoomFrames.Get(id, action, walking ? elapsed : responding ? clock : elapsed + (visitor ? .81 : 0), eyes),
                x, y, height, (visitor ? -4 : 4) * lean);
        }
        Pet(host, left, false);
        Pet(guest, right, true);
        if (t is < 0 or > 5.6) return;
        double show = Fade(t, 0, .55, 4.52, 5.52);
        if (scene.Act == LifeAct.Tea)
        {
            double sip = Fade(t, 1.82, 2.56, 3.27, 3.9);
            for (int i = 0; i < 2; i++)
            {
                var skin = i == 0 ? host : guest;
                double direction = i == 0 ? 1 : -1;
                var (mx, my) = Mouth(skin);
                double center = i == 0 ? left : right;
                double x = center + direction * (8 * (1 - sip) + 57 * cheers) + (mx - 72) * 1.85 * (1 - cheers);
                double y = 335 - 34 * cheers - (335 - (398 - (130 - my) * 1.85) - 13) * sip;
                Cup(dc, skin, x, y, 81 * show, direction * (14 * cheers - 10 * sip), false);
                if (show > .1)
                {
                    dc.PushOpacity(show);
                    Hold(dc, skin, center + direction * 24, 326, x + direction * (18 - 36 * cheers), y + 7, 1.85);
                    dc.Pop();
                }
                if (show > .2)
                    for (int k = 0; k < 3; k++)
                    {
                        double f = (t * .96 + k / 3.0) % 1;
                        dc.DrawEllipse(Shine, null, new Point(x + 6 * Math.Sin(5 * f + i), y - 27 - f * 22),
                            Math.Sin(f * Math.PI) * 3, 5 * Math.Sin(f * Math.PI));
                    }
            }
            Burst(dc, 450, 274, t - 1.28, 1.7);
        }
        else if (scene.Act == LifeAct.Together)
        {
            // Two hand-offs, with separate release and catch times. At equal
            // time steps the toy follows a parabola under constant gravity.
            for (int i = 0; i < 2; i++)
            {
                double u = Math.Clamp((t - .54 - i * 1.88) / 1.25, 0, 1);
                double x = (i == 0 ? left : right) + (i == 0 ? 1 : -1) * (30 + 216 * u);
                double y = 333 - 4 * 207 * u * (1 - u) + 4 * i;
                if (i == 0 && t > 2.16) continue;
                if (i == 1 && t < 2.16) continue;
                double exchange = i == 0 ? 1 - Rise(t, 1.92, 2.16) : Rise(t, 2.16, 2.4);
                Prop(dc, i == 0 ? host : guest, "toy", x, y, 86 * show * exchange, (i == 0 ? 1 : -1) * 360 * u);
                Burst(dc, x, 300, t - 1.79 - i * 1.88, 1.5);
            }
        }
        else
        {
            dc.PushTransform(new TranslateTransform(450, 309 + (1 - show) * 40));
            dc.PushOpacity(show);
            double open = .24 + .76 * show;
            for (int i = 0; i < 2; i++)
            {
                dc.PushTransform(new ScaleTransform(i == 0 ? open : -open, 1));
                dc.DrawGeometry(Vanilla, new Pen(Book, 6), Leaf);
                for (int k = 0; k < 4; k++) Line(dc, Peach, 3, -38, k * 9 + 3, -10, k * 9 + 8);
                dc.Pop();
            }
            double turn = Math.Cos(t * 3.1);
            if (Math.Abs(turn) > .008)
            {
                dc.PushTransform(new ScaleTransform(turn * open, 1));
                dc.DrawGeometry(Vanilla, new Pen(Peach, 2), Leaf);
                dc.Pop();
            }
            dc.Pop(); dc.Pop();
            double page = (t * .45) % 1;
            double scale = Math.Sin(page * Math.PI);
            Prop(dc, t < 2.22 ? host : guest, "wish", 450, 280 - 88 * page, 83 * show * scale, 8 * Math.Sin(t * 5));
            Spark(dc, 417, 196, scale * 2, false);
            Spark(dc, 482, 217, scale * 2, false);
        }
        Burst(dc, 450, 176, t - 4.12, 2.5);
    }
}
