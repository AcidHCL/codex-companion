using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace DesktopPet.PetGrowth;

internal sealed partial class GrowthModule
{
    private readonly HashSet<GrowthView> _views = new();
    internal Window? PanelWindow { get; private set; }
    private bool _panelExpanded;

    internal FrameworkElement CreatePage()
    {
        var view = new GrowthView(this) { Margin = new Thickness(0, 0, 10, 6) };
        view.IsVisibleChanged += (_, _) =>
        {
            if (view.IsVisible && !_disposed) { _views.Add(view); view.Refresh(); }
            else _views.Remove(view);
        };
        view.Unloaded += (_, _) => _views.Remove(view);
        return new ScrollViewer
        {
            Content = view, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
    }

    private void RefreshViews()
    {
        if (PanelWindow != null && Enabled && !_panelExpanded)
        {
            _panelExpanded = true;
            PanelWindow.Height = Math.Min(790, SystemParameters.WorkArea.Height);
            var area = SystemParameters.WorkArea;
            if (area.Contains(new Point(PanelWindow.Left, PanelWindow.Top)))
                PanelWindow.Top = Math.Max(area.Top, Math.Min(PanelWindow.Top, area.Bottom - PanelWindow.Height));
        }
        foreach (var view in _views.ToArray()) view.Refresh();
    }

    private void ShowPanel()
    {
        if (_disposed) return;
        if (PanelWindow == null)
        {
            var body = new DockPanel { Margin = new Thickness(18, 14, 10, 10) };
            var version = Ui.VersionLabel();
            version.Margin = new Thickness(0, 0, 0, 10);
            DockPanel.SetDock(version, Dock.Top);
            body.Children.Add(version);
            body.Children.Add(CreatePage());
            _panelExpanded = Enabled;
            PanelWindow = new Window
            {
                Title = AppVersion.WindowTitle(L.T("角色养成", "Pet care")), Content = body,
                WindowStartupLocation = WindowStartupLocation.CenterScreen, Background = Ui.Brush("#F4F6F0"),
                Width = Math.Min(620, SystemParameters.WorkArea.Width), MinWidth = 420, MinHeight = 340,
                Height = Math.Min(Enabled ? 790 : 420, SystemParameters.WorkArea.Height),
                ShowInTaskbar = true, ShowActivated = true
            };
            var window = PanelWindow;
            window.Closed += (_, _) => PanelWindow = null;
            window.PreviewKeyDown += (_, e) =>
            {
                if (e.Key == Key.Escape && e.OriginalSource is not ComboBox { IsDropDownOpen: true })
                { e.Handled = true; window.Close(); }
            };
            window.Show();
        }
        if (PanelWindow.WindowState == WindowState.Minimized) PanelWindow.WindowState = WindowState.Normal;
        PanelWindow.Activate();
    }

    private Window DialogOwner() => Application.Current.Windows.OfType<Window>()
        .FirstOrDefault(w => w.IsActive) ?? PanelWindow ?? _pet;

    private void FileAction(string id, Action<SkinInfo> operation)
    {
        var skin = Skins.FirstOrDefault(s => s.Id == id);
        if (skin == null || _session == null || _disposed || _diagnostics) return;
        try
        {
            Error = "";
            operation(skin);
        }
        catch (Exception ex) when (!GraphicsFailure.IsFatal(ex)) { Report(ex); }
        RefreshViews();
    }

    internal void Backup(string id) => FileAction(id, skin =>
    {
        var picker = new SaveFileDialog
        {
            Title = L.T("备份养成存档", "Back up pet save") + " · " + skin.Name,
            Filter = "JSON (*.json)|*.json", DefaultExt = ".json", AddExtension = true,
            FileName = $"pet-{skin.Id}-{DateTime.Today:yyyyMMdd}.json", OverwritePrompt = true
        };
        if (picker.ShowDialog(DialogOwner()) != true || _session == null) return;
        Activity();
        if (_session == null) return;
        string target = Path.GetFullPath(picker.FileName);
        if (string.Equals(target, OptionsFile, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(Path.GetExtension(target), ".json", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(L.T("请选择独立的 JSON 备份文件。", "Choose a separate JSON backup file."));
        File.WriteAllText(target, _session.Export(skin.Id));
        FeedbackSkinId = id; Feedback = L.T("已备份 ", "Saved backup for ") + skin.Name;
    });

    internal void Restore(string id) => FileAction(id, skin =>
    {
        var picker = new OpenFileDialog
        {
            Title = L.T("恢复养成存档", "Restore pet save") + " · " + skin.Name,
            Filter = "JSON (*.json)|*.json", CheckFileExists = true
        };
        if (picker.ShowDialog(DialogOwner()) != true) return;
        if (new FileInfo(picker.FileName).Length > 65536)
            throw new InvalidOperationException(L.T("备份文件过大。", "Backup file too large."));
        Replace(skin, File.ReadAllText(picker.FileName));
    });

    internal void Reset(string id) => FileAction(id, skin => Replace(skin, null));

    private void Replace(SkinInfo skin, string? json)
    {
        string prompt = json == null
            ? L.T($"重置 {skin.Name} 的钱包、背包、装备、收藏和全部成长进度？无法撤销。", $"Reset {skin.Name}’s wallet, inventory, gear, album and all progress? This cannot be undone.")
            : L.T($"用备份覆盖 {skin.Name} 现在的养成进度？无法撤销。", $"Replace {skin.Name}’s progress with this backup? This cannot be undone.");
        if (MessageBox.Show(DialogOwner(), prompt, L.T("角色养成", "Pet care"), MessageBoxButton.YesNo,
                MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        Activity();
        if (_session == null) return;
        _session.Replace(skin.Id, json);
        ForgetActivity(skin.Id);
        SyncPose();
        FeedbackSkinId = skin.Id;
        Feedback = skin.Name + (json == null ? L.T(" 的存档已重置。", " reset.") : L.T(" 的存档已恢复。", " restored."));
    }
}
