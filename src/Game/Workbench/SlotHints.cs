using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Core.Chassis;
using PcShop.Core.Config;
using PcShop.Core.Jobs;
using PcShop.Domain.Parts;
using PcShop.Game.Display;
using PcShop.Game.Parts;
using PcShop.Presentation;
using ChassisPlace = PcShop.Core.Chassis.Place;

namespace PcShop.Game.Workbench;

/// <summary>
/// The hints the machine view gives at the career's hint level (change 0036, R19, R20): the slots the part in the hand can go in light up (the edges inside each, drawn by the outline pass), and the pointer
/// over an empty slot filters the bin's list to the parts that fit it. What fits where is <see cref="Hints"/>'s, worked out from the chassis; this node only finds the slots' points in the view and draws.
/// Nothing is recomputed while nothing changed: the lit boxes follow the turning case each frame (a few boxes), and the list is told only when the slot under the pointer changes.
/// </summary>
public partial class SlotHints : Node
{
    /// <summary>How near the pointer must be to an empty slot's point, in pixels of the 640x480 frame, to count as over it.</summary>
    public const float HoverPixels = 18f;

    private int _level = CareerSettings.DefaultHintLevel;
    private CardView? _cards;
    private CameraRig? _camera;
    private Outlines? _outlines;
    private Hud? _hud;
    private HandView? _hand;
    private Shop? _shop;

    /// <summary>The slots lit now, as places.</summary>
    public IReadOnlyList<ChassisPlace> Lit { get; private set; } = [];

    /// <summary>The empty slot the pointer is over now, or null.</summary>
    public ChassisPlace? Hovered { get; private set; }

    /// <summary>Gives the node what it works with (the bench does this when its scene is ready).</summary>
    public void Setup(Shop shop, CardView cards, CameraRig camera, Outlines outlines, Hud hud, HandView hand, int hintLevel)
    {
        _shop = shop;
        _cards = cards;
        _camera = camera;
        _outlines = outlines;
        _hud = hud;
        _hand = hand;
        _level = hintLevel;
    }

    public override void _Process(double delta)
    {
        if (_cards is null)
        {
            return;
        }

        var chassis = _shop!.Machine.Chassis;
        var held = _cards.Carry.Carried;
        var lit = Hints.SlotsToLight(held, chassis, _level);
        Lit = lit;
        _outlines!.SetSlots(held is null || lit.Count == 0 ? [] : BoxesOf(held, lit));
        SetHovered(held is null && !_hand!.IsOpen ? HoveredSlot(chassis) : null);
    }

    // The world box each lit slot gives the part in the hand: the part's own extent, standing at the slot's point as it would in the slot.
    private List<Aabb> BoxesOf(IPart held, IReadOnlyList<ChassisPlace> lit)
    {
        var model = _cards!.CarriedModelOf(held);
        if (model is null)
        {
            return [];
        }

        var inverse = model.GlobalTransform.AffineInverse();
        var extent = model.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().Select(mesh => (inverse * mesh.GlobalTransform) * mesh.GetAabb()).ToList();
        if (extent.Count == 0)
        {
            return [];
        }

        var own = extent.Aggregate((all, next) => all.Merge(next));
        return [.. _cards.SlotPoints(held).Where(slot => lit.Contains(slot.Place)).Select(slot => slot.Point.GlobalTransform * own)];
    }

    // The empty slot whose point is nearest the pointer on screen, within HoverPixels; the one last named is kept while the pointer is over a panel (the list itself).
    private ChassisPlace? HoveredSlot(PcShop.Core.Chassis.Chassis chassis)
    {
        if (!Hints.IsGiven(HintKind.FilterList, _level) || GetTree().Paused)
        {
            return null;
        }

        if (GetViewport().GuiGetHoveredControl() is not null)
        {
            return Hovered;
        }

        var pointer = GetViewport().GetMousePosition();
        var free = chassis.Places().Where(place => chassis.PartAt(place) is null).ToHashSet();
        ChassisPlace? best = null;
        var nearest = HoverPixels;
        foreach (var (place, point) in _cards!.SlotPoints(null).Where(slot => free.Contains(slot.Place)))
        {
            if (_camera!.IsPositionBehind(point.GlobalPosition))
            {
                continue;
            }

            var distance = _camera.UnprojectPosition(point.GlobalPosition).DistanceTo(pointer);
            if (distance <= nearest)
            {
                nearest = distance;
                best = place;
            }
        }

        return best;
    }

    private void SetHovered(ChassisPlace? place)
    {
        Hovered = place;
        _hud!.BinList.Hovered = place;
    }
}
