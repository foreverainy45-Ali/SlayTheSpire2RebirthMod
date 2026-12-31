using System.Text.Json;
using System.Text.Json.Serialization;
using SeedRestart.Core;

namespace SeedRestart.Network;

public enum MessageKind { Request, Ballot, Vote, Prepare, Ready, Commit, SetupReady, Start, Loaded, Complete, Cancel, Fail, RequestRejected, Check, Compatible, Accepted }

public sealed record Envelope
{
    [JsonRequired] public int Protocol { get; init; } = RestartCompatibility.Protocol;
    [JsonRequired] public string Version { get; init; } = RestartCompatibility.Version;
    [JsonRequired] public MessageKind Kind { get; init; }
    public string RequestId { get; init; } = "";
    public string RunToken { get; init; } = "";
    public string Seed { get; init; } = "";
    public ulong Initiator { get; init; }
    public ulong[] Members { get; init; } = [];
    public ulong[] Votes { get; init; } = [];
    public bool Approve { get; init; }
    public string Detail { get; init; } = "";
    public string[] Acts { get; init; } = [];
    public int VoteSeconds { get; init; } = 30;
    public long VotingDeadlineUnixMs { get; init; }

    public static Envelope Parse(string json, int rosterSize)
    {
        if (json is null || json.Length > 16000) throw new InvalidDataException("Invalid restart packet size");
        var value = JsonSerializer.Deserialize<Envelope>(json) ?? throw new InvalidDataException("Empty packet");
        if (value.Protocol != RestartCompatibility.Protocol || !RestartCompatibility.SameFamily(RestartCompatibility.Version, value.Version) ||
            !Enum.IsDefined(value.Kind) || value.VoteSeconds is not (30 or 60 or 90) ||
            value.VotingDeadlineUnixMs is < 0 or > 253402300799999 ||
            value.Members == null || value.Votes == null || value.Members.Length > rosterSize ||
            value.Votes.Length > value.Members.Length ||
            value.Members.Distinct().Count() != value.Members.Length ||
            value.Votes.Distinct().Count() != value.Votes.Length || value.Votes.Except(value.Members).Any() ||
            !Guid.TryParseExact(value.RequestId, "N", out _) || value.RunToken is not { Length: 64 } ||
            value.Detail is not { Length: <= 1000 } || value.Seed is not { Length: <= 32 } ||
            value.Acts is not { Length: <= 8 } || value.Acts.Any(a => a is not { Length: > 0 and <= 128 }))
            throw new InvalidDataException("Incompatible or invalid restart packet");
        return value;
    }
}
