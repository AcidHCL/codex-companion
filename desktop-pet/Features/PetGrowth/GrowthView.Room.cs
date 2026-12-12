using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

namespace DesktopPet.PetGrowth;

internal sealed partial class GrowthView
{
    private sealed class RoomPage : StackPanel
    {
        private readonly GrowthView _view;
        private readonly RoomStage _stage = Identify(new RoomStage(), "Stage");
        private readonly TextBlock _name = Label("RoomTitle", 17, "#244333", true);
        private readonly TextBlock _hostLine = Label("RoomHostLine", 14, "#244333");
        private readonly TextBlock _reply = Label("RoomReply", 14, "#5C4571");
        private readonly TextBlock _visits = Label("RoomVisits", 12, "#516B57");
        private readonly TextBlock _inviteTitle = Heading("");
        private readonly TextBlock _visitor = Label("Visitor", 14, "#5C4571", true);
        private readonly ComboBox _guest;
        private readonly CheckBox _night;
        private readonly Button _leave;
        private readonly StackPanel _previews = new();
        private readonly List<Button> _activities = new();
        private readonly DispatcherTimer _timer;
        private readonly SkinInfo[] _residents;
        private RoomScene? _scene;
        private string _secondLine = "";
        private bool _replied;
        private bool Ready => !_view._rendering && IsVisible && _scene != null &&
            _scene.Skin == _view._character.SelectedValue as string;

        internal RoomPage(GrowthView view)
        {
            _view = view;
            var module = view._module;
            _residents = module.Skins.Where(s => BundledSceneAnimations.SupportsSkin(s.Id)).ToArray();
            var panel = view.Card(this);
            _night = view.Toggle("RoomNight", L.T("夜景", "Night"), value =>
            {
                if (Ready) module.Perform(_scene!.Skin, value ? GrowthAction.RoomNight : GrowthAction.RoomDay);
            });
            panel.Children.Add(Row(_name, _night, 0, 98));
            var grid = new Grid { Margin = new Thickness(0, 6, 0, 0) };
            panel.Children.Add(grid);
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            var sidebar = new ColumnDefinition { Width = new GridLength(0) };
            grid.ColumnDefinitions.Add(sidebar);
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var stage = new StackPanel();
            grid.Children.Add(stage);
            var camera = new Viewbox { Stretch = Stretch.Uniform, Child = _stage };
            stage.Children.Add(camera);
            _hostLine.Margin = new Thickness(0, 9, 0, 2);
            AutomationProperties.SetLiveSetting(_hostLine, AutomationLiveSetting.Polite);
            AutomationProperties.SetLiveSetting(_reply, AutomationLiveSetting.Polite);
            stage.Children.Add(_hostLine);
            stage.Children.Add(_reply);
            var controls = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
            Grid.SetRow(controls, 1);
            grid.Children.Add(controls);
            grid.SizeChanged += (_, e) =>
            {
                bool wide = e.NewSize.Width >= 770;
                if (wide == (Grid.GetColumn(controls) == 1)) return;
                sidebar.Width = new GridLength(wide ? 305 : 0);
                Grid.SetColumn(controls, wide ? 1 : 0);
                Grid.SetRow(controls, wide ? 0 : 1);
                controls.Margin = wide ? new Thickness(20, 0, 0, 0) : new Thickness(0, 12, 0, 0);
            };
            controls.Children.Add(_previews);
            _previews.Children.Add(Heading(L.T("生活动画预览", "Preview daily life")));
            var choices = new UniformGrid { Columns = 3, Margin = new Thickness(-3, 5, -3, 14) };
            _previews.Children.Add(choices);
            void Preview(LifeAct act, string text)
            {
                var button = CommandButton("Preview" + act, text, () =>
                {
                    if (Ready) module.PreviewLife(_scene!, act);
                });
                choices.Children.Add(button);
            }
            Preview(LifeAct.Meal, L.T("用餐", "Meal"));
            Preview(LifeAct.Drink, L.T("喝水", "Drink"));
            Preview(LifeAct.Nap, L.T("小睡", "Nap"));
            Preview(LifeAct.Play, L.T("玩耍", "Play"));
            Preview(LifeAct.Work, L.T("工作", "Work"));
            Preview(LifeAct.Gift, L.T("收礼", "Gift"));
            var invite = new StackPanel();
            controls.Children.Add(invite);
            if (_residents.Length < 2) invite.Visibility = Visibility.Collapsed;
            _leave = CommandButton("SendHome", L.T("送客", "Say goodbye"), () =>
            {
                if (Ready) module.SendGuestHome(_scene!);
            });
            invite.Children.Add(Row(_inviteTitle, _leave, 0, 116));
            _visitor.Margin = new Thickness(0, 5, 0, 6);
            invite.Children.Add(_visitor);
            _guest = Identify(new ComboBox
            {
                DisplayMemberPath = nameof(SkinInfo.Name), SelectedValuePath = nameof(SkinInfo.Id),
                Padding = new Thickness(8, 6, 8, 6), Margin = new Thickness(0, 7, 0, 4), FontSize = 14
            }, "Guest", L.T("来访角色", "Guest character"));
            _guest.SelectionChanged += (_, _) =>
            {
                if (Ready && _guest.SelectedIndex >= 0) _view.Refresh();
            };
            invite.Children.Add(_guest);
            var visits = new UniformGrid { Columns = 3, Margin = new Thickness(-3, 0, -3, 4) };
            invite.Children.Add(visits);
            void Activity(VisitKind kind, string text)
            {
                var button = CommandButton("Visit" + kind, text, () =>
                {
                    if (Ready && _guest.SelectedValue is string id) module.Invite(_scene!, id, kind);
                });
                visits.Children.Add(button);
                _activities.Add(button);
            }
            Activity(VisitKind.Tea, L.T("茶会", "Tea"));
            Activity(VisitKind.Play, L.T("一起玩", "Play together"));
            Activity(VisitKind.Share, L.T("讲故事", "Story time"));
            invite.Children.Add(_visits);
            _timer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher)
            { Interval = TimeSpan.FromMilliseconds(40) };
            _timer.Tick += (_, _) => Tick();
            IsVisibleChanged += (_, _) =>
            {
                if (IsVisible) { view.Refresh(); _timer.Start(); }
                else _timer.Stop();
            };
            Unloaded += (_, _) => _timer.Stop();
        }

        private static Button CommandButton(string key, string text, Action execute)
        {
            var button = Identify(Ui.Button("", (_, _) => execute()), key, text);
            Set(button, true, text);
            button.Padding = new Thickness(3, 7, 3, 7);
            button.Margin = new Thickness(3);
            button.MinHeight = 36;
            return button;
        }

        private void Tick()
        {
            if (_scene == null || !IsVisible || !_view._module.Enabled) { _timer.Stop(); return; }
            if (Window.GetWindow(this)?.WindowState == WindowState.Minimized || !_view._module.CanAnimateRoom) return;
            int ms = _scene.Done || _scene.Act == LifeAct.Idle ? 66 :
                _scene.Ambient && _scene.Act == LifeAct.Nap ? 82 : 33;
            if (_timer.Interval.TotalMilliseconds != ms) _timer.Interval = TimeSpan.FromMilliseconds(ms);
            if (!_replied && _scene.Guest != null && _scene.Time >= _scene.Entrance + 2.15)
            {
                _replied = true;
                SetNote(_reply, _secondLine);
            }
            if (_scene.Done && (_scene.Guest == null || !_activities[0].IsEnabled)) _view.Refresh();
            if (!_stage.Failed) _stage.InvalidateVisual();
            else
            {
                SetNote(_hostLine, L.T("动画资源不可用，请检查内置动画包。", "Animation unavailable. Check the bundled animations."));
                _timer.Stop();
            }
        }

        internal void Refresh(SkinInfo skin, GrowthProfile p)
        {
            var scene = _view._module.RoomFor(skin.Id);
            if (_scene?.Skin != skin.Id)
            {
                _name.Text = RoomStories.Name(skin.Id);
                _guest.ItemsSource = _residents.Where(s => s.Id != skin.Id).ToArray();
                _guest.SelectedValue = skin.Id == "deepseek" ? "gpt" : "deepseek";
                if (_guest.SelectedIndex < 0) _guest.SelectedIndex = 0;
            }
            _night.IsChecked = p.RoomNight;
            bool visiting = scene.Guest != null;
            if (visiting) _guest.SelectedValue = scene.Guest;
            _guest.IsEnabled = !visiting;
            _guest.Visibility = visiting ? Visibility.Collapsed : Visibility.Visible;
            _previews.Visibility = visiting ? Visibility.Collapsed : Visibility.Visible;
            _leave.Visibility = visiting ? Visibility.Visible : Visibility.Collapsed;
            _inviteTitle.Text = !visiting ? L.T("邀请来访", "Invite a guest") : scene.Done ? L.T("一起做什么？", "What’s next?") :
                scene.Kind switch
                {
                    VisitKind.Tea => L.T("茶会进行中", "Tea time"),
                    VisitKind.Play => L.T("一起玩耍中", "Playing together"),
                    _ => L.T("故事时间", "Story time")
                };
            SetNote(_visitor, visiting && _guest.SelectedItem is SkinInfo visitingPet
                ? L.T($"{visitingPet.Name} 来做客了", $"{visitingPet.Name} is visiting") : "");
            foreach (var b in _activities) b.IsEnabled = (!visiting || scene.Done) && _guest.SelectedIndex >= 0;
            if (_guest.SelectedItem is SkinInfo companion)
            {
                int times = p.VisitCount(companion.Id);
                _visits.Text = L.T($"与 {companion.Name} 互动 {times} 次  ·  本房间共 {p.TotalVisits} 次",
                    $"{times} with {companion.Name}  ·  {p.TotalVisits} in this room");
            }
            if (!ReferenceEquals(_scene, scene))
            {
                _scene = scene;
                _replied = false;
                if (scene.Guest is string id)
                {
                    var lines = RoomStories.Visit(skin.Id, id, scene.Kind, scene.Count);
                    _hostLine.Text = skin.Name + "   " + lines.Host;
                    _secondLine = _residents.First(x => x.Id == id).Name + "   " + lines.Guest;
                    _replied = scene.Time >= scene.Entrance + 2.15;
                }
                else
                {
                    _hostLine.Text = skin.Name + "   " + RoomStories.Solo(skin.Id, scene.Act);
                    _secondLine = "";
                }
                SetNote(_reply, _replied ? _secondLine : "");
                AutomationProperties.SetName(_stage, _name.Text + " · " + _hostLine.Text);
                if (IsVisible && !_timer.IsEnabled) _timer.Start();
                if (IsVisible && !scene.Ambient && !scene.Done && _reply.Parent is FrameworkElement camera)
                    Dispatcher.InvokeAsync(() =>
                    {
                        if (IsVisible && ReferenceEquals(_scene, scene)) camera.BringIntoView();
                    }, DispatcherPriority.Loaded);
            }
            _stage.Show(p, scene);
        }
    }
}

internal sealed class RoomStage : FrameworkElement
{
    private GrowthProfile? _profile;
    internal RoomScene? Scene { get; private set; }
    internal bool Failed { get; private set; }
    internal RoomStage()
    {
        Width = 900; Height = 450;
        Clip = new RectangleGeometry(new Rect(0, 0, 900, 450), 20, 20);
        IsHitTestVisible = false;
    }
    internal void Show(GrowthProfile profile, RoomScene scene)
    {
        if (!ReferenceEquals(Scene, scene)) Failed = false;
        Scene = scene;
        _profile = profile;
        InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc)
    {
        if (_profile == null || Scene == null || Failed) return;
        try { RoomPaint.Room(dc, _profile, Scene, Scene.Time); }
        catch (Exception e) when (!GraphicsFailure.IsFatal(e)) { Failed = true; }
    }
}
