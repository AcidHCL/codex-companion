using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;
using DesktopPet.PetGrowth;

namespace DesktopPet;

internal sealed partial class OllamaChatWindow
{
    private GrowthModule? _care;
    private Action? _dismissOrder;
    private readonly Queue<FrameworkElement> _localCareViews = new();

    internal void SetCareModule(GrowthModule? module)
    {
        DismissCareOrder();
        _care = module;
        RefreshCareControls();
    }

    internal void RefreshCareControls() { if (!_shutdown) RefreshControls(); }
    internal void DismissCareOrder() => _dismissOrder?.Invoke();

    private bool IsCareMessage() => _care is { Enabled: true } care && _pendingImages.Count == 0 &&
        _settings.SkinId == care.ActiveId && !string.IsNullOrWhiteSpace(_input.Text) &&
        care.Profile(care.ActiveId) is { } p && GrowthLanguage.Parse(_input.Text, p) != null;

    // Local balances and order previews stay in the visible conversation only.
    // They must never become history, a web query, shared memory or model input.
    private TextBox CareReceipt(string prompt, string text)
    {
        if (_welcome != null) { _messages.Children.Remove(_welcome); _welcome = null; }
        _localCareViews.Enqueue(AddMessage(L.T("你", "You"), prompt, true, Array.Empty<OllamaChatImage>(), out _));
        _localCareViews.Enqueue(AddMessage(L.T("本地养成", "Local care"), text, false, Array.Empty<OllamaChatImage>(), out var body));
        while (_localCareViews.Count > 16) _messages.Children.Remove(_localCareViews.Dequeue());
        _input.Clear();
        SaveCurrentDraft();
        _scroll.ScrollToEnd();
        SetStatus(L.T("仅本机显示，不写入聊天记录。", "Local only. Not saved in chat history."));
        return body;
    }

    private void OfferCare(GrowthModule care, GrowthOrder order, TextBox body)
    {
        if (order.Problem != null) return;
        var actions = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        string? conversation = CurrentConversationId;
        long expiry = Environment.TickCount64 + 60_000;
        long revision = ModelConnectionRevision;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(60) };
        bool pending = true;
        void Finish(bool confirm)
        {
            if (!pending) return;
            pending = false;
            timer.Stop();
            IsVisibleChanged -= VisibilityChanged;
            BehaviorContextInvalidated -= Dismiss;
            ModelSelectionChanged -= Dismiss;
            _input.TextChanged -= Edited;
            _dismissOrder = null;
            ((StackPanel)body.Parent).Children.Remove(actions);
            if (confirm && !_shutdown && !_switching && !_sessionSwitching && !_configuring && !_generating &&
                !VoiceInputBusy && !_userSendPending && IsVisible && body.IsVisible && _care == care &&
                _settings.SkinId == order.SkinId && revision == ModelConnectionRevision &&
                conversation == CurrentConversationId && Environment.TickCount64 < expiry)
                body.Text = care.Confirm(order);
            else
            {
                care.CancelOrder(order);
                body.Text = L.T("已取消，未执行。", "Cancelled. Nothing changed.");
            }
        }
        void Dismiss() => Finish(false);
        void VisibilityChanged(object sender, DependencyPropertyChangedEventArgs args) { if (!IsVisible) Dismiss(); }
        void Edited(object sender, TextChangedEventArgs args) { if (_input.Text.Length > 0) Dismiss(); }
        Button Choice(string caption, string id, bool confirm)
        {
            var b = Ui.Button(caption, (_, _) => Finish(confirm));
            b.Name = id;
            AutomationProperties.SetName(b, caption);
            b.Margin = new Thickness(0, 0, 6, 0);
            if (confirm) { b.Background = Ui.Brush("#27583E"); b.Foreground = Ui.Brush("#FFFFFF"); }
            return b;
        }
        actions.Children.Add(Choice(L.T("确认", "Confirm"), "GrowthConfirm", true));
        actions.Children.Add(Choice(L.T("取消", "Cancel"), "GrowthCancel", false));
        ((StackPanel)body.Parent).Children.Add(actions);
        _dismissOrder = Dismiss;
        IsVisibleChanged += VisibilityChanged;
        BehaviorContextInvalidated += Dismiss;
        ModelSelectionChanged += Dismiss;
        _input.TextChanged += Edited;
        timer.Tick += (_, _) => Dismiss();
        timer.Start();
        SetStatus(L.T("请在 60 秒内确认。输入新消息会取消。", "Confirm within 60 seconds. Typing cancels this request."));
        _scroll.ScrollToEnd();
    }

    private async Task<bool> TryHandleCareMessageAsync()
    {
        if (_care is not { Enabled: true } care || _pendingImages.Count != 0 || _conversation == null) return false;
        string prompt = _input.Text.Trim();
        string id = _settings.SkinId;
        if (id != care.ActiveId || prompt.Length == 0) return false;
        var p = care.Profile(id);
        if (p == null || GrowthLanguage.Parse(prompt, p) is not { } intent) return false;
        DismissCareOrder();
        p = care.ChatProfile(id);
        if (p == null || !care.Available)
        {
            SetStatus(L.T("请先让当前角色回到桌面再照料。", "Bring the current pet back to the desktop first."), true);
            return true;
        }
        string name = _characterName();
        if (intent.Action is { } action)
        {
            var order = care.Propose(p, name, action);
            OfferCare(care, order, CareReceipt(prompt, order.Summary));
            return true;
        }

        bool personal = intent.Query is GrowthQuery.Preference or GrowthQuery.Wish or GrowthQuery.Feeling;
        if (care.ModelExpression && personal)
        {
            bool drink = prompt.Contains('喝') || prompt.Contains("饮") || prompt.Contains("drink", StringComparison.OrdinalIgnoreCase);
            var topic = intent.Query == GrowthQuery.Wish ? GrowthTopic.Wish :
                intent.Query == GrowthQuery.Feeling ? GrowthTopic.Status : drink ? GrowthTopic.Drink : GrowthTopic.Meal;
            SetStatus(L.T("正在想自己的心愿…", "Thinking about my preferences…"));
            string? generated;
            try { generated = await care.AskAsync(this, p, topic, automatic: false); }
            catch (OperationCanceledException)
            {
                if (!_shutdown) SetStatus(L.T("本次养成回复已取消。", "Care reply cancelled."));
                return true;
            }
            if (_shutdown || _input.Text.Trim() != prompt || id != _settings.SkinId || id != care.ActiveId) return true;
            if (generated != null)
            {
                try { AppendLocalChatReply(prompt, generated); }
                catch (Exception ex) when (!GraphicsFailure.IsFatal(ex)) { ReportStorageFailure(ex); return true; }
                if (_answerCompleted != null) _answerCompleted(generated, generated); else _say(generated);
                SetStatus(L.T("回复完成", "Reply complete"));
                return true;
            }
        }
        string local = GrowthLanguage.Answer(intent, p, name);
        if (personal) local = PlayIdentity.Address(p, local);
        CareReceipt(prompt, local);
        if (personal)
        {
            if (_answerCompleted != null) _answerCompleted(local, local); else _say(local);
        }
        return true;
    }
}
