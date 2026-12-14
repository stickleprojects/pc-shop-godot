using Godot;

namespace PcShop.Core.Fixtures;

/// <summary>Uses each of the 16 Godot types the core may use (R20): GodotAllowlistTests must pass on this assembly.</summary>
public static class UsesEveryAllowedType
{
    /// <summary>One value of every allowed type, so each shows up as a type reference.</summary>
    public static object[] All() =>
    [
        Vector2.Zero,
        Vector2I.Zero,
        Vector3.Zero,
        Vector3I.Zero,
        Vector4.Zero,
        Basis.Identity,
        Quaternion.Identity,
        Transform2D.Identity,
        Transform3D.Identity,
        default(Aabb),
        default(Rect2),
        default(Rect2I),
        default(Plane),
        Colors.Red,
        new Color(Colors.Red, Mathf.Cos(0f)),
    ];
}
