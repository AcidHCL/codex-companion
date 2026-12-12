namespace DesktopPet.PetGrowth;

internal static partial class GrowthArt
{
    private static void DrawOrnament(string skin, IconCanvas c)
    {
        switch (skin)
        {
            case "deepseek":
                c.Path("M26 33 Q27 26 19 24 Q10 21 9 9 Q24 8 30 19 Q36 8 51 9 Q50 22 40 24 Q33 26 34 33 Z", c.Body);
                c.Path("M13 12 Q21 12 25 19 Q19 15 14 16 Z", c.White, 0);
                c.Path("M9 35 Q9 26 18 27 Q22 20 31 26 Q39 21 43 29 Q54 26 55 35 Z", c.White);
                c.Dot(43, 31, 6, c.Gold, 2);
                c.Path("M8 34 H56 L53 50 Q52 55 46 55 H18 Q12 55 11 50 Z", c.Body);
                c.Path("M12 43 Q17 48 24 43 Q30 38 38 43 Q45 48 52 43 L51 49 Q50 53 45 53 H19 Q14 53 13 49 Z", c.Paper, 0);
                c.Path("M27 34 H37 V40 Q32 44 27 40 Z", c.Gold, 2);
                break;
            case "gemini":
                c.Path("M32 18 V50 M11 20 Q31 5 53 18", null, 4);
                c.Path("M17 17 V27 M47 15 V22", null, 2);
                c.Dot(32, 13, 5, c.Body, 2.5);
                c.Path("M17 22 Q19 32 28 34 Q19 36 17 46 Q15 36 6 34 Q15 32 17 22 Z", c.Gold);
                c.Path("M47 18 Q49 27 57 29 Q49 31 47 40 Q45 31 37 29 Q45 27 47 18 Z", c.Paper);
                c.Path("M14 55 Q16 48 24 48 H40 Q48 48 50 55 Z", c.Body);
                c.Dot(32, 49, 3.7, c.Gold, 2);
                break;
            case "claude":
                c.Path("M9 49 V18 Q9 15 12 15 H21 V49 Z", c.Body);
                c.Path("M21 49 V23 H31 V49 Z", c.Gold);
                c.Path("M12 23 H18 M12 28 H18 M24 41 H28", null, 2.3);
                c.Path("M44 39 V23 M44 35 Q44 27 55 27 Q55 35 44 35 Z", c.Body, 2.2);
                c.Path("M38 13 C38 4 50 4 50 13 C59 12 59 24 50 23 C50 32 38 32 38 23 C29 24 29 12 38 13 Z", c.Body, 2.2);
                c.Dot(44, 18, 4.2, c.Gold, 1.8);
                c.Path("M35 36 H53 L51 49 H37 Z", c.White);
                c.Path("M7 48 H57 V55 H7 Z", c.Body);
                break;
            case "gpt":
                c.Path("M13 24 L32 7 51 24 41 44 H23 Z", c.Body);
                c.Path("M13 24 L26 21 32 7 38 21 51 24 M26 21 L32 44 38 21 Z", null, 2);
                c.Path("M19 21 L28 12 25 19 Z M28 23 L32 34 36 23 Z", c.White, 0);
                c.Path("M12 34 L24 41 32 35 40 41 52 34 47 49 H17 Z", c.Gold);
                c.Path("M16 48 H48 L54 55 H10 Z", c.Paper);
                c.Dot(32, 43, 3.4, c.Body, 1.8);
                break;
            case "grok":
                c.Path("M19 44 L14 55 M36 44 L39 55", null, 5);
                c.Path("M10 10 H54 Q57 10 57 13 V43 Q57 46 54 46 H10 Q7 46 7 43 V13 Q7 10 10 10 Z", c.Paper);
                c.Path("M12 19 L26 15 30 33 16 37 Z M38 14 L52 18 49 32 35 28 Z", c.White, 2);
                c.Path("M21 20 L43 21 29 38 21 20", null, 2.2);
                c.Dot(21, 20, 3.5, c.Body, 1.6);
                c.Dot(43, 21, 3.5, c.Gold, 1.6);
                c.Dot(29, 38, 3.5, c.Body, 1.6);
                c.Path("M46 45 L56 54", null, 6);
                c.Dot(42, 40, 10, c.White, 3);
                c.Path("M38 40 Q38 36 42 36", null, 2.3);
                break;
            case "glm":
                c.Path("M11 44 V14 H23 L27 19 H53 V44 Z", c.Gold);
                c.Path("M11 44 V26 H25 L29 21 H40 L44 26 H53 V44 Z", c.White);
                c.Path("M29 24 H40 L43 28 H25 Z", c.Body, 0);
                c.Path("M11 44 V33 H38 L42 28 H53 V44 Z", c.Paper);
                c.Path("M8 32 H15 L20 39 H44 L49 32 H56 V53 Q56 55 53 55 H11 Q8 55 8 53 Z", c.Body);
                c.Path("M24 44 H40 V50 H24 Z", c.White, 2);
                break;
            case "kimi":
                c.Path("M32 36 V48", null, 5);
                c.Path("M36 7 A17 17 0 1 0 48 32 A16 16 0 0 1 36 7 Z", c.Gold);
                c.Path("M46 10 L49 17 56 20 49 23 46 30 43 23 36 20 43 17 Z", c.Body, 2);
                c.Path("M7 44 H57 V55 Q44 52 32 57 Q20 52 7 55 Z", c.Body);
                c.Path("M10 39 Q21 37 32 44 Q43 37 54 39 V50 Q43 48 32 54 Q21 48 10 50 Z", c.White, 2.3);
                c.Path("M32 44 V54 M17 45 L24 46 M40 46 L47 45", null, 2);
                break;
            case "minimax":
                c.Path("M28 41 V51 M14 55 H42", null, 5);
                c.Path("M39 32 L56 25 V45 L39 38 Z", c.Gold);
                c.Path("M14 24 H40 Q44 24 44 28 V42 Q44 46 40 46 H14 Q10 46 10 42 V28 Q10 24 14 24 Z", c.Body);
                c.Dot(17, 19, 10, c.Paper, 2.6);
                c.Dot(38, 17, 10, c.Paper, 2.6);
                c.Dot(17, 19, 3.7, c.Ink);
                c.Dot(38, 17, 3.7, c.Ink);
                c.Path("M24 30 V41 L34 35 Z", c.White, 1.7);
                break;
            case "qwen":
                c.Path("M13 46 H21 V55 H13 Z M43 46 H51 V55 H43 Z", c.Body);
                c.Path("M7 40 H57 V49 H7 Z", c.Body);
                c.Path("M15 19 H49 L57 40 H7 Z", c.Gold);
                c.Path("M24 19 L20 40 M40 19 L44 40 M13 26 H51 M10 33 H54", null, 1.7);
                c.Dot(23, 26, 5, c.Ink);
                c.Dot(42, 33, 5, c.White, 2);
                c.Path("M19 7 L16 12 M49 7 L46 12", null, 3);
                c.Path("M32 6 Q43 18 32 19 Q21 18 32 6 Z", c.Body, 2);
                break;
            default:
                c.Path("M32 42 V22 M32 32 Q9 32 9 12 Q30 12 32 32 Z M32 28 Q32 8 53 8 Q53 28 32 28 Z", c.Body);
                c.Path("M14 36 H50 L45 55 H19 Z", c.Gold);
                break;
        }
    }
}
