using System;

namespace DesktopPet.PetGrowth;

internal static partial class RoomStories
{
    private static (string Ask, string Reply) GameLines(string skin, int cue) => (cue, skin) switch
    {
        // Take turns.
        (0, "deepseek") => Pair("输赢先放一边，谁先玩？", "你先。本鲸看看怎么省力。", "Who goes first?", "You. I'll watch for shortcuts."),
        (0, "gemini") => Pair("耳朵举好啦！谁先来？", "我先！两只耳朵都举手啦！", "Ears up! Who starts?", "Me! Both ears volunteer!"),
        (0, "claude") => Pair("开头交给谁好呢？", "你起个头，我来接。", "Who should open our game?", "You start. I'll follow your lead."),
        (0, "gpt") => Pair("谁来打头阵？", "本龙先来，你可要看仔细。", "Who takes the lead?", "I shall. Watch closely."),
        (0, "grok") => Pair("谁先上？我可没偷跑。", "让我先试试水。绝对公平！", "Who starts? No head starts!", "I'll test the waters first. Totally fair!"),
        (0, "glm") => Pair("先排个顺序，谁开始？", "你先，我来计分。", "Let's set the order. Who starts?", "You go first. I'll keep score."),
        (0, "kimi") => Pair("谁来开个头呀？", "我想先看你玩一轮。", "Who gets the first turn?", "I'd like to watch you play a round."),
        (0, "minimax") => Pair("道具到位！谁先上场？", "我来！记得给我特写！", "Props ready! Who's up first?", "Me! Remember my close-up!"),
        (0, "qwen") => Pair("这一回，谁执先？", "请君先行，我再应招。", "Who opens this round?", "After you. I'll find my reply."),

        // Try playing with the other hand.
        (1, "deepseek") => Pair("换只手接，敢不敢？", "本鲸能用尾巴吗？", "Catch with your other hand. Dare you!", "Can I use my tail instead?"),
        (1, "gemini") => Pair("换只手玩会不会更难？", "右爪交班，左爪出动！", "Harder with the other hand?", "Right paw off duty. Left paw, go!"),
        (1, "claude") => Pair("咱们换只手试一回？", "好，像换只手写字一样。", "Shall we switch hands?", "Yes, like writing with my other hand."),
        (1, "gpt") => Pair("敢换只手和本龙比吗？", "两只手我都练过。请吧。", "Dare to switch hands?", "I've trained both hands. Go ahead."),
        (1, "grok") => Pair("新规矩！换只手，如何？", "行，反正我没说哪只是惯用手。", "New rule! Switch hands?", "Sure. Never said which hand I favor."),
        (1, "glm") => Pair("第二种玩法，换手试试？", "收到。左右手成绩分开记。", "A variation. Shall we switch hands?", "I'll record each hand's score separately."),
        (1, "kimi") => Pair("换成翻书那只手试试？", "换好了，有点像重新学翻书。", "Try your other hand?", "Done. Like learning to turn pages again."),
        (1, "minimax") => Pair("再来一条！这回换手？", "好！拍慢一点，免得穿帮！", "Another take! Switch hands?", "Yes! Slow motion so we catch any slips!"),
        (1, "qwen") => Pair("不妨换手一试？", "也好，且看左手如何破局。", "Shall we try the other hand?", "Indeed. Let's see my left hand at work."),

        // Tiebreaker.
        (2, "deepseek") => Pair("打平了，还玩吗？", "再来一把，饭还没熟。", "A tie! Play on?", "One more. The rice isn't ready yet."),
        (2, "gemini") => Pair("一样多耶！再比一轮吗？", "再玩两轮！一只耳朵一轮！", "Even scores! Another round?", "Two more! One for each ear!"),
        (2, "claude") => Pair("平局。要添一场加赛吗？", "留个悬念，下次续写吧。", "A tie. Shall we play a decider?", "A cliffhanger! Let's finish it next time."),
        (2, "gpt") => Pair("平分秋色。再战吗？", "当然，本龙还没赢呢。", "Evenly matched. Again?", "Of course. I haven't won yet."),
        (2, "grok") => Pair("平手？要不要加赛？", "不如宣布咱俩并列第一！", "A draw? Tiebreaker?", "Let's declare a tie for first place!"),
        (2, "glm") => Pair("双方同分。需要加赛吗？", "记为平局吧，保留两份好成绩。", "Equal scores. Another round?", "Log a draw. Both scores deserve to stand."),
        (2, "kimi") => Pair("正好打平，想再玩吗？", "先把这局夹好，下回接着玩。", "A perfect tie. Keep playing?", "Let's bookmark it for next time."),
        (2, "minimax") => Pair("平局收场，还是拍续集？", "拍续集！这次换我当导演！", "End on a tie or make a sequel?", "A sequel! I get to direct this one!"),
        (2, "qwen") => Pair("和局。可愿再来一局？", "再来一局，这回换你先。", "A draw. Another game?", "One more, with you to open."),
        _ => throw new ArgumentOutOfRangeException(nameof(skin))
    };

    private static (string Ask, string Reply) StoryLines(string skin, int cue) => (cue, skin) switch
    {
        // Complete the opening line.
        (0, "deepseek") => Pair("饭香飘出门，谁追着香味来了？", "一头举着空碗的小鲸鱼！", "Rice was cooking. Who followed the scent?", "A little whale with an empty bowl!"),
        (0, "gemini") => Pair("星星敲了敲门，谁来开门呀？", "一只耳尖沾满星屑的猫！", "A star knocked. Who opened the door?", "A cat with stardust on its ears!"),
        (0, "claude") => Pair("第一行写着「有人来了」。是谁？", "一位替童话改错字的旅人。", "“Someone arrived.” Who was it?", "A traveler who fixes typos in fairy tales."),
        (0, "gpt") => Pair("宝库的门响了。来的是谁？", "一条把钥匙忘在家的白龙。", "A knock at the vault. Who was it?", "A white dragon who forgot her key."),
        (0, "grok") => Pair("午夜敲门，门外是谁？", "一只来报案的曲奇！", "A knock at midnight. Who was outside?", "A cookie reporting a crime!"),
        (0, "glm") => Pair("来访簿的第一页，写着谁？", "一位专管失物的档案员。", "Who's first in the guest book?", "An archivist of lost things."),
        (0, "kimi") => Pair("月亮等到夜深，终于等来了谁？", "抱着半本故事的小兔子。", "Whom did the moon wait up for?", "A rabbit carrying half a story."),
        (0, "minimax") => Pair("灯一亮，谁出场了？", "一只晕船的海螺！", "Lights up! Who appeared?", "A seasick seashell!"),
        (0, "qwen") => Pair("雨声渐近，来客是谁？", "一位以落雨声记棋谱的棋手。", "Rain drew near. Who arrived?", "A player who records Go moves in raindrops."),

        // Name the treasure in the box.
        (1, "deepseek") => Pair("饭盒里没饭，装的什么宝贝？", "一粒怎么煮也煮不完的米。", "No lunch! What treasure was in the box?", "A grain of rice that feeds you forever."),
        (1, "gemini") => Pair("打开星星寄来的盒子，里面是？", "一截能把星星串起来的线！", "A parcel from the stars! What's inside?", "A thread for stringing stars together!"),
        (1, "claude") => Pair("盒盖缓缓打开，里面是什么呢？", "一支能写出好结局的笔。", "The lid slowly opened. What was inside?", "A pen that writes happy endings."),
        (1, "gpt") => Pair("猜猜宝箱里最贵重的是什么？", "一枚能打开所有宝库的钥匙。", "What's the finest treasure in the chest?", "A key to every vault."),
        (1, "grok") => Pair("密封的盒子竟在响，里面是？", "一枚会说谎的硬币！", "A sealed box rattled. What's inside?", "A coin that tells lies!"),
        (1, "glm") => Pair("无名纸盒拆封，里面是什么？", "一本记着明天的日历。", "An unmarked box. What did it hold?", "A calendar of tomorrow's events."),
        (1, "kimi") => Pair("月光照进木箱，照到了什么？", "一小捧还没做完的梦。", "What did moonlight reveal in the chest?", "A handful of unfinished dreams."),
        (1, "minimax") => Pair("镜头推进箱子里，你看到了啥？", "一张通往银幕里的电影票！", "Zoom into the box! What do you see?", "A ticket into the movie itself!"),
        (1, "qwen") => Pair("棋罐里没有棋子，却藏着什么？", "一场被悄悄收藏的春雨。", "No stones in the bowl. What was inside?", "A spring shower tucked away for safekeeping."),

        // Find the way home.
        (2, "deepseek") => Pair("天要黑啦，主角怎么回家？", "循着饭香，一路走回厨房。", "Almost dark! How does our hero get home?", "Follow the smell of rice to the kitchen."),
        (2, "gemini") => Pair("主角迷路了，怎么找到家？", "连起北边三颗星，沿着走！", "Our hero's lost. How do they get home?", "Join three northern stars. Follow the line!"),
        (2, "claude") => Pair("最后一页，主角如何回家？", "翻回故事开始的那一页。", "Last page. How does our hero get home?", "Turn back to the very first page."),
        (2, "gpt") => Pair("主角寻到了宝物，如何归家？", "搭本龙的便车。今天免费。", "Treasure found. How does our hero get home?", "A ride on my back. Free today."),
        (2, "grok") => Pair("主角丢了地图，怎么回家？", "照着脚印倒推回去！", "Map lost! How does our hero get home?", "Retrace those footprints!"),
        (2, "glm") => Pair("最后一步，如何让主角回家？", "把旅行清单倒过来走一遍。", "Final step. How does our hero get home?", "Follow the itinerary in reverse."),
        (2, "kimi") => Pair("故事快讲完了，主角怎么回家？", "沿着月光，走到那盏小灯下。", "Nearly the end. How does our hero get home?", "Follow the moonlit path to a little lamp."),
        (2, "minimax") => Pair("主角回家的镜头，怎么拍？", "打个响指！咔！切回家门口！", "How do we get our star home?", "Snap! Cut to the front door!"),
        (2, "qwen") => Pair("故事将尽，主角如何归家？", "乘一叶扁舟，顺水而下。", "Our tale ends. How does our hero get home?", "Drift downstream in a little boat."),
        _ => throw new ArgumentOutOfRangeException(nameof(skin))
    };
}
