using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Controller;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Game.Cables;
using PcShop.Game.Chassis;
using PcShop.Game.Display;
using PcShop.Game.Parts;
using PcShop.Presentation;

namespace PcShop.Game.Workbench;

/// <summary>
/// Finds the part under the pointer (R10). It casts the pointer's ray at every mesh on the turntable
/// (the case, its parts, the cover and the screws), lets <see cref="PartPicking"/> decide which one the
/// eye sees, and for a named part tints it and shows its name beside the pointer. It looks again every
/// frame, so the highlight follows the part when the view turns under a still pointer, and it comes back
/// by itself after the Esc menu closes.
/// </summary>
public partial class PartPicker : Node
{
    private static readonly Color HighlightTint = new(1f, 0.78f, 0.15f, 0.5f);

    // The triangle test works in millimetres: Godot's ray test rejects a triangle whose area is below a fixed
    // epsilon, and a screw head or a hole is a few millimetres across (about 1e-5 square metres at the largest).
    private const float Scale = 1000f;

    // What the hover label calls the bin, which is a panel and has no label of its own.
    private const string BinLabel = "Bin";

    // Metres added round a mesh's box for the early-out, so a ray grazing a thin part is not lost.
    private const float BoxMargin = 0.002f;

    // The face table lists every triangle's three corners one after the other.
    private const int VerticesPerTriangle = 3;
    private const int LastVertex = 2;

    private readonly Dictionary<ulong, Vector3[]> _faces = new();

    // Every mesh under the pick roots, in the order a walk of them finds them: kept so that a pick does not walk both roots (the hover pick runs every
    // frame). It is marked stale when a mesh enters or leaves the tree under a root, and read again by the next pick.
    private readonly List<MeshInstance3D> _pickable = new();
    private bool _watchingMeshes;
    private bool _pickableStale = true;
    private readonly List<MeshInstance3D> _primed = new();
    private readonly PrimeCountdown _prime = new();
    private readonly Dictionary<ulong, (Node3D? Part, string? Label)> _named = new();
    private readonly List<MeshInstance3D> _highlighted = new();
    private StandardMaterial3D? _tint;
    private Material? _cableHighlight;
    private Bench? _bench;
    private CameraRig? _camera;
    private Hud? _hud;
    private Outlines? _outlines;
    private Vector2? _pointer;
    private HeldLook? _held;
    private readonly Dictionary<ulong, Vector3[]> _heldFaces = new();

    /// <summary>True once the load frames are over: the face tables are built and the highlight shaders compiled, so the scene is ready to play.</summary>
    public bool Primed => _prime.IsDone;

    /// <summary>How many meshes have their triangles read for the ray test.</summary>
    public int FacesCached => _faces.Count;

    /// <summary>
    /// True while something else has the pointer (a part held in the hand view): the bench is not looked at, nothing on it is highlighted or named,
    /// and what was is cleared.
    /// </summary>
    public bool Suspended { get; set; }

    /// <summary>
    /// The part held in the hand view, with the camera and the outlines it is drawn with, or null. While it is set and the picker is <see cref="Suspended"/>,
    /// the picker looks at it instead of the bench: it names the part under <see cref="HeldPointer"/> by its <c>label.close</c> and outlines it in yellow
    /// (no tint), in the hover label of the HUD, as on the bench.
    /// </summary>
    public HeldLook? Held
    {
        get => _held;
        set
        {
            if (_held is { } old && value is null)
            {
                ClearHeld(old);
            }

            _held = value;
            _heldFaces.Clear();
            HeldPointer = value is null ? null : _pointer;
        }
    }

    /// <summary>Where the pointer is in the frame while a part is held, or null before it has moved (the hand view passes it on: the picker sees no input then).</summary>
    public Vector2? HeldPointer { get; set; }

    /// <summary>The cables, whose connectors are named under the pointer with the cable tool; null when the machine has none.</summary>
    public CableView? Cables { get; set; }

    /// <summary>The named part under the pointer (its labelled node), or null.</summary>
    public Node3D? HoveredPart { get; private set; }

    /// <summary>The name shown for <see cref="HoveredPart"/>, or null.</summary>
    public string? HoveredLabel { get; private set; }

    /// <summary>
    /// A part to keep highlighted and named whatever is under the pointer (the screw being held, which backs
    /// out from under it), or null for the normal pick.
    /// </summary>
    public Node3D? Pinned { get; set; }

    /// <summary>
    /// The card being dragged, or null. It stays highlighted and named whatever the pointer passes over, so the highlight does not jump between it
    /// and what is behind it; only the bin, which shows that the card can be dropped there, takes the highlight from it.
    /// </summary>
    public Node3D? Carried { get; set; }

    /// <summary>Gives the picker what it works with (the main scene does this when it is ready).</summary>
    public void Setup(Bench bench, CameraRig camera, Hud hud, Outlines outlines)
    {
        _bench = bench;
        _camera = camera;
        _hud = hud;
        _outlines = outlines;
        // The menu pauses the tree; the picker keeps running so it can clear and then pick again.
        ProcessMode = ProcessModeEnum.Always;
        _pickableStale = true;
        WatchMeshes();
        Prime();
    }

    public override void _ExitTree()
    {
        if (_watchingMeshes && GetTree() is { } tree)
        {
            tree.NodeAdded -= MeshMayHaveChanged;
            tree.NodeRemoved -= MeshMayHaveChanged;
        }

        _watchingMeshes = false;
    }

    // Listens to the tree for a mesh coming or going under the pick roots (a cover put back, a card taken out, a part shown by accepting the job).
    private void WatchMeshes()
    {
        // Only a connection that exists is disconnected: Godot logs an ERROR for any other, which the release smoke test refuses.
        if (_watchingMeshes)
        {
            return;
        }

        var tree = GetTree();
        tree.NodeAdded += MeshMayHaveChanged;
        tree.NodeRemoved += MeshMayHaveChanged;
        _watchingMeshes = true;
    }

    // Both signals come before the tree has settled (a removed node is still its parent's child), so this only marks the list stale; the next pick reads it.
    private void MeshMayHaveChanged(Node node)
    {
        if (node is MeshInstance3D && _bench is { } bench && bench.PickRoots.Any(root => IsInstanceValid(root) && root.IsAncestorOf(node)))
        {
            _pickableStale = true;
        }
    }

    /// <summary>Primes again, for meshes that have just been shown (accepting the job shows the case and the monitor): their triangles are already read, and the highlight shaders get their load frames before the first hover.</summary>
    public void Reprime() => Prime();

    // Pays the first-use costs while the scene loads: reads every mesh's triangles, runs one pick (so its code
    // is compiled before the first drag) and draws the highlight overlay on every mesh for a few frames.
    private void Prime()
    {
        _tint ??= NewTint();
        foreach (var mesh in Meshes())
        {
            FacesOf(mesh);
            if (mesh.IsVisibleInTree())
            {
                mesh.MaterialOverlay = _tint;
                _primed.Add(mesh);
            }
        }

        PickAt(new Vector2(1, 1), out _);
        _prime.Begin();
    }

    /// <summary>Reads the triangles of a model made while playing, so that the first look at it costs nothing. It is like one already primed, so nothing on the bench is tinted for it.</summary>
    public void Learn(Node3D model)
    {
        foreach (var mesh in MeshesOf(model))
        {
            FacesOf(mesh);
        }
    }

    private void EndPrime()
    {
        _prime.Finish();
        foreach (var mesh in _primed)
        {
            if (IsInstanceValid(mesh))
            {
                mesh.MaterialOverlay = null;
            }
        }

        _primed.Clear();
    }

    public override void _Input(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseMotion motion:
                _pointer = motion.Position;
                break;
            case InputEventMouseButton button:
                _pointer = button.Position;
                break;
        }
    }

    public override void _Process(double delta)
    {
        if (!_prime.IsDone)
        {
            if (_prime.Tick())
            {
                EndPrime();
            }

            return;
        }

        Refresh();
    }

    /// <summary>Looks at what is under the pointer now and updates the highlight and the label.</summary>
    public void Refresh()
    {
        if (!_prime.IsDone)
        {
            EndPrime();
        }

        if (_bench is null || _camera is null || _hud is null || _outlines is null)
        {
            return;
        }

        if (Suspended)
        {
            if (_held is { } held)
            {
                LookAtHeld(held);
                return;
            }

            Clear();
            return;
        }

        var pointer = _pointer ?? Vector2.Zero;
        var free = _pointer is not null && !GetTree().Paused && GetViewport().GuiGetHoveredControl() is null;
        string? pinnedLabel = null;
        if (Pinned is { } pinned && IsInstanceValid(pinned) && ModelData.ParseLabel(ModelExtras.Of(pinned)) is { IsValid: true } named)
        {
            pinnedLabel = named.Value;
        }

        Node3D? part = null;
        string? label = null;
        switch (PartPicking.Resolve(free, pinnedLabel))
        {
            case PickAction.Clear:
                Clear();
                return;
            case PickAction.Pinned:
                part = Pinned;
                label = pinnedLabel;
                break;
            default:
                if (free && _hud.Bin.Contains(pointer))
                {
                    HoverBin(pointer);
                    return;
                }

                // a connector is named as a cable is, by the tool that works on cables; a mark is drawn on top of everything, so it comes first
                if (free && Carried is null && NamesConnectors && ConnectorLabelAt(pointer, null, spare: false) is { } marked)
                {
                    HoverConnector(marked, pointer);
                    return;
                }

                var at = Vector3.Zero;
                (part, label) = Carried is { } carried ? CarriedName(carried) : (PickAt(pointer, out var seen, out at), seen);
                if (free && Carried is null && NamesConnectors && (part is null || !IsCable(part)) && ConnectorLabelAt(pointer, part is null ? null : _camera.ProjectRayOrigin(pointer).DistanceTo(at), spare: true) is { } unused)
                {
                    HoverConnector(unused, pointer);
                    return;
                }

                if (part is not null && !Hovers(part))
                {
                    part = null;
                }

                break;
        }

        if (part is null || label is null)
        {
            Clear();
            return;
        }

        if (part != HoveredPart)
        {
            Highlight(part);
        }

        _hud.Bin.Highlighted = false;

        HoveredPart = part;
        HoveredLabel = label;
        // a cable is highlighted by its own shape: the outline's boxes would take in what lies beside it
        _outlines.SetHighlight(IsCable(part) ? null : part);
        _hud.ShowLabel(label, pointer);
    }

    private bool NamesConnectors => Cables is not null && ToolUse.Hovers(_hud!.Toolbar.State.Selected, ThingKind.Cable, ready: true);

    private string? ConnectorLabelAt(Vector2 pointer, float? surface, bool spare) => Cables!.ConnectorLabel(_camera!.ProjectRayOrigin(pointer), _camera.ProjectRayNormal(pointer), surface, spare);

    // A connector has no model of its own to tint or outline: its name alone is shown, beside the pointer.
    private void HoverConnector(string label, Vector2 pointer)
    {
        Unhighlight();
        HoveredPart = null;
        HoveredLabel = label;
        _outlines!.SetHighlight(null);
        _hud!.Bin.Highlighted = false;
        _hud.ShowLabel(label, pointer);
    }

    // The held part's name under the pointer: the nearest of its meshes the ray meets, named by the label.close on it or on a node above it (up to the part).
    private void LookAtHeld(HeldLook held)
    {
        if (HeldPointer is not { } pointer)
        {
            ClearHeld(held);
            return;
        }

        var origin = held.Camera.ProjectRayOrigin(pointer);
        var direction = held.Camera.ProjectRayNormal(pointer);
        var hits = new List<PartHit>();
        var met = new List<Node3D?>();
        foreach (var mesh in MeshesOf(held.Part))
        {
            if (!mesh.IsVisibleInTree())
            {
                continue;
            }

            if (RayDistance(mesh, HeldFacesOf(mesh), origin, direction) is { } distance)
            {
                var (part, name) = CloseNameOf(mesh, held.Part);
                hits.Add(new PartHit(met.Count, distance, name));
                met.Add(part);
            }
        }

        var chosen = PartPicking.Choose(hits);
        if (chosen?.Label is not { } label || met[chosen.Id] is not { } named)
        {
            ClearHeld(held);
            return;
        }

        HoveredPart = named;
        HoveredLabel = label;
        held.Outlines.SetHighlight(named);
        _hud!.ShowLabel(label, pointer);
    }

    private void ClearHeld(HeldLook held)
    {
        if (HoveredPart is null && !_hud!.LabelVisible)
        {
            return;
        }

        HoveredPart = null;
        HoveredLabel = null;
        held.Outlines.SetHighlight(null);
        _hud!.HideLabel();
    }

    private Vector3[] HeldFacesOf(MeshInstance3D mesh)
    {
        var id = mesh.GetInstanceId();
        if (!_heldFaces.TryGetValue(id, out var faces))
        {
            faces = ScaledFaces(mesh);
            _heldFaces[id] = faces;
        }

        return faces;
    }

    /// <summary>Every mesh of <paramref name="root"/>: itself when it is one, and all below it.</summary>
    public static IEnumerable<MeshInstance3D> MeshesOf(Node3D root)
    {
        var meshes = root.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>();
        return root is MeshInstance3D own ? meshes.Prepend(own) : meshes;
    }

    // The node that names the mesh in the hand view (the mesh itself or the nearest above it with a label.close, not above the held part) and its name; nulls when it has none.
    private static (Node3D? Part, string? Name) CloseNameOf(MeshInstance3D mesh, Node3D held)
    {
        for (Node? node = mesh; node is not null; node = node == held ? null : node.GetParent())
        {
            if (node is Node3D part && ModelData.ParseLabelClose(ModelExtras.Of(node)) is { IsValid: true } named)
            {
                return (part, named.Value);
            }
        }

        return (null, null);
    }

    // The labelled node of the card being dragged, and its name.
    private (Node3D? Part, string? Label) CarriedName(Node3D carried) =>
        MeshesOf(carried).Select(NamedOf).FirstOrDefault(named => named.Part is not null && ScrewView.Containing(named.Part) is null);

    // The tool in hand decides what is outlined and named: only what it works on, and is ready for (an empty hole only when a screw can go in).
    private bool Hovers(Node3D part)
    {
        var kind = Things.KindOf(part);
        return ToolUse.Hovers(_hud!.Toolbar.State.Selected, kind, IsReady(part, kind));
    }

    private bool IsReady(Node part, ThingKind kind)
    {
        if (kind != ThingKind.ScrewHole)
        {
            return true;
        }

        var hole = ScrewView.OfHole(part);
        return hole is not null
            && ScrewdriverState.Classify(ScrewTarget.Hole, hole.State.IsOut, hole.IsDropping, _hud!.Tray.Tray.Count) == PressAction.Refit;
    }

    // The bin is a panel, not a part: with a tool that works on it, its border is drawn in the outline colour and its name shown.
    private void HoverBin(Vector2 pointer)
    {
        if (!ToolUse.Hovers(_hud!.Toolbar.State.Selected, ThingKind.Bin, ready: true))
        {
            Clear();
            return;
        }

        Unhighlight();
        HoveredPart = null;
        _outlines!.SetHighlight(null);
        HoveredLabel = BinLabel;
        _hud.Bin.Highlighted = true;
        _hud.ShowLabel(BinLabel, pointer);
    }

    // Every mesh the picker can hit: those on the turntable and those put down on the stage (the cover in the background).
    private List<MeshInstance3D> Meshes()
    {
        if (_pickableStale)
        {
            _pickable.Clear();
            _pickable.AddRange(_bench!.PickRoots.SelectMany(root => root.FindChildren("*", "MeshInstance3D", true, false)).Cast<MeshInstance3D>());
            _pickableStale = false;
        }

        return _pickable;
    }

    /// <summary>The named part the eye sees at the frame position <paramref name="at"/>, or null; its name in <paramref name="label"/>.</summary>
    public Node3D? PickAt(Vector2 at, out string? label) => PickAt(at, out label, out _);

    /// <summary>The named part the eye sees at the frame position <paramref name="at"/>, or null; its name in <paramref name="label"/> and the world point of the surface the pointer is on in <paramref name="point"/>.</summary>
    public Node3D? PickAt(Vector2 at, out string? label, out Vector3 point) => PickAt(at, out label, out point, null);

    /// <summary>As the form with a point, leaving out every part for which <paramref name="ignore"/> is true (the cables, when the surface behind them is wanted).</summary>
    public Node3D? PickAt(Vector2 at, out string? label, out Vector3 point, Func<Node3D, bool>? ignore)
    {
        label = null;
        point = Vector3.Zero;
        var origin = _camera!.ProjectRayOrigin(at);
        var direction = _camera.ProjectRayNormal(at);
        var hits = new List<PartHit>();
        var met = new List<MeshInstance3D>();
        foreach (var mesh in Meshes())
        {
            if (!mesh.IsVisibleInTree())
            {
                continue;
            }

            if (ignore is not null && NamedOf(mesh).Part is { } named && ignore(named))
            {
                continue;
            }

            var distance = RayDistance(mesh, origin, direction);
            if (distance is { } d)
            {
                hits.Add(new PartHit(met.Count, d, NamedOf(mesh).Label));
                met.Add(mesh);
            }
        }

        var chosen = PartPicking.Choose(hits);
        if (chosen is null)
        {
            return null;
        }

        label = chosen.Label;
        point = origin + (direction * (float)chosen.Distance);
        return NamedOf(met[chosen.Id]).Part;
    }

    private (Node3D? Part, string? Label) NamedOf(MeshInstance3D mesh)
    {
        var id = mesh.GetInstanceId();
        if (_named.TryGetValue(id, out var known))
        {
            return known;
        }

        // The label is on the mesh itself or on the model's root above it (the cover, a screw).
        (Node3D?, string?) found = (null, null);
        for (Node? node = mesh; node is not null && !_bench!.PickRoots.Any(root => root == node); node = node.GetParent())
        {
            var parsed = ModelData.ParseLabel(ModelExtras.Of(node));
            if (parsed.IsValid && node is Node3D part)
            {
                found = (part, parsed.Value);
                break;
            }
        }

        _named[id] = found;
        return found;
    }

    private Vector3[] FacesOf(MeshInstance3D mesh)
    {
        var id = mesh.GetInstanceId();
        if (!_faces.TryGetValue(id, out var faces))
        {
            faces = ScaledFaces(mesh);
            _faces[id] = faces;
        }

        return faces;
    }

    private double? RayDistance(MeshInstance3D mesh, Vector3 origin, Vector3 direction) => RayDistance(mesh, FacesOf(mesh), origin, direction);

    /// <summary>True when the ray from <paramref name="origin"/> along <paramref name="direction"/> meets a mesh of <paramref name="root"/> (itself or below it) that is shown. The faces are read now, not kept, for a node that comes and goes.</summary>
    public static bool RayMeets(Node3D root, Vector3 origin, Vector3 direction)
    {
        var meshes = root.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>();
        if (root is MeshInstance3D own)
        {
            meshes = meshes.Prepend(own);
        }

        return meshes.Any(mesh => mesh.IsVisibleInTree() && RayDistance(mesh, ScaledFaces(mesh), origin, direction) is not null);
    }

    private static Vector3[] ScaledFaces(MeshInstance3D mesh) => (mesh.Mesh?.GetFaces() ?? System.Array.Empty<Vector3>()).Select(f => f * Scale).ToArray();

    private static double? RayDistance(MeshInstance3D mesh, Vector3[] faces, Vector3 origin, Vector3 direction)
    {
        var inverse = mesh.GlobalTransform.AffineInverse();
        // Most meshes are nowhere near the ray: the box test (a few multiplications) spares their triangles.
        var box = mesh.GetAabb().Grow(BoxMargin);
        var local = inverse * origin;
        var along = inverse.Basis * direction;
        if (!RayBox.Hits(local, along, box))
        {
            return null;
        }

        var from = local * Scale;
        double? nearest = null;
        for (var i = 0; i + LastVertex < faces.Length; i += VerticesPerTriangle)
        {
            var hit = Geometry3D.RayIntersectsTriangle(from, along, faces[i], faces[i + 1], faces[i + LastVertex]);
            if (hit.VariantType == Variant.Type.Nil)
            {
                continue;
            }

            if (RayBox.Distance(from, along, hit.AsVector3(), Scale) is { } t)
            {
                nearest = RayBox.Nearer(nearest, t);
            }
        }

        return nearest;
    }

    /// <summary>The game's own highlight tint: the material laid over a hovered part's own meshes. Public so the picture tools can mark a part exactly as the game does.</summary>
    public static StandardMaterial3D NewTint() => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        AlbedoColor = HighlightTint,
    };

    private static bool IsCable(Node part) => Things.KindOf(part) == ThingKind.Cable;

    private void Highlight(Node3D part)
    {
        Unhighlight();
        var cable = IsCable(part);
        var material = cable ? _cableHighlight ??= CableHighlight.NewMaterial() : _tint ??= NewTint();
        _highlighted.AddRange(OwnMeshes(part).Where(mesh => !mesh.HasMeta(BoxRunShape.PickKey)));
        foreach (var mesh in _highlighted)
        {
            mesh.MaterialOverlay = material;
        }
    }

    /// <summary>
    /// The meshes that are <paramref name="part"/>'s own: itself when it is a mesh and every mesh below it, except those of a part of its own
    /// below it (a labelled node, such as the screw in a card's bracket), which is highlighted when it is hovered itself.
    /// </summary>
    public static IEnumerable<MeshInstance3D> OwnMeshes(Node3D part)
    {
        var meshes = part.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>();
        if (part is MeshInstance3D own)
        {
            meshes = meshes.Prepend(own);
        }

        return meshes.Where(mesh => !HasPartBelow(part, mesh));
    }

    // True when a labelled node lies between the mesh (inclusive) and the part (exclusive): the mesh belongs to that, not to the part.
    private static bool HasPartBelow(Node3D part, MeshInstance3D mesh)
    {
        for (Node? node = mesh; node is not null && node != part; node = node.GetParent())
        {
            if (ModelData.ParseLabel(ModelExtras.Of(node)).IsValid)
            {
                return true;
            }
        }

        return false;
    }

    private void Unhighlight()
    {
        foreach (var mesh in _highlighted)
        {
            if (IsInstanceValid(mesh))
            {
                mesh.MaterialOverlay = null;
            }
        }

        _highlighted.Clear();
    }

    private void Clear()
    {
        _hud!.Bin.Highlighted = false;
        if (HoveredPart is null && !_hud!.LabelVisible)
        {
            return;
        }

        Unhighlight();
        HoveredPart = null;
        HoveredLabel = null;
        _outlines!.SetHighlight(null);
        _hud!.HideLabel();
    }
}

/// <summary>The part held in the hand view and what it is drawn with: the camera that looks at it and the outlines drawn for that camera.</summary>
public sealed record HeldLook(Node3D Part, Camera3D Camera, Outlines Outlines);
