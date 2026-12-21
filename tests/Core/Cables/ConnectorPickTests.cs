using System;
using PcShop.Core.Cables;
using PcShop.Domain.Cables;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>Which connector a drop meant (change 0038, R3): the outlets of the supply are a few millimetres apart, so the pick looks at kind and freeness, not only at distance.</summary>
public class ConnectorPickTests
{
    // Distances in metres from the click: well inside the reach, a few millimetres further, and beyond it.
    private const float Close = 0.002f;
    private const float Further = 0.006f;
    private const float Far = 0.02f;

    private static Connector Of(string kind, bool taken)
    {
        var connector = new Connector(kind + (taken ? "-taken" : "-free"), kind, isSource: false);
        if (taken)
        {
            var cable = new Cable("c", "C", [kind, kind]);
            cable.Plugs[0].TryPlugIn(connector);
        }

        return connector;
    }

    [Fact]
    public void The_nearest_free_connector_of_the_plugs_own_kind_wins_over_a_nearer_one_of_another_kind()
    {
        var wrong = Of(ConnectorKinds.P9, taken: false);
        var right = Of(ConnectorKinds.P8, taken: false);

        Assert.Same(right, ConnectorPick.Choose(ConnectorKinds.P8, [new ConnectorCandidate(wrong, Close), new ConnectorCandidate(right, Further)]));
    }

    [Fact]
    public void A_free_connector_of_the_kind_wins_over_a_nearer_taken_one_and_a_taken_one_over_another_kind()
    {
        var taken = Of(ConnectorKinds.P8, taken: true);
        var free = Of(ConnectorKinds.P8, taken: false);
        var wrong = Of(ConnectorKinds.P9, taken: false);

        Assert.Same(free, ConnectorPick.Choose(ConnectorKinds.P8, [new ConnectorCandidate(taken, Close), new ConnectorCandidate(free, Further)]));
        Assert.Same(taken, ConnectorPick.Choose(ConnectorKinds.P8, [new ConnectorCandidate(wrong, Close), new ConnectorCandidate(taken, Further)]));
    }

    [Fact]
    public void With_only_another_kind_in_reach_that_connector_is_meant_so_that_the_drop_is_refused()
    {
        var wrong = Of(ConnectorKinds.P9, taken: false);

        Assert.Same(wrong, ConnectorPick.Choose(ConnectorKinds.P8, [new ConnectorCandidate(wrong, Further)]));
    }

    [Fact]
    public void A_connector_beyond_the_reach_is_not_meant_and_none_at_all_gives_none()
    {
        var far = Of(ConnectorKinds.P8, taken: false);

        Assert.Null(ConnectorPick.Choose(ConnectorKinds.P8, [new ConnectorCandidate(far, Far)]));
        Assert.Null(ConnectorPick.Choose(ConnectorKinds.P8, []));
        Assert.Throws<ArgumentNullException>(() => ConnectorPick.Choose(ConnectorKinds.P8, null!));
        Assert.Throws<ArgumentException>(() => ConnectorPick.Choose("", []));
    }
}
