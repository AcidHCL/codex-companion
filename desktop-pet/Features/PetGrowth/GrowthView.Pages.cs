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
    private static UniformGrid PageBar(params (string Key, string Label, Panel Page)[] pages)
    {
        var bar = new UniformGrid { Rows = 1, Margin = new Thickness(-3, 0, -3, 12) };
        var active = Ui.Brush("#27583E");
        var normal = Ui.Brush("#294739");
        void Select(int target)
        {
            for (int i = 0; i < pages.Length; i++)
            {
                bool selected = i == target;
                var button = (Button)bar.Children[i];
                button.Background = selected ? active : Brushes.White;
                button.Foreground = selected ? Brushes.White : normal;
                button.FontWeight = selected ? FontWeights.SemiBold : FontWeights.Normal;
                AutomationProperties.SetItemStatus(button, selected ? L.T("已选中", "Selected") : "");
                pages[i].Page.Visibility = selected ? Visibility.Visible : Visibility.Collapsed;
            }
        }
        for (int i = 0; i < pages.Length; i++)
        {
            int index = i;
            var (key, label, _) = pages[i];
            var tab = Identify(Ui.Button(label, (_, _) => Select(index)), "Tab" + key, label);
            tab.Margin = new Thickness(3, 0, 3, 0);
            tab.Padding = new Thickness(3, 8, 3, 8);
            tab.PreviewKeyDown += (_, e) =>
            {
                int next = e.Key switch
                {
                    Key.Left => (index + pages.Length - 1) % pages.Length,
                    Key.Right => (index + 1) % pages.Length,
                    Key.Home => 0, Key.End => pages.Length - 1,
                    _ => -1
                };
                if (next < 0 || Keyboard.Modifiers != ModifierKeys.None) return;
                e.Handled = true;
                Select(next);
                bar.Children[next].Focus();
            };
            bar.Children.Add(tab);
        }
        Select(0);
        return bar;
    }

    // Replace the icon only when changing characters. The live timer updates
    // the labels and buttons in place, preserving keyboard and scroll positions.
    private sealed class Item : DockPanel
    {
        private readonly Border _icon = new() { Margin = new Thickness(0, 0, 9, 0), VerticalAlignment = VerticalAlignment.Center };
        private readonly string _key;
        private readonly TextBlock _name, _note;
        private string? _skin;

        internal Item(string key, string nameId, string noteId)
        {
            _key = key;
            _name = Label(nameId, 14, "#294739", true);
            _note = Label(noteId, 12, "#526B56");
            Children.Add(_icon);
            Children.Add(new StackPanel { Children = { _name, _note } });
        }

        internal void Show(string skin, string name, string note, bool dim = false)
        {
            if (_skin != skin)
            {
                _icon.Child = GrowthArt.Icon(skin, _key, 36);
                _skin = skin;
            }
            _icon.Opacity = dim ? .42 : 1;
            _name.Text = name;
            SetNote(_note, note);
        }
    }

    private static bool CanDrink(GrowthProfile p) => p.Drinks > 0 && (p.Water < 100 || p.Fun < 100);

    private static string BuyFor(int price) => L.T($"买入 · {price:N0} 金", $"Buy · {price:N0} coins");

    private sealed class ShopPage : StackPanel
    {
        private readonly Item _meal = new("meal", "Meals", "MealEffect");
        private readonly Item _drink = new("drink", "Drinks", "DrinkEffect");
        private readonly Item[] _wishes =
        [
            new("wish", "Keepsake", "GiftStatus"),
            new("wish2", "Keepsake2", "GiftStatus2"),
            new("wish3", "Keepsake3", "GiftStatus3")
        ];
        private readonly Button _buy, _serve, _buyDrink, _useDrink;
        private readonly Button[] _gifts;
        private readonly TextBlock _quote = Label("WishQuote", 13, "#43624C");

        internal ShopPage(GrowthView view)
        {
            var provisions = view.Card(this);
            provisions.Children.Add(Identify(Heading(L.T("餐饮与背包", "Food, drinks & bag")), "Shop"));
            _buy = view.Command(GrowthAction.BuyMeal);
            _serve = view.Command(GrowthAction.BuyAndEat);
            _serve.Margin = new Thickness(0, 4, 0, 0);
            provisions.Children.Add(Row(_meal, new StackPanel { Children = { _buy, _serve } }, 10));
            _buyDrink = view.Command(GrowthAction.BuyDrink);
            _useDrink = view.Command(GrowthAction.UseDrink);
            _useDrink.Margin = new Thickness(0, 4, 0, 0);
            provisions.Children.Add(Row(_drink, new StackPanel { Children = { _buyDrink, _useDrink } }, 14));

            var wishes = view.Card(this);
            wishes.Children.Add(Heading(L.T("心愿单", "Wish list")));
            _quote.Margin = new Thickness(0, 6, 0, 0);
            wishes.Children.Add(_quote);
            _gifts = [view.Command(GrowthAction.BuyWish), view.Command(GrowthAction.BuyWish2), view.Command(GrowthAction.BuyWish3)];
            for (int i = 0; i < _wishes.Length; i++)
                wishes.Children.Add(Row(_wishes[i], _gifts[i], 14, 132));
        }

        internal void Refresh(GrowthProfile p, GrowthCast cast, GrowthTheme theme)
        {
            _meal.Show(p.SkinId, $"{cast.Meal} × {p.Meals}", L.T("饱腹 +50", "Fullness +50"));
            bool afford = p.Coins >= GrowthBalance.MealPrice;
            Set(_buy, afford, BuyFor(GrowthBalance.MealPrice));
            Set(_serve, afford && p.Food < 100,
                L.T($"买来吃 {Gain(p.Food, 50)} · {GrowthBalance.MealPrice} 金", $"Eat now {Gain(p.Food, 50)} · {GrowthBalance.MealPrice} coins"));
            _drink.Show(p.SkinId, $"{theme.Drink} × {p.Drinks}",
                L.T("水分 +50 · 乐趣 +10", "Hydration +50 · Fun +10"));
            Set(_buyDrink, p.Coins >= GrowthBalance.DrinkPrice, BuyFor(GrowthBalance.DrinkPrice));
            Set(_useDrink, CanDrink(p), p.Drinks == 0 ? L.T("背包里没有饮品", "No drinks in bag") :
                L.T("喝一杯", "Use one") + " · " + DrinkGain(p));

            SetNote(_quote, !p.HasWish ? cast.WishLine : !p.Wish2Date.HasValue ? theme.Wish2Line
                : !p.Wish3Date.HasValue ? theme.Wish3Line : "");
            Gift(0, cast.Wish, p.WishDate, GrowthBalance.WishPrice, true, 0);
            Gift(1, theme.Wish2, p.Wish2Date, GrowthBalance.Wish2Price, p.HasWish, GrowthBalance.Wish2Bond);
            Gift(2, theme.Wish3, p.Wish3Date, GrowthBalance.Wish3Price, p.Wish2Date.HasValue, GrowthBalance.Wish3Bond);

            void Gift(int i, string name, DateOnly? date, int price, bool previous, int bond)
            {
                bool ready = previous && p.Bond >= bond;
                string state = date.HasValue ? L.T($"已收藏 · {date:yyyy-MM-dd}", $"Collected · {date:yyyy-MM-dd}")
                    : !previous ? L.T($"先完成上一心愿 · 好感 {bond}", $"Previous wish + {bond} bond")
                    : p.Bond < bond ? L.T($"好感 {p.Bond}/{bond}", $"Bond {p.Bond}/{bond}")
                    : p.Coins < price ? L.T($"还差 {price - p.Coins:N0} 金", $"{price - p.Coins:N0} more coins needed")
                    : i == 0 ? L.T("首次送礼 · 好感 +8", "First gift · Bond +8") : L.T("解锁故事卡", "Unlock a story card");
                _wishes[i].Show(p.SkinId, name, state, !ready);
                Set(_gifts[i], !date.HasValue && ready && p.Coins >= price,
                    date.HasValue ? L.T("已送出", "Gifted") : L.T($"送礼 · {price:N0} 金", $"Gift · {price:N0} coins"));
            }
        }
    }

    private sealed class GearPage : StackPanel
    {
        private readonly Slot _toy, _pillow, _tool;

        internal GearPage(GrowthView view)
        {
            var gear = view.Card(this);
            gear.Children.Add(Heading(L.T("专属装备", "Signature gear")));
            _toy = new Slot(view, gear, "Toy", GrowthAction.BuyToy, GrowthAction.EquipToy, GrowthAction.UnequipToy);
            _pillow = new Slot(view, gear, "Pillow", GrowthAction.BuyPillow, GrowthAction.EquipPillow, GrowthAction.UnequipPillow);
            _tool = new Slot(view, gear, "Tool", GrowthAction.BuyTool, GrowthAction.EquipTool, GrowthAction.UnequipTool);
        }

        internal void Refresh(GrowthProfile p, GrowthTheme theme, int level)
        {
            string play = L.T($"每天首次用它陪玩 · 乐趣额外 +{GrowthBalance.ToyBonus}", $"First use each day · +{GrowthBalance.ToyBonus} extra fun");
            if (p.ToyBonusUsed) play += L.T(" · 今日已用", " · Used today");
            _toy.Show(p, theme.Toy, play, p.HasToy, p.ToyEquipped);
            _pillow.Show(p, theme.Pillow,
                L.T($"完整小睡 · 精力额外 +{GrowthBalance.PillowBonus}", $"Full nap · +{GrowthBalance.PillowBonus} extra energy"),
                p.HasPillow, p.PillowEquipped);
            int minutes = GrowthBalance.PaySeconds / 60;
            string bonus = L.T($"每工作 {minutes} 分钟多赚 {GrowthBalance.ToolBonus} 金",
                $"Earn {GrowthBalance.ToolBonus} extra coin per {minutes} min of work");
            bool ready = level >= GrowthBalance.ToolLevel;
            if (!ready) bonus += L.T($" · 专长 Lv.{GrowthBalance.ToolLevel} 解锁", $" · Requires skill Lv.{GrowthBalance.ToolLevel}");
            else if (p.HasTool) bonus += $" · {Clock(p.ToolSeconds)}/{Clock(GrowthBalance.PaySeconds)}";
            _tool.Show(p, theme.Tool, bonus, p.HasTool, p.ToolEquipped, ready);
        }

        private sealed class Slot
        {
            private readonly Item _item;
            private readonly Button _buy, _equip, _remove;
            private readonly int _price;

            internal Slot(GrowthView view, Panel panel, string key, GrowthAction buy, GrowthAction equip, GrowthAction remove)
            {
                _item = new Item(key.ToLowerInvariant(), key, key + "Effect");
                _price = GrowthCollection.Price(buy);
                _buy = view.Command(buy);
                _equip = view.Command(equip);
                _remove = view.Command(remove);
                _remove.Background = Ui.Brush("#E4F2E6");
                panel.Children.Add(Row(_item, new StackPanel { Children = { _buy, _equip, _remove } }, 18, 126));
            }

            internal void Show(GrowthProfile p, string name, string effect, bool owned, bool equipped, bool ready = true)
            {
                _item.Show(p.SkinId, name, effect, !ready);
                bool focused = _buy.IsKeyboardFocused || _equip.IsKeyboardFocused || _remove.IsKeyboardFocused;
                Set(_buy, !owned && ready && p.Coins >= _price, BuyFor(_price));
                Set(_equip, owned && !equipped, L.T("装备", "Equip"));
                Set(_remove, equipped, L.T("卸下", "Unequip"));
                _buy.Visibility = !owned ? Visibility.Visible : Visibility.Collapsed;
                _equip.Visibility = owned && !equipped ? Visibility.Visible : Visibility.Collapsed;
                _remove.Visibility = equipped ? Visibility.Visible : Visibility.Collapsed;
                AutomationProperties.SetHelpText(_buy, name);
                AutomationProperties.SetHelpText(_equip, name);
                AutomationProperties.SetHelpText(_remove, name);
                var current = !owned ? _buy : equipped ? _remove : _equip;
                if (focused && !current.IsKeyboardFocused) current.Focus();
            }
        }
    }
}
