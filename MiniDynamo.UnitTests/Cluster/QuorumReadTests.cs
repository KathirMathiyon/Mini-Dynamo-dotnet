using System.Text;
using MiniDynamo.Core.Cluster;
using MiniDynamo.Core.Hashing;
using MiniDynamo.Core.Models;
using MiniDynamo.Storage.InMemory;

namespace MiniDynamo.UnitTests.Cluster;

public class QuorumReadTests
{
    private static (
        MiniDynamoCluster Cluster,
        ConsistentHashRing Ring,
        List<DynamoNode> Nodes)
        CreateCluster()
    {
        var ring =
            new ConsistentHashRing(
                virtualNodeCount: 100);

        var nodes = new List<DynamoNode>();

        for (int i = 1; i <= 5; i++)
        {
            string nodeName = $"Node-{i}";

            var node = new DynamoNode(
                nodeName,
                new InMemoryKeyValueStore());

            nodes.Add(node);
            ring.AddNode(nodeName);
        }

        var cluster = new MiniDynamoCluster(
            ring,
            nodes,
            replicationFactor: 3,
            writeQuorum: 2,
            readQuorum: 2);

        return (cluster, ring, nodes);
    }

    private static VersionedValue CreateValue(
        string text,
        int version)
    {
        return new VersionedValue(
            Encoding.UTF8.GetBytes(text),
            version);
    }

    private static string ReadText(
        VersionedValue value)
    {
        return Encoding.UTF8.GetString(
            value.Data);
    }

    [Fact]
    public async Task Get_WithEnoughResponses_ShouldSucceed()
    {
        var setup = CreateCluster();

        var value =
            CreateValue("ACTIVE", version: 1);

        await setup.Cluster.PutAsync(
            "loan-101",
            value);

        ReadResult result =
            await setup.Cluster.GetAsync(
                "loan-101");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);

        Assert.Equal(
            "ACTIVE",
            ReadText(result.Value));

        Assert.True(
            result.SuccessfulResponses >= 2);

        Assert.Equal(
            2,
            result.RequiredResponses);
    }

    [Fact]
    public async Task Get_WithOnlyOneAvailableReplica_ShouldFail()
    {
        var setup = CreateCluster();

        var value =
            CreateValue("ACTIVE", version: 1);

        await setup.Cluster.PutAsync(
            "loan-101",
            value);

        var replicaNames =
            setup.Cluster.GetReplicaNodes(
                "loan-101");

        setup.Cluster
            .GetNode(replicaNames[0])
            .Stop();

        setup.Cluster
            .GetNode(replicaNames[1])
            .Stop();

        ReadResult result =
            await setup.Cluster.GetAsync(
                "loan-101");

        Assert.False(result.IsSuccess);

        Assert.Equal(
            1,
            result.SuccessfulResponses);

        Assert.Equal(
            2,
            result.RequiredResponses);
    }

    [Fact]
    public async Task Get_WithStaleReplica_ShouldReturnLatestValueAndRepairReplica()
    {
        var setup = CreateCluster();

        string key = "loan-101";

        var replicaNames =
            setup.Cluster.GetReplicaNodes(key);

        DynamoNode firstReplica =
            setup.Cluster.GetNode(replicaNames[0]);

        DynamoNode secondReplica =
            setup.Cluster.GetNode(replicaNames[1]);

        DynamoNode staleReplica =
            setup.Cluster.GetNode(replicaNames[2]);

        var oldValue =
            CreateValue("PENDING", version: 1);

        var newValue =
            CreateValue("ACTIVE", version: 2);

        await firstReplica.Store.PutAsync(
            key,
            newValue);

        await secondReplica.Store.PutAsync(
            key,
            newValue);

        await staleReplica.Store.PutAsync(
            key,
            oldValue);

        ReadResult result =
            await setup.Cluster.GetAsync(key);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);

        Assert.Equal(
            2,
            result.Value.Version);

        Assert.Equal(
            "ACTIVE",
            ReadText(result.Value));

        Assert.Equal(
            1,
            result.RepairedReplicas);

        VersionedValue? repairedValue =
            await staleReplica.Store.GetAsync(key);

        Assert.NotNull(repairedValue);

        Assert.Equal(
            2,
            repairedValue.Version);

        Assert.Equal(
            "ACTIVE",
            ReadText(repairedValue));
    }

    [Fact]
    public async Task Get_WithMissingReplica_ShouldRepairMissingCopy()
    {
        var setup = CreateCluster();

        string key = "loan-101";

        var replicaNames =
            setup.Cluster.GetReplicaNodes(key);

        DynamoNode firstReplica =
            setup.Cluster.GetNode(replicaNames[0]);

        DynamoNode secondReplica =
            setup.Cluster.GetNode(replicaNames[1]);

        DynamoNode missingReplica =
            setup.Cluster.GetNode(replicaNames[2]);

        var value =
            CreateValue("ACTIVE", version: 1);

        await firstReplica.Store.PutAsync(
            key,
            value);

        await secondReplica.Store.PutAsync(
            key,
            value);

        ReadResult result =
            await setup.Cluster.GetAsync(key);

        Assert.True(result.IsSuccess);

        Assert.Equal(
            1,
            result.RepairedReplicas);

        VersionedValue? repairedValue =
            await missingReplica.Store.GetAsync(key);

        Assert.NotNull(repairedValue);

        Assert.Equal(
            "ACTIVE",
            ReadText(repairedValue));
    }
}