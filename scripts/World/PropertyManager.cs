using System;
using System.Collections.Generic;
using System.Linq;

namespace MedievalLife;

public record HouseDef(string Id, string Name, int Price, int DailyRent, bool IsHome);

/// <summary>Buy houses to live in or rent out for daily income.</summary>
public class PropertyManager
{
    public static readonly HouseDef[] Houses =
    {
        new("cottage", "Hillside Cottage", 250, 0, true),
        new("mill_house", "The Old Mill House", 600, 30, false),
        new("market_stall", "Market Stall", 300, 15, false),
    };

    private readonly HashSet<string> _owned = new();

    public event Action Changed;

    public bool Owns(string id) => _owned.Contains(id);
    public bool OwnsHome => Houses.Any(h => h.IsHome && Owns(h.Id));
    public IEnumerable<HouseDef> Owned => Houses.Where(h => Owns(h.Id));
    public static HouseDef Get(string id) => Houses.FirstOrDefault(h => h.Id == id);

    public bool Buy(string id)
    {
        var h = Get(id);
        if (h == null || Owns(id)) return false;
        if (!Game.I.Inventory.SpendGold(h.Price))
        {
            Game.I.Notify($"You need {h.Price} gold to buy {h.Name}.");
            return false;
        }
        _owned.Add(id);
        Game.I.Morality.Act(0, 10, $"You bought {h.Name}!");
        Changed?.Invoke();
        return true;
    }

    public void CollectDailyIncome()
    {
        int rent = Owned.Sum(h => h.DailyRent);
        if (rent <= 0) return;
        Game.I.Inventory.AddGold(rent);
        Game.I.Notify($"Collected {rent} gold in rent.");
    }

    public void WriteTo(SaveData d) => d.OwnedHouses = _owned.ToList();

    public void ReadFrom(SaveData d)
    {
        _owned.Clear();
        foreach (var id in d.OwnedHouses) _owned.Add(id);
        Changed?.Invoke();
    }
}
