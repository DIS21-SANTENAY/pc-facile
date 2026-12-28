// Le moteur web intégré (WebView2, le moteur d'Edge présent sur Windows 10 et 11).
// Ses trois bibliothèques sont rangées dans PcFacile.exe : au premier lancement, elles sont
// déposées dans %LOCALAPPDATA%\DIS21\PC Facile\webview2\<version> (dans %TEMP% en démonstration),
// puis chargées depuis là. Si quelque chose manque, PC Facile ouvre le navigateur habituel.

using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace Dis21.PcFacile
{
    static class Moteur
    {
        public const string Version = "1.0.4314.35";
        // uBlock Origin Lite (extension GPL 3, rangée telle quelle dans le programme : source/ublock).
        public const string VersionUblock = "2026.1127.1828";
        public static bool SansUblock;
        static bool pret;
        static Task preparation = Task.FromResult(0);
        // Interroger le moteur d'Edge prend jusqu'à quatre secondes juste après l'allumage : c'est fait en arrière-plan.
        public static bool Fini { get { return preparation.IsCompleted; } }
        // Attend la fin de la préparation. Vrai si le navigateur intégré peut servir.
        public static bool Pret { get { preparation.Wait(); return pret; } }
        public static Task UblockPret = Task.FromResult(0);
        public static string DossierUblock;   // null si l'extension n'a pas pu être préparée
        static string dossier;

        public static string DossierDonnees
        {
            get
            {
                string racine = Programme.Demo
                    ? Path.Combine(Path.GetTempPath(), "PcFacile-demo")
                    : Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DIS21"), "PC Facile");
                return Path.Combine(racine, "navigateur");
            }
        }

        // À appeler au tout début du programme, avant toute utilisation de WebView2.
        public static void Preparer() { preparation = Task.Run((Action)Charger); }

        static void Charger()
        {
            try
            {
                string racine = Programme.Demo
                    ? Path.Combine(Path.GetTempPath(), "PcFacile-demo")
                    : Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DIS21"), "PC Facile");
                dossier = Path.Combine(Path.Combine(racine, "webview2"), Version);
                Directory.CreateDirectory(dossier);

                string architecture = (Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE") ?? "").ToUpperInvariant();
                string chargeur = architecture == "ARM64" ? "arm64" : (Environment.Is64BitProcess ? "x64" : "x86");
                Deposer("Microsoft.Web.WebView2.Core.dll", "Microsoft.Web.WebView2.Core.dll");
                Deposer("Microsoft.Web.WebView2.WinForms.dll", "Microsoft.Web.WebView2.WinForms.dll");
                Deposer("WebView2Loader-" + chargeur + ".dll", "WebView2Loader.dll");

                AppDomain.CurrentDomain.AssemblyResolve += delegate (object s, ResolveEventArgs e)
                {
                    string nom = new AssemblyName(e.Name).Name;
                    if (!nom.StartsWith("Microsoft.Web.WebView2", StringComparison.OrdinalIgnoreCase)) return null;
                    string chemin = Path.Combine(dossier, nom + ".dll");
                    return File.Exists(chemin) ? Assembly.LoadFrom(chemin) : null;
                };
                bool trouve = Verifier(dossier);
                // En arrière-plan : décompresser uBlock prend plusieurs secondes au premier lancement, et
                // l'accueil doit s'afficher tout de suite. Le navigateur attend cette tâche s'il est ouvert avant.
                if (trouve && !SansUblock) UblockPret = Task.Run(delegate { PreparerUblock(racine); });
                pret = trouve;
            }
            catch { pret = false; }
        }

        // uBlock Origin Lite : chaque version vit dans ublock\<version>, avec un fichier valide.txt une fois
        // complète. La version rangée dans le programme y est décompressée au premier lancement ; celles
        // téléchargées par MiseAJourUblock s'y ajoutent. La plus récente des versions valides est utilisée.
        static void PreparerUblock(string racine)
        {
            try
            {
                Racine = racine;
                string dossierUblock = Path.Combine(racine, "ublock");
                string integree = Path.Combine(dossierUblock, VersionUblock);
                if (!File.Exists(Path.Combine(integree, "valide.txt")))
                {
                    byte[] octets = Marque.Ressource("ublock.zip");
                    if (octets != null) InstallerVersion(octets, integree);
                }
                string meilleure = null;
                foreach (string candidat in Directory.GetDirectories(dossierUblock))
                {
                    string version = Path.GetFileName(candidat);
                    if (!File.Exists(Path.Combine(candidat, "valide.txt")) || !File.Exists(Path.Combine(candidat, "manifest.json"))) continue;
                    if (meilleure == null || Comparer(version, meilleure) > 0) meilleure = version;
                }
                if (meilleure == null) return;
                VersionUblockActive = meilleure;
                DossierUblock = Path.Combine(dossierUblock, meilleure);
            }
            catch { DossierUblock = null; }
        }

        public static string Racine;               // dossier des données de PC Facile sur ce poste
        public static string VersionUblockActive;  // version d'uBlock utilisée par le navigateur

        // Décompresse une archive d'uBlock dans « cible », en passant par un dossier provisoire, puis
        // pose valide.txt. Les chemins qui sortiraient du dossier sont ignorés.
        public static void InstallerVersion(byte[] archiveZip, string cible)
        {
            string provisoire = cible + ".tmp";
            if (Directory.Exists(provisoire)) Directory.Delete(provisoire, true);
            using (MemoryStream flux = new MemoryStream(archiveZip))
            using (System.IO.Compression.ZipArchive archive = new System.IO.Compression.ZipArchive(flux))
            {
                string base_ = Path.GetFullPath(provisoire) + Path.DirectorySeparatorChar;
                foreach (System.IO.Compression.ZipArchiveEntry entree in archive.Entries)
                {
                    string chemin = Path.GetFullPath(Path.Combine(provisoire, entree.FullName));
                    if (!chemin.StartsWith(base_, StringComparison.OrdinalIgnoreCase)) continue;
                    if (entree.FullName.EndsWith("/")) { Directory.CreateDirectory(chemin); continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(chemin));
                    using (Stream source = entree.Open())
                    using (FileStream fichier = File.Create(chemin)) source.CopyTo(fichier);
                }
            }
            File.WriteAllText(Path.Combine(provisoire, "valide.txt"), DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            if (Directory.Exists(cible)) Directory.Delete(cible, true);
            Directory.Move(provisoire, cible);
        }

        // Compare deux numéros de version d'uBlock (2026.1127.1828) partie par partie.
        public static int Comparer(string a, string b)
        {
            string[] pa = (a ?? "").Split('.'), pb = (b ?? "").Split('.');
            for (int i = 0; i < Math.Max(pa.Length, pb.Length); i++)
            {
                long x = 0, y = 0;
                if (i < pa.Length) long.TryParse(pa[i], out x);
                if (i < pb.Length) long.TryParse(pb[i], out y);
                if (x != y) return x < y ? -1 : 1;
            }
            return 0;
        }

        // Méthode à part : WebView2 n'est chargé qu'ici, une fois le chargement préparé ci-dessus.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static bool Verifier(string chemin)
        {
            try { return Navigateur.Initialiser(chemin); }
            catch { return false; }
        }

        static void Deposer(string ressource, string fichier)
        {
            string cible = Path.Combine(dossier, fichier);
            byte[] octets = Marque.Ressource(ressource);
            if (octets == null) throw new FileNotFoundException(ressource);
            if (File.Exists(cible) && new FileInfo(cible).Length == octets.Length) return;
            File.WriteAllBytes(cible, octets);
        }
    }
}
