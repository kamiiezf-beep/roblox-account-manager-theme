# End-to-end check of themes\apply.ps1 against a throwaway folder that looks
# like an app install: one fake exe, no RAMTheme.ini at first.
$ErrorActionPreference = "Stop"

$themes = "C:\Users\vuurth\Desktop\ollie-tools\roblox-account-manager-redesign\themes"
$apply = Join-Path $themes "apply.ps1"
$sandbox = Join-Path $env:TEMP ("ram-theme-test-" + [guid]::NewGuid().ToString("N").Substring(0, 6))

$passed = 0
$failed = 0

function Check($name, $condition, $detail = "") {
    if ($condition) {
        $script:passed++
        Write-Host ("  ok    " + $name)
    } else {
        $script:failed++
        Write-Host ("  FAIL  " + $name + $(if ($detail) { "  -> " + $detail } else { "" })) -ForegroundColor Red
    }
}

# Native commands write their errors to stderr, and under
# $ErrorActionPreference = "Stop" a native stderr line is a terminating error.
# Every apply call goes through this so an expected failure stays a value.
function RunApply {
    param([string[]]$Arguments, [ref]$Code)
    $prev = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    try {
        $text = (& powershell -NoProfile -ExecutionPolicy Bypass -File $apply @Arguments 2>&1) -join "`n"
        $Code.Value = $LASTEXITCODE
        return $text
    } finally {
        $ErrorActionPreference = $prev
    }
}

try {
    New-Item -ItemType Directory -Force -Path $sandbox | Out-Null
    # A zero-byte file with the right name is enough for the folder lookup.
    Set-Content -Path (Join-Path $sandbox "Roblox Account Manager.exe") -Value "" -NoNewline

    Write-Host ""
    Write-Host "first install into an empty folder"

    $code = 1
    $out = RunApply -Arguments @("-Theme", "nord", "-Target", $sandbox) -Code ([ref]$code)
    Check "apply exits 0" ($code -eq 0) $out

    $ini = Join-Path $sandbox "RAMTheme.ini"
    Check "RAMTheme.ini was created" (Test-Path $ini)
    Check "the content is the nord theme" (
        ([System.IO.File]::ReadAllText($ini)) -eq ([System.IO.File]::ReadAllText((Join-Path $themes "nord.ini")))
    )
    Check "no backup was made when there was nothing to back up" (
        @(Get-ChildItem $sandbox -Filter "RAMTheme.ini.bak-*").Count -eq 0
    )
    Check "it said there was nothing to back up" ($out -match "nothing to back up")

    Write-Host ""
    Write-Host "second install over an existing theme"

    $code = 1
    $out = RunApply -Arguments @("-Theme", "paper", "-Target", $sandbox) -Code ([ref]$code)
    Check "apply exits 0 again" ($code -eq 0) $out

    $backups = @(Get-ChildItem $sandbox -Filter "RAMTheme.ini.bak-*")
    Check "exactly one backup was made" ($backups.Count -eq 1) ([string]$backups.Count)
    Check "the backup holds the theme that was replaced" (
        $backups.Count -eq 1 -and
        ([System.IO.File]::ReadAllText($backups[0].FullName)) -eq ([System.IO.File]::ReadAllText((Join-Path $themes "nord.ini")))
    )
    Check "the live file is now paper" (
        ([System.IO.File]::ReadAllText($ini)) -eq ([System.IO.File]::ReadAllText((Join-Path $themes "paper.ini")))
    )

    Write-Host ""
    Write-Host "dry run"

    $before = [System.IO.File]::ReadAllText($ini)
    $code = 1
    $out = RunApply -Arguments @("-Theme", "mocha", "-Target", $sandbox, "-DryRun") -Code ([ref]$code)
    Check "dry run exits 0" ($code -eq 0) $out
    Check "dry run leaves the live file alone" ([System.IO.File]::ReadAllText($ini) -eq $before)
    Check "dry run made no backup" (@(Get-ChildItem $sandbox -Filter "RAMTheme.ini.bak-*").Count -eq 1)
    Check "dry run said so" ($out -match "dry run")

    Write-Host ""
    Write-Host "bad input"

    $code = 0
    $out = RunApply -Arguments @("-Theme", "nope", "-Target", $sandbox) -Code ([ref]$code)
    Check "an unknown theme fails" ($code -ne 0)
    Check "and names the ones that exist" ($out -match "nord")

    $code = 0
    $out = RunApply -Arguments @("-Theme", "nord", "-Target", (Join-Path $sandbox "missing")) -Code ([ref]$code)
    Check "a missing target folder fails" ($code -ne 0)

    Write-Host ""
    Write-Host "write shape"

    $bytes = [System.IO.File]::ReadAllBytes($ini)
    Check "the installed file is ASCII" (@($bytes | Where-Object { $_ -gt 127 }).Count -eq 0)
    Check "the installed file has no BOM" (-not ($bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF))
} finally {
    if (Test-Path $sandbox) { Remove-Item $sandbox -Recurse -Force -ErrorAction SilentlyContinue }
}

Write-Host ""
Write-Host ("$passed passed, $failed failed")
exit $(if ($failed -eq 0) { 0 } else { 1 })
