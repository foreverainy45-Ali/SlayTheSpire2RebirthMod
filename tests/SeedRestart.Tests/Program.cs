using System.Text.Json;
using SeedRestart.Network;
using QuickSL.Core;
using SeedRestart;
using SeedRestart.Core;

var now = DateTimeOffset.Parse("2026-11-15T12:00:00Z");
int passed = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new Exception("FAIL: " + name);
    Console.WriteLine("PASS: " + name);
    passed++;
}
RestartBallot New(params ulong[] members) => new("request", "run", members, members[0], now);

var projectDir = Path.Combine("src", "SeedRestart");
using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(projectDir, "SeedRestart.json")));
var project = System.Xml.Linq.XDocument.Load(Path.Combine(projectDir, "SeedRestart.csproj"));
Check(manifest.RootElement.GetProperty("version").GetString() == RestartCompatibility.Version &&
    project.Descendants("Version").Single().Value == RestartCompatibility.Version,
    "manifest, build, UI and wire version agree");

var b = New(1, 2, 3, 4);
Check(!b.BeginPrepare("new", "old", now), "initiator alone cannot restart a four-player run");
Check(!b.Vote("other", 2, true, now), "stale request ignored");
Check(!b.Vote("request", 99, true, now), "outsider cannot vote");
Check(b.Vote("request", 2, true, now), "member consent accepted");
Check(!b.Vote("request", 2, true, now), "duplicate consent not counted");
b.Vote("request", 3, true, now);
Check(!b.BeginPrepare("new", "old", now), "three of four is insufficient");
b.Vote("request", 4, true, now);
Check(!b.BeginPrepare("old", "old", now), "same seed rejected");
Check(b.BeginPrepare("new", "old", now), "unanimous approval begins preparation");
Check(!b.Commit(now), "cannot commit before ready barrier");
foreach (ulong id in new ulong[] {1, 2, 3}) b.Ready("request", id, now);
Check(!b.Commit(now), "one unready peer prevents commit");
b.Ready("request", 4, now);
Check(b.Commit(now), "all ready allows exactly one commit");
Check(!b.Commit(now), "duplicate commit ignored");
foreach (ulong id in new ulong[] {1, 2, 3}) b.MarkLoaded("request", id);
Check(!b.AllLoaded, "all clients must acknowledge loading");
b.MarkLoaded("request", 4);
Check(b.AllLoaded && !b.Tick(now.AddMinutes(2)), "completed barrier does not time out");

b = New(1, 2);
b.Vote("request", 2, false, now);
Check(b.Phase == RestartPhase.Failed && !b.BeginPrepare("new", "old", now), "rejection cancels request");
b = New(1, 2);
Check(b.Tick(now.AddSeconds(30)) && b.Phase == RestartPhase.Failed, "vote timeout cancels request");
b = New(1, 2);
Check(!b.CheckMembers([1]) && b.Phase == RestartPhase.Failed, "disconnect cannot shrink voting quorum");
b = New(1, 2);
b.Vote("request", 2, true, now);
b.BeginPrepare("new", "old", now);
Check(!b.Tick(now.AddSeconds(29)) && b.Tick(now.AddSeconds(30)) && b.Accepted, "preparation timeout preserves unanimous decision");
b = New(1, 2);
Check(!b.Vote("request", 2, true, now.AddSeconds(30)), "late consent rejected without relying on timer tick");
b.Cancel("QuickSL started");
Check(!b.BeginPrepare("new", "old", now), "SL cancellation prevents subsequent restart commit");

b = New(1, 2);
b.Vote("request", 2, true, now);
Check(b.BeginPrepare("daily", "daily", now, allowSameSeed: true), "daily restart accepts its fixed seed");
Check(b.NewSeed == "daily" && b.Phase == RestartPhase.Preparing, "daily fixed seed enters preparation");

b = New(1, 2);
Check(!b.Accepted && b.Vote("request", 2, true, now) && b.Accepted, "last vote decides immediately");
Check(!b.Vote("request", 1, false, now) && b.Accepted, "a late rejection cannot undo acceptance");
Check(New(1).Accepted, "solo confirmation is final");
var loss = new LossSettlement();
int attempts = 0;
try { loss.Record(() => { attempts++; throw new IOException("partial write"); }); }
catch (IOException) { }
loss.Record(() => attempts++);
Check(loss.Attempted && attempts == 1, "partial native write never repeated");
loss = new LossSettlement();
loss.Record(() => attempts++);
loss.Record(() => attempts++);
Check(attempts == 2, "each new request has an independent, single loss");

foreach (var pair in new[] { ("0.8.1", "0.8.9"), ("0.7.0", "0.7.12"), ("1.2.0", "1.2.1") })
    Check(RestartCompatibility.SameFamily(pair.Item1, pair.Item2) && RestartCompatibility.SameFamily(pair.Item2, pair.Item1),
        $"symmetric compatible series {pair}");
foreach (string other in new[] { "0.6.2", "0.8.0", "1.7.0", "0.7.1-dev", "0.7", "0.7.01", "0.7.1.2", " 0.7.0", "" })
    Check(!RestartCompatibility.SameFamily("0.7.0", other), "reject different or invalid version " + other);
Check(!RestartCompatibility.SameFamily("0.6.1", "0.6.2"), "legacy peers did not negotiate patches");
string[] localMods = ["Other-1.0.0", "SeedRestart-0.7.0"];
string[] remoteMods = ["Other-2.0.0", "SeedRestart-0.7.9"];
Check(RestartCompatibility.AllowPatch(localMods, remoteMods) && RestartCompatibility.AllowPatch(remoteMods, localMods),
    "Rebirth patch comparison independent of other native checks");
Check(!RestartCompatibility.AllowPatch(localMods, null) && !RestartCompatibility.AllowPatch(localMods, ["SeedRestartX-0.7.0"]) &&
    !RestartCompatibility.AllowPatch(localMods, [..remoteMods, "SeedRestart-0.7.1"]) &&
    !RestartCompatibility.AllowPatch(localMods, ["SeedRestart-0.6.2"]), "missing, duplicate, lookalike or legacy mod stays blocked");
Check(RestartCompatibility.Display("SeedRestart-0.7.0") == "Rebirth 0.7.0" &&
    RestartCompatibility.Display("Other-1.0.0") == "Other-1.0.0", "only our room display name changes");
var packet = new Envelope { Kind = MessageKind.Accepted, RequestId = Guid.NewGuid().ToString("N"),
    Members = [1, 2], Votes = [1, 2], RunToken = new string('F', 64), Version = "0.7.9" };
Check(Envelope.Parse(JsonSerializer.Serialize(packet), 2).Kind == MessageKind.Accepted, "patch packet round trip");
bool Invalid(string json)
{
    try { Envelope.Parse(json, 2); return false; }
    catch (Exception e) when (e is InvalidDataException or JsonException) { return true; }
}
foreach (int size in new[] { 5, 8, 16, 24 })
{
    ulong[] ids = Enumerable.Range(0, size).Select(i => ulong.MaxValue - (ulong)i).ToArray();
    var vote = new RestartBallot("room", "run", ids, ids[4], now);
    foreach (ulong id in ids.Skip(1)) vote.Vote("room", id, true, now);
    Check(!vote.Accepted && vote.Initiator == ids[4] && vote.Votes.Count == size - 1,
        $"{size} players: fifth player initiates, last vote still required");
    var summary = VoteSummary.Expanded(ids, vote.Votes.ToArray(), vote.Initiator, ids[1], 20, false, true);
    Check(summary.Contains($"Approved: {size - 1}/{size}") && summary.Contains("You voted yes") && summary.Contains("Waiting: P1"),
        $"{size} players: compact stone shows remaining voter");
    vote.Vote("room", ids[0], true, now);
    var full = packet with { Members = ids, Votes = ids, Initiator = vote.Initiator };
    string wire = JsonSerializer.Serialize(full);
    Check(Envelope.Parse(wire, size).Votes.SequenceEqual(ids) && Invalid(wire),
        $"{size} players: packet fits its own room but not a smaller room");
    Check(vote.Accepted && vote.BeginPrepare("new", "old", now), $"{size} players: all votes required");
    foreach (ulong id in ids.Skip(1)) vote.Ready("room", id, now);
    Check(!vote.Commit(now) && vote.Ready("room", ids[0], now) && vote.Commit(now),
        $"{size} players: all ready required");
    foreach (ulong id in ids.Skip(1)) vote.MarkLoaded("room", id);
    Check(!vote.AllLoaded && vote.MarkLoaded("room", ids[0]) && vote.AllLoaded,
        $"{size} players: all loaded required");
}
foreach (var bad in new[] { packet with { Protocol = 2 }, packet with { Version = "0.8.0" },
    packet with { Kind = (MessageKind)512 }, packet with { Members = [1, 1] }, packet with { Votes = [1, 1] },
    packet with { Votes = [3] }, packet with { Members = null! }, packet with { RequestId = "../bad" },
    packet with { VoteSeconds = 2 }, packet with { Acts = [null!] } })
    Check(Invalid(JsonSerializer.Serialize(bad)), "malformed or incompatible packet rejected");
Check(Invalid("{}") && Invalid("{") && Invalid(new string('x', 16001)), "missing fields, truncated and oversized packets");
foreach (string label in new[] { "新局开始失败，请手动重开。", "Rebirth · 重开失败", "正在检查联机兼容性…",
    "当前游戏接口与 Rebirth 不兼容，已取消重开，本局不受影响。", "联机兼容性检查失败或超时，已取消重开，本局不受影响。" })
    Check(EnglishText.Translate(label) != label, "localized " + label);

var quotes = QuoteCatalog.Parse("""{"version":1,"quotes":[" A ","B","A","",null]}""");
Check(quotes.Error == null && quotes.Count == 2 && quotes.Quotes.SequenceEqual(["A", "B"]),
    "quote config trims blanks and removes duplicates");
string? previous = null;
bool quoteSequenceValid = true;
for (int i = 0; i < 50; i++)
{
    string? current = quotes.Next();
    quoteSequenceValid &= current is "A" or "B" && current != previous;
    previous = current;
}
Check(quoteSequenceValid, "quote selection avoids immediate repeats without game RNG");
Check(QuoteCatalog.Parse("{broken").Error != null, "invalid quote JSON fails safely");

string quoteConfigPath = Path.Combine(Directory.GetCurrentDirectory(), "src", "SeedRestart", "SeedRestart.quotes.cfg");
var releaseQuotes = QuoteCatalog.Load(quoteConfigPath);
Check(releaseQuotes.Error == null && releaseQuotes.Count == 20, "release quote config contains approved 20 entries");
Check(releaseQuotes.Quotes.Contains("我说删牌大于一切有没有懂的") &&
      releaseQuotes.Quotes.Contains("体验过双飞身踢打无实体天罚吗？") &&
      !releaseQuotes.Quotes.Contains("删牌大于一切") &&
      !releaseQuotes.Quotes.Contains("双飞身踢打无实体天罚是对的"),
    "release quote config contains the approved rewrites");
foreach (int duration in new[] { 30, 60, 90 })
{
    var timed = new RestartBallot("timed", "token", [1, 2], 1, now, duration);
    Check(timed.Deadline == now.AddSeconds(duration), $"host vote duration {duration}s frozen at creation");
    Check(timed.Vote("timed", 2, true, now.AddSeconds(duration - 1)), $"vote valid before {duration}s deadline");
    Check(!timed.BeginPrepare("new", "old", now.AddSeconds(duration)), $"late prepare rejected at {duration}s deadline");
}
bool invalidDurationRejected = false;
try { _ = new RestartBallot("timed", "token", [1], 1, now, 0); }
catch (ArgumentOutOfRangeException) { invalidDurationRejected = true; }
Check(invalidDurationRejected, "invalid vote duration rejected");

var controller = MultiplayerQuickSlCoordinator.Controller;
var fixture = typeof(QuickSlService).Assembly;
controller.State = new VoteState();
var basicApi = new QuickSlApi(fixture);
Check(basicApi.Entries.Count == 3 && !basicApi.IsBusy(), "QuickSL without separate save transfer is supported");
QuickSlService.RunLock.Wait();
Check(basicApi.IsBusy(), "QuickSL singleplayer lock prevents restart");
QuickSlService.RunLock.Release();
controller.State = new VoteState { ActiveClientRequestId = 0 };
Check(basicApi.IsBusy(), "QuickSL reads current state even after replacement and treats request zero as active");
var transfer = new TransferState();
controller.State = transfer;
var transferApi = new QuickSlApi(fixture);
foreach (var property in typeof(TransferState).GetProperties())
{
    property.SetValue(transfer, 1u);
    Check(transferApi.IsBusy(), $"QuickSL blocks restart during {property.Name}");
    property.SetValue(transfer, null);
}
Check(!transferApi.IsBusy(), "QuickSL releases restart after transfer");
controller.State = new { HostInitiateState = (object?)null };
bool missingStateRejected = false;
try { _ = new QuickSlApi(fixture); }
catch (MissingMemberException e) { missingStateRejected = e.Message.Contains("HostVoteState"); }
Check(missingStateRejected, "QuickSL missing vote state cannot be mistaken for idle");
Check(EnglishText.Translate("换种重开") == "Rebirth", "English pause button uses Rebirth");
Check(EnglishText.Translate("玩家拒绝了重开请求") == "A player declined the restart.",
    "remote vote rejection is translated at display time");
Check(EnglishText.Translate("等待安全切换超时：自动存档尚未完成") ==
    "Timed out waiting to restart: Waiting for autosave", "nested timeout reason is translated");
Check(EnglishText.Translate("未知错误 #42") == "未知错误 #42", "unknown error detail stays intact");
Check(releaseQuotes.Quotes.All(q => EnglishText.Translate(q) == q), "bundled quotes have no English replacements");
string settingsSource = File.ReadAllText(Path.Combine("src", "SeedRestart", "RestartSettings.cs"));
var settingsLabels = System.Text.RegularExpressions.Regex.Matches(settingsSource,
        @"\[(?:Config|UIButton)\([\s\S]*?\)\]")
    .SelectMany(attribute => System.Text.RegularExpressions.Regex.Matches(attribute.Value, "\"([^\"]+)\""))
    .Select(match => match.Groups[1].Value)
    .Where(label => label.Any(c => c >= '一' && c <= '龥') && !label.Contains(" / ")).Distinct().ToList();
Check(settingsLabels.Count >= 30 && settingsLabels.All(label => EnglishText.Translate(label) != label),
    "all Rebirth setting groups, labels, actions and help texts have English translations");
Console.WriteLine($"{passed} checks passed.");
