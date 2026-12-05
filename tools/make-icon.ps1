# MyYtMusic uygulama simgesini (Assets\app.ico) üretir. Kullanım: powershell -File tools\make-icon.ps1
# Tasarım: kırmızı geçişli yuvarlak kare üzerinde, oynat üçgeni biçiminde dizilmiş beyaz ekolayzır çubukları.
# Uzaktan oynat simgesi gibi okunur ama düz üçgen değildir; YouTube ve YouTube Music logolarından böyle ayrışır.
param([string]$Preview = "")
Add-Type -AssemblyName System.Drawing
$out = Join-Path $PSScriptRoot "..\Assets\app.ico"
$sizes = 16, 24, 32, 48, 64, 128, 256
$pngs = @()

function New-RoundRect([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = 2 * $r
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

function Draw-Icon([int]$s) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([System.Drawing.Color]::Transparent)

    # Arka plan: yuvarlak kare, açık kırmızıdan koyu kırmızıya
    $m = [Math]::Max(0.5, $s * 0.02)
    $rect = New-Object System.Drawing.RectangleF $m, $m, ($s - 2 * $m), ($s - 2 * $m)
    $bg = New-RoundRect $m $m ($s - 2 * $m) ($s - 2 * $m) ($s * 0.23)
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect, ([System.Drawing.Color]::FromArgb(255, 255, 72, 88)), ([System.Drawing.Color]::FromArgb(255, 190, 0, 40)), 45
    $g.FillPath($brush, $bg)

    # Oynat üçgeni biçiminde dizilmiş ekolayzır çubukları: soldan sağa kısalan, ortada hizalı beş çubuk
    $white = [System.Drawing.Brushes]::White
    $u = $s / 100.0
    $barW = 9 * $u; $gap = 4.5 * $u
    $heights = 58, 46, 34, 22, 11
    $total = 5 * $barW + 4 * $gap
    $x = ($s - $total) / 2 + 3 * $u   # üçgenin görsel ağırlık merkezi için hafif sağa
    $mid = $s / 2
    foreach ($hh in $heights) {
        $h = [Math]::Max($barW, $hh * $u)
        $r = [Math]::Max(0.5, $barW / 2)
        $bar = New-RoundRect $x ($mid - $h / 2) $barW $h $r
        $g.FillPath($white, $bar)
        $x += $barW + $gap
    }
    $g.Dispose()
    return $bmp
}

foreach ($s in $sizes) {
    $bmp = Draw-Icon $s
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngs += , $ms.ToArray()
    if ($Preview -and $s -eq 256) { $bmp.Save($Preview, [System.Drawing.Imaging.ImageFormat]::Png) }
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
