using System;
using System.Collections.Generic;
using System.Linq;

namespace DesktopPet.PetGrowth;

internal static class GrowthPuzzles
{
    internal static PetRound Create(string skin, Random rng) => skin switch
    {
        "claude" => Proofread(rng),
        "gpt" => Appraise(rng),
        "grok" => Investigate(rng),
        "glm" => CrossCheck(rng),
        "minimax" => Storyboard(rng),
        _ => throw new ArgumentOutOfRangeException(nameof(skin))
    };

    // Each generator supplies the board, valid picks and feedback. A wrong
    // guess never erases earlier work. Only the storyboard requires an order.
    private sealed class Puzzle(string question, string hint, int columns, PlayTile[] tiles, int[] solution,
        Func<int, string> mistake, bool ordered = false, Func<int, string>? correction = null) : PetRound
    {
        private int _found;
        internal override string Prompt => question;
        internal override string Hint => hint;
        internal override int Columns => columns;
        internal override IReadOnlyList<PlayTile> Tiles => tiles;
        internal override IReadOnlyList<int> Solution => solution;

        internal override void Pick(int index)
        {
            if (Won || (uint)index >= (uint)tiles.Length || !tiles[index].Enabled) return;
            if (ordered ? solution[_found] != index : !solution.Contains(index))
            {
                Note = mistake(index);
                return;
            }
            var original = tiles[index];
            _found++;
            string? fixedText = correction?.Invoke(index);
            string text = fixedText ?? (ordered ? $"{_found} · {original.Text}" : original.Text);
            tiles[index] = original with { Enabled = false, Selected = true, Text = text, Label = original.Label ?? text };
            Won = _found == solution.Length;
            Note = fixedText != null ? $"{original.Text} → {fixedText}" : Won ? "" :
                ordered ? L.T($"第 {_found} 镜，过！接下来呢？", $"Shot {_found} is a wrap! What's next?")
                    : L.T($"找到了 {_found}/{solution.Length}", $"Found {_found}/{solution.Length}");
        }
    }

    private static Puzzle Proofread(Random rng)
    {
        (string Word, string Error)[] dictionary = L.IsEnglish
            ? [("library", "libary"), ("receipt", "reciept"), ("rhythm", "rythm"), ("separate", "seperate"),
               ("tomorrow", "tommorow"), ("necessary", "neccesary"), ("beautiful", "beautifull"), ("writing", "writting"),
               ("believe", "beleive"), ("grammar", "grammer"), ("address", "adress"), ("answer", "anwser")]
            : [("再接再厉", "再接再历"), ("一丝不苟", "一丝不狗"), ("迫不及待", "迫不急待"), ("川流不息", "穿流不息"),
               ("恍然大悟", "恍然大误"), ("聚精会神", "聚睛会神"), ("名列前茅", "名列前矛"), ("画龙点睛", "画龙点晴"),
               ("应接不暇", "应接不瑕"), ("欣欣向荣", "欣欣向容"), ("胸有成竹", "胸有成住"), ("斩钉截铁", "斩丁截铁")];
        rng.Shuffle(dictionary);
        int[] picks = Enumerable.Range(0, 6).ToArray();
        rng.Shuffle(picks);
        int[] errors = picks[..2];
        var tiles = dictionary.Take(6).Select((pair, i) => new PlayTile(errors.Contains(i) ? pair.Error : pair.Word)).ToArray();
        return new Puzzle(
            L.T("排版时混进了两个错别字。用朱笔点出写错的两个词。", "Two spelling mistakes slipped into the proof. Mark both misspelled words."),
            L.T("对照原稿", "Original copy") + " · " + string.Join("  ", dictionary.Take(6).Select(p => p.Word)),
            2, tiles, errors, i => L.T($"「{tiles[i].Text}」无误，保留原文。", $"“{tiles[i].Text}” is correct. Keep it."),
            correction: i => dictionary[i].Word);
    }

    private static Puzzle Appraise(Random rng)
    {
        // Each cut appears twice. Distinct pair weights guarantee a single set.
        string[] cuts = [L.T("圆形", "Round"), L.T("梨形", "Pear"), L.T("心形", "Heart")];
        int[] totals = Enumerable.Range(5, 12).ToArray();
        rng.Shuffle(totals);
        var gems = new (int Cut, int Grams)[6];
        for (int i = 0; i < cuts.Length; i++)
        {
            int lighter = rng.Next(Math.Max(1, totals[i] - 9), (totals[i] + 1) / 2);
            gems[2 * i] = (i, lighter);
            gems[2 * i + 1] = (i, totals[i] - lighter);
        }
        rng.Shuffle(gems);
        int cut = rng.Next(cuts.Length);
        int goal = totals[cut];
        var tiles = gems.Select(g => new PlayTile($"{cuts[g.Cut]} · {g.Grams} g")).ToArray();
        int[] pair = Enumerable.Range(0, gems.Length).Where(i => gems[i].Cut == cut).ToArray();
        return new Puzzle(
            L.T($"本龙的耳坠还缺两颗宝石。找出切工相同、合重 {goal} 克的一对。", $"My earrings need two gems of the same cut weighing {goal} g in total. Pick the pair."),
            L.T($"其中一颗重 {gems[pair[0]].Grams} 克，另一颗得有多重？", $"One gem weighs {gems[pair[0]].Grams} g. How heavy is its match?"),
            2, tiles, pair, i => L.T($"两颗{cuts[gems[i].Cut]}宝石合重 {totals[gems[i].Cut]} 克。本龙的天平可不会骗人。",
                $"That pair weighs {totals[gems[i].Cut]} g. A dragon knows her scales."));
    }

    private static Puzzle Investigate(Random rng)
    {
        // Two statements contradict each other. The independent statement
        // decides whether exactly one or exactly two of the labels are true.
        string[] boxes = ["A", "B", "C"];
        var targets = boxes.ToArray();
        rng.Shuffle(targets);
        bool positive = rng.Next(2) == 1;
        (string Box, bool Inside)[] labels = [(targets[0], true), (targets[0], false), (targets[1], positive)];
        rng.Shuffle(labels);
        int count = positive ? 2 : 1;
        int Truths(int i) => labels.Count(c => (c.Box == boxes[i]) == c.Inside);
        int answer = Enumerable.Range(0, 3).Single(i => Truths(i) == count);
        var tiles = labels.Select((claim, i) =>
        {
            string label = claim.Inside ? L.T($"在 {claim.Box} 盒里", $"It's in {claim.Box}") :
                L.T($"不在 {claim.Box} 盒里", $"It's not in {claim.Box}");
            return new PlayTile(L.T($"{boxes[i]} 盒  ·  {label}", $"Box {boxes[i]}  ·  {label}"));
        }).ToArray();
        return new Puzzle(
            L.T($"最后一块曲奇藏在其中一盒。恰好 {count} 张标签说真话，选出藏曲奇的盒子。", positive
                ? "The last cookie is in one box. Exactly two labels are true. Pick the box with the cookie."
                : "The last cookie is in one box. Only one label is true. Pick the box with the cookie."),
            L.T($"提到 {targets[0]} 盒的两张标签里，必定一真一假。", $"Of the two claims about box {targets[0]}, exactly one is true."),
            1, tiles, [answer], i => L.T($"假如藏在 {boxes[i]} 盒，就有 {Truths(i)} 张标签说真话。再推一次？",
                $"Box {boxes[i]} would make {Truths(i)} labels true. Check the count again."));
    }

    private static Puzzle CrossCheck(Random rng)
    {
        int start = rng.Next(10, 93);
        string shelf = ((char)('A' + rng.Next(26))).ToString();
        string Code(int index) => $"{shelf}{start + index}";
        int[] shuffled = Enumerable.Range(0, 8).ToArray();
        rng.Shuffle(shuffled);
        int[] missing = shuffled[..2];
        string filed = string.Join("  ", shuffled.Skip(2).Select(Code));
        string sorted = string.Join("  ", shuffled.Skip(2).Order().Select(Code));
        var tiles = Enumerable.Range(0, 8).Select(i => new PlayTile(Code(i))).ToArray();
        return new Puzzle(
            L.T($"请补齐 {Code(0)} 到 {Code(7)} 中缺的两份档案。\n已归档  {filed}",
                $"Find the two missing files from {Code(0)} through {Code(7)}.\nFiled  {filed}"),
            L.T("整理后的归档清单", "Filed in order") + " · " + sorted, 4, tiles, missing,
            i => L.T($"{Code(i)} 已经归档，核对一下其他编号吧。", $"{Code(i)} is already filed. Check another ID."));
    }

    private static Puzzle Storyboard(Random rng)
    {
        string[][] scripts = L.IsEnglish
            ? [
                ["Fold a paper boat", "Launch it", "It springs a leak", "It sinks"],
                ["Build a sandcastle", "A wave knocks it down", "Rebuild the tower", "Crown the new tower"],
                ["Find a shell", "Drill a tiny hole", "Thread the cord", "Wear the necklace"],
                ["Draw a postcard", "Mail the card", "A friend gets it", "They write back"],
                ["Mix the batter", "Bake the cake", "Ice the cake", "Slice the iced cake"],
                ["Light the lantern", "Blow out the flame", "Relight it", "Put it out again"],
                ["Crack an egg", "Beat the egg", "Fry an omelet", "Plate the omelet"],
                ["Plant a seed", "A sprout appears", "The bud opens", "Petals fall"]
            ]
            : [
                ["折好纸船", "放船入水", "船底漏水", "纸船沉没"],
                ["堆好沙堡", "海浪冲垮沙堡", "重建高塔", "给新塔戴皇冠"],
                ["捡起海螺", "给海螺打孔", "穿入细绳", "戴上海螺项链"],
                ["画好明信片", "寄出明信片", "朋友收到卡片", "朋友写回信"],
                ["搅拌面糊", "烤出蛋糕", "抹上奶油", "切开奶油蛋糕"],
                ["点亮提灯", "吹灭烛火", "重新点亮", "再次吹灭"],
                ["敲开鸡蛋", "搅拌蛋液", "煎成蛋饼", "蛋饼装盘"],
                ["种下种子", "嫩芽出土", "花苞绽放", "花瓣飘落"]
            ];
        var script = scripts[rng.Next(scripts.Length)];
        int[] order = [0, 1, 2, 3];
        rng.Shuffle(order);
        if (order.SequenceEqual([0, 1, 2, 3])) (order[0], order[3]) = (order[3], order[0]);
        var tiles = order.Select(i => new PlayTile(script[i])).ToArray();
        var solution = Enumerable.Range(0, 4).Select(i => Array.IndexOf(order, i)).ToArray();
        return new Puzzle(
            L.T("导演，镜头打乱啦！按故事发生的先后，依次选出四个镜头。", "The shots got mixed up! Pick all four in story order, director."),
            L.T($"开场是「{script[0]}」，结尾是「{script[^1]}」。", $"Open with “{script[0]}” and end with “{script[^1]}”."),
            2, tiles, solution, _ => L.T("咔！这段还早，前面少了镜头。", "Cut! We need an earlier shot first."), ordered: true);
    }

    internal static void Check(Action<bool, string> check)
    {
        string original = L.Language;
        try
        {
            foreach (string language in new[] { L.Chinese, L.English })
            {
                L.Initialize(language);
                foreach (string skin in new[] { "claude", "gpt", "grok", "glm", "minimax" })
                {
                    var rng = new Random(701);
                    var variants = new HashSet<string>();
                    var firstChoices = new HashSet<int>();
                    bool valid = true;
                    for (int round = 0; round < 100; round++)
                    {
                        var game = Create(skin, rng);
                        variants.Add(game.Prompt + string.Join("/", game.Tiles.Select(t => t.Text)));
                        var sequence = game.Solution.ToArray();
                        firstChoices.Add(sequence[0]);
                        bool ordered = skin == "minimax";
                        int wrong = ordered ? sequence[^1] : Enumerable.Range(0, game.Tiles.Count).First(i => !sequence.Contains(i));
                        game.Pick(-1);
                        game.Pick(game.Tiles.Count);
                        game.Pick(wrong);
                        valid &= !game.Won && game.Note.Length > 0 && game.Tiles.All(t => t.Enabled && !t.Selected) &&
                            game.Tiles.Select(t => t.Text).Distinct().Count() == game.Tiles.Count;
                        if (!ordered && round % 2 == 0) Array.Reverse(sequence);
                        foreach (int i in sequence)
                        {
                            valid &= !game.Won && game.Tiles[i].Enabled;
                            game.Pick(i);
                            game.Pick(i);
                            valid &= game.Tiles[i].Selected && !game.Tiles[i].Enabled;
                        }
                        game.Pick(wrong);
                        valid &= game.Won && game.Tiles.Count(t => t.Selected) == sequence.Length;
                    }
                    check(valid && variants.Count >= 6 && firstChoices.Count >= 3, $"play_puzzle_{skin}_{language}");
                }
            }
        }
        finally { L.Initialize(original); }
    }
}
