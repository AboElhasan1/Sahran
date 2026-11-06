Add-Type -AssemblyName System.Drawing

$size = 256
$bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.Clear([System.Drawing.Color]::Transparent)

# Rounded dark tile
$rect = New-Object System.Drawing.Rectangle(8, 8, 240, 240)
$path = New-Object System.Drawing.Drawing2D.GraphicsPath
$r = 56
$d = $r * 2
$path.AddArc($rect.X, $rect.Y, $d, $d, 180, 90)
$path.AddArc($rect.Right - $d, $rect.Y, $d, $d, 270, 90)
$path.AddArc($rect.Right - $d, $rect.Bottom - $d, $d, $d, 0, 90)
$path.AddArc($rect.X, $rect.Bottom - $d, $d, $d, 90, 90)
$path.CloseFigure()

$brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, [System.Drawing.Color]::FromArgb(36, 44, 58), [System.Drawing.Color]::FromArgb(12, 16, 22), 90.0)
$g.FillPath($brush, $path)

# Green glowing disc
$disc = New-Object System.Drawing.Rectangle(60, 60, 136, 136)
$glow = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(45, 34, 197, 94))
$g.FillEllipse($glow, 44, 44, 168, 168)
$discBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($disc, [System.Drawing.Color]::FromArgb(34, 197, 94), [System.Drawing.Color]::FromArgb(13, 126, 84), 90.0)
$g.FillEllipse($discBrush, $disc)

# Power glyph
$pen = New-Object System.Drawing.Pen([System.Drawing.Color]::White, 14)
$pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$arc = New-Object System.Drawing.Rectangle(92, 92, 72, 72)
$g.DrawArc($pen, $arc, -52, 284)
$g.DrawLine($pen, 128, 84, 128, 132)

$g.Dispose()

$png = New-Object System.IO.MemoryStream
$bmp.Save($png, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
$bytes = $png.ToArray()

$out = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter($out)
$bw.Write([UInt16]0)      # reserved
$bw.Write([UInt16]1)      # type: icon
$bw.Write([UInt16]1)      # count
$bw.Write([Byte]0)        # width 256
$bw.Write([Byte]0)        # height 256
$bw.Write([Byte]0)        # palette
$bw.Write([Byte]0)        # reserved
$bw.Write([UInt16]1)      # planes
$bw.Write([UInt16]32)     # bpp
$bw.Write([UInt32]$bytes.Length)
$bw.Write([UInt32]22)     # offset
$bw.Write($bytes)
$bw.Flush()

[System.IO.File]::WriteAllBytes("D:\document\Default Project\NeverSleep\app.ico", $out.ToArray())
$bw.Dispose()
$out.Dispose()
$png.Dispose()

Write-Output "icon ok"
