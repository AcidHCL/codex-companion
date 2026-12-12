using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace DesktopPet.PetGrowth;

internal static partial class GrowthUiChecks
{
    private static async Task PlayChecks(PetWindow pet, GrowthModule module, Window settings,
        Action<bool, string> check, Action<FrameworkElement, string> capture)
    {
        Click(settings, "GrowthTabPlay");
        await Settle(settings);
        var before = module.Profile("claude")!;
        var game = module.GameFor(before);
        var identity = PlayIdentity.For("claude");
        check(!game.Trial && Named<TextBlock>(settings, "GrowthHonor").Text.Contains(identity.Title) &&
            Named<Button>(settings, "GrowthGameNext").IsEnabled && Fits(settings), "play_title_and_level");
        var address = Named<ComboBox>(settings, "GrowthAddress");
        address.SelectedIndex = 1;
        check(module.Feedback.Contains(identity.First) && module.Profile("claude")?.AddressChoice == 1,
            "pet_address_confirmed");
        address.SelectedIndex = 0;
        check(module.Profile("claude")?.AddressChoice == 0, "default_address_restored");
        address.SelectedIndex = 2;
        // A restored badge can appear before the new skin finishes switching
        // from its static portrait to the animation's contact geometry.
        await Until(() => pet.IsScenePlaying && pet.CurrentSceneAction == "idle", "desk_idle_pose");
        pet.UpdateLayout();
        var foot = pet.VisibleFootPixels;
        var desk = Named<CheckBox>(settings, "GrowthDesk");
        desk.IsChecked = true;
        pet.UpdateLayout();
        check(pet.DisplayedCareDesk == "claude", "ornament_displayed_on_active_pet");
        check(pet.VisibleFootPixels == foot, "ornament_does_not_move_feet");
        await Settle(settings);
        capture(pet, "desk");
        desk.IsChecked = false;
        check(pet.DisplayedCareDesk == null, "hide_ornament");
        desk.IsChecked = true;
        Named<Button>(settings, "GrowthTabPlay").BringIntoView();
        await Settle(settings);
        capture(settings, "play-claude");

        pet.ExtraActions.Single(a => a.Id == "growth").Execute();
        var panel = module.PanelWindow!;
        panel.Width = panel.MinWidth;
        panel.Height = 590;
        await Settle(panel);
        Click(panel, "GrowthTabPlay");
        await Settle(panel);
        Click(panel, "GrowthGameHint");
        check(game.HintOpen && Named<TextBlock>(settings, "GrowthGameClue").Text == game.Round.Hint,
            "shared_round_hint");
        int[] solution = game.Round.Solution.ToArray();
        bool focused = Named<Button>(panel, "GrowthTile" + solution[0]).Focus();
        Click(panel, "GrowthTile" + solution[0]);
        if (focused)
        {
            var neighbor = Named<Button>(panel, "GrowthTile" + ((solution[0] + 1) % 6));
            check(neighbor.IsKeyboardFocused, "keyboard_moves_from_disabled_cell");
        }
        check(!Named<Button>(settings, "GrowthTile" + solution[0]).IsEnabled, "shared_round_pick");
        Click(settings, "GrowthTile" + solution[1]);
        module.PlayTile(game, solution[1]);
        module.RestartGame(game, false);
        module.Perform("claude", GrowthAction.WinGame);
        var after = module.Profile("claude")!;
        check(!Named<Button>(settings, "GrowthGameRestart").IsVisible && game == module.GameFor(after),
            "no_repeat_reward_after_solving");
        check(game.Round.Won && after.GameWins == 1 && after.Fun > before.Fun && after.Coins == before.Coins &&
            after.Xp == before.Xp && module.Feedback.Contains(identity.Second) && module.Feedback.Contains(identity.WinLine)
            && module.RecentEvent("claude") == GrowthEvent.Played, "one_reward_from_two_views");
        Click(panel, "GrowthGameNext");
        var next = module.GameFor(after);
        if (focused) check(Named<Button>(panel, "GrowthTile0").IsKeyboardFocused, "focus_new_board");
        check(next != game && !next.Round.Won, "unlocked_random_round");
        Click(settings, "GrowthGameRestart");
        var replay = module.GameFor(after);
        module.PlayTile(next, next.Round.Solution[0]);
        check(replay != next && next.Seed == replay.Seed && next.Revision == 0 && replay.Revision == 0,
            "replay_stable_reject_detached_round");

        var selector = Named<ComboBox>(panel, "GrowthCharacter");
        foreach (var skin in module.Skins.Where(s => s.Id != "claude"))
        {
            selector.SelectedValue = skin.Id;
            await Settle(panel);
            var p = module.Profile(skin.Id)!;
            var trial = module.GameFor(p);
            module.RestartGame(trial, true);
            check(trial.Trial && !Named<Button>(panel, "GrowthGameNext").IsVisible &&
                trial == module.GameFor(p) &&
                !Named<ComboBox>(panel, "GrowthAddress").IsEnabled && !Named<CheckBox>(panel, "GrowthDesk").IsEnabled &&
                pet.DisplayedCareDesk == "claude" && Fits(panel), "trial_and_locks_" + skin.Id);
            Click(panel, "GrowthGameHint");
            check(trial.HintOpen && Named<TextBlock>(panel, "GrowthGameClue").Text.Length > 0, "hint_" + skin.Id);
            Click(panel, "GrowthGameRestart");
            var round = module.GameFor(p);
            check(!round.HintOpen && trial.Seed == round.Seed, "practice_reset_" + skin.Id);
            Named<Button>(panel, "GrowthGameRestart").BringIntoView();
            await Settle(panel);
            capture(panel, "play-" + skin.Id);
            foreach (int index in round.Round.Solution.ToArray())
            {
                Click(panel, "GrowthTile" + index);
                panel.UpdateLayout();
            }
            var completed = module.Profile(skin.Id)!;
            check(round.Round.Won && completed.GameWins == 0 && completed.Fun == p.Fun &&
                completed.Coins == p.Coins && completed.Bond == p.Bond && Fits(panel), "free_trial_" + skin.Id);
        }
        panel.Close();
        module.SetEnabled(false);
        check(pet.DisplayedCareDesk == null, "hide_ornament_on_pause");
        module.SetEnabled(true);
        await Settle(settings);
        check(pet.DisplayedCareDesk == "claude" && module.Profile("claude") is
            { GameWins: 1, DeskVisible: true, AddressChoice: 2 } restored && module.GameFor(restored) != replay &&
            address.SelectedIndex == 2, "reload_completed_round_and_customization");
        pet.SelectSkin("gpt");
        await Until(() => pet.DisplayedCareDesk == null && address.SelectedIndex == 0, "ornament_hidden_on_swap");
        pet.SelectSkin("claude");
        await Until(() => pet.DisplayedCareDesk == "claude" && address.SelectedIndex == 2, "ornament_restored_on_swap");
    }
}
