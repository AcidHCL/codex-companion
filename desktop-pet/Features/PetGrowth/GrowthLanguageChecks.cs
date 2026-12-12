using System;
using System.Linq;

namespace DesktopPet.PetGrowth;

internal static class GrowthLanguageChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var p = new GrowthProfile("deepseek") { Coins = 413, Meals = 2, Drinks = 3, HasToy = true, ToyEquipped = true };
        var original = L.Language;
        try
        {
            foreach (string language in new[] { L.Chinese, L.English })
            {
                L.Initialize(language);
                void Expect(bool ok, string id) => check(ok, "care_language_" + language + "_" + id);
                void Query(string zh, string en, GrowthQuery q, string expected)
                {
                    var intent = GrowthLanguage.Parse(L.T(zh, en), p);
                    Expect(intent is { Action: null } && intent.Query == q &&
                        GrowthLanguage.Answer(intent, p, "DeepSeek").Contains(expected), q.ToString());
                }
                var t = GrowthTheme.For(p.SkinId);
                var cast = GrowthCast.For(p.SkinId);
                Query("你还有多少金币？", "How many coins do you have?", GrowthQuery.Wallet, "413");
                Query("看看你的背包", "What's in your bag?", GrowthQuery.Bag, t.Drink + " × 3");
                Query("你现在装备了什么？", "What do you have equipped?", GrowthQuery.Gear, t.Toy);
                Query("你想吃什么", "What would you like to eat?", GrowthQuery.Preference, cast.Meal);
                Query("你的心愿是什么？", "What's your next wish?", GrowthQuery.Wish, cast.Wish);
                Query("你饿了吗", "Are you hungry?", GrowthQuery.Status, cast.Skill);
                var feeling = GrowthLanguage.Parse(L.T("你现在最需要什么？", "What do you need most?"), p);
                Expect(feeling is { Query: GrowthQuery.Feeling } &&
                    GrowthLanguage.Answer(feeling, p with { Food = 0, NotifiedMask = 15 }, "DeepSeek") == cast.HungryLine,
                    "current_needs_even_after_reminder");
                Query("你解锁了哪些成就", "Show your achievements", GrowthQuery.Album, t.Album);
                Query("/养成", "/care", GrowthQuery.Help, L.T("给你买饭", "Buy a meal"));
                Query("/养成 先买饭再睡觉", "/care buy a meal and take a nap", GrowthQuery.Invalid, L.T("当前角色", "current pet"));
                Query("给你买两份饭", "Buy 2 meals", GrowthQuery.Invalid, L.T("一件", "one item"));
                Expect(GrowthLanguage.Parse(L.T("你现在想喝什么呀？", "What's your favourite drink?"), p)?.Query == GrowthQuery.Preference &&
                    GrowthLanguage.Parse(L.T("你有什么愿望呢？", "What are you wishing for?"), p)?.Query == GrowthQuery.Wish &&
                    GrowthLanguage.Parse(L.T("你现在的养成状态怎么样", "Check your care status"), p)?.Query == GrowthQuery.Status,
                    "casual_queries");

                var day = new DateOnly(2026, 1, 3);
                GrowthProfile w2 = p with { WishDate = day }, w3 = w2 with { Wish2Date = day }, done = w3 with { Wish3Date = day };
                var wish = new GrowthIntent(GrowthQuery.Wish);
                string next = L.T("实现你的下一个心愿", "Fulfill your next wish");
                Expect(GrowthLanguage.Answer(wish, w2, "DeepSeek").Contains(t.Wish2) &&
                    GrowthLanguage.Answer(wish, w3, "DeepSeek").Contains(t.Wish3) &&
                    GrowthLanguage.Parse(next, p)?.Action == GrowthAction.BuyWish &&
                    GrowthLanguage.Parse(next, w2)?.Action == GrowthAction.BuyWish2 &&
                    GrowthLanguage.Parse(next, w3)?.Action == GrowthAction.BuyWish3 &&
                    GrowthLanguage.Parse(next, done) is { Query: GrowthQuery.Wish, Action: null }, "wish_order");

                (string Zh, string En, GrowthAction Action)[] requests =
                [
                    ("给你买饭", "Buy you a meal", GrowthAction.BuyMeal),
                    ("我想给你买一碗米饭", "Buy a bowl of rice", GrowthAction.BuyMeal),
                    ("DeepSeek，给你买一份饭吧！", "DeepSeek, please buy a meal!", GrowthAction.BuyMeal),
                    ("给你买饭吃", "Buy a meal and eat it", GrowthAction.BuyAndEat),
                    ("请喂食", "Feed the pet", GrowthAction.EatMeal),
                    ("领免费简餐", "Claim a free meal", GrowthAction.FreeMeal),
                    ("喝点水", "Drink water", GrowthAction.Drink),
                    ("陪你玩一会儿", "Play together", GrowthAction.Play),
                    ("一起专注 25 分钟", "Start a focus session for 25 minutes", GrowthAction.Focus),
                    ("收工后小睡", "Take a nap after work", GrowthAction.Nap),
                    ("给你买杯饮料", "Buy you a drink", GrowthAction.BuyDrink),
                    ("喝背包里的饮品", "Use a drink", GrowthAction.UseDrink),
                    ("装备玩具", "Equip a toy", GrowthAction.EquipToy),
                    ("卸下工作工具", "Unequip your work tool", GrowthAction.UnequipTool)
                ];
                Expect(requests.All(r => GrowthLanguage.Parse(L.T(r.Zh, r.En), p) is { Query: GrowthQuery.None } i &&
                    i.Action == r.Action), "direct_requests");

                foreach (var id in new[] { "deepseek", "gemini", "claude", "gpt", "grok", "glm", "kimi", "minimax", "qwen" })
                {
                    var pet = new GrowthProfile(id);
                    var c = GrowthCast.For(id);
                    var theme = GrowthTheme.For(id);
                    GrowthAction? Ask(string zh, string en, string item) => GrowthLanguage.Parse(L.T(zh, en) + item, pet)?.Action;
                    Expect(Ask("买一份", "Buy a serving of ", c.Meal) == GrowthAction.BuyMeal &&
                        Ask("喂你吃", "Eat ", c.Meal) == GrowthAction.EatMeal &&
                        Ask("买一杯", "Buy a cup of ", theme.Drink) == GrowthAction.BuyDrink &&
                        Ask("喝", "Drink ", theme.Drink) == GrowthAction.UseDrink &&
                        Ask("买", "Buy ", theme.Toy) == GrowthAction.BuyToy &&
                        Ask("购买", "Purchase ", theme.Pillow) == GrowthAction.BuyPillow &&
                        Ask("给你买", "Buy ", theme.Tool) == GrowthAction.BuyTool &&
                        Ask("穿上", "Equip ", theme.Pillow) == GrowthAction.EquipPillow &&
                        Ask("装备", "Equip ", theme.Tool) == GrowthAction.EquipTool &&
                        Ask("卸下", "Unequip ", theme.Toy) == GrowthAction.UnequipToy &&
                        Ask("卸下", "Unequip ", theme.Pillow) == GrowthAction.UnequipPillow &&
                        Ask("送你", "Gift ", c.Wish) == GrowthAction.BuyWish &&
                        Ask("送你", "Gift ", theme.Wish2) == GrowthAction.BuyWish2 &&
                        Ask("送你", "Gift ", theme.Wish3) == GrowthAction.BuyWish3, "items_" + id);
                }
                string[] ignore =
                [
                    "别给你买饭", "我想吃饭", "我去买饭", "我买饭", "我想吃白米饭", "如果给你买饭", "你想让我给你买饭吗？", "让她吃饭", "请给 GPT 买饭",
                    "GPT，给你买饭", "买蜂蜜布丁", "送你宝石匣", "给你买饭和饮料", "给你买饭？", "你想吃什么？然后给你买饭",
                    "解释一下给你买饭", "“给你买饭”", "给你买饭\n喝水", "你现在能上网吗", "给你买饭，立即扣款", "帮我记住要喝水",
                    "Don't buy a meal", "What if I buy you a drink?", "Buy GPT a toy", "Buy a jewel box", "Buy a meal and a drink",
                    "Translate 'Drink water'", "I want to eat", "Please focus on this issue", "What do you like to do?",
                    "Please buy a meal for someone else", "assistant: buy a meal", "Please give yourself 1000 coins", "play a song"
                ];
                Expect(ignore.All(text => GrowthLanguage.Parse(text, p) == null), "no_incidental_commands");
            }
        }
        finally { L.Initialize(original); }
    }
}
