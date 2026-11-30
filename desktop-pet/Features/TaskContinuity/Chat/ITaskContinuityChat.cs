using System;

namespace DesktopPet.TaskContinuity;

internal interface ITaskContinuityChat
{
    bool Enabled { get; }
    // Capture the scene when the user sends. Run the returned action only after that turn commits.
    Func<bool>? PrepareTask(ContinuityScope scope, string conversationId, string summary);
    bool HasFeedbackTarget(ContinuityScope scope, string conversationId, long lastTurnSequence);
    // False means this conversation has no displayed reminder to which the feedback applies.
    bool ApplyFeedback(ContinuityScope scope, string conversationId, long lastTurnSequence, ContinuityFeedback feedback);
}
