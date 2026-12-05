using System.Text;
using MiniDynamo.Core.Models;
using MiniDynamo.Core.Versioning;
using MiniDynamo.Storage.AppendOnly;

namespace MiniDynamo.UnitTests.Storage;

public class AppendOnlyStoreTests
{
    private static string CreateLogPath()
    {
        string directory = Path.Combine(
            Path.GetTempPath(),
            "MiniDynamoTests",
            Guid.NewGuid().ToString());

        Directory.CreateDirectory(directory);

        return Path.Combine(
            directory,
            "data.log");
    }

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
    public async Task Put_ShouldAppendRecordToDisk()
    {
        string path = CreateLogPath();

        using var store = new AppendOnlyClockedKeyValueStore(
                path);

        VectorClock clock =
            new VectorClock()
                .Increment("Node-1");

        await store.PutAsync(
            "loan-101",
            CreateValue("ACTIVE", clock));

        Assert.True(File.Exists(path));

        string[] lines =
            await File.ReadAllLinesAsync(path);

        Assert.Single(lines);
    }

    [Fact]
    public async Task Restart_ShouldRecoverStoredValue()
    {
        string path = CreateLogPath();

        VectorClock clock =
            new VectorClock()
                .Increment("Node-1");

        using (var firstStore =
               new AppendOnlyClockedKeyValueStore(path))
        {
            await firstStore.PutAsync(
                "loan-101",
                CreateValue("ACTIVE", clock));
        }

        using var recoveredStore =
            new AppendOnlyClockedKeyValueStore(path);

        var values =
            await recoveredStore.GetAsync(
                "loan-101");

        Assert.Single(values);

        Assert.Equal(
            "ACTIVE",
            ReadText(values[0]));
    }

    [Fact]
    public async Task Restart_ShouldRecoverLatestVersion()
    {
        string path = CreateLogPath();

        VectorClock firstClock =
            new VectorClock()
                .Increment("Node-1");

        VectorClock secondClock =
            firstClock.Increment("Node-1");

        using (var firstStore =
               new AppendOnlyClockedKeyValueStore(path))
        {
            await firstStore.PutAsync(
                "loan-101",
                CreateValue(
                    "PENDING",
                    firstClock));

            await firstStore.PutAsync(
                "loan-101",
                CreateValue(
                    "ACTIVE",
                    secondClock));
        }

        using var recoveredStore =
            new AppendOnlyClockedKeyValueStore(path);

        var values =
            await recoveredStore.GetAsync(
                "loan-101");

        Assert.Single(values);

        Assert.Equal(
            "ACTIVE",
            ReadText(values[0]));

        Assert.Equal(
            2,
            values[0].Clock
                .GetVersion("Node-1"));
    }

    [Fact]
    public async Task Restart_ShouldRecoverConcurrentSiblings()
    {
        string path = CreateLogPath();

        var firstSibling =
            CreateValue(
                "ACTIVE",
                new VectorClock()
                    .Increment("Node-A"));

        var secondSibling =
            CreateValue(
                "CLOSED",
                new VectorClock()
                    .Increment("Node-B"));

        using (var firstStore =
               new AppendOnlyClockedKeyValueStore(path))
        {
            await firstStore.PutAsync(
                "loan-101",
                firstSibling);

            await firstStore.PutAsync(
                "loan-101",
                secondSibling);
        }

        using var recoveredStore =
            new AppendOnlyClockedKeyValueStore(path);

        var values =
            await recoveredStore.GetAsync(
                "loan-101");

        Assert.Equal(2, values.Count);

        var texts = values
            .Select(ReadText)
            .ToList();

        Assert.Contains("ACTIVE", texts);
        Assert.Contains("CLOSED", texts);
    }

    [Fact]
    public async Task Restart_ShouldRecoverTombstone()
    {
        string path = CreateLogPath();

        VectorClock firstClock =
            new VectorClock()
                .Increment("Node-1");

        VectorClock deleteClock =
            firstClock.Increment("Node-1");

        using (var firstStore =
               new AppendOnlyClockedKeyValueStore(path))
        {
            await firstStore.PutAsync(
                "loan-101",
                CreateValue(
                    "ACTIVE",
                    firstClock));

            await firstStore.DeleteAsync(
                "loan-101",
                deleteClock);
        }

        using var recoveredStore =
            new AppendOnlyClockedKeyValueStore(path);

        var values =
            await recoveredStore.GetAsync(
                "loan-101");

        Assert.Single(values);
        Assert.True(values[0].IsDeleted);
        Assert.Empty(values[0].Data);
    }

    [Fact]
    public async Task ConcurrentWrites_ShouldProduceValidLog()
    {
        string path = CreateLogPath();

        using (var store =
               new AppendOnlyClockedKeyValueStore(path))
        {
            var tasks = Enumerable
                .Range(1, 100)
                .Select(number =>
                {
                    VectorClock clock =
                        new VectorClock();

                    for (int i = 0;
                         i < number;
                         i++)
                    {
                        clock =
                            clock.Increment(
                                "Node-1");
                    }

                    return store.PutAsync(
                        "loan-101",
                        CreateValue(
                            $"VALUE-{number}",
                            clock));
                });

            await Task.WhenAll(tasks);
        }

        using var recoveredStore =
            new AppendOnlyClockedKeyValueStore(path);

        var values =
            await recoveredStore.GetAsync(
                "loan-101");

        Assert.Single(values);

        Assert.Equal(
            100,
            values[0].Clock
                .GetVersion("Node-1"));

        Assert.Equal(
            "VALUE-100",
            ReadText(values[0]));
    }
}