using System;

namespace DesktopPet.PetGrowth;

internal static class GrowthOrderChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var day = new DateOnly(2026, 7, 1);
        var p = new GrowthProfile("deepseek") { Day = day, Coins = 5000, Meals = 2, Drinks = 1, Food = 15, Water = 40 };
        GrowthOrder Order(GrowthAction action, GrowthProfile? pet = null, bool working = false,
            bool focus = false, bool nap = false, bool queued = false) =>
            GrowthOrder.Create(pet ?? p, "DeepSeek", action, working, focus, nap, queued);
        bool Accepts(GrowthOrder order, GrowthProfile? pet = null, bool working = false,
            bool focus = false, bool nap = false, bool queued = false) =>
            order.Matches(pet ?? p, working, focus, nap, queued);
        bool Rejects(GrowthOrder order) => !string.IsNullOrWhiteSpace(order.Problem) && !Accepts(order);
        var veteran = p with { Xp = 360, Bond = 300 };
        check(Rejects(Order(GrowthAction.WinGame, veteran)) && Rejects(Order(GrowthAction.ShowDesk, veteran)) &&
            Rejects(Order(GrowthAction.AddressFirst, veteran)), "play_actions_are_panel_only");
        string previous = L.Language;
        try
        {
            foreach (var language in new[] { L.Chinese, L.English })
            {
                L.Initialize(language);
                var cast = GrowthCast.For(p.SkinId);
                var theme = GrowthTheme.For(p.SkinId);
                var purchase = Order(GrowthAction.BuyMeal);
                check(purchase is { Problem: null, SkinId: "deepseek", Action: GrowthAction.BuyMeal } &&
                    purchase.Summary.Contains("DeepSeek") && purchase.Summary.Contains(cast.Meal + " ×1") &&
                    purchase.Summary.Contains(L.T("支付 20 金币", "Pay 20 coins")) &&
                    purchase.Summary.Contains("5000 → 4980") && purchase.Summary.Contains("2 → 3"),
                    "order_wallet_and_recipient_" + language);
                var drink = Order(GrowthAction.UseDrink);
                check(drink.Summary.Contains(theme.Drink) && drink.Summary.Contains("1 → 0") &&
                    drink.Summary.Contains(L.T("水分 +50", "Hydration +50")) && drink.Summary.Contains(L.T("乐趣 +10", "Fun +10")) &&
                    !drink.Summary.Contains("5000") && Accepts(drink), "order_drink_bag_effects_" + language);
                var gift = Order(GrowthAction.BuyWish2, p with { WishDate = day, Bond = 50 });
                check(gift.Problem == null && gift.Summary.Contains(theme.Wish2) && gift.Summary.Contains("5000 → 4400") &&
                    !Accepts(gift, p with { WishDate = day, Bond = 49 }), "order_wish_requires_prior_gift_and_bond_" + language);
                var toy = Order(GrowthAction.EquipToy, p with { HasToy = true });
                check(toy.Problem == null && toy.Summary.Contains(theme.Toy) && toy.Summary.Contains("+15") && !Accepts(toy) &&
                    !Accepts(toy, p with { HasToy = true, ToyEquipped = true }), "order_equip_ownership_and_state_" + language);
            }
        }
        finally { L.Initialize(previous); }

        var buy = Order(GrowthAction.BuyMeal);
        check(Accepts(buy, p with { Revision = 91, WorkSeconds = 1, Food = 14.99 }) &&
            !Accepts(buy, p with { SkinId = "gpt" }) && !Accepts(buy, p with { Coins = 5010 }) &&
            !Accepts(buy, p with { Meals = 3 }) && !Accepts(buy, p with { Meals = 1 }),
            "order_rechecks_wallet_inventory_and_pet_not_timer");
        check(Rejects(Order(GrowthAction.BuyMeal, p with { Coins = 19 })) &&
            Rejects(Order(GrowthAction.BuyAndEat, p with { Food = 100 })) &&
            Rejects(Order(GrowthAction.BuyWish, p with { WishDate = day })) &&
            Rejects(Order(GrowthAction.BuyTool)) && Rejects(Order(GrowthAction.EatMeal, p with { Meals = 0 })),
            "order_denied_previews_stay_denied");
        var meal = Order(GrowthAction.EatMeal);
        check(Accepts(meal, p with { Food = 14.99 }) && !Accepts(meal, p with { Food = 98 }) &&
            !Accepts(meal, p with { Food = 100 }) && !Accepts(meal, p with { Meals = 0 }) &&
            !Accepts(meal, p with { CareMask = 1 }), "order_rechecks_capped_effects_and_bonus");
        var play = p with { HasToy = true, ToyEquipped = true };
        check(!Accepts(Order(GrowthAction.Play, play), play with { ToyBonusUsed = true }) &&
            !Accepts(Order(GrowthAction.Play, play), play with { ToyEquipped = false }),
            "order_rechecks_play_equipment_and_daily_bonus");
        var focus = Order(GrowthAction.Focus);
        var nap = Order(GrowthAction.Nap);
        var defer = Order(GrowthAction.Nap, working: true);
        check(Accepts(focus) && !Accepts(focus, focus: true) && !Accepts(focus, nap: true) &&
            Rejects(Order(GrowthAction.Focus, focus: true)), "order_start_focus_never_toggles_or_unexpectedly_wakes");
        check(Accepts(nap) && !Accepts(nap, working: true) && !Accepts(nap, nap: true) &&
            !Accepts(nap, queued: true) && Rejects(Order(GrowthAction.Nap, p with { Energy = 100 })) &&
            Rejects(Order(GrowthAction.Nap, queued: true)) && Rejects(Order(GrowthAction.Nap, nap: true)) &&
            Accepts(defer, working: true) && !Accepts(defer) && defer.Summary != nap.Summary, "order_nap_queue_guard");
        check(Rejects(Order(GrowthAction.PinCard1, p with { WishDate = day })) &&
            Rejects(Order(GrowthAction.UnpinCard, p with { PinnedCard = 1, WishDate = day })) &&
            Rejects(Order((GrowthAction)999)), "order_rejects_out_of_scope_actions");
    }
}
