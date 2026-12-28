// Mise à jour automatique d'uBlock Origin Lite (celle de PC Facile est dans MiseAJourProgramme.cs). Avec uBlock Lite, les listes de blocage sont rangées
// dans l'extension : pour les garder fraîches, il faut suivre ses versions (une tous les 3 à 6 jours).
//
// Une fois par semaine, en arrière-plan et sans rien demander à la personne :
//   1. lire les versions publiées sur la page officielle (github.com/uBlockOrigin/uBOL-home) ;
//   2. garder la plus récente publiée depuis au moins 7 jours (le temps qu'une version ratée soit retirée) ;
//   3. si elle est plus récente que celle en service, télécharger son fichier .edge.zip depuis la même page ;
//   4. vérifier son empreinte SHA-256 (annoncée par GitHub), puis que c'est bien uBlock Origin Lite ;
//   5. la décompresser à côté des autres : elle sert au prochain démarrage de PC Facile.
// Au moindre doute, rien n'est installé et la version en service reste. Journal : ublock\journal.txt.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace Dis21.PcFacile
{
    static class MiseAJourUblock
    {
        const string Depot = "uBlockOrigin/uBOL-home";
        const string Versions = "https://api.github.com/repos/" + Depot + "/releases?per_page=20";
        const string Telechargements = "https://github.com/" + Depot + "/releases/download/";
        const int DelaiJours = 7;          // âge minimal d'une version avant de l'installer
        const int IntervalleJours = 7;     // une vérification par semaine
        const long TailleMax = 60L * 1024 * 1024;

        // forcer : vérifier tout de suite (essais) ; toutes : ignorer la version en service (essais).
        public static void Lancer(bool forcer, bool toutes)
        {
            Thread fil = new Thread(delegate ()
            {
                try
                {
                    if (!Moteur.Pret) return;
                    Moteur.UblockPret.Wait();
                    if (Moteur.Racine == null || Moteur.DossierUblock == null) return;
                    if (!forcer) Thread.Sleep(90000);   // laisser PC Facile démarrer tranquillement
                    Verifier(forcer, toutes);
                }
                catch (Exception ex) { Journal("échec : " + ex.Message); }
            });
            fil.IsBackground = true;
            fil.Priority = ThreadPriority.BelowNormal;
            fil.Start();
        }

        static string Dossier { get { return Path.Combine(Moteur.Racine, "ublock"); } }

        static void Verifier(bool forcer, bool toutes)
        {
            string repere = Path.Combine(Dossier, "derniere-verification.txt");
            if (!forcer && !MiseAJourProgramme.Echue(repere, IntervalleJours)) return;

            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;   // TLS 1.2
            object[] publiees = new JavaScriptSerializer().DeserializeObject(Encoding.UTF8.GetString(Lire(Versions, 2 * 1024 * 1024))) as object[];
            if (publiees == null) throw new InvalidDataException("liste des versions illisible");

            string choisie = null, adresse = null, empreinte = null;
            foreach (object element in publiees)
            {
                Dictionary<string, object> version = element as Dictionary<string, object>;
                if (version == null || Vrai(version, "draft") || Vrai(version, "prerelease")) continue;
                string tag = Texte(version, "tag_name");
                if (!Regex.IsMatch(tag, @"^\d{4}\.\d{1,4}\.\d{1,4}$")) continue;
                DateTime publiee;
                if (!DateTime.TryParse(Texte(version, "published_at"), CultureInfo.InvariantCulture,
                                       DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out publiee)) continue;
                if ((DateTime.UtcNow - publiee).TotalDays < DelaiJours) continue;
                if (choisie != null && Moteur.Comparer(tag, choisie) <= 0) continue;
                object[] fichiers = version.ContainsKey("assets") ? version["assets"] as object[] : null;
                if (fichiers == null) continue;
                foreach (object f in fichiers)
                {
                    Dictionary<string, object> fichier = f as Dictionary<string, object>;
                    if (fichier == null || Texte(fichier, "name") != "uBOLite_" + tag + ".edge.zip") continue;
                    string url = Texte(fichier, "browser_download_url");
                    string sha = Texte(fichier, "digest");
                    if (!url.StartsWith(Telechargements + tag + "/", StringComparison.Ordinal)) continue;
                    if (!Regex.IsMatch(sha, "^sha256:[0-9a-f]{64}$")) continue;
                    choisie = tag; adresse = url; empreinte = sha.Substring(7);
                }
            }
            File.WriteAllText(repere, DateTime.UtcNow.ToString("o"));

            if (choisie == null) { Journal("aucune version publiée depuis " + DelaiJours + " jours n'a été trouvée"); return; }
            string actuelle = Moteur.VersionUblockActive ?? "";
            if (!toutes && Moteur.Comparer(choisie, actuelle) <= 0) { Journal("à jour : " + actuelle + " (dernière éligible : " + choisie + ")"); return; }
            string cible = Path.Combine(Dossier, choisie);
            if (File.Exists(Path.Combine(cible, "valide.txt"))) { Journal(choisie + " est déjà prête"); return; }

            byte[] archive = Lire(adresse, TailleMax);
            string calculee;
            using (SHA256 sha = SHA256.Create())
            {
                StringBuilder hex = new StringBuilder();
                foreach (byte o in sha.ComputeHash(archive)) hex.Append(o.ToString("x2"));
                calculee = hex.ToString();
            }
            if (calculee != empreinte) { Journal("refusée : empreinte de " + choisie + " différente de celle annoncée"); return; }

            Moteur.InstallerVersion(archive, cible);
            string raison = Controler(cible, choisie);
            if (raison != null)
            {
                try { Directory.Delete(cible, true); } catch { }
                Journal("refusée : " + choisie + ", " + raison);
                return;
            }
            Journal("installée : " + choisie + " (servira au prochain démarrage de PC Facile)");
            Nettoyer(choisie);
        }

        // C'est bien uBlock Origin Lite, Manifest V3, du bon numéro de version ?
        static string Controler(string dossier, string version)
        {
            JavaScriptSerializer json = new JavaScriptSerializer();
            Dictionary<string, object> manifeste = json.DeserializeObject(File.ReadAllText(Path.Combine(dossier, "manifest.json"), Encoding.UTF8)) as Dictionary<string, object>;
            if (manifeste == null) return "manifeste illisible";
            if (Texte(manifeste, "version") != version) return "numéro de version inattendu";
            if (!manifeste.ContainsKey("manifest_version") || Convert.ToInt32(manifeste["manifest_version"]) != 3) return "pas une extension Manifest V3";
            string messages = Path.Combine(Path.Combine(Path.Combine(dossier, "_locales"), "en"), "messages.json");
            if (!File.Exists(messages)) return "nom de l'extension introuvable";
            Dictionary<string, object> textes = json.DeserializeObject(File.ReadAllText(messages, Encoding.UTF8)) as Dictionary<string, object>;
            Dictionary<string, object> nom = textes != null && textes.ContainsKey("extName") ? textes["extName"] as Dictionary<string, object> : null;
            if (nom == null || Texte(nom, "message").IndexOf("uBlock Origin Lite", StringComparison.OrdinalIgnoreCase) < 0) return "ce n'est pas uBlock Origin Lite";
            return null;
        }

        // Ne garde que la version en service, la nouvelle et celle rangée dans le programme.
        static void Nettoyer(string nouvelle)
        {
            foreach (string d in Directory.GetDirectories(Dossier))
            {
                string v = Path.GetFileName(d);
                if (v == nouvelle || v == Moteur.VersionUblockActive || v == Moteur.VersionUblock) continue;
                try { Directory.Delete(d, true); } catch { }
            }
        }

        public static byte[] Lire(string adresse, long limite)
        {
            HttpWebRequest requete = (HttpWebRequest)WebRequest.Create(adresse);
            requete.UserAgent = "PcFacile (DIS21)";
            requete.Accept = adresse.StartsWith("https://api.github.com/") ? "application/vnd.github+json" : "application/octet-stream";
            requete.Timeout = 60000;
            requete.ReadWriteTimeout = 120000;
            using (HttpWebResponse reponse = (HttpWebResponse)requete.GetResponse())
            using (Stream flux = reponse.GetResponseStream())
            using (MemoryStream copie = new MemoryStream())
            {
                byte[] tampon = new byte[81920];
                int n;
                while ((n = flux.Read(tampon, 0, tampon.Length)) > 0)
                {
                    copie.Write(tampon, 0, n);
                    if (copie.Length > limite) throw new InvalidDataException("fichier trop gros : " + adresse);
                }
                if (reponse.ContentLength >= 0 && copie.Length < reponse.ContentLength) throw new IOException("téléchargement interrompu : " + adresse);   // .NET ne le dit pas de lui-même
                return copie.ToArray();
            }
        }

        public static string Texte(Dictionary<string, object> d, string cle)
        {
            object v;
            return d.TryGetValue(cle, out v) && v != null ? Convert.ToString(v, CultureInfo.InvariantCulture) : "";
        }

        public static bool Vrai(Dictionary<string, object> d, string cle)
        {
            object v;
            return d.TryGetValue(cle, out v) && v is bool && (bool)v;
        }

        static void Journal(string texte)
        {
            try
            {
                string fichier = Path.Combine(Dossier, "journal.txt");
                if (File.Exists(fichier) && new FileInfo(fichier).Length > 100000) File.Delete(fichier);
                File.AppendAllText(fichier, DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "  " + texte + Environment.NewLine, Encoding.UTF8);
            }
            catch { }
        }
    }
}
