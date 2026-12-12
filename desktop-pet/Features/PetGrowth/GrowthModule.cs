using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;

namespace DesktopPet.PetGrowth;

// One UI-thread owner for all views. A view only looks at a profile, it cannot
// select the earning character, advance the clock or open another store.
internal sealed partial class GrowthModule : IDisposable
{
    private sealed record Options(bool Enabled = false, bool Reminders = true, DateOnly? QuietDay = null,
        DateTimeOffset? LastReminder = null, bool ModelExpression = false,
        Dictionary<string, FreeCare>? Automatic = null, Dictionary<string, int>? WishesShown = null);
    private readonly PetWindow _pet;
    private readonly string _directory;
    private readonly bool _diagnostics;
    private readonly DispatcherTimer _timer;
    private readonly PetQuickAction _action;
    private Options _options = new();
    private GrowthSession? _session;
    private bool _disposed, _updating;
    private long _nextReminderCheck;
    private string OptionsFile => Path.Combine(_directory, "pet-growth.json");
    internal IReadOnlyList<SkinInfo> Skins => _pet.GrowthSkins;
    internal string ActiveId => _pet.CurrentSkin.Id;
    internal bool Enabled => _session != null;
    internal bool Available => _session?.Available == true;
    internal bool Working => _session?.Working == true;
    internal int FocusRemaining => _session?.FocusRemaining ?? 0;
    internal int NapRemaining => _session?.NapRemaining ?? 0;
    internal bool NapQueued => _session?.NapQueued == true;
    internal bool Reminders => _options.Reminders;
    internal bool MutedToday => _options.QuietDay == DateOnly.FromDateTime(DateTime.Today);
    internal string Feedback { get; private set; } = "";
    internal string? FeedbackSkinId { get; private set; }
    internal string Error { get; private set; } = "";

    internal GrowthModule(PetWindow pet, string? directory = null, bool diagnostics = false, Func<OllamaChatWindow?>? ensureChat = null)
    {
        _pet = pet;
        _ensureChat = ensureChat;
        _diagnostics = diagnostics;
        if (diagnostics && directory == null) throw new ArgumentNullException(nameof(directory));
        _directory = directory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AIPet");
        _action = new PetQuickAction("growth", L.T("养成", "Care"), "\uEB51", ShowPanel);
        _pet.ExtraActions.Add(_action);
        _timer = new DispatcherTimer(DispatcherPriority.Background, pet.Dispatcher) { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += Tick;
        try
        {
            if (File.Exists(OptionsFile))
                _options = JsonSerializer.Deserialize<Options>(File.ReadAllText(OptionsFile)) ?? new();
            if (_options.Enabled) Start();
        }
        catch (Exception ex) when (!GraphicsFailure.IsFatal(ex)) { Fail(ex); }
    }

    private void Start()
    {
        var store = new GrowthStore(Path.Combine(_directory, "pet-growth.db"));
        try { _session = new GrowthSession(store, _pet.GrowthSampleNow()); }
        catch { store.Dispose(); throw; }
        _pet.WorkActivityChanged += Activity;
        _pet.CompanionSurfacesUnavailable += Activity;
        _pet.IsVisibleChanged += VisibilityChanged;
        _timer.Start();
        Welcome();
        SyncPose();
    }

    private void Stop()
    {
        ResetConversationContext();
        _events.Clear();
        _games.Clear();
        _rooms.Clear();
        _pet.EndCareLife();
        RoomFrames.Clear();
        _timer.Stop();
        _pet.WorkActivityChanged -= Activity;
        _pet.CompanionSurfacesUnavailable -= Activity;
        _pet.IsVisibleChanged -= VisibilityChanged;
        var session = _session;
        _session = null;
        _pet.SetTimedActivity(false, false);
        _pet.SetGrowthBadge(null, -1);
        _pet.SetGrowthDesk(null);
        session?.Dispose();
    }

    private void SaveOptions(Options value)
    {
        Directory.CreateDirectory(_directory);
        string temp = OptionsFile + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(value));
        File.Move(temp, OptionsFile, overwrite: true);
        _options = value;
    }

    internal void SetEnabled(bool enabled)
    {
        if (_disposed || enabled == Enabled) return;
        try
        {
            Error = Feedback = "";
            if (enabled) Start();
            else
            {
                _session!.Update(_pet.GrowthSampleNow());
                _session.Flush();
            }
            SaveOptions(_options with { Enabled = enabled });
            if (!enabled) Stop();
        }
        catch (Exception ex) when (!GraphicsFailure.IsFatal(ex)) { Fail(ex); }
        _chat?.RefreshCareControls();
        RefreshViews();
    }

    internal void SetReminders(bool enabled) => Configure(_options with { Reminders = enabled });
    internal void MuteToday(bool muted) => Configure(_options with
        { QuietDay = muted ? DateOnly.FromDateTime(DateTime.Today) : null });
    private void Configure(Options value)
    {
        if (!Enabled) return;
        try { SaveOptions(value); Error = ""; }
        catch (Exception ex) when (!GraphicsFailure.IsFatal(ex)) { Report(ex); }
        CancelExpression();
        RefreshViews();
    }

    internal GrowthProfile? Profile(string skinId)
    {
        if (!Enabled || !Skins.Any(s => s.Id == skinId)) return null;
        try { return _session!.Profile(skinId); }
        catch (Exception ex) when (!GraphicsFailure.IsFatal(ex)) { Report(ex); return null; }
    }

    private void Welcome()
    {
        var p = _session!.Profile(ActiveId);
        FeedbackSkinId = ActiveId;
        Feedback = p.Bond >= 10 ? PlayIdentity.Address(p, GrowthCast.For(ActiveId).FamiliarLine) : "";
    }

    private void VisibilityChanged(object sender, DependencyPropertyChangedEventArgs e) => Activity();
    private void Tick(object? sender, EventArgs e) => Update(true);
    private void Activity() => Update(false);
    private void Update(bool tick)
    {
        if (_session == null || _updating || _disposed) return;
        _updating = true;
        try
        {
            var now = _pet.GrowthSampleNow();
            bool swap = _session.ActiveId != now.Skin;
            bool working = Working, focus = FocusRemaining > 0, rest = NapRemaining > 0;
            var before = _session.Profile(_session.ActiveId);
            _session.Update(now);
            if (swap || !Available) ResetConversationContext();
            if (swap) { Error = ""; Welcome(); }
            else if (Available)
            {
                var profile = _session.Profile(ActiveId);
                if (focus && FocusRemaining == 0) Remember(ActiveId, GrowthEvent.FocusFinished);
                else if (working && !Working) Remember(ActiveId, GrowthEvent.WorkFinished);
                else if (rest && NapRemaining == 0 && !Working) Remember(ActiveId, GrowthEvent.NapFinished);
                else if (!working && Working) CancelExpression();
                string? message = null;
                if ((focus && FocusRemaining == 0) || (working && !Working && profile.Xp >= 12))
                {
                    var cast = GrowthCast.For(ActiveId);
                    message = Working ? L.T("专注完成，任务还在继续。", "Focus finished. Work continues.") :
                        profile.ToolEquipped ? GrowthTheme.For(ActiveId).ToolLine :
                        profile.Xp >= 12 ? cast.SkilledLine : profile.Bond >= 10 ?
                        L.T("这次配合得真好，歇口气吧。", "Good teamwork. Let's take a breather.") :
                        L.T("这次专注完成啦！", "Focus session complete!");
                    message = PlayIdentity.Address(profile, message);
                    if (focus && !Working && !_diagnostics && !MutedToday && Reminders)
                        _pet.ShowCareReaction(ActiveId, message, "happy", automatic: true);
                }
                else if (rest && NapRemaining == 0)
                    message = Working ? L.T("醒来开工啦。", "Back to work.") : L.T("小睡结束。", "Nap finished.");
                if (message != null || before.Xp != profile.Xp || before.Bond != profile.Bond)
                    ShowProgress(before, profile, message);
                if (tick) ConsiderFreeCare(now);
            }
            SyncPose();
            if (tick && Available && !swap && !_diagnostics) _ = ConsiderReminderAsync(now,
                () => _pet.CanShowCareReaction(ActiveId, automatic: true),
                line => _pet.ShowCareReaction(ActiveId, line, null, automatic: true));
            if (tick || swap || working != Working || rest != (NapRemaining > 0) || !now.Available)
                RefreshViews();
        }
        catch (Exception ex) when (!GraphicsFailure.IsFatal(ex)) { Fail(ex); RefreshViews(); }
        finally { _updating = false; }
    }

    private void SyncPose()
    {
        _pet.SetTimedActivity(Available && FocusRemaining > 0, Available && NapRemaining > 0);
        var p = Available ? _session!.Profile(ActiveId) : null;
        _pet.SetGrowthBadge(ActiveId, p?.PinnedCard ?? -1);
        _pet.SetGrowthDesk(p?.DeskVisible == true ? ActiveId : null);
        _pet.SyncCareRest(p, NapRemaining > 0);
    }

    internal static int LowestNeed(GrowthProfile p)
    {
        int bit = 0;
        double min = double.MaxValue;
        void Check(double value, int flag)
        {
            if (value <= 30 && value < min && (p.NotifiedMask & flag) == 0) { bit = flag; min = value; }
        }
        Check(p.Food, 1); Check(p.Water, 2); Check(p.Energy, 4); Check(p.Fun, 8);
        return bit;
    }

    internal void Perform(string skinId, GrowthAction action)
    {
        // Only PlayTile may settle a completed round.
        if (action == GrowthAction.WinGame) return;
        if (!Enabled || _disposed || !Skins.Any(s => s.Id == skinId)) return;
        Activity();
        if (_session == null) return;
        CommitAction(skinId, action);
        RefreshViews();
    }

    private bool CommitAction(string skinId, GrowthAction action)
    {
        try
        {
            var cast = GrowthCast.For(skinId);
            var old = _session!.Profile(skinId);
            var p = _session.Perform(skinId, action, Guid.NewGuid().ToString("N"));
            RecordAction(skinId, action);
            SyncPose();
            string line = action switch
            {
                GrowthAction.BuyMeal => L.T($"{cast.Meal}已放入背包。", $"{cast.Meal} added to your bag."),
                GrowthAction.BuyAndEat or GrowthAction.EatMeal => p.HasWish ? cast.OwnedMealLine : cast.MealLine,
                GrowthAction.BuyWish => cast.GiftLine,
                GrowthAction.FreeMeal => L.T("吃饱一点，继续加油。", "A quick bite to keep going."),
                GrowthAction.Drink => L.T("喝过水啦。", "That was refreshing!"),
                GrowthAction.AutoDrink => L.T("托管 · 喝了水", "Auto care · Had water"),
                GrowthAction.AutoMeal => L.T("托管 · 吃了免费简餐", "Auto care · Had a free meal"),
                GrowthAction.Play => p.ToyEquipped ? GrowthTheme.For(skinId).ToyLine : cast.PlayLine,
                GrowthAction.WinGame => PlayIdentity.For(skinId).WinLine,
                GrowthAction.RoomDay => L.T("窗帘拉开啦。", "Curtains open."),
                GrowthAction.RoomNight => L.T("小灯点上啦。", "The lamps are on."),
                GrowthAction.ShowDesk => L.T("摆件已放好。", "Decoration displayed."),
                GrowthAction.HideDesk => L.T("摆件已收起。", "Decoration put away."),
                GrowthAction.AddressFirst or GrowthAction.AddressSecond => L.T("以后就这样叫你啦。", "I’ll call you that from now on."),
                GrowthAction.AddressDefault => L.T("已恢复默认称呼。", "Default restored."),
                GrowthAction.Focus => FocusRemaining > 0 ? L.T("一起专注吧。", "Let's focus.") : L.T("已按实际时长结算。", "Progress saved for time worked."),
                GrowthAction.Nap => NapQueued ? L.T("收工后小睡。", "Nap queued after work.") :
                    NapRemaining == 0 ? L.T("已结束小睡安排。", "Nap cancelled.") :
                    p.PillowEquipped ? GrowthTheme.For(skinId).NapLine : L.T("安静休息中。", "Resting quietly."),
                _ => CollectionLine(p, action)
            };
            Error = "";
            bool gift = action is GrowthAction.BuyWish or GrowthAction.BuyWish2 or GrowthAction.BuyWish3;
            bool reaction = gift || action is GrowthAction.EatMeal or GrowthAction.BuyAndEat or GrowthAction.FreeMeal
                or GrowthAction.Drink or GrowthAction.Play or GrowthAction.UseDrink or GrowthAction.WinGame
                or GrowthAction.AddressFirst or GrowthAction.AddressSecond;
            if (reaction) line = PlayIdentity.Address(p, line);
            ShowProgress(old, p, line);
            var acted = ShowLifeAfterCare(p, action);
            if (!_diagnostics && skinId == ActiveId && reaction)
            {
                string expression = gift ? "bashful" :
                    skinId == "deepseek" && p.HasWish && (action is GrowthAction.EatMeal or GrowthAction.BuyAndEat) &&
                    _pet.CanPlayPerformance("bowl-tap") ? "bowl-tap" : "happy";
                _pet.ShowCareReaction(skinId, line, acted ? null : expression, automatic: false);
            }
            return true;
        }
        catch (Exception ex) when (!GraphicsFailure.IsFatal(ex)) { Report(ex); return false; }
    }

    private void Report(Exception ex)
    {
        Error = ex is InvalidOperationException ? ex.Message :
            L.T("养成存档读写失败，请检查存储空间和权限。", "Could not access pet saves. Check disk space and permissions.");
        if (!_diagnostics) Program.Log(ex);
    }

    private void Fail(Exception ex)
    {
        try { Stop(); }
        catch (Exception cleanup) when (!GraphicsFailure.IsFatal(cleanup)) { if (!_diagnostics) Program.Log(cleanup); }
        Report(ex);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        DetachChat();
        _pet.ExtraActions.Remove(_action);
        _timer.Tick -= Tick;
        try { _session?.Update(_pet.GrowthSampleNow()); }
        catch (Exception ex) when (!GraphicsFailure.IsFatal(ex)) { Report(ex); }
        try { Stop(); }
        catch (Exception ex) when (!GraphicsFailure.IsFatal(ex)) { Report(ex); }
        PanelWindow?.Close();
    }
}
