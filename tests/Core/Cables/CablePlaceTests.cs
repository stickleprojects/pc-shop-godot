using System;
using System.Linq;
using Godot;
using PcShop.Core.Cables;
using PcShop.Domain.Cables;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>Where a cable's plugs are, and the runs that follow (change 0038): plugged at their connectors' points, and the runs of the layout from where they belong.</summary>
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
    public void A_cable_that_is_removed_has_no_place_to_be_drawn_and_keeps_its_job_where_it_belongs()
    {
        var (cable, connectors) = ThreePlugCable();
        var plugged = CablePlace.JobFor(cable, Radius, PointOf)!;
        foreach (var plug in cable.Plugs)
        {
            plug.Unplug();
        }

        Assert.All(cable.Plugs, plug => Assert.Null(CablePlace.Of(plug, PointOf)));
        Assert.Equal(plugged.Legs, CablePlace.JobFor(cable, Radius, PointOf)!.Legs);
        Assert.Same(connectors[1], cable.Plugs[1].Home);
    }

    [Fact]
    public void A_cable_that_belongs_nowhere_has_no_job()
    {
        var cable = new Cable("lead", "Lead", [ConnectorKinds.DrivePower, ConnectorKinds.DrivePower]);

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

    [Theory]
    [InlineData("p8")]
    [InlineData("drive-power")]
    [InlineData("disk-ribbon")]
    [InlineData("floppy-ribbon")]
    public void A_cable_needs_half_its_width_each_side(string id)
    {
        var type = CableTestData.Types.Single(type => type.Id == id);

        Assert.Equal((float)(type.Width * HalfWidth), type.ClearanceRadius, Tolerance);
    }
}
