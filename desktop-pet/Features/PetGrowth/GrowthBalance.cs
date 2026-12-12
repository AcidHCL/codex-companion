namespace DesktopPet.PetGrowth;

internal enum GrowthPeriod { Idle, Work, Nap }
internal enum GrowthAction
{
    BuyMeal, BuyAndEat, EatMeal, BuyWish, FreeMeal, Drink, Play, Focus, Nap,
    BuyDrink, UseDrink, BuyToy, BuyPillow, BuyTool,
    EquipToy, UnequipToy, EquipPillow, UnequipPillow, EquipTool, UnequipTool,
    BuyWish2, BuyWish3, UnpinCard,
    // The album maps card slots by offset. Keep these eight actions contiguous.
    PinCard0, PinCard1, PinCard2, PinCard3, PinCard4, PinCard5, PinCard6, PinCard7,
    AutoMeal, AutoDrink,
    WinGame, ShowDesk, HideDesk, AddressDefault, AddressFirst, AddressSecond,
    RoomDay, RoomNight
}

internal static class GrowthBalance
{
    internal const int MealPrice = 20, WishPrice = 120, FocusSeconds = 25 * 60, NapSeconds = 20 * 60;
    internal const int PaySeconds = 5 * 60, PayCoins = 10;
    internal const int DrinkPrice = 12, ToyPrice = 80, PillowPrice = 360, ToolPrice = 240;
    internal const int Wish2Price = 600, Wish3Price = 2400;
    internal const int Wish2Bond = 50, Wish3Bond = 150, ToolLevel = 3;
    internal const int ToyBonus = 15, ToolBonus = 1, PillowBonus = 10;
}
