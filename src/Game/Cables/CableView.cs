using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Controller;
using PcShop.Core.Chassis;
using PcShop.Core.Cables;
using PcShop.Core.Jobs;
using PcShop.Domain.Cables;
using PcShop.Game.Chassis;
using PcShop.Game.Parts;
using PcShop.Game.Workbench;

namespace PcShop.Game.Cables;

/// <summary>
/// The cables drawn in the machine (change 0038, R7, R8, R9): a node for each cable of the chassis, between its plugs, laid when it is plugged or pulled and drawn with the shape the settings choose.
/// Every cable is laid together where it belongs, plugged in or removed, in the machine's fixed order (<see cref="CableLayout"/>, on the worker: <see cref="CableLayer"/>), and only the plugged ones are
/// drawn: removing or connecting one moves no other, and the same parts give the same layout. The layout is laid again only when the parts fitted change; until it has come a connected cable it has
/// no route for is a straight line between its plugs. A cable no route can be found for is left as the straight line, named in the log. The cables show only with the cover off.
/// </summary>
public partial class CableView : Node
{
    /// <summary>The group every cable's node is in.</summary>
    public const string Group = "cables";

    /// <summary>The meta key of a cable's node that holds its cable's id.</summary>
    public const string IdKey = "cable_id";

    // A plug is drawn as a block this much wider than its cable (unless its type says how wide), this thick and this long along the way it points; it is never smaller than a lead's plug.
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

    // An empty connector a cable belongs to shows a mark, a cube this wide at its point, drawn through the parts so that a hidden connector is found too: the Cable tool clicks it to bring its cable back.
    private const float MarkSize = 0.014f;

    /// <summary>How far from a mark's middle a click still means the mark, in metres: its half width.</summary>
    public const float MarkReach = MarkSize * Half;
    private const float MarkAlpha = 0.7f;
    private static readonly Color MarkColour = new(1f, 0.78f, 0.15f);

    // A cable whose type names no colour is this grey.
    private const string DefaultColour = "#b3b3b8";

    private static readonly Color PlugColour = new(0.9f, 0.9f, 0.85f);

    private Core.Chassis.Chassis? _chassis;
    private Node3D? _frame;
    private Node3D? _root;
    private CableSpace? _space;
    private CableLayer? _layer;
    private ICableShape? _shape;
    private IReadOnlyList<CableType> _types = [];
    private Machine? _machine;
    private PartPicker? _picker;
    private readonly Dictionary<string, Node3D> _nodes = new();
    private readonly Dictionary<string, LaidCable> _laid = new();
    private readonly HashSet<string> _lines = new();
    private Dictionary<string, LaidCable> _layout = new();
    private string? _layoutKey;
    private readonly Dictionary<Connector, MeshInstance3D> _marks = new();
    private Dictionary<Connector, int> _index = new();
    private bool _requested;

    /// <summary>The cables' laying: its worker and its queue.</summary>
    public CableLayer Layer => _layer!;

    /// <summary>The place the cables are laid in.</summary>
    public CableSpace Space => _space!;

    /// <summary>The node every cable's node hangs from, on the node that turns the case.</summary>
    public Node3D Root => _root!;

    /// <summary>The machine whose cables these are: the Cable tool removes and connects through it.</summary>
    public Machine Machine => _machine!;

    /// <summary>The cables of the machine and the routes they are drawn along now, by cable id: those that have been laid.</summary>
    public IReadOnlyDictionary<string, LaidCable> Laid => _laid;

    /// <summary>Every cable's node, by cable id.</summary>
    public IReadOnlyDictionary<string, Node3D> Nodes => _nodes;

    /// <summary>True once the layout for the parts fitted is laid and drawn, and nothing waits to be laid.</summary>
    public bool IsSettled => _layer is not null && !_requested && !_layer.IsBusy && _layoutKey == Key();

    /// <summary>The longest, in milliseconds, the cables' own work took on the main thread in one go (a wiring change or one frame's pump): the part of a frame's time the cables cost.</summary>
    public double LongestMainThread { get; private set; }

    /// <summary>The cables that no route could be found for, by cable id, with the reason.</summary>
    public IReadOnlyDictionary<string, string> Unrouted { get; private set; } = new Dictionary<string, string>();

    /// <summary>Gives the view what it works with (the bench does this when it is ready) and starts laying every cable.</summary>
    public void Setup(Node3D frame, MachineAssembly assembly, Shop shop, IReadOnlyList<CableType> types, PartPicker picker, ICableShape shape)
    {
        _frame = frame;
        _chassis = shop.Machine.Chassis;
        _types = types;
        _machine = shop.Machine;
        _picker = picker;
        _shape = shape;
        _space = new CableSpace(frame, assembly, shop.Data, _chassis);
        _index = _space.Connectors.Select((connector, index) => (connector, index)).ToDictionary(pair => pair.connector, pair => pair.index);
        _layer = new CableLayer(new GridRouter());
        _root = new Node3D { Name = "Cables" };
        frame.AddChild(_root);
        _chassis.WiringChanged += RefreshTimed;
        _chassis.PartsChanged += RefreshTimed;
        Refresh();
    }

    public override void _ExitTree()
    {
        if (_chassis is not null)
        {
            _chassis.WiringChanged -= RefreshTimed;
            _chassis.PartsChanged -= RefreshTimed;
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

    /// <summary>
    /// The empty connector a click whose ray starts at <paramref name="origin"/> and runs along <paramref name="direction"/> (in the world) means, one a cable belongs to; null when the ray passes none within
    /// reach (<see cref="ConnectorPick.Reach"/>), and the connector the click means when the supply's spare outlet is nearest: it has no cable. Whatever the ray meets first, a lead or a plug in front of the
    /// connector included, does not hide it; a connector behind the first part it meets, deeper than <paramref name="surface"/> (the distance along the ray to that part, cables aside) by more than the
    /// reach, is not meant (Kieron, 21 Dec 2026: a click on the board plugged into the supply's outlet behind it).
    /// </summary>
    public Connector? ConnectorAt(Vector3 origin, Vector3 direction, float? surface = null, float reach = ConnectorPick.Reach)
    {
        var inverse = _frame!.GlobalTransform.AffineInverse();
        var from = inverse * origin;
        var along = inverse.Basis * direction;
        return ConnectorPick.Nearest(_space!.Connectors.Where(connector => !connector.IsPluggedIn).Select(connector => new ConnectorCandidate(connector, ConnectorPick.FromRay(_space.PointOf(connector).Point, from, along, surface))), reach);
    }

    /// <summary>
    /// What the pointer reads on the empty connector of a fitted part that its ray means, or null. With <paramref name="spare"/> false it is a connector a cable belongs to, under its mark (drawn through the
    /// parts); with true a connector no cable belongs to, which has no mark, so that what lies in front of it, at <paramref name="surface"/> along the ray, hides it. Null with the cover on.
    /// </summary>
    public string? ConnectorLabel(Vector3 origin, Vector3 direction, float? surface, bool spare)
    {
        if (!_root!.Visible)
        {
            return null;
        }

        var fitted = _chassis!.ConnectorOwners.SelectMany(owner => owner.Connectors).ToHashSet();
        return ConnectorAt(origin, direction, surface, MarkReach) is { } connector && connector.IsNeeded != spare && fitted.Contains(connector) ? _space!.LabelOf(connector) : null;
    }

    // The wiring changed: the cables' own work on the main thread (their placeholders, the request, the pump) is timed, the one cost of cables a frame can feel (the routing is on the worker).
    private void RefreshTimed()
    {
        var started = Time.GetTicksUsec();
        Refresh();
        LongestMainThread = Math.Max(LongestMainThread, (Time.GetTicksUsec() - started) / MicrosecondsPerMillisecond);
    }

    // The wiring or the parts changed (or the cables are new): the cables are shown as they are plugged at once, and laid again when the layout is not the one for the parts fitted.
    private void Refresh()
    {
        if (_layer is null)
        {
            return;
        }

        ShowMarks();
        Show();
        if (_requested || Key() == _layoutKey)
        {
            return;
        }

        _requested = true;
        var key = string.Empty;
        _layer.Request(
            () =>
            {
                key = Key();
                return new CableWork(Jobs(), _space!.PartBoxes(), [], _space.Bounds());
            },
            results => Apply(results, key));
    }

    // The jobs of the layout: every cable that belongs on the parts fitted, plugged in or not.
    private IReadOnlyList<CableJob> Jobs() => CableLayout.Jobs(_chassis!.Cables, _chassis.ConnectorOwners, TypeOf, _space!.PointOf);

    // What the layout follows from: the parts fitted and the cables that belong on them.
    private string Key() => $"{_space!.FittedKey()}:{string.Join(',', Jobs().Select(job => job.CableId))}";

    // Each cable that is plugged in is drawn along its route, or as a straight line while it has none; a removed cable is not drawn.
    private void Show()
    {
        foreach (var cable in _chassis!.Cables)
        {
            if (!cable.IsPluggedAtEveryEnd)
            {
                Erase(cable);
            }
            else if (_layout.TryGetValue(cable.Id, out var route))
            {
                if (!_nodes.ContainsKey(cable.Id) || !_laid.TryGetValue(cable.Id, out var drawn) || !drawn.Path.SequenceEqual(route.Path))
                {
                    Draw(cable, route.Path);
                }

                _laid[cable.Id] = route;
            }
            else if (!_lines.Contains(cable.Id))
            {
                DrawLine(cable);
            }
        }
    }

    // A removed cable is not drawn: its node goes, and its route stays in the layout for when it is connected again.
    private void Erase(Cable cable)
    {
        if (_nodes.Remove(cable.Id, out var old))
        {
            old.GetParent().RemoveChild(old);
            old.QueueFree();
        }

        _laid.Remove(cable.Id);
        _lines.Remove(cable.Id);
    }

    private void Apply(IReadOnlyList<LaidJob> results, string key)
    {
        _requested = false;
        _layoutKey = key;
        _layout = results.Where(job => job.Path is not null).ToDictionary(job => job.CableId, job => new LaidCable(job.Path!, job.Radius));
        Unrouted = results.Where(job => job.Path is null).ToDictionary(job => job.CableId, job => job.Reason);
        foreach (var (id, reason) in Unrouted)
        {
            GD.PushWarning($"cables: no route for '{_chassis!.Cables.First(cable => cable.Id == id).Name}': {reason}; it is drawn as a straight line");
            _laid.Remove(id);
            _lines.Remove(id);
        }

        // a part may have been fitted or removed while the worker laid: the cables are laid again then
        Refresh();
    }

    // The cable's straight line, between its plugs, with the plugs: shown at once, until the route arrives.
    private void DrawLine(Cable cable)
    {
        var places = cable.Plugs.Select(plug => CablePlace.Of(plug, _space!.PointOf)).Where(place => place is not null).Select(place => place!.Value.Point).ToList();
        _laid.Remove(cable.Id);
        Draw(cable, places, placeholder: true);
    }

    private void Draw(Cable cable, IReadOnlyList<Vector3> path, bool placeholder = false)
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
            _lines.Add(cable.Id);
        }
        else
        {
            _lines.Remove(cable.Id);
        }

        _picker?.Learn(node);
    }

    // The way across the block drawn at a plug: the width its ribbon leaves lying across.
    private Vector3 PlugAcrossAt(Plug plug) => CablePlace.Of(plug, _space!.PointOf) is { } place ? CablePieces.PlugAcross(place.Normal) : Vector3.Right;

    private void AddPlugs(Node3D node, Cable cable, CableType type)
    {
        var size = new Vector3(Mathf.Max((float)(type.PlugWidth ?? type.Width * PlugWidthFactor), LeastPlugWidth), Mathf.Max((float)type.Thickness * PlugThicknessFactor, LeastPlugThickness), PlugLength);
        foreach (var plug in cable.Plugs)
        {
            if (CablePlace.Of(plug, _space!.PointOf) is not { } place)
            {
                continue;
            }

            var block = new MeshInstance3D
            {
                Name = $"Plug_{plug.Index}",
                Mesh = new BoxMesh { Size = size },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = PlugColour, Roughness = Matt },
                Transform = new Transform3D(Basis.LookingAt(-place.Normal, Mathf.Abs(place.Normal.Y) > Steep ? Vector3.Right : Vector3.Up), place.Point + (place.Normal * (PlugLength * Half))),
            };
            node.AddChild(block);
        }
    }

    /// <summary>The marks of the empty connectors a cable belongs to, by connector.</summary>
    public IReadOnlyDictionary<Connector, MeshInstance3D> Marks => _marks;

    // Every empty connector a cable belongs to shows a mark, so that the Cable tool's click on it can be aimed (Kieron, 21 Dec 2026).
    private void ShowMarks()
    {
        _root!.GetNodeOrNull(MarksName)?.Free();
        _marks.Clear();
        var marks = new Node3D { Name = MarksName };
        _root.AddChild(marks);
        var belonging = _chassis!.Cables.SelectMany(cable => cable.Plugs).Where(plug => !plug.IsPluggedIn && plug.Home is not null).Select(plug => plug.Home!).ToHashSet();
        foreach (var connector in _space!.Connectors.Where(belonging.Contains))
        {
            var mark = new MeshInstance3D
            {
                Name = $"Mark_{_index[connector]}",
                Mesh = new BoxMesh { Size = Vector3.One * MarkSize },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = new Color(MarkColour, MarkAlpha),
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

    private CableType TypeOf(Cable cable) => _types.First(type => type.PlugKind == cable.Plugs[0].Kind);
}
