using System;

namespace DesktopPet.PetGrowth;

internal sealed partial class GrowthModule
{
    // New cards are earned directly from progress, including progress made
    // before upgrading. Show feedback only on the transition, never on reload.
    private void ShowProgress(GrowthProfile before, GrowthProfile after, string? line)
    {
        int bond = after.Bond - before.Bond;
        if (bond > 0) line += L.T($"  好感 +{bond}", $"  Bond +{bond}");
        if (!GrowthPlayRules.CanAddress(before) && GrowthPlayRules.CanAddress(after))
            line += L.T("  可在「互动」选择专属称呼了。", "  Choose a nickname in Play.");
        if (GrowthPlayRules.CanPlay(after) && GrowthRules.Level(before.Xp) < GrowthRules.Level(after.Xp))
        {
            var info = PlayIdentity.For(after.SkinId);
            line += GrowthRules.Level(after.Xp) switch
            {
                GrowthPlayRules.PlayLevel => L.T($"  解锁「{info.Game}」正式关卡", $"  Unlocked the full game · {info.Game}"),
                GrowthPlayRules.DeskLevel => L.T($"  解锁摆件「{info.Ornament}」", $"  Decoration unlocked · {info.Ornament}"),
                5 => L.T($"  获得称号「{info.Title}」", $"  New title · {info.Title}"),
                _ => null
            };
        }
        for (int i = 0; i < GrowthCollection.CardCount; i++)
        {
            if (!GrowthCollection.Unlocked(after, i) || GrowthCollection.Unlocked(before, i)) continue;
            string title = GrowthTheme.For(after.SkinId).Cards[i].Title;
            line += L.T($"  达成成就「{title}」", $"  Achievement unlocked “{title}”");
        }
        if (line == null) return;
        FeedbackSkinId = after.SkinId;
        Feedback = line.Trim();
    }

    private static string CollectionLine(GrowthProfile p, GrowthAction action)
    {
        var t = GrowthTheme.For(p.SkinId);
        string Gear(string name) => L.T($"{name}已放入装备栏。", $"{name} added to gear.");
        string Equip(string name, bool on) => on ? L.T($"已装备{name}。", $"Equipped {name}.") :
            L.T($"已卸下{name}。", $"Unequipped {name}.");
        return action switch
        {
            GrowthAction.BuyDrink => L.T($"{t.Drink}已放入背包。", $"{t.Drink} added to your bag."),
            GrowthAction.UseDrink => t.DrinkLine,
            GrowthAction.BuyToy => Gear(t.Toy),
            GrowthAction.BuyPillow => Gear(t.Pillow),
            GrowthAction.BuyTool => Gear(t.Tool),
            GrowthAction.EquipToy or GrowthAction.UnequipToy => Equip(t.Toy, p.ToyEquipped),
            GrowthAction.EquipPillow or GrowthAction.UnequipPillow => Equip(t.Pillow, p.PillowEquipped),
            GrowthAction.EquipTool or GrowthAction.UnequipTool => Equip(t.Tool, p.ToolEquipped),
            GrowthAction.BuyWish2 => t.Cards[5].Story,
            GrowthAction.BuyWish3 => t.Cards[6].Story,
            GrowthAction.UnpinCard => L.T("已收起徽章。", "Badge hidden."),
            >= GrowthAction.PinCard0 and <= GrowthAction.PinCard7 =>
                L.T($"正在展示「{t.Cards[p.PinnedCard].Title}」", $"Displaying “{t.Cards[p.PinnedCard].Title}”"),
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };
    }
}
