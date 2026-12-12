using System;
using System.Text.Json.Serialization;

namespace DesktopPet.PetGrowth;

// All persistent state belongs to a character. No model, chat, or animation identifiers.
internal sealed partial record GrowthProfile(string SkinId)
{
    [JsonRequired] public int Coins { get; init; } = 30;
    [JsonRequired] public int Bond { get; init; }
    [JsonRequired] public int Xp { get; init; }
    [JsonRequired] public long WorkSeconds { get; init; }
    [JsonRequired] public DateOnly Day { get; init; }
    [JsonRequired] public int TodaySeconds { get; init; }
    [JsonRequired] public int CareMask { get; init; }
    [JsonRequired] public int Meals { get; init; }
    [JsonRequired] public DateOnly? WishDate { get; init; }
    [JsonIgnore] public bool HasWish => WishDate.HasValue;
    [JsonRequired] public double Food { get; init; } = 85;
    [JsonRequired] public double Water { get; init; } = 85;
    [JsonRequired] public double Energy { get; init; } = 85;
    [JsonRequired] public double Fun { get; init; } = 85;
    [JsonRequired] public int NotifiedMask { get; init; }
    // Concurrency token belongs to the database, not the portable backup.
    internal long Revision { get; init; }
}

internal static partial class GrowthRules
{
    private const int FoodBit = 1, WaterBit = 2, EnergyBit = 4, FunBit = 8;
    private const int MaxBond = 300;
    private static ReadOnlySpan<int> SkillSteps => [12, 60, 180, 360];
    private static ReadOnlySpan<int> BondSteps => [10, 50, 150, MaxBond];
    // One integer unit is the smallest possible one-second drain. Rounding the
    // previous display value back to units prevents drift around 30/50/60.
    private const int Units = 3600 * 4;
    private static int Reached(int value, ReadOnlySpan<int> steps)
    {
        int i = 0;
        while (i < steps.Length && value >= steps[i]) i++;
        return i;
    }

    private static int Next(int value, ReadOnlySpan<int> steps)
    {
        int i = Reached(value, steps);
        return i < steps.Length ? steps[i] : 0;
    }

    internal static int Level(int xp) => Reached(xp, SkillSteps) + 1;
    internal static int Rank(int bond) => Reached(bond, BondSteps);
    internal static int NextLevelAt(int xp) => Next(xp, SkillSteps);
    internal static int NextRankAt(int bond) => Next(bond, BondSteps);

    // Retain the latest observed day on a clock rollback. Only the day-specific
    // counters roll over. Sub-pay-period progress stays in lifetime work time.
    internal static GrowthProfile ForDay(GrowthProfile profile, DateOnly day) =>
        day > profile.Day ? profile with { Day = day, TodaySeconds = 0, CareMask = 0, ToyBonusUsed = false } : profile;

    internal static GrowthProfile Advance(GrowthProfile profile, int seconds, GrowthPeriod period, DateOnly day, bool autoNap = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        var p = ForDay(profile, day);
        if (seconds == 0) return p;
        if (period == GrowthPeriod.Nap)
        {
            if (p.Energy >= 100) return p;
            int amount = 40 + (p.PillowEquipped ? GrowthBalance.PillowBonus : 0);
            double units = Math.Round(p.Energy * Units) +
                Math.Min(seconds, GrowthBalance.NapSeconds) * ((long)amount * Units) / GrowthBalance.NapSeconds;
            return Care(p, EnergyBit, p.Energy, Math.Min(100, units / Units), manual: !autoNap);
        }
        if (period is not (GrowthPeriod.Idle or GrowthPeriod.Work)) throw new ArgumentOutOfRangeException(nameof(period));
        bool work = period == GrowthPeriod.Work;
        long elapsed = seconds * (work ? 4L : 1L);
        double Drain(double value, int rate) => Math.Max(0, Math.Round(value * Units) - elapsed * rate) / Units;
        p = p with { Food = Drain(p.Food, 12), Water = Drain(p.Water, 16), Energy = Drain(p.Energy, 10), Fun = Drain(p.Fun, 8) };
        if (!work) return p;
        checked
        {
            int ticks = (int)((p.WorkSeconds % GrowthBalance.PaySeconds + seconds) / GrowthBalance.PaySeconds);
            // Equipping at the end of a pay period must not give retroactive credit.
            long toolSeconds = p.ToolSeconds + (p.ToolEquipped ? (long)seconds : 0);
            int toolBonus = (int)(toolSeconds / GrowthBalance.PaySeconds) * GrowthBalance.ToolBonus;
            int today = p.TodaySeconds + seconds;
            bool firstFocus = p.TodaySeconds < GrowthBalance.FocusSeconds && today >= GrowthBalance.FocusSeconds;
            return p with
            {
                WorkSeconds = p.WorkSeconds + seconds, TodaySeconds = today, Xp = p.Xp + ticks,
                Coins = p.Coins + ticks * GrowthBalance.PayCoins + toolBonus,
                ToolSeconds = (int)(toolSeconds % GrowthBalance.PaySeconds),
                Bond = Math.Min(MaxBond, p.Bond + (firstFocus ? 2 : 0))
            };
        }
    }

    private static GrowthProfile Care(GrowthProfile p, int bit, double before, double after, bool manual = true)
    {
        if (before >= 100)
            throw new InvalidOperationException(L.T("这项状态已满。", "This need is already full."));
        if (manual && before <= 60 && after > before && (p.CareMask & bit) == 0)
            p = p with { CareMask = p.CareMask | bit, Bond = Math.Min(MaxBond, p.Bond + 2) };
        if (after > 50) p = p with { NotifiedMask = p.NotifiedMask & ~bit };
        after = Math.Min(100, after);
        return bit switch
        {
            FoodBit => p with { Food = after },
            WaterBit => p with { Water = after },
            EnergyBit => p with { Energy = after },
            FunBit => p with { Fun = after },
            _ => throw new ArgumentOutOfRangeException(nameof(bit))
        };
    }

    internal static GrowthProfile Apply(GrowthProfile profile, GrowthAction action, DateOnly day)
    {
        var p = ForDay(profile, day);
        int price = GrowthCollection.Price(action);
        GrowthCollection.CheckEligibility(p, action);
        if (p.Coins < price)
            throw new InvalidOperationException(L.T("这个角色的金币不足。", "This character needs more coins."));
        p = p with { Coins = p.Coins - price };
        return action switch
        {
            GrowthAction.BuyMeal => p with { Meals = checked(p.Meals + 1) },
            GrowthAction.BuyAndEat => Care(p, FoodBit, p.Food, p.Food + 50),
            GrowthAction.EatMeal when p.Meals > 0 => Care(p with { Meals = p.Meals - 1 }, FoodBit, p.Food, p.Food + 50),
            GrowthAction.EatMeal => throw new InvalidOperationException(L.T("背包里没有餐点。", "No meals in this backpack.")),
            GrowthAction.BuyWish => p with { WishDate = p.Day, Bond = Math.Min(MaxBond, p.Bond + 8) },
            GrowthAction.FreeMeal when p.Food <= 30 => Care(p, FoodBit, p.Food, p.Food + 25),
            GrowthAction.FreeMeal => throw new InvalidOperationException(L.T("饱腹降到 30 或以下可领简餐。", "Free meals are available at 30 fullness or below.")),
            GrowthAction.Drink => Care(p, WaterBit, p.Water, p.Water + 50),
            GrowthAction.AutoMeal when p.Food <= 30 => Care(p, FoodBit, p.Food, p.Food + 25, manual: false),
            GrowthAction.AutoDrink when p.Water <= 30 => Care(p, WaterBit, p.Water, p.Water + 50, manual: false),
            GrowthAction.Play => PlayWithToy(p),
            GrowthAction.RoomDay or GrowthAction.RoomNight => p with { RoomNight = action == GrowthAction.RoomNight },
            GrowthAction.WinGame or GrowthAction.ShowDesk or GrowthAction.HideDesk or
                GrowthAction.AddressDefault or GrowthAction.AddressFirst or GrowthAction.AddressSecond =>
                ApplyPlayProgress(p, action),
            _ => ApplyCollection(p, action)
        };
    }
}
