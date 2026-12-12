using System;
using System.Collections.Generic;
using System.Linq;

namespace DesktopPet.PetGrowth;

// Each board owns one short-lived puzzle. No timers, profile edits or rewards.
internal static class GrowthBoards
{
    internal static PetRound Create(string skin, Random rng) => skin switch
    {
        "deepseek" => new Rice(rng),
        "gemini" => new Stars(rng),
        "kimi" => new Pairs(rng),
        "qwen" => new Five(rng),
        _ => throw new ArgumentOutOfRangeException(nameof(skin))
    };

    private static int[] Order(Random rng, int count)
    {
        var indices = Enumerable.Range(0, count).ToArray();
        rng.Shuffle(indices);
        return indices;
    }

    private sealed class Rice : PetRound
    {
        private readonly int[] _portions;
        private readonly int _target;
        private readonly HashSet<int> _basket = new();
        private int Total => _basket.Sum(i => _portions[i]);
        internal override int Columns => 3;
        internal override IReadOnlyList<int> Solution { get; }

        internal Rice(Random rng)
        {
            _portions = Order(rng, 12).Take(9).Select(i => i + 1).ToArray();
            Solution = Order(rng, 9)[..3];
            _target = Solution.Sum(i => _portions[i]);
        }

        internal override string Prompt => L.T(
            $"选 3 份饭团凑满 {_target} 个。再点一次放回。\n已选 {_basket.Count}/3 份，共 {Total} 个。",
            $"Pick 3 plates totaling {_target} rice balls. Tap again to return a plate.\n{_basket.Count}/3 plates · Total {Total}");
        internal override string Hint => L.T(
            $"本鲸先挑 {_portions[Solution[0]]} 和 {_portions[Solution[1]]}，还差几个？",
            $"I'd start with {_portions[Solution[0]]} and {_portions[Solution[1]]}. How many more do we need?");
        internal override IReadOnlyList<PlayTile> Tiles => _portions.Select((n, i) =>
            new PlayTile(n.ToString(), !Won, _basket.Contains(i),
                L.T($"第 {i + 1} 盘，{n} 个饭团", $"Plate {i + 1}, {n} rice balls"), "toy")).ToArray();

        internal override void Pick(int index)
        {
            if (Won || (uint)index >= _portions.Length) return;
            Note = "";
            if (_basket.Remove(index)) return;
            if (_basket.Count == 3)
            {
                Note = L.T("两只鳍拿不下啦，先放回一盘吧！", "My flippers are full! Put a plate back first.");
                return;
            }
            _basket.Add(index);
            if (_basket.Count != 3) return;
            // Accept every correct combination, including ones we didn't use to set the target.
            int difference = Total - _target;
            Won = difference == 0;
            if (!Won) Note = difference > 0
                ? L.T($"多了 {difference} 个，换一盘吧。", $"{difference} too many. Swap a plate.")
                : L.T($"还差 {-difference} 个，再挑挑！", $"We need {-difference} more. Swap a plate!");
        }
    }

    private sealed class Stars : PetRound
    {
        private const int Side = 4;
        private readonly int[] _path = new int[6];
        private int _lit;
        internal override int Columns => Side;
        internal override IReadOnlyList<int> Solution => _path;

        internal Stars(Random rng)
        {
            _path[0] = rng.Next(Side * Side);
            // Backtrack at dead ends so no step crosses an edge or revisits a star.
            bool Trace(int n)
            {
                if (n == _path.Length) return true;
                int last = _path[n - 1];
                foreach (int direction in Order(rng, 4))
                {
                    int next = last + (direction switch { 0 => -Side, 1 => 1, 2 => Side, _ => -1 });
                    if ((uint)next >= Side * Side || Math.Abs(next % Side - last % Side) > 1 ||
                        Array.IndexOf(_path, next, 0, n) >= 0) continue;
                    _path[n] = next;
                    if (Trace(n + 1)) return true;
                }
                return false;
            }
            if (!Trace(1)) throw new InvalidOperationException();
        }

        private string Route => string.Join("  ", _path.Zip(_path.Skip(1), (a, b) =>
            (b - a) switch { 1 => "→", -1 => "←", Side => "↓", _ => "↑" }));
        internal override string Prompt => L.T(
            $"从 {_path[0] + 1} 号星开始，每个箭头走一格。\n{Route}　已点亮 {_lit}/{_path.Length}",
            $"Start at star {_path[0] + 1}. Move one square per arrow.\n{Route}   {_lit}/{_path.Length} lit");
        internal override string Hint => Won ? "" : L.T(
            $"下一颗是 {_path[_lit] + 1} 号星，猫耳朵指向那里！",
            $"My ears point to star {_path[_lit] + 1} next!");
        internal override IReadOnlyList<PlayTile> Tiles => Enumerable.Range(0, Side * Side).Select(i =>
        {
            int step = Array.IndexOf(_path, i, 0, _lit);
            string star = step < 0 ? "☆" : step + 1 == _lit ? "★" : "✦";
            return new PlayTile(star + (i + 1), !Won && step < 0, step >= 0,
                L.T($"星星 {i + 1}，第 {i / Side + 1} 行第 {i % Side + 1} 列",
                    $"Star {i + 1}, row {i / Side + 1}, column {i % Side + 1}"));
        }).ToArray();

        internal override void Pick(int index)
        {
            if (Won || (uint)index >= Side * Side || Array.IndexOf(_path, index, 0, _lit) >= 0) return;
            if (index != _path[_lit])
            {
                Note = _lit == 0
                    ? L.T($"先找 {_path[0] + 1} 号星。", $"Find star {_path[0] + 1} first.")
                    : L.T($"从 {_path[_lit - 1] + 1} 号星看第 {_lit} 个箭头。", $"From star {_path[_lit - 1] + 1}, follow arrow {_lit}.");
                return;
            }
            _lit++;
            Won = _lit == _path.Length;
            Note = "";
        }
    }

    private sealed class Pairs : PetRound
    {
        private readonly (string Icon, string Name)[] _faces =
        [
            ("toy", L.T("月兔", "Hare")), ("wish2", L.T("夜灯", "Lamp")),
            ("tool", L.T("书页", "Book")), ("drink", L.T("牛奶", "Milk"))
        ];
        private readonly int[] _deck;
        private readonly HashSet<int> _matched = new();
        private int _first = -1, _second = -1;
        internal override int Columns => 4;
        internal override IReadOnlyList<int> Solution { get; }

        internal Pairs(Random rng)
        {
            _deck = Order(rng, _faces.Length * 2).Select(i => i / 2).ToArray();
            Solution = Enumerable.Range(0, _deck.Length).OrderBy(i => _deck[i]).ToArray();
        }

        internal override string Prompt => L.T(
            $"翻开相同的两张牌，帮月兔收好书桌。已找到 {_matched.Count / 2}/{_faces.Length} 对。",
            $"Match two cards at a time to tidy the moon rabbit's desk. {_matched.Count / 2}/{_faces.Length} pairs.");
        internal override string Hint
        {
            get
            {
                if (Won) return "";
                int index = _first < 0 ? Solution.First(i => !_matched.Contains(i)) : _first;
                int mate = Array.FindIndex(_deck, value => value == _deck[index]);
                if (mate == index) mate = Array.LastIndexOf(_deck, _deck[index]);
                return L.T($"第 {index + 1} 和第 {mate + 1} 张藏着同样的东西。",
                    $"Cards {index + 1} and {mate + 1} hide the same thing.");
            }
        }
        internal override IReadOnlyList<PlayTile> Tiles => _deck.Select((value, i) =>
        {
            bool faceUp = _matched.Contains(i) || i == _first || i == _second;
            var (icon, name) = _faces[value];
            string position = L.T($"第 {i + 1} 张", $"Card {i + 1}");
            return faceUp
                ? new PlayTile(name, !Won && !_matched.Contains(i) && _second >= 0, true, position + " · " + name, icon)
                : new PlayTile((i + 1).ToString(), Label: position, Icon: "card7");
        }).ToArray();

        internal override void Pick(int index)
        {
            if (Won || (uint)index >= _deck.Length || _matched.Contains(index)) return;
            // Leave a mismatch visible until the next pick. Either open card
            // can also serve as the start of a new pair, without a timer.
            if (_first < 0 || _second >= 0)
            {
                _first = index;
                _second = -1;
                Note = "";
            }
            else if (index == _first) return;
            else if (_deck[index] != _deck[_first])
            {
                _second = index;
                Note = L.T("记住这两张的位置，再选一张。", "Remember those two spots and pick again.");
            }
            else
            {
                _matched.Add(index);
                _matched.Add(_first);
                _first = -1;
                Won = _matched.Count == _deck.Length;
                Note = Won ? "" : L.T("这一对可以收好了！", "That's a pair!");
            }
        }
    }

    private sealed class Five : PetRound
    {
        private const int Side = 5;
        private const char Black = '●', White = '○', Empty = '·';
        private static readonly int[][] Lines = Enumerable.Range(0, 2 * Side + 2)
            .Select(line => Enumerable.Range(0, Side).Select(t =>
                line < Side ? line * Side + t : line < 2 * Side ? line - Side + t * Side :
                line == 2 * Side ? t * (Side + 1) : (t + 1) * (Side - 1)).ToArray()).ToArray();
        private readonly char[] _board = new char[Side * Side];
        private readonly int _line;
        private int _miss = -1;
        internal override int Columns => Side;
        internal override IReadOnlyList<int> Solution { get; }

        internal Five(Random rng)
        {
            _line = rng.Next(Lines.Length);
            int gap = Lines[_line][rng.Next(Side)];
            Solution = new[] { gap };
            for (int attempt = 0; ; attempt++)
            {
                Array.Fill(_board, Empty);
                foreach (int i in Lines[_line]) if (i != gap) _board[i] = Black;
                int extras = attempt < 16 ? rng.Next(2, 5) : 0;
                int[] rest = Order(rng, _board.Length).Where(i => !Lines[_line].Contains(i)).ToArray();
                for (int i = 0; i < Side - 1 + extras * 2; i++) _board[rest[i]] = i < extras ? Black : White;
                // Equal stone counts, no pre-existing wins, a unique winning
                // line. Four black and four white always work as a fallback.
                if (Lines.Any(line => line.All(i => _board[i] == White) || line.All(i => _board[i] == Black))) continue;
                if (Lines.Count(line => line.Count(i => _board[i] == Black) == 4 && line.Any(i => _board[i] == Empty)) == 1) break;
            }
        }

        internal override string Prompt => L.T("执黑 ●，点空位落一子，连成五子。", "You play black ●. Place one stone to make five in a row.");
        internal override string Hint => _line < Side ? L.T($"看第 {_line + 1} 行。", $"Look at row {_line + 1}.")
            : _line < 2 * Side ? L.T($"看第 {_line - Side + 1} 列。", $"Look at column {_line - Side + 1}.")
            : L.T("从棋盘的角上看斜线。", "Trace a diagonal from a corner.");
        internal override IReadOnlyList<PlayTile> Tiles => _board.Select((stone, i) => new PlayTile(
            i == _miss ? "×" : stone.ToString(), !Won && stone == Empty, Won && Lines[_line].Contains(i),
            L.T($"第 {i / Side + 1} 行第 {i % Side + 1} 列", $"Row {i / Side + 1}, column {i % Side + 1}") +
            " · " + (stone == Black ? L.T("黑棋", "Black") : stone == White ? L.T("白棋", "White") : L.T("空位", "Empty")))).ToArray();

        internal override void Pick(int index)
        {
            if (Won || (uint)index >= _board.Length || _board[index] != Empty) return;
            if (index == Solution[0])
            {
                _board[index] = Black;
                _miss = -1;
                Won = true;
                Note = "";
            }
            else
            {
                _miss = index;
                Note = L.T("这一步没连成五子，换个空位试试。", "That spot won't make five. Try another.");
            }
        }
    }

    internal static void Check(Action<bool, string> check)
    {
        var rng = new Random(761);
        foreach (string skin in new[] { "deepseek", "gemini", "kimi", "qwen" })
        {
            bool playable = true, stable = true, recoverable = true, rules = true;
            var distinct = new HashSet<string>();
            for (int trial = 0; trial < 64; trial++)
            {
                int seed = rng.Next();
                var game = Create(skin, new Random(seed));
                var plan = game.Solution;
                distinct.Add(string.Join(",", plan));
                var initial = game.Tiles;
                rules &= plan.Distinct().Count() == plan.Count && initial.SequenceEqual(Create(skin, new Random(seed)).Tiles);
                if (skin == "gemini")
                    rules &= plan.Zip(plan.Skip(1), (a, b) => Math.Abs(a / 4 - b / 4) + Math.Abs(a % 4 - b % 4)).All(d => d == 1);
                if (skin == "kimi") rules &= initial.All(t => !t.Selected && t.Icon == "card7");
                if (skin == "qwen")
                {
                    int black = initial.Count(t => t.Text == "●");
                    rules &= black == initial.Count(t => t.Text == "○") && initial[plan[0]].Text == "·";
                }
                game.Pick(-1);
                game.Pick(game.Tiles.Count);
                int wrong = Enumerable.Range(0, initial.Count).First(i => initial[i].Enabled &&
                    (skin == "kimi" ? i == plan[2] : !plan.Contains(i)));
                if (skin == "kimi") game.Pick(plan[0]);
                game.Pick(wrong);
                if (skin == "deepseek") game.Pick(wrong);
                if (skin == "kimi") rules &= game.Tiles[wrong].Icon != game.Tiles[plan[0]].Icon;
                recoverable &= !game.Won && game.Hint.Length > 0;
                for (int n = 0; n < plan.Count; n++)
                {
                    playable &= !game.Won && game.Tiles[plan[n]].Enabled;
                    game.Pick(plan[n]);
                }
                playable &= game.Won;
                var finished = game.Tiles;
                if (skin == "deepseek")
                {
                    // Distinct plate sizes make swapping just one plate a guaranteed miss.
                    var other = Create(skin, new Random(seed));
                    other.Pick(plan[0]); other.Pick(plan[1]); other.Pick(wrong);
                    rules &= !other.Won && other.Note.Length > 0;
                    other.Pick(wrong); other.Pick(plan[2]);
                    rules &= other.Won;
                }
                if (skin == "kimi") rules &= finished.GroupBy(t => t.Icon).Count(g => g.Count() == 2) == 4;
                if (skin == "qwen") rules &= finished.Count(t => t.Selected && t.Text == "●") == 5;
                game.Pick(wrong);
                stable &= game.Won && finished.SequenceEqual(game.Tiles) && finished.All(t => !t.Enabled);
            }
            check(rules, "boards_rules_and_restart_" + skin);
            check(playable && recoverable && distinct.Count > 5, "boards_solve_after_miss_" + skin);
            check(stable, "boards_finished_immutable_" + skin);
        }
    }
}
