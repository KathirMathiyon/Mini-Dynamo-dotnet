using MiniDynamo.Core.Models;

namespace MiniDynamo.Core.Abstractions;

public interface IKeyValueStore
{
    Task PutAsync(string key, VersionedValue value);

    Task<VersionedValue?> GetAsync(string key);

    Task DeleteAsync(string key, int version);
}