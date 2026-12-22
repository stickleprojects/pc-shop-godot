using System;
using System.Linq;
using PcShop.Core.Cables;
using PcShop.Core.Config;
using Xunit;

namespace PcShop.Core.Tests;

public class CableConfigTests
{
    private const double LeadWidthLimit = 0.004; // AC7: a power lead is no thicker than 4 mm across
    private const double RibbonWidthLimit = 0.018; // AC7: a ribbon is no wider than 18 mm
    private const double RibbonThicknessLimit = 0.001; // AC7: and no thicker than 1 mm
    private const double Smallest = 0.0001; // anything real is wider than this
    private const int PlugsOfTwoDrives = 3; // the drive lead: the source end, a plug partway for one drive, a plug at the end for the other
    private const int PlugsOfOneDrive = 2;
    private static readonly int[] ShippedPlugs = [PlugsOfOneDrive, PlugsOfOneDrive, PlugsOfTwoDrives, PlugsOfOneDrive, PlugsOfOneDrive];
    private const string OneType = """{"cables": [{"id": "a", "name": "A", "plugKind": "k", "plugs": 2, "width": 0.004, "thickness": 0.004}]}""";

    [Fact]
    public void The_shipped_cable_types_are_the_ones_the_spec_names()
    {
        var types = CableTestData.Types;

        Assert.Equal(["p8", "p9", "drive-power", "floppy-ribbon", "disk-ribbon"], types.Select(type => type.Id));
        Assert.Equal(ShippedPlugs, types.Select(type => type.Plugs));
        Assert.All(types.Where(type => type.PlugKind is ConnectorKinds.P8 or ConnectorKinds.P9 or ConnectorKinds.DrivePower), type => Assert.InRange(type.Width, Smallest, LeadWidthLimit));
        Assert.All(types.Where(type => type.PlugKind is ConnectorKinds.FloppyRibbon or ConnectorKinds.DiskRibbon), type =>
        {
            Assert.InRange(type.Width, Smallest, RibbonWidthLimit);
            Assert.InRange(type.Thickness, Smallest, RibbonThicknessLimit);
        });
        Assert.Equal(PlugsOfTwoDrives - 1, types.Single(type => type.Id == "drive-power").Serves);
    }

    [Fact]
    public void A_type_is_read_with_its_facts()
    {
        var type = CablesConfig.Parse(OneType).Value.Single();

        Assert.Equal(new CableType("a", "A", "k", PlugsOfOneDrive, LeadWidthLimit, LeadWidthLimit), type);
    }

    [Theory]
    [InlineData("""{"cables": [{"id": "a", "name": "A", "plugKind": "k", "plugs": 4, "width": 0.004, "thickness": 0.004}]}""", "cables[0].plugs")]
    [InlineData("""{"cables": [{"id": "a", "name": "A", "plugKind": "k", "plugs": 1, "width": 0.004, "thickness": 0.004}]}""", "cables[0].plugs")]
    [InlineData("""{"cables": [{"id": "a", "name": "A", "plugKind": "k", "plugs": 2, "width": 0, "thickness": 0.004}]}""", "cables[0].width")]
    [InlineData("""{"cables": [{"id": "a", "name": "A", "plugKind": "k", "plugs": 2, "width": 0.004, "thickness": -1}]}""", "cables[0].thickness")]
    [InlineData("""{"cables": [{"id": "", "name": "A", "plugKind": "k", "plugs": 2, "width": 0.004, "thickness": 0.004}]}""", "cables[0]")]
    [InlineData("""{"cables": [{"id": "a", "name": "A", "plugKind": "k", "plugs": 2, "width": 0.004, "thickness": 0.004}, {"id": "a", "name": "B", "plugKind": "k", "plugs": 2, "width": 0.004, "thickness": 0.004}]}""", "cables[1].id")]
    [InlineData("""{"cables": [{"id": "a", "name": "A", "plugKind": "k", "plugs": 2, "width": 0.004, "thickness": 0.004, "plugWidth": 0}]}""", "cables[0].plugWidth")]
    [InlineData("""{"cables": []}""", "cables")]
    [InlineData("""{"cables": [null]}""", "cables[0]")]
    [InlineData("""{"cables": [{"id": "a", "name": "A", "plugKind": "k", "plugs": 2, "width": 0.004, "thickness": 0.004, "shade": "red"}]}""", "shade")]
    [InlineData("""{"cables": [{"id": "a", "name": "A", "plugKind": "k", "plugs": 2, "width": 0.004, "thickness": 0.004, "colour": "red"}]}""", "cables[0].colour")]
    [InlineData("""{"cables": [{"id": "a", "name": "A", "plugKind": "k", "plugs": 3, "width": 0.004, "thickness": 0.004, "farPlugKinds": ["x"]}]}""", "cables[0].farPlugKinds")]
    [InlineData("""{"cables": [{"id": "a", "name": "A", "plugKind": "k", "plugs": 2, "width": 0.004}]}""", "thickness")]
    [InlineData("""{}""", "cables")]
    [InlineData("""not json""", "not valid")]
    [InlineData("null", "no 'cables'")]
    public void A_bad_cables_file_is_refused_naming_the_key(string json, string key)
    {
        var result = CablesConfig.Parse(json);

        Assert.False(result.IsValid);
        Assert.Contains(key, result.Error);
    }

    [Fact]
    public void The_cables_file_text_must_not_be_null()
    {
        Assert.Throws<System.ArgumentNullException>(() => CablesConfig.Parse(null!));
    }

    // Chosen, not derived (Kieron's playtest, 21 Dec 2026: "ribbons should be off-white, as real ribbon cables are"): every channel of a ribbon's colour at least this, no two channels further apart than the spread, and no more blue than red (a blue or purple cast reads as the cage's colour).
    private const int LeastChannel = 200;
    private const int LargestSpread = 32;
    private const int HexDigits = 2;
    private const int Channels = 3;
    private const int Hexadecimal = 16;

    [Theory]
    [InlineData("floppy-ribbon")]
    [InlineData("disk-ribbon")]
    public void A_shipped_ribbon_is_off_white_and_not_tinted_blue(string id)
    {
        var colour = CableTestData.Types.Single(type => type.Id == id).Colour;

        Assert.NotNull(colour);
        var channels = Enumerable.Range(0, Channels).Select(index => Convert.ToInt32(colour!.Substring(1 + (index * HexDigits), HexDigits), Hexadecimal)).ToArray();
        Assert.All(channels, channel => Assert.True(channel >= LeastChannel, $"{id} is {colour}: too dark for off-white"));
        Assert.True(channels.Max() - channels.Min() <= LargestSpread, $"{id} is {colour}: too tinted for off-white");
        Assert.True(channels[^1] <= channels[0], $"{id} is {colour}: more blue than red");
    }

    [Fact]
    public void The_shipped_drive_lead_has_a_molex_plug_for_the_disk_and_a_berg_plug_for_the_floppy()
    {
        Assert.Equal([ConnectorKinds.DrivePowerMolex, ConnectorKinds.DrivePowerBerg], CableTestData.Types.Single(type => type.Id == "drive-power").FarKinds);
    }
}
