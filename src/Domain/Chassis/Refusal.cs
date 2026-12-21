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
    PlugWrongKind,

    /// <summary>The connector already holds a plug.</summary>
    ConnectorTaken,

    /// <summary>No cable goes in this connector (the supply's spare outlet).</summary>
    NoCableHere,

    /// <summary>The card still has a cable plugged in, and has to have it unplugged before it is pulled.</summary>
    CablesPlugged,

    /// <summary>The slot is of another kind than the part fits (<c>SlotFit</c> says so).</summary>
    WrongKind,

    /// <summary>A screw that holds the part is still in.</summary>
    ScrewIn,

    /// <summary>The part whose slot this is, which holds the part, is not fitted (a drive has no cage to go in).</summary>
    NoHolder,

    /// <summary>Another part, fitted and holding this one down, has to come out first (the board is held by every other part in the machine for now).</summary>
    InTheWay,

    /// <summary>The part stays on what it is fitted to: the processor, the memory and the fan do not come out.</summary>
    StaysOnParent,

    /// <summary>There is no case on the desk, so there is nothing to fit a part in; the case goes on the desk first.</summary>
    NoCase,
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
        Refusal.PlugWrongKind => "that plug does not fit this connector",
        Refusal.ConnectorTaken => "the connector already has a plug in it",
        Refusal.NoCableHere => "no cable goes here",
        Refusal.CablesPlugged => "unplug its cables first",
        Refusal.WrongKind => "that part does not fit that kind of slot",
        Refusal.ScrewIn => "a screw is still in",
        Refusal.NoHolder => "there is nothing to hold it there",
        Refusal.InTheWay => "another part is in the way: take it out first",
        Refusal.StaysOnParent => "that part stays where it is fitted",
        Refusal.NoCase => "there is no case on the desk: put the case on it first",
        _ => throw new ArgumentOutOfRangeException(nameof(refusal), refusal, "a refusal without a reason"),
    };
}
