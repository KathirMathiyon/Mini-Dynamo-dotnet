using System.Text;
using MiniDynamo.Core.Cluster;
using MiniDynamo.Core.Hashing;
using MiniDynamo.Core.Models;
using MiniDynamo.Core.Versioning;
using MiniDynamo.Storage.InMemory;

namespace MiniDynamo.UnitTests.Cluster;

public class ClockedClusterTests
{
    private static (
        ClockedMiniDynamoCluster Cluster,
        List<ClockedDynamoNode> Nodes)
        CreateCluster()
    {
        var ring =
            new ConsistentHashRing(100);

        var nodes =
            new List<ClockedDynamoNode>();

        for (int i = 1; i <= 5; i++)
        {
            string nodeName = $"Node-{i}";

            var node =
                new ClockedDynamoNode(
                    nodeName,
                    new ClockedInMemoryKeyValueStore());

            nodes.Add(node);
            ring.AddNode(nodeName);
        }

        var cluster =
            new ClockedMiniDynamoCluster(
                ring,
                nodes,
                replicationFactor: 3,
                writeQuorum: 2,
                readQuorum: 2);

        return (cluster, nodes);
    }

    private static string ReadText(
        ClockedValue value)
    {
        return Encoding.UTF8.GetString(
            value.Data);
    }

    [Fact]
    public async Task Put_WithClientContext_ShouldReplaceOlderValue()
    {
        var setup = CreateCluster();

        ClockedWriteResult firstWrite =
            await setup.Cluster.PutAsync(
                "loan-101",
                Encoding.UTF8.GetBytes(
                    "PENDING"));

        ClockedWriteResult secondWrite =
            await setup.Cluster.PutAsync(
                "loan-101",
                Encoding.UTF8.GetBytes(
                    "ACTIVE"),
                firstWrite.Clock);

        ClockedReadResult readResult =
            await setup.Cluster.GetAsync(
                "loan-101");

        Assert.True(firstWrite.IsSuccess);
        Assert.True(secondWrite.IsSuccess);
        Assert.True(readResult.IsSuccess);

        Assert.False(readResult.HasConflict);
        Assert.Single(readResult.Values);

        Assert.Equal(
            "ACTIVE",
            ReadText(readResult.Values[0]));
    }

    [Fact]
    public async Task Get_WithConcurrentVersions_ShouldReturnSiblings()
    {
        var setup = CreateCluster();

        string key = "loan-101";

        List<string> replicaNames =
            setup.Cluster.GetReplicaNodes(key);

        VectorClock nodeAClock =
            new VectorClock()
                .Increment("Node-A");

        VectorClock nodeBClock =
            new VectorClock()
                .Increment("Node-B");

        var firstSibling =
            new ClockedValue(
                Encoding.UTF8.GetBytes("ACTIVE"),
                nodeAClock);

        var secondSibling =
            new ClockedValue(
                Encoding.UTF8.GetBytes("CLOSED"),
                nodeBClock);

        foreach (string replicaName in replicaNames)
        {
            ClockedDynamoNode replica =
                setup.Cluster.GetNode(replicaName);

            await replica.Store.PutAsync(
                key,
                firstSibling);

            await replica.Store.PutAsync(
                key,
                secondSibling);
        }

        ClockedReadResult result =
            await setup.Cluster.GetAsync(key);

        Assert.True(result.IsSuccess);
        Assert.True(result.HasConflict);
        Assert.Equal(2, result.Values.Count);

        var texts =
            result.Values
                .Select(ReadText)
                .ToList();

        Assert.Contains("ACTIVE", texts);
        Assert.Contains("CLOSED", texts);
    }

    [Fact]
    public async Task ResolveConflict_ShouldReplaceSiblingsWithMergedValue()
    {
        var setup = CreateCluster();

        string key = "loan-101";

        List<string> replicaNames =
            setup.Cluster.GetReplicaNodes(key);

        var firstSibling =
            new ClockedValue(
                Encoding.UTF8.GetBytes("ACTIVE"),
                new VectorClock()
                    .Increment("Node-A"));

        var secondSibling =
            new ClockedValue(
                Encoding.UTF8.GetBytes("CLOSED"),
                new VectorClock()
                    .Increment("Node-B"));

        foreach (string replicaName
                 in replicaNames)
        {
            ClockedDynamoNode node =
                setup.Cluster.GetNode(
                    replicaName);

            await node.Store.PutAsync(
                key,
                firstSibling);

            await node.Store.PutAsync(
                key,
                secondSibling);
        }

        ClockedReadResult conflictRead =
            await setup.Cluster.GetAsync(key);

        Assert.True(
            conflictRead.HasConflict);

        ClockedWriteResult resolvedWrite =
            await setup.Cluster.ResolveConflictAsync(
                key,
                Encoding.UTF8.GetBytes("ACTIVE"),
                conflictRead.Values);

        ClockedReadResult finalRead =
            await setup.Cluster.GetAsync(key);

        Assert.True(resolvedWrite.IsSuccess);
        Assert.False(finalRead.HasConflict);
        Assert.Single(finalRead.Values);

        Assert.Equal(
            "ACTIVE",
            ReadText(finalRead.Values[0]));
    }

    [Fact]
    public async Task Put_WithPreferredNodeDown_ShouldUseFallbackNode()
    {
        var setup = CreateCluster();

        string key = "loan-101";

        List<string> preferredNodes =
            setup.Cluster.GetReplicaNodes(key);

        setup.Cluster
            .GetNode(preferredNodes[1])
            .Stop();

        ClockedWriteResult result =
            await setup.Cluster.PutAsync(
                key,
                Encoding.UTF8.GetBytes("ACTIVE"));

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.SuccessfulWrites);
        Assert.Equal(1, result.HintsCreated);
        Assert.Equal(
            1,
            setup.Cluster.GetTotalHintCount());
    }

    [Fact]
    public async Task ReplayHints_WithIntendedNodeDown_ShouldKeepHint()
    {
        var setup = CreateCluster();

        string key = "loan-101";

        List<string> preferredNodes =
            setup.Cluster.GetReplicaNodes(key);

        setup.Cluster
            .GetNode(preferredNodes[1])
            .Stop();

        await setup.Cluster.PutAsync(
            key,
            Encoding.UTF8.GetBytes("ACTIVE"));

        int deliveredHints =
            await setup.Cluster.ReplayHintsAsync();

        Assert.Equal(0, deliveredHints);

        Assert.Equal(
            1,
            setup.Cluster.GetTotalHintCount());
    }

    [Fact]
    public async Task Put_WithTwoPreferredNodesDown_ShouldUseTwoFallbackNodes()
    {
        var setup = CreateCluster();

        string key = "loan-101";

        List<string> preferredNodes =
            setup.Cluster.GetReplicaNodes(key);

        setup.Cluster
            .GetNode(preferredNodes[0])
            .Stop();

        setup.Cluster
            .GetNode(preferredNodes[1])
            .Stop();

        ClockedWriteResult result =
            await setup.Cluster.PutAsync(
                key,
                Encoding.UTF8.GetBytes("ACTIVE"));

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.SuccessfulWrites);
        Assert.Equal(2, result.HintsCreated);

        Assert.Equal(
            2,
            setup.Cluster.GetTotalHintCount());
    }
}