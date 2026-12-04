<#
Installs one of the generated themes as the app's RAMTheme.ini.

    .\apply.ps1 -Theme nord
    .\apply.ps1 -Theme paper -Target "C:\Games\Roblox Account Manager"
    .\apply.ps1 -Theme nord -DryRun
    .\apply.ps1                 # lists the themes and changes nothing

The app reads exactly one file, RAMTheme.ini, from its own working directory
(the folder the exe was launched from), which is normally the folder the exe
lives in. Whatever is already there is copied to RAMTheme.ini.bak-<timestamp>
first, so a theme you liked is never destroyed by a typo.

Safe to run while the app is open: the file is only read at startup, so the new
theme appears on the next launch. The script says so instead of closing anything.
#>

[CmdletBinding()]
param(
    [string]$Theme = "",
    [string]$Target = "",
    [switch]$DryRun
)

$ErrorActionPreference = "Stop"
$here = if ($PSScriptRoot) { $PSScriptRoot } else { Split-Path -Parent $MyInvocation.MyCommand.Path }

$available = @{}
Get-ChildItem $here -Filter "*.ini" | Sort-Object Name | ForEach-Object {
    $available[$_.BaseName] = $_.FullName
}

if ($available.Count -eq 0) {
    throw "no .ini files next to this script - run: node build.mjs"
}

if (-not $Theme) {
    Write-Host ""
    Write-Host "Available themes" -ForegroundColor Cyan
    Write-Host ""
    foreach ($name in $available.Keys) {
        $first = (Get-Content $available[$name] | Select-Object -Skip 1 -First 1)
        Write-Host ("  {0,-10} {1}" -f $name, ($first -replace '^;\s*', ''))
    }
    Write-Host ""
    Write-Host "Pick one:  .\apply.ps1 -Theme <name>"
    Write-Host ""
    exit 0
}

if (-not $available.ContainsKey($Theme)) {
    throw ("no theme named '" + $Theme + "'. available: " + (($available.Keys | Sort-Object) -join ", "))
}

# Find the app folder. Looks for the exe by its assembly name, which is not the
# same as the project file name - the project is RBX Alt Manager.csproj but it
# builds Roblox Account Manager.exe.
if (-not $Target) {
    $candidates = @(
        (Split-Path -Parent $here),
        (Join-Path (Split-Path -Parent $here) "Roblox-Account-Manager")
    )
    foreach ($candidate in $candidates) {
        $exe = Join-Path $candidate "Roblox Account Manager.exe"
        if (Test-Path $exe) {
            $Target = $candidate
            break
        }
    }
    if (-not $Target) {
        foreach ($candidate in $candidates) {
            $found = Get-ChildItem $candidate -Filter "Roblox Account Manager.exe" -Recurse -ErrorAction SilentlyContinue |
                Select-Object -First 1
            if ($found) {
                $Target = Split-Path -Parent $found.FullName
                break
            }
        }
    }
}

if (-not $Target) {
    throw "could not find Roblox Account Manager.exe. Pass -Target with the folder the exe lives in."
}

if (-not (Test-Path $Target)) {
    throw ("no folder at " + $Target)
}

$Target = (Resolve-Path $Target).Path
$ini = Join-Path $Target "RAMTheme.ini"
$source = $available[$Theme]

Write-Host ""
Write-Host ("theme   " + $Theme)
Write-Host ("from    " + $source)
Write-Host ("to      " + $ini)

if (Test-Path $ini) {
    $stamp = Get-Date -Format "yyyyMMdd-HHmmss"
    $backup = Join-Path $Target ("RAMTheme.ini.bak-" + $stamp)
    if ($DryRun) {
        Write-Host ("would back up the current theme to " + (Split-Path -Leaf $backup)) -ForegroundColor DarkGray
    } else {
        Copy-Item $ini $backup -Force
        Write-Host ("backup  " + (Split-Path -Leaf $backup)) -ForegroundColor DarkGray
    }
} else {
    Write-Host "backup  no existing RAMTheme.ini - nothing to back up" -ForegroundColor DarkGray
}

if ($DryRun) {
    Write-Host ""
    Write-Host "dry run - nothing written" -ForegroundColor Yellow
    Write-Host ""
    exit 0
}

# The app writes this file as plain ASCII with no BOM, and the INI reader reads
# it back line by line. Writing it any other way is how a theme gets a stray
# character in front of the first section and loads nothing.
Copy-Item $source $ini -Force

$running = Get-Process -Name "Roblox Account Manager" -ErrorAction SilentlyContinue
if ($running) {
    Write-Host ""
    Write-Host "written. the app is running - close and reopen it to see the theme" -ForegroundColor Yellow
} else {
    Write-Host ""
    Write-Host "written. launch Roblox Account Manager to see it" -ForegroundColor Green
}
Write-Host ""
