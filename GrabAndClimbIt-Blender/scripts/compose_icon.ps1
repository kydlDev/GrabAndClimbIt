# Composes GrabAndClimbIt-Mod/icon.png (256x256) from the two render passes of GrabAndClimbIt-Blender/scripts/render_icon.py,
# in the KydlCore UI palette (_agent/ICON_STYLE.md): panel #130F0B, plate #201912, border #73542B, subject gold #DAA520 / ledge #73542B.
param([Parameter(Mandatory)][string]$Body, [Parameter(Mandatory)][string]$Ledge, [Parameter(Mandatory)][string]$Out, [string]$Name = 'GrabAndClimbIt',
      [string]$Font = '')
Add-Type -AssemblyName System.Drawing
# the KydlCore font (ICON_STYLE.md), found from this script: <workspace>\KydlCore next to <workspace>\GrabAndClimbIt
if (-not $Font) { $Font = Join-Path $PSScriptRoot '..\..\..\KydlCore\KydlCore-Unity\Assets\KydlCore_UI\Preview\PreviewFonts\NotoSansSC-Regular.otf' }
$size = 256
$bmp = New-Object System.Drawing.Bitmap $size, $size
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = 'AntiAlias'; $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'
$col = { param($h) [System.Drawing.ColorTranslator]::FromHtml($h) }
$g.Clear((& $col '#130F0B'))
function RoundRect([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $p.AddArc($x, $y, 2 * $r, 2 * $r, 180, 90); $p.AddArc($x + $w - 2 * $r, $y, 2 * $r, 2 * $r, 270, 90)
    $p.AddArc($x + $w - 2 * $r, $y + $h - 2 * $r, 2 * $r, 2 * $r, 0, 90); $p.AddArc($x, $y + $h - 2 * $r, 2 * $r, 2 * $r, 90, 90)
    $p.CloseFigure(); return $p
}
# border close to the edge and thin (user 2026-12-06): plate 4 px in, brown line 4 px
$m = 4; $in = $size - 2 * $m
$plate = RoundRect $m $m $in $in 20
$g.FillPath((New-Object System.Drawing.SolidBrush (& $col '#201912')), $plate)
$g.SetClip($plate)
$l = [System.Drawing.Image]::FromFile($Ledge); $b = [System.Drawing.Image]::FromFile($Body)
$g.DrawImage($l, $m, $m, $in, $in); $g.DrawImage($b, $m, $m, $in, $in)
# the mod name on a band along the bottom (user 2026-12-06: the icon carries the mod name), KydlCore font, name colour, gold rule above it
$band = 52
$g.FillRectangle((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(235, (& $col '#130F0B')))), $m, ($size - $m - $band), $in, $band)
$g.DrawLine((New-Object System.Drawing.Pen ((& $col '#DAA520'), 2)), ($m + 12), ($size - $m - $band), ($size - $m - 12), ($size - $m - $band))
$fonts = New-Object System.Drawing.Text.PrivateFontCollection
$fonts.AddFontFile($Font)
$family = $fonts.Families[0]
$g.TextRenderingHint = 'AntiAliasGridFit'
$fmt = New-Object System.Drawing.StringFormat; $fmt.Alignment = 'Center'; $fmt.LineAlignment = 'Center'
$em = 40
do { $em -= 1; $nameFont = New-Object System.Drawing.Font($family, $em, [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel); $w = $g.MeasureString($Name, $nameFont).Width } while ($w -gt 218 -and $em -gt 10)
$rect = New-Object System.Drawing.RectangleF($m, ($size - $m - $band + 2), $in, ($band - 4))
$g.DrawString($Name, $nameFont, (New-Object System.Drawing.SolidBrush (& $col '#080605')), (New-Object System.Drawing.RectangleF(($m + 1), ($size - $m - $band + 4), $in, ($band - 4))), $fmt)
$g.DrawString($Name, $nameFont, (New-Object System.Drawing.SolidBrush (& $col '#FCF5ED')), $rect, $fmt)
$g.ResetClip()
$g.DrawPath((New-Object System.Drawing.Pen ((& $col '#73542B'), 4)), $plate)
$g.DrawPath((New-Object System.Drawing.Pen ((& $col '#DAA520'), 1.5)), (RoundRect ($m + 3.5) ($m + 3.5) ($in - 7) ($in - 7) 17))
$l.Dispose(); $b.Dispose()
$bmp.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png)
"icon written: $Out ($size x $size), name '$Name' at $em px in $($family.Name)"

