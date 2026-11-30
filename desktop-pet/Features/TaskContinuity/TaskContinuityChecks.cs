using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using DesktopPet.WorkCompanion;

namespace DesktopPet.TaskContinuity;

internal static class TaskContinuityChecks
{
    internal static int Run()
    {
        var app = new Application { Resources = Ui.CreateResources(), ShutdownMode = ShutdownMode.OnExplicitShutdown };
        int exit = 1;
        app.Startup += async (_, _) =>
        {
            var checks = new List<string>();
            void Check(bool condition, string name)
            {
                if (!condition) throw new InvalidOperationException(name);
                checks.Add(name);
            }
            object? core = null;
            string? error = null;
            try
            {
                core = TaskContinuityCoreChecks.Run();
                ContinuityChatChecks.Run(Check);
                await ContinuityChatIntegrationChecks.RunAsync(Check);
                await CheckVisitsAsync(Check);
                await ContinuityScreenBridgeChecks.RunAsync(Check);
                exit = 0;
            }
            catch (Exception ex) { error = ex.ToString(); }
            File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "task-continuity-validation.json"),
                JsonSerializer.Serialize(new { version = AppVersion.Number, passed = exit == 0, checks, core, error,
                    realModelRequests = 0, observedDesktop = false }, new JsonSerializerOptions { WriteIndented = true }));
            app.Shutdown(exit);
        };
        app.Run();
        return exit;
    }

    private static async Task CheckVisitsAsync(Action<bool, string> check)
    {
        var start = DateTimeOffset.UtcNow;
        var now = start;
        var settings = new DesktopSettings { SkinId = "deepseek" };
        var scope = ContinuityScope.From(ChatModelConnection.Scope(ChatModelConnection.ActiveEndpoint(settings), false), settings.SkinId);
        string directory = Path.Combine(Path.GetTempPath(), "pet-task-continuity-" + Guid.NewGuid().ToString("N"));
        string optionsFile = Path.Combine(directory, "options.json");
        try
        {
            using var db = new TaskContinuityStore(":memory:");
            string? evidence = null;
            using var module = new TaskContinuityModule(settings, null, new TaskContinuityOptionsStore(optionsFile), db,
                () => now, (_, _, source, _) => { evidence = source; return Task.FromResult<string?>("gentle"); });
            using var client = new OllamaClient();
            var observer = new Observer(() => now = now.AddMilliseconds(1));
            var host = new Host(module, client);
            using var controller = new WorkCompanionController(observer, host, new WorkCompanionOptions
            {
                Enabled = true, IncludeWindowTitles = true, ReactToAppChanges = false, BreakReminders = false, CooldownMinutes = 3
            }, _ => { }, () => now, module);
            const string paper = "Compare the two papers", chat = "fixture-chat";
            const string a = "paper-a - small-study - Visual Studio Code", b = "draft - other-study - Visual Studio Code";
            async Task Step(int seconds, string title)
            {
                now = start.AddSeconds(seconds);
                observer.Current = new(now, "code", title, "editor-window", TimeSpan.FromSeconds(6), true, false, false);
                await controller.TickAsync();
                await controller.PendingTask;
            }
            await Step(0, a);
            check(module.PrepareTask(scope, chat, paper) == null && !File.Exists(optionsFile), "off_by_default");
            module.SetEnabled(true);
            await Step(2, a);
            module.ObserveScene(WorkObservation.Unavailable(now, "own_app") with { IsOwnApp = true });
            check(module.PrepareTask(scope, chat, paper)?.Invoke() == true, "capture_prior_external_scene_from_chat");
            await Step(10, a); await Step(18, a); await Step(23, a);
            check(host.Shown == 0, "opening_chat_does_not_create_a_return");
            await Step(26, b); await Step(34, b); await Step(42, b);
            check(host.Shown == 0, "same_editor_other_project_does_not_match");
            await Step(46, a); await Step(54, a); await Step(62, a);
            check(host.Shown == 1 && host.LastText.Contains(paper, StringComparison.Ordinal),
                "return_to_project_generates_a_specific_continuation_question");
            using var payload = JsonDocument.Parse(evidence!);
            check(payload.RootElement.GetProperty("unfinished_task").GetString() == paper &&
                !evidence!.Contains("small-study"), "model_receives_only_the_selected_summary");
            check(!module.ApplyFeedback(scope, "unrelated-chat", 1, ContinuityFeedback.Mute) &&
                module.ApplyFeedback(scope, chat, 1, ContinuityFeedback.Later), "later_applies_to_the_displayed_turn");
            controller.HostContextChanged();
            now = start.AddSeconds(365);
            module.ObserveScene(WorkObservation.Unavailable(now, "own_app") with { IsOwnApp = true });
            check(module.PrepareTask(scope, chat, "a different task") == null, "long_chat_cannot_attach_new_tasks_to_a_stale_window");
            await Step(370, a); await Step(380, a); await Step(389, a);
            check(host.Shown == 1, "snooze_never_reasks_in_same_visit");
            await Step(392, b); await Step(396, a); await Step(405, a); await Step(413, a);
            check(host.Shown == 2 && module.ApplyFeedback(scope, chat, 2, ContinuityFeedback.Mute),
                "later_return_can_be_muted_in_chat");
            await Step(650, b); await Step(654, a); await Step(663, a); await Step(672, a);
            check(host.Shown == 2, "muted_task_stays_quiet_on_later_visits");
            module.ObserveScene(WorkObservation.Unavailable(now, "excluded"));
            check(module.PrepareTask(scope, chat, "private task") == null, "excluded_scene_cannot_supply_a_task_anchor");
        }
        finally
        {
            if (File.Exists(optionsFile)) File.Delete(optionsFile);
            if (Directory.Exists(directory)) Directory.Delete(directory, false);
        }
    }

    private sealed class Observer(Func<DateTimeOffset> sampleTime) : IDesktopObserver
    {
        internal WorkObservation Current = WorkObservation.Unavailable(DateTimeOffset.UtcNow, "fixture");
        public Task<WorkObservation> ReadAsync(bool includeTitles, IReadOnlyList<string> excludedApps, CancellationToken ct)
            => Task.FromResult(Current with { At = sampleTime() });
    }

    private sealed class Host(TaskContinuityModule module, IOllamaClient client) : IWorkCompanionHost
    {
        internal int Shown;
        internal string LastText = "";
        public WorkHostState Capture() => new(true, "fixture", 1);
        public Task<WorkReactionReply?> GenerateAsync(WorkReactionCandidate candidate, CancellationToken ct) =>
            module.GenerateAsync(client, "fixture", "deepseek", candidate, _ => Task.FromResult<WorkReactionReply?>(null), ct);
        public Task<WorkPresentation> PresentAsync(WorkReactionReply reply, WorkHostState expected, bool speak, CancellationToken ct)
        {
            if (reply.CanPresent?.Invoke() != true) return Task.FromResult(WorkPresentation.Skipped);
            LastText = reply.Text;
            reply.OnShown?.Invoke("fixture-chat", ++Shown);
            return Task.FromResult(WorkPresentation.SavedToChat);
        }
    }
}
