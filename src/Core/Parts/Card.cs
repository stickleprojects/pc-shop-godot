using System.Collections.Generic;
using System.Linq;
using PcShop.Domain.Bios;
using PcShop.Domain.Parts;

namespace PcShop.Core.Parts;

/// <summary>Which kind of expansion card it is. The first change has only the video card.</summary>
public enum CardKind
{
    /// <summary>An ISA VGA card: it answers the video stage of the power-on checks.</summary>
    Vga,
}

/// <summary>An expansion card, healthy or with faults (the one fault of the first job is a dead video card). The card decides how it answers.</summary>
/// <param name="Kind">What the card is.</param>
/// <param name="Faults">What is wrong with it; empty for a working card.</param>
public sealed record Card(CardKind Kind, IReadOnlyList<CardFault> Faults) : IIsaCard
{
    /// <summary>A video card that works.</summary>
    public static Card WorkingVga { get; } = new(CardKind.Vga, []);

    /// <summary>A video card that is dead.</summary>
    public static Card DeadVga { get; } = new(CardKind.Vga, [new DeadCardFault()]);

    /// <summary>True when the card passes its stage: worked out from <see cref="Answer"/>, never stored.</summary>
    public bool IsWorking => Answer().Passes;

    /// <inheritdoc/>
    public bool LooksBurnt => Faults.Any(fault => fault.LooksBurnt);

    /// <summary>How the card answers the checks: a healthy answer with each of its faults applied in turn.</summary>
    public StageAnswer Answer() => Faults.Aggregate(StageAnswer.Healthy, (answer, fault) => fault.Apply(answer));

    /// <inheritdoc/>
    public StageAnswer? AnswerAt(PostStage stage) => stage == PostStage.Video ? Answer() : null;
}
