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
/// connector's named point in the part's model. It only reads the scene; the routing never touches it. All of it is read once, as the machine is built, from the parts' own places (the transforms
/// below the frame, so neither the turn of the case nor whether it is shown matters): a layout then follows from which parts are fitted and nothing else (Kieron, 22 Dec 2026).
/// </summary>
public sealed class CableSpace
{
    /// <summary>The shrink of the case's own box into the inside the cables may use, in metres: the walls are not a place for a cable.</summary>
    public const float WallMargin = 0.012f;

    /// <summary>How far above the open case's walls a cable may rise, in metres: the cover is off when the cables show.</summary>
    public const float RoomAboveWalls = 0.06f;

    // A part of the machine: the boxes of its meshes, and the places that must be filled for it to be there (its own, and those of the parts it is fitted in).
    private sealed record Seat(IReadOnlyList<Aabb> Boxes, IReadOnlyList<Core.Chassis.Place> Places);

    private readonly Core.Chassis.Chassis _chassis;
    private readonly Dictionary<Connector, (Vector3 Point, Vector3 Normal)> _points = new();
    private readonly Dictionary<Connector, ConnectorSpec> _specs = new();
    private readonly List<Seat> _seats = [];
    private readonly Aabb _bounds;

    /// <summary>The space of the machine <paramref name="assembly"/> built from <paramref name="data"/>, with the connectors of <paramref name="chassis"/>, in the frame of <paramref name="frame"/>.</summary>
    public CableSpace(Node3D frame, MachineAssembly assembly, ShopData data, Core.Chassis.Chassis chassis)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(chassis);
        _chassis = chassis;
        var parts = assembly.Parts.ToList();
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
                var point = ToFrame(frame, OwnPoint(parts[index], Core.Parts.ModelNames.ToGodotName(spec.Point), part.Id));
                _points[connector] = (point.Origin, point.Basis.Y.Normalized());
                _specs[connector] = spec;
            }
        }

        var seated = assembly.Cards.Concat(assembly.Drives).Concat(assembly.FixedParts).ToList();
        var seen = new HashSet<ulong>();
        foreach (var part in parts)
        {
            var boxes = PartPicker.MeshesOf(part).Where(mesh => IsShownIn(part, mesh) && seen.Add(mesh.GetInstanceId())).Select(mesh => ToFrame(frame, mesh) * mesh.GetAabb()).ToList();
            _seats.Add(new Seat(boxes, [.. seated.Where(seat => seat.Node == part || seat.Node.IsAncestorOf(part)).Select(seat => seat.Place)]));
        }

        var own = PartPicker.MeshesOf(assembly.CaseBody).Where(mesh => !parts.Any(part => part.IsAncestorOf(mesh)) && !IsCover(mesh)).Select(mesh => ToFrame(frame, mesh) * mesh.GetAabb()).ToList();
        if (own.Count == 0)
        {
            throw new InvalidOperationException("the case has no meshes of its own to take the inside of the case from");
        }

        _bounds = own.Aggregate((a, b) => a.Merge(b)).Grow(-WallMargin);
        _bounds.Size += Vector3.Up * RoomAboveWalls;
    }

    /// <summary>Every connector of the machine that has a place.</summary>
    public IEnumerable<Connector> Connectors => _points.Keys;

    /// <summary>Where <paramref name="connector"/> is in the frame, and the way a plug in it points out of its part.</summary>
    public (Vector3 Point, Vector3 Normal) PointOf(Connector connector) => _points[connector];

    /// <summary>What the pointer reads on <paramref name="connector"/>.</summary>
    public string LabelOf(Connector connector) => _specs[connector].LabelFor(connector.IsNeeded);

    /// <summary>The boxes, in the frame, of every mesh of every part that is fitted: what the cables go round.</summary>
    public IReadOnlyList<Aabb> PartBoxes() => [.. _seats.Where(IsFitted).SelectMany(seat => seat.Boxes)];

    /// <summary>Which parts are fitted, as a text: a layout laid for the same text goes round the same boxes.</summary>
    public string FittedKey() => string.Concat(_seats.Select(seat => IsFitted(seat) ? '1' : '0'));

    /// <summary>The inside of the case in the frame, which a cable stays in: the case's own meshes (not the parts or the cover) shrunk by the walls, with room to rise over the open top.</summary>
    public Aabb Bounds() => _bounds;

    private bool IsFitted(Seat seat) => seat.Places.All(place => _chassis.PartAt(place) is not null);

    // The transform of the node in the frame, from the places of the nodes between them alone: exactly the same however the case is turned.
    private static Transform3D ToFrame(Node3D frame, Node3D node)
    {
        var transform = Transform3D.Identity;
        for (Node? up = node; up is not null && up != frame; up = up.GetParent())
        {
            if (up is Node3D spatial)
            {
                transform = spatial.Transform * transform;
            }
        }

        return transform;
    }

    // Whether the mesh is shown within its part: the part itself, and the case, may be hidden (before the job is taken, or with the part out) and still be laid round.
    private static bool IsShownIn(Node3D part, Node3D mesh)
    {
        for (Node? up = mesh; up is not null && up != part; up = up.GetParent())
        {
            if (up is Node3D { Visible: false })
            {
                return false;
            }
        }

        return true;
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
