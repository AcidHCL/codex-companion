using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace DesktopPet.TaskContinuity;

internal static class TaskContinuityCoreChecks
{
    internal static object Run()
    {
        var checks = new List<string>();
        void Check(bool actual, string name)
        {
            if (!actual) throw new InvalidOperationException("Task continuity check failed: " + name);
            checks.Add(name);
        }
        DateTimeOffset now = new(2026, 1, 1, 15, 0, 0, TimeSpan.Zero);
        var scope = ContinuityScope.From("fixture-service-A", "test-pet");
        var otherService = ContinuityScope.From("fixture-service-B", "test-pet");
        var otherPet = ContinuityScope.From("fixture-service-A", "second-test-pet");
        const string title = "Synthetic private notebook - Fixture Browser";
        const string summary = "Compare the two baseline forecasts";
        var scene = ContinuityScene.From("TestBrowser.exe", title)!;
        var unrelated = ContinuityScene.From("TestBrowser", "Another notebook - Fixture Browser")!;
        Check(scope == ContinuityScope.From("fixture-service-A", "Test-Pet") && scope != otherService && scope != otherPet,
            "scope binds canonical service and skin");
        Check(scene.App == "testbrowser" && scene.HasTitle && !scene.Key.Contains(title) && scene.Key != unrelated.Key,
            "matching distinguishes documents without storing window titles");
        Check(ContinuityScene.From("chrome", null) == null && ContinuityScene.From("Code", null) == null &&
              ContinuityScene.From("unknown-app", null) == null && ContinuityScene.From("chrome", "New Tab - Google Chrome") == null &&
              ContinuityScene.From("WINWORD", "文档1 - Word") == null,
            "a browser, editor, unnamed app or blank tab cannot imply a project");
        Check(ContinuityScene.From("cs2", null) is { HasTitle: false } game && game == ContinuityScene.From("CS2.EXE", "Match"),
            "recognized game can match with title reading disabled");
        Check(ContinuityScene.From("Code", "one.cs - Demo workspace - Visual Studio Code") ==
              ContinuityScene.From("Code", "two.cs - Demo workspace - Visual Studio Code") &&
              ContinuityScene.From("Code", "one.cs - Other workspace - Visual Studio Code") !=
              ContinuityScene.From("Code", "one.cs - Demo workspace - Visual Studio Code"),
            "project editor matches the same workspace across files");
        Check(ContinuityScene.From("Code", "file.cs - lab - baseline - Visual Studio Code") !=
              ContinuityScene.From("Code", "file.cs - game - baseline - Visual Studio Code"),
            "ambiguous editor title does not collapse distinct projects with the same suffix");

        string path = Path.Combine(Path.GetTempPath(), "task-continuity-fixture-" + Guid.NewGuid().ToString("N") + ".db");
        const string visit1 = "visit-fixture-one", visit2 = "visit-fixture-two", chatA = "fixture-conversation-A", chatB = "fixture-conversation-B";
        try
        {
            using (var store = new TaskContinuityStore(path))
            {
                Check(store.List(scope).Count == 0 && store.FindReminder(scope, scene, visit1, now) == null && !File.Exists(path),
                    "read-only use before capture leaves no database");
                Check(!store.Remember(scope, scene, "https://example.invalid", visit1, now) && !File.Exists(path),
                    "sensitive or identifying task text never creates a file");
                Check(store.Remember(scope, scene, summary, visit1, now) &&
                      !store.Remember(scope, scene, "Continue " + summary.ToLowerInvariant() + "!", visit1, now),
                    "equivalent recaptures are idempotent");
                Check(store.FindReminder(scope, scene, visit1, now.AddDays(5)) == null &&
                      store.FindReminder(scope, unrelated, visit2, now) == null,
                    "staying in the same scene or returning to a different document does not prompt");
                Check(store.List(otherPet).Count == 0 && store.FindReminder(otherService, scene, visit2, now) == null,
                    "another service or character cannot read or claim a task");
            }
            byte[] bytes = File.ReadAllBytes(path);
            Check(new[] { title, summary, "fixture-service-A", "test-pet", visit1 }.All(raw =>
                bytes.AsSpan().IndexOf(Encoding.UTF8.GetBytes(raw)) < 0), "disk contains no plain title, task text, scope or visit id");
            using var first = new TaskContinuityStore(path);
            using var second = new TaskContinuityStore(path);
            var item = first.FindReminder(scope, scene, visit2, now)!;
            Check(item.Summary == summary && second.IsEligible(scope, item, scene, visit2, now),
                "restart restores a readable pending item in its related scene");
            Check(!second.ApplyFeedback(scope, chatA, ContinuityFeedback.Mute, visit2, now, 1),
                "undelivered candidates cannot receive ambiguous chat feedback");
            Check(first.MarkShown(scope, item, scene, visit2, chatA, now, 1) && !second.MarkShown(scope, item, scene, visit2, chatA, now, 1),
                "a competing or duplicate delivery cannot claim a stale revision");
            Check(first.HasFeedbackTarget(scope, chatA, 1) && second.HasFeedbackTarget(scope, chatA, 1) &&
                  !first.HasFeedbackTarget(scope, chatA, 2) && !first.HasFeedbackTarget(otherPet, chatA, 1) &&
                  !first.HasFeedbackTarget(scope, chatB, 1), "offline composer reads the exact receipt without consuming it");
            Check(second.FindReminder(scope, scene, "third-visit", now.AddMinutes(5)) == null &&
                  second.FindReminder(scope, scene, visit2, now.AddDays(2)) == null,
                "ordinary reminders respect both a persistent cooldown and the current visit");
            Check(!first.ApplyFeedback(otherService, chatA, ContinuityFeedback.Later, visit2, now, 1) &&
                  !first.ApplyFeedback(scope, chatB, ContinuityFeedback.Later, visit2, now, 1),
                "feedback only binds to the conversation and scope that actually received the reminder");
            Check(!second.ApplyFeedback(scope, chatA, ContinuityFeedback.Done, visit2, now, 2),
                "a later ordinary exchange in the same chat cannot accidentally complete an old task");
            Check(second.ApplyFeedback(scope, chatA, ContinuityFeedback.Later, visit2, now, 1) &&
                  !first.HasFeedbackTarget(scope, chatA, 1) && !second.ApplyFeedback(scope, chatA, ContinuityFeedback.Done, visit2, now, 1),
                "later consumes the receipt and leaves an unfinished item");
            Check(first.FindReminder(scope, scene, visit2, now.AddDays(3)) == null &&
                  first.FindReminder(scope, scene, "third-visit", now.AddMinutes(1)) is { State: ContinuityState.Snoozed },
                "snooze means the next actual return, not another tick in the current visit");
            var next = first.FindReminder(scope, scene, "third-visit", now)!;
            Check(first.MarkShown(scope, next, scene, "third-visit", chatB, now, 9) &&
                  second.ApplyFeedback(scope, chatB, ContinuityFeedback.Mute, "third-visit", now, 9),
                "do not remind persists as muted");
            Check(!second.Remember(scope, scene, summary, "another-visit", now) &&
                  first.FindReminder(scope, scene, "another-visit", now.AddDays(100)) == null &&
                  !first.SetState(scope, item.Id, ContinuityFeedback.Later, now),
                "recapture, expiry, and snooze cannot silently revive a muted task");
            Check(second.SetState(scope, item.Id, ContinuityFeedback.Resume, now, "settings-visit") &&
                  first.FindReminder(scope, scene, "settings-visit", now) == null,
                "manual resume reopens the task for a later scene visit");
            var restored = first.FindReminder(scope, scene, "return-again", now)!;
            Check(second.SetState(scope, item.Id, ContinuityFeedback.Done, now) &&
                  !first.IsEligible(scope, restored, scene, "return-again", now) &&
                  !first.MarkShown(scope, restored, scene, "return-again", chatA, now, 3),
                "completion invalidates in-flight reminders without affecting another chat");
            Check(!first.Remember(scope, scene, summary, "repeated", now) &&
                  first.List(scope).Single().State == ContinuityState.Completed, "finished items stay finished on recapture");
            Check(first.Remember(otherPet, scene, summary, visit1, now) && first.Clear(scope) &&
                  second.List(scope).Count == 0 && second.List(otherPet).Count == 1, "clearing a scope preserves other characters");
            var other = first.FindReminder(otherPet, scene, "fresh", now)!;
            Check(first.Remove(otherPet, other.Id) && second.Remember(otherPet, scene, summary, "new", now) &&
                  !first.MarkShown(otherPet, other, scene, "fresh", chatA, now, 1), "delete and recreate cannot reuse a stale item id");
            var noReceipt = first.FindReminder(otherPet, scene, "fresh", now)!;
            Check(first.MarkShown(otherPet, noReceipt, scene, "fresh", chatA, now, 0) &&
                  !first.ApplyFeedback(otherPet, chatA, ContinuityFeedback.Done, "fresh", now, 1) &&
                  !first.ApplyFeedback(otherPet, chatA, ContinuityFeedback.Done, "fresh", now, 0),
                "a visible prompt with no transcript receipt cannot bind unrelated feedback");
            string proof = ContinuityKeys.Hash("synthetic open checklist item");
            Check(!first.Remember(otherPet, scene, summary, visit1, now, proof) &&
                  second.SetState(otherPet, noReceipt.Id, ContinuityFeedback.Mute, now) &&
                  !first.Remember(otherPet, scene, "Review how the two predictions differ", visit1, now, proof.ToLowerInvariant()) &&
                  first.List(otherPet).Count == 1, "muted chat item stays muted when its screen evidence is paraphrased again");
            Check(!first.Remember(scope, scene, summary, visit1, now, "raw screen content") &&
                  first.Remember(otherPet, unrelated, "Check another notebook", visit1, now, proof) &&
                  first.Remember(scope, scene, summary, visit2, now, proof),
                "screen evidence accepts digests only and respects scene and service boundaries");
        }
        finally
        {
            foreach (string suffix in new[] { "", "-journal", "-wal", "-shm" }) File.Delete(path + suffix);
        }
        return new { assertions = checks.Count, checks };
    }
}
