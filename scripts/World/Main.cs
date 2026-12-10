using Godot;

namespace MedievalLife;

/// <summary>
/// Root of the game scene: builds the world, spawns the player and HUD,
/// and drives the day/night cycle from the game clock.
/// </summary>
public partial class Main : Node3D
{
    private DirectionalLight3D _sun;
    private DirectionalLight3D _moon;
    private ProceduralSkyMaterial _sky;
    private Godot.Environment _env;
    private WorldBuilder _world;

    private static readonly Color DayTop = new(0.3f, 0.5f, 0.85f);
    private static readonly Color DayHorizon = new(0.7f, 0.78f, 0.85f);
    private static readonly Color DuskHorizon = new(0.95f, 0.55f, 0.3f);
    private static readonly Color NightTop = new(0.01f, 0.015f, 0.05f);
    private static readonly Color NightHorizon = new(0.05f, 0.06f, 0.12f);

    public override void _Ready()
    {
        BuildEnvironment();

        _world = new WorldBuilder(this);
        _world.Build();

        var player = new Player { Position = World.SpawnPoint, RespawnPoint = World.SpawnPoint };
        AddChild(player);
        AddChild(new Hud());

        CallDeferred(MethodName.Welcome);
    }

    private void Welcome()
    {
        var g = Game.I;
        if (SaveSystem.HasSave) SaveSystem.Load();
        else
        {
            g.Notify("Welcome to Ashford.");
            g.Notify("Talk to villagers (E), take bounties from the notice board, and make a life here.");
            g.Notify("Press Tab for your character sheet. F5 saves, F9 loads.");
        }
    }

    private void BuildEnvironment()
    {
        _sky = new ProceduralSkyMaterial { SkyTopColor = DayTop, SkyHorizonColor = DayHorizon, GroundHorizonColor = DayHorizon };
        _env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = new Sky { SkyMaterial = _sky },
            AmbientLightSource = Godot.Environment.AmbientSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
            FogEnabled = true,
            FogDensity = 0.003f,
            SsaoEnabled = true,
        };
        AddChild(new WorldEnvironment { Environment = _env });

        _sun = new DirectionalLight3D { ShadowEnabled = true, LightColor = new Color(1f, 0.95f, 0.85f) };
        _sun.DirectionalShadowMaxDistance = 120;
        AddChild(_sun);
        _moon = new DirectionalLight3D { LightColor = new Color(0.55f, 0.65f, 1f), LightEnergy = 0.18f, Rotation = new Vector3(-0.9f, 0.6f, 0) };
        AddChild(_moon);
    }

    public override void _Process(double delta)
    {
        var clock = Game.I.Clock;
        float t = clock.MinuteOfDay / Clock.MinutesPerDay;          // 0 = midnight, 0.5 = noon
        float sunHeight = Mathf.Sin((t - 0.25f) * Mathf.Tau);         // -1 .. 1, 0 at 06:00 and 18:00
        float daylight = Mathf.Clamp(sunHeight * 3f + 0.2f, 0f, 1f);

        _sun.Rotation = new Vector3(-(t - 0.25f) * Mathf.Tau, Mathf.DegToRad(-35), 0);
        _sun.LightEnergy = daylight * 1.2f;
        _sun.Visible = daylight > 0.01f;
        _moon.Visible = daylight < 0.6f;

        float dusk = 1f - Mathf.Clamp(Mathf.Abs(sunHeight) * 4f, 0f, 1f);
        Color horizon = NightHorizon.Lerp(DayHorizon, daylight).Lerp(DuskHorizon, dusk * 0.6f);
        _sky.SkyTopColor = NightTop.Lerp(DayTop, daylight);
        _sky.SkyHorizonColor = horizon;
        _sky.GroundHorizonColor = horizon;
        _env.AmbientLightEnergy = Mathf.Lerp(0.25f, 1f, daylight);
        _env.FogLightColor = horizon;

        bool night = daylight < 0.35f;
        foreach (var light in _world.NightLights) light.Visible = night;
    }
}
