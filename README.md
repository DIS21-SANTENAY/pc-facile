# PC Facile

Un écran d'accueil simple, par DIS21, pour les personnes qui ont du mal avec l'ordinateur.

PC Facile s'ouvre en plein écran au démarrage de Windows. Il affiche quelques grands boutons
(Internet, mes mails, mes photos...) choisis par le technicien, l'heure et la date, et trois boutons
toujours présents : **Appeler DIS21**, **J'ai un doute** et **Éteindre**.

![Écran d'accueil](captures/accueil.png)

## Principes

- Un seul clic partout, pas de double-clic, pas de clic droit, pas de menu caché.
- Gros texte (trois tailles au choix), contraste franc, phrases courtes, sans jargon.
- Un double-clic par erreur n'ouvre pas deux fois le même programme.
- Quand une autre fenêtre passe devant (Internet, les mails...), un petit bouton **Accueil** reste
  visible en haut de l'écran : un clic ramène l'écran d'accueil.
- Alt+F4 ne ferme pas l'accueil : la personne ne peut pas le perdre.
- Aucun réglage n'est accessible au client.
- Un seul fichier `PcFacile.exe` (moins de 1 Mo), sans rien à installer ni droits d'administrateur.
  Il demande le .NET Framework 4.8, présent sur tous les Windows 10 et 11.

![Bouton Accueil](captures/bouton-accueil.png)

## Les pages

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
| `https://...` | la page dans le navigateur par défaut |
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
    tuile=oui|Internet|internet|https://www.google.fr
    tuile=oui|Mes mails|mail|mail:auto

Pour préparer plusieurs postes de la même façon, poser un `reglages.txt` à côté de `PcFacile.exe` :
il sert de modèle au premier lancement.

### Essayer sans rien toucher

    PcFacile.exe --demo                 démonstration : réglages fictifs (Marie), rien n'est ouvert,
                                        fermé, envoyé ni enregistré ; Alt+F4 ferme le programme
    PcFacile.exe --captures DOSSIER     enregistre une image de chaque écran dans DOSSIER

## Compiler

    powershell -ExecutionPolicy Bypass -File compiler.ps1

Le script utilise le compilateur C# fourni par Windows (`csc.exe` du .NET Framework 4) : aucun outil à
installer. Le code est en C# 5 (pas de `$""`, `?.`, `nameof`). Le logo, l'icône et la police Montserrat
sont intégrés au programme.

| Fichier | Rôle |
| --- | --- |
| `source/Programme.cs` | point d'entrée, une seule copie à la fois, mode démonstration, captures |
| `source/Accueil.cs` | l'écran d'accueil et ses pages, tout dessiné à la main |
| `source/BoutonAccueil.cs` | le petit bouton « Accueil » toujours visible |
| `source/FenetreReglages.cs` | les réglages du technicien, la fenêtre du code |
| `source/Reglages.cs` | lecture et écriture de `reglages.txt`, boutons proposés d'office |
| `source/Actions.cs` | ouvrir, fermer les navigateurs, éteindre, démarrage avec Windows, installation, demande de rappel |
| `source/Dessin.cs` | les icônes, dessinées au trait |
| `source/Marque.cs` | coordonnées et charte de DIS21 (couleurs, police, logo) |
| `source/ressources/` | logo, icône, police Montserrat |

La clé partagée du relais de rappel (`CleAide` dans `Marque.cs`) est la même que celle de l'outil
Assistance DIS21 : le dépôt doit rester privé.

## Pistes pour la suite

- Une page « Mes photos » intégrée, en grandes vignettes, sans passer par l'Explorateur.
- Lecture à voix haute des boutons (synthèse vocale de Windows).
- Contacts en photos pour appeler la famille en visio.
- Masquer le bouton « Accueil » pendant une vidéo en plein écran.

---

DIS21, l'expert informatique proche de vous. Maison-Atelier, 38 Petite Rue, 21590 Santenay.
03 80 26 70 21, www.dis21.fr
