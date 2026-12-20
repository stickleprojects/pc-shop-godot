using Godot;
using PcShop.Core.Parts;

namespace PcShop.Tests.Support;

/// <summary>Finding a named point of a model by the name it has in Blender.</summary>
public static class ModelPoints
{
    /// <summary>The point <paramref name="blenderName"/> at or under <paramref name="root"/>, however Godot renames it on import.</summary>
    /// <param name="root">The model's scene, or any node above the point.</param>
    /// <param name="blenderName">The empty's name in the bench's <c>build.py</c>, for example <c>place.parts_box</c>.</param>
    /// <returns>The point's node.</returns>
    public static Node3D Find(Node root, string blenderName) => Nodes.Find<Node3D>(root, ModelNames.ToGodotName(blenderName));
}
