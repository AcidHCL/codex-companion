using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace DesktopPet.PetGrowth;

internal sealed partial class GrowthView
{
    private sealed class PlayPage : StackPanel
    {
        private readonly GrowthView _view;
        private readonly Border _emblem = new() { Margin = new Thickness(0, 0, 10, 0) };
        private readonly Border _ornament = new() { Margin = new Thickness(0, 0, 10, 0) };
        private readonly TextBlock _name = Label("GameName", 16, "#244333", true);
        private readonly TextBlock _progress = Label("GameProgress", 12, "#556C58");
        private readonly TextBlock _question = Label("GamePrompt", 14);
        private readonly TextBlock _hint = Label("GameClue", 13, "#815413");
        private readonly TextBlock _note = Label("GameNote", 13, "#27583E", true);
        private readonly TextBlock _decoration = Label("Ornament", 14, "#244333", true);
        private readonly TextBlock _addressLabel = Label("AddressLabel", 13);
        private readonly TextBlock _title = Label("TitleUnlock", 13, "#825315");
        private readonly UniformGrid _board = new() { Margin = new Thickness(-3, 6, -3, 4), MaxWidth = 540 };
        private readonly Button _hintButton, _restart, _next;
        private readonly CheckBox _show;
        private readonly ComboBox _address;
        private PlayIdentity? _identity;
        private GrowthGame? _game;
        private int _revision;

        internal PlayPage(GrowthView view)
        {
            _view = view;
            var play = new Grid();
            Children.Add(Surface(play));
            for (int i = 0; i < 3; i++) play.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            play.ColumnDefinitions.Add(new ColumnDefinition());
            var side = new ColumnDefinition { Width = new GridLength(0) };
            play.ColumnDefinitions.Add(side);
            var brief = new StackPanel();
            play.Children.Add(brief);
            brief.Children.Add(new DockPanel { Children =
            {
                _emblem, new StackPanel { Children = { _name, _progress } }
            } });
            _question.Margin = new Thickness(0, 10, 0, 0);
            brief.Children.Add(_question);
            KeyboardNavigation.SetDirectionalNavigation(_board, KeyboardNavigationMode.Contained);
            Grid.SetRow(_board, 1);
            play.Children.Add(_board);
            var actions = new StackPanel();
            Grid.SetRow(actions, 2);
            play.Children.Add(actions);
            play.SizeChanged += (_, e) =>
            {
                bool wide = e.NewSize.Width >= 720;
                if (wide == (Grid.GetColumn(_board) == 1)) return;
                side.Width = wide ? new GridLength(1.35, GridUnitType.Star) : new GridLength(0);
                Grid.SetColumn(_board, wide ? 1 : 0);
                Grid.SetRow(_board, wide ? 0 : 1);
                Grid.SetRowSpan(_board, wide ? 3 : 1);
                _board.VerticalAlignment = VerticalAlignment.Center;
                _board.Margin = wide ? new Thickness(20, 0, -3, 0) : new Thickness(-3, 6, -3, 4);
            };
            AutomationProperties.SetLiveSetting(_note, AutomationLiveSetting.Polite);
            actions.Children.Add(_note);
            actions.Children.Add(_hint);
            _hintButton = GameButton("Hint", view._module.ToggleHint);
            _restart = GameButton("Restart", game => view._module.RestartGame(game, false));
            _next = GameButton("Next", game => view._module.RestartGame(game, true));
            _next.Background = Ui.Brush("#27583E");
            _next.Foreground = Brushes.White;
            actions.Children.Add(new UniformGrid
            {
                Rows = 1, Margin = new Thickness(-3, 7, -3, 0), Children = { _hintButton, _restart, _next }
            });

            var extras = view.Card(this);
            _show = view.Toggle("Desk", L.T("展示摆件", "Show on pet"), show =>
                Change(show ? GrowthAction.ShowDesk : GrowthAction.HideDesk));
            extras.Children.Add(Row(new DockPanel { Children = { _ornament, _decoration } }, _show, 0, 123));
            _decoration.VerticalAlignment = VerticalAlignment.Center;
            _address = Identify(new ComboBox { Padding = new Thickness(7, 5, 7, 5), FontSize = 13 },
                "Address", L.T("她怎么称呼你", "What she calls you"));
            _address.SelectionChanged += (_, _) =>
            {
                if (_address.SelectedIndex < 0) return;
                Change(_address.SelectedIndex switch
                {
                    1 => GrowthAction.AddressFirst, 2 => GrowthAction.AddressSecond, _ => GrowthAction.AddressDefault
                });
            };
            extras.Children.Add(Row(_addressLabel, _address, 10));
            _title.Margin = new Thickness(0, 12, 0, 0);
            extras.Children.Add(_title);
            IsVisibleChanged += (_, _) => { if (IsVisible) view.Refresh(); };
        }

        private bool Current => !_view._rendering && IsVisible && _game != null &&
            _view._character.SelectedValue as string == _game.Skin;

        private void Change(GrowthAction action)
        {
            if (Current) _view._module.Perform(_game!.Skin, action);
        }

        private Button GameButton(string key, Action<GrowthGame> action)
        {
            var button = Identify(Ui.Button("", (_, _) =>
            {
                if (!Current) return;
                var previous = _game!;
                action(previous);
                if (previous != _game) FocusNext(-1);
            }), "Game" + key);
            button.Padding = new Thickness(3, 7, 3, 7);
            button.Margin = new Thickness(3, 0, 3, 0);
            return button;
        }

        internal void Refresh(GrowthProfile p, int level, int playGain)
        {
            var game = _view._module.GameFor(p);
            if (_game?.Skin != game.Skin)
            {
                _identity = PlayIdentity.For(game.Skin);
                _emblem.Child = GrowthArt.Icon(game.Skin, _identity.Icon, 42);
                _ornament.Child = GrowthArt.Icon(game.Skin, "desk", 36);
                _name.Text = _identity.Game;
                _address.ItemsSource = new[] { L.T("默认", "Default"), _identity.First, _identity.Second };
            }
            var info = _identity!;
            _show.IsEnabled = GrowthPlayRules.CanDecorate(p);
            _show.IsChecked = p.DeskVisible;
            _decoration.Text = info.Ornament + (_show.IsEnabled ? "" : " · Lv.4");
            _address.IsEnabled = GrowthPlayRules.CanAddress(p);
            _address.SelectedIndex = p.AddressChoice;
            _addressLabel.Text = _address.IsEnabled ? L.T("她怎么称呼你", "What she calls you") :
                L.T("专属称呼 · 好感 150", "Nickname · 150 bond");
            SetNote(_title, level >= 5 ? "" : L.T($"Lv.5 称号 · {info.Title}", $"Lv.5 title · {info.Title}"));
            string reward = p.Fun >= 100 ? L.T("乐趣已满", "Fun is full") :
                L.T("乐趣 ", "Fun ") + Gain(p.Fun, playGain);
            _progress.Text = game.Trial ? L.T("试玩 · 专长 3 级解锁新题和奖励", "Practice · New puzzles and rewards at Lv.3")
                : L.T($"通关 {p.GameWins} 次", $"Wins · {p.GameWins}") + (game.Round.Won ? "" : "   /   " + reward);
            if (_game == game && _revision == game.Revision) return;
            if (_game != game)
            {
                _game = game;
                BuildBoard(game);
            }
            _revision = game.Revision;
            var round = game.Round;
            _question.Text = round.Prompt;
            SetNote(_note, round.Won ? game.Result : round.Note);
            SetNote(_hint, game.HintOpen ? round.Hint : "");
            Set(_hintButton, !round.Won, game.HintOpen ? L.T("收起提示", "Hide hint") : L.T("提示", "Hint"));
            _hintButton.Visibility = round.Won ? Visibility.Collapsed : Visibility.Visible;
            Set(_restart, game.CanRestart, L.T("重新开始", "Restart"));
            _restart.Visibility = game.CanRestart ? Visibility.Visible : Visibility.Collapsed;
            _next.Visibility = game.Trial ? Visibility.Collapsed : Visibility.Visible;
            Set(_next, !game.Trial, L.T("下一题", "Next puzzle"));
            var tiles = round.Tiles;
            int disabledFocus = -1;
            for (int i = 0; i < tiles.Count; i++)
            {
                var cell = (Tile)_board.Children[i];
                if (cell.IsKeyboardFocusWithin && (round.Won || !tiles[i].Enabled)) disabledFocus = i;
                cell.Update(game, tiles[i]);
            }
            if (disabledFocus < 0) return;
            if (round.Won) (game.Trial ? _restart : _next).Focus();
            else FocusNext(disabledFocus);
        }

        private void FocusNext(int previous)
        {
            int count = _board.Children.Count;
            for (int step = 1; step <= count; step++)
                if (((Tile)_board.Children[(previous + step) % count]).TryFocus()) break;
        }

        private void BuildBoard(GrowthGame game)
        {
            _board.Children.Clear();
            _board.Columns = game.Round.Columns;
            int count = game.Round.Tiles.Count;
            for (int i = 0; i < count; i++)
            {
                int index = i;
                _board.Children.Add(new Tile(index, () =>
                {
                    if (Current && _game == game) _view._module.PlayTile(game, index);
                }));
            }
        }

        // Keep pieces legible after selection, including disabled stones.
        private sealed class Tile : Grid
        {
            private readonly Button _hit;
            private readonly Border _icon = new();
            private readonly TextBlock _mark = new()
            {
                Text = "✓", IsHitTestVisible = false, Foreground = Ui.Brush("#185232"), FontSize = 11,
                HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 1, 5, 0)
            };
            private readonly TextBlock _text = new() { TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center };
            private PlayTile? _last;
            internal Tile(int index, Action pick)
            {
                Margin = new Thickness(3);
                _hit = Identify(Ui.Button("", (_, _) => pick()), "Tile" + index);
                _hit.Padding = new Thickness(0);
                Children.Add(_hit);
                Children.Add(_mark);
                _hit.IsKeyboardFocusedChanged += (_, _) =>
                    _hit.BorderThickness = new Thickness(_hit.IsKeyboardFocused ? 3 : 1);
                Children.Add(new StackPanel
                {
                    IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(4, 5, 4, 5), Children = { _icon, _text }
                });
            }

            internal bool TryFocus() => _hit.IsEnabled && _hit.Focus();

            internal void Update(GrowthGame game, PlayTile tile)
            {
                _hit.IsEnabled = tile.Enabled && !game.Round.Won;
                if (tile == _last) return;
                _last = tile;
                bool stones = game.Skin == "qwen";
                _mark.Visibility = tile.Selected && !stones && game.Skin is not ("gemini" or "kimi" or "minimax")
                    ? Visibility.Visible : Visibility.Collapsed;
                MinHeight = stones ? 40 : 44;
                _text.Text = tile.Text;
                _text.FontSize = stones ? 20 : game.Skin is "deepseek" or "gemini" ? 16 : 13;
                _text.FontWeight = tile.Selected ? FontWeights.Bold : FontWeights.Normal;
                _text.Foreground = Ui.Brush(tile.Text == "×" ? "#9F3D21" : tile.Selected ? "#155438" : "#243D34");
                _hit.Background = Ui.Brush(tile.Selected ? "#B2E9C6" : stones ? "#FFF4DE" : "#F5F8F4");
                _hit.BorderBrush = Ui.Brush(tile.Selected ? "#428260" : stones ? "#DBB97B" : "#D3DFD1");
                _icon.Child = tile.Icon == null ? null : GrowthArt.Icon(game.Skin, tile.Icon, 28);
                AutomationProperties.SetName(_hit, tile.Label ?? tile.Text);
                AutomationProperties.SetItemStatus(_hit, tile.Selected ? L.T("已选中", "Selected") : "");
            }
        }
    }
}
