namespace DesktopPet.PetGrowth;

internal static partial class GrowthArt
{
    private static bool DrawSnack(string skin, string key, IconCanvas c)
    {
        void Blossom(double x, double y)
        {
            c.Dot(x - 4, y, 3.4, c.Gold); c.Dot(x + 4, y, 3.4, c.Gold);
            c.Dot(x, y - 4, 3.4, c.Gold); c.Dot(x, y + 4, 3.4, c.Gold);
            c.Dot(x, y, 2, c.Ink);
        }

        switch (key, skin)
        {
            // Rice and stardust soda already match the default bowl and fizzy cup.
            case ("meal", "gemini"):
                c.Path("M32 9 L39 22 55 25 44 37 46 52 32 45 18 52 20 37 9 25 25 22 Z", c.Gold);
                c.Dot(26, 31, 2.5, c.Ink); c.Dot(37, 29, 2.5, c.Ink); c.Dot(34, 38, 2.5, c.Ink);
                break;
            case ("meal", "claude"):
                c.Path("M10 29 L39 16 Q51 18 54 29 V49 H10 Z", c.Gold);
                c.Path("M11 37 H53 V42 H11 Z", c.White, 0);
                c.Path("M10 29 L39 16 Q51 18 54 29 V34 Q46 31 39 35 Q32 31 25 35 Q17 31 10 34 Z", c.White);
                c.Dot(38, 16, 6, c.Body, 2);
                break;
            case ("meal", "gpt"):
                c.Path("M9 45 Q32 40 55 45 Q53 53 32 53 Q11 53 9 45 Z", c.White);
                c.Path("M19 19 H45 L50 43 Q32 50 14 43 Z", c.Gold);
                c.Path("M19 19 C19 12 45 12 45 19 L46 26 Q41 24 40 30 C39 36 33 35 33 29 Q33 24 28 26 Q22 29 18 25 Z", c.Body);
                c.Path("M23 31 H26 L25 39 H22 Z", c.White, 0);
                break;
            case ("meal", "grok"):
                c.Path("M48 17 Q39 18 41 26 Q50 26 49 34 L54 36 A22 22 0 1 1 48 17 Z", c.Ink);
                c.Path("M18 25 L24 21 28 27 22 31 Z M31 36 L37 32 41 39 34 43 Z", c.Body, 0);
                c.Dot(22, 40, 3, c.Gold); c.Dot(33, 21, 3, c.Gold);
                break;
            case ("meal", "glm"):
                c.Path("M11 54 L47 18", null, 4);
                foreach (int x in new[] { 44, 32, 20 })
                {
                    int y = 60 - x;
                    c.Dot(x, y, 10, c.White, 2.6);
                    c.Dot(x - 3, y - 2, 1.8, c.Ink); c.Dot(x + 2, y + 1, 1.8, c.Ink);
                }
                break;
            case ("meal", "kimi"):
                c.Path("M10 42 Q10 16 32 16 Q54 16 54 42 L49 48 Q32 26 15 48 Z", c.Gold);
                c.Path("M20 21 Q32 10 44 21 L38 38 Q32 35 26 38 Z", c.Gold);
                break;
            case ("meal", "minimax"):
                c.Path("M12 29 Q6 19 17 18 Q17 9 27 12 Q33 5 39 13 Q51 10 49 21 Q58 20 53 29 Z", c.Gold);
                c.Path("M19 28 Q18 19 28 22 Q33 13 40 22 Q47 21 47 28 Z", c.White, 2);
                c.Path("M11 27 H53 L47 54 H17 Z", c.Body);
                c.Path("M19 29 H26 L27 52 H22 Z M38 29 H45 L42 52 H37 Z", c.White, 0);
                break;
            case ("meal", "qwen"):
                c.Path("M10 23 L32 12 54 23 V42 L32 53 10 42 Z", c.White);
                c.Path("M10 23 L32 12 54 23 32 35 Z", c.Body);
                c.Path("M32 35 V53", null, 2);
                Blossom(32, 23);
                break;

            case ("drink", "deepseek" or "claude" or "qwen"):
                c.Path("M23 18 C18 15 26 13 22 9 M34 18 C29 15 37 13 33 9", null, 2.3);
                c.Path("M44 28 C59 21 59 42 43 41", null, 3.5);
                c.Path("M10 26 Q11 48 29 48 Q47 48 48 26 Z", c.Body);
                c.Path("M10 26 C10 19 48 19 48 26 C48 33 10 33 10 26 Z", c.Gold);
                c.Path("M12 51 H47", null, 3);
                if (skin == "deepseek")
                    c.Path("M21 36 Q26 33 28 39 Q23 41 21 36 Z M31 42 Q29 35 36 35 Q37 40 31 42 Z", c.White, 0);
                else Blossom(29, 38);
                break;
            case ("drink", "glm" or "kimi"):
                c.Path("M22 17 Q17 14 22 9 M34 17 Q29 14 34 9", null);
                c.Path("M43 26 C59 22 59 44 43 42", null, 4);
                c.Path("M12 22 H44 V46 Q44 52 38 52 H18 Q12 52 12 46 Z", c.Body);
                c.Path("M14 24 H42 V29 Q34 26 28 29 Q21 32 14 29 Z", c.White, 0);
                if (skin == "kimi")
                    c.Path("M30 33 A8 8 0 1 0 36 43 A7 7 0 0 1 30 33 Z", c.Gold, 0);
                else
                {
                    c.Dot(22, 39, 2.8, c.Ink); c.Dot(29, 44, 2.8, c.Ink); c.Dot(34, 36, 2.8, c.Ink);
                }
                break;
            case ("drink", "gpt"):
                c.Path("M32 39 V52 M21 53 H43", null, 3.5);
                c.Path("M14 14 H50 Q49 40 32 40 Q15 40 14 14 Z", c.White);
                c.Path("M17 21 Q24 17 32 21 Q40 25 47 21 Q44 38 32 38 Q20 38 17 21 Z", c.Body, 0);
                c.Path("M32 22 L38 29 32 36 26 29 Z", c.Gold, 1.8);
                break;
            case ("drink", "grok" or "minimax"):
                c.Path("M22 25 L19 10 H10", null, 3);
                c.Path("M14 21 H48 L43 54 H19 Z", c.White);
                c.Path("M18 31 Q24 27 31 31 Q38 35 44 30 L41 52 H21 Z", skin == "grok" ? c.Body : c.Gold, 0);
                c.Dot(27, 44, 3, c.White); c.Dot(35, 38, 2, c.White);
                if (skin == "grok")
                {
                    c.Path("M36 23 Q44 17 44 9 Q45 17 50 21", null, 2.4);
                    c.Dot(36, 24, 6, c.Body, 2.3); c.Dot(49, 24, 6, c.Body, 2.3);
                }
                else
                {
                    c.Dot(44, 20, 10, c.Gold, 2.5);
                    c.Path("M44 10 V30 M34 20 H54", null, 1.8);
                }
                break;
            default: return false;
        }
        return true;
    }
}
