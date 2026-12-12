using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DesktopPet;

// Built-in skin defaults live with the application and never need to be imported
// into the user's library. Only registered IDs can resolve a bundled pack or file path.
internal static class BundledSceneAnimations
{
    public const string DeepSeekId = "builtin-deepseek-small";
    public const string DeepSeekClassicAngerId = DeepSeekId + "-classic-anger";
    public const string DeepSeekClassicId = "builtin-deepseek-small-classic";
    public const string DeepSeekRedrawnId = "builtin-deepseek-small-redrawn-24fps";
    public const string GptId = "builtin-gpt-small";

    internal sealed record Definition(string Skin, string Folder, string Chinese, string English, string Suffix = "")
    {
        public string Id => "builtin-" + Folder + Suffix;
        public string Manifest => Skin + "-small" + Suffix + ".petanim.json";
    }

    internal static IReadOnlyList<Definition> Packs { get; } = BuildDefinitions();

    private static IReadOnlyList<Definition> BuildDefinitions()
    {
        var packs = new List<Definition>();
        foreach (string name in new[] { "DeepSeek", "GPT", "Gemini", "Claude", "Grok", "GLM", "Kimi", "MiniMax", "Qwen" })
        {
            string skin = name.ToLowerInvariant();
            string folder = skin + "-small";
            packs.Add(new(skin, folder, name + " · 48 FPS 待机、工作与生气", name + " · 48 FPS idle, work and anger"));
            packs.Add(new(skin, folder, name + " · 仅生气用旧版", name + " · Classic anger only", "-classic-anger"));
            packs.Add(new(skin, folder, name + " · 经典动画", name + " · Classic animations", "-classic"));
            if (skin == "deepseek")
                packs.Add(new(skin, "deepseek-small-redrawn-24fps", "DeepSeek · 24 FPS 重绘版", "DeepSeek · 24 FPS redrawn animations"));
        }
        return packs.AsReadOnly();
    }

    private static Definition? FindDefinition(string? skinId, string? packId = null) => Packs.FirstOrDefault(p =>
        string.Equals(p.Skin, skinId, StringComparison.OrdinalIgnoreCase) && (packId == null || p.Id == packId));

    public static bool IsDeepSeekBuiltIn(string? id) => id is DeepSeekId or DeepSeekClassicAngerId or DeepSeekClassicId or DeepSeekRedrawnId;
    public static bool IsBuiltIn(string? id) => id != null && Packs.Any(p => p.Id == id);
    public static bool SupportsSkin(string? skinId) => FindDefinition(skinId) != null;
    internal static string? DefaultFolder(string skinId) => FindDefinition(skinId)?.Folder;

    public static SceneAnimationPack? FindForSkin(string skinId, string? packId = null)
    {
        var definition = FindDefinition(skinId, packId);
        if (definition == null) return null;
        string manifest = Path.Combine(AppContext.BaseDirectory, "assets", "scenes", definition.Folder, definition.Manifest);
        if (!File.Exists(manifest)) return null;
        var pack = new SceneAnimationCatalog().Validate(manifest, definition.Id, L.T(definition.Chinese, definition.English));
        string[] states = { "idle", "working", "walk-left", "walk-right", "fall", "land", "drag",
            "happy", "angry", "startled", "bashful", "jump-left", "jump-right", "climb-left", "climb-right", "climb-top-left", "climb-top-right" };
        if (definition.Skin == "deepseek") states = states.Concat(new[] { "sing", "token-come", "bowl-tap", "bowl-tap-eager", "dance", "dance-2", "dance-3", "fireworks", "bangyou-dance" }).ToArray();
        if (!string.Equals(pack.SkinId, skinId, StringComparison.OrdinalIgnoreCase) ||
            pack.Actions.Count != states.Length || states.Any(state => !pack.Actions.ContainsKey(state)))
            throw new InvalidDataException(definition.Skin + L.T(" 内置动画包的角色或状态不完整。", " bundled animation pack has incomplete character or state data."));
        // Localize only the built-in overlay, not imported/custom pack content.
        if (L.IsEnglish && pack.Actions.TryGetValue("sing", out var singing) && singing.Thoughts != null)
            singing.Thoughts.Title = "DeepSeek is thinking…";
        return pack;
    }
}
