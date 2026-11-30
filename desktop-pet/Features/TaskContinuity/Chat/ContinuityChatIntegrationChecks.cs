using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace DesktopPet.TaskContinuity;

internal static class ContinuityChatIntegrationChecks
{
    internal static async Task RunAsync(Action<bool, string> check)
    {
        var settings = new DesktopSettings { CodexEnabled = false, WebSearchEnabled = false, SharedMemoryEnabled = false,
            AutomaticMemoryEnabled = false, LlmBehaviorEnabled = false, SpeechEnabled = false };
        var model = new FixtureModel();
        var archive = new ChatMemoryStore(":memory:");
        var module = new FixtureModule();
        var chat = new OllamaChatWindow(settings, () => "合成角色", _ => { }, _ => { }, () => { }, model, chatStore: archive)
            { TaskContinuityChat = module };
        try
        {
            chat.Measure(new Size(460, 550)); chat.Arrange(new Rect(0, 0, 460, 550));
            if (LogicalTreeHelper.FindLogicalNode(chat, "OllamaChatInput") is not TextBox input)
                throw new InvalidOperationException("test_chat_input_missing");
            if (LogicalTreeHelper.FindLogicalNode(chat, "OllamaSend") is not Button sendButton)
                throw new InvalidOperationException("test_chat_send_missing");
            string id = chat.CurrentConversationId!;
            async Task Send(string message) { input.Text = message; await chat.SendAsync(); }
            check(chat.TrySaveCompanionReaction(id, "测试发言", "测试事件"), "offline_chat_fixture_has_one_visible_turn");
            input.Text = "普通问题";
            check(!sendButton.IsEnabled && module.ReceiptReads == 0, "offline_ordinary_input_does_not_query_reminder_store");
            input.Text = "完成了";
            check(!sendButton.IsEnabled, "offline_completion_with_no_receipt_is_disabled");
            module.Offered = (id, chat.CurrentContinuityTurnSequence);
            module.AllowFeedback = false; input.Text = "已经完成了";
            check(!sendButton.IsEnabled, "offline_completion_stays_disabled_when_feature_is_off");
            module.AllowFeedback = true; input.Text = "完成了";
            check(sendButton.IsEnabled, "offline_completion_is_available_only_with_matching_receipt");
            module.Offered = null;
            await chat.NewConversationAsync(); id = chat.CurrentConversationId!;
            await chat.CheckConnectionAsync();
            int previousReads = module.ReceiptReads;
            input.Text = "下次再提";
            check(sendButton.IsEnabled && module.ReceiptReads == previousReads, "online_composer_skips_offline_receipt_lookup");
            input.Text = "这两篇论文还没比完。";
            check(module.Tasks.Count == 0, "draft_does_not_create_task");
            await chat.SendAsync();
            check(module.Tasks.SequenceEqual(new[] { "这两篇论文还没比完" }) && archive.ReadTurns(id).Count == 1,
                "completed_chat_captures_only_user_fact_not_assistant_reply");

            model.Block = true;
            var pending = Send("我还没整理实验图表。");
            await model.Started.Task.WaitAsync(TimeSpan.FromSeconds(8));
            await chat.NewConversationAsync(); await pending; model.Block = false;
            check(module.Tasks.Count == 1 && archive.ReadTurns(id).Count == 1, "switch_cancel_does_not_archive_unfinished_task");
            await chat.SwitchConversationAsync(id);
            module.HasScene = false; int previousCalls = model.Calls;
            await Send("下次提醒我继续核对参考文献。");
            check(model.Calls == previousCalls && module.Tasks.Count == 1 &&
                archive.ReadTurns(id).Last().Assistant.Contains(L.IsEnglish ? "couldn’t link" : "没有找到"), "missing_scene_gets_honest_local_reply");
            module.HasScene = true;
            await Send("下次提醒我继续核对参考文献。");
            check(model.Calls == previousCalls && module.Tasks.Last() == "核对参考文献", "explicit_reminder_saved_without_model_request");

            const string reminder = "还要继续核对参考文献吗？";
            void ShowReminder()
            {
                if (!chat.TrySaveCompanionReaction(id, reminder, "回到了相关场景。")) throw new InvalidOperationException("synthetic_reminder_not_displayed");
                module.Offered = (id, chat.CurrentContinuityTurnSequence);
            }
            ShowReminder();
            await chat.NewConversationAsync(); await chat.SwitchConversationAsync(id);
            await Send("下次再提吧");
            check(module.Feedback.SequenceEqual(new[] { ContinuityFeedback.Later }) && model.Calls == previousCalls &&
                archive.ReadTurns(id).Last().Assistant.Contains(L.IsEnglish ? "later visit" : "下次"), "restored_chat_recognizes_feedback_on_exact_reminder_turn");
            ShowReminder();
            await Send("好，继续");
            check(model.Calls == ++previousCalls && model.Last.Any(m => m.Role == "assistant" && m.Content.Contains(reminder)) && module.Feedback.Count == 1,
                "accepting_continues_the_conversation_with_reminder_context");
            await Send("做完了");
            check(model.Calls == ++previousCalls && module.Feedback.Count == 1, "generic_reply_after_an_intervening_turn_cannot_change_stale_reminder");
            ShowReminder();
            module.Enabled = false; // Observation is paused, but the just-shown reminder still has a receipt.
            await Send("别再提醒我了");
            check(model.Calls == previousCalls && module.Feedback.Last() == ContinuityFeedback.Mute, "paused_observation_accepts_feedback_only_for_exact_last_reminder");
            await Send("下次提醒我继续检查标点。");
            check(model.Calls == previousCalls + 1 && module.Tasks.Count == 2, "disabled_feature_leaves_chat_unchanged");
        }
        finally { chat.Shutdown(); }
    }

    private sealed class FixtureModule : ITaskContinuityChat
    {
        public bool Enabled { get; set; } = true;
        internal bool HasScene = true, AllowFeedback = true;
        internal int ReceiptReads;
        internal readonly List<string> Tasks = new();
        internal readonly List<ContinuityFeedback> Feedback = new();
        internal (string Id, long Sequence)? Offered;
        public Func<bool>? PrepareTask(ContinuityScope scope, string conversationId, string summary) =>
            HasScene ? () => { Tasks.Add(summary); return true; } : null;
        public bool HasFeedbackTarget(ContinuityScope scope, string conversationId, long lastTurnSequence)
        {
            ReceiptReads++;
            return AllowFeedback && Offered == (conversationId, lastTurnSequence);
        }
        public bool ApplyFeedback(ContinuityScope scope, string conversationId, long lastTurnSequence, ContinuityFeedback feedback)
        {
            if (!AllowFeedback || Offered != (conversationId, lastTurnSequence)) return false;
            Offered = null; Feedback.Add(feedback); return true;
        }
    }

    private sealed class FixtureModel : IOllamaClient
    {
        internal int Calls;
        internal bool Block;
        internal IReadOnlyList<OllamaMessage> Last = Array.Empty<OllamaMessage>();
        internal readonly TaskCompletionSource<bool> Started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task<IReadOnlyList<string>> ListModelsAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<string>>(new[] { OllamaModels.FastModel });
        public Task<OllamaModelCapabilities> GetModelInfoAsync(string model, CancellationToken ct) =>
            Task.FromResult(new OllamaModelCapabilities(true, false, false, false));
        public async IAsyncEnumerable<OllamaChatDelta> ChatAsync(string model, IReadOnlyList<OllamaMessage> messages, [EnumeratorCancellation] CancellationToken ct)
        {
            Calls++; Last = messages.ToArray();
            if (Block) { Started.TrySetResult(true); await Task.Delay(Timeout.Infinite, ct); }
            yield return new OllamaChatDelta("我还没写完机器人日记。", true);
        }
        public Task UnloadAsync(string model, CancellationToken ct) => Task.CompletedTask;
        public void Dispose() { }
    }
}
