# Builds the release: self-contained publish (no .NET install needed) and the Inno Setup installer.
# Used locally and by .github/workflows/release.yml, which signs the files between the two steps.
#   ./installer/build.ps1                     publish + installer, version from GlucoseTaskbar.csproj
#   ./installer/build.ps1 -Step Publish       only bin/publish
#   ./installer/build.ps1 -Step Installer     only the installer, from an existing bin/publish
#   ./installer/build.ps1 -Step Msix          Microsoft Store package (separate publish, see docs/microsoft-store.md)
param(
    [ValidateSet('All', 'Publish', 'Installer', 'Msix')]
    [string]$Step = 'All',
    [string]$Version,
    [string]$OutputDir,
    [string]$Iscc,
    # Product identity from Partner Center (the installer also uses the name); the local defaults only work for sideloading tests
    [string]$IdentityName = $(if ($env:MSIX_IDENTITY_NAME) { $env:MSIX_IDENTITY_NAME } else { 'GlucoseTaskbar.Local' }),
    [string]$Publisher = $(if ($env:MSIX_PUBLISHER) { $env:MSIX_PUBLISHER } else { 'CN=GlucoseTaskbarLocal' }),
    [string]$PublisherDisplayName = $(if ($env:MSIX_PUBLISHER_DISPLAY_NAME) { $env:MSIX_PUBLISHER_DISPLAY_NAME } else { 'Rafael Assis' })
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

    # The installer removes a Microsoft Store copy with this identity, so the two are never installed together
    $arguments = @("/DMyAppVersion=$Version", "/DSourceDir=$publishDir", "/DMsixIdentityName=$IdentityName")
    if ($OutputDir) { $arguments += "/O$OutputDir" }
    & $Iscc @arguments (Join-Path $PSScriptRoot 'GlucoseTaskbarInstaller.iss')
    if ($LASTEXITCODE -ne 0) { throw 'Inno Setup failed' }
}

if ($Step -eq 'Msix') {
    # The Store requires four numbers with the last one 0 (1.2.1 -> 1.2.1.0)
    $parts = $Version.Split('.')
    while ($parts.Count -lt 3) { $parts += '0' }
    $packageVersion = (($parts | Select-Object -First 3) -join '.') + '.0'

    # makeappx/makepri come from Microsoft's Windows SDK build tools package, cached in installer/.tools
    $toolsVersion = '10.0.28000.3231'
    $toolsDir = Join-Path $PSScriptRoot ".tools\sdk-buildtools-$toolsVersion"
    if (-not (Test-Path $toolsDir)) {
        $package = Join-Path $PSScriptRoot '.tools\sdk-buildtools.zip'
        New-Item -ItemType Directory (Split-Path $package) -Force | Out-Null
        Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/microsoft.windows.sdk.buildtools/$toolsVersion/microsoft.windows.sdk.buildtools.$toolsVersion.nupkg" -OutFile $package
        Expand-Archive $package $toolsDir -Force
        Remove-Item $package
    }
    $makeAppx = Get-ChildItem $toolsDir -Recurse -Filter makeappx.exe | Where-Object { $_.Directory.Name -eq 'x64' } | Select-Object -First 1
    $makePri = Get-ChildItem $toolsDir -Recurse -Filter makepri.exe | Where-Object { $_.Directory.Name -eq 'x64' } | Select-Object -First 1
    if (-not $makeAppx -or -not $makePri) { throw "makeappx/makepri not found in $toolsDir" }

    if ($IdentityName -eq 'GlucoseTaskbar.Local') {
        Write-Warning 'Using the local package identity. For the Store, pass the Partner Center values (-IdentityName, -Publisher, -PublisherDisplayName).'
    }

    $msixPublish = Join-Path $root 'bin\publish-msix'
    $layout = Join-Path $root 'bin\msix-layout'
    $priWork = Join-Path $root 'bin\msix-pri'
    foreach ($dir in $msixPublish, $layout, $priWork) {
        if (Test-Path $dir) { Remove-Item $dir -Recurse -Force }
    }

    # Separate obj folder: this build targets a different framework (see GlucoseTaskbar.csproj)
    dotnet publish $project -c Release -r win-x64 --self-contained true -p:Version=$Version -p:MsixBuild=true `
        -p:BaseIntermediateOutputPath=obj\msix\ -o $msixPublish
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish (MSIX) failed' }

    Copy-Item $msixPublish $layout -Recurse
    # The apphost finds GlucoseTaskbar.dll by itself, so the exe can be renamed (see AppxManifest.xml)
    Rename-Item (Join-Path $layout 'GlucoseTaskbar.exe') 'GlucoseTaskbarStore.exe'
    Copy-Item (Join-Path $PSScriptRoot 'msix\Assets') (Join-Path $layout 'Assets') -Recurse
    $manifest = (Get-Content (Join-Path $PSScriptRoot 'msix\AppxManifest.xml') -Raw).
        Replace('$IdentityName$', [Security.SecurityElement]::Escape($IdentityName)).
        Replace('$Publisher$', [Security.SecurityElement]::Escape($Publisher)).
        Replace('$PublisherDisplayName$', [Security.SecurityElement]::Escape($PublisherDisplayName)).
        Replace('$Version$', $packageVersion)
    Set-Content (Join-Path $layout 'AppxManifest.xml') $manifest -Encoding utf8

    # resources.pri lets Windows pick the right logo size; it indexes only the logos, not the app files
    New-Item -ItemType Directory $priWork | Out-Null
    Copy-Item (Join-Path $PSScriptRoot 'msix\Assets') (Join-Path $priWork 'Assets') -Recurse
    $priConfig = Join-Path $root 'bin\msix-priconfig.xml'
    & $makePri.FullName createconfig /cf $priConfig /dq en-US /pv 10.0.0 /o | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'makepri createconfig failed' }
    # Without this, makepri splits the logos into per-scale resource packs, which only make sense in a bundle
    [xml]$config = Get-Content $priConfig -Raw
    $packaging = $config.resources.packaging
    if ($packaging) { [void]$packaging.ParentNode.RemoveChild($packaging) }
    $config.Save($priConfig)
    & $makePri.FullName new /pr $priWork /cf $priConfig /mn (Join-Path $layout 'AppxManifest.xml') /of (Join-Path $layout 'resources.pri') /o
    if ($LASTEXITCODE -ne 0) { throw 'makepri new failed' }

    $outDir = if ($OutputDir) { $OutputDir } else { Join-Path $PSScriptRoot 'Output' }
    New-Item -ItemType Directory $outDir -Force | Out-Null
    $package = Join-Path $outDir "GlucoseTaskbar-$Version-x64.msix"
    & $makeAppx.FullName pack /d $layout /p $package /o
    if ($LASTEXITCODE -ne 0) { throw 'makeappx pack failed' }
    Write-Host "MSIX package: $package"
}