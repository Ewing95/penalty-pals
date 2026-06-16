namespace MockPlayFab.CloudScript.Versioning;

/// <summary>Major.minor of the game client. Patch numbers are ignored.</summary>
public readonly record struct ClientVersion(int Major, int Minor) : IComparable<ClientVersion>
{
    /// <summary>The newest client this backend knows about.</summary>
    public static ClientVersion Latest { get; } = new(2, 5);

    public static bool TryParse(string? value, out ClientVersion version)
    {
        version = default;
        if (string.IsNullOrWhiteSpace(value))
            return false;

        var parts = value.Trim().Split('.');
        if (parts.Length < 2 || !int.TryParse(parts[0], out var major) || !int.TryParse(parts[1], out var minor))
            return false;

        version = new ClientVersion(major, minor);
        return true;
    }

    public int CompareTo(ClientVersion other) =>
        Major != other.Major ? Major.CompareTo(other.Major) : Minor.CompareTo(other.Minor);

    public static bool operator <(ClientVersion a, ClientVersion b) => a.CompareTo(b) < 0;
    public static bool operator >(ClientVersion a, ClientVersion b) => a.CompareTo(b) > 0;
    public static bool operator <=(ClientVersion a, ClientVersion b) => a.CompareTo(b) <= 0;
    public static bool operator >=(ClientVersion a, ClientVersion b) => a.CompareTo(b) >= 0;

    public override string ToString() => $"{Major}.{Minor}";
}
