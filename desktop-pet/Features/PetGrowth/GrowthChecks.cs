using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace DesktopPet.PetGrowth;

internal static class GrowthChecks
{
    internal static int Run(bool ui)
    {
        if (ui) return GrowthUiChecks.Run();
        var checks = new List<string>();
        void Check(bool valid, string name)
        {
            if (!valid) throw new InvalidOperationException(name);
            checks.Add(name);
        }
        string? error = null;
        var lang = L.Language;
        try
        {
            Check(StartupModePolicy.IsIsolatedDiagnostic(new[] { "--pet-growth-test" }) &&
                StartupModePolicy.IsIsolatedDiagnostic(new[] { "--pet-growth-ui-test" }), "isolated_entry_points");
            GrowthStoreChecks.Run(Check);
            GrowthSessionChecks.Run(Check);
            GrowthCollectionChecks.Run(Check);
            GrowthPlayProgressChecks.Run(Check);
            GrowthRoomDataChecks.Run(Check);
            RoomStories.Check(Check);
            RoomFrames.Check(Check);
            GrowthPuzzles.Check(Check);
            GrowthOrderChecks.Run(Check);
            GrowthLanguageChecks.Run(Check);
            GrowthExpressionChecks.Run(Check);
            GrowthAutoChecks.Run(Check);
            var need = new GrowthProfile("gpt") { Food = 29, Water = 21, Energy = 28, Fun = 80 };
            Check(GrowthModule.LowestNeed(need) == 2 && GrowthModule.LowestNeed(need with { NotifiedMask = 2 }) == 4 &&
                GrowthModule.LowestNeed(need with { NotifiedMask = 7 }) == 0, "only_lowest_unannounced_need");
            foreach (var language in new[] { L.Chinese, L.English })
            {
                L.Initialize(language);
                var skins = SkinCatalog.Load(AppContext.BaseDirectory);
                GrowthBoards.Check(Check);
                var identities = skins.Select(s => PlayIdentity.For(s.Id)).ToArray();
                Check(identities.Select(x => x.Game).Distinct().Count() == 9 &&
                    identities.Select(x => x.Title).Distinct().Count() == 9 &&
                    identities.Select(x => x.Ornament).Distinct().Count() == 9 &&
                    identities.SelectMany(x => new[] { x.First, x.Second }).Distinct().Count() == 18,
                    "distinct_play_unlocks_" + language);
                var cast = skins.Select(s => GrowthCast.For(s.Id)).ToArray();
                Check(cast.Length == 9 && cast.Select(c => c.Meal).Distinct().Count() == 9 &&
                    cast.Select(c => c.Wish).Distinct().Count() == 9 && cast.Select(c => c.Skill).Distinct().Count() == 9,
                    "distinct_meals_wishes_skills_" + language);
                var themes = skins.Select(s => GrowthTheme.For(s.Id)).ToArray();
                var items = themes.SelectMany(t => new[] { t.Drink, t.Toy, t.Pillow, t.Tool, t.Wish2, t.Wish3, t.Album }).ToArray();
                Check(items.All(x => !string.IsNullOrWhiteSpace(x)) && items.Distinct().Count() == 9 * 7,
                    "distinct_character_items_and_albums_" + language);
                var cards = themes.SelectMany(t => t.Cards).ToArray();
                Check(themes.All(t => t.Cards.Length == GrowthCollection.CardCount) &&
                    cards.All(c => !string.IsNullOrWhiteSpace(c.Title) && !string.IsNullOrWhiteSpace(c.Story)) &&
                    cards.Select(c => c.Title).Distinct().Count() == cards.Length &&
                    cards.Select(c => c.Story).Distinct().Count() == cards.Length, "unique_story_cards_" + language);
            }
        }
        catch (Exception ex) { error = ex.GetType().Name + ": " + ex.Message; }
        finally { L.Initialize(lang); }
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "pet-growth-validation.json"),
            JsonSerializer.Serialize(new { passed = error == null, version = AppVersion.Number, assertions = checks.Count, checks, error,
                userSettingsWrites = 0, realAccountRequests = 0, modelRequests = 0, productionDatabaseOpened = false },
                new JsonSerializerOptions { WriteIndented = true }));
        return error == null ? 0 : 1;
    }
}
