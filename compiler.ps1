#Requires -Version 5.1
<#
    Compile PcFacile.exe avec le compilateur C# fourni par Windows (aucun outil à installer).
    Le logo, l'icône, la police Montserrat, la liste des publicités, les leçons, le cours et les bibliothèques
    WebView2 et MailKit sont intégrés au programme : un seul fichier à copier.

    Usage : clic droit, « Exécuter avec PowerShell », ou
        powershell -ExecutionPolicy Bypass -File compiler.ps1
#>
$ErrorActionPreference = 'Stop'
$racine = $PSScriptRoot
$source = Join-Path $racine 'source'
$res    = Join-Path $source 'ressources'
$wv     = Join-Path $source 'webview2'   # moteur web intégré (paquet NuGet Microsoft.Web.WebView2, licence BSD)
$mail   = Join-Path $source 'mail'       # messagerie (paquets NuGet MailKit, MimeKit et leurs dépendances, licence MIT)
$sortie = Join-Path $racine 'PcFacile.exe'

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw 'Compilateur csc.exe introuvable (.NET Framework 4).' }

$wpf = Join-Path (Split-Path $csc) 'WPF'   # composant d'image de Windows (photos, HEIC)

if (-not (Test-Path (Join-Path $res 'icone.ico'))) {
    & (Join-Path $source 'creer-icone.ps1') -Dossier $res
}

# Clé du bouton « Être rappelé » : fichier local cle-aide.txt, jamais publié (voir .gitignore).
$cle = Join-Path $racine 'cle-aide.txt'
$ressourceCle = @()
if (Test-Path $cle) { $ressourceCle = @("/resource:$cle,cle-aide.txt") }
else { Write-Warning "cle-aide.txt absent : le bouton « Être rappelé » ne pourra pas envoyer de demande." }

# Les bibliothèques de messagerie tiennent dans une seule archive, ouverte en mémoire par le programme.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zipMail = Join-Path ([IO.Path]::GetTempPath()) ('pcfacile-mail-' + [Guid]::NewGuid().ToString('N') + '.zip')
[IO.Compression.ZipFile]::CreateFromDirectory($mail, $zipMail)

$fichiers = 'Marque.cs', 'Depart.cs', 'Dessin.cs', 'Reglages.cs', 'Actions.cs', 'Moteur.cs', 'MiseAJour.cs', 'MiseAJourProgramme.cs', 'Systeme.cs', 'Fichiers.cs', 'Pages.cs', 'Navigateur.cs', 'Question.cs', 'Accueil.cs', 'AccueilInternet.cs', 'AccueilFichiers.cs', 'Courrier.cs', 'AccueilCourrier.cs', 'Lecons.cs', 'AccueilLecons.cs', 'AccueilJeux.cs', 'BoutonAccueil.cs', 'FenetreReglages.cs', 'FenetreCompte.cs', 'Programme.cs' |
    ForEach-Object { Join-Path $source $_ }

# La signature d'avant ne vaut plus rien pour le programme qui va être compilé : resigner avec signer.ps1 avant de publier.
if (Test-Path "$sortie.sig") { Remove-Item "$sortie.sig" -Force }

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
    "/resource:$(Join-Path $wv 'LICENSE.txt'),webview2-LICENSE.txt" `
    "/resource:$zipMail,mail.zip" `
    "/resource:$(Join-Path $source 'lecons.json'),lecons.json" `
    "/resource:$(Join-Path $source 'scenes.txt'),scenes.txt" `
    "/resource:$(Join-Path $source 'cours\cours-clavier.pdf'),cours-clavier.pdf" `
    "/resource:$(Join-Path $source 'cours\aide-memoire-clavier.pdf'),aide-memoire-clavier.pdf" `
    "/resource:$(Join-Path $source 'cle-maj.xml'),cle-maj.xml" `
    "/reference:$(Join-Path $mail 'MailKit.dll')" "/reference:$(Join-Path $mail 'MimeKit.dll')" '/reference:System.Security.dll' `
    "/reference:$(Join-Path $wv 'Microsoft.Web.WebView2.Core.dll')" `
    "/reference:$(Join-Path $wv 'Microsoft.Web.WebView2.WinForms.dll')" `
    '/reference:System.dll' '/reference:System.Core.dll' '/reference:System.Drawing.dll' `
    '/reference:System.Windows.Forms.dll' '/reference:System.Runtime.dll' '/reference:System.IO.Compression.dll' '/reference:System.Web.Extensions.dll' '/reference:System.Threading.Tasks.dll' '/reference:System.Management.dll' '/reference:Microsoft.CSharp.dll' `
    "/reference:$(Join-Path $wpf 'PresentationCore.dll')" "/reference:$(Join-Path $wpf 'WindowsBase.dll')" '/reference:System.Xaml.dll' `
    @ressourceCle @fichiers
Remove-Item $zipMail -Force
if ($LASTEXITCODE -ne 0) { throw "Compilation de PcFacile.exe en échec (code $LASTEXITCODE)." }

$exe = Get-Item $sortie
"Compilé : $($exe.FullName) ($([Math]::Round($exe.Length / 1KB)) Ko)"
