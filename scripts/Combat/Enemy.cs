using Godot;

namespace MedievalLife;

/// <summary>
/// Simple MMO-style mob: wanders near its spawn, aggroes when the player is close,
/// leashes back home if dragged too far, and drops XP, gold and loot.
/// </summary>
public partial class Enemy : CharacterBody3D, IDamageable
{
    private enum State { Wander, Chase, Return, Dead }

    public EnemyDef Def { get; init; }
    public int Level { get; init; } = 1;
    public Vector3 Home { get; init; }
    public System.Action<Enemy> Died;

    public float MaxHealth => Def.BaseHealth * (1 + 0.25f * (Level - 1));
    public float Health { get; private set; }
    public bool IsDead => _state == State.Dead;

    private const float AggroRange = 14f;
    private const float LeashRange = 35f;
    private const float AttackRange = 1.9f;
    private const float AttackCooldown = 1.4f;

    private State _state = State.Wander;
    private Vector3 _wanderTarget;
    private float _wanderTimer;
    private float _attackTimer;
    private float _hitFlash;
    private float _gravity;
    private Label3D _label;
    private StandardMaterial3D _material;

    public override void _Ready()
    {
        _gravity = (float)ProjectSettings.GetSetting("physics/3d/default_gravity");
        Health = MaxHealth;
        AddToGroup(Groups.Damageable);
        _wanderTarget = Home;

        float s = Def.Size;
        bool quadruped = Def.Type == "wolf";
        AddChild(new CollisionShape3D
        {
            Shape = new CapsuleShape3D { Radius = 0.4f * s, Height = 1.6f * s },
            Position = new Vector3(0, 0.8f * s, 0),
        });

        _material = new StandardMaterial3D
        {
            AlbedoColor = quadruped ? new Color(0.35f, 0.33f, 0.3f) : new Color(0.35f, 0.2f, 0.15f),
        };
        Mesh body = quadruped
            ? new BoxMesh { Size = new Vector3(0.5f, 0.55f, 1.2f) * s, Material = _material }
            : new CapsuleMesh { Radius = 0.4f * s, Height = 1.6f * s, Material = _material };
        AddChild(new MeshInstance3D { Mesh = body, Position = new Vector3(0, quadruped ? 0.5f * s : 0.8f * s, 0) });
        // A "face" so you can tell which way it's looking.
        AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.3f, 0.3f, 0.3f) * s, Material = _material },
            Position = new Vector3(0, quadruped ? 0.75f * s : 1.5f * s, -0.55f * s),
        });

        _label = new Label3D
        {
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Position = new Vector3(0, 2.1f * s, 0),
            FontSize = 40,
            OutlineSize = 8,
            NoDepthTest = false,
        };
        AddChild(_label);
        UpdateLabel();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (IsDead) return;
        float dt = (float)delta;
        var player = Player.I;
        bool playerAlive = player != null && !Game.I.Stats.IsDead;
        float toPlayer = playerAlive ? GlobalPosition.DistanceTo(player.GlobalPosition) : float.MaxValue;
        float fromHome = GlobalPosition.DistanceTo(Home);

        switch (_state)
        {
            case State.Wander:
                if (toPlayer < AggroRange) _state = State.Chase;
                break;
            case State.Chase:
                if (!playerAlive || fromHome > LeashRange) _state = State.Return;
                break;
            case State.Return:
                Health = Mathf.Min(MaxHealth, Health + MaxHealth * dt);
                if (fromHome < 2f) { _state = State.Wander; UpdateLabel(); }
                break;
        }

        Vector3 target = _state switch
        {
            State.Chase => player.GlobalPosition,
            State.Return => Home,
            _ => NextWanderTarget(dt),
        };
        float speed = _state == State.Wander ? Def.Speed * 0.3f : Def.Speed;

        _attackTimer -= dt;
        if (_state == State.Chase && toPlayer < AttackRange)
        {
            speed = 0;
            if (_attackTimer <= 0)
            {
                _attackTimer = AttackCooldown;
                player.ReceiveHit(Def.BaseDamage * (1 + 0.2f * (Level - 1)));
            }
        }

        Vector3 to = (target - GlobalPosition) with { Y = 0 };
        var velocity = Velocity;
        if (to.Length() > 0.5f && speed > 0)
        {
            Vector3 dir = to.Normalized();
            velocity.X = dir.X * speed;
            velocity.Z = dir.Z * speed;
            Rotation = Rotation with { Y = Mathf.LerpAngle(Rotation.Y, Mathf.Atan2(-dir.X, -dir.Z), 10f * dt) };
        }
        else
        {
            velocity.X = velocity.Z = 0;
            if (_state == State.Chase && playerAlive)
            {
                Vector3 look = (player.GlobalPosition - GlobalPosition) with { Y = 0 };
                if (look.LengthSquared() > 0.01f)
                    Rotation = Rotation with { Y = Mathf.Atan2(-look.X, -look.Z) };
            }
        }
        velocity.Y = IsOnFloor() ? 0 : velocity.Y - _gravity * dt;
        Velocity = velocity;
        MoveAndSlide();

        if (_hitFlash > 0)
        {
            _hitFlash -= dt;
            _material.EmissionEnabled = _hitFlash > 0;
        }
    }

    private Vector3 NextWanderTarget(float dt)
    {
        _wanderTimer -= dt;
        if (_wanderTimer <= 0)
        {
            _wanderTimer = (float)GD.RandRange(3.0, 7.0);
            float angle = (float)GD.RandRange(0, Mathf.Tau);
            float dist = (float)GD.RandRange(0, 8.0);
            _wanderTarget = Home + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * dist;
        }
        return _wanderTarget;
    }

    public void TakeDamage(float amount, Node3D source)
    {
        if (IsDead) return;
        Health -= amount;
        _hitFlash = 0.12f;
        _material.Emission = Colors.White;
        _material.EmissionEnergyMultiplier = 0.6f;
        if (_state == State.Wander) _state = State.Chase;
        if (Health <= 0) Die();
        else UpdateLabel();
    }

    private void Die()
    {
        _state = State.Dead;
        var g = Game.I;
        int xp = Def.BaseXp * Level;
        g.Stats.AddXp(xp);
        int gold = (int)GD.RandRange(Def.GoldMin, Def.GoldMax) * Level;
        if (gold > 0) g.Inventory.AddGold(gold);
        g.Notify($"{Def.Name} slain. +{xp} XP{(gold > 0 ? $", +{gold} gold" : "")}");

        if (Def.Loot != null && GD.Randf() < Def.LootChance)
        {
            // Only drop the quest sack while someone actually wants it.
            bool questItem = ItemDatabase.Get(Def.Loot)?.Kind == ItemKind.Quest && Def.Loot == "stolen_goods";
            if (!questItem || (g.Quests.IsActive("stolen_harvest") && !g.Inventory.Has("stolen_goods")))
                g.Inventory.Add(Def.Loot);
        }

        g.Quests.OnEnemyKilled(Def.Type);
        if (Def.Type == "bandit_chief") g.Quests.OnEnemyKilled("bandit");
        g.Morality.Act(0, 1);
        Died?.Invoke(this);
        QueueFree();
    }

    private void UpdateLabel()
    {
        _label.Text = $"{Def.Name}  Lv{Level}\n{Mathf.CeilToInt(Health)}/{Mathf.CeilToInt(MaxHealth)}";
        int diff = Level - Game.I.Stats.Level;
        _label.Modulate = diff >= 3 ? new Color(1, 0.3f, 0.3f) : diff >= 1 ? new Color(1, 0.8f, 0.3f) : Colors.White;
    }
}
