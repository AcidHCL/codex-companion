using System;
using System.Linq;
using System.Text.RegularExpressions;
using DesktopPet.WorkCompanion;

namespace DesktopPet.TaskContinuity;

internal static class ContinuityChatLanguage
{
    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    private static readonly Regex PrivateOrReported = new(
        @"(?:不要|别|不用|不许|不想).{0,20}(?:记住|记下|记录|保存|记到|记进|提醒|写入记忆|存入)|不(?:用|需要)再?做|不想再做|(?:不必|无需)继续|保密|密码|密钥|验证码|银行卡|手机号|住址|例如|比如说|举个例|假设|假如|如果|(?:请|帮我)翻译|翻译[：:]|转述|[“”「」『』""\x60]|\b(?:(?:do not|don['’]t|never)\s+(?:save|remember|store|keep|record|retain|remind)|off the record|keep this private|no longer need|for example|suppose|imagine|translate this|password|api key)\b", Options);
    private static readonly Regex AskNextVisit = new(
        @"^(?:(?:请|麻烦)?(?:请你|帮我)?(?:下次|下回)(?:回来|打开(?:它|这里)|回到这里)?(?:的?时候|时)?[,， ]*(?:请)?(?:提醒|叫)我(?:继续|接着)?[：: ]*|(?:please\s+)?(?:next time(?: I (?:come back|return))?[, ]+(?:please\s+)?remind me to\s+|remind me (?:next time|when I (?:return|come back)) to\s+)(?:continue\s+)?)(?<task>.+)$", Options);
    private static readonly Regex AskAfterFact = new(
        @"[,，;；。.!！]\s*(?:(?:下次|下回)(?:回来)?(?:时|的时候)?[，, ]*(?:提醒|叫)我(?:继续|接着做|一下)?|(?:please\s+)?remind me (?:next time|when I (?:come back|return)))$", Options);

    // A short declarative clause about a specific unfinished activity. Keep only its task text.
    private static readonly Regex EnglishAction = new(
        @"^(?:I\s+(?:still\s+(?:need|have|want)\s+to|(?:haven['’]t|have not|didn['’]t|did not)\s+(?:yet\s+)?(?:finished?|completed?)|(?:have|had)\s+yet\s+to)|I(?:['’]m| am)\s+(?:still\s+working on|halfway through|partway through))\s+(?<task>.+?)(?:\s+yet)?$", Options);
    private static readonly Regex EnglishSubject = new(
        @"^(?<task>(?:my|the|our|this|these|those|both)\s+.+?)\s+(?:(?:is|are)\s+(?:still\s+)?(?:unfinished|incomplete|half[- ]finished)|(?:still\s+)?needs?\s+(?:finishing|completing))$", Options);
    private static readonly Regex DeferredTask = new(
        @"^(?:(?:我|我们)?(?:下次|回头|明天)(?:回来)?再(?:接着|继续)(?<task>.+)|(?:let['’]s (?:leave|save)|I['’]ll (?:leave|save))\s+(?<task>.+?)\s+(?:for later|for next time|until tomorrow))$", Options);
    private static readonly Regex ChineseProgress = new(
        @"(?:(?:还没(?:有)?|尚未|仍未|还需(?:要)?|还得|还(?:差|剩|有).{1,24}(?:没|要))\s*(?:完成|比较|比对|比完|做|弄|写|看|读|整理|处理|设计|分析|检查|测试|测完|改|审|调|画|剪|练|玩|打完|跑|修|翻译|准备|收尾|编|算)|没.{1,8}完|(?:做|写|读|看|整理|画|研究|练|玩)(?:到|了)一半|(?:未完成|待完成)(?:的(?:事项|任务))?[：:])", Options);
    private static readonly Regex ThirdParty = new(@"^(?:(?:我|我们)的?)?(?:同事|朋友|老板|同学|邻居|客户|别人|他们|她们|他|她|你们|你)|(?:听说|他说|她说|并非|并不是|是不是|有没有)", Options);
    private static readonly Regex Generic = new(
        @"^(?:我|我们|我的|这|那|个|些|件|项|点|还|没|有|尚|未|仍|要|需|得|做|写|看|读|完|成|好|一半|任务|事情|事|东西|工作|这个|那个|一下|继续|接着|the |this |that |my |it|some |work|task|one|thing|finish|complete|completing|finishing|working on|\s)+$", Options | RegexOptions.NonBacktracking);
    private static readonly Regex Later = new(
        @"^(?:(?:好[,， ]*|这次先不了[,， ]*|先不用[,， ]*)?(?:下次|下回|改天|稍后|晚点|回头)(?:回来)?再?(?:提(?:醒我?|这件事)?|问我?|说|聊|叫我)(?:一下|这件事)?(?:吧|就好|好了|啦)?|(?:maybe |please )?(?:next time|not now|ask me (?:again )?(?:later|next time)|remind me (?:again )?(?:later|next time)|bring (?:it|this) up (?:later|next time)))$", Options);
    private static readonly Regex Mute = new(
        @"^(?:(?:这件事|这项任务|这个)?(?:请)?(?:以后)?(?:别|不要|不用|不必)再?(?:提醒|提|问)(?:我)?(?:这件事|这项任务|这个|这事)?(?:了|啦)?|(?:please )?(?:(?:don['’]t|do not|never) (?:remind|ask) me(?: (?:about (?:this|that)(?: task)?|again|anymore))*|stop reminding me(?: about (?:this|that)(?: task)?)?))$", Options);
    private static readonly Regex Done = new(
        @"^(?:(?:这件事|这项任务|这个|我)?(?:已经|都|刚刚|刚)?(?:完成|做完|弄完|搞定|结束)(?:了|啦|了呀)?|(?:already )?(?:done|finished|completed)|I(?:['’]ve| have)? (?:already )?(?:finished|completed) (?:it|this|that)(?: task)?|it['’]s done)$", Options);

    internal static ContinuityFeedback? Feedback(string input)
    {
        if (input.Length > 100) return null;
        string text = TrimEnd(input);
        if (Mute.IsMatch(text)) return ContinuityFeedback.Mute;
        if (Later.IsMatch(text)) return ContinuityFeedback.Later;
        return Done.IsMatch(text) ? ContinuityFeedback.Done : null;
    }

    internal static string? ExplicitReminder(string input)
    {
        if (!CanExtract(input) || input.Contains('?') || input.Contains('？')) return null;
        string text = TrimEnd(input);
        var match = AskNextVisit.Match(text);
        if (match.Success)
        {
            string task = match.Groups["task"].Value.Trim();
            return task.IndexOfAny("。.!！；;，,".ToCharArray()) < 0 && Specific(task) ? task : null;
        }
        match = AskAfterFact.Match(text);
        return match.Success ? UnfinishedTask(text[..match.Index]) : null;
    }

    internal static string? UnfinishedTask(string input)
    {
        if (!CanExtract(input)) return null;
        foreach (Match part in Regex.Matches(input, @"[^，,;；。.!！?？]+[，,;；。.!！?？]?"))
        {
            string sentence = part.Value.Trim();
            if (sentence.EndsWith('?') || sentence.EndsWith('？')) continue;
            sentence = TrimEnd(sentence).TrimEnd(',', '，', ';', '；').Trim();
            if (sentence.Length is < 3 or > 120) continue;
            var match = EnglishAction.Match(sentence);
            if (!match.Success) match = EnglishSubject.Match(sentence);
            if (!match.Success) match = DeferredTask.Match(sentence);
            if (match.Success)
            {
                string task = match.Groups["task"].Value.Trim();
                if (Specific(task)) return task;
            }
            if (ChineseProgress.IsMatch(sentence) && !ThirdParty.IsMatch(sentence) &&
                !Regex.IsMatch(sentence, @"(?:吗|么|呢[？?]|是不是|(?:已经|终于).{0,14}(?:完成|搞定|做完))") &&
                Specific(sentence)) return sentence;
        }
        return null;
    }

    private static bool CanExtract(string text) => text.Length is >= 3 and <= 600 &&
        !text.Any(char.IsControl) && !PrivateOrReported.IsMatch(text) && WorkReactionPrivacy.CanShare(text, null);

    private static bool Specific(string task) => task.Length is >= 3 and <= 120 &&
        task.Count(char.IsLetter) >= 3 && !Generic.IsMatch(task) && !Feedback(task).HasValue;

    private static string TrimEnd(string text) => text.Trim().TrimEnd('。', '.', '！', '!', '～', '~').TrimEnd();
}
