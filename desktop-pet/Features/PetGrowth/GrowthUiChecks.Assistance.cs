using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace DesktopPet.PetGrowth;

internal static partial class GrowthUiChecks
{
    private static async Task Assistance(PetWindow pet, GrowthModule module, Window settings,
        Action<bool, string> check, Action<FrameworkElement, string> capture)
    {
        Click(settings, "GrowthTabCare");
        var panel = Named<Expander>(settings, "GrowthAssistance");
        panel.IsExpanded = true;
        await Settle(settings);
        var model = Named<CheckBox>(settings, "GrowthModelExpression");
        var meal = Named<CheckBox>(settings, "GrowthAutoMeal");
        var water = Named<CheckBox>(settings, "GrowthAutoWater");
        var nap = Named<CheckBox>(settings, "GrowthAutoNap");
        check(new[] { model, meal, water, nap }.All(c => c.IsChecked == false), "assistance_opt_in");
        var selector = Named<ComboBox>(settings, "GrowthCharacter");
        selector.SelectedValue = "gemini";
        meal.IsChecked = water.IsChecked = nap.IsChecked = true;
        panel.BringIntoView();
        await Settle(settings);
        check(Fits(settings) && module.AutomaticFor("claude") == FreeCare.None &&
            module.AutomaticFor("gemini") == (FreeCare.Meal | FreeCare.Water | FreeCare.Nap), "separate_auto_controls");
        capture(settings, "assistance");
        selector.SelectedValue = "claude";
        module.SetEnabled(false);
        module.SetEnabled(true);
        check(meal.IsChecked == false && module.Profile("gemini") is { Meals: 2, Water: 25, Food: 20 }, "hidden_pet_has_no_autocare");
        pet.SelectSkin("gemini");
        await Until(() => module.AutoNapping, "auto_start_nap");
        check(module.Profile("gemini") is { Food: > 44, Water: > 74, Coins: 30, Meals: 2, Bond: 0, CareMask: 0 } &&
            meal.IsChecked == true && water.IsChecked == true && nap.IsChecked == true, "saved_free_care_only");
        nap.IsChecked = false;
        check(module.NapRemaining == 0, "disable_stops_automatic_nap");
        pet.SelectSkin("gpt");
        await Settle(settings);

        using var store = new ChatMemoryStore(":memory:");
        var mock = new GrowthExpressionChecks.Fixture { Resident = true, Response = L.T("我最喜欢白米饭啦！", "I love white rice!") };
        string? spoken = null;
        var chat = new OllamaChatWindow(pet.Settings, () => pet.CurrentDisplayName, pet.SetChatBusy, s => spoken = s,
            () => { }, client: new OllamaClient(mock), chatStore: store) { ShowActivated = false, Width = 360 };
        try
        {
            module.AttachChat(chat);
            chat.Show();
            await Settle(chat);
            var input = Named<TextBox>(chat, "OllamaChatInput");
            string gpt = chat.CurrentConversationId!;
            async Task Message(string s)
            {
                input.Text = s;
                await Until(() => Named<Button>(chat, "OllamaSend").IsEnabled, "chat_input_ready");
                await chat.SendAsync();
                await Settle(chat);
                check(input.Text == "" && !module.Working, "local_care_no_work_credit");
            }
            string buy = L.T("给你买饭", "Buy a meal");
            await Message(L.T("你还有多少金币？", "How many coins do you have?"));
            await Message(buy);
            check(module.Profile("gpt") is { Coins: 30, Meals: 0 } &&
                Walk(chat).OfType<TextBox>().Any(x => x.Text.Contains("GPT") && x.Text.Contains("20") && x.Text.Contains("10")),
                "chat_preview_before_purchase");
            capture(chat, "confirmation");
            Click(chat, "GrowthCancel");
            check(module.Profile("gpt") is { Coins: 30, Meals: 0 }, "cancel_order_no_charge");
            await Message(buy);
            var stale = Named<Button>(chat, "GrowthConfirm");
            pet.SelectSkin("deepseek");
            stale.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            check(module.Profile("gpt") is { Coins: 30, Meals: 0 } && module.Profile("deepseek") is { Coins: 10, Meals: 0 },
                "reject_stale_order_after_skin_switch");
            pet.SelectSkin("gpt");
            await Message(buy);
            var submit = Named<Button>(chat, "GrowthConfirm");
            Click(chat, "GrowthConfirm");
            submit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            check(module.Profile("gpt") is { Coins: 10, Meals: 1 }, "single_confirm_cannot_charge_twice");
            await Message(L.T("请喂食", "Feed the pet"));
            module.Perform("gpt", GrowthAction.EatMeal);
            Click(chat, "GrowthConfirm");
            check(module.Profile("gpt") is { Meals: 0, Coins: 10 } && module.RecentEvent("gpt") == GrowthEvent.Ate,
                "recheck_changed_bag");
            check(store.ReadTurns(gpt).Count == 0 && mock.Submitted == 0, "local_receipts_private");

            pet.SelectSkin("deepseek");
            chat.RefreshCharacter();
            await Until(() => chat.CurrentConversationId != gpt, "change_chat_skin");
            string deep = chat.CurrentConversationId!;
            string preference = L.T("你想吃什么？", "What do you want to eat?");
            await Message(preference);
            check(mock.Submitted == 0 && store.ReadTurns(deep).Count == 0 && spoken != null, "local_preference_when_disabled");
            model.IsChecked = true;
            await Message(preference);
            check(mock.Submitted == 1 && mock.SafelyScoped && spoken == mock.Response &&
                store.ReadTurns(deep) is [{ Assistant: var answer }] && answer == mock.Response,
                "preference_only_spoken_line_stored");
            mock.Response = L.T("买了白米饭，扣了20金币。", "I bought white rice for 20 coins.");
            await Message(preference);
            check(mock.Submitted == 2 && module.Profile("deepseek") is { Meals: 0, Coins: 10 } &&
                spoken != mock.Response && store.ReadTurns(deep).Count == 1, "spoken_text_cannot_buy");
            mock.WaitForCancel = true;
            input.Text = preference;
            var request = chat.SendAsync();
            await Until(() => mock.Submitted == 3, "pending_expression");
            model.IsChecked = false;
            await request;
            check(store.ReadTurns(deep).Count == 1 && !module.ModelExpression && input.Text == preference,
                "withdraw_permission_drops_inflight_line");

            input.Clear();
            chat.Hide();
            pet.SelectSkin("kimi");
            chat.RefreshCharacter();
            await Until(() => chat.CurrentConversationId != deep, "hidden_conversation_ready");
            string kimi = chat.CurrentConversationId!;
            mock.WaitForCancel = false;
            mock.Response = L.T("我有点渴，喝点水就好了。", "I'd like some water.");
            model.IsChecked = true;
            var now = pet.GrowthSampleNow();
            var sample = now with { Ticks = now.Ticks + 15_000 };
            string? shown = null;
            bool Present(string line) { shown = line; return true; }
            await module.ConsiderReminderAsync(sample, () => false, Present);
            check(shown == null && mock.Submitted == 3, "quiet_gate_precedes_request");
            await module.ConsiderReminderAsync(sample with { Ticks = sample.Ticks + 15_000 }, () => true, _ => false);
            check(mock.Submitted == 4 && store.ReadTurns(kimi).Count == 0 && module.Profile("kimi")?.NotifiedMask == 0,
                "undelivered_line_not_stored_or_marked");
            module.Perform("kimi", GrowthAction.Drink);
            pet.SetChatBusy(true);
            pet.SetChatBusy(false);
            check(module.RecentEvent("kimi") == GrowthEvent.WorkFinished, "real_work_transition_recorded");
            mock.Response = L.T("我很想要月光棱镜。", "I wish for a moonlight prism.");
            await module.ConsiderReminderAsync(sample with { Ticks = sample.Ticks + 180_000 }, () => true, Present);
            check(shown == mock.Response && mock.Submitted == 5 &&
                store.ReadTurns(kimi) is [{ CompanionEventSummary: not null, Assistant: var line }] && line == shown &&
                module.Profile("kimi") is { Coins: 120, HasWish: false }, "proactive_wish_delivered_without_purchase");
            await module.ConsiderReminderAsync(sample with { Ticks = sample.Ticks + 9_000_000, Local = sample.Local.AddHours(3) }, () => true, Present);
            check(mock.Submitted == 5 && store.ReadTurns(kimi).Count == 1, "shown_wish_not_repeated");
            module.SetModelExpression(false);
        }
        finally { chat.Shutdown(); }
    }
}
