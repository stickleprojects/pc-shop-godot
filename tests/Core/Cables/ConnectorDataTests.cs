using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Cables;
using PcShop.Core.Parts;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>AC1 (data half): the shipped parts have the connectors the cables plug in; <c>connectors</c> in a <c>part.json</c> is read and refused the way the other keys are.</summary>
public class ConnectorDataTests
{
    private const int PowerOutlets = 2; // the supply's two outlets for a drive lead

    private static Part Shipped(string id) => TestParts.Catalogue.Find(id).Value;

    private static ModelDataResult<Part> Read(string connectors) =>
        new PartCatalogue(_ => $$"""{"name": "X", "fits": "isa", "connectors": {{connectors}}}""").Find("base/drive-controller/x");

    private static string Entry(string id = "a", string kind = "k", string point = "connector.a", string extra = "") =>
        $$"""[{"id": "{{id}}", "kind": "{{kind}}", "point": "{{point}}", "label": "L"{{extra}}}]""";

    [Fact]
    public void The_board_has_p8_and_p9_with_the_rails_each_carries()
    {
        var connectors = Shipped("base/motherboard/mb386").Connectors;

        Assert.Equal([ConnectorKinds.P8, ConnectorKinds.P9], connectors.Select(connector => connector.Kind));
        Assert.All(connectors, connector => Assert.False(connector.IsSource));
        Assert.Equal(["+5V", "+12V", "-12V"], connectors[0].Rails);
        Assert.Equal(["+5V", "-5V"], connectors[1].Rails);
        Assert.Equal(PartPower.Rails.Order(), connectors.SelectMany(connector => connector.Rails).Distinct().Order());
    }

    [Fact]
    public void The_power_supply_has_an_outlet_for_each_lead()
    {
        var connectors = Shipped("base/power-supply/abc1").Connectors;

        Assert.All(connectors, connector => Assert.True(connector.IsSource));
        Assert.Equal([ConnectorKinds.P8, ConnectorKinds.P9], connectors.Select(connector => connector.Kind).Take(PowerOutlets));
        Assert.Equal(PowerOutlets, connectors.Count(connector => connector.Kind == ConnectorKinds.DrivePower));
    }

    [Theory]
    [InlineData("base/hard-disk/hd40", ConnectorKinds.DiskRibbon, ConnectorKinds.DrivePowerMolex)]
    [InlineData("base/floppy-drive/fd35", ConnectorKinds.FloppyRibbon, ConnectorKinds.DrivePowerBerg)]
    public void A_drive_has_its_ribbon_and_its_power_connector_and_feeds_neither(string id, string ribbon, string power)
    {
        var connectors = Shipped(id).Connectors;

        Assert.Equal([ribbon, power], connectors.Select(connector => connector.Kind));
        Assert.All(connectors, connector => Assert.False(connector.IsSource));
    }

    [Fact]
    public void The_drive_controller_card_feeds_a_ribbon_to_each_kind_of_drive()
    {
        var connectors = Shipped("base/drive-controller/dc16").Connectors;

        Assert.Equal([ConnectorKinds.DiskRibbon, ConnectorKinds.FloppyRibbon], connectors.Select(connector => connector.Kind));
        Assert.All(connectors, connector => Assert.True(connector.IsSource));
    }

    [Fact]
    public void A_part_with_no_connectors_has_none_and_a_card_that_draws_names_its_rails()
    {
        Assert.Empty(Shipped("base/drive-cage/cage525").Connectors);
        Assert.Equal(["+5V"], Shipped("base/graphics-card/vga16").DrawnRails);
        Assert.Empty(Shipped("base/drive-cage/cage525").DrawnRails);
    }

    [Fact]
    public void Every_shipped_connector_has_a_cable_type_of_its_kind()
    {
        var shipped = PartLibrary.FromFolders([TestParts.Shipped]);
        var kinds = shipped.Ids.SelectMany(id => shipped.Catalogue.Find(id).Value.Connectors).Select(connector => connector.Kind).Distinct();

        Assert.All(kinds, kind => Assert.Contains(kind, CableTestData.Types.SelectMany(type => type.FarKinds.Prepend(type.PlugKind))));
    }

    [Fact]
    public void A_connector_is_read_with_its_role_and_rails()
    {
        var part = Read(Entry(extra: ", \"role\": \"source\", \"rails\": [\"+5V\"]")).Value;

        Assert.Equal(new ConnectorSpec("a", "k", "connector.a", true, ["+5V"], "L").Id, part.Connectors.Single().Id);
        Assert.True(part.Connectors.Single().IsSource);
        Assert.Equal(["+5V"], part.Connectors.Single().Rails);
        Assert.False(Read(Entry(extra: ", \"role\": \"sink\"")).Value.Connectors.Single().IsSource);
    }

    [Theory]
    [InlineData("""[{"id": "a", "kind": "k", "point": "slot.a"}]""", "connector.")]
    [InlineData("""[{"id": "a", "label": "L", "kind": "k", "point": "connector.a"}, {"id": "a", "label": "L", "kind": "k", "point": "connector.b"}]""", "connectors[1].id")]
    [InlineData("""[{"id": "a", "label": "L", "kind": "k", "point": "connector.a"}, {"id": "b", "label": "L", "kind": "k", "point": "connector.a"}]""", "connectors[1].point")]
    [InlineData("""[{"id": "a", "label": "L", "kind": "k", "point": "connector.a", "role": "host"}]""", "connectors[0].role")]
    [InlineData("""[{"id": "a", "label": "L", "kind": "k", "point": "connector.a", "rails": ["+3V"]}]""", "+3V")]
    [InlineData("""[{"id": "a", "label": "L", "kind": "k"}]""", "connectors[0].point")]
    [InlineData("""[{"id": "a", "label": "L", "point": "connector.a"}]""", "connectors[0].kind")]
    [InlineData("""[{"id": "a", "label": "L", "kind": "k", "point": "connector.a", "colour": "red"}]""", "connectors[0].colour")]
    [InlineData("""[]""", "connectors")]
    public void A_bad_connector_is_refused_naming_the_part_and_the_key(string connectors, string key)
    {
        var result = Read(connectors);

        Assert.False(result.IsValid);
        Assert.StartsWith("base/drive-controller/x: ", result.Error);
        Assert.Contains(key, result.Error);
    }

    [Fact]
    public void Connector_points_are_checked_against_the_model_both_ways()
    {
        Assert.Null(ConnectorPoints.MissingFromModel("x", ["connector.p8"], ["part", "connector_p8"]));
        Assert.Contains("connector.p9", ConnectorPoints.MissingFromModel("x", ["connector.p8", "connector.p9"], ["connector_p8"]));
        Assert.Null(ConnectorPoints.MissingFromData("x", ["connector.p8"], ["part", "connector_p8", "slot_isa_1"]));
        Assert.Contains("connector_p9", ConnectorPoints.MissingFromData("x", ["connector.p8"], ["connector_p8", "connector_p9"]));
        Assert.Null(ConnectorPoints.MissingFromData("x", [], ["part", "screw_M3_01"]));
        var none = new List<string>();
        Assert.Throws<System.ArgumentNullException>(() => ConnectorPoints.MissingFromModel(null!, none, none));
        Assert.Throws<System.ArgumentNullException>(() => ConnectorPoints.MissingFromModel("x", null!, none));
        Assert.Throws<System.ArgumentNullException>(() => ConnectorPoints.MissingFromModel("x", none, null!));
        Assert.Throws<System.ArgumentNullException>(() => ConnectorPoints.MissingFromData(null!, none, none));
        Assert.Throws<System.ArgumentNullException>(() => ConnectorPoints.MissingFromData("x", null!, none));
        Assert.Throws<System.ArgumentNullException>(() => ConnectorPoints.MissingFromData("x", none, null!));
    }

    [Fact]
    public void Each_shipped_models_connector_points_are_the_data_s()
    {
        Assert.Empty(LibraryChecks.SlotProblems(TestParts.Shipped));
    }

    // Kieron, 22 Dec 2026: "we should have tooltips on the connectors": the part and what plugs in there.
    [Theory]
    [InlineData("base/motherboard/mb386", "p8", "Board: P8")]
    [InlineData("base/motherboard/mb386", "p9", "Board: P9")]
    [InlineData("base/floppy-drive/fd35", "drive_power", "Floppy drive: power")]
    [InlineData("base/floppy-drive/fd35", "floppy_ribbon", "Floppy drive: ribbon")]
    [InlineData("base/hard-disk/hd40", "drive_power", "Hard disk: power")]
    [InlineData("base/hard-disk/hd40", "disk_ribbon", "Hard disk: ribbon")]
    [InlineData("base/drive-controller/dc16", "disk_ribbon", "Controller card: hard disk ribbon")]
    [InlineData("base/drive-controller/dc16", "floppy_ribbon", "Controller card: floppy ribbon")]
    [InlineData("base/power-supply/abc1", "p8", "Power supply: P8")]
    public void Every_shipped_connector_says_its_part_and_what_plugs_in_there(string part, string id, string label) =>
        Assert.Equal(label, Shipped(part).Connectors.Single(connector => connector.Id == id).LabelFor(isNeeded: true));

    [Fact]
    public void A_supply_outlet_no_cable_belongs_to_reads_as_spare_and_one_with_a_cable_names_the_supply()
    {
        var outlet = Shipped("base/power-supply/abc1").Connectors.Single(connector => connector.Id == "drive_power_2");

        Assert.Equal("Spare drive power", outlet.LabelFor(isNeeded: false));
        Assert.Equal("Power supply: drive power", outlet.LabelFor(isNeeded: true));
    }

    [Fact]
    public void A_connector_with_no_label_is_refused_naming_the_key() =>
        Assert.Contains("label", Read("""[{"id": "a", "kind": "k", "point": "connector.a"}]""").Error, System.StringComparison.Ordinal);
}
