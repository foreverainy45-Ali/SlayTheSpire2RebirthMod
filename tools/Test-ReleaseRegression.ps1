param([switch]$SingleOnly, [switch]$MultiplayerOnly, [switch]$NativeOfficial)
$ErrorActionPreference='Stop'
$workspace=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$testProcesses=[System.Collections.Generic.Dictionary[string,int]]::new()
function Read-TestState([string]$Cohort,[string]$Mode) {
    try { Get-Content -LiteralPath "$workspace\.work\probe\$Cohort-$Mode\state.json" -Raw | ConvertFrom-Json }
    catch { return $null }
}
function Wait-TestState([string]$Cohort,[string]$Mode,[scriptblock]$Condition) {
    $until=[DateTimeOffset]::UtcNow.AddSeconds(50)
    do {
        $errorFile="$workspace\.work\probe\$Cohort-$Mode\error.txt"
        if(Test-Path -LiteralPath $errorFile){throw (Get-Content -LiteralPath $errorFile -Raw)}
        $state=Read-TestState $Cohort $Mode
        if($state -and (& $Condition $state)){return $state}
        Start-Sleep -Milliseconds 150
    } while([DateTimeOffset]::UtcNow -lt $until)
    throw "Fresh test state unavailable: $Cohort-$Mode"
}
function Start-Test([string]$Cohort,[string]$Mode,[string]$GameMode) {
    $after=[DateTimeOffset]::UtcNow
    $result=& (Join-Path $PSScriptRoot 'Start-RuntimeTest.ps1') -Cohort $Cohort -Mode $Mode -GameMode $GameMode
    Write-Host $result
    if("$result" -notmatch 'PID=(\d+)'){throw 'Test process did not start'}
    $testProcesses["$Cohort-$Mode"]=[int]$Matches[1]
    # The host cannot enter its run until the client has started.
    if($Mode -eq 'host'){return}
    $null=Wait-TestState $Cohort $Mode {param($s) [DateTimeOffset]$s.time -ge $after -and $s.seed -and $s.room}
}
function Reset-TestSettings([string]$Cohort,[string]$Mode) {
    $cutoff=[DateTimeOffset]::UtcNow.AddSeconds(-30)
    $state=Wait-TestState $Cohort $Mode {param($s) [DateTimeOffset]$s.time -gt $cutoff -and $s.room -and !$s.request}
    $defaults=@{'controls.confirm_single'=$true;'controls.show_menu'=$true;'quotes.enabled'=$true;
        'quotes.custom'=$false;'multiplayer.allow_client'=$true;'multiplayer.vote_seconds'=30;'diagnostics.verbose'=$false}
    foreach($suffix in $defaults.Keys) {
        $key=@($state.settingsEntries|Where-Object { $_.EndsWith('.'+$suffix) })
        if($key.Count -ne 1){throw "Config key not found: $suffix"}
        $serial=[DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()
        $message=@{id=$serial;operation='config';key=$key[0];value=$defaults[$suffix]}|ConvertTo-Json -Compress
        [IO.File]::WriteAllText("$workspace\.work\probe\$Cohort-$Mode\command.json",$message)
        $null=Wait-TestState $Cohort $Mode {param($s) $s.serial -eq $serial}
    }
}
function Close-Test([string]$Cohort,[string]$Mode) {
    $key="$Cohort-$Mode"
    if(!$testProcesses.ContainsKey($key)){return}
    & (Join-Path $PSScriptRoot 'Invoke-Probe.ps1') -Cohort $Cohort -Mode $Mode -Operation exit | Out-Host
    $processId=$testProcesses[$key]
    if(Get-Process -Id $processId -ErrorAction SilentlyContinue){Wait-Process -Id $processId -Timeout 15 -ErrorAction SilentlyContinue}
    if(Get-Process -Id $processId -ErrorAction SilentlyContinue){throw "Test PID $processId did not exit"}
    $testProcesses.Remove($key)|Out-Null
}
$results=@()
try {
    $gameModes=if($NativeOfficial){@('Standard','Daily')}else{@('Standard','Daily','Blitz')}
    $singleCohort=if($NativeOfficial){'official-current'}else{'R060'}
    foreach($gameMode in $gameModes) {
        if(!$MultiplayerOnly) {
            Start-Test $singleCohort single $gameMode
            Reset-TestSettings $singleCohort single
            & (Join-Path $PSScriptRoot 'Test-SingleModeUi.ps1') -GameMode $gameMode -Count 1 -Cohort $singleCohort
            if(!$?){throw "Singleplayer regression failed: $gameMode"}
            $results+=@{mode=$gameMode;players=1;confirmation=$true;failureHistory=$true;quickSl=$true}
            Close-Test $singleCohort single
        }
        if(!$SingleOnly) {
            Start-Test Beta114 host $gameMode
            Start-Test Beta114 client $gameMode
            Reset-TestSettings Beta114 host
            Reset-TestSettings Beta114 client
            & (Join-Path $PSScriptRoot 'Test-MultiplayerUi.ps1') -GameMode $gameMode -Count 2 -Cohort Beta114
            if(!$?){throw "Multiplayer UI regression failed: $gameMode"}
            & (Join-Path $PSScriptRoot 'Test-MultiplayerCycles.ps1') -GameMode $gameMode -Count 1 -Cohort Beta114
            if(!$?){throw "Multiplayer QuickSL regression failed: $gameMode"}
            $results+=@{mode=$gameMode;players=2;bothInitiators=$true;rejection=$true;failureHistory=$true;quickSl=$true}
            Close-Test Beta114 client
            Close-Test Beta114 host
        }
    }
    $report=if($NativeOfficial){'release060-native-regression.json'}else{'release060-regression.json'}
    [IO.File]::WriteAllText("$workspace\.work\$report",(ConvertTo-Json -InputObject $results -Depth 8))
    Write-Host 'PASS all requested legacy mode regressions'
}
finally {
    foreach($key in @($testProcesses.Keys)) {
        $split=$key.LastIndexOf('-');Close-Test $key.Substring(0,$split) $key.Substring($split+1)
    }
}
