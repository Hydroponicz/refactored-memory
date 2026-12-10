using Godot;

namespace MedievalLife;

/// <summary>
/// A villager with a daily routine and simple needs (life-sim layer).
/// They sleep at home, work by day, drink at the tavern in the evening,
/// and react to the player's morality and their relationship with them.
/// </summary>
public partial class Npc : CharacterBody3D, IInteractable
{
    public NpcDef Def { get; init; }
    public Vector3 HomePos { get; init; }
    public Vector3 WorkPos { get; init; }
    public Vector3 SocialPos { get; init; }
    public Vector3 SquarePos { get; init; }

    // Needs, 0 (desperate) .. 100 (satisfied).
    public float Energy { get; private set; } = 80;
    public float Hunger { get; private set; } = 80;
    public float Social { get; private set; } = 60;
    public string Activity { get; private set; } = "Idle";
    public bool Asleep { get; private set; }

    public string Mood => ((Energy + Hunger + Social) / 3f) switch
    {
        > 70 => "Cheerful",
        > 45 => "Content",
        > 25 => "Weary",
        _ => "Miserable",
    };

    public string Prompt => $"Talk to {Def.Name}";
    public bool CanInteract => !Asleep && Hud.I?.IsMenuOpen != true;

    private const float WalkSpeed = 2.6f;
    private Label3D _nameLabel;
    private Label3D _barkLabel;
    private float _barkTimer;
    private float _barkCooldown;
    private float _stuckTimer;
    private Vector3 _sidestep;
    private float _gravity;
    private Vector3 _currentTarget;

    public override void _Ready()
    {
        _gravity = (float)ProjectSettings.GetSetting("physics/3d/default_gravity");
        AddToGroup(Groups.Npc);
        AddToGroup(Groups.Interactable);
        NpcRegistry.RegisterLive(this);

        AddChild(new CollisionShape3D
        {
            Shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.75f },
            Position = new Vector3(0, 0.875f, 0),
        });
        AddChild(new MeshInstance3D
        {
            Mesh = new CapsuleMesh { Radius = 0.35f, Height = 1.45f, Material = new StandardMaterial3D { AlbedoColor = Def.Color } },
            Position = new Vector3(0, 0.725f, 0),
        });
        AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.22f, Height = 0.44f, Material = new StandardMaterial3D { AlbedoColor = new Color(0.9f, 0.75f, 0.6f) } },
            Position = new Vector3(0, 1.62f, 0),
        });

        _nameLabel = new Label3D
        {
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Position = new Vector3(0, 2.15f, 0),
            FontSize = 36,
            OutlineSize = 8,
        };
        AddChild(_nameLabel);
        _barkLabel = new Label3D
        {
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Position = new Vector3(0, 2.6f, 0),
            FontSize = 32,
            OutlineSize = 8,
            Modulate = new Color(1f, 0.95f, 0.7f),
            Visible = false,
        };
        AddChild(_barkLabel);
    }

    public override void _ExitTree() => NpcRegistry.UnregisterLive(this);

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        float gameMinutes = dt * Game.I.Clock.GameMinutesPerRealSecond;
        UpdateNeeds(gameMinutes);

        Vector3 target = ChooseTarget();
        _currentTarget = target;
        bool arrived = MoveTowards(target, dt);

        // Sleeping villagers go indoors: hide them while they're at home.
        bool shouldSleep = Activity == "Sleeping" && arrived;
        if (shouldSleep != Asleep)
        {
            Asleep = shouldSleep;
            Visible = !Asleep;
            CollisionLayer = Asleep ? 0u : 1u;
        }

        if (arrived) SatisfyNeeds(gameMinutes);
        UpdateBark(dt);
        _nameLabel.Text = $"{Def.Name}\n[{Activity}]";
    }

    private void UpdateNeeds(float minutes)
    {
        if (!Asleep) Energy = Mathf.Max(0, Energy - minutes * 0.06f);
        Hunger = Mathf.Max(0, Hunger - minutes * 0.08f);
        Social = Mathf.Max(0, Social - minutes * 0.05f);
    }

    private void SatisfyNeeds(float minutes)
    {
        switch (Activity)
        {
            case "Sleeping": Energy = Mathf.Min(100, Energy + minutes * 0.25f); break;
            case "Eating": Hunger = Mathf.Min(100, Hunger + minutes * 2f); break;
            case "At the tavern": Social = Mathf.Min(100, Social + minutes * 0.4f); Hunger = Mathf.Min(100, Hunger + minutes * 0.2f); break;
        }
    }

    /// <summary>The daily schedule, bent by needs. Extend this for richer routines.</summary>
    private Vector3 ChooseTarget()
    {
        int hour = Game.I.Clock.Hour;
        Vector3 home = HomePos;
        if (Game.I.Relationships.SpouseId == Def.Id && Game.I.Property.OwnsHome && World.PlayerHome != Vector3.Zero)
            home = World.PlayerHome;

        if (Def.Role == NpcRole.Beggar)
        {
            Activity = hour is >= 22 or < 6 ? "Sleeping" : "Begging";
            return Activity == "Sleeping" ? home : SquarePos;
        }

        if (hour >= 22 || hour < 6 || Energy < 10) { Activity = "Sleeping"; return home; }
        if (Hunger < 25 && hour >= 7) { Activity = "Eating"; return World.Bakery; }
        if (hour < 8) { Activity = "Waking up"; return home + new Vector3(1.5f, 0, 1.5f); }
        if (hour < 17) { Activity = Def.Role == NpcRole.Guard ? "On patrol" : "Working"; return WorkPos; }
        if (hour < 18) { Activity = "Strolling"; return SquarePos; }
        Activity = "At the tavern";
        return SocialPos;
    }

    /// <summary>Straight-line steering with a sidestep when blocked. Swap for NavigationAgent3D later.</summary>
    private bool MoveTowards(Vector3 target, float dt)
    {
        Vector3 to = (target - GlobalPosition) with { Y = 0 };
        bool arrived = to.Length() < 0.8f;
        var velocity = Velocity;

        bool playerTalking = Hud.I?.DialogueNpc == this;
        if (arrived || playerTalking)
        {
            velocity.X = velocity.Z = 0;
            if (playerTalking && Player.I != null) FaceTowards(Player.I.GlobalPosition, dt);
        }
        else
        {
            Vector3 dir = to.Normalized();
            if (_stuckTimer > 1f) dir = (dir + _sidestep).Normalized();
            velocity.X = dir.X * WalkSpeed;
            velocity.Z = dir.Z * WalkSpeed;
            FaceTowards(GlobalPosition + dir, dt);
        }
        velocity.Y = IsOnFloor() ? 0 : velocity.Y - _gravity * dt;
        Velocity = velocity;
        MoveAndSlide();

        if (!arrived && !playerTalking && GetRealVelocity().Length() < WalkSpeed * 0.3f)
        {
            _stuckTimer += dt;
            if (_stuckTimer > 1f && _sidestep == Vector3.Zero)
                _sidestep = new Vector3(-to.Z, 0, to.X).Normalized() * (GD.Randf() < 0.5f ? 1.5f : -1.5f);
            if (_stuckTimer > 6f) { GlobalPosition = target + Vector3.Up * 0.5f; _stuckTimer = 0; }
        }
        else if (_stuckTimer > 0)
        {
            _stuckTimer = Mathf.Max(0, _stuckTimer - dt * 0.5f);
            if (_stuckTimer == 0) _sidestep = Vector3.Zero;
        }
        return arrived;
    }

    private void FaceTowards(Vector3 point, float dt)
    {
        Vector3 d = (point - GlobalPosition) with { Y = 0 };
        if (d.LengthSquared() < 0.001f) return;
        Rotation = Rotation with { Y = Mathf.LerpAngle(Rotation.Y, Mathf.Atan2(-d.X, -d.Z), 8f * dt) };
    }

    private void UpdateBark(float dt)
    {
        _barkCooldown -= dt;
        if (_barkTimer > 0)
        {
            _barkTimer -= dt;
            if (_barkTimer <= 0) _barkLabel.Visible = false;
        }
        if (Asleep || _barkCooldown > 0 || Player.I == null || Hud.I?.DialogueNpc == this) return;
        if (GlobalPosition.DistanceTo(Player.I.GlobalPosition) > 6f) return;
        Say(PickBark());
        _barkCooldown = 25f + GD.Randf() * 15f;
    }

    public void Say(string text, float seconds = 3.5f)
    {
        _barkLabel.Text = text;
        _barkLabel.Visible = true;
        _barkTimer = seconds;
    }

    /// <summary>What villagers call out as you pass: driven by relationship, morality and fame.</summary>
    private string PickBark()
    {
        var g = Game.I;
        if (g.Relationships.SpouseId == Def.Id) return "There you are, my love!";
        int affection = g.Relationships.Get(Def.Id).Affection;
        if (affection < -30) return "Get away from me.";
        if (affection >= 65) return $"Always good to see you!";
        int align = g.Morality.Alignment;
        if (g.Morality.Renown >= 100)
        {
            if (align >= 40) return "Look! It's the hero!";
            if (align <= -40) return "*whispers* That's the one they fear...";
        }
        if (align <= -60) return "Please... don't hurt me.";
        if (align >= 60) return "Bless you, friend.";
        if (Mood == "Miserable") return "I'm exhausted...";
        return Activity switch
        {
            "Working" => "Busy, busy.",
            "At the tavern" => "Another round!",
            "Begging" => "Spare a coin?",
            _ => "Good day.",
        };
    }

    public void Interact(Player player) => NpcDialogue.Open(this);
}
