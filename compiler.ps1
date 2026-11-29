#Requires -Version 5.1
<#
    Compile PcFacile.exe avec le compilateur C# fourni par Windows (aucun outil à installer).
    Le logo, l'icône et la police Montserrat sont intégrés au programme : un seul fichier à copier.

    Usage : clic droit, « Exécuter avec PowerShell », ou
        powershell -ExecutionPolicy Bypass -File compiler.ps1
#>
$ErrorActionPreference = 'Stop'
$racine = $PSScriptRoot
$source = Join-Path $racine 'source'
$res    = Join-Path $source 'ressources'
$sortie = Join-Path $racine 'PcFacile.exe'

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw 'Compilateur csc.exe introuvable (.NET Framework 4).' }

if (-not (Test-Path (Join-Path $res 'icone.ico'))) {
    & (Join-Path $source 'creer-icone.ps1') -Dossier $res
}

$fichiers = 'Marque.cs', 'Dessin.cs', 'Reglages.cs', 'Actions.cs', 'Accueil.cs', 'BoutonAccueil.cs', 'FenetreReglages.cs', 'Programme.cs' |
    ForEach-Object { Join-Path $source $_ }

& $csc '/nologo' '/target:winexe' '/platform:anycpu' '/optimize+' '/codepage:65001' '/warn:3' `
    "/out:$sortie" `
    "/win32icon:$(Join-Path $res 'icone.ico')" `
    "/win32manifest:$(Join-Path $source 'app.manifest')" `
    "/resource:$(Join-Path $res 'logo-rectangle.png'),logo-rectangle.png" `
    "/resource:$(Join-Path $res 'Montserrat-Regular.ttf'),Montserrat-Regular.ttf" `
    "/resource:$(Join-Path $res 'Montserrat-SemiBold.ttf'),Montserrat-SemiBold.ttf" `
    '/reference:System.dll' '/reference:System.Core.dll' '/reference:System.Drawing.dll' `
    '/reference:System.Windows.Forms.dll' '/reference:System.Management.dll' '/reference:Microsoft.CSharp.dll' `
    @fichiers
if ($LASTEXITCODE -ne 0) { throw "Compilation de PcFacile.exe en échec (code $LASTEXITCODE)." }

$exe = Get-Item $sortie
"Compilé : $($exe.FullName) ($([Math]::Round($exe.Length / 1KB)) Ko)"
