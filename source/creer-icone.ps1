#Requires -Version 5.1
<#
    Prépare les éléments graphiques à partir du logo DIS21 (ressources\logo-dis21-source.jpg) :
      ressources\logo-rond.png   le logo découpé en disque, fond transparent (bandeaux sombres)
      ressources\icone.ico       l'icône des programmes, de 16 à 256 pixels
    Appelé par compiler.ps1 quand l'un des deux manque.
#>
param([string]$Dossier = (Join-Path $PSScriptRoot 'ressources'))

Add-Type -AssemblyName System.Drawing
$source = [System.Drawing.Image]::FromFile((Join-Path $Dossier 'logo-dis21-source.jpg'))

# Le logo est un disque bleu cerclé de blanc sur un carré bleu : on ne garde que le disque.
function New-Disque([int]$taille) {
    $image = New-Object System.Drawing.Bitmap($taille, $taille, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($image)
    $g.SmoothingMode = 'AntiAlias'
    $g.InterpolationMode = 'HighQualityBicubic'
    $g.PixelOffsetMode = 'HighQuality'
    $g.Clear([System.Drawing.Color]::Transparent)
    $forme = New-Object System.Drawing.Drawing2D.GraphicsPath
    $forme.AddEllipse(0.5, 0.5, $taille - 1, $taille - 1)
    $g.SetClip($forme)
    # Léger zoom pour que le cercle blanc du logo touche le bord de l'icône.
    $marge = $taille * 0.012
    $g.DrawImage($source, [single](-$marge), [single](-$marge), [single]($taille + 2 * $marge), [single]($taille + 2 * $marge))
    $g.Dispose(); $forme.Dispose()
    return $image
}

$rond = New-Disque 320
$rond.Save((Join-Path $Dossier 'logo-rond.png'), [System.Drawing.Imaging.ImageFormat]::Png)
$rond.Dispose()

# Une image d'icône : PNG pour 256 pixels, bitmap 32 bits (plus masque vide) pour les autres.
function Get-Donnees([System.Drawing.Bitmap]$image) {
    $taille = $image.Width
    $flux = New-Object System.IO.MemoryStream
    if ($taille -ge 256) {
        $image.Save($flux, [System.Drawing.Imaging.ImageFormat]::Png)
        return ,$flux.ToArray()
    }
    $w = New-Object System.IO.BinaryWriter($flux)
    $w.Write([int]40); $w.Write([int]$taille); $w.Write([int]($taille * 2))
    $w.Write([int16]1); $w.Write([int16]32); $w.Write([int]0)
    $w.Write([int]0); $w.Write([int]0); $w.Write([int]0); $w.Write([int]0); $w.Write([int]0)
    for ($y = $taille - 1; $y -ge 0; $y--) {
        for ($x = 0; $x -lt $taille; $x++) {
            $c = $image.GetPixel($x, $y)
            $w.Write([byte]$c.B); $w.Write([byte]$c.G); $w.Write([byte]$c.R); $w.Write([byte]$c.A)
        }
    }
    $ligneMasque = [int]([Math]::Ceiling($taille / 32.0) * 4)
    $w.Write((New-Object byte[] ($ligneMasque * $taille)))
    $w.Flush()
    return ,$flux.ToArray()
}

$tailles = 16, 20, 24, 32, 40, 48, 64, 256
$blocs = foreach ($t in $tailles) { $img = New-Disque $t; ,(Get-Donnees $img); $img.Dispose() }

$fichier = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter($fichier)
$w.Write([int16]0); $w.Write([int16]1); $w.Write([int16]$tailles.Count)
$position = 6 + 16 * $tailles.Count
for ($i = 0; $i -lt $tailles.Count; $i++) {
    $t = $tailles[$i]
    $w.Write([byte]($t % 256)); $w.Write([byte]($t % 256)); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([int16]1); $w.Write([int16]32)
    $w.Write([int]$blocs[$i].Length); $w.Write([int]$position)
    $position += $blocs[$i].Length
}
foreach ($bloc in $blocs) { $w.Write($bloc) }
$w.Flush()
[System.IO.File]::WriteAllBytes((Join-Path $Dossier 'icone.ico'), $fichier.ToArray())
$source.Dispose()
"Logo rond et icône enregistrés dans $Dossier"
