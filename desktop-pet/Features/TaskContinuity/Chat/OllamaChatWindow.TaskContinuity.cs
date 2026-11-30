using System;
using System.Diagnostics;
using DesktopPet.TaskContinuity;

namespace DesktopPet;

internal sealed partial class OllamaChatWindow
{
    internal ITaskContinuityChat? TaskContinuityChat { get; set; }
    internal long CurrentContinuityTurnSequence => _history.Count == 0 ? 0 : _history[^1].Sequence;

    private bool IsContinuityCommand()
    {
        if (TaskContinuityChat == null || _pendingImages.Count != 0 || _conversation == null) return false;
        if (!ContinuityChatLanguage.Feedback(_input.Text).HasValue)
            return TaskContinuityChat.Enabled && ContinuityChatLanguage.ExplicitReminder(_input.Text) != null;
        if (CurrentContinuityTurnSequence <= 0) return false;
        try
        {
            return TaskContinuityChat.HasFeedbackTarget(ContinuityScope.From(_conversation.Endpoint, _conversation.PersonaKey),
                _conversation.Id, CurrentContinuityTurnSequence);
        }
        catch (Exception ex) when (!GraphicsFailure.IsFatal(ex))
        {
            Debug.WriteLine("Task continuity receipt unavailable: " + ex.GetType().Name);
            return false;
        }
    }

    private Func<bool>? PrepareContinuityTask(string userText)
    {
        if (TaskContinuityChat?.Enabled != true || _conversation == null) return null;
        try
        {
            string? summary = ContinuityChatLanguage.UnfinishedTask(userText);
            return summary == null ? null : TaskContinuityChat.PrepareTask(
                ContinuityScope.From(_conversation.Endpoint, _conversation.PersonaKey), _conversation.Id, summary);
        }
        catch (Exception ex) when (!GraphicsFailure.IsFatal(ex))
        {
            Debug.WriteLine("Task continuity capture unavailable: " + ex.GetType().Name);
            return null;
        }
    }

    private static void CommitContinuityTask(Func<bool>? remember)
    {
        try { remember?.Invoke(); }
        catch (Exception ex) when (!GraphicsFailure.IsFatal(ex))
        { Debug.WriteLine("Task continuity could not save a task: " + ex.GetType().Name); }
    }

    private bool TryHandleContinuityCommand()
    {
        if (TaskContinuityChat == null || _pendingImages.Count != 0 || _conversation == null) return false;
        string prompt = _input.Text.Trim();
        var decision = ContinuityChatLanguage.Feedback(prompt);
        string? task = decision == null && TaskContinuityChat.Enabled ? ContinuityChatLanguage.ExplicitReminder(prompt) : null;
        if (decision == null && task == null) return false;
        var scope = ContinuityScope.From(_conversation.Endpoint, _conversation.PersonaKey);
        string answer;
        try
        {
            if (decision is { } feedback)
            {
                // A reply to an unrelated question ("done", "maybe later") is ordinary chat.
                if (!TaskContinuityChat.ApplyFeedback(scope, _conversation.Id, CurrentContinuityTurnSequence, feedback)) return false;
                answer = feedback switch
                {
                    ContinuityFeedback.Later => L.T("好，等你下次回到相关场景，我再问你。", "Okay, I’ll ask again on a later visit."),
                    ContinuityFeedback.Mute => L.T("好，以后我不会再提醒你这件事。", "Okay, I won’t remind you about this task again."),
                    ContinuityFeedback.Done => L.T("记好了，这件事已经完成。", "Got it. I’ve marked that task as complete."),
                    _ => throw new ArgumentOutOfRangeException(nameof(feedback))
                };
            }
            else
            {
                var save = TaskContinuityChat.PrepareTask(scope, _conversation.Id, task!);
                if (save == null)
                    answer = L.T("这次没有找到能关联这件事的场景。请先回到相关应用停留片刻，再告诉我。", "I couldn’t link that task to a scene. Spend a moment in the relevant app, then ask me again.");
                else if (save())
                    answer = L.T("记下了。下次回到这个场景，我可以提醒你继续。", "I’ve saved that task. I can remind you when you return to this scene.");
                else
                    answer = L.T("这次没有新增提醒。可在「设置 → 待续事项」查看已有记录。", "No new reminder was added. You can check existing tasks under Settings → Unfinished tasks.");
            }
        }
        catch (Exception ex) when (!GraphicsFailure.IsFatal(ex))
        {
            SetStatus(L.T("未能保存这次提醒选择，请稍后重试。", "Could not save your reminder choice. Try again later."), true);
            return true;
        }
        try { AppendLocalChatReply(prompt, answer); }
        catch (Exception ex) when (!GraphicsFailure.IsFatal(ex))
        {
            ReportStorageFailure(ex);
            SetStatus(L.T("本地回执未能保存到聊天记录，请检查磁盘空间。", "The local reply could not be saved in chat history. Check the available disk space."), true);
            return true;
        }
        if (_answerCompleted != null) _answerCompleted(answer, answer); else _say(answer);
        SetStatus(L.T("回复完成", "Reply complete"));
        return true;
    }
}
