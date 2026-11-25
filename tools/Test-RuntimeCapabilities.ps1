param(
    [Parameter(Mandatory)][string]$GameDirectory,
    [Parameter(Mandatory)][string]$ModAssembly,
    [Parameter(Mandatory)][string]$ExpectedProfile
)
$ErrorActionPreference = 'Stop'
# Run once per fresh PowerShell process so sts2 assemblies cannot leak between releases.
$capGameLib = Join-Path $GameDirectory 'data_sts2_windows_x86_64'
$capJmcLib = 'I:\SteamLibrary\steamapps\workshop\content\2868840\3747526103'
[System.Runtime.Loader.AssemblyLoadContext]::Default.add_Resolving({
    param($context, $name)
    foreach ($directory in @($capGameLib, $capJmcLib)) {
        $candidate = Join-Path $directory ($name.Name + '.dll')
        if (Test-Path -LiteralPath $candidate) { return $context.LoadFromAssemblyPath($candidate) }
    }
    return $null
})
$assembly = [System.Reflection.Assembly]::LoadFrom([System.IO.Path]::GetFullPath($ModAssembly))
if ($assembly.GetType('SeedRestart.RuntimeProbe')) { throw 'Expected a release DLL without RuntimeProbe' }
$compat = $assembly.GetType('SeedRestart.GameCompatibility', $true)
$select = $compat.GetMethod('TrySelectRuntimeProfile')
$release = (Get-Content -LiteralPath (Join-Path $GameDirectory 'release_info.json') -Raw | ConvertFrom-Json).version
foreach ($reportedVersion in @($release, 'future-version-with-identical-interfaces')) {
    $arguments = [object[]]@($reportedVersion, '')
    if (!$select.Invoke($null, $arguments)) { throw $arguments[1] }
    $profile = $compat.GetProperty('StartProfile').GetValue($null).ToString()
    if ($profile -ne $ExpectedProfile) { throw "Unexpected profile: $profile" }
    Write-Output "PASS $release (reported=$reportedVersion): $($arguments[1])"
}
$rng = $compat.GetMethod('CreateChaoticRng').Invoke($null, $null)
if (!$rng) { throw 'Chaotic RNG unavailable' }
$hash = $compat.GetMethod('DeterministicHash').Invoke($null, [object[]]@('COMPAT_TEST_SEED'))
$named = $compat.GetMethod('CreateNamedRng').Invoke($null, [object[]]@($hash, 'act_selection'))
if (!$named) { throw 'Named RNG unavailable' }
Write-Output "PASS ${release}: chaotic RNG, deterministic hash and named RNG invoked from the same release DLL"
