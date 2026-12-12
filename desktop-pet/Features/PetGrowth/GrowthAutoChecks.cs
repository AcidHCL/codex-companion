using System;

namespace DesktopPet.PetGrowth;

// Simulated foreground time and one in-memory database. No real timers, chat,
// models, OS events, desktop settings or user profiles participate.
internal static class GrowthAutoChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var now = new GrowthSample("deepseek", 1000, new DateTimeOffset(2026, 1, 3, 8, 0, 0, TimeSpan.Zero),
            true, false, null, 25);
        var day = now.Day;
        var p = new GrowthProfile("deepseek")
        {
            Day = day, Coins = 0, Meals = 2, Drinks = 1, Food = 30, Water = 10, Energy = 20,
            Bond = 7, NotifiedMask = 15, HasToy = true, ToyEquipped = true
        };
        GrowthProfile Apply(GrowthProfile pet, GrowthAction action) => GrowthRules.Apply(pet, action, day);
        bool Denied(GrowthProfile pet, GrowthAction action)
        {
            try { Apply(pet, action); return false; }
            catch (InvalidOperationException) { return true; }
        }

        var meal = Apply(p, GrowthAction.AutoMeal);
        var water = Apply(meal, GrowthAction.AutoDrink);
        check(meal == (p with { Food = 55, NotifiedMask = 14 }) &&
            water == (meal with { Water = 60, NotifiedMask = 12 }), "auto_food_water_free_no_bag_bond_or_unlocks");
        check(Denied(p with { Food = 30.01 }, GrowthAction.AutoMeal) &&
            Denied(p with { Water = 30.01 }, GrowthAction.AutoDrink) &&
            Apply(p with { Water = 30 }, GrowthAction.AutoDrink).Water == 80,
            "auto_food_water_threshold_inclusive");
        var empty = p with { Food = 0, Water = 0, Meals = 0, Drinks = 0 };
        var partial = Apply(Apply(empty, GrowthAction.AutoMeal), GrowthAction.AutoDrink);
        check(partial == (empty with { Food = 25, Water = 50 }) &&
            Apply(partial, GrowthAction.FreeMeal) is { Bond: 9, CareMask: 1 },
            "auto_care_preserves_low_reminder_and_manual_free_meal_reward");
        var manual = Apply(Apply(water, GrowthAction.EatMeal), GrowthAction.Drink);
        check(manual is { Bond: 11, CareMask: 3, Meals: 1, Drinks: 1, Food: 100, Water: 100 },
            "manual_meal_and_water_still_earn_after_auto_care");

        var bed = p with { HasPillow = true, PillowEquipped = true };
        var rested = GrowthRules.Advance(bed, GrowthBalance.NapSeconds, GrowthPeriod.Nap, day, autoNap: true);
        check(rested == (bed with { Energy = 70, NotifiedMask = 11 }) &&
            GrowthRules.Advance(bed, GrowthBalance.NapSeconds, GrowthPeriod.Nap, day) ==
                (rested with { Bond = 9, CareMask = 4 }), "auto_pillow_bonus_without_manual_reward");
        var next = GrowthRules.Advance(bed with { CareMask = 15, ToyBonusUsed = true }, 120,
            GrowthPeriod.Nap, day.AddDays(1), autoNap: true);
        check(next is { Energy: 25, CareMask: 0, Bond: 7, ToyBonusUsed: false } && next.Day == day.AddDays(1),
            "auto_sleep_across_day_never_claims_daily_bond");

        using var db = new GrowthStore(":memory:");
        db.Save(p);
        db.Save(bed with { SkinId = "gpt", Energy = 30 });
        db.Save(bed with { SkinId = "kimi", Energy = 10, HasTool = true, ToolEquipped = true,
            WorkSeconds = 18299, Xp = 60, ToolSeconds = GrowthBalance.PaySeconds - 1 });
        using var session = new GrowthSession(db, now);
        GrowthProfile Active() => session.Profile(session.ActiveId);
        void Step(int ms, Func<GrowthSample, GrowthSample>? change = null)
        {
            now = now with { Ticks = now.Ticks + ms, Local = now.Local.AddMilliseconds(ms) };
            if (change != null) now = change(now);
            session.Update(now);
        }
        void Act(GrowthAction action) => session.Perform(session.ActiveId, action, Guid.NewGuid().ToString("N"));

        session.Perform("deepseek", GrowthAction.AutoMeal, "auto-meal");
        session.Perform("deepseek", GrowthAction.AutoMeal, "auto-meal");
        Act(GrowthAction.AutoDrink);
        check(Active() == (water with { Revision = 3 }) && db.Load("deepseek", day) == Active(),
            "auto_receipts_commit_once_with_zero_coins");
        check(session.TryAutoNap() && session.AutoNapping && !session.TryAutoNap(), "auto_nap_start_only_once");
        Step(10000, s => s with { Available = false });
        var locked = Active();
        Step(3600000);
        check(Active() == locked && session.NapRemaining == GrowthBalance.NapSeconds - 10,
            "auto_nap_paused_while_locked");
        Step(0, s => s with { Available = true });
        for (int i = 10; i < GrowthBalance.NapSeconds; i += 10) Step(10000);
        check(!session.AutoNapping && !session.TryAutoNap() && session.NapRemaining == 0 &&
            Active() is { Energy: 60, Food: 55, Water: 60, Meals: 2, Drinks: 1, Coins: 0, Bond: 7, CareMask: 0 },
            "auto_nap_finishes_at_twenty_minutes_without_wages_or_bond");
        var saved = Active();
        Step(0, s => s with { Skin = "gpt", Available = false });
        check(!session.TryAutoNap(), "auto_nap_cannot_start_while_hidden");
        Step(0, s => s with { Available = true });
        check(session.TryAutoNap(), "auto_nap_starts_at_thirty_energy");
        Step(800);
        session.StopAutoNap();
        check(!session.AutoNapping && session.NapRemaining == 0, "auto_nap_can_be_stopped");
        Act(GrowthAction.Nap);
        session.StopAutoNap();
        Step(200);
        check(!session.AutoNapping && session.NapRemaining == GrowthBalance.NapSeconds && !session.TryAutoNap() &&
            Active() is { Energy: 30, Bond: 7 }, "manual_sleep_independent_of_auto_stop_and_fractions");
        Step(800);
        check(Active() is { Energy: > 30, Bond: 9, CareMask: 4 }, "manual_nap_reward_after_cancelled_auto_sleep");
        Step(0, s => s with { Skin = "kimi" });
        check(session.TryAutoNap(), "auto_nap_new_character");
        Step(1000, s => s with { Chat = true });
        check(!session.AutoNapping && !session.TryAutoNap() && session.Working &&
            Active() is { Energy: > 10, Bond: 7, Coins: 0, ToolSeconds: 299 }, "auto_nap_interrupted_by_work");
        Step(1000);
        check(Active() is { Coins: 11, ToolSeconds: 0, WorkSeconds: 18300, Xp: 61, Bond: 7 },
            "tool_and_wages_apply_only_to_real_work_after_auto_nap");
        Act(GrowthAction.Nap);
        session.StopAutoNap();
        check(session.NapQueued && !session.TryAutoNap(), "auto_care_cannot_steal_or_cancel_manual_queue");
        Step(0, s => s with { Chat = false });
        Step(1000);
        check(!session.NapQueued && !session.AutoNapping && Active() is { Bond: 9, CareMask: 4 },
            "queued_manual_nap_preserves_manual_rewards");
        Act(GrowthAction.Nap);
        check(session.TryAutoNap(), "auto_nap_before_focus");
        Act(GrowthAction.Focus);
        check(!session.AutoNapping && !session.TryAutoNap() && session.Working, "focus_preempts_auto_nap");
        Act(GrowthAction.Focus);
        check(session.TryAutoNap(), "auto_nap_before_pet_switch");
        Step(1000, s => s with { Skin = "deepseek" });
        check(!session.AutoNapping && session.NapRemaining == 0 && Active() == saved &&
            session.Profile("kimi") is { Coins: 11, Bond: 9 }, "switch_stops_auto_nap_and_isolates_progress");
    }
}
