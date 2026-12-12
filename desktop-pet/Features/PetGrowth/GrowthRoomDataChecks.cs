using System;
using System.IO;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;

namespace DesktopPet.PetGrowth;

internal static class GrowthRoomDataChecks
{
    private static bool Rejected(Action action)
    {
        try { action(); return false; }
        catch (InvalidOperationException) { return true; }
    }

    internal static void Run(Action<bool, string> check)
    {
        var day = new DateOnly(2026, 3, 2);
        using var store = new GrowthStore(":memory:");
        var host = store.Load("deepseek", day);
        var peer = store.Save(store.Load("gpt", day));
        var night = store.Apply(host, GrowthAction.RoomNight, day, "lights");
        check(night == (host with { RoomNight = true, Revision = 1 }) &&
            GrowthRules.Apply(night, GrowthAction.RoomDay, day) == (night with { RoomNight = false }),
            "room_lighting_affects_host_only");
        var first = store.Visit(night, "gpt", VisitKind.Tea, day, "invite");
        check(first.TotalVisits == 1 && first.VisitCount("gpt", VisitKind.Tea) == 1 &&
            first == (night with { RoomVisits = first.RoomVisits, Revision = 2 }) && store.Load("gpt", day) == peer,
            "visit_no_guest_write_or_economic_effect");
        check(store.Visit(night, "gpt", VisitKind.Tea, day, "invite") == first &&
            Rejected(() => store.Visit(first, "gpt", VisitKind.Share, day, "invite")) &&
            Rejected(() => store.Visit(first, "kimi", VisitKind.Tea, day, "invite")) &&
            Rejected(() => store.Visit(peer, "deepseek", VisitKind.Tea, day, "invite")) &&
            Rejected(() => store.Apply(first, GrowthAction.RoomDay, day, "invite")) &&
            Rejected(() => store.Visit(night, "gpt", VisitKind.Share, day, "stale")) &&
            store.Load("deepseek", day) == first, "visit_receipt_scoped_and_revision_checked");
        check(Rejected(() => store.Visit(first, "deepseek", VisitKind.Tea, day, "self")) &&
            Rejected(() => store.Visit(first, "unknown", VisitKind.Play, day, "guest")) &&
            Rejected(() => store.Visit(store.Load("unknown", day), "gpt", VisitKind.Tea, day, "host")) &&
            Rejected(() => store.Visit(first, "kimi", (VisitKind)42, day, "kind")), "reject_invalid_participants_and_kind");

        var next = store.Visit(first, "gpt", VisitKind.Share, day, "more");
        next = store.Visit(next, "kimi", VisitKind.Play, day, "other");
        check(next.VisitCount("gpt") == 2 && next.VisitCount("kimi") == 1 && next.TotalVisits == 3 &&
            next.VisitCount("gpt", VisitKind.Play) == 0 && next.VisitCount("gpt", VisitKind.Share) == 1 &&
            first.TotalVisits == 1 && store.Load("deepseek", day) == next, "room_tallies_immutable_and_guest_specific");
        string json = store.Export(next);
        bool Bad(Action<JsonObject> edit)
        {
            var changed = JsonNode.Parse(json)!.AsObject();
            edit(changed["Character"]!.AsObject());
            return Rejected(() => store.Restore("deepseek", changed.ToJsonString(), day));
        }
        check(Bad(p => p.Remove("RoomNight")) && Bad(p => p.Remove("RoomVisits")) &&
            Bad(p => p["RoomVisits"]!["GPT"] = null) && Bad(p => p["RoomVisits"]!["Kimi"]!.AsObject().Remove("Tea")) &&
            Bad(p => p["RoomVisits"]!["DeepSeek"]!["Tea"] = 3) && Bad(p => p["RoomVisits"]!["GPT"]!["Tea"] = -1) &&
            Bad(p => p["RoomVisits"]!["GPT"]!["Tea"] = int.MaxValue) && Bad(p => p["RoomVisits"]!["Extra"] = 0) &&
            Rejected(() => store.Restore("deepseek", json.Replace("\"Version\":4", "\"Version\":3"), day)) &&
            store.Load("deepseek", day) == next, "invalid_room_backup_never_overwrites_data");
        var empty = store.Reset("deepseek", day);
        var restored = store.Restore("deepseek", json, day);
        check(empty is { TotalVisits: 0, RoomNight: false } && restored == (next with { Revision = restored.Revision }) &&
            store.Load("gpt", day) == peer, "room_backup_reset_restore_isolated");
        CheckAllPairs(day, check);
        CheckSession(check);
        CheckUpgrade(day, check);
    }

    private static void CheckAllPairs(DateOnly day, Action<bool, string> check)
    {
        using var db = new GrowthStore(":memory:");
        string[] ids = ["deepseek", "gemini", "claude", "gpt", "grok", "glm", "kimi", "minimax", "qwen"];
        foreach (string host in ids)
        {
            var initial = db.Load(host, day);
            var p = initial;
            foreach (string guest in ids)
            {
                if (guest == host) continue;
                foreach (var kind in Enum.GetValues<VisitKind>())
                    p = db.Visit(p, guest, kind, day, $"{host}.{guest}.{kind}");
            }
            check(initial.TotalVisits == 0 && p.TotalVisits == 24 && p.VisitCount(host) == 0 &&
                Array.TrueForAll(ids, guest => guest == host || p.VisitCount(guest) == 3) && p == db.Load(host, day),
                "all_room_visitors_" + host);
        }
    }

    private static void CheckSession(Action<bool, string> check)
    {
        var first = new GrowthSample("gpt", 1000, new DateTimeOffset(2026, 3, 2, 10, 0, 0, TimeSpan.Zero),
            true, false, null, 30);
        using var store = new GrowthStore(":memory:");
        using var session = new GrowthSession(store, first);
        session.Perform("gpt", GrowthAction.Focus, "focus");
        session.Visit("gpt", "kimi", VisitKind.Tea, "tea");
        session.Update(first with { Ticks = 6000, Local = first.Local.AddSeconds(5) });
        session.Visit("gpt", "kimi", VisitKind.Tea, "tea");
        session.Visit("kimi", "gpt", VisitKind.Share, "story");
        session.Flush();
        check(store.Load("gpt", first.Day) is { TotalVisits: 1, WorkSeconds: 5 } &&
            store.Load("kimi", first.Day) is { TotalVisits: 1, WorkSeconds: 0 } &&
            session.FocusRemaining == GrowthBalance.FocusSeconds - 5, "duplicate_invite_keeps_unflushed_active_clock");
    }

    private static void CheckUpgrade(DateOnly day, Action<bool, string> check)
    {
        var path = Path.Combine(Path.GetTempPath(), "AIPet-room-" + Guid.NewGuid().ToString("N") + ".db");
        try
        {
            using var store = new GrowthStore(path);
            var veteran = store.Load("kimi", day) with { WorkSeconds = 54000, Xp = 180, Bond = 160,
                AddressChoice = 2, DeskVisible = true, GameWins = 6, PinnedCard = 4 };
            var row = JsonNode.Parse(store.Export(veteran))!["Character"]!.AsObject();
            row.Remove("RoomNight");
            row.Remove("RoomVisits");
            string prior = row.ToJsonString();
            using var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
            db.Open();
            using var cmd = db.CreateCommand();
            cmd.CommandText = "INSERT INTO profiles(skin,revision,state) VALUES ('kimi', 12, $state)";
            cmd.Parameters.AddWithValue("$state", prior);
            cmd.ExecuteNonQuery();
            cmd.CommandText = "SELECT state FROM profiles WHERE skin='kimi'";
            var old = store.Load("kimi", day);
            check(old == (veteran with { Revision = 12 }) && (string?)cmd.ExecuteScalar() == prior,
                "read_v3_row_without_mutating_it");
            var upgraded = store.Visit(old, "claude", VisitKind.Share, day, "first");
            check(upgraded is { TotalVisits: 1, Revision: 13, GameWins: 6, DeskVisible: true, AddressChoice: 2 } &&
                store.Load("kimi", day) == upgraded && ((string)cmd.ExecuteScalar()!).Contains("\"RoomVisits\""),
                "first_visit_upgrades_v3_row");
            var legacy = "{\"Version\":3,\"Character\":" + prior + "}";
            var restored = store.Restore("kimi", legacy, day);
            check(restored == (old with { Revision = restored.Revision }) && store.Export(restored).Contains("\"Version\":4"),
                "full_v3_backup_restores_into_v4");
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }
}
