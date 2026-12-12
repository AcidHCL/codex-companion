using System;

namespace DesktopPet.PetGrowth;

// Stable IDs only. An item belongs to this profile and is named by the skin's
// catalog at display time. Older profiles start with the defaults below.
internal sealed partial record GrowthProfile
{
    public int Drinks { get; init; }
    public bool TriedDrink { get; init; }
    public bool HasToy { get; init; }
    public bool HasPillow { get; init; }
    public bool HasTool { get; init; }
    public bool ToyEquipped { get; init; }
    public bool PillowEquipped { get; init; }
    public bool ToolEquipped { get; init; }
    public bool ToyBonusUsed { get; init; }
    public int ToolSeconds { get; init; }
    public DateOnly? Wish2Date { get; init; }
    public DateOnly? Wish3Date { get; init; }
    public int PinnedCard { get; init; } = -1;
}

internal static class GrowthCollection
{
    internal const int CardCount = 8;

    // All milestones depend only on permanent progress. A first-generation
    // save immediately qualifies for every card it has already earned.
    internal static bool Unlocked(GrowthProfile p, int index) => index switch
    {
        0 => p.WorkSeconds >= GrowthBalance.FocusSeconds,
        1 => p.HasWish,
        2 => p.TriedDrink,
        3 => p.HasToy && p.HasPillow && p.HasTool,
        4 => GrowthRules.Level(p.Xp) >= 4,
        5 => p.Wish2Date.HasValue,
        6 => p.Wish3Date.HasValue,
        7 => GrowthRules.Level(p.Xp) == 5 && GrowthRules.Rank(p.Bond) == 4,
        _ => false
    };

    internal static bool Valid(GrowthProfile p) =>
        p.Drinks is >= 0 and <= 100_000_000 &&
        (!p.ToyEquipped && !p.ToyBonusUsed || p.HasToy) &&
        (!p.PillowEquipped || p.HasPillow) &&
        (!p.HasTool || GrowthRules.Level(p.Xp) >= GrowthBalance.ToolLevel) &&
        (!p.ToolEquipped && p.ToolSeconds == 0 || p.HasTool) &&
        p.ToolSeconds is >= 0 and < GrowthBalance.PaySeconds &&
        (p.Wish2Date is not { } w2 || p.WishDate <= w2 && w2 <= p.Day && p.Bond >= GrowthBalance.Wish2Bond) &&
        (p.Wish3Date is not { } w3 || p.Wish2Date <= w3 && w3 <= p.Day && p.Bond >= GrowthBalance.Wish3Bond) &&
        (p.PinnedCard == -1 || Unlocked(p, p.PinnedCard));

    internal static int Price(GrowthAction action) => action switch
    {
        GrowthAction.BuyMeal or GrowthAction.BuyAndEat => GrowthBalance.MealPrice,
        GrowthAction.BuyWish => GrowthBalance.WishPrice,
        GrowthAction.BuyDrink => GrowthBalance.DrinkPrice,
        GrowthAction.BuyToy => GrowthBalance.ToyPrice,
        GrowthAction.BuyPillow => GrowthBalance.PillowPrice,
        GrowthAction.BuyTool => GrowthBalance.ToolPrice,
        GrowthAction.BuyWish2 => GrowthBalance.Wish2Price,
        GrowthAction.BuyWish3 => GrowthBalance.Wish3Price,
        _ => 0
    };

    internal static void CheckEligibility(GrowthProfile p, GrowthAction action)
    {
        bool owned = action switch
        {
            GrowthAction.BuyWish => p.HasWish,
            GrowthAction.BuyWish2 => p.Wish2Date.HasValue,
            GrowthAction.BuyWish3 => p.Wish3Date.HasValue,
            GrowthAction.BuyToy => p.HasToy,
            GrowthAction.BuyPillow => p.HasPillow,
            GrowthAction.BuyTool => p.HasTool,
            _ => false
        };
        if (owned) throw new InvalidOperationException(L.T("已拥有这件物品。", "This item is already owned."));
        if (action == GrowthAction.BuyTool && GrowthRules.Level(p.Xp) < GrowthBalance.ToolLevel)
            throw new InvalidOperationException(L.T("工作装备需要专长达到 3 级。", "Work gear requires skill level 3."));
        if (action == GrowthAction.BuyWish2 && (!p.HasWish || p.Bond < GrowthBalance.Wish2Bond))
            throw new InvalidOperationException(L.T("请先实现第一件心愿并达到 50 好感。", "Fulfill the first wish and reach 50 bond."));
        if (action == GrowthAction.BuyWish3 && (p.Wish2Date == null || p.Bond < GrowthBalance.Wish3Bond))
            throw new InvalidOperationException(L.T("请先实现第二件心愿并达到 150 好感。", "Fulfill the second wish and reach 150 bond."));
    }
}

internal static partial class GrowthRules
{
    private static GrowthProfile PlayWithToy(GrowthProfile p)
    {
        bool boost = p.ToyEquipped && !p.ToyBonusUsed;
        int amount = 30 + (boost ? GrowthBalance.ToyBonus : 0);
        var played = Care(p, FunBit, p.Fun, p.Fun + amount);
        return boost ? played with { ToyBonusUsed = true } : played;
    }

    private static GrowthProfile UseDrink(GrowthProfile p)
    {
        if (p.Drinks == 0) throw new InvalidOperationException(L.T("背包里没有饮品。", "No drinks in the bag."));
        if (p.Water >= 100 && p.Fun >= 100)
            throw new InvalidOperationException(L.T("水分与乐趣都已满。", "Hydration and fun are already full."));
        // The secondary effect can clear a reminder, but cannot grant a second
        // daily bond reward or consume a play bonus.
        if (p.Water < 100) p = Care(p, WaterBit, p.Water, p.Water + 50);
        double fun = Math.Min(100, p.Fun + 10);
        return p with
        {
            Drinks = p.Drinks - 1, TriedDrink = true, Fun = fun,
            NotifiedMask = fun > 50 ? p.NotifiedMask & ~FunBit : p.NotifiedMask
        };
    }

    private static bool Equip(bool owned, bool equipped, bool target)
    {
        if (!owned) throw new InvalidOperationException(L.T("请先购买这件装备。", "Buy this item first."));
        if (equipped == target) throw new InvalidOperationException(L.T("装备状态没有变化。", "Equipment is already in this state."));
        return target;
    }

    private static GrowthProfile ApplyCollection(GrowthProfile p, GrowthAction action)
    {
        if (action is >= GrowthAction.PinCard0 and <= GrowthAction.PinCard7)
        {
            int index = action - GrowthAction.PinCard0;
            if (!GrowthCollection.Unlocked(p, index))
                throw new InvalidOperationException(L.T("这张收藏卡尚未解锁。", "This card is still locked."));
            if (p.PinnedCard == index)
                throw new InvalidOperationException(L.T("正在展示这张卡。", "This card is already on display."));
            return p with { PinnedCard = index };
        }
        return action switch
        {
            GrowthAction.BuyDrink => p with { Drinks = checked(p.Drinks + 1) },
            GrowthAction.UseDrink => UseDrink(p),
            GrowthAction.BuyToy => p with { HasToy = true },
            GrowthAction.BuyPillow => p with { HasPillow = true },
            GrowthAction.BuyTool => p with { HasTool = true },
            GrowthAction.EquipToy or GrowthAction.UnequipToy =>
                p with { ToyEquipped = Equip(p.HasToy, p.ToyEquipped, action == GrowthAction.EquipToy) },
            GrowthAction.EquipPillow or GrowthAction.UnequipPillow =>
                p with { PillowEquipped = Equip(p.HasPillow, p.PillowEquipped, action == GrowthAction.EquipPillow) },
            GrowthAction.EquipTool or GrowthAction.UnequipTool =>
                p with { ToolEquipped = Equip(p.HasTool, p.ToolEquipped, action == GrowthAction.EquipTool) },
            GrowthAction.BuyWish2 => p with { Wish2Date = p.Day },
            GrowthAction.BuyWish3 => p with { Wish3Date = p.Day },
            GrowthAction.UnpinCard when p.PinnedCard >= 0 => p with { PinnedCard = -1 },
            _ => throw new InvalidOperationException(L.T("此操作无法结算。", "Unsupported care or purchase action."))
        };
    }
}
