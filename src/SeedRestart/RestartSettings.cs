using System.Diagnostics;
using System.Reflection;
using Godot;
using JmcModLib.Config;
using JmcModLib.Config.UI;
using JmcModLib.Prefabs;
using MegaCrit.Sts2.Core.Debug;
using SeedRestart.Core;

namespace SeedRestart;

public static class RestartSettings
{
    internal const string HotkeyConfigKey = "controls.restart_key";
    internal static readonly Assembly Assembly = typeof(RestartSettings).Assembly;
    internal static string UserDirectory => ProjectSettings.GlobalizePath("user://mod_configs/SeedRestart");
    internal static string BuiltInQuotes => Path.Combine(Path.GetDirectoryName(Assembly.Location)!, "SeedRestart.quotes.cfg");

    internal const string LanguageKey = "general.language";
    [Config("界面语言 / Language", nameof(LanguageChanged), "00 语言 / Language", Key = LanguageKey, Order = 0,
        Description = "只改变本机的 Rebirth 界面。等待语录保留原文。")]
    [UIDropdown("zh-CN", "en")]
    public static string Language = "zh-CN";

    public static void LanguageChanged(string value)
    {
        ModEntry.RegisterMenuButton();
        SettingsLanguage.RefreshPanel();
    }

    [Config("换种重开快捷键", null, "01 操作", Key = HotkeyConfigKey, Order = 1,
        Description = "默认不绑定。多人始终需要全员同意；快捷键遵循下方单人确认设置。")]
    [UIKeybind]
    public static JmcKeyBinding RestartKey = new(Key.None);

    [JmcHotkey(nameof(RestartKey), Key = "rebirth.restart", DebounceMs = 1000)]
    public static void RestartHotkey() => _ = RestartMenu.RestartFromPauseMenu();

    [Config("显示暂停菜单按钮", null, "01 操作", Key = "controls.show_menu", Order = 2,
        Description = "默认开启。未绑定有效快捷键时，即使关闭此项也保留按钮，防止丢失入口。重新打开暂停菜单生效。")]
    [UIToggle]
    public static bool ShowMenuButton = true;

    internal static bool MenuVisible => ShowMenuButton || !RestartKey.Enabled ||
        (!RestartKey.HasKeyboard && !RestartKey.HasController);

    [Config("单人重开前再次确认", null, "01 操作", Key = "controls.confirm_single", Order = 3,
        Description = "默认开启。关闭后单人点击或按快捷键将直接记为失败并重开；多人仍需确认与全员同意。")]
    [UIToggle]
    public static bool ConfirmSingleplayer = true;

    [Config("显示等待语录", null, "02 等待与语录", Key = "quotes.enabled", Order = 1)]
    [UIToggle]
    public static bool ShowQuotes = true;

    [Config("使用自定义语录文件", nameof(QuoteSourceChanged), "02 等待与语录", Key = "quotes.custom", Order = 2,
        Description = "用户目录下的自定义文件不会被工坊更新覆盖。未开启时使用随模组发布的语录。")]
    [UIToggle]
    public static bool UseCustomQuotes = false;

    [Config("自定义语录文件路径", nameof(QuotePathChanged), "02 等待与语录", Key = "quotes.path", Order = 3,
        Description = "仅开启自定义语录时生效。填写绝对路径，或相对于本模组配置目录的文件名；内容使用 quotes 数组 JSON。默认 custom-quotes.cfg。")]
    [UIInput(260)]
    public static string CustomQuotePath = "custom-quotes.cfg";

    [Config("允许客户端发起重开", null, "03 多人（房主设置）", Key = "multiplayer.allow_client", Order = 1,
        Description = "默认开启。房主关闭后拒绝新的客户端请求；不改变已经开始的投票，始终要求全员同意。")]
    [UIToggle]
    public static bool AllowClientRequests = true;

    [Config("多人投票时限（秒）", null, "03 多人（房主设置）", Key = "multiplayer.vote_seconds", Order = 2,
        Description = "由房主决定，开始投票时固定本轮时限并同步给客户端；进行中的投票不受修改影响。")]
    [UIIntSlider(30, 90, 30)]
    public static int VoteSeconds = 30;
    internal static int EffectiveVoteSeconds => VoteSeconds is 30 or 60 or 90 ? VoteSeconds : 30;

    [Config("详细诊断日志", null, "04 状态与诊断", Key = "diagnostics.verbose", Order = 1,
        Description = "记录等待阶段、当前动作与状态、场景切换、存档任务和联机类型。默认关闭；日志不会记录语录文件内容。")]
    [UIToggle]
    public static bool DiagnosticLogging = false;

    internal static string ResolveQuotePath()
    {
        if (!UseCustomQuotes) return BuiltInQuotes;
        string path = CustomQuotePath.Trim();
        if (string.IsNullOrEmpty(path)) throw new InvalidOperationException("自定义语录路径为空");
        return Path.GetFullPath(Path.IsPathRooted(path) ? path : Path.Combine(UserDirectory, path));
    }

    internal static void InitializeFiles()
    {
        Directory.CreateDirectory(UserDirectory);
        string custom = Path.Combine(UserDirectory, "custom-quotes.cfg");
        if (!File.Exists(custom) && File.Exists(BuiltInQuotes)) File.Copy(BuiltInQuotes, custom);
    }

    public static void QuoteSourceChanged(bool value) => ModEntry.Controller?.ReloadQuotes(false);
    public static void QuotePathChanged(string value) => ModEntry.Controller?.ReloadQuotes(false);

    [UIButton("重新读取语录文件", "重新读取", "02 等待与语录", Key = "quotes.reload", Order = 4)]
    public static void ReloadQuotes()
    {
        var controller = ModEntry.EnsureController();
        if (controller != null) controller.ReloadQuotes(true);
        else Message("语录设置", ModText.T("控制器未就绪，请进入游戏后重试。\n") + ModEntry.CompatibilityStatus);
    }

    [UIButton("预览原生等待石板与随机语录", "预览", "02 等待与语录", Key = "quotes.preview", Order = 5)]
    public static void Preview()
    {
        var controller = ModEntry.EnsureController();
        if (controller != null) controller.PreviewWaiting();
        else Message("预览暂不可用", ModEntry.CompatibilityStatus);
    }

    [UIButton("当前兼容状态", "查看状态", "04 状态与诊断", Key = "diagnostics.status", Order = 2)]
    public static void ShowStatus()
    {
        var sl = ModEntry.Controller?.QuickSlStatus ?? ModText.T("尚未进入对局，未检查");
        var game = ReleaseInfoManager.Instance.ReleaseInfo?.Version ?? "unknown";
        var status = ModEntry.Controller?.AvailabilitySummary ?? (ModText.English ? "Not in a run" : "尚未进入对局");
        Message("Rebirth · 兼容状态", ModText.English
            ? $"Mod: {ModEntry.Version}\nGame: {game}\n{ModEntry.CompatibilityStatus}\nQuickSL: {sl}\nStatus: {status}\nConfig folder: {UserDirectory}"
            : $"模组：{ModEntry.Version}\n游戏：{game}\n{ModEntry.CompatibilityStatus}\nQuickSL：{sl}\n可用状态：{status}\n配置目录：{UserDirectory}");
    }

    [UIButton("语录文件状态", "查看", "02 等待与语录", Key = "quotes.status", Order = 6)]
    public static void QuoteStatus() => Message("语录文件状态", ModEntry.Controller?.QuoteStatus ?? "进入游戏后读取语录。保持 JSON 的 quotes 数组格式。");

    [UIButton("打开配置目录（含自定义语录）", "打开目录", "04 状态与诊断", Key = "diagnostics.config_dir", Order = 3)]
    public static void OpenConfigDirectory() => OpenDirectory(UserDirectory);

    [UIButton("打开游戏日志目录", "打开日志", "04 状态与诊断", Key = "diagnostics.log_dir", Order = 4)]
    public static void OpenLogDirectory() => OpenDirectory(ProjectSettings.GlobalizePath("user://logs"));

    private static void OpenDirectory(string path)
    {
        try
        {
            Directory.CreateDirectory(path);
            Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { path }, UseShellExecute = true });
        }
        catch (Exception e) { Message("打开目录失败", e.Message); }
    }

    internal static void Message(string title, string body) => _ = JmcConfirmationPopup.ShowMessageAsync(ModText.T(title), ModText.T(body), ModText.T("知道了"), true, Assembly);
}
