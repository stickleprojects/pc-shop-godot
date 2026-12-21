using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Controller;
using PcShop.Core.Cables;
using PcShop.Core.Jobs;
using PcShop.Domain.Cables;
using PcShop.Game.Chassis;
using PcShop.Game.Parts;
using PcShop.Game.Workbench;

namespace PcShop.Game.Cables;

/// <summary>
/// The cables drawn in the machine (change 0038, R7, R8, R9): a node for each cable of the chassis, between its plugs, laid when it is plugged or pulled and drawn with the shape the settings choose.
/// A cable that is plugged or pulled is shown at once as a straight line between its plugs, and replaced by its route when the worker has laid it (<see cref="CableLayer"/>); the cables already laid
/// never move. A cable no route can be found for, among those laid, brings all of them to be laid again in an order that works, and one that still has none is left as the straight line, named in the log.
/// The cables show only with the cover off.
/// </summary>
public partial class CableView : Node
{
    /// <summary>The group every cable's node is in.</summary>
    public const string Group = "cables";

    /// <summary>The meta key of a cable's node that holds its cable's id.</summary>
    public const string IdKey = "cable_id";

    // A plug is drawn as a block this much wider than its cable, this thick and this long along the way it points; it is never smaller than a lead's plug.
    private const double MicrosecondsPerMillisecond = 1000;

    private const float PlugWidthFactor = 1.3f;
    private const float LeastPlugWidth = 0.012f;
    private const float PlugThicknessFactor = 3f;
    private const float LeastPlugThickness = 0.008f;
    private const float PlugLength = 0.012f;

    // A plug's block stands with its middle half its length out of the connector's point.
    private const float Half = 0.5f;

    // How rough the cables and plugs are: not shiny.
    private const float Matt = 0.9f;

    // A plug that points nearly straight up or down has no sideways to turn about.
    private const float Steep = 0.95f;

    // The straight line shown while a cable waits for its route is thinner than the cable.
    private const float PlaceholderShare = 0.5f;

    /// <summary>The name of the node that holds the connectors' marks while a plug is held.</summary>
    public const string MarksName = "ConnectorMarks";

    // A connector's mark is a cube this wide at its point, drawn through the parts so that a hidden connector is found too; one the held plug fits is lit, the others dim.
    private const float MarkSize = 0.014f;
    private const float LitAlpha = 0.7f;
    private const float DimAlpha = 0.25f;
    private static readonly Color DimColour = new(0.5f, 0.5f, 0.55f);

    // A cable whose type names no colour is this grey.
    private const string DefaultColour = "#b3b3b8";

    private static readonly Color PlugColour = new(0.9f, 0.9f, 0.85f);
    private static readonly Color HeldPlugColour = new(1f, 0.78f, 0.15f);

    private Core.Chassis.Chassis? _chassis;
    private Node3D? _frame;
    private Node3D? _root;
    private CableSpace? _space;
    private CableLayer? _layer;
    private ICableShape? _shape;
    private IReadOnlyList<CableType> _types = [];
    private CablePlug? _plug;
    private PartPicker? _picker;
    private readonly Dictionary<string, Node3D> _nodes = new();
    private readonly Dictionary<string, LaidCable> _laid = new();
    private readonly Dictionary<string, string> _drawn = new();
    private readonly Dictionary<string, string> _line = new();
    private readonly Dictionary<Connector, MeshInstance3D> _marks = new();
    private readonly Dictionary<Plug, Vector3> _dropped = new();
    private Dictionary<Connector, int> _index = new();
    private bool _requested;
    private CableRoom? _room;

    /// <summary>The cables' laying: its worker and its queue.</summary>
    public CableLayer Layer => _layer!;

    /// <summary>The place the cables are laid in.</summary>
    public CableSpace Space => _space!;

    /// <summary>The node every cable's node hangs from, on the node that turns the case.</summary>
    public Node3D Root => _root!;

    /// <summary>The click state: the plug the next click drops, if any.</summary>
    public CablePlug Plug => _plug!;

    /// <summary>The cables of the machine and the routes they are drawn along now, by cable id: those that have been laid.</summary>
    public IReadOnlyDictionary<string, LaidCable> Laid => _laid;

    /// <summary>Every cable's node, by cable id.</summary>
    public IReadOnlyDictionary<string, Node3D> Nodes => _nodes;

    /// <summary>True once every cable has its route, or the line it is left as when none was found, and nothing waits to be laid.</summary>
    public bool IsSettled => _layer is not null && !_requested && !_layer.IsBusy && _chassis!.Cables.All(cable => _drawn.TryGetValue(cable.Id, out var signature) && signature == Signature(cable));

    /// <summary>The longest, in milliseconds, the cables' own work took on the main thread in one go (a wiring change or one frame's pump): the part of a frame's time the cables cost.</summary>
    public double LongestMainThread { get; private set; }

    /// <summary>The cables that no route could be found for, by cable id, with the reason.</summary>
    public IReadOnlyDictionary<string, string> Unrouted { get; private set; } = new Dictionary<string, string>();

    /// <summary>Gives the view what it works with (the bench does this when it is ready) and starts laying every cable.</summary>
    public void Setup(Node3D frame, MachineAssembly assembly, Shop shop, IReadOnlyList<CableType> types, CablePlug plug, PartPicker picker, ICableShape shape)
    {
        _frame = frame;
        _chassis = shop.Machine.Chassis;
        _types = types;
        _plug = plug;
        _picker = picker;
        _shape = shape;
        _space = new CableSpace(frame, assembly, shop.Data, _chassis);
        _index = _space.Connectors.Select((connector, index) => (connector, index)).ToDictionary(pair => pair.connector, pair => pair.index);
        _layer = new CableLayer(new GridRouter());
        _root = new Node3D { Name = "Cables" };
        frame.AddChild(_root);
        _chassis.WiringChanged += RefreshTimed;
        _plug.HeldChanged += ShowPlugs;
        Refresh();
    }

    public override void _ExitTree()
    {
        if (_chassis is not null)
        {
            _chassis.WiringChanged -= RefreshTimed;
        }

        if (_plug is not null)
        {
            _plug.HeldChanged -= ShowPlugs;
        }

        _layer?.Cancel();
        _layer?.Dispose();
    }

    public override void _Process(double delta)
    {
        if (_layer is null)
        {
            return;
        }

        var started = Time.GetTicksUsec();
        _layer.Pump();
        LongestMainThread = Math.Max(LongestMainThread, (Time.GetTicksUsec() - started) / MicrosecondsPerMillisecond);
        _root!.Visible = _chassis!.Cover.IsOff;
        if (!_root.Visible && _plug!.Held is not null)
        {
            _plug.Cancel();
        }
    }

    /// <summary>The cable whose node is <paramref name="node"/> or holds it, or null.</summary>
    public Cable? CableOf(Node node)
    {
        for (Node? up = node; up is not null; up = up.GetParent())
        {
            if (up.HasMeta(IdKey))
            {
                var id = up.GetMeta(IdKey).AsString();
                return _chassis!.Cables.FirstOrDefault(cable => cable.Id == id);
            }
        }

        return null;
    }

    /// <summary>The plug of <paramref name="cable"/> nearest the world point <paramref name="world"/>: the end a click on the cable there means.</summary>
    public Plug PlugNear(Cable cable, Vector3 world)
    {
        var local = _frame!.GlobalTransform.AffineInverse() * world;
        return cable.Plugs.OrderBy(plug => CablePlace.Of(plug, _space!.PointOf, _room, DroppedAt)!.Value.Point.DistanceTo(local)).First();
    }

    /// <summary>Where <paramref name="plug"/> is now, in the world.</summary>
    public Vector3 WorldPlace(Plug plug) => _frame!.GlobalTransform * CablePlace.Of(plug, _space!.PointOf, _room, DroppedAt)!.Value.Point;

    /// <summary>
    /// The connector a plug of <paramref name="plugKind"/> dropped by a click whose ray starts at <paramref name="origin"/> and runs along <paramref name="direction"/> (in the world) means; null when
    /// the ray passes none within reach. Whatever the ray meets first, a lead or a plug in front of the connector included, does not hide it; a connector behind the first part it meets, deeper than <paramref name="surface"/> (the distance along the ray to that part, cables aside) by more than the reach, is not meant (Kieron, 21 Dec 2026: a drop on the board plugged into the supply's outlet behind it).
    /// </summary>
    public Connector? ConnectorAt(string plugKind, Vector3 origin, Vector3 direction, float? surface = null)
    {
        var inverse = _frame!.GlobalTransform.AffineInverse();
        var from = inverse * origin;
        var along = inverse.Basis * direction;
        return ConnectorPick.Choose(plugKind, _space!.Connectors.Select(connector => new ConnectorCandidate(connector, ConnectorPick.FromRay(_space.PointOf(connector).Point, from, along, surface))));
    }

    // What a cable is as it stands: which connector each plug is in, or where a loose one was put down, which decides whether it is laid as it is drawn.
    private string Signature(Cable cable) => string.Join('|', cable.Plugs.Select(plug => plug.In is { } connector ? _index[connector].ToString(System.Globalization.CultureInfo.InvariantCulture) : DroppedAt(plug)?.ToString() ?? "-"));

    private Vector3? DroppedAt(Plug plug) => _dropped.TryGetValue(plug, out var at) ? at : null;

    /// <summary>
    /// Puts the loose <paramref name="plug"/> down where the click that let go of it met a part, at <paramref name="hit"/> (in the world), or at the nearest spot with room when that has none
    /// (Kieron, 21 Dec 2026). Its cable is laid again from its plugged end to it. Let go of over nothing (<paramref name="hit"/> null: outside the machine) or with no room near, it rests beside its
    /// own connector. True when it was not put down where the click met.
    /// </summary>
    public bool PutDown(Plug plug, Vector3? hit)
    {
        var home = plug.Home is { } connector ? _space!.PointOf(connector).Point : Vector3.Zero;
        _dropped.Remove(plug);
        if (hit is not { } met)
        {
            Refresh();
            return true;
        }

        var target = _frame!.GlobalTransform.AffineInverse() * met;
        _room ??= RoomNow();
        var down = _room.NearestClear(target, home);
        if (down is { } at)
        {
            _dropped[plug] = at;
        }

        Refresh();
        return down is not { } placed || placed.DistanceTo(target) > GridRouter.CellSize;
    }

    private CableRoom RoomNow() => CableRoom.For(_space!.PartBoxes(), _space.Bounds(), _types, [.. _space.Connectors.Select(_space.PointOf)]);

    // The wiring changed: the cables' own work on the main thread (their placeholders, the request, the pump) is timed, the one cost of cables a frame can feel (the routing is on the worker).
    private void RefreshTimed()
    {
        var started = Time.GetTicksUsec();
        Refresh();
        LongestMainThread = Math.Max(LongestMainThread, (Time.GetTicksUsec() - started) / MicrosecondsPerMillisecond);
    }

    // The wiring changed (or the cables are new): every cable that is not as it is drawn gets its straight line now, and a request to lay it.
    private void Refresh()
    {
        if (_layer is null)
        {
            return;
        }

        // where a loose plug may hang: the parts are where they are now (a card may have been pulled or fitted since); a plug put down and then plugged in is no longer down anywhere
        _room = RoomNow();
        foreach (var plug in _dropped.Keys.Where(plug => plug.IsPluggedIn).ToList())
        {
            _dropped.Remove(plug);
        }

        var changed = _chassis!.Cables.Where(cable => !_drawn.TryGetValue(cable.Id, out var signature) || signature != Signature(cable)).ToList();
        foreach (var cable in changed.Where(cable => !_line.TryGetValue(cable.Id, out var signature) || signature != Signature(cable)))
        {
            _laid.Remove(cable.Id);
            DrawLine(cable);
        }

        if (changed.Count == 0 || _requested)
        {
            return;
        }

        _requested = true;
        var sent = new List<(Cable Cable, string Signature)>();
        _layer.Request(() => WorkFor(changed, sent, everything: false), results => Apply(results, sent, everything: false));
    }

    // The jobs for the cables, built on the main thread when the request's turn comes: what is laid already stays where it is.
    private CableWork WorkFor(IReadOnlyList<Cable> cables, List<(Cable, string)> sent, bool everything)
    {
        var jobs = new List<CableJob>();
        foreach (var cable in cables)
        {
            if (CablePlace.JobFor(cable, TypeOf(cable).ClearanceRadius, _space!.PointOf, _room, DroppedAt) is { } job)
            {
                jobs.Add(job);
                sent.Add((cable, Signature(cable)));
            }
            else
            {
                // a cable none of whose plugs has been near a connector has no place to lie: it is left as it is drawn
                _drawn[cable.Id] = Signature(cable);
            }
        }

        var among = everything ? [] : _laid.Where(entry => cables.All(cable => cable.Id != entry.Key)).Select(entry => entry.Value).ToList();
        return new CableWork(jobs, _space!.PartBoxes(), among, _space.Bounds());
    }

    private void Apply(IReadOnlyList<LaidJob> results, List<(Cable Cable, string Signature)> sent, bool everything)
    {
        _requested = false;
        var failed = new List<LaidJob>();
        foreach (var (job, (cable, signature)) in results.Zip(sent))
        {
            if (job.Path is { } path)
            {
                _laid[cable.Id] = new LaidCable(path, job.Radius);
                Unrouted = Unrouted.Where(entry => entry.Key != cable.Id).ToDictionary(entry => entry.Key, entry => entry.Value);
                Draw(cable, path, signature);
            }
            else
            {
                failed.Add(job);
            }
        }

        if (failed.Count > 0 && !everything)
        {
            // the cables that are laid never move, so a cable that finds no room among them is laid again with all the others, in an order that works
            _requested = true;
            var all = _chassis!.Cables.ToList();
            var sentAll = new List<(Cable Cable, string Signature)>();
            _laid.Clear();
            _layer!.Request(() => WorkFor(all, sentAll, everything: true), again => Apply(again, sentAll, everything: true));
            return;
        }

        foreach (var job in failed)
        {
            var cable = _chassis!.Cables.First(entry => entry.Id == job.CableId);
            Unrouted = new Dictionary<string, string>(Unrouted) { [cable.Id] = job.Reason };
            GD.PushWarning($"cables: no route for '{cable.Name}': {job.Reason}; it is drawn as a straight line");
            _drawn[cable.Id] = Signature(cable);
        }

        // a plug may have been moved while the worker laid: those cables are laid again
        Refresh();
    }

    // The cable's straight line, between its plugs, with the plugs: shown at once, until the route arrives.
    private void DrawLine(Cable cable)
    {
        var places = cable.Plugs.Select(plug => CablePlace.Of(plug, _space!.PointOf, _room, DroppedAt)).Where(place => place is not null).Select(place => place!.Value.Point).ToList();
        Draw(cable, places, Signature(cable), placeholder: true);
    }

    private void Draw(Cable cable, IReadOnlyList<Vector3> path, string signature, bool placeholder = false)
    {
        if (_nodes.Remove(cable.Id, out var old))
        {
            old.GetParent().RemoveChild(old);
            old.QueueFree();
        }

        var type = TypeOf(cable);
        var colour = Color.FromHtml(type.Colour ?? DefaultColour);
        var width = (float)type.Width * (placeholder ? PlaceholderShare : 1f);
        var thickness = (float)type.Thickness * (placeholder ? PlaceholderShare : 1f);
        var material = new StandardMaterial3D { AlbedoColor = colour, Roughness = Matt };
        var node = new Node3D { Name = $"Cable_{cable.Id.Replace('.', '_')}" };
        node.SetMeta(IdKey, cable.Id);
        node.AddToGroup(Group);
        ModelExtras.SetLabel(node, cable.Name);
        _root!.AddChild(node);
        if (path.Count > 1)
        {
            _shape!.Build(node, new CableDrawing(path, width, thickness, material, PlugAcrossAt(cable.Plugs[0]), PlugAcrossAt(cable.Plugs[^1])));
        }

        AddPlugs(node, cable, type);
        _nodes[cable.Id] = node;
        if (placeholder)
        {
            _line[cable.Id] = signature;
        }
        else
        {
            _drawn[cable.Id] = signature;
            _line.Remove(cable.Id);
        }

        _picker?.Learn(node);
    }

    // The way across the block drawn at a plug: the width its ribbon leaves lying across.
    private Vector3 PlugAcrossAt(Plug plug) => CablePlace.Of(plug, _space!.PointOf, _room, DroppedAt) is { } place ? CablePieces.PlugAcross(place.Normal) : Vector3.Right;

    private void AddPlugs(Node3D node, Cable cable, CableType type)
    {
        var size = new Vector3(Mathf.Max((float)type.Width * PlugWidthFactor, LeastPlugWidth), Mathf.Max((float)type.Thickness * PlugThicknessFactor, LeastPlugThickness), PlugLength);
        foreach (var plug in cable.Plugs)
        {
            if (CablePlace.Of(plug, _space!.PointOf, _room, DroppedAt) is not { } place)
            {
                continue;
            }

            var block = new MeshInstance3D
            {
                Name = $"Plug_{plug.Index}",
                Mesh = new BoxMesh { Size = size },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = plug == _plug!.Held ? HeldPlugColour : PlugColour, Roughness = Matt },
                Transform = new Transform3D(Basis.LookingAt(-place.Normal, Mathf.Abs(place.Normal.Y) > Steep ? Vector3.Right : Vector3.Up), place.Point + (place.Normal * (PlugLength * Half))),
            };
            node.AddChild(block);
        }
    }

    /// <summary>The connectors' marks shown while a plug is held, by connector: lit where the plug fits (<see cref="ConnectorPick.Fits"/>), dim elsewhere; none while nothing is held.</summary>
    public IReadOnlyDictionary<Connector, MeshInstance3D> Marks => _marks;

    // While a plug is held, every connector shows where it is: the ones it fits lit in the held plug's colour, the others dim (Kieron, 21 Dec 2026: "highlight connectors only").
    private void ShowMarks()
    {
        _root!.GetNodeOrNull(MarksName)?.Free();
        _marks.Clear();
        if (_plug!.Held is not { } held)
        {
            return;
        }

        var marks = new Node3D { Name = MarksName };
        _root.AddChild(marks);
        foreach (var connector in _space!.Connectors)
        {
            var fits = ConnectorPick.Fits(held.Kind, connector);
            var colour = fits ? HeldPlugColour : DimColour;
            var mark = new MeshInstance3D
            {
                Name = $"Mark_{_index[connector]}",
                Mesh = new BoxMesh { Size = Vector3.One * MarkSize },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = new Color(colour, fits ? LitAlpha : DimAlpha),
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    NoDepthTest = true,
                },
                Position = _space.PointOf(connector).Point,
            };
            marks.AddChild(mark);
            _marks[connector] = mark;
        }
    }

    // The held plug is drawn in the highlight colour, so the player sees which end the next click puts down.
    private void ShowPlugs()
    {
        ShowMarks();
        foreach (var cable in _chassis!.Cables)
        {
            if (_nodes.TryGetValue(cable.Id, out var node))
            {
                foreach (var plug in cable.Plugs)
                {
                    if (node.GetNodeOrNull<MeshInstance3D>($"Plug_{plug.Index}") is { MaterialOverride: StandardMaterial3D material })
                    {
                        material.AlbedoColor = plug == _plug!.Held ? HeldPlugColour : PlugColour;
                    }
                }
            }
        }
    }

    private CableType TypeOf(Cable cable) => _types.First(type => type.PlugKind == cable.Plugs[0].Kind);
}
