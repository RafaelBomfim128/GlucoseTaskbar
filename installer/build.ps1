# Builds the release: self-contained publish (no .NET install needed) and the Inno Setup installer.
# Used locally and by .github/workflows/release.yml, which signs the files between the two steps.
#   ./installer/build.ps1                     publish + installer, version from GlucoseTaskbar.csproj
#   ./installer/build.ps1 -Step Publish       only bin/publish
#   ./installer/build.ps1 -Step Installer     only the installer, from an existing bin/publish
param(
    [ValidateSet('All', 'Publish', 'Installer')]
    [string]$Step = 'All',
    [string]$Version,
    [string]$OutputDir,
    [string]$Iscc
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root 'GlucoseTaskbar.csproj'
$publishDir = Join-Path $root 'bin\publish'

if (-not $Version) {
    $Version = (dotnet msbuild $project -getProperty:Version).Trim()
}
Write-Host "Glucose Taskbar $Version"

if ($Step -in 'All', 'Publish') {
    if (Test-Path $publishDir) {
        Remove-Item $publishDir -Recurse -Force
    }
    dotnet publish $project -c Release -r win-x64 --self-contained true -p:Version=$Version -o $publishDir
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed' }
}

if ($Step -in 'All', 'Installer') {
    if (-not $Iscc) {
        $Iscc = (Get-Command iscc -ErrorAction SilentlyContinue).Source
    }
    if (-not $Iscc) {
        $keys = 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Inno Setup 6_is1',
                'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Inno Setup 6_is1',
                'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Inno Setup 6_is1'
        foreach ($key in $keys) {
            $location = (Get-ItemProperty $key -ErrorAction SilentlyContinue).InstallLocation
            if ($location -and (Test-Path (Join-Path $location 'ISCC.exe'))) {
                $Iscc = Join-Path $location 'ISCC.exe'
                break
            }
        }
    }
    if (-not $Iscc) { throw 'Inno Setup 6 (ISCC.exe) not found. Install it or pass -Iscc <path>.' }

    $arguments = @("/DMyAppVersion=$Version", "/DSourceDir=$publishDir")
    if ($OutputDir) { $arguments += "/O$OutputDir" }
    & $Iscc @arguments (Join-Path $PSScriptRoot 'GlucoseTaskbarInstaller.iss')
    if ($LASTEXITCODE -ne 0) { throw 'Inno Setup failed' }
}
