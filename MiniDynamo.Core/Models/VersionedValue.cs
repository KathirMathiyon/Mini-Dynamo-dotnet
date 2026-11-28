namespace MiniDynamo.Core.Models;

public class VersionedValue
{
    public byte[] Data { get; set; }
    public int Version { get; set; }
    public bool IsDeleted { get; set; }

    public VersionedValue(byte[] data, int version)
    {
        Data = data;
        Version = version;
        IsDeleted = false;
    }
}