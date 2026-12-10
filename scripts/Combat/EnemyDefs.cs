namespace MedievalLife;

public record EnemyDef(
    string Type,
    string Name,
    float BaseHealth,
    float BaseDamage,
    float Speed,
    int BaseXp,
    int GoldMin,
    int GoldMax,
    string Loot,
    float LootChance,
    float Size);

public static class EnemyDefs
{
    public static readonly EnemyDef Wolf = new("wolf", "Wolf", 30, 6, 6.5f, 20, 0, 0, "wolf_pelt", 0.6f, 0.7f);
    public static readonly EnemyDef Bandit = new("bandit", "Bandit", 55, 10, 4.5f, 40, 3, 12, "bandit_token", 1f, 1f);
    public static readonly EnemyDef BanditChief = new("bandit_chief", "Bandit Chief", 160, 18, 4.2f, 150, 30, 60, "stolen_goods", 1f, 1.3f);
}
