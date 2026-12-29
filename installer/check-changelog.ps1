# Fails when a version has no entry in the changelogs shown in Help > About Doomer, so a release never goes out
# without its changes. Doomer.Tests already checks that both changelogs list the same versions.
param(
    [Parameter(Mandatory)]
    [string]$Version
)

$ErrorActionPreference = "Stop"

$resources = Join-Path (Split-Path -Parent $PSScriptRoot) "Doomer\Resources"
$heading = "^## $([regex]::Escape($Version)) - \d{4}-\d{2}-\d{2}\s*$"
$missing = @("Changelog.md", "Changelog.es.md" | Where-Object {
    -not (Select-String -Path (Join-Path $resources $_) -Pattern $heading -Quiet)
})

if ($missing) {
    throw "No '## $Version - <yyyy-MM-dd>' heading in $($missing -join ' or '). Add the version's changes there, then tag again."
}

Write-Host "Both changelogs have an entry for $Version."
