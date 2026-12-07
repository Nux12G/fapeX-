param(
    [string]$OutDir = (Join-Path $PSScriptRoot '..\assets')
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$OutDir = [System.IO.Path]::GetFullPath($OutDir)
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$pngPath = Join-Path $OutDir 'logo.png'
$icoPath = Join-Path $OutDir 'logo.ico'

function New-RoundedRectPath([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

function Draw-Logo([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $s = [float]$size
    $pad = $s * 0.055
    $radius = $s * 0.215
    $path = New-RoundedRectPath $pad $pad ($s - 2 * $pad) ($s - 2 * $pad) $radius
    $rect = New-Object System.Drawing.RectangleF($pad, $pad, ($s - 2 * $pad), ($s - 2 * $pad))
    $bg = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        $rect,
        [System.Drawing.Color]::FromArgb(255, 13, 20, 40),
        [System.Drawing.Color]::FromArgb(255, 20, 17, 50),
        45.0)
    $blend = New-Object System.Drawing.Drawing2D.ColorBlend(3)
    $blend.Colors = @(
        [System.Drawing.Color]::FromArgb(255, 10, 16, 32),
        [System.Drawing.Color]::FromArgb(255, 20, 31, 66),
        [System.Drawing.Color]::FromArgb(255, 14, 18, 38)
    )
    $blend.Positions = @(0.0, 0.55, 1.0)
    $bg.InterpolationColors = $blend
    $g.FillPath($bg, $path)

    $border = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(120, 105, 140, 255), [Math]::Max(1, $s * 0.006))
    $g.DrawPath($border, $path)

    # Soft glow behind the bolt
    for ($i = 9; $i -ge 1; $i--) {
        $alpha = [int](8 * (10 - $i))
        $glowBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb($alpha, 61, 225, 255))
        $gw = $s * (0.30 + 0.055 * $i)
        $gh = $s * (0.52 + 0.07 * $i)
        $g.FillEllipse($glowBrush, ($s * 0.51 - $gw / 2), ($s * 0.48 - $gh / 2), $gw, $gh)
        $glowBrush.Dispose()
    }

    # F mark
    $white1 = [System.Drawing.Color]::FromArgb(255, 255, 255, 255)
    $white2 = [System.Drawing.Color]::FromArgb(255, 197, 220, 255)
    $fRect = New-Object System.Drawing.RectangleF($s * 0.205, $s * 0.20, $s * 0.33, $s * 0.60)
    $fBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($fRect, $white1, $white2, 90.0)
    $barW = $s * 0.095
    $left = $s * 0.225
    $top = $s * 0.215
    $midY = $s * 0.455
    $bot = $s * 0.785

    $p1 = New-RoundedRectPath $left $top $barW ($bot - $top) ($barW * 0.28)
    $g.FillPath($fBrush, $p1)
    $p2 = New-RoundedRectPath $left $top ($s * 0.385) ($s * 0.095) ($s * 0.028)
    $g.FillPath($fBrush, $p2)
    $p3 = New-RoundedRectPath $left $midY ($s * 0.285) ($s * 0.086) ($s * 0.026)
    $g.FillPath($fBrush, $p3)

    # Lightning bolt
    $bolt = New-Object System.Drawing.Drawing2D.GraphicsPath
    $bolt.AddPolygon(@(
        (New-Object System.Drawing.PointF(($s * 0.625), ($s * 0.175))),
        (New-Object System.Drawing.PointF(($s * 0.455), ($s * 0.535))),
        (New-Object System.Drawing.PointF(($s * 0.600), ($s * 0.535))),
        (New-Object System.Drawing.PointF(($s * 0.470), ($s * 0.855))),
        (New-Object System.Drawing.PointF(($s * 0.790), ($s * 0.430))),
        (New-Object System.Drawing.PointF(($s * 0.625), ($s * 0.430))),
        (New-Object System.Drawing.PointF(($s * 0.760), ($s * 0.175)))
    ))
    $bolt.CloseFigure()
    $boltRect = New-Object System.Drawing.RectangleF($s * 0.45, $s * 0.17, $s * 0.35, $s * 0.70)
    $boltBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        $boltRect,
        [System.Drawing.Color]::FromArgb(255, 56, 225, 255),
        [System.Drawing.Color]::FromArgb(255, 139, 92, 255),
        35.0)
    $g.FillPath($boltBrush, $bolt)
    $boltPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(180, 255, 255, 255), [Math]::Max(1, $s * 0.004))
    $g.DrawPath($boltPen, $bolt)

    # Corner accent dots
    $dotBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(200, 56, 225, 255))
    $g.FillEllipse($dotBrush, ($s * 0.79), ($s * 0.785), ($s * 0.035), ($s * 0.035))

    $dotBrush.Dispose()
    $boltPen.Dispose()
    $boltBrush.Dispose()
    $bolt.Dispose()
    $fBrush.Dispose()
    $border.Dispose()
    $bg.Dispose()
    $p1.Dispose(); $p2.Dispose(); $p3.Dispose(); $path.Dispose()
    $g.Dispose()
    return $bmp
}

$big = Draw-Logo 1024
$big.Save($pngPath, [System.Drawing.Imaging.ImageFormat]::Png)
$big.Dispose()

$sizes = @(16, 24, 32, 48, 64, 128, 256)
$items = @()
foreach ($size in $sizes) {
    $bmp = Draw-Logo $size
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $items += [PSCustomObject]@{ Size = $size; Data = $ms.ToArray() }
    $ms.Dispose()
    $bmp.Dispose()
}

$fs = [System.IO.File]::Open($icoPath, [System.IO.FileMode]::Create)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([UInt16]0)
$bw.Write([UInt16]1)
$bw.Write([UInt16]$items.Count)
$offset = 6 + 16 * $items.Count
foreach ($item in $items) {
    $sizeByte = if ($item.Size -ge 256) { 0 } else { $item.Size }
    $bw.Write([Byte]$sizeByte)
    $bw.Write([Byte]$sizeByte)
    $bw.Write([Byte]0)
    $bw.Write([Byte]0)
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]32)
    $bw.Write([UInt32]$item.Data.Length)
    $bw.Write([UInt32]$offset)
    $offset += $item.Data.Length
}
foreach ($item in $items) {
    $bw.Write($item.Data)
}
$bw.Flush()
$bw.Close()
$fs.Close()

Write-Host "logo.png -> $pngPath"
Write-Host "logo.ico -> $icoPath"
