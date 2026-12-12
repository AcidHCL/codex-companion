using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace DesktopPet.PetGrowth;

// Exercise the actual WPF surfaces with routed events on isolated test windows.
// No desktop captures, OS input injection, production save paths or model clients.
internal static partial class GrowthUiChecks
{
    internal static int Run()
    {
        string originalLanguage = L.Language;
        string evidence = Path.Combine(AppContext.BaseDirectory, "pet-growth-ui-evidence", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(evidence);
        const string prefix = "AIPet-growth-ui-";
        var scratch = Directory.CreateTempSubdirectory(prefix);
        var checks = new List<string>();
        var captures = new List<string>();
        var app = new Application { Resources = Ui.CreateResources(), ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var timeout = new DispatcherTimer { Interval = TimeSpan.FromSeconds(180) };
        PetWindow? pet = null;
        GrowthModule? module = null;
        PetCompanionUi? rail = null;
        AppSettingsWindow? settings = null;
        int result = 1;
        bool finished = false;
        string phase = "startup";
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException(label);
            checks.Add(L.Language + "_" + label);
        }
        void Capture(FrameworkElement window, string label)
        {
            window.UpdateLayout();
            string file = L.Language + "-" + label + ".png";
            var image = new RenderTargetBitmap((int)Math.Ceiling(window.ActualWidth),
                (int)Math.Ceiling(window.ActualHeight), 96, 96, PixelFormats.Pbgra32);
            image.Render(window);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using var output = File.Create(Path.Combine(evidence, file));
            encoder.Save(output);
            captures.Add(file);
        }
        void CloseFixture()
        {
            settings?.Close(); settings = null;
            rail?.Dispose(); rail = null;
            module?.Dispose(); module = null;
            pet?.Close(); pet = null;
        }
        void Finish(bool passed, string? error = null)
        {
            if (finished) return;
            finished = true;
            timeout.Stop();
            try { CloseFixture(); }
            catch (Exception ex) { passed = false; error = "cleanup_" + ex.GetType().Name; }
            L.Initialize(originalLanguage);
            File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "pet-growth-ui-validation.json"),
                JsonSerializer.Serialize(new
                {
                    passed, version = AppVersion.Number, assertions = checks.Count, checks, phase, error, evidence, captures,
                    realAccountRequests = 0, realModelRequests = 0, userSettingsWrites = 0,
                    operatingSystemInputInjected = false, productionDatabaseOpened = false, audioOutput = false
                }, new JsonSerializerOptions { WriteIndented = true }));
            result = passed ? 0 : 1;
            app.Shutdown(result);
        }
        timeout.Tick += (_, _) => Finish(false, "pet_growth_ui_timeout");
        app.DispatcherUnhandledException += (_, e) =>
        {
            e.Handled = true;
            Finish(false, e.Exception.GetType().Name + ": " + e.Exception.Message);
        };
        app.Startup += async (_, _) =>
        {
            timeout.Start();
            try
            {
                foreach (string language in new[] { L.Chinese, L.English })
                {
                    L.Initialize(language);
                    phase = language + "_start";
                    string data = Path.Combine(scratch.FullName, language, "care");
                    var options = new DesktopSettings
                    {
                        Language = language, SkinId = "deepseek", Size = 160, Topmost = false, MotionEnabled = false,
                        MovementEnabled = false, SoundEnabled = false, SpeechEnabled = false, NotificationsEnabled = false,
                        CodexEnabled = false, CodexMessagesEnabled = false, SharedMemoryEnabled = false,
                        LlmBehaviorEnabled = false, WebSearchEnabled = false, OllamaModel = "fixture:latest"
                    };
                    var skins = SkinCatalog.Load(AppContext.BaseDirectory);
                    var catalog = Catalog(skins);
                    Check(catalog.Children.Count == 10 * (skins.Count + 1) &&
                        Walk(catalog).OfType<Image>().All(x => x.Source?.Width > 0 && x.Source.Height > 0),
                        "all_inventory_icons_render");
                    Capture(catalog, "catalog");
                    pet = new PetWindow(skins, options, persist: false,
                        motionPreferences: () => new MotionPreferences(true, false),
                        querySession: () => new WindowsSessionSnapshot(42, false, true, false), subscribeToSystemEvents: false,
                        movementPlatformProvider: handle => new DesktopPlatformSnapshot(
                            new[] { NativeMethods.GetWindowWorkAreaPixels(handle) }, Array.Empty<DesktopPlatform>()))
                    { RendererProfileDirectory = Path.Combine(scratch.FullName, language, "browser") };
                    module = new GrowthModule(pet, data, diagnostics: true);
                    pet.Show();
                    await Until(() => pet.IsLoaded && pet.CompanionSurfacesAvailable, "pet_ready");
                    phase = language + "_quick_actions";
                    rail = new PetCompanionUi(pet, Unexpected, Unexpected, Unexpected);
                    rail.ToggleActions();
                    var actions = rail.ActionsWindow ?? throw new InvalidOperationException("rail_not_created");
                    actions.UpdateLayout();
                    Check(Named<Button>(actions, "PetAction_growth").IsVisible, "care_in_action_rail");
                    Capture(actions, "actions");
                    Click(actions, "PetAction_growth");
                    await Until(() => module.PanelWindow?.IsVisible == true, "care_panel_open");
                    var panel = module.PanelWindow!;
                    await Settle(panel);
                    var toggle = Named<CheckBox>(panel, "GrowthEnabled");
                    Check(!module.Enabled && toggle.IsChecked == false && !actions.IsVisible, "opens_paused_without_rail");
                    Check(!File.Exists(Path.Combine(data, "pet-growth.db")), "no_database_before_enable");
                    Capture(panel, "paused");
                    toggle.IsChecked = true;
                    await Settle(panel);
                    Check(module.Enabled && module.ActiveId == "deepseek" &&
                        module.Profile("deepseek") is { Coins: 30, Meals: 0 }, "first_activation");
                    await Until(() => pet.IsScenePlaying && pet.CurrentSceneAction == "idle", "idle_ready");
                    await pet.PreviewSceneAsync("working");
                    Check(!module.Working && pet.CurrentSceneAction == "working", "manual_animation_has_no_pay");
                    pet.StopScenePreview();
                    void TaskStatus(TaskSource source, string state)
                    {
                        pet.SetCodexStatus(CodexSnapshot.Empty with { Connected = true, LastUpdated = DateTimeOffset.Now,
                            Tasks = new[] { new CodexTaskInfo("fixture", "fixture", state, "codex", null, null, 0, false) { Source = source } } });
                    }
                    TaskStatus(TaskSource.Dot, "active");
                    Check(!module.Working, "dot_does_not_earn");
                    TaskStatus(TaskSource.Codex, "active");
                    Check(module.Working, "codex_is_work");
                    TaskStatus(TaskSource.Codex, "waitingForInput");
                    Check(!module.Working, "codex_wait_has_no_pay");
                    pet.SetChatBusy(true);
                    Check(module.Working, "chat_is_work");
                    pet.SetChatBusy(false);
                    pet.SetCodexStatus(CodexSnapshot.Empty);
                    Check(!module.Working, "disconnected_and_idle");
                    Check(Fits(panel), "normal_width_controls_fit");
                    Capture(panel, "care");

                    phase = language + "_wallet";
                    Click(panel, "GrowthTabShop");
                    await Settle(panel);
                    Check(Named<TextBlock>(panel, "GrowthMeals").Text.Contains(GrowthCast.For("deepseek").Meal) &&
                        Named<TextBlock>(panel, "GrowthCoins").Text.Contains(L.T("金币", "coins")), "localized_profile");
                    Capture(panel, "shop");
                    Click(panel, "GrowthBuyMeal");
                    await Settle(panel);
                    Check(module.Profile("deepseek") is { Coins: 10, Meals: 1, Food: < 90 } &&
                        !Named<Button>(panel, "GrowthBuyMeal").IsEnabled, "buy_stores_meal_without_eating");
                    var selector = Named<ComboBox>(panel, "GrowthCharacter");
                    Check(selector.Items.Count == skins.Count && skins.Count == 9, "nine_selectable_profiles");
                    foreach (var skin in skins.Where(s => s.Id != "deepseek"))
                    {
                        selector.SelectedValue = skin.Id;
                        Check(module.Profile(skin.Id) is { Coins: 30, Meals: 0 } &&
                            Named<TextBlock>(panel, "GrowthMeals").Text.Contains(GrowthCast.For(skin.Id).Meal) &&
                            !Named<Button>(panel, "GrowthFocus").IsEnabled && !Named<Button>(panel, "GrowthNap").IsEnabled &&
                            pet.CurrentSkin.Id == "deepseek" && module.ActiveId == "deepseek", skin.Id + "_isolated_view");
                    }
                    selector.SelectedValue = "gpt";
                    panel.Width = Math.Max(panel.MinWidth, 390);
                    panel.Height = Math.Max(panel.MinHeight, 560);
                    await Settle(panel);
                    Check(Fits(panel), "minimum_width_controls_fit");
                    foreach (var tab in new[] { "Gear", "Album", "Care" })
                    {
                        Click(panel, "GrowthTab" + tab);
                        await Settle(panel);
                        Check(Fits(panel), "minimum_width_" + tab);
                        if (tab != "Care")
                        {
                            Named<Button>(panel, "GrowthTab" + tab).BringIntoView();
                            await Settle(panel);
                            Capture(panel, "narrow-" + tab);
                        }
                    }
                    Named<ComboBox>(panel, "GrowthCharacter").BringIntoView();
                    await Settle(panel);
                    Capture(panel, "narrow-profile");
                    var assist = Named<Expander>(panel, "GrowthAssistance");
                    assist.IsExpanded = true;
                    await Settle(panel);
                    assist.BringIntoView();
                    await Settle(panel);
                    Check(Fits(panel) && Named<CheckBox>(panel, "GrowthModelExpression").IsVisible, "narrow_assistance_reachable");
                    Capture(panel, "narrow-assistance");
                    assist.IsExpanded = false;
                    Named<Expander>(panel, "GrowthPreferences").IsExpanded = true;
                    await Settle(panel);
                    var backup = Named<Button>(panel, "GrowthBackup");
                    backup.BringIntoView();
                    await Settle(panel);
                    Check(backup.IsVisible && Fits(panel), "narrow_preferences_reachable");
                    Capture(panel, "narrow");
                    panel.Close();
                    await Until(() => module.PanelWindow?.IsVisible != true, "care_window_closed");
                    Check(module.Enabled && module.Profile("deepseek") is { Coins: 10, Meals: 1 }, "close_preserves_save");

                    phase = language + "_reopen";
                    rail.Dispose(); rail = null;
                    module.Dispose();
                    // Earn a complete album in one isolated fixture without real-time waiting.
                    using (var store = new GrowthStore(Path.Combine(data, "pet-growth.db")))
                    {
                        var day = DateOnly.FromDateTime(DateTime.Now);
                        var earned = GrowthRules.Advance(store.Load("claude", day), 36 * 3600, GrowthPeriod.Work, day);
                        store.Save(earned with { Bond = 300, TodaySeconds = 0 });
                        store.Save(store.Load("gemini", day) with { Food = 20, Water = 25, Energy = 15, Meals = 2 });
                        store.Save(store.Load("kimi", day) with { Coins = GrowthBalance.WishPrice, Water = 15 });
                    }
                    module = new GrowthModule(pet, data, diagnostics: true);
                    Check(module.Enabled && module.Profile("deepseek") is { Coins: 10, Meals: 1 } &&
                        module.Profile("gpt") is { Coins: 30, Meals: 0 }, "reload_keeps_independent_wallets");
                    settings = new AppSettingsWindow(pet, modelServices: OfflineServices(), voiceStudio: new NoVoice(),
                        extraPages: new[] { new PetSettingsPage("PetGrowth", L.T("角色养成", "Pet care"), module.CreatePage) })
                    { ShowActivated = false, ShowInTaskbar = false };
                    settings.Show();
                    await Settle(settings);
                    Click(settings, "SettingsNavPetGrowth");
                    await Settle(settings);
                    Check(Named<CheckBox>(settings, "GrowthEnabled").IsChecked == true &&
                        Named<Button>(settings, "GrowthEatMeal").IsVisible && Fits(settings), "settings_page_reflects_saved_bag");
                    Click(settings, "GrowthEatMeal");
                    Check(module.Profile("deepseek") is { Coins: 10, Meals: 0, Food: > 99 } &&
                        module.Profile("gpt") is { Coins: 30, Meals: 0, Food: 85 }, "eat_from_selected_wallet");
                    phase = language + "_focus";
                    Click(settings, "GrowthFocus");
                    Check(module.FocusRemaining > 0 && module.Working, "focus_without_model");
                    await Until(() => pet.CurrentSceneAction == "working", "focus_working_animation");
                    Click(settings, "GrowthNap");
                    Check(module.NapQueued && module.NapRemaining == 0, "nap_waits_for_work");
                    await Until(() => module.FocusRemaining < GrowthBalance.FocusSeconds, "focus_tick");
                    Check(module.FocusRemaining > 0 && module.Profile("deepseek") is { WorkSeconds: > 0 },
                        "focus_counts_down_and_earns_seconds");
                    await Settle(settings);
                    Capture(settings, "settings");
                    Click(settings, "GrowthFocus");
                    Check(!module.NapQueued && module.NapRemaining > 0 && module.FocusRemaining == 0, "queued_nap_starts");
                    await Until(() => pet.CurrentSceneAction == "idle", "rest_returns_to_idle");
                    Click(settings, "GrowthNap");
                    Check(!module.NapQueued && module.NapRemaining == 0, "wake_early");
                    Click(settings, "GrowthFocus");
                    pet.SelectSkin("gpt");
                    await Until(() => module.ActiveId == "gpt", "switch_character");
                    Check(module.FocusRemaining == 0 && module.Profile("gpt") is { Coins: 30, Meals: 0 }, "switch_stops_focus");
                    Check(Named<ComboBox>(settings, "GrowthCharacter").SelectedValue as string == "gpt", "view_follows_active_skin");
                    var enabled = Named<CheckBox>(settings, "GrowthEnabled");
                    enabled.IsChecked = false;
                    Check(!module.Enabled && !Named<Button>(settings, "GrowthFocus").IsVisible, "pause_hides_actions");
                    enabled.IsChecked = true;
                    Check(module.Enabled && module.Profile("deepseek") is { Coins: 10, Meals: 0 }, "pause_preserves_progress");
                    phase = language + "_collection";
                    pet.SelectSkin("claude");
                    await Until(() => pet.CurrentSkin.Id == "claude" && pet.IsScenePlaying, "collector_ready");
                    var collector = Named<ComboBox>(settings, "GrowthCharacter");
                    Check(collector.SelectedValue as string == "claude", "switch_to_collector");
                    Click(settings, "GrowthTabShop");
                    await Settle(settings);
                    Click(settings, "GrowthBuyDrink");
                    await Settle(settings);
                    Check(Named<Button>(settings, "GrowthUseDrink").IsEnabled && Fits(settings), "drink_can_be_used");
                    Click(settings, "GrowthUseDrink");
                    var theme = GrowthTheme.For("claude");
                    Check(module.Profile("claude") is { Drinks: 0, TriedDrink: true } &&
                        module.Feedback.Contains(theme.Cards[2].Title), "drink_earns_achievement");
                    Check(!Named<Button>(settings, "GrowthBuyWish2").IsEnabled &&
                        !Named<Button>(settings, "GrowthBuyWish3").IsEnabled, "wish_sequence_locked");
                    Click(settings, "GrowthBuyWish");
                    Click(settings, "GrowthBuyWish2");
                    Click(settings, "GrowthBuyWish3");
                    Check(module.Profile("claude") is { HasWish: true, Wish2Date: not null, Wish3Date: not null } &&
                        !Named<Button>(settings, "GrowthBuyWish3").IsEnabled, "wish_chain_complete");
                    await Settle(settings);
                    Capture(settings, "gifts");
                    Click(settings, "GrowthTabGear");
                    await Settle(settings);
                    foreach (var slot in new[] { "Toy", "Pillow", "Tool" })
                    {
                        Click(settings, "GrowthBuy" + slot);
                        Click(settings, "GrowthEquip" + slot);
                        Click(settings, "GrowthUnequip" + slot);
                        Click(settings, "GrowthEquip" + slot);
                    }
                    var complete = module.Profile("claude")!;
                    Check(complete is { ToyEquipped: true, PillowEquipped: true, ToolEquipped: true, Coins: 538 } &&
                        Enumerable.Range(0, GrowthCollection.CardCount).All(i => GrowthCollection.Unlocked(complete, i)),
                        "all_gear_and_achievements");
                    await Settle(settings);
                    Check(Fits(settings), "gear_fits");
                    Capture(settings, "gear");
                    Click(settings, "GrowthTabAlbum");
                    await Settle(settings);
                    Click(settings, "GrowthCard6");
                    await Settle(settings);
                    Check(Named<TextBlock>(settings, "GrowthCardStory").Text == theme.Cards[6].Story, "read_earned_story");
                    var foot = pet.VisibleFootPixels;
                    Click(settings, "GrowthPinCard6");
                    await Settle(settings);
                    Check(pet.DisplayedCareCard == 6 && module.Profile("claude")?.PinnedCard == 6 &&
                        pet.VisibleFootPixels == foot, "pin_without_moving_feet");
                    Check(Fits(settings), "album_fits");
                    Capture(settings, "album");
                    Capture(pet, "badge");
                    collector.SelectedValue = "deepseek";
                    Check(!Named<Button>(settings, "GrowthCard6").IsEnabled && pet.DisplayedCareCard == 6 &&
                        module.Profile("deepseek") is { PinnedCard: -1, HasTool: false, TriedDrink: false },
                        "viewing_another_bag_does_not_swap_badge");
                    collector.SelectedValue = "claude";
                    pet.SelectSkin("gpt");
                    await Until(() => pet.DisplayedCareCard == -1, "badge_hidden_on_switch");
                    pet.SelectSkin("claude");
                    await Until(() => pet.DisplayedCareCard == 6, "badge_restored_on_switch");
                    enabled.IsChecked = false;
                    Check(pet.DisplayedCareCard == -1, "pause_removes_badge");
                    enabled.IsChecked = true;
                    await Settle(settings);
                    Check(pet.DisplayedCareCard == 6 && module.Profile("claude") is
                        { PinnedCard: 6, ToolEquipped: true, ToyEquipped: true, PillowEquipped: true },
                        "progress_and_badge_reloaded");
                    Click(settings, "GrowthCard6");
                    await Settle(settings);
                    Click(settings, "GrowthUnpinCard");
                    Check(pet.DisplayedCareCard == -1 && module.Profile("claude")?.PinnedCard == -1,
                        "unpin_from_desktop");
                    phase = language + "_play";
                    await PlayChecks(pet, module, settings, Check, Capture);
                    phase = language + "_rooms";
                    await Rooms(pet, module, settings, Check, Capture);
                    phase = language + "_assistance";
                    await Assistance(pet, module, settings, Check, Capture);
                    CloseFixture();
                }
                phase = "done";
                Finish(true);
            }
            catch (Exception ex) { Finish(false, ex.GetType().Name + ": " + ex.Message); }
        };
        app.Run();
        // A renderer subprocess may still hold a temporary profile briefly after WPF shutdown.
        try { Live2DModelCatalog.CleanupOwnedDirectory(scratch.FullName, scratch.Parent!.FullName, prefix); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return result;
    }

    // Contact sheet of the actual bilingual inventory, for spotting missing,
    // clipped or mismatched illustrations without opening each shop by hand.
    private static Panel Catalog(IReadOnlyList<SkinInfo> skins)
    {
        var grid = new Grid { Width = L.Language == L.Chinese ? 1116 : 1350, Background = Ui.Brush("#F4F6F0") };
        string[] keys = ["meal", "drink", "toy", "pillow", "tool", "wish", "wish2", "wish3", "desk"];
        string[] headings = [L.T("角色", "Pet"), L.T("餐点", "Food"), L.T("饮品", "Drink"), L.T("玩具", "Toy"),
            L.T("寝具", "Bedding"), L.T("工作工具", "Tool"), L.T("第一心愿", "Wish 1"),
            L.T("第二心愿", "Wish 2"), L.T("第三心愿", "Wish 3"), L.T("摆件", "Decor")];
        void Cell(int row, int col, string text, FrameworkElement? icon)
        {
            var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            if (icon != null) stack.Children.Add(icon);
            var caption = Ui.Text(text, row == 0 ? 15 : 13, row == 0 ? "#FFFFFF" : "#214130", col == 0 || row == 0);
            caption.TextAlignment = TextAlignment.Center;
            caption.TextWrapping = TextWrapping.Wrap;
            caption.Margin = new Thickness(3, 3, 3, 3);
            stack.Children.Add(caption);
            var block = new Border
            {
                Child = stack, Padding = new Thickness(2, 7, 2, 7),
                Background = Ui.Brush(row == 0 ? "#27583E" : row % 2 == 0 ? "#F4F6F0" : "#FFFFFF")
            };
            Grid.SetRow(block, row);
            Grid.SetColumn(block, col);
            grid.Children.Add(block);
        }
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        for (int i = 0; i < headings.Length; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            Cell(0, i, headings[i], null);
        }
        for (int i = 0; i < skins.Count; i++)
        {
            var s = skins[i];
            var cast = GrowthCast.For(s.Id);
            var t = GrowthTheme.For(s.Id);
            string[] names = [cast.Meal, t.Drink, t.Toy, t.Pillow, t.Tool, cast.Wish, t.Wish2, t.Wish3,
                PlayIdentity.For(s.Id).Ornament];
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Cell(i + 1, 0, s.Name, new Image { Width = 58, Height = 58, Source = AssetLoader.Load(s.ImagePath, 116) });
            for (int j = 0; j < keys.Length; j++)
                Cell(i + 1, j + 1, names[j], GrowthArt.Icon(s.Id, keys[j], 52));
        }
        grid.Measure(new Size(grid.Width, double.PositiveInfinity));
        grid.Arrange(new Rect(grid.DesiredSize));
        return grid;
    }

    private static IEnumerable<DependencyObject> Walk(DependencyObject node)
    {
        yield return node;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
            foreach (var item in Walk(VisualTreeHelper.GetChild(node, i))) yield return item;
    }
    private static T Named<T>(Window window, string name) where T : FrameworkElement =>
        Walk(window).OfType<T>().FirstOrDefault(x => x.Name == name) ?? throw new InvalidOperationException("missing_" + name);
    private static bool Fits(Window window)
    {
        var elements = Walk(window).OfType<Control>().Where(c => c.Name.StartsWith("Growth", StringComparison.Ordinal) && c.IsVisible).ToArray();
        return elements.Length >= 8 && elements.All(c =>
        {
            double x = c.TransformToAncestor(window).Transform(new Point()).X;
            return c.ActualWidth > 0 && x >= -1 && x + c.ActualWidth <= window.ActualWidth + 1;
        });
    }
    private static void Click(Window window, string name)
    {
        var button = Named<Button>(window, name);
        if (!button.IsVisible || !button.IsEnabled || string.IsNullOrWhiteSpace(AutomationProperties.GetName(button)))
            throw new InvalidOperationException("unavailable_" + name);
        button.BringIntoView();
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
    private static async Task Settle(Window window)
    {
        await window.Dispatcher.InvokeAsync(window.UpdateLayout, DispatcherPriority.Render);
        await Task.Delay(70);
        window.UpdateLayout();
    }
    private static async Task Until(Func<bool> condition, string label)
    {
        var sw = Stopwatch.StartNew();
        while (!condition())
        {
            if (sw.Elapsed.TotalSeconds > 15) throw new TimeoutException(label);
            await Task.Delay(30);
        }
    }

    private static void Unexpected() => throw new InvalidOperationException("unexpected_navigation");
    private static DashboardModelServices OfflineServices() => new(
        (_, _) => Task.FromResult<IReadOnlyList<OllamaRunningModel>>(Array.Empty<OllamaRunningModel>()),
        _ => Task.FromResult<PetVoiceHealth?>(null),
        _ => Task.FromResult<IReadOnlyList<LocalGpuInfo>>(Array.Empty<LocalGpuInfo>()),
        ReadInstalledModels: (_, _) => Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>()),
        HasChatApiKey: _ => false, ReadChatApiModels: () => Array.Empty<string>());

    private sealed class NoVoice : IPetVoiceStudio
    {
        public Task<PetVoiceDesignSample> GenerateAsync(string skinId, string instruction, string text, string language, CancellationToken ct)
            => throw new InvalidOperationException();
        public Task PlayAsync(PetVoiceDesignSample sample, double volume, CancellationToken ct) => throw new InvalidOperationException();
        public void StopPlayback() { }
        public PetVoiceProfile Save(PetVoiceDesignSample sample, string? name = null) => throw new InvalidOperationException();
        public PetSavedVoiceInfo? ReadSavedVoice(string skinId) => null;
        public IReadOnlyList<PetSavedVoiceInfo> ListSavedVoices(string skinId) => Array.Empty<PetSavedVoiceInfo>();
        public PetSavedVoiceInfo RenameSavedVoice(string referenceId, string name) => throw new InvalidOperationException();
        public void DeleteSavedVoice(string referenceId) => throw new InvalidOperationException();
        public void Dispose() { }
    }
}
