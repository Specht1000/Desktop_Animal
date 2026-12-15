# Draws app/DesktopAnimal.ico from the Shih Tzu sprite: a rounded cream square with the dog on it.
# From the project root:  powershell -File tools\MakeIcon.ps1
Add-Type -AssemblyName System.Drawing
$sprite = [Drawing.Bitmap]::FromFile((Resolve-Path 'res\dog\shihtzu\idle_0.png'))

# the sprite without its empty margins
$minX = $sprite.Width; $minY = $sprite.Height; $maxX = 0; $maxY = 0
for ($y = 0; $y -lt $sprite.Height; $y++) { for ($x = 0; $x -lt $sprite.Width; $x++) {
    if ($sprite.GetPixel($x, $y).A -gt 128) {
        if ($x -lt $minX) { $minX = $x }; if ($x -gt $maxX) { $maxX = $x }
        if ($y -lt $minY) { $minY = $y }; if ($y -gt $maxY) { $maxY = $y }
    } } }
$crop = New-Object Drawing.Rectangle $minX, $minY, ($maxX - $minX + 1), ($maxY - $minY + 1)

function New-Frame([int]$size) {
    $bmp = New-Object Drawing.Bitmap $size, $size, ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'
    $r = $size * 0.22
    $path = New-Object Drawing.Drawing2D.GraphicsPath
    $m = [math]::Max(1, $size * 0.03); $w = $size - 2 * $m
    $path.AddArc($m, $m, 2 * $r, 2 * $r, 180, 90); $path.AddArc($m + $w - 2 * $r, $m, 2 * $r, 2 * $r, 270, 90)
    $path.AddArc($m + $w - 2 * $r, $m + $w - 2 * $r, 2 * $r, 2 * $r, 0, 90); $path.AddArc($m, $m + $w - 2 * $r, 2 * $r, 2 * $r, 90, 90)
    $path.CloseFigure()
    $fill = New-Object Drawing.Drawing2D.LinearGradientBrush ((New-Object Drawing.Point 0, 0), (New-Object Drawing.Point 0, $size), [Drawing.Color]::FromArgb(255, 255, 236, 205), [Drawing.Color]::FromArgb(255, 255, 205, 150))
    $g.FillPath($fill, $path)
    $g.DrawPath((New-Object Drawing.Pen ([Drawing.Color]::FromArgb(255, 200, 140, 90)), ([math]::Max(1, $size / 32))), $path)
    # the dog fills 78% of the width, sitting a little low
    $dw = $size * 0.78; $dh = $dw * $crop.Height / $crop.Width
    $g.DrawImage($sprite, (New-Object Drawing.RectangleF (($size - $dw) / 2), (($size - $dh) / 2 + $size * 0.03), $dw, $dh), $crop, [Drawing.GraphicsUnit]::Pixel)
    $g.Dispose()
    return $bmp
}

# .ico with classic 32-bit pictures (a DIB: bottom-up BGRA rows, then an empty 1-bit mask), which every Windows reads
function Get-Dib([Drawing.Bitmap]$bmp) {
    $w = $bmp.Width; $h = $bmp.Height
    $data = $bmp.LockBits((New-Object Drawing.Rectangle 0, 0, $w, $h), 'ReadOnly', [Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $px = New-Object byte[] ($w * $h * 4); [Runtime.InteropServices.Marshal]::Copy($data.Scan0, $px, 0, $px.Length); $bmp.UnlockBits($data)
    $ms = New-Object IO.MemoryStream; $bw = New-Object IO.BinaryWriter $ms
    $bw.Write([uint32]40); $bw.Write([int]$w); $bw.Write([int]($h * 2)); $bw.Write([uint16]1); $bw.Write([uint16]32)
    $bw.Write([uint32]0); $bw.Write([uint32]0); $bw.Write([int]0); $bw.Write([int]0); $bw.Write([uint32]0); $bw.Write([uint32]0)
    for ($y = $h - 1; $y -ge 0; $y--) { $bw.Write($px, $y * $w * 4, $w * 4) }
    $bw.Write((New-Object byte[] ([int]([math]::Ceiling($w / 32) * 4 * $h))))
    return , $ms.ToArray()
}
$sizes = 16, 24, 32, 48, 64, 128, 256
$pics = foreach ($s in $sizes) { Get-Dib (New-Frame $s) }
$out = New-Object IO.MemoryStream; $bw = New-Object IO.BinaryWriter $out
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $dim = if ($s -ge 256) { 0 } else { $s }
    $bw.Write([byte]$dim); $bw.Write([byte]$dim); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([uint16]1); $bw.Write([uint16]32); $bw.Write([uint32]$pics[$i].Length); $bw.Write([uint32]$offset)
    $offset += $pics[$i].Length
}
foreach ($p in $pics) { $bw.Write([byte[]]$p) }
[IO.File]::WriteAllBytes((Join-Path (Get-Location) 'app\DesktopAnimal.ico'), $out.ToArray())
"app\DesktopAnimal.ico: $($out.Length) bytes"