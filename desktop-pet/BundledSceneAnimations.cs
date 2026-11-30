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
    public const string DeepSeekRedrawnId = "builtin-deepseek-small-redrawn-24fps";
    public const string GptId = "builtin-gpt-small";

    internal sealed record Definition(string Skin, string Folder, string Chinese, string English)
    {
        public string Id => "builtin-" + Folder;
    }

    private static Definition Classic(string name) =>
        new(name.ToLowerInvariant(), name.ToLowerInvariant() + "-small",
            name + " 小版 · 状态与表情", name + " Small · States and expressions");

    internal static IReadOnlyList<Definition> Packs { get; } =
    [
        new("deepseek", "deepseek-small", "DeepSeek 小版 · 旧版动画（可回档）", "DeepSeek Small · Classic animations (rollback available)"),
        new("deepseek", "deepseek-small-redrawn-24fps", "DeepSeek 小版 · 24 FPS 重绘版", "DeepSeek Small · 24 FPS redrawn animations"),
        new("gpt", "gpt-small", "GPT 小龙娘 · 经典状态动画", "GPT Little Dragon · Classic animations"),
        Classic("Gemini"), Classic("Claude"), Classic("Grok"), Classic("GLM"), Classic("Kimi"), Classic("MiniMax"), Classic("Qwen")
    ];

    private static Definition? FindDefinition(string? skinId, string? packId = null) => Packs.FirstOrDefault(p =>
        string.Equals(p.Skin, skinId, StringComparison.OrdinalIgnoreCase) && (packId == null || p.Id == packId));

    public static bool IsDeepSeekBuiltIn(string? id) => id is DeepSeekId or DeepSeekRedrawnId;
    public static bool IsBuiltIn(string? id) => id != null && Packs.Any(p => p.Id == id);
    public static bool SupportsSkin(string? skinId) => FindDefinition(skinId) != null;
    internal static string? DefaultFolder(string skinId) => FindDefinition(skinId)?.Folder;

    public static SceneAnimationPack? FindForSkin(string skinId, string? packId = null)
    {
        var definition = FindDefinition(skinId, packId);
        if (definition == null) return null;
        string manifest = Path.Combine(AppContext.BaseDirectory, "assets", "scenes", definition.Folder,
            definition.Skin + "-small.petanim.json");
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
