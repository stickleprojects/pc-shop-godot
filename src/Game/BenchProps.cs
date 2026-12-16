using Godot;
using PcShop.Core;

namespace PcShop.Game;

/// <summary>
/// What the first job adds to the bench (R2): the VGA card in the slot with its bracket screw, the monitor beside the case,
/// the card that rests on the bench when it is bought, and the parts box. Each is a model put at a named point in the case or the bench.
/// </summary>
public static class BenchProps
{
    /// <summary>The group the bracket screw is in: apart from the case's own screws, which the cover's count and the tray follow.</summary>
    public const string BracketScrewGroup = "bracket_screws";

    private const string CardPath = "res://assets/models/vga_card.glb";
    private const string MonitorPath = "res://assets/models/monitor.glb";
    private const string ScrewPath = "res://assets/models/screw_m3.glb";
    private const string SlotPoint = "slot.isa.1";
    private const string BracketScrewPoint = "screw.bracket";
    private const string MonitorPlace = "place.monitor";
    private const string LooseCardPlace = "place.loose_card";
    private const string PowerCablePlace = "place.power_cable";
    private const string PowerCablePath = "res://assets/models/power_cable.glb";
    private const string PartsBoxPlace = "place.parts_box";
    private const string PartsBoxPath = "res://assets/models/parts_box.glb";

    /// <summary>
    /// Puts a card model in the case's ISA slot, with a screw model in its bracket screw's place; returns the card and the screw.
    /// The screw's node is named like a case screw's (<c>Screw</c>), which is how its empty hole finds it.
    /// </summary>
    public static (Node3D Card, Node3D Screw) FitCard(Node3D caseBody)
    {
        var slot = Point(caseBody, SlotPoint);
        var card = NewCard("SlotCard");
        slot.AddChild(card);
        var screw = GD.Load<PackedScene>(ScrewPath).Instantiate<Node3D>();
        screw.Name = "Screw";
        screw.AddToGroup(BracketScrewGroup);
        Point(card, BracketScrewPoint).AddChild(screw);
        return (card, screw);
    }

    /// <summary>The bench's named point where a card stands in the slot, in the world.</summary>
    public static Node3D SlotPointOf(Node3D caseBody) => Point(caseBody, SlotPoint);

    /// <summary>Puts a card model on <paramref name="stage"/>, hidden until a card is carried: the card the player has lifted and moves about.</summary>
    public static Node3D PlaceCarriedCard(Node3D stage)
    {
        var card = NewCard("CarriedCard");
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

    /// <summary>Puts the mains cable model on <paramref name="stage"/> at the bench's cable place: a loose, look-only prop, hidden until the job is accepted.</summary>
    public static Node3D PlacePowerCable(Node3D benchModel, Node3D stage)
    {
        var cable = GD.Load<PackedScene>(PowerCablePath).Instantiate<Node3D>();
        cable.Name = "PowerCable";
        stage.AddChild(cable);
        cable.GlobalTransform = Point(benchModel, PowerCablePlace).GlobalTransform;
        return cable;
    }

    /// <summary>Puts a card model on <paramref name="stage"/> at the bench's rest place, hidden until a card rests there.</summary>
    public static Node3D PlaceRestCard(Node3D benchModel, Node3D stage)
    {
        var card = NewCard("RestCard");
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

    /// <summary>A card model, in the <see cref="Things.CardGroup"/> group, not yet put anywhere.</summary>
    public static Node3D NewCard(string name)
    {
        var card = GD.Load<PackedScene>(CardPath).Instantiate<Node3D>();
        card.Name = name;
        card.AddToGroup(Things.CardGroup);
        return card;
    }

    // A named point in a model: Godot has no dots in node names, so the point is found under its Godot name.
    private static Node3D Point(Node root, string name) =>
        root.FindChild(ModelNames.ToGodotName(name), true, false) as Node3D
        ?? throw new System.InvalidOperationException($"the model '{root.Name}' has no point '{name}'");
}
