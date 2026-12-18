# Music Cat icon generator (code-drawn, no AI textures)
# Output: Assets/app.ico (multi-size) + Assets/app-icon.png (256px)
Add-Type -AssemblyName System.Drawing

$outDir = Join-Path $PSScriptRoot '..\src\MusicCat\Assets'
$null = New-Item -ItemType Directory -Force -Path $outDir

function New-RoundedPath([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

function Draw-Icon([int]$S) {
    $bmp = New-Object System.Drawing.Bitmap($S, $S, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $k = $S / 256.0

    # ---------- plate ----------
    $plate = New-RoundedPath (4*$k) (4*$k) (248*$k) (248*$k) (58*$k)
    $rect = New-Object System.Drawing.RectangleF(0, 0, $S, $S)
    $bg = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        $rect,
        [System.Drawing.Color]::FromArgb(255, 40, 30, 68),
        [System.Drawing.Color]::FromArgb(255, 9, 7, 16),
        45.0)
    $g.FillPath($bg, $plate)

    $rim = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(160, 124, 96, 226), [single](1.6*$k))
    $g.DrawPath($rim, $plate)

    $hl = New-RoundedPath (14*$k) (12*$k) (228*$k) (110*$k) (46*$k)
    $hlBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.RectangleF(0, 0, $S, [single](124*$k))),
        [System.Drawing.Color]::FromArgb(28, 255, 255, 255),
        [System.Drawing.Color]::FromArgb(0, 255, 255, 255),
        90.0)
    $g.FillPath($hlBrush, $hl)

    # ---------- turntables ----------
    $discFill = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 30, 26, 42))
    $g.FillEllipse($discFill, [single](48*$k), [single](168*$k), [single](70*$k), [single](70*$k))
    $g.FillEllipse($discFill, [single](138*$k), [single](168*$k), [single](70*$k), [single](70*$k))
    $discA = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(235, 43, 230, 240), [single](4.4*$k))
    $discB = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(220, 139, 108, 255), [single](4.4*$k))
    $g.DrawEllipse($discA, [single](48*$k), [single](168*$k), [single](70*$k), [single](70*$k))
    $g.DrawEllipse($discB, [single](138*$k), [single](168*$k), [single](70*$k), [single](70*$k))

    $groove = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(105, 255, 255, 255), [single](1.3*$k))
    $g.DrawEllipse($groove, [single](62*$k), [single](182*$k), [single](42*$k), [single](42*$k))
    $g.DrawEllipse($groove, [single](152*$k), [single](182*$k), [single](42*$k), [single](42*$k))

    $hub = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(240, 255, 255, 255))
    $g.FillEllipse($hub, [single](80*$k), [single](199*$k), [single](7*$k), [single](7*$k))
    $g.FillEllipse($hub, [single](170*$k), [single](199*$k), [single](7*$k), [single](7*$k))

    # crossfader
    $faderBg = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(120, 255, 255, 255))
    $g.FillRectangle($faderBg, [single](118*$k), [single](203*$k), [single](20*$k), [single](3.2*$k))
    $cap = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 240, 236, 255))
    $g.FillEllipse($cap, [single](124*$k), [single](198*$k), [single](9*$k), [single](9*$k))

    # side pads
    $pb1 = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 255, 99, 176))
    $pb2 = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 92, 255, 176))
    $g.FillEllipse($pb1, [single](34*$k), [single](178*$k), [single](10*$k), [single](10*$k))
    $g.FillEllipse($pb2, [single](212*$k), [single](178*$k), [single](10*$k), [single](10*$k))

    # ---------- cat head ----------
    $furDark = [System.Drawing.Color]::FromArgb(255, 14, 11, 21)
    $furEdge = [System.Drawing.Color]::FromArgb(200, 111, 92, 168)
    $furBrush = New-Object System.Drawing.SolidBrush($furDark)

    # ears
    $earL = New-Object System.Drawing.Drawing2D.GraphicsPath
    $earL.AddPolygon(@(
        (New-Object System.Drawing.PointF([single](64*$k), [single](62*$k))),
        (New-Object System.Drawing.PointF([single](74*$k), [single](10*$k))),
        (New-Object System.Drawing.PointF([single](106*$k), [single](44*$k)))
    ))
    $earR = New-Object System.Drawing.Drawing2D.GraphicsPath
    $earR.AddPolygon(@(
        (New-Object System.Drawing.PointF([single](192*$k), [single](62*$k))),
        (New-Object System.Drawing.PointF([single](182*$k), [single](10*$k))),
        (New-Object System.Drawing.PointF([single](150*$k), [single](44*$k)))
    ))
    $g.FillPath($furBrush, $earL)
    $g.FillPath($furBrush, $earR)

    $earIn = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(220, 184, 63, 107))
    $earLi = New-Object System.Drawing.Drawing2D.GraphicsPath
    $earLi.AddPolygon(@(
        (New-Object System.Drawing.PointF([single](74*$k), [single](56*$k))),
        (New-Object System.Drawing.PointF([single](80*$k), [single](30*$k))),
        (New-Object System.Drawing.PointF([single](98*$k), [single](48*$k)))
    ))
    $earRi = New-Object System.Drawing.Drawing2D.GraphicsPath
    $earRi.AddPolygon(@(
        (New-Object System.Drawing.PointF([single](182*$k), [single](56*$k))),
        (New-Object System.Drawing.PointF([single](176*$k), [single](30*$k))),
        (New-Object System.Drawing.PointF([single](158*$k), [single](48*$k)))
    ))
    $g.FillPath($earIn, $earLi)
    $g.FillPath($earIn, $earRi)

    # head
    $g.FillEllipse($furBrush, [single](58*$k), [single](30*$k), [single](140*$k), [single](112*$k))
    $edgePen = New-Object System.Drawing.Pen($furEdge, [single](1.5*$k))
    $g.DrawEllipse($edgePen, [single](58*$k), [single](30*$k), [single](140*$k), [single](112*$k))

    # eyes
    $glow1 = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(38, 196, 255, 98))
    $glow2 = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(58, 196, 255, 98))
    $eye = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 203, 255, 110))
    $pupil = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 10, 12, 8))

    $g.FillEllipse($glow1, [single](74*$k), [single](62*$k), [single](48*$k), [single](48*$k))
    $g.FillEllipse($glow1, [single](130*$k), [single](62*$k), [single](48*$k), [single](48*$k))
    $g.FillEllipse($glow2, [single](82*$k), [single](70*$k), [single](34*$k), [single](34*$k))
    $g.FillEllipse($glow2, [single](138*$k), [single](70*$k), [single](34*$k), [single](34*$k))

    $g.FillEllipse($eye, [single](88*$k), [single](74*$k), [single](24*$k), [single](28*$k))
    $g.FillEllipse($eye, [single](144*$k), [single](74*$k), [single](24*$k), [single](28*$k))

    $g.FillEllipse($pupil, [single](96*$k), [single](80*$k), [single](5.5*$k), [single](18*$k))
    $g.FillEllipse($pupil, [single](152*$k), [single](80*$k), [single](5.5*$k), [single](18*$k))

    # nose + mouth
    $nose = New-Object System.Drawing.Drawing2D.GraphicsPath
    $nose.AddPolygon(@(
        (New-Object System.Drawing.PointF([single](121*$k), [single](120*$k))),
        (New-Object System.Drawing.PointF([single](135*$k), [single](120*$k))),
        (New-Object System.Drawing.PointF([single](128*$k), [single](129*$k)))
    ))
    $g.FillPath((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 217, 107, 147))), $nose)

    $wPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(85, 205, 195, 235), [single](1.2*$k))
    $g.DrawLine($wPen, [single](60*$k), [single](114*$k), [single](90*$k), [single](121*$k))
    $g.DrawLine($wPen, [single](196*$k), [single](114*$k), [single](166*$k), [single](121*$k))

    # corner spark
    $sp = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(130, 255, 255, 255))
    $g.FillEllipse($sp, [single](198*$k), [single](38*$k), [single](7*$k), [single](7*$k))

    $g.Dispose()
    return $bmp
}

$sizes = @(256, 128, 64, 48, 32, 16)
$pngs = @()

foreach ($s in $sizes) {
    $bmp = Draw-Icon $s
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngs += ,@($s, $ms.ToArray())
    if ($s -eq 256) {
        $bmp.Save((Join-Path $outDir 'app-icon.png'), [System.Drawing.Imaging.ImageFormat]::Png)
    }
    $bmp.Dispose()
}

# ---------- build ICO ----------
$fs = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([UInt16]0)
$bw.Write([UInt16]1)
$bw.Write([UInt16]$pngs.Count)

$offset = 6 + 16 * $pngs.Count
foreach ($e in $pngs) {
    $size = [int]$e[0]
    $data = [byte[]]$e[1]
    $b = if ($size -ge 256) { 0 } else { $size }
    $bw.Write([byte]$b)
    $bw.Write([byte]$b)
    $bw.Write([byte]0)
    $bw.Write([byte]0)
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]32)
    $bw.Write([UInt32]$data.Length)
    $bw.Write([UInt32]$offset)
    $offset += $data.Length
}
foreach ($e in $pngs) { $bw.Write([byte[]]$e[1]) }

$bw.Flush()
[IO.File]::WriteAllBytes((Join-Path $outDir 'app.ico'), $fs.ToArray())
$bw.Dispose(); $fs.Dispose()

Write-Output ("icon: " + (Join-Path $outDir 'app.ico'))
Write-Output ("bytes: " + (Get-Item (Join-Path $outDir 'app.ico')).Length)
