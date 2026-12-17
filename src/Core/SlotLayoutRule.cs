using System;
using System.Collections.Generic;
using Godot;

namespace PcShop.Core;

/// <summary>
/// Slots of one part that are laid out badly (R5). Each slot has a <i>mouth</i>, a box centred on its slot point in the slot's own frame that is as big as the
/// slot type's opening in each measurement it fixes and flat in the others, and a <i>room</i>, the same with the standard size in each measurement the type has
/// one (a standard drive's depth and height). A flat side counts as the touch allowance either way, so mouths that lie in one plane can meet. For each pair of
/// slots, one finding: an error when the mouths overlap, or when the slots face each other (opposite up axes, each room holding the other's point), so that a
/// part in one runs into a part in the other; a note when only the rooms overlap, because a standard-size part in each would run into the other.
/// </summary>
public sealed class SlotLayoutRule : IMachineRule
{
    /// <summary>The kind of a finding of this rule.</summary>
    public const string Kind = "slot-layout";

    // Two up axes are opposite when their dot product is -1; the models' rounding leaves a hair of it.
    private const double AxisTolerance = 0.001;
    private const float Half = 0.5f;

    /// <inheritdoc />
    public bool Applies(FittedPart part) => part.Part.Slots.Count > 1;

    /// <inheritdoc />
    public IEnumerable<MachineProblem> Problems(FittedPart part, MachineConditions conditions)
    {
        ArgumentNullException.ThrowIfNull(part);
        ArgumentNullException.ThrowIfNull(conditions);
        var found = new List<MachineProblem>();
        if (conditions.Models(part.Part.Id) is not { } model)
        {
            return found;
        }

        // A slot with no data, or no point in the model, is OpeningRule's error: it has no place to compare.
        var slots = new List<Placed>();
        foreach (var slot in part.Part.Slots)
        {
            if (conditions.Rules.SlotType(slot.Takes) is { } type && model.Point(slot.Point) is { } place)
            {
                slots.Add(new Placed(slot.Point, place, type, conditions.Rules.TouchAllowance));
            }
        }

        var name = conditions.NameOf(part);
        for (var first = 0; first < slots.Count; first++)
        {
            for (var second = first + 1; second < slots.Count; second++)
            {
                if (Finding(slots[first], slots[second], conditions.Rules.TouchAllowance) is { } finding)
                {
                    found.Add(new MachineProblem(name, Kind, finding.Message, finding.Severity));
                }
            }
        }

        return found;
    }

    private static (string Message, Severity Severity)? Finding(Placed a, Placed b, double touch)
    {
        var pair = $"its slots '{a.Point}' and '{b.Point}'";
        if (Overlap(a.Mouth, b.Mouth, touch))
        {
            return ($"{pair} have openings that overlap, so a part in one runs into a part in the other", Severity.Error);
        }

        if (a.Up.Dot(b.Up) <= -1 + AxisTolerance && a.Room.HasPoint(b.Origin) && b.Room.HasPoint(a.Origin))
        {
            return ($"{pair} face each other, so a part in one runs into a part in the other", Severity.Error);
        }

        return Overlap(a.Room, b.Room, touch)
            ? ($"{pair} are apart, but a standard-size part in each would run into the other", Severity.Note)
            : null;
    }

    // The boxes overlap when they share more than the touch allowance along every axis.
    private static bool Overlap(Aabb a, Aabb b, double touch)
    {
        var shared = a.Intersection(b).Size;
        return shared.X > touch && shared.Y > touch && shared.Z > touch;
    }

    // A slot in its part's space: its point, its up axis and its two boxes there.
    private sealed class Placed
    {
        public Placed(string point, Transform3D place, SlotTypeRules type, double touch)
        {
            Point = point;
            Origin = place.Origin;
            Up = place.Basis.Column1.Normalized();
            Mouth = place * Box(Extents(type, withStandard: false), touch);
            Room = place * Box(Extents(type, withStandard: true), touch);
        }

        public string Point { get; }

        public Vector3 Origin { get; }

        public Vector3 Up { get; }

        public Aabb Mouth { get; }

        public Aabb Room { get; }

        // The size of the box along each of the slot's axes: the opening's measurement, or with the standard the larger of the two; 0 where neither has one.
        private static Vector3 Extents(SlotTypeRules type, bool withStandard)
        {
            double Along(string measurement)
            {
                var opening = type.Opening.TryGetValue(measurement, out var fixedSize) ? fixedSize : 0;
                return withStandard && type.Standard.TryGetValue(measurement, out var standard) ? Math.Max(opening, standard) : opening;
            }

            return new Vector3((float)Along(Measurements.Width), (float)Along(Measurements.Reach), (float)Along(Measurements.Length));
        }

        // A box centred on the slot point; a flat side is made the touch allowance thick on each side, so flat boxes in one plane overlap by more than the allowance.
        private static Aabb Box(Vector3 size, double touch)
        {
            var half = new Vector3(Math.Max(size.X * Half, (float)touch), Math.Max(size.Y * Half, (float)touch), Math.Max(size.Z * Half, (float)touch));
            return new Aabb(-half, half + half);
        }
    }
}
