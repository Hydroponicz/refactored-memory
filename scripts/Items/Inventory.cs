using System;
using System.Collections.Generic;
using System.Linq;

namespace MedievalLife;

public class Inventory
{
    private readonly Dictionary<string, int> _items = new();

    public int Gold { get; private set; } = 25;
    public string EquippedWeapon { get; private set; }
    public IReadOnlyDictionary<string, int> Items => _items;
    public int WeaponPower => ItemDatabase.Get(EquippedWeapon)?.Power ?? 0;

    public event Action Changed;

    public Inventory()
    {
        Add("rusty_sword", 1, silent: true);
        Add("bread", 2, silent: true);
        EquippedWeapon = "rusty_sword";
    }

    public int Count(string id) => _items.TryGetValue(id, out var n) ? n : 0;
    public bool Has(string id, int n = 1) => Count(id) >= n;

    public void Add(string id, int n = 1, bool silent = false)
    {
        if (n <= 0) return;
        _items[id] = Count(id) + n;
        if (!silent) Game.I?.Notify($"+{n} {ItemDatabase.NameOf(id)}");
        Changed?.Invoke();
    }

    public bool Remove(string id, int n = 1)
    {
        if (!Has(id, n)) return false;
        _items[id] -= n;
        if (_items[id] <= 0)
        {
            _items.Remove(id);
            if (EquippedWeapon == id) EquippedWeapon = null;
        }
        Changed?.Invoke();
        return true;
    }

    public void AddGold(int amount)
    {
        Gold = Math.Max(0, Gold + amount);
        Changed?.Invoke();
    }

    public bool SpendGold(int amount)
    {
        if (Gold < amount) return false;
        Gold -= amount;
        Changed?.Invoke();
        return true;
    }

    public void Equip(string id)
    {
        if (ItemDatabase.Get(id)?.Kind != ItemKind.Weapon || !Has(id)) return;
        EquippedWeapon = id;
        Game.I?.Notify($"Equipped {ItemDatabase.NameOf(id)}.");
        Changed?.Invoke();
    }

    /// <summary>Eat food. Returns false if the item isn't edible.</summary>
    public bool Use(string id)
    {
        var def = ItemDatabase.Get(id);
        if (def == null || def.Kind != ItemKind.Food || !Remove(id)) return false;
        Game.I.Stats.Heal(def.Power);
        Game.I.Notify($"You eat the {def.Name}.");
        return true;
    }

    public void WriteTo(SaveData d)
    {
        d.Gold = Gold;
        d.Items = _items.ToDictionary(k => k.Key, v => v.Value);
        d.EquippedWeapon = EquippedWeapon;
    }

    public void ReadFrom(SaveData d)
    {
        Gold = d.Gold;
        _items.Clear();
        foreach (var kv in d.Items) _items[kv.Key] = kv.Value;
        EquippedWeapon = d.EquippedWeapon;
        Changed?.Invoke();
    }
}
