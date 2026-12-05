namespace MiniDynamo.Core.Hashing;

public class ConsistentHashRing
{
    private readonly SortedDictionary<uint, string> _ring = new();

    private readonly int _virtualNodeCount;

    private readonly HashSet<string> _physicalNodes = new();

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
        _physicalNodes.Add(nodeName);

        for (int i = 0; i < _virtualNodeCount; i++)
        {
            string virtualNodeName = $"{nodeName}#{i}";

            uint virtualNodeHash =
                StableHash.GetHash(virtualNodeName);

            _ring[virtualNodeHash] = nodeName;
        }
    }

    public void RemoveNode(string nodeName)
    {
        _physicalNodes.Remove(nodeName);

        for (int i = 0; i < _virtualNodeCount; i++)
        {
            string virtualNodeName = $"{nodeName}#{i}";

            uint virtualNodeHash =
                StableHash.GetHash(virtualNodeName);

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

    public List<string> GetPreferenceList(string key, int replicationFactor)
    {
        if (_ring.Count == 0)
        {
            throw new InvalidOperationException("The hash ring does not contain any nodes.");
        }

        if (replicationFactor <= 0)
        {
            throw new ArgumentException("Replication factor must be greater than zero.");
        }

        uint keyHash = StableHash.GetHash(key);

        var preferenceList = new List<string>();

        var clockwisePositions = _ring
            .Where(position => position.Key >= keyHash)
            .Concat(_ring.Where(position => position.Key < keyHash));

        foreach (var position in clockwisePositions)
        {
            string physicalNode = position.Value;

            if (!preferenceList.Contains(physicalNode))
            {
                preferenceList.Add(physicalNode);
            }

            if (preferenceList.Count == Math.Min(replicationFactor, _physicalNodes.Count))
            {
                break;
            }
        }

        return preferenceList;
    }

    public List<string> GetAllNodesClockwise(string key)
    {
        if (_ring.Count == 0)
        {
            throw new InvalidOperationException(
                "The hash ring does not contain any nodes.");
        }

        uint keyHash = StableHash.GetHash(key);

        var clockwisePositions = _ring
            .Where(position => position.Key >= keyHash)
            .Concat(
                _ring.Where(position => position.Key < keyHash));

        var physicalNodes = new List<string>();

        foreach (var position in clockwisePositions)
        {
            if (!physicalNodes.Contains(position.Value))
            {
                physicalNodes.Add(position.Value);
            }

            if (physicalNodes.Count == _physicalNodes.Count)
            {
                break;
            }
        }

        return physicalNodes;
    }
}