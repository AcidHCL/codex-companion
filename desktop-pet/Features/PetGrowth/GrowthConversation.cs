using System;
using System.Collections.Generic;
using System.Threading;

namespace DesktopPet.PetGrowth;

internal sealed partial class GrowthModule
{
    private readonly Func<OllamaChatWindow?>? _ensureChat;
    private OllamaChatWindow? _chat;
    private GrowthOrder? _openOrder;
    private readonly Dictionary<string, (GrowthEvent Event, long Ticks)> _events = new();
    private CancellationTokenSource? _expression;

    internal void AttachChat(OllamaChatWindow chat)
    {
        if (_disposed || _chat == chat) return;
        DetachChat();
        _chat = chat;
        chat.SetCareModule(this);
    }

    private void DetachChat()
    {
        _chat?.SetCareModule(null);
        _chat = null;
    }

    private void CancelExpression() => _expression?.Cancel();

    private void ResetConversationContext()
    {
        CancelExpression();
        if (_openOrder != null) _chat?.DismissCareOrder();
        _openOrder = null;
    }

    private void ForgetActivity(string id)
    {
        _events.Remove(id);
        _games.Remove(id);
        _rooms.Remove(id);
        if (id == ActiveId) _pet.EndCareLife();
        foreach (var kind in new[] { FreeCare.Water, FreeCare.Meal, FreeCare.Nap }) _nextCare.Remove((id, kind));
        if (id == ActiveId) ResetConversationContext();
        if (_options.WishesShown?.ContainsKey(id) == true)
        {
            var shown = new Dictionary<string, int>(_options.WishesShown);
            shown.Remove(id);
            SaveOptions(_options with { WishesShown = shown });
        }
    }

    private void Remember(string id, GrowthEvent item)
    {
        if (id == ActiveId) CancelExpression();
        _events[id] = (item, Environment.TickCount64);
    }

    internal GrowthEvent? RecentEvent(string id) =>
        _events.TryGetValue(id, out var item) && Environment.TickCount64 - item.Ticks < 30 * 60_000 ? item.Event : null;

    private void RecordAction(string id, GrowthAction action)
    {
        if (id == ActiveId) CancelExpression();
        GrowthEvent? item = action switch
        {
            GrowthAction.EatMeal or GrowthAction.FreeMeal or GrowthAction.BuyAndEat or GrowthAction.AutoMeal => GrowthEvent.Ate,
            GrowthAction.Drink or GrowthAction.UseDrink or GrowthAction.AutoDrink => GrowthEvent.Drank,
            GrowthAction.Play or GrowthAction.WinGame => GrowthEvent.Played,
            GrowthAction.BuyWish or GrowthAction.BuyWish2 or GrowthAction.BuyWish3 => GrowthEvent.Gifted,
            GrowthAction.EquipPillow or GrowthAction.EquipToy or GrowthAction.EquipTool => GrowthEvent.Equipped,
            _ => null
        };
        if (item is { } earned) Remember(id, earned);
        // Respect an explicit wake-up even if energy is still low.
        if (action == GrowthAction.Nap && NapRemaining == 0 && !NapQueued)
            _nextCare[(id, FreeCare.Nap)] = Environment.TickCount64 + 30 * 60_000;
    }

    internal GrowthProfile? ChatProfile(string skin)
    {
        if (_disposed || !Enabled || skin != ActiveId) return null;
        Activity();
        return Profile(skin);
    }

    internal GrowthOrder Propose(GrowthProfile p, string name, GrowthAction action)
    {
        var offer = GrowthOrder.Create(p, name, action, Working, FocusRemaining > 0, NapRemaining > 0, NapQueued);
        _openOrder = offer.Problem == null ? offer : null;
        return offer;
    }

    internal void CancelOrder(GrowthOrder order)
    {
        if (ReferenceEquals(order, _openOrder)) _openOrder = null;
    }

    internal string Confirm(GrowthOrder order)
    {
        string expired = L.T("角色或状态已变化，未执行。请重新提出请求。",
            "The pet or its state changed. Nothing was applied. Ask again for a new preview.");
        if (!ReferenceEquals(_openOrder, order)) return expired;
        _openOrder = null;
        // Check the real clock and active character at the time of the click.
        // No model callback or queued continuation can enter this transaction.
        var p = ChatProfile(order.SkinId);
        if (!Available || p == null || !order.Matches(p, Working, FocusRemaining > 0, NapRemaining > 0, NapQueued))
            return expired;
        bool ok = CommitAction(order.SkinId, order.Action);
        RefreshViews();
        return ok ? Feedback : Error;
    }
}
