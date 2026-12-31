using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Logging;
using SeedRestart.Core;

namespace SeedRestart.Network;

internal static class RoomCompatibility
{
    // Keep the original manifests, game version, model hash and all other mods intact.
    // If the game changes this API the unmodified exact comparison remains in force.
    public static void Install()
    {
        var harmony = new Harmony("Foreverain.Rebirth.Room");
        try
        {
            var info = typeof(ConnectionFailureExtraInfo);
            foreach (string method in new[] { "GetMissingModsOnLocal", "GetMissingModsOnRemote" })
            {
                var original = AccessTools.Method(info, method, [typeof(bool)]);
                if (original?.ReturnType != typeof(List<string>)) throw new MissingMethodException(method);
                harmony.Patch(original, postfix: new HarmonyMethod(typeof(RoomCompatibility), nameof(Filter)));
            }
            harmony.Patch(AccessTools.Method(typeof(NetErrorInfo), "GetErrorString", Type.EmptyTypes),
                postfix: new HarmonyMethod(typeof(RoomCompatibility), nameof(Explain)));
            Log.Info("[Rebirth] Room compatibility enabled for " + RestartCompatibility.Version);
        }
        catch
        {
            harmony.UnpatchAll(harmony.Id);
            throw;
        }
    }

    private static void Filter(ConnectionFailureExtraInfo __instance, bool __0, List<string> __result)
    {
        if (__0 || __result.Count == 0) return;
        var local = __instance.localInfo.gameplayAffectingMods;
        var remote = __instance.remoteInfo.gameplayAffectingMods;
        if (!RestartCompatibility.AllowPatch(local, remote)) return;
        __result.RemoveAll(m => m == RestartCompatibility.Entry(local) || m == RestartCompatibility.Entry(remote));
    }

    // Reuse the game's own join failure modal. Keep unrelated differences visible.
    private static void Explain(NetErrorInfo __instance, ref string __result)
    {
        if (__instance.ConnectionExtraInfo is not { } info || __instance.GetReason() != NetError.ModMismatch) return;
        var missingHere = info.GetMissingModsOnLocal(false);
        var missingThere = info.GetMissingModsOnRemote(false);
        var local = RestartCompatibility.Entry(missingThere);
        var remote = RestartCompatibility.Entry(missingHere);
        if (local == null && remote == null) return;
        if (local != null) __result = __result.Replace(local, RestartCompatibility.Display(local));
        if (remote != null) __result = __result.Replace(remote, RestartCompatibility.Display(remote));
        if (missingHere.Count + missingThere.Count == (local == null ? 0 : 1) + (remote == null ? 0 : 1))
        {
            string here = local == null ? ModText.T("未安装") : RestartCompatibility.Display(local);
            string there = remote == null ? ModText.T("未安装") : RestartCompatibility.Display(remote);
            __result = ModText.English
                ? $"Rebirth is incompatible. Use the same release series.\nLocal: {here}\nRemote: {there}"
                : $"Rebirth 不兼容，请安装同一兼容系列的版本。\n本机：{here}\n对方：{there}";
        }
    }
}
