using System;
using System.Collections.Generic;
using System.Linq;

namespace DesktopPet.PetGrowth;

// All lines are selected locally. The only persistent input to a visit is
// the number of times these two pets have done this activity in this room.
internal static partial class RoomStories
{
    internal static string Name(string skin) => skin switch
    {
        "deepseek" => L.T("鲸湾小食堂", "Whale Bay Kitchen"),
        "gemini" => L.T("猫耳观星台", "Cat Star Observatory"),
        "claude" => L.T("橙花校对室", "Orange Blossom Press"),
        "gpt" => L.T("白龙珍宝阁", "White Dragon Treasury"),
        "grok" => L.T("曲奇侦探社", "Cookie Detective Agency"),
        "glm" => L.T("彩签档案室", "Rainbow Archives"),
        "kimi" => L.T("月牙阅览室", "Crescent Reading Room"),
        "minimax" => L.T("海边放映室", "Seaside Cinema"),
        "qwen" => L.T("听雨棋室", "Rainy Day Go Parlor"),
        _ => L.T("小屋", "Home")
    };

    internal static void Check(Action<bool, string> check)
    {
        string original = L.Language;
        try
        {
            foreach (string language in new[] { L.Chinese, L.English })
            {
                L.Initialize(language);
                bool Fits(string text) => text.Length is > 0 && text.Length <= (L.IsEnglish ? 56 : 24) &&
                    text.Any(ch => ch is >= '\u4e00' and <= '\u9fff') != L.IsEnglish;
                LifeAct[] acts = [LifeAct.Idle, LifeAct.Meal, LifeAct.Drink, LifeAct.Nap, LifeAct.Play, LifeAct.Work, LifeAct.Gift];
                var solo = Guests.SelectMany(id => acts.Select(act => Solo(id, act))).ToArray();
                check(Guests.Select(Name).Distinct().Count() == 9 && solo.Distinct().Count() == 63 &&
                    solo.All(Fits), "room_solo_" + language);
                foreach (var kind in new[] { VisitKind.Tea, VisitKind.Play, VisitKind.Share })
                {
                    int pairs = 0;
                    var distinct = new HashSet<(string Host, string Guest)>();
                    foreach (string host in Guests)
                    foreach (string guest in Guests)
                    {
                        if (guest == host) continue;
                        var scenes = Enumerable.Range(1, 4).Select(turn => Visit(host, guest, kind, turn)).ToArray();
                        if (scenes.All(s => Fits(s.Host) && Fits(s.Guest)) && scenes.Take(3).Distinct().Count() == 3 &&
                            scenes[0] == Visit(host, guest, kind, 1)) pairs++;
                        distinct.Add(scenes[0]);
                    }
                    check(pairs == 72 && distinct.Count == 72, "room_visits_" + kind + "_" + language);
                }
            }
        }
        finally { L.Initialize(original); }
    }

    internal static string Solo(string skin, LifeAct act) => (skin, act) switch
    {
        ("deepseek", LifeAct.Idle) => L.T("嘘，本鲸在等饭熟。", "Shh. I'm waiting for the rice to cook."),
        ("deepseek", LifeAct.Meal) => L.T("这口归我，锅巴分你一半。", "This bite's mine. I'll split the crispy rice."),
        ("deepseek", LifeAct.Drink) => L.T("咕噜……鲸鱼补水完毕！", "Gulp! One fully hydrated whale."),
        ("deepseek", LifeAct.Nap) => L.T("饭好了记得叫本鲸……", "Wake me when dinner's ready…"),
        ("deepseek", LifeAct.Play) => L.T("叠到第三层就想咬一口了。", "Three layers up and I want a bite."),
        ("deepseek", LifeAct.Work) => L.T("少敲两下，多歇一会儿。", "Two fewer taps, one longer break."),
        ("deepseek", LifeAct.Gift) => L.T("才没偷笑呢！尾巴自己在摇！", "I'm not grinning! That's just my tail!"),

        ("gemini", LifeAct.Idle) => L.T("窗边那颗星，刚朝我眨眼了！", "That star by the window winked at me!"),
        ("gemini", LifeAct.Meal) => L.T("接住碎屑！小小的流星雨！", "Catch the crumbs! A tiny meteor shower!"),
        ("gemini", LifeAct.Drink) => L.T("两只耳朵都听见咕噜声了！", "Both ears heard that glug!"),
        ("gemini", LifeAct.Nap) => L.T("数到第几只星星猫了……", "How many star cats was that…"),
        ("gemini", LifeAct.Play) => L.T("两条轨道，猜猜谁先到？", "Two tracks! Who'll get there first?"),
        ("gemini", LifeAct.Work) => L.T("找到了！这两颗星能连起来。", "Got it! These two stars go together."),
        ("gemini", LifeAct.Gift) => L.T("呀！耳朵都竖起来了！", "Oh! Even my ears perked up!"),

        ("claude", LifeAct.Idle) => L.T("这儿有一段，想念给你听。", "There's a passage I'd love to read you."),
        ("claude", LifeAct.Meal) => L.T("把书挪开一点，别沾上点心屑。", "Let's keep these crumbs off the page."),
        ("claude", LifeAct.Drink) => L.T("逗号这里，正好停一口。", "A comma. Just time for a sip."),
        ("claude", LifeAct.Nap) => L.T("书页替我记住这行吧。", "Dear page, keep my place for me."),
        ("claude", LifeAct.Play) => L.T("把「偶遇」换成「重逢」试试？", "Try swapping “meet” for “meet again”."),
        ("claude", LifeAct.Work) => L.T("这枚句号，还是改成问号好。", "A question mark might work better here."),
        ("claude", LifeAct.Gift) => L.T("连包装纸的花纹都想留下。", "I'd even like to save the wrapping paper."),

        ("gpt", LifeAct.Idle) => L.T("本龙在清点宝藏。你来得正好。", "Just counting my treasures. Perfect timing."),
        ("gpt", LifeAct.Meal) => L.T("最甜的一勺，准你先尝。", "You may have the sweetest spoonful."),
        ("gpt", LifeAct.Drink) => L.T("慢些，杯沿还有一滴。", "Slowly. There's one drop left on the rim."),
        ("gpt", LifeAct.Nap) => L.T("宝库交给你，我只眯一会儿。", "Guard the vault. I'll just close my eyes."),
        ("gpt", LifeAct.Play) => L.T("听见咔哒声了吗？机关开了。", "Hear that click? The lock just opened."),
        ("gpt", LifeAct.Work) => L.T("这颗的切工，值得再看一眼。", "That cut deserves a closer look."),
        ("gpt", LifeAct.Gift) => L.T("哼，本龙才不会拿它换金币。", "Hmph. I wouldn't trade this for gold."),

        ("grok", LifeAct.Idle) => L.T("谁动了我的曲奇？哦，是我。", "Who took my cookie? Oh. I did."),
        ("grok", LifeAct.Meal) => L.T("最后一口证据，申请销毁。", "Permission to eat the last bit of evidence?"),
        ("grok", LifeAct.Drink) => L.T("喝一口，给你三秒钟反驳。", "One sip. You have three seconds to object."),
        ("grok", LifeAct.Nap) => L.T("本案疑点太多，先睡一觉。", "Too many loose ends. I'll sleep on it."),
        ("grok", LifeAct.Play) => L.T("这枚硬币，两面都算我赢！", "Heads I win, tails you lose!"),
        ("grok", LifeAct.Work) => L.T("等一下，这里有个小破绽。", "Wait. I've spotted a tiny flaw."),
        ("grok", LifeAct.Gift) => L.T("承认吧，你就是想看我笑。", "Admit it. You wanted to see me smile."),

        ("glm", LifeAct.Idle) => L.T("今天的清单，给意外留了一行。", "I left a line for surprises on today's list."),
        ("glm", LifeAct.Meal) => L.T("慢慢嚼，这项不赶时间。", "Chew slowly. There's no rush on this one."),
        ("glm", LifeAct.Drink) => L.T("喝完这口，水杯归位。", "One more sip, then the cup goes back."),
        ("glm", LifeAct.Nap) => L.T("暂停核对。下一项，做梦。", "Checks paused. Next up, dreaming."),
        ("glm", LifeAct.Play) => L.T("两张卡片，还差一处没找齐。", "Two cards, one difference left to find."),
        ("glm", LifeAct.Work) => L.T("左栏逐项核对，右栏打勾。", "Check the left column, tick the right."),
        ("glm", LifeAct.Gift) => L.T("这一件，归到「舍不得收起来」。", "Filing this under “Too lovely to put away”."),

        ("kimi", LifeAct.Idle) => L.T("窗边有个位置，留给你翻书。", "I saved you a reading spot by the window."),
        ("kimi", LifeAct.Meal) => L.T("小口吃，月牙就一点点变细了。", "Tiny bites make the crescent slimmer."),
        ("kimi", LifeAct.Drink) => L.T("杯里的小月亮，晃了一圈。", "The little moon in my cup spun round."),
        ("kimi", LifeAct.Nap) => L.T("梦里再翻一页，就一页。", "One more page in my dreams. Just one."),
        ("kimi", LifeAct.Play) => L.T("月兔又跳到下一章了。", "The rabbit hopped ahead a chapter again."),
        ("kimi", LifeAct.Work) => L.T("这一句，在开头悄悄出现过。", "That line was hiding in the first chapter."),
        ("kimi", LifeAct.Gift) => L.T("今天这一页，想多停一会儿。", "I'd like to linger on today's page."),

        ("minimax", LifeAct.Idle) => L.T("嘘，海螺在背开场白！", "Shh! The shell's practicing its first line!"),
        ("minimax", LifeAct.Meal) => L.T("这声脆响，能不能再来一条？", "Can we get another take of that crunch?"),
        ("minimax", LifeAct.Drink) => L.T("咕嘟咕嘟！潜水镜头有声啦！", "Glug, glug! Audio for the diving scene!"),
        ("minimax", LifeAct.Nap) => L.T("这场梦，争取一镜到底……", "Let's shoot this dream in one take…"),
        ("minimax", LifeAct.Play) => L.T("摇出海浪声，主角该登场啦！", "Cue the waves! Here comes our star!"),
        ("minimax", LifeAct.Work) => L.T("再添一格，海螺就能转身啦！", "One more frame and the shell can turn!"),
        ("minimax", LifeAct.Gift) => L.T("拉近镜头！我要拍个大特写！", "Zoom in! I want a close-up!"),

        ("qwen", LifeAct.Idle) => L.T("落子不急，且听一会儿风。", "The board can wait. Listen to the breeze."),
        ("qwen", LifeAct.Meal) => L.T("桂花香里，倒想出一步妙手。", "A hint of blossom, and a fine move appears."),
        ("qwen", LifeAct.Drink) => L.T("一口入喉，方才那局有解了。", "One sip and I see the way out."),
        ("qwen", LifeAct.Nap) => L.T("合扇小憩，留一局待醒来。", "Fan folded. One game to wake up to."),
        ("qwen", LifeAct.Play) => L.T("转一转拼板，黑白便有了生机。", "One turn brings the stones to life."),
        ("qwen", LifeAct.Work) => L.T("若从这角起手，三步之后呢？", "Open in this corner. Where in three moves?"),
        ("qwen", LifeAct.Gift) => L.T("此番心意，我便珍重收下了。", "I'll treasure this kindness."),
        _ => L.T("一起坐会儿吧。", "Let's sit together.")
    };
}
