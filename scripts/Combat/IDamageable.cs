using Godot;

namespace MedievalLife;

public interface IDamageable
{
    bool IsDead { get; }
    void TakeDamage(float amount, Node3D source);
}
