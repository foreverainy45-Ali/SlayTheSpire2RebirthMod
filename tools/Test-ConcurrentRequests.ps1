param([Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9]+$')][string]$Cohort)
# Three isolated Standard players. Leave the third vote open to inspect the merged ballot.
$ErrorActionPreference='Stop'
$modes='host','client','client2'
function Wait-RebirthTrio([scriptblock]$Ready) {
    $deadline=[DateTimeOffset]::UtcNow.AddSeconds(65)
    while([DateTimeOffset]::UtcNow -lt $deadline) {
        $g=@{}
        foreach($mode in $modes) {
            $dir=Join-Path $PSScriptRoot "..\.work\probe\$Cohort-$mode"
            if (Test-Path "$dir/error.txt") { throw (Get-Content "$dir/error.txt" -Raw) }
            try { $state=Get-Content "$dir/state.json" -Raw | ConvertFrom-Json } catch {continue}
            if ($state -and [DateTimeOffset]$state.time -gt [DateTimeOffset]::UtcNow.AddSeconds(-4)) { $g[$mode]=$state }
        }
        if ($g.Count -eq 3 -and (& $Ready $g)) {return $g}
        Start-Sleep -Milliseconds 100
    }
    throw "Three-player check timed out: $Ready"
}
function Send-RebirthAction([string]$Mode,[string]$Operation) {
    & (Join-Path $PSScriptRoot 'Invoke-Probe.ps1') -Mode $Mode -Operation $Operation -Cohort $Cohort | Out-Null
}
$initial=Wait-RebirthTrio {param($g) !($g.Values | Where-Object {$_.room -ne 'EventRoom' -or $_.players.Count -ne 3 -or $_.isChangingRooms -or $_.request -or $_.popupOpen})}
Start-Sleep -Seconds 2
foreach ($order in @('host client client2','client host client2','client client2 host')) {
    $a,$b,$c=$order.Split(' ')
    Send-RebirthAction $a request_ui
    Send-RebirthAction $b request_ui
    $null=Wait-RebirthTrio {param($g) $g[$a].popupOpen -and $g[$b].popupOpen}
    Send-RebirthAction $a confirm_ui
    $first=Wait-RebirthTrio {param($g) $g[$a].nativeVoteOpen -and $g[$b].popupOpen -and $g[$c].popupOpen -and $g[$b].request.Votes.Count -eq 1}
    $ballot=$first[$a].request
    Send-RebirthAction $b confirm_ui
    $joined=Wait-RebirthTrio {param($g) $g[$b].nativeVoteOpen -and $g[$c].popupOpen -and !($g.Values | Where-Object {$_.request.Votes.Count -ne 2})}
    foreach ($mode in $modes) {
        $state=$joined[$mode]
        if ($state.request.RequestId -ne $ballot.RequestId -or $state.request.Initiator -ne $ballot.Initiator -or
            $state.request.VotingDeadlineUnixMs -ne $ballot.VotingDeadlineUnixMs -or $state.committed -or $state.fallbackOpen) {
            throw "Ballot changed on $mode"
        }
    }
    if ($joined[$b].popupOpen -or ($joined[$b].waitingText -join ' ') -notmatch '2/3') {throw "Missing approval stone on $b"}
    Send-RebirthAction $b cancel_vote_ui
    $after=Wait-RebirthTrio {param($g) !($g.Values|Where-Object {$_.request -or !$_.popupOpen})}
    foreach($mode in $modes) {
        if (($after[$mode].popupText -join ' ') -notmatch '玩家拒绝了重开请求|A player declined' -or
            $after[$mode].seed -ne $initial[$mode].seed -or $after[$mode].historyFiles -ne $initial[$mode].historyFiles -or
            $after[$mode].losses -ne $initial[$mode].losses) {throw "Withdrawal by $b was not safe on $mode"}
        Send-RebirthAction $mode confirm_ui
    }
    $null=Wait-RebirthTrio {param($g) !($g.Values | Where-Object popupOpen)}
    Write-Output "PASS $a + $b merged, third voter $c pending, 2/3 stone, timer preserved, withdrawal safe"
}

# Race both client confirmations and let the host supply the final vote.
foreach ($mode in 'client','client2') { Send-RebirthAction $mode request_ui }
$null=Wait-RebirthTrio {param($g) $g.client.popupOpen -and $g.client2.popupOpen}
foreach ($mode in 'client','client2') { Send-RebirthAction $mode confirm_ui }
$merged=Wait-RebirthTrio {param($g) $g.host.popupOpen -and $g.client.nativeVoteOpen -and $g.client2.nativeVoteOpen -and
    !($g.Values | Where-Object {$_.request.Votes.Count -ne 2})}
if ($merged.client.request.RequestId -ne $merged.client2.request.RequestId -or
    ($merged.host.request.Votes -join ',') -ne '1000,1001') {throw 'Concurrent requests produced different ballots'}
Send-RebirthAction host confirm_ui
$final=Wait-RebirthTrio {param($g) !($g.Values | Where-Object {$_.room -ne 'EventRoom' -or !$_.connected -or $_.request -or $_.seed -eq $initial.host.seed})}
foreach ($mode in $modes) {
    if ($final[$mode].seed -ne $final.host.seed -or $final[$mode].historyFiles -ne ($initial[$mode].historyFiles+1) -or
        $final[$mode].losses -ne ($initial[$mode].losses+1)) {throw "Wrong settlement on $mode"}
}
Write-Output "PASS simultaneous client requests, single restart, one loss per player"
