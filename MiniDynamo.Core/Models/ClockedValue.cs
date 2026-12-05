using MiniDynamo.Core.Versioning;

namespace MiniDynamo.Core.Models;

public class ClockedValue
{
    public byte[] Data { get; }

    public VectorClock Clock { get; }

    public bool IsDeleted { get; }

    public ClockedValue(
        byte[] data,
        VectorClock clock,
        bool isDeleted = false)
    {
        Data = data;
        Clock = clock;
        IsDeleted = isDeleted;
    }
}