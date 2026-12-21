using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Core.Cables;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Domain.Cables;
using PcShop.Game.Chassis;
using PcShop.Game.Workbench;

namespace PcShop.Game.Cables;

/// <summary>
/// The place the cables are laid in (change 0038, R8): where each connector is, the boxes of the parts, and the inside of the case, all in the frame of the node that turns the case, so that the
/// case turned this way or that makes no difference to a route. It matches each part of the scene to the owner of its connectors in the machine (<see cref="ConnectorBinding"/>) and finds the
/// connector's named point in the part's model. It only reads the scene; the routing never touches it.
/// </summary>
public sealed class CableSpace
{
    /// <summary>The shrink of the case's own box into the inside the cables may use, in metres: the walls are not a place for a cable.</summary>
    public const float WallMargin = 0.012f;

    /// <summary>How far above the open case's walls a cable may rise, in metres: the cover is off when the cables show.</summary>
    public const float RoomAboveWalls = 0.06f;

    private readonly Node3D _frame;
    private readonly Dictionary<Connector, Node3D> _points = new();
    private readonly List<Node3D> _parts;
    private readonly Node3D _caseBody;

    /// <summary>The space of the machine <paramref name="assembly"/> built from <paramref name="data"/>, with the connectors of <paramref name="chassis"/>, in the frame of <paramref name="frame"/>.</summary>
    public CableSpace(Node3D frame, MachineAssembly assembly, ShopData data, Core.Chassis.Chassis chassis)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(chassis);
        _frame = frame;
        _parts = [.. assembly.Parts];
        _caseBody = assembly.CaseBody;
        var fitted = new List<FittedPart>();
        void Walk(FittedPart part)
        {
            foreach (var child in part.Parts)
            {
                fitted.Add(child);
                Walk(child);
            }
        }

        Walk(data.Parts.Build);
        var claimed = ConnectorBinding.Claim(chassis.ConnectorOwners, [.. fitted.Select(part => part.Part.Connectors)]);
        for (var index = 0; index < fitted.Count; index++)
        {
            if (claimed[index] < 0)
            {
                continue;
            }

            var owner = chassis.ConnectorOwners[claimed[index]];
            var part = fitted[index].Part;
            foreach (var (spec, connector) in part.Connectors.Zip(owner.Connectors))
            {
                _points[connector] = OwnPoint(_parts[index], Core.Parts.ModelNames.ToGodotName(spec.Point), part.Id);
            }
        }
    }

    /// <summary>Every connector of the machine that has a place.</summary>
    public IEnumerable<Connector> Connectors => _points.Keys;

    /// <summary>Where <paramref name="connector"/> is in the frame, and the way a plug in it points out of its part.</summary>
    public (Vector3 Point, Vector3 Normal) PointOf(Connector connector)
    {
        var node = _points[connector];
        var inverse = _frame.GlobalTransform.AffineInverse();
        return (inverse * node.GlobalPosition, (inverse.Basis * node.GlobalBasis.Y).Normalized());
    }

    /// <summary>The boxes, in the frame, of every shown mesh of every part: what the cables go round.</summary>
    public IReadOnlyList<Aabb> PartBoxes()
    {
        var inverse = _frame.GlobalTransform.AffineInverse();
        var seen = new HashSet<ulong>();
        var boxes = new List<Aabb>();
        foreach (var part in _parts)
        {
            foreach (var mesh in PartPicker.MeshesOf(part).Where(mesh => mesh.IsVisibleInTree() && seen.Add(mesh.GetInstanceId())))
            {
                boxes.Add((inverse * mesh.GlobalTransform) * mesh.GetAabb());
            }
        }

        return boxes;
    }

    /// <summary>The inside of the case in the frame, which a cable stays in: the case's own meshes (not the parts or the cover) shrunk by the walls, with room to rise over the open top.</summary>
    public Aabb Bounds()
    {
        var inverse = _frame.GlobalTransform.AffineInverse();
        var own = PartPicker.MeshesOf(_caseBody).Where(mesh => !_parts.Any(part => part.IsAncestorOf(mesh)) && !IsCover(mesh)).Select(mesh => (inverse * mesh.GlobalTransform) * mesh.GetAabb()).ToList();
        if (own.Count == 0)
        {
            throw new InvalidOperationException("the case has no meshes of its own to take the inside of the case from");
        }

        var shell = own.Aggregate((a, b) => a.Merge(b)).Grow(-WallMargin);
        shell.Size += Vector3.Up * RoomAboveWalls;
        return shell;
    }

    private static bool IsCover(Node mesh)
    {
        for (var node = mesh; node is not null; node = node.GetParent())
        {
            if (node.IsInGroup(Bench.CoverGroup))
            {
                return true;
            }
        }

        return false;
    }

    // The part's own point of that name: the nearest model above it is the part's, not a part fitted in it (a card on the board has points of its own).
    private static Node3D OwnPoint(Node3D part, string name, string partId)
    {
        foreach (var node in part.FindChildren(name, string.Empty, true, false).OfType<Node3D>())
        {
            Node? up = node.GetParent();
            while (up is not null && string.IsNullOrEmpty(up.SceneFilePath))
            {
                up = up.GetParent();
            }

            if (up == part)
            {
                return node;
            }
        }

        throw new InvalidOperationException($"{partId}: the model has no connector point '{name}' of its own");
    }
}
