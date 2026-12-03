using MiniDynamo.Core.Hashing;
using MiniDynamo.Core.Models;

namespace MiniDynamo.Core.Cluster;

public class MiniDynamoCluster
{
    private readonly ConsistentHashRing _ring;

    private readonly Dictionary<string, DynamoNode> _nodes;

    private readonly int _replicationFactor;

    private readonly int _writeQuorum;


    public MiniDynamoCluster(ConsistentHashRing ring,IEnumerable<DynamoNode> nodes,int replicationFactor,int writeQuorum)
    {
        _ring = ring;

        _nodes = nodes.ToDictionary(node => node.Name);

        _replicationFactor = replicationFactor;

        _writeQuorum = writeQuorum;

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
}