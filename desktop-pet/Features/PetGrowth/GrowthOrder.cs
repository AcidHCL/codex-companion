using System;
using System.Collections.Generic;

namespace DesktopPet.PetGrowth;

// A local preview, never an instruction to the model or an already-applied save.
// The caller checks its active session, calls Matches and submits the same action
// to GrowthSession once, without yielding between those steps.
internal sealed record GrowthOrder
{
    internal string SkinId { get; }
    internal GrowthAction Action { get; }
    internal string Summary { get; }
    internal string? Problem { get; }

    // Compare what the user approved, not changing fractions, timer ticks, SQL
    // revisions or localized labels. Recompute eligibility on each check.
    private sealed record Terms(int Coins, int Cost, int Meals, int Drinks,
        bool Toy, bool Pillow, bool Tool, bool ToyBonus, bool Wake, bool Defer,
        int Food, int Water, int Fun, int Energy, int Bond);
    private readonly Terms? _terms;

    private GrowthOrder(string skinId, GrowthAction action, Terms? terms, string summary, string? problem)
    {
        SkinId = skinId;
        Action = action;
        Summary = summary;
        Problem = problem;
        _terms = terms;
    }

    internal static GrowthOrder Create(GrowthProfile p, string name, GrowthAction action,
        bool working, bool focusing, bool napping, bool queued)
    {
        if (string.IsNullOrWhiteSpace(name)) name = p.SkinId;
        try
        {
            var terms = Preview(p, action, working, focusing, napping, queued);
            return new(p.SkinId, action, terms, Describe(p.SkinId, name, action, terms), null);
        }
        catch (InvalidOperationException ex)
        {
            string problem = $"{name} · {ex.Message}";
            return new(p.SkinId, action, null, problem, problem);
        }
    }

    internal bool Matches(GrowthProfile p, bool working, bool focusing, bool napping, bool queued)
    {
        if (_terms == null || p.SkinId != SkinId) return false;
        try { return _terms == Preview(p, Action, working, focusing, napping, queued); }
        catch (InvalidOperationException) { return false; }
    }

    private static Terms Preview(GrowthProfile p, GrowthAction action,
        bool working, bool focusing, bool napping, bool queued)
    {
        var after = p;
        switch (action)
        {
            // GrowthSession toggles these timers. A request to start must never
            // stop an existing timer or cancel a previously queued nap.
            case GrowthAction.Focus:
                if (focusing) throw new InvalidOperationException(L.T("已经在专注中。", "A focus session is already running."));
                break;
            case GrowthAction.Nap:
                if (napping) throw new InvalidOperationException(L.T("已经在小睡了。", "Already napping."));
                if (queued) throw new InvalidOperationException(L.T("已经预约了收工后小睡。", "A nap is already queued after work."));
                if (p.Energy >= 100) throw new InvalidOperationException(L.T("精力已满。", "Energy is already full."));
                after = GrowthRules.Advance(p, GrowthBalance.NapSeconds, GrowthPeriod.Nap, p.Day);
                break;
            case GrowthAction.BuyMeal or GrowthAction.BuyAndEat or GrowthAction.EatMeal or GrowthAction.FreeMeal:
            case GrowthAction.BuyDrink or GrowthAction.UseDrink or GrowthAction.Drink or GrowthAction.Play:
            case GrowthAction.BuyWish or GrowthAction.BuyWish2 or GrowthAction.BuyWish3:
            case GrowthAction.BuyToy or GrowthAction.BuyPillow or GrowthAction.BuyTool:
            case GrowthAction.EquipToy or GrowthAction.EquipPillow or GrowthAction.EquipTool:
            case GrowthAction.UnequipToy or GrowthAction.UnequipPillow or GrowthAction.UnequipTool:
                after = GrowthRules.Apply(p, action, p.Day);
                if (after.Meals > 100_000_000 || after.Drinks > 100_000_000)
                    throw new InvalidOperationException(L.T("背包已满。", "The bag is full."));
                break;
            default:
                throw new InvalidOperationException(L.T("这个操作请在养成面板中完成。", "Use the Care panel for this action."));
        }
        static int Gain(double delta) => delta is > 0 and < 1 ? -1 : (int)Math.Round(delta);
        return new(p.Coins, p.Coins - after.Coins, p.Meals, p.Drinks,
            p.ToyEquipped, p.PillowEquipped, p.ToolEquipped, p.ToyBonusUsed != after.ToyBonusUsed,
            action == GrowthAction.Focus && napping, action == GrowthAction.Nap && working,
            Gain(after.Food - p.Food), Gain(after.Water - p.Water), Gain(after.Fun - p.Fun),
            Gain(after.Energy - p.Energy), action == GrowthAction.Nap ? 0 : after.Bond - p.Bond);
    }

    private static string Describe(string id, string name, GrowthAction action, Terms t)
    {
        var cast = GrowthCast.For(id);
        var theme = GrowthTheme.For(id);
        string Buy(string item) => L.T($"买入{item} ×1", $"Buy {item} ×1");
        string Gift(string item) => L.T($"送出{item} ×1", $"Gift {item} ×1");
        string Equip(string item, bool equipped) => equipped
            ? L.T($"卸下{item}", $"Unequip {item}") : L.T($"装备{item}", $"Equip {item}");
        int focus = GrowthBalance.FocusSeconds / 60, nap = GrowthBalance.NapSeconds / 60;
        string title = action switch
        {
            GrowthAction.BuyMeal => Buy(cast.Meal),
            GrowthAction.BuyAndEat => L.T($"买来吃掉{cast.Meal} ×1", $"Buy and serve {cast.Meal} ×1"),
            GrowthAction.EatMeal => L.T($"喂食{cast.Meal} ×1", $"Serve {cast.Meal} ×1"),
            GrowthAction.FreeMeal => L.T("领取并吃掉免费简餐 ×1", "Serve a free meal ×1"),
            GrowthAction.Drink => L.T("免费喝水", "Drink water for free"),
            GrowthAction.BuyDrink => Buy(theme.Drink),
            GrowthAction.UseDrink => L.T($"喝掉{theme.Drink} ×1", $"Serve {theme.Drink} ×1"),
            GrowthAction.Play => t.Toy ? L.T($"用{theme.Toy}陪玩", $"Play with {theme.Toy}") : L.T("陪玩", "Play"),
            GrowthAction.BuyWish => Gift(cast.Wish),
            GrowthAction.BuyWish2 => Gift(theme.Wish2),
            GrowthAction.BuyWish3 => Gift(theme.Wish3),
            GrowthAction.BuyToy => Buy(theme.Toy),
            GrowthAction.BuyPillow => Buy(theme.Pillow),
            GrowthAction.BuyTool => Buy(theme.Tool),
            GrowthAction.EquipToy or GrowthAction.UnequipToy => Equip(theme.Toy, t.Toy),
            GrowthAction.EquipPillow or GrowthAction.UnequipPillow => Equip(theme.Pillow, t.Pillow),
            GrowthAction.EquipTool or GrowthAction.UnequipTool => Equip(theme.Tool, t.Tool),
            GrowthAction.Focus => t.Wake ? L.T($"结束小睡并专注 {focus} 分钟", $"Wake up and focus for {focus} min")
                : L.T($"专注 {focus} 分钟", $"Focus for {focus} min"),
            GrowthAction.Nap => t.Defer ? L.T($"预约收工后小睡 {nap} 分钟", $"Queue a {nap} min nap after work")
                : L.T($"现在小睡 {nap} 分钟", $"Nap now for {nap} min"),
            _ => throw new InvalidOperationException(L.T("无法预览此操作。", "No preview available."))
        };
        var lines = new List<string> { $"{name} · {title}" };
        if (t.Cost > 0)
            lines.Add(L.T($"支付 {t.Cost} 金币 · 余额 {t.Coins} → {t.Coins - t.Cost}",
                $"Pay {t.Cost} coins · Balance {t.Coins} → {t.Coins - t.Cost}"));
        if (action is GrowthAction.BuyMeal or GrowthAction.EatMeal or GrowthAction.BuyDrink or GrowthAction.UseDrink)
        {
            int count = action is GrowthAction.BuyMeal or GrowthAction.EatMeal ? t.Meals : t.Drinks;
            lines.Add(L.T("背包 ", "In bag ") + $"{count} → {count + (t.Cost > 0 ? 1 : -1)}");
        }
        if (action is GrowthAction.BuyToy or GrowthAction.BuyPillow or GrowthAction.BuyTool)
            lines.Add(L.T("放入装备栏，需手动装备。", "Added to gear for manual equipping."));
        string? perk = action switch
        {
            GrowthAction.EquipToy or GrowthAction.UnequipToy =>
                L.T($"每天首次使用时乐趣 +{GrowthBalance.ToyBonus}", $"+{GrowthBalance.ToyBonus} fun on first use each day"),
            GrowthAction.EquipPillow or GrowthAction.UnequipPillow =>
                L.T($"完整小睡时精力 +{GrowthBalance.PillowBonus}", $"+{GrowthBalance.PillowBonus} energy per full nap"),
            GrowthAction.EquipTool or GrowthAction.UnequipTool =>
                L.T($"每工作 {GrowthBalance.PaySeconds / 60} 分钟多赚 {GrowthBalance.ToolBonus} 金",
                    $"+{GrowthBalance.ToolBonus} coin per {GrowthBalance.PaySeconds / 60} min of work"),
            _ => null
        };
        if (perk != null)
        {
            bool remove = action is GrowthAction.UnequipToy or GrowthAction.UnequipPillow or GrowthAction.UnequipTool;
            lines.Add((remove ? L.T("停用加成 · ", "Disable bonus · ") : L.T("启用加成 · ", "Enable bonus · ")) + perk);
        }
        if (t.ToyBonus) lines.Add(L.T("使用今天的玩具加成", "Use today's toy bonus"));
        var gains = new List<string>();
        void Add(int value, string label)
        {
            if (value != 0) gains.Add(label + " +" + (value < 0 ? "<1" : value.ToString()));
        }
        Add(t.Food, L.T("饱腹", "Fullness"));
        Add(t.Water, L.T("水分", "Hydration"));
        Add(t.Fun, L.T("乐趣", "Fun"));
        Add(t.Energy, L.T("预计精力", "Estimated energy"));
        Add(t.Bond, L.T("好感", "Bond"));
        if (gains.Count != 0) lines.Add(string.Join(" · ", gains));
        return string.Join("\n", lines);
    }
}
