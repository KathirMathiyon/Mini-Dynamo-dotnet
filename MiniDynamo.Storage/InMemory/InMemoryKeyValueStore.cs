using System.Collections.Concurrent;
using MiniDynamo.Core.Abstractions;
using MiniDynamo.Core.Models;

namespace MiniDynamo.Storage.InMemory;

public class InMemoryKeyValueStore : IKeyValueStore
{
    private readonly ConcurrentDictionary<string, VersionedValue> _store = new();

    public Task PutAsync(string key, VersionedValue value)
    {
        _store.AddOrUpdate(key,value,(key, oldValue) =>
            {
                if (value.Version > oldValue.Version)
                {
                    return value;
                }

                return oldValue;
            });

        return Task.CompletedTask;
    }

    public Task<VersionedValue?> GetAsync(string key)
    {
        _store.TryGetValue(key, out var value);

        return Task.FromResult(value);
    }

    public Task DeleteAsync(string key, int version)
    {
        var tombstone = new VersionedValue(Array.Empty<byte>(),version);

        tombstone.IsDeleted = true;

        return PutAsync(key, tombstone);
    }
}