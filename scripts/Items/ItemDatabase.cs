using System.Collections.Generic;

namespace MedievalLife;

public enum ItemKind { Weapon, Food, Gift, Material, Ring, Quest }

/// <param name="Power">Weapon damage bonus, or health restored for food.</param>
public record ItemDef(string Id, string Name, ItemKind Kind, int Value, int Power = 0, string Description = "");

/// <summary>
/// All item definitions. Data lives in code for now; move it to JSON or Godot Resources
/// once the item list grows.
/// </summary>
public static class ItemDatabase
{
    private static readonly Dictionary<string, ItemDef> Items = new();

    static ItemDatabase()
    {
        Add(new("rusty_sword", "Rusty Sword", ItemKind.Weapon, 10, 6, "Better than your fists. Barely."));
        Add(new("iron_sword", "Iron Sword", ItemKind.Weapon, 60, 14, "Honest work from the village forge."));
        Add(new("steel_longsword", "Steel Longsword", ItemKind.Weapon, 180, 26, "Balanced, sharp and expensive."));
        Add(new("oathkeeper", "Oathkeeper", ItemKind.Weapon, 400, 40, "A blade gifted to those the village trusts."));

        Add(new("bread", "Loaf of Bread", ItemKind.Food, 4, 25, "Restores 25 health."));
        Add(new("apple", "Apple", ItemKind.Food, 2, 10, "Restores 10 health."));
        Add(new("meat_pie", "Meat Pie", ItemKind.Food, 12, 60, "Restores 60 health."));
        Add(new("ale", "Mug of Ale", ItemKind.Food, 3, 5, "Liquid courage."));

        Add(new("wildflowers", "Wildflowers", ItemKind.Gift, 5, 0, "Most villagers like flowers."));
        Add(new("honey_cake", "Honey Cake", ItemKind.Gift, 15, 0, "A sweet gift. Very well liked."));
        Add(new("silver_brooch", "Silver Brooch", ItemKind.Gift, 60, 0, "A fine gift for someone special."));
        Add(new("gold_ring", "Gold Ring", ItemKind.Ring, 120, 0, "Give it to someone who adores you to propose."));

        Add(new("herb", "Healing Herb", ItemKind.Material, 3, 0, "Herbalists pay for these."));
        Add(new("wolf_pelt", "Wolf Pelt", ItemKind.Material, 8, 0, "Sell it, or turn it in for bounties."));
        Add(new("firewood", "Firewood", ItemKind.Material, 2, 0, "Always in demand."));
        Add(new("stolen_goods", "Sack of Stolen Goods", ItemKind.Quest, 40, 0, "Belongs to farmer Tomas... or does it?"));
        Add(new("bandit_token", "Bandit Token", ItemKind.Quest, 5, 0, "Proof of a bandit defeated."));
    }

    private static void Add(ItemDef def) => Items[def.Id] = def;

    public static ItemDef Get(string id) => Items.TryGetValue(id, out var d) ? d : null;
    public static string NameOf(string id) => Get(id)?.Name ?? id;
    public static IEnumerable<ItemDef> All => Items.Values;
}
