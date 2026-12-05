using MiniDynamo.Core.Models;

namespace MiniDynamo.Core.Cluster;

public class ReadResult
{
    public bool IsSuccess { get; }

    public VersionedValue? Value { get; }

    public int SuccessfulResponses { get; }

    public int RequiredResponses { get; }

    public int RepairedReplicas { get; }

    public ReadResult(VersionedValue? value,int successfulResponses,int requiredResponses,int repairedReplicas)
    {
        Value = value;
        SuccessfulResponses = successfulResponses;
        RequiredResponses = requiredResponses;
        RepairedReplicas = repairedReplicas;

        IsSuccess = successfulResponses >= requiredResponses;
    }
}