using Godot;
using PcShop.Core;

namespace PcShop.Game;

/// <summary>
/// One screw on the case: its <see cref="ScrewState"/>, and the turn and withdrawal that show it. It is a
/// child of the screw's model root (the labelled node at a <c>screw.M3.nn</c> point), and moves that root.
/// </summary>
public partial class ScrewView : Node
{
    /// <summary>The name this node has under the screw's root.</summary>
    public const string NodeName = "ScrewView";

    // The screw's axis is +Y in Blender (the way it backs out of the case's rear lip), which glTF turns into -Z.
    private static readonly Vector3 Outward = new(0, 0, -1);

    private Node3D? _screw;

    /// <summary>How far the screw is undone.</summary>
    public ScrewState State { get; private set; } = null!;

    /// <summary>The screw's model root, which turns and moves.</summary>
    public Node3D Screw => _screw!;

    /// <summary>Gives the view its screw and its state.</summary>
    public void Setup(Node3D screw, ScrewState state)
    {
        _screw = screw;
        State = state;
        Name = NodeName;
    }

    /// <summary>The view of the screw whose model root is <paramref name="screw"/>, or null.</summary>
    public static ScrewView? Of(Node screw) => screw.GetNodeOrNull<ScrewView>(NodeName);

    /// <summary>The view of the screw that <paramref name="node"/> belongs to (the picked part may be a mesh inside the screw's model), or null.</summary>
    public static ScrewView? Containing(Node node)
    {
        for (Node? at = node; at is not null; at = at.GetParent())
        {
            if (at.IsInGroup(Bench.ScrewGroup))
            {
                return Of(at);
            }
        }

        return null;
    }

    /// <summary>Puts the screw's turn and withdrawal where the state says; a screw that is out disappears.</summary>
    public void Apply()
    {
        var angle = (float)(State.Turns * Mathf.Tau);
        _screw!.Basis = new Basis(Outward, angle);
        _screw.Position = Outward * (float)State.Withdrawal;
        _screw.Visible = !State.IsOut;
    }
}
