# Runs the whole theme suite.
#   powershell -File themes\tests\run-all.ps1
$ErrorActionPreference = "Stop"

$themes = Split-Path -Parent $PSScriptRoot

Write-Host ""
Write-Host "== generator drift" -ForegroundColor Cyan
& node (Join-Path $themes "build.mjs") --check
if ($LASTEXITCODE -ne 0) { throw "the .ini files are older than the palettes" }

Write-Host ""
Write-Host "== theme contents" -ForegroundColor Cyan
& node (Join-Path $PSScriptRoot "theme.test.mjs")
if ($LASTEXITCODE -ne 0) { throw "theme checks failed" }

Write-Host ""
Write-Host "== apply.ps1" -ForegroundColor Cyan
& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot "apply.test.ps1")
if ($LASTEXITCODE -ne 0) { throw "apply checks failed" }

Write-Host ""
Write-Host "all theme checks passed" -ForegroundColor Green
exit 0
