namespace MiniDynamo.Core.Membership;

public class MembershipService
{
    private readonly Dictionary<string, MemberState>
        _members = new();

    public string LocalNodeName { get; }

    public MembershipService(
        string localNodeName,
        IEnumerable<string> clusterNodes)
    {
        LocalNodeName = localNodeName;

        foreach (string nodeName in clusterNodes)
        {
            _members[nodeName] =
                new MemberState(
                    nodeName,
                    generation: 1,
                    heartbeat: 0,
                    status: NodeStatus.Alive);
        }
    }

    public IReadOnlyCollection<MemberState>
        GetMembers()
    {
        return _members.Values.ToList();
    }

    public MemberState GetMember(
        string nodeName)
    {
        return _members[nodeName];
    }

    public void IncrementHeartbeat()
    {
        MemberState current =
            _members[LocalNodeName];

        _members[LocalNodeName] =
            new MemberState(
                current.NodeName,
                current.Generation,
                current.Heartbeat + 1,
                NodeStatus.Alive);
    }

    public void MarkSuspected(
        string nodeName)
    {
        UpdateStatus(
            nodeName,
            NodeStatus.Suspected);
    }

    public void MarkDown(
        string nodeName)
    {
        UpdateStatus(
            nodeName,
            NodeStatus.Down);
    }

    public void RestartLocalNode()
    {
        MemberState current =
            _members[LocalNodeName];

        _members[LocalNodeName] =
            new MemberState(
                current.NodeName,
                current.Generation + 1,
                heartbeat: 0,
                status: NodeStatus.Alive);
    }

    public void Merge(
        IEnumerable<MemberState> receivedStates)
    {
        foreach (MemberState received
                 in receivedStates)
        {
            if (!_members.TryGetValue(
                received.NodeName,
                out MemberState? current))
            {
                _members[received.NodeName] =
                    received;

                continue;
            }

            if (IsNewer(received, current))
            {
                _members[received.NodeName] =
                    received;
            }
        }
    }

    private void UpdateStatus(
        string nodeName,
        NodeStatus status)
    {
        MemberState current =
            _members[nodeName];

        _members[nodeName] =
            new MemberState(
                current.NodeName,
                current.Generation,
                current.Heartbeat,
                status);
    }

    private static bool IsNewer(
        MemberState candidate,
        MemberState current)
    {
        if (candidate.Generation >
            current.Generation)
        {
            return true;
        }

        if (candidate.Generation <
            current.Generation)
        {
            return false;
        }

        if (candidate.Heartbeat >
            current.Heartbeat)
        {
            return true;
        }

        if (candidate.Heartbeat <
            current.Heartbeat)
        {
            return false;
        }

        return GetStatusPriority(
                   candidate.Status)
               >
               GetStatusPriority(
                   current.Status);
    }

    private static int GetStatusPriority(
        NodeStatus status)
    {
        return status switch
        {
            NodeStatus.Alive => 1,
            NodeStatus.Suspected => 2,
            NodeStatus.Down => 3,
            _ => 0
        };
    }
}