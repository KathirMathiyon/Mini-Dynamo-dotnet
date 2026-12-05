using MiniDynamo.Core.Models;
using MiniDynamo.Core.Versioning;

namespace MiniDynamo.Core.Abstractions;

public interface IClockedKeyValueStore
{
    Task PutAsync(
        string key,
        ClockedValue value);

    Task<IReadOnlyList<ClockedValue>> GetAsync(
        string key);

    Task DeleteAsync(
        string key,
        VectorClock clock);
}