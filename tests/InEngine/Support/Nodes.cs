using System;
using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using PcShop.Game.Chassis;

namespace PcShop.Tests.Support;

/// <summary>
/// How tests find nodes: a lookup that fails loudly. A missing node, or one of the wrong type, throws an
/// <see cref="InvalidOperationException"/> naming the node, the type wanted and where it looked, instead of
/// returning null (a later <c>NullReferenceException</c> or a <c>!</c> would hide which lookup failed).
/// Tests never call <c>FindChild</c>, <c>GetNode</c> or <c>GetNodesInGroup</c> themselves (PCS0003).
/// </summary>
public static class Nodes
{
    /// <summary>The node called <paramref name="name"/> at or under <paramref name="root"/>, as a <typeparamref name="T"/>.</summary>
    /// <typeparam name="T">The type the node must have.</typeparam>
    /// <param name="root">Where the search starts; it is recursive, and finds nodes whoever owns them.</param>
    /// <param name="name">The node's name, or a pattern (<c>*</c> and <c>?</c>) that one node matches.</param>
    /// <returns>The first node found with that name.</returns>
    /// <exception cref="InvalidOperationException">There is no such node, or it is not a <typeparamref name="T"/>.</exception>
    public static T Find<T>(Node root, string name)
        where T : Node =>
        Cast<T>(root.FindChild(name, true, false), name, Where(root));

    /// <summary>The node called <paramref name="name"/> in the scene <paramref name="runner"/> runs, as a <typeparamref name="T"/>.</summary>
    /// <typeparam name="T">The type the node must have.</typeparam>
    /// <param name="runner">The scene runner whose scene is searched, recursively.</param>
    /// <param name="name">The node's name, or a pattern (<c>*</c> and <c>?</c>) that one node matches.</param>
    /// <returns>The first node found with that name.</returns>
    /// <exception cref="InvalidOperationException">There is no such node, or it is not a <typeparamref name="T"/>.</exception>
    public static T Find<T>(ISceneRunner runner, string name)
        where T : Node =>
        Cast<T>(runner.FindChild(name), name, $"the scene '{runner.Scene().Name}'");

    /// <summary>Every node at or under <paramref name="root"/> whose name matches <paramref name="pattern"/> and that is a <typeparamref name="T"/>.</summary>
    /// <typeparam name="T">The type the nodes must have; matches of another type are left out.</typeparam>
    /// <param name="root">Where the search starts; it is recursive, and finds nodes whoever owns them.</param>
    /// <param name="pattern">The name pattern (<c>*</c> and <c>?</c>).</param>
    /// <param name="atLeast">How many must be found; give 0 when none is fine.</param>
    /// <returns>The nodes, in the order Godot finds them.</returns>
    /// <exception cref="InvalidOperationException">Fewer than <paramref name="atLeast"/> nodes match.</exception>
    public static IReadOnlyList<T> FindAll<T>(Node root, string pattern, int atLeast = 1)
        where T : Node
    {
        var matches = root.FindChildren(pattern, string.Empty, true, false);
        var found = matches.OfType<T>().ToList();
        if (found.Count < atLeast)
        {
            throw new InvalidOperationException(
                $"wanted at least {atLeast} {typeof(T).Name} node(s) named '{pattern}' in {Where(root)}, found {found.Count} ({matches.Count} matched the name)");
        }

        return found;
    }

    /// <summary>Every node in the group <paramref name="group"/> of the tree that <paramref name="anyNode"/> belongs to, as <typeparamref name="T"/>.</summary>
    /// <typeparam name="T">The type the nodes must have; members of another type are left out.</typeparam>
    /// <param name="anyNode">A node in the tree to search; it must be in the tree.</param>
    /// <param name="group">The group name.</param>
    /// <param name="atLeast">How many must be found; give 0 when none is fine.</param>
    /// <returns>The group's members, in the order Godot lists them.</returns>
    /// <exception cref="InvalidOperationException">Fewer than <paramref name="atLeast"/> nodes are in the group.</exception>
    public static IReadOnlyList<T> InGroup<T>(Node anyNode, string group, int atLeast = 1)
        where T : Node
    {
        var members = anyNode.GetTree().GetNodesInGroup(group);
        var found = members.OfType<T>().ToList();
        if (found.Count < atLeast)
        {
            throw new InvalidOperationException(
                $"wanted at least {atLeast} {typeof(T).Name} node(s) in group '{group}', found {found.Count} ({members.Count} in the group)");
        }

        return found;
    }

    /// <summary>The <see cref="ScrewView"/> of the screw whose model root is <paramref name="screw"/>.</summary>
    /// <param name="screw">The screw's model root, as the bench puts it at a screw point.</param>
    /// <returns>The screw's view.</returns>
    /// <exception cref="InvalidOperationException">The node has no <see cref="ScrewView"/> child.</exception>
    public static ScrewView ScrewViewOf(Node screw) =>
        ScrewView.Of(screw)
        ?? throw new InvalidOperationException($"no {nameof(ScrewView)} node named '{ScrewView.NodeName}' under the node '{screw.Name}' in {Where(screw)}");

    /// <summary>The <see cref="ScrewView"/> of the screw whose empty hole is <paramref name="hole"/>.</summary>
    /// <param name="hole">The hole marker a removed screw leaves, in the hole group.</param>
    /// <returns>The view of the screw the hole belongs to.</returns>
    /// <exception cref="InvalidOperationException">The node is not a hole, or its screw has no <see cref="ScrewView"/>.</exception>
    public static ScrewView ScrewViewOfHole(Node hole) =>
        ScrewView.OfHole(hole)
        ?? throw new InvalidOperationException($"the node '{hole.Name}' in {Where(hole)} is not a screw hole in the group '{ScrewView.HoleGroup}', or its screw has no {nameof(ScrewView)}");

    private static string Where(Node root) => $"'{root.Name}' ({(root.IsInsideTree() ? root.GetPath().ToString() : "not in a tree")})";

    private static T Cast<T>(Node? node, string name, string where)
        where T : Node =>
        node switch
        {
            null => throw new InvalidOperationException($"no node named '{name}' ({typeof(T).Name} wanted) in {where}"),
            T typed => typed,
            _ => throw new InvalidOperationException($"the node '{name}' in {where} is a {node.GetType().Name}, not a {typeof(T).Name}"),
        };
}
