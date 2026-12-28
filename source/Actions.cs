// Ce que PC Facile fait sur le poste : ouvrir un bouton, fermer Internet, éteindre,
// démarrer avec Windows, s'installer, envoyer une demande de rappel à DIS21.
// En mode démonstration, l'écran d'accueil n'appelle pas ces fonctions (ou les appelle en simulation).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Dis21.PcFacile
{
    static class Actions
    {
        const string CleDemarrage = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string NomDemarrage = "PC Facile";

        // Ouvre la cible d'un bouton. Renvoie faux (avec la raison) si rien n'a pu être ouvert.
        public static bool Ouvrir(string cible, out string erreur)
        {
            erreur = "";
            try
            {
                string c = (cible ?? "").Trim();
                if (c.Length == 0) { erreur = "Ce bouton n'a pas de cible."; return false; }

                if (c.StartsWith("externe:", StringComparison.OrdinalIgnoreCase)) c = c.Substring(8).Trim();   // hors de PC Facile
                if (c.Equals("internet:", StringComparison.OrdinalIgnoreCase)) c = "https://www.google.fr";
                if (c.StartsWith("dossier:", StringComparison.OrdinalIgnoreCase))
                {
                    string dossier = Dossier(c.Substring(8).Trim());
                    if (dossier == null || !Directory.Exists(dossier)) { erreur = "Dossier introuvable : " + c.Substring(8); return false; }
                    Process.Start("explorer.exe", "\"" + dossier + "\"");
                    return true;
                }
                if (c.Equals("mail:auto", StringComparison.OrdinalIgnoreCase))
                {
                    c = MessagerieAuto();
                    if (c == null) { erreur = "aucune messagerie n'est installée sur ce poste."; return false; }
                }

                ProcessStartInfo demarrage = new ProcessStartInfo(c);
                demarrage.UseShellExecute = true;
                if (File.Exists(c)) demarrage.WorkingDirectory = Path.GetDirectoryName(c);
                Process.Start(demarrage);
                return true;
            }
            catch (Exception ex)
            {
                erreur = ex.Message;
                return false;
            }
        }

        // Dossiers de la personne, désignés par un nom simple dans les réglages.
        public static string Dossier(string nom)
        {
            string profil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            switch (Simplifier(nom))
            {
                case "images": case "photos": return Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                case "documents": return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                case "bureau": return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                case "musique": return Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
                case "videos": return Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
                case "telechargements": return Path.Combine(profil, "Downloads");
            }
            return Environment.ExpandEnvironmentVariables(nom);   // chemin complet, par exemple D:\Photos
        }

        static string Simplifier(string texte)
        {
            return (texte ?? "").Trim().ToLowerInvariant().Replace("é", "e").Replace("è", "e");
        }

        // Messagerie du poste : Thunderbird, sinon Outlook, sinon le nouvel Outlook ; null si aucune. On ne
        // renvoie jamais « mailto: », qui ouvrirait une lettre vide au lieu du courrier reçu.
        public static string MessagerieAuto()
        {
            foreach (string racine in new string[] { Environment.GetEnvironmentVariable("ProgramFiles"), Environment.GetEnvironmentVariable("ProgramFiles(x86)") })
            {
                if (string.IsNullOrEmpty(racine)) continue;
                string thunderbird = Path.Combine(racine, @"Mozilla Thunderbird\thunderbird.exe");
                if (File.Exists(thunderbird)) return thunderbird;
            }
            try
            {
                using (RegistryKey cle = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\OUTLOOK.EXE"))
                {
                    string outlook = cle == null ? null : cle.GetValue("") as string;
                    if (!string.IsNullOrEmpty(outlook) && File.Exists(outlook)) return outlook;
                }
            }
            catch { }
            string habituelle = MessagerieHabituelle();
            if (habituelle != null) return habituelle;
            string nouveau = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps\olk.exe");
            return File.Exists(nouveau) ? nouveau : null;
        }

        // Une autre messagerie réglée comme programme habituel (eM Client, Mailbird...), sinon null.
        static string MessagerieHabituelle()
        {
            try
            {
                string prog = null, commande = null;
                using (RegistryKey c = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\mailto\UserChoice")) if (c != null) prog = c.GetValue("ProgId") as string;
                if (string.IsNullOrEmpty(prog)) return null;
                using (RegistryKey c = Registry.ClassesRoot.OpenSubKey(prog + @"\shell\open\command")) if (c != null) commande = c.GetValue("") as string;
                Match m = Regex.Match(commande ?? "", "^\\s*(?:\"([^\"]+\\.exe)\"|(\\S+\\.exe))", RegexOptions.IgnoreCase);
                if (!m.Success) return null;
                string exe = Environment.ExpandEnvironmentVariables(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value);
                if (!File.Exists(exe) || Regex.IsMatch(Path.GetFileName(exe), "^(msedge|chrome|firefox|brave|opera|vivaldi|iexplore|launcher|rundll32|PcFacile)", RegexOptions.IgnoreCase)) return null;
                return exe;
            }
            catch { return null; }
        }

        public static string NomMessagerie(string chemin)
        {
            string nom = chemin == null ? "" : Path.GetFileNameWithoutExtension(chemin).ToLowerInvariant();
            return nom == "thunderbird" ? "Thunderbird" : nom == "outlook" ? "Outlook" : nom == "olk" ? "le nouvel Outlook (vérifiez que le compte est réglé)" : nom;
        }

        public static bool WhatsAppPresent()
        {
            try { using (RegistryKey cle = Registry.ClassesRoot.OpenSubKey("whatsapp")) return cle != null; }
            catch { return false; }
        }

        // ISL AlwaysOn (posé par PreparationPoste) : le technicien peut se connecter sans rien demander au client.
        public static bool IslPresent()
        {
            foreach (string racine in new string[] { Environment.GetEnvironmentVariable("ProgramFiles(x86)"), Environment.GetEnvironmentVariable("ProgramFiles") })
                if (!string.IsNullOrEmpty(racine) && File.Exists(Path.Combine(racine, @"ISL Online\ISL AlwaysOn\ISLAlwaysOn.exe"))) return true;
            return false;
        }

        // Ferme les navigateurs de la session : c'est le geste qui fait disparaître une fausse alerte
        // plein écran (« votre ordinateur est bloqué, appelez ce numéro »). Renvoie le nombre de
        // navigateurs trouvés ; en simulation, ils sont seulement comptés. On demande d'abord poliment, comme
        // un clic sur la croix ; ceux qui résistent (une fausse alerte le fait) sont arrêtés deux secondes après.
        public static int FermerNavigateurs(bool simulation)
        {
            int session = Process.GetCurrentProcess().SessionId;
            int trouves = 0;
            List<Process> aFermer = new List<Process>();
            foreach (string nom in new string[] { "msedge", "chrome", "firefox", "opera", "brave", "vivaldi", "iexplore" })
            {
                bool present = false;
                foreach (Process p in Process.GetProcessesByName(nom))
                {
                    try
                    {
                        if (p.SessionId != session) continue;
                        present = true;
                        if (simulation) continue;
                        if (p.MainWindowHandle != IntPtr.Zero) p.CloseMainWindow();
                        aFermer.Add(p);
                    }
                    catch { }
                }
                if (present) trouves++;
            }
            if (aFermer.Count > 0)
            {
                Thread fil = new Thread(delegate ()
                {
                    Thread.Sleep(2000);
                    foreach (Process p in aFermer)
                    {
                        try { if (!p.HasExited) p.Kill(); } catch { }
                        p.Dispose();
                    }
                });
                fil.IsBackground = true;
                fil.Start();
            }
            return trouves;
        }

        public static void Eteindre()
        {
            ProcessStartInfo arret = new ProcessStartInfo("shutdown.exe", "/s /t 0");
            arret.UseShellExecute = false;
            arret.CreateNoWindow = true;
            Process.Start(arret);
        }

        public static bool DemarrageAutomatique()
        {
            try
            {
                using (RegistryKey cle = Registry.CurrentUser.OpenSubKey(CleDemarrage))
                    return cle != null && cle.GetValue(NomDemarrage) != null;
            }
            catch { return false; }
        }

        public static void DemarrageAutomatique(bool actif, string programme)
        {
            using (RegistryKey cle = Registry.CurrentUser.CreateSubKey(CleDemarrage))
            {
                if (actif) cle.SetValue(NomDemarrage, "\"" + programme + "\"");
                else if (cle.GetValue(NomDemarrage) != null) cle.DeleteValue(NomDemarrage);
            }
        }

        public static string DossierInstallation
        {
            get { return Reglages.DossierEssai != null ? Path.Combine(Reglages.DossierEssai, "programme") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\DIS21\PC Facile"); }
        }

        // Écrit d'abord à côté, puis remplace d'un coup : une copie ratée (clé USB fatiguée, disque plein) laisse l'ancien programme intact.
        static void Remplacer(string source, string cible)
        {
            string neuf = cible + ".tmp", ancien = cible + ".ancien";
            try
            {
                MiseAJourProgramme.Ecrire(neuf, File.ReadAllBytes(source));
                if (File.Exists(cible))
                {
                    File.SetAttributes(cible, FileAttributes.Normal);
                    File.Replace(neuf, cible, ancien);
                }
                else File.Move(neuf, cible);
            }
            finally
            {
                try { File.Delete(neuf); } catch { }
                try { if (File.Exists(cible)) File.Delete(ancien); } catch { }
            }
        }

        // Copie le programme dans le profil de la personne (aucun droit d'administrateur nécessaire),
        // le fait démarrer avec Windows et pose un raccourci sur le bureau. Renvoie le chemin installé.
        public static string Installer()
        {
            string dossier = DossierInstallation;
            string cible = Path.Combine(dossier, "PcFacile.exe");
            string actuel = Application.ExecutablePath;
            Directory.CreateDirectory(dossier);
            if (!string.Equals(Path.GetFullPath(actuel), Path.GetFullPath(cible), StringComparison.OrdinalIgnoreCase)
                && !(MiseAJourProgramme.Rangee && File.Exists(cible)))   // une version rangée dans versions\ tourne : le programme installé est déjà là
            {
                Remplacer(actuel, cible);
                MiseAJourProgramme.Oublier();   // les versions rangées avant ne doivent pas passer devant celle-ci
            }
            DemarrageAutomatique(true, cible);
            try
            {
                string raccourci = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "PC Facile.lnk");
                Type type = Type.GetTypeFromProgID("WScript.Shell");
                dynamic shell = Activator.CreateInstance(type);
                dynamic lien = shell.CreateShortcut(raccourci);
                lien.TargetPath = cible;
                lien.WorkingDirectory = dossier;
                lien.IconLocation = cible + ",0";
                lien.Description = "PC Facile, par DIS21";
                lien.Save();
            }
            catch { }
            return cible;
        }

        public static string Wmi(string requete, string propriete)
        {
            try
            {
                using (ManagementObjectSearcher recherche = new ManagementObjectSearcher(@"root\cimv2", requete))
                    foreach (ManagementBaseObject objet in recherche.Get())
                    {
                        object valeur = objet[propriete];
                        if (valeur != null) return Convert.ToString(valeur).Trim();
                    }
            }
            catch { }
            return "";
        }

        // Demande de rappel : d'abord KLARIO (demande dans Support et secrétariat), puis la page
        // de dis21.fr (courriel au technicien) si KLARIO ne répond pas ou refuse. À lancer hors
        // du fil de l'interface : l'envoi peut prendre quelques secondes.
        public static bool DemanderRappel(string nom, string telephone, string message, string poste, out string reponse)
        {
            reponse = "";
            if (Marque.CleAide.Length == 0) return false;   // programme compilé sans cle-aide.txt
            string modele = (Wmi("SELECT Manufacturer FROM Win32_ComputerSystem", "Manufacturer") + " "
                           + Wmi("SELECT Model FROM Win32_ComputerSystem", "Model")).Trim();
            string serie = Wmi("SELECT SerialNumber FROM Win32_BIOS", "SerialNumber");
            string systeme = Wmi("SELECT Caption FROM Win32_OperatingSystem", "Caption").Replace("Microsoft ", "");
            int code;
            bool reussi = Envoyer(Marque.RelaisAide, nom, telephone, message, poste, modele, serie, systeme, out reponse, out code);
            if (!reussi && (code == 0 || code == 403 || code == 404 || code >= 500))
                reussi = Envoyer(Marque.RelaisAideSecours, nom, telephone, message, poste, modele, serie, systeme, out reponse, out code);
            return reussi;
        }

        static bool Envoyer(string adresse, string nom, string telephone, string message, string poste,
                            string modele, string serie, string systeme, out string reponse, out int code)
        {
            reponse = "";
            code = 0;
            string texte = "";
            bool accepte = false;
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;   // TLS 1.2
                string[] champs = { "cle", Marque.CleAide, "client", nom, "telephone", telephone, "message", message,
                                    "poste", poste, "modele", modele, "serie", serie, "systeme", systeme };
                StringBuilder corps = new StringBuilder();
                for (int i = 0; i < champs.Length; i += 2)
                {
                    if (corps.Length > 0) corps.Append('&');
                    corps.Append(champs[i]).Append('=').Append(Uri.EscapeDataString(champs[i + 1] ?? ""));
                }
                byte[] octets = Encoding.UTF8.GetBytes(corps.ToString());

                HttpWebRequest requete = (HttpWebRequest)WebRequest.Create(adresse);
                requete.Method = "POST";
                requete.ContentType = "application/x-www-form-urlencoded; charset=utf-8";
                requete.UserAgent = "PcFacile/" + Programme.Version;
                requete.Timeout = 20000;
                requete.ContentLength = octets.Length;
                using (Stream flux = requete.GetRequestStream()) flux.Write(octets, 0, octets.Length);
                using (HttpWebResponse retour = (HttpWebResponse)requete.GetResponse())
                using (StreamReader lecteur = new StreamReader(retour.GetResponseStream(), Encoding.UTF8))
                {
                    texte = lecteur.ReadToEnd();
                    code = (int)retour.StatusCode;
                    accepte = retour.StatusCode == HttpStatusCode.OK && texte.Replace(" ", "").Contains("\"ok\":true");
                }
            }
            catch (WebException ex)
            {
                try
                {
                    HttpWebResponse refus = ex.Response as HttpWebResponse;
                    if (refus != null) code = (int)refus.StatusCode;
                    if (ex.Response != null)
                        using (StreamReader lecteur = new StreamReader(ex.Response.GetResponseStream(), Encoding.UTF8)) texte = lecteur.ReadToEnd();
                }
                catch { }
            }
            catch { }

            if (!accepte)
            {
                Match m = Regex.Match(texte, "\"message\"\\s*:\\s*\"([^\"]*)\"");
                if (m.Success) reponse = m.Groups[1].Value;
            }
            return accepte;
        }
    }
}
