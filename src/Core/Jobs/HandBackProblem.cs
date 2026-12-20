namespace PcShop.Core.Jobs;

/// <summary>What kind of thing is wrong with a machine handed back unfinished: it decides what the customer says, while the ticket's crosses say exactly what is missing.</summary>
public enum HandBackProblem
{
    /// <summary>The machine still doesn't work. This one wins when both are true: it is what the customer notices first.</summary>
    NotWorking,

    /// <summary>It works, but something was forgotten or broken: the cover is off, screws are missing or the card is not screwed in.</summary>
    LeftUndone,
}
