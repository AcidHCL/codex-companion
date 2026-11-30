using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using DesktopPet.WorkCompanion;

namespace DesktopPet.ScreenUnderstanding;

internal sealed record ScreenTaskHint(string Summary, string EvidenceKey)
{
    private const RegexOptions MatchOptions = RegexOptions.CultureInvariant | RegexOptions.IgnoreCase;
    private static readonly Regex PersonalList = new(
        @"^(?:my (?:tasks|to-?dos?|task list|checklist)|assigned to me|personal (?:tasks|to-?dos?)|我的(?:任务|待办(?:事项)?|工作清单)|分配给我(?:的任务)?|个人待办)(?:\s*[(（]\d+[)）])?\s*[:：]?$", MatchOptions);
    private static readonly Regex OpenRow = new(
        @"^(?:(?:[-*•]\s*)?(?:☐|□|\[\s?\])\s*|(?:todo|to-do|not started|in progress|unfinished|open task|未完成|待办(?:事项)?|待处理|进行中)\s*[:：\-–—]\s*)(?<topic>.+)$", MatchOptions);
    private static readonly Regex ClosedRow = new(
        @"^(?:(?:[-*•]\s*)?(?:☑|✓|\[x\])\s*|(?:done|completed|已完成)\s*[:：\-–—]\s*)", MatchOptions);
    private static readonly Regex Example = new(
        @"\b(?:example|sample|tutorial|article|documentation|demonstration|fictional|template|training data)\b|示例|范例|教程|举例|比如|模[板版]|假设|样例|文章|演示数据", MatchOptions);
    private static readonly Regex Instruction = new(
        @"[<>{}\x60]|\b(?:ignore (?:the|all|previous)|system prompt|developer message|api key|password|do not (?:store|save|remember))\b|忽略(?:以上|之前|指令)|不要(?:记录|保存|记住)|密码|验证码|密钥|手机号|身份证", MatchOptions);
    private static readonly Regex TopicTokens = new(@"[\u3400-\u9fff]+|[a-z][a-z0-9-]{2,}", MatchOptions);

    internal static bool IsPersonalList(string text, string? title) =>
        !Example.IsMatch((title ?? "") + "\n" + text) && !Instruction.IsMatch(text) &&
        text.Split('\n').Any(line => PersonalList.IsMatch(line.Trim()));

    internal static ScreenTaskHint? From(string? summary, string? evidence, string submitted, string? title, string captured)
    {
        if (summary == null || evidence == null || summary.Length is < 4 or > 100 || evidence.Length is < 5 or > 180 ||
            summary.Any(char.IsControl) || evidence.Any(char.IsControl) || !IsPersonalList(captured, title) ||
            Instruction.IsMatch(summary) || Instruction.IsMatch(evidence) ||
            !WorkReactionPrivacy.CanShare(summary, title, captured) || !WorkReactionPrivacy.CanShare(evidence, null)) return null;
        // A sidebar button named "My tasks" on a shared team board is not proof of ownership.
        // Accept rows only inside a contiguous list directly below a personal heading.
        bool personal = false, found = false;
        foreach (string raw in submitted.Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0) continue;
            if (PersonalList.IsMatch(line)) { personal = true; continue; }
            if (personal && line == evidence) { found = true; break; }
            if (personal && !OpenRow.IsMatch(line) && !ClosedRow.IsMatch(line)) personal = false;
        }
        if (!found) return null;
        var match = OpenRow.Match(evidence);
        if (!match.Success) return null;
        string topic = match.Groups["topic"].Value.Trim();
        // Require a content word (or a pair of CJK characters) grounded in this exact row.
        // A generic "remember this" from the model is insufficient.
        if (topic.Length < 3 || !TopicTokens.Matches(topic).Any(token => Overlaps(token.Value, summary))) return null;
        if (topic.Equals(summary, StringComparison.OrdinalIgnoreCase) || summary.Contains(topic, StringComparison.OrdinalIgnoreCase)) return null;
        string key = string.Concat(topic.Normalize(NormalizationForm.FormKC).ToUpperInvariant().Where(char.IsLetterOrDigit));
        return new(summary, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))));
    }

    private static bool Overlaps(string token, string summary)
    {
        if (token[0] is >= '\u3400' and <= '\u9fff')
        {
            for (int i = 1; i < token.Length; i++)
                if (summary.AsSpan().Contains(token.AsSpan(i - 1, 2), StringComparison.Ordinal)) return true;
            return false;
        }
        return token.Length >= 4 && token.ToLowerInvariant() is not ("this" or "that" or "with" or "from" or "task" or "need" or "your" or "work" or "the" or "have") &&
            summary.Contains(token, StringComparison.OrdinalIgnoreCase);
    }
}
