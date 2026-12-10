using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace MedievalLife;

/// <summary>Everything that persists between sessions. Plain data so System.Text.Json can handle it.</summary>
public class SaveData
{
    public int Day { get; set; }
    public float Minute { get; set; }
    public int Level { get; set; }
    public int Xp { get; set; }
    public float Health { get; set; }
    public Dictionary<string, int> SkillXp { get; set; } = new();
    public int Alignment { get; set; }
    public int Renown { get; set; }
    public int Gold { get; set; }
    public Dictionary<string, int> Items { get; set; } = new();
    public string EquippedWeapon { get; set; }
    public Dictionary<string, QuestProgress> ActiveQuests { get; set; } = new();
    public List<string> CompletedQuests { get; set; } = new();
    public Dictionary<string, Relation> Relations { get; set; } = new();
    public string SpouseId { get; set; }
    public List<string> OwnedHouses { get; set; } = new();
    public float PosX { get; set; }
    public float PosY { get; set; }
    public float PosZ { get; set; }
}

public static class SaveSystem
{
    private const string SavePath = "user://savegame.json";

    public static bool HasSave => FileAccess.FileExists(SavePath);

    public static void Save(bool silent = false)
    {
        var g = Game.I;
        var data = new SaveData
        {
            Day = g.Clock.Day,
            Minute = g.Clock.MinuteOfDay,
        };
        g.Stats.WriteTo(data);
        g.Morality.WriteTo(data);
        g.Inventory.WriteTo(data);
        g.Quests.WriteTo(data);
        g.Relationships.WriteTo(data);
        g.Property.WriteTo(data);
        if (Player.I != null)
        {
            var p = Player.I.GlobalPosition;
            (data.PosX, data.PosY, data.PosZ) = (p.X, p.Y, p.Z);
        }

        using var file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Write);
        if (file == null)
        {
            g.Notify($"Save failed: {FileAccess.GetOpenError()}");
            return;
        }
        file.StoreString(JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
        if (!silent) g.Notify("Game saved.");
    }

    public static bool Load()
    {
        var g = Game.I;
        if (!HasSave)
        {
            g.Notify("No save found.");
            return false;
        }
        using var file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Read);
        var data = JsonSerializer.Deserialize<SaveData>(file.GetAsText());
        if (data == null) return false;

        g.Clock.Restore(data.Day, data.Minute);
        g.Stats.ReadFrom(data);
        g.Morality.ReadFrom(data);
        g.Inventory.ReadFrom(data);
        g.Quests.ReadFrom(data);
        g.Relationships.ReadFrom(data);
        g.Property.ReadFrom(data);
        Player.I?.Teleport(new Vector3(data.PosX, data.PosY, data.PosZ));
        g.Notify("Game loaded.");
        return true;
    }
}
