using System;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace DesktopPet.PetGrowth;

// Synthetic characters only. A v1 row is exercised in an isolated SQLite file.
internal static class GrowthCollectionChecks
{
    private static bool Rejected(Action action)
    {
        try { action(); return false; }
        catch (InvalidOperationException) { return true; }
    }

    internal static void Run(Action<bool, string> check)
    {
        DateOnly day = new(2026, 2, 10);
        GrowthProfile Act(GrowthProfile p, GrowthAction action) => GrowthRules.Apply(p, action, day);
        GrowthProfile Work(GrowthProfile p, int seconds) => GrowthRules.Advance(p, seconds, GrowthPeriod.Work, day);
        GrowthProfile Nap(GrowthProfile p, int seconds) => GrowthRules.Advance(p, seconds, GrowthPeriod.Nap, day);
        var start = new GrowthProfile("gpt") { Day = day, Coins = 5000, Fun = 5, Energy = 0, Water = 40 };
        var bag = Act(start, GrowthAction.BuyDrink);
        check(bag is { Coins: 4988, Drinks: 1, TriedDrink: false, Water: 40 } &&
            Rejected(() => Act(start with { Coins = 11 }, GrowthAction.BuyDrink)) &&
            Rejected(() => Act(start, GrowthAction.UseDrink)), "drink_purchase_scoped_and_requires_stock");
        var drank = Act(bag with { Fun = 42, NotifiedMask = 15 }, GrowthAction.UseDrink);
        check(drank is { Water: 90, Fun: 52, Drinks: 0, TriedDrink: true, Bond: 2, CareMask: 2, NotifiedMask: 5 } &&
            GrowthCollection.Unlocked(drank, 2), "drink_clears_two_reminders_rewards_water_only");
        check(Act(bag with { Water = 100 }, GrowthAction.UseDrink) is { Fun: 15, Bond: 0, Drinks: 0 } &&
            Act(bag with { Fun = 100 }, GrowthAction.UseDrink) is { Water: 90, Fun: 100 } &&
            Rejected(() => Act(bag with { Water = 100, Fun = 100 }, GrowthAction.UseDrink)), "drink_only_when_useful");

        check(Rejected(() => Act(start, GrowthAction.EquipToy)) &&
            Rejected(() => Act(Work(start, 17999), GrowthAction.BuyTool)), "gear_ownership_and_skill_gates");
        var toy = Act(start, GrowthAction.BuyToy);
        var equipped = Act(toy, GrowthAction.EquipToy);
        check(toy is { HasToy: true, ToyEquipped: false, Coins: 4920 } &&
            Rejected(() => Act(toy, GrowthAction.BuyToy)) && Rejected(() => Act(equipped, GrowthAction.EquipToy)) &&
            Act(toy, GrowthAction.Play).Fun == 35, "toy_requires_manual_equip_unique_slot");
        var played = Act(equipped, GrowthAction.Play);
        var reequipped = Act(Act(played, GrowthAction.UnequipToy), GrowthAction.EquipToy);
        check(played is { ToyBonusUsed: true, Fun: 50, Bond: 2 } && Act(reequipped, GrowthAction.Play).Fun == 80 &&
            GrowthRules.Apply(reequipped, GrowthAction.Play, day.AddDays(-1)).Fun == 80 &&
            GrowthRules.Apply(reequipped, GrowthAction.Play, day.AddDays(1)).Fun == 95,
            "toy_bonus_once_per_day_no_reequip_or_clock_rollback");
        var pillow = Act(played, GrowthAction.BuyPillow);
        var rested = Act(pillow, GrowthAction.EquipPillow);
        check(pillow.Coins == 4560 && Nap(pillow, 1200).Energy == 40 && Nap(rested, 600).Energy == 25 &&
            Nap(rested, 1200) == Enumerable.Range(0, 1200).Aggregate(rested, (p, _) => Nap(p, 1)) &&
            Nap(rested, 1200).Energy == 50 && Nap(Act(rested, GrowthAction.UnequipPillow), 1200).Energy == 40,
            "pillow_only_boosts_equipped_nap_seconds");
        var tool = Act(Work(rested, 18299), GrowthAction.BuyTool);
        var full = Act(tool, GrowthAction.EquipTool);
        check(full is { ToyEquipped: true, PillowEquipped: true, ToolEquipped: true, Coins: 4920 } &&
            GrowthCollection.Unlocked(tool, 3) && Work(full, 1) is { Coins: 4930, ToolSeconds: 1 },
            "three_slots_independent_no_retroactive_tool_bonus");
        var off = Act(Work(full, 299), GrowthAction.UnequipTool);
        var on = Act(Work(off, 300), GrowthAction.EquipTool);
        var next = GrowthRules.Advance(on, 300, GrowthPeriod.Idle, day.AddDays(1));
        check(on is { Coins: 4940, ToolSeconds: 299 } && next.ToolSeconds == 299 &&
            Work(next, 1) is { ToolSeconds: 0, Coins: 4941 } &&
            Work(full, 1200) == Enumerable.Range(0, 1200).Aggregate(full, (p, _) => Work(p, 1)),
            "tool_only_counts_equipped_work_preserving_fraction_across_days");

        var first = Act(full with { Bond = 41 }, GrowthAction.BuyWish);
        check(first.Bond == 49 && Rejected(() => Act(first, GrowthAction.BuyWish2)) &&
            Rejected(() => Act(full with { Bond = 300 }, GrowthAction.BuyWish2)) &&
            Rejected(() => Act(first with { Bond = 300 }, GrowthAction.BuyWish3)), "wish_chain_requires_previous_and_bond");
        var second = Act(first with { Bond = 50 }, GrowthAction.BuyWish2);
        var third = Act(second with { Bond = 150 }, GrowthAction.BuyWish3);
        check(second is { Bond: 50, Coins: 4200 } && third is { Bond: 150, Coins: 1800 } &&
            Rejected(() => Act(second with { Bond = 149 }, GrowthAction.BuyWish3)) &&
            Rejected(() => Act(second with { Bond = 150, Coins = 2399 }, GrowthAction.BuyWish3)) &&
            Rejected(() => Act(second, GrowthAction.BuyWish2)) && Rejected(() => Act(third, GrowthAction.BuyWish3)),
            "late_wishes_unique_no_extra_bond_no_overdraft");
        check(!GrowthCollection.Unlocked(Work(start, 1499), 0) && GrowthCollection.Unlocked(Work(start, 1500), 0) &&
            !GrowthCollection.Unlocked(Work(start, 53999), 4) && GrowthCollection.Unlocked(Work(start, 54000), 4) &&
            !GrowthCollection.Unlocked(Work(start, 108000) with { Bond = 299 }, 7) &&
            Rejected(() => Act(start, GrowthAction.PinCard0)), "album_thresholds_locked_cards_hidden");
        var complete = Work(third, 90000) with { Bond = 300, Drinks = 1 };
        complete = Act(complete, GrowthAction.UseDrink);
        for (int i = 0; i < GrowthCollection.CardCount; i++)
            complete = Act(complete, (GrowthAction)((int)GrowthAction.PinCard0 + i));
        check(complete.PinnedCard == 7 && Act(complete, GrowthAction.UnpinCard).PinnedCard == -1 &&
            Enumerable.Range(0, 8).All(i => GrowthCollection.Unlocked(GrowthRules.ForDay(complete, day.AddDays(1)), i)),
            "all_eight_cards_selectable_and_permanent");
        CheckStorage(check, complete);
    }

    private static void CheckStorage(Action<bool, string> check, GrowthProfile complete)
    {
        const string legacy = """
            {"SkinId":"deepseek","Coins":300,"Bond":300,"Xp":360,"WorkSeconds":108000,
             "Day":"2026-02-10","TodaySeconds":80,"CareMask":1,"Meals":2,"WishDate":"2026-02-09",
             "Food":75,"Water":70,"Energy":62,"Fun":56,"NotifiedMask":0}
            """;
        string path = Path.Combine(Path.GetTempPath(), "AIPet-collection-" + Guid.NewGuid().ToString("N") + ".db");
        var day = complete.Day;
        try
        {
            using (var initial = new GrowthStore(path)) initial.Save(complete);
            using (var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString()))
            {
                db.Open();
                using var command = db.CreateCommand();
                command.CommandText = "INSERT INTO profiles (skin, revision, state) VALUES ('deepseek', 5, $state)";
                command.Parameters.AddWithValue("$state", legacy);
                command.ExecuteNonQuery();
            }
            using var store = new GrowthStore(path);
            var old = store.Load("deepseek", day);
            check(old is { Coins: 300, Bond: 300, CareMask: 1, Meals: 2, PinnedCard: -1, Drinks: 0, Revision: 5 } &&
                Enumerable.Range(0, 8).Where(i => GrowthCollection.Unlocked(old, i)).SequenceEqual([0, 1, 4, 7]),
                "legacy_row_retains_items_and_backfills_achievements");
            var upgraded = store.Apply(old, GrowthAction.BuyDrink, day, "purchase");
            check(upgraded is { Coins: 288, Drinks: 1, Revision: 6 } &&
                store.Apply(old, GrowthAction.BuyDrink, day, "purchase") == upgraded &&
                store.Load("gpt", day) == (complete with { Revision = 1 }), "upgraded_transaction_idempotent_and_scoped");
            var imported = store.Restore("deepseek", "{\"Version\":1,\"Character\":" + legacy + "}", day);
            string backup = store.Export(imported);
            check(imported == (old with { Revision = imported.Revision }) && backup.Contains("\"Version\":4"),
                "legacy_backup_reexports_v4");
            check(Rejected(() => store.Restore("deepseek", backup.Replace("\"PinnedCard\":-1", "\"PinnedCard\":2"), day)) &&
                Rejected(() => store.Restore("deepseek", backup.Replace("\"ToyEquipped\":false", "\"ToyEquipped\":true"), day)) &&
                Rejected(() => store.Restore("deepseek", backup.Replace("\"ToolSeconds\":0", "\"ToolSeconds\":300"), day)) &&
                Rejected(() => store.Restore("deepseek", backup.Replace("\"Drinks\":0,", ""), day)) &&
                Rejected(() => store.Restore("deepseek", backup.Replace("\"Version\":4", "\"Version\":1"), day)) &&
                Rejected(() => store.Save(imported with { Wish3Date = day })) && store.Load("deepseek", day) == imported,
                "invalid_collection_save_never_overwrites_progress");
            string all = store.Export(complete);
            var empty = store.Reset("gpt", day);
            var restored = store.Restore("gpt", all, day);
            check(empty is { HasToy: false, TriedDrink: false, PinnedCard: -1 } &&
                restored == (complete with { Revision = restored.Revision }) && store.Load("deepseek", day) == imported,
                "v4_roundtrip_equipment_wishes_cards_and_clock_fractions");
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }
}
