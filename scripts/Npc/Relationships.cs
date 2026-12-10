using System;
using System.Collections.Generic;
using System.Linq;

namespace MedievalLife;

public class Relation
{
    public int Affection { get; set; }
    public int LastTalkDay { get; set; } = -1;
    public int LastGiftDay { get; set; } = -1;
}

/// <summary>Friendship, romance and marriage with villagers.</summary>
public class Relationships
{
    public const int ProposeThreshold = 80;

    private readonly Dictionary<string, Relation> _relations = new();
    public string SpouseId { get; private set; }

    public event Action Changed;

    public Relation Get(string npcId)
    {
        if (!_relations.TryGetValue(npcId, out var r)) _relations[npcId] = r = new Relation();
        return r;
    }

    public IEnumerable<KeyValuePair<string, Relation>> Known => _relations.Where(kv => kv.Value.LastTalkDay >= 0 || kv.Value.Affection != 0);

    public string Stage(string npcId)
    {
        if (npcId == SpouseId) return "Spouse";
        int a = Get(npcId).Affection;
        return a switch
        {
            < -30 => "Enemy",
            < 10 => "Stranger",
            < 35 => "Acquaintance",
            < 65 => "Friend",
            < 90 => "Close Friend",
            _ => "Beloved",
        };
    }

    private void Change(string npcId, int delta)
    {
        var r = Get(npcId);
        r.Affection = Math.Clamp(r.Affection + delta, -100, 100);
        Changed?.Invoke();
    }

    /// <summary>Morality colours first impressions: villagers warm to good people and fear cruel ones.</summary>
    public int AlignmentBias => Game.I.Morality.Alignment / 25;

    public string Chat(NpcDef npc)
    {
        var g = Game.I;
        var r = Get(npc.Id);
        if (r.LastTalkDay == g.Clock.Day) return "We've already talked today.";
        r.LastTalkDay = g.Clock.Day;
        int gain = 2 + g.Stats.SkillLevel(Skill.Charm) / 2 + AlignmentBias;
        Change(npc.Id, Math.Max(0, gain));
        g.Stats.AddSkillXp(Skill.Charm, 10);
        return gain > 2 ? "You share a pleasant chat. They seem to enjoy your company." : "You make small talk.";
    }

    public string Gift(NpcDef npc, string itemId)
    {
        var g = Game.I;
        var r = Get(npc.Id);
        if (r.LastGiftDay == g.Clock.Day) return "They've already received a gift from you today.";
        if (!g.Inventory.Remove(itemId)) return "You don't have that.";
        r.LastGiftDay = g.Clock.Day;

        var def = ItemDatabase.Get(itemId);
        int gain = itemId == npc.LovedGift ? 20 : def.Kind == ItemKind.Gift ? 10 : Math.Clamp(def.Value / 4, 1, 6);
        Change(npc.Id, gain);
        g.Stats.AddSkillXp(Skill.Charm, 15);
        return itemId == npc.LovedGift
            ? $"\"{def.Name}! How did you know? It's my favourite!\""
            : gain >= 10 ? $"\"Oh, a {def.Name}. That's very kind.\"" : $"\"A {def.Name}... thank you, I suppose.\"";
    }

    public bool CanPropose(NpcDef npc) =>
        npc.Romanceable && SpouseId == null && Get(npc.Id).Affection >= ProposeThreshold && Game.I.Inventory.Has("gold_ring");

    public string Propose(NpcDef npc)
    {
        if (!CanPropose(npc)) return "Now isn't the time.";
        Game.I.Inventory.Remove("gold_ring");
        SpouseId = npc.Id;
        Change(npc.Id, 10);
        Game.I.Morality.Act(2, 20, $"You and {npc.Name} are married!");
        return Game.I.Property.OwnsHome
            ? "\"Yes! A thousand times yes! I'll move into the cottage tonight.\""
            : "\"Yes! ...Though we'll need a home of our own. Buy one and I'll move in.\"";
    }

    /// <summary>The cruel option: intimidate a villager for money.</summary>
    public string Threaten(NpcDef npc)
    {
        var g = Game.I;
        int gold = 5 + g.Stats.Level * 3;
        g.Inventory.AddGold(gold);
        Change(npc.Id, -25);
        g.Morality.Act(-8, 2, $"You shake down {npc.Name} for {gold} gold.");
        return "\"T-take it! Just leave me be!\"";
    }

    public void ChangeAffection(string npcId, int delta) => Change(npcId, delta);

    public void DailyUpdate(int day)
    {
        if (SpouseId == null) return;
        var r = Get(SpouseId);
        // A neglected spouse grows distant; a happy one leaves you a little something.
        if (day - r.LastTalkDay > 2) Change(SpouseId, -4);
        else if (r.Affection >= 70 && day % 3 == 0)
        {
            Game.I.Inventory.Add("honey_cake");
            Game.I.Notify($"{NpcRegistry.NameOf(SpouseId)} baked you something.");
        }
    }

    public void WriteTo(SaveData d)
    {
        d.Relations = new Dictionary<string, Relation>(_relations);
        d.SpouseId = SpouseId;
    }

    public void ReadFrom(SaveData d)
    {
        _relations.Clear();
        foreach (var kv in d.Relations) _relations[kv.Key] = kv.Value;
        SpouseId = d.SpouseId;
        Changed?.Invoke();
    }
}
