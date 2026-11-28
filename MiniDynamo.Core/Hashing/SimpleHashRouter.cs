namespace MiniDynamo.Core.Hashing;

public class SimpleHashRouter
{
    public string GetNode(string key, List<string> nodes)
    {
        int hash = GetSimpleHash(key);

        int nodeIndex = hash % nodes.Count;

        return nodes[nodeIndex];
    }

    private int GetSimpleHash(string key)
    {
        int hash = 0;

        foreach (char character in key)
        {
            hash += character;
        }

        return hash;
    }
}