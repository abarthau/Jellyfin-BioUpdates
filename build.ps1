<#
.SYNOPSIS
    Compile le plugin, crée l'archive zip installable et met à jour manifest.json.

.EXAMPLE
    ./build.ps1 -Version 1.0.0.0 -Changelog "Première version"
#>
param(
    [string]$Version = "1.0.0.0",
    [string]$Changelog = "",
    [string]$Repository = "abarthau/Jellyfin-BioUpdates",
    [string]$TargetAbi = "12.0.0.0",
    [switch]$SkipManifest
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$project = Join-Path $root "src/Jellyfin.Plugin.BioUpdates/Jellyfin.Plugin.BioUpdates.csproj"
$publishDir = Join-Path $root "artifacts/publish"
$zipName = "bio-updates_$Version.zip"
$zipPath = Join-Path $root "artifacts/$zipName"
$guid = "5b6e1d1c-3f0a-4c5e-9b7a-8a2f4d6c1e90"

if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
New-Item -ItemType Directory -Force $publishDir | Out-Null

dotnet publish $project -c Release -o $publishDir "-p:AssemblyVersion=$Version" "-p:FileVersion=$Version"
if ($LASTEXITCODE -ne 0) { throw "La compilation a échoué" }

$timestamp = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")

# meta.json : utile pour une installation manuelle (copie dans le dossier plugins).
$meta = [ordered]@{
    category    = "Metadata"
    changelog   = $Changelog
    description = "Complète et met à jour les photos et biographies des acteurs (TMDb, Wikipedia, Wikidata)."
    guid        = $guid
    name        = "Bio Updates"
    overview    = "Photos et biographies complètes des acteurs"
    owner       = $Repository.Split('/')[0]
    targetAbi   = $TargetAbi
    timestamp   = $timestamp
    version     = $Version
}
$stage = Join-Path $root "artifacts/zip"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Force $stage | Out-Null
Copy-Item (Join-Path $publishDir "Jellyfin.Plugin.BioUpdates.dll") $stage
$utf8 = New-Object System.Text.UTF8Encoding($false)
[IO.File]::WriteAllText((Join-Path $stage "meta.json"), ($meta | ConvertTo-Json), $utf8)

if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $zipPath
$checksum = (Get-FileHash $zipPath -Algorithm MD5).Hash.ToLowerInvariant()
Write-Host "Archive : $zipPath"
Write-Host "MD5     : $checksum"

if ($SkipManifest) { return }

$manifestPath = Join-Path $root "manifest.json"
# Le ForEach-Object déroule le tableau (Windows PowerShell 5.1 le renvoie comme un seul objet).
$manifest = @((Get-Content $manifestPath -Raw -Encoding utf8 | ConvertFrom-Json) | ForEach-Object { $_ })
$plugin = $manifest | Where-Object { $_.guid -eq $guid }
$entry = [pscustomobject][ordered]@{
    version   = $Version
    changelog = $Changelog
    targetAbi = $TargetAbi
    sourceUrl = "https://github.com/$Repository/releases/download/v$Version/$zipName"
    checksum  = $checksum
    timestamp = $timestamp
}
$plugin.versions = @($entry) + @($plugin.versions | Where-Object { $_.version -ne $Version })
[IO.File]::WriteAllText($manifestPath, (ConvertTo-Json -InputObject $manifest -Depth 10), $utf8)
Write-Host "manifest.json mis à jour pour la version $Version"
