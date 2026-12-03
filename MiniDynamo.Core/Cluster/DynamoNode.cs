using MiniDynamo.Core.Abstractions;

namespace MiniDynamo.Core.Cluster;

public class DynamoNode
{
    public string Name { get; }

    public IKeyValueStore Store { get; }

    public bool IsAvailable { get; private set; } = true;

    public DynamoNode(string name,IKeyValueStore store)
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
}
