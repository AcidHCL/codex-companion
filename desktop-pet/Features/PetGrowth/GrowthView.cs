using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;

namespace DesktopPet.PetGrowth;

// The selector only changes which profile is on the page. The module owns the
// clock and checks the active desktop character again before timed actions.
internal sealed partial class GrowthView : StackPanel
{
    private readonly GrowthModule _module;
    private readonly ComboBox _character;
    private readonly CheckBox _enabled, _reminders, _mute;
    private readonly StackPanel _body = new();
    private readonly Image _portrait = new() { Width = 94, Height = 100, Stretch = Stretch.Uniform };
    private readonly Border _stamp;
    private readonly StackPanel _paused;
    private readonly TextBlock _previewTitle, _previewQuote, _activity, _coins, _bond, _skill, _wish, _work, _nextPay;
    private readonly TextBlock _feedback, _error, _saveTitle;
    private readonly Button _focus, _nap, _eat, _drink, _play, _free, _bagDrink;
    private readonly ShopPage _shop;
    private readonly GearPage _gear;
    private readonly AlbumPage _album;
    private readonly PlayPage _games;
    private readonly RoomPage _room;
    private readonly TextBlock _honor;
    private GrowthTheme? _theme;
    private readonly (TextBlock Label, ProgressBar Meter)[] _needs;
    private readonly ControlTemplate _track = (ControlTemplate)XamlReader.Parse("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
            xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ProgressBar">
            <Grid x:Name="PART_Track" Background="Transparent">
                <Border Background="#EBF0E9" CornerRadius="4"/>
                <Border x:Name="PART_Indicator" HorizontalAlignment="Left" Background="{TemplateBinding Foreground}" CornerRadius="4"/>
            </Grid>
        </ControlTemplate>
        """);
    private bool _rendering;
    private string? _shownSkin;
    private string _lastActive;

    internal GrowthView(GrowthModule module)
    {
        _module = module;
        _lastActive = module.ActiveId;
        var toolbar = new Grid { Margin = new Thickness(0, 0, 0, 12) };
        toolbar.ColumnDefinitions.Add(new ColumnDefinition());
        toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _character = Identify(new ComboBox
        {
            ItemsSource = module.Skins, DisplayMemberPath = nameof(SkinInfo.Name), SelectedValuePath = nameof(SkinInfo.Id),
            SelectedValue = module.ActiveId, FontSize = 15, Padding = new Thickness(9, 6, 9, 6),
            HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 132, VerticalContentAlignment = VerticalAlignment.Center
        }, "Character", L.T("查看角色的养成存档", "View a character's progress"));
        if (_character.SelectedIndex < 0) _character.SelectedIndex = 0;
        _character.SelectionChanged += (_, _) => Refresh();
        toolbar.Children.Add(_character);
        _enabled = Toggle("Enabled", L.T("开启养成", "Enable pet care"), module.SetEnabled);
        Grid.SetColumn(_enabled, 1); toolbar.Children.Add(_enabled);
        Children.Add(toolbar);

        _error = Label("Error", 13, "#913A25");
        AutomationProperties.SetLiveSetting(_error, AutomationLiveSetting.Assertive);
        Children.Add(_error);
        _paused = Identify(new StackPanel(), "Paused");
        var preview = new Image { Width = 116, Height = 116, Stretch = Stretch.Uniform };
        preview.SetBinding(Image.SourceProperty, new System.Windows.Data.Binding("Source") { Source = _portrait });
        RenderOptions.SetBitmapScalingMode(preview, BitmapScalingMode.HighQuality);
        var introduction = new StackPanel();
        introduction.Children.Add(new Grid { Children =
        {
            new Ellipse { Width = 112, Height = 112, Fill = Ui.Brush("#EBF2E6") }, preview
        } });
        _previewTitle = Label("PreviewTitle", 16, "#244333", true);
        _previewQuote = Label("PreviewQuote", 13);
        _previewTitle.TextAlignment = _previewQuote.TextAlignment = TextAlignment.Center;
        _previewTitle.Margin = new Thickness(0, 5, 0, 3);
        introduction.Children.Add(_previewTitle); introduction.Children.Add(_previewQuote);
        _paused.Children.Add(Surface(introduction));
        var terms = Label("Terms", 13, "#526B56");
        terms.Text = L.T($"桌上的角色每工作 {GrowthBalance.PaySeconds / 60} 分钟赚 {GrowthBalance.PayCoins} 金。各自进度单独保存在本机，关闭后暂停。",
            $"Your active pet earns {GrowthBalance.PayCoins} coins every {GrowthBalance.PaySeconds / 60} minutes of work. Each pet has a separate local save. Turning care off pauses progress.");
        terms.TextAlignment = TextAlignment.Center;
        _paused.Children.Add(terms);
        Children.Add(_paused);
        Children.Add(_body);

        var profile = Card();
        var photo = new Grid { Width = 100, Margin = new Thickness(0, 0, 14, 0) };
        photo.Children.Add(new Ellipse { Fill = Ui.Brush("#EBF2E6"), Width = 96, Height = 96 });
        RenderOptions.SetBitmapScalingMode(_portrait, BitmapScalingMode.HighQuality);
        photo.Children.Add(_portrait);
        _stamp = Identify(new Border
        {
            Background = Ui.Brush("#FFF2D7"), BorderBrush = Ui.Brush("#C79543"), BorderThickness = new Thickness(2),
            CornerRadius = new CornerRadius(16), Width = 31, Height = 31,
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
            Child = new TextBlock { Text = "★", FontSize = 16, Foreground = Ui.Brush("#915C13"), TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center }
        }, "Stamp", L.T("已获得专长印章", "Skill stamp earned"));
        photo.Children.Add(_stamp);
        var about = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        _activity = Label("Activity", 12, "#547253");
        _coins = Label("Coins", 20, "#825315", true);
        _bond = Label("Bond", 13);
        _skill = Label("Skill", 13);
        _honor = Label("Honor", 13, "#895814", true);
        _wish = Label("Wish", 13, "#43624C");
        foreach (var text in new[] { _activity, _coins, _bond, _skill, _honor, _wish }) about.Children.Add(text);
        var hero = new DockPanel();
        hero.Children.Add(photo); hero.Children.Add(about); profile.Children.Add(hero);
        _work = Label("Work", 13, "#274B39", true);
        _nextPay = Label("NextPay", 12, "#526B56");
        var hours = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        hours.Children.Add(_work); hours.Children.Add(_nextPay);
        _focus = Command(GrowthAction.Focus);
        _focus.Background = Ui.Brush("#27583E"); _focus.Foreground = Brushes.White;
        profile.Children.Add(Row(hours, _focus, 12));

        var daily = new StackPanel();
        _shop = new ShopPage(this);
        _gear = new GearPage(this);
        _album = new AlbumPage(this);
        _games = new PlayPage(this);
        _room = new RoomPage(this);
        _body.Children.Add(PageBar(
            ("Care", L.T("日常", "Care"), daily),
            ("Room", L.T("房间", "Room"), _room),
            ("Play", L.T("互动", "Play"), _games),
            ("Shop", L.T("商店", "Shop"), _shop),
            ("Gear", L.T("装备", "Gear"), _gear),
            ("Album", L.T("收藏", "Album"), _album)));
        _feedback = Label("Feedback", 13, "#315C43", true);
        AutomationProperties.SetLiveSetting(_feedback, AutomationLiveSetting.Polite);
        _feedback.Margin = new Thickness(4, 0, 4, 10);
        _body.Children.Add(_feedback);
        _body.Children.Add(daily);
        _body.Children.Add(_room);
        _body.Children.Add(_games);
        _body.Children.Add(_shop);
        _body.Children.Add(_gear);
        _body.Children.Add(_album);

        var care = Card(daily);
        care.Children.Add(Heading(L.T("日常照料", "Daily care")));
        _eat = Command(GrowthAction.EatMeal);
        _free = Command(GrowthAction.FreeMeal);
        _drink = Command(GrowthAction.Drink);
        _bagDrink = Command(GrowthAction.UseDrink, "UseBagDrink");
        _bagDrink.Margin = new Thickness(0, 4, 0, 0);
        _nap = Command(GrowthAction.Nap);
        _play = Command(GrowthAction.Play);
        var meals = new StackPanel { Children = { _eat, _free } };
        _free.Margin = new Thickness(0, 4, 0, 0);
        _needs = new[]
        {
            Need(care, "Food", L.T("饱腹", "Fullness"), meals),
            Need(care, "Water", L.T("水分", "Hydration"), new StackPanel { Children = { _drink, _bagDrink } }),
            Need(care, "Energy", L.T("精力", "Energy"), _nap),
            Need(care, "Fun", L.T("乐趣", "Fun"), _play)
        };
        var options = new StackPanel { Margin = new Thickness(4, 6, 4, 0) };
        _useModel = Toggle("ModelExpression", L.T("所有角色用当前模型表达需求与心愿", "Model replies for all pets’ needs and wishes"), module.SetModelExpression);
        _autoTitle = Label("AutoTitle", 13, "#294739", true);
        _autoFood = AutoOption("AutoMeal", L.T("饿时吃免费简餐", "Eat a free meal when hungry"), FreeCare.Meal);
        _autoWater = AutoOption("AutoWater", L.T("渴时喝水", "Drink water when thirsty"), FreeCare.Water);
        _autoNap = AutoOption("AutoNap", L.T("困时在空闲时间小睡", "Nap when tired and idle"), FreeCare.Nap);
        _body.Children.Add(AssistancePanel());
        _reminders = Toggle("Reminders", L.T("需求与心愿提醒", "Need and wish reminders"), module.SetReminders);
        _mute = Toggle("MuteToday", L.T("今天不再提醒", "Mute reminders for today"), module.MuteToday);
        options.Children.Add(_reminders); options.Children.Add(_mute);
        _saveTitle = Label("SaveTitle", 13, "#294739", true);
        _saveTitle.Margin = new Thickness(0, 8, 0, 6); options.Children.Add(_saveTitle);
        var files = new WrapPanel();
        files.Children.Add(FileAction("Backup", L.T("备份", "Back up"), module.Backup));
        files.Children.Add(FileAction("Restore", L.T("恢复…", "Restore…"), module.Restore));
        files.Children.Add(FileAction("Reset", L.T("重置…", "Reset…"), module.Reset));
        options.Children.Add(files);
        _body.Children.Add(Identify(new Expander
        {
            Header = L.T("提醒与存档", "Reminders and saves"), Content = options,
            Foreground = Ui.Brush("#405F47"), FontSize = 13, Margin = new Thickness(4)
        }, "Preferences"));
        Refresh();
    }

    internal void Refresh()
    {
        if (_rendering) return;
        _rendering = true;
        try
        {
            _enabled.IsChecked = _module.Enabled;
            if (_lastActive != _module.ActiveId)
            {
                // Follow the desktop character unless another save was explicitly selected.
                if (_character.SelectedValue as string == _lastActive) _character.SelectedValue = _module.ActiveId;
                _lastActive = _module.ActiveId;
            }
            _paused.Visibility = _module.Enabled ? Visibility.Collapsed : Visibility.Visible;
            var skin = _character.SelectedItem as SkinInfo;
            var p = _module.Enabled && skin != null ? _module.Profile(skin.Id) : null;
            SetNote(_error, _module.Error);
            _body.Visibility = p == null ? Visibility.Collapsed : Visibility.Visible;
            if (skin == null) return;
            UpdateAssistance(skin);
            _reminders.IsChecked = _module.Reminders;
            _mute.IsChecked = _module.MutedToday;
            _mute.IsEnabled = _module.Reminders;
            if (_shownSkin != skin.Id)
            {
                _shownSkin = skin.Id;
                _theme = GrowthTheme.For(skin.Id);
                try { _portrait.Source = AssetLoader.Load(skin.ImagePath, 210); }
                catch (Exception ex) when (!GraphicsFailure.IsFatal(ex)) { _portrait.Source = null; }
                AutomationProperties.SetName(_portrait, skin.Name);
            }
            var cast = GrowthCast.For(skin.Id);
            if (p == null)
            {
                _previewTitle.Text = L.T($"{skin.Name} 的心愿 · {cast.Wish}", $"{skin.Name}’s wish · {cast.Wish}");
                _previewQuote.Text = cast.WishLine;
                return;
            }
            bool active = _module.ActiveId == skin.Id;
            bool available = active && _module.Available;
            bool working = active && _module.Working;
            int focus = active ? _module.FocusRemaining : 0;
            int nap = active ? _module.NapRemaining : 0;
            bool queued = active && _module.NapQueued;
            _activity.Text = !active ? L.T("未出场 · 暂停计时", "Off desktop · Time paused")
                : !available ? L.T("暂停计时", "Time paused")
                : nap > 0 ? _module.AutoNapping ? L.T("托管小睡中", "Auto nap") : L.T("小睡中", "Napping") : focus > 0 ? L.T("专注中", "Focusing")
                : working ? L.T("工作中", "Working") : L.T("桌面待机", "On desktop · Idle");
            _coins.Text = $"{p.Coins:N0}" + L.T(" 金币", " coins");
            string rank = GrowthRules.Rank(p.Bond) switch
            {
                0 => L.T("初识", "New friends"), 1 => L.T("熟悉", "Familiar"), 2 => L.T("默契", "In sync"),
                3 => L.T("信赖", "Trusted"), _ => L.T("挚友", "Best friends")
            };
            int nextRank = GrowthRules.NextRankAt(p.Bond);
            string bond = nextRank > 0 ? $"{p.Bond}/{nextRank}" : p.Bond.ToString();
            _bond.Text = L.T($"好感 {bond} · {rank}", $"Bond {bond} · {rank}");
            int level = GrowthRules.Level(p.Xp);
            SetNote(_honor, level >= 5 ? "★ " + PlayIdentity.For(p.SkinId).Title : "");
            int nextLevel = GrowthRules.NextLevelAt(p.Xp);
            string xp = nextLevel > 0 ? $"{p.Xp}/{nextLevel}" : p.Xp.ToString();
            _skill.Text = L.T($"{cast.Skill} Lv.{level} · 熟练度 {xp}", $"{cast.Skill} Lv.{level} · {xp} XP");
            _stamp.Visibility = level >= 2 ? Visibility.Visible : Visibility.Collapsed;
            _stamp.ToolTip = L.T($"{cast.Skill} · 专长印章", $"{cast.Skill} · Skill stamp");
            var theme = _theme!;
            _wish.Text = p.Wish3Date.HasValue ? L.T("心愿全部达成 · 3/3", "All wishes fulfilled · 3/3")
                : L.T("心愿 · ", "Wish · ") + (!p.HasWish ? cast.Wish : !p.Wish2Date.HasValue ? theme.Wish2 : theme.Wish3);
            _work.Text = L.T($"今日工时 {p.TodaySeconds / 60} 分钟", $"Worked today · {p.TodaySeconds / 60} min");
            string until = Clock(GrowthBalance.PaySeconds - (int)(p.WorkSeconds % GrowthBalance.PaySeconds));
            _nextPay.Text = L.T($"再工作 {until} 赚 {GrowthBalance.PayCoins} 金", $"{until} to earn {GrowthBalance.PayCoins} coins");
            if (p.ToolEquipped)
            {
                string bonus = Clock(GrowthBalance.PaySeconds - p.ToolSeconds);
                _nextPay.Text += L.T($"\n装备加成 {bonus} 后 +{GrowthBalance.ToolBonus} 金", $"\nGear bonus · +{GrowthBalance.ToolBonus} coin in {bonus}");
            }
            Set(_focus, available, focus > 0 ? L.T("结束专注 · ", "Stop focus · ") + Clock(focus)
                : L.T($"一起专注 {GrowthBalance.FocusSeconds / 60} 分钟", $"Focus for {GrowthBalance.FocusSeconds / 60} min"));

            ShowNeed(0, p.Food, L.T("饿了", "Hungry"));
            ShowNeed(1, p.Water, L.T("口渴", "Thirsty"));
            ShowNeed(2, p.Energy, L.T("困了", "Sleepy"));
            ShowNeed(3, p.Fun, L.T("无聊", "Bored"));
            string mealGain = Gain(p.Food, 50);
            Set(_eat, p.Meals > 0 && p.Food < 100, p.Meals > 0
                ? L.T($"吃一份 {mealGain} · 剩 {p.Meals}", $"Eat {mealGain} · {p.Meals} left")
                : L.T("背包里没有餐点", "No meals in bag"));
            _free.Visibility = p.Food <= 30 ? Visibility.Visible : Visibility.Collapsed;
            Set(_free, p.Food <= 30, L.T("免费简餐 +25", "Free meal +25"));
            Set(_drink, p.Water < 100, L.T("喝水 ", "Drink ") + Gain(p.Water, 50));
            _bagDrink.Visibility = p.Drinks > 0 ? Visibility.Visible : Visibility.Collapsed;
            Set(_bagDrink, CanDrink(p), $"{theme.Drink} × {p.Drinks}\n{DrinkGain(p)}");
            int playGain = 30 + (p.ToyEquipped && !p.ToyBonusUsed ? GrowthBalance.ToyBonus : 0);
            Set(_play, p.Fun < 100, L.T("陪玩 ", "Play ") + Gain(p.Fun, playGain));
            int napGain = 40 + (p.PillowEquipped ? GrowthBalance.PillowBonus : 0);
            Set(_nap, available && (p.Energy < 100 || queued || nap > 0),
                nap > 0 ? L.T("醒来 · ", "Wake up · ") + Clock(nap)
                : queued ? L.T("取消预约小睡", "Cancel queued nap")
                : (working ? L.T("收工后小睡 ", "Nap after work ") :
                    L.T($"小睡 {GrowthBalance.NapSeconds / 60} 分钟 ", $"Nap {GrowthBalance.NapSeconds / 60} min ")) + Gain(p.Energy, napGain));
            SetNote(_feedback, _module.FeedbackSkinId == null || _module.FeedbackSkinId == skin.Id ? _module.Feedback : "");

            _shop.Refresh(p, cast, theme);
            _gear.Refresh(p, theme, level);
            _album.Refresh(p, theme, level);
            if (_games.Visibility == Visibility.Visible) _games.Refresh(p, level, playGain);
            if (_room.Visibility == Visibility.Visible) _room.Refresh(skin, p);
            _saveTitle.Text = L.T($"{skin.Name} 的存档", $"{skin.Name}’s save");
        }
        finally { _rendering = false; }
    }

    private (TextBlock Label, ProgressBar Meter) Need(Panel parent, string key, string label, FrameworkElement action)
    {
        var value = Label(key + "Value", 13, "#294739", true);
        value.Margin = new Thickness(0, 0, 0, 5);
        var meter = Identify(new ProgressBar { Height = 7, Maximum = 100, Value = 100, Template = _track, Foreground = Ui.Brush("#548665") }, key, label);
        parent.Children.Add(Row(new StackPanel { Children = { value, meter } }, action, 9));
        return (value, meter);
    }

    private void ShowNeed(int index, double value, string low)
    {
        var (label, meter) = _needs[index];
        bool warning = value <= 30;
        string display = value switch { > 99 and < 100 => ">99", > 0 and < 1 => "<1", _ => Math.Round(value).ToString() };
        label.Text = AutomationProperties.GetName(meter) + "  " + display + (warning ? " · " + low : "");
        if ((meter.Value <= 30) != warning) meter.Foreground = Ui.Brush(warning ? "#AD552E" : "#548665");
        meter.Value = value;
    }

    private static string Clock(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";
    private static string Gain(double value, int max) => value is > 99 and < 100 ? "+<1" : $"+{Math.Round(Math.Min(100 - value, max))}";
    private static string DrinkGain(GrowthProfile p) => L.T($"水分 {Gain(p.Water, 50)} · 乐趣 {Gain(p.Fun, 10)}",
        $"Hydration {Gain(p.Water, 50)} · Fun {Gain(p.Fun, 10)}");

    private Button Command(GrowthAction action, string? key = null)
    {
        var button = Identify(Ui.Button("", (_, _) =>
        {
            if (!_rendering && _character.SelectedItem is SkinInfo skin) _module.Perform(skin.Id, action);
        }), key ?? action.ToString());
        button.Padding = new Thickness(6, 7, 6, 7);
        return button;
    }

    private Button FileAction(string key, string text, Action<string> click)
    {
        var button = Identify(Ui.Button(text, (_, _) =>
        {
            if (_character.SelectedItem is SkinInfo skin) click(skin.Id);
        }), key, text);
        button.Margin = new Thickness(0, 0, 8, 6);
        return button;
    }

    private CheckBox Toggle(string key, string text, Action<bool> update)
    {
        var toggle = Identify(new CheckBox
        {
            Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 6, 0) }
        }, key, text);
        void Change(object sender, RoutedEventArgs args) { if (!_rendering) update(toggle.IsChecked == true); }
        toggle.Checked += Change; toggle.Unchecked += Change;
        return toggle;
    }

    private static void Set(Button button, bool enabled, string text)
    {
        button.IsEnabled = enabled;
        if (button.Content is not TextBlock label)
        {
            label = new TextBlock { TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center };
            button.Content = label;
        }
        if (label.Text == text) return;
        label.Text = text;
        AutomationProperties.SetName(button, text);
    }

    private static void SetNote(TextBlock block, string? text)
    {
        block.Text = text ?? "";
        block.Visibility = string.IsNullOrWhiteSpace(text) ? Visibility.Collapsed : Visibility.Visible;
    }

    private static T Identify<T>(T element, string key, string? label = null) where T : FrameworkElement
    {
        element.Name = "Growth" + key;
        AutomationProperties.SetAutomationId(element, element.Name);
        if (label != null) AutomationProperties.SetName(element, label);
        return element;
    }

    private static TextBlock Label(string id, double size, string color = "#274A37", bool bold = false)
    {
        var text = Identify(Ui.Text("", size, color, bold), id);
        text.TextWrapping = TextWrapping.Wrap; text.Margin = new Thickness(0, 1, 0, 1);
        return text;
    }
    private static TextBlock Heading(string label) => new()
    {
        Text = label, Foreground = Ui.Brush("#244333"), FontSize = 16, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap
    };

    private static Grid Row(FrameworkElement left, FrameworkElement right, double top, double actionWidth = 156)
    {
        var row = new Grid { Margin = new Thickness(0, top, 0, 0) };
        row.ColumnDefinitions.Add(new ColumnDefinition());
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(actionWidth) });
        left.Margin = new Thickness(0, 0, 14, 0); left.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(right, 1); row.Children.Add(left); row.Children.Add(right);
        return row;
    }

    private StackPanel Card(Panel? parent = null)
    {
        var content = new StackPanel();
        (parent ?? _body).Children.Add(Surface(content));
        return content;
    }

    private static Border Surface(UIElement content) => new()
    {
        Background = Brushes.White, BorderBrush = Ui.Brush("#E5EADF"), BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(15), Padding = new Thickness(17, 14, 17, 15),
        Margin = new Thickness(0, 0, 0, 12), Child = content
    };
}
