using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Controller;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Game.Chassis;
using PcShop.Game.Display;
using PcShop.Game.Workbench;
using PcShop.Domain.Chassis;
using PcShop.Domain.Parts;

namespace PcShop.Game.Parts;

/// <summary>
/// The cards on the bench (R6, R8): those in their slots (the graphics card and the drive controller card), the one resting on the bench, those lying in the parts box, and the one the player has lifted. A left-drag
/// up past <see cref="CardLift.Threshold"/> pixels on a card lifts it; it then follows the pointer on the slot's plane, and letting go
/// over the bin panel bins it, over a slot fits it there (a slot that does not take it, such as a drive bay, refuses with the reason), over the parts box puts it in the box, and anywhere else puts a card from a slot or the box in the box and a card from the rest place back on it. Every action goes through
/// <see cref="PartCarry"/> and the machine's guards first; a refusal goes to the message line and the card stays in the hand, following the pointer until the next click lets it go again.
/// The dead card shows its scorch patch and the working card does not (the card's own state decides). A card let go in any ISA connector is drawn there: the model for a connector
/// the job did not fit a card in is made the first time a card stands in it (change 0036, R17).
/// </summary>
public partial class CardView : Node
{
    /// <summary>The name of the burnt patch's node in the card model.</summary>
    public const string ScorchName = "scorch";

    private PartPicker? _picker;
    private CameraRig? _camera;
    private Hud? _hud;
    private Shop? _shop;
    private IReadOnlyList<SeatedCard> _cards = [];
    private readonly List<SeatedCard> _extra = new();
    private IReadOnlyDictionary<string, Node3D> _isaPoints = new Dictionary<string, Node3D>();
    private Func<string, Node3D?> _newCard = _ => null;
    private IReadOnlyList<(Place Place, Node3D Point)> _caseSlots = [];
    private IReadOnlyDictionary<string, Node3D> _carried = new Dictionary<string, Node3D>();
    private Node3D? _restCard;
    private readonly Dictionary<Node3D, Basis> _restBases = new();
    private PartsBoxView? _box;
    private Node3D? _carriedCard;
    private SeatedCard? _fromCard;
    private bool _large;
    private int _fromIndex;
    private CarryOrigin _origin;
    private float _pressY;
    private Vector3 _carriedAt;
    private PressState _state;

    private enum PressState
    {
        Idle,
        Pressed,
        Carrying,
        Refused,
    }

    /// <summary>Raised with the connector and the new model of a card made for a connector the job had no such card in, before the picker learns it (the bench gives it a bracket screw to draw).</summary>
    public event Action<string, Node3D>? CardModelMade;

    /// <summary>Raised with the box's model of a card that was pulled out of its slot and has landed in the parts box (0018: the hand view picks it up).</summary>
    public event Action<Node3D>? PulledOut;

    /// <summary>How the player turned each part in the hand view (R8): the model of a part in its slot shows its kept turn. Null shows every part as drawn.</summary>
    public PartTurns? Turns { get; set; }

    /// <summary>The card being carried.</summary>
    public PartCarry Carry { get; private set; } = null!;

    /// <summary>The model that is drawn for the part in the hand, or null when none is drawn for its model.</summary>
    public Node3D? CarriedModelOf(IPart part) => _carried.GetValueOrDefault(part.ModelId);

    /// <summary>The scorch patch of the card on <paramref name="card"/>'s model, or null when the model has none.</summary>
    public static Node3D? ScorchOf(Node3D card) => card.FindChild(ScorchName, true, false) as Node3D;

    /// <summary>Gives the view what it works with (the main scene does this when it is ready).</summary>
    /// <param name="cards">The cards in their slots: each stands at the case's named slot point, which is also the plane a carried card follows.</param>
    /// <param name="caseSlots">The case's own slots (drive bays and the rest), where a card let go is refused, with the reason.</param>
    /// <param name="carried">The model of a carried card, for each model of card there is.</param>
    /// <param name="isaPoints">The board's ISA connectors, each with its point: a card let go in any of them is drawn there.</param>
    /// <param name="newCard">Makes a model of the card with the given model id, not yet put anywhere, or null when there is none.</param>
    public void Setup(Shop shop, IReadOnlyList<SeatedCard> cards, IReadOnlyList<(Place Place, Node3D Point)> caseSlots, Node3D restCard, PartsBoxView box, IReadOnlyDictionary<string, Node3D> carried, PartPicker picker, CameraRig camera, Hud hud, IReadOnlyDictionary<string, Node3D> isaPoints, Func<string, Node3D?> newCard)
    {
        _isaPoints = isaPoints;
        _newCard = newCard;
        _shop = shop;
        _cards = cards;
        _caseSlots = caseSlots;
        _restCard = restCard;
        _box = box;
        _carried = carried;
        _picker = picker;
        _camera = camera;
        _hud = hud;
        Carry = new PartCarry(shop);
        shop.Machine.Changed += Refresh;
        shop.RestPlace.Changed += Refresh;
        Carry.Changed += Refresh;
        Refresh();
    }

    /// <summary>Shows each card where the shop's state says: in its slot, on the rest place, in the carry (those in the box are the box view's); each with or without its scorch.</summary>
    public void Refresh()
    {
        var chassis = _shop!.Machine.Chassis;
        MakeModelsForCards(chassis);
        foreach (var card in AllCards)
        {
            var seated = chassis.PartAt(card.Place) is { } there && there.ModelId == card.ModelId ? there : null;
            Show(card.Node, seated);
            if (card.Place != PcShop.Core.Chassis.Chassis.DeskPlace)
            {
                Turned(card.Node, seated);
            }
        }

        Show(_restCard!, _shop.RestPlace.Card);
        foreach (var (modelId, node) in _carried)
        {
            Show(node, Carry.Carried is { } carried && carried.ModelId == modelId ? carried : null);
        }
    }

    // Every part a place of the chassis can hold, drawn: the ones the job fitted and the models made for a card in a connector the job had none in.
    private IEnumerable<SeatedCard> AllCards => _extra.Count == 0 ? _cards : _cards.Concat(_extra);

    // A card in a connector that has no model of its card yet gets one, made once and kept: standing at the connector's point, shown while the card is there.
    private void MakeModelsForCards(PcShop.Core.Chassis.Chassis chassis)
    {
        if (chassis.Motherboard is not { } board)
        {
            return;
        }

        foreach (var (connector, point) in _isaPoints)
        {
            if (board.CardIn(connector) is not { } card || AllCards.Any(seated => seated.Place.Point == connector && seated.ModelId == card.ModelId))
            {
                continue;
            }

            var node = _newCard(card.ModelId) ?? throw new InvalidOperationException($"there is no model to draw the card '{card.ModelId}' in '{connector}'");
            node.Visible = false;
            point.AddChild(node);
            CardModelMade?.Invoke(connector, node);
            _picker?.Learn(node);
            _extra.Add(new SeatedCard(PcShop.Core.Chassis.Chassis.IsaPlace(connector), card.ModelId, node));
        }
    }

    // The part in its slot is drawn with the turn the player gave it in the hand view, on top of the way its model is drawn (R8); one never turned stays as drawn.
    private void Turned(Node3D node, IPart? part)
    {
        if (!_restBases.TryGetValue(node, out var rest))
        {
            rest = node.Basis;
            _restBases[node] = rest;
        }

        node.Basis = part is not null && Turns?.Of(part.Unit) is { } turn ? turn * rest : rest;
    }

    private static void Show(Node3D node, IPart? part)
    {
        node.Visible = part is not null;
        // only a card has a scorch of its own: the board's model holds the cards' (a search below it finds theirs)
        if (part is IIsaCard card && ScorchOf(node) is { } scorch)
        {
            scorch.Visible = card.LooksBurnt;
        }

        if (part is not null)
        {
            PartLook.ShowHeld(node, part);
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (_picker is null || _hud is null)
        {
            return;
        }

        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
                if (button.Pressed)
                {
                    OnPress(button.Position);
                }
                else
                {
                    OnRelease(button.Position);
                }

                break;
            case InputEventMouseMotion motion when _state != PressState.Idle:
                // a pull on a large part is still the view's turn until it has lifted it
                if (OnMotion(motion.Position))
                {
                    GetViewport().SetInputAsHandled();
                }

                break;
        }
    }

    private void OnPress(Vector2 at)
    {
        // a part whose drop was refused is still in the hand, following the pointer: the next click drops it again
        if (_state == PressState.Carrying && Carry.Carried is not null)
        {
            GetViewport().SetInputAsHandled();
            return;
        }

        _state = PressState.Idle;
        if (GetTree().Paused || GetViewport().GuiGetHoveredControl() is not null || _picker!.PickAt(at, out _) is not { } part)
        {
            return;
        }

        // a screw or its hole is the screwdriver's, never a card to lift
        if (ScrewView.Containing(part) is not null || ScrewView.OfHole(part) is not null)
        {
            return;
        }

        _large = false;

        var inBox = _box!.IndexOf(part);
        // a cage holds its disk's model as a child of its own: the part clicked is the innermost one that holds the picked node
        var onPart = AllCards.Where(card => IsOn(card.Node, part)).ToList();
        _fromCard = onPart.FirstOrDefault(card => !onPart.Any(other => other != card && card.Node.IsAncestorOf(other.Node)));
        if (_fromCard is not null)
        {
            _origin = CarryOrigin.Slot;
            // the case and the board fill the view: only plain case or board (no cover, screw, switch or card) is lifted by, and the press is left to the view's turn until the pull is clear
            _large = _fromCard.Place == PcShop.Core.Chassis.Chassis.DeskPlace || _fromCard.Place == PcShop.Core.Chassis.Chassis.BoardPlace;
            if (_large && Things.KindOf(part) != ThingKind.Dressing)
            {
                return;
            }
        }
        else if (IsOn(_restCard!, part))
        {
            _origin = CarryOrigin.Rest;
        }
        else if (inBox >= 0)
        {
            _origin = CarryOrigin.Box;
            _fromIndex = inBox;
        }
        else
        {
            return;
        }

        // with a tool in hand a card is not moved: the message says so, unless the screwdriver has already said why it cannot reach the card
        var tool = _hud!.Toolbar.State.Selected;
        if (!ToolUse.Acts(tool, ThingKind.Card))
        {
            if (!_large && CardGuard.GuardPress(_origin, tool, _shop!.Machine.Chassis) is { } refusal)
            {
                _hud.Message.ShowRefusal(refusal);
            }

            return;
        }

        _state = PressState.Pressed;
        _pressY = at.Y;
        if (!_large)
        {
            GetViewport().SetInputAsHandled();
        }
    }

    private Refusal? TryLift() => _origin switch
    {
        CarryOrigin.Slot => Carry.TryLiftFromMachine(_fromCard!.Place),
        CarryOrigin.Rest => Carry.TryLiftFromRest(),
        _ => Carry.TryLiftFromBox(_shop!.Box.At(_fromIndex).Unit),
    };

    private static bool IsOn(Node3D card, Node part) => card.Visible && (card == part || card.IsAncestorOf(part));

    // Returns true when the view's own handling of the motion is to be stopped (the part is being lifted or carried).
    private bool OnMotion(Vector2 at)
    {
        var up = _pressY - at.Y;
        if (_state == PressState.Pressed && (_large ? CardLift.LiftsLargePart(up) : CardLift.Lifts(up)))
        {
            if (TryLift() is { } refusal)
            {
                _hud!.Message.ShowRefusal(refusal);
                // a refused pull on a large part goes back to turning the view
                _state = _large ? PressState.Idle : PressState.Refused;
                return !_large;
            }

            _state = PressState.Carrying;
            _carriedCard = _carried[Carry.Carried!.ModelId];
            _picker!.Carried = _carriedCard;
        }

        if (_state == PressState.Carrying)
        {
            Follow(at);
        }

        return !(_large && _state == PressState.Pressed);
    }

    // The carried card stands where the pointer's ray meets the slots' plane (level with the slots), turned as a card is in its slot.
    private void Follow(Vector2 at)
    {
        var slot = ReferencePoint;
        var hit = new Plane(Vector3.Up, PlaneLevel).IntersectsRay(_camera!.ProjectRayOrigin(at), _camera.ProjectRayNormal(at));
        if (hit is not { } point)
        {
            return;
        }

        _carriedAt = point;
        _carriedCard!.GlobalTransform = new Transform3D(slot.GlobalBasis.Orthonormalized(), point);
    }

    // The slot the carried card is turned and levelled by: the one it was lifted from, else the first card's.
    private Node3D ReferencePoint => (Node3D)(_fromCard ?? _cards[0]).Node.GetParent();

    // The level a carried part follows: the plane of the card slots, whatever part is carried, so a drive floats over the case as a card does.
    private float PlaneLevel => ((Node3D)_cards[0].Node.GetParent()).GlobalPosition.Y;

    /// <summary>
    /// The slots a part let go could be drawn in or refused at, each with its point: for a card, every ISA connector, for any other part the places its own model was drawn in, and the case's own slots.
    /// With no part named (<paramref name="carried"/> null), every connector and the case's slots: the slots a pointer over an empty one can name.
    /// </summary>
    public IReadOnlyList<(Place Place, Node3D Point)> SlotPoints(IPart? carried)
    {
        var connectors = _isaPoints.Select(connector => (PcShop.Core.Chassis.Chassis.IsaPlace(connector.Key), connector.Value));
        // a card goes in any ISA connector; any other part in the place its own model was drawn in
        var own = carried is null || carried is IIsaCard
            ? connectors
            : _cards.Where(card => card.ModelId == carried.ModelId).Select(card => (card.Place, (Node3D)card.Node.GetParent()));
        return [.. own.Concat(_caseSlots)];
    }

    // The slot a card let go at (flat, in the world) is nearest to, among the slots it can be drawn in or refused at: its own model's slots and the case's own;
    // the distance to it in metres.
    private (Place Place, double Metres) NearestSlot(IPart carried)
    {
        var best = (Place: default(Place), Metres: double.MaxValue);
        foreach (var (place, point) in SlotPoints(carried))
        {
            var flat = new Vector3(_carriedAt.X - point.GlobalPosition.X, 0, _carriedAt.Z - point.GlobalPosition.Z).Length();
            if (flat < best.Metres)
            {
                best = (place, flat);
            }
        }

        return best;
    }

    private void OnRelease(Vector2 at)
    {
        var carrying = _state == PressState.Carrying;
        _state = PressState.Idle;
        _picker!.Carried = null;
        if (!carrying)
        {
            return;
        }

        var (place, metres) = NearestSlot(Carry.Carried!);
        var overBox = _box!.HitsRay(_camera!.ProjectRayOrigin(at), _camera.ProjectRayNormal(at));
        var target = CarryDrop.Choose(_hud!.Bin.Contains(at), overBox, metres);
        var origin = Carry.Origin;
        var result = Carry.Drop(target, place);
        if (result.Refusal is { } refusal)
        {
            _hud.Message.ShowRefusal(refusal);
        }

        // a refused drop leaves the part in the hand (AC18): it keeps following the pointer until a click drops it somewhere that takes it
        if (result.Now == CarryPlace.Hand)
        {
            _state = PressState.Carrying;
            _picker.Carried = _carriedCard;
        }

        // the card just put in the box is the last model there; whoever listens decides what to do with it (the hand view, for a part it can pick up)
        if (CarryDrop.OpensLook(origin, result))
        {
            PulledOut?.Invoke(_box.Cards[^1]);
        }
    }
}
