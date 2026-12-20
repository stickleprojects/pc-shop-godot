using PcShop.Domain.Chassis;

namespace PcShop.Controller;

/// <summary>What picking a part up gives (R1, R8, R9).</summary>
public enum PickUpOutcome
{
    /// <summary>The part is taken up to be looked at.</summary>
    Holds,

    /// <summary>The part is not marked viewable: the click does nothing.</summary>
    NotViewable,

    /// <summary>The part is marked viewable but still fitted: it has to come out first, and the message line says so.</summary>
    StillFitted,
}

/// <summary>When the hand may pick a part up to look at it (0018). Nothing here knows what the part is, so any part that is marked viewable works.</summary>
public static class PickUp
{
    /// <summary>
    /// The outcome of picking up a part that is, or is not, marked <paramref name="viewable"/> (it carries <c>hand.view</c>),
    /// from <paramref name="place"/>. A part that is not marked is ignored wherever it is.
    /// </summary>
    public static PickUpOutcome Check(bool viewable, PartPlace place)
    {
        if (!viewable)
        {
            return PickUpOutcome.NotViewable;
        }

        return place == PartPlace.Fitted ? PickUpOutcome.StillFitted : PickUpOutcome.Holds;
    }

    /// <summary>The refusal to show for an <paramref name="outcome"/>, or null when there is nothing to say (the part is held, or the click is ignored).</summary>
    public static Refusal? RefusalFor(PickUpOutcome outcome) => outcome == PickUpOutcome.StillFitted ? Refusal.MustComeOutFirst : null;
}
