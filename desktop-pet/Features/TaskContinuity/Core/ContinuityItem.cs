using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using DesktopPet.WorkCompanion;

namespace DesktopPet.TaskContinuity;

internal enum ContinuityState { Open, Snoozed, Muted, Completed }
internal enum ContinuityFeedback { Later, Mute, Done, Resume }
internal sealed record ContinuityItem(string Id, string Summary, string App, bool HasTitle,
    ContinuityState State, DateTimeOffset UpdatedAt, long Version);

internal sealed record ContinuityScope
{
    private ContinuityScope(string key) => Key = key;
    internal string Key { get; }

    internal static ContinuityScope From(string endpointScope, string personaKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(endpointScope);
        ArgumentException.ThrowIfNullOrWhiteSpace(personaKey);
        return new(ContinuityKeys.Hash(endpointScope.Trim() + "\0" + personaKey.Trim().ToLowerInvariant()));
    }
}

internal sealed record ContinuityScene
{
    private ContinuityScene(string key, string app, bool hasTitle) => (Key, App, HasTitle) = (key, app, hasTitle);
    internal string Key { get; }
    internal string App { get; }
    internal bool HasTitle { get; }

    // Empty start pages and editor welcome tabs give no evidence of a specific project.
    private static readonly HashSet<string> GenericTitles = new(StringComparer.OrdinalIgnoreCase)
    {
        "new tab", "new window", "untitled", "welcome", "home", "start page", "about:blank",
        "新标签页", "新建标签页", "新窗口", "无标题", "欢迎", "主页", "起始页",
        "chrome", "google chrome", "microsoft edge", "mozilla firefox", "visual studio code",
        "microsoft visual studio", "文件资源管理器", "file explorer"
    };
    private static readonly Regex UntitledDocument = new(
        @"^(?:untitled|document|book|presentation|无标题|未命名|文档|工作簿|演示文稿)[ _-]*[0-9]+$",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase | RegexOptions.NonBacktracking);

    internal static ContinuityScene? From(string app, string? title)
    {
        string name = (app ?? "").Trim().ToLowerInvariant();
        if (name.EndsWith(".exe", StringComparison.Ordinal)) name = name[..^4];
        if (name.Length is < 1 or > 80 || name is "." or ".." ||
            name.Any(c => !(char.IsLetterOrDigit(c) || c is ' ' or '.' or '_' or '-' or '!'))) return null;

        // A recognized game is a useful scene even with title capture disabled.
        // Browsers, editors, launchers and unknown apps need a specific context.
        if (CompanionActivityClassifier.Classify(name) == WorkActivity.Game)
            return new(ContinuityKeys.Hash("app\0" + name), name, false);
        if (string.IsNullOrWhiteSpace(title) || title.Length > 600 || title.Any(char.IsControl)) return null;
        string context = title.Normalize(NormalizationForm.FormKC).Trim().TrimStart('*', '●').Trim();
        string[] parts = context.Split(new[] { " - ", " — ", " – " }, StringSplitOptions.TrimEntries);
        if (parts[0].Length == 0 || string.Equals(context, name, StringComparison.OrdinalIgnoreCase)) return null;
        // VS Code normally formats titles as "file - workspace - Visual Studio Code".
        // Key the workspace, so opening another file in it still counts as a return.
        // For ambiguous titles (a separator inside the file/workspace name), retain
        // the full hash rather than confusing two workspaces with the same suffix.
        bool project = (name is "code" or "code - insiders" or "cursor") && parts.Length == 3 &&
            (parts[^1].StartsWith("Visual Studio Code", StringComparison.OrdinalIgnoreCase) ||
             parts[^1].Equals("Cursor", StringComparison.OrdinalIgnoreCase));
        string label = project ? parts[1] : parts[0];
        if (label.Length < 2 || GenericTitles.Contains(label) || UntitledDocument.IsMatch(label)) return null;
        if (project) context = label;
        return new(ContinuityKeys.Hash("window\0" + name + "\0" + context.ToUpperInvariant()), name, true);
    }
}

internal static class ContinuityKeys
{
    internal static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    internal static bool IsReference(string? value) => !string.IsNullOrWhiteSpace(value) && value.Length <= 128 && !value.Any(char.IsControl);
    internal static bool SafeSummary(string value) => value.Length is >= 2 and <= 160 &&
        !value.Any(char.IsControl) && WorkReactionPrivacy.CanShare(value, null);
    internal static string Topic(string summary)
    {
        string normalized = summary.Normalize(NormalizationForm.FormKC).Trim().ToLowerInvariant();
        foreach (string prefix in new[] { "下次继续", "回头继续", "继续", "continue working on ", "continue ", "finish " })
            if (normalized.StartsWith(prefix, StringComparison.Ordinal)) { normalized = normalized[prefix.Length..]; break; }
        return string.Concat(normalized.Where(char.IsLetterOrDigit));
    }
}
