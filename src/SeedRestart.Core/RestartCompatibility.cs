namespace SeedRestart.Core;

public static class RestartCompatibility
{
    public const int Protocol = 3;
    public const string Version = "0.7.0";
    private const string Prefix = "SeedRestart-";

    // Only canonical, released versions. Don't infer support for an older or future family.
    public static bool SameFamily(string local, string remote)
    {
        static Version? Parse(string text) =>
            System.Version.TryParse(text, out var v) && v.Build >= 0 && v.Revision < 0 &&
            v.ToString() == text ? v : null;
        return Parse(local) is { } a && Parse(remote) is { } b &&
            a.Major == b.Major && a.Minor == b.Minor && (a.Major > 0 || a.Minor >= 7);
    }

    public static string? Entry(IEnumerable<string>? mods)
    {
        var entries = mods?.Where(m => m?.StartsWith(Prefix, StringComparison.Ordinal) == true).Take(2).ToArray();
        return entries?.Length == 1 ? entries[0] : null;
    }

    public static bool AllowPatch(IEnumerable<string>? local, IEnumerable<string>? remote) =>
        Entry(local) is { } a && Entry(remote) is { } b &&
        SameFamily(Version, a[Prefix.Length..]) && SameFamily(Version, b[Prefix.Length..]);

    public static string Display(string entry) => entry.StartsWith(Prefix, StringComparison.Ordinal)
        ? "Rebirth " + entry[Prefix.Length..] : entry;
}

// Mark the attempt before invoking native code. It can throw after a partial write.
public sealed class LossSettlement
{
    public bool Attempted { get; private set; }
    public void Record(Action settle)
    {
        if (Attempted) return;
        Attempted = true;
        settle();
    }
}
