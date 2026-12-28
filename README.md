# PC Facile

Un écran d'accueil simple, par DIS21, pour les personnes qui ont du mal avec l'ordinateur.

PC Facile s'ouvre en plein écran au démarrage de Windows. Il affiche quelques grands boutons
(Internet, mes mails, mes photos, mes papiers...) choisis par le technicien, l'heure et la date, et
trois boutons toujours présents : **Appeler DIS21**, **J'ai un doute** et **Éteindre**. On y lit et on y
écrit ses mails, on y garde son carnet d'adresses, et on y apprend Windows par petites leçons.

![Écran d'accueil](captures/accueil.png)

Plaquette de présentation pour les clients : [plaquette/PC-Facile-DIS21.pdf](plaquette/PC-Facile-DIS21.pdf).

## Principes

- Un seul clic partout, pas de double-clic, pas de clic droit, pas de menu caché (sauf dans les leçons,
  pour les apprendre).
- Rien ne se perd : un mail commencé, une page ouverte, une leçon entamée se retrouvent plus tard.
- Les pannes sont expliquées sans jargon, avec quoi faire, et jamais comme une faute de la personne.
- Gros texte (trois tailles au choix), contraste franc, phrases courtes, sans jargon.
- Un double-clic par erreur n'ouvre pas deux fois le même programme.
- Quand une autre fenêtre passe devant (Internet, les mails...), un petit bouton **Accueil** reste
  visible en haut de l'écran : un clic ramène l'écran d'accueil.
- Alt+F4 ne ferme pas l'accueil : la personne ne peut pas le perdre.
- Aucun réglage n'est accessible au client.
- Un seul fichier `PcFacile.exe` (15 Mo), sans rien à installer ni droits d'administrateur.
  Il demande le .NET Framework 4.8, présent sur tous les Windows 10 et 11.

![Bouton Accueil](captures/bouton-accueil.png)

## Les pages

**Internet** : un navigateur intégré à PC Facile, avec le moteur d'Edge (WebView2, présent sur
Windows 10 et 11), sans onglets ni menus. Il s'ouvre sur « Que cherchez-vous ? » et **Mes pages**, les
sites gardés en grandes tuiles. En haut : **Accueil**, **Page précédente**, une case pour chercher (un mot
cherche dans Google, une adresse comme `meteofrance.com` ouvre le site) et **J'ai un doute**. Dessous,
**le nom du site visité**, pour repérer un faux site, puis **Garder cette page**, **Mes pages**,
**Plus gros**, **Plus petit** et **Imprimer**. La page ouverte est retrouvée après un passage par l'accueil.

![Internet dans PC Facile](captures/internet-meteo.png)

**Mes mails** : lire, répondre, faire suivre, joindre une photo ou un papier, jeter, sans autre logiciel.
Le nombre de nouveaux mails s'affiche sur le bouton de l'accueil. Le mail commencé est gardé tout seul.
Les papiers joints s'ouvrent dans PC Facile.

![Mes mails](captures/mes-mails.png)
![Lire un mail](captures/lire-un-mail.png)
![Écrire un mail](captures/ecrire-un-mail.png)

Les protections des mails :

- l'adresse de l'expéditeur est toujours affichée, à côté de son nom ;
- les scripts, cadres et formulaires sont retirés et interdits ;
- les images venues d'Internet, qui préviennent l'expéditeur que le mail est lu, ne se chargent que sur
  demande (**Voir les images**) ;
- un lien demande toujours confirmation, avec le vrai nom du site en grand ;
- les fichiers joints dangereux (`.exe`, scripts, documents à macros...) ne s'ouvrent pas ;
- **J'ai un doute** propose d'écarter le mail vers les indésirables.

![Un lien dans un mail](captures/lien-dans-un-mail.png)

**Mon carnet** : les personnes, leur adresse et leur téléphone en grand. Pour écrire, il suffit de taper
un prénom ou de choisir dans le carnet. Après une réponse à quelqu'un d'inconnu, PC Facile propose de
garder son adresse.

![Mon carnet](captures/mon-carnet.png)

**Mes photos** et **Mes papiers** : les plus récents d'abord, en grand, sans passer par l'Explorateur de
Windows. Un papier (PDF, texte, image) se lit et s'imprime dans PC Facile.

**Apprendre** : trente-six leçons de quelques minutes, rangées en six thèmes, et neuf jeux.

- Premiers pas : la souris, le clavier, les fenêtres, le bureau, les mots de l'ordinateur, mieux voir et
  mieux entendre, quand ça coince
- Papiers et photos : les dossiers, écrire une lettre, les photos, la clé USB, imprimer, retrouver un papier
- Internet : s'y repérer, bien chercher, onglets et favoris, télécharger, remplir un formulaire, les vidéos
- Les mails : lire, écrire et répondre, joindre une photo, trier
- En sécurité : les arnaques, les mots de passe, les faux mails, les fausses alertes, les textos et appels
  pièges, les mises à jour et la sauvegarde
- Tous les jours : les achats, les démarches, la banque, la santé, l'appel avec l'image, préparer un trajet,
  l'intelligence artificielle

Des explications courtes avec un dessin, des écrans dessinés où l'on cherche le bon endroit, des questions
toujours expliquées, et des gestes **dans le vrai Windows**, accompagnés d'un petit panneau qui devient vert
quand c'est réussi. Chaque nouvelle leçon contient des jeux : retrouver des paires, trier, remettre dans
l'ordre, deviner un mot. **Les jeux** reprennent tout cela pour le plaisir, avec des ballons à éclater, des
puzzles et la chasse aux lettres du clavier. On s'arrête et on reprend quand on veut : ni chronomètre, ni
note, ni point perdu.

**Le cours à lire** : « Le clavier, pas à pas », un livret PDF de 32 pages avec des exercices et leurs réponses. Il se
lit dans PC Facile et s'imprime en entier, ou seulement son aide-mémoire d'une page à garder près de l'ordinateur.

![Apprendre](captures/apprendre.png)
![Le cours à lire](captures/cours-clavier.png)
![Les jeux](captures/apprendre-les-jeux.png)
![Où est-ce ?](captures/jeu-ou-est-ce.png)
![Trier les messages](captures/jeu-trier.png)
![Un exercice](captures/lecon-geste.png)
![Une question](captures/lecon-quiz-reussi.png)
![Le panneau dans Windows](captures/guide-windows.png)

La leçon des dossiers travaille dans « Mon cahier d'essai », un dossier créé dans Documents avec deux
feuilles d'exemple. Le panneau regarde seulement si le geste est fait ; il ne lit pas ce qui est écrit et ne
touche à aucun autre fichier. Si le Bloc-notes manque sur le poste, l'étape se passe d'un clic.

**Aller sur Windows** : un petit bouton discret, à côté de l'heure. PC Facile se met de côté sans se
fermer, et le bouton bleu **Accueil**, en haut de l'écran, ramène ici.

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

![Un site qui veut faire peur : PC Facile dit d'où vient le message](captures/message-d-un-site.png)

Si le moteur d'Edge manque ou ne démarre pas, PC Facile ouvre simplement le navigateur habituel.
Pour forcer le navigateur habituel sur un bouton, écrire sa cible `externe:https://...`.

**Appeler DIS21** : le numéro en très grand, le numéro d'urgence, le bouton **Me faire rappeler** et le nom
de l'ordinateur à donner au technicien. Si ISL AlwaysOn est installé (c'est le cas des postes préparés
par PreparationPoste), la page l'indique. Un bouton **Montrer mon écran** peut lancer un outil
d'aide à distance choisi dans les réglages.

![Appeler DIS21](captures/appeler-dis21.png)

**Me faire rappeler** : la personne laisse son numéro (prérempli s'il est connu) et, si elle veut, quelques
mots. La demande part comme celle de l'outil Assistance DIS21 : dans KLARIO (Support et secrétariat),
avec les références du poste, et par courriel au technicien si KLARIO ne répond pas.

![Être rappelé](captures/etre-rappele.png)

**J'ai un doute** : pour un message bizarre, une fausse alerte « votre ordinateur est bloqué » ou une
demande de paiement. La page rassure, rappelle trois règles simples, et propose deux gestes :
**Fermer les pages d'Internet** (ferme les navigateurs, ce qui fait disparaître une fausse alerte en
plein écran) et **Demander à DIS21** (demande de rappel marquée « j'ai eu un doute »).

![J'ai un doute](captures/doute.png)

**Éteindre** : une seule question, deux grands boutons.

![Éteindre](captures/eteindre.png)

**Une panne** : Internet coupé, site absent, certificat invalide, chaque cas a sa page, avec les gestes à
faire dans l'ordre. PC Facile surveille le retour de la connexion et prévient.

## Pour le technicien

### Installer sur un poste

1. Copier `PcFacile.exe` sur le poste (depuis la clé d'atelier par exemple) et le lancer.
2. Ouvrir les réglages : **appui long (3 secondes) sur le logo DIS21**, ou **Ctrl+Maj+F12**.
   Code par défaut : `2121` (à changer dans les réglages).
3. Régler le prénom, les boutons, la taille du texte, puis **Installer sur ce poste** : le programme est
   copié dans `%LOCALAPPDATA%\Programs\DIS21\PC Facile`, démarre avec Windows et un raccourci
   « PC Facile » est posé sur le bureau.

**Quitter PC Facile** (dans les réglages) rend le bureau Windows habituel.

Pour installer une version à la main sur un poste qui a déjà PC Facile : **Quitter PC Facile** d'abord
(sinon c'est l'ancien, encore ouvert, qui revient devant), lancer le nouveau, puis **Installer sur ce poste**.
Les réglages, le carnet et le compte de messagerie sont gardés.

### Le démarrage avec Windows

PC Facile est lancé dès l'ouverture de session par une tâche du Planificateur (« PC Facile » suivi du numéro du compte
Windows ; le nom de la personne est dans la description). Windows 11 fait attendre les programmes de démarrage ordinaires jusqu'à ce que le poste soit calme, plus d'une minute sur un
PC lent. L'entrée habituelle du registre (clé `Run`) reste en secours : si PC Facile est déjà ouvert, elle ne fait rien.

- La case **Démarrer PC Facile avec Windows**, dans les réglages, pose ou retire les deux.
- Le couper dans Windows (Paramètres, Applications, Démarrage) marche aussi : PC Facile ne s'ouvre plus et retire sa tâche.
  Si le programme installé est resté en 3.1, il s'ouvre encore une fois avant d'en tenir compte.
- Aucun droit d'administrateur n'est nécessaire. Si le poste refuse la tâche, c'est noté dans `journal.txt` et PC Facile
  démarre avec les autres programmes, comme avant.
- Un poste installé avec une version plus ancienne reçoit la tâche tout seul, deux minutes après l'ouverture de la nouvelle
  version, sauf si le démarrage automatique est coupé dans PC Facile ou dans Windows. Le gain se voit à l'allumage suivant.
- Sur un disque lent, « Bonjour, PC Facile arrive » s'affiche en attendant l'accueil.
- `journal.txt` note à chaque allumage le temps mis : « accueil affiché 0,9 s après l'ouverture de session ». Si le poste reste
  lent, regarder les autres programmes de démarrage et l'état du disque.

### Les mises à jour

Depuis la version 3.1, PC Facile installé sur un poste se met à jour tout seul. Une fois par semaine, il regarde
les [Releases](https://github.com/DIS21-SANTENAY/pc-facile/releases) de ce dépôt. Une version publiée depuis au
moins trois jours est téléchargée, sa signature est vérifiée, et elle sert au démarrage suivant. La personne n'a
rien à faire et ne voit aucune question.

- **Si la nouvelle version ne démarre pas, s'arrête ou se fige dans la minute**, la précédente s'ouvre à sa place. Après deux démarrages ratés, elle
  n'est plus essayée ; la version suivante le sera.
- **Le programme installé n'est jamais remplacé** : les nouvelles versions se rangent à côté, dans `versions\`.
  Une coupure de courant ne peut pas laisser le poste sans programme.
- **Mettre PC Facile à jour tout seul**, dans les réglages : décochée, le poste garde la version en service. Une
  version arrivée toute seule et pas encore utilisée est effacée.
- **Version ..., chercher plus récent...** cherche tout de suite, sans attendre les trois jours.
- Une version installée à la main passe devant celles qui étaient rangées.
- Le programme lancé depuis une clé USB, sans installation, ne se met pas à jour.
- Les postes en version 3.0 ou plus ancienne ne savent pas le faire : y installer la dernière version à la main, une fois.

Ce qui s'est passé est noté dans `journal.txt`, aux lignes « mise à jour ».

![Réglages](captures/reglages.png)

### Régler la messagerie

Dans les réglages, bouton **Messagerie...** : saisir l'adresse, les serveurs des fournisseurs courants se
remplissent seuls (Orange, Free, SFR, La Poste, Bouygues, Gmail, Yahoo, iCloud ; pour un autre domaine, une
proposition à vérifier). **Essayer** vérifie la réception et l'envoi sans rien envoyer. Le mot de passe est
chiffré par Windows (DPAPI) pour la session de la personne.

- **Gmail, Yahoo, iCloud** demandent un mot de passe d'application, à créer dans le compte.
- **Outlook.com, Hotmail, Live** : Microsoft n'accepte plus le mot de passe dans les autres logiciels.
  Garder Outlook, ou l'adresse du webmail, pour le bouton Mes mails.
- **Importer un carnet...** reprend un fichier `.vcf` ou `.csv` de Thunderbird, Outlook, Gmail ou d'un téléphone.

Sans compte réglé, le bouton Mes mails ouvre le logiciel de messagerie du poste, comme avant.

![Réglage de la messagerie](captures/reglages-messagerie.png)

### Les boutons de l'accueil

**Changer ce qui s'ouvre...** propose tout ce qu'un bouton peut ouvrir, sans rien taper, et la ligne
**Remettre comme à l'origine** quand un bouton d'office a été modifié. La cible peut aussi s'écrire à la main :

| Cible | Ce qui s'ouvre |
| --- | --- |
| `https://...` | la page dans le navigateur intégré de PC Facile |
| `externe:https://...` | la page dans le navigateur habituel du poste |
| `dossier:Images`, `dossier:Documents`, `dossier:Musique`, `dossier:Videos`, `dossier:Bureau`, `dossier:Telechargements` | le dossier de la personne |
| `dossier:D:\Photos` | un dossier précis |
| `mail:auto` | Mes mails dans PC Facile si un compte est réglé, sinon Thunderbird, Outlook ou le courrier de Windows |
| `carnet:` | Mon carnet |
| `apprendre:` | les leçons |
| `windows:` | « Aller sur Windows » en grand bouton |
| `internet:` | « Que cherchez-vous ? » et Mes pages |
| `whatsapp:` | WhatsApp (bouton coché d'office s'il est installé) |
| chemin d'un `.exe` ou d'un `.lnk` | ce programme |

Au premier lancement, les boutons sont choisis d'après ce qui est installé : Internet, mes mails, mes
photos, mes papiers, la météo, Apprendre, Mon carnet, et ma famille si WhatsApp est présent. Un poste réglé
avec la version 2 garde ses boutons ; Apprendre s'ajoute une fois, visible s'il reste de la place.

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
    maj_auto=oui
    tuile=oui|Internet|internet|internet:
    tuile=oui|Mes mails|mail|mail:auto

Dans le même dossier : `pages.txt` (Mes pages), `carnet.txt` (Mon carnet), `courrier.txt` (compte de
messagerie, mot de passe chiffré), `brouillon.txt` et `brouillon-origine.eml` (le mail commencé),
`lecons.txt` (leçons faites) et `journal.txt` (incidents, sans aucun contenu personnel).

Pour préparer plusieurs postes de la même façon, poser un `reglages.txt` à côté de `PcFacile.exe` :
il sert de modèle au premier lancement.

Pour bloquer d'autres domaines sur un poste, ajouter un fichier `bloquer.txt` dans le même dossier
(un domaine par ligne, les sous-domaines sont bloqués aussi). Le navigateur garde ses données
(connexions, mots de passe) dans `%LOCALAPPDATA%\DIS21\PC Facile\navigateur`.

### Essayer sans rien toucher

    PcFacile.exe --demo                 démonstration : réglages fictifs (Françoise), rien n'est ouvert,
                                        fermé, envoyé ni enregistré ; Alt+F4 ferme le programme
    PcFacile.exe --demo --demarrage     comme à l'allumage du poste, avec l'écran d'attente
    PcFacile.exe --captures DOSSIER     enregistre une image de chaque écran dans DOSSIER
    PcFacile.exe --captures DOSSIER --echelle 150    fenêtres de réglages comme sur un Windows réglé à 150 %
    PcFacile.exe --captures DOSSIER --toutes-les-lecons    en plus, une image de chaque étape des leçons
    PcFacile.exe --demo --ouvrir URL    ouvre directement cette page dans Internet
    PcFacile.exe --demo --ouvrir pcfacile:ublock    ouvre les réglages d'uBlock
    PcFacile.exe --demo --maj-ublock    vérifie tout de suite la mise à jour d'uBlock
    PcFacile.exe --demo --sans-ublock   navigateur sans uBlock (pour comparer)
    PcFacile.exe --demo --dossier D --essai-maj http://127.0.0.1:8000   mise à jour depuis un faux GitHub de ce poste,
                                        pour une copie posée dans D\programme ; la signature reste exigée
    PcFacile.exe --demo --sans-internet se comporte comme si la connexion était coupée
    PcFacile.exe --demo --messagerie 8143 8025   vraie lecture et vrai envoi sur une messagerie de test
                                        de ce poste (127.0.0.1, ports IMAP et SMTP)

En démonstration, le navigateur fonctionne pour de vrai (pages, protections), mais ses données vont
dans `%TEMP%\PcFacile-demo` et aucun fichier n'est téléchargé.

## Compiler

    powershell -ExecutionPolicy Bypass -File compiler.ps1

Le script utilise le compilateur C# fourni par Windows (`csc.exe` du .NET Framework 4) : aucun outil à
installer. Le code est en C# 5 (pas de `$""`, `?.`, `nameof`). Le logo, l'icône, la police Montserrat,
la liste des publicités, les leçons, le cours, les bibliothèques WebView2 et MailKit et uBlock Origin Lite sont
intégrés au programme ; au premier lancement, PcFacile.exe dépose les bibliothèques dans
`%LOCALAPPDATA%\DIS21\PC Facile\webview2\<version>` et uBlock dans `...\ublock\<version>`.

**La clé du bouton « Me faire rappeler » n'est pas dans le dépôt** (il est public). Elle est lue à la
compilation dans le fichier `cle-aide.txt`, à côté de `compiler.ps1`, exclu de Git. Sans ce fichier,
le programme compile, mais le bouton ne peut pas envoyer de demande et renvoie vers le téléphone.
KLARIO et le relais de dis21.fr n'en connaissent que l'empreinte SHA-256.

## Publier une version

1. Changer `Version` dans `source/Programme.cs`, trois nombres, par exemple `3.4.0`.
2. Compiler avec `compiler.ps1`, essayer, puis signer (à refaire après chaque compilation) :

       powershell -ExecutionPolicy Bypass -File signer.ps1

3. Créer la Release `v3.4.0` avec **les deux fichiers**, `PcFacile.exe` et `PcFacile.exe.sig`. Sans le second,
   aucun poste ne se met à jour.

Les postes attendent trois jours avant de la prendre. Un défaut découvert entre-temps : supprimer la Release, ou la
marquer « pre-release ». Les postes qui l'ont déjà ne reviennent pas en arrière : publier une version corrigée, avec
un numéro plus grand.

**La clé privée de signature n'est pas dans le dépôt.** Elle est sur le poste de DIS21, dans
`..\pc-facile-signature\cle-privee.xml`. Une version publiée par quelqu'un qui aurait volé le compte GitHub serait
refusée par tous les postes. Perdue, il faudrait repasser sur chacun avec une nouvelle clé : en garder une copie à l'abri.

| Fichier | Rôle |
| --- | --- |
| `source/Programme.cs` | point d'entrée, une seule copie à la fois, mode démonstration, captures |
| `source/Depart.cs` | la tâche qui lance PC Facile à l'ouverture de session, l'écran d'attente |
| `source/Accueil.cs` | l'écran d'accueil et ses pages, tout dessiné à la main |
| `source/AccueilInternet.cs`, `AccueilFichiers.cs`, `Question.cs`, `Pages.cs`, `Fichiers.cs` | Internet, Mes photos, Mes papiers, les questions, Mes pages |
| `source/AccueilCourrier.cs`, `Courrier.cs` | les écrans de mail et du carnet ; IMAP, SMTP, compte, carnet, préparation des envois |
| `source/AccueilLecons.cs`, `Lecons.cs`, `lecons.json` | les écrans et exercices des leçons ; le panneau dans Windows et ses contrôles ; le contenu |
| `source/cours/` | le cours sur le clavier et son aide-mémoire, en PDF sans signets ; un fichier par impression possible, car Edge ne sait pas imprimer une page prise au milieu d'un PDF |
| `source/AccueilJeux.cs`, `scenes.txt` | les huit sortes de jeux ; les écrans dessinés, décrits en texte |
| `source/FenetreCompte.cs` | le réglage de la messagerie par le technicien |
| `source/Systeme.cs` | fenêtres ouvertes, connexion, journal |
| `source/mail/` | MailKit et MimeKit 4.18.2, BouncyCastle 2.7.0 et bibliothèques Microsoft (paquets NuGet), licences dans `LICENSE.txt` |
| `source/Navigateur.cs` | le navigateur intégré et ses protections (publicités, cookies, fenêtres, téléchargements...) |
| `source/Moteur.cs` | dépose et charge les bibliothèques WebView2 et uBlock, choisit la version d'uBlock en service |
| `source/MiseAJour.cs` | mise à jour automatique d'uBlock Origin Lite |
| `source/MiseAJourProgramme.cs`, `cle-maj.xml` | mise à jour automatique de PC Facile, et la clé publique qui vérifie les signatures |
| `signer.ps1` | signe le programme avant de le publier |
| `source/ublock/` | uBlock Origin Lite tel que publié (`ublock.zip`), sa licence GPL 3 et la façon de le mettre à jour |
| `source/pubs.txt` | les domaines publicitaires bloqués |
| `source/webview2/` | bibliothèques WebView2 1.0.4314.35 (paquet NuGet Microsoft.Web.WebView2, licence BSD dans `LICENSE.txt`) |
| `source/BoutonAccueil.cs` | le petit bouton « Accueil » toujours visible |
| `source/FenetreReglages.cs` | les réglages du technicien, la fenêtre du code |
| `source/Reglages.cs` | lecture et écriture de `reglages.txt`, boutons proposés d'office |
| `source/Actions.cs` | ouvrir, fermer les navigateurs, éteindre, installation, demande de rappel |
| `source/Dessin.cs` | les icônes, dessinées au trait |
| `source/Marque.cs` | coordonnées et charte de DIS21 (couleurs, police, logo) |
| `source/ressources/` | logo, icône, police Montserrat |
| `plaquette/` | plaquette commerciale de 5 pages (`PC-Facile-DIS21.pdf`) et sa source HTML |

## Licences

uBlock Origin Lite est un programme distinct, livré avec PC Facile sans modification, sous licence
GNU GPL version 3 (`source/ublock/LICENSE.txt`, et dans l'archive elle-même). Son code source :
https://github.com/uBlockOrigin/uBOL-home et https://github.com/gorhill/uBlock.
MailKit, MimeKit, BouncyCastle et les bibliothèques System.* sont sous licence MIT (`source/mail/LICENSE.txt`).
Les bibliothèques WebView2 sont distribuées par Microsoft sous licence BSD (`source/webview2/LICENSE.txt`, aussi dans le programme).
La police Montserrat est sous licence SIL Open Font License 1.1 (https://scripts.sil.org/OFL).

## Pistes pour la suite

- Lecture à voix haute des boutons (synthèse vocale de Windows).
- Contacts en photos pour appeler la famille en visio.
- Masquer le bouton « Accueil » pendant une vidéo en plein écran.

---

DIS21, l'expert informatique proche de vous. Maison-Atelier, 38 Petite Rue, 21590 Santenay.
03 80 26 70 21, www.dis21.fr
