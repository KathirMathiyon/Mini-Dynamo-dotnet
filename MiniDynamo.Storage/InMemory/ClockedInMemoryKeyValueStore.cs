using System.Collections.Concurrent;
using MiniDynamo.Core.Abstractions;
using MiniDynamo.Core.Models;
using MiniDynamo.Core.Versioning;

namespace MiniDynamo.Storage.InMemory;

public class ClockedInMemoryKeyValueStore
    : IClockedKeyValueStore
{
    private readonly ConcurrentDictionary<
        string,
        IReadOnlyList<ClockedValue>> _store = new();

    public Task PutAsync(
        string key,
        ClockedValue incomingValue)
    {
        _store.AddOrUpdate(
            key,
            _ => new[] { incomingValue },
            (_, existingValues) =>
                ResolveVersions(
                    existingValues,
                    incomingValue));

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ClockedValue>> GetAsync(
        string key)
    {
        if (_store.TryGetValue(
            key,
            out var values))
        {
            return Task.FromResult(values);
        }

        return Task.FromResult<IReadOnlyList<ClockedValue>>(
            Array.Empty<ClockedValue>());
    }

    public Task DeleteAsync(
        string key,
        VectorClock clock)
    {
        var tombstone = new ClockedValue(
            data: Array.Empty<byte>(),
            clock: clock,
            isDeleted: true);

        return PutAsync(key, tombstone);
    }

    private static IReadOnlyList<ClockedValue>
     ResolveVersions(
         IReadOnlyList<ClockedValue> existingValues,
         ClockedValue incomingValue)
    {
        bool incomingIsStale =
            existingValues.Any(existingValue =>
                incomingValue.Clock.Compare(
                    existingValue.Clock)
                == ClockRelation.Before);

        if (incomingIsStale)
        {
            return existingValues;
        }

        var survivingValues =
            existingValues
                .Where(existingValue =>
                {
                    ClockRelation relation =
                        incomingValue.Clock.Compare(
                            existingValue.Clock);

                    return relation ==
                           ClockRelation.Concurrent;
                })
                .ToList();

        survivingValues.Add(incomingValue);

        return survivingValues;
    }
}