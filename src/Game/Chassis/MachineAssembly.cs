using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Core.Cables;
using PcShop.Core.Boot;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Game.Jobs;
using PcShop.Game.Parts;
using PcShop.Domain.Chassis;
using ChassisPlace = PcShop.Core.Chassis.Place;

namespace PcShop.Game.Chassis;

/// <summary>A card, drive or cage the job fits in a place of the machine: where it is, which model it is drawn from and its node.</summary>
/// <param name="Place">The place it is fitted in (a connector of the motherboard, a bay of the case, or a slot of the cage).</param>
/// <param name="ModelId">The id of the part's model (<c>base/drive-controller/dc16</c>).</param>
/// <param name="Node">The part's model node, standing at the place's point.</param>
public sealed record SeatedCard(ChassisPlace Place, string ModelId, Node3D Node)
{
    /// <summary>The name of the slot point the part stands at (<c>slot.isa.3</c>).</summary>
    public string Connector => Place.Point;
}

/// <summary>
/// The machine as the job builds it: the case on the turntable, its cover on it, and every part the job names in the slot it is fitted to, each model loaded from its own
/// part's folder and standing at its slot point, with the slot point's own transform. Core decides what fits where (<see cref="SlotFit"/>) and whether a model has the slots its
/// data says (<see cref="SlotPoints"/>); this class only asks and places. It holds nothing about a part in a static field: each time the main scene starts, it builds the machine
/// again from what the data says, and everything else (the bench, its props, the frame-rate bench) asks the assembly for the case, the cover, the card and its slot.
/// </summary>
public sealed class MachineAssembly
{
    /// <summary>The model file in a part's folder.</summary>
    public const string ModelFile = "model.glb";

    /// <summary>The cover's model file, in the case's folder.</summary>
    public const string CoverFile = "cover.glb";

    private MachineAssembly(Node3D caseModel, Node3D cover, IReadOnlyList<Node3D> parts, Node3D card, IReadOnlyList<SeatedCard> cards, IReadOnlyList<(ChassisPlace Place, Node3D Point)> caseSlots, IReadOnlyList<SeatedCard> drives, IReadOnlyList<SeatedCard> fixedParts, SeatedCard onDesk, IReadOnlyDictionary<string, Node3D> isaPoints)
    {
        IsaPoints = isaPoints;
        CaseModel = caseModel;
        Cover = cover;
        Parts = parts;
        Card = card;
        Cards = cards;
        CaseSlots = caseSlots;
        Drives = drives;
        FixedParts = fixedParts;
        OnDesk = onDesk;
    }

    /// <summary>The case model's scene root, which stands on the turntable.</summary>
    public Node3D CaseModel { get; }

    /// <summary>The case's own node (the Blender root of its model), which carries its extras and the parts' slot points.</summary>
    public Node3D CaseBody => BodyOf(CaseModel);

    /// <summary>The cover, on the case's body: its own model from the case's folder.</summary>
    public Node3D Cover { get; }

    /// <summary>The parts the job names, each in its slot, each before the parts in its own slots, in the job's order (the case is not among them).</summary>
    public IReadOnlyList<Node3D> Parts { get; }

    /// <summary>The graphics card fitted in the machine, in the motherboard's slot.</summary>
    public Node3D Card { get; }

    /// <summary>Every card the job fits in the motherboard (the graphics card and the drive controller card), each with its connector and model.</summary>
    public IReadOnlyList<SeatedCard> Cards { get; }

    /// <summary>The drive cage and the drives the job fits (the cage in its bay, the disk in the cage's slot, the floppy drive in its bay), each with its place and model.</summary>
    public IReadOnlyList<SeatedCard> Drives { get; }

    /// <summary>The power supply and the motherboard the job fits, each with its place and model: the parts the screwdriver takes out of the case itself, with four and six screws (change 0036).</summary>
    public IReadOnlyList<SeatedCard> FixedParts { get; }

    /// <summary>The motherboard's ISA connectors, by name (<c>slot.isa.2</c>), each with its point in the board's model: where a card of the bin can be drawn, whichever connector it is let go in.</summary>
    public IReadOnlyDictionary<string, Node3D> IsaPoints { get; }

    /// <summary>The case on the desk: its place is the desk, its node is the whole case model, which hides when the case is lifted off and shows again when it goes back.</summary>
    public SeatedCard OnDesk { get; }

    /// <summary>The case's own slots (the motherboard's, the supply's, the drive bays) and the sockets of the parts fitted in it (memory, processor, fan), each as a place with its point.</summary>
    public IReadOnlyList<(ChassisPlace Place, Node3D Point)> CaseSlots { get; }

    /// <summary>The slot point the card stands at.</summary>
    public Node3D CardSlot => (Node3D)Card.GetParent();

    /// <summary>The path of a part's model.</summary>
    public static string ModelPath(string partId) => $"{ShopLoader.FolderOf(partId)}/{ModelFile}";

    /// <summary>The path of a case's cover model.</summary>
    public static string CoverPath(string caseId) => $"{ShopLoader.FolderOf(caseId)}/{CoverFile}";

    /// <summary>The model's own node under its scene root: the first one the model has (the Blender root, which carries the extras and holds the points).</summary>
    public static Node3D BodyOf(Node3D model) =>
        model.GetChildren().OfType<Node3D>().FirstOrDefault() ?? throw new InvalidOperationException($"the model '{model.Name}' has no node of its own");

    /// <summary>
    /// Builds the machine on <paramref name="turntable"/>: the case, its cover, and every part of the job in its slot, and the parts in each part's own slots, the same way at
    /// every depth. Throws, naming the part and the slot, when a model lacks a slot its data lists or has a slot point its data does not list, when a part does not fit its
    /// slot, or when a model is missing: the game cannot start without them.
    /// </summary>
    /// <param name="turntable">The node that turns the case.</param>
    /// <param name="data">The job's data, which names the parts and their slots.</param>
    public static MachineAssembly Place(Node3D turntable, ShopData data)
    {
        ArgumentNullException.ThrowIfNull(turntable);
        ArgumentNullException.ThrowIfNull(data);
        // The model of a machine may have no motherboard or card (a bare chassis loads and works in Core); this bench scene is drawn around the one card on its connector,
        // so it cannot show such a job yet, and says so here, before anything is placed.
        var cardPart = data.Parts.CardPart ?? throw new InvalidOperationException($"{data.Parts.Build.Part.Id}: the bench shows a machine with a graphics card, and the job's machine has none");
        var casePart = data.Parts.Build.Part;
        var caseModel = Instantiate(casePart);
        caseModel.Name = "Case";
        try
        {
            Require(SlotProblem(casePart, caseModel));
        }
        catch (InvalidOperationException)
        {
            caseModel.Free();
            throw;
        }

        turntable.AddChild(caseModel);
        var placed = new List<Node3D>();
        var seated = new List<SeatedCard>();
        var drives = new List<SeatedCard>();
        var fixedParts = new List<SeatedCard>();
        var isaPoints = new Dictionary<string, Node3D>(StringComparer.Ordinal);
        var caseTakes = casePart.Slots.ToDictionary(slot => slot.Point, slot => slot.Takes);
        var casePoints = PointsOf(caseModel);
        var caseSlots = casePart.Slots.Select(slot => (new ChassisPlace(slot.Takes, slot.Point), casePoints[ModelNames.ToGodotName(slot.Point)])).ToList();
        Fit(caseModel, caseTakes, data.Parts.Build.Parts, placed, seated, drives, fixedParts, isaPoints, caseSlots, null);
        var cover = Load(CoverPath(casePart.Id), casePart.Id);
        cover.Name = "Cover";
        BodyOf(caseModel).AddChild(cover);
        var cardPath = ModelPath(cardPart.Id);
        return new MachineAssembly(caseModel, cover, placed, placed.Single(node => node.SceneFilePath == cardPath), seated, caseSlots, drives, fixedParts, new SeatedCard(PcShop.Core.Chassis.Chassis.DeskPlace, casePart.Id, caseModel), isaPoints);
    }

    /// <summary>
    /// A model of <paramref name="part"/>, not yet put anywhere, carrying the part's own name as its hover name (<see cref="HoverName"/>): the loose card, the carried one and the ones
    /// in the parts box are made like this. Throws, naming the part, when the part has no model or its model cannot carry the name.
    /// </summary>
    /// <param name="part">The part.</param>
    public static Node3D NewModel(Part part)
    {
        ArgumentNullException.ThrowIfNull(part);
        var model = Load(ModelPath(part.Id), part.Id);
        try
        {
            var body = BodyOf(model);
            var name = HoverName.For(part, ModelData.ParseLabel(ModelExtras.Of(body)).IsValid);
            if (!name.IsValid)
            {
                throw new InvalidOperationException(name.Error);
            }

            if (name.Value is { } text)
            {
                ModelExtras.SetLabel(body, text);
            }
        }
        catch (InvalidOperationException)
        {
            model.Free();
            throw;
        }

        return model;
    }

    // The one place a part is put in a slot: asks SlotFit whether the slot takes it, loads its model, checks the model against the part's data and stands it at
    // the slot's point; then does the same for the parts in the part's own slots, with the part's node as the owner.
    private static void Fit(Node3D owner, Dictionary<string, string> takes, IEnumerable<FittedPart> parts, List<Node3D> placed, List<SeatedCard> seated, List<SeatedCard> drives, List<SeatedCard> fixedParts, Dictionary<string, Node3D> isaPoints, List<(ChassisPlace Place, Node3D Point)> slots, string? holder)
    {
        // the owner's own points, taken before any part hangs under it: a part's model can have a point named like one of the owner's, and a search made later would find that one first
        var points = PointsOf(owner);
        foreach (var (slot, kind) in takes)
        {
            if (kind == Motherboard.IsaTakes && points.TryGetValue(ModelNames.ToGodotName(slot), out var connector))
            {
                isaPoints[slot] = connector;
            }
            else if (holder is not null && points.TryGetValue(ModelNames.ToGodotName(slot), out var socket))
            {
                // a socket of a fitted part (the board's memory, processor, the supply's fan): a part let go near it is refused, with the reason
                slots.Add((new ChassisPlace(kind, slot, holder), socket));
            }
        }

        foreach (var fitted in parts)
        {
            var part = fitted.Part;
            Require(Refusal(takes, fitted));
            var node = Instantiate(part);
            node.Name = part.Id.Replace(PartId.Separator, '_');
            Require(SlotProblem(part, node));
            var point = points.GetValueOrDefault(ModelNames.ToGodotName(fitted.Slot))
                ?? throw new InvalidOperationException($"{part.Id}: the model it goes in has no point '{fitted.Slot}'");
            point.AddChild(node);
            placed.Add(node);
            if (takes[fitted.Slot] == Motherboard.IsaTakes)
            {
                seated.Add(new SeatedCard(new ChassisPlace(Motherboard.IsaTakes, fitted.Slot), part.Id, node));
            }
            else if (part.Kind is HardDisk.KindId or FloppyDrive.KindId or DriveCage.KindId)
            {
                drives.Add(new SeatedCard(new ChassisPlace(takes[fitted.Slot], fitted.Slot, holder), part.Id, node));
            }

            else if (holder is null && part.Kind is PowerSupply.KindId or PartKinds.MotherboardKindId)
            {
                fixedParts.Add(new SeatedCard(new ChassisPlace(takes[fitted.Slot], fitted.Slot), part.Id, node));
            }

            Fit(node, part.Slots.ToDictionary(slot => slot.Point, slot => slot.Takes), fitted.Parts, placed, seated, drives, fixedParts, isaPoints, slots, fitted.Slot);
        }
    }

    // The named points in a model, by name: the empties, which are plain Node3D nodes (a mesh is never a point).
    private static Dictionary<string, Node3D> PointsOf(Node owner) =>
        owner.FindChildren("*", string.Empty, true, false).OfType<Node3D>().Where(node => node is not VisualInstance3D).GroupBy(node => node.Name.ToString()).ToDictionary(group => group.Key, group => group.First());

    // Why the part does not go in its slot, or null when it does: the owner has no such slot, or the slot does not take it.
    private static string? Refusal(Dictionary<string, string> takes, FittedPart fitted)
    {
        if (!takes.TryGetValue(fitted.Slot, out var kind))
        {
            return $"{fitted.Part.Id}: there is no slot '{fitted.Slot}' to put it in";
        }

        return SlotFit.Refusal(kind, fitted.Part) is { } refusal ? $"{fitted.Part.Id}: {refusal}" : null;
    }

    // The part's model, loaded from its folder, with the part's name as its hover name; an id with no model is an error that names the part.
    private static Node3D Instantiate(Part part) => NewModel(part);

    private static Node3D Load(string path, string partId)
    {
        var scene = ResourceLoader.Exists(path) ? GD.Load<PackedScene>(path) : null;
        return scene?.Instantiate<Node3D>() ?? throw new InvalidOperationException($"{partId}: there is no model at '{path}'");
    }

    /// <summary>
    /// The first mismatch between <paramref name="part"/>'s slots and the slot points in its loaded <paramref name="model"/>, checked both ways, as an error that names the
    /// part and the slot; null when they agree. Every part goes through it, the case included.
    /// </summary>
    /// <param name="part">The part, whose data lists its slots.</param>
    /// <param name="model">Its loaded model.</param>
    public static string? SlotProblem(Part part, Node model)
    {
        ArgumentNullException.ThrowIfNull(part);
        ArgumentNullException.ThrowIfNull(model);
        var slots = part.Slots.Select(slot => slot.Point).ToList();
        var points = PointNames(model).ToList();
        var connectors = part.Connectors.Select(connector => connector.Point).ToList();
        return SlotPoints.MissingFromModel(part.Id, slots, points) ?? SlotPoints.MissingFromData(part.Id, slots, points)
            ?? ConnectorPoints.MissingFromModel(part.Id, connectors, points) ?? ConnectorPoints.MissingFromData(part.Id, connectors, points);
    }

    // The names of the named points under a model: the empties, which come into Godot as plain Node3D nodes. A mesh is never a point, even one whose name
    // starts like a slot's, such as the case's slot covers (slot_covers).
    private static IEnumerable<string> PointNames(Node root) =>
        root.FindChildren("*", string.Empty, true, false).OfType<Node3D>().Where(node => node is not VisualInstance3D).Select(node => node.Name.ToString());

    private static void Require(string? problem)
    {
        if (problem is not null)
        {
            throw new InvalidOperationException(problem);
        }
    }
}
