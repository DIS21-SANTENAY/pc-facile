#Requires -Version 5.1
<#
    Compile PcFacile.exe avec le compilateur C# fourni par Windows (aucun outil à installer).
    Le logo, l'icône, la police Montserrat, la liste des publicités et les bibliothèques WebView2
    sont intégrés au programme : un seul fichier à copier.

    Usage : clic droit, « Exécuter avec PowerShell », ou
        powershell -ExecutionPolicy Bypass -File compiler.ps1
#>
$ErrorActionPreference = 'Stop'
$racine = $PSScriptRoot
$source = Join-Path $racine 'source'
$res    = Join-Path $source 'ressources'
$wv     = Join-Path $source 'webview2'   # moteur web intégré (paquet NuGet Microsoft.Web.WebView2, licence BSD)
$sortie = Join-Path $racine 'PcFacile.exe'

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw 'Compilateur csc.exe introuvable (.NET Framework 4).' }

if (-not (Test-Path (Join-Path $res 'icone.ico'))) {
    & (Join-Path $source 'creer-icone.ps1') -Dossier $res
}

# Clé du bouton « Être rappelé » : fichier local cle-aide.txt, jamais publié (voir .gitignore).
$cle = Join-Path $racine 'cle-aide.txt'
$ressourceCle = @()
if (Test-Path $cle) { $ressourceCle = @("/resource:$cle,cle-aide.txt") }
else { Write-Warning "cle-aide.txt absent : le bouton « Être rappelé » ne pourra pas envoyer de demande." }

$fichiers = 'Marque.cs', 'Dessin.cs', 'Reglages.cs', 'Actions.cs', 'Moteur.cs', 'MiseAJour.cs', 'Navigateur.cs', 'Accueil.cs', 'BoutonAccueil.cs', 'FenetreReglages.cs', 'Programme.cs' |
    ForEach-Object { Join-Path $source $_ }

& $csc '/nologo' '/target:winexe' '/platform:anycpu' '/optimize+' '/codepage:65001' '/warn:3' `
    "/out:$sortie" `
    "/win32icon:$(Join-Path $res 'icone.ico')" `
    "/win32manifest:$(Join-Path $source 'app.manifest')" `
    "/resource:$(Join-Path $res 'logo-rectangle.png'),logo-rectangle.png" `
    "/resource:$(Join-Path $res 'Montserrat-Regular.ttf'),Montserrat-Regular.ttf" `
    "/resource:$(Join-Path $res 'Montserrat-SemiBold.ttf'),Montserrat-SemiBold.ttf" `
    "/resource:$(Join-Path $source 'pubs.txt'),pubs.txt" `
    "/resource:$(Join-Path $source 'ublock\ublock.zip'),ublock.zip" `
    "/resource:$(Join-Path $wv 'Microsoft.Web.WebView2.Core.dll'),Microsoft.Web.WebView2.Core.dll" `
    "/resource:$(Join-Path $wv 'Microsoft.Web.WebView2.WinForms.dll'),Microsoft.Web.WebView2.WinForms.dll" `
    "/resource:$(Join-Path $wv 'WebView2Loader-x64.dll'),WebView2Loader-x64.dll" `
    "/resource:$(Join-Path $wv 'WebView2Loader-x86.dll'),WebView2Loader-x86.dll" `
    "/resource:$(Join-Path $wv 'WebView2Loader-arm64.dll'),WebView2Loader-arm64.dll" `
    "/reference:$(Join-Path $wv 'Microsoft.Web.WebView2.Core.dll')" `
    "/reference:$(Join-Path $wv 'Microsoft.Web.WebView2.WinForms.dll')" `
    '/reference:System.dll' '/reference:System.Core.dll' '/reference:System.Drawing.dll' `
    '/reference:System.Windows.Forms.dll' '/reference:System.Runtime.dll' '/reference:System.IO.Compression.dll' '/reference:System.Web.Extensions.dll' '/reference:System.Threading.Tasks.dll' '/reference:System.Management.dll' '/reference:Microsoft.CSharp.dll' `
    @ressourceCle @fichiers
if ($LASTEXITCODE -ne 0) { throw "Compilation de PcFacile.exe en échec (code $LASTEXITCODE)." }

$exe = Get-Item $sortie
"Compilé : $($exe.FullName) ($([Math]::Round($exe.Length / 1KB)) Ko)"
