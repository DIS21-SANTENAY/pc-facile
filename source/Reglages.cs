// Réglages de PC Facile : la personne, ses boutons, la taille du texte, le code du technicien.
// Ils sont enregistrés dans un simple fichier texte, lisible et modifiable à la main :
//   %APPDATA%\DIS21\PC Facile\reglages.txt
// Au premier lancement, un fichier reglages.txt posé à côté du programme sert de modèle
// (pratique pour préparer plusieurs postes de la même façon) ; sinon, les boutons sont
// choisis d'après ce qui est installé sur le poste.

using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace Dis21.PcFacile
{
    class Tuile
    {
        public bool Visible = true;
        public string Libelle = "";
        public string Icone = "etoile";
        public string Cible = "";   // adresse web, dossier:Images, mail:auto, whatsapp:, chemin d'un programme

        public Tuile() { }
        public Tuile(bool visible, string libelle, string icone, string cible)
        {
            Visible = visible; Libelle = libelle; Icone = icone; Cible = cible;
        }
    }

    class Reglages
    {
        public const string CodeParDefaut = "2121";

        public string Prenom = "";
        public string NomClient = "";
        public string TelephoneClient = "";
        public int Taille = 1;                 // 0 normale, 1 grande, 2 très grande
        public bool BoutonAccueil = true;      // petit bouton « Accueil » toujours visible en haut de l'écran
        public string AideDistance = "";       // programme ou adresse à ouvrir pour l'aide à distance (vide : aucun)
        public string EmpreinteCode = "";      // SHA-256 du code technicien (vide : code par défaut)
        public int ZoomInternet = 125;         // taille des pages web, en pourcentage
        public bool BloqueurPub = true;        // publicités bloquées dans le navigateur intégré
        public bool RefusCookies = true;       // bandeaux de cookies refusés automatiquement
        public bool MajAuto = true;            // PC Facile se met à jour tout seul
        public int VersionReglages = 3;        // lu à 0 dans un fichier d'avant la version 3
        public List<Tuile> Tuiles = new List<Tuile>();

        readonly List<string> inconnues = new List<string>();   // lignes écrites par une version plus récente : gardées telles quelles
        public static string DossierEssai;     // --dossier : réglages rangés ailleurs, pour les essais

        public static string Dossier
        {
            get { return DossierEssai ?? Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DIS21"), "PC Facile"); }
        }

        public static string Fichier
        {
            get { return Path.Combine(Dossier, "reglages.txt"); }
        }

        public float Facteur
        {
            get { return Taille <= 0 ? 1f : (Taille == 1 ? 1.12f : 1.25f); }
        }

        // Boutons proposés d'office, d'après ce qui est installé sur le poste.
        public static Reglages ParDefaut()
        {
            Reglages r = new Reglages();
            r.Tuiles.Add(new Tuile(true, "Internet", "internet", "internet:"));
            r.Tuiles.Add(new Tuile(true, "Mes mails", "mail", "mail:auto"));
            r.Tuiles.Add(new Tuile(true, "Mes photos", "photos", "dossier:Images"));
            r.Tuiles.Add(new Tuile(true, "Mes papiers", "documents", "dossier:Documents"));
            r.Tuiles.Add(new Tuile(Actions.WhatsAppPresent(), "Ma famille", "visio", "whatsapp:"));
            r.Tuiles.Add(new Tuile(true, "La météo", "meteo", "https://meteofrance.com"));
            r.Tuiles.Add(new Tuile(true, "Apprendre", "livre", "apprendre:"));
            r.Tuiles.Add(new Tuile(false, "Mon carnet", "carnet", "carnet:"));
            r.Tuiles.Add(new Tuile(false, "Les actualités", "actualites", "https://www.francetvinfo.fr"));
            r.Tuiles.Add(new Tuile(false, "Ma musique", "musique", "dossier:Musique"));
            return r;
        }

        // Réglages fictifs du mode démonstration : rien n'est lu ni écrit sur le poste.
        public static Reglages Demonstration()
        {
            Reglages r = ParDefaut();
            r.Prenom = "Françoise";
            r.NomClient = "Françoise Exemple";
            foreach (Tuile t in r.Tuiles) if (t.Icone == "visio" || t.Icone == "carnet") t.Visible = true;
            return r;
        }

        public static Reglages Charger()
        {
            string fichier = Fichier;
            if (!File.Exists(fichier))
            {
                string modele = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "reglages.txt");
                if (File.Exists(modele))
                {
                    Reglages depuisModele = Lire(modele);
                    if (depuisModele != null) { depuisModele.Enregistrer(); return depuisModele; }
                }
                Reglages neufs = ParDefaut();
                neufs.Enregistrer();
                return neufs;
            }
            Reglages r = Lire(fichier);
            if (r != null && r.Tuiles.Count > 0) { r.Completer(); return r; }
            // Fichier abîmé (coupure de courant pendant l'écriture) : la copie d'avant, sinon les boutons d'office.
            Journal.Noter("réglages illisibles ou vides, reprise de la copie de secours");
            Reglages secours = File.Exists(fichier + ".bak") ? Lire(fichier + ".bak") : null;
            if (secours != null && secours.Tuiles.Count > 0) { secours.Enregistrer(); return secours; }
            Reglages office = ParDefaut();
            if (r != null) { office.Prenom = r.Prenom; office.NomClient = r.NomClient; office.TelephoneClient = r.TelephoneClient; office.EmpreinteCode = r.EmpreinteCode; }
            return office;
        }

        // Un poste réglé avant la version 3 reçoit une fois le bouton Apprendre, montré s'il reste de la place.
        // Le technicien peut ensuite l'enlever : il ne reviendra pas.
        void Completer()
        {
            if (VersionReglages >= 3) return;
            VersionReglages = 3;
            if (!Tuiles.Exists(delegate (Tuile t) { return t.Cible.Trim().ToLowerInvariant() == "apprendre:"; }))
                Tuiles.Add(new Tuile(Tuiles.FindAll(delegate (Tuile t) { return t.Visible; }).Count < 8, "Apprendre", "livre", "apprendre:"));
            Enregistrer();
        }

        // Écrit d'abord à côté, puis remplace d'un coup en gardant l'ancien fichier en .bak : une coupure
        // de courant ne peut pas laisser un fichier à moitié écrit.
        public static bool EcrireSurement(string fichier, string texte)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(fichier));
                string neuf = fichier + ".tmp";
                using (FileStream flux = new FileStream(neuf, FileMode.Create, FileAccess.Write))
                {
                    byte[] octets = new UTF8Encoding(false).GetBytes(texte);
                    flux.Write(octets, 0, octets.Length);
                    flux.Flush(true);
                }
                if (File.Exists(fichier)) File.Replace(neuf, fichier, fichier + ".bak");
                else File.Move(neuf, fichier);
                return true;
            }
            catch (Exception ex) { Journal.Noter("écriture impossible de " + Path.GetFileName(fichier) + " : " + ex.Message); return false; }
        }

        static Reglages Lire(string fichier)
        {
            try
            {
                Reglages r = new Reglages();
                r.VersionReglages = 0;
                foreach (string brute in File.ReadAllLines(fichier, Encoding.UTF8))
                {
                    string ligne = brute.Trim().TrimStart('﻿');
                    if (ligne.Length == 0 || ligne.StartsWith("#")) continue;
                    int egal = ligne.IndexOf('=');
                    if (egal <= 0) continue;
                    string cle = ligne.Substring(0, egal).Trim().ToLowerInvariant();
                    string valeur = ligne.Substring(egal + 1).Trim();
                    switch (cle)
                    {
                        case "prenom": r.Prenom = valeur; break;
                        case "client": r.NomClient = valeur; break;
                        case "telephone": r.TelephoneClient = valeur; break;
                        case "taille": int.TryParse(valeur, out r.Taille); r.Taille = Math.Max(0, Math.Min(2, r.Taille)); break;
                        case "bouton_accueil": r.BoutonAccueil = Oui(valeur); break;
                        case "aide_distance": r.AideDistance = valeur; break;
                        case "code": r.EmpreinteCode = valeur; break;
                        case "zoom_internet": int zoom; if (int.TryParse(valeur, out zoom)) r.ZoomInternet = Math.Max(80, Math.Min(250, zoom)); break;
                        case "bloqueur_pub": r.BloqueurPub = Oui(valeur); break;
                        case "refus_cookies": r.RefusCookies = Oui(valeur); break;
                        case "maj_auto": r.MajAuto = Oui(valeur); break;
                        case "version": int.TryParse(valeur, out r.VersionReglages); break;
                        case "tuile":
                            string[] parts = valeur.Split(new char[] { '|' }, 4);
                            if (parts.Length == 4) r.Tuiles.Add(new Tuile(Oui(parts[0]), parts[1].Trim(), parts[2].Trim(), parts[3].Trim()));
                            break;
                        default: r.inconnues.Add(ligne); break;
                    }
                }
                return r;
            }
            catch { return null; }
        }

        static bool Oui(string valeur)
        {
            valeur = (valeur ?? "").Trim().ToLowerInvariant();
            return valeur == "oui" || valeur == "1" || valeur == "vrai" || valeur == "true";
        }

        public bool Enregistrer()
        {
            if (Programme.Demo) return true;   // le mode démonstration ne touche pas au poste
            {
                StringBuilder t = new StringBuilder();
                t.AppendLine("# Réglages de PC Facile (DIS21). Modifiables depuis le programme : appui long sur le logo, ou Ctrl+Maj+F12.");
                t.AppendLine("# Boutons : tuile=oui ou non|libellé|icône|cible");
                t.AppendLine("# Cibles : internet: (Mes pages), adresse web (ouverte dans PC Facile ; externe:https://... pour le navigateur habituel), dossier:Documents (Mes papiers), dossier:Images (Mes photos), externe:dossier:Images (Explorateur de Windows), mail:auto (Mes mails), carnet: (Mon carnet), apprendre: (les leçons), windows: (aller sur Windows), whatsapp:, chemin d'un programme.");
                t.AppendLine("prenom=" + Prenom);
                t.AppendLine("client=" + NomClient);
                t.AppendLine("telephone=" + TelephoneClient);
                t.AppendLine("taille=" + Taille);
                t.AppendLine("bouton_accueil=" + (BoutonAccueil ? "oui" : "non"));
                t.AppendLine("aide_distance=" + AideDistance);
                t.AppendLine("code=" + EmpreinteCode);
                t.AppendLine("zoom_internet=" + ZoomInternet);
                t.AppendLine("bloqueur_pub=" + (BloqueurPub ? "oui" : "non"));
                t.AppendLine("refus_cookies=" + (RefusCookies ? "oui" : "non"));
                t.AppendLine("maj_auto=" + (MajAuto ? "oui" : "non"));
                t.AppendLine("version=" + Math.Max(3, VersionReglages));
                foreach (string inconnue in inconnues) t.AppendLine(inconnue);
                foreach (Tuile tuile in Tuiles)
                    t.AppendLine("tuile=" + (tuile.Visible ? "oui" : "non") + "|" + tuile.Libelle.Replace("|", " ") + "|" + tuile.Icone + "|" + tuile.Cible);
                return EcrireSurement(Fichier, t.ToString());
            }
        }

        public bool CodeValide(string code)
        {
            if (EmpreinteCode.Length == 0) return code == CodeParDefaut;
            return string.Equals(Empreinte(code), EmpreinteCode, StringComparison.OrdinalIgnoreCase);
        }

        public void ChangerCode(string code)
        {
            EmpreinteCode = code == CodeParDefaut ? "" : Empreinte(code);
        }

        static string Empreinte(string code)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] octets = sha.ComputeHash(Encoding.UTF8.GetBytes("PcFacile:" + code));
                StringBuilder hex = new StringBuilder();
                foreach (byte o in octets) hex.Append(o.ToString("x2"));
                return hex.ToString();
            }
        }
    }
}
