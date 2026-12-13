# Draws the Mythic Pen icon (a gold nib on violet, with a spark) and packs it into MythicPen.ico.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$images = @()
foreach ($size in 16, 24, 32, 48, 256) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.ScaleTransform($size / 64, $size / 64)

    $tile = New-Object System.Drawing.Drawing2D.GraphicsPath
    foreach ($c in @(@(1, 1, 180), @(39, 1, 270), @(39, 39, 0), @(1, 39, 90))) { $tile.AddArc($c[0], $c[1], 24, 24, $c[2], 90) }
    $tile.CloseFigure()
    $violet = New-Object System.Drawing.Drawing2D.LinearGradientBrush ([System.Drawing.Point]::new(0, 0)), ([System.Drawing.Point]::new(64, 64)), ([System.Drawing.Color]::FromArgb(106, 66, 190)), ([System.Drawing.Color]::FromArgb(28, 19, 48))
    $g.FillPath($violet, $tile)

    $gold = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(240, 190, 72))
    $dark = [System.Drawing.Color]::FromArgb(28, 19, 48)
    $state = $g.Save()
    $g.TranslateTransform(30, 34); $g.RotateTransform(45)
    $nib = New-Object System.Drawing.Drawing2D.GraphicsPath
    $nib.AddBezier(0, 27, -4, 14, -11, 8, -9, -6)
    $nib.AddLine(-9, -6, 9, -6)
    $nib.AddBezier(9, -6, 11, 8, 4, 14, 0, 27)
    $g.FillPath($gold, $nib)
    $g.FillRectangle($gold, -7, -20, 14, 11)
    $slit = New-Object System.Drawing.Pen $dark, 2.4
    $g.DrawLine($slit, 0, 25, 0, 6)
    $g.FillEllipse((New-Object System.Drawing.SolidBrush $dark), -3, 1, 6, 6)
    $g.Restore($state)

    $spark = [System.Drawing.PointF[]]@(@(17, 8), @(19, 15), @(26, 17), @(19, 19), @(17, 26), @(15, 19), @(8, 17), @(15, 15) | ForEach-Object { [System.Drawing.PointF]::new($_[0], $_[1]) })
    $g.FillPolygon([System.Drawing.Brushes]::White, $spark)
    $g.Dispose()

    $stream = New-Object System.IO.MemoryStream
    $bmp.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
    $images += , @($size, $stream.ToArray())
    if ($size -eq 256) { $bmp.Save("$PSScriptRoot\MythicPen.png", [System.Drawing.Imaging.ImageFormat]::Png) }
}
$out = New-Object System.IO.BinaryWriter ([System.IO.File]::Create("$PSScriptRoot\MythicPen.ico"))
$out.Write([uint16]0); $out.Write([uint16]1); $out.Write([uint16]$images.Count)
$offset = 6 + 16 * $images.Count
foreach ($i in $images) {
    $edge = [byte]($i[0] % 256)
    $out.Write($edge); $out.Write($edge); $out.Write([uint16]0); $out.Write([uint16]1); $out.Write([uint16]32)
    $out.Write([uint32]$i[1].Length); $out.Write([uint32]$offset)
    $offset += $i[1].Length
}
foreach ($i in $images) { $out.Write([byte[]]$i[1]) }
$out.Close()
