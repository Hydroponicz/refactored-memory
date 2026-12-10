using Godot;

namespace MedievalLife;

/// <summary>
/// Registers the input map in code so the project works without editing project.godot.
/// Rebind these later in Project Settings > Input Map if you prefer.
/// </summary>
public static class InputSetup
{
    public static void Register()
    {
        Key("move_forward", Godot.Key.W);
        Key("move_back", Godot.Key.S);
        Key("move_left", Godot.Key.A);
        Key("move_right", Godot.Key.D);
        Key("jump", Godot.Key.Space);
        Key("sprint", Godot.Key.Shift);
        Key("interact", Godot.Key.E);
        Key("character_sheet", Godot.Key.Tab);
        Key("pause_menu", Godot.Key.Escape);
        Key("quick_save", Godot.Key.F5);
        Key("quick_load", Godot.Key.F9);
        Mouse("attack", MouseButton.Left);
        Mouse("block", MouseButton.Right);
    }

    private static void Key(string action, Key key)
    {
        if (!InputMap.HasAction(action)) InputMap.AddAction(action);
        InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = key });
    }

    private static void Mouse(string action, MouseButton button)
    {
        if (!InputMap.HasAction(action)) InputMap.AddAction(action);
        InputMap.ActionAddEvent(action, new InputEventMouseButton { ButtonIndex = button });
    }
}
