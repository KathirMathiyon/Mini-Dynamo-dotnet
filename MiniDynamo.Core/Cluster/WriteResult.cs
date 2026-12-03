namespace MiniDynamo.Core.Cluster;

public class WriteResult
{
    public bool IsSuccess { get; }

    public int SuccessfulWrites { get; }

    public int RequiredWrites { get; }

    public WriteResult(
        int successfulWrites,
        int requiredWrites)
    {
        SuccessfulWrites = successfulWrites;
        RequiredWrites = requiredWrites;

        IsSuccess =
            successfulWrites >= requiredWrites;
    }
}