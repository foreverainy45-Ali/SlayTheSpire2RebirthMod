using System.Reflection;
using Godot;
using HarmonyLib;
using JmcModLib.Core;
using JmcModLib.Config.Storage;
using JmcModLib.UI.PauseMenu;
using MegaCrit.Sts2.Core.Debug;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Nodes;

namespace SeedRestart;

[ModInitializer(nameof(Initialize))]
public static class ModEntry
{
    internal const string Version = Core.RestartCompatibility.Version;
    private static string? _compatibility;
    internal static string CompatibilityStatus => _compatibility == null ? ModText.T("尚未检查") :
        ModText.T(_compatible ? "接口检查通过：" : "功能停用：") + _compatibility;
    private static bool _compatible;
    internal static bool Compatible => _compatible;
    internal static readonly Harmony Harmony = new("Foreverain.SeedRestart");
    internal static RestartController? Controller;
#if RUNTIME_PROBE
    private static bool _probeStarted;
#endif
    public static void Initialize()
    {
        var version = ReleaseInfoManager.Instance.ReleaseInfo?.Version ?? "unknown";
        _compatible = GameCompatibility.TrySelectRuntimeProfile(version, out string compatibility);
        _compatibility = compatibility;
        RestartSettings.InitializeFiles();
        SettingsLanguage.Install(Harmony);
        ModRegistry.Register("SeedRestart", "Rebirth", Version, Assembly.GetExecutingAssembly())
            .WithConfigStorage(new JsonConfigStorage(RestartSettings.UserDirectory)).Done();
        RegisterMenuButton();
        try { Network.RoomCompatibility.Install(); }
        catch (Exception e) { Log.Warn("[Rebirth] Using native room checks: " + e); }
        if (!_compatible)
        {
            Log.Warn($"[SeedRestart] Unsupported game {version}; no gameplay patches installed: {compatibility}.");
            return;
        }
        try
        {
            Harmony.PatchAll(Assembly.GetExecutingAssembly());
            EnsureController();
        }
        catch (Exception e)
        {
            _compatible = false;
            _compatibility = e.GetType().Name;
            Log.Error("[Rebirth] Gameplay setup disabled: " + e);
            return;
        }
        Log.Info($"[SeedRestart] {Version} loaded for game {version}; runtime profile={compatibility}. Official and public-beta start paths remain isolated; QuickSL files/configuration untouched.");
    }

    internal static void RegisterMenuButton()
    {
        const string key = "seed_restart.pause_menu.rebirth";
        var assembly = Assembly.GetExecutingAssembly();
        PauseMenuRegistry.UnregisterButton(key, assembly);
        PauseMenuRegistry.RegisterButton(new PauseMenuButtonOptions(key, ModText.T("换种重开"))
        {
            Order = 20, VisibleWhen = _ => RestartSettings.MenuVisible
        }, (Func<Task>)RestartMenu.RestartFromPauseMenu, assembly);
    }

    internal static RestartController? EnsureController(NGame? game = null)
    {
        if (!_compatible) return null;
        if (Controller != null) return Controller;
        game ??= NGame.Instance;
        if (game == null || !GodotObject.IsInstanceValid(game) || !game.IsInsideTree())
        {
            Log.Debug("[SeedRestart] NGame is not ready yet; controller attachment deferred.");
            return null;
        }
        Controller = new RestartController(game);
        Log.Info("[SeedRestart] Controller attached to active NGame.");
#if RUNTIME_PROBE
        if (!_probeStarted)
        {
            _probeStarted = true;
            RuntimeProbe.Start(game, Controller);
        }
#endif
        return Controller;
    }

    [HarmonyPatch(typeof(NGame), nameof(NGame._Ready))]
    private static class GameReadyPatch
    {
        static void Postfix(NGame __instance)
        {
            EnsureController(__instance);
        }
    }

}
