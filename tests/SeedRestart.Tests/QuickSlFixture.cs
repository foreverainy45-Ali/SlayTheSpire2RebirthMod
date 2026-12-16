// Stand-in for an optional assembly with an unrelated version number.
namespace QuickSL.Core;

internal static class QuickSlService
{
    internal static readonly SemaphoreSlim RunLock = new(1, 1);
    public static Task RequestQuickSlAsync() => Task.CompletedTask;
    private static Task RunQuickSlAsync() => Task.CompletedTask;
    private static Task RunSinglePlayerQuickSlAsync() => Task.CompletedTask;
}

internal static class MultiplayerQuickSlCoordinator
{
    internal static readonly TestController Controller = new();
}

internal sealed class TestController
{
    public object? State { get; set; }
}

internal class VoteState
{
    public object? HostInitiateState { get; set; }
    public object? HostVoteState { get; set; }
    public object? HostLoadBarrierState { get; set; }
    public object? HostSetupBarrierState { get; set; }
    public object? ClientLoadBarrierState { get; set; }
    public object? ClientRunBeginBarrierState { get; set; }
    public object? ClientInitiateState { get; set; }
    public uint? ActiveClientRequestId { get; set; }
}

internal sealed class TransferState : VoteState
{
    public object? SaveReceiptBarrier { get; set; }
    public object? PendingClientSave { get; set; }
}
