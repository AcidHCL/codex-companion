using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace DesktopPet.PetGrowth;

internal sealed partial class GrowthView
{
    private sealed class AlbumPage : StackPanel
    {
        private readonly TextBlock _title = Identify(Heading(""), "AlbumTitle");
        private readonly TextBlock _story = Label("CardStory", 13);
        private readonly Border _reader;
        private readonly StackPanel[] _rows = new StackPanel[GrowthCollection.CardCount / 2];
        private readonly Entry[] _entries = new Entry[GrowthCollection.CardCount];
        private readonly Button[] _pins = new Button[GrowthCollection.CardCount];
        private readonly Button _unpin;
        private int _selected = -1;
        private string? _skin;

        internal AlbumPage(GrowthView view)
        {
            var album = view.Card(this);
            album.Children.Add(_title);
            var details = new StackPanel();
            _story.Margin = new Thickness(0, 0, 0, 8);
            details.Children.Add(_story);
            _reader = new Border
            {
                Background = Ui.Brush("#F0F6ED"), CornerRadius = new CornerRadius(12),
                Margin = new Thickness(0, 6, 0, 3), Padding = new Thickness(12), Child = details
            };
            for (int row = 0; row < _rows.Length; row++)
            {
                var pair = new UniformGrid { Rows = 1, Columns = 2, Margin = new Thickness(-4, 8, -4, 0) };
                _rows[row] = new StackPanel { Children = { pair } };
                album.Children.Add(_rows[row]);
                for (int col = 0; col < 2; col++)
                {
                    int index = row * 2 + col;
                    _entries[index] = new Entry(index, () =>
                    {
                        _selected = _selected == index ? -1 : index;
                        view.Refresh();
                        if (_selected == index) _rows[index / 2].BringIntoView();
                    });
                    pair.Children.Add(_entries[index]);
                    _pins[index] = view.Command(GrowthAction.PinCard0 + index);
                    details.Children.Add(_pins[index]);
                }
            }
            _unpin = view.Command(GrowthAction.UnpinCard);
            details.Children.Add(_unpin);
        }

        internal void Refresh(GrowthProfile p, GrowthTheme theme, int level)
        {
            // The reader is transient. A skin change, reset or restore must not
            // leave a story or a badge action from the previous save on screen.
            if (_skin != p.SkinId || !GrowthCollection.Unlocked(p, _selected)) _selected = -1;
            _skin = p.SkinId;
            int count = 0;
            for (int i = 0; i < _entries.Length; i++)
            {
                bool unlocked = GrowthCollection.Unlocked(p, i);
                if (unlocked) count++;
                _entries[i].Show(p.SkinId, theme.Cards[i].Title, Goal(i, p, level),
                    unlocked, i == p.PinnedCard, i == _selected);
            }
            _title.Text = theme.Album + L.T($" · 成就 {count}/{_entries.Length}", $" · Achievements {count}/{_entries.Length}");

            var row = _selected < 0 ? null : _rows[_selected / 2];
            if (_reader.Parent != row)
            {
                (_reader.Parent as Panel)?.Children.Remove(_reader);
                row?.Children.Add(_reader);
            }
            if (_selected < 0) return;
            _story.Text = theme.Cards[_selected].Story;
            bool pinned = _selected == p.PinnedCard;
            bool focused = _reader.IsKeyboardFocusWithin;
            for (int i = 0; i < _pins.Length; i++)
            {
                bool show = i == _selected && !pinned;
                Set(_pins[i], show, L.T("展示徽章", "Display badge"));
                _pins[i].Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            }
            Set(_unpin, pinned, L.T("取消展示", "Hide badge"));
            _unpin.Visibility = pinned ? Visibility.Visible : Visibility.Collapsed;
            var current = pinned ? _unpin : _pins[_selected];
            if (focused && !current.IsKeyboardFocused) current.Focus();
        }

        private static string Goal(int index, GrowthProfile p, int level)
        {
            long minutes = Math.Min(p.WorkSeconds, GrowthBalance.FocusSeconds) / 60;
            int goal = GrowthBalance.FocusSeconds / 60;
            int items = (p.HasToy ? 1 : 0) + (p.HasPillow ? 1 : 0) + (p.HasTool ? 1 : 0);
            return index switch
            {
                0 => L.T($"工作 {minutes}/{goal} 分钟", $"Work · {minutes}/{goal} min"),
                1 => L.T("实现第一个心愿", "Fulfill wish 1"),
                2 => L.T("品尝专属饮品", "Try a signature drink"),
                3 => L.T($"集齐装备 {items}/3", $"Own gear · {items}/3"),
                4 => L.T($"专长等级 {Math.Min(level, 4)}/4", $"Skill level · {Math.Min(level, 4)}/4"),
                5 => L.T("实现第二个心愿", "Fulfill wish 2"),
                6 => L.T("实现第三个心愿", "Fulfill wish 3"),
                _ => L.T($"好感 {p.Bond}/300 · 专长 {level}/5", $"Bond {p.Bond}/300 · Skill {level}/5")
            };
        }

        private sealed class Entry : Grid
        {
            private static readonly Brush Locked = Ui.Brush("#F6F7F4");
            private static readonly Brush Ready = Ui.Brush("#EAF5ED");
            private static readonly Brush Pinned = Ui.Brush("#FFF4D9");
            private static readonly Brush Selected = Ui.Brush("#39734F");
            private readonly Button _button;
            private readonly TextBlock _name, _goal;
            private readonly Border _icon = new();
            private readonly int _index;
            private string? _skin;

            internal Entry(int index, Action click)
            {
                _index = index;
                Margin = new Thickness(4, 0, 4, 0);
                _button = Identify(Ui.Button("", (_, _) => click()), "Card" + index);
                Children.Add(_button);
                // Keep progress readable while the story button is disabled.
                _name = Label("CardName" + index, 13, "#294739", true);
                _goal = Label("CardGoal" + index, 12, "#526B56");
                _name.TextAlignment = _goal.TextAlignment = TextAlignment.Center;
                Children.Add(new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8),
                    IsHitTestVisible = false, Children = { _icon, _name, _goal }
                });
            }

            internal void Show(string skin, string name, string goal, bool unlocked, bool pinned, bool selected)
            {
                if (_skin != skin)
                {
                    _skin = skin;
                    _icon.Child = GrowthArt.Icon(skin, "card" + _index, 40);
                }
                _icon.Opacity = unlocked ? 1 : .32;
                _name.Text = name + (selected ? "  −" : unlocked ? "  ›" : "");
                _goal.Text = pinned ? L.T("展示中", "On display") : goal;
                _button.IsEnabled = unlocked;
                _button.Background = pinned ? Pinned : unlocked ? Ready : Locked;
                _button.BorderBrush = selected ? Selected : unlocked ? Ready : Locked;
                _button.BorderThickness = new Thickness(selected ? 2 : 1);
                string action = !unlocked ? L.T("尚未解锁", "Locked") : selected
                    ? L.T("收起故事", "Close story") : L.T("查看故事", "Read story");
                AutomationProperties.SetName(_button, $"{name} · {_goal.Text} · {action}");
                _button.ToolTip = action;
            }
        }
    }
}
