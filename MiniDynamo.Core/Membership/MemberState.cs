namespace MiniDynamo.Core.Membership;

public class MemberState
{
    public string NodeName { get; }

    public int Generation { get; }

    public int Heartbeat { get; }

    public NodeStatus Status { get; }

    public MemberState(
        string nodeName,
        int generation,
        int heartbeat,
        NodeStatus status)
    {
        NodeName = nodeName;
        Generation = generation;
        Heartbeat = heartbeat;
        Status = status;
    }
}