using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace DesktopPet.TaskContinuity;

internal interface ITaskContinuitySettingsHost
{
    bool Enabled { get; }
    bool WorkCompanionEnabled { get; }
    bool WindowTitlesEnabled { get; }
    bool ScreenUnderstandingAvailable { get; }
    bool ScreenTasksEnabled { get; }
    event Action? Changed;
    void SetEnabled(bool enabled);
    void SetScreenTasksEnabled(bool enabled);
    IReadOnlyList<ContinuityItem> GetItems();
    bool UpdateItem(string id, ContinuityFeedback feedback);
    bool RemoveItem(string id);
}

internal sealed class TaskContinuitySettingsView : UserControl, IDisposable
{
    private readonly ITaskContinuitySettingsHost _host;
    private readonly CheckBox _enabled, _screenTasks;
    private readonly ListBox _list;
    private readonly TextBlock _prerequisite, _empty, _error, _deleteQuestion;
    private readonly WrapPanel _actions, _confirmDelete;
    private readonly Button _later, _mute, _done, _resume, _delete, _retry, _cancel;
    private string? _deleteId;
    private bool _rendering, _disposed;

    internal TaskContinuitySettingsView(ITaskContinuitySettingsHost host)
    {
        _host = host;
        var stack = new StackPanel { Margin = new Thickness(0, 0, 10, 4) };
        Content = new ScrollViewer { Content = stack, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        var preferences = Card(stack, L.T("待续事项", "Unfinished tasks"));
        string enableLabel = L.T("回到相关场景时提醒我继续", "Ask if I want to continue when I return");
        _enabled = new CheckBox { Name = "TaskContinuityEnabled", Content = Text(enableLabel),
            HorizontalContentAlignment = HorizontalAlignment.Stretch };
        AutomationProperties.SetName(_enabled, enableLabel);
        _enabled.Checked += Toggle; _enabled.Unchecked += Toggle;
        preferences.Children.Add(_enabled);
        string screenLabel = L.T("从屏幕理解中记住明确的个人待办", "Remember explicit to-dos from my on-screen task lists");
        _screenTasks = new CheckBox { Name = "TaskContinuityScreenTasks", Content = Text(screenLabel),
            HorizontalContentAlignment = HorizontalAlignment.Stretch };
        AutomationProperties.SetName(_screenTasks, screenLabel);
        _screenTasks.Checked += Toggle; _screenTasks.Unchecked += Toggle;
        preferences.Children.Add(_screenTasks);
        preferences.Children.Add(Text(L.T("事项简述保存在本机。生成提醒时会把该项简述发送给当前模型，使用 API 可能产生费用。",
            "Task summaries are stored locally. To suggest continuing, the pet sends the relevant summary to your selected model. API charges may apply.")));
        _prerequisite = Text("");
        _prerequisite.Name = "TaskContinuityPrerequisite"; preferences.Children.Add(_prerequisite);

        var tasks = Card(stack, L.T("已保存的事项", "Saved tasks"));
        _empty = Text(L.T("还没有待续事项。", "No saved tasks yet."));
        _empty.Name = "TaskContinuityEmpty"; tasks.Children.Add(_empty);
        _list = new ListBox { Name = "TaskContinuityList", MaxHeight = 330, Margin = new Thickness(0, 10, 0, 12),
            HorizontalContentAlignment = HorizontalAlignment.Stretch, SelectionMode = SelectionMode.Single };
        ScrollViewer.SetHorizontalScrollBarVisibility(_list, ScrollBarVisibility.Disabled);
        AutomationProperties.SetName(_list, L.T("已保存的事项", "Saved tasks"));
        _list.SelectionChanged += (_, _) => { if (!_rendering) { _deleteId = null; UpdateSelection(); } };
        tasks.Children.Add(_list);
        _actions = new WrapPanel(); tasks.Children.Add(_actions);
        _later = Button(_actions, "TaskContinuityLater", L.T("下次再提", "Remind me next time"), () => Apply(ContinuityFeedback.Later));
        _mute = Button(_actions, "TaskContinuityMute", L.T("别再提醒", "Stop reminding me"), () => Apply(ContinuityFeedback.Mute));
        _done = Button(_actions, "TaskContinuityDone", L.T("标为完成", "Mark done"), () => Apply(ContinuityFeedback.Done));
        _resume = Button(_actions, "TaskContinuityResume", L.T("恢复提醒", "Resume reminders"), () => Apply(ContinuityFeedback.Resume));
        _delete = Button(_actions, "TaskContinuityDelete", L.T("删除事项", "Delete task"), AskToDelete);
        _deleteQuestion = Text(L.T("从本机删除选中的事项？", "Delete the selected task from this device?"));
        tasks.Children.Add(_deleteQuestion);
        _confirmDelete = new WrapPanel(); tasks.Children.Add(_confirmDelete);
        _cancel = Button(_confirmDelete, "TaskContinuityCancelDelete", L.T("取消", "Cancel"), () =>
        {
            _deleteId = null; UpdateSelection(); _delete.Focus();
        });
        Button(_confirmDelete, "TaskContinuityConfirmDelete", L.T("确认删除", "Confirm deletion"), () =>
        {
            if (Selected is { } item && _deleteId == item.Id) Run(() => _host.RemoveItem(item.Id));
        });
        _error = Text(""); _error.Name = "TaskContinuityError"; _error.Foreground = Ui.Brush("#95432A");
        AutomationProperties.SetLiveSetting(_error, AutomationLiveSetting.Polite);
        tasks.Children.Add(_error);
        _retry = Button(tasks, "TaskContinuityRetry", L.T("重新读取", "Reload"), Render);
        _retry.HorizontalAlignment = HorizontalAlignment.Left;
        _host.Changed += Changed;
        IsVisibleChanged += (_, _) => { if (IsVisible) Render(); };
    }

    private ContinuityItem? Selected => (_list.SelectedItem as ListBoxItem)?.Tag as ContinuityItem;

    private void AskToDelete()
    {
        _deleteId = Selected?.Id;
        UpdateSelection();
        if (_deleteId != null) _cancel.Focus();
    }

    private void Toggle(object sender, RoutedEventArgs args)
    {
        if (_rendering || _disposed) return;
        bool screen = sender == _screenTasks;
        bool enabled = ((CheckBox)sender).IsChecked == true;
        Run(() =>
        {
            if (screen) _host.SetScreenTasksEnabled(enabled); else _host.SetEnabled(enabled);
            return true;
        });
    }

    private void Apply(ContinuityFeedback feedback)
    {
        if (Selected is { } item) Run(() => _host.UpdateItem(item.Id, feedback));
    }

    private void Run(Func<bool> operation)
    {
        if (_disposed) return;
        _deleteId = null;
        try
        {
            bool changed = operation();
            Render();
            if (!changed) Error(L.T("该事项已变更，请重新选择。", "This task has changed. Select it again."));
        }
        catch (Exception ex) when (!GraphicsFailure.IsFatal(ex))
        {
            Render();
            Error(L.T("未能保存，请检查本机存储权限后重试。", "Could not save the change. Check local storage permissions and retry."));
        }
    }

    private void Changed()
    {
        if (_disposed || Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;
        if (!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(new Action(Changed)); return; }
        if (IsVisible) Render();
    }

    private void Render()
    {
        if (_disposed || _rendering) return;
        _rendering = true;
        try
        {
            _enabled.IsChecked = _host.Enabled;
            _screenTasks.IsChecked = _host.ScreenTasksEnabled;
            _screenTasks.Visibility = _host.ScreenUnderstandingAvailable ? Visibility.Visible : Visibility.Collapsed;
            _screenTasks.IsEnabled = _host.Enabled && _host.ScreenUnderstandingAvailable;
            _prerequisite.Text = !_host.WorkCompanionEnabled
                ? L.T("要接收提醒，请在「主动陪伴」开启陪伴、前台应用观察和对应场景。若已暂停，请先恢复。",
                    "To receive reminders, enable Proactive companion, foreground app observation, and the relevant context. Resume companionship if paused.")
                : L.T("要在浏览器或编辑器中接着做，请在「主动陪伴」中开启「窗口标题」。",
                    "To resume work in a browser or editor, turn on Window titles under Proactive companion.");
            _prerequisite.Visibility = _host.Enabled && (!_host.WorkCompanionEnabled || !_host.WindowTitlesEnabled)
                ? Visibility.Visible : Visibility.Collapsed;
            var items = _host.GetItems();
            var current = _list.Items.Cast<ListBoxItem>().Select(row => (ContinuityItem)row.Tag);
            if (!current.SequenceEqual(items))
            {
                string? selected = Selected?.Id;
                _list.Items.Clear();
                foreach (var item in items)
                {
                    string label = item.Summary + " · " + item.App + " · " + StateLabel(item.State);
                    var row = new ListBoxItem { Tag = item, Content = Text(label), HorizontalContentAlignment = HorizontalAlignment.Stretch };
                    AutomationProperties.SetName(row, label);
                    _list.Items.Add(row);
                    if (item.Id == selected) _list.SelectedItem = row;
                }
            }
            _empty.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            _list.Visibility = items.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            _retry.Visibility = Visibility.Collapsed;
            Error("");
        }
        catch (Exception ex) when (!GraphicsFailure.IsFatal(ex))
        {
            // Never keep another scope’s records on screen after a failed switch.
            _deleteId = null; _list.Items.Clear(); _list.Visibility = _empty.Visibility = Visibility.Collapsed;
            Error(L.T("无法读取事项。请检查本机存储权限后重新读取。", "Could not read tasks. Check local storage permissions and reload."));
            _retry.Visibility = Visibility.Visible;
        }
        finally { _rendering = false; UpdateSelection(); }
    }

    private void UpdateSelection()
    {
        var item = Selected;
        if (_deleteId != item?.Id) _deleteId = null;
        bool confirm = _deleteId != null;
        _actions.Visibility = _list.HasItems && !confirm ? Visibility.Visible : Visibility.Collapsed;
        _confirmDelete.Visibility = _deleteQuestion.Visibility = confirm ? Visibility.Visible : Visibility.Collapsed;
        _later.IsEnabled = item?.State == ContinuityState.Open;
        _mute.IsEnabled = item?.State is ContinuityState.Open or ContinuityState.Snoozed;
        _done.IsEnabled = item != null && item.State != ContinuityState.Completed;
        _resume.IsEnabled = item != null && item.State != ContinuityState.Open;
        _delete.IsEnabled = item != null;
    }

    private void Error(string message)
    {
        _error.Text = message;
        _error.Visibility = message.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private static string StateLabel(ContinuityState state) => state switch
    {
        ContinuityState.Snoozed => L.T("下次再提", "Deferred"),
        ContinuityState.Muted => L.T("已关闭提醒", "Reminders off"),
        ContinuityState.Completed => L.T("已完成", "Done"),
        _ => L.T("待继续", "Open")
    };

    private static StackPanel Card(Panel parent, string heading)
    {
        var body = new StackPanel();
        body.Children.Add(Ui.Text(heading, 18, "#294A35", true));
        parent.Children.Add(new Border { Child = body, Background = Ui.Brush("#FFFFFF"), BorderBrush = Ui.Brush("#DCE5DB"),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Padding = new Thickness(18), Margin = new Thickness(0, 0, 0, 14) });
        return body;
    }

    private static TextBlock Text(string value)
    {
        var text = Ui.Text(value, 13, "#465E4C");
        text.TextWrapping = TextWrapping.Wrap; text.Margin = new Thickness(0, 5, 0, 5);
        return text;
    }

    private static Button Button(Panel panel, string name, string label, Action action)
    {
        var button = Ui.Button(label, (_, _) => action());
        button.Name = name; button.Margin = new Thickness(0, 0, 8, 8);
        AutomationProperties.SetName(button, label); panel.Children.Add(button);
        return button;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true; _host.Changed -= Changed;
    }
}
