using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace DesktopPet.PetGrowth;

// Entirely synthetic intervals and a private, disposable SQLite file.
internal static class GrowthStoreChecks
{
    internal static int Run()
    {
        var checks = new List<string>();
        string? error = null;
        try
        {
            Run((ok, label) =>
            {
                if (!ok) throw new InvalidOperationException(label);
                checks.Add(label);
            });
        }
        catch (Exception ex) { error = ex.ToString(); }
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "pet-growth-store-validation.json"),
            JsonSerializer.Serialize(new { passed = error == null, assertions = checks.Count, checks, error,
                realAccounts = false, realProfileAccess = false }, new JsonSerializerOptions { WriteIndented = true }));
        return error == null ? 0 : 1;
    }

    internal static void Run(Action<bool, string> check)
    {
        DateOnly day = new(2026, 1, 8), tomorrow = day.AddDays(1);
        GrowthProfile Work(GrowthProfile p, int seconds) => GrowthRules.Advance(p, seconds, GrowthPeriod.Work, day);
        GrowthProfile Care(GrowthProfile p, GrowthAction action) => GrowthRules.Apply(p, action, day);
        static bool Rejected(Action action)
        {
            try { action(); return false; }
            catch (InvalidOperationException) { return true; }
        }

        var start = new GrowthProfile("deepseek") { Day = day };
        var first = Work(start, 1500);
        check(first is { Coins: 80, Xp: 5, Bond: 2, WorkSeconds: 1500, TodaySeconds: 1500 }, "first_25_minutes");
        var hour = Work(first, 2100);
        check(hour is { Coins: 150, Xp: 12, Bond: 2, Food: 73, Water: 69, Energy: 75, Fun: 77 } &&
            GrowthRules.Level(hour.Xp) == 2, "one_hour_example");
        var shift = Work(start, 14400);
        check(shift is { Food: 37, Water: 21, Energy: 45, Fun: 53 }, "four_hours_example");
        check(Enumerable.Range(0, 3600).Aggregate(start, (p, _) => Work(p, 1)) == hour, "per_second_and_batched_ticks_agree");
        var idle = GrowthRules.Advance(start, 3600, GrowthPeriod.Idle, day);
        check(idle is { Coins: 30, WorkSeconds: 0, Xp: 0, Food: 82, Water: 81, Energy: 82.5, Fun: 83 }, "idle_quarter_decay");
        var thirsty = shift with { NotifiedMask = 15 };
        var drink = Care(thirsty, GrowthAction.Drink);
        check(drink is { Water: 71, NotifiedMask: 13, Bond: 4 }, "drink_resets_only_its_reminder");
        check(Care(Work(drink, 3600), GrowthAction.Drink).Bond == 4, "cannot_farm_daily_care");
        var nap = GrowthRules.Advance(drink, 300, GrowthPeriod.Nap, day);
        check(nap == (drink with { Energy = 55, CareMask = 6, NotifiedMask = 9, Bond = 6 }), "partial_nap_pauses_other_needs_and_awards_once");
        var asleep = GrowthRules.Advance(nap, 900, GrowthPeriod.Nap, day);
        check(asleep is { Energy: 85, Bond: 6 }, "nap_rest_is_proportional");
        var cared = Care(Care(asleep, GrowthAction.Play), GrowthAction.BuyAndEat);
        check(cared is { Bond: 10, CareMask: 15, Meals: 0, NotifiedMask: 0 }, "four_care_types_once_each");
        var next = GrowthRules.Advance(cared, 1500, GrowthPeriod.Work, tomorrow);
        check(next is { TodaySeconds: 1500, CareMask: 0, Bond: 12 }, "next_day_resets_only_daily_rewards");
        check(Work(next, 1500).Bond == 12 && Work(next, 1500).Day == tomorrow, "clock_rollback_no_bonus");
        check(Care(start with { Coins = 0, Food = 30 }, GrowthAction.FreeMeal) is { Coins: 0, Food: 55, Bond: 2 } &&
            Rejected(() => Care(start with { Food = 30.01 }, GrowthAction.FreeMeal)), "free_food_threshold");
        check(Care(shift with { Bond = 299 }, GrowthAction.Play).Bond == 300 &&
            Work(start, 86400) is { Food: 0, Water: 0, Energy: 0, Fun: 0, Xp: 288 }, "bond_and_needs_saturate_without_lost_wages");
        check(new[] { 0, 12, 60, 180, 360 }.Select(GrowthRules.Level).SequenceEqual(new[] { 1, 2, 3, 4, 5 }) &&
            new[] { 0, 10, 50, 150, 300 }.Select(GrowthRules.Rank).SequenceEqual(new[] { 0, 1, 2, 3, 4 }), "level_and_rank_thresholds");
        check(new[] { 0, 12, 60, 180, 360 }.Select(GrowthRules.NextLevelAt).SequenceEqual(new[] { 12, 60, 180, 360, 0 }) &&
            new[] { 0, 10, 50, 150, 300 }.Select(GrowthRules.NextRankAt).SequenceEqual(new[] { 10, 50, 150, 300, 0 }), "next_milestones");

        string path = Path.Combine(Path.GetTempPath(), "AIPet-growth-" + Guid.NewGuid().ToString("N") + ".db");
        try
        {
            using (var db = new GrowthStore(path))
            {
                string[] skins = ["deepseek", "gemini", "claude", "gpt", "grok", "glm", "kimi", "minimax", "qwen"];
                for (int i = 0; i < skins.Length; i++)
                    db.Save(Work(db.Load(skins[i], day), i * 300));
                check(skins.Select(id => db.Load(id, day).Xp).SequenceEqual(Enumerable.Range(0, 9)), "nine_separate_wallets");
                db.Save(Work(db.Load("deepseek", day), 240));
                db.Save(Work(db.Reset("gpt", day), 360));
            }
            using var store = new GrowthStore(path);
            var a = store.Save(Work(store.Load("deepseek", day), 60));
            var b = store.Load("GPT", day);
            check(a.Coins == 40 && b is { Coins: 40, WorkSeconds: 360 }, "skin_switch_and_reboot_keep_sub_pay_progress");
            var carried = GrowthRules.Advance(b, 240, GrowthPeriod.Work, tomorrow);
            check(carried is { TodaySeconds: 240, WorkSeconds: 600, Coins: 50, Xp: 2 }, "midnight_keeps_wage_remainder");
            var stored = store.Apply(b, GrowthAction.BuyMeal, day, "bag");
            check(stored is { Meals: 1, Coins: 20 } && stored.Food == b.Food && store.Load("deepseek", day) == a, "buy_without_consuming_is_scoped");
            check(store.Apply(b, GrowthAction.BuyMeal, day, "bag") == stored &&
                Rejected(() => store.Apply(a, GrowthAction.BuyMeal, day, "bag")), "duplicate_purchase_is_idempotent_and_bound_to_skin");
            check(Rejected(() => store.Save(b)) && Rejected(() => store.Apply(b, GrowthAction.BuyMeal, day, "stale")) &&
                store.Load("gpt", day) == stored, "stale_write_cannot_replace_a_purchase");
            var eaten = store.Apply(stored, GrowthAction.EatMeal, day, "lunch");
            check(eaten is { Food: 100, Meals: 0, Coins: 20 } && Rejected(() =>
                store.Apply(eaten, GrowthAction.BuyAndEat, day, "full")) && store.Load("gpt", day) == eaten, "full_meal_never_charged");
            check(Rejected(() => store.Apply(a, GrowthAction.BuyWish, day, "poor")) &&
                Rejected(() => store.Apply(a, GrowthAction.EatMeal, day, "empty")), "no_overdraft_or_empty_meal");
            var meal = store.Apply(Work(a, 3300), GrowthAction.BuyAndEat, day, "rice");
            var gift = store.Apply(meal, GrowthAction.BuyWish, day, "bowl");
            check(gift is { Food: 100, HasWish: true, Coins: 10, Bond: 10, Xp: 12 } && gift.WishDate == day &&
                Rejected(() => store.Apply(Work(gift, 3600), GrowthAction.BuyWish, day, "second")), "first_wish_once_including_unsaved_earnings");
            string json = store.Export(gift);
            check(Rejected(() => store.Restore("gpt", json, day)) && Rejected(() => store.Restore("deepseek", "{}", day)) &&
                Rejected(() => store.Restore("deepseek", json.Replace("\"Coins\":10", "\"Coins\":-10"), day)) &&
                store.Load("deepseek", day) == gift, "wrong_character_or_corrupt_backup_rejected");
            var reset = store.Reset("deepseek", day);
            check(reset is { Coins: 30, Meals: 0, Bond: 0, Xp: 0, HasWish: false } && Rejected(() => store.Save(gift)),
                "reset_rejects_old_clock_writes");
            var restored = store.Restore("deepseek", json, tomorrow);
            check(restored == (gift with { Day = tomorrow, TodaySeconds = 0, CareMask = 0, Revision = restored.Revision }) &&
                store.Load("gpt", day) == eaten, "scoped_restore_preserves_other_characters");
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }
}
