// Mise à jour automatique de PC Facile, une fois installé sur un poste.
//
// Le programme installé (PcFacile.exe, celui du raccourci et du démarrage de Windows) n'est jamais remplacé.
// Les nouvelles versions se rangent à côté, chacune dans son dossier :
//   %LOCALAPPDATA%\Programs\DIS21\PC Facile\PcFacile.exe                  le programme installé
//   %LOCALAPPDATA%\Programs\DIS21\PC Facile\versions\3.2.0\PcFacile.exe   une version plus récente, avec sa signature
// Une coupure de courant ne peut donc jamais laisser le poste sans programme.
//
// Une fois par semaine, en arrière-plan et sans rien demander à la personne :
//   1. lire les versions publiées par DIS21 (Releases de github.com/DIS21-SANTENAY/pc-facile) ;
//   2. garder la plus récente, publiée depuis au moins 3 jours (le temps de retirer une version ratée) ;
//   3. vérifier sa signature : seul DIS21 a la clé privée ; le programme ne contient que la clé publique ;
//   4. la ranger dans versions\, elle servira au prochain démarrage.
//
// Au démarrage, le programme installé cherche une version plus récente que lui, revérifie sa signature, la lance
// et la surveille une minute. Si elle ne montre pas l'accueil, s'arrête ou se fige, il ouvre la précédente à sa place :
// la personne retrouve son écran. Après deux démarrages ratés, cette version n'est plus essayée.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Dis21.PcFacile
{
    static class MiseAJourProgramme
    {
        const string Depot = "DIS21-SANTENAY/pc-facile";
        const string NomExe = "PcFacile.exe", NomSignature = "PcFacile.exe.sig";
        const int DelaiJours = 3;          // âge minimal d'une version avant de l'installer
        const int IntervalleJours = 7;     // une vérification par semaine
        const int EssaisMax = 2;           // démarrages ratés avant d'abandonner une version
        const int EssaisConfirmee = 5;     // ... quand elle a déjà bien servi : deux coupures de courant de suite ne la condamnent pas
        const long TailleMax = 100L * 1024 * 1024;

        static string adresseVersions = "https://api.github.com/repos/" + Depot + "/releases?per_page=20";
        static string adresseFichiers = "https://github.com/" + Depot + "/releases/download/";
        static int attenteAccueil = 90000, attenteConfirmation = 60000, attenteFigee = 20000, attenteVerification = 90000;
        static readonly object verrou = new object();

        // --essai-maj ADRESSE, avec --dossier : un faux GitHub sur ce poste, et des attentes courtes. La signature reste exigée.
        public static void PourEssai(string adresse)
        {
            adresseVersions = adresse + "/releases";
            adresseFichiers = adresse + "/download/";
            attenteAccueil = 15000; attenteConfirmation = 4000; attenteFigee = 3000; attenteVerification = 1000;
        }

        // ------------------------------------------------------------ où l'on est

        static string Principal { get { return Path.Combine(Actions.DossierInstallation, NomExe); } }
        static string DossierVersions { get { return Path.Combine(Actions.DossierInstallation, "versions"); } }
        // Vrai quand c'est une version rangée dans versions\ qui tourne.
        public static bool Rangee { get { return Installee && Ici.StartsWith(Path.GetFullPath(DossierVersions) + "\\", StringComparison.OrdinalIgnoreCase); } }
        static readonly string Ici = Path.GetFullPath(Process.GetCurrentProcess().MainModule.FileName);   // sans Windows Forms : voir Main

        static bool Meme(string a, string b) { return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase); }

        // Vrai quand c'est bien la copie installée sur le poste qui tourne, pas celle d'une clé USB ni la démonstration.
        public static bool Installee
        {
            get { return (!Programme.Demo || Reglages.DossierEssai != null) && Ici.StartsWith(Path.GetFullPath(Actions.DossierInstallation) + "\\", StringComparison.OrdinalIgnoreCase); }
        }

        // Le programme à faire démarrer avec Windows : toujours celui qui est installé, jamais une version rangée à côté.
        public static string CheminDurable { get { return Installee && File.Exists(Principal) ? Principal : Ici; } }

        // ------------------------------------------------------------ au démarrage : passer la main à la plus récente

        [DllImport("kernel32.dll")]
        static extern uint SetErrorMode(uint mode);
        [DllImport("user32.dll")]
        static extern int GetSystemMetrics(int indice);   // 0x2000 : la session de Windows se ferme
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindowEx(IntPtr parente, IntPtr apres, string classe, string titre);
        [DllImport("user32.dll")]
        static extern int GetWindowThreadProcessId(IntPtr fenetre, out int processus);
        [DllImport("user32.dll")]
        static extern IntPtr SendMessageTimeout(IntPtr fenetre, int message, IntPtr w, IntPtr l, int options, int delai, out IntPtr resultat);

        // Vrai si une version plus récente a pris la main (ou est en train de la prendre) : ce programme-ci n'a plus qu'à s'arrêter.
        public static bool Relayer(string nom, string[] args)
        {
            try
            {
                if (!Installee || !Directory.Exists(DossierVersions)) return false;
                if (!Meme(Ici, Principal))
                {
                    // Lancée par le programme installé : à elle de jouer. Ouverte directement (icône épinglée) : on repasse par lui, il choisira.
                    if (Array.IndexOf(args, "--lancee") >= 0 || !File.Exists(Principal)) return false;
                    ProcessStartInfo retour = new ProcessStartInfo(Principal, Suite(args));
                    retour.UseShellExecute = false;
                    using (Process.Start(retour)) return true;
                }
                bool seul;
                Process lancee = null;
                string dossierLance = null;
                using (Mutex lanceur = new Mutex(true, @"Local\" + nom + "-Lanceur", out seul))
                {
                    if (!seul) return true;   // second clic pendant que la nouvelle version s'ouvre
                    try
                    {
                        Mutex deja;
                        if (Mutex.TryOpenExisting(@"Local\" + nom, out deja)) { deja.Dispose(); return false; }   // déjà ouvert : l'accueil sera ramené devant
                        foreach (string dossier in Disponibles(Programme.Version))
                        {
                            try { if (Essayer(dossier, args, out lancee)) { dossierLance = dossier; break; } }
                            catch (Exception ex) { Journal.Noter("mise à jour : version " + Path.GetFileName(dossier) + " inutilisable pour l'instant, " + ex.Message); }   // la suivante, sinon le programme installé
                        }
                    }
                    finally { lanceur.ReleaseMutex(); }
                }
                if (dossierLance == null) return false;
                EcranAttente.Fermer();   // son accueil est là
                using (lancee) if (TientDebout(lancee, dossierLance)) return true;
                return Relayer(nom, args);   // fini en quelques tours : après deux échecs elle est abandonnée, puis vient la précédente
            }
            catch (Exception ex) { Journal.Noter("mise à jour : relais impossible, " + ex.Message); }
            return false;
        }

        // Les versions rangées, plus récentes que « depuis » et pas abandonnées, de la plus récente à la plus ancienne.
        static List<string> Disponibles(string depuis)
        {
            List<string> l = new List<string>();
            foreach (string d in Directory.GetDirectories(DossierVersions))
                if (EstVersion(Path.GetFileName(d)) && Moteur.Comparer(Path.GetFileName(d), depuis) > 0 && !Abandonnee(d)) l.Add(d);
            l.Sort(delegate (string a, string b) { return Moteur.Comparer(Path.GetFileName(b), Path.GetFileName(a)); });
            return l;
        }

        static string Suite(string[] args)
        {
            StringBuilder suite = new StringBuilder();
            foreach (string a in args) suite.Append(" \"").Append(a.Replace("\"", "").TrimEnd('\\')).Append('"');
            return suite.ToString();
        }

        // L'accueil est affiché. Le compteur d'essais s'efface au bout d'une minute, ou à une fermeture normale :
        // s'il est encore là quand elle s'arrête, elle a planté ; s'il reste là et que l'écran ne répond plus, elle est figée.
        static bool TientDebout(Process p, string dossier)
        {
            string compteur = Path.Combine(dossier, "essais.txt"), version = Path.GetFileName(dossier);
            bool finie = p.WaitForExit(attenteConfirmation + attenteFigee);
            if (!File.Exists(compteur) || GetSystemMetrics(0x2000) != 0) return true;   // tout va bien, ou Windows s'arrête
            if (!finie)
            {
                for (int i = 0; i < 5; i++)   // plusieurs fois de suite : une lenteur passagère ne compte pas
                {
                    p.Refresh();
                    if (p.HasExited) break;
                    if (Repond(p)) return true;
                    Thread.Sleep(1000);
                }
                Fermer(p);
            }
            Journal.Noter("mise à jour : la version " + version + (finie ? " s'est arrêtée juste après l'accueil" : " s'est figée juste après l'accueil") + ", retour à la précédente");
            return false;
        }

        // L'accueil lui-même, pas p.Responding : Windows glisse parfois dans le programme une petite fenêtre à lui, qui répond toujours.
        static bool Repond(Process p)
        {
            IntPtr f = IntPtr.Zero, r;
            int processus;
            while ((f = FindWindowEx(IntPtr.Zero, f, null, "PC Facile")) != IntPtr.Zero)
            {
                GetWindowThreadProcessId(f, out processus);
                if (processus == p.Id) return SendMessageTimeout(f, 0, IntPtr.Zero, IntPtr.Zero, 2, 5000, out r) != IntPtr.Zero;   // 2 : ne pas attendre une fenêtre figée
            }
            return p.Responding;
        }

        static void Fermer(Process p)
        {
            try { p.Kill(); } catch { }
            try { p.WaitForExit(30000); } catch { }   // tant qu'elle n'est pas vraiment finie, elle tient le verrou « une seule copie »
        }

        static bool Essayer(string dossier, string[] args, out Process lancee)
        {
            lancee = null;
            string version = Path.GetFileName(dossier), compteur = Path.Combine(dossier, "essais.txt");
            int essais = 0;
            if (File.Exists(compteur) && !int.TryParse(File.ReadAllText(compteur).Trim(), out essais)) essais = 1;
            if (essais >= (File.Exists(Path.Combine(dossier, "confirmee.txt")) ? EssaisConfirmee : EssaisMax)) { Abandonner(dossier, essais + " démarrages ratés"); return false; }
            string repere = Path.Combine(dossier, "controlee.txt"), etat = Etat(dossier);
            if (essais > 0 || !File.Exists(Path.Combine(dossier, "confirmee.txt")) || !File.Exists(repere) || File.ReadAllText(repere) != etat)
            {
                string raison = Controler(dossier);
                if (raison != null) { Abandonner(dossier, raison); return false; }
                File.WriteAllText(repere, etat);
            }
            File.WriteAllText(compteur, (essais + 1).ToString());   // sans pouvoir compter (disque plein), on ne tente rien : l'exception fait passer à la suivante, sinon au programme installé

            string nomSignal = @"Local\DIS21-PcFacile-Vivante-" + Guid.NewGuid().ToString("N");
            using (EventWaitHandle signal = new EventWaitHandle(false, EventResetMode.ManualReset, nomSignal))
            {
                ProcessStartInfo depart = new ProcessStartInfo(Path.Combine(dossier, NomExe), "--lancee \"" + nomSignal + "\"" + Suite(args));
                depart.UseShellExecute = false;
                depart.WorkingDirectory = Actions.DossierInstallation;
                uint avant = SetErrorMode(0x8003);   // si elle plante, pas de fenêtre technique de Windows devant la personne
                try
                {
                    Process p = Process.Start(depart);
                    for (int tour = 0; tour < attenteAccueil / 100; tour++)   // des tours, pas l'horloge : le temps passé en veille ne compte pas
                    {
                        if (signal.WaitOne(100)) { lancee = p; return true; }
                        if (p.HasExited) { Journal.Noter("mise à jour : la version " + version + " s'est arrêtée au démarrage (code " + p.ExitCode + "), retour à la précédente"); return false; }
                    }
                    if (signal.WaitOne(0)) { lancee = p; return true; }
                    Fermer(p);
                    Journal.Noter("mise à jour : la version " + version + " n'a pas affiché l'accueil, retour à la précédente");
                    return false;
                }
                catch (Exception ex) { Journal.Noter("mise à jour : la version " + version + " ne se lance pas (" + ex.Message + "), retour à la précédente"); return false; }
                finally { SetErrorMode(avant); }
            }
        }

        // Relire tout le programme à chaque allumage coûte cher sur un disque lent. Une version qui a déjà servi n'est relue en
        // entier que si ses fichiers ont changé ou si son dernier démarrage a raté ; elle se recontrôle elle-même un peu plus tard (Surveiller). La signature garde
        // de ce qui vient d'Internet ; quelqu'un qui peut écrire dans ce dossier peut de toute façon remplacer le programme installé.
        static string Etat(string dossier)
        {
            string etat = "";
            foreach (string nom in new string[] { NomExe, NomSignature })
            {
                FileInfo f = new FileInfo(Path.Combine(dossier, nom));
                etat += f.Exists ? f.Length + " " + f.LastWriteTimeUtc.Ticks + " " : "absent ";
            }
            return etat;
        }

        // Programme installé d'avant la 3.2 : il ne sait pas s'arrêter quand Windows le lance en secours.
        static bool AvantTache(string programme)
        {
            FileVersionInfo v = FileVersionInfo.GetVersionInfo(programme);
            return new Version(v.FileMajorPart, v.FileMinorPart) < new Version(3, 2);
        }

        static bool Abandonnee(string dossier) { return File.Exists(Path.Combine(dossier, "abandonnee.txt")); }

        static void Abandonner(string dossier, string raison)
        {
            Journal.Noter("mise à jour : version " + Path.GetFileName(dossier) + " abandonnée, " + raison);
            try { File.WriteAllText(Path.Combine(dossier, "abandonnee.txt"), raison, Encoding.UTF8); } catch { }
        }

        // ------------------------------------------------------------ dans la nouvelle version : dire que tout va bien

        // L'accueil est affiché : le programme installé, qui attendait, peut s'arrêter.
        public static void AccueilAffiche(string nomSignal)
        {
            if (nomSignal == null) return;
            try { using (EventWaitHandle signal = EventWaitHandle.OpenExisting(nomSignal)) signal.Set(); } catch { }
            System.Windows.Forms.Timer minuterie = new System.Windows.Forms.Timer();   // sur le fil de l'écran : un écran figé ne se confirme pas
            minuterie.Interval = attenteConfirmation;
            minuterie.Tick += delegate { minuterie.Dispose(); Confirmer(); };
            minuterie.Start();
        }

        // Elle tient debout (une minute, ou fermée normalement) : ce démarrage ne compte pas comme raté.
        public static volatile bool EnPanne;

        public static void Confirmer()
        {
            try
            {
                if (EnPanne || !Installee || Meme(Ici, Principal)) return;
                string dossier = Path.GetDirectoryName(Ici), marque = Path.Combine(dossier, "confirmee.txt");
                File.Delete(Path.Combine(dossier, "essais.txt"));
                if (File.Exists(marque)) return;
                File.WriteAllText(marque, DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
                Journal.Noter("mise à jour : la version " + Programme.Version + " est en service");
            }
            catch { }
        }

        // ------------------------------------------------------------ chercher une nouvelle version

        public static void Surveiller(Reglages reglages)
        {
            if (!Installee) return;
            Thread fil = new Thread(delegate ()
            {
                Thread.Sleep(attenteVerification);   // laisser PC Facile démarrer tranquillement
                try { Nettoyer(); } catch { }
                try { if (Reglages.DossierEssai == null) Demarrage.Completer(CheminDurable, Rangee && AvantTache(Principal) ? Ici : CheminDurable); } catch (Exception ex) { Journal.Noter("démarrage : " + ex.Message); }
                try
                {
                    string ici = Path.GetDirectoryName(Ici), raison = Rangee ? Controler(ici) : null;
                    if (raison != null) Abandonner(ici, raison);
                }
                catch { }   // fichier occupé : la prochaine fois
                string dernier = "";
                while (true)
                {
                    int pause = 1;   // heures
                    try
                    {
                        if (reglages.MajAuto && Echue(Path.Combine(DossierVersions, "derniere-verification.txt"), IntervalleJours)) Chercher(false);
                        dernier = "";
                    }
                    catch (Exception ex)
                    {
                        pause = 6;
                        if (ex.Message != dernier) Journal.Noter("mise à jour : " + ex.Message);
                        dernier = ex.Message;
                    }
                    Thread.Sleep(pause * 3600000);
                }
            });
            fil.IsBackground = true;
            fil.Priority = ThreadPriority.BelowNormal;
            fil.Start();
        }

        // La dernière vérification est-elle assez vieille ? Une date dans l'avenir (pile de l'horloge usée) ne compte pas.
        public static bool Echue(string repere, int jours)
        {
            DateTime derniere;
            if (!File.Exists(repere) || !DateTime.TryParse(File.ReadAllText(repere).Trim(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out derniere)) return true;
            double age = (DateTime.UtcNow - derniere.ToUniversalTime()).TotalDays;
            return age >= jours || age < -0.1;
        }

        // Cherche et range la version la plus récente. « toutDeSuite » : demandé par le technicien, sans attendre les trois jours,
        // et en redonnant sa chance à une version abandonnée. Renvoie la phrase à lui montrer ; une panne lève une exception.
        public static string Chercher(bool toutDeSuite)
        {
            lock (verrou)
            {
                System.Net.ServicePointManager.SecurityProtocol |= (System.Net.SecurityProtocolType)3072;   // TLS 1.2
                object[] publiees = new JavaScriptSerializer().DeserializeObject(Encoding.UTF8.GetString(MiseAJourUblock.Lire(adresseVersions, 2 * 1024 * 1024))) as object[];
                if (publiees == null) throw new InvalidDataException("liste des versions illisible");

                List<Dictionary<string, object>> candidates = new List<Dictionary<string, object>>();
                foreach (object element in publiees)
                {
                    Dictionary<string, object> v = element as Dictionary<string, object>;
                    if (v == null || MiseAJourUblock.Vrai(v, "draft") || MiseAJourUblock.Vrai(v, "prerelease")) continue;
                    string numero = Numero(v);
                    if (!EstVersion(numero) || Moteur.Comparer(numero, Programme.Version) <= 0) continue;
                    DateTime publiee;
                    if (!DateTime.TryParse(MiseAJourUblock.Texte(v, "published_at"), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out publiee)) continue;
                    if (!toutDeSuite && (DateTime.UtcNow - publiee).TotalDays < DelaiJours) continue;
                    candidates.Add(v);
                }
                candidates.Sort(delegate (Dictionary<string, object> a, Dictionary<string, object> b) { return Moteur.Comparer(Numero(b), Numero(a)); });

                string reponse = null;
                foreach (Dictionary<string, object> v in candidates)
                {
                    string numero = Numero(v), dossier = Path.Combine(DossierVersions, numero);
                    if (Directory.Exists(dossier))
                    {
                        if (Abandonnee(dossier) && !toutDeSuite) continue;
                        if (!Abandonnee(dossier) && Controler(dossier) == null)
                        {
                            if (toutDeSuite) { demandee = numero; File.Delete(Path.Combine(dossier, "essais.txt")); }   // le technicien redonne sa chance à une version qui a raté des démarrages
                            reponse = "La version " + numero + " est prête : elle servira au prochain démarrage de PC Facile.";
                            break;
                        }
                    }
                    string raison = Ranger(v, numero, dossier);
                    if (raison == null)
                    {
                        if (toutDeSuite) demandee = numero;
                        Journal.Noter("mise à jour : version " + numero + " prête, elle servira au prochain démarrage (en service : " + Programme.Version + ")");
                        reponse = "La version " + numero + " est prête : elle servira au prochain démarrage de PC Facile.";
                        break;
                    }
                    Journal.Noter("mise à jour : version " + numero + " refusée, " + raison);
                    if (reponse == null) reponse = "La version " + numero + " est publiée, mais refusée : " + raison + ".";
                }
                Directory.CreateDirectory(DossierVersions);
                File.WriteAllText(Path.Combine(DossierVersions, "derniere-verification.txt"), DateTime.UtcNow.ToString("o"));
                return reponse ?? "PC Facile est à jour (version " + Programme.Version + ").";
            }
        }

        // Télécharge une version, la contrôle et la range. Renvoie la raison d'un refus ; null si elle est prête.
        static string Ranger(Dictionary<string, object> v, string numero, string dossier)
        {
            string exe = null, sig = null, debut = adresseFichiers + MiseAJourUblock.Texte(v, "tag_name") + "/";
            object[] fichiers = v.ContainsKey("assets") ? v["assets"] as object[] : null;
            foreach (object f in fichiers ?? new object[0])
            {
                Dictionary<string, object> fichier = f as Dictionary<string, object>;
                if (fichier == null) continue;
                string url = MiseAJourUblock.Texte(fichier, "browser_download_url"), nom = MiseAJourUblock.Texte(fichier, "name");
                if (!url.StartsWith(debut, StringComparison.Ordinal)) continue;
                if (nom == NomExe) exe = url;
                if (nom == NomSignature) sig = url;
            }
            if (exe == null) return "programme absent de la publication";
            if (sig == null) return "signature absente de la publication";

            byte[] signature = MiseAJourUblock.Lire(sig, 10000);
            string empreinte;
            string raison = LireSignature(Encoding.UTF8.GetString(signature), numero, out empreinte);
            if (raison != null) return raison;   // inutile de télécharger la suite

            string provisoire = dossier + ".tmp";
            if (Directory.Exists(provisoire)) Directory.Delete(provisoire, true);
            Directory.CreateDirectory(provisoire);
            try
            {
                Ecrire(Path.Combine(provisoire, NomExe), MiseAJourUblock.Lire(exe, TailleMax));
                Ecrire(Path.Combine(provisoire, NomSignature), signature);
                raison = Controler(provisoire, numero);
                if (raison != null) return raison;
                for (int essai = 1; ; essai++)   // un antivirus peut encore tenir le programme ouvert : Windows refuse alors de renommer le dossier
                {
                    try
                    {
                        if (Directory.Exists(dossier)) Directory.Delete(dossier, true);
                        Directory.Move(provisoire, dossier);
                        return null;
                    }
                    catch (Exception ex)
                    {
                        if (essai >= 30 || !(ex is IOException || ex is UnauthorizedAccessException)) throw;
                        Thread.Sleep(1000);
                    }
                }
            }
            finally { try { if (Directory.Exists(provisoire)) Directory.Delete(provisoire, true); } catch { } }
        }

        public static void Ecrire(string fichier, byte[] octets)
        {
            using (FileStream flux = new FileStream(fichier, FileMode.Create, FileAccess.Write))
            {
                flux.Write(octets, 0, octets.Length);
                flux.Flush(true);   // vraiment sur le disque, avant de compter dessus
            }
        }

        // ------------------------------------------------------------ la signature

        static string Controler(string dossier) { return Controler(dossier, Path.GetFileName(dossier)); }

        // Le programme rangé dans ce dossier est-il bien celui que DIS21 a signé, avec ce numéro ? Null si oui, sinon la raison.
        static string Controler(string dossier, string numero)
        {
            string exe = Path.Combine(dossier, NomExe), sig = Path.Combine(dossier, NomSignature), empreinte;
            if (!File.Exists(exe) || !File.Exists(sig)) return "fichier manquant";
            string raison = LireSignature(File.ReadAllText(sig, Encoding.UTF8), numero, out empreinte);
            if (raison != null) return raison;
            using (SHA256 sha = SHA256.Create())
            using (FileStream flux = File.OpenRead(exe))
                if (Hexa(sha.ComputeHash(flux)) != empreinte) return "programme différent de celui qui a été signé";
            if (Moteur.Comparer(FileVersionInfo.GetVersionInfo(exe).FileVersion, numero) != 0) return "numéro de version inattendu";
            return null;
        }

        // Fichier .sig, écrit par signer.ps1 : trois lignes, version=, sha256= et signature=.
        // La signature porte sur le numéro ET l'empreinte : une ancienne version ne peut pas être republiée sous un numéro plus grand.
        static string LireSignature(string texte, string numero, out string empreinte)
        {
            empreinte = "";
            Match m = Regex.Match(texte, @"^\uFEFF?version=(\d+\.\d+\.\d+)\r?\nsha256=([0-9a-f]{64})\r?\nsignature=([A-Za-z0-9+/=]+)\s*$");
            if (!m.Success) return "signature illisible";
            if (m.Groups[1].Value != numero) return "signature faite pour la version " + m.Groups[1].Value;
            empreinte = m.Groups[2].Value;
            byte[] cle = Marque.Ressource("cle-maj.xml");
            if (cle == null) return "clé publique absente du programme";
            try
            {
                using (RSA rsa = RSA.Create())
                {
                    rsa.FromXmlString(Encoding.UTF8.GetString(cle).TrimStart('\uFEFF'));
                    byte[] message = Encoding.UTF8.GetBytes("PC Facile\n" + numero + "\n" + empreinte);
                    return rsa.VerifyData(message, Convert.FromBase64String(m.Groups[3].Value), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1) ? null : "signature fausse";
                }
            }
            catch (Exception) { return "signature illisible"; }
        }

        static string Hexa(byte[] octets)
        {
            StringBuilder hex = new StringBuilder();
            foreach (byte o in octets) hex.Append(o.ToString("x2"));
            return hex.ToString();
        }

        static bool EstVersion(string n) { return Regex.IsMatch(n, @"^\d{1,4}\.\d{1,4}\.\d{1,4}$"); }

        static string Numero(Dictionary<string, object> v)
        {
            string tag = MiseAJourUblock.Texte(v, "tag_name");
            return tag.StartsWith("v") ? tag.Substring(1) : "";
        }

        // ------------------------------------------------------------ rangement

        // On garde la version qui tourne, celles qui sont plus récentes, et la précédente au cas où. Le reste s'en va.
        static void Nettoyer()
        {
            if (!Directory.Exists(DossierVersions)) return;
            lock (verrou)
            {
                string installee = File.Exists(Principal) ? FileVersionInfo.GetVersionInfo(Principal).FileVersion : "0";
                string precedente = null;
                foreach (string d in Directory.GetDirectories(DossierVersions))
                {
                    string v = Path.GetFileName(d);
                    if (EstVersion(v) && !Abandonnee(d) && Moteur.Comparer(v, Programme.Version) < 0 && Moteur.Comparer(v, installee) > 0 && (precedente == null || Moteur.Comparer(v, precedente) > 0)) precedente = v;
                }
                foreach (string d in Directory.GetDirectories(DossierVersions))
                {
                    string v = Path.GetFileName(d);
                    if (Meme(d, Path.GetDirectoryName(Ici)) || v == precedente) continue;
                    if (EstVersion(v) && Moteur.Comparer(v, Programme.Version) > 0)
                    {
                        if (Abandonnee(d)) try { File.Delete(Path.Combine(d, NomExe)); } catch { }   // on ne garde que le souvenir de l'échec
                        continue;
                    }
                    try { Directory.Delete(d, true); } catch { }
                }
            }
        }

        static string demandee;   // version que le technicien vient de chercher lui-même

        // La case vient d'être décochée : une version arrivée toute seule et pas encore en service ne doit plus prendre la main.
        public static void Retenir()
        {
            if (!Installee) return;
            Thread fil = new Thread(delegate ()   // à part : une recherche est peut-être en cours. Il finit même si PC Facile est quitté aussitôt.
            {
                try
                {
                    lock (verrou)
                    {
                        if (!Directory.Exists(DossierVersions)) return;
                        foreach (string d in Disponibles(Programme.Version))
                            if (Path.GetFileName(d) != demandee) try { Directory.Delete(d, true); } catch { }
                        File.Delete(Path.Combine(DossierVersions, "derniere-verification.txt"));   // recochée, la recherche reprend sans attendre une semaine
                    }
                }
                catch { }
            });
            fil.Start();
        }

        // Le technicien vient d'installer un programme à la main : c'est lui qui doit démarrer, pas une version rangée avant.
        public static void Oublier()
        {
            if (!Directory.Exists(DossierVersions)) return;
            foreach (string d in Directory.GetDirectories(DossierVersions)) try { Directory.Delete(d, true); } catch { }
            try { File.Delete(Path.Combine(DossierVersions, "derniere-verification.txt")); } catch { }
        }
    }
}
