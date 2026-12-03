using MiniDynamo.Core.Hashing;

namespace MiniDynamo.UnitTests.Hashing;

public class ConsistentHashRingTests
{
    private static ConsistentHashRing CreateRing()
    {
        var ring = new ConsistentHashRing();

        ring.AddNode("Node-A");
        ring.AddNode("Node-B");
        ring.AddNode("Node-C");

        return ring;
    }

    [Fact]
    public void SameKey_ShouldAlwaysReturnSameNode()
    {
        var ring = CreateRing();

        string firstResult = ring.GetNode("loan-101");
        string secondResult = ring.GetNode("loan-101");

        Assert.Equal(firstResult, secondResult);
    }

    [Fact]
    public void Keys_ShouldBeRoutedToExistingNodes()
    {
        var ring = CreateRing();

        var existingNodes = new[]
        {
            "Node-A",
            "Node-B",
            "Node-C"
        };

        for (int i = 1; i <= 100; i++)
        {
            string key = $"loan-{i}";
            string selectedNode = ring.GetNode(key);

            Assert.Contains(selectedNode, existingNodes);
        }
    }

    [Fact]
    public void RemovedNode_ShouldNotReceiveKeys()
    {
        var ring = CreateRing();

        ring.RemoveNode("Node-B");

        for (int i = 1; i <= 100; i++)
        {
            string selectedNode = ring.GetNode($"loan-{i}");

            Assert.NotEqual("Node-B", selectedNode);
        }
    }

    [Fact]
    public void GetNode_WithoutNodes_ShouldThrowException()
    {
        var ring = new ConsistentHashRing();

        Assert.Throws<InvalidOperationException>(
            () => ring.GetNode("loan-101"));
    }

    [Fact]
    public void AddingNode_ShouldMoveOnlySomeKeys()
    {
        var ring = CreateRing();

        var oldLocations = new Dictionary<string, string>();

        for (int i = 1; i <= 1000; i++)
        {
            string key = $"loan-{i}";
            oldLocations[key] = ring.GetNode(key);
        }

        ring.AddNode("Node-D");

        int movedKeys = 0;

        foreach (var item in oldLocations)
        {
            string newNode = ring.GetNode(item.Key);

            if (item.Value != newNode)
            {
                movedKeys++;
            }
        }

        Console.WriteLine(
            $"Consistent hashing moved {movedKeys} of 1000 keys.");

        Assert.True(movedKeys > 0);
        Assert.True(movedKeys < 1000);
    }

    [Fact]
    public void AddingNode_MovedKeysShouldMoveToNewNode()
    {
        var ring = CreateRing();

        var oldLocations = new Dictionary<string, string>();

        for (int i = 1; i <= 1000; i++)
        {
            string key = $"loan-{i}";
            oldLocations[key] = ring.GetNode(key);
        }

        ring.AddNode("Node-D");

        foreach (var item in oldLocations)
        {
            string newNode = ring.GetNode(item.Key);

            bool keyMoved = item.Value != newNode;

            if (keyMoved)
            {
                Assert.Equal("Node-D", newNode);
            }
        }
    }

    [Fact]
    public void RingWithoutVirtualNodes_ShouldShowDistribution()
    {
        var ring = new ConsistentHashRing(
            virtualNodeCount: 1);

        ring.AddNode("Node-A");
        ring.AddNode("Node-B");
        ring.AddNode("Node-C");

        var distribution = MeasureDistribution(ring, 10_000);

        Console.WriteLine($"Node-A: {distribution["Node-A"]}");

        Console.WriteLine($"Node-B: {distribution["Node-B"]}");

        Console.WriteLine($"Node-C: {distribution["Node-C"]}");

        Assert.Equal(10_000,distribution.Values.Sum());
    }

    [Fact]
    public void RingWithVirtualNodes_ShouldDistributeKeysMoreEvenly()
    {
        var ring = new ConsistentHashRing(virtualNodeCount: 100);

        ring = CreateRing();

        var distribution = MeasureDistribution(ring, 10_000);

        Console.WriteLine($"Node-A: {distribution["Node-A"]}");

        Console.WriteLine($"Node-B: {distribution["Node-B"]}");

        Console.WriteLine($"Node-C: {distribution["Node-C"]}");

        Assert.Equal(10_000, distribution.Values.Sum());

        foreach (int keyCount in distribution.Values)
        {
            Assert.InRange(keyCount, 2500, 3500);
        }
    }

    private static Dictionary<string, int> MeasureDistribution(ConsistentHashRing ring,int numberOfKeys)
    {
        var distribution = new Dictionary<string, int>
        {
            ["Node-A"] = 0,
            ["Node-B"] = 0,
            ["Node-C"] = 0
        };

        for (int i = 1; i <= numberOfKeys; i++)
        {
            string key = $"loan-{i}";

            string selectedNode = ring.GetNode(key);

            distribution[selectedNode]++;
        }

        return distribution;
    }

    [Fact]
    public void RemoveNode_ShouldRemoveAllVirtualNodes()
    {
        var ring = new ConsistentHashRing(virtualNodeCount: 100);

        ring = CreateRing();

        ring.RemoveNode("Node-B");

        for (int i = 1; i <= 10000; i++)
        {
            string selectedNode = ring.GetNode($"loan-{i}");
            Assert.NotEqual("Node-B",selectedNode);
        }
    }

    [Fact]
    public void ThreeNodes_WithHundredVirtualNodes_ShouldCreateThreeHundredPositions()
    {
        var ring = new ConsistentHashRing(virtualNodeCount: 100);

        ring = CreateRing();

        Assert.Equal(300, ring.PositionCount);
    }

    [Fact]
    public void PreferenceList_ShouldReturnThreeDistinctNodes()
    {
        var ring = new ConsistentHashRing(virtualNodeCount: 100);

        ring.AddNode("Node-A");
        ring.AddNode("Node-B");
        ring.AddNode("Node-C");
        ring.AddNode("Node-D");
        ring.AddNode("Node-E");

        var replicas = ring.GetPreferenceList("loan-101",replicationFactor: 3);

        Assert.Equal(3, replicas.Count);

        Assert.Equal(3, replicas.Distinct().Count());
    }

    [Fact]
    public void PreferenceList_FirstNodeShouldMatchPrimaryNode()
    {
        var ring = new ConsistentHashRing(virtualNodeCount: 100);

        ring.AddNode("Node-A");
        ring.AddNode("Node-B");
        ring.AddNode("Node-C");

        string primaryNode = ring.GetNode("loan-101");

        var replicas = ring.GetPreferenceList("loan-101",replicationFactor: 3);

        Assert.Equal(primaryNode,replicas[0]);
    }

    [Fact]
    public void PreferenceList_ShouldNotReturnMoreThanAvailableNodes()
    {
        var ring = new ConsistentHashRing(virtualNodeCount: 100);

        ring.AddNode("Node-A");
        ring.AddNode("Node-B");
        ring.AddNode("Node-C");

        var replicas = ring.GetPreferenceList("loan-101", replicationFactor: 5);

        Assert.Equal(3, replicas.Count);

        Assert.Equal(3, replicas.Distinct().Count());
    }
}