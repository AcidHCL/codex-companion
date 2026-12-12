using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DesktopPet.PetGrowth;

internal static partial class GrowthUiChecks
{
    private static async Task Rooms(PetWindow pet, GrowthModule module, Window settings,
        Action<bool, string> check, Action<FrameworkElement, string> capture)
    {
        await Until(() => pet.IsScenePlaying && pet.CurrentSceneAction == "idle", "room_desktop_ready");
        Click(settings, "GrowthTabRoom");
        await Settle(settings);
        var selector = Named<ComboBox>(settings, "GrowthCharacter");
        var guest = Named<ComboBox>(settings, "GrowthGuest");
        var night = Named<CheckBox>(settings, "GrowthRoomNight");
        var stage = Named<RoomStage>(settings, "GrowthStage");
        var original = module.Profile("claude")!;
        check(stage.Scene is { Skin: "claude", Act: LifeAct.Idle } && stage.IsVisible &&
            guest.Items.Count == 8 && !guest.Items.Cast<SkinInfo>().Any(x => x.Id == "claude") &&
            Fits(settings) && !stage.Failed, "open_room_and_view_eight_guests");
        night.IsChecked = true;
        Named<Button>(settings, "GrowthVisitTea").BringIntoView();
        await Settle(settings);
        check(module.Profile("claude")?.RoomNight == true && !stage.Failed, "night_view");
        capture(settings, "room-claude");
        var foot = pet.VisibleFootPixels;
        check(pet.TryCareLife(original, new RoomScene("claude", LifeAct.Meal)), "desktop_meal_started");
        await Task.Delay(1050);
        check(pet.CareAnimation == LifeAct.Meal && pet.VisibleFootPixels == foot, "life_animation_keeps_feet");
        capture(pet, "life-meal");
        pet.EndCareLife();
        check(pet.CareAnimation == null && pet.SceneRenderer?.OpacityMask == null, "desktop_restores_scene");
        Click(settings, "GrowthTabCare");
        await Settle(settings);
        Click(settings, "GrowthNap");
        await Until(() => pet.CareAnimation == LifeAct.Nap, "nap_uses_sleep_animation");
        await Task.Delay(1100);
        capture(pet, "life-nap");
        Click(settings, "GrowthNap");
        check(pet.CareAnimation == null && pet.SceneRenderer?.OpacityMask == null, "wake_restores_idle");
        Click(settings, "GrowthTabRoom");
        selector.SelectedValue = "deepseek";
        await Settle(settings);
        var before = module.Profile("deepseek")!;
        var visitor = module.Profile("gpt")!;
        check(night.IsChecked == false && guest.SelectedValue as string == "gpt" &&
            pet.CurrentSkin.Id == "claude", "room_picker_preserves_desktop");
        foreach (var act in new[] { LifeAct.Meal, LifeAct.Drink, LifeAct.Nap, LifeAct.Play, LifeAct.Work, LifeAct.Gift })
        {
            Click(settings, "GrowthPreview" + act);
            await Settle(settings);
            check(stage.Scene?.Act == act && !stage.Failed && module.Profile("deepseek") == before &&
                module.ActiveId == "claude" && !module.Working && module.NapRemaining == 0, "pure_preview_" + act);
        }
        var solo = stage.Scene!;
        module.Invite(solo, "deepseek", VisitKind.Tea);
        check(stage.Scene == solo && module.Profile("deepseek") == before, "self_invite_rejected");
        Click(settings, "GrowthVisitTea");
        module.Invite(solo, "gpt", VisitKind.Tea);
        await Settle(settings);
        var tea = stage.Scene!;
        module.Invite(tea, "gpt", VisitKind.Play);
        check(tea.Guest == "gpt" && tea.Arrival && !stage.Failed && !guest.IsEnabled &&
            module.Profile("deepseek")!.VisitCount("gpt") == 1 &&
            !Named<Button>(settings, "GrowthVisitShare").IsEnabled, "guest_arrival_no_double_count");
        await Until(() => tea.Time > 2.73, "tea_clink");
        Named<Button>(settings, "GrowthVisitTea").BringIntoView();
        await Settle(settings);
        capture(settings, "room-tea");
        await Until(() => Named<TextBlock>(settings, "GrowthRoomReply").IsVisible, "second_speaker");
        check(Named<TextBlock>(settings, "GrowthRoomReply").Text.Contains(RoomStories.Visit("deepseek", "gpt", VisitKind.Tea, 1).Guest),
            "guest_answers_host");
        await Until(() => Named<Button>(settings, "GrowthVisitPlay").IsEnabled, "second_activity_enabled");
        Click(settings, "GrowthVisitPlay");
        await Settle(settings);
        check(stage.Scene is { Arrival: false, Act: LifeAct.Together } && !stage.Failed, "play_with_same_guest");
        Click(settings, "GrowthSendHome");
        Click(settings, "GrowthVisitShare");
        await Settle(settings);
        check(stage.Scene is { Arrival: true, Act: LifeAct.Share } && !stage.Failed, "read_together");
        var counted = module.Profile("deepseek")!;
        check(counted.TotalVisits == 3 && counted.VisitCount("gpt", VisitKind.Tea) == 1 &&
            counted.VisitCount("gpt", VisitKind.Play) == 1 && counted.VisitCount("gpt", VisitKind.Share) == 1 &&
            (counted with { RoomVisits = before.RoomVisits, Revision = before.Revision }) == before &&
            module.Profile("gpt") == visitor, "only_host_guest_book_changes");
        pet.ExtraActions.Single(x => x.Id == "growth").Execute();
        var panel = module.PanelWindow!;
        panel.Width = panel.MinWidth;
        panel.Height = 680;
        await Settle(panel);
        Named<ComboBox>(panel, "GrowthCharacter").SelectedValue = "deepseek";
        Click(panel, "GrowthTabRoom");
        await Settle(panel);
        var other = Named<RoomStage>(panel, "GrowthStage");
        check(ReferenceEquals(stage.Scene, other.Scene) && Fits(panel), "both_windows_one_visit");
        await Until(() => stage.Scene!.Time > 3.53, "story_open");
        Named<Button>(panel, "GrowthVisitShare").BringIntoView();
        await Settle(panel);
        capture(panel, "room-narrow");
        Click(panel, "GrowthSendHome");
        check(guest.IsEnabled && stage.Scene?.Guest == null && other.Scene?.Guest == null,
            "send_guest_home_both_views");
        foreach (var skin in module.Skins)
        {
            Named<ComboBox>(panel, "GrowthCharacter").SelectedValue = skin.Id;
            await Settle(panel);
            check(Fits(panel) && other.Scene?.Skin == skin.Id && !other.Failed && !string.IsNullOrWhiteSpace(
                Named<TextBlock>(panel, "GrowthRoomTitle").Text), "room_minimum_width_" + skin.Id);
        }
        panel.Close();
        module.SetEnabled(false);
        module.SetEnabled(true);
        await Settle(settings);
        check(module.Profile("deepseek")?.TotalVisits == 3 && module.Profile("claude")?.RoomNight == true &&
            module.Profile("gpt")?.TotalVisits == 0 && stage.Scene?.Guest == null, "room_reload_without_orphan_guest");
        selector.SelectedValue = "claude";
        await Settle(settings);
        if (!L.IsEnglish)
        {
            capture(RoomSheet(module, false), "life");
            capture(RoomSheet(module, true), "visits");
        }
    }

    private static FrameworkElement RoomSheet(GrowthModule module, bool guests)
    {
        var art = new DrawingGroup();
        using (var dc = art.Open())
        {
            for (int i = 0; i < module.Skins.Count; i++)
            {
                var p = module.Profile(module.Skins[i].Id)! with { RoomNight = i % 2 == (guests ? 0 : 1) };
                string guest = module.Skins[(i + 3) % module.Skins.Count].Id;
                LifeAct[] acts = [LifeAct.Meal, LifeAct.Play, LifeAct.Work, LifeAct.Gift, LifeAct.Drink,
                    LifeAct.Nap, LifeAct.Nap, LifeAct.Play, LifeAct.Meal];
                var scene = guests ? new RoomScene(p.SkinId, (LifeAct)((int)LifeAct.Tea + i % 3), guest, 1) :
                    new RoomScene(p.SkinId, acts[i]);
                dc.PushTransform(new TranslateTransform(i % 3 * 916, i / 3 * 466));
                dc.PushClip(new RectangleGeometry(new Rect(0, 0, 900, 450), 20, 20));
                RoomPaint.Room(dc, p, scene, guests ? new[] { 1.54, 1.18, 1.25 }[i % 3] :
                    new[] { 1.12, 1.25, .51, 1.6, 1.71, 2.1, 2.8, 1.28, 2.58 }[i]);
                dc.Pop(); dc.Pop();
            }
        }
        var image = new Image { Source = new DrawingImage(art), Width = 1366, Height = 691 };
        image.Measure(new Size(1366, 691));
        image.Arrange(new Rect(image.DesiredSize));
        return image;
    }
}
