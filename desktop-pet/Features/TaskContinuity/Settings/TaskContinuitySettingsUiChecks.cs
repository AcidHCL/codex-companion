using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace DesktopPet.TaskContinuity;

internal static class TaskContinuitySettingsUiChecks
{
    internal static int Run()
    {
        string languageBefore = L.Language;
        var checks = new List<string>();
        var app = new Application { Resources = Ui.CreateResources(), ShutdownMode = ShutdownMode.OnExplicitShutdown };
        void Check(bool value, string label) { if (!value) throw new InvalidOperationException(label); checks.Add(label); }
        int exit = 1;
        app.Startup += (_, _) =>
        {
            string? error = null;
            try
            {
                CheckOptions(Check);
                foreach (string language in new[] { L.Chinese, L.English })
                {
                    L.Initialize(language);
                    var host = new FixtureHost();
                    using var view = new TaskContinuitySettingsView(host);
                    var window = new Window { Title = "Task settings fixture", Content = view, Width = 780, Height = 580,
                        ShowActivated = false, ShowInTaskbar = false, Background = Ui.Brush("#F4F6F0") };
                    try
                    {
                        window.Show(); window.UpdateLayout();
                        var master = Find<CheckBox>(window, "TaskContinuityEnabled");
                        var screen = Find<CheckBox>(window, "TaskContinuityScreenTasks");
                        var list = Find<ListBox>(window, "TaskContinuityList");
                        var hint = Find<TextBlock>(window, "TaskContinuityPrerequisite");
                        var errorLine = Find<TextBlock>(window, "TaskContinuityError");
                        Check(!host.Enabled && host.Writes == 0 && !list.HasItems && master.IsChecked == false,
                            "readonly_default_off_" + language);
                        master.IsChecked = true;
                        Check(host.Enabled && !host.WorkCompanionEnabled && hint.IsVisible, "requires_first_layer_" + language);
                        Check(screen.IsChecked == false && screen.IsEnabled, "screen_task_discovery_is_separate_opt_in_" + language);
                        screen.IsChecked = true;
                        Check(host.Enabled && host.ScreenTasksEnabled, "screen_opt_in_saved_separately_" + language);
                        host.ScreenUnderstandingAvailable = false; host.Notify();
                        Check(!screen.IsVisible && !screen.IsEnabled && host.ScreenTasksEnabled && master.IsChecked == true,
                            "no_screen_module_hides_control_without_erasing_its_preference_" + language);
                        host.ScreenUnderstandingAvailable = true; host.Notify();
                        Check(screen.IsVisible && screen.IsEnabled && screen.IsChecked == true, "screen_module_restores_saved_choice_" + language);
                        host.WorkCompanionEnabled = true; host.Notify();
                        Check(hint.IsVisible && hint.Text.Contains(L.T("窗口标题", "Window titles"), StringComparison.Ordinal),
                            "multipurpose_apps_need_window_titles_" + language);
                        host.WindowTitlesEnabled = true; host.AddTask();
                        Check(!hint.IsVisible && list.HasItems && list.SelectedIndex == -1, "scope_items_without_implicit_selection_" + language);
                        list.SelectedIndex = 0;
                        var mute = Find<Button>(window, "TaskContinuityMute");
                        Check(mute.IsEnabled && AutomationProperties.GetName(mute) == L.T("别再提醒", "Stop reminding me"),
                            "accessible_localized_action_" + language);
                        Click(window, "TaskContinuityLater");
                        Check(host.Item?.State == ContinuityState.Snoozed && !Find<Button>(window, "TaskContinuityLater").IsEnabled,
                            "defer_once_" + language);
                        Click(window, "TaskContinuityMute"); master.IsChecked = false;
                        Check(host.Item?.State == ContinuityState.Muted && Find<Button>(window, "TaskContinuityResume").IsEnabled,
                            "muted_items_still_manageable_when_disabled_" + language);
                        Click(window, "TaskContinuityResume"); Click(window, "TaskContinuityDone");
                        Check(host.Item?.State == ContinuityState.Completed, "restore_and_complete_" + language);
                        Click(window, "TaskContinuityDelete"); Click(window, "TaskContinuityCancelDelete");
                        Check(host.Item != null && !Find<Button>(window, "TaskContinuityConfirmDelete").IsVisible,
                            "cancel_keeps_task_" + language);
                        host.FailSave = true; master.IsChecked = true;
                        Check(!host.Enabled && master.IsChecked == false && errorLine.IsVisible, "unsaved_toggle_restored_" + language);
                        host.FailSave = false; host.FailRead = true; host.Notify();
                        Check(!list.HasItems && errorLine.IsVisible && Find<Button>(window, "TaskContinuityRetry").IsVisible,
                            "read_failure_hides_previous_scope_and_allows_retry_" + language);
                        host.FailRead = false; Click(window, "TaskContinuityRetry");
                        list.SelectedIndex = 0; Click(window, "TaskContinuityDelete"); Click(window, "TaskContinuityConfirmDelete");
                        Check(host.Item == null && !list.HasItems && Find<TextBlock>(window, "TaskContinuityEmpty").IsVisible,
                            "confirmed_removal_updates_empty_state_" + language);
                        Check(((ScrollViewer)view.Content).ScrollableWidth == 0, "no_horizontal_scroll_at_minimum_width_" + language);
                        view.Dispose(); host.AddTask();
                        Check(!list.HasItems, "disposed_settings_unsubscribed_" + language);
                    }
                    finally { window.Close(); }
                }
                exit = 0;
            }
            catch (Exception ex) { error = ex.GetType().Name + ": " + ex.Message; }
            finally
            {
                L.Initialize(languageBefore);
                File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "task-continuity-ui-validation.json"),
                    JsonSerializer.Serialize(new { passed = exit == 0, version = AppVersion.Number, assertions = checks.Count, checks, error }));
                app.Shutdown(exit);
            }
        };
        app.Run(); return exit;
    }

    private static void CheckOptions(Action<bool, string> check)
    {
        string directory = Directory.CreateTempSubdirectory("pet-continuity-options-").FullName;
        string file = Path.Combine(directory, "options.json");
        try
        {
            var options = new TaskContinuityOptionsStore(file);
            check(!options.Load() && !File.Exists(file), "missing_preferences_stay_off_without_writing");
            options.Save(true);
            check(new TaskContinuityOptionsStore(file).Load(), "enabled_preference_restored");
            check(!options.LoadScreenTasks(), "screen_learning_default_off");
            options.SaveScreenTasks(true);
            check(options.Load() && options.LoadScreenTasks(), "saving_screen_preference_preserves_master");
            options.Save(false);
            check(!options.Load() && options.LoadScreenTasks(), "disabled_preference_restored");
            File.WriteAllText(file, "{");
            check(!options.Load(), "malformed_preference_stays_off");
        }
        finally { File.Delete(file); Directory.Delete(directory); }
    }

    private sealed class FixtureHost : ITaskContinuitySettingsHost
    {
        public bool Enabled { get; private set; }
        public bool WorkCompanionEnabled { get; set; }
        public bool WindowTitlesEnabled { get; set; }
        public bool ScreenUnderstandingAvailable { get; set; } = true;
        public bool ScreenTasksEnabled { get; private set; }
        public event Action? Changed;
        internal ContinuityItem? Item;
        internal bool FailRead, FailSave;
        internal int Writes;
        internal void AddTask()
        {
            Item = new("fixture-id", L.T("比较两篇论文", "Compare two papers"), "fixture-editor", true,
                ContinuityState.Open, DateTimeOffset.UtcNow, 1);
            Notify();
        }
        internal void Notify() => Changed?.Invoke();
        public IReadOnlyList<ContinuityItem> GetItems() => FailRead ? throw new IOException("fixture") :
            Item is { } item ? new[] { item } : Array.Empty<ContinuityItem>();
        public void SetEnabled(bool enabled)
        { if (FailSave) throw new IOException("fixture"); Enabled = enabled; Writes++; Notify(); }
        public void SetScreenTasksEnabled(bool enabled) { ScreenTasksEnabled = enabled; Notify(); }
        public bool UpdateItem(string id, ContinuityFeedback feedback)
        {
            if (Item == null || Item.Id != id) return false;
            Item = Item with { State = feedback switch { ContinuityFeedback.Later => ContinuityState.Snoozed,
                ContinuityFeedback.Mute => ContinuityState.Muted, ContinuityFeedback.Done => ContinuityState.Completed, _ => ContinuityState.Open } };
            Notify(); return true;
        }
        public bool RemoveItem(string id)
        { if (Item?.Id != id) return false; Item = null; Notify(); return true; }
    }

    private static T Find<T>(DependencyObject root, string name) where T : FrameworkElement
        => Descendants(root).OfType<T>().First(element => element.Name == name);

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        yield return root;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            foreach (var element in Descendants(VisualTreeHelper.GetChild(root, i))) yield return element;
    }

    private static void Click(Window window, string name)
    {
        var button = Find<Button>(window, name);
        if (!button.IsEnabled || !button.IsVisible) throw new InvalidOperationException("Unavailable control " + name);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
}
