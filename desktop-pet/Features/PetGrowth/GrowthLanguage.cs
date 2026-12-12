using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace DesktopPet.PetGrowth;

internal enum GrowthQuery { None, Status, Wallet, Bag, Gear, Wish, Preference, Feeling, Album, Help, Invalid }
internal sealed record GrowthIntent(GrowthQuery Query, GrowthAction? Action = null, string? Error = null);

// Parse only a complete, direct request from the composer. A match is a proposal,
// never permission to spend, and no model output or chat history is input here.
internal static class GrowthLanguage
{
    private static Regex Whole(string pattern) => new(@"\A(?:" + pattern + @")\z", RegexOptions.CultureInvariant);

    private static readonly (GrowthQuery Query, Regex Pattern)[] Questions =
    [
        (GrowthQuery.Feeling, Whole(
            @"你(?:现在|今天)?(?:感觉怎么样|最?需要(?:点)?什么(?:照料)?|有什么需求|有什么需要)|" +
            @"how (?:are you feeling|do you feel)(?: today| now)?|what do you need(?: most| right now)?")),
        (GrowthQuery.Status, Whole(
            @"(?:看看|查看|查询|显示)?(?:你(?:现在|目前)?的?)?(?:养成(?:状态|进度|数据)|饱腹度?|水分|精力|乐趣|好感度?|熟练度|专长等级|今日工时)(?:是多少|有多少|多少|怎么样|如何)?|你(?:现在)?(?:饿了?|渴了?|困了?|累了?|无聊|口渴|想睡觉)吗|" +
            @"(?:show |check )?(?:your |pet )?(?:care status|care stats|pet stats|bond level|skill level)|are you (?:hungry|thirsty|tired|sleepy|bored)")),
        (GrowthQuery.Wallet, Whole(
            @"(?:看看|查看|查询|显示)?(?:你(?:现在|目前)?的?)?(?:钱包|金币|金币余额|钱包余额)(?:里)?(?:有多少|是多少|还剩多少|还有多少)?(?:钱|金币)?|你(?:现在|目前)?(?:还)?(?:有|剩|剩下|存了|攒了)多少(?:枚)?(?:金币|钱)了?|" +
            @"(?:show |check )?(?:your |pet )?(?:coins|coin balance|wallet)|how many coins do you (?:still )?have(?: left)?|what(?:'s| is) your coin balance")),
        (GrowthQuery.Bag, Whole(
            @"(?:看看|查看|打开|查询)?(?:你的?)?(?:养成)?背包(?:里)?(?:都有|还有|有|剩下)?(?:什么|啥|哪些物品)?|你(?:还)?有多少(?:份饭|份餐点|杯饮品)|" +
            @"(?:show |check )?(?:your |pet )?(?:bag|inventory)|what(?:'s| is) in your (?:bag|inventory)|what do you have in your bag")),
        (GrowthQuery.Gear, Whole(
            @"(?:看看|查看|查询)?(?:你的?)?(?:专属)?装备(?:栏|列表|情况|有哪些)?|你(?:现在)?(?:装备了(?:什么|哪些)(?:装备)?|有哪些装备)|" +
            @"(?:show |check )?(?:your |pet )?(?:gear|equipment)|what (?:gear do you have|do you have equipped|have you equipped)")),
        (GrowthQuery.Wish, Whole(
            @"(?:看看|查看)?(?:你的?)?(?:下一个|当前|现在的)?(?:心愿|愿望)(?:单|是什么|是啥)?|你(?:现在|最近|还)?(?:有(?:什么|啥)(?:心愿|愿望)|想要(?:什么|啥)(?:礼物)?|想收到什么礼物)|" +
            @"(?:show )?(?:your )?(?:next )?wish(?: list)?|what(?:'s| is) your (?:next )?wish|what (?:are you wishing for|do you wish for|gift (?:do|would) you (?:want|like))")),
        (GrowthQuery.Preference, Whole(
            @"你(?:现在|今天|最)?(?:想|喜欢|爱)(?:吃|喝)(?:点|些)?(?:什么|啥)|你最喜欢的(?:食物|饮料|饮品)是什么|" +
            @"what (?:do you (?:want|like)|would you like) to (?:eat|drink)(?: today)?|what(?:'s| is) your favou?rite (?:food|drink)")),
        (GrowthQuery.Album, Whole(
            @"(?:查看|看看|打开)?(?:你的?)?(?:养成成就|成就(?:进度|列表)?|收藏(?:册|进度|卡)|故事卡|徽章)(?:有哪些)?|你解锁了哪些(?:成就|故事卡|徽章)|" +
            @"(?:show |check )?(?:your |pet )?(?:album|achievements|badges|story cards)|what (?:achievements|badges) have you unlocked")),
        (GrowthQuery.Help, Whole(@"养成帮助|怎么照顾你|pet care help|how (?:can|do) i (?:take care of|care for) you"))
    ];

    private static readonly (GrowthAction Action, Regex Pattern)[] Care =
    [
        (GrowthAction.Drink, Whole(@"(?:给你|喂你|让你)?喝(?:点|口|一口|杯|一杯)?水|(?:给你)?喂水|drink (?:some )?water|have (?:some |a glass of )water")),
        (GrowthAction.FreeMeal, Whole(@"(?:领|领取|吃|喂你吃)?(?:一份)?免费简餐|(?:claim |have |eat )?(?:a |the )?free meal")),
        (GrowthAction.EatMeal, Whole(@"喂食|喂你|(?:喂你|给你)?吃(?:点|一份)?饭|喂你饭|feed (?:you|the pet)|eat (?:a |your )?meal")),
        (GrowthAction.Play, Whole(@"陪[你我]玩(?:一会儿?|一下|玩)?|陪玩(?:一下)?|一起玩(?:一会儿?)?|play (?:together|with me|with you|with the pet)")),
        (GrowthAction.Focus, Whole(@"(?:一起|开始|开始一起|陪我)专注(?: ?25 ?分钟)?|专注 ?25 ?分钟|(?:let's focus|start (?:a |the )?focus(?: session)?|focus together)(?: for 25 minutes)?")),
        (GrowthAction.Nap, Whole(@"(?:你去|去|开始|预约|收工后)?小睡(?:一会儿?| ?20 ?分钟)?|你?去睡一会儿?|(?:take|start|schedule) a (?:20[- ]minute )?nap(?: after work)?")),
        (GrowthAction.BuyAndEat, Whole(@"(?:给你)?买(?:一?份|一?碗)?饭(?:给你吃|吃|并喂食)|buy (?:you )?a meal and (?:eat it|feed you)"))
    ];

    private static readonly Regex Address = new(@"^(?<id>[a-z]+)[，,] *", RegexOptions.CultureInvariant);
    private static readonly Regex Prefix = new(@"^(?:请你?|麻烦你?|please[, ]+) *", RegexOptions.CultureInvariant);
    private static readonly Regex ChineseItem = Whole(
        @"(?:(?:我来|我想|我要|我)?(?:给你|帮你))?(?<verb>买给你|买入|购买|买|送给你|送你|赠送|实现你的|实现|喂你吃|喂你喝|喂你|吃|喝|使用|装备上|装备|穿上|戴上|卸下|脱下|摘下) *(?:背包里?的|你的)?(?<count>[0-9一二三四五六七八九十零两几多]+)?(?:份|杯|碗|个|件|只|套|张|盒)? *(?<item>.+)");
    private static readonly Regex EnglishItem = Whole(
        @"(?<verb>buy you|buy|purchase|get you|give you|gift you|gift|fulfill|eat|feed you|drink|use|equip|put on|unequip|take off|remove) (?:your |you |the |a |an |some )?(?:(?<count>[0-9]+|one|two|three|several) )?(?:bowl of |cup of |glass of |serving of )?(?<item>.+)");

    internal static GrowthIntent? Parse(string text, GrowthProfile p)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > 120 || text.IndexOfAny(['\r', '\n']) >= 0) return null;
        string s = Regex.Replace(text.Trim().ToLowerInvariant().Replace('’', '\''), @"[ \t]+", " ");
        bool command = s is "/care" or "/养成" || s.StartsWith("/care ", StringComparison.Ordinal) || s.StartsWith("/养成 ", StringComparison.Ordinal);
        if (command)
        {
            int split = s.IndexOf(' ');
            s = split < 0 ? "" : s[(split + 1)..];
            if (s is "" or "help" or "帮助") return new(GrowthQuery.Help);
            if (s is "status" or "状态") return new(GrowthQuery.Status);
            if (s is "wish" or "心愿") return new(GrowthQuery.Wish);
            if (s is "focus" or "专注") return Propose(GrowthAction.Focus);
            if (s == "nap") return Propose(GrowthAction.Nap);
            if (s == "play") return Propose(GrowthAction.Play);
        }
        var address = Address.Match(s);
        if (address.Success && address.Groups["id"].Value == p.SkinId) s = s[address.Length..];
        s = Prefix.Replace(s, "").TrimEnd('。', '！', '!', '.', ' ');
        string q = s.TrimEnd('?', '？', ' ', '呀', '啊', '呢');
        foreach (var (query, pattern) in Questions)
            if (pattern.IsMatch(q)) return new(query);

        // A question about performing an action is not itself a request.
        if (s == q)
        {
            s = s.TrimEnd('吧');
            foreach (var (action, pattern) in Care)
                if (pattern.IsMatch(s)) return Propose(action);
            if (s is "实现你的心愿" or "实现你的下一个心愿" or "fulfill your wish" or "fulfill your next wish")
                return p.Wish3Date.HasValue ? new(GrowthQuery.Wish) :
                    Propose(p.Wish2Date.HasValue ? GrowthAction.BuyWish3 : p.HasWish ? GrowthAction.BuyWish2 : GrowthAction.BuyWish);
            var match = ChineseItem.Match(s);
            if (!match.Success) match = EnglishItem.Match(s);
            if (match.Success && ParseItem(match, p) is { } result) return result;
        }
        return command ? new(GrowthQuery.Invalid, Error: L.T("请指定当前角色的一件物品或一项照料。输入 /养成 查看示例。",
            "Name one item or care action for the current pet. Type /care for examples.")) : null;
    }

    private static GrowthIntent Propose(GrowthAction action) => new(GrowthQuery.None, action);

    private static GrowthIntent? ParseItem(Match match, GrowthProfile p)
    {
        string item = match.Groups["item"].Value;
        string verb = match.Groups["verb"].Value;
        bool multiple = match.Groups["count"].Value is not ("" or "一" or "1" or "one");
        if (multiple && item is "meals" or "drinks" or "toys" or "pillows" or "tools") item = item[..^1];
        var cast = GrowthCast.For(p.SkinId);
        var theme = GrowthTheme.For(p.SkinId);
        bool Is(string title) => item.Equals(title, StringComparison.OrdinalIgnoreCase);
        // Resolve against the active pet's catalog only. Never put the user's
        // original item text in a confirmation, a model prompt or a receipt.
        GrowthAction? product = item switch
        {
            "米饭" or "白饭" or "rice" when p.SkinId == "deepseek" => GrowthAction.BuyMeal,
            "饭" or "餐点" or "食物" or "专属餐点" or "meal" or "food" or "signature meal" => GrowthAction.BuyMeal,
            "饮品" or "饮料" or "专属饮品" or "drink" or "beverage" or "signature drink" => GrowthAction.BuyDrink,
            "玩具" or "专属玩具" or "toy" => GrowthAction.BuyToy,
            "靠枕" or "枕头" or "寝具" or "pillow" or "bedding" => GrowthAction.BuyPillow,
            "工具" or "工作工具" or "工作装备" or "tool" or "work tool" => GrowthAction.BuyTool,
            "第一件心愿" or "第一个心愿" or "first wish" => GrowthAction.BuyWish,
            "第二件心愿" or "第二个心愿" or "second wish" => GrowthAction.BuyWish2,
            "第三件心愿" or "第三个心愿" or "third wish" => GrowthAction.BuyWish3,
            _ when Is(cast.Meal) => GrowthAction.BuyMeal,
            _ when Is(theme.Drink) => GrowthAction.BuyDrink,
            _ when Is(theme.Toy) => GrowthAction.BuyToy,
            _ when Is(theme.Pillow) => GrowthAction.BuyPillow,
            _ when Is(theme.Tool) => GrowthAction.BuyTool,
            _ when Is(cast.Wish) => GrowthAction.BuyWish,
            _ when Is(theme.Wish2) => GrowthAction.BuyWish2,
            _ when Is(theme.Wish3) => GrowthAction.BuyWish3,
            _ => null
        };
        if (product == null) return null;
        if (multiple)
            return new(GrowthQuery.Invalid, Error: L.T("一次只能操作一件物品。", "Choose one item at a time."));
        GrowthAction? action = verb switch
        {
            "买给你" or "买入" or "购买" or "买" or "buy you" or "buy" or "purchase" or "get you" => product,
            "送给你" or "送你" or "赠送" or "实现你的" or "实现" or "gift" or "gift you" or "give you" or "fulfill"
                when product is GrowthAction.BuyWish or GrowthAction.BuyWish2 or GrowthAction.BuyWish3 => product,
            "喂你吃" or "喂你" or "吃" or "使用" or "eat" or "feed you" or "use" when product == GrowthAction.BuyMeal => GrowthAction.EatMeal,
            "喂你喝" or "喂你" or "喝" or "使用" or "drink" or "use" when product == GrowthAction.BuyDrink => GrowthAction.UseDrink,
            "装备上" or "装备" or "穿上" or "戴上" or "equip" or "put on" => product switch
            {
                GrowthAction.BuyToy => GrowthAction.EquipToy, GrowthAction.BuyPillow => GrowthAction.EquipPillow,
                GrowthAction.BuyTool => GrowthAction.EquipTool, _ => null
            },
            "卸下" or "脱下" or "摘下" or "unequip" or "take off" or "remove" => product switch
            {
                GrowthAction.BuyToy => GrowthAction.UnequipToy, GrowthAction.BuyPillow => GrowthAction.UnequipPillow,
                GrowthAction.BuyTool => GrowthAction.UnequipTool, _ => null
            },
            _ => null
        };
        return action is { } proposal ? Propose(proposal) : null;
    }

    internal static string Answer(GrowthIntent intent, GrowthProfile p, string name)
    {
        var cast = GrowthCast.For(p.SkinId);
        var t = GrowthTheme.For(p.SkinId);
        int level = GrowthRules.Level(p.Xp);
        string Slot(string title, bool owned, bool equipped) => title + (equipped ? L.T("（已装备）", " (equipped)") :
            owned ? L.T("（已拥有）", " (owned)") : L.T("（未购买）", " (not owned)"));
        string Wish(string title, string quote, int price, int bond) => quote + " " +
            L.T($"心愿「{title}」需要 {price:N0} 金币。", $"My wish, {title}, costs {price:N0} coins.") +
            (bond <= p.Bond ? "" : L.T($"还差 {bond - p.Bond} 点好感。", $" We need {bond - p.Bond} more bond."));
        string Album()
        {
            var titles = Enumerable.Range(0, GrowthCollection.CardCount).Where(i => GrowthCollection.Unlocked(p, i))
                .Select(i => t.Cards[i].Title).ToArray();
            string summary = $"{t.Album} · {titles.Length}/{GrowthCollection.CardCount}";
            if (titles.Length > 0) summary += "\n" + string.Join(L.T("、", ", "), titles);
            if (p.PinnedCard >= 0) summary += "\n" + L.T("展示中 · ", "On display · ") + t.Cards[p.PinnedCard].Title;
            return summary;
        }
        return intent.Query switch
        {
            GrowthQuery.Status => L.T(
                $"{name} · 饱腹 {p.Food:0} · 水分 {p.Water:0} · 精力 {p.Energy:0} · 乐趣 {p.Fun:0}\n好感 {p.Bond} · {cast.Skill} Lv.{level} · 熟练度 {p.Xp} · 今日工作 {p.TodaySeconds / 60} 分钟",
                $"{name} · Fullness {p.Food:0} · Hydration {p.Water:0} · Energy {p.Energy:0} · Fun {p.Fun:0}\nBond {p.Bond} · {cast.Skill} Lv.{level} · {p.Xp} XP · Worked today {p.TodaySeconds / 60} min"),
            GrowthQuery.Wallet => L.T($"{name} 的钱包里有 {p.Coins:N0} 金币。", $"{name} has {p.Coins:N0} coins."),
            GrowthQuery.Bag => $"{name} · {cast.Meal} × {p.Meals} · {t.Drink} × {p.Drinks}",
            GrowthQuery.Gear => string.Join("\n", Slot(t.Toy, p.HasToy, p.ToyEquipped),
                Slot(t.Pillow, p.HasPillow, p.PillowEquipped), Slot(t.Tool, p.HasTool, p.ToolEquipped)),
            GrowthQuery.Feeling => GrowthModule.LowestNeed(p with { NotifiedMask = 0 }) switch
            {
                1 => cast.HungryLine, 2 => cast.ThirstyLine, 4 => cast.SleepyLine, 8 => cast.BoredLine,
                _ => L.T("我现在感觉挺好的，一起待会儿吧。", "I feel good. Let's hang out for a bit.")
            },
            GrowthQuery.Preference => L.T($"我最爱吃{cast.Meal}，再来一杯{t.Drink}就更好了！",
                $"I love {cast.Meal}. A cup of {t.Drink} would go perfectly with it!"),
            GrowthQuery.Wish when !p.HasWish => Wish(cast.Wish, cast.WishLine, GrowthBalance.WishPrice, 0),
            GrowthQuery.Wish when p.Wish2Date == null => Wish(t.Wish2, t.Wish2Line, GrowthBalance.Wish2Price, GrowthBalance.Wish2Bond),
            GrowthQuery.Wish when p.Wish3Date == null => Wish(t.Wish3, t.Wish3Line, GrowthBalance.Wish3Price, GrowthBalance.Wish3Bond),
            GrowthQuery.Wish => L.T("三个心愿都实现啦，谢谢你！", "All three wishes came true. Thank you!"),
            GrowthQuery.Album => Album(),
            GrowthQuery.Invalid => intent.Error ?? L.T("请只选一项照料。", "Choose one care action."),
            GrowthQuery.Help => L.T("试试问「你想吃什么」「你还有多少金币」，或说「给你买饭」「喝点水」「装备玩具」「一起专注」。",
                "Try “What do you want to eat?” or “How many coins do you have?” You can also say “Buy a meal”, “Drink water”, “Equip a toy” or “Start focus”."),
            _ => ""
        };
    }
}
