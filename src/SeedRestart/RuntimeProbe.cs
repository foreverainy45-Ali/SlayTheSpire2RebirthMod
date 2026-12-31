#if RUNTIME_PROBE
using System.Reflection;
using System.Text.Json;
using Godot;
using HarmonyLib;
using JmcModLib.Prefabs;
using JmcModLib.UI.PauseMenu;
using JmcModLib.Config;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Daily;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Unlocks;

namespace SeedRestart;

// Compiled only into isolated integration-test builds. Never included in distribution.
internal static class RuntimeProbe
{
    // Allow a second isolated QA pair while a manual co-op session is open.
    private static ushort _testPort;
    private static void UseTestPort(ref ushort port) => port = _testPort;

    private static string? _fault;
    internal static void Fault(string point)
    {
        if (_fault != point) return;
        _fault = null;
        throw new InvalidOperationException("Injected Rebirth failure at " + point);
    }

    public static void Start(NGame game, RestartController controller)
    {
        var directory = System.Environment.GetEnvironmentVariable("SEEDRESTART_PROBE_DIR");
        if (string.IsNullOrEmpty(directory)) return;
        if (!OS.GetUserDataDir().Contains("SlayTheSpire2_SeedRestart_Test", StringComparison.Ordinal))
            throw new InvalidOperationException("Probe refuses to touch a real game profile: " + OS.GetUserDataDir());
        Directory.CreateDirectory(directory);
        if (ushort.TryParse(System.Environment.GetEnvironmentVariable("SEEDRESTART_PROBE_PORT"), out _testPort) && _testPort > 1024)
        {
            var prefix = new HarmonyMethod(typeof(RuntimeProbe), nameof(UseTestPort));
            const string transport = "MegaCrit.Sts2.Core.Multiplayer.Transport.ENet.";
            ModEntry.Harmony.Patch(AccessTools.Method(transport + "ENetHost:StartHost"), prefix: prefix);
            ModEntry.Harmony.Patch(AccessTools.Method(transport + "ENetClient:ConnectToHost"), prefix: prefix);
        }
        if (System.Environment.GetEnvironmentVariable("SEEDRESTART_PROBE_AUTO_SL") == "1")
        {
            var quickSl = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "QuickSL");
            var popup = quickSl?.GetType("QuickSL.UI.QuickSlPopupService");
            if (popup != null)
            {
                ModEntry.Harmony.Patch(AccessTools.Method(popup, "ShowConfirmationAsync"), prefix: new HarmonyMethod(typeof(RuntimeProbe), nameof(AutoApproveTestSl)));
                _quickSlAutoApprovalInstalled = true;
            }
            else
                Log.Info("[SeedRestart.Probe] QuickSL has not loaded yet; confirmation auto-approval will be installed lazily.");
        }
        Log.Info("[SeedRestart.Probe] isolated user data: " + OS.GetUserDataDir());
        _ = Run(game, controller, directory);
    }

    private static async Task Run(NGame game, RestartController controller, string directory)
    {
        try
        {
            var startup = AccessTools.Property(typeof(NGame), "GameStartupComplete")?.GetValue(game) as Task;
            if (startup != null) await startup;
            else for (int i = 0; i < 60; i++) await game.ToSignal(game.GetTree(), SceneTree.SignalName.ProcessFrame);
            var requestedGameMode = Enum.TryParse<GameMode>(System.Environment.GetEnvironmentVariable("SEEDRESTART_PROBE_GAME_MODE"), out var probeMode)
                ? probeMode : GameMode.Standard;
            string? requiredEpoch = requestedGameMode.ToString() switch
            {
                "Daily" => "DAILY_RUN_EPOCH",
                "Blitz" => "BLITZ_EPOCH",
                "Dread" => "DREAD_EPOCH",
                _ => null
            };
            if (requiredEpoch != null && !SaveManager.Instance.Progress.Epochs.Any(e => e.Id == requiredEpoch && e.State == EpochState.Revealed))
            {
                SaveManager.Instance.Progress.ObtainEpochOverride(requiredEpoch, EpochState.Revealed);
                SaveManager.Instance.SaveProgressFile();
                Log.Info("[SeedRestart.Probe] Granted isolated test epoch " + requiredEpoch + ".");
            }
            NModalContainer.Instance?.Clear();
            SaveManager.Instance.SetFtuesEnabled(false);
            var mode = System.Environment.GetEnvironmentVariable("SEEDRESTART_PROBE_MODE") ?? "single";
            int expectedPlayers = int.TryParse(System.Environment.GetEnvironmentVariable("SEEDRESTART_PROBE_PLAYERS"), out int expected) ? expected : 2;
            if (mode == "single")
            {
                var requestedMode = requestedGameMode;
                DateTimeOffset? dailyTime = requestedMode == GameMode.Daily ? DateTimeOffset.UtcNow : null;
                string seed = requestedMode == GameMode.Daily
                    ? GetDailySeed(dailyTime!.Value)
                    : requestedMode.ToString() == "Blitz" ? "BLITZTEST1" : "SEEDTEST1";
                await StartTestRun(game, seed, requestedMode, dailyTime);
            }
            bool launched = false;
            long serial = 0;
            int frame = 0;
            while (game.IsInsideTree())
            {
                await game.ToSignal(game.GetTree(), SceneTree.SignalName.ProcessFrame);
                if (++frame % 8 != 0) continue;
                EnsureQuickSlAutoApprovalIfAvailable();
                if (!launched && mode != "single" && RunManager.Instance.DebugOnlyGetState() == null)
                {
                    foreach (var node in game.FindChildren("*", "", true, false))
                    {
                        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                        var type = node.GetType();
                        var lobby = type.GetProperty("Lobby", flags)?.GetValue(node) as StartRunLobby
                            ?? type.GetField("_lobby", flags)?.GetValue(node) as StartRunLobby;
                        if (lobby == null || lobby.Players.Count < expectedPlayers) continue;
                        for (int i = 0; i < lobby.Players.Count; i++)
                        {
                            var entry = lobby.Players[i];
                            entry.unlockState = UnlockState.all.ToSerializable();
                            lobby.Players[i] = entry;
                        }
                        var character = mode == "host" ? (CharacterModel)ModelDb.Character<Ironclad>() : ModelDb.Character<Silent>();
                        if (lobby.LocalPlayer.character.Id != character.Id)
                        {
                            var setCharacter = AccessTools.Method(typeof(StartRunLobby), "SetLocalCharacter")!;
                            setCharacter.Invoke(lobby, setCharacter.GetParameters().Length == 2
                                ? [character, false] : [character]);
                        }
                        if (!lobby.LocalPlayer.isReady) lobby.SetReady(true);
                        break;
                    }
                }
                var manager = RunManager.Instance;
                var state = manager.DebugOnlyGetState();
                if (!launched && state != null)
                {
                    launched = true;
                    // The test launch flag would otherwise create/join another lobby on every menu return.
                    if (AccessTools.Field(typeof(MegaCrit.Sts2.Core.Helpers.CommandLineHelper), "_args")?.GetValue(null)
                        is IDictionary<string, string> args) args.Remove("fastmp");
                }
                var localPlayer = state == null ? null : LocalContext.GetMe(state);
                var request = AccessTools.Field(typeof(RestartController), "_request").GetValue(controller);
                var commandPath = Path.Combine(directory, "command.json");
                if (File.Exists(commandPath))
                {
                    JsonDocument command;
                    try
                    {
                        using var stream = new FileStream(commandPath, FileMode.Open, System.IO.FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                        command = JsonDocument.Parse(stream);
                    }
                    catch (IOException) { continue; }
                    catch (JsonException) { continue; }
                    using var commandScope = command;
                    var id = command.RootElement.GetProperty("id").GetInt64();
                    if (id > serial)
                    {
                        serial = id;
                        string operation = command.RootElement.GetProperty("operation").GetString()!;
                        Log.Info("[SeedRestart.Probe] command " + serial + " " + operation);
                        switch (operation)
                        {
                            case "fault": _fault = command.RootElement.GetProperty("value").GetString(); break;
                            case "request":
                                AccessTools.Method(typeof(RestartController), "Bind").Invoke(controller, null);
                                AccessTools.Method(typeof(RestartController), "SendRequest").Invoke(controller, null);
                                break;
                            case "request_ui":
                                _ = RestartMenu.RestartFromPauseMenu();
                                break;
                            case "confirm_ui":
                                PressPopupButton(true);
                                break;
                            case "cancel_ui":
                                PressPopupButton(false);
                                break;
                            case "agree":
                                if (!PressPopupButton(true)) AccessTools.Method(typeof(RestartController), "Vote").Invoke(controller, [true]);
                                break;
                            case "reject":
                                if (!PressPopupButton(false)) AccessTools.Method(typeof(RestartController), "Vote").Invoke(controller, [false]);
                                break;
                            case "cancel_vote_ui":
                                var button = game.GetNode<NVerticalPopup>("SeedRestartVoteWaiting/NativeStoneVotePopup/VerticalPopup").NoButton;
                                button.EmitSignal(MegaCrit.Sts2.Core.Nodes.GodotExtensions.NClickableControl.SignalName.Released, button);
                                break;
                            case "cancel": AccessTools.Method(typeof(RestartController), "Abort").Invoke(controller, ["probe cancellation"]); break;
                            case "preview": controller.PreviewWaiting(); break;
                            case "close_preview":
                                if (AccessTools.Field(typeof(RestartController), "_ui").GetValue(controller) is RestartUi view) view.Close();
                                break;
                            case "language":
                                var selector = game.FindChildren("RebirthLanguage", "OptionButton", true, false)
                                    .OfType<OptionButton>().First();
                                long index = command.RootElement.GetProperty("value").GetInt64();
                                selector.Select((int)index);
                                selector.EmitSignal(OptionButton.SignalName.ItemSelected, index);
                                break;
                            case "config":
                                string configKey = command.RootElement.GetProperty("key").GetString()!;
                                object configValue = command.RootElement.GetProperty("value").ValueKind switch
                                {
                                    JsonValueKind.True => true, JsonValueKind.False => false,
                                    JsonValueKind.Number => command.RootElement.GetProperty("value").GetInt32(),
                                    _ => command.RootElement.GetProperty("value").GetString()!
                                };
                                if (!ConfigManager.SetValue(configKey, configValue, typeof(RestartSettings).Assembly))
                                    throw new InvalidOperationException("Config update failed: " + configKey);
                                break;
                            case "sl":
                                var service = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "QuickSL").GetType("QuickSL.Core.QuickSlService")!;
                                EnsureQuickSlAutoApproval();
                                _ = (Task)AccessTools.Method(service, "RequestQuickSlAsync").Invoke(null, null)!;
                                break;
                            case "combat":
                                _ = manager.EnterMapCoord(state!.Map.GetPointsInRow(1).First().coord);
                                break;
                            case "screenshot":
                                var image = game.GetViewport().GetTexture().GetImage();
                                image.SavePng(Path.Combine(directory, "viewport.png"));
                                break;
                            case "exit": game.GetTree().Quit(); return;
                        }
                    }
                }
                var status = new
                {
                    time = DateTimeOffset.UtcNow, serial,
                    seed = state?.Rng.StringSeed, room = state?.CurrentRoom?.GetType().Name,
                    gameMode = state?.GameMode.ToString(), ascension = state?.AscensionLevel,
                    acts = state?.Acts.Select(a => a.Id.ToString()),
                    modifiers = state?.Modifiers.Select(m => m.ToSerializable()),
                    dailyTime = manager.DailyTime, totalFloor = state?.TotalFloor,
                    startedWithNeow = state?.ExtraFields.StartedWithNeow,
                    players = state?.Players.Select(p => new { id = p.NetId, character = p.Character.Id.ToString(), rotating = GameCompatibility.IsRotatingDread(p) }),
                    settingsEntries = ConfigManager.GetEntries(typeof(RestartSettings).Assembly).Select(e => e.Key),
                    language = ModText.LanguageName(RestartSettings.Language),
                    menuLabel = PauseMenuRegistry.GetEntries(typeof(RestartMenu).Assembly)
                        .FirstOrDefault(e => e.Key == "seed_restart.pause_menu.rebirth")?.Text,
                    settingsLabel = JmcModLib.Utils.L10n.ResolveAny([], "显示暂停菜单按钮", assembly: typeof(RestartSettings).Assembly),
                    menuVisible = RestartSettings.MenuVisible, quotesEnabled = RestartSettings.ShowQuotes,
                    voteSeconds = RestartSettings.EffectiveVoteSeconds, allowClient = RestartSettings.AllowClientRequests,
                    confirmSingleplayer = RestartSettings.ConfirmSingleplayer, quoteStatus = controller.QuoteStatus,
                    dreadStreak = ReadDreadStreak(localPlayer, mode == "single"),
                    netType = manager.NetService?.Type.ToString(), connected = manager.NetService?.IsConnected,
                    netIdentity = manager.NetService == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(manager.NetService),
                    mainMenu = game.MainMenu != null, fault = _fault, version = ModEntry.Version,
                    popupText = (NModalContainer.Instance?.OpenModal as Node)?.FindChildren("*", "", true, false)
                        .OfType<RichTextLabel>().Select(label => label.Text).Where(t => t.Length > 0).ToArray(),
                    request, committed = controller.IsCommitted,
                    nativeLoadingOpen = controller.NativeLoadingOpen,
                    nativeVoteOpen = controller.NativeVoteOpen,
                    waitingText = controller.NativeVoteOpen
                        ? game.GetNodeOrNull<Node>("SeedRestartVoteWaiting/NativeStoneVotePopup")?.FindChildren("*", "", true, false)
                            .OfType<RichTextLabel>().Select(label => label.Text).Where(t => t.Length > 0).ToArray()
                        : null,
                    loadingStatus = controller.LoadingStatus,
                    loadingQuote = controller.LoadingQuote,
                    renderedQuote = controller.RenderedQuote,
                    quoteBottomCentered = controller.QuoteBottomCentered,
                    preparing = AccessTools.Field(typeof(RestartController), "_preparing").GetValue(controller),
                    failed = AccessTools.Field(typeof(RestartController), "_failedAfterCommit").GetValue(controller),
                    userDir = OS.GetUserDataDir(), isChangingRooms = GameCompatibility.ManagerFlag(manager, "IsChangingRooms"),
                    slBusy = new QuickSlCompatibilityView(controller).Busy,
                    pauseMenuButtonRegistered = PauseMenuRegistry.GetEntries(typeof(RestartMenu).Assembly)
                        .Any(e => e.Key == "seed_restart.pause_menu.rebirth"),
                    fallbackOpen = game.HasNode("SeedRestartOverlay"),
                    popupOpen = NModalContainer.Instance?.OpenModal != null,
                    popupAvailable = JmcConfirmationPopup.IsAvailable,
                    losses = ReadLosses(localPlayer),
                    runs = ReadRuns(),
                    historyFiles = Directory.GetFiles(OS.GetUserDataDir(), "*.run", SearchOption.AllDirectories).Length
                };
                File.WriteAllText(Path.Combine(directory, "state.json"), JsonSerializer.Serialize(status, new JsonSerializerOptions { WriteIndented = true }));
            }
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(directory, "error.txt"), e.ToString()); Log.Error("[SeedRestart.Probe] " + e); }
    }

    private static bool AutoApproveTestSl(ref Task<bool> __result)
    {
        __result = Task.FromResult(true);
        return false;
    }

    private static string GetDailySeed(DateTimeOffset time)
    {
        var method = AccessTools.Method(typeof(DailyRunUtility), "GetDailySeed");
        return method == null ? time.ToString("dd_MM_yyyy") + "_1P" : (string)method.Invoke(null, [time, 1])!;
    }

    private static async Task StartTestRun(NGame game, string seed, GameMode mode, DateTimeOffset? dailyTime)
    {
        var method = typeof(NGame).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Single(m => m.Name == "StartNewSingleplayerRun");
        object first = method.GetParameters()[0].ParameterType == typeof(CharacterModel)
            ? ModelDb.Character<Ironclad>()
            : Player.CreateForNewRun<Ironclad>(UnlockState.all, 1);
        if (mode.ToString() == "Dread" && first is Player dreadPlayer)
            AccessTools.Property(dreadPlayer.ExtraFields.GetType(), "IsPlayingRotatingCharacter")?.SetValue(dreadPlayer.ExtraFields, true);
        int ascension = mode.ToString() == "Dread" ? 10 : 0;
        object?[] args = method.GetParameters().Length == 9
            ? [first, true, ActModel.GetDefaultList(), Array.Empty<ModifierModel>(), seed, mode, false, ascension, dailyTime]
            : [first, true, ActModel.GetDefaultList(), Array.Empty<ModifierModel>(), seed, mode, ascension, dailyTime];
        await (Task)method.Invoke(game, args)!;
    }

    // v0.115 splits character statistics by mode and exposes aggregate progress methods.
    private static object? ReadLosses(Player? player)
    {
        var progress = SaveManager.Instance.Progress;
        if (progress.GetType().GetMethod("GetTotalNumberOfLosses", Type.EmptyTypes) is { } total)
            return total.Invoke(progress, null);
        var stats = player == null ? null : progress.GetStatsForCharacter(player.Character.Id);
        return stats?.GetType().GetProperty("TotalLosses")!.GetValue(stats);
    }

    private static object? ReadRuns()
    {
        var progress = SaveManager.Instance.Progress;
        return progress.GetType().GetMethod("GetTotalNumberOfRuns", Type.EmptyTypes)?.Invoke(progress, null)
            ?? progress.GetType().GetProperty("NumberOfRuns")!.GetValue(progress);
    }

    private static object? ReadDreadStreak(Player? player, bool singleplayer)
    {
        var stats = player == null ? null : SaveManager.Instance.Progress.GetStatsForCharacter(player.Character.Id);
        return stats == null ? null : AccessTools.Property(stats.GetType(),
            singleplayer ? "CurrentSingleplayerDreadWinStreak" : "CurrentMultiplayerDreadWinStreak")?.GetValue(stats);
    }

    private static bool _quickSlAutoApprovalInstalled;
    private static void EnsureQuickSlAutoApprovalIfAvailable()
    {
        if (_quickSlAutoApprovalInstalled || System.Environment.GetEnvironmentVariable("SEEDRESTART_PROBE_AUTO_SL") != "1") return;
        if (!AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "QuickSL")) return;
        EnsureQuickSlAutoApproval();
    }

    private static void EnsureQuickSlAutoApproval()
    {
        if (_quickSlAutoApprovalInstalled || System.Environment.GetEnvironmentVariable("SEEDRESTART_PROBE_AUTO_SL") != "1") return;
        var popup = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "QuickSL").GetType("QuickSL.UI.QuickSlPopupService")!;
        ModEntry.Harmony.Patch(AccessTools.Method(popup, "ShowConfirmationAsync"), prefix: new HarmonyMethod(typeof(RuntimeProbe), nameof(AutoApproveTestSl)));
        _quickSlAutoApprovalInstalled = true;
    }

    private static bool PressPopupButton(bool confirm)
    {
        var modal = NModalContainer.Instance?.OpenModal;
        if (modal == null)
        {
            Log.Warn("[SeedRestart.Probe] popup command ignored because no native popup is open");
            return false;
        }
        var popup = ((Node)modal).GetNode<NVerticalPopup>("VerticalPopup");
        var button = confirm ? popup.YesButton : popup.NoButton;
        button.EmitSignal(MegaCrit.Sts2.Core.Nodes.GodotExtensions.NClickableControl.SignalName.Released, button);
        return true;
    }

    private sealed class QuickSlCompatibilityView(RestartController controller)
    {
        public bool Busy => ((QuickSlCompatibility)AccessTools.Field(typeof(RestartController), "_sl").GetValue(controller)!).IsBusy;
    }
}
#endif
