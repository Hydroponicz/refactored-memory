using System.Collections.Generic;
using Godot;

namespace MedievalLife;

public enum NpcRole { Blacksmith, Baker, Farmer, Herbalist, Guard, Innkeeper, Beggar }

/// <summary>Static description of a villager. The live node is <see cref="Npc"/>.</summary>
public record NpcDef(
    string Id,
    string Name,
    NpcRole Role,
    Color Color,
    string LovedGift,
    bool Romanceable,
    string[] Shop,          // item ids sold, or null
    string Greeting);

public static class NpcRegistry
{
    private static readonly Dictionary<string, NpcDef> Defs = new();
    private static readonly Dictionary<string, Npc> Live = new();

    static NpcRegistry()
    {
        Add(new("aldric", "Aldric", NpcRole.Blacksmith, new Color(0.45f, 0.3f, 0.2f), "meat_pie", false,
            new[] { "iron_sword", "steel_longsword" }, "Need something sharpened? Or something sharper?"));
        Add(new("mira", "Mira", NpcRole.Baker, new Color(0.9f, 0.75f, 0.55f), "wildflowers", true,
            new[] { "bread", "meat_pie", "honey_cake", "apple" }, "Fresh from the oven, and still warm!"));
        Add(new("tomas", "Tomas", NpcRole.Farmer, new Color(0.4f, 0.55f, 0.25f), "ale", false,
            null, "Another hard season. The fields don't care how tired I am."));
        Add(new("elowen", "Elowen", NpcRole.Herbalist, new Color(0.3f, 0.6f, 0.5f), "silver_brooch", true,
            new[] { "wildflowers", "silver_brooch", "gold_ring" }, "Mind the nettles, they bite back."));
        Add(new("gareth", "Captain Gareth", NpcRole.Guard, new Color(0.35f, 0.35f, 0.5f), "ale", true,
            null, "Keep your blade sheathed inside the walls."));
        Add(new("bryn", "Bryn", NpcRole.Innkeeper, new Color(0.6f, 0.25f, 0.25f), "honey_cake", true,
            new[] { "ale", "bread", "meat_pie" }, "Welcome to the Sleeping Hound! A room's five gold."));
        Add(new("wil", "Old Wil", NpcRole.Beggar, new Color(0.4f, 0.4f, 0.35f), "bread", false,
            null, "Spare a coin for an old soldier?"));
    }

    private static void Add(NpcDef d) => Defs[d.Id] = d;

    public static NpcDef Get(string id) => Defs.TryGetValue(id, out var d) ? d : null;
    public static string NameOf(string id) => Get(id)?.Name ?? id;
    public static IEnumerable<NpcDef> All => Defs.Values;

    public static void RegisterLive(Npc npc) => Live[npc.Def.Id] = npc;
    public static void UnregisterLive(Npc npc) => Live.Remove(npc.Def.Id);
    public static Npc GetLive(string id) => Live.TryGetValue(id, out var n) ? n : null;
}
