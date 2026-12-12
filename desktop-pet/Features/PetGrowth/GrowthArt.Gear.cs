namespace DesktopPet.PetGrowth;

internal static partial class GrowthArt
{
    private static bool DrawGear(string skin, string key, IconCanvas c)
    {
        // The same line weight and palette as the character's album.
        void Box()
        {
            c.Path("M10 20 H54 V49 H10 Z", c.Body);
            c.Path("M10 20 L17 13 H47 L54 20 Z", c.White);
        }
        void Lens(double x, double y)
        {
            c.Dot(x, y, 17, c.Gold, 2.6);
            c.Dot(x, y, 12, c.White, 2);
        }
        void Stone(int x, int y, bool dark) => c.Dot(x, y, 5, dark ? c.Ink : c.White, 2);

        switch (skin, key)
        {
            case ("deepseek", "pillow"):
                c.Path("M32 24 C24 9 3 9 9 25 Q13 37 23 39 L19 48 Q32 54 45 48 L41 39 Q52 37 55 25 C61 9 40 9 32 24 Z", c.Body);
                c.Path("M17 22 Q26 23 29 34 Q18 32 17 22 M47 22 Q38 23 35 34 Q46 32 47 22", c.White, 0);
                c.Path("M23 41 Q32 45 41 41", null, 2); break;
            case ("gemini", "pillow"):
                c.Path("M13 32 L12 11 25 22 H39 L52 11 51 32 Z", c.Body);
                c.Path("M17 49 C4 49 5 30 16 30 Q19 16 32 22 Q45 16 48 30 C59 30 60 49 47 49 Q32 55 17 49 Z", c.White);
                c.Path("M19 35 Q23 40 27 35 M37 35 Q41 40 45 35", null, 2.6);
                c.Dot(32, 41, 2, c.Body); break;
            case ("claude", "pillow"):
                c.Path("M11 18 Q22 10 32 18 Q42 10 53 18 Q59 33 53 49 Q43 44 32 51 Q21 44 11 49 Q5 33 11 18 Z", c.Body);
                c.Path("M32 18 V50 M16 21 V42 M24 21 V42 M40 21 V42 M48 21 V42", null, 1.8);
                c.Path("M37 16 V34 L42 30 47 34 V15 Q42 13 37 16 Z", c.White, 2); break;
            case ("gpt", "pillow"):
                c.Path("M30 46 C15 37 6 46 8 12 Q23 14 32 29 Q41 14 56 12 C58 46 49 37 34 46 Z", c.Body);
                c.Path("M9 22 Q25 27 27 40 M55 22 Q39 27 37 40", null, 2);
                c.Path("M23 33 Q32 24 41 33 Q46 40 41 51 Q32 55 23 51 Q18 40 23 33 Z", c.White);
                c.Path("M26 41 L32 34 38 41 32 48 Z", c.Gold, 1.8); break;
            case ("glm", "pillow"):
                c.Path("M15 51 C6 51 6 34 15 34 H43 V23 L55 28 V43 Q54 51 47 51 Z", c.Body);
                c.Path("M15 35 Q24 39 21 45 H12 M24 42 H48", null, 2);
                c.Path("M15 34 Q6 31 11 21 L44 13 Q54 11 55 26 L22 34 Z", c.White);
                c.Path("M18 19 Q25 21 23 33 M35 16 Q42 18 40 29", null, 2.4); break;
            case ("minimax", "pillow"):
                c.Path("M13 10 V48 L48 56 M51 10 V48 L16 56", null, 3.4);
                c.Path("M10 14 H54 V36 H10 Z", c.Body);
                c.Path("M32 16 L35 22 42 23 37 28 38 34 32 31 26 34 27 28 22 23 29 22 Z", c.White, 1.5);
                c.Path("M11 41 H53 V48 H11 Z", c.Gold, 2); break;
            case ("qwen", "pillow"):
                c.Path("M17 15 H48 Q57 16 57 32 Q57 48 48 49 H17 Z", c.Body);
                c.Path("M18 22 H54 M18 30 H56 M18 38 H55 M43 16 Q51 32 43 48", null, 2);
                c.Path("M17 15 C30 15 30 49 17 49 C4 49 4 15 17 15 Z", c.White);
                c.Path("M17 39 Q11 25 22 22 Q23 32 17 39 Z", c.Gold, 1.6); break;
            case ("deepseek", "toy"):
                c.Path("M10 43 L18 29 Q22 23 26 29 L34 43 Q37 50 30 50 H14 Q7 50 10 43 Z", c.White);
                c.Path("M30 43 L38 29 Q42 23 46 29 L54 43 Q57 50 50 50 H34 Q27 50 30 43 Z", c.White);
                c.Path("M19 26 L28 11 Q32 5 36 11 L45 26 Q48 33 41 33 H23 Q16 33 19 26 Z", c.White);
                c.Path("M27 23 H37 V33 H27 Z M16 40 H25 V50 H16 Z M39 40 H48 V50 H39 Z", c.Ink, 0);
                break;
            case ("deepseek", "tool"):
                c.Path("M10 40 L15 18 H49 L54 40 V46 Q54 51 49 51 H15 Q10 51 10 46 Z", c.Body);
                c.Path("M14 36 L16 18 Q16 14 21 14 H43 Q48 14 48 18 L50 36 Q50 41 45 41 H19 Q14 41 14 36 Z", c.White);
                c.Path("M22 21 Q30 21 32 27 Q35 21 42 21 Q41 30 35 31 L34 36 H30 L29 31 Q23 30 22 21 Z", c.Body, 2);
                break;
            case ("gemini", "toy"):
                c.Path("M9 32 Q9 17 32 17 Q55 17 55 32 V38 Q53 51 32 51 Q11 51 9 38 Z", c.Body);
                c.Path("M9 32 C9 13 55 13 55 32 C55 51 9 51 9 32 Z", c.White);
                c.Path("M18 32 C18 23 46 23 46 32 C46 41 18 41 18 32 Z", c.Paper, 2);
                c.Dot(41, 19, 6.5, c.Gold, 2.4); c.Dot(22, 35, 5.5, c.Body, 2.4);
                break;
            case ("gemini", "tool"):
                c.Dot(32, 32, 21, c.White, 2.6); c.Dot(32, 32, 16, c.Body, 2);
                c.Path("M41 11 L39 30 53 41 34 39 23 53 25 34 11 23 30 25 Z", c.Gold);
                c.Dot(32, 32, 3, c.White, 2);
                break;
            case ("claude", "toy"):
                c.Path("M10 25 H54 V49 H10 Z", c.Body);
                c.Path("M11 16 L30 12 34 35 15 39 Z M33 13 L53 17 49 39 29 35 Z", c.White);
                c.Path("M18 31 L21 20 27 29 M19 27 L25 26 M37 26 L46 23 M37 26 L45 31", null, 2.4);
                c.Path("M10 34 H54 V49 H10 Z", c.Body);
                c.Path("M26 39 H38 V44 H26 Z", c.Gold, 1.8);
                break;
            case ("claude", "tool"):
                c.Path("M10 54 L15 34 30 49 Z", c.Gold);
                c.Path("M15 34 L39 10 Q42 7 45 10 L54 19 Q57 22 54 25 L30 49 Z", Ui.Brush("#E94C3E"));
                c.Path("M10 54 L19 45 M19 30 L34 45 M35 14 L50 29", null, 2.8);
                c.Path("M24 30 L34 20", null, 2);
                break;
            case ("gpt", "toy"):
                Box();
                c.Path("M10 31 H54 M17 32 V49 M47 32 V49", null, 2.5);
                c.Path("M19 30 L25 23 H39 L45 30 32 43 Z", c.Gold);
                c.Path("M19 30 H45 M26 30 L32 43 38 30", null, 1.8);
                break;
            case ("gpt", "tool"):
                c.Path("M16 34 L32 17 52 37 Q58 43 51 50 Q44 57 38 53 Z", c.Body);
                c.Dot(45, 44, 4, c.Gold, 2); Lens(27, 27);
                c.Path("M27 17 L30 24 37 27 30 30 27 37 24 30 17 27 24 24 Z", c.Body, 1.6);
                break;
            case ("grok", "toy"):
                c.Dot(34, 33, 21, c.Body, 2.6); c.Dot(30, 31, 21, c.Gold, 2.6);
                c.Dot(30, 31, 16, c.Gold, 1.8);
                c.Path("M23 26 C23 17 37 17 37 25 Q37 29 33 31 Q30 32 30 35", null, 4);
                c.Dot(30, 41, 2.3, c.Ink);
                break;
            case ("grok", "tool"):
                c.Path("M34 41 L41 34 54 47 Q57 50 54 53 Q50 57 47 54 Z", c.Body);
                Lens(26, 26);
                c.Path("M26 18 V27", null, 4); c.Dot(26, 33, 2, c.Ink);
                break;
            case ("grok", "pillow"):
                c.Path("M10 35 L8 16 20 23 25 13 32 21 39 13 44 23 56 16 54 35 Q53 51 39 47 Q34 45 32 41 Q30 45 25 47 Q11 51 10 35 Z", c.Body);
                c.Path("M15 32 Q21 39 27 32 M37 32 Q43 39 49 32", null, 3);
                break;
            case ("glm", "toy"):
                c.Path("M9 17 L33 11 41 45 17 51 Z", c.White);
                c.Dot(23, 30, 6, c.Body, 2);
                c.Path("M31 16 L55 20 49 53 25 49 Z", c.White);
                c.Path("M41 26 L47 39 33 37 Z", c.Gold, 2);
                break;
            case ("glm", "tool"):
                c.Path("M13 11 H52 V53 H13 Z", c.Body);
                c.Path("M17 11 H52 V49 H17 Z", c.White);
                c.Path("M17 21 H52 M34 21 V49 M23 29 H29 M39 29 H46 M23 38 H29 M39 38 H46", null, 2.2);
                c.Path("M10 19 H20 M10 30 H20 M10 41 H20", null, 3);
                break;
            case ("kimi", "toy"):
                c.Path("M21 28 C10 4 28 1 30 23 H34 C36 1 54 4 43 28 C59 48 5 48 21 28 Z", c.White);
                c.Dot(26, 33, 2.1, c.Ink); c.Dot(38, 33, 2.1, c.Ink);
                c.Path("M22 42 Q32 46 42 42 L44 54 H20 Z", c.Body);
                c.Dot(32, 48, 3.5, c.Gold, 1.5);
                break;
            case ("kimi", "tool"):
                c.Path("M10 17 Q20 13 32 19 Q44 13 54 17 V49 Q44 45 32 51 Q20 45 10 49 Z", c.White);
                c.Path("M32 19 V51 M16 37 H26 M38 37 H48", null, 2);
                c.Path("M17 12 H26 V32 L21 28 17 32 Z M38 12 H47 V32 L43 28 38 32 Z", c.Body, 2.2);
                break;
            case ("kimi", "pillow"):
                c.Path("M15 12 H43 Q51 12 51 20 V46 Q51 53 44 53 H16 Z", c.Body);
                c.Path("M15 12 H39 Q45 12 45 18 V41 H16 Q10 41 10 47 V19 Q10 12 15 12 Z", c.White);
                c.Path("M16 41 Q6 46 16 53 H45 M17 47 H40", null, 2.4);
                c.Path("M29 16 A11 11 0 1 0 38 31 A10 10 0 0 1 29 16 Z", c.Gold, 2);
                break;
            case ("minimax", "toy"):
                Box();
                c.Path("M10 38 C18 44 21 27 33 27 Q43 27 45 34 Q34 31 38 38 Q41 44 54 38 V49 H10 Z", c.White, 2);
                c.Dot(17, 28, 3, c.Gold, 1.8);
                break;
            case ("minimax", "tool"):
                c.Path("M10 20 H54 V51 H10 Z", c.Body);
                c.Path("M10 20 L51 10 54 40 10 47 Z", c.White);
                c.Path("M17 24 L15 15 M27 22 L25 13 M37 19 L35 10 M47 17 L45 8", null, 3);
                c.Path("M27 26 L40 31 28 39 Z", c.Body, 2);
                break;
            case ("qwen", "toy"):
                c.Path("M13 14 H30 V26 Q42 20 42 32 Q42 44 30 38 V52 H13 Z", c.Gold);
                c.Path("M35 10 H52 V48 H35 V41 Q47 43 47 30 Q47 18 35 20 Z", c.Body);
                Stone(22, 23, true); Stone(22, 43, false);
                break;
            case ("qwen", "tool"):
                c.Path("M10 10 H54 V54 H10 Z", c.Gold);
                c.Path("M21 11 V53 M32 11 V53 M43 11 V53 M11 21 H53 M11 32 H53 M11 43 H53", null, 1.7);
                Stone(21, 21, false); Stone(32, 32, true); Stone(43, 21, true); Stone(32, 43, false);
                break;
            default:
                return false;
        }
        return true;
    }
}
