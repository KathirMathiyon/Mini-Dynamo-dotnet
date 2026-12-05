namespace MiniDynamo.Core.Versioning;

public class VectorClock
{
    private readonly Dictionary<string, int> _versions;

    public IReadOnlyDictionary<string, int> Versions =>
        _versions;

    public VectorClock()
    {
        _versions = new Dictionary<string, int>();
    }

    private VectorClock(
        Dictionary<string, int> versions)
    {
        _versions = versions;
    }

    public int GetVersion(string nodeName)
    {
        if (_versions.TryGetValue(
            nodeName,
            out int version))
        {
            return version;
        }

        return 0;
    }

    public VectorClock Increment(string nodeName)
    {
        var updatedVersions =
            new Dictionary<string, int>(_versions);

        int currentVersion =
            GetVersion(nodeName);

        updatedVersions[nodeName] =
            currentVersion + 1;

        return new VectorClock(updatedVersions);
    }

    public ClockRelation Compare(VectorClock other)
    {
        ArgumentNullException.ThrowIfNull(other);

        bool thisIsGreater = false;
        bool otherIsGreater = false;

        var allNodes = _versions.Keys
            .Union(other._versions.Keys);

        foreach (string nodeName in allNodes)
        {
            int thisVersion =
                GetVersion(nodeName);

            int otherVersion =
                other.GetVersion(nodeName);

            if (thisVersion > otherVersion)
            {
                thisIsGreater = true;
            }

            if (otherVersion > thisVersion)
            {
                otherIsGreater = true;
            }
        }

        if (!thisIsGreater && !otherIsGreater)
        {
            return ClockRelation.Equal;
        }

        if (thisIsGreater && !otherIsGreater)
        {
            return ClockRelation.After;
        }

        if (!thisIsGreater && otherIsGreater)
        {
            return ClockRelation.Before;
        }

        return ClockRelation.Concurrent;
    }

    public VectorClock Merge(VectorClock other)
    {
        ArgumentNullException.ThrowIfNull(other);

        var mergedVersions =
            new Dictionary<string, int>();

        var allNodes = _versions.Keys
            .Union(other._versions.Keys);

        foreach (string nodeName in allNodes)
        {
            mergedVersions[nodeName] =
                Math.Max(
                    GetVersion(nodeName),
                    other.GetVersion(nodeName));
        }

        return new VectorClock(mergedVersions);
    }

    public static VectorClock FromVersions(
    IReadOnlyDictionary<string, int> versions)
    {
        return new VectorClock(
            new Dictionary<string, int>(versions));
    }
}