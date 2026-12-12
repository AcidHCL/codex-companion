using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace DesktopPet;

internal static class SceneAnimationLibrary
{
    internal static SceneAnimationPack? FindSelected(string skin, string id, out IReadOnlyList<string> issues)
    {
        // Starting or restoring one pet must not validate the media of every other skin.
        if (!BundledSceneAnimations.IsBuiltIn(id))
            return Load(out issues, includeBuiltIns: false).FirstOrDefault(p => p.Id == id && p.SkinId == skin);
        issues = Array.Empty<string>();
        try { return BundledSceneAnimations.FindForSkin(skin, id); }
        catch (Exception ex) when (!GraphicsFailure.IsFatal(ex)) { issues = new[] { ex.Message }; return null; }
    }

    public static IReadOnlyList<SceneAnimationPack> Load(out IReadOnlyList<string> issues, bool includeBuiltIns = true)
    {
        var catalog = new SceneAnimationCatalog();
        var result = new List<SceneAnimationPack>(catalog.Load(out var importedIssues));
        var errors = new List<string>(importedIssues);
        if (includeBuiltIns)
        {
            int position = 0;
            foreach (var definition in BundledSceneAnimations.Packs)
            {
                try
                {
                    if (BundledSceneAnimations.FindForSkin(definition.Skin, definition.Id) is { } builtIn)
                        result.Insert(position++, builtIn);
                }
                catch (Exception ex) when (!GraphicsFailure.IsFatal(ex)) { errors.Add(definition.Id + " · " + ex.Message); }
            }
        }
        string samples = Path.Combine(AppContext.BaseDirectory, "assets", "scene-samples");
        if (Directory.Exists(samples))
        {
            foreach (string file in Directory.EnumerateFiles(samples, "*.petanim.json", SearchOption.AllDirectories).Take(64))
            {
                try
                {
                    string name = Path.GetFileName(file)[..^".petanim.json".Length];
                    string id = "sample-scene-" + string.Concat(name.Where(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'));
                    result.Add(catalog.Validate(file, id));
                }
                catch (Exception ex) { errors.Add(Path.GetFileName(file) + L.T("：", ": ") + ex.Message); }
            }
        }
        issues = errors.AsReadOnly();
        return result.AsReadOnly();
    }
}

internal sealed class SceneAnimationLibraryWindow : Window
{
    private readonly PetWindow _pet;
    private readonly ListBox _packs;
    private readonly ComboBox _actions;
    private readonly TextBlock _status, _details;
    private readonly Button _import, _select, _preview, _stop, _clear, _redrawn, _classic;
    private readonly CheckBox _automatic;
    private readonly WrapPanel _versions;
    private string _listedSkin;
    private bool _working, _syncing;

    public SceneAnimationLibraryWindow(PetWindow pet)
    {
        _pet = pet;
        _listedSkin = pet.CurrentSkin.Id;
        Title = AppVersion.WindowTitle(L.T("场景动画", "Scene animations"));
        Width = 720; Height = 780; MinWidth = 650; MinHeight = 730;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Ui.Brush("#F4F6F0");
        var root = new Grid { Margin = new Thickness(26) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var header = new StackPanel();
        var version = Ui.VersionLabel(); version.Margin = new Thickness(0, 0, 0, 7); header.Children.Add(version);
        header.Children.Add(Ui.Text(L.T("场景动画", "Scene animations"), 26, "#203E2C", true));
        header.Margin = new Thickness(0, 0, 0, 16); root.Children.Add(header);
        _packs = new ListBox { DisplayMemberPath = "Name", BorderBrush = Ui.Brush("#D3DFCF"), BorderThickness = new Thickness(1), Padding = new Thickness(8), FontSize = 15 };
        Grid.SetRow(_packs, 1); root.Children.Add(_packs);

        var footer = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
        _details = Ui.Text("", 12, "#597D61"); _details.TextWrapping = TextWrapping.Wrap; _details.LineHeight = 20;
        footer.Children.Add(_details);
        _automatic = new CheckBox { Content = L.T("按任务和移动状态自动播放动作", "Play actions automatically for tasks and movement"), Margin = new Thickness(0, 10, 0, 10) };
        _automatic.Checked += (_, _) => { if (!_syncing) _pet.SetSceneAuto(true); };
        _automatic.Unchecked += (_, _) => { if (!_syncing) _pet.SetSceneAuto(false); };
        footer.Children.Add(_automatic);
        var previewRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        _actions = new ComboBox { Width = 195, MinHeight = 35, DisplayMemberPath = "Label", VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(8, 3, 8, 3) };
        previewRow.Children.Add(_actions);
        _preview = Ui.Button(L.T("预览动作", "Preview action"), async (_, _) => await PreviewAsync()); _preview.Margin = new Thickness(10, 0, 0, 0);
        _stop = Ui.Button(L.T("结束预览并恢复状态", "Stop preview and restore state"), (_, _) => { _pet.StopScenePreview(); RefreshState(); }); _stop.Margin = new Thickness(10, 0, 0, 0);
        previewRow.Children.Add(_preview); previewRow.Children.Add(_stop); footer.Children.Add(previewRow);
        _status = Ui.Text("", 12, "#597D61"); _status.TextWrapping = TextWrapping.Wrap; _status.MaxHeight = 80; _status.Margin = new Thickness(0, 0, 0, 12); footer.Children.Add(_status);
        var buttons = new WrapPanel();
        _import = Ui.Button(L.T("导入动画包…", "Import animation pack…"), async (_, _) => await ImportAsync());
        _select = Ui.Button(L.T("使用选中动画包", "Use selected pack"), async (_, _) => await SelectAsync()); _select.Margin = new Thickness(10, 0, 0, 0);
        _clear = Ui.Button(L.T("恢复角色默认状态", "Restore character defaults"), (_, _) => { _pet.ClearScenePack(); RefreshState(); }); _clear.Margin = new Thickness(10, 0, 0, 0);
        buttons.Children.Add(_import); buttons.Children.Add(_select); buttons.Children.Add(_clear); footer.Children.Add(buttons);
        _versions = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        _redrawn = Ui.Button(L.T("使用 24 FPS 重绘版", "Use 24 FPS redrawn animations"), async (_, _) => await SelectBuiltInAsync(BundledSceneAnimations.DeepSeekRedrawnId));
        _classic = Ui.Button(L.T("回到旧版动画", "Use classic animations"), async (_, _) => await SelectBuiltInAsync(BundledSceneAnimations.DeepSeekClassicId));
        _classic.Margin = new Thickness(10, 0, 0, 0);
        _versions.Children.Add(_redrawn); _versions.Children.Add(_classic); footer.Children.Add(_versions);
        var help = Ui.Text(L.T("要让角色实际跳跃或攀爬，请使用移动控制或在聊天中提出请求。", "For actual jumps or climbing, use the movement controls or ask in chat."), 11, "#7B8D78");
        help.TextWrapping = TextWrapping.Wrap; help.LineHeight = 18; help.Margin = new Thickness(0, 12, 0, 0); footer.Children.Add(help);
        Grid.SetRow(footer, 2); root.Children.Add(footer); Content = root;
        _packs.SelectionChanged += (_, _) => RefreshSelection();
        _packs.MouseDoubleClick += async (_, _) => await SelectAsync();
        _actions.SelectionChanged += (_, _) => RefreshButtons();
        _pet.SettingsChanged += OnPetChanged;
        Closed += (_, _) => _pet.SettingsChanged -= OnPetChanged;
        RefreshList();
    }

    private void RefreshList(string? selectedId = null)
    {
        var packs = SceneAnimationLibrary.Load(out var issues);
        _packs.ItemsSource = packs;
        _packs.SelectedItem = packs.FirstOrDefault(pack => pack.Id == (selectedId ?? _pet.CurrentScenePack?.Id)) ??
            packs.FirstOrDefault(pack => MatchesSkin(pack)) ?? packs.FirstOrDefault();
        RefreshSelection();
        _status.Text = issues.Count > 0 ? issues[0] : packs.Count == 0 ? L.T("还没有动画包。导入后可以在桌宠上预览。", "No animation packs yet. Import one to preview it on the pet.") : _pet.SceneStatus;
    }

    private bool MatchesSkin(SceneAnimationPack pack) => string.Equals(pack.SkinId, _pet.CurrentSkin.Id, StringComparison.OrdinalIgnoreCase);
    private void RefreshSelection()
    {
        string? oldAction = (_actions.SelectedItem as ActionChoice)?.Id;
        if (_packs.SelectedItem is SceneAnimationPack pack)
        {
            _details.Text = (MatchesSkin(pack) ? L.T("适配当前角色：", "Compatible with current character: ") + _pet.CurrentSkin.Name : L.T("此包适配 ", "This pack is for ") + pack.SkinId + L.T("，当前角色为 ", "; the current character is ") + _pet.CurrentSkin.Name + L.T("（", " (") + _pet.CurrentSkin.Id + L.T("）。请先切换到匹配角色。", "). Switch to the matching character first.")) +
                L.T("\n动作：", "\nActions: ") + string.Join(L.T("、", ", "), pack.Actions.Keys.Select(ActionLabel));
            var choices = pack.Actions.Keys.Select(id => new ActionChoice(id, ActionLabel(id))).ToArray();
            _actions.ItemsSource = choices;
            _actions.SelectedItem = choices.FirstOrDefault(item => item.Id == oldAction) ?? choices.FirstOrDefault();
        }
        else { _details.Text = L.T("当前角色：", "Current character: ") + _pet.CurrentSkin.Name; _actions.ItemsSource = null; }
        RefreshState();
    }

    private void RefreshState()
    {
        _syncing = true;
        _automatic.IsChecked = BundledSceneAnimations.IsBuiltIn(_pet.CurrentScenePack?.Id) || _pet.Settings.SceneAutoEnabled;
        _syncing = false;
        _status.Text = _pet.SceneStatus;
        RefreshButtons();
    }

    private void RefreshButtons()
    {
        bool ready = !_working && !_pet.IsSceneLoading;
        bool compatible = _packs.SelectedItem is SceneAnimationPack pack && MatchesSkin(pack);
        _import.IsEnabled = !_working;
        _select.IsEnabled = ready && compatible;
        _preview.IsEnabled = ready && compatible && _actions.SelectedItem is ActionChoice;
        _stop.IsEnabled = _pet.IsScenePlaying;
        bool builtIn = BundledSceneAnimations.IsBuiltIn(_pet.CurrentScenePack?.Id);
        _clear.IsEnabled = ready && _pet.CurrentScenePack != null && !builtIn;
        _automatic.IsEnabled = ready && !builtIn;
        _versions.Visibility = _pet.CurrentSkin.Id == "deepseek" ? Visibility.Visible : Visibility.Collapsed;
        _redrawn.IsEnabled = ready && _pet.CurrentSkin.Id == "deepseek" && _pet.CurrentScenePack?.Id != BundledSceneAnimations.DeepSeekRedrawnId;
        _classic.IsEnabled = ready && _pet.CurrentSkin.Id == "deepseek" && _pet.CurrentScenePack?.Id != BundledSceneAnimations.DeepSeekClassicId;
    }

    private async Task SelectBuiltInAsync(string id)
    {
        if (_working || _pet.IsSceneLoading || _pet.CurrentSkin.Id != "deepseek") return;
        _packs.SelectedItem = _packs.Items.Cast<SceneAnimationPack>().FirstOrDefault(pack => pack.Id == id);
        await SelectAsync();
    }

    private void OnPetChanged()
    {
        if (_listedSkin != _pet.CurrentSkin.Id)
        {
            _listedSkin = _pet.CurrentSkin.Id;
            var choices = _packs.Items.Cast<SceneAnimationPack>();
            string? preferred = _listedSkin == "deepseek" ? _pet.Settings.DeepSeekAnimationPackId : null;
            _packs.SelectedItem = choices.FirstOrDefault(p => MatchesSkin(p) && p.Id == preferred) ??
                choices.FirstOrDefault(MatchesSkin);
        }
        RefreshSelection();
    }

    private async Task ImportAsync()
    {
        if (_working) return;
        var picker = new Microsoft.Win32.OpenFileDialog { Title = AppVersion.WindowTitle(L.T("选择场景动画清单", "Select a scene animation manifest")), Filter = L.T("桌宠动画包 (*.petanim.json)|*.petanim.json", "Pet animation pack (*.petanim.json)|*.petanim.json"), CheckFileExists = true, Multiselect = false };
        if (picker.ShowDialog(this) != true) return;
        _working = true; RefreshButtons(); _status.Text = L.T("正在检查并复制动画资源…", "Checking and copying animation assets…");
        try
        {
            var pack = await new SceneAnimationCatalog().ImportAsync(picker.FileName);
            RefreshList(pack.Id);
            _status.Text = L.T("已导入 ", "Imported ") + pack.Name + (MatchesSkin(pack) ? L.T("，可以选择使用或预览。", ". Select it to use or preview it.") : L.T("。请先切换到适配角色 ", ". First switch to the compatible character ") + pack.SkinId + L.T("。", "."));
        }
        catch (Exception ex) { _status.Text = L.T("导入失败：", "Import failed: ") + ex.Message; Program.Log(ex); }
        finally { _working = false; RefreshButtons(); }
    }

    private async Task SelectAsync()
    {
        if (_working || _pet.IsSceneLoading || _packs.SelectedItem is not SceneAnimationPack pack || !MatchesSkin(pack)) return;
        _working = true; RefreshButtons();
        try { _pet.Show(); await _pet.SelectScenePackAsync(pack); _status.Text = _pet.SceneStatus; }
        catch (Exception ex) { _status.Text = L.T("加载失败：", "Loading failed: ") + ex.Message; Program.Log(ex); }
        finally { _working = false; RefreshButtons(); }
    }

    private async Task PreviewAsync()
    {
        if (_working || _pet.IsSceneLoading || _packs.SelectedItem is not SceneAnimationPack pack || !MatchesSkin(pack) || _actions.SelectedItem is not ActionChoice action) return;
        _working = true; RefreshButtons();
        try
        {
            _pet.Show();
            if (_pet.CurrentScenePack?.Id != pack.Id && !await _pet.SelectScenePackAsync(pack)) { _status.Text = _pet.SceneStatus; return; }
            await _pet.PreviewSceneAsync(action.Id); _status.Text = _pet.SceneStatus;
        }
        catch (Exception ex) { _status.Text = L.T("预览失败：", "Preview failed: ") + ex.Message; Program.Log(ex); }
        finally { _working = false; RefreshButtons(); }
    }

    private sealed record ActionChoice(string Id, string Label);
    private static string ActionLabel(string id) => id switch
    {
        "sing" => L.T("唱 Let Me Go（含音乐）", "Sing Let Me Go (with music)"), "working" => L.T("工作中", "Working"), "attention" => L.T("需要关注", "Needs attention"), "complete" => L.T("任务完成", "Task complete"),
        "walk" => L.T("行走", "Walking"), "walk-left" => L.T("向左行走", "Walk left"), "walk-right" => L.T("向右行走", "Walk right"), "drag" => L.T("拎起与挣扎", "Picked up & struggling"),
        "fall" => L.T("下落", "Falling"), "land" => L.T("落地缓冲", "Landing"), "jump" => L.T("跳跃", "Jumping"), "idle" => L.T("待机", "Idle"),
        "jump-left" => L.T("向左跳跃", "Jump left"), "jump-right" => L.T("向右跳跃", "Jump right"), "climb-left" => L.T("向左侧攀爬", "Climb left"), "climb-right" => L.T("向右侧攀爬", "Climb right"),
        "climb-top-left" => L.T("向左翻上窗口", "Pull onto window to the left"), "climb-top-right" => L.T("向右翻上窗口", "Pull onto window to the right"), _ => PetPerformanceCatalog.Label(id)
    };
}
