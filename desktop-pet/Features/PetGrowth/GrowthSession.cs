using System;
using System.Collections.Generic;
using System.Linq;

namespace DesktopPet.PetGrowth;

// Only status flags and clocks cross this boundary. No task, screen or chat content.
internal readonly record struct GrowthSample(string Skin, long Ticks, DateTimeOffset Local, bool Available,
    bool Chat, DateTimeOffset? RunningTaskSample, int FreshSeconds)
{
    internal DateOnly Day => DateOnly.FromDateTime(Local.DateTime);
}

internal sealed class GrowthSession : IDisposable
{
    private readonly GrowthStore _store;
    private readonly Dictionary<string, GrowthProfile> _profiles = new(StringComparer.Ordinal);
    private readonly Dictionary<(string Skin, GrowthPeriod Period, bool Equipped, bool AutoNap), int> _fractions = new();
    private GrowthSample _last;
    private long _nextSave, _taskExpires;
    private DateTimeOffset? _rejectedSample;
    private bool _dirty, _disposed;
    private int _focusMs, _napMs;
    private bool _autoNap;
    internal bool AutoNapping => _autoNap && _napMs > 0;
    internal bool NapQueued { get; private set; }
    internal int FocusRemaining => (_focusMs + 999) / 1000;
    internal int NapRemaining => (_napMs + 999) / 1000;
    internal string ActiveId => _last.Skin;
    internal bool Available => _last.Available;
    internal bool Working => Available && (_focusMs > 0 || _last.Chat || _taskExpires > _last.Ticks);

    internal GrowthSession(GrowthStore store, GrowthSample first)
    {
        _store = store;
        _last = first;
        _nextSave = first.Ticks + 30000;
        SampleTask(first, true);
        _ = Profile(first.Skin);
    }

    internal GrowthProfile Profile(string id)
    {
        if (!_profiles.TryGetValue(id, out var p)) p = _store.Load(id, _last.Day);
        return _profiles[id] = GrowthRules.ForDay(p, _last.Day);
    }

    private void SampleTask(GrowthSample sample, bool changed)
    {
        if (!sample.Available || sample.RunningTaskSample == null)
        {
            _rejectedSample = sample.RunningTaskSample ?? _last.RunningTaskSample ?? _rejectedSample;
            _taskExpires = 0;
            return;
        }
        if (sample.RunningTaskSample == _rejectedSample) { _taskExpires = 0; return; }
        if (!changed) return;
        // An unrelated settings update with the same snapshot cannot renew the lease.
        long age = (long)(sample.Local - sample.RunningTaskSample.Value).TotalMilliseconds;
        _taskExpires = age < -1000 ? 0 : sample.Ticks + Math.Max(0, sample.FreshSeconds * 1000L - Math.Max(0, age));
    }

    internal void Update(GrowthSample next)
    {
        var prev = _last;
        long delta = next.Ticks - prev.Ticks;
        bool swapped = prev.Skin != next.Skin;
        bool wasWorking = Working;
        int priorFocus = _focusMs, priorNap = _napMs;
        // TickCount64 is monotonic. A suspended dispatcher or a missed session
        // event never becomes a block of paid or hungry time.
        if (prev.Available && delta is > 0 and <= 15000)
        {
            int elapsed = (int)delta;
            int split = elapsed;
            if (next.Day > prev.Day)
                split = Math.Clamp(elapsed - (int)next.Local.TimeOfDay.TotalMilliseconds, 0, elapsed);
            Advance(prev.Ticks, split, prev.Day);
            Advance(prev.Ticks + split, elapsed - split, next.Day);
        }
        else if (delta is < 0 or > 15000)
        {
            _taskExpires = 0;
            _rejectedSample = prev.RunningTaskSample;
        }
        if (swapped)
        {
            Flush();
            _focusMs = _napMs = 0;
            NapQueued = false;
        }
        SampleTask(next, next.RunningTaskSample != prev.RunningTaskSample || !prev.Available);
        _last = next;
        if (swapped) _ = Profile(next.Skin);
        if (Working) _napMs = 0;
        else if (next.Available && NapQueued) StartNap();
        if (next.Ticks >= _nextSave || next.Available != prev.Available || wasWorking != Working ||
            (priorFocus > 0 && _focusMs == 0) || (priorNap > 0 && _napMs == 0) || prev.Day != next.Day)
            Flush();
    }

    private void Advance(long start, int ms, DateOnly day)
    {
        if (ms <= 0) return;
        // Multiple overlapping causes create exactly one paid interval. The
        // focus clock still counts down when another source is already busy.
        int task = (int)Math.Clamp(_taskExpires - start, 0L, (long)ms);
        int work = _last.Chat ? ms : Math.Min(ms, Math.Max(task, _focusMs));
        _focusMs = Math.Max(0, _focusMs - ms);
        Accumulate(work, GrowthPeriod.Work, day);
        ms -= work;
        if (ms == 0) return;
        if (NapQueued) StartNap();
        int rest = Math.Min(ms, _napMs);
        _napMs -= rest;
        Accumulate(rest, GrowthPeriod.Nap, day);
        Accumulate(ms - rest, GrowthPeriod.Idle, day);
    }

    private void Accumulate(int milliseconds, GrowthPeriod period, DateOnly day)
    {
        if (milliseconds == 0) return;
        // Fractions earned before equipping an item cannot earn its bonus.
        var profile = Profile(ActiveId);
        bool equipped = period == GrowthPeriod.Work && profile.ToolEquipped ||
            period == GrowthPeriod.Nap && profile.PillowEquipped;
        bool autoNap = period == GrowthPeriod.Nap && _autoNap;
        var key = (ActiveId, period, equipped, autoNap);
        milliseconds += _fractions.GetValueOrDefault(key);
        _fractions[key] = milliseconds % 1000;
        if (milliseconds < 1000) return;
        _profiles[ActiveId] = GrowthRules.Advance(profile, milliseconds / 1000, period, day, autoNap);
        _dirty = true;
    }

    internal bool TryAutoNap()
    {
        if (!Available || Working || NapQueued || _napMs > 0 || Profile(ActiveId).Energy > 30) return false;
        StartNap(automatic: true);
        return true;
    }

    internal void StopAutoNap()
    {
        if (AutoNapping) _napMs = 0;
    }

    private void StartNap(bool automatic = false)
    {
        _autoNap = automatic;
        NapQueued = false;
        if (Profile(ActiveId).Energy < 100) _napMs = GrowthBalance.NapSeconds * 1000;
    }

    internal GrowthProfile Perform(string id, GrowthAction action, string operationId)
    {
        var p = Profile(id);
        if (action is GrowthAction.Focus or GrowthAction.Nap)
        {
            if (id != ActiveId || !Available)
                throw new InvalidOperationException(L.T("请先让这个角色出场。", "Bring this pet onto the desktop first."));
            Flush();
            if (action == GrowthAction.Focus)
            {
                _focusMs = _focusMs > 0 ? 0 : GrowthBalance.FocusSeconds * 1000;
                if (_focusMs > 0) _napMs = 0;
                else if (!Working && NapQueued) StartNap();
            }
            else if (_napMs > 0 || NapQueued) { _napMs = 0; NapQueued = false; }
            else if (Working) NapQueued = true;
            else StartNap();
            return Profile(id);
        }
        return Accept(id, _store.Apply(p, action, _last.Day, operationId));
    }

    internal GrowthProfile Visit(string id, string guest, VisitKind kind, string operationId) =>
        Accept(id, _store.Visit(Profile(id), guest, kind, _last.Day, operationId));

    private GrowthProfile Accept(string id, GrowthProfile result)
    {
        // A repeated receipt can return current in-memory progress without
        // writing it. Keep pending clock ticks dirty in that case.
        if (id == ActiveId && result.Revision != _profiles[id].Revision) _dirty = false;
        return _profiles[id] = result;
    }

    internal void MarkNotified(int mask)
    {
        var p = Profile(ActiveId);
        _profiles[ActiveId] = p with { NotifiedMask = p.NotifiedMask | mask };
        _dirty = true;
        Flush();
    }

    internal void Flush()
    {
        if (_dirty)
        {
            _profiles[ActiveId] = _store.Save(Profile(ActiveId));
            _dirty = false;
        }
        _nextSave = _last.Ticks + 30000;
    }

    internal string Export(string id) => _store.Export(Profile(id));
    internal void Replace(string id, string? backup)
    {
        _profiles[id] = backup == null ? _store.Reset(id, _last.Day) : _store.Restore(id, backup, _last.Day);
        foreach (var key in _fractions.Keys.Where(k => k.Skin == id).ToArray()) _fractions.Remove(key);
        if (id != ActiveId) return;
        _focusMs = _napMs = 0;
        _dirty = NapQueued = false;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { Flush(); }
        finally { _store.Dispose(); }
    }
}
