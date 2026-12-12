using System;
using System.IO;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;

namespace DesktopPet.PetGrowth;

internal static class GrowthPlayProgressChecks
{
    private static bool Rejected(Action action)
    {
        try { action(); return false; }
        catch (InvalidOperationException) { return true; }
    }

    internal static void Run(Action<bool, string> check)
    {
        DateOnly day = new(2026, 3, 2);
        GrowthProfile Act(GrowthProfile p, GrowthAction a) => GrowthRules.Apply(p, a, day);
        var starter = new GrowthProfile("qwen") { Day = day, Xp = 59, WorkSeconds = 59 * GrowthBalance.PaySeconds, Bond = 149 };
        check(!GrowthPlayRules.CanPlay(starter) && Rejected(() => Act(starter, GrowthAction.WinGame)) &&
            !GrowthPlayRules.CanAddress(starter) && Rejected(() => Act(starter, GrowthAction.AddressFirst)) &&
            Rejected(() => Act(starter, GrowthAction.AddressSecond)), "play_locked_before_milestones");

        var ready = starter with { Xp = 60, WorkSeconds = 60 * GrowthBalance.PaySeconds, Fun = 5,
            HasToy = true, ToyEquipped = true, NotifiedMask = 8, Bond = 150 };
        var win = Act(ready, GrowthAction.WinGame);
        check(GrowthPlayRules.CanPlay(ready) && win == (Act(ready, GrowthAction.Play) with { GameWins = 1 }) &&
            win is { Fun: 50, Bond: 152, ToyBonusUsed: true, Coins: 30, Xp: 60 }, "round_uses_existing_play_reward");
        var twice = Act(win, GrowthAction.WinGame);
        check(twice is { Fun: 80, Bond: 152, GameWins: 2, NotifiedMask: 0 } &&
            Act(win, GrowthAction.Play) == (twice with { GameWins = 1 }) &&
            Act(Act(ready, GrowthAction.Play), GrowthAction.WinGame) == (twice with { GameWins = 1 }),
            "game_and_regular_play_share_daily_allowances");
        var full = ready with { Fun = 100, NotifiedMask = 0 };
        check(Act(full, GrowthAction.WinGame) == (full with { GameWins = 1 }) &&
            Act(ready with { ToyEquipped = false }, GrowthAction.WinGame) is { Fun: 35, ToyBonusUsed: false },
            "game_at_full_fun_keeps_toy_and_bond_allowances");
        var tomorrow = GrowthRules.Apply(win, GrowthAction.WinGame, day.AddDays(1));
        check(tomorrow is { Fun: 95, Bond: 154, GameWins: 2 } &&
            Act(tomorrow, GrowthAction.WinGame) is { Fun: 100, Bond: 154, GameWins: 3 },
            "daily_reset_preserves_wins_and_handles_clock_rollback");

        var first = Act(ready, GrowthAction.AddressFirst);
        var second = Act(first, GrowthAction.AddressSecond);
        check(GrowthPlayRules.CanAddress(ready) && first.AddressChoice == 1 && second.AddressChoice == 2 &&
            Rejected(() => Act(first, GrowthAction.AddressFirst)) && Act(second, GrowthAction.AddressDefault) == ready,
            "nickname_switch_and_reset");
        var level4 = second with { Xp = 180, WorkSeconds = 180 * GrowthBalance.PaySeconds };
        var desk = Act(level4, GrowthAction.ShowDesk);
        check(!GrowthPlayRules.CanDecorate(second with { Xp = 179 }) && Rejected(() => Act(second, GrowthAction.ShowDesk)) &&
            GrowthPlayRules.CanDecorate(level4) && desk.DeskVisible && Rejected(() => Act(desk, GrowthAction.ShowDesk)) &&
            Act(desk, GrowthAction.HideDesk) == level4, "desk_gates_and_reversibility");

        using var db = new GrowthStore(":memory:");
        var a = db.Save(desk);
        var b = db.Save(desk with { SkinId = "gpt", AddressChoice = 0, DeskVisible = false });
        var paid = db.Apply(a, GrowthAction.WinGame, day, "round");
        check(db.Apply(a, GrowthAction.WinGame, day, "round") == paid &&
            db.Apply(paid, GrowthAction.WinGame, day, "round") == paid && paid.GameWins == 1 &&
            Rejected(() => db.Apply(b, GrowthAction.WinGame, day, "round")) &&
            Rejected(() => db.Apply(paid, GrowthAction.HideDesk, day, "round")) && db.Load("gpt", day) == b,
            "round_receipt_bound_to_once_character_and_action");
        check(Rejected(() => db.Export(starter with { GameWins = 1 })) && Rejected(() => db.Export(desk with { GameWins = -1 })) &&
            Rejected(() => db.Export(starter with { DeskVisible = true })) && Rejected(() => db.Export(starter with { AddressChoice = 1 })) &&
            Rejected(() => db.Export(desk with { AddressChoice = 3 })) && Rejected(() => db.Export(desk with { AddressChoice = -1 })),
            "reject_locked_or_unknown_play_choices");
        string backup = db.Export(paid);
        foreach (string field in new[] { "GameWins", "AddressChoice", "DeskVisible" })
        {
            var broken = JsonNode.Parse(backup)!;
            broken["Character"]!.AsObject().Remove(field);
            check(Rejected(() => db.Restore(a.SkinId, broken.ToJsonString(), day)) &&
                db.Load(a.SkinId, day) == paid, "reject_partial_play_backup_" + field);
        }
        check(Rejected(() => db.Restore(b.SkinId, backup, day)) &&
            Rejected(() => db.Restore(a.SkinId, backup.Replace("\"Version\":4", "\"Version\":2"), day)) &&
            db.Load(a.SkinId, day) == paid && db.Load(b.SkinId, day) == b, "wrong_play_backup_scope_or_version");
        var reset = db.Reset(a.SkinId, day);
        var restored = db.Restore(a.SkinId, backup, day);
        check(reset is { GameWins: 0, DeskVisible: false, AddressChoice: 0 } &&
            restored == (paid with { Revision = restored.Revision }) && db.Load(b.SkinId, day) == b,
            "play_progress_roundtrip_scoped");
        CheckUpgrade(day, check);
    }

    private static void CheckUpgrade(DateOnly day, Action<bool, string> check)
    {
        const string v2 = """
            {"SkinId":"kimi","Coins":316,"Bond":160,"Xp":180,"WorkSeconds":54000,"Day":"2026-03-02",
             "TodaySeconds":450,"CareMask":0,"Meals":3,"WishDate":"2026-02-10","Food":80,"Water":85,"Energy":50,
             "Fun":100,"NotifiedMask":0,"Drinks":2,"TriedDrink":true,"HasToy":true,"HasPillow":true,"HasTool":true,
             "ToyEquipped":true,"PillowEquipped":false,"ToolEquipped":true,"ToyBonusUsed":false,"ToolSeconds":256,
             "Wish2Date":"2026-02-15","Wish3Date":null,"PinnedCard":5}
            """;
        string path = Path.Combine(Path.GetTempPath(), "AIPet-play-" + Guid.NewGuid().ToString("N") + ".db");
        try
        {
            using var store = new GrowthStore(path);
            _ = store.Load("kimi", day);
            using var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
            db.Open();
            using var cmd = db.CreateCommand();
            cmd.CommandText = "INSERT INTO profiles (skin,revision,state) VALUES ('kimi',9,$state)";
            cmd.Parameters.AddWithValue("$state", v2);
            cmd.ExecuteNonQuery();
            cmd.CommandText = "SELECT state FROM profiles WHERE skin='kimi'";
            var old = store.Load("kimi", day);
            check(old is { GameWins: 0, AddressChoice: 0, DeskVisible: false, Coins: 316, PinnedCard: 5, ToolSeconds: 256,
                Revision: 9 } && (string?)cmd.ExecuteScalar() == v2, "read_v2_row_without_mutating_it");
            var upgraded = store.Apply(old, GrowthAction.WinGame, day, "first-round");
            check(upgraded == (old with { GameWins = 1, Revision = 10 }) &&
                ((string)cmd.ExecuteScalar()!).Contains("\"GameWins\":1") && store.Load("kimi", day) == upgraded,
                "first_write_upgrades_v2_row");
            string legacy = "{\"Version\":2,\"Character\":" + v2 + "}";
            check(Rejected(() => store.Restore("kimi", legacy.Replace("\"Version\":2", "\"Version\":3"), day)) &&
                store.Load("kimi", day) == upgraded, "reject_mislabeled_v2_backup");
            var restored = store.Restore("kimi", legacy, day);
            check(restored == (old with { Revision = restored.Revision }) && store.Export(restored).Contains("\"Version\":4"),
                "full_v2_backup_restores_into_v4");
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }
}
