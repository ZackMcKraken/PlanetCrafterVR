# Builds PlanetCrafterVR.dll and the release zip. Needs no SDK: uses the C# compiler included in Windows.
#
# Example:
#   .\build.ps1 -GameDir "C:\Program Files (x86)\Steam\steamapps\common\The Planet Crafter" -BepInExDir "<folder>\BepInEx"
param(
    [Parameter(Mandatory = $true)][string]$GameDir,     # folder of the game
    [Parameter(Mandatory = $true)][string]$BepInExDir   # BepInEx folder that contains "core"
)
$ErrorActionPreference = 'Stop'
$managed = Join-Path $GameDir 'Planet Crafter_Data\Managed'
$core = Join-Path $BepInExDir 'core'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$out = Join-Path $PSScriptRoot 'dist'
$dllDir = Join-Path $out 'BepInEx\plugins\PlanetCrafterVR'
New-Item -ItemType Directory -Force $dllDir | Out-Null

$refs = @('mscorlib', 'netstandard', 'System', 'System.Core', 'UnityEngine', 'UnityEngine.CoreModule',
    'UnityEngine.XRModule', 'UnityEngine.ParticleSystemModule', 'UnityEngine.VideoModule', 'UnityEngine.UIModule',
    'Unity.InputSystem', 'Unity.RenderPipelines.Core.Runtime', 'Unity.RenderPipelines.Universal.Runtime') |
    ForEach-Object { '/r:' + (Join-Path $managed "$_.dll") }
$refs += '/r:' + (Join-Path $core 'BepInEx.dll')
$refs += '/r:' + (Join-Path $core '0Harmony.dll')
$src = Get-ChildItem (Join-Path $PSScriptRoot 'src') -Filter *.cs | ForEach-Object FullName
$dll = Join-Path $dllDir 'PlanetCrafterVR.dll'

& $csc /noconfig /nologo /nostdlib /target:library /optimize /codepage:65001 "/out:$dll" $refs $src
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }

foreach ($f in 'LICENSE', 'README.md', 'README.fr.md') { Copy-Item (Join-Path $PSScriptRoot $f) $dllDir -Force }
$version = [regex]::Match((Get-Content (Join-Path $PSScriptRoot 'src\Plugin.cs') -Raw), 'Version = "([^"]+)"').Groups[1].Value
$zip = Join-Path $out "PlanetCrafterVR-$version.zip"
# Compress-Archive writes backslashes in paths on Windows PowerShell 5.1, so the zip is written entry by entry.
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$archive = New-Object IO.Compression.ZipArchive ([IO.File]::Create($zip)), ([IO.Compression.ZipArchiveMode]::Create)
foreach ($f in 'PlanetCrafterVR.dll', 'LICENSE', 'README.md', 'README.fr.md') {
    [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, (Join-Path $dllDir $f), "BepInEx/plugins/PlanetCrafterVR/$f")
}
$archive.Dispose()
Write-Output "Built $zip"
