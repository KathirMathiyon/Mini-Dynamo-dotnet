using MiniDynamo.Core.Abstractions;

namespace MiniDynamo.Core.Cluster;

public class ClockedDynamoNode
{
    private readonly List<HintedValue> _hints = new();

    public string Name { get; }

    public IClockedKeyValueStore Store { get; }

    public bool IsAvailable { get; private set; } = true;

    public IReadOnlyList<HintedValue> Hints =>
        _hints.AsReadOnly();

    public ClockedDynamoNode(
        string name,
        IClockedKeyValueStore store)
    {
        Name = name;
        Store = store;
    }

    public void Stop()
    {
        IsAvailable = false;
    }

    public void Start()
    {
        IsAvailable = true;
    }

    public void AddHint(HintedValue hint)
    {
        _hints.Add(hint);
    }

    public void RemoveHint(HintedValue hint)
    {
        _hints.Remove(hint);
    }
}