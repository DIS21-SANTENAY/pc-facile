// Les leçons, côté rouages : le contenu (lecons.json, rangé dans le programme), les étapes déjà faites
// (lecons.txt, à côté des réglages), le dossier « Mon cahier d'essai » où tout peut se défaire, et le petit
// guide qui reste au bord de l'écran quand la personne s'exerce dans le vrai Windows.
//
// Le guide regarde seulement si le geste est fait (une fenêtre réduite, un dossier créé...). Il ne lit rien
// de ce qui est écrit, n'agit jamais à la place de la personne et ne supprime aucun de ses fichiers.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Dis21.PcFacile
{
    class ReponseLecon
    {
        public string texte = "", explication = "";
        public bool juste;
    }

    // Une carte de jeu : ce qu'elle montre, ce qui va avec, et ce que l'on en apprend.
    class CarteJeu
    {
        public string texte = "", reponse = "", icone = "", explication = "";
    }

    class EtapeLecon
    {
        public string type = "lire", titre = "", texte = "", dessin = "", exercice = "", texteAttendu = "", bravo = "", aide = "", ouvrir = "", controle = "";
        public List<ReponseLecon> choix = new List<ReponseLecon>();
        public string scene = "";                               // jeux : l'écran dessiné ou l'image du puzzle
        public int niveau = 1;
        public List<string> paniers = new List<string>();
        public List<CarteJeu> cartes = new List<CarteJeu>();
    }

    class ModuleLecon
    {
        public string id = "", theme = "", titre = "", sousTitre = "", icone = "";
        public int minutes;
        public List<EtapeLecon> etapes = new List<EtapeLecon>();
    }

    // Le cours sur le clavier : un livret PDF de DIS21, rangé dans le programme, à lire à l'écran ou à imprimer.
    static class CoursClavier
    {
        public const string Titre = "Le clavier, pas à pas", AideMemoire = "L'aide-mémoire du clavier";
        public const int Pages = 32;   // à revoir si le PDF change

        // Pose le PDF (le livret, ou sa page d'aide-mémoire seule) sur le poste, et le remplace quand une nouvelle version du programme en apporte un autre.
        public static Papier Preparer(bool aideMemoire)
        {
            string titre = aideMemoire ? AideMemoire : Titre;
            string dossier = Programme.Demo ? Journal.DossierDemo : Reglages.DossierEssai ?? Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DIS21"), "PC Facile");
            string chemin = Path.Combine(Path.Combine(dossier, "cours"), titre + ".pdf");
            byte[] octets = Marque.Ressource(aideMemoire ? "aide-memoire-clavier.pdf" : "cours-clavier.pdf");
            if (!Pareil(chemin, octets))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(chemin));
                File.WriteAllBytes(chemin, octets);
            }
            Papier p = new Papier();
            p.Chemin = chemin;
            p.Nom = titre;
            p.Date = DateTime.Now;
            p.Cours = true;
            return p;
        }

        static bool Pareil(string chemin, byte[] octets)
        {
            if (!File.Exists(chemin) || new FileInfo(chemin).Length != octets.Length) return false;
            byte[] la = File.ReadAllBytes(chemin);
            for (int i = 0; i < la.Length; i++) if (la[i] != octets[i]) return false;
            return true;
        }
    }

    static class Lecons
    {
        // Les thèmes de la page Apprendre : identifiant, titre, ce qu'on y trouve, dessin.
        public static readonly string[][] Themes = {
            new string[] { "base", "Premiers pas", "La souris, le clavier, les fenêtres", "souris" },
            new string[] { "papiers", "Papiers et photos", "Ranger, retrouver, imprimer", "documents" },
            new string[] { "internet", "Internet", "Chercher, lire, télécharger", "internet" },
            new string[] { "mails", "Les mails", "Lire, répondre, joindre une photo", "mail" },
            new string[] { "securite", "En sécurité", "Reconnaître les pièges", "cle" },
            new string[] { "quotidien", "Tous les jours", "Achats, démarches, visio", "maison" },
            new string[] { "jeux", "Les jeux", "S'exercer en s'amusant", "jeux" } };

        public static List<ModuleLecon> DuTheme(string theme) { return Modules.FindAll(delegate (ModuleLecon m) { return m.theme == theme; }); }

        // Celle qu'elle avait commencée, sinon la première qu'elle n'a pas faite. Les jeux ne sont jamais « à faire ».
        public static ModuleLecon Conseillee
        {
            get
            {
                return Modules.Find(delegate (ModuleLecon m) { return Reprise(m) > 0; })
                    ?? Modules.Find(delegate (ModuleLecon m) { return m.theme != "jeux" && !Finie(m); });
            }
        }

        static List<ModuleLecon> modules;
        static readonly HashSet<string> finies = new HashSet<string>();
        static readonly Dictionary<string, int> commencees = new Dictionary<string, int>();
        static string Fichier { get { return Path.Combine(Reglages.Dossier, "lecons.txt"); } }

        public static List<ModuleLecon> Modules
        {
            get
            {
                if (modules != null) return modules;
                try
                {
                    byte[] octets = Marque.Ressource("lecons.json");
                    JavaScriptSerializer lecteur = new JavaScriptSerializer();
                    lecteur.MaxJsonLength = 4000000;
                    modules = lecteur.Deserialize<List<ModuleLecon>>(new UTF8Encoding(false).GetString(octets).TrimStart('\uFEFF'));
                    foreach (ModuleLecon m in modules)
                        foreach (EtapeLecon e in m.etapes)
                        {
                            e.texte = Typographie(e.texte); e.bravo = Typographie(e.bravo); e.aide = Typographie(e.aide);
                            foreach (ReponseLecon c in e.choix) { c.texte = Typographie(c.texte); c.explication = Typographie(c.explication); }
                            foreach (CarteJeu c in e.cartes) { c.explication = Typographie(c.explication); if (e.exercice != "lettres") c.texte = Typographie(c.texte); if (e.exercice == "paires") c.reponse = Typographie(c.reponse); }
                        }
                }
                catch (Exception ex) { Journal.Noter("leçons illisibles : " + ex.Message); modules = new List<ModuleLecon>(); }
                if (!Programme.Demo)
                    try
                    {
                        if (File.Exists(Fichier))
                            foreach (string l in File.ReadAllLines(Fichier, Encoding.UTF8))
                            {
                                int n;
                                if (l.StartsWith("finie=")) finies.Add(l.Substring(6).Trim());
                                else if (l.StartsWith("etape=") && l.IndexOf(':') > 6 && int.TryParse(l.Substring(l.IndexOf(':') + 1), out n)) commencees[l.Substring(6, l.IndexOf(':') - 6)] = n;
                            }
                    }
                    catch (Exception ex) { Journal.Noter("avancement des leçons illisible : " + ex.Message); }
                return modules;
            }
        }



        // Un guillemet ou un point d'interrogation ne se retrouve pas seul en bout ou en début de ligne.
        // Espaces insécables : la ponctuation double, les numéros (36 46), les heures (14 h 12) et les prix ne se coupent pas en fin de ligne.
        public static string Typographie(string t) { return System.Text.RegularExpressions.Regex.Replace((t ?? "").Replace("« ", "«\u00A0"), @" (?=[»?!:;])|(?<=\d) (?=\d|h\b|euros?\b)|(?<=\d h) (?=\d)", "\u00A0"); }

        public static bool Finie(ModuleLecon m) { return finies.Contains(m.id); }

        // L'étape où elle s'était arrêtée, 0 sinon.
        public static int Reprise(ModuleLecon m)
        {
            int n;
            return commencees.TryGetValue(m.id, out n) && n > 0 && n < m.etapes.Count ? n : 0;
        }

        public static void Noter(ModuleLecon m, int etape, bool finie)
        {
            if (finie) { finies.Add(m.id); commencees.Remove(m.id); }
            else if (etape > 0) commencees[m.id] = etape;
            else commencees.Remove(m.id);
            if (Programme.Demo) return;
            StringBuilder t = new StringBuilder("# Leçons de PC Facile : celles qui sont finies, et l'étape où reprendre les autres\r\n");
            foreach (string f in finies) t.AppendLine("finie=" + f);
            foreach (KeyValuePair<string, int> c in commencees) t.AppendLine("etape=" + c.Key + ":" + c.Value);
            Reglages.EcrireSurement(Fichier, t.ToString());
        }

        // ------------------------------------------------------------ Mon cahier d'essai

        public const string NomCahier = "Mon cahier d'essai";
        public const string Liste = "Liste de courses", AJeter = "A jeter";
        public const string TexteListe = "Du pain\r\nDu beurre\r\nSix œufs\r\nUn chou-fleur\r\n", TexteAJeter = "Cette feuille ne sert à rien : elle est là pour apprendre à jeter.\r\n";

        // En démonstration, le cahier est dans le dossier temporaire : rien n'est ajouté à ses documents.
        public static string Cahier
        {
            get { return Path.Combine(Programme.Demo ? Journal.DossierDemo : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), NomCahier); }
        }

        // Remet les deux feuilles en place au début de la leçon. Seul un dossier vide, au nom proposé par la
        // leçon, est retiré : tout ce qu'elle a ajouté d'autre reste.
        public static void PreparerCahier()
        {
            try
            {
                Directory.CreateDirectory(Cahier);
                string liste = Path.Combine(Cahier, Liste + ".txt"), jeter = Path.Combine(Cahier, AJeter + ".txt");
                foreach (string d in Directory.GetDirectories(Cahier))
                {
                    string dedans = Path.Combine(d, Liste + ".txt"), nom = Path.GetFileName(d);
                    if (!File.Exists(liste) && File.Exists(dedans)) File.Move(dedans, liste);
                    if ((nom.Equals("Courses", StringComparison.CurrentCultureIgnoreCase) || nom.StartsWith("Nouveau dossier", StringComparison.CurrentCultureIgnoreCase)) && Directory.GetFileSystemEntries(d).Length == 0) Directory.Delete(d);
                }
                if (!File.Exists(liste)) File.WriteAllText(liste, TexteListe, new UTF8Encoding(true));
                if (!File.Exists(jeter)) File.WriteAllText(jeter, TexteAJeter, new UTF8Encoding(true));
            }
            catch (Exception ex) { Journal.Noter("cahier d'essai : " + ex.Message); }
        }
    }

    // Regarde si le geste demandé dans Windows est fait.
    class SuiviWindows
    {
        [ComImport, Guid("2246EA2D-CAEA-4444-A3C4-6DE827E44313"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IVisibilite
        {
            [PreserveSig] int SurEcran(IntPtr ecran, out int mode);
            [PreserveSig] int MenuDemarrer([MarshalAs(UnmanagedType.Bool)] out bool visible);
        }

        readonly EtapeLecon etape;
        readonly Rectangle place;             // où poser les fenêtres que PC Facile ouvre, à côté du guide
        DateTime debut = DateTime.Now;
        readonly HashSet<IntPtr> avant = new HashSet<IntPtr>(), reduitesAvant = new HashSet<IntPtr>();
        readonly HashSet<string> dossiersAvant = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        IntPtr cahier;                        // la fenêtre du cahier où se fait l'exercice
        bool ouvertParNous, devantAuDebut;
        int nombre, deSuite;
        public bool Pret;                     // ce qu'il fallait ouvrir est ouvert, on peut regarder
        public bool Impossible;               // le Bloc-notes manque sur certains ordinateurs : l'étape se passe

        public SuiviWindows(EtapeLecon etape, Rectangle place)
        {
            this.etape = etape;
            this.place = place;
            string c = etape.controle ?? "";
            try
            {
                bool notes = etape.ouvrir == "bloc-notes" || c == "bloc-notes-reduit" || c == "bloc-notes-agrandi" || c == "bloc-notes-ferme" || c == "bloc-notes-revenu";
                if (notes)
                {
                    List<FenetreOuverte> deja = BlocNotes();
                    if (deja.Count == 0) { ouvertParNous = true; Process.Start("notepad.exe"); }
                    else if (c != "bloc-notes-revenu") { Fenetres.Ramener(deja[0]); Fenetres.Placer(deja[0], place); }   // à côté du guide, qui cacherait sa croix
                }
                else if (DuCahier)
                {
                    if (!Directory.Exists(Lecons.Cahier)) Lecons.PreparerCahier();
                    Remettre(c);
                    FenetreOuverte deja = Dossiers().Find(delegate (FenetreOuverte f) { return f.Titre.StartsWith(Lecons.NomCahier); });
                    if (deja != null) { cahier = deja.Poignee; Fenetres.Ramener(deja); Fenetres.Placer(deja, place); }
                    else { ouvertParNous = true; Process.Start("explorer.exe", "\"" + Lecons.Cahier + "\""); }
                }
                else if (etape.ouvrir == "explorateur")
                {
                    List<FenetreOuverte> d = Dossiers();
                    if (d.Count > 0) { Fenetres.Ramener(d[0]); Fenetres.Placer(d[0], place); }
                    else Process.Start("explorer.exe");
                }
            }
            catch (Exception ex) { Impossible = true; Journal.Noter("leçon, ouverture : " + ex.Message); }
        }

        bool DuCahier { get { string c = etape.controle ?? ""; return etape.ouvrir == "cahier" || c == "dossier-cree" || c == "fichier-deplace" || c == "fichier-jete"; } }

        // Une étape refaite retrouve la feuille à ranger ou à jeter, sinon elle serait réussie sans rien faire.
        static void Remettre(string c)
        {
            string jeter = Path.Combine(Lecons.Cahier, Lecons.AJeter + ".txt"), liste = Path.Combine(Lecons.Cahier, Lecons.Liste + ".txt");
            if (c == "fichier-jete" && !File.Exists(jeter)) File.WriteAllText(jeter, Lecons.TexteAJeter, new UTF8Encoding(true));
            if (c != "fichier-deplace") return;
            foreach (string d in Directory.GetDirectories(Lecons.Cahier))
            {
                string dedans = Path.Combine(d, Lecons.Liste + ".txt");
                if (!File.Exists(liste) && File.Exists(dedans)) File.Move(dedans, liste);   // une copie rangée par elle reste où elle est
            }
            if (!File.Exists(liste)) File.WriteAllText(liste, Lecons.TexteListe, new UTF8Encoding(true));
            if (Directory.GetDirectories(Lecons.Cahier).Length == 0) Directory.CreateDirectory(Path.Combine(Lecons.Cahier, "Courses"));
        }

        // La fenêtre de l'exercice a été fermée par erreur : on la rouvre, l'étape reste possible.
        bool Rouvrir()
        {
            string c = etape.controle ?? "";
            List<FenetreOuverte> n = BlocNotes();
            // Une autre fenêtre du même genre peut être ouverte : c'est celle de l'exercice qui compte.
            bool notes = (c == "bloc-notes-reduit" && !n.Exists(delegate (FenetreOuverte x) { return !reduitesAvant.Contains(x.Poignee); }))
                || (c == "bloc-notes-revenu" && !n.Exists(delegate (FenetreOuverte x) { return reduitesAvant.Contains(x.Poignee); }))
                || (c == "bloc-notes-agrandi" && n.Count == 0);
            bool dossier = DuCahier && !Dossiers().Exists(delegate (FenetreOuverte x) { return x.Poignee == cahier || x.Titre.StartsWith(Lecons.NomCahier); });
            if (!notes && !dossier) return false;
            ouvertParNous = true; Pret = false; deSuite = 0; debut = DateTime.Now;
            avant.Clear(); reduitesAvant.Clear();
            if (dossier) Process.Start("explorer.exe", "\"" + Lecons.Cahier + "\"");
            else if (n.Count == 0) Process.Start("notepad.exe");   // sinon l'exercice continue avec celle qui reste
            return true;
        }

        static List<FenetreOuverte> BlocNotes() { return Fenetres.Toutes().FindAll(delegate (FenetreOuverte f) { return f.Programme.Equals("notepad", StringComparison.OrdinalIgnoreCase); }); }
        static List<FenetreOuverte> Dossiers() { return Fenetres.Toutes().FindAll(delegate (FenetreOuverte f) { return f.Classe == "CabinetWClass"; }); }
        bool DesNotes { get { return (etape.controle ?? "").StartsWith("bloc-notes") || etape.ouvrir == "bloc-notes"; } }

        void Commencer()
        {
            List<FenetreOuverte> f = DesNotes ? BlocNotes() : Dossiers();
            if (ouvertParNous)
            {
                FenetreOuverte neuve = DesNotes ? (f.Count > 0 ? f[0] : null) : f.Find(delegate (FenetreOuverte x) { return x.Titre.StartsWith(Lecons.NomCahier); });
                if (neuve == null && (DateTime.Now - debut).TotalSeconds < 15) return;   // le programme arrive
                if (neuve == null) { Impossible = true; return; }
                if (!DesNotes) cahier = neuve.Poignee;
                Fenetres.Placer(neuve, place); Fenetres.Ramener(neuve);
            }
            string c = etape.controle ?? "";
            // Déjà ouverte avant qu'elle ne le demande : on la range en bas, pour que son clic la fasse vraiment venir.
            bool aOuvrir = c == "explorateur-ouvert" || c == "bloc-notes-ouvert";
            if (aOuvrir && f.Exists(delegate (FenetreOuverte x) { return !Fenetres.Reduite(x); }) && (DateTime.Now - debut).TotalSeconds < 4)
            {
                foreach (FenetreOuverte x in f) if (!Fenetres.Reduite(x)) Fenetres.Reduire(x);
                return;   // on vérifie au prochain regard qu'elles y sont
            }
            if (c == "bloc-notes-revenu" && f.Count > 0 && !f.Exists(Fenetres.Reduite)) { Fenetres.Reduire(f[0]); reduitesAvant.Add(f[0].Poignee); }
            foreach (FenetreOuverte x in f) if (Fenetres.Reduite(x)) reduitesAvant.Add(x.Poignee);
            if (c == "bloc-notes-agrandi") foreach (FenetreOuverte x in f) if (Fenetres.Agrandie(x)) Fenetres.Placer(x, place);
            foreach (FenetreOuverte x in f) avant.Add(x.Poignee);
            nombre = f.Count;
            devantAuDebut = !aOuvrir && f.Exists(delegate (FenetreOuverte x) { return Fenetres.Devant(x); });
            if (Directory.Exists(Lecons.Cahier)) foreach (string d in Directory.GetDirectories(Lecons.Cahier)) dossiersAvant.Add(d);
            Pret = true;
        }

        // Appelé plusieurs fois par seconde. Vrai quand le geste est fait, vu deux fois de suite.
        public bool Fait()
        {
            try
            {
                if (!Pret) { Commencer(); return false; }
                bool vu = Voir();
                if (!vu && Rouvrir()) return false;
                deSuite = vu ? deSuite + 1 : 0;
                return deSuite >= 2;
            }
            catch (Exception ex) { Journal.Noter("leçon, contrôle : " + ex.Message); return false; }
        }

        bool Voir()
        {
            Predicate<FenetreOuverte> nouvelle = delegate (FenetreOuverte f) { return !avant.Contains(f.Poignee) || (!devantAuDebut && Fenetres.Devant(f)) || (reduitesAvant.Contains(f.Poignee) && !Fenetres.Reduite(f)); };
            switch (etape.controle ?? "")
            {
                case "demarrer-ouvert": return MenuDemarrerOuvert();
                case "bloc-notes-ouvert": return BlocNotes().Exists(nouvelle);
                case "explorateur-ouvert": return Dossiers().Exists(nouvelle);
                case "bloc-notes-agrandi": return BlocNotes().Exists(Fenetres.Agrandie);
                case "bloc-notes-reduit": return BlocNotes().Exists(delegate (FenetreOuverte x) { return Fenetres.Reduite(x) && !reduitesAvant.Contains(x.Poignee); });
                case "bloc-notes-revenu": return BlocNotes().Exists(delegate (FenetreOuverte x) { return !Fenetres.Reduite(x) && reduitesAvant.Contains(x.Poignee); });
                case "bloc-notes-ferme": return BlocNotes().Count < Math.Max(1, nombre);
                case "lettre-enregistree":
                    foreach (string d in new string[] { Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Lecons.Cahier })
                        if (Directory.Exists(d))
                            foreach (string f in Directory.GetFiles(d, "*.txt")) if (File.GetLastWriteTime(f) > debut) return true;
                    return false;
                case "dossier-cree":
                    foreach (string d in Directory.GetDirectories(Lecons.Cahier)) if (!dossiersAvant.Contains(d)) return true;
                    return false;
                case "fichier-deplace":
                    if (File.Exists(Path.Combine(Lecons.Cahier, Lecons.Liste + ".txt"))) return false;   // encore à sa place de départ
                    foreach (string d in Directory.GetDirectories(Lecons.Cahier)) if (File.Exists(Path.Combine(d, Lecons.Liste + ".txt"))) return true;
                    return false;
                case "fichier-jete": return Directory.Exists(Lecons.Cahier) && !File.Exists(Path.Combine(Lecons.Cahier, Lecons.AJeter + ".txt"));
            }
            return false;   // « manuel » : c'est elle qui dit que c'est fait
        }

        static bool MenuDemarrerOuvert()
        {
            string devant = Fenetres.ProgrammeDevant().ToLowerInvariant();
            if (devant == "startmenuexperiencehost" || devant == "searchhost" || devant == "searchapp") return true;
            try
            {
                object o = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("7E5FE3D9-985F-4908-91F9-EE19F9FD1514")));
                bool visible;
                bool ouvert = ((IVisibilite)o).MenuDemarrer(out visible) == 0 && visible;
                Marshal.ReleaseComObject(o);
                return ouvert;
            }
            catch { return false; }
        }
    }

    // Le petit guide. Comme le bouton Accueil, il ne prend jamais la main au clavier ; il se déplace à la souris.
    class GuideWindows : Form
    {
        readonly float kb, ktVoulu;
        float kt;
        readonly Timer regard = new Timer();
        readonly List<Zone> zones = new List<Zone>();
        readonly MethodInvoker suivant, revenir;
        EtapeLecon etape;
        SuiviWindows suivi;
        string entete = "";
        bool fait, aide, manuel, deplace, impossible;
        int survol = -1;
        Point prise;

        // « suivant » : l'étape est faite ou passée ; « revenir » : retour à la leçon dans PC Facile.
        public GuideWindows(float kb, float kt, MethodInvoker suivant, MethodInvoker revenir)
        {
            this.kb = kb; this.kt = ktVoulu = kt; this.suivant = suivant; this.revenir = revenir;
            Text = "Le guide de PC Facile";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.White;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            regard.Interval = 350;
            regard.Tick += delegate { Regarder(); };
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000 | 0x00000080 | 0x00000008;   // sans activation, fenêtre outil, toujours devant
                return cp;
            }
        }

        public EtapeLecon Etape { get { return etape; } }
        public bool Fait { get { return fait; } }

        public void Montrer(EtapeLecon e, string entete)
        {
            etape = e;
            this.entete = entete;
            fait = aide = impossible = false;
            manuel = e.controle == "manuel" || string.IsNullOrEmpty(e.controle);
            Mesurer();
            Rectangle zone = Screen.PrimaryScreen.WorkingArea;
            if (!Visible) { Location = new Point(zone.Right - Width - (int)(20 * kb), zone.Y + (int)(110 * kb)); Show(); }
            int marge = (int)(24 * kb);
            suivi = new SuiviWindows(e, new Rectangle(zone.X + marge, zone.Y + (int)(80 * kb), Math.Max(400, zone.Width - Width - 3 * marge), (int)(zone.Height * 0.78f)));
            regard.Start();
            Invalidate();
        }

        void Regarder()
        {
            if (etape == null || IsDisposed) return;
            if (fait || impossible) return;
            if (suivi.Impossible) { impossible = true; aide = false; Mesurer(); Invalidate(); return; }
            if (!suivi.Fait()) return;
            fait = true;
            aide = false;
            Mesurer();
            Invalidate();
        }

        // La hauteur suit le texte ; le guide garde son coin et reste dans l'écran.
        void Mesurer()
        {
            using (Graphics g = CreateGraphics())
            {
                Rectangle zone = Screen.PrimaryScreen.WorkingArea;
                kt = ktVoulu;
                int l = (int)(470 * kb), h = (int)Math.Ceiling(Dessiner(g, l, false));
                // Trop haut pour l'écran : le texte rétrécit un peu, les boutons et la croix des fenêtres restent visibles.
                while (h > zone.Height - (int)(60 * kb) - 8 && kt > 0.8f * kb) { kt *= 0.95f; h = (int)Math.Ceiling(Dessiner(g, l, false)); }
                Point p = Location;
                if (p.Y + h > zone.Bottom - 8) p.Y = Math.Max(zone.Y, zone.Bottom - 8 - h);
                SetBounds(p.X, p.Y, l, h);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Dessiner(e.Graphics, Width, true);
        }

        // Image du guide, pour les captures.
        public Bitmap Photographier(EtapeLecon e, string entete)
        {
            etape = e; this.entete = entete;
            manuel = e.controle == "manuel";
            Mesurer();
            Bitmap image = new Bitmap(Width, Height);
            using (Graphics g = Graphics.FromImage(image)) Dessiner(g, Width, true);
            return image;
        }

        float Dessiner(Graphics g, float l, bool vraiment)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            zones.Clear();
            float m = 26 * kb, y = 0, li = l - 2 * m, tete = 58 * kb;
            if (vraiment)
            {
                g.Clear(Color.White);
                using (SolidBrush b = new SolidBrush(fait ? Marque.Vert : Marque.Marine)) g.FillRectangle(b, 0, 0, l, tete);
            }
            float te = 20 * kt;
            while (te > 9 && g.MeasureString(entete, Marque.Titre(te, true)).Width > li) te -= 0.5f;   // une seule ligne : la bande n'en contient pas deux
            Ecrire(g, entete, Marque.Titre(te, true), Color.White, m, (tete - Marque.Titre(te, true).GetHeight(g)) / 2, li, vraiment);
            y = tete + 18 * kb;
            if (etape == null) return y;
            y += Ecrire(g, etape.titre, Marque.Titre(26 * kt, true), Marque.Marine, m, y, li, vraiment) + 8 * kb;
            string manque = "Cet ordinateur n'a pas ce qu'il faut pour cet essai, ou il tarde à s'ouvrir. Ce n'est pas votre faute : passez simplement à la suite.";
            y += Ecrire(g, impossible ? manque : fait && !string.IsNullOrEmpty(etape.bravo) ? etape.bravo : etape.texte, Marque.Texte(24 * kt, fait), fait ? Marque.Vert : Marque.Marine, m, y, li, vraiment) + 14 * kb;
            if (aide && !string.IsNullOrEmpty(etape.aide))
            {
                float hx = Ecrire(g, etape.aide, Marque.Texte(20 * kt, false), Marque.Marine, m + 14 * kb, y + 10 * kb, li - 28 * kb, false);
                if (vraiment) using (SolidBrush b = new SolidBrush(Marque.FondSurvol)) g.FillRectangle(b, m, y, li, hx + 20 * kb);
                Ecrire(g, etape.aide, Marque.Texte(20 * kt, false), Marque.Marine, m + 14 * kb, y + 10 * kb, li - 28 * kb, vraiment);
                y += hx + 34 * kb;
            }
            float hb = 62 * kb, e = 12 * kb;
            if (fait || impossible) { Bouton(g, new RectangleF(m, y, li, hb), fait ? "Continuer" : "Passer à la suite", true, suivant, vraiment); y += hb + e; }
            else if (manuel) { Bouton(g, new RectangleF(m, y, li, hb), "C'est fait", true, suivant, vraiment); y += hb + e; }
            else y += Ecrire(g, "Prenez votre temps. Ce panneau devient vert quand c'est réussi.", Marque.Texte(19 * kt, false), Marque.Gris, m, y, li, vraiment) + e;
            if (!fait && !impossible)
            {
                float lb = (li - e) / 2;
                if (!aide) Bouton(g, new RectangleF(m, y, lb, 52 * kb), "Un peu d'aide", false, delegate { aide = true; Mesurer(); Invalidate(); }, vraiment);
                else Bouton(g, new RectangleF(m, y, lb, 52 * kb), "Passer", false, suivant, vraiment);
                Bouton(g, new RectangleF(m + lb + e, y, lb, 52 * kb), "Arrêter là", false, revenir, vraiment);
                y += 52 * kb;
            }
            else y -= e;
            y += 24 * kb;
            if (vraiment) using (Pen p = new Pen(fait ? Marque.Vert : Marque.Marine, Math.Max(2f, 3 * kb))) g.DrawRectangle(p, p.Width / 2, p.Width / 2, l - p.Width, y - p.Width);
            return y;
        }

        static float Ecrire(Graphics g, string texte, Font f, Color c, float x, float y, float l, bool vraiment)
        {
            texte = Marque.Lier(g, texte, f, (int)l);
            float h = g.MeasureString(texte, f, (int)l).Height + 2;
            if (vraiment) using (SolidBrush b = new SolidBrush(c)) g.DrawString(texte, f, b, new RectangleF(x, y, l + 2, h + 4));
            return h;
        }

        void Bouton(Graphics g, RectangleF r, string titre, bool plein, MethodInvoker action, bool vraiment)
        {
            bool actif = zones.Count == survol;
            if (vraiment)
                using (GraphicsPath forme = Marque.Arrondi(r, 14 * kb))
                using (SolidBrush fond = new SolidBrush(plein ? (actif ? Marque.Marine : Marque.Bleu) : actif ? Marque.FondSurvol : Color.White))
                using (Pen bord = new Pen(plein ? Marque.Bleu : Marque.Marine, 2 * kb))
                using (SolidBrush encre = new SolidBrush(plein ? Color.White : Marque.Marine))
                using (StringFormat milieu = new StringFormat())
                {
                    milieu.Alignment = milieu.LineAlignment = StringAlignment.Center;
                    milieu.FormatFlags = StringFormatFlags.NoWrap;
                    g.FillPath(fond, forme);
                    g.DrawPath(bord, forme);
                    float t = (plein ? 25 : 21) * kt;
                    while (t > 10 && g.MeasureString(titre, Marque.Titre(t, true)).Width > r.Width - 16 * kb) t -= 1;
                    g.DrawString(titre, Marque.Titre(t, true), encre, r, milieu);
                }
            Zone z = new Zone();
            z.Cadre = r; z.Action = action;
            zones.Add(z);
        }

        int Sous(Point p)
        {
            for (int i = 0; i < zones.Count; i++) if (zones[i].Cadre.Contains(p)) return i;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (deplace) { Location = new Point(Left + e.X - prise.X, Top + e.Y - prise.Y); return; }
            int s = Sous(e.Location);
            if (s != survol) { survol = s; Cursor = s >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (survol >= 0) { survol = -1; Invalidate(); } }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left && Sous(e.Location) < 0) { deplace = true; prise = e.Location; } }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); deplace = false; }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            int s = Sous(e.Location);
            if (e.Button == MouseButtons.Left && s >= 0) { MethodInvoker a = zones[s].Action; survol = -1; a(); }
        }

        protected override void OnFormClosed(FormClosedEventArgs e) { regard.Stop(); regard.Dispose(); base.OnFormClosed(e); }
    }
}
