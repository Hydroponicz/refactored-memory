using System;
using System.Collections.Generic;
using Godot;

namespace MedievalLife;

/// <summary>
/// Builds the village of Ashford and its surroundings out of primitives so the game
/// runs with zero imported assets. Replace these blocks with real models (.glb) as you
/// make them: the gameplay code only cares about the positions recorded here.
/// </summary>
public class WorldBuilder
{
    private readonly Node3D _root;
    private readonly RandomNumberGenerator _rng = new() { Seed = 1337 };
    private readonly Dictionary<string, Vector3> _doors = new();
    public readonly List<OmniLight3D> NightLights = new();

    private static readonly StandardMaterial3D Grass = Mat(new Color(0.32f, 0.5f, 0.22f));
    private static readonly StandardMaterial3D Dirt = Mat(new Color(0.45f, 0.36f, 0.24f));
    private static readonly StandardMaterial3D Stone = Mat(new Color(0.55f, 0.55f, 0.52f));
    private static readonly StandardMaterial3D Plaster = Mat(new Color(0.86f, 0.8f, 0.66f));
    private static readonly StandardMaterial3D Timber = Mat(new Color(0.35f, 0.22f, 0.12f));
    private static readonly StandardMaterial3D Thatch = Mat(new Color(0.6f, 0.47f, 0.25f));
    private static readonly StandardMaterial3D RedRoof = Mat(new Color(0.55f, 0.2f, 0.15f));
    private static readonly StandardMaterial3D Leaves = Mat(new Color(0.2f, 0.4f, 0.16f));
    private static readonly StandardMaterial3D Canvas = Mat(new Color(0.6f, 0.55f, 0.45f));

    public WorldBuilder(Node3D root) => _root = root;

    private static StandardMaterial3D Mat(Color c) => new() { AlbedoColor = c, Roughness = 0.9f };

    public void Build()
    {
        BuildGround();
        BuildVillage();
        BuildForest();
        BuildBanditCamp();
        BuildHerbs();
    }

    // ------------------------------------------------------------------ helpers

    private CsgBox3D Box(Vector3 pos, Vector3 size, Material mat, bool collide = true, Node3D parent = null)
    {
        var b = new CsgBox3D { Size = size, Material = mat, UseCollision = collide, Position = pos };
        (parent ?? _root).AddChild(b);
        return b;
    }

    private MeshInstance3D Mesh(Mesh mesh, Vector3 pos, Node3D parent = null)
    {
        var m = new MeshInstance3D { Mesh = mesh, Position = pos };
        (parent ?? _root).AddChild(m);
        return m;
    }

    private void Collider(Vector3 pos, Vector3 size)
    {
        var body = new StaticBody3D { Position = pos };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        _root.AddChild(body);
    }

    private Label3D Sign(string text, Vector3 pos, Node3D parent = null, int size = 64)
    {
        var l = new Label3D { Text = text, Position = pos, FontSize = size, OutlineSize = 10, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled };
        (parent ?? _root).AddChild(l);
        return l;
    }

    private Interactable Prop(Vector3 pos, Vector3 size, Material mat, Func<string> prompt, Action<Player> action, Func<bool> available = null)
    {
        var it = new Interactable { PromptFunc = prompt, OnInteract = action, Available = available ?? (() => true), Position = pos };
        it.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Position = new Vector3(0, size.Y / 2, 0) });
        if (mat != null)
            it.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = mat }, Position = new Vector3(0, size.Y / 2, 0) });
        _root.AddChild(it);
        return it;
    }

    private OmniLight3D Torch(Vector3 pos)
    {
        var light = new OmniLight3D { Position = pos, LightColor = new Color(1f, 0.6f, 0.25f), LightEnergy = 1.6f, OmniRange = 9f, Visible = false };
        _root.AddChild(light);
        Mesh(new SphereMesh { Radius = 0.12f, Height = 0.24f, Material = new StandardMaterial3D { AlbedoColor = new Color(1, 0.6f, 0.2f), EmissionEnabled = true, Emission = new Color(1, 0.5f, 0.1f), EmissionEnergyMultiplier = 3 } }, pos);
        NightLights.Add(light);
        return light;
    }

    /// <summary>A timber-framed building facing the village square. Returns the point just outside its door.</summary>
    private Vector3 Building(string id, string name, float angleDeg, float radius, Vector3 size, Material roof)
    {
        float a = Mathf.DegToRad(angleDeg);
        Vector3 center = new(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius);
        var node = new Node3D { Position = center };
        _root.AddChild(node);
        node.LookAt(Vector3.Zero, Vector3.Up); // -Z now faces the square, so the door goes on the -Z wall.

        Box(new Vector3(0, size.Y / 2, 0), size, Plaster, parent: node);
        Box(new Vector3(0, 0.2f, 0), new Vector3(size.X + 0.3f, 0.4f, size.Z + 0.3f), Stone, parent: node);
        foreach (float x in new[] { -size.X / 2, size.X / 2 })
        foreach (float z in new[] { -size.Z / 2, size.Z / 2 })
            Box(new Vector3(x, size.Y / 2, z), new Vector3(0.3f, size.Y, 0.3f), Timber, false, node);
        Mesh(new PrismMesh { Size = new Vector3(size.X + 0.8f, 2.2f, size.Z + 0.8f), Material = roof }, new Vector3(0, size.Y + 1.1f, 0), node)
            .Rotation = new Vector3(0, Mathf.Pi / 2, 0);
        Box(new Vector3(0, 1.1f, -size.Z / 2 - 0.05f), new Vector3(1.2f, 2.2f, 0.1f), Timber, false, node);
        Sign(name, new Vector3(0, size.Y + 0.6f, -size.Z / 2 - 0.6f), node, 48);

        Torch(node.ToGlobal(new Vector3(1f, 2.4f, -size.Z / 2 - 0.35f)));

        Vector3 dir = (-center).Normalized();
        Vector3 door = center + dir * (size.Z / 2 + 1.6f);
        _doors[id] = door;
        return door;
    }

    private static Vector3 Side(Vector3 door, float offset)
    {
        Vector3 toCenter = (-door with { Y = 0 }).Normalized();
        return door + new Vector3(-toCenter.Z, 0, toCenter.X) * offset;
    }

    // ------------------------------------------------------------------ world

    private void BuildGround()
    {
        var ground = new StaticBody3D();
        ground.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(800, 2, 800) }, Position = new Vector3(0, -1, 0) });
        ground.AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(800, 800), Material = Grass } });
        _root.AddChild(ground);

        // Dirt roads (visual only).
        Mesh(new CylinderMesh { TopRadius = 16, BottomRadius = 16, Height = 0.04f, Material = Dirt }, new Vector3(0, 0.01f, 0));
        Road(new Vector3(16, 0, 0), new Vector3(100, 0, 10));
        Road(new Vector3(-12, 0, -12), new Vector3(-85, 0, -85));
    }

    private void Road(Vector3 from, Vector3 to)
    {
        Vector3 mid = (from + to) / 2;
        float len = from.DistanceTo(to);
        var road = Mesh(new BoxMesh { Size = new Vector3(4, 0.03f, len), Material = Dirt }, mid with { Y = 0.015f });
        road.LookAt(to with { Y = 0.015f }, Vector3.Up);
    }

    private void BuildVillage()
    {
        // The square: well, shrine, notice board, market stall.
        var well = new CsgCylinder3D { Radius = 1.2f, Height = 1f, Sides = 16, Material = Stone, UseCollision = true, Position = new Vector3(0, 0.5f, 0) };
        _root.AddChild(well);
        Torch(new Vector3(0, 2.2f, 0));

        Prop(new Vector3(-6, 0, 4), new Vector3(1.2f, 2f, 0.6f), Stone, () => "Pray at the shrine", _ => LifeActions.Pray());
        Sign("Shrine", new Vector3(-6, 2.6f, 4), size: 40);

        Prop(new Vector3(6, 0, -5), new Vector3(2.2f, 2.2f, 0.3f), Timber, () => "Read the notice board", _ => NoticeBoard());
        Sign("Bounties", new Vector3(6, 2.8f, -5), size: 40);

        // Buildings and their owners.
        Vector3 bakery = Building("bakery", "Bakery", 0, 26, new Vector3(7, 3.5f, 6), RedRoof);
        Vector3 forge = Building("forge", "Forge", 52, 26, new Vector3(7, 3.5f, 6), Thatch);
        Vector3 tavern = Building("tavern", "The Sleeping Hound", 110, 28, new Vector3(11, 5, 8), RedRoof);
        Vector3 herbalist = Building("herbalist", "Herbalist", 165, 26, new Vector3(6, 3.2f, 5), Thatch);
        Vector3 barracks = Building("barracks", "Barracks", 220, 27, new Vector3(9, 4, 6), Thatch);
        Vector3 farm = Building("farm", "Farmhouse", 285, 30, new Vector3(8, 3.5f, 6), Thatch);
        Vector3 cottage = Building("cottage", "Hillside Cottage", 330, 34, new Vector3(7, 3.5f, 6), RedRoof);
        Vector3 mill = Building("mill_house", "Old Mill House", 250, 48, new Vector3(9, 5, 8), Thatch);

        World.Bakery = bakery;
        World.PlayerHome = cottage;
        World.SpawnPoint = new Vector3(0, 1, 8);

        // Market stall (rentable) in the square.
        Vector3 stall = new(9, 0, 7);
        Box(stall + new Vector3(0, 0.5f, 0), new Vector3(3, 1, 1.2f), Timber);
        Mesh(new BoxMesh { Size = new Vector3(3.4f, 0.1f, 1.8f), Material = RedRoof }, stall + new Vector3(0, 2.3f, 0));
        foreach (float x in new[] { -1.4f, 1.4f }) Box(stall + new Vector3(x, 1.15f, 0), new Vector3(0.12f, 2.3f, 0.12f), Timber, false);

        // For-sale signs.
        ForSale("cottage", Side(cottage, 2.5f));
        ForSale("mill_house", Side(mill, 2.5f));
        ForSale("market_stall", stall + new Vector3(0, 0, 1.8f));

        // Your bed (only usable once you own the cottage).
        Prop(Side(cottage, -2.2f), new Vector3(1.2f, 0.6f, 2f), Canvas,
            () => "Sleep in your bed", _ => LifeActions.Sleep(), () => Game.I.Property.Owns("cottage"));

        // Odd jobs.
        Prop(Side(farm, 3.5f), new Vector3(1.6f, 0.8f, 1.6f), Timber, () => "Chop wood (30 min)", _ => LifeActions.ChopWood());
        for (int i = 0; i < 4; i++)
        {
            Vector3 field = farm.Normalized() * (44 + i * 3.2f);
            Mesh(new BoxMesh { Size = new Vector3(12, 0.3f, 2.2f), Material = Mat(new Color(0.55f, 0.5f, 0.2f)) }, field with { Y = 0.15f })
                .LookAt(Vector3.Zero with { Y = 0.15f }, Vector3.Up);
        }

        // Villagers: id -> home, work, evening spot.
        Vector3 tavernFloor(int i) => Side(tavern, -3 + i * 1.2f) + (-tavern).Normalized() * 1.5f;
        SpawnNpc("aldric", forge, Side(forge, 2.5f), tavernFloor(0));
        SpawnNpc("mira", bakery, Side(bakery, 2.5f), tavernFloor(1));
        SpawnNpc("tomas", farm, farm.Normalized() * 46, tavernFloor(2));
        SpawnNpc("elowen", herbalist, Side(herbalist, 2.5f), tavernFloor(3));
        SpawnNpc("gareth", barracks, new Vector3(15, 0, 3), tavernFloor(4));
        SpawnNpc("bryn", tavern, Side(tavern, 2.5f), Side(tavern, 2.5f));
        SpawnNpc("wil", Side(tavern, 6f), new Vector3(-3, 0, 3), new Vector3(-3, 0, 3));

        // Fence posts around the village edge.
        for (int i = 0; i < 72; i++)
        {
            float a = i / 72f * Mathf.Tau;
            if (Mathf.Abs(Mathf.Wrap(a, -Mathf.Pi, Mathf.Pi)) < 0.12f) continue;            // east gate
            if (Mathf.Abs(Mathf.Wrap(a - Mathf.DegToRad(225), -Mathf.Pi, Mathf.Pi)) < 0.12f) continue; // north-west gate
            Box(new Vector3(Mathf.Cos(a) * 58, 0.8f, Mathf.Sin(a) * 58), new Vector3(0.3f, 1.6f, 0.3f), Timber);
        }
    }

    private void SpawnNpc(string id, Vector3 home, Vector3 work, Vector3 social)
    {
        var npc = new Npc
        {
            Def = NpcRegistry.Get(id),
            HomePos = home,
            WorkPos = work,
            SocialPos = social,
            SquarePos = new Vector3(_rng.RandfRange(-8, 8), 0, _rng.RandfRange(-8, 8)),
            Position = work + Vector3.Up * 0.2f,
        };
        _root.AddChild(npc);
    }

    private void ForSale(string houseId, Vector3 pos)
    {
        var h = PropertyManager.Get(houseId);
        var sign = Prop(pos, new Vector3(0.8f, 1.4f, 0.15f), Timber,
            () => $"Buy {h.Name} ({h.Price} gold{(h.DailyRent > 0 ? $", earns {h.DailyRent}/day" : ", your home")})",
            _ => Game.I.Property.Buy(houseId),
            () => !Game.I.Property.Owns(houseId));
        Sign("For Sale", new Vector3(0, 2f, 0), sign, 36);
        Game.I.Property.Changed += () =>
        {
            if (GodotObject.IsInstanceValid(sign)) sign.Visible = !Game.I.Property.Owns(houseId);
        };
        sign.Visible = !Game.I.Property.Owns(houseId);
    }

    private static void NoticeBoard()
    {
        var g = Game.I;
        var options = new List<(string, Action)>();
        foreach (var q in QuestDatabase.All)
        {
            if (!q.Daily || !g.Quests.CanAccept(q)) continue;
            var quest = q;
            options.Add(($"Take bounty: {q.Title} ({q.RewardGold}g, {q.RewardXp} XP)", () =>
            {
                g.Quests.Accept(quest);
                NoticeBoard();
            }));
        }
        options.Add(("Leave", null));
        string text = options.Count == 1
            ? "No new bounties. Check back at dawn, or complete the ones you've taken.\n(Bounties are handed in to Captain Gareth.)"
            : "Bounties posted by the Captain of the Guard. Hand them in to Captain Gareth.";
        Hud.I.ShowDialogue("Notice Board", text, options);
    }

    private void BuildForest()
    {
        var trunk = Mat(new Color(0.3f, 0.2f, 0.12f));
        for (int i = 0; i < 220; i++)
        {
            Vector3 p;
            // Thick woods to the east, scattered trees elsewhere outside the fence.
            if (i < 150) p = new Vector3(_rng.RandfRange(65, 220), 0, _rng.RandfRange(-120, 120));
            else
            {
                float a = _rng.RandfRange(0, Mathf.Tau);
                p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * _rng.RandfRange(64, 260);
            }
            if (Mathf.Abs(p.Z - p.X * 0.1f) < 4 && p.X > 0 && p.X < 105) continue; // keep the east road clear
            float h = _rng.RandfRange(4, 8);
            var t = new CsgCylinder3D { Radius = 0.35f, Height = h, Sides = 8, Material = trunk, UseCollision = true, Position = p + new Vector3(0, h / 2, 0) };
            _root.AddChild(t);
            float r = _rng.RandfRange(1.6f, 2.8f);
            Mesh(new SphereMesh { Radius = r, Height = r * 2.2f, Material = Leaves, RadialSegments = 10, Rings = 6 }, p + new Vector3(0, h + r * 0.6f, 0));
        }

        Sign("Wolfwood", new Vector3(70, 3, 8), size: 60);
        _root.AddChild(new EnemySpawner { Def = EnemyDefs.Wolf, Count = 5, MinLevel = 1, MaxLevel = 2, Radius = 10, Position = new Vector3(95, 0, 25) });
        _root.AddChild(new EnemySpawner { Def = EnemyDefs.Wolf, Count = 5, MinLevel = 2, MaxLevel = 4, Radius = 12, Position = new Vector3(140, 0, -30) });
        _root.AddChild(new EnemySpawner { Def = EnemyDefs.Wolf, Count = 4, MinLevel = 4, MaxLevel = 6, Radius = 12, Position = new Vector3(190, 0, 60) });
    }

    private void BuildBanditCamp()
    {
        Vector3 c = new(-95, 0, -95);
        Sign("Bandit Camp", c + new Vector3(12, 3, 12), size: 60);
        for (int i = 0; i < 6; i++)
        {
            float a = i / 6f * Mathf.Tau;
            Vector3 p = c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 11;
            var tent = Mesh(new PrismMesh { Size = new Vector3(4, 2.6f, 4), Material = Canvas }, p + new Vector3(0, 1.3f, 0));
            tent.LookAt(c with { Y = 1.3f }, Vector3.Up);
            Collider(p + new Vector3(0, 0.6f, 0), new Vector3(3.2f, 1.2f, 3.2f));
        }
        Box(c + new Vector3(0, 0.2f, 0), new Vector3(1.6f, 0.4f, 1.6f), Stone);
        var fire = new OmniLight3D { Position = c + new Vector3(0, 1.2f, 0), LightColor = new Color(1, 0.5f, 0.2f), LightEnergy = 3, OmniRange = 14 };
        _root.AddChild(fire);
        // Palisade.
        for (int i = 0; i < 40; i++)
        {
            float a = i / 40f * Mathf.Tau;
            if (Mathf.Abs(Mathf.Wrap(a - Mathf.Pi / 4, -Mathf.Pi, Mathf.Pi)) < 0.25f) continue; // entrance facing the village
            Box(c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 20 + new Vector3(0, 1.5f, 0), new Vector3(0.6f, 3, 0.6f), Timber);
        }
        _root.AddChild(new EnemySpawner { Def = EnemyDefs.Bandit, Count = 6, MinLevel = 3, MaxLevel = 5, Radius = 12, Position = c, RespawnSeconds = 60 });
        _root.AddChild(new EnemySpawner { Def = EnemyDefs.BanditChief, Count = 1, MinLevel = 6, MaxLevel = 6, Radius = 2, Position = c, RespawnSeconds = 180 });
    }

    private void BuildHerbs()
    {
        var herbMat = new StandardMaterial3D { AlbedoColor = new Color(0.3f, 0.75f, 0.35f), EmissionEnabled = true, Emission = new Color(0.1f, 0.4f, 0.1f) };
        var flowerMat = new StandardMaterial3D { AlbedoColor = new Color(0.9f, 0.4f, 0.7f), EmissionEnabled = true, Emission = new Color(0.4f, 0.1f, 0.3f) };
        for (int i = 0; i < 24; i++)
        {
            float a = _rng.RandfRange(0, Mathf.Tau);
            Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * _rng.RandfRange(32, 75);
            bool flower = i % 3 == 0;
            string item = flower ? "wildflowers" : "herb";
            Interactable pick = null;
            pick = Prop(p, new Vector3(0.6f, 0.5f, 0.6f), flower ? flowerMat : herbMat,
                () => $"Pick {ItemDatabase.NameOf(item)}",
                _ =>
                {
                    Game.I.Inventory.Add(item);
                    pick.Visible = false;
                    pick.GetTree().CreateTimer(240).Timeout += () => { if (GodotObject.IsInstanceValid(pick)) pick.Visible = true; };
                },
                () => pick.Visible);
        }
    }
}
