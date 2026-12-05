using System.Text;
using MiniDynamo.Core.Models;
using MiniDynamo.Core.Versioning;
using MiniDynamo.Storage.InMemory;

namespace MiniDynamo.UnitTests.Storage;

public class ClockedStoreTests
{
    private static ClockedValue CreateValue(
        string text,
        VectorClock clock)
    {
        return new ClockedValue(
            Encoding.UTF8.GetBytes(text),
            clock);
    }

    private static string ReadText(
        ClockedValue value)
    {
        return Encoding.UTF8.GetString(
            value.Data);
    }

    [Fact]
    public async Task Put_FirstValue_ShouldStoreValue()
    {
        var store =
            new ClockedInMemoryKeyValueStore();

        VectorClock clock =
            new VectorClock()
                .Increment("Node-A");

        await store.PutAsync(
            "loan-101",
            CreateValue("ACTIVE", clock));

        var results =
            await store.GetAsync("loan-101");

        Assert.Single(results);
        Assert.Equal(
            "ACTIVE",
            ReadText(results[0]));
    }

    [Fact]
    public async Task Put_NewerClock_ShouldReplaceOlderValue()
    {
        var store =
            new ClockedInMemoryKeyValueStore();

        VectorClock oldClock =
            new VectorClock()
                .Increment("Node-A");

        VectorClock newClock =
            oldClock.Increment("Node-A");

        await store.PutAsync(
            "loan-101",
            CreateValue("PENDING", oldClock));

        await store.PutAsync(
            "loan-101",
            CreateValue("ACTIVE", newClock));

        var results =
            await store.GetAsync("loan-101");

        Assert.Single(results);
        Assert.Equal(
            "ACTIVE",
            ReadText(results[0]));

        Assert.Equal(
            2,
            results[0].Clock.GetVersion("Node-A"));
    }

    [Fact]
    public async Task Put_OlderClock_ShouldBeRejected()
    {
        var store =
            new ClockedInMemoryKeyValueStore();

        VectorClock oldClock =
            new VectorClock()
                .Increment("Node-A");

        VectorClock newClock =
            oldClock.Increment("Node-A");

        await store.PutAsync(
            "loan-101",
            CreateValue("ACTIVE", newClock));

        await store.PutAsync(
            "loan-101",
            CreateValue("PENDING", oldClock));

        var results =
            await store.GetAsync("loan-101");

        Assert.Single(results);
        Assert.Equal(
            "ACTIVE",
            ReadText(results[0]));
    }

    [Fact]
    public async Task Put_ConcurrentClocks_ShouldKeepBothSiblings()
    {
        var store =
            new ClockedInMemoryKeyValueStore();

        VectorClock nodeAClock =
            new VectorClock()
                .Increment("Node-A");

        VectorClock nodeBClock =
            new VectorClock()
                .Increment("Node-B");

        await store.PutAsync(
            "loan-101",
            CreateValue("ACTIVE", nodeAClock));

        await store.PutAsync(
            "loan-101",
            CreateValue("CLOSED", nodeBClock));

        var results =
            await store.GetAsync("loan-101");

        Assert.Equal(2, results.Count);

        var values = results
            .Select(ReadText)
            .ToList();

        Assert.Contains("ACTIVE", values);
        Assert.Contains("CLOSED", values);
    }

    [Fact]
    public async Task Put_EqualClock_ShouldReplaceDuplicate()
    {
        var store =
            new ClockedInMemoryKeyValueStore();

        VectorClock clock =
            new VectorClock()
                .Increment("Node-A");

        await store.PutAsync(
            "loan-101",
            CreateValue("PENDING", clock));

        await store.PutAsync(
            "loan-101",
            CreateValue("ACTIVE", clock));

        var results =
            await store.GetAsync("loan-101");

        Assert.Single(results);
        Assert.Equal(
            "ACTIVE",
            ReadText(results[0]));
    }

    [Fact]
    public async Task Delete_ShouldCreateClockedTombstone()
    {
        var store =
            new ClockedInMemoryKeyValueStore();

        VectorClock firstClock =
            new VectorClock()
                .Increment("Node-A");

        VectorClock deleteClock =
            firstClock.Increment("Node-A");

        await store.PutAsync(
            "loan-101",
            CreateValue("ACTIVE", firstClock));

        await store.DeleteAsync(
            "loan-101",
            deleteClock);

        var results =
            await store.GetAsync("loan-101");

        Assert.Single(results);
        Assert.True(results[0].IsDeleted);
        Assert.Empty(results[0].Data);
    }
}