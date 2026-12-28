#Requires -Version 5.1
<#
    Signe PcFacile.exe pour la mise à jour automatique, juste avant de publier une version.
    Écrit PcFacile.exe.sig, à joindre à la Release avec PcFacile.exe. Sans ce fichier, aucun poste ne se met à jour.

    La clé privée reste hors du dépôt, sur le poste de DIS21 :
        ..\pc-facile-signature\cle-privee.xml
    Elle ne doit être ni publiée, ni envoyée, ni posée sur un partage. Perdue, il faudrait repasser sur chaque poste
    pour installer un programme avec une nouvelle clé : en garder une copie à l'abri.

    Usage :  powershell -ExecutionPolicy Bypass -File signer.ps1
             powershell -ExecutionPolicy Bypass -File signer.ps1 -CreerCle      (une seule fois)
             powershell -ExecutionPolicy Bypass -File signer.ps1 -ProtegerCle   (chiffre la clé par une phrase secrète,
                                                                                 demandée ensuite à chaque signature)
#>
param([switch]$CreerCle, [switch]$ProtegerCle, [string]$Programme, [string]$Cle, [string]$ClePublique)
$ErrorActionPreference = 'Stop'
if (-not $Programme)   { $Programme   = Join-Path $PSScriptRoot 'PcFacile.exe' }
if (-not $Cle)         { $Cle         = Join-Path (Split-Path $PSScriptRoot) 'pc-facile-signature\cle-privee.xml' }
if (-not $ClePublique) { $ClePublique = Join-Path $PSScriptRoot 'source\cle-maj.xml' }

# Clé chiffrée : deux lignes en base 64, le sel puis la clé (AES-256, clé tirée de la phrase par PBKDF2-SHA256).
function Convertir([byte[]]$octets, [Security.SecureString]$phrase, [byte[]]$sel, [bool]$chiffrer) {
    $derive = New-Object Security.Cryptography.Rfc2898DeriveBytes (New-Object Net.NetworkCredential '', $phrase).Password, $sel, 600000, ([Security.Cryptography.HashAlgorithmName]::SHA256)
    $aes = [Security.Cryptography.Aes]::Create()
    $aes.Key = $derive.GetBytes(32); $aes.IV = $derive.GetBytes(16)
    $t = if ($chiffrer) { $aes.CreateEncryptor() } else { $aes.CreateDecryptor() }
    try { , $t.TransformFinalBlock($octets, 0, $octets.Length) } finally { $aes.Dispose(); $derive.Dispose() }
}
function Lire-Cle([string]$fichier) {
    $contenu = [IO.File]::ReadAllText($fichier).Trim()
    if ($contenu.StartsWith('<RSAKeyValue>')) { return $contenu }   # clé pas encore chiffrée
    $lignes = $contenu -split '\s+'
    $phrase = Read-Host 'Phrase secrète de la clé' -AsSecureString
    $xml = ''
    try { $xml = [Text.Encoding]::UTF8.GetString((Convertir ([Convert]::FromBase64String($lignes[1])) $phrase ([Convert]::FromBase64String($lignes[0])) $false)) } catch { }
    if (-not $xml.StartsWith('<RSAKeyValue>')) { throw 'Phrase secrète inexacte.' }
    $xml
}

if ($ProtegerCle) {
    $xml = [IO.File]::ReadAllText($Cle).Trim()
    if (-not $xml.StartsWith('<RSAKeyValue>')) { throw 'Cette clé est déjà chiffrée.' }
    $phrase = Read-Host 'Phrase secrète à choisir (12 caractères au moins)' -AsSecureString
    $encore = Read-Host 'La même, une seconde fois' -AsSecureString
    $a = (New-Object Net.NetworkCredential '', $phrase).Password
    if ($a.Length -lt 12 -or $a -cne (New-Object Net.NetworkCredential '', $encore).Password) { throw 'Phrases différentes ou trop courtes : rien n''a changé.' }
    $sel = New-Object byte[] 16
    $hasard = [Security.Cryptography.RandomNumberGenerator]::Create(); $hasard.GetBytes($sel); $hasard.Dispose()
    $secret = Convertir ([Text.Encoding]::UTF8.GetBytes($xml)) $phrase $sel $true
    if ([Text.Encoding]::UTF8.GetString((Convertir $secret $phrase $sel $false)) -cne $xml) { throw 'Relecture inexacte : rien n''a changé.' }
    [IO.File]::WriteAllText("$Cle.nouvelle", [Convert]::ToBase64String($sel) + "`n" + [Convert]::ToBase64String($secret) + "`n")
    Move-Item "$Cle.nouvelle" $Cle -Force
    "Clé chiffrée : $Cle"
    'Notez la phrase ailleurs que sur ce poste : oubliée, la clé est perdue. Remplacez aussi les copies faites avant.'
    return
}

if ($CreerCle) {
    if ((Test-Path $Cle) -or (Test-Path $ClePublique)) { throw 'Une clé existe déjà : la remplacer couperait la mise à jour de tous les postes installés.' }
    $dossier = Split-Path $Cle
    New-Item -ItemType Directory -Force $dossier | Out-Null
    [IO.File]::WriteAllText((Join-Path $dossier '.gitignore'), "*`n")   # jamais dans un dépôt Git, même celui d'un dossier parent
    # Seule la personne qui a créé la clé peut la lire.
    & icacls.exe $dossier /inheritance:r /grant:r "$($env:USERDOMAIN)\$($env:USERNAME):(OI)(CI)F" | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Droits du dossier de la clé non réglés.' }
    $rsa = New-Object Security.Cryptography.RSACryptoServiceProvider 3072
    $rsa.PersistKeyInCsp = $false
    [IO.File]::WriteAllText($Cle, $rsa.ToXmlString($true))
    [IO.File]::WriteAllText($ClePublique, $rsa.ToXmlString($false))
    $rsa.Dispose()
    "Clé privée : $Cle (à garder pour vous, avec une copie à l'abri)"
    "Clé publique : $ClePublique (intégrée au programme à la compilation)"
    return
}

if (-not (Test-Path $Cle)) { throw "Clé privée introuvable : $Cle" }
$octets = [IO.File]::ReadAllBytes($Programme)

# Le programme contient-il bien la clé publique du dépôt ? Sinon il ne saurait plus jamais se mettre à jour.
$assemblage = [Reflection.Assembly]::Load($octets)
$flux = $assemblage.GetManifestResourceStream('cle-maj.xml')
if (-not $flux) { throw 'Ce programme ne contient pas de clé publique : recompiler avec compiler.ps1.' }
$integree = (New-Object IO.StreamReader $flux).ReadToEnd().Trim()
if ($integree -ne [IO.File]::ReadAllText($ClePublique).Trim()) { throw "Ce programme contient une autre clé publique que $ClePublique : recompiler avec compiler.ps1." }
# Sans cle-aide.txt, « Me faire rappeler » serait en panne chez tous les clients. Pas exigé avec -Programme (versions d'essai).
if (-not $PSBoundParameters.ContainsKey('Programme') -and $assemblage.GetManifestResourceNames() -notcontains 'cle-aide.txt') {
    throw 'Ce programme a été compilé sans cle-aide.txt : « Me faire rappeler » ne marcherait plus. Remettre le fichier et recompiler.'
}

$v = [Diagnostics.FileVersionInfo]::GetVersionInfo($Programme)
$version = "$($v.FileMajorPart).$($v.FileMinorPart).$($v.FileBuildPart)"
$sha = [Security.Cryptography.SHA256]::Create()
$empreinte = -join ($sha.ComputeHash($octets) | ForEach-Object { $_.ToString('x2') })
$message = [Text.Encoding]::UTF8.GetBytes("PC Facile`n$version`n$empreinte")

$prive = New-Object Security.Cryptography.RSACryptoServiceProvider
$prive.PersistKeyInCsp = $false
$prive.FromXmlString((Lire-Cle $Cle))
$signature = $prive.SignData($message, [Security.Cryptography.HashAlgorithmName]::SHA256, [Security.Cryptography.RSASignaturePadding]::Pkcs1)
$prive.Dispose()

$public = New-Object Security.Cryptography.RSACryptoServiceProvider
$public.PersistKeyInCsp = $false
$public.FromXmlString($integree)
if (-not $public.VerifyData($message, $signature, [Security.Cryptography.HashAlgorithmName]::SHA256, [Security.Cryptography.RSASignaturePadding]::Pkcs1)) {
    throw 'La clé privée ne correspond pas à la clé publique du programme.'
}
$public.Dispose()

[IO.File]::WriteAllText("$Programme.sig", "version=$version`nsha256=$empreinte`nsignature=$([Convert]::ToBase64String($signature))`n")
"Signé : version $version, $Programme.sig"
"À publier ensemble, sous l'étiquette v$version."
