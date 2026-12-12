using System;
using System.Collections.Generic;

namespace DesktopPet.PetGrowth;

internal sealed record PlayTile(string Text, bool Enabled = true, bool Selected = false,
    string? Label = null, string? Icon = null);

// Games only know the puzzle, never the wallet, clock or active desktop pet.
internal abstract class PetRound
{
    internal abstract string Prompt { get; }
    internal abstract string Hint { get; }
    internal abstract int Columns { get; }
    internal abstract IReadOnlyList<PlayTile> Tiles { get; }
    internal abstract void Pick(int index);
    internal abstract IReadOnlyList<int> Solution { get; }
    internal bool Won { get; set; }
    internal string Note { get; set; } = "";
}

internal sealed record PlayIdentity(string Game, string Icon, string WinLine, string First, string Second,
    string Ornament, string Title)
{
    internal static PlayIdentity For(string id) => id switch
    {
        "deepseek" => new(L.T("饭团配配看", "Rice ball sums"), "toy",
            L.T("刚刚好！剩下的锅巴归你。", "A perfect serving! You get the crispy rice."),
            L.T("饭搭子", "Lunch buddy"), L.T("小鱼片", "Little fin"),
            L.T("鲸尾便当", "Whale lunch box"), L.T("捷径发明家", "Shortcut inventor")),
        "gemini" => new(L.T("猫耳星路", "Star trails"), "tool",
            L.T("连起来了！从这里看像一对猫耳朵。", "They connect! From here they look like cat ears."),
            L.T("观星搭子", "Stargazer"), L.T("小行星", "Little star"),
            L.T("双星仪", "Twin star mobile"), L.T("星图绘师", "Star cartographer")),
        "claude" => new(L.T("校样里的小错", "Proofreader’s eye"), "tool",
            L.T("这一笔改得漂亮，可以付印了。", "A lovely correction. Ready for print!"),
            L.T("共读人", "Fellow reader"), L.T("小编辑", "Editor"),
            L.T("橙花书架", "Blossom bookcase"), L.T("首席校勘师", "Chief proofreader")),
        "gpt" => new(L.T("白龙鉴宝室", "Dragon’s appraisal"), "tool",
            L.T("眼光倒是不错，本龙把这把钥匙交给你了。", "You have a fine eye. I entrust this key to you."),
            L.T("掌钥人", "Key keeper"), L.T("小财迷", "Treasure hunter"),
            L.T("紫晶展台", "Amethyst stand"), L.T("王室鉴宝师", "Royal appraiser")),
        "grok" => new(L.T("曲奇侦探社", "Cookie detective"), "toy",
            L.T("破案了！至于最后一块曲奇嘛……咳。", "Case closed! As for that last cookie… ahem."),
            L.T("小侦探", "Detective"), L.T("共犯", "Accomplice"),
            L.T("线索板", "Clue board"), L.T("反转侦探", "Master sleuth")),
        "glm" => new(L.T("清单核验室", "Checklist audit"), "tool",
            L.T("核验通过。今天这枚章，由你来盖。", "All checks passed. You get to stamp this one."),
            L.T("核对官", "Reviewer"), L.T("老搭档", "Partner"),
            L.T("彩签档案架", "Tabbed files"), L.T("档案总管", "Head archivist")),
        "kimi" => new(L.T("月下寻对", "Moonlit pairs"), "toy",
            L.T("都找到了。刚好能夹在书的左右两页。", "All paired up, one for each facing page."),
            L.T("书友", "Book buddy"), L.T("小月亮", "Moonbeam"),
            L.T("月牙书灯", "Crescent lamp"), L.T("长夜领读人", "Midnight storyteller")),
        "minimax" => new(L.T("分镜放映室", "Storyboard studio"), "tool",
            L.T("咔！这条过了，片尾给你留个大特写。", "Cut! That’s a wrap. You get the closing shot."),
            L.T("导演", "Director"), L.T("制片人", "Producer"),
            L.T("迷你放映机", "Little projector"), L.T("金帧导演", "Golden frame director")),
        "qwen" => new(L.T("一手成五", "Five in one move"), "tool",
            L.T("这一手落得妙，茶还没凉呢。", "A fine move, and the tea is still warm."),
            L.T("棋友", "Fellow player"), L.T("小先生", "Teacher"),
            L.T("听雨棋台", "Rainy day board"), L.T("弈林妙手", "Board master")),
        _ => new(L.T("饭团配配看", "Rice ball sums"), "toy", L.T("答对了！", "You did it!"),
            L.T("朋友", "Friend"), L.T("搭档", "Partner"), L.T("小盆栽", "Plant"), L.T("专长大师", "Expert"))
    };

    internal static string Address(GrowthProfile p, string text)
    {
        if (p.AddressChoice == 0 || !GrowthPlayRules.CanAddress(p) || text.Length == 0) return text;
        var theme = For(p.SkinId);
        return (p.AddressChoice == 1 ? theme.First : theme.Second) + L.T("，", ", ") + text;
    }
}

// There is one in-memory round per character, shared by the panel and the
// settings page. A completed round cannot settle twice across the two views.
internal sealed class GrowthGame
{
    internal string Skin { get; }
    internal int Seed { get; }
    internal bool Trial { get; }
    internal PetRound Round { get; }
    internal bool HintOpen { get; set; }
    internal bool CanRestart => Trial || !Round.Won;
    internal int Revision { get; set; }
    internal string Result { get; set; } = "";

    internal GrowthGame(string skin, bool trial, int seed)
    {
        Skin = skin;
        Seed = seed;
        Trial = trial;
        var rng = new Random(seed);
        Round = skin switch
        {
            "claude" or "gpt" or "grok" or "glm" or "minimax" => GrowthPuzzles.Create(skin, rng),
            "gemini" or "kimi" or "qwen" => GrowthBoards.Create(skin, rng),
            _ => GrowthBoards.Create("deepseek", rng)
        };
    }
}

internal sealed partial class GrowthModule
{
    private readonly Dictionary<string, GrowthGame> _games = new(StringComparer.Ordinal);

    internal GrowthGame GameFor(GrowthProfile p)
    {
        bool trial = !GrowthPlayRules.CanPlay(p);
        if (_games.TryGetValue(p.SkinId, out var game) && game.Trial == trial) return game;
        return _games[p.SkinId] = new GrowthGame(p.SkinId, trial, trial ? 42 : Random.Shared.Next());
    }

    internal void RestartGame(GrowthGame game, bool next)
    {
        if (!Enabled || !_games.TryGetValue(game.Skin, out var current) || game != current) return;
        if (next ? game.Trial : !game.CanRestart) return;
        int seed = next && !game.Trial ? Random.Shared.Next() : game.Seed;
        _games[game.Skin] = new GrowthGame(game.Skin, game.Trial, seed);
        RefreshViews();
    }

    internal void ToggleHint(GrowthGame game)
    {
        if (!Enabled || game.Round.Won || _games.GetValueOrDefault(game.Skin) != game) return;
        game.HintOpen = !game.HintOpen;
        game.Revision++;
        RefreshViews();
    }

    internal void PlayTile(GrowthGame game, int index)
    {
        if (_disposed || !Enabled || _games.GetValueOrDefault(game.Skin) != game) return;
        var round = game.Round;
        if (round.Won || index < 0 || index >= round.Tiles.Count || !round.Tiles[index].Enabled) return;
        Activity();
        var p = Profile(game.Skin);
        if (p == null || game != GameFor(p)) { RefreshViews(); return; }
        round.Pick(index);
        game.Revision++;
        if (round.Won)
        {
            game.HintOpen = false;
            if (game.Trial) game.Result = L.T("试玩完成 · ", "Practice complete · ") +
                PlayIdentity.Address(p, PlayIdentity.For(game.Skin).WinLine);
            else if (CommitAction(game.Skin, GrowthAction.WinGame))
            {
                double gain = _session!.Profile(game.Skin).Fun - p.Fun;
                game.Result = gain <= 0 ? L.T("已通关 · 乐趣已满", "Solved · Fun is full") :
                    L.T("已通关 · 乐趣 +", "Solved · Fun +") + (gain < 1 ? "<1" : Math.Round(gain).ToString());
            }
            else game.Result = L.T("本局未能保存", "Could not save this round");
        }
        RefreshViews();
    }
}
