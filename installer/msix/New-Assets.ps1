# Regenerates the MSIX logos in installer/msix/Assets from Resources/GlucoseTaskbarIcon.ico.
# Run it again only when the icon changes; the PNGs are committed.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$iconPath = Join-Path $root 'Resources\GlucoseTaskbarIcon.ico'
$assets = Join-Path $PSScriptRoot 'Assets'
New-Item -ItemType Directory $assets -Force | Out-Null
Get-ChildItem $assets -Filter *.png | Remove-Item

# The .ico has hand-made 16/24/32/48 frames and a 256 frame used for everything else
function Get-Frame([int]$size) {
    $icon = New-Object System.Drawing.Icon($iconPath, $size, $size)
    try { return $icon.ToBitmap() } finally { $icon.Dispose() }
}
# System.Drawing.Icon can't load PNG-compressed frames (it falls back to 48 px), so the 256 frame is read directly
function Get-LargeFrame {
    $bytes = [IO.File]::ReadAllBytes($iconPath)
    $count = [BitConverter]::ToUInt16($bytes, 4)
    for ($i = 0; $i -lt $count; $i++) {
        $entry = 6 + 16 * $i
        if ($bytes[$entry] -eq 0 -and $bytes[$entry + 1] -eq 0) {
            $length = [BitConverter]::ToInt32($bytes, $entry + 8)
            $offset = [BitConverter]::ToInt32($bytes, $entry + 12)
            $stream = New-Object IO.MemoryStream(, $bytes[$offset..($offset + $length - 1)])
            return New-Object System.Drawing.Bitmap($stream)
        }
    }
    throw 'The icon has no 256 px frame'
}
$large = Get-LargeFrame

function Save-Logo([string]$name, [int]$width, [int]$height, [double]$fill) {
    $iconSize = [int][Math]::Round([Math]::Min($width, $height) * $fill)
    $bitmap = New-Object System.Drawing.Bitmap($width, $height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    try {
        $graphics.Clear([System.Drawing.Color]::Transparent)
        $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $graphics.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
        $source = if ($iconSize -in 16, 24, 32, 48) { Get-Frame $iconSize } else { $large }
        $x = [int](($width - $iconSize) / 2)
        $y = [int](($height - $iconSize) / 2)
        $graphics.DrawImage($source, $x, $y, $iconSize, $iconSize)
        if ($source -ne $large) { $source.Dispose() }
        $bitmap.Save((Join-Path $assets $name), [System.Drawing.Imaging.ImageFormat]::Png)
    }
    finally {
        $graphics.Dispose()
        $bitmap.Dispose()
    }
}

foreach ($scale in 100, 125, 150, 200, 400) {
    $f = $scale / 100
    Save-Logo "Square44x44Logo.scale-$scale.png" ([int](44 * $f)) ([int](44 * $f)) 1.0
    Save-Logo "Square150x150Logo.scale-$scale.png" ([int](150 * $f)) ([int](150 * $f)) 0.6
    Save-Logo "StoreLogo.scale-$scale.png" ([int](50 * $f)) ([int](50 * $f)) 1.0
}
# Taskbar, Start and Settings use these exact sizes without a colored plate behind them
foreach ($size in 16, 20, 24, 30, 32, 36, 40, 48, 60, 64, 72, 80, 96, 256) {
    Save-Logo "Square44x44Logo.targetsize-$size.png" $size $size 1.0
    Save-Logo "Square44x44Logo.targetsize-${size}_altform-unplated.png" $size $size 1.0
}
$large.Dispose()
Write-Host "Assets written to $assets"
