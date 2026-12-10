using System.Linq;
using Godot;

namespace MedievalLife;

/// <summary>Third-person hero: movement, camera, melee combat and interaction.</summary>
public partial class Player : CharacterBody3D
{
    public static Player I { get; private set; }

    [Export] public float WalkSpeed = 5f;
    [Export] public float SprintSpeed = 9f;
    [Export] public float JumpVelocity = 5.5f;
    [Export] public float MouseSensitivity = 0.003f;
    [Export] public float AttackRange = 2.6f;
    [Export] public float AttackCooldown = 0.55f;
    [Export] public float InteractRange = 3f;

    public Vector3 RespawnPoint { get; set; }
    public IInteractable FocusedInteractable { get; private set; }
    public bool IsBlocking { get; private set; }

    private Node3D _yaw;
    private Node3D _pitch;
    private Node3D _model;
    private MeshInstance3D _sword;
    private OmniLight3D _aura;
    private float _attackTimer;
    private float _swingAnim;
    private float _gravity;

    public override void _Ready()
    {
        I = this;
        _gravity = (float)ProjectSettings.GetSetting("physics/3d/default_gravity");
        BuildBody();
        Game.I.Stats.Died += OnDied;
        Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    public override void _ExitTree()
    {
        Game.I.Stats.Died -= OnDied;
        if (I == this) I = null;
    }

    private void BuildBody()
    {
        AddChild(new CollisionShape3D
        {
            Shape = new CapsuleShape3D { Radius = 0.4f, Height = 1.8f },
            Position = new Vector3(0, 0.9f, 0),
        });

        _model = new Node3D();
        AddChild(_model);
        var tunic = new StandardMaterial3D { AlbedoColor = new Color(0.2f, 0.3f, 0.55f) };
        _model.AddChild(new MeshInstance3D
        {
            Mesh = new CapsuleMesh { Radius = 0.4f, Height = 1.5f, Material = tunic },
            Position = new Vector3(0, 0.75f, 0),
        });
        _model.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.25f, Height = 0.5f, Material = new StandardMaterial3D { AlbedoColor = new Color(0.95f, 0.8f, 0.65f) } },
            Position = new Vector3(0, 1.7f, 0),
        });
        _sword = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.08f, 0.08f, 1.1f), Material = new StandardMaterial3D { AlbedoColor = new Color(0.75f, 0.75f, 0.8f), Metallic = 0.8f, Roughness = 0.3f } },
            Position = new Vector3(0.5f, 1.0f, -0.5f),
        };
        _model.AddChild(_sword);

        // Morality aura: a soft light that shifts from red to gold.
        _aura = new OmniLight3D { OmniRange = 3f, LightEnergy = 0.6f, Position = new Vector3(0, 1.2f, 0) };
        AddChild(_aura);

        _yaw = new Node3D { Position = new Vector3(0, 1.6f, 0) };
        AddChild(_yaw);
        _pitch = new Node3D();
        _yaw.AddChild(_pitch);
        var arm = new SpringArm3D { SpringLength = 4.5f, Position = new Vector3(0.6f, 0, 0) };
        arm.AddExcludedObject(GetRid());
        _pitch.AddChild(arm);
        arm.AddChild(new Camera3D { Current = true, Fov = 70 });
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (Hud.I?.IsMenuOpen == true) return;

        if (e is InputEventMouseMotion mm && Input.MouseMode == Input.MouseModeEnum.Captured)
        {
            _yaw.RotateY(-mm.Relative.X * MouseSensitivity);
            _pitch.RotateX(-mm.Relative.Y * MouseSensitivity);
            _pitch.Rotation = new Vector3(Mathf.Clamp(_pitch.Rotation.X, -1.2f, 0.6f), 0, 0);
        }
        else if (e.IsActionPressed("attack"))
        {
            if (Input.MouseMode != Input.MouseModeEnum.Captured) Input.MouseMode = Input.MouseModeEnum.Captured;
            else TryAttack();
        }
        else if (e.IsActionPressed("interact") && FocusedInteractable != null)
        {
            FocusedInteractable.Interact(this);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        var stats = Game.I.Stats;
        bool controlsActive = Hud.I?.IsMenuOpen != true && !stats.IsDead;

        var velocity = Velocity;
        if (!IsOnFloor()) velocity.Y -= _gravity * dt;

        Vector2 input = controlsActive ? Input.GetVector("move_left", "move_right", "move_forward", "move_back") : Vector2.Zero;
        Vector3 dir = (_yaw.GlobalBasis * new Vector3(input.X, 0, input.Y)) with { Y = 0 };
        dir = dir.Normalized();

        IsBlocking = controlsActive && Input.IsActionPressed("block");
        bool sprinting = controlsActive && Input.IsActionPressed("sprint") && dir != Vector3.Zero && stats.Stamina > 1 && !IsBlocking;
        if (sprinting)
        {
            stats.DrainStamina(18f * dt);
            if ((int)(Engine.GetPhysicsFrames() % 120) == 0) stats.AddSkillXp(Skill.Endurance, 1);
        }
        float speed = IsBlocking ? WalkSpeed * 0.5f : sprinting ? SprintSpeed : WalkSpeed;

        velocity.X = Mathf.MoveToward(velocity.X, dir.X * speed, 40f * dt);
        velocity.Z = Mathf.MoveToward(velocity.Z, dir.Z * speed, 40f * dt);

        if (controlsActive && Input.IsActionJustPressed("jump") && IsOnFloor() && stats.TrySpendStamina(8))
            velocity.Y = JumpVelocity;

        Velocity = velocity;
        MoveAndSlide();

        if (dir != Vector3.Zero)
        {
            float targetYaw = Mathf.Atan2(-dir.X, -dir.Z);
            _model.Rotation = _model.Rotation with { Y = Mathf.LerpAngle(_model.Rotation.Y, targetYaw, 12f * dt) };
        }

        if (GlobalPosition.Y < -30) Teleport(RespawnPoint);

        _attackTimer -= dt;
        AnimateSword(dt);
        UpdateFocus();
        _aura.LightColor = Game.I.Morality.AuraColor;
        _aura.LightEnergy = 0.2f + Mathf.Abs(Game.I.Morality.Alignment) / 100f;
    }

    private void AnimateSword(float dt)
    {
        _swingAnim = Mathf.MoveToward(_swingAnim, 0, dt * 4f);
        float swing = Mathf.Sin(_swingAnim * Mathf.Pi);
        _sword.Rotation = IsBlocking ? new Vector3(0, 1.4f, 0) : new Vector3(-swing * 1.2f, swing * 1.5f, 0);
    }

    private void TryAttack()
    {
        var stats = Game.I.Stats;
        if (_attackTimer > 0 || stats.IsDead || !stats.TrySpendStamina(10)) return;
        _attackTimer = AttackCooldown;
        _swingAnim = 1f;

        float damage = 6 + Game.I.Inventory.WeaponPower + stats.SkillLevel(Skill.Swordplay) * 2 + stats.Level;
        Vector3 forward = -_model.GlobalBasis.Z;
        bool hit = false;

        foreach (var node in GetTree().GetNodesInGroup(Groups.Damageable).OfType<Node3D>())
        {
            if (node is not IDamageable target || target.IsDead) continue;
            Vector3 to = node.GlobalPosition - GlobalPosition;
            to.Y = 0;
            if (to.Length() > AttackRange || forward.Dot(to.Normalized()) < 0.35f) continue;
            target.TakeDamage(damage * (float)GD.RandRange(0.85, 1.15), this);
            hit = true;
        }
        if (hit) stats.AddSkillXp(Skill.Swordplay, 4);
    }

    /// <summary>Called by enemies. Blocking absorbs most of the hit at the cost of stamina.</summary>
    public void ReceiveHit(float damage)
    {
        var stats = Game.I.Stats;
        if (IsBlocking && stats.TrySpendStamina(damage * 0.8f))
        {
            damage *= 0.2f;
            stats.AddSkillXp(Skill.Endurance, 2);
        }
        stats.Damage(damage);
        Hud.I?.FlashDamage();
    }

    private void UpdateFocus()
    {
        IInteractable best = null;
        float bestDist = InteractRange;
        foreach (var node in GetTree().GetNodesInGroup(Groups.Interactable).OfType<Node3D>())
        {
            if (node is not IInteractable it || !it.CanInteract || !node.IsVisibleInTree()) continue;
            float d = node.GlobalPosition.DistanceTo(GlobalPosition);
            if (d < bestDist) { bestDist = d; best = it; }
        }
        FocusedInteractable = best;
    }

    private async void OnDied()
    {
        var g = Game.I;
        int lost = g.Inventory.Gold / 10;
        g.Inventory.AddGold(-lost);
        g.Notify($"You have fallen... and lost {lost} gold.");
        await ToSignal(GetTree().CreateTimer(2.5), SceneTreeTimer.SignalName.Timeout);
        Teleport(RespawnPoint);
        g.Stats.RestoreFully();
    }

    public void Teleport(Vector3 position)
    {
        GlobalPosition = position;
        Velocity = Vector3.Zero;
    }
}
