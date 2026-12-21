using System;

namespace PcShop.Domain.Chassis;

/// <summary>Why a guard refused an action (R11). Every guard returns one of these, or null when the action may go ahead; none throws or fails silently.</summary>
public enum Refusal
{
    /// <summary>The money does not cover the price.</summary>
    NotEnoughMoney,

    /// <summary>The power is on, and a card may be neither pulled nor fitted then.</summary>
    PowerMustBeOff,

    /// <summary>The cover is on, so the card and its bracket screw cannot be reached.</summary>
    CoverMustBeOff,

    /// <summary>A card is already being carried: it has to be put down first.</summary>
    PutOtherCardDown,

    /// <summary>A tool is in hand, and a card is moved with the empty hand.</summary>
    ToolInHand,

    /// <summary>The rest place already holds a card.</summary>
    BenchFull,

    /// <summary>The card's bracket screw is still in.</summary>
    BracketScrewIn,

    /// <summary>The slot already holds a card.</summary>
    SlotTaken,

    /// <summary>The slot holds no card to work on.</summary>
    SlotEmpty,

    /// <summary>There is no accepted, open job to hand back.</summary>
    NoOpenJob,

    /// <summary>A tool is in hand, and the cover is moved with the empty hand.</summary>
    HandForCover,

    /// <summary>The part is still fitted, and has to come out of its slot before it can be picked up to look at.</summary>
    MustComeOutFirst,

    /// <summary>The card's bracket screw is out, so the card is not held.</summary>
    NotScrewedIn,

    /// <summary>The chassis has no motherboard, so there is no connector to work on.</summary>
    NoMotherboard,

    /// <summary>The plug goes in a connector of another kind (P8 on P9's connector).</summary>
    WrongKind,

    /// <summary>The plug is a far end of its cable and the connector an outlet that feeds a cable (the supply's, the card's header): only the cable's own source end goes there.</summary>
    WrongEnd,

    /// <summary>The connector already holds a plug.</summary>
    ConnectorTaken,

    /// <summary>What the plug was dropped on is a part, but not a connector.</summary>
    NotAConnector,

    /// <summary>The plug was dropped on empty space.</summary>
    EmptySpace,

    /// <summary>No cable goes in this connector (the supply's spare outlet).</summary>
    NoCableHere,

    /// <summary>The card still has a cable plugged in, and has to have it unplugged before it is pulled.</summary>
    CablesPlugged,

    /// <summary>The plug is fixed to the part it comes from (a power lead at the supply) and does not come out.</summary>
    PlugFixed,
}

/// <summary>The words the message line shows for a <see cref="Refusal"/>.</summary>
public static class Refusals
{
    /// <summary>The reason, as one short sentence for the player.</summary>
    public static string Reason(this Refusal refusal) => refusal switch
    {
        Refusal.NotEnoughMoney => "not enough money",
        Refusal.PowerMustBeOff => "the power must be off",
        Refusal.CoverMustBeOff => "the cover must be off",
        Refusal.PutOtherCardDown => "put the other card down first",
        Refusal.ToolInHand => "pick the hand to move the card",
        Refusal.BenchFull => "there is no room on the bench",
        Refusal.BracketScrewIn => "the bracket screw is still in",
        Refusal.SlotTaken => "the slot already holds a card",
        Refusal.SlotEmpty => "there is no card in the slot",
        Refusal.NoOpenJob => "there is no open job",
        Refusal.HandForCover => "pick the hand to move the cover",
        Refusal.MustComeOutFirst => "it has to come out first",
        Refusal.NotScrewedIn => "that's not screwed in",
        Refusal.NoMotherboard => "there is no motherboard",
        Refusal.WrongKind => "that plug does not fit this connector",
        Refusal.WrongEnd => "that end of the cable does not go in this connector",
        Refusal.ConnectorTaken => "the connector already has a plug in it",
        Refusal.NotAConnector => "that is not a connector",
        Refusal.EmptySpace => "there is nothing to plug it in to",
        Refusal.NoCableHere => "no cable goes here",
        Refusal.CablesPlugged => "unplug its cables first",
        Refusal.PlugFixed => "that end is fixed to the supply and does not come out",
        _ => throw new ArgumentOutOfRangeException(nameof(refusal), refusal, "a refusal without a reason"),
    };
}
