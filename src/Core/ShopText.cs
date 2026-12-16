using System;

namespace PcShop.Core;

/// <summary>The words the ticket and the stock panel show, made from the shop's data (R1, R7). No wording lives in the Game layer.</summary>
public static class ShopText
{
    /// <summary>The machine as the ticket names it: its name and year.</summary>
    public static string MachineLine(MachineInfo machine)
    {
        ArgumentNullException.ThrowIfNull(machine);
        return $"{machine.Name} ({machine.Year})";
    }

    /// <summary>What the job pays.</summary>
    public static string PayLine(int pay) => $"Pays {Wallet.Pounds(pay)}";

    /// <summary>Where the ticket is, in a word.</summary>
    public static string StateLine(JobState state) => state switch
    {
        JobState.Offered => "Offered",
        JobState.Accepted => "Accepted",
        JobState.Closed => "Closed",
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, "a job state without words"),
    };

    /// <summary>One line of the ticket's list: the criterion's words, ticked when it was met at the last hand back.</summary>
    public static string CriterionLine(SuccessCriterion criterion, bool met)
    {
        ArgumentNullException.ThrowIfNull(criterion);
        return $"{(met ? "[x]" : "[ ]")} {criterion.Words}";
    }

    /// <summary>What the message line says when hand back finds <paramref name="unmet"/> not met: its words, as the ticket has them.</summary>
    public static string NotDoneLine(SuccessCriterion unmet)
    {
        ArgumentNullException.ThrowIfNull(unmet);
        return $"not done yet: {unmet.Words}";
    }

    /// <summary>The stock item as the panel lists it: its name and price.</summary>
    public static string StockLine(string name, int price)
    {
        ArgumentNullException.ThrowIfNull(name);
        return $"{name} {Wallet.Pounds(price)}";
    }
}
