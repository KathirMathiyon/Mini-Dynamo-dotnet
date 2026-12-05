using MiniDynamo.Core.Hashing;
using MiniDynamo.Core.Models;
using MiniDynamo.Core.Versioning;

namespace MiniDynamo.Core.Cluster;

public class ClockedMiniDynamoCluster
{
    private readonly ConsistentHashRing _ring;

    private readonly Dictionary<
        string,
        ClockedDynamoNode> _nodes;

    private readonly int _replicationFactor;
    private readonly int _writeQuorum;
    private readonly int _readQuorum;

    public ClockedMiniDynamoCluster(
        ConsistentHashRing ring,
        IEnumerable<ClockedDynamoNode> nodes,
        int replicationFactor,
        int writeQuorum,
        int readQuorum)
    {
        ValidateConfiguration(
            replicationFactor,
            writeQuorum,
            readQuorum);

        _ring = ring;

        _nodes = nodes.ToDictionary(
            node => node.Name);

        _replicationFactor = replicationFactor;
        _writeQuorum = writeQuorum;
        _readQuorum = readQuorum;
    }

    public async Task<ClockedWriteResult> PutAsync(
    string key,
    byte[] data,
    VectorClock? clientContext = null)
    {
        List<string> preferredNodes =
            _ring.GetPreferenceList(
                key,
                _replicationFactor);

        List<string> allNodesClockwise =
            _ring.GetAllNodesClockwise(key);

        string coordinatorName =
            preferredNodes[0];

        VectorClock newClock =
            (clientContext ?? new VectorClock())
            .Increment(coordinatorName);

        var value = new ClockedValue(
            data,
            newClock);

        int successfulWrites = 0;
        int hintsCreated = 0;

        var usedNodes = new HashSet<string>();

        foreach (string preferredNodeName
                 in preferredNodes)
        {
            ClockedDynamoNode preferredNode =
                _nodes[preferredNodeName];

            if (preferredNode.IsAvailable)
            {
                await preferredNode.Store.PutAsync(
                    key,
                    value);

                usedNodes.Add(preferredNodeName);
                successfulWrites++;

                continue;
            }

            ClockedDynamoNode? fallbackNode =
                FindFallbackNode(
                    allNodesClockwise,
                    preferredNodes,
                    usedNodes);

            if (fallbackNode == null)
            {
                continue;
            }

            await fallbackNode.Store.PutAsync(
                key,
                value);

            fallbackNode.AddHint(
                new HintedValue(
                    key,
                    preferredNodeName,
                    value));

            usedNodes.Add(fallbackNode.Name);
            successfulWrites++;
            hintsCreated++;
        }

        return new ClockedWriteResult(
            successfulWrites,
            _writeQuorum,
            newClock,
            hintsCreated);
    }

    public async Task<ClockedReadResult> GetAsync(
        string key)
    {
        List<string> replicaNames =
            _ring.GetPreferenceList(
                key,
                _replicationFactor);

        var collectedValues =
            new List<ClockedValue>();

        int successfulResponses = 0;

        foreach (string nodeName in replicaNames)
        {
            ClockedDynamoNode node =
                _nodes[nodeName];

            if (!node.IsAvailable)
            {
                continue;
            }

            IReadOnlyList<ClockedValue> values =
                await node.Store.GetAsync(key);

            successfulResponses++;

            collectedValues.AddRange(values);
        }

        if (successfulResponses < _readQuorum)
        {
            return new ClockedReadResult(
                Array.Empty<ClockedValue>(),
                successfulResponses,
                _readQuorum);
        }

        IReadOnlyList<ClockedValue> resolvedValues =
            RemoveDominatedVersions(
                collectedValues);

        return new ClockedReadResult(
            resolvedValues,
            successfulResponses,
            _readQuorum);
    }

    public async Task<ClockedWriteResult>
        ResolveConflictAsync(
            string key,
            byte[] resolvedData,
            IReadOnlyList<ClockedValue> siblings)
    {
        if (siblings.Count < 2)
        {
            throw new ArgumentException(
                "At least two siblings are required.");
        }

        VectorClock mergedClock =
            siblings[0].Clock;

        foreach (ClockedValue sibling
                 in siblings.Skip(1))
        {
            mergedClock =
                mergedClock.Merge(
                    sibling.Clock);
        }

        return await PutAsync(
            key,
            resolvedData,
            mergedClock);
    }

    public ClockedDynamoNode GetNode(
        string nodeName)
    {
        return _nodes[nodeName];
    }

    public List<string> GetReplicaNodes(
        string key)
    {
        return _ring.GetPreferenceList(
            key,
            _replicationFactor);
    }

    private static IReadOnlyList<ClockedValue>
        RemoveDominatedVersions(
            IReadOnlyList<ClockedValue> values)
    {
        var uniqueValues =
            values.DistinctBy(value =>
                CreateClockSignature(value.Clock))
            .ToList();

        var survivors =
            new List<ClockedValue>();

        foreach (ClockedValue candidate
                 in uniqueValues)
        {
            bool isDominated =
                uniqueValues.Any(other =>
                {
                    if (ReferenceEquals(
                        candidate,
                        other))
                    {
                        return false;
                    }

                    return candidate.Clock.Compare(
                        other.Clock)
                        == ClockRelation.Before;
                });

            if (!isDominated)
            {
                survivors.Add(candidate);
            }
        }

        return survivors;
    }

    private static string CreateClockSignature(
        VectorClock clock)
    {
        return string.Join(
            "|",
            clock.Versions
                .OrderBy(item => item.Key)
                .Select(item =>
                    $"{item.Key}:{item.Value}"));
    }

    private static void ValidateConfiguration(
        int replicationFactor,
        int writeQuorum,
        int readQuorum)
    {
        if (replicationFactor <= 0)
        {
            throw new ArgumentException(
                "Replication factor must be positive.");
        }

        if (writeQuorum <= 0 ||
            writeQuorum > replicationFactor)
        {
            throw new ArgumentException(
                "Invalid write quorum.");
        }

        if (readQuorum <= 0 ||
            readQuorum > replicationFactor)
        {
            throw new ArgumentException(
                "Invalid read quorum.");
        }
    }

    private ClockedDynamoNode? FindFallbackNode(
    IEnumerable<string> allNodesClockwise,
    IReadOnlyCollection<string> preferredNodes,
    IReadOnlySet<string> usedNodes)
    {
        foreach (string nodeName in allNodesClockwise)
        {
            if (preferredNodes.Contains(nodeName))
            {
                continue;
            }

            if (usedNodes.Contains(nodeName))
            {
                continue;
            }

            ClockedDynamoNode node =
                _nodes[nodeName];

            if (node.IsAvailable)
            {
                return node;
            }
        }

        return null;
    }

    public async Task<int> ReplayHintsAsync()
    {
        int deliveredHints = 0;

        foreach (ClockedDynamoNode fallbackNode
                 in _nodes.Values)
        {
            HintedValue[] hints =
                fallbackNode.Hints.ToArray();

            foreach (HintedValue hint in hints)
            {
                ClockedDynamoNode intendedNode =
                    _nodes[hint.IntendedNode];

                if (!intendedNode.IsAvailable)
                {
                    continue;
                }

                await intendedNode.Store.PutAsync(
                    hint.Key,
                    hint.Value);

                fallbackNode.RemoveHint(hint);
                deliveredHints++;
            }
        }

        return deliveredHints;
    }

    public int GetTotalHintCount()
    {
        return _nodes.Values
            .Sum(node => node.Hints.Count);
    }
}