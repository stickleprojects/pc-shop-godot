namespace PcShop.Core.Fixtures;

/// <summary>Uses Godot.Node, which is not on the allowlist: GodotAllowlistTests must fail on this assembly.</summary>
public static class UsesNode
{
    /// <summary>Makes a node. Never called: the fixture is only read, not run.</summary>
    public static object Make() => new Godot.Node();
}
