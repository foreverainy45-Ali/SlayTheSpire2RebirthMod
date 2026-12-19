# Rebirth 项目发布约定

- 发布时更新现有 Steam 创意工坊条目 `3840381989`，默认公开可见。保留原条目 ID、标题和封面，除非用户另有要求。
- 只跟进最新正式版和 public-beta。每次发布前核对这两个分支的实际测试版本，工坊简介写明各自的具体版本号。省略历史兼容列表和对未来版本的兼容承诺。
- 工坊简介用简短中文概括核心功能、操作、联机条件和失败结算。写清全部必要前置、最低版本和安装链接，与模组清单及工坊依赖保持一致。QuickSL 为可选兼容项，未安装时也应能换种，避免按其精确版本号限制使用。
- 发布前核对测试记录、版本、正式构建和上传内容，确保不含测试驱动。按用户发布指令同步 GitHub 的 main 分支和对应版本标签，核对上传结果与远端提交。

## 本机开发环境（Windows）

在 PowerShell 7 中进入仓库根目录 `$HOME\Workshop\SlayTheSpire2Mod\rebirth`。Git 推送和工坊上传是两个独立操作。**仅要求提交、推送或准备发布包时，不运行上传命令，不改工坊主页。**

| 项目 | 本机配置 |
| --- | --- |
| 工具链 | Scoop 管理 Git、gh 和 mise。项目用 mise 管理 .NET 9 SDK，已验证 `9.0.321`。系统 `dotnet` 可能只有运行时。 |
| 游戏 | Steam App ID `2868840`。环境变量 `Sts2Dir` 指向 `D:\SteamLibrary\steamapps\common\Slay the Spire 2`。游戏版本见该目录的 `release_info.json`。 |
| 必需前置 | `JmcModLibDir` 指向 `D:\SteamLibrary\steamapps\workshop\content\2868840\3747526103`。构建引用 `JmcModLib.Runtime.dll`。最低版本 1.10.0，本机验证过 1.10.2。 |
| 可选联测 | 同级目录 `3747539544` 为 QuickSL，本机验证过 1.9.2。测试也要覆盖未安装 QuickSL 的情况。 |
| 上传器 | [Mega Crit 官方 ModUploader](https://github.com/megacrit/sts2-mod-uploader/releases)，本机为 v0.4.0。Windows x64 包解压到 `.tools\ModUploader-win-x64`，保留同目录的 `steam_api64.dll` 和 `steam_appid.txt`。 |
| 工坊工作区 | `.work\SeedRestartWorkshop`。根目录的 `mod_id.txt` 应为 `3840381989`，对应[原条目](https://steamcommunity.com/sharedfiles/filedetails/?id=3840381989)。只将模组发布文件放入 `content\`。 |

`mise.local.toml` 提供 SDK 版本、两个路径变量和 `prepare` 任务，调用 `.tools\Prepare-Local.ps1`。这些配置、上传器和工作区都在本机，不随 Git 克隆。勿提交工具、游戏程序集、订阅副本、构建产物或 Steam 凭据。

重新克隆时先核对本机脚本适配。旧脚本中有 `I:\` 路径，需将游戏与前置目录改为上表路径或读取对应环境变量，将暂存脚本的目标指向上述工作区。可用 `mise use --env local --pin dotnet@9.0.321` 恢复 SDK 声明。若本地任务缺失，需恢复任务和脚本后才能运行 `mise run prepare`。工作区缺失时先从项目和 Steam 核对条目 ID，再恢复 `mod_id.txt` 和 `content\`，不要创建新条目。

## 本地构建和发布前检查

1. 核对 `git status -sb` 和分支。发版时同步 `src\SeedRestart\SeedRestart.csproj`、`src\SeedRestart\SeedRestart.json`、README 和 `publishing\workshop.json`。更新说明 `changeNote` 以 `v<版本号>` 加空格开头。仅修改文档时无需升版或打标签。
2. 在仓库根目录执行以下命令。任一步失败就停止发布，先排查原因。

```powershell
mise exec -- dotnet --version
mise run prepare
```

3. `prepare` 只做本地操作。它执行 Release 构建、自动测试和当前安装分支的接口检查，再暂存并逐文件比对 `dist\SeedRestart-<版本号>.zip` 与工作区。检查输出中的 `No upload performed` 和 `archive matches staged files`。确认 `content\` 只有 `SeedRestart.dll`、`SeedRestart.json`、`SeedRestart.quotes.cfg`、`README.md` 和 `docs\验证记录.md`，不含 `RuntimeProbe`、游戏库或其他模组。
4. 本机配置时使用 public-beta v0.115.0。接口检查只覆盖当前安装版本。发布前分别验证最新正式版与 public-beta 的单人、联机及 QuickSL 兼容性，将实际版本与结果写入 `docs\验证记录.md`。测试驱动只用于隔离副本。更新记录或说明后重新运行 `mise run prepare`。

## 仅在用户授权更新创意工坊后执行

用有原条目编辑权限的 Steam 账号登录。核对工作区的 `workshop.json`、`image.png`、依赖和可见性，确认没有意外的 `description.txt` 或 `previews\` 覆盖。上传会同步主页信息，用户要求保持主页不变时停在本地检查。

从仓库根目录执行。先校验游戏和条目，再显式传入原 ID，避免工作区缺失 ID 时误建条目。

```powershell
$workspace = (Resolve-Path -LiteralPath '.work\SeedRestartWorkshop' -ErrorAction Stop).Path
$uploader = (Resolve-Path -LiteralPath '.tools\ModUploader-win-x64' -ErrorAction Stop).Path
if ((Get-Content -LiteralPath "$uploader\steam_appid.txt" -Raw -ErrorAction Stop).Trim() -ne '2868840') { throw '游戏 ID 不符' }
if ((Get-Content -LiteralPath "$workspace\mod_id.txt" -Raw -ErrorAction Stop).Trim() -ne '3840381989') { throw '工坊条目 ID 不符' }
Push-Location -LiteralPath $uploader -ErrorAction Stop
try {
    .\ModUploader.exe upload -w $workspace -i 3840381989
    if ($LASTEXITCODE -ne 0) { throw '上传失败，请检查 mod-uploader.log' }
    .\ModUploader.exe status -w $workspace -i 3840381989
    if ($LASTEXITCODE -ne 0) { throw '未能确认审核状态' }
} finally { Pop-Location }
```

保留 `mod_id.txt` 和上传器生成的 `uploaded_content.txt`。审核中只重查 `status`，不要重复上传。区分上传成功和审核通过，核对原条目及订阅更新后再报告结果。按用户指令单独核对 GitHub 的 `main` 和版本标签。
