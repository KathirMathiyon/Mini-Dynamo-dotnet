using MiniDynamo.Core.Versioning;

namespace MiniDynamo.UnitTests.Versioning;

public class VectorClockTests
{
    [Fact]
    public void Increment_ShouldIncreaseNodeVersion()
    {
        var clock = new VectorClock();

        VectorClock updated =
            clock.Increment("Node-A");

        Assert.Equal(
            0,
            clock.GetVersion("Node-A"));

        Assert.Equal(
            1,
            updated.GetVersion("Node-A"));
    }

    [Fact]
    public void Compare_SameClocks_ShouldReturnEqual()
    {
        VectorClock first = new VectorClock()
            .Increment("Node-A");

        VectorClock second = new VectorClock()
            .Increment("Node-A");

        Assert.Equal(
            ClockRelation.Equal,
            first.Compare(second));
    }

    [Fact]
    public void Compare_NewerClock_ShouldReturnAfter()
    {
        VectorClock oldClock = new VectorClock()
            .Increment("Node-A");

        VectorClock newClock =
            oldClock.Increment("Node-A");

        Assert.Equal(
            ClockRelation.After,
            newClock.Compare(oldClock));
    }

    [Fact]
    public void Compare_OlderClock_ShouldReturnBefore()
    {
        VectorClock oldClock = new VectorClock()
            .Increment("Node-A");

        VectorClock newClock =
            oldClock.Increment("Node-A");

        Assert.Equal(
            ClockRelation.Before,
            oldClock.Compare(newClock));
    }

    [Fact]
    public void Compare_IndependentWrites_ShouldReturnConcurrent()
    {
        VectorClock first = new VectorClock()
            .Increment("Node-A");

        VectorClock second = new VectorClock()
            .Increment("Node-B");

        Assert.Equal(
            ClockRelation.Concurrent,
            first.Compare(second));
    }

    [Fact]
    public void Merge_ShouldKeepHighestVersionForEachNode()
    {
        VectorClock first = new VectorClock()
            .Increment("Node-A")
            .Increment("Node-A")
            .Increment("Node-B");

        VectorClock second = new VectorClock()
            .Increment("Node-A")
            .Increment("Node-B")
            .Increment("Node-B");

        VectorClock merged =
            first.Merge(second);

        Assert.Equal(
            2,
            merged.GetVersion("Node-A"));

        Assert.Equal(
            2,
            merged.GetVersion("Node-B"));
    }
}