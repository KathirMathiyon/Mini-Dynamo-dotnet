using System.Text;
using MiniDynamo.Core.Cluster;
using MiniDynamo.Core.Hashing;
using MiniDynamo.Core.Models;
using MiniDynamo.Storage.InMemory;

namespace MiniDynamo.UnitTests.Cluster;

public class ReplicationTests
{
    [Fact]
    public async Task Put_ShouldStoreValueOnThreeReplicas()
    {
        var ring = new ConsistentHashRing(virtualNodeCount: 100);

        var nodes = new List<DynamoNode>();

        for (int i = 1; i <= 5; i++)
        {
            string nodeName = $"Node-{i}";

            var node = new DynamoNode(nodeName,new InMemoryKeyValueStore());

            nodes.Add(node);

            ring.AddNode(nodeName);
        }

        var cluster = new MiniDynamoCluster(ring,nodes,replicationFactor: 3, writeQuorum: 2, readQuorum: 2);

        var value = new VersionedValue(Encoding.UTF8.GetBytes("ACTIVE"),version: 1);

        await cluster.PutAsync("loan-101",value);

        var replicas =ring.GetPreferenceList("loan-101",replicationFactor: 3);

        int copiesFound = 0;

        foreach (var node in nodes)
        {
            var storedValue =await node.Store.GetAsync("loan-101");

            if (storedValue != null)
            {
                copiesFound++;
            }
        }

        Assert.Equal(3, replicas.Count);
        Assert.Equal(3, copiesFound);
    }

    [Fact]
    public async Task Put_ShouldStoreValueOnlyOnPreferenceListNodes()
    {
        var ring = new ConsistentHashRing(
            virtualNodeCount: 100);

        var nodes = new List<DynamoNode>();

        for (int i = 1; i <= 5; i++)
        {
            string nodeName = $"Node-{i}";

            var node = new DynamoNode(nodeName,new InMemoryKeyValueStore());

            nodes.Add(node);
            ring.AddNode(nodeName);
        }

        var cluster = new MiniDynamoCluster(ring,nodes,replicationFactor: 3, writeQuorum: 2, readQuorum: 2);

        var value = new VersionedValue(Encoding.UTF8.GetBytes("ACTIVE"),version: 1);

        await cluster.PutAsync("loan-101",value);

        var replicas = ring.GetPreferenceList("loan-101",replicationFactor: 3);

        foreach (var node in nodes)
        {
            var storedValue = await node.Store.GetAsync("loan-101");

            if (replicas.Contains(node.Name))
            {
                Assert.NotNull(storedValue);
            }
            else
            {
                Assert.Null(storedValue);
            }
        }
    }

    [Fact]
    public async Task Put_WhenOneReplicaIsDown_ShouldWriteToRemainingReplicas()
    {
        var ring = new ConsistentHashRing(virtualNodeCount: 100);

        var nodes = new List<DynamoNode>();

        for (int i = 1; i <= 5; i++)
        {
            string nodeName = $"Node-{i}";

            var node = new DynamoNode(nodeName,new InMemoryKeyValueStore());

            nodes.Add(node);
            ring.AddNode(nodeName);
        }

        var cluster = new MiniDynamoCluster(ring,nodes,replicationFactor: 3, writeQuorum: 2, readQuorum: 2);

        var replicas = cluster.GetReplicaNodes("loan-101");

        // Simulate one preferred replica going down.
        var failedNode =cluster.GetNode(replicas[1]);

        failedNode.Stop();

        var value = new VersionedValue(Encoding.UTF8.GetBytes("ACTIVE"),version: 1);

        WriteResult result =await cluster.PutAsync("loan-101",value);

        Assert.Equal(2, result.SuccessfulWrites);
    }

    [Fact]
    public async Task Put_WhenTwoReplicasAreDown_ShouldWriteToOneReplica()
    {
        var ring = new ConsistentHashRing(virtualNodeCount: 100);

        var nodes = new List<DynamoNode>();

        for (int i = 1; i <= 5; i++)
        {
            string nodeName = $"Node-{i}";

            var node = new DynamoNode(nodeName,new InMemoryKeyValueStore());

            nodes.Add(node);
            ring.AddNode(nodeName);
        }

        var cluster = new MiniDynamoCluster(ring,nodes,replicationFactor: 3, writeQuorum: 2, readQuorum: 2);

        var replicas =cluster.GetReplicaNodes("loan-101");

        cluster.GetNode(replicas[0]).Stop();
        cluster.GetNode(replicas[1]).Stop();

        var value = new VersionedValue(Encoding.UTF8.GetBytes("ACTIVE"),version: 1);

        WriteResult result = await cluster.PutAsync("loan-101", value);

        Assert.Equal(1, result.SuccessfulWrites);
    }

    [Fact]
    public async Task Put_WithTwoAvailableReplicas_ShouldSucceed()
    {
        var ring = new ConsistentHashRing(100);

        var nodes = new List<DynamoNode>();

        for (int i = 1; i <= 5; i++)
        {
            string nodeName = $"Node-{i}";

            var node = new DynamoNode(nodeName,new InMemoryKeyValueStore());

            nodes.Add(node);
            ring.AddNode(nodeName);
        }

        var cluster = new MiniDynamoCluster(ring,nodes,replicationFactor: 3,writeQuorum: 2, readQuorum: 2);

        var replicas =cluster.GetReplicaNodes("loan-101");

        // One replica fails.
        cluster.GetNode(replicas[0]).Stop();

        var value = new VersionedValue(Encoding.UTF8.GetBytes("ACTIVE"),1);

        var result =await cluster.PutAsync("loan-101", value);

        Assert.True(result.IsSuccess);

        Assert.Equal(2,result.SuccessfulWrites);

        Assert.Equal(2,result.RequiredWrites);
    }
    [Fact]
    public async Task Put_WithOnlyOneAvailableReplica_ShouldFail()
    {
        var ring = new ConsistentHashRing(100);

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

        var replicas =
            cluster.GetReplicaNodes("loan-101");

        cluster
            .GetNode(replicas[0])
            .Stop();

        cluster
            .GetNode(replicas[1])
            .Stop();

        var value = new VersionedValue(
            Encoding.UTF8.GetBytes("ACTIVE"),
            1);

        var result =
            await cluster.PutAsync(
                "loan-101",
                value);

        Assert.False(result.IsSuccess);

        Assert.Equal(
            1,
            result.SuccessfulWrites);

        Assert.Equal(
            2,
            result.RequiredWrites);
    }

    [Fact]
    public async Task Put_WithAllReplicasAvailable_ShouldSucceed()
    {
        var ring = new ConsistentHashRing(100);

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

        var value = new VersionedValue(
            Encoding.UTF8.GetBytes("ACTIVE"),
            1);

        var result =
            await cluster.PutAsync(
                "loan-101",
                value);

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.SuccessfulWrites);
    }

}