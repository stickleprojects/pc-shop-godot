using System.Globalization;

namespace PcShop.Core.Checks;

/// <summary>How the machine check writes a size in a problem: metres to the millimetre, so a part 1 mm too wide shows the difference.</summary>
internal static class MachineText
{
    // Three decimals of a metre is a millimetre, the finest size the models are drawn to.
    private const string MillimetreFormat = "0.000";

    // Hundredths of an ampere, the finest the part data's figures are given to.
    private const string AmpFormat = "0.00";

    /// <summary>A current in amperes as the problems write it (<c>0.75 A</c>).</summary>
    public static string Amps(double amps) => $"{amps.ToString(AmpFormat, CultureInfo.InvariantCulture)} A";

    /// <summary>A size in metres as the problems write it (<c>0.150 m</c>).</summary>
    public static string Metres(double metres) => $"{metres.ToString(MillimetreFormat, CultureInfo.InvariantCulture)} m";
}
