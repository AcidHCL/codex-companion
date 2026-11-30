using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DesktopPet.WorkCompanion;

namespace DesktopPet.TaskContinuity;

internal static class ContinuityScreenBridgeChecks
{
    internal static async Task RunAsync(Action<bool, string> check)
    {
        const string summary = "Compare the two forecasts", title = "Fixture forecast notebook";
        string proof = ContinuityKeys.Hash("fixture-screen-checklist");
        string optionsPath = Path.Combine(Path.GetTempPath(), $"continuity-screen-fixture-{Guid.NewGuid():N}.json");
        var now = DateTimeOffset.UtcNow;
        var screen = new Screen();
        using var client = new OllamaClient(); // The injected extension answers locally; the client is never called.
        using var module = new TaskContinuityModule(new DesktopSettings { SkinId = "deepseek" }, screen,
            new TaskContinuityOptionsStore(optionsPath), new TaskContinuityStore(":memory:"), () => now);
        void Observe(string subject) => module.ObserveScene(new(now, "Reader", subject, "fixture-window",
            TimeSpan.FromSeconds(8), true, false, false));
        var candidate = new WorkReactionCandidate("fixture", "context_requested", now, now.AddSeconds(30),
            "Reader", title, null, 0) { ContextRequestKey = "fixture-screen" };
        var hint = new WorkReactionReply("There is an unfinished checklist entry.", null)
            { UnfinishedTask = summary, TaskEvidenceKey = proof };
        Task<WorkReactionReply?> Generate(CancellationToken ct = default) => module.GenerateAsync(client, "fixture", "deepseek",
            candidate, _ => throw new InvalidOperationException("Unexpected model fallback."), ct);
        try
        {
            module.Configure(new WorkCompanionOptions { Enabled = true, IncludeWindowTitles = true }, false);
            module.SetEnabled(true);
            Observe(title);
            // Deliberately return a hint even when disabled: a misbehaving inner extension cannot bypass consent.
            screen.Reply = hint;
            (await Generate())?.OnShown?.Invoke("fixture-chat", 1);
            check(!module.ScreenTasksEnabled && !screen.Allowed && module.GetItems().Count == 0,
                "screen_bridge_requires_its_own_opt_in");

            module.SetScreenTasksEnabled(true);
            screen.Reply = hint with { ContextOnly = true };
            (await Generate())?.OnShown?.Invoke("fixture-chat", 2);
            screen.Reply = hint with { Text = " " };
            (await Generate())?.OnShown?.Invoke("fixture-chat", 3);
            check(screen.Allowed && module.GetItems().Count == 0, "screen_bridge_ignores_context_only_and_empty_reactions");

            screen.Reply = hint;
            bool cancelled = false;
            try { await Generate(new CancellationToken(true)); }
            catch (OperationCanceledException) { cancelled = true; }
            check(cancelled && module.GetItems().Count == 0, "screen_bridge_cancelled_generation_never_records_hint");

            var stale = await Generate();
            Observe("Different notebook");
            stale?.OnShown?.Invoke("fixture-chat", 4);
            check(module.GetItems().Count == 0, "screen_bridge_discards_hint_when_project_changes_before_display");
            Observe(title);
            var revoked = await Generate();
            module.SetScreenTasksEnabled(false);
            revoked?.OnShown?.Invoke("fixture-chat", 5);
            check(module.GetItems().Count == 0, "screen_bridge_rechecks_opt_in_at_delivery");

            module.SetScreenTasksEnabled(true);
            int originalShown = 0;
            screen.Reply = hint with { OnShown = (_, _) => ++originalShown };
            var accepted = await Generate();
            check(accepted != null && module.GetItems().Count == 0, "screen_bridge_waits_for_actual_presentation");
            accepted!.OnShown!.Invoke("fixture-chat", 6);
            var saved = module.GetItems().Single();
            check(originalShown == 1 && saved.Summary == summary && saved.State == ContinuityState.Open,
                "screen_bridge_display_records_short_task_and_preserves_presenter_receipt");

            check(module.UpdateItem(saved.Id, ContinuityFeedback.Mute), "screen_bridge_mute_saved_task");
            screen.Reply = hint with { UnfinishedTask = "Review how the two predictions differ" };
            (await Generate())?.OnShown?.Invoke("fixture-chat", 7);
            var after = module.GetItems().Single();
            check(after.Id == saved.Id && after.State == ContinuityState.Muted && after.Summary == summary,
                "screen_bridge_paraphrasing_the_same_evidence_never_revives_muted_item");
        }
        finally { File.Delete(optionsPath); }
    }

    private sealed class Screen : IWorkContextExtension
    {
        internal bool Allowed;
        internal WorkReactionReply? Reply;
        public event Action? Invalidated { add { } remove { } }
        public TimeSpan ResponseTimeout => TimeSpan.FromSeconds(10);
        public void Configure(WorkCompanionOptions options, bool paused) { }
        public Task<WorkActivity?> RecallActivityAsync(WorkObservation observation, CancellationToken ct) => Task.FromResult<WorkActivity?>(null);
        public string? RequestContext(WorkObservation observation) => "fixture-screen";
        public bool IsExplicitRequest(WorkReactionCandidate candidate) => false;
        public Task<WorkReactionReply?> GenerateAsync(IOllamaClient client, string model, string persona, WorkReactionCandidate candidate,
            Func<WorkReactionCandidate, Task<WorkReactionReply?>> fallback, CancellationToken ct)
        {
            Allowed = candidate.AllowTaskHint;
            return Task.FromResult(Reply);
        }
        public void FinishCandidate(WorkReactionCandidate candidate, bool accepted) { }
        public void ClearTransientState() { }
    }
}
