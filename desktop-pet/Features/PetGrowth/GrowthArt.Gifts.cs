namespace DesktopPet.PetGrowth;

internal static partial class GrowthArt
{
    private static bool DrawGift(string skin, int wish, IconCanvas c)
    {
        void Stand() => c.Path("M20 46 H44 L49 53 H15 Z", c.Body);
        void Screen() => c.Path("M10 13 H54 V43 H10 Z", c.White);
        void Cookie(double x, double y, double r)
        {
            c.Dot(x, y, r, c.Gold, 2.4);
            c.Dot(x - r * .4, y - r * .25, r * .17, c.Ink);
            c.Dot(x + r * .35, y - r * .35, r * .17, c.Ink);
            c.Dot(x, y + r * .4, r * .17, c.Ink);
        }

        switch (skin, wish)
        {
            case ("deepseek", 2): // Rice cooker
                c.Path("M23 18 V12 H41 V18 M9 30 H55", null, 4);
                c.Path("M13 25 H51 V43 Q51 52 42 52 H22 Q13 52 13 43 Z", c.Body);
                c.Path("M11 26 Q11 17 22 17 H42 Q53 17 53 26 Z", c.White);
                c.Path("M23 33 H41 V43 H23 Z", c.White, 2);
                c.Dot(32, 38, 2.8, c.Gold, 1.5);
                break;
            case ("deepseek", 3): // Picnic basket
                c.Path("M19 28 C19 5 45 5 45 28", null, 4);
                c.Path("M11 26 H53 L47 51 H17 Z", c.Gold);
                c.Path("M21 31 L24 50 M32 31 V50 M43 31 L40 50 M15 41 H49", null, 2);
                c.Path("M9 23 H55 V30 H9 Z", c.Body);
                c.Path("M15 23 H38 L26 38 Z", c.White, 2);
                break;
            case ("gemini", 2): // Cat constellation lamp
                c.Path("M14 43 L11 16 25 24 Q32 22 39 24 L53 16 50 43 Z", c.Body);
                c.Path("M32 9 L35 17 43 20 35 23 32 31 29 23 21 20 29 17 Z", c.Gold, 2);
                c.Path("M20 34 Q23 30 26 34 M38 34 Q41 30 44 34", null);
                c.Path("M12 42 H52 V51 H12 Z", c.White);
                c.Dot(32, 46.5, 2.5, c.Ink);
                break;
            case ("gemini", 3): // Binoculars
                c.Path("M19 19 V12 H29 V19 M35 19 V12 H45 V19", c.Ink);
                c.Path("M10 38 L17 18 H29 V24 H35 V18 H47 L54 38 Z", c.Body);
                c.Dot(32, 32, 5, c.Gold, 2);
                foreach (int x in new[] { 20, 44 })
                {
                    c.Dot(x, 40, 11, c.Body, 2.6);
                    c.Dot(x, 40, 7, c.Ink);
                    c.Dot(x - 2, 38, 2.6, c.White);
                }
                break;
            case ("claude", 2): // Letterpress
                c.Path("M15 45 V20 H49 V45 M32 11 V30 M21 12 H43", null, 4);
                c.Path("M10 17 H54 V23 H10 Z M20 29 H44 V35 H20 Z", c.Body);
                c.Path("M9 42 H55 V49 H9 Z", c.Gold);
                c.Path("M22 40 H42 L46 54 H18 Z", c.White, 2);
                c.Path("M26 45 H38 M25 49 H34", null, 2);
                break;
            case ("claude", 3): // Hardback with two authors
                c.Path("M20 10 H50 V54 H20 Q13 54 13 47 V17 Q13 10 20 10 Z", c.Body);
                c.Path("M50 45 H19 Q10 49 19 54 H50 Z", c.White);
                c.Path("M21 11 V44 M28 20 H43", null);
                c.Dot(30, 33, 4.2, c.White, 2);
                c.Dot(41, 33, 4.2, c.Gold, 2);
                break;
            case ("gpt", 2): // Balance
                c.Path("M32 14 V48 M14 19 H50", null, 4);
                c.Path("M9 34 L16 19 23 34 M41 34 L48 19 55 34", null, 2);
                c.Path("M8 33 H24 C24 45 8 45 8 33 Z M40 33 H56 C56 45 40 45 40 33 Z", c.Gold);
                c.Dot(32, 14, 5, c.Gold, 2.4);
                Stand();
                break;
            case ("gpt", 3): // Vault with two keyholes
                c.Path("M11 13 H53 V51 H11 Z", c.Body);
                c.Path("M9 21 H15 V27 H9 Z M9 37 H15 V43 H9 Z", c.Gold, 2);
                c.Dot(33, 32, 16, c.Gold, 2.5);
                c.Path("M27 31 V37 M39 31 V37", null, 4.5);
                c.Dot(27, 29, 3.8, c.Ink);
                c.Dot(39, 29, 3.8, c.Ink);
                break;
            case ("grok", 2): // Rotating evidence rack
                c.Path("M32 12 V47 M10 33 H54", null, 4);
                c.Dot(32, 12, 4, c.Body, 2);
                Cookie(19, 24, 8);
                Cookie(45, 24, 8);
                c.Path("M11 38 Q24 46 52 38 L46 45 M52 38 L44 36", null);
                Stand();
                break;
            case ("grok", 3): // Cookie detective agency
                c.Path("M39 39 L53 53", null, 8);
                c.Dot(27, 27, 18, c.Body, 2.6);
                Cookie(27, 27, 12);
                break;
            case ("glm", 2): // Rotary card index
                c.Dot(32, 32, 17, c.Body, 2.6);
                c.Path("M10 29 V39 M54 29 V39 M10 34 H54", null, 3);
                c.Path("M20 25 L16 15 24 13 27 21 M35 21 L37 10 46 12 43 25", c.Gold, 2);
                c.Path("M17 22 H47 V40 H17 Z", c.White);
                c.Path("M23 28 H41 M23 34 H34", null, 2);
                Stand();
                break;
            case ("glm", 3): // Two rows of drawers
                c.Path("M11 12 H53 V52 H11 Z", c.Body);
                c.Path("M15 17 H49 V30 H15 Z M15 34 H49 V47 H15 Z", c.White, 2);
                c.Path("M26 17 H38 V23 H26 Z M26 34 H38 V40 H26 Z", c.Gold, 2);
                break;
            case ("kimi", 2): // Moon phase lamp
                c.Dot(32, 28, 18, c.Body, 2.6);
                c.Path("M37 15 A14 14 0 1 0 45 34 A13 13 0 0 1 37 15 Z", c.Gold, 2);
                Stand();
                break;
            case ("kimi", 3): // Cushioned window seat
                Screen();
                c.Path("M32 14 V39 M11 26 H53 M15 46 V53 M49 46 V53", null, 3);
                c.Path("M13 39 Q8 27 20 29 L26 39 M38 39 L44 29 Q56 27 51 39", c.Gold, 2);
                c.Path("M9 38 H55 V47 H9 Z", c.Body);
                break;
            case ("minimax", 2): // Seaside stage
                Screen();
                c.Dot(32, 24, 6, c.Gold, 2);
                c.Path("M13 33 Q21 28 30 34 T51 33 V44 H13 Z", c.Gold, 2);
                c.Path("M10 13 H22 Q22 24 17 30 L22 43 H10 Z M54 13 H42 Q42 24 47 30 L42 43 H54 Z", c.Body);
                c.Path("M9 43 H55 V51 H9 Z", c.Body);
                break;
            case ("minimax", 3): // Cinema for two
                Screen();
                c.Path("M27 19 L40 26 27 33 Z", c.Gold, 2);
                c.Path("M12 52 V43 C12 34 29 34 29 43 V52 Z M35 52 V43 C35 34 52 34 52 43 V52 Z", c.Body);
                break;
            case ("qwen", 2): // Paired Go bowls
                c.Dot(20, 21, 7, c.Ink);
                c.Dot(29, 23, 6, c.Ink);
                c.Path("M9 23 H35 Q34 40 22 40 Q10 40 9 23 Z", c.White);
                c.Path("M11 29 H33", null);
                c.Dot(38, 32, 6, c.White, 2);
                c.Dot(47, 30, 7, c.White, 2);
                c.Path("M29 34 H55 Q54 51 42 51 Q30 51 29 34 Z", c.Body);
                c.Path("M31 40 H53", null);
                break;
            case ("qwen", 3): // Garden pavilion
                c.Path("M17 27 V50 M47 27 V50 M11 51 H53 M32 41 V50", null, 4);
                c.Path("M32 11 Q22 25 9 21 L15 29 H49 L55 21 Q42 25 32 11 Z", c.Body);
                c.Dot(32, 11, 3.4, c.Gold, 2);
                c.Path("M23 37 H41 V43 H23 Z", c.Gold, 2);
                break;
            default:
                return false;
        }
        return true;
    }
}
