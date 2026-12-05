using MiniDynamo.Core.Membership;

namespace MiniDynamo.UnitTests.Membership;

public class MembershipServiceTests
{
    private static string[] Nodes =>
    [
        "Node-1",
        "Node-2",
        "Node-3",
        "Node-4",
        "Node-5"
    ];

    [Fact]
    public void Constructor_ShouldAddAllMembers()
    {
        var service =
            new MembershipService(
                "Node-1",
                Nodes);

        Assert.Equal(
            5,
            service.GetMembers().Count);
    }

    [Fact]
    public void IncrementHeartbeat_ShouldUpdateLocalNode()
    {
        var service =
            new MembershipService(
                "Node-1",
                Nodes);

        service.IncrementHeartbeat();
        service.IncrementHeartbeat();

        MemberState local =
            service.GetMember("Node-1");

        Assert.Equal(2, local.Heartbeat);
        Assert.Equal(NodeStatus.Alive, local.Status);
    }

    [Fact]
    public void Merge_NewerHeartbeat_ShouldReplaceOldState()
    {
        var first =
            new MembershipService(
                "Node-1",
                Nodes);

        var second =
            new MembershipService(
                "Node-2",
                Nodes);

        second.IncrementHeartbeat();
        second.IncrementHeartbeat();

        first.Merge(second.GetMembers());

        MemberState node2 =
            first.GetMember("Node-2");

        Assert.Equal(2, node2.Heartbeat);
    }

    [Fact]
    public void Merge_OlderHeartbeat_ShouldBeIgnored()
    {
        var first =
            new MembershipService(
                "Node-1",
                Nodes);

        var second =
            new MembershipService(
                "Node-2",
                Nodes);

        first.Merge(
        [
            new MemberState(
                "Node-2",
                generation: 1,
                heartbeat: 10,
                status: NodeStatus.Alive)
        ]);

        second.IncrementHeartbeat();

        first.Merge(second.GetMembers());

        Assert.Equal(
            10,
            first.GetMember("Node-2")
                 .Heartbeat);
    }

    [Fact]
    public void MarkDown_ShouldUpdateNodeStatus()
    {
        var service =
            new MembershipService(
                "Node-1",
                Nodes);

        service.MarkSuspected("Node-3");
        service.MarkDown("Node-3");

        Assert.Equal(
            NodeStatus.Down,
            service.GetMember("Node-3")
                   .Status);
    }

    [Fact]
    public void Restart_ShouldIncreaseGenerationAndResetHeartbeat()
    {
        var service =
            new MembershipService(
                "Node-1",
                Nodes);

        service.IncrementHeartbeat();
        service.IncrementHeartbeat();
        service.MarkDown("Node-1");

        service.RestartLocalNode();

        MemberState local =
            service.GetMember("Node-1");

        Assert.Equal(2, local.Generation);
        Assert.Equal(0, local.Heartbeat);
        Assert.Equal(NodeStatus.Alive, local.Status);
    }

    [Fact]
    public void Merge_NewGeneration_ShouldRestoreRestartedNode()
    {
        var observer =
            new MembershipService(
                "Node-1",
                Nodes);

        observer.Merge(
        [
            new MemberState(
                "Node-3",
                generation: 1,
                heartbeat: 20,
                status: NodeStatus.Down)
        ]);

        observer.Merge(
        [
            new MemberState(
                "Node-3",
                generation: 2,
                heartbeat: 1,
                status: NodeStatus.Alive)
        ]);

        MemberState node3 =
            observer.GetMember("Node-3");

        Assert.Equal(2, node3.Generation);
        Assert.Equal(1, node3.Heartbeat);
        Assert.Equal(
            NodeStatus.Alive,
            node3.Status);
    }

    [Fact]
    public void GossipExchange_ShouldSpreadMembershipInformation()
    {
        var node1 =
            new MembershipService(
                "Node-1",
                Nodes);

        var node2 =
            new MembershipService(
                "Node-2",
                Nodes);

        var node3 =
            new MembershipService(
                "Node-3",
                Nodes);

        node1.Merge(
        [
            new MemberState(
            "Node-5",
            generation: 1,
            heartbeat: 5,
            status: NodeStatus.Down)
        ]);

        // Node-1 shares its state with Node-2.
        node2.Merge(node1.GetMembers());

        // Node-2 later shares it with Node-3.
        node3.Merge(node2.GetMembers());

        Assert.Equal(
            NodeStatus.Down,
            node2.GetMember("Node-5")
                 .Status);

        Assert.Equal(
            NodeStatus.Down,
            node3.GetMember("Node-5")
                 .Status);
    }
}