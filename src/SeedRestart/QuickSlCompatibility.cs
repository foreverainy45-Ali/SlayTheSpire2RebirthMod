using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;

namespace SeedRestart;

/// <summary>Optional, read-only state inspection and a scoped entry guard. No dependency on QuickSL.</summary>
internal sealed class QuickSlCompatibility
{
    private readonly QuickSlApi? _api;
    public bool Detected { get; }
    public string? Failure { get; private set; }
    public bool Supported => Failure == null;

    public QuickSlCompatibility()
    {
        var assembly = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "QuickSL");
        if (assembly == null) return;
        Detected = true;
        try
        {
            _api = new QuickSlApi(assembly);
            var prefix = AccessTools.Method(typeof(QuickSlCompatibility), nameof(BeforeQuickSl));
            try
            {
                foreach (var entry in _api.Entries)
                    ModEntry.Harmony.Patch(entry, prefix: new HarmonyMethod(prefix));
            }
            catch
            {
                foreach (var entry in _api.Entries)
                    ModEntry.Harmony.Unpatch(entry, prefix);
                throw;
            }
            Log.Info($"[SeedRestart] QuickSL {assembly.GetName().Version} compatibility checks passed.");
        }
        catch (Exception e) { Disable(e); }
    }

    private void Disable(Exception e)
    {
        Failure = e.GetBaseException().Message;
        Log.Warn($"[SeedRestart] QuickSL compatibility check failed, restart disabled: {e}");
    }

    public bool IsBusy
    {
        get
        {
            if (!Supported) return true;
            try { return _api?.IsBusy() ?? false; }
            catch (Exception e) { Disable(e); return true; }
        }
    }

    private static bool BeforeQuickSl(ref Task __result)
    {
        var controller = ModEntry.Controller;
        if (controller is null) return true;
        if (controller.IsCommitted)
        {
            // Only the actual new-run transition owns this guard. Ordinary SL is untouched.
            controller.NotifyBusySl();
            __result = Task.CompletedTask;
            return false;
        }
        controller.OnQuickSlRequested();
        return true;
    }
}
