# PC Facile

Un écran d'accueil simple, par DIS21, pour les personnes qui ont du mal avec l'ordinateur.

PC Facile s'ouvre en plein écran au démarrage de Windows. Il affiche quelques grands boutons
(Internet, mes mails, mes photos...) choisis par le technicien, l'heure et la date, et trois boutons
toujours présents : **Appeler DIS21**, **J'ai un doute** et **Éteindre**.

![Écran d'accueil](captures/accueil.png)

Plaquette de présentation pour les clients : [plaquette/PC-Facile-DIS21.pdf](plaquette/PC-Facile-DIS21.pdf).

## Principes

- Un seul clic partout, pas de double-clic, pas de clic droit, pas de menu caché.
- Gros texte (trois tailles au choix), contraste franc, phrases courtes, sans jargon.
- Un double-clic par erreur n'ouvre pas deux fois le même programme.
- Quand une autre fenêtre passe devant (Internet, les mails...), un petit bouton **Accueil** reste
  visible en haut de l'écran : un clic ramène l'écran d'accueil.
- Alt+F4 ne ferme pas l'accueil : la personne ne peut pas le perdre.
- Aucun réglage n'est accessible au client.
- Un seul fichier `PcFacile.exe` (11 Mo), sans rien à installer ni droits d'administrateur.
  Il demande le .NET Framework 4.8, présent sur tous les Windows 10 et 11.

![Bouton Accueil](captures/bouton-accueil.png)

## Les pages

**Internet** : un navigateur intégré à PC Facile, avec le moteur d'Edge (WebView2, présent sur
Windows 10 et 11). Les boutons de l'accueil qui mènent à une adresse web (Internet, la météo, les
actualités, un webmail...) s'ouvrent dedans, sans onglets ni menus. En haut : **Accueil**,
**Page précédente**, une grande zone **Chercher sur Internet** (un mot cherche dans Google, une adresse
comme `meteofrance.com` ouvre le site) et **J'ai un doute**. Dessous, **le nom du site visité**, pour
repérer un faux site, et les boutons **Agrandir**, **Réduire** (taille des pages, gardée d'une fois sur
l'autre) et **Imprimer**.

![Internet dans PC Facile](captures/internet-meteo.png)

Les protections du navigateur :

- **Publicités bloquées par uBlock Origin Lite**, chargé dans le navigateur intégré : filtres uBlock,
  EasyList, EasyPrivacy, liste de Peter Lowe, listes anti-malware uBlock Badware et URLhaus, et la
  Liste FR (activée d'elle-même, le navigateur étant en français). En plus : la liste de PC Facile
  (`source/pubs.txt`), les emplacements publicitaires masqués et la protection renforcée d'Edge
  contre le pistage.
- **uBlock se met à jour tout seul** (ses listes sont rangées dans l'extension) : une fois par semaine,
  PC Facile lit les versions publiées sur `github.com/uBlockOrigin/uBOL-home`, prend la plus récente
  publiée depuis au moins 7 jours, vérifie son empreinte SHA-256 et qu'il s'agit bien d'uBlock
  Origin Lite, puis l'installe pour le démarrage suivant. Au moindre doute, la version en service
  reste. Journal : `%LOCALAPPDATA%\DIS21\PC Facile\ublock\journal.txt`.
- **Bandeaux de cookies refusés automatiquement** : PC Facile clique lui-même sur « Tout refuser » ou
  « Continuer sans accepter » (Google, Didomi, OneTrust, Sourcepoint, Axeptio, tarteaucitron...).
  Rien n'est jamais accepté à la place de la personne.
- **Pas de fenêtre surgissante** : un lien qui veut ouvrir une fenêtre s'ouvre à la place de la page.
- **Notifications, localisation et presse-papiers refusés** ; caméra et micro réservés aux sites de visio
  (WhatsApp Web, Jitsi, Google Meet, Teams, Zoom, Whereby).
- **Programmes téléchargés bloqués** (`.exe`, `.msi`, scripts, `.iso`...) avec un message calme ;
  les autres fichiers vont dans Téléchargements.
- **Liens qui veulent lancer un programme du poste** (`ms-settings:`, `search-ms:`...) bloqués.
- **Messages en rafale coupés** : au troisième message d'une page en trente secondes, PC Facile
  conseille « J'ai un doute ».
- **La barre de PC Facile reste toujours visible** : une fausse alerte en plein écran ne peut pas la cacher.
- Pas de clic droit, pas d'outils de développement, filtre SmartScreen actif. Les mots de passe peuvent
  être retenus (connexion au webmail).

![Protections vérifiées sur une page d'essai](captures/internet-protections.png)

Si le moteur d'Edge manque ou ne démarre pas, PC Facile ouvre simplement le navigateur habituel.
Pour forcer le navigateur habituel sur un bouton, écrire sa cible `externe:https://...`.

**Appeler DIS21** : le numéro en très grand, le numéro d'urgence, le bouton « Être rappelé » et le nom
de l'ordinateur à donner au technicien. Si ISL AlwaysOn est installé (c'est le cas des postes préparés
par PreparationPoste), la page l'indique. Un bouton « Ouvrir l'aide » peut lancer un outil
d'aide à distance choisi dans les réglages.

![Appeler DIS21](captures/appeler-dis21.png)

**Être rappelé** : la personne laisse son numéro (prérempli s'il est connu) et, si elle veut, quelques
mots. La demande part comme celle de l'outil Assistance DIS21 : dans KLARIO (Support et secrétariat),
avec les références du poste, et par courriel au technicien si KLARIO ne répond pas.

![Être rappelé](captures/etre-rappele.png)

**J'ai un doute** : pour un message bizarre, une fausse alerte « votre ordinateur est bloqué » ou une
demande de paiement. La page rassure, rappelle trois règles simples, et propose deux gestes :
**Fermer la page inquiétante** (ferme les navigateurs, ce qui fait disparaître une fausse alerte en
plein écran) et **Prévenir DIS21** (demande de rappel marquée « j'ai eu un doute »).

![J'ai un doute](captures/doute.png)

**Éteindre** : une seule question, deux grands boutons.

![Éteindre](captures/eteindre.png)

## Pour le technicien

### Installer sur un poste

1. Copier `PcFacile.exe` sur le poste (depuis la clé d'atelier par exemple) et le lancer.
2. Ouvrir les réglages : **appui long (3 secondes) sur le logo DIS21**, ou **Ctrl+Maj+F12**.
   Code par défaut : `2121` (à changer dans les réglages).
3. Régler le prénom, les boutons, la taille du texte, puis **Installer sur ce poste** : le programme est
   copié dans `%LOCALAPPDATA%\Programs\DIS21\PC Facile`, démarre avec Windows et un raccourci
   « PC Facile » est posé sur le bureau.

**Quitter PC Facile** (dans les réglages) rend le bureau Windows habituel.

![Réglages](captures/reglages.png)

### Les boutons de l'accueil

Chaque bouton a un libellé, une icône et une cible :

| Cible | Ce qui s'ouvre |
| --- | --- |
| `https://...` | la page dans le navigateur intégré de PC Facile |
| `externe:https://...` | la page dans le navigateur habituel du poste |
| `dossier:Images`, `dossier:Documents`, `dossier:Musique`, `dossier:Videos`, `dossier:Bureau`, `dossier:Telechargements` | le dossier de la personne |
| `dossier:D:\Photos` | un dossier précis |
| `mail:auto` | Thunderbird, sinon Outlook, sinon le courrier de Windows |
| `whatsapp:` | WhatsApp (bouton coché d'office s'il est installé) |
| chemin d'un `.exe` ou d'un `.lnk` | ce programme |

Au premier lancement, les boutons sont choisis d'après ce qui est installé : Internet, mes mails,
mes photos, mes documents, la météo, et ma famille si WhatsApp est présent.

### Fichier de réglages

Les réglages sont dans `%APPDATA%\DIS21\PC Facile\reglages.txt`, un fichier texte modifiable à la main :

    prenom=Marie
    client=Marie Exemple
    telephone=06 12 34 56 78
    taille=1
    bouton_accueil=oui
    aide_distance=
    code=
    zoom_internet=125
    bloqueur_pub=oui
    refus_cookies=oui
    tuile=oui|Internet|internet|https://www.google.fr
    tuile=oui|Mes mails|mail|mail:auto

Pour préparer plusieurs postes de la même façon, poser un `reglages.txt` à côté de `PcFacile.exe` :
il sert de modèle au premier lancement.

Pour bloquer d'autres domaines sur un poste, ajouter un fichier `bloquer.txt` dans le même dossier
(un domaine par ligne, les sous-domaines sont bloqués aussi). Le navigateur garde ses données
(connexions, mots de passe) dans `%LOCALAPPDATA%\DIS21\PC Facile\navigateur`.

### Essayer sans rien toucher

    PcFacile.exe --demo                 démonstration : réglages fictifs (Marie), rien n'est ouvert,
                                        fermé, envoyé ni enregistré ; Alt+F4 ferme le programme
    PcFacile.exe --captures DOSSIER     enregistre une image de chaque écran dans DOSSIER
    PcFacile.exe --demo --ouvrir URL    ouvre directement cette page dans Internet
    PcFacile.exe --demo --ouvrir pcfacile:ublock    ouvre les réglages d'uBlock
    PcFacile.exe --demo --maj-ublock    vérifie tout de suite la mise à jour d'uBlock
    PcFacile.exe --demo --sans-ublock   navigateur sans uBlock (pour comparer)

En démonstration, le navigateur fonctionne pour de vrai (pages, protections), mais ses données vont
dans `%TEMP%\PcFacile-demo` et aucun fichier n'est téléchargé.

## Compiler

    powershell -ExecutionPolicy Bypass -File compiler.ps1

Le script utilise le compilateur C# fourni par Windows (`csc.exe` du .NET Framework 4) : aucun outil à
installer. Le code est en C# 5 (pas de `$""`, `?.`, `nameof`). Le logo, l'icône, la police Montserrat,
la liste des publicités, les bibliothèques WebView2 et uBlock Origin Lite sont intégrés au programme ;
au premier lancement, PcFacile.exe dépose les bibliothèques dans
`%LOCALAPPDATA%\DIS21\PC Facile\webview2\<version>` et uBlock dans `...\ublock\<version>`.

**La clé du bouton « Être rappelé » n'est pas dans le dépôt** (il est public). Elle est lue à la
compilation dans le fichier `cle-aide.txt`, à côté de `compiler.ps1`, exclu de Git. Sans ce fichier,
le programme compile, mais le bouton ne peut pas envoyer de demande et renvoie vers le téléphone.
KLARIO et le relais de dis21.fr n'en connaissent que l'empreinte SHA-256.

| Fichier | Rôle |
| --- | --- |
| `source/Programme.cs` | point d'entrée, une seule copie à la fois, mode démonstration, captures |
| `source/Accueil.cs` | l'écran d'accueil et ses pages, tout dessiné à la main |
| `source/Navigateur.cs` | le navigateur intégré et ses protections (publicités, cookies, fenêtres, téléchargements...) |
| `source/Moteur.cs` | dépose et charge les bibliothèques WebView2 et uBlock, choisit la version d'uBlock en service |
| `source/MiseAJour.cs` | mise à jour automatique d'uBlock Origin Lite |
| `source/ublock/` | uBlock Origin Lite tel que publié (`ublock.zip`), sa licence GPL 3 et la façon de le mettre à jour |
| `source/pubs.txt` | les domaines publicitaires bloqués |
| `source/webview2/` | bibliothèques WebView2 1.0.4314.35 (paquet NuGet Microsoft.Web.WebView2, licence BSD dans `LICENSE.txt`) |
| `source/BoutonAccueil.cs` | le petit bouton « Accueil » toujours visible |
| `source/FenetreReglages.cs` | les réglages du technicien, la fenêtre du code |
| `source/Reglages.cs` | lecture et écriture de `reglages.txt`, boutons proposés d'office |
| `source/Actions.cs` | ouvrir, fermer les navigateurs, éteindre, démarrage avec Windows, installation, demande de rappel |
| `source/Dessin.cs` | les icônes, dessinées au trait |
| `source/Marque.cs` | coordonnées et charte de DIS21 (couleurs, police, logo) |
| `source/ressources/` | logo, icône, police Montserrat |
| `plaquette/` | plaquette commerciale de 4 pages (`PC-Facile-DIS21.pdf`) et sa source HTML |

## Licences

uBlock Origin Lite est un programme distinct, livré avec PC Facile sans modification, sous licence
GNU GPL version 3 (`source/ublock/LICENSE.txt`, et dans l'archive elle-même). Son code source :
https://github.com/uBlockOrigin/uBOL-home et https://github.com/gorhill/uBlock.
Les bibliothèques WebView2 sont distribuées par Microsoft sous licence BSD (`source/webview2/LICENSE.txt`).

## Pistes pour la suite

- Une page « Mes photos » intégrée, en grandes vignettes, sans passer par l'Explorateur.
- Des favoris en grandes tuiles sur la page Internet.
- Les messages d'un site (alerte, confirmation) dans une fenêtre aux couleurs de PC Facile.
- Lecture à voix haute des boutons (synthèse vocale de Windows).
- Contacts en photos pour appeler la famille en visio.
- Masquer le bouton « Accueil » pendant une vidéo en plein écran.

---

DIS21, l'expert informatique proche de vous. Maison-Atelier, 38 Petite Rue, 21590 Santenay.
03 80 26 70 21, www.dis21.fr
