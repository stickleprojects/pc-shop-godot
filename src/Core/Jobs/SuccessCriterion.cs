namespace PcShop.Core.Jobs;

/// <summary>One thing a job asks of the machine when it is handed back. Every criterion is required.</summary>
/// <param name="Check">What the game checks.</param>
/// <param name="Words">What the ticket says, from the data.</param>
public sealed record SuccessCriterion(CriterionCheck Check, string Words);
