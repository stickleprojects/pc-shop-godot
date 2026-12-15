using System;
using System.Linq;
using Godot;
using PcShop.Core;

namespace PcShop.Game;

/// <summary>
/// The cards on the bench (R6, R8): the one in the slot, those resting on the bench (two places), and the one the player has lifted. A left-drag
/// up past <see cref="CardLift.Threshold"/> pixels on a card lifts it; it then follows the pointer on the slot's plane, and letting go
/// over the bin panel bins it, over the slot fits it, and anywhere else puts it on the bench, on the loose-card place nearest. Every action goes through
/// <see cref="CardCarry"/> and the machine's guards first; a refusal goes to the message line and the card goes back where it was.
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
    private Node3D[] _restCards = System.Array.Empty<Node3D>();
    private Node3D? _carriedCard;
    private Node3D? _slotPoint;
    private Transform3D[] _restPoses = System.Array.Empty<Transform3D>();
    private int _fromSpot;
    private Func<bool> _coverOff = () => false;
    private CardOrigin _origin;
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

    /// <summary>The card being carried.</summary>
    public CardCarry Carry { get; private set; } = null!;

    /// <summary>The scorch patch of the card on <paramref name="card"/>'s model, or null when the model has none.</summary>
    public static Node3D? ScorchOf(Node3D card) => card.FindChild(ScorchName, true, false) as Node3D;

    /// <summary>Gives the view what it works with (the main scene does this when it is ready).</summary>
    /// <param name="slotPoint">The case's named slot point: where a card stands, and the plane a carried card follows.</param>
    /// <param name="coverOff">Says whether the cover is off the case.</param>
    public void Setup(Shop shop, Node3D slotCard, Node3D[] restCards, Node3D carriedCard, Node3D slotPoint, PartPicker picker, CameraRig camera, Hud hud, Func<bool> coverOff)
    {
        _shop = shop;
        _slotCard = slotCard;
        _restCards = restCards;
        _carriedCard = carriedCard;
        _slotPoint = slotPoint;
        _picker = picker;
        _camera = camera;
        _hud = hud;
        _coverOff = coverOff;
        _restPoses = restCards.Select(card => card.GlobalTransform).ToArray();
        Carry = new CardCarry(shop);
        shop.Machine.Changed += Refresh;
        shop.RestPlace.Changed += Refresh;
        Carry.Changed += Refresh;
        Refresh();
    }

    /// <summary>Shows each card where the shop's state says: in the slot, on the rest spot, in the carry; each with or without its scorch.</summary>
    public void Refresh()
    {
        var slot = _shop!.Machine.Slot;
        Show(_slotCard!, slot.State != SlotState.Empty ? slot.Card : null);
        for (var spot = 0; spot < _restCards.Length; spot++)
        {
            Show(_restCards[spot], _shop.RestPlace.At(spot));
            _restCards[spot].GlobalTransform = _restPoses[spot];
        }

        Show(_carriedCard!, Carry.Carried);
    }

    private static void Show(Node3D node, Card? card)
    {
        node.Visible = card is not null;
        if (ScorchOf(node) is { } scorch)
        {
            scorch.Visible = card is { IsWorking: false };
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

        var spot = Array.FindIndex(_restCards, card => IsOn(card, part));
        if (IsOn(_slotCard!, part))
        {
            _origin = CardOrigin.Slot;
        }
        else if (spot >= 0)
        {
            _origin = CardOrigin.Rest;
            _fromSpot = spot;
        }
        else
        {
            return;
        }

        // with a tool in hand a card is not moved: the message says so, unless the screwdriver has already said why it cannot reach the card
        var tool = _hud!.Toolbar.State.Selected;
        if (!ToolUse.Acts(tool, ThingKind.Card))
        {
            if (CardGuard.GuardPress(_origin, tool, _coverOff()) is { } refusal)
            {
                _hud.Message.ShowRefusal(refusal);
            }

            return;
        }

        _state = PressState.Pressed;
        _pressY = at.Y;
        GetViewport().SetInputAsHandled();
    }

    private static bool IsOn(Node3D card, Node part) => card.Visible && (card == part || card.IsAncestorOf(part));

    private void OnMotion(Vector2 at)
    {
        if (_state == PressState.Pressed && CardLift.Lifts(_pressY - at.Y))
        {
            if (Carry.TryLift(_origin, _coverOff(), _fromSpot) is { } refusal)
            {
                _hud!.Message.ShowRefusal(refusal);
                _state = PressState.Refused;
                return;
            }

            _state = PressState.Carrying;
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
        if (!carrying)
        {
            return;
        }

        var flat = new Vector3(_carriedAt.X - _slotPoint!.GlobalPosition.X, 0, _carriedAt.Z - _slotPoint.GlobalPosition.Z);
        var target = CardDrop.Choose(_hud!.Bin.Contains(at), flat.Length());
        var spot = CardDrop.NearestSpot(_restPoses.Select(pose => (double)(pose.Origin - _carriedAt).Length()).ToArray());
        if (Carry.Drop(target, _coverOff(), spot).Refusal is { } refusal)
        {
            _hud.Message.ShowRefusal(refusal);
        }
    }
}
