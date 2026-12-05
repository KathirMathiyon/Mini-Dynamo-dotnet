using MiniDynamo.Core.Models;

namespace MiniDynamo.Core.Cluster;

public class ClockedReadResult
{
    public bool IsSuccess { get; }

    public IReadOnlyList<ClockedValue> Values { get; }

    public int SuccessfulResponses { get; }

    public int RequiredResponses { get; }

    public bool HasConflict =>
        Values.Count > 1;

    public ClockedReadResult(
        IReadOnlyList<ClockedValue> values,
        int successfulResponses,
        int requiredResponses)
    {
        Values = values;
        SuccessfulResponses = successfulResponses;
        RequiredResponses = requiredResponses;

        IsSuccess =
            successfulResponses >= requiredResponses;
    }
}