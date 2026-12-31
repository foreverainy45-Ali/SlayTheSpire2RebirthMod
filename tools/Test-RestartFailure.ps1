param(
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9]+$')][string]$Cohort,
    [ValidateSet('single','host','client')][string]$FaultPeer='client',
    [ValidateSet('check','prepare','settlement','start')][string]$Stage='prepare'
)
# Run on an active, isolated Standard test game. Accepted failures end the session.
$ErrorActionPreference='Stop'
$root=Join-Path $PSScriptRoot '..\.work\probe'
function Wait-RebirthState([string]$Mode,[scriptblock]$Condition) {
    $dir=Join-Path $root "$Cohort-$Mode"
    $deadline=[DateTimeOffset]::UtcNow.AddSeconds(60)
    while ([DateTimeOffset]::UtcNow -lt $deadline) {
        if(Test-Path "$dir/error.txt"){throw (Get-Content "$dir/error.txt" -Raw)}
        try { $state=Get-Content "$dir/state.json" -Raw | ConvertFrom-Json } catch { $state=$null }
        if ($state -and [DateTimeOffset]$state.time -gt [DateTimeOffset]::UtcNow.AddSeconds(-5) -and (& $Condition $state)) {
            return $state
        }
        Start-Sleep -Milliseconds 120
    }
    throw "Timed out at $Stage on $Mode"
}
function Send-RebirthCommand([string]$Mode,[string]$Operation) {
    $id=[DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()
    $cmd=@{id=$id; operation=$Operation; value=$Stage} | ConvertTo-Json -Compress
    [IO.File]::WriteAllText((Join-Path $root "$Cohort-$Mode/command.json"),$cmd)
    $null=Wait-RebirthState $Mode {param($s) $s.serial -eq $id}
}
$modes=@(if ($FaultPeer -eq 'single') {'single'} else {'host','client'})
$before=@{}
foreach ($mode in $modes) {
    $before[$mode]=Wait-RebirthState $mode {param($s) $s.seed -and $s.room -and !$s.request -and !$s.popupOpen -and !$s.isChangingRooms -and $s.gameMode -eq 'Standard'}
}
Send-RebirthCommand $FaultPeer fault
Send-RebirthCommand $modes[0] request_ui
$null=Wait-RebirthState $modes[0] {param($s) $s.popupOpen}
if ($Stage -ne 'check' -or $FaultPeer -eq 'client') { Send-RebirthCommand $modes[0] confirm_ui }
if ($Stage -ne 'check' -and $modes.Count -gt 1) {
    $null=Wait-RebirthState client {param($s) $s.popupOpen -and $s.request}
    Send-RebirthCommand client confirm_ui
}
foreach ($mode in $modes) {
    if ($Stage -eq 'check') {
        $after=Wait-RebirthState $mode {param($s) !$s.request -and $s.seed -and ($s.popupOpen -or ($FaultPeer -eq 'host' -and $mode -eq 'client'))}
        if ($after.seed -ne $before[$mode].seed -or $after.losses -ne $before[$mode].losses -or
            $after.historyFiles -ne $before[$mode].historyFiles) { throw "Preflight changed run on $mode" }
        if ($after.popupOpen) { Send-RebirthCommand $mode confirm_ui }
    } else {
        $after=Wait-RebirthState $mode {param($s) !$s.request -and !$s.seed -and $s.mainMenu -and $s.popupOpen}
        Start-Sleep -Seconds 3
        $after=Wait-RebirthState $mode {param($s) $s.mainMenu -and !$s.seed -and $s.popupOpen}
        if (($after.popupText -join ' ') -notmatch '新局开始失败|Failed to start a new run') {throw "Missing manual restart message on $mode"}
        if ($after.historyFiles -ne ($before[$mode].historyFiles+1) -or $after.runs -ne ($before[$mode].runs+1)) {
            throw "Unexpected loss count on $mode"
        }
        $file=Get-ChildItem -LiteralPath $after.userDir -Recurse -Filter *.run | Sort-Object LastWriteTime -Descending | Select-Object -First 1
        $history=Get-Content -LiteralPath $file.FullName -Raw | ConvertFrom-Json
        if ($history.win -ne $false -or $history.was_abandoned -ne $false) {throw "Incorrect loss on $mode"}
    }
    Write-Output "PASS $Stage fault on $FaultPeer -> $mode menu=$($after.mainMenu) history=$($after.historyFiles) popup=$($after.popupOpen)"
}
