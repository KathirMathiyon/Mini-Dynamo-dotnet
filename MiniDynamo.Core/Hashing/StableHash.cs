using System.Security.Cryptography;
using System.Text;

namespace MiniDynamo.Core.Hashing;

public static class StableHash
{
    public static uint GetHash(string value)
    {
        byte[] inputBytes = Encoding.UTF8.GetBytes(value);
        byte[] hashBytes = SHA256.HashData(inputBytes);

        return BitConverter.ToUInt32(hashBytes, 0);
    }
}