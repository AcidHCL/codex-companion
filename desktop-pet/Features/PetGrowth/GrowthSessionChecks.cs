using System;
using System.IO;

namespace DesktopPet.PetGrowth;

internal static class GrowthSessionChecks
{
    // No actual timers, system clock changes, model calls, or desktop monitoring.
    private sealed class Clock : IDisposable
    {
        private GrowthSample _sample;
        internal DateTimeOffset? SampleStamp => _sample.RunningTaskSample;
        internal GrowthSession Session { get; }
        internal GrowthProfile Active => Session.Profile(Session.ActiveId);
        internal Clock(string path = ":memory:", DateTimeOffset? start = null)
        {
            _sample = new GrowthSample("deepseek", 1000,
                start ?? new DateTimeOffset(2026, 2, 10, 8, 0, 0, TimeSpan.FromHours(-5)), true, false, null, 25);
            Session = new GrowthSession(new GrowthStore(path), _sample);
        }

        internal void Step(int ms, Func<GrowthSample, GrowthSample>? change = null)
        {
            _sample = _sample with { Ticks = _sample.Ticks + ms, Local = _sample.Local.AddMilliseconds(ms) };
            if (change != null) _sample = change(_sample);
            Session.Update(_sample);
        }

        internal void Run(int seconds)
        {
            while (seconds > 0)
            {
                int slice = Math.Min(10, seconds);
                Step(slice * 1000);
                seconds -= slice;
            }
        }

        internal void Act(GrowthAction action) => Session.Perform(Session.ActiveId, action, Guid.NewGuid().ToString("N"));
        public void Dispose() => Session.Dispose();
    }

    internal static void Run(Action<bool, string> check)
    {
        string path = Path.Combine(Path.GetTempPath(), "AIPet-growth-session-" + Guid.NewGuid().ToString("N") + ".db");
        try
        {
            using (var c = new Clock(path))
            {
                c.Step(0, x => x with { Chat = true });
                c.Run(237);
                c.Step(3000, x => x with { Skin = "gpt" });
                c.Run(360);
                check(c.Session.Profile("deepseek") is { WorkSeconds: 240, Coins: 30 } &&
                    c.Active is { WorkSeconds: 360, Coins: 40 }, "settle_before_switch_and_freeze_previous_character");
            }
            using (var c = new Clock(path, new DateTimeOffset(2026, 2, 12, 10, 0, 0, TimeSpan.Zero)))
            {
                check(c.Active is { WorkSeconds: 240, TodaySeconds: 0, Coins: 30 } && c.Active.Food == 84.2,
                    "restart_skips_offline_time_and_preserves_progress");
                c.Act(GrowthAction.Focus);
                c.Run(60);
                c.Act(GrowthAction.Nap);
                c.Step(0, x => x with { Skin = "gpt" });
                check(c.Session.Profile("deepseek") is { WorkSeconds: 300, TodaySeconds: 60, Coins: 40 } &&
                    c.Active is { WorkSeconds: 360, TodaySeconds: 0, Coins: 40 } &&
                    c.Session.FocusRemaining == 0 && !c.Session.NapQueued && !c.Session.Working,
                    "separate_remainders_focus_and_nap_queue_after_reboot");
                c.Step(0, x => x with { Skin = "deepseek" });
                check(c.Session.NapRemaining == 0 && c.Session.FocusRemaining == 0, "return_does_not_revive_previous_timers");
            }
        }
        finally { if (File.Exists(path)) File.Delete(path); }

        using (var c = new Clock())
        {
            c.Step(0, x => x with { Chat = true, RunningTaskSample = x.Local });
            c.Act(GrowthAction.Focus);
            c.Run(20);
            c.Step(0, x => x with { RunningTaskSample = x.Local });
            c.Run(40);
            check(c.Active is { WorkSeconds: 60, Xp: 0 } && c.Session.FocusRemaining == 1440,
                "chat_codex_and_focus_are_one_paid_interval");
            c.Step(0, x => x with { Chat = false });
            c.Run(1443);
            check(!c.Session.Working && c.Session.FocusRemaining == 0 &&
                c.Active is { WorkSeconds: 1500, TodaySeconds: 1500, Coins: 80, Xp: 5, Bond: 2 },
                "focus_stops_without_paying_for_tail_idle_time");
        }
        using (var c = new Clock())
        {
            c.Step(0, x => x with { RunningTaskSample = x.Local.AddSeconds(-7) });
            c.Run(22);
            check(c.Active.WorkSeconds == 18 && !c.Session.Working, "repeated_snapshot_never_extends_lease");
            c.Step(0, x => x with { RunningTaskSample = x.Local });
            c.Step(5000, x => x with { RunningTaskSample = null });
            c.Run(20);
            check(c.Active.WorkSeconds == 23 && !c.Session.Working, "disconnect_stops_pay_at_the_signal");
            c.Step(0, x => x with { RunningTaskSample = x.Local });
            c.Step(16000);
            c.Run(3);
            check(c.Active.WorkSeconds == 23 && !c.Session.Working, "long_dispatcher_gap_rejects_stale_task");
            c.Step(0, x => x with { RunningTaskSample = x.Local });
            c.Step(2000, x => x with { Available = false });
            var paused = c.Active;
            var oldSample = c.SampleStamp;
            c.Step(2000, x => x with { RunningTaskSample = null });
            c.Step(4000, x => x with { Available = true, RunningTaskSample = oldSample });
            check(c.Active == paused && !c.Session.Working, "lock_freezes_needs_and_requires_fresh_task");
            c.Step(0, x => x with { RunningTaskSample = x.Local });
            c.Run(8);
            check(c.Session.Working && c.Active.WorkSeconds == 33, "fresh_task_resumes_after_unlock");
        }
        using (var c = new Clock())
        {
            c.Act(GrowthAction.Focus);
            c.Step(10000, x => x with { Available = false });
            var paused = c.Active;
            c.Step(8 * 3600 * 1000, x => x with { Available = true });
            check(c.Active == paused && c.Session.FocusRemaining == 1490, "sleep_gap_does_not_advance_focus");
            c.Run(12);
            c.Act(GrowthAction.Focus);
            check(c.Session.FocusRemaining == 0 && !c.Session.Working && c.Active.WorkSeconds == 22,
                "early_stop_keeps_real_active_seconds");
            c.Step(0, x => x with { Available = false });
            c.Step(3000, x => x with { Skin = "glm" });
            bool rejected = false;
            try { c.Act(GrowthAction.Focus); } catch (InvalidOperationException) { rejected = true; }
            c.Step(2000, x => x with { Available = true });
            check(rejected && c.Active is { WorkSeconds: 0, Food: 85 } && !c.Session.Working, "no_hidden_focus_or_offline_earnings");
        }
        using (var c = new Clock())
        {
            c.Act(GrowthAction.Focus);
            c.Act(GrowthAction.Nap);
            c.Run(1498);
            check(c.Session.NapQueued && c.Session.NapRemaining == 0, "queue_nap_while_busy");
            c.Step(7000);
            var awake = GrowthRules.Advance(new GrowthProfile("deepseek"), 1500, GrowthPeriod.Work, c.Active.Day);
            var expected = GrowthRules.Advance(awake, 5, GrowthPeriod.Nap, c.Active.Day);
            check(!c.Session.NapQueued && c.Session.NapRemaining == 1195 && c.Active.Energy == expected.Energy &&
                c.Active.Food == expected.Food && c.Active.WorkSeconds == 1500,
                "queued_nap_starts_exactly_at_focus_end");
            c.Step(0, x => x with { Chat = true });
            check(c.Session.Working && c.Session.NapRemaining == 0 && c.Active.Energy == expected.Energy,
                "new_chat_interrupts_nap_without_reversing_rest");
            c.Act(GrowthAction.Nap);
            c.Act(GrowthAction.Nap);
            c.Step(0, x => x with { Chat = false });
            check(c.Session.NapRemaining == 0 && !c.Session.NapQueued, "queued_nap_can_be_cancelled");
            c.Act(GrowthAction.Nap);
            c.Run(1200);
            check(c.Session.NapRemaining == 0 && c.Active.Energy == 100 && c.Active.Food == expected.Food,
                "nap_ends_at_twenty_minutes_without_draining_other_needs");
        }
        using (var c = new Clock(start: new DateTimeOffset(2026, 2, 10, 23, 35, 0, TimeSpan.FromHours(8))))
        {
            c.Step(0, x => x with { Chat = true });
            c.Run(1497);
            c.Step(6000);
            check(c.Active.Day == new DateOnly(2026, 2, 11) &&
                c.Active is { WorkSeconds: 1503, TodaySeconds: 3, Bond: 2, Xp: 5 }, "local_midnight_splits_work_across_days");
            c.Run(1497);
            check(c.Active is { WorkSeconds: 3000, TodaySeconds: 1500, Bond: 4 }, "second_natural_day_can_earn_once");
            c.Step(0, x => x with { Local = x.Local.AddDays(-1) });
            c.Run(1500);
            check(c.Active.Bond == 4 && c.Active.Day == new DateOnly(2026, 2, 11), "clock_rollback_cannot_repeat_day_bonus");
        }
        using (var c = new Clock())
        {
            c.Step(0, x => x with { Chat = true });
            c.Run(60 * GrowthBalance.PaySeconds);
            c.Act(GrowthAction.BuyTool);
            c.Step(800);
            c.Act(GrowthAction.EquipTool);
            c.Step(200);
            check(c.Active.ToolSeconds == 0, "no_retroactive_fraction_on_equip");
            c.Act(GrowthAction.UnequipTool);
            c.Step(200);
            c.Act(GrowthAction.EquipTool);
            c.Step(800);
            check(c.Active is { ToolSeconds: 1, WorkSeconds: 18002 }, "fraction_survives_gear_changes");
        }
        using (var c = new Clock())
        {
            c.Step(0, x => x with { Chat = true });
            c.Step(500, x => x with { Skin = "kimi" });
            c.Step(500, x => x with { Skin = "deepseek" });
            c.Step(500);
            check(c.Active.WorkSeconds == 1 && c.Session.Profile("kimi").WorkSeconds == 0,
                "subsecond_fractions_stay_with_their_character");
            c.Act(GrowthAction.Focus);
            c.Act(GrowthAction.Nap);
            c.Session.Replace("deepseek", null);
            check(c.Active.WorkSeconds == 0 && c.Session.FocusRemaining == 0 && !c.Session.NapQueued,
                "reset_stops_only_selected_timers");
        }
    }
}
