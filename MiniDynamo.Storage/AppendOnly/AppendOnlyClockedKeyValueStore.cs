using System.Collections.Concurrent;
using System.Text.Json;
using MiniDynamo.Core.Abstractions;
using MiniDynamo.Core.Models;
using MiniDynamo.Core.Versioning;

namespace MiniDynamo.Storage.AppendOnly;

public class AppendOnlyClockedKeyValueStore
    : IClockedKeyValueStore, IDisposable
{
    private readonly string _logFilePath;

    private readonly ConcurrentDictionary<
        string,
        IReadOnlyList<ClockedValue>> _store = new();

    private readonly SemaphoreSlim _writeLock =
        new(1, 1);

    private bool _disposed;

    public AppendOnlyClockedKeyValueStore(
        string logFilePath)
    {
        if (string.IsNullOrWhiteSpace(logFilePath))
        {
            throw new ArgumentException(
                "Log file path is required.",
                nameof(logFilePath));
        }

        _logFilePath = logFilePath;

        string? directory =
            Path.GetDirectoryName(logFilePath);

        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        RecoverFromLog();
    }

    public async Task PutAsync(
        string key,
        ClockedValue value)
    {
        ThrowIfDisposed();
        ValidateKey(key);
        ArgumentNullException.ThrowIfNull(value);

        var record = new StorageLogRecord
        {
            Key = key,
            Data = Convert.ToBase64String(
                value.Data),
            Clock = value.Clock.Versions
                .ToDictionary(
                    item => item.Key,
                    item => item.Value),
            IsDeleted = value.IsDeleted
        };

        string json =
            JsonSerializer.Serialize(record);

        await _writeLock.WaitAsync();

        try
        {
            await File.AppendAllTextAsync(
                _logFilePath,
                json + Environment.NewLine);

            ApplyValue(key, value);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public Task<IReadOnlyList<ClockedValue>>
        GetAsync(string key)
    {
        ThrowIfDisposed();
        ValidateKey(key);

        if (_store.TryGetValue(
            key,
            out IReadOnlyList<ClockedValue>? values))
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

    private void RecoverFromLog()
    {
        if (!File.Exists(_logFilePath))
        {
            return;
        }

        foreach (string line in File.ReadLines(
                     _logFilePath))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            StorageLogRecord? record =
                JsonSerializer.Deserialize<
                    StorageLogRecord>(line);

            if (record == null)
            {
                continue;
            }

            VectorClock clock =
                VectorClock.FromVersions(
                    record.Clock);

            var value = new ClockedValue(
                Convert.FromBase64String(
                    record.Data),
                clock,
                record.IsDeleted);

            ApplyValue(record.Key, value);
        }
    }

    private void ApplyValue(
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

    private static void ValidateKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException(
                "Key cannot be empty.",
                nameof(key));
        }
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(
            _disposed,
            this);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _writeLock.Dispose();
        _disposed = true;
    }
}