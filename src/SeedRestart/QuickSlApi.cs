using System.Reflection;

namespace SeedRestart;

// Resolve the entire contract before patching any entry point. QuickSL is optional.
internal sealed class QuickSlApi
{
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private readonly SemaphoreSlim _gate;
    private readonly object _controller;
    private readonly PropertyInfo _state;
    private readonly List<PropertyInfo> _busy = [];
    public IReadOnlyList<MethodInfo> Entries { get; }

    public QuickSlApi(Assembly assembly)
    {
        var service = assembly.GetType("QuickSL.Core.QuickSlService", throwOnError: true)!;
        var coordinator = assembly.GetType("QuickSL.Core.MultiplayerQuickSlCoordinator", throwOnError: true)!;
        _gate = service.GetField("RunLock", Static)?.GetValue(null) as SemaphoreSlim
            ?? throw new MissingFieldException(service.FullName, "RunLock");
        _controller = coordinator.GetField("Controller", Static)?.GetValue(null)
            ?? throw new MissingFieldException(coordinator.FullName, "Controller");
        _state = _controller.GetType().GetProperty("State", Instance)
            ?? throw new MissingMemberException(_controller.GetType().FullName, "State");
        var state = ReadState();
        foreach (var name in new[] { "HostInitiateState", "HostVoteState", "HostLoadBarrierState",
            "HostSetupBarrierState", "ClientLoadBarrierState", "ClientRunBeginBarrierState",
            "ClientInitiateState", "ActiveClientRequestId", "SaveReceiptBarrier", "PendingClientSave" })
        {
            var property = state.GetType().GetProperty(name, Instance);
            // Older protocols have no separate save-transfer phase.
            if (property == null && name is "SaveReceiptBarrier" or "PendingClientSave") continue;
            if (property?.GetMethod == null || property.GetIndexParameters().Length != 0 ||
                (property.PropertyType.IsValueType && Nullable.GetUnderlyingType(property.PropertyType) == null))
                throw new MissingMemberException(state.GetType().FullName, name);
            _ = property.GetValue(state);
            _busy.Add(property);
        }

        var entries = new List<MethodInfo>();
        foreach (var name in new[] { "RequestQuickSlAsync", "RunQuickSlAsync", "RunSinglePlayerQuickSlAsync" })
        {
            var method = service.GetMethod(name, Static, Type.EmptyTypes);
            if (method?.ReturnType != typeof(Task) || method.ContainsGenericParameters)
                throw new MissingMethodException(service.FullName, name);
            entries.Add(method);
        }
        Entries = entries;
    }

    private object ReadState() => _state.GetValue(_controller)
        ?? throw new InvalidOperationException("QuickSL Controller.State unavailable");

    public bool IsBusy()
    {
        if (_gate.CurrentCount == 0) return true;
        var state = ReadState();
        return _busy.Any(property => property.GetValue(state) != null);
    }
}
