<#
.SYNOPSIS
    Publie le contenu du dossier wiki/ sur le wiki GitHub du dépôt.
    Le wiki doit avoir été initialisé une fois (première page créée depuis github.com).
#>
param(
    [string]$Repository = "abarthau/Jellyfin-BioUpdates"
)

$ErrorActionPreference = "Stop"
$source = Join-Path $PSScriptRoot "wiki"
$work = Join-Path ([IO.Path]::GetTempPath()) ("bioupdates-wiki-" + [guid]::NewGuid().ToString("N"))

git clone --quiet "https://github.com/$Repository.wiki.git" $work
if ($LASTEXITCODE -ne 0) { throw "Clonage du wiki impossible : créez d'abord une page sur https://github.com/$Repository/wiki" }

try {
    Get-ChildItem $work -Filter *.md | Remove-Item -Force
    Copy-Item (Join-Path $source "*.md") $work
    Push-Location $work
    git add -A
    git diff --cached --quiet
    if ($LASTEXITCODE -eq 0) {
        Write-Host "Wiki déjà à jour."
    }
    else {
        git commit --quiet -m "Mise à jour du wiki"
        git push --quiet
        Write-Host "Wiki publié : https://github.com/$Repository/wiki"
    }
}
finally {
    Pop-Location -ErrorAction SilentlyContinue
    Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
}
