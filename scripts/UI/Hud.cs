using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Godot;

namespace MedievalLife;

/// <summary>
/// All on-screen UI, built in code so it works without any .tscn editing:
/// status bars, clock, quest tracker, message log, dialogue box and the character sheet (Tab).
/// Feel free to replace pieces with designed scenes later.
/// </summary>
public partial class Hud : CanvasLayer
{
    public static Hud I { get; private set; }

    public bool IsMenuOpen => _dialoguePanel.Visible || _sheetPanel.Visible;
    public Npc DialogueNpc { get; private set; }

    private ProgressBar _hp, _stamina, _xp;
    private Label _levelLabel, _clockLabel, _goldLabel, _titleLabel, _questLabel, _promptLabel;
    private VBoxContainer _log;
    private PanelContainer _dialoguePanel;
    private Label _dialogueSpeaker, _dialogueText;
    private VBoxContainer _dialogueOptions;
    private PanelContainer _sheetPanel;
    private RichTextLabel _sheetText;
    private VBoxContainer _sheetInventory;
    private ColorRect _fade, _damageFlash;

    public override void _Ready()
    {
        I = this;
        BuildStatus();
        BuildInfo();
        BuildQuestTracker();
        BuildPrompt();
        BuildLog();
        BuildDialogue();
        BuildSheet();
        BuildOverlays();

        Game.I.Message += AddMessage;
        Game.I.Inventory.Changed += OnInventoryChanged;
    }

    public override void _ExitTree()
    {
        Game.I.Message -= AddMessage;
        Game.I.Inventory.Changed -= OnInventoryChanged;
        if (I == this) I = null;
    }

    // ---------------------------------------------------------------- layout

    private static StyleBoxFlat PanelStyle(float alpha = 0.82f) => new()
    {
        BgColor = new Color(0.12f, 0.09f, 0.06f, alpha),
        BorderColor = new Color(0.6f, 0.48f, 0.25f),
        BorderWidthBottom = 2, BorderWidthTop = 2, BorderWidthLeft = 2, BorderWidthRight = 2,
        CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6, CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6,
        ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 10, ContentMarginBottom = 10,
    };

    private static ProgressBar Bar(Color fill, float width = 260)
    {
        var bar = new ProgressBar { CustomMinimumSize = new Vector2(width, 18), ShowPercentage = false };
        bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = fill });
        bar.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.6f) });
        return bar;
    }

    private static Label MakeLabel(int size = 16, Color? color = null)
    {
        var l = new Label();
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color ?? new Color(0.95f, 0.9f, 0.8f));
        l.AddThemeColorOverride("font_outline_color", Colors.Black);
        l.AddThemeConstantOverride("outline_size", 4);
        return l;
    }

    private PanelContainer Panel(Control.LayoutPreset preset, Vector2 offset)
    {
        var p = new PanelContainer();
        p.AddThemeStyleboxOverride("panel", PanelStyle());
        AddChild(p);
        p.SetAnchorsAndOffsetsPreset(preset, Control.LayoutPresetMode.KeepSize, 16);
        p.Position += offset;
        return p;
    }

    private void BuildStatus()
    {
        var panel = Panel(Control.LayoutPreset.TopLeft, Vector2.Zero);
        var box = new VBoxContainer();
        panel.AddChild(box);
        _levelLabel = MakeLabel(18, new Color(1f, 0.85f, 0.45f));
        box.AddChild(_levelLabel);
        box.AddChild(_hp = Bar(new Color(0.75f, 0.15f, 0.15f)));
        box.AddChild(_stamina = Bar(new Color(0.25f, 0.65f, 0.3f)));
        box.AddChild(_xp = Bar(new Color(0.55f, 0.4f, 0.85f)));
        _xp.CustomMinimumSize = new Vector2(260, 8);
    }

    private void BuildInfo()
    {
        var root = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        AddChild(root);
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight, Control.LayoutPresetMode.KeepSize, 16);
        root.GrowHorizontal = Control.GrowDirection.Begin;
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", PanelStyle());
        root.AddChild(panel);
        var box = new VBoxContainer();
        panel.AddChild(box);
        box.AddChild(_clockLabel = MakeLabel(18));
        box.AddChild(_goldLabel = MakeLabel(16, new Color(1f, 0.85f, 0.3f)));
        box.AddChild(_titleLabel = MakeLabel(15));
        foreach (var l in new[] { _clockLabel, _goldLabel, _titleLabel }) l.HorizontalAlignment = HorizontalAlignment.Right;
    }

    private void BuildQuestTracker()
    {
        _questLabel = MakeLabel(15);
        AddChild(_questLabel);
        _questLabel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterRight, Control.LayoutPresetMode.KeepSize, 16);
        _questLabel.GrowHorizontal = Control.GrowDirection.Begin;
        _questLabel.HorizontalAlignment = HorizontalAlignment.Right;
        _questLabel.Position -= new Vector2(0, 120);
    }

    private void BuildPrompt()
    {
        _promptLabel = MakeLabel(20, new Color(1f, 0.95f, 0.75f));
        AddChild(_promptLabel);
        _promptLabel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom, Control.LayoutPresetMode.KeepSize, 140);
        _promptLabel.GrowHorizontal = Control.GrowDirection.Both;
        _promptLabel.HorizontalAlignment = HorizontalAlignment.Center;
    }

    private void BuildLog()
    {
        _log = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.End, CustomMinimumSize = new Vector2(520, 0) };
        AddChild(_log);
        _log.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft, Control.LayoutPresetMode.KeepSize, 16);
        _log.GrowVertical = Control.GrowDirection.Begin;
        _log.MouseFilter = Control.MouseFilterEnum.Ignore;
    }

    private void BuildDialogue()
    {
        _dialoguePanel = new PanelContainer { Visible = false, CustomMinimumSize = new Vector2(640, 0) };
        _dialoguePanel.AddThemeStyleboxOverride("panel", PanelStyle(0.92f));
        AddChild(_dialoguePanel);
        _dialoguePanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom, Control.LayoutPresetMode.KeepSize, 40);
        _dialoguePanel.GrowHorizontal = Control.GrowDirection.Both;
        _dialoguePanel.GrowVertical = Control.GrowDirection.Begin;

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 8);
        _dialoguePanel.AddChild(box);
        box.AddChild(_dialogueSpeaker = MakeLabel(22, new Color(1f, 0.8f, 0.4f)));
        _dialogueText = MakeLabel(17);
        _dialogueText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _dialogueText.CustomMinimumSize = new Vector2(616, 0);
        box.AddChild(_dialogueText);
        box.AddChild(new HSeparator());
        _dialogueOptions = new VBoxContainer();
        box.AddChild(_dialogueOptions);
    }

    private void BuildSheet()
    {
        _sheetPanel = new PanelContainer { Visible = false };
        _sheetPanel.AddThemeStyleboxOverride("panel", PanelStyle(0.95f));
        AddChild(_sheetPanel);
        _sheetPanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect, Control.LayoutPresetMode.Minsize, 80);

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 20);
        _sheetPanel.AddChild(row);
        _sheetText = new RichTextLabel
        {
            BbcodeEnabled = true,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsStretchRatio = 1.6f,
        };
        _sheetText.AddThemeFontSizeOverride("normal_font_size", 16);
        _sheetText.AddThemeFontSizeOverride("bold_font_size", 18);
        row.AddChild(_sheetText);

        var right = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddChild(right);
        right.AddChild(MakeLabel(20, new Color(1f, 0.8f, 0.4f)));
        ((Label)right.GetChild(0)).Text = "Inventory";
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        right.AddChild(scroll);
        _sheetInventory = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        scroll.AddChild(_sheetInventory);
    }

    private void BuildOverlays()
    {
        _damageFlash = new ColorRect { Color = new Color(0.8f, 0, 0, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(_damageFlash);
        _damageFlash.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _fade = new ColorRect { Color = new Color(0, 0, 0, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(_fade);
        _fade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }

    // ---------------------------------------------------------------- per-frame

    public override void _Process(double delta)
    {
        var g = Game.I;
        var s = g.Stats;
        _levelLabel.Text = $"Level {s.Level}";
        _hp.MaxValue = s.MaxHealth; _hp.Value = s.Health;
        _stamina.MaxValue = s.MaxStamina; _stamina.Value = s.Stamina;
        _xp.MaxValue = s.XpToNext; _xp.Value = s.Xp;

        _clockLabel.Text = $"{g.Clock.TimeString}  ·  Day {g.Clock.Day}, {g.Clock.Season}";
        _goldLabel.Text = $"{g.Inventory.Gold} gold";
        _titleLabel.Text = $"{g.Morality.FullTitle}  (Renown {g.Morality.Renown})";

        var sb = new StringBuilder();
        foreach (var q in g.Quests.Active) sb.AppendLine($"{q.Title}\n  {g.Quests.ProgressText(q)}");
        _questLabel.Text = sb.ToString();

        var focus = Player.I?.FocusedInteractable;
        _promptLabel.Text = !IsMenuOpen && focus != null ? $"[E] {focus.Prompt}" : s.IsDead ? "You have fallen..." : "";

        var flash = _damageFlash.Color;
        _damageFlash.Color = flash with { A = Mathf.MoveToward(flash.A, 0, (float)delta * 1.5f) };
        var fade = _fade.Color;
        _fade.Color = fade with { A = Mathf.MoveToward(fade.A, 0, (float)delta * 0.7f) };
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e.IsActionPressed("character_sheet") && !_dialoguePanel.Visible)
        {
            _sheetPanel.Visible = !_sheetPanel.Visible;
            if (_sheetPanel.Visible) RefreshSheet();
            UpdateMouseMode();
            GetViewport().SetInputAsHandled();
        }
        else if (e.IsActionPressed("pause_menu"))
        {
            if (_dialoguePanel.Visible) CloseDialogue();
            else if (_sheetPanel.Visible) { _sheetPanel.Visible = false; UpdateMouseMode(); }
            else Input.MouseMode = Input.MouseModeEnum.Visible; // click to recapture
            GetViewport().SetInputAsHandled();
        }
    }

    private void UpdateMouseMode() =>
        Input.MouseMode = IsMenuOpen ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;

    // ---------------------------------------------------------------- feedback

    private void AddMessage(string text)
    {
        var label = MakeLabel(15);
        label.Text = text;
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _log.AddChild(label);
        while (_log.GetChildCount() > 8)
        {
            var oldest = _log.GetChild(0);
            _log.RemoveChild(oldest); // QueueFree alone wouldn't lower the count this frame
            oldest.QueueFree();
        }
        var tween = label.CreateTween();
        tween.TweenInterval(7);
        tween.TweenProperty(label, "modulate:a", 0f, 1.5f);
        tween.TweenCallback(Callable.From(label.QueueFree));
    }

    public void FlashDamage() => _damageFlash.Color = _damageFlash.Color with { A = 0.35f };
    public void FadeFromBlack() => _fade.Color = _fade.Color with { A = 1f };

    // ---------------------------------------------------------------- dialogue

    /// <summary>Show a dialogue box. An option with a null action closes the dialogue.</summary>
    public void ShowDialogue(string speaker, string text, List<(string Label, Action Action)> options, Npc npc = null)
    {
        DialogueNpc = npc;
        _sheetPanel.Visible = false;
        _dialoguePanel.Visible = true;
        _dialogueSpeaker.Text = speaker;
        _dialogueText.Text = text;

        foreach (var child in _dialogueOptions.GetChildren()) child.QueueFree();
        for (int i = 0; i < options.Count; i++)
        {
            var (label, action) = options[i];
            var button = new Button { Text = $"{i + 1}. {label}", Alignment = HorizontalAlignment.Left };
            button.Pressed += () =>
            {
                if (action == null) CloseDialogue();
                else action();
            };
            _dialogueOptions.AddChild(button);
        }
        UpdateMouseMode();
    }

    public void CloseDialogue()
    {
        _dialoguePanel.Visible = false;
        DialogueNpc = null;
        UpdateMouseMode();
    }

    // ---------------------------------------------------------------- character sheet

    private void OnInventoryChanged()
    {
        Game.I.Quests.NotifyInventoryChanged();
        if (_sheetPanel.Visible) CallDeferred(MethodName.RefreshSheet);
    }

    private void RefreshSheet()
    {
        var g = Game.I;
        var s = g.Stats;
        var sb = new StringBuilder();
        sb.AppendLine($"[b]Character[/b]   Level {s.Level}  ({s.Xp}/{s.XpToNext} XP)");
        sb.AppendLine($"Health {s.Health:0}/{s.MaxHealth:0}   Stamina {s.Stamina:0}/{s.MaxStamina:0}");
        sb.AppendLine($"Title: [color=#{g.Morality.AuraColor.ToHtml(false)}]{g.Morality.FullTitle}[/color]   Alignment {g.Morality.Alignment}   Renown {g.Morality.Renown}");
        sb.AppendLine($"Weapon: {ItemDatabase.NameOf(g.Inventory.EquippedWeapon ?? "none")}\n");

        sb.AppendLine("[b]Skills[/b]  (improve by doing)");
        foreach (Skill sk in Enum.GetValues<Skill>()) sb.AppendLine($"  {sk}: {s.SkillLevel(sk)}  [color=#999999]({s.SkillXp(sk)} xp)[/color]");

        sb.AppendLine("\n[b]Quests[/b]");
        var active = g.Quests.Active.ToList();
        if (active.Count == 0) sb.AppendLine("  None. Talk to villagers marked with quests.");
        foreach (var q in active) sb.AppendLine($"  {q.Title}: {g.Quests.ProgressText(q)}\n    [color=#aaaaaa]{q.Description}[/color]");

        sb.AppendLine("\n[b]Relationships[/b]");
        foreach (var def in NpcRegistry.All)
        {
            var r = g.Relationships.Get(def.Id);
            sb.AppendLine($"  {def.Name}: {g.Relationships.Stage(def.Id)} ({r.Affection})  [color=#999999]loves {ItemDatabase.NameOf(def.LovedGift)}[/color]");
        }

        sb.AppendLine("\n[b]Property[/b]");
        var owned = g.Property.Owned.ToList();
        if (owned.Count == 0) sb.AppendLine("  You own nothing. Look for signs marked 'For Sale'.");
        foreach (var h in owned) sb.AppendLine($"  {h.Name}{(h.DailyRent > 0 ? $" (+{h.DailyRent}g/day)" : " (home)")}");

        sb.AppendLine("\n[color=#999999]WASD move · Shift sprint · Space jump · LMB attack · RMB block · E interact · Tab sheet · F5 save · F9 load[/color]");
        _sheetText.Text = sb.ToString();

        foreach (var child in _sheetInventory.GetChildren()) child.QueueFree();
        var goldLabel = MakeLabel(16, new Color(1f, 0.85f, 0.3f));
        goldLabel.Text = $"{g.Inventory.Gold} gold";
        _sheetInventory.AddChild(goldLabel);
        foreach (var (id, count) in g.Inventory.Items.OrderBy(kv => ItemDatabase.Get(kv.Key)?.Kind))
        {
            var def = ItemDatabase.Get(id);
            if (def == null) continue;
            var row = new HBoxContainer();
            var label = MakeLabel(15);
            label.Text = $"{def.Name} x{count}{(id == g.Inventory.EquippedWeapon ? "  (equipped)" : "")}";
            label.TooltipText = def.Description;
            label.MouseFilter = Control.MouseFilterEnum.Pass;
            label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(label);
            if (def.Kind == ItemKind.Food)
            {
                var use = new Button { Text = "Eat" };
                use.Pressed += () => g.Inventory.Use(id);
                row.AddChild(use);
            }
            else if (def.Kind == ItemKind.Weapon && id != g.Inventory.EquippedWeapon)
            {
                var equip = new Button { Text = "Equip" };
                equip.Pressed += () => g.Inventory.Equip(id);
                row.AddChild(equip);
            }
            _sheetInventory.AddChild(row);
        }
    }
}
