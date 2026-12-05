namespace MiniDynamo.Storage.AppendOnly;

public class StorageLogRecord
{
    public string Key { get; set; } = string.Empty;

    public string Data { get; set; } = string.Empty;

    public Dictionary<string, int> Clock { get; set; }
        = new();

    public bool IsDeleted { get; set; }
}