param([ValidatePattern('^(single|host|client(?:[2-9]|[1-9][0-9]+)?)$')][string]$Mode = 'single', [switch]$Official,
    [ValidatePattern('^[A-Za-z0-9]+$')][string]$Cohort,
    [string]$ProbeBuild, [switch]$LimitBreak)
$ErrorActionPreference = 'Stop'
$workspace = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$source = 'I:\SteamLibrary\steamapps\common\Slay the Spire 2'
$testKey = if ($Official) { "official-$Mode" } else { $Mode }
if ($Cohort) { $testKey = "$Cohort-$Mode" }
$target = Join-Path $workspace ".work\games\$testKey"
if ($Cohort -and (Test-Path -LiteralPath (Join-Path $target 'release_info.json'))) {
    $existing = Get-Content -LiteralPath (Join-Path $target 'release_info.json') -Raw
    $installed = Get-Content -LiteralPath (Join-Path $source 'release_info.json') -Raw
    if ($existing -ne $installed) { throw 'Cohort contains another game release; choose a new cohort.' }
}
New-Item -ItemType Directory -Path $target -Force | Out-Null
# Read-only game assets share disk blocks; all mutable test files use independent copies.
foreach ($file in Get-ChildItem -LiteralPath $source -Recurse -File) {
    $relative = [System.IO.Path]::GetRelativePath($source, $file.FullName)
    if ($relative -match '^(mods|mods_STEAMTEST|logs)[\\/]') { continue }
    $destination = Join-Path $target $relative
    if (!(Test-Path -LiteralPath $destination)) {
        New-Item -ItemType Directory -Path ([System.IO.Path]::GetDirectoryName($destination)) -Force | Out-Null
        if ($Cohort) { Copy-Item -LiteralPath $file.FullName -Destination $destination }
        else { New-Item -ItemType HardLink -Path $destination -Target $file.FullName | Out-Null }
    }
}
$overridePath = Join-Path $target 'override.cfg'
$profileMode = (Get-Culture).TextInfo.ToTitleCase($Mode.ToLowerInvariant())
$testUserDir = Join-Path $env:APPDATA ('SlayTheSpire2_SeedRestart_Test' + $(if($Cohort){$Cohort}elseif($Official){'Official'}else{''}) + $profileMode)
if ([System.IO.Path]::GetFileName($testUserDir) -notmatch '^SlayTheSpire2_SeedRestart_Test[A-Za-z0-9]*(Single|Host|Client[0-9]*)$') { throw 'Unsafe test profile' }
New-Item -ItemType Directory -Path $testUserDir -Force | Out-Null
$profileName = [IO.Path]::GetFileName($testUserDir)
[IO.File]::WriteAllText($overridePath, "[application]`nconfig/use_custom_user_dir=true`nconfig/custom_user_dir_name=`"$profileName`"`n")
if (!(Test-Path -LiteralPath (Join-Path $testUserDir 'settings.save'))) {
    Copy-Item -LiteralPath (Join-Path $workspace 'tests\runtime\settings.save') -Destination (Join-Path $testUserDir 'settings.save')
}
$account = if ($Mode -eq 'client') {1000} elseif ($Mode -match '^client([0-9]+)$') {999 + [int]$Matches[1]} else {1}
$scoped = Join-Path $testUserDir "default\$account"
New-Item -ItemType Directory -Path $scoped -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $workspace 'tests\runtime\settings.save') -Destination (Join-Path $scoped 'settings.save') -Force
$testMods = Join-Path $target 'mods'
New-Item -ItemType Directory -Path $testMods -Force | Out-Null
$modIds = @('3747526103','3747539544','3747533700')
if ($LimitBreak) { $modIds += '3747602295','3747606832' }
foreach ($id in $modIds) {
    $modSource = "I:\SteamLibrary\steamapps\workshop\content\2868840\$id"
    if ($LimitBreak -and $id -in '3747602295','3747606832' -and !(Test-Path -LiteralPath $modSource)) { throw "Missing test dependency $id" }
    if (Test-Path -LiteralPath $modSource) { Copy-Item -LiteralPath $modSource -Destination $testMods -Recurse -Force }
}
$testMod = Join-Path $testMods 'SeedRestart'
New-Item -ItemType Directory -Path $testMod -Force | Out-Null
$obsoleteQuoteConfig = Join-Path $testMod 'SeedRestart.quotes.json'
if (Test-Path -LiteralPath $obsoleteQuoteConfig) { Remove-Item -LiteralPath $obsoleteQuoteConfig -Force }
if (!$ProbeBuild) { $ProbeBuild = if ($Official) { '.work\probe-build-official\SeedRestart.dll' } else { '.work\probe-build\SeedRestart.dll' } }
Copy-Item -LiteralPath (Join-Path $workspace $probeBuild) -Destination $testMod -Force
Copy-Item -LiteralPath (Join-Path $workspace 'src\SeedRestart\SeedRestart.json') -Destination $testMod -Force
Copy-Item -LiteralPath (Join-Path $workspace 'src\SeedRestart\SeedRestart.quotes.cfg') -Destination $testMod -Force
$probe=Join-Path $workspace ".work\probe\$testKey"
New-Item -ItemType Directory -Path $probe -Force | Out-Null
[System.IO.File]::WriteAllText((Join-Path $probe 'command.json'),'{"id":0,"operation":"noop"}')
Write-Output "Test game: $target; isolated profile: $testUserDir"
