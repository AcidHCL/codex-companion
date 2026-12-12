using System;
using System.Windows;
using System.Windows.Media;

namespace DesktopPet.PetGrowth;

// All motion is sampled from elapsed time. A slow frame never lengthens a
// transaction, changes the winner of a game or causes the characters to drift.
internal static partial class RoomPaint
{
    private static readonly Brush Gold = Ui.Brush("#FFCE53"), Vanilla = Ui.Brush("#FFFAE9"),
        Rose = Ui.Brush("#F16B78"), Ink = Ui.Brush("#594338"), Peach = Ui.Brush("#FFE2CC"),
        Shadow = Ui.Brush("#322F1837"), Book = Ui.Brush("#498077"), Shine = Ui.Brush("#CAFFFFFF");

    private static double Ease(double t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * (3 - 2 * t);
    }
    private static double Rise(double t, double from, double to) => Ease((t - from) / (to - from));
    private static double Fade(double t, double a, double b, double c, double d) =>
        Rise(t, a, b) * (1 - Rise(t, c, d));
    private static void Image(DrawingContext dc, ImageSource image, double x, double y, double size, double angle = 0)
    {
        if (size < .01) return;
        if (angle != 0) dc.PushTransform(new RotateTransform(angle, x, y));
        dc.DrawImage(image, new Rect(x - size / 2, y - size / 2, size, size));
        if (angle != 0) dc.Pop();
    }
    private static void Prop(DrawingContext dc, string skin, string id, double x, double y, double size, double angle = 0) =>
        Image(dc, GrowthArt.ImageFor(skin, "prop-" + id), x, y, size, angle);

    private static void Line(DrawingContext dc, Brush brush, double width, double x, double y, double u, double v)
    {
        var pen = new Pen(brush, width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        dc.DrawLine(pen, new Point(x, y), new Point(u, v));
    }
    private static Geometry Shape(string path)
    {
        var shape = Geometry.Parse(path); shape.Freeze(); return shape;
    }
    private static readonly Geometry Heart = Shape("M0 4 C-8 -1 -3 -6 0 -3 C3 -6 8 -1 0 4Z");
    private static readonly Geometry Glint = Shape("M0 -5 Q0 0 -4 0 Q0 0 0 5 Q0 0 4 0 Q0 0 0 -5Z");
    private static void Spark(DrawingContext dc, double x, double y, double size, bool heart)
    {
        if (size <= .01) return;
        dc.PushTransform(new MatrixTransform(size, 0, 0, size, x, y));
        dc.DrawGeometry(heart ? Rose : Gold, new Pen(Vanilla, .7), heart ? Heart : Glint);
        dc.Pop();
    }

    private static void Burst(DrawingContext dc, double x, double y, double t, double scale)
    {
        if (t < 0 || t > 1.3) return;
        for (int i = 0; i < 5; i++)
        {
            double f = Math.Clamp(t - .06 * i, 0, 1);
            double angle = (i - 2) * .6;
            double r = (10 + 31 * (1 - Math.Pow(1 - f, 2))) * scale;
            Spark(dc, x + Math.Sin(angle) * r, y - Math.Cos(angle) * r + 13 * f * f * scale,
                Math.Sin(f * Math.PI) * 1.35 * scale, i % 2 == 0);
        }
    }

    internal static void Room(DrawingContext dc, GrowthProfile p, RoomScene scene, double t)
    {
        string skin = p.SkinId;
        dc.DrawImage(RoomArt.Background(skin, p.RoomNight), new Rect(0, 0, 900, 450));
        if (p.HasWish) Prop(dc, skin, "wish", 70, 136, 64);
        if (p.Wish2Date != null) Prop(dc, skin, "wish2", 148, 136, 64);
        if (p.Wish3Date != null) Prop(dc, skin, "wish3", 70, 216, 64);
        if (p.HasToy) Prop(dc, skin, "toy", 148, 216, 64);
        if (p.HasTool) Prop(dc, skin, "tool", 731, 273, 60);
        if (GrowthPlayRules.CanDecorate(p)) Prop(dc, skin, "desk", 811, 265, 78);
        else if (p.HasPillow) Prop(dc, skin, "pillow", 811, 271, 75);
        if (p.PinnedCard >= 0) Image(dc, GrowthArt.ImageFor(skin, "card" + p.PinnedCard), 845, 79, 70);

        if (scene.Guest != null) Pair(dc, scene, t);
        else
        {
            dc.DrawEllipse(Shadow, null, new Point(450, 395), 94, 13);
            dc.PushTransform(new MatrixTransform(1.95, 0, 0, 1.95, 450 - 72 * 1.95, 398 - 130 * 1.95));
            Solo(dc, scene, t);
            dc.Pop();
        }
    }

    // Authored character sprites use the same 512-pixel canvas. In the
    // 144-unit drawing space the mouth is 67–79, the hands 90 and feet 130.
    private static (double X, double Y) Mouth(string skin) => skin switch
    {
        "claude" => (70, 67), "deepseek" => (72, 76), "gemini" => (72, 74),
        "glm" => (70, 78), "gpt" => (72, 74), "grok" => (76, 78),
        "kimi" => (69, 75), "minimax" => (75, 74), _ => (74, 75)
    };

    internal static void Solo(DrawingContext dc, RoomScene scene, double t)
    {
        string id = scene.Skin;
        var act = scene.Act;
        if (act == LifeAct.Idle || (!scene.Ambient && t >= scene.Duration))
        {
            Image(dc, RoomFrames.Get(id, "idle", t), 72, 72, 144);
            return;
        }
        if (act == LifeAct.Work)
        {
            Image(dc, RoomFrames.Get(id, "working", t), 72, 72, 144);
            return;
        }
        if (act == LifeAct.Nap) { Sleep(dc, scene, t); return; }

        var (mx, my) = Mouth(id);
        // Each character's rhythm has a different upbeat and wind-up.
        double lead = id switch
        {
            "deepseek" => -.14, "minimax" => -.1, "claude" => .12, "qwen" => .14,
            "gpt" => .09, "kimi" => .16, "grok" => -.06, "glm" => .04, _ => 0
        };
        double s = t - lead;
        double show = Fade(t, 0, .48, 3.78, 4.35);
        double bite = Fade(s, .65, 1.18, 1.46, 1.93) + Fade(s, 2.02, 2.47, 2.75, 3.14);
        double lift = act == LifeAct.Drink ? Fade(s, .64, 1.38, 2.46, 3.1) : bite;
        bool feeding = act is LifeAct.Drink or LifeAct.Meal;
        double jump = act == LifeAct.Play ? Math.Max(0, Math.Sin((s - .62) * Math.PI * 1.65)) * show * 6 : 0;
        string clip = act == LifeAct.Gift && s is > 1.3 and < 3.2 ? "bashful" :
            (act == LifeAct.Play && s is > .5 and < 3.1 || s is > 3.05 and < 4.14) ? "happy" : "idle";
        int frame = feeding && lift > .78 ? 4 : feeding && lift > .56 ? 3 : -1;
        double poseTime = clip == "idle" ? t : clip == "bashful" ? s - 1.3 : s > 3 ? s - 3 : s - .5;
        Image(dc, RoomFrames.Get(id, clip, poseTime, frame),
            72, 72 - jump, 144, feeding ? lift * 2.3 : 0);

        if (act == LifeAct.Play) Toss(dc, id, s, show);
        else if (act == LifeAct.Gift) Present(dc, id, scene.Item, s, show);
        else if (act == LifeAct.Drink)
        {
            double x = mx + (1 - lift) * 5;
            double y = 96 - (96 - my - 8) * lift + .8 * Math.Cos(t * 10);
            Cup(dc, id, x, y, 38 * show, -12 * lift, scene.Item == "water");
            if (show > .6)
            {
                Hold(dc, id, 59, 92, x - 11, y + 3, show);
                Hold(dc, id, 85, 92, x + 11, y + 3, show);
            }
            for (int i = 0; i < 3; i++)
            {
                double f = (t * 1.2 + .33 * i) % 1;
                dc.DrawEllipse(Shine, new Pen(Book, .4), new Point(99 + 3 * i + Math.Sin(t * 6), 88 - 22 * f),
                    2.6 * Math.Sin(f * Math.PI) * show, 2.6 * Math.Sin(f * Math.PI) * show);
            }
        }
        else
        {
            double bowl = 101 - lift * 6;
            string meal = scene.Item == "simple" ? "deepseek" : id;
            Prop(dc, meal, "meal", 69, bowl, show * 44);
            // Spoon travels in an arc, then returns empty to the plate.
            double x = mx + 12 * (1 - lift), y = bowl - 6 - (bowl - 6 - my) * lift;
            double curve = Math.Sin(Math.PI * lift);
            x += curve * 8; y -= curve * 3;
            if (show > .01)
            {
                dc.PushOpacity(show);
                Line(dc, Ink, 2.9, x, y + 1, x + 16, y + 5 + curve * 4);
                Line(dc, Gold, 1.35, x, y + 1, x + 16, y + 5 + curve * 4);
                if (s is < 1.28 or > 1.97 and < 2.58)
                    dc.DrawEllipse(meal == "deepseek" ? Brushes.White : Gold, new Pen(Ink, .52), new Point(x, y - 1), 4, 2.6);
                dc.DrawEllipse(Vanilla, new Pen(Ink, .7), new Point(x, y + 1), 4.8, 1.6);
                Hold(dc, id, 59, 92, 54, bowl + 1, 1);
                Hold(dc, id, 85, 92, x + 14, y + 5 + curve * 4, 1);
                dc.Pop();
            }
        }
        Burst(dc, 72, 54, t - 3.02, 1.1);
    }

    private static void Hold(DrawingContext dc, string id, double x, double y, double endX, double endY, double scale)
    {
        double cuffX = x + .65 * (endX - x), cuffY = y + .65 * (endY - y);
        Line(dc, Ink, scale * 12, x, y, cuffX, cuffY);
        Line(dc, QuiltColor(id), scale * 10, x, y, cuffX, cuffY);
        dc.DrawEllipse(Vanilla, new Pen(Ink, .75 * scale), new Point(cuffX, cuffY), scale * 5.35, scale * 5.35);
        dc.DrawEllipse(Peach, new Pen(Ink, .8 * scale), new Point(endX, endY), scale * 4.6, scale * 4.5);
    }

    private static void Cup(DrawingContext dc, string skin, double x, double y, double size, double angle, bool water)
    {
        if (!water) { Prop(dc, skin, "drink", x, y, size, angle); return; }
        if (size < 1) return;
        dc.PushTransform(new MatrixTransform(size / 40, 0, 0, size / 40, x, y));
        dc.PushTransform(new RotateTransform(angle));
        dc.DrawRoundedRectangle(Vanilla, new Pen(Ink, 1.5), new Rect(-10, -11, 20, 24), 5, 5);
        dc.DrawRoundedRectangle(Brushes.LightSkyBlue, null, new Rect(-8, -4, 16, 15), 4, 4);
        Line(dc, Brushes.White, 2, -5, -1, -5, 5);
        dc.Pop(); dc.Pop();
    }

    private static void Toss(DrawingContext dc, string id, double t, double show)
    {
        double u = Math.Clamp((t - .48) / 3.05, 0, 1);
        double toss = Math.Abs(Math.Sin(Math.PI * 2 * u));
        double flight = toss * (2 - toss);
        (double dx, double height, double twist) = id switch
        {
            "deepseek" => (25, 54, 28), "gemini" => (40, 79, 360), "claude" => (24, 38, 20),
            "gpt" => (35, 56, 90), "grok" => (32, 79, 720), "glm" => (29, 44, 0),
            "kimi" => (32, 49, 25), "minimax" => (37, 69, 360), _ => (26, 40, 45)
        };
        double x = 72 + dx * Math.Sin(2 * Math.PI * u);
        double y = 95 - flight * height;
        Prop(dc, id, "toy", x, y, (39 - flight * 6) * show, twist * (twist >= 360 ? u : Math.Sin(4 * Math.PI * u)));
        if (flight > .6) Spark(dc, x + 16, y - 3, 2 * (flight - .6), false);
    }

    private static void Present(DrawingContext dc, string id, string item, double t, double show)
    {
        if (show < .01) return;
        double open = Rise(t, .67, 1.15);
        dc.PushOpacity(show);
        dc.DrawRoundedRectangle(Rose, new Pen(Ink, 1.3), new Rect(51, 105, 42, 24), 3, 3);
        dc.DrawRectangle(Gold, null, new Rect(68, 106, 8, 23));
        dc.PushTransform(new RotateTransform(14 * Math.Sin(Math.PI * open) + open * 4, 96, 105));
        dc.DrawRoundedRectangle(Gold, new Pen(Ink, 1.3), new Rect(48 + 47 * open, 99 + 19 * open - 10 * Math.Sin(Math.PI * open), 48 - 8 * open, 9), 2, 2);
        dc.Pop();
        Prop(dc, id, item == "" ? "wish" : item, 72 + 37 * open, 104 - 46 * open + 3 * Math.Sin(5 * t),
            open * 47, 6 * Math.Sin(t * 4));
        Burst(dc, 81, 84, t - .56, 1);
        dc.Pop();
    }
}
