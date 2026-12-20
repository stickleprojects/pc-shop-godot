using System;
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
/// The cards on the bench (R6, R8): the one in the slot, the one resting on the bench, those lying in the parts box, and the one the player has lifted. A left-drag
/// up past <see cref="CardLift.Threshold"/> pixels on a card lifts it; it then follows the pointer on the slot's plane, and letting go
/// over the bin panel bins it, over the slot fits it, over the parts box puts it in the box, and anywhere else puts a card from the slot or the box in the box and a card from the rest place back on it. Every action goes through
/// <see cref="PartCarry"/> and the machine's guards first; a refusal goes to the message line and the card goes back where it was.
/// The dead card shows its scorch patch and the working card does not (the card's own state decides).
/// </summary>
public partial class CardView : Node
{
    /// <summary>The name of the burnt patch's node in the card model.</summary>
    public const string ScorchName = "scorch";

    private PartPicker? _picker;
    private CameraRig? _camera;
    private Hud? _hud;
    private Shop? _shop;
    private Node3D? _slotCard;
    private Node3D? _restCard;
    private PartsBoxView? _box;
    private Node3D? _carriedCard;
    private Node3D? _slotPoint;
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

    /// <summary>Raised with the box's model of a card that was pulled out of its slot and has landed in the parts box (0018: the hand view picks it up).</summary>
    public event Action<Node3D>? PulledOut;

    /// <summary>The card being carried.</summary>
    public PartCarry Carry { get; private set; } = null!;

    /// <summary>The scorch patch of the card on <paramref name="card"/>'s model, or null when the model has none.</summary>
    public static Node3D? ScorchOf(Node3D card) => card.FindChild(ScorchName, true, false) as Node3D;

    /// <summary>Gives the view what it works with (the main scene does this when it is ready).</summary>
    /// <param name="slotPoint">The case's named slot point: where a card stands, and the plane a carried card follows.</param>
    public void Setup(Shop shop, Node3D slotCard, Node3D restCard, PartsBoxView box, Node3D carriedCard, Node3D slotPoint, PartPicker picker, CameraRig camera, Hud hud)
    {
        _shop = shop;
        _slotCard = slotCard;
        _restCard = restCard;
        _box = box;
        _carriedCard = carriedCard;
        _slotPoint = slotPoint;
        _picker = picker;
        _camera = camera;
        _hud = hud;
        Carry = new PartCarry(shop);
        shop.Machine.Changed += Refresh;
        shop.RestPlace.Changed += Refresh;
        Carry.Changed += Refresh;
        Refresh();
    }

    /// <summary>Shows each card where the shop's state says: in the slot, on the rest place, in the carry (those in the box are the box view's); each with or without its scorch.</summary>
    public void Refresh()
    {
        var machine = _shop!.Machine;
        Show(_slotCard!, machine.CardIn(_shop.Data.Parts.CardConnector!));
        Show(_restCard!, _shop.RestPlace.Card);

        Show(_carriedCard!, Carry.Carried as IIsaCard);
    }

    private static void Show(Node3D node, IIsaCard? card)
    {
        node.Visible = card is not null;
        if (ScorchOf(node) is { } scorch)
        {
            scorch.Visible = card is { LooksBurnt: true };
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
                OnMotion(motion.Position);
                GetViewport().SetInputAsHandled();
                break;
        }
    }

    private void OnPress(Vector2 at)
    {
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

        var inBox = _box!.IndexOf(part);
        if (IsOn(_slotCard!, part))
        {
            _origin = CarryOrigin.Slot;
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
            if (CardGuard.GuardPress(_origin, tool, _shop!.Machine.Chassis) is { } refusal)
            {
                _hud.Message.ShowRefusal(refusal);
            }

            return;
        }

        _state = PressState.Pressed;
        _pressY = at.Y;
        GetViewport().SetInputAsHandled();
    }

    private static Place IsaPlace(string connector) => PcShop.Core.Chassis.Chassis.IsaPlace(connector);

    private Refusal? TryLift() => _origin switch
    {
        CarryOrigin.Slot => Carry.TryLiftFromMachine(IsaPlace(_shop!.Data.Parts.CardConnector!)),
        CarryOrigin.Rest => Carry.TryLiftFromRest(),
        _ => Carry.TryLiftFromBox(_shop!.Box.At(_fromIndex).Unit),
    };

    private static bool IsOn(Node3D card, Node part) => card.Visible && (card == part || card.IsAncestorOf(part));

    private void OnMotion(Vector2 at)
    {
        if (_state == PressState.Pressed && CardLift.Lifts(_pressY - at.Y))
        {
            if (TryLift() is { } refusal)
            {
                _hud!.Message.ShowRefusal(refusal);
                _state = PressState.Refused;
                return;
            }

            _state = PressState.Carrying;
            _picker!.Carried = _carriedCard;
        }

        if (_state == PressState.Carrying)
        {
            Follow(at);
        }
    }

    // The carried card stands where the pointer's ray meets the slot's plane (level with the slot), turned as it is in the slot.
    private void Follow(Vector2 at)
    {
        var hit = new Plane(Vector3.Up, _slotPoint!.GlobalPosition.Y).IntersectsRay(_camera!.ProjectRayOrigin(at), _camera.ProjectRayNormal(at));
        if (hit is not { } point)
        {
            return;
        }

        _carriedAt = point;
        _carriedCard!.GlobalTransform = new Transform3D(_slotPoint.GlobalBasis.Orthonormalized(), point);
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

        var flat = new Vector3(_carriedAt.X - _slotPoint!.GlobalPosition.X, 0, _carriedAt.Z - _slotPoint.GlobalPosition.Z);
        var overBox = _box!.HitsRay(_camera!.ProjectRayOrigin(at), _camera.ProjectRayNormal(at));
        var target = CarryDrop.Choose(_hud!.Bin.Contains(at), overBox, flat.Length());
        var origin = Carry.Origin;
        var result = Carry.Drop(target, IsaPlace(_shop!.Data.Parts.CardConnector!));
        if (result.Refusal is { } refusal)
        {
            _hud.Message.ShowRefusal(refusal);
        }

        // the card just put in the box is the last model there; whoever listens decides what to do with it (the hand view, for a part it can pick up)
        if (CarryDrop.OpensLook(origin, result))
        {
            PulledOut?.Invoke(_box.Cards[^1]);
        }
    }
}
