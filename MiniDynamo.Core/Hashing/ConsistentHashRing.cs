namespace MiniDynamo.Core.Hashing;

public class ConsistentHashRing
{
    private readonly SortedDictionary<uint, string> _ring = new();

    private readonly int _virtualNodeCount;

    public int PositionCount => _ring.Count;

    public ConsistentHashRing(int virtualNodeCount = 100)
    {
        if (virtualNodeCount <= 0)
        {
            throw new ArgumentException(
                "Virtual node count must be greater than zero.");
        }

        _virtualNodeCount = virtualNodeCount;
    }

    public void AddNode(string nodeName)
    {
        for (int i = 0; i < _virtualNodeCount; i++)
        {
            string virtualNodeName = $"{nodeName}#{i}";

            uint virtualNodeHash = StableHash.GetHash(virtualNodeName);

            _ring[virtualNodeHash] = nodeName;
        }
    }

    public void RemoveNode(string nodeName)
    {
        for (int i = 0; i < _virtualNodeCount; i++)
        {
            string virtualNodeName = $"{nodeName}#{i}";

            uint virtualNodeHash = StableHash.GetHash(virtualNodeName);

            _ring.Remove(virtualNodeHash);
        }
    }

    public string GetNode(string key)
    {
        if (_ring.Count == 0)
        {
            throw new InvalidOperationException(
                "The hash ring does not contain any nodes.");
        }

        uint keyHash = StableHash.GetHash(key);

        foreach (var position in _ring)
        {
            if (position.Key >= keyHash)
            {
                return position.Value;
            }
        }

        return _ring.First().Value;
    }
}