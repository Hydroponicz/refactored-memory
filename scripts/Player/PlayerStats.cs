using System;
using System.Collections.Generic;

namespace MedievalLife;

/// <summary>Use-based skills: they level up by doing the thing (MMO style).</summary>
public enum Skill { Swordplay, Endurance, Labor, Trade, Charm }

/// <summary>Character level, health, stamina and skills.</summary>
public class PlayerStats
{
    public int Level { get; private set; } = 1;
    public int Xp { get; private set; }
    public int XpToNext => (int)(100 * MathF.Pow(Level, 1.5f));

    public float MaxHealth => 80 + Level * 20 + SkillLevel(Skill.Endurance) * 5;
    public float Health { get; private set; } = 100;
    public float MaxStamina => 90 + SkillLevel(Skill.Endurance) * 10;
    public float Stamina { get; private set; } = 100;
    public bool IsDead => Health <= 0;

    private readonly Dictionary<Skill, int> _skillXp = new();

    public event Action<int> LeveledUp;
    public event Action<Skill, int> SkillLeveledUp;
    public event Action Died;

    public PlayerStats()
    {
        foreach (Skill s in Enum.GetValues<Skill>()) _skillXp[s] = 0;
        Health = MaxHealth;
        Stamina = MaxStamina;
    }

    public int SkillXp(Skill s) => _skillXp[s];
    public int SkillLevel(Skill s) => 1 + (int)MathF.Sqrt(_skillXp[s] / 25f);

    public void AddXp(int amount)
    {
        Xp += amount;
        while (Xp >= XpToNext)
        {
            Xp -= XpToNext;
            Level++;
            Health = MaxHealth;
            Stamina = MaxStamina;
            LeveledUp?.Invoke(Level);
        }
    }

    public void AddSkillXp(Skill s, int amount)
    {
        int before = SkillLevel(s);
        _skillXp[s] += amount;
        int after = SkillLevel(s);
        if (after > before) SkillLeveledUp?.Invoke(s, after);
    }

    public void Damage(float amount)
    {
        if (IsDead) return;
        Health = MathF.Max(0, Health - amount);
        if (IsDead) Died?.Invoke();
    }

    public void Heal(float amount) => Health = MathF.Min(MaxHealth, Health + amount);
    public void RestoreFully() { Health = MaxHealth; Stamina = MaxStamina; }

    public bool TrySpendStamina(float amount)
    {
        if (Stamina < amount) return false;
        Stamina -= amount;
        return true;
    }

    public void DrainStamina(float amount) => Stamina = MathF.Max(0, Stamina - amount);

    public void Regenerate(float delta)
    {
        if (IsDead) return;
        Stamina = MathF.Min(MaxStamina, Stamina + 12f * delta);
        Health = MathF.Min(MaxHealth, Health + 0.5f * delta);
    }

    public void WriteTo(SaveData d)
    {
        d.Level = Level; d.Xp = Xp; d.Health = Health;
        foreach (var kv in _skillXp) d.SkillXp[kv.Key.ToString()] = kv.Value;
    }

    public void ReadFrom(SaveData d)
    {
        Level = Math.Max(1, d.Level); Xp = d.Xp;
        foreach (var kv in d.SkillXp)
            if (Enum.TryParse<Skill>(kv.Key, out var s)) _skillXp[s] = kv.Value;
        Health = d.Health > 0 ? MathF.Min(d.Health, MaxHealth) : MaxHealth;
        Stamina = MaxStamina;
    }
}
