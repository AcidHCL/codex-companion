using System;

namespace DesktopPet.PetGrowth;

// Only completed rounds and stable choices persist. The display language,
// current puzzle and text shown to the player never become save data.
internal sealed partial record GrowthProfile
{
    public int GameWins { get; init; }
    public int AddressChoice { get; init; }
    public bool DeskVisible { get; init; }
}

internal static class GrowthPlayRules
{
    internal const int PlayLevel = 3, DeskLevel = 4, AddressBond = 150;
    internal static bool CanPlay(GrowthProfile p) => GrowthRules.Level(p.Xp) >= PlayLevel;
    internal static bool CanDecorate(GrowthProfile p) => GrowthRules.Level(p.Xp) >= DeskLevel;
    internal static bool CanAddress(GrowthProfile p) => p.Bond >= AddressBond;

    internal static bool Valid(GrowthProfile p) =>
        p.GameWins >= 0 && (p.GameWins == 0 || CanPlay(p)) &&
        p.AddressChoice is >= 0 and <= 2 && (p.AddressChoice == 0 || CanAddress(p)) &&
        (!p.DeskVisible || CanDecorate(p));
}

internal static partial class GrowthRules
{
    private static GrowthProfile ApplyPlayProgress(GrowthProfile p, GrowthAction action)
    {
        if (action == GrowthAction.WinGame)
        {
            if (!GrowthPlayRules.CanPlay(p))
                throw new InvalidOperationException(L.T("专长达到 3 级可玩专属小游戏。", "The signature game unlocks at skill level 3."));
            // Reuse the same daily bond and toy allowances as regular play.
            // Finishing a round at full fun must not spend either allowance.
            var played = p.Fun >= 100 ? p : PlayWithToy(p);
            return played with { GameWins = checked(p.GameWins + 1) };
        }

        if (action is GrowthAction.ShowDesk or GrowthAction.HideDesk)
        {
            if (!GrowthPlayRules.CanDecorate(p))
                throw new InvalidOperationException(L.T("专长达到 4 级可展示摆件。", "The desk decoration unlocks at skill level 4."));
            bool show = action == GrowthAction.ShowDesk;
            if (p.DeskVisible == show)
                throw new InvalidOperationException(L.T("摆件显示状态没有变化。", "The decoration is already in this state."));
            return p with { DeskVisible = show };
        }

        if (!GrowthPlayRules.CanAddress(p))
            throw new InvalidOperationException(L.T("好感达到 150 可选择专属称呼。", "Special nicknames unlock at 150 bond."));
        int choice = action switch
        {
            GrowthAction.AddressDefault => 0,
            GrowthAction.AddressFirst => 1,
            GrowthAction.AddressSecond => 2,
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };
        if (p.AddressChoice == choice)
            throw new InvalidOperationException(L.T("已在使用这个称呼。", "This nickname is already in use."));
        return p with { AddressChoice = choice };
    }
}
