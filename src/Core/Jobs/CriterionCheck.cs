using System;

namespace PcShop.Core.Jobs;

/// <summary>The checks the game knows how to make when a machine is handed back. A job's data picks from these; each has its id in the data.</summary>
public enum CriterionCheck
{
    /// <summary>The monitor had a picture when the power-on checks last ran, with the card unchanged since.</summary>
    ShowsPicture,

    /// <summary>The power-on checks have passed since a card was last pulled or fitted.</summary>
    BootsWithoutFault,

    /// <summary>A card is in the slot with its bracket screw done up, whether or not it works. A card left unscrewed counts as left undone, not as broken.</summary>
    CardSecure,

    /// <summary>The cover is back on the case.</summary>
    CoverOn,

    /// <summary>Every cover screw is in.</summary>
    CoverScrewsIn,
}

/// <summary>The ids the data uses for the checks (docs/shop-data.md).</summary>
public static class CriterionChecks
{
    /// <summary>The id of <paramref name="check"/> in the data.</summary>
    public static string Id(this CriterionCheck check) => check switch
    {
        CriterionCheck.ShowsPicture => "shows-picture",
        CriterionCheck.BootsWithoutFault => "boots-without-fault",
        CriterionCheck.CardSecure => "card-secure",
        CriterionCheck.CoverOn => "cover-on",
        CriterionCheck.CoverScrewsIn => "cover-screws-in",
        _ => throw new ArgumentOutOfRangeException(nameof(check), check, "a check without an id"),
    };

    /// <summary>What kind of thing is wrong when <paramref name="check"/> is not met.</summary>
    public static HandBackProblem Problem(this CriterionCheck check) => check switch
    {
        CriterionCheck.ShowsPicture or CriterionCheck.BootsWithoutFault => HandBackProblem.NotWorking,
        CriterionCheck.CardSecure or CriterionCheck.CoverOn or CriterionCheck.CoverScrewsIn => HandBackProblem.LeftUndone,
        _ => throw new ArgumentOutOfRangeException(nameof(check), check, "a check without a kind of problem"),
    };

    /// <summary>The check with the id <paramref name="id"/>, or null when the game knows none.</summary>
    public static CriterionCheck? FromId(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        foreach (var check in Enum.GetValues<CriterionCheck>())
        {
            if (check.Id() == id)
            {
                return check;
            }
        }

        return null;
    }
}
