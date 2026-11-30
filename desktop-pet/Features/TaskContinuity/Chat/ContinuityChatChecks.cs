using System;

namespace DesktopPet.TaskContinuity;

internal static class ContinuityChatChecks
{
    internal static void Run(Action<bool, string> check)
    {
        check(ContinuityChatLanguage.UnfinishedTask("先到这儿，这两篇论文还没比完。") == "这两篇论文还没比完", "chinese_concrete_unfinished_clause_only");
        check(ContinuityChatLanguage.UnfinishedTask("I haven't finished comparing both papers yet.") == "comparing both papers", "english_incomplete_task");
        check(ContinuityChatLanguage.UnfinishedTask("The workshop outline is still unfinished.") == "The workshop outline", "english_unfinished_subject");
        check(ContinuityChatLanguage.UnfinishedTask("我还有几张插画没画完。") != null, "natural_chinese_work_left");
        check(ContinuityChatLanguage.UnfinishedTask("下次再继续整理实验数据吧。") != null &&
            ContinuityChatLanguage.UnfinishedTask("Let's leave the cover layout for next time.") == "the cover layout", "explicitly_deferred_named_activities");
        check(ContinuityChatLanguage.UnfinishedTask("同事的论文还没写完。") == null &&
            ContinuityChatLanguage.UnfinishedTask("你还没读完那本书吗？") == null &&
            ContinuityChatLanguage.UnfinishedTask("比如说我还没写完周报。") == null, "reported_hypothetical_and_questions_are_not_tasks");
        check(ContinuityChatLanguage.UnfinishedTask("报告还没写完，别记下来。") == null &&
            ContinuityChatLanguage.UnfinishedTask("报告还没写完，不要把这件事记到数据库里。") == null &&
            ContinuityChatLanguage.UnfinishedTask("I still need to finish the report at https://example.test/work.") == null &&
            ContinuityChatLanguage.UnfinishedTask("I still need to finish the report, off the record.") == null,
            "opt_out_and_identifiers_exclude_whole_message");
        check(ContinuityChatLanguage.UnfinishedTask("这件事还没做完。") == null &&
            ContinuityChatLanguage.UnfinishedTask("I haven't finished it.") == null &&
            ContinuityChatLanguage.UnfinishedTask("我还没睡觉。") == null, "vague_or_transient_statements_do_not_create_tasks");
        check(ContinuityChatLanguage.ExplicitReminder("下次回来时，提醒我继续整理实验数据。") == "整理实验数据" &&
            ContinuityChatLanguage.ExplicitReminder("Next time, remind me to compare both charts.") == "compare both charts" &&
            ContinuityChatLanguage.ExplicitReminder("这两篇论文还没比完，下次提醒我继续。") == "这两篇论文还没比完",
            "explicit_scene_reminders_extract_named_task");
        check(ContinuityChatLanguage.ExplicitReminder("下次再提") == null &&
            ContinuityChatLanguage.ExplicitReminder("今天下午五点提醒我写报告") == null, "scene_task_requires_action_not_calendar_time_or_feedback");
        check(ContinuityChatLanguage.Feedback("下次再提吧。") == ContinuityFeedback.Later &&
            ContinuityChatLanguage.Feedback("Remind me next time.") == ContinuityFeedback.Later &&
            ContinuityChatLanguage.Feedback("别再提醒我了") == ContinuityFeedback.Mute &&
            ContinuityChatLanguage.Feedback("Don't remind me about this again.") == ContinuityFeedback.Mute &&
            ContinuityChatLanguage.Feedback("已经完成了！") == ContinuityFeedback.Done, "later_mute_done_in_both_languages");
        check(ContinuityChatLanguage.Feedback("好，继续") == null && ContinuityChatLanguage.Feedback("没做完") == null &&
            ContinuityChatLanguage.Feedback("别再提醒我吃饭了") == null && ContinuityChatLanguage.Feedback("完成了吗？") == null,
            "affirmation_negated_completion_and_named_unrelated_requests_are_ordinary_chat");
    }
}
