using MiniDynamo.Core.Hashing;

namespace MiniDynamo.UnitTests.Hashing;

public class SimpleHashRouterTests
{
    [Fact]
    public void SameKey_ShouldAlwaysReturnSameNode()
    {
        var router = new SimpleHashRouter();

        var nodes = new List<string>
        {
            "Node-A",
            "Node-B",
            "Node-C"
        };

        string firstResult = router.GetNode("loan-101", nodes);

        string secondResult = router.GetNode("loan-101", nodes);

        Assert.Equal(firstResult, secondResult);
    }

    [Fact]
    public void Keys_ShouldBeDistributedAcrossNodes()
    {
        var router = new SimpleHashRouter();

        var nodes = new List<string>
        {
            "Node-A",
            "Node-B",
            "Node-C"
        };

        var keys = new[]
        {
            "loan-101",
            "loan-102",
            "loan-103",
            "loan-104",
            "loan-105",
            "loan-106"
        };

        foreach (string key in keys)
        {
            string node = router.GetNode(key, nodes);

            Console.WriteLine($"{key} -> {node}");
        }
    }

    [Fact]
    public void AddingNode_ShouldMoveManyKeys()
    {
        var router = new SimpleHashRouter();

        var oldNodes = new List<string>
        {
            "Node-A",
            "Node-B",
            "Node-C"
        };

        var newNodes = new List<string>
        {
            "Node-A",
            "Node-B",
            "Node-C",
            "Node-D"
        };

        int movedKeys = 0;

        for (int i = 1; i <= 100; i++)
        {
            string key = $"loan-{i}";

            string oldNode = router.GetNode(key, oldNodes);

            string newNode = router.GetNode(key, newNodes);

            if (oldNode != newNode)
            {
                movedKeys++;
            }
        }

        Console.WriteLine($"Keys moved: {movedKeys} out of 100");

        Assert.True(movedKeys > 0);
    }
}