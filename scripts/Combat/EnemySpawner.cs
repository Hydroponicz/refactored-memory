using Godot;

namespace MedievalLife;

/// <summary>Keeps a camp or den populated. Slain enemies respawn after a delay, like an MMO.</summary>
public partial class EnemySpawner : Node3D
{
    public EnemyDef Def { get; init; }
    public int Count { get; init; } = 3;
    public int MinLevel { get; init; } = 1;
    public int MaxLevel { get; init; } = 2;
    public float Radius { get; init; } = 8f;
    public float RespawnSeconds { get; init; } = 45f;

    public override void _Ready()
    {
        for (int i = 0; i < Count; i++) Spawn();
    }

    private void Spawn()
    {
        float angle = (float)GD.RandRange(0, Mathf.Tau);
        float dist = (float)GD.RandRange(0, Radius);
        Vector3 home = GlobalPosition + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * dist;
        var enemy = new Enemy { Def = Def, Level = GD.RandRange(MinLevel, MaxLevel), Home = home };
        enemy.Died += _ => GetTree().CreateTimer(RespawnSeconds).Timeout += Spawn;
        AddChild(enemy);
        enemy.GlobalPosition = home + Vector3.Up;
    }
}
