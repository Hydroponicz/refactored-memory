using System;
using Godot;

namespace MedievalLife;

/// <summary>Anything the player can press E on.</summary>
public interface IInteractable
{
    string Prompt { get; }
    bool CanInteract { get; }
    void Interact(Player player);
}

/// <summary>
/// A generic interactable object whose behaviour is a lambda. Good for beds, signs,
/// woodpiles, herbs and other one-off props built by <see cref="WorldBuilder"/>.
/// </summary>
public partial class Interactable : StaticBody3D, IInteractable
{
    public Func<string> PromptFunc { get; set; } = () => "Interact";
    public Action<Player> OnInteract { get; set; }
    public Func<bool> Available { get; set; } = () => true;

    public string Prompt => PromptFunc();
    public bool CanInteract => Available();

    public override void _Ready() => AddToGroup(Groups.Interactable);

    public void Interact(Player player) => OnInteract?.Invoke(player);
}

public static class Groups
{
    public const string Interactable = "interactable";
    public const string Damageable = "damageable";
    public const string Npc = "npc";
}
