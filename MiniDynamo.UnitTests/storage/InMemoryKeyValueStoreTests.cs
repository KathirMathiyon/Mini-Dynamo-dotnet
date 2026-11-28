using System.Text;
using MiniDynamo.Core.Models;
using MiniDynamo.Storage.InMemory;

namespace MiniDynamo.UnitTests.Storage;

public class InMemoryKeyValueStoreTests
{
    [Fact]
    public async Task Put_ShouldStoreValue()
    {
        var store = new InMemoryKeyValueStore();

        var value = new VersionedValue(
            Encoding.UTF8.GetBytes("ACTIVE"),
            1);

        await store.PutAsync("loan-101", value);

        var result = await store.GetAsync("loan-101");

        Assert.NotNull(result);
        Assert.Equal(1, result.Version);

        var text = Encoding.UTF8.GetString(result.Data);

        Assert.Equal("ACTIVE", text);
    }

    [Fact]
    public async Task NewerVersion_ShouldWin()
    {
        var store = new InMemoryKeyValueStore();

        var oldValue = new VersionedValue(
            Encoding.UTF8.GetBytes("PENDING"),
            1);

        var newValue = new VersionedValue(
            Encoding.UTF8.GetBytes("ACTIVE"),
            2);

        await store.PutAsync("loan-101", oldValue);
        await store.PutAsync("loan-101", newValue);

        var result = await store.GetAsync("loan-101");

        Assert.Equal(2, result!.Version);

        var text = Encoding.UTF8.GetString(result.Data);

        Assert.Equal("ACTIVE", text);
    }

    [Fact]
    public async Task OlderVersion_ShouldNotWin()
    {
        var store = new InMemoryKeyValueStore();

        var newValue = new VersionedValue(
            Encoding.UTF8.GetBytes("ACTIVE"),
            2);

        var oldValue = new VersionedValue(
            Encoding.UTF8.GetBytes("PENDING"),
            1);

        await store.PutAsync("loan-101", newValue);

        // Old write arrives late
        await store.PutAsync("loan-101", oldValue);

        var result = await store.GetAsync("loan-101");

        Assert.Equal(2, result!.Version);

        var text = Encoding.UTF8.GetString(result.Data);

        Assert.Equal("ACTIVE", text);
    }

    [Fact]
    public async Task Delete_ShouldCreateTombstone()
    {
        var store = new InMemoryKeyValueStore();

        var value = new VersionedValue(
            Encoding.UTF8.GetBytes("ACTIVE"),
            1);

        await store.PutAsync("loan-101", value);

        await store.DeleteAsync("loan-101", 2);

        var result = await store.GetAsync("loan-101");

        Assert.NotNull(result);

        Assert.True(result.IsDeleted);
        Assert.Equal(2, result.Version);
    }

    [Fact]
    public async Task ConcurrentWrites_HighestVersionShouldWin()
    {
        var store = new InMemoryKeyValueStore();

        var tasks = new List<Task>();

        for (int version = 1; version <= 100; version++)
        {
            var value = new VersionedValue(
                Encoding.UTF8.GetBytes($"VALUE-{version}"),
                version);

            tasks.Add(store.PutAsync("loan-101", value));
        }

        await Task.WhenAll(tasks);

        var result = await store.GetAsync("loan-101");

        Assert.NotNull(result);
        Assert.Equal(100, result.Version);
    }
}
