namespace SeedRestart.Core;

public static class VoteSummary
{
    // Keep the native stone readable even when everyone except the initiator is waiting.
    public static string Expanded(ulong[] members, ulong[] votes, ulong initiator, ulong local,
        int seconds, bool daily, bool english)
    {
        var approved = votes.ToHashSet();
        var waiting = members.Select((id, i) => (id, slot: i + 1))
            .Where(p => !approved.Contains(p.id)).Select(p => $"P{p.slot}").ToArray();
        string pending = string.Join(", ", waiting.Take(5));
        if (waiting.Length > 5) pending += $" +{waiting.Length - 5}";
        int first = Array.IndexOf(members, initiator) + 1;
        if (english)
            return $"{(daily ? "Daily restart" : "New seed")} · Started by P{first}\n" +
                $"Approved: {votes.Length}/{members.Length} · {seconds}s left\n" +
                (local == initiator ? "You started this vote" : "You voted yes") + $"\nWaiting: {pending}";
        return $"{(daily ? "重开每日挑战" : "换种重开")} · P{first} 发起\n" +
            $"同意 {votes.Length}/{members.Length} · 剩余 {seconds} 秒\n" +
            (local == initiator ? "你已发起投票" : "你已同意") + $"\n等待：{pending}";
    }
}
