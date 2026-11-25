<#
  Publishes the portable already built (artifacts\update, made by make-update.ps1 when the portable is published) on
  the author's server: KDesktop.exe, KDesktop.apk and kdesktop.json in /srv/kdesktop of the VPS, which Caddy serves at
  https://kobayashi82.net/kdesktop/ (K-Desktop's auto-updater reads kdesktop.json there, and the README links the
  files). There is only ever one version: the new files replace the ones before.

  Each file goes up under a temporary name and is then renamed into place, kdesktop.json last: the updater never sees
  a manifest that points to an exe still being uploaded.

  Before: raise <Version> in Directory.Build.props, publish the portable, and commit and push. Needs ssh access to the
  server (the «VPS» host of ~\.ssh\config). -DryRun does everything but upload.

  Usage:
    powershell -ExecutionPolicy Bypass -File tools\release\publish-release.ps1 [-DryRun]
#>
param(
    [switch]$DryRun,
    [string]$Server = 'VPS',
    [string]$Folder = '/srv/kdesktop',
    [string]$PublicUrl = 'https://kobayashi82.net/kdesktop'
)
# PowerShell 5.1 stops the script when a program writes to stderr while ErrorActionPreference is Stop (ssh does).
$ErrorActionPreference = 'Continue'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$update = Join-Path $root 'artifacts\update'

function Step($text) { Write-Host "-- $text" -ForegroundColor Cyan }

# 1. What there is to publish.
$manifestFile = Join-Path $update 'kdesktop.json'
if (-not (Test-Path $manifestFile)) { throw "No está ${manifestFile}: publica antes el portable" }
$manifest = [System.IO.File]::ReadAllText($manifestFile) | ConvertFrom-Json
$version = $manifest.version
$exe = Join-Path $update $manifest.url
$apk = if ($manifest.android) { Join-Path $update $manifest.android.url } else { $null }
foreach ($file in @($exe, $apk)) { if ($file -and -not (Test-Path $file)) { throw "Falta $file" } }
$exeVersion = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
if (("{0}.{1}.{2}" -f $exeVersion.FileMajorPart, $exeVersion.FileMinorPart, $exeVersion.FileBuildPart) -ne $version) { throw "$exe no es la $version" }
$sha = (Get-FileHash $exe -Algorithm SHA256).Hash.ToLowerInvariant()
if ($sha -ne $manifest.sha256) { throw 'El SHA-256 de KDesktop.exe no coincide con el de kdesktop.json' }
if (-not (Get-Command scp -ErrorAction SilentlyContinue)) { throw 'Falta OpenSSH (scp/ssh)' }

# The manifest last.
$files = @(@($exe, $apk) | Where-Object { $_ }) + $manifestFile
Step "Publicar K-Desktop $version en ${Server}:$Folder ($PublicUrl)"
if ($DryRun) {
    $files | ForEach-Object { Write-Host "   $(Split-Path $_ -Leaf)  $([Math]::Round((Get-Item $_).Length / 1MB, 1)) MB" }
    Write-Host 'Prueba: no se sube nada.' -ForegroundColor Yellow
    return
}

# 2. Up under temporary names, then into place.
foreach ($file in $files) {
    $name = Split-Path $file -Leaf
    Step "Subiendo $name"
    scp -q $file "${Server}:$Folder/.$name.part"
    if ($LASTEXITCODE -ne 0) { throw "No se ha podido subir $name" }
}
$moves = ($files | ForEach-Object { $n = Split-Path $_ -Leaf; "mv -f '$Folder/.$n.part' '$Folder/$n'" }) -join ' && '
ssh $Server "chmod 644 $Folder/.*.part && $moves"
if ($LASTEXITCODE -ne 0) { throw 'No se han podido poner los archivos en su sitio' }

# 3. What the updater will read.
$check = Invoke-RestMethod "$PublicUrl/kdesktop.json" -Headers @{ 'Cache-Control' = 'no-cache' }
if ($check.version -ne $version -or $check.sha256 -ne $sha) { throw "$PublicUrl/kdesktop.json no es la $version" }
Write-Host "Publicada: $PublicUrl/kdesktop.json ($version)" -ForegroundColor Green
