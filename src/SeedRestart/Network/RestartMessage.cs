using System.Text.Json;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Multiplayer.Transport;

namespace SeedRestart.Network;

// A unique concrete type lets the game's mod loader register the protocol normally.
// Never broadcast client messages automatically; the host validates and relays state.
public struct RestartMessage : INetMessage
{
    public string Json;
    public readonly bool ShouldBroadcast => false;
    public readonly NetTransferMode Mode => NetTransferMode.Reliable;
    public readonly LogLevel LogLevel => LogLevel.VeryDebug;
    public readonly bool ShouldBuffer => false;
    public void Serialize(PacketWriter writer) => writer.WriteString(Json);
    public void Deserialize(PacketReader reader) => Json = reader.ReadString();
    public static RestartMessage From(Envelope envelope) => new() { Json = JsonSerializer.Serialize(envelope with { Version = Core.RestartCompatibility.Version }) };
    public readonly Envelope Parse(int rosterSize) => Envelope.Parse(Json, rosterSize);
}
