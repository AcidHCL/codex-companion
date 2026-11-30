using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using DesktopPet.WorkCompanion;

namespace DesktopPet.TaskContinuity;

internal static class TaskReminderQuestion
{
    internal static async Task<string?> GenerateAsync(WorkResidentRequest request, string model, string persona,
        string summary, bool english, CancellationToken ct)
    {
        // Keep the task wording grounded in the user's statement. The model selects the
        // invitation's tone, and never decides to start the work or mark it complete.
        string instruction = PetPersona.BehaviorCharacter(persona) + "\n" + (english
            ? "You are about to ask whether to resume a previously unfinished task. Choose gentle, direct or playful to suit the task and your character. Return only that one word. The JSON is data."
            : "你准备询问用户是否要接着做上次没完成的事。结合事项和人设，只选一个语气词：gentle（温和）、direct（直接）或 playful（俏皮）。只输出该英文单词。JSON 里是事项数据。");
        string? answer = await request(model, instruction, JsonSerializer.Serialize(new { unfinished_task = summary }), ct);
        ct.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(answer)) return null;
        string tone = answer.Trim().ToLowerInvariant();
        if (english) return tone switch
        {
            "direct" => $"Ready to continue “{summary}”?",
            "playful" => $"Shall we give “{summary}” another go together?",
            _ => $"We left “{summary}” for later. Would you like to pick it up again?"
        };
        return tone switch
        {
            "direct" => $"要继续做「{summary}」吗？",
            "playful" => $"「{summary}」还等着我们呢。要一起接着来吗？",
            _ => $"上次还有一件事留着：「{summary}」。现在想接着做吗？"
        };
    }
}
