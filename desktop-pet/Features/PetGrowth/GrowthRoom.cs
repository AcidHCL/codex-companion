using System;
using System.Collections.Generic;
using System.Linq;

namespace DesktopPet.PetGrowth;

internal enum LifeAct { Idle, Meal, Drink, Nap, Play, Work, Gift, Tea, Together, Share }

// A performance is ephemeral. Only an explicit invitation writes a visit.
// Animation frames, a second view and a replay cannot dispatch a transaction.
internal sealed record RoomScene(string Skin, LifeAct Act, string? Guest = null, int Count = 0,
    bool Arrival = false, bool Ambient = false, string Item = "")
{
    internal long Started { get; } = Environment.TickCount64;
    internal double Time => Math.Max(0, Environment.TickCount64 - Started) / 1000.0;
    internal double Entrance => Arrival ? 1.28 : 0;
    internal double Duration => Act switch
    {
        LifeAct.Tea or LifeAct.Together or LifeAct.Share => Entrance + 5.6,
        LifeAct.Nap or LifeAct.Work => 6,
        _ => 4.4
    };
    internal bool Done => !Ambient && Time >= Duration;
    internal VisitKind Kind => Act switch
    {
        LifeAct.Tea => VisitKind.Tea, LifeAct.Together => VisitKind.Play, LifeAct.Share => VisitKind.Share,
        _ => throw new InvalidOperationException()
    };
}

internal sealed partial class GrowthModule
{
    private readonly Dictionary<string, RoomScene> _rooms = new(StringComparer.Ordinal);
    internal bool CanAnimateRoom => _pet.DisplayLifecycle?.AllowsCompanionInteraction ?? true;

    internal RoomScene RoomFor(string skin)
    {
        var act = skin != ActiveId || !Available ? LifeAct.Idle :
            NapRemaining > 0 ? LifeAct.Nap : Working ? LifeAct.Work : LifeAct.Idle;
        if (_rooms.TryGetValue(skin, out var scene) &&
            (scene.Ambient ? scene.Act == act : scene.Guest != null || !scene.Done)) return scene;
        return _rooms[skin] = new RoomScene(skin, act, Ambient: true);
    }

    private bool IsCurrentRoom(RoomScene current) => Enabled && !_disposed &&
        ReferenceEquals(_rooms.GetValueOrDefault(current.Skin), current) && Skins.Any(s => s.Id == current.Skin);

    internal void PreviewLife(RoomScene current, LifeAct act)
    {
        if (!IsCurrentRoom(current) || current.Guest != null || act is < LifeAct.Meal or > LifeAct.Gift) return;
        _rooms[current.Skin] = new RoomScene(current.Skin, act);
        RefreshViews();
    }

    internal void Invite(RoomScene current, string guest, VisitKind kind)
    {
        string host = current.Skin;
        if (!IsCurrentRoom(current) || guest == host || !Skins.Any(s => s.Id == guest) ||
            (current.Guest != null && (!current.Done || current.Guest != guest))) return;
        var act = kind switch
        {
            VisitKind.Tea => LifeAct.Tea, VisitKind.Play => LifeAct.Together,
            VisitKind.Share => LifeAct.Share, _ => LifeAct.Idle
        };
        if (act == LifeAct.Idle) return;
        Activity();
        if (!IsCurrentRoom(current)) return;
        try
        {
            var state = _session!.Visit(host, guest, kind, Guid.NewGuid().ToString("N"));
            _rooms[host] = new RoomScene(host, act, guest, state.VisitCount(guest, kind), current.Guest == null);
            Error = "";
            if (FeedbackSkinId == host) Feedback = "";
        }
        catch (Exception ex) when (!GraphicsFailure.IsFatal(ex)) { Report(ex); }
        RefreshViews();
    }

    internal void SendGuestHome(RoomScene current)
    {
        if (!IsCurrentRoom(current) || current.Guest == null) return;
        _rooms.Remove(current.Skin);
        RefreshViews();
    }

    private bool ShowLifeAfterCare(GrowthProfile profile, GrowthAction action)
    {
        var act = action switch
        {
            GrowthAction.EatMeal or GrowthAction.BuyAndEat or GrowthAction.FreeMeal or GrowthAction.AutoMeal => LifeAct.Meal,
            GrowthAction.Drink or GrowthAction.UseDrink or GrowthAction.AutoDrink => LifeAct.Drink,
            GrowthAction.Play or GrowthAction.WinGame => LifeAct.Play,
            GrowthAction.BuyWish or GrowthAction.BuyWish2 or GrowthAction.BuyWish3 => LifeAct.Gift,
            _ => LifeAct.Idle
        };
        if (act == LifeAct.Idle) return false;
        string item = action switch
        {
            GrowthAction.BuyWish2 => "wish2", GrowthAction.BuyWish3 => "wish3",
            GrowthAction.Drink or GrowthAction.AutoDrink => "water",
            GrowthAction.FreeMeal or GrowthAction.AutoMeal => "simple",
            _ => ""
        };
        var scene = new RoomScene(profile.SkinId, act, Item: item);
        if (_rooms.GetValueOrDefault(profile.SkinId)?.Guest == null) _rooms[profile.SkinId] = scene;
        if (profile.SkinId != ActiveId || !Available || NapRemaining > 0 || Working || _diagnostics) return false;
        return _pet.TryCareLife(profile, scene);
    }
}
