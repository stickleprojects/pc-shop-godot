using System;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;

namespace PcShop.Core.Audio;

/// <summary>
/// How loud the fan plays, in decibels relative to its sound file as it is: the fan model's volume with the cover off, and that volume less the case
/// model's noise reduction with the cover on.
/// </summary>
public static class FanLevel
{
    /// <summary>
    /// The smallest difference between the fan's level with the cover on and with it off that we accept, in decibels: less than this is too small to notice.
    /// Chosen, not derived: a change of about 2 dB is the least a listener hears at once.
    /// </summary>
    public const double SmallestCoverStepDecibels = 2;

    /// <summary>The fan's level with the cover <paramref name="coverClosed"/> or off, in decibels relative to the fan's sound file.</summary>
    public static double Decibels(FanModel fan, CaseModel caseModel, bool coverClosed)
    {
        ArgumentNullException.ThrowIfNull(fan);
        ArgumentNullException.ThrowIfNull(caseModel);
        return coverClosed ? fan.VolumeDecibels - caseModel.NoiseReductionDecibels : fan.VolumeDecibels;
    }

    /// <summary>The level of the machine's own fan in its own case, from the shop data.</summary>
    public static double Decibels(ShopData data, bool coverClosed)
    {
        ArgumentNullException.ThrowIfNull(data);
        return Decibels(data.FanModel, data.CaseModel, coverClosed);
    }
}
