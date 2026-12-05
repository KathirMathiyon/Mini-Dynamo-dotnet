using MiniDynamo.Core.Hashing;
using MiniDynamo.Core.Models;

namespace MiniDynamo.Core.Cluster;

public class MiniDynamoCluster
{
    private readonly ConsistentHashRing _ring;

    private readonly Dictionary<string, DynamoNode> _nodes;

    private readonly int _replicationFactor;

    private readonly int _writeQuorum;
    private readonly int _readQuorum;


    public MiniDynamoCluster(ConsistentHashRing ring,IEnumerable<DynamoNode> nodes,int replicationFactor,int writeQuorum, int readQuorum)
    {
        if (replicationFactor <= 0)
        {
            throw new ArgumentException(
                "Replication factor must be greater than zero.");
        }

        if (writeQuorum <= 0)
        {
            throw new ArgumentException(
                "Write quorum must be greater than zero.");
        }

        if (writeQuorum > replicationFactor)
        {
            throw new ArgumentException(
                "Write quorum cannot exceed replication factor.");
        }

        if (readQuorum <= 0 || readQuorum > replicationFactor)
        {
            throw new ArgumentException(
                "Read quorum must be between 1 and the replication factor.");
        }

        _ring = ring;

        _nodes = nodes.ToDictionary(node => node.Name);

        _replicationFactor = replicationFactor;

        _writeQuorum = writeQuorum;

        _readQuorum = readQuorum;
    }

    public async Task<WriteResult> PutAsync(string key,VersionedValue value)
    {
        var replicaNames =_ring.GetPreferenceList(key,_replicationFactor);

        int successfulWrites = 0;

        foreach (string nodeName in replicaNames)
        {
            DynamoNode node = _nodes[nodeName];

            if (!node.IsAvailable)
            {
                continue;
            }

            await node.Store.PutAsync(key, value);

            successfulWrites++;
        }

        return new WriteResult(successfulWrites,_writeQuorum);
    }

    public List<string> GetReplicaNodes(string key)
    {
        return _ring.GetPreferenceList(key,_replicationFactor);
    }

    public DynamoNode GetNode(string nodeName)
    {
        return _nodes[nodeName];
    }

    public async Task<ReadResult> GetAsync(string key)
    {
        var replicaNames = _ring.GetPreferenceList(key,_replicationFactor);

        var responses = new List<(DynamoNode Node, VersionedValue? Value)>();

        foreach (string nodeName in replicaNames)
        {
            DynamoNode node = _nodes[nodeName];

            if (!node.IsAvailable)
            {
                continue;
            }

            VersionedValue? value = await node.Store.GetAsync(key);

            responses.Add((node, value));
        }

        if (responses.Count < _readQuorum)
        {
            return new ReadResult(
                value: null,
                successfulResponses: responses.Count,
                requiredResponses: _readQuorum,
                repairedReplicas: 0);
        }

        VersionedValue? latestValue = responses
                                    .Where(response => response.Value != null)
                                    .Select(response => response.Value!)
                                    .OrderByDescending(value => value.Version)
                                    .FirstOrDefault();

        if (latestValue == null)
        {
            return new ReadResult(
                value: null,
                successfulResponses: responses.Count,
                requiredResponses: _readQuorum,
                repairedReplicas: 0);
        }

        int repairedReplicas = 0;

        foreach (var response in responses)
        {
            bool isMissing = response.Value == null;

            bool isStale = response.Value != null && response.Value.Version < latestValue.Version;

            if (isMissing || isStale)
            {
                await response.Node.Store.PutAsync(key, latestValue);

                repairedReplicas++;
            }
        }

        return new ReadResult(
            value: latestValue,
            successfulResponses: responses.Count,
            requiredResponses: _readQuorum,
            repairedReplicas: repairedReplicas);
    }
}