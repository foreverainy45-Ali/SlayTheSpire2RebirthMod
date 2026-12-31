namespace SeedRestart;

// Translate only at display time. Network details and config keys remain unchanged.
internal static class EnglishText
{
    private static readonly Dictionary<string, string> Labels = new(StringComparer.Ordinal)
    {
        ["只改变本机的 Rebirth 界面。等待语录保留原文。"] = "Only affects Rebirth on this device. Loading quotes stay in their original language.",
        ["换种重开快捷键"] = "Restart hotkey",
        ["01 操作"] = "01 Controls",
        ["默认不绑定。多人始终需要全员同意；快捷键遵循下方单人确认设置。"] = "Unbound by default. The single-player confirmation setting also applies to this hotkey. Co-op always requires a unanimous vote.",
        ["显示暂停菜单按钮"] = "Show pause menu button",
        ["默认开启。未绑定有效快捷键时，即使关闭此项也保留按钮，防止丢失入口。重新打开暂停菜单生效。"] = "On by default. If no hotkey is bound, the button stays visible. Reopen the pause menu to see changes.",
        ["单人重开前再次确认"] = "Confirm before restarting solo",
        ["默认开启。关闭后单人点击或按快捷键将直接记为失败并重开；多人仍需确认与全员同意。"] = "On by default. Turn this off to immediately record a loss and restart in single-player. Co-op still requires confirmation and a unanimous vote.",
        ["显示等待语录"] = "Show loading quotes",
        ["02 等待与语录"] = "02 Loading & Quotes",
        ["使用自定义语录文件"] = "Use custom quotes",
        ["用户目录下的自定义文件不会被工坊更新覆盖。未开启时使用随模组发布的语录。"] = "Workshop updates leave your custom file untouched. Turn this off to use the bundled Chinese quotes.",
        ["自定义语录文件路径"] = "Custom quote file",
        ["仅开启自定义语录时生效。填写绝对路径，或相对于本模组配置目录的文件名；内容使用 quotes 数组 JSON。默认 custom-quotes.cfg。"] = "Use an absolute path or a file name relative to the mod's config folder. The JSON file must contain a quotes array. Default: custom-quotes.cfg.",
        ["允许客户端发起重开"] = "Allow client requests",
        ["03 多人（房主设置）"] = "03 Multiplayer (Host)",
        ["默认开启。房主关闭后拒绝新的客户端请求；不改变已经开始的投票，始终要求全员同意。"] = "On by default. Turn this off to let only the host start a vote. Current votes are unaffected. Everyone must agree.",
        ["多人投票时限（秒）"] = "Vote timeout (seconds)",
        ["由房主决定，开始投票时固定本轮时限并同步给客户端；进行中的投票不受修改影响。"] = "The host sets the time limit for everyone when a vote starts. Changes apply to the next vote.",
        ["详细诊断日志"] = "Detailed logging",
        ["04 状态与诊断"] = "04 Status & Diagnostics",
        ["记录等待阶段、当前动作与状态、场景切换、存档任务和联机类型。默认关闭；日志不会记录语录文件内容。"] = "Log pending actions, transitions, saves and connection type. Off by default. Quote contents are never logged.",
        ["自定义语录路径为空"] = "The custom quote path is empty.",
        ["重新读取语录文件"] = "Reload quote file",
        ["重新读取"] = "Reload",
        ["语录设置"] = "Quote Settings",
        ["控制器未就绪，请进入游戏后重试。\n"] = "The controller isn't ready. Enter a run and try again.\n",
        ["预览原生等待石板与随机语录"] = "Preview loading screen and quote",
        ["预览"] = "Preview",
        ["预览暂不可用"] = "Preview Unavailable",
        ["当前兼容状态"] = "Compatibility",
        ["查看状态"] = "View Status",
        ["尚未进入对局，未检查"] = "Not checked yet",
        ["Rebirth · 兼容状态"] = "Rebirth · Compatibility",
        ["语录文件状态"] = "Quote file status",
        ["查看"] = "View",
        ["进入游戏后读取语录。保持 JSON 的 quotes 数组格式。"] = "Enter a run to load quotes. Use a JSON file with a quotes array.",
        ["打开配置目录（含自定义语录）"] = "Config folder and custom quotes",
        ["打开目录"] = "Open Folder",
        ["打开游戏日志目录"] = "Game logs",
        ["打开日志"] = "Open Logs",
        ["打开目录失败"] = "Could Not Open Folder",
        ["知道了"] = "OK",
        ["换种重开"] = "Rebirth",
        ["尚未检查"] = "Not checked yet",
        ["接口检查通过："] = "Compatible: ",
        ["功能停用："] = "Disabled: ",
        ["换种重开暂不可用"] = "Rebirth Unavailable",
        ["游戏控制器尚未就绪，请关闭暂停菜单后重试；若持续出现，请保留最新日志。"] = "Close the pause menu and try again. If the problem persists, keep your latest log.",
        ["尚未读取"] = "Not loaded yet",
        ["重开流程正在进行"] = "Restart in progress",
        ["当前对局可以发起重开"] = "Ready to restart",
        ["未安装（可选依赖）"] = "Not installed (optional)",
        ["兼容，正在执行"] = "Compatible, busy",
        ["兼容，就绪"] = "Compatible, ready",
        ["暂时无法预览"] = "Preview Unavailable",
        ["请等待换种或快速 SL 流程完成后再预览。"] = "Wait for Rebirth or QuickSL to finish before previewing.",
        ["当前对局已改变"] = "The run has changed.",
        ["已发出请求，正在等待房主响应"] = "Request sent. Waiting for the host.",
        ["当前无法换种重开"] = "Rebirth Unavailable",
        ["确认重开每日挑战"] = "Restart the Daily Climb?",
        ["确认换种重开"] = "Restart with a New Seed?",
        ["当前每日挑战会在全员同意后结束，并为每位玩家记为失败。\n\n保留当日固定种子、角色、难度和选项，在当前房间回到第一幕涅奥？"] = "If everyone agrees, each player takes a loss.\n\nReturn to Neow in this lobby with today's seed, characters, difficulty and modifiers?",
        ["当前每日挑战会立即结束并记为失败。\n\n保留当日固定种子、角色、难度和选项，回到第一幕涅奥？"] = "This will end your Daily Climb and count as a loss.\n\nReturn to Neow with today's seed, character, difficulty and modifiers?",
        ["当前对局会在全员同意后结束，并为每位玩家记为失败。\n\n保留各自角色与难度，在当前房间使用新随机种子重新开始？"] = "If everyone agrees, each player takes a loss.\n\nRestart in this lobby with a new seed and keep your characters and Ascension?",
        ["当前对局会立即结束并记为失败。\n\n保留当前角色与难度，使用新的随机种子重新开始？"] = "This will end your run and count as a loss.\n\nRestart with a new seed and keep your character and Ascension?",
        ["发起全员确认"] = "Start Vote",
        ["记为失败并重开"] = "Take Loss & Restart",
        ["取消"] = "Cancel",
        ["当前不在可重开的对局中"] = "No active run to restart.",
        ["快速 SL 正在审批或加载，请完成后再请求换种"] = "Wait for QuickSL to finish voting or loading.",
        ["无法安全判断 QuickSL 状态，换种重开已停用。请在模组设置中查看兼容状态。"] = "Rebirth can't check QuickSL safely. Check compatibility in the mod settings.",
        ["当前模式尚未验证兼容（支持普通、每日、Blitz、Dread）"] = "Only Standard, Daily Climb, Blitz and Dread have been tested.",
        ["当前自定义修正项尚未验证兼容"] = "These custom modifiers have not been tested.",
        ["当前联机模式不受支持"] = "Unsupported multiplayer mode.",
        ["正在切换场景，请稍后重试"] = "Changing scenes. Try again shortly.",
        ["请等待所有原对局玩家连接完成"] = "Wait for everyone in the original run to reconnect.",
        ["已有另一轮重开投票"] = "A vote is already in progress.",
        ["房主已关闭客户端发起重开；请由房主发起"] = "Only the host can request a restart.",
        ["对局已改变，请重新请求"] = "The run has changed. Please try again.",
        ["玩家取消或未能准备新局"] = "A player canceled or could not prepare the new run.",
        ["快速 SL 正在执行"] = "QuickSL is busy.",
        ["玩家拒绝了重开请求"] = "A player declined the restart.",
        ["是否同意重开每日挑战？"] = "Restart the Daily Climb?",
        ["是否同意换种重开？"] = "Restart with a New Seed?",
        ["有玩家请求结束当前每日挑战。全员同意后，本局会记为失败，并保留当日固定种子、选项和各自当前角色，在原房间回到第一幕涅奥。"] = "A player wants to restart. If everyone agrees, the run counts as a loss. Return to Neow in this lobby with today's seed, modifiers and characters?",
        ["有玩家请求结束当前对局。全员同意后，本局会记为失败，并使用各自当前角色在原房间以新种子重新开始。"] = "A player wants to restart. If everyone agrees, the run counts as a loss. Restart in this lobby with a new seed and the same characters?",
        ["同意并记为失败"] = "Accept Loss",
        ["拒绝"] = "Decline",
        ["等待房主响应超时"] = "The host did not respond in time.",
        ["等待房主响应超时，请重试"] = "The host did not respond. Please try again.",
        ["联机连接已断开"] = "Disconnected.",
        ["玩家成员发生变化"] = "The player list changed.",
        ["快速 SL 已开始，取消换种请求"] = "QuickSL started. Restart canceled.",
        ["新局加载超时，请保留恢复文件和日志"] = "Loading timed out. Keep the recovery file and logs.",
        ["等待其他玩家准备"] = "Waiting for other players",
        ["投票超时，未全员同意"] = "Vote timed out before everyone agreed.",
        ["场景切换尚未结束"] = "Still changing scenes",
        ["开局配置已改变"] = "Run settings changed.",
        ["自动存档尚未完成"] = "Waiting for autosave",
        ["联机会话未保持"] = "The multiplayer session ended.",
        ["重开计划已丢失"] = "Restart plan missing.",
        ["新局自动存档未确认写入；保留恢复副本"] = "Could not verify the new autosave. The recovery copy was kept.",
        ["正在准备新局，等待安全切换…"] = "Waiting for a safe moment to restart…",
        ["正在准备新局，请稍候…"] = "Preparing your run…",
        ["正在进入新局，等待其他玩家加载…"] = "Waiting for other players to load…",
        ["正在加载新局资源…"] = "Loading the new run…",
        ["正在重建每日挑战…"] = "Restarting the Daily Climb…",
        ["正在创建新种子对局…"] = "Creating a run with a new seed…",
        ["取消请求"] = "Cancel Vote",
        ["发起人取消了重开"] = "The initiator canceled the restart.",
        ["拒绝并取消"] = "Withdraw Vote",
        ["同意"] = "Accept",
        ["正在加载新局资源…（仅预览）"] = "Loading the new run… (Preview)",
        ["关闭预览"] = "Close Preview",
        ["Rebirth · 快速重开"] = "Rebirth",
        ["玩家成员发生变化，已取消重开"] = "Players changed. Restart canceled.",
        ["等待新局加载超时"] = "Loading timed out.",
        ["重开请求超时"] = "Restart request timed out.",
        ["语录配置缺少 quotes 数组"] = "Missing quotes array.",
        ["语录配置没有有效文本"] = "No valid quotes found.",
        ["每日挑战必须保留当日固定种子"] = "The Daily Climb must keep today's seed.",
        ["该模式必须使用新种子"] = "This mode requires a new seed.",
        ["每日挑战必须保留固定幕列表"] = "The Daily Climb must keep the original acts.",
        ["每日挑战时间信息缺失，已阻止重开"] = "Missing Daily Climb date. Restart blocked.",
        ["无法备份当前自动存档，已阻止重开"] = "Could not back up the autosave. Restart blocked.",
        ["新局没有第一幕"] = "Act 1 is missing.",
        ["模型库中未找到 EVENT.NEOW"] = "Missing EVENT.NEOW.",
        ["正式版原生新局入口未返回 RunState"] = "Missing RunState after restart.",
        ["正式版生成房间后没有 RunState"] = "Missing RunState after room creation.",
        ["游戏原生提示框创建失败"] = "Could not create the game popup.",
        ["游戏原生提示框正文节点不可用"] = "Popup text node unavailable.",
    };

    private static readonly (string Chinese, string English)[] Prefixes =
    [
        ("重开失败：", "Restart failed: "),
        ("等待安全切换超时：", "Timed out waiting to restart: "),
        ("语录配置不存在：", "Quote file not found: "),
        ("读取语录配置失败：", "Could not read quotes: "),
        ("语录配置 JSON 无效：", "Invalid quote JSON: ")
    ];

    internal static string Translate(string text)
    {
        if (Labels.TryGetValue(text, out var label)) return label;
        foreach (var (chinese, english) in Prefixes)
        {
            if (!text.StartsWith(chinese, StringComparison.Ordinal)) continue;
            var detail = text[chinese.Length..];
            return english + TranslateDetail(detail);
        }
        return TranslateDetail(text);
    }

    private static string TranslateDetail(string text)
    {
        if (text.StartsWith("动作 ", StringComparison.Ordinal) && text.EndsWith('）'))
            return "Waiting for " + text[3..^1].Replace(" 尚未完成（", " (") + ")";
        return Labels.GetValueOrDefault(text, text);
    }
}
