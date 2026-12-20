using System;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;

namespace PcShop.Core.Jobs;

/// <summary>What a hand back looks at, taken at the moment of the press: nothing from an earlier press is kept in it.</summary>
/// <param name="PictureSeen">The monitor has shown a picture since a card was last pulled or fitted.</param>
/// <param name="ChecksPassed">The power-on checks have passed since a card was last pulled or fitted.</param>
/// <param name="CardSecure">A card is in the slot and screwed in.</param>
/// <param name="CoverClosed">The cover is back on.</param>
/// <param name="ScrewsIn">How many cover screws are in.</param>
/// <param name="ScrewCount">How many cover screws the case has.</param>
public sealed record HandBackFacts(bool PictureSeen, bool ChecksPassed, bool CardSecure, bool CoverClosed, int ScrewsIn, int ScrewCount)
{
    /// <summary>The facts of <paramref name="machine"/>, its chassis included, as it is now; the card is the one on <paramref name="cardConnector"/>.</summary>
    public static HandBackFacts From(Machine machine, string cardConnector)
    {
        ArgumentNullException.ThrowIfNull(machine);
        var chassis = machine.Chassis;
        ArgumentNullException.ThrowIfNull(cardConnector);
        var secure = machine.CardIn(cardConnector) is not null && chassis.Secure(cardConnector) is null;
        return new HandBackFacts(machine.ShowedPictureSinceChange, machine.BootedSinceChange, secure, chassis.CoverClosed, chassis.CoverScrewsIn, chassis.CoverScrewCount);
    }

    /// <summary>Whether <paramref name="check"/> is met by these facts.</summary>
    public bool Meets(CriterionCheck check) => check switch
    {
        CriterionCheck.ShowsPicture => PictureSeen,
        CriterionCheck.BootsWithoutFault => ChecksPassed,
        CriterionCheck.CardSecure => CardSecure,
        CriterionCheck.CoverOn => CoverClosed,
        CriterionCheck.CoverScrewsIn => ScrewsIn == ScrewCount,
        _ => throw new ArgumentOutOfRangeException(nameof(check), check, "a check that nothing judges"),
    };
}
