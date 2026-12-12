using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Media.Imaging;

namespace DesktopPet.PetGrowth;

// Only use the bundled transparent artwork. Reading the classic manifest
// here avoids creating extra WebView instances or changing the selected pack.
internal static class RoomFrames
{
    private static readonly string[] Poses = ["idle", "working", "happy", "bashful", "walk-left", "walk-right"];
    private sealed record Clip(string[] Files, int[] Ends)
    {
        internal string At(double seconds, int pose)
        {
            if (pose >= 0) return Files[Math.Min(pose, Files.Length - 1)];
            int ms = (int)(Math.Max(0, seconds) * 1000 % Ends[^1]);
            int i = 0;
            while (ms >= Ends[i]) i++;
            return Files[i];
        }
    }

    private static Dictionary<string, Clip> Load(string skin)
    {
        var folder = BundledSceneAnimations.DefaultFolder(skin) ?? throw new InvalidDataException();
        var root = Path.Combine(AppContext.BaseDirectory, "assets", "scenes", folder);
        string manifest = Path.Combine(root, folder + "-classic.petanim.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(manifest));
        var clips = new Dictionary<string, Clip>();
        foreach (string action in Poses)
        {
            var clip = doc.RootElement.GetProperty("actions").GetProperty(action).GetProperty("loop");
            var paths = clip.GetProperty("frames").EnumerateArray().Select(x => x.GetString()!).ToArray();
            int[] times = clip.GetProperty("durationsMs").EnumerateArray().Select(x => x.GetInt32()).ToArray();
            if (paths.Length is < 1 or > 64 || times.Length != paths.Length) throw new InvalidDataException();
            for (int i = 0; i < paths.Length; i++)
            {
                string name = Path.GetFileName(paths[i]);
                if (paths[i] != $"frames/{action}/{name}" || !name.EndsWith(".png", StringComparison.Ordinal) ||
                    name[..^4].Any(c => !char.IsAsciiLetterOrDigit(c)) || times[i] is < 1 or > 5000)
                    throw new InvalidDataException();
                paths[i] = Path.Combine(root, "frames", action, name);
                if (i > 0) times[i] += times[i - 1];
            }
            clips.Add(action, new Clip(paths, times));
        }
        return clips;
    }

    // UI thread only. Bound decoded artwork even when visiting all nine rooms.
    private static readonly Dictionary<string, Dictionary<string, Clip>> Clips = new();
    private static readonly Dictionary<string, BitmapImage> Decoded = new();
    private static readonly Queue<string> Order = new();
    internal static BitmapImage Get(string skin, string action, double seconds, int pose = -1)
    {
        if (!Clips.TryGetValue(skin, out var clips)) Clips[skin] = clips = Load(skin);
        var file = clips[action].At(seconds, pose);
        if (Decoded.TryGetValue(file, out var result)) return result;
        result = AssetLoader.Load(file, 288);
        if (Order.Count >= 64) Decoded.Remove(Order.Dequeue());
        Order.Enqueue(file);
        return Decoded[file] = result;
    }

    internal static void Clear() { Decoded.Clear(); Order.Clear(); }
    internal static void Check(Action<bool, string> check)
    {
        foreach (var skin in SkinCatalog.Load(AppContext.BaseDirectory))
        {
            var clips = Load(skin.Id);
            check(clips["idle"].Files.Length >= 6 && clips["happy"].Files.Length >= 4 &&
                clips["bashful"].Files.Length >= 4 && clips.Values.All(c => c.Files.All(File.Exists)),
                "room_frame_set_" + skin.Id);
        }
    }
}
