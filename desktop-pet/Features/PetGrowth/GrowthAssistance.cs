using System;
using System.Collections.Generic;

namespace DesktopPet.PetGrowth;

[Flags]
internal enum FreeCare { None = 0, Meal = 1, Water = 2, Nap = 4 }

internal sealed partial class GrowthModule
{
    private readonly Dictionary<(string Skin, FreeCare Kind), long> _nextCare = new();
    internal bool ModelExpression => Enabled && _options.ModelExpression;
    internal bool AutoNapping => _session?.AutoNapping == true;

    internal void SetModelExpression(bool enabled) => Configure(_options with { ModelExpression = enabled });
    internal FreeCare AutomaticFor(string skin) => _options.Automatic?.GetValueOrDefault(skin) ?? FreeCare.None;

    internal void SetAutomatic(string id, FreeCare kind, bool enabled)
    {
        if (!Enabled || kind is not (FreeCare.Meal or FreeCare.Water or FreeCare.Nap)) return;
        var mask = AutomaticFor(id);
        var bySkin = new Dictionary<string, FreeCare>(_options.Automatic ?? new());
        bySkin[id] = enabled ? mask | kind : mask & ~kind;
        Configure(_options with { Automatic = bySkin });
        if (id == ActiveId && AutoNapping && !AutomaticFor(id).HasFlag(FreeCare.Nap))
        {
            _session!.StopAutoNap();
            SyncPose();
            RefreshViews();
        }
    }

    // Automatic care cannot call arbitrary commands, spend coins, touch the
    // bag or earn manual care rewards. Only the visible pet can receive it.
    private void ConsiderFreeCare(GrowthSample now)
    {
        if (_session == null || !Available || _openOrder != null || NapRemaining > 0 || NapQueued) return;
        var flags = AutomaticFor(ActiveId);
        if (flags == FreeCare.None) return;
        var p = _session.Profile(ActiveId);
        bool Due(FreeCare kind, double value) => value <= 30 && (flags & kind) != 0 &&
            now.Ticks >= _nextCare.GetValueOrDefault((ActiveId, kind));
        FreeCare action = Due(FreeCare.Water, p.Water) ? FreeCare.Water :
            Due(FreeCare.Meal, p.Food) ? FreeCare.Meal :
            !Working && Due(FreeCare.Nap, p.Energy) ? FreeCare.Nap : FreeCare.None;
        if (action == FreeCare.None) return;
        // Two needs can be low together. Let consecutive free actions finish
        // before deciding whether a model request is still warranted.
        _nextReminderCheck = Math.Max(_nextReminderCheck, now.Ticks + 10_000);
        _nextCare[(ActiveId, action)] = now.Ticks + 30 * 60_000;
        if (action == FreeCare.Nap)
        {
            if (!_session.TryAutoNap()) return;
            CancelExpression();
            FeedbackSkinId = ActiveId;
            Feedback = L.T("托管 · 开始小睡", "Auto care · Nap started");
        }
        else CommitAction(ActiveId, action == FreeCare.Water ? GrowthAction.AutoDrink : GrowthAction.AutoMeal);
    }
}
