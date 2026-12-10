using System;
using Godot;

namespace MedievalLife;

/// <summary>
/// Autoload singleton ("Game" in project.godot). Owns every persistent game system
/// so scenes can come and go while the player's life carries on.
/// </summary>
public partial class Game : Node
{
    public static Game I { get; private set; }

    public Clock Clock { get; } = new();
    public PlayerStats Stats { get; } = new();
    public Morality Morality { get; } = new();
    public Inventory Inventory { get; } = new();
    public QuestManager Quests { get; } = new();
    public Relationships Relationships { get; } = new();
    public PropertyManager Property { get; } = new();

    /// <summary>Raised for any message that should appear in the on-screen log.</summary>
    public event Action<string> Message;

    public void Notify(string text)
    {
        GD.Print(text);
        Message?.Invoke(text);
    }

    public override void _EnterTree()
    {
        I = this;
        InputSetup.Register();
        Clock.DayChanged += OnDayChanged;
        Stats.LeveledUp += lvl => Notify($"*** You reached level {lvl}! ***");
        Stats.SkillLeveledUp += (skill, lvl) => Notify($"{skill} improved to {lvl}.");
    }

    public override void _Process(double delta)
    {
        Clock.Advance(delta);
        Stats.Regenerate((float)delta);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e.IsActionPressed("quick_save")) SaveSystem.Save();
        else if (e.IsActionPressed("quick_load")) SaveSystem.Load();
    }

    private void OnDayChanged(int day)
    {
        Notify($"Dawn of day {day} ({Clock.Season}).");
        Property.CollectDailyIncome();
        Relationships.DailyUpdate(day);
        Quests.ResetDailyQuests();
        SaveSystem.Save(silent: true);
    }
}
