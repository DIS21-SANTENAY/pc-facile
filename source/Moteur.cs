// Le moteur web intégré (WebView2, le moteur d'Edge présent sur Windows 10 et 11).
// Ses trois bibliothèques sont rangées dans PcFacile.exe : au premier lancement, elles sont
// déposées dans %LOCALAPPDATA%\DIS21\PC Facile\webview2\<version> (dans %TEMP% en démonstration),
// puis chargées depuis là. Si quelque chose manque, PC Facile ouvre le navigateur habituel.

using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Dis21.PcFacile
{
    static class Moteur
    {
        public const string Version = "1.0.4314.35";
        public static bool Pret;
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
        public static void Preparer()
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
                Pret = Verifier(dossier);
            }
            catch { Pret = false; }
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
