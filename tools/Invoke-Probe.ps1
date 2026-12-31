param([ValidatePattern('^(single|host|client(?:[2-9]|[1-9][0-9]+)?)$')][string]$Mode='single', [ValidateSet('request','request_ui','confirm_ui','cancel_ui','cancel_vote_ui','agree','reject','cancel','sl','combat','screenshot','exit')][string]$Operation, [switch]$Official,
    [ValidatePattern('^[A-Za-z0-9][A-Za-z0-9-]*$')][string]$Cohort)
$ErrorActionPreference='Stop'
$testKey=if($Official){"official-$Mode"}else{$Mode}
if($Cohort){$testKey="$Cohort-$Mode"}
$directory=[System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot "..\.work\probe\$testKey"))
$path=Join-Path $directory 'command.json'
$id=[DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()
$json=@{id=$id; operation=$Operation} | ConvertTo-Json -Compress
[System.IO.File]::WriteAllText($path,$json)
Write-Output "Sent $Operation to $Mode (id=$id)"
