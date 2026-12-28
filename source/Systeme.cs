// Petits services du poste : le journal pour le technicien, la connexion à Internet, l'imprimante,
// et les fenêtres laissées ouvertes par la personne.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Dis21.PcFacile
{
    // Journal du technicien : journal.txt, à côté des réglages (dans %TEMP% en démonstration).
    // On n'y écrit ni adresse visitée, ni recherche, ni nom de papier.
    static class Journal
    {
        static readonly object verrou = new object();

        public static string DossierDemo { get { return Path.Combine(Path.GetTempPath(), "PcFacile-demo"); } }

        public static void Noter(string texte)
        {
            try
            {
                lock (verrou)
                {
                    string dossier = Programme.Demo ? DossierDemo : Reglages.Dossier;
                    Directory.CreateDirectory(dossier);
                    string fichier = Path.Combine(dossier, "journal.txt");
                    if (File.Exists(fichier) && new FileInfo(fichier).Length > 200000) File.Delete(fichier);
                    File.AppendAllText(fichier, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + texte + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch { }
        }
    }

    static class Connexion
    {
        public static bool Coupee;   // essais : --sans-internet fait comme si la box était débranchée

        // Internet répond-il ? N'importe quelle réponse compte, même une erreur du site.
        // À appeler hors du fil de l'interface : jusqu'à une dizaine de secondes quand tout est coupé.
        public static bool EstLa()
        {
            if (Coupee) return false;
            return Repond("https://www.dis21.fr/") || Repond("http://www.msftconnecttest.com/connecttest.txt");
        }

        static bool Repond(string adresse)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;   // TLS 1.2
                HttpWebRequest requete = (HttpWebRequest)WebRequest.Create(adresse);
                requete.Method = "HEAD";
                requete.UserAgent = "PcFacile";
                requete.Timeout = 5000;
                requete.AllowAutoRedirect = false;
                using (requete.GetResponse()) return true;
            }
            catch (WebException ex)
            {
                if (ex.Response == null) return false;
                ex.Response.Close();
                return true;
            }
            catch { return false; }
        }
    }

    static class Imprimante
    {
        // Nom de l'imprimante par défaut, ou null s'il n'y a pas de vraie imprimante (« Imprimer en PDF »,
        // XPS, OneNote et la télécopie ne sortent aucune feuille).
        public static string ParDefaut()
        {
            if (Programme.Demo) return "Canon TS5350";
            try
            {
                PrinterSettings p = new PrinterSettings();
                if (!p.IsValid || string.IsNullOrEmpty(p.PrinterName)) return null;
                if (Regex.IsMatch(p.PrinterName, @"\bPDF\b|XPS|OneNote|\bFax\b|copie", RegexOptions.IgnoreCase)) return null;
                return p.PrinterName;
            }
            catch { return null; }
        }

        // Nom court à montrer : « \\SERVEUR\Canon TS5350 series » devient « Canon TS5350 ».
        public static string NomCourt(string nom)
        {
            int barre = nom.LastIndexOf('\\');
            if (barre >= 0 && barre < nom.Length - 1) nom = nom.Substring(barre + 1);
            return Regex.Replace(nom, @"\s*(series|\(.*\)|PCL.*|PS|Printer)\s*$", "", RegexOptions.IgnoreCase).Trim();
        }

        // Une photo par feuille, aussi grande que possible, dans le bon sens.
        public static void Photo(string chemin)
        {
            using (Bitmap image = Fichiers.ChargerImage(chemin, 3000, 3000))
            using (PrintDocument document = new PrintDocument())
            {
                if (image == null) throw new InvalidDataException("image illisible");
                document.DocumentName = "Photo";
                document.PrintController = new StandardPrintController();   // pas de petite fenêtre « Impression en cours »
                document.DefaultPageSettings.Landscape = image.Width > image.Height;
                document.PrintPage += delegate (object s, PrintPageEventArgs e)
                {
                    RectangleF place = e.PageSettings.PrintableArea;
                    float l = e.PageSettings.Landscape ? place.Height : place.Width, h = e.PageSettings.Landscape ? place.Width : place.Height;
                    float k = Math.Min(l / image.Width, h / image.Height);
                    e.Graphics.DrawImage(image, (l - image.Width * k) / 2, (h - image.Height * k) / 2, image.Width * k, image.Height * k);
                    e.HasMorePages = false;
                };
                document.Print();
            }
        }
    }

    class FenetreOuverte
    {
        public IntPtr Poignee;
        public string Titre;       // dit simplement : « Lettre à la mairie », « Mes mails »
        public string Programme;   // nom du programme, sans .exe
        public string Classe;      // genre de fenêtre, pour reconnaître un dossier de l'Explorateur
    }

    // Les fenêtres des autres programmes, telles que la personne les voit dans la barre des tâches.
    static class Fenetres
    {
        delegate bool Visite(IntPtr fenetre, IntPtr parametre);
        [DllImport("user32.dll")] static extern bool EnumWindows(Visite visite, IntPtr parametre);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr f);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr f);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr f, uint relation);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] static extern int GetWindowLong(IntPtr f, int indice);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr f, StringBuilder texte, int longueur);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr f, StringBuilder texte, int longueur);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr f, out uint processus);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr f, int commande);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr f);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr f);
        [DllImport("user32.dll")] static extern bool MoveWindow(IntPtr f, int x, int y, int l, int h, bool redessiner);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr f, int attribut, out int valeur, int taille);

        static readonly string[] AIgnorer = {
            "PcFacile", "TextInputHost", "ShellExperienceHost", "SearchHost", "SearchApp", "StartMenuExperienceHost",
            "LockApp", "AssistanceDIS21", "ISLAlwaysOnTray", "ISLLight" };

        public static List<FenetreOuverte> Lister()
        {
            return Programme.Demo ? new List<FenetreOuverte>() : Toutes();
        }

        // Pour les leçons, qui se font aussi en démonstration.
        public static bool Reduite(FenetreOuverte f) { return IsIconic(f.Poignee); }
        public static bool Agrandie(FenetreOuverte f) { return IsZoomed(f.Poignee); }
        public static bool Devant(FenetreOuverte f) { return GetForegroundWindow() == f.Poignee; }
        public static void Reduire(FenetreOuverte f) { ShowWindow(f.Poignee, 6); }

        public static void Placer(FenetreOuverte f, Rectangle r)
        {
            if (IsZoomed(f.Poignee) || IsIconic(f.Poignee)) ShowWindow(f.Poignee, 9);
            MoveWindow(f.Poignee, r.X, r.Y, r.Width, r.Height, true);
        }

        // Vrai si c'est le bureau ou la barre des tâches qui a la main, pas la fenêtre d'un programme.
        public static bool BureauDevant()
        {
            StringBuilder classe = new StringBuilder(100);
            GetClassName(GetForegroundWindow(), classe, 100);
            string c = classe.ToString();
            return c.Length == 0 || c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd";
        }

        public static string ProgrammeDevant()
        {
            try
            {
                uint processus;
                GetWindowThreadProcessId(GetForegroundWindow(), out processus);
                using (Process p = Process.GetProcessById((int)processus)) return p.ProcessName;
            }
            catch { return ""; }
        }

        public static List<FenetreOuverte> Toutes()
        {
            List<FenetreOuverte> liste = new List<FenetreOuverte>();
            uint nous = (uint)Process.GetCurrentProcess().Id;
            try
            {
                EnumWindows(delegate (IntPtr f, IntPtr p)
                {
                    try
                    {
                        if (!IsWindowVisible(f) || GetWindow(f, 4) != IntPtr.Zero) return true;     // 4 : fenêtre propriétaire
                        if ((GetWindowLong(f, -20) & 0x80) != 0) return true;                        // fenêtre outil
                        int cachee;
                        if (DwmGetWindowAttribute(f, 14, out cachee, 4) == 0 && cachee != 0) return true;   // application Windows endormie
                        StringBuilder titre = new StringBuilder(300), classe = new StringBuilder(100);
                        if (GetWindowText(f, titre, 300) == 0) return true;
                        GetClassName(f, classe, 100);
                        string c = classe.ToString();
                        if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd") return true;
                        uint processus;
                        GetWindowThreadProcessId(f, out processus);
                        if (processus == nous) return true;
                        string programme = "";
                        using (Process proc = Process.GetProcessById((int)processus)) programme = proc.ProcessName;
                        foreach (string ignore in AIgnorer) if (programme.Equals(ignore, StringComparison.OrdinalIgnoreCase)) return true;
                        FenetreOuverte trouvee = new FenetreOuverte();
                        trouvee.Poignee = f;
                        trouvee.Programme = programme;
                        trouvee.Classe = c;
                        trouvee.Titre = Simplifier(titre.ToString(), programme);
                        liste.Add(trouvee);
                    }
                    catch { }
                    return true;
                }, IntPtr.Zero);
            }
            catch { }
            return liste;
        }

        // « Lettre à la mairie.docx - Word » devient « Lettre à la mairie ».
        public static string Simplifier(string titre, string programme)
        {
            string p = (programme ?? "").ToLowerInvariant();
            if (p == "thunderbird" || p == "outlook" || p == "olk") return "Mes mails";
            string t = (titre ?? "").Trim().TrimStart('*').Trim();
            string[] morceaux = Regex.Split(t, " [-\u2013\u2014|] ");
            if (morceaux.Length > 1) t = morceaux[0].Trim();
            t = Regex.Replace(t, @"\.(docx?|odt|rtf|txt|xlsx?|ods|pdf|pptx?|jpe?g|png)$", "", RegexOptions.IgnoreCase).Replace('_', ' ').Trim();
            if (Regex.IsMatch(t, @"^(Document|Sans nom)\s?\d*$", RegexOptions.IgnoreCase)) t = "Une lettre sans nom";
            if (t.Length == 0) t = (titre ?? "").Trim();
            return t.Length > 30 ? t.Substring(0, 28).TrimEnd() + "..." : t;
        }

        public static FenetreOuverte Trouver(string cheminProgramme)
        {
            string nom = "";
            try { nom = Path.GetFileNameWithoutExtension(cheminProgramme ?? ""); } catch { }
            if (nom.Length == 0) return null;
            foreach (FenetreOuverte f in Lister()) if (f.Programme.Equals(nom, StringComparison.OrdinalIgnoreCase)) return f;
            return null;
        }

        public static void Ramener(FenetreOuverte f)
        {
            if (IsIconic(f.Poignee)) ShowWindow(f.Poignee, 9);   // 9 : restaurer
            SetForegroundWindow(f.Poignee);
        }
    }
}
