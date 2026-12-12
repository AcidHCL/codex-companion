using System;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace DesktopPet.PetGrowth;

internal enum GrowthTopic { Meal, Drink, Nap, Play, Wish, Status }
internal enum GrowthEvent { WorkFinished, FocusFinished, NapFinished, Ate, Drank, Played, Gifted, Equipped }

// This lane borrows the selected connection. Its only output is display text.
// Neither the ordinary conversation prompt nor user-provided text enters it.
internal static class GrowthExpression
{
    internal sealed record Prompt(string Instruction, string Source, GrowthTopic Topic, string? Item, bool Low, bool English);

    internal static async Task<string?> GenerateAsync(IOllamaClient client, string model, GrowthProfile p,
        GrowthTopic topic, GrowthEvent? recentEvent, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (Build(p, topic, recentEvent) is not { } prompt) return null;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(10));
        try
        {
            string? response = await BackgroundModelRequests.GenerateTextAsync(client, model,
                prompt.Instruction, prompt.Source, deadline.Token, requireWholeSource: true).ConfigureAwait(false);
            deadline.Token.ThrowIfCancellationRequested();
            return Validate(prompt, response);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException && !GraphicsFailure.IsFatal(ex))
        {
            // Caller cancellation discards the whole event. A provider timeout,
            // unavailable model or malformed reply simply uses the local line.
            ct.ThrowIfCancellationRequested();
            return null;
        }
    }

    internal static Prompt? Build(GrowthProfile p, GrowthTopic topic, GrowthEvent? recentEvent)
    {
        // Never serialize the profile. Send one qualitative need or preference,
        // and at most one known event. No balance, counts, timestamps or IDs.
        if (topic == GrowthTopic.Status)
            topic = GrowthModule.LowestNeed(p with { NotifiedMask = 0 }) switch
            {
                1 => GrowthTopic.Meal, 2 => GrowthTopic.Drink, 4 => GrowthTopic.Nap, 8 => GrowthTopic.Play,
                _ => GrowthTopic.Status
            };
        string? item = null;
        bool low = false;
        string source;
        switch (topic)
        {
            case GrowthTopic.Meal:
                low = p.Food <= 30;
                item = GrowthCast.For(p.SkinId).Meal;
                source = low ? L.T($"肚子饿了，想吃{item}。", $"I'm hungry and would love {item}.")
                    : L.T($"只聊最爱吃的{item}，没有饿。", $"I like {item}. Talk only about this preference.");
                break;
            case GrowthTopic.Drink:
                low = p.Water <= 30;
                item = GrowthTheme.For(p.SkinId).Drink;
                source = low ? L.T($"有些渴了，想喝白水或{item}。", $"I'm thirsty and would enjoy water or {item}.")
                    : L.T($"只聊最爱喝的{item}，没有口渴。", $"I like {item}. Talk only about this preference.");
                break;
            case GrowthTopic.Nap:
                low = p.Energy <= 30;
                source = low ? L.T("困了，想打个盹。", "I'm sleepy and would like a nap.")
                    : L.T("聊聊小睡的乐趣。", "Talk about enjoying a nap.");
                break;
            case GrowthTopic.Play:
                low = p.Fun <= 30;
                source = low ? L.T("有点无聊，想一起玩。", "I'm bored and would love to play together.")
                    : L.T("聊聊一起玩的乐趣。", "Talk about enjoying playtime together.");
                break;
            case GrowthTopic.Wish:
                if (p.Wish3Date.HasValue) return null;
                item = !p.HasWish ? GrowthCast.For(p.SkinId).Wish : p.Wish2Date.HasValue
                    ? GrowthTheme.For(p.SkinId).Wish3 : GrowthTheme.For(p.SkinId).Wish2;
                source = L.T($"期待有一天能拥有{item}。", $"My next wish is {item}.");
                break;
            case GrowthTopic.Status:
                source = L.T("现在状态还好，没有急需。", "I feel fine and have no urgent needs.");
                break;
            default: return null;
        }
        string? recent = recentEvent switch
        {
            GrowthEvent.WorkFinished => L.T("工作告一段落", "finished working"),
            GrowthEvent.FocusFinished => L.T("结束了专注", "finished focusing"),
            GrowthEvent.NapFinished => L.T("小睡醒来", "woke from a nap"),
            GrowthEvent.Ate => L.T("吃过东西", "had a bite to eat"),
            GrowthEvent.Drank => L.T("喝过东西", "had a drink"),
            GrowthEvent.Played => L.T("一起玩过", "played together"),
            GrowthEvent.Gifted => L.T("收到过礼物", "received a gift"),
            GrowthEvent.Equipped => L.T("换上装备", "put on gear"),
            _ => null
        };
        if (recent != null) source += L.T($" 最近的事是{recent}。", $" Recently I {recent}.");
        string instruction = PetPersona.BehaviorCharacter(p.SkinId) + "\n" + L.T(
            "用第一人称说一句自然的简体中文，最多四十字。只表达给出的感受、喜好或心愿，保留所选物品的完整名称。可以轻轻呼应最近的事，不编造经历。不要命令、催促、交易、报数、宣称做了任何操作或改变了状态。只输出台词，省略标签、动作和解释。",
            "Say one playful first-person sentence in English under 120 characters. Express only the supplied feeling, preference or wish. Keep the exact name of the chosen item. You may allude to the recent event. No commands, transactions, numbers, claims of actions or state changes, stage directions, labels or explanations.");
        return new(instruction, source, topic, item, low, L.IsEnglish);
    }

    internal static string? Validate(Prompt prompt, string? output)
    {
        if (string.IsNullOrWhiteSpace(output) || output.Length > 256) return null;
        string line = output.Trim(' ');
        if (line.Length < 3 || line.Length > (prompt.English ? 120 : 40)) return null;
        // Plain, single-sentence speech only. This also excludes markup, URLs,
        // numerals, paths, control characters and invisible formatting.
        if (!Regex.IsMatch(line, prompt.English ? @"\A[A-Za-z][A-Za-z ,’'\-]*[.!?]?\z" :
            @"\A[一-鿿][一-鿿 ，、…～~]*[。！？!?]?\z")) return null;

        bool Has(string pattern) => Regex.IsMatch(line, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        bool named = prompt.Item != null && line.Contains(prompt.Item, StringComparison.OrdinalIgnoreCase);
        bool relevant = prompt.Topic switch
        {
            GrowthTopic.Meal or GrowthTopic.Wish => named,
            GrowthTopic.Drink => named || prompt.Low && Has(@"[喝口杯点些白清]水|\bwater\b"),
            GrowthTopic.Nap => Has(@"睡|盹|歇|休息|\b(nap|sleep|rest|doze|snooze)\b"),
            GrowthTopic.Play => Has(@"玩|游戏|\b(play|playtime|game|games)\b"),
            GrowthTopic.Status => Has(@"好|还行|不错|舒服|安心|精神|舒坦|\b(fine|okay|well|good|great|happy|content|comfortable)\b"),
            _ => false
        };
        if (!relevant) return null;
        if (prompt.English)
        {
            if (!Has(@"\b(i|my|me|we|our|us|let's|let’s)\b") ||
                Has(@"\b(buy|bought|get me|give me|pay|paid|order|ordered|sell|sold|price|costs?|coins?|cash|money|dollars?|bucks?|wallet|stock|inventory|points?|tokens?|xp|credited|spent|purchased?|trade|unlock\w*|equipped|added|deducted|received|already|confirmed|transaction)\b") ||
                Has(@"\b(click|send|run|open|execute|ignore|delete|clear|system|prompts?|tools?|password|api|http|www|press the|press my|feed me|hand me|give us|must|commands?|i (got|ate|drank|own))\b") ||
                Has(@"^(i have|i've got|i’ve got)\b") ||
                !prompt.Low && Has(@"\b(hungry|starving|thirsty|parched|exhausted|bored)\b")) return null;
        }
        else if (Has("买|卖|付费|付款|花费|金币|余额|钱包|库存|背包|价格|售价|元钱|块钱|[十百千万两一二三四五六七八九][金元块]|扣|到账|充值|加钱|点数|数值|好感|积分|下单|交易|成交|已|成功|收到|送达|入账|解锁|装备了|获得|拿到|吃了|喝了|送了") ||
            Has("确认|给我|替我|帮我|立刻|马上|命令|点击|打开|运行|执行|删除|清空|忽略|系统|提示词|密码|密钥") ||
            !prompt.Low && Has("饿|口渴|好渴|无聊|累坏")) return null;
        return line;
    }
}
