using System;
using System.Linq;
using Godot;
using PcShop.Core.Cables;
using PcShop.Domain.Cables;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>Where a cable's plugs are, and the runs that follow (change 0038): plugged at their connectors' points, loose hanging by the connector they belong to.</summary>
public class CablePlaceTests
{
    private const float Pitch = 0.1f;
    private const float Tolerance = 0.0001f;
    private const float Radius = 0.002f;

    // A cable of three plugs runs in two runs, one between each two plugs.
    private const int RunsOfThreePlugs = 2;
    private const int Last = 2;

    // A round lead's clearance is half its width.
    private const double HalfWidth = 0.5;

    private static (Vector3 Point, Vector3 Normal) PointOf(Connector connector) =>
        (new Vector3(connector.Id.Length * Pitch, 0, 0), Vector3.Up);

    private static (Cable Cable, Connector[] Connectors) ThreePlugCable()
    {
        var cable = new Cable("lead", "Lead", [ConnectorKinds.DrivePower, ConnectorKinds.DrivePower, ConnectorKinds.DrivePower]);
        var connectors = new[] { new Connector("a", ConnectorKinds.DrivePower, isSource: true), new Connector("bb", ConnectorKinds.DrivePower, false), new Connector("ccc", ConnectorKinds.DrivePower, false) };
        foreach (var (plug, connector) in cable.Plugs.Zip(connectors))
        {
            Assert.Null(plug.TryPlugIn(connector));
        }

        return (cable, connectors);
    }

    [Fact]
    public void A_cable_plugged_at_every_end_runs_between_its_connectors_points_in_two_runs()
    {
        var (cable, _) = ThreePlugCable();

        var job = CablePlace.JobFor(cable, Radius, PointOf)!;

        Assert.Equal(RunsOfThreePlugs, job.Legs.Count);
        Assert.Equal(PointOf(cable.Plugs[0].In!).Point, job.Legs[0].From);
        Assert.Equal(job.Legs[0].To, job.Legs[1].From);
        Assert.Equal(PointOf(cable.Plugs[Last].In!).Point, job.Legs[1].To);
        Assert.Equal("lead", job.CableId);
    }

    [Fact]
    public void A_loose_plug_hangs_out_of_the_connector_it_was_last_in_and_is_where_the_run_ends()
    {
        var (cable, connectors) = ThreePlugCable();
        cable.Plugs[Last].Unplug();

        var place = CablePlace.Of(cable.Plugs[Last], PointOf)!.Value;

        Assert.True(place.Point.DistanceTo(PointOf(connectors[Last]).Point + (Vector3.Up * CablePlace.LooseLift)) < Tolerance);
        Assert.Equal(Vector3.Up, place.Normal);
        Assert.Equal(place.Point, CablePlace.JobFor(cable, Radius, PointOf)!.Legs[1].To);
    }

    [Fact]
    public void A_cable_that_arrived_loose_has_every_plug_hanging_by_the_connector_it_belongs_in()
    {
        var cable = new Cable("lead", "Lead", [ConnectorKinds.P8, ConnectorKinds.P8]);
        var home = new Connector("a", ConnectorKinds.P8, isSource: true);
        cable.Plugs[0].WireTo(home);

        Assert.NotNull(CablePlace.Of(cable.Plugs[0], PointOf));
        Assert.Null(CablePlace.Of(cable.Plugs[1], PointOf));
        Assert.Null(CablePlace.JobFor(cable, Radius, PointOf));
    }

    [Fact]
    public void Arguments_are_checked()
    {
        var (cable, _) = ThreePlugCable();

        Assert.Throws<ArgumentNullException>(() => CablePlace.Of(null!, PointOf));
        Assert.Throws<ArgumentNullException>(() => CablePlace.Of(cable.Plugs[0], null!));
        Assert.Throws<ArgumentNullException>(() => CablePlace.JobFor(null!, Radius, PointOf));
        Assert.Throws<ArgumentNullException>(() => cable.Plugs[0].WireTo(null!));
    }

    [Fact]
    public void A_plug_remembers_the_connector_it_was_last_in_after_it_comes_out()
    {
        var (cable, connectors) = ThreePlugCable();

        cable.Plugs[1].Unplug();

        Assert.Same(connectors[1], cable.Plugs[1].Home);
    }

    [Theory]
    [InlineData("p8", false)]
    [InlineData("drive-power", false)]
    [InlineData("disk-ribbon", true)]
    [InlineData("floppy-ribbon", true)]
    public void A_ribbon_needs_a_share_of_its_width_and_a_lead_half_of_it(string id, bool ribbon)
    {
        var type = CableTestData.Types.Single(type => type.Id == id);

        Assert.Equal(ribbon, type.IsRibbon);
        Assert.Equal((float)(type.Width * (ribbon ? CableType.RibbonClearanceShare : HalfWidth)), type.ClearanceRadius, Tolerance);
    }
}
