# MyYtMusic uygulama simgesini (Assets\app.ico) üretir. Kullanım: powershell -File tools\make-icon.ps1
Add-Type -AssemblyName System.Drawing
$out = Join-Path $PSScriptRoot "..\Assets\app.ico"
$sizes = 16, 24, 32, 48, 64, 128, 256
$pngs = @()

foreach ($s in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([System.Drawing.Color]::Transparent)

    $m = [Math]::Max(1, $s * 0.03)
    $rect = New-Object System.Drawing.RectangleF $m, $m, ($s - 2 * $m), ($s - 2 * $m)
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect, ([System.Drawing.Color]::FromArgb(255, 255, 70, 90)), ([System.Drawing.Color]::FromArgb(255, 190, 0, 40)), 45
    $g.FillEllipse($brush, $rect)

    # İç halka
    if ($s -ge 32) {
        $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(110, 255, 255, 255)), ($s * 0.035)
        $i = $s * 0.2
        $g.DrawEllipse($pen, $i, $i, $s - 2 * $i, $s - 2 * $i)
    }

    # Oynat üçgeni
    $c = $s / 2
    $r = $s * 0.19
    $pts = @(
        (New-Object System.Drawing.PointF ($c - $r * 0.75), ($c - $r)),
        (New-Object System.Drawing.PointF ($c - $r * 0.75), ($c + $r)),
        (New-Object System.Drawing.PointF ($c + $r * 1.05), $c)
    )
    $g.FillPolygon([System.Drawing.Brushes]::White, $pts)
    $g.Dispose()

    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngs += , $ms.ToArray()
    $bmp.Dispose()
}

$fs = [System.IO.File]::Create($out)
$w = New-Object System.IO.BinaryWriter $fs
$w.Write([UInt16]0); $w.Write([UInt16]1); $w.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($k = 0; $k -lt $sizes.Count; $k++) {
    $s = $sizes[$k]; $d = $pngs[$k]
    $b = if ($s -ge 256) { 0 } else { $s }
    $w.Write([byte]$b); $w.Write([byte]$b); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([UInt16]1); $w.Write([UInt16]32)
    $w.Write([UInt32]$d.Length); $w.Write([UInt32]$offset)
    $offset += $d.Length
}
foreach ($d in $pngs) { $w.Write($d) }
$w.Close()
Write-Output "Yazildi: $out"
