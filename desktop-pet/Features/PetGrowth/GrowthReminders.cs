using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DesktopPet.PetGrowth;

internal sealed partial class GrowthModule
{
    // A model can supply a line, never an order. Expire the whole result on a
    // change of character, provider, chat, local event, or permission.
    internal async Task<string?> AskAsync(OllamaChatWindow chat, GrowthProfile p, GrowthTopic topic, bool automatic)
    {
        if (!ModelExpression || !ReferenceEquals(_chat, chat) || !Available || p.SkinId != ActiveId) return null;
        if (automatic && _expression != null) return null;
        CancelExpression();
        using var request = new CancellationTokenSource();
        _expression = request;
        try
        {
            string? text = await chat.GenerateCareLineAsync(p, topic, RecentEvent(p.SkinId), automatic, request.Token);
            request.Token.ThrowIfCancellationRequested();
            return text != null && ModelExpression && Available && chat == _chat && ActiveId == p.SkinId
                ? PlayIdentity.Address(p, text) : null;
        }
        finally { if (_expression == request) _expression = null; }
    }

    internal static int ReadyWish(GrowthProfile p)
    {
        if (!p.HasWish) return p.Coins >= GrowthBalance.WishPrice ? 1 : 0;
        if (!p.Wish2Date.HasValue)
            return p.Bond >= GrowthBalance.Wish2Bond && p.Coins >= GrowthBalance.Wish2Price ? 2 : 0;
        return !p.Wish3Date.HasValue && p.Bond >= GrowthBalance.Wish3Bond && p.Coins >= GrowthBalance.Wish3Price ? 3 : 0;
    }

    private int WishDue(GrowthProfile p)
    {
        if (!ModelExpression || Working || RecentEvent(p.SkinId) is not (GrowthEvent.FocusFinished or GrowthEvent.WorkFinished))
            return 0;
        int wish = ReadyWish(p);
        return wish > (_options.WishesShown?.GetValueOrDefault(p.SkinId) ?? 0) ? wish : 0;
    }

    private bool AllowReminder(DateTimeOffset now) =>
        Enabled && Available && !_disposed && Reminders && !MutedToday && NapRemaining == 0 && FocusRemaining == 0 &&
        _openOrder == null && (_options.LastReminder is not { } last || now - last >= TimeSpan.FromMinutes(90));

    internal async Task ConsiderReminderAsync(GrowthSample sample, Func<bool> canShow, Func<string, bool> show)
    {
        try
        {
            if (_expression != null || sample.Ticks < _nextReminderCheck || !AllowReminder(sample.Local)) return;
            _nextReminderCheck = sample.Ticks + 10_000;
            var p = _session!.Profile(ActiveId);
            int need = LowestNeed(p);
            int wish = need == 0 ? WishDue(p) : 0;
            if ((need == 0 && wish == 0) || !canShow()) return;
            long bubble = _pet.SpeechBubbleRevision;
            var topic = need switch
            {
                1 => GrowthTopic.Meal, 2 => GrowthTopic.Drink, 4 => GrowthTopic.Nap,
                8 => GrowthTopic.Play, _ => GrowthTopic.Wish
            };
            var chat = ModelExpression ? _ensureChat?.Invoke() ?? _chat : null;
            string? conversation = chat?.CurrentConversationId;
            string? generated = null;
            if (chat != null)
            {
                // A skipped, stale or interrupted event must not trigger a
                // fresh API request on every UI tick.
                _nextReminderCheck = Environment.TickCount64 + 120_000;
                generated = await AskAsync(chat, p, topic, automatic: true);
            }
            var now = DateTimeOffset.Now;
            if (!AllowReminder(now) || p.SkinId != ActiveId || chat?.CurrentConversationId != conversation ||
                bubble != _pet.SpeechBubbleRevision) return;
            var current = _session!.Profile(ActiveId);
            if (LowestNeed(current) != need || wish > 0 && WishDue(current) != wish) return;
            var cast = GrowthCast.For(ActiveId);
            string line = generated ?? need switch
            {
                1 => cast.HungryLine, 2 => cast.ThirstyLine, 4 => cast.SleepyLine, 8 => cast.BoredLine,
                _ => wish == 1 ? cast.WishLine : wish == 2 ? GrowthTheme.For(ActiveId).Wish2Line : GrowthTheme.For(ActiveId).Wish3Line
            };
            if (generated == null) line = PlayIdentity.Address(p, line);
            if (!show(line)) return;
            _nextReminderCheck = Environment.TickCount64 + 90 * 60_000;
            var next = _options with { LastReminder = now };
            if (need != 0) _session.MarkNotified(need);
            else
            {
                var shown = new Dictionary<string, int>(_options.WishesShown ?? new()) { [ActiveId] = wish };
                next = next with { WishesShown = shown };
            }
            SaveOptions(next);
            if (generated != null && chat != null)
                chat.TrySaveCompanionReaction(conversation, line, wish > 0
                    ? L.T("收工后聊起了心愿。", "Shared a wish after work.")
                    : L.T("桌宠说起了自己的需要。", "The pet mentioned a need."), out _, reviewMemory: false);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) when (!GraphicsFailure.IsFatal(ex)) { if (!_disposed) Report(ex); }
    }
}
