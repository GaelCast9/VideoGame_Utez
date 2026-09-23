param(
    [string]$salida,
    [int]$ancho = 260,
    [int]$alto = 190
)
# Dibuja el texto del escudo UTEZ (blanco sobre negro) en arco, con la letra universitaria
# de losa (Rockwell Extra Bold). Lo usa escudo_utez.py: esta imagen es la máscara del
# estampado; el color, el contorno y el desgaste se ponen después.
# Coordenadas en píxeles de la región del escudo (la hoja desde x=440, y=420).
Add-Type -AssemblyName System.Drawing
$bmp = New-Object System.Drawing.Bitmap $ancho, $alto
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAlias
$g.Clear([System.Drawing.Color]::Black)
$blanco = [System.Drawing.Brushes]::White
$fmt = [System.Drawing.StringFormat]::GenericTypographic

function Arco([string]$texto, [float]$tam, [float]$cx, [float]$cy, [float]$radio, [bool]$sonrisa,
              [float]$estrecho, [float]$espacio) {
    $f = New-Object System.Drawing.Font("Rockwell Extra Bold", $tam, [System.Drawing.FontStyle]::Regular,
                                        [System.Drawing.GraphicsUnit]::Pixel)
    $anchos = @()
    foreach ($ch in $texto.ToCharArray()) {
        $anchos += $g.MeasureString([string]$ch, $f, 1000, $fmt).Width * $estrecho + $espacio
    }
    $total = ($anchos | Measure-Object -Sum).Sum
    $pos = -$total / 2.0
    $i = 0
    foreach ($ch in $texto.ToCharArray()) {
        $w = $anchos[$i]
        $theta = ($pos + $w / 2.0) / $radio
        if ($sonrisa) {
            # sobre el fondo de un círculo cuyo centro queda ARRIBA del texto
            $x = $cx + [math]::Sin($theta) * $radio
            $y = $cy - $radio + [math]::Cos($theta) * $radio
            $giro = -$theta * 180.0 / [math]::PI
        } else {
            # sobre la parte de arriba de un círculo cuyo centro queda ABAJO
            $x = $cx + [math]::Sin($theta) * $radio
            $y = $cy + $radio - [math]::Cos($theta) * $radio
            $giro = $theta * 180.0 / [math]::PI
        }
        $st = $g.Save()
        $g.TranslateTransform($x, $y)
        $g.RotateTransform($giro)
        $g.ScaleTransform($estrecho, 1.0)
        $m = $g.MeasureString([string]$ch, $f, 1000, $fmt)
        # (x, y) es el centro de la base de la letra
        $asc = $f.FontFamily.GetCellAscent($f.Style) * $tam / $f.FontFamily.GetEmHeight($f.Style)
        $g.DrawString([string]$ch, $f, $blanco, -$m.Width / 2.0, -$asc, $fmt)
        $g.Restore($st)
        $pos += $w
        $i++
    }
    $f.Dispose()
}

# UTEZ arriba, en arco hacia arriba (como ARKHAM); UNIVERSIDAD abajo, en sonrisa
Arco "UTEZ" 64 123 72 360 $false 0.76 3
Arco "UNIVERSIDAD" 34 124 168 330 $true 0.84 1.0
# a los lados del escudo, chiquito (donde decía EST. 1923)
Arco "EMILIANO" 15 46 104 2000 $false 0.86 0.6
Arco "ZAPATA" 15 215 104 2000 $false 0.86 0.6

$g.Dispose()
$bmp.Save($salida, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
"ok $salida"
