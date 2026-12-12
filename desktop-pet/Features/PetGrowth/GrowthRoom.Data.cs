using System;

namespace DesktopPet.PetGrowth;

internal enum VisitKind { Tea, Play, Share }

internal sealed partial record GrowthProfile
{
    public bool RoomNight { get; init; }
    public GuestBook RoomVisits { get; init; } = GuestBook.Empty;

    internal int TotalVisits => checked((int)RoomVisits.Total);
    internal int VisitCount(string guest) => checked((int)(RoomVisits.For(guest)?.Total ?? 0));
    internal int VisitCount(string guest, VisitKind kind) => RoomVisits.For(guest)?.Count(kind) ?? 0;

    internal void CheckVisit(string guest, VisitKind kind)
    {
        if (guest == SkinId || RoomVisits.For(SkinId) == null || RoomVisits.For(guest) == null || !Enum.IsDefined(kind))
            throw new InvalidOperationException(L.T("请选择另一位角色和有效的互动。", "Choose a different pet and a valid activity."));
    }

    internal bool ValidRoom() => RoomVisits != null && RoomVisits.Valid &&
        (RoomVisits.For(SkinId) is { } self ? self.Total == 0 : RoomVisits.Total == 0 && !RoomNight);
}

// Only the host keeps a tally. Immutable, named fields preserve snapshot equality
// after a reload, independent of language, display order or selectable skins.
internal sealed record GuestVisits(int Tea, int Play, int Share)
{
    internal long Total => (long)Tea + Play + Share;
    internal bool Valid => Tea >= 0 && Play >= 0 && Share >= 0;
    internal int Count(VisitKind kind) => kind switch
    {
        VisitKind.Tea => Tea, VisitKind.Play => Play, VisitKind.Share => Share,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
}

internal sealed record GuestBook(GuestVisits DeepSeek, GuestVisits Gemini, GuestVisits Claude, GuestVisits GPT,
    GuestVisits Grok, GuestVisits GLM, GuestVisits Kimi, GuestVisits MiniMax, GuestVisits Qwen)
{
    private static readonly GuestVisits None = new(0, 0, 0);
    internal static readonly GuestBook Empty = new(None, None, None, None, None, None, None, None, None);
    internal long Total => DeepSeek.Total + Gemini.Total + Claude.Total + GPT.Total + Grok.Total +
        GLM.Total + Kimi.Total + MiniMax.Total + Qwen.Total;
    internal bool Valid => DeepSeek.Valid && Gemini.Valid && Claude.Valid && GPT.Valid && Grok.Valid &&
        GLM.Valid && Kimi.Valid && MiniMax.Valid && Qwen.Valid && Total <= int.MaxValue;

    internal GuestVisits? For(string guest) => guest switch
    {
        "deepseek" => DeepSeek, "gemini" => Gemini, "claude" => Claude, "gpt" => GPT, "grok" => Grok,
        "glm" => GLM, "kimi" => Kimi, "minimax" => MiniMax, "qwen" => Qwen, _ => null
    };

    internal GuestBook Record(string guest, VisitKind kind)
    {
        if (Total >= int.MaxValue)
            throw new InvalidOperationException(L.T("来访记录已满。", "This guest book is full."));
        var prior = For(guest) ?? throw new ArgumentOutOfRangeException(nameof(guest));
        var next = kind switch
        {
            VisitKind.Tea => prior with { Tea = prior.Tea + 1 },
            VisitKind.Play => prior with { Play = prior.Play + 1 },
            VisitKind.Share => prior with { Share = prior.Share + 1 },
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        return guest switch
        {
            "deepseek" => this with { DeepSeek = next }, "gemini" => this with { Gemini = next },
            "claude" => this with { Claude = next }, "gpt" => this with { GPT = next },
            "grok" => this with { Grok = next }, "glm" => this with { GLM = next },
            "kimi" => this with { Kimi = next }, "minimax" => this with { MiniMax = next },
            "qwen" => this with { Qwen = next }, _ => throw new ArgumentOutOfRangeException(nameof(guest))
        };
    }
}
