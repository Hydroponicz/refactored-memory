using System;
using Godot;

namespace MedievalLife;

/// <summary>
/// Two independent axes: Alignment (kind vs cruel) and Renown (how famous you are).
/// Villagers react to both, and the player's aura changes with alignment.
/// </summary>
public class Morality
{
    public int Alignment { get; private set; }   // -100 .. 100
    public int Renown { get; private set; }      // 0 .. unbounded

    public event Action Changed;

    public string AlignmentTitle => Alignment switch
    {
        >= 60 => "Paragon",
        >= 20 => "Kindly",
        > -20 => "Wanderer",
        > -60 => "Rogue",
        _ => "Tyrant",
    };

    public string RenownTitle => Renown switch
    {
        < 25 => "Nobody",
        < 100 => "Local",
        < 300 => "Known",
        < 700 => "Famed",
        _ => "Legend",
    };

    public string FullTitle => $"{RenownTitle} {AlignmentTitle}";

    /// <summary>Warm gold for good, deep red for evil, pale for neutral.</summary>
    public Color AuraColor
    {
        get
        {
            float t = (Alignment + 100) / 200f;
            return new Color(0.75f, 0.05f, 0.1f).Lerp(new Color(1f, 0.85f, 0.4f), t);
        }
    }

    public void Act(int alignmentDelta, int renownDelta, string reason = null)
    {
        Alignment = Math.Clamp(Alignment + alignmentDelta, -100, 100);
        Renown = Math.Max(0, Renown + renownDelta);
        if (reason != null && Game.I != null)
        {
            string a = alignmentDelta > 0 ? $" (+{alignmentDelta} good)" : alignmentDelta < 0 ? $" ({-alignmentDelta} evil)" : "";
            Game.I.Notify($"{reason}{a}");
        }
        Changed?.Invoke();
    }

    public void WriteTo(SaveData d) { d.Alignment = Alignment; d.Renown = Renown; }
    public void ReadFrom(SaveData d) { Alignment = d.Alignment; Renown = d.Renown; Changed?.Invoke(); }
}
