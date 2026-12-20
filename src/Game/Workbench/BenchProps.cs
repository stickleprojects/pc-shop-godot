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

    /// <summary>Puts a model of <paramref name="cardPart"/> on <paramref name="stage"/>, hidden until a card of that model is carried: the card the player has lifted and moves about.</summary>
    public static Node3D PlaceCarriedCard(Node3D stage, Part cardPart)
    {
        var card = NewCard(cardPart, $"CarriedCard_{cardPart.Id.Replace(PartId.Separator, '_')}");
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

    /// <summary>A card model (the graphics card part's own, with the part's name for hover), in the <see cref="Things.CardGroup"/> group, not yet put anywhere.</summary>
    public static Node3D NewCard(Part cardPart, string name)
    {
        var card = MachineAssembly.NewModel(cardPart);
        card.Name = name;
        card.AddToGroup(Things.CardGroup);
        return card;
    }

    // A named point in a model: Godot has no dots in node names, so the point is found under its Godot name.
    private static Node3D Point(Node root, string name) =>
        root.FindChild(ModelNames.ToGodotName(name), true, false) as Node3D
        ?? throw new System.InvalidOperationException($"the model '{root.Name}' has no point '{name}'");
}
