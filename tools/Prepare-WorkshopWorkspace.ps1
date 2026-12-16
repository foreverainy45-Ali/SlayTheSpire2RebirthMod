# Stage a release into the existing Steam item. Upload is a separate step.
$ErrorActionPreference = 'Stop'
$workspace = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$destination = 'I:\ModUploader-win-x64\SeedRestartWorkshop'
$content = Join-Path $destination 'content'
$package = Join-Path $workspace 'dist\SeedRestart'
$metadata = Join-Path $workspace 'publishing\workshop.json'
$publish = Get-Content -LiteralPath $metadata -Raw | ConvertFrom-Json
if ($publish.visibility -ne 'public') { throw 'Expected a public Workshop release' }
if ((Get-Content -LiteralPath (Join-Path $destination 'mod_id.txt') -Raw).Trim() -ne '3840381989') {
    throw 'Unexpected Workshop item'
}
foreach ($dir in @((Split-Path $destination), $destination, $content)) {
    if ((Get-Item -LiteralPath $dir).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Redirected path: $dir" }
}
if (Get-ChildItem -LiteralPath $destination -Force -Recurse -Attributes ReparsePoint) { throw 'Redirected staging file' }
$manifest = Get-Content -LiteralPath (Join-Path $package 'SeedRestart.json') -Raw | ConvertFrom-Json
if ($manifest.dependencies.Count -ne 1 -or $manifest.dependencies[0].id -ne 'JmcModLib' -or
    $publish.dependencies.Count -ne 1 -or $publish.dependencies[0] -ne 3747526103) { throw 'Check required dependencies' }
$dll = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Join-Path $package 'SeedRestart.dll')))
if ($dll.GetType('SeedRestart.RuntimeProbe') -or $dll.GetName().Version.ToString(3) -ne $manifest.version) {
    throw 'Unexpected build or version'
}
$files = @('SeedRestart.dll','SeedRestart.json','SeedRestart.quotes.cfg','README.md','docs\验证记录.md')
foreach ($file in Get-ChildItem -LiteralPath $content -Recurse -File -Force) {
    if ([IO.Path]::GetRelativePath($content,$file.FullName) -notin $files) { throw "Unexpected upload file: $file" }
}
$copies = @{
    'workshop.json' = $metadata
    'README.md' = Join-Path $workspace 'publishing\README.md'
    'image.png' = Join-Path $workspace 'assets\workshop\rebirth-cover.png'
}
foreach ($name in $files) { $copies["content\$name"] = Join-Path $package $name }
New-Item -ItemType Directory -Path (Join-Path $content 'docs') -Force | Out-Null
foreach ($entry in $copies.GetEnumerator()) {
    $target = Join-Path $destination $entry.Key
    Copy-Item -LiteralPath $entry.Value -Destination $target -Force
    if ((Get-FileHash -LiteralPath $target).Hash -ne (Get-FileHash -LiteralPath $entry.Value).Hash) {
        throw "Copy verification failed: $target"
    }
}
Write-Output "Staged v$($manifest.version) for 3840381989 ($($publish.visibility)). Files verified. No upload performed."
