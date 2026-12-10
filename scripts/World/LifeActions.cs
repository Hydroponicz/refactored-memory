using Godot;

namespace MedievalLife;

/// <summary>Shared everyday actions: sleeping, working odd jobs, praying.</summary>
public static class LifeActions
{
    public static void Sleep()
    {
        var g = Game.I;
        g.Notify("You sleep soundly until morning.");
        g.Clock.SkipToHour(6);
        g.Stats.RestoreFully();
        Hud.I?.FadeFromBlack();
    }

    public static void ChopWood()
    {
        var g = Game.I;
        if (!g.Stats.TrySpendStamina(25)) { g.Notify("You're too tired to chop wood."); return; }
        g.Clock.AddMinutes(30);
        int bundles = 1 + g.Stats.SkillLevel(Skill.Labor) / 3;
        g.Inventory.Add("firewood", bundles);
        g.Stats.AddSkillXp(Skill.Labor, 8);
    }

    private static int _lastPrayDay = -1;

    public static void Pray()
    {
        var g = Game.I;
        if (_lastPrayDay == g.Clock.Day) { g.Notify("You have already prayed today."); return; }
        _lastPrayDay = g.Clock.Day;
        g.Stats.RestoreFully();
        g.Morality.Act(1, 0, "You pray at the shrine and feel renewed.");
    }
}

/// <summary>Well-known world locations, filled in by <see cref="WorldBuilder"/>.</summary>
public static class World
{
    public static Vector3 PlayerHome;
    public static Vector3 Bakery;
    public static Vector3 SpawnPoint;
}
