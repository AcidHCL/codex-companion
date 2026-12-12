using System;

namespace DesktopPet.PetGrowth;

internal static partial class RoomStories
{
    private static readonly string[] Guests =
        ["deepseek", "gemini", "claude", "gpt", "grok", "glm", "kimi", "minimax", "qwen"];

    internal static (string Host, string Guest) Visit(string host, string guest, VisitKind kind, int count)
    {
        int h = Array.IndexOf(Guests, host), g = Array.IndexOf(Guests, guest);
        if (h < 0 || g < 0 || h == g) throw new ArgumentException(nameof(guest));
        int round = Math.Max(count, 1) - 1;
        if (round % 4 == 0 && Special(host, guest, kind) is { } scene) return scene;
        // Each cue is a complete conversation topic. Vary it with the pair as
        // well as the visit number so new guests don't all hear the same line.
        int cue = (h + 2 * g + round % 3) % 3;
        return (Lines(host, kind, cue).Ask, Lines(guest, kind, cue).Reply);
    }

    private static (string, string) Pair(string first, string second, string firstEn, string secondEn) =>
        L.IsEnglish ? (firstEn, secondEn) : (first, second);

    private static (string, string)? Special(string host, string guest, VisitKind kind) =>
        (host, guest, kind) switch
        {
            ("deepseek", "gpt", VisitKind.Tea) => Pair("再添杯炒米茶，分我一勺布丁？", "本龙用半块布丁，包下整壶。",
                "A refill for a spoonful of pudding?", "Half my pudding for the whole pot."),
            ("gpt", "deepseek", VisitKind.Tea) => Pair("这颗珍珠，怎么黏在杯边了？", "咳，那是本鲸的饭粒。还我！",
                "Why is there a pearl stuck to my cup?", "Ahem. That's my grain of rice. Give it back!"),
            ("gemini", "kimi", VisitKind.Share) => Pair("我画了只星星猫，少了尾巴。", "借你书里这弯月亮，正好翘起来。",
                "My star cat needs a tail.", "Take this crescent from my book. See it curl?"),
            ("kimi", "gemini", VisitKind.Share) => Pair("月兔走丢了，下一页怎么写呢？", "我来连星星，给它画条回家的路！",
                "My moon rabbit got lost. What happens next?", "I'll join the stars to draw it a way home!"),
            ("claude", "grok", VisitKind.Share) => Pair("「我没偷吃曲奇。」这句有错吗？", "标点全对。内容嘛，我保持沉默。",
                "“I didn't eat the cookie.” Any mistakes?", "Perfect grammar. No comment on the facts."),
            ("grok", "glm", VisitKind.Play) => Pair("猜硬币正反面。猜中算你赢！", "核对过了。两面都是正面。",
                "Heads or tails? Guess right and you win!", "I checked. Both sides are heads."),
            ("glm", "grok", VisitKind.Tea) => Pair("清点茶点。少了一块黑巧曲奇。", "别急，我知道一个目击证人。就是我。",
                "Snack count. One chocolate cookie missing.", "Good news. I've found a witness. Me."),
            ("minimax", "qwen", VisitKind.Play) => Pair("我要给海浪配音，借我两枚棋子！", "摇一摇棋罐，倒有几分潮声。",
                "Lend me two stones for my wave effects!", "Shake the Go bowl. Hear the tide?"),
            ("qwen", "minimax", VisitKind.Share) => Pair("棋子落在雨里，这一幕如何收尾？", "镜头往上摇，原来是海螺在撑伞！",
                "A Go stone in the rain. How do we end it?", "Pan up! A shell is holding an umbrella!"),
            ("gpt", "grok", VisitKind.Play) => Pair("机关盒里，怎么多了枚假金币？", "别动！那是我派去的卧底。",
                "A fake coin in my puzzle box?", "Don't touch it! That's my undercover agent."),
            ("deepseek", "claude", VisitKind.Share) => Pair("《一碗饭的故事》开头怎么写？", "「从前有一碗饭。」咦，已经完了？",
                "How do I start The Tale of a Bowl of Rice?", "“Once there was rice.” Oh. The end already?"),
            ("minimax", "deepseek", VisitKind.Tea) => Pair("这场喝茶戏，怎么还要加饭呀？", "导演，本鲸得吃饱才演得动嘛。",
                "Why do we need rice for a tea scene?", "A whale can't act on an empty stomach!"),
            _ => null
        };

    // Pair the host's invitation with the guest's answer for this cue.
    private static (string Ask, string Reply) Lines(string skin, VisitKind kind, int cue) =>
        (kind, cue, skin) switch
        {
            // What do you see in your cup?
            (VisitKind.Tea, 0, "deepseek") => Pair("本鲸的杯里有条鱼。你的呢？", "一大碗白饭！好吧，是朵云。",
                "There's a fish in my cup. What's in yours?", "A bowl of rice! Fine, it's a cloud."),
            (VisitKind.Tea, 0, "gemini") => Pair("低头看！杯里藏着什么？", "一对猫耳！哎呀，是我的。",
                "Look down! What's hiding in your cup?", "Cat ears! Oops. They're mine."),
            (VisitKind.Tea, 0, "claude") => Pair("你杯里的倒影，像什么呢？", "一个问号，连底下的点都有。",
                "What does that reflection look like?", "A question mark, dot and all."),
            (VisitKind.Tea, 0, "gpt") => Pair("你杯中的倒影，像什么？", "一颗会晃动的水晶。",
                "What shape do you see in your cup?", "A crystal that ripples."),
            (VisitKind.Tea, 0, "grok") => Pair("报案！你杯里的影子像什么？", "一只小蝙蝠。嫌疑很大。",
                "A shadow in your cup! What is it?", "A very suspicious little bat."),
            (VisitKind.Tea, 0, "glm") => Pair("记录一下，你在杯里看到了什么？", "两片云，右边那片小一点。",
                "For the record, what do you see in there?", "Two clouds. The right one's smaller."),
            (VisitKind.Tea, 0, "kimi") => Pair("我看见一弯月亮。你杯里呢？", "一条银色的小船，正往这边来。",
                "I see a crescent. What's in your cup?", "A silver boat sailing this way."),
            (VisitKind.Tea, 0, "minimax") => Pair("镜头对准杯子！你看见什么啦？", "一座小岛！转一下就涨潮啦！",
                "Close-up on your cup! What do you see?", "An island! One swirl and it's high tide!"),
            (VisitKind.Tea, 0, "qwen") => Pair("杯中光影，依你看像什么？", "一把小扇，恰好遮住半边天。",
                "What shape is the light in your cup?", "A little fan shading half the sky."),

            // Pick a snack.
            (VisitKind.Tea, 1, "deepseek") => Pair("光喝哪够，想配点什么？", "一小碗饭就好。碗我自己带了！",
                "Drinks alone? What should we eat?", "A little rice. I brought my own bowl!"),
            (VisitKind.Tea, 1, "gemini") => Pair("茶点时间！你想吃什么？", "星星饼干！挑最亮的那颗！",
                "Snack time! What do you fancy?", "Star cookies! The brightest one!"),
            (VisitKind.Tea, 1, "claude") => Pair("这一杯，配哪种点心好呢？", "伯爵茶点吧，切两小块。",
                "What would go nicely with this drink?", "Earl Grey cake, in two little slices."),
            (VisitKind.Tea, 1, "gpt") => Pair("本龙请客，茶点随你挑。", "蜂蜜布丁。金灿灿的那份。",
                "My treat. Pick any dessert you like.", "Honey pudding. The golden one."),
            (VisitKind.Tea, 1, "grok") => Pair("猜不出你爱吃什么，公布答案吧！", "黑巧曲奇。答案就在我嘴角。",
                "What's your favorite snack? I give up!", "Dark chocolate cookies. See the crumbs?"),
            (VisitKind.Tea, 1, "glm") => Pair("茶点栏空着，填什么好？", "芝麻团子，一人一颗。",
                "What goes on our snack list?", "Sesame dumplings, one each."),
            (VisitKind.Tea, 1, "kimi") => Pair("书里正好写到茶点，你想尝哪种？", "月牙面包，掰一半给你。",
                "A tea party in my book! What would you try?", "A crescent roll. Half for you."),
            (VisitKind.Tea, 1, "minimax") => Pair("茶会还缺一盘点心，你来选！", "爆米花！开场先来一声响！",
                "Our tea scene needs a snack. You pick!", "Popcorn! Start with a pop!"),
            (VisitKind.Tea, 1, "qwen") => Pair("若添一味茶食，你会选什么？", "桂花糕，正宜慢品。",
                "One more treat for tea. Your choice?", "Osmanthus cake, to savor slowly."),

            // A toast.
            (VisitKind.Tea, 2, "deepseek") => Pair("难得歇会儿，咱们敬什么？", "敬不用洗碗的日子！",
                "A rare break! What shall we toast?", "To days without dishes!"),
            (VisitKind.Tea, 2, "gemini") => Pair("碰一下杯，许个什么愿？", "愿今晚的星星排成猫爪！",
                "Clink! What's your wish?", "May the stars form a cat paw tonight!"),
            (VisitKind.Tea, 2, "claude") => Pair("请你替我们想一句祝词吧。", "愿每次重读，都有新发现。",
                "Would you do the honors and make a toast?", "May every reread bring a discovery."),
            (VisitKind.Tea, 2, "gpt") => Pair("举杯吧，祝词由你来想。", "愿宝库常满，座旁有友。",
                "Raise your cup. You choose the toast.", "To full vaults and friends beside us."),
            (VisitKind.Tea, 2, "grok") => Pair("今天不抬杠，祝词听你的。", "愿每个谜底都出人意料！",
                "No objections today. What's your toast?", "May every mystery end in a twist!"),
            (VisitKind.Tea, 2, "glm") => Pair("碰杯之前，还缺一句祝词。", "愿好事多到清单写不下。",
                "One thing missing. A toast?", "May good things overflow our lists."),
            (VisitKind.Tea, 2, "kimi") => Pair("把愿望说给杯里的月亮听吧。", "愿好故事总有下一章。",
                "Tell the moon in your cup a wish.", "May good stories always have another chapter."),
            (VisitKind.Tea, 2, "minimax") => Pair("举杯这场，你来即兴说句祝词！", "愿每次散场都有惊喜彩蛋！",
                "Cups up! Improvise a toast!", "May every film have a bonus scene!"),
            (VisitKind.Tea, 2, "qwen") => Pair("以茶相祝，你有何心愿？", "愿来日仍有闲情对弈。",
                "A wish over tea. What would yours be?", "May we find time for another game."),

            (VisitKind.Play, _, _) => GameLines(skin, cue),
            (VisitKind.Share, _, _) => StoryLines(skin, cue),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
}
