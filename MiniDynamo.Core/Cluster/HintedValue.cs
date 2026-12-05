using MiniDynamo.Core.Models;

namespace MiniDynamo.Core.Cluster;

public class HintedValue
{
    public string Key { get; }

    public string IntendedNode { get; }

    public ClockedValue Value { get; }

    public HintedValue(
        string key,
        string intendedNode,
        ClockedValue value)
    {
        Key = key;
        IntendedNode = intendedNode;
        Value = value;
    }
}