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
Check(b.Tick(now.AddSeconds(15)), "preparation timeout aborts before commit");
b = New(1, 2);
Check(!b.Vote("request", 2, true, now.AddSeconds(30)), "late consent rejected without relying on timer tick");
b.Cancel("QuickSL started");
Check(!b.BeginPrepare("new", "old", now), "SL cancellation prevents subsequent restart commit");

b = New(1, 2);
b.Vote("request", 2, true, now);
Check(b.BeginPrepare("daily", "daily", now, allowSameSeed: true), "daily restart accepts its fixed seed");
Check(b.NewSeed == "daily" && b.Phase == RestartPhase.Preparing, "daily fixed seed enters preparation");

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
Console.WriteLine($"{passed} checks passed.");
