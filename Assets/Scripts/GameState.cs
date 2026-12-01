using System.Collections.Generic;

/// <summary>
/// Single source of truth for the shop economy.
/// Money is ALWAYS integer cents. Never floats. (Concept doc §7.)
/// </summary>
public static class GameState
{
    public static int CashCents = 25000;   // $250.00 start (Chapter 1, Scene 1.1)
    public static int Day = 1;
    public static int Level = 1;           // L1 accessories, L2 used phones at $900
    public static int GoalCents = 90000;   // $900 -> Level 2
    public static int Reputation = 50;     // 0-100%

    // Day economy (Phase 1): revenue from sales, expenses from stock
    // purchases, rent charged once at End Day. All integer cents.
    public static int DayRevenueCents = 0;
    public static int DayExpensesCents = 0;  // stock purchases
    public static int DayRentCents = 0;      // rent charged this day
    public static int DayCustomersServed = 0;
    public static int RentCents = 1000;      // $10.00/day rent

    public static void ResetDay()
    {
        DayRevenueCents = 0;
        DayExpensesCents = 0;
        DayRentCents = 0;
        DayCustomersServed = 0;
    }

    public static int TotalStock()
    {
        int n = 0;
        foreach (string id in ItemOrder) n += Items[id].Stock;
        return n;
    }

    public static readonly Dictionary<string, ItemDef> Items = new Dictionary<string, ItemDef>
    {
        // buy cost / sell price from concept doc §7.1 (Stage 1 accessories)
        { "charger", new ItemDef("charger", "Fast Charger",     200, 600, 5) },
        { "cable",   new ItemDef("cable",   "Braided Cable",    100, 400, 5) },
        { "case",    new ItemDef("case",    "Silicone Case",    150, 500, 3) },
        { "earbuds", new ItemDef("earbuds", "Wireless Earbuds", 200, 600, 2) },
    };

    public static readonly string[] ItemOrder = { "charger", "cable", "case", "earbuds" };

    public static string FormatMoney(int cents)
    {
        string sign = cents < 0 ? "-" : "";
        int a = System.Math.Abs(cents);
        return sign + "$" + (a / 100) + "." + (a % 100).ToString("00");
    }

    public class ItemDef
    {
        public string Id;
        public string Name;
        public int CostCents;
        public int SellCents;
        public int Stock;
        public string WantText;

        public ItemDef(string id, string name, int costCents, int sellCents, int stock)
        {
            Id = id;
            Name = name;
            CostCents = costCents;
            SellCents = sellCents;
            Stock = stock;
            WantText = WantLine(id);
        }

        static string WantLine(string id)
        {
            switch (id)
            {
                case "charger": return "I need a fast charger!";
                case "cable":   return "My cable broke, I need a new one!";
                case "case":    return "A strong case for my phone, please!";
                case "earbuds": return "Do you have wireless earbuds?";
                default:        return "I want to buy something!";
            }
        }
    }
}
