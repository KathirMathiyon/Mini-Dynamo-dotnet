using MiniDynamo.Core.Versioning;

namespace MiniDynamo.Core.Cluster;

public class ClockedWriteResult
{
    public bool IsSuccess { get; }

    public int SuccessfulWrites { get; }

    public int RequiredWrites { get; }

    public int HintsCreated { get; }

    public VectorClock Clock { get; }

    public ClockedWriteResult(
        int successfulWrites,
        int requiredWrites,
        VectorClock clock,
        int hintsCreated = 0)
    {
        SuccessfulWrites = successfulWrites;
        RequiredWrites = requiredWrites;
        Clock = clock;
        HintsCreated = hintsCreated;

        IsSuccess =
            successfulWrites >= requiredWrites;
    }
}