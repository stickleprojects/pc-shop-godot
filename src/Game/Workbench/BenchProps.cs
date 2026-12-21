using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Core.Parts;
using PcShop.Game.Chassis;

namespace PcShop.Game.Workbench;

/// <summary>
/// What the first job adds to the bench (R2): the cards in their slots with their bracket screws, the monitor beside the case,
/// the card that rests on the bench when it is bought, and the parts box. Each is a model put at a named point in the case or the bench.
/// </summary>
public static class BenchProps
{
    /// <summary>The group the bracket screw is in: apart from the case's own screws, which the cover's count and the tray follow.</summary>
    public const string BracketScrewGroup = "bracket_screws";

    private const string MonitorPath = "res://assets/props/monitor/model.glb";
    private const string ScrewPath = "res://assets/props/screw/model.glb";
    private const string BracketScrewPoint = "screw.bracket";
    private const string MonitorPlace = "place.monitor";
    private const string LooseCardPlace = "place.loose_card";
    private const string PowerCablePlace = "place.power_cable";
    private const string PowerCablePath = "res://assets/props/power-cable/model.glb";
    private const string PluggedCablePath = "res://assets/props/power-cable/plugged.glb";
    private const string MainsPoint = "point.mains";
    private const string PartsBoxPlace = "place.parts_box";
    private const string PartsBoxPath = "res://assets/props/parts-box/model.glb";

    /// <summary>True when the model of <paramref name="card"/> has the point <c>screw.bracket</c>, so that its bracket screw can be drawn and turned.</summary>
    public static bool HasBracketScrew(Node3D card) => card.FindChild(ModelNames.ToGodotName(BracketScrewPoint), true, false) is Node3D;

    /// <summary>
    /// Puts a screw model in the place of the bracket screw of <paramref name="card"/>, a card the assembly fitted in the motherboard's slot; returns the screw, or null
    /// when the card's model has no <c>screw.bracket</c> point (there is then no screw to draw). The screw's node is named like a case screw's (<c>Screw</c>), which is how
    /// its empty hole finds it.
    /// </summary>
    public static Node3D? FitBracketScrew(Node3D card)
    {
        card.Name = "SlotCard";
        card.AddToGroup(Things.CardGroup);
        if (!HasBracketScrew(card))
        {
            return null;
        }

        var screw = GD.Load<PackedScene>(ScrewPath).Instantiate<Node3D>();
        screw.Name = "Screw";
        screw.AddToGroup(BracketScrewGroup);
        Point(card, BracketScrewPoint).AddChild(screw);
        return screw;
    }

    /// <summary>
    /// Puts a screw model at each point of <paramref name="part"/>'s model named like <paramref name="prefix"/> (<c>screw.fix.</c>, <c>screw.disk.</c>), in the order of their names, and returns the screws:
    /// the screws that hold a cage, a drive or the disk in the cage (change 0036). Each is named like a case screw's (<c>Screw</c>) and is in the bracket screws' group.
    /// </summary>
    public static List<Node3D> FitFixingScrews(Node3D part, string prefix)
    {
        var scene = GD.Load<PackedScene>(ScrewPath);
        var points = part.FindChildren(ModelNames.ToGodotName(prefix) + "*", "Node3D", true, false).OfType<Node3D>().OrderBy(point => point.Name.ToString(), System.StringComparer.Ordinal);
        var screws = new List<Node3D>();
        foreach (var point in points)
        {
            var screw = scene.Instantiate<Node3D>();
            screw.Name = "Screw";
            screw.AddToGroup(BracketScrewGroup);
            point.AddChild(screw);
            screws.Add(screw);
        }

        return screws;
    }

    /// <summary>Puts a model of <paramref name="cardPart"/> on <paramref name="stage"/>, hidden until a part of that model is carried: the part the player has lifted and moves about. A cage is drawn with <paramref name="inside"/> in it.</summary>
    public static Node3D PlaceCarriedCard(Node3D stage, Part cardPart, Part? inside = null, IReadOnlyList<StayingPart>? staying = null)
    {
        var card = NewCard(cardPart, $"CarriedCard_{cardPart.Id.Replace(PartId.Separator, '_')}", inside, staying);
        stage.AddChild(card);
        card.Visible = false;
        return card;
    }

    /// <summary>Puts the monitor model on <paramref name="stage"/> at the bench's monitor place.</summary>
    public static Node3D PlaceMonitor(Node3D benchModel, Node3D stage)
    {
        var monitor = GD.Load<PackedScene>(MonitorPath).Instantiate<Node3D>();
        monitor.Name = "Monitor";
        stage.AddChild(monitor);
        monitor.GlobalTransform = Point(benchModel, MonitorPlace).GlobalTransform;
        return monitor;
    }

    /// <summary>Puts the coiled mains cable model on <paramref name="stage"/> at the bench's cable place.</summary>
    public static Node3D PlacePowerCable(Node3D benchModel, Node3D stage)
    {
        var cable = GD.Load<PackedScene>(PowerCablePath).Instantiate<Node3D>();
        cable.Name = "PowerCable";
        stage.AddChild(cable);
        cable.GlobalTransform = Point(benchModel, PowerCablePlace).GlobalTransform;
        return cable;
    }

    /// <summary>
    /// Puts the mains cable's plugged model on <paramref name="turntable"/> where the power supply under <paramref name="caseBody"/> has its mains point, so it turns with the case.
    /// It hangs from the turntable, not the supply, so that the supply's own meshes stay the supply's.
    /// </summary>
    public static Node3D PlacePluggedCable(Node3D caseBody, Node3D turntable)
    {
        var cable = GD.Load<PackedScene>(PluggedCablePath).Instantiate<Node3D>();
        cable.Name = "PluggedCable";
        turntable.AddChild(cable);
        cable.GlobalTransform = Point(caseBody, MainsPoint).GlobalTransform;
        return cable;
    }

    /// <summary>Puts a card model on <paramref name="stage"/> at the bench's rest place, hidden until a card rests there.</summary>
    public static Node3D PlaceRestCard(Node3D benchModel, Node3D stage, Part cardPart)
    {
        var card = NewCard(cardPart, "RestCard");
        stage.AddChild(card);
        card.GlobalTransform = Point(benchModel, LooseCardPlace).GlobalTransform;
        card.Visible = false;
        return card;
    }

    /// <summary>Puts the parts box model on <paramref name="stage"/> at the bench's parts box place, in the <see cref="Things.PartsBoxGroup"/> group.</summary>
    public static Node3D PlacePartsBox(Node3D benchModel, Node3D stage)
    {
        var box = GD.Load<PackedScene>(PartsBoxPath).Instantiate<Node3D>();
        box.Name = "PartsBox";
        box.AddToGroup(Things.PartsBoxGroup);
        stage.AddChild(box);
        box.GlobalTransform = Point(benchModel, PartsBoxPlace).GlobalTransform;
        return box;
    }

    /// <summary>A part that stays on the part it is fitted to when that comes out (the processor and the memory on the board, the fan on the supply): its model and the point of the holder's model it stands at.</summary>
    /// <param name="Slot">The point of the holder's model.</param>
    /// <param name="Part">The part.</param>
    public sealed record StayingPart(string Slot, Part Part);

    /// <summary>A card model (the graphics card part's own, with the part's name for hover), in the <see cref="Things.CardGroup"/> group, not yet put anywhere. The parts that stay on it are drawn on it as they are in the machine.</summary>
    public static Node3D NewCard(Part cardPart, string name, Part? inside = null, IReadOnlyList<StayingPart>? staying = null)
    {
        var card = MachineAssembly.NewModel(cardPart);
        card.Name = name;
        card.AddToGroup(Things.CardGroup);
        if (inside is not null && cardPart.Slots.Count > 0)
        {
            // a cage is drawn with a disk in its slot; whether the cage in hand or in the box holds one decides whether it shows (PartLook.ShowHeld)
            var held = MachineAssembly.NewModel(inside);
            held.Name = HeldName;
            Point(card, cardPart.Slots[0].Point).AddChild(held);
        }

        foreach (var stays in staying ?? [])
        {
            var model = MachineAssembly.NewModel(stays.Part);
            model.Name = stays.Part.Id.Replace(PartId.Separator, '_');
            Point(card, stays.Slot).AddChild(model);
        }

        return card;
    }

    /// <summary>The name of the model of the disk drawn in a loose cage.</summary>
    public const string HeldName = "HeldDisk";

    // A named point in a model: Godot has no dots in node names, so the point is found under its Godot name.
    private static Node3D Point(Node root, string name) =>
        root.FindChild(ModelNames.ToGodotName(name), true, false) as Node3D
        ?? throw new System.InvalidOperationException($"the model '{root.Name}' has no point '{name}'");
}
