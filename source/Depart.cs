// Démarrer en premier, et vite.
//
// Windows 11 attend que le poste soit calme avant de lancer les programmes de la clé Run : 80 secondes mesurées
// sur un PC lent. PC Facile demande donc aussi au Planificateur de tâches de le lancer dès l'ouverture de session.
// La clé Run reste en secours : son lancement, plus tardif, s'arrête aussitôt si PC Facile est déjà là (--demarrage).
//
// Rien ici ne doit utiliser System.Windows.Forms ni System.Drawing : sur un disque lent, les charger prend de longues
// secondes, et l'écran d'attente sert justement à ne pas laisser la personne devant un bureau vide pendant ce temps.

using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace Dis21.PcFacile
{
    // Le démarrage avec Windows : la tâche et la clé Run.
    static class Demarrage
    {
        public const string Argument = "--demarrage";
        const string CleRun = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string CleApprouves = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        const string Nom = "PC Facile";

        // Une tâche par personne : elles sont rangées ensemble pour tout le poste. Le numéro du compte, et pas son nom : il ne
        // change pas quand on renomme le compte, sinon l'ancienne tâche resterait sans qu'on puisse la retirer.
        static string NomTache { get { return Nom + " " + WindowsIdentity.GetCurrent().User.Value; } }

        static string Commande(string programme) { return "\"" + programme + "\" " + Argument; }

        static string LireRun()
        {
            try { using (RegistryKey cle = Registry.CurrentUser.OpenSubKey(CleRun)) return cle == null ? null : cle.GetValue(Nom) as string; }
            catch { return null; }
        }

        // Vrai si quelqu'un l'a désactivé dans « Applications de démarrage » de Windows : on respecte ce choix. Windows ne
        // l'applique qu'à la clé Run : pour la tâche, c'est à PC Facile de s'arrêter (Main) et de la retirer (Completer).
        public static bool Desactive()
        {
            try
            {
                using (RegistryKey cle = Registry.CurrentUser.OpenSubKey(CleApprouves))
                {
                    byte[] etat = cle == null ? null : cle.GetValue(Nom) as byte[];
                    return etat != null && etat.Length > 0 && (etat[0] & 1) == 1;
                }
            }
            catch { return false; }
        }

        public static bool Actif() { return !Desactive() && (LireRun() != null || LireTache() != null); }

        // Lève une exception si la clé Run est refusée. La tâche, elle, n'est qu'un gain de temps : un refus est noté, sans plus.
        public static void Regler(bool actif, string programme)
        {
            using (RegistryKey cle = Registry.CurrentUser.CreateSubKey(CleRun))
            {
                if (actif) cle.SetValue(Nom, Commande(programme));
                else if (cle.GetValue(Nom) != null) cle.DeleteValue(Nom);
            }
            if (actif)   // demandé ici : une désactivation plus ancienne, faite dans Windows, ne compte plus
                try { using (RegistryKey cle = Registry.CurrentUser.OpenSubKey(CleApprouves, true)) if (cle != null) cle.DeleteValue(Nom, false); } catch { }
            try
            {
                if (actif) PoserTache(programme);
                else if (LireTache() != null) Dossier().DeleteTask(NomTache, 0);
            }
            catch (Exception ex)
            {
                Journal.Noter("démarrage : tâche " + (actif ? "refusée, PC Facile démarrera avec les autres programmes" : "non retirée") + " (" + ex.Message + ")");
                if (!actif) throw;
            }
        }

        // Un poste installé avant la 3.2 n'a que la clé Run : on lui ajoute la tâche, sans repasser chez le client.
        // Si le démarrage automatique est coupé, dans PC Facile ou dans Windows, la tâche est retirée.
        // « secours » : le programme de la clé Run une fois la tâche posée. Un programme installé en 3.1 ne connaît pas
        // --demarrage et ramènerait l'accueil devant la personne une minute après l'allumage : la version en service le remplace.
        public static void Completer(string programme, string secours)
        {
            if (LireRun() == null || Desactive())
            {
                if (LireTache() == null) return;
                Dossier().DeleteTask(NomTache, 0);
                Journal.Noter("démarrage : coupé dans Windows, tâche retirée");
                return;
            }
            bool posee = string.Equals(LireTache(), programme, StringComparison.OrdinalIgnoreCase);
            if (!posee)
            {
                Regler(true, programme);
                posee = LireTache() != null;
                if (posee) Journal.Noter("démarrage : PC Facile se lancera désormais dès l'ouverture de session");
            }
            string voulue = Commande(posee ? secours : programme);
            if (LireRun() != voulue) using (RegistryKey cle = Registry.CurrentUser.CreateSubKey(CleRun)) cle.SetValue(Nom, voulue);
        }

        // « Quitter PC Facile » juste après l'allumage : le lancement de secours de Windows, plus tardif, ne doit pas le rouvrir.
        // Gardé jusqu'à la fermeture de session seulement (clé volatile), avec l'heure d'ouverture pour ne jamais gêner la suivante.
        const string CleQuitte = @"Software\DIS21-PcFacile-Quitte";
        public static void NoterQuitte()
        {
            try
            {
                if (Programme.Demo || Reglages.DossierEssai != null) return;
                using (RegistryKey cle = Registry.CurrentUser.CreateSubKey(CleQuitte, RegistryKeyPermissionCheck.Default, RegistryOptions.Volatile)) cle.SetValue("session", Ouverture().ToString());
            }
            catch { }
        }
        public static bool DejaQuitte()
        {
            try
            {
                long ouverture = Ouverture();
                using (RegistryKey cle = Registry.CurrentUser.OpenSubKey(CleQuitte)) return ouverture > 0 && cle != null && (cle.GetValue("session") as string) == ouverture.ToString();
            }
            catch { return false; }
        }

        static dynamic Dossier()
        {
            dynamic service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
            service.Connect();
            return service.GetFolder("\\");
        }

        // Le programme lancé par la tâche, ou null s'il n'y en a pas.
        static string LireTache()
        {
            try { return Convert.ToString(Dossier().GetTask(NomTache).Definition.Actions[1].Path).Trim('"'); }
            catch { return null; }
        }

        static void PoserTache(string programme)
        {
            dynamic service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
            service.Connect();
            string moi = WindowsIdentity.GetCurrent().User.Value;
            dynamic t = service.NewTask(0);
            t.RegistrationInfo.Author = "DIS21";
            t.RegistrationInfo.Description = "Ouvre PC Facile dès l'ouverture de session de " + Environment.UserName + ". Se règle dans PC Facile : « Démarrer PC Facile avec Windows ».";
            t.Principal.UserId = moi;
            t.Principal.LogonType = 3;    // la session ouverte, sans mot de passe
            t.Principal.RunLevel = 0;     // sans droits d'administrateur
            dynamic d = t.Triggers.Create(9);   // à l'ouverture de session...
            d.UserId = moi;                     // ... de cette personne seulement
            t.Settings.Priority = 4;      // sinon Windows le fait passer après les autres (7)
            t.Settings.DisallowStartIfOnBatteries = false;
            t.Settings.StopIfGoingOnBatteries = false;
            t.Settings.ExecutionTimeLimit = "PT0S";   // jamais arrêté au bout de trois jours
            t.Settings.MultipleInstances = 0;         // PC Facile sait déjà ne s'ouvrir qu'une fois
            dynamic a = t.Actions.Create(0);
            a.Path = programme;
            a.Arguments = Argument;
            a.WorkingDirectory = Path.GetDirectoryName(programme);
            service.GetFolder("\\").RegisterTaskDefinition(NomTache, t, 6, null, null, 3);   // 6 : crée ou remplace
        }

        // ------------------------------------------------------------ l'ouverture de session

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct InfoSession
        {
            public int Etat, Session, a, b, c, d, e, f;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Station;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 17)] public string Domaine;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 21)] public string Personne;
            public long Connexion, Deconnexion, DerniereSaisie, Ouverture, Maintenant;
        }
        [DllImport("wtsapi32.dll", CharSet = CharSet.Unicode)]
        static extern bool WTSQuerySessionInformationW(IntPtr serveur, int session, int genre, out IntPtr donnees, out int taille);
        [DllImport("wtsapi32.dll")]
        static extern void WTSFreeMemory(IntPtr donnees);

        // L'heure d'ouverture de la session ; 0 si Windows ne la dit pas.
        static long Ouverture()
        {
            IntPtr p; int taille;
            if (!WTSQuerySessionInformationW(IntPtr.Zero, -1, 24, out p, out taille)) return 0;
            try { return Math.Max(0, ((InfoSession)Marshal.PtrToStructure(p, typeof(InfoSession))).Ouverture); }
            finally { WTSFreeMemory(p); }
        }

        // Secondes entre l'ouverture de la session et maintenant ; -1 si Windows ne le dit pas.
        public static double DepuisOuverture()
        {
            long ouverture = Ouverture();
            return ouverture == 0 ? -1 : (DateTime.UtcNow - DateTime.FromFileTimeUtc(ouverture)).TotalSeconds;
        }
    }

    // « Bonjour, PC Facile arrive » : une fenêtre toute simple de Windows, sur son propre fil, montrée avant de charger
    // le reste. Elle se ferme quand l'accueil est dessiné, au pire au bout de deux minutes.
    static class EcranAttente
    {
        delegate IntPtr Traitement(IntPtr f, uint message, IntPtr w, IntPtr l);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct Classe { public int Taille, Style; public Traitement Proc; public int a, b; public IntPtr Instance, Icone, Curseur, Fond; public string Menu, Nom; public IntPtr PetiteIcone; }
        [StructLayout(LayoutKind.Sequential)] struct Zone { public int G, H, D, B; }
        [StructLayout(LayoutKind.Sequential)] struct Dessin_ { public IntPtr Hdc; public int Effacer; public Zone R; public int a, b; [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)] public byte[] Reserve; }
        [StructLayout(LayoutKind.Sequential)] struct Msg { public IntPtr F; public uint M; public IntPtr W, L; public uint T; public int X, Y; public int P; }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern ushort RegisterClassExW(ref Classe c);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateWindowExW(int ex, string classe, string titre, int style, int x, int y, int l, int h, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr p);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr DefWindowProcW(IntPtr f, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr f);
        [DllImport("user32.dll")] static extern bool UpdateWindow(IntPtr f);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool PostMessageW(IntPtr f, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern void PostQuitMessage(int code);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetMessageW(out Msg m, IntPtr f, uint a, uint b);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr DispatchMessageW(ref Msg m);
        [DllImport("user32.dll")] static extern IntPtr SetTimer(IntPtr f, IntPtr id, uint ms, IntPtr proc);
        [DllImport("user32.dll")] static extern IntPtr BeginPaint(IntPtr f, out Dessin_ p);
        [DllImport("user32.dll")] static extern bool EndPaint(IntPtr f, ref Dessin_ p);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr f, out Zone r);
        [DllImport("user32.dll")] static extern int FillRect(IntPtr hdc, ref Zone r, IntPtr brosse);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int DrawTextW(IntPtr hdc, string t, int n, ref Zone r, uint format);
        [DllImport("user32.dll")] static extern bool DrawIconEx(IntPtr hdc, int x, int y, IntPtr icone, int l, int h, int etape, IntPtr brosse, int mode);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr LoadImageW(IntPtr instance, IntPtr nom, uint genre, int l, int h, uint options);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icone);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr LoadCursorW(IntPtr instance, IntPtr nom);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
        [DllImport("gdi32.dll")] static extern IntPtr CreateSolidBrush(int couleur);
        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateFontW(int h, int l, int e, int o, int graisse, uint i, uint s, uint b, uint jeu, uint p, uint c, uint q, uint f, string nom);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr hdc, IntPtr o);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32.dll")] static extern int SetTextColor(IntPtr hdc, int couleur);
        [DllImport("gdi32.dll")] static extern int SetBkMode(IntPtr hdc, int mode);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandleW(string nom);

        const int Fond = 0xfcf7f3, Marine = 0x5e3618, Gris = 0x6b5b4f;   // les couleurs de Marque.cs, en bleu-vert-rouge
        static readonly object verrou = new object();
        static Traitement traitement;   // gardé : Windows l'appelle tant que la fenêtre existe
        static IntPtr fenetre;
        static bool finie;

        // « patience » : rien n'est montré si l'accueil est là avant, pour ne pas faire clignoter un poste rapide.
        public static void Montrer(int patience)
        {
            Thread fil = new Thread(delegate ()
            {
                try { if (patience > 0) Thread.Sleep(patience); Afficher(); } catch { }
            });
            fil.IsBackground = true;
            fil.Start();
        }

        public static void Fermer()
        {
            lock (verrou)
            {
                finie = true;
                if (fenetre != IntPtr.Zero) PostMessageW(fenetre, 0x10, IntPtr.Zero, IntPtr.Zero);
            }
        }

        static void Afficher()
        {
            IntPtr instance = GetModuleHandleW(null);
            traitement = Traiter;
            Classe c = new Classe();
            c.Taille = Marshal.SizeOf(typeof(Classe));
            c.Proc = traitement;
            c.Instance = instance;
            c.Curseur = LoadCursorW(IntPtr.Zero, (IntPtr)32514);   // le sablier
            c.Nom = "PcFacileAttente";
            RegisterClassExW(ref c);
            lock (verrou)
            {
                if (finie) return;
                // toujours devant, absente de la barre des tâches, sans prendre la main au clavier
                fenetre = CreateWindowExW(0x08000088, c.Nom, "PC Facile", unchecked((int)0x90000000), 0, 0, GetSystemMetrics(0), GetSystemMetrics(1), IntPtr.Zero, IntPtr.Zero, instance, IntPtr.Zero);
            }
            if (fenetre == IntPtr.Zero) return;
            UpdateWindow(fenetre);
            SetTimer(fenetre, (IntPtr)1, 120000, IntPtr.Zero);
            Msg m;
            while (GetMessageW(out m, IntPtr.Zero, 0, 0) > 0) DispatchMessageW(ref m);
        }

        static IntPtr Traiter(IntPtr f, uint message, IntPtr w, IntPtr l)
        {
            if (message == 0x0F) { Peindre(f); return IntPtr.Zero; }
            if (message == 0x14) return (IntPtr)1;   // le fond est peint avec le reste
            if (message == 0x113) { DestroyWindow(f); return IntPtr.Zero; }
            if (message == 0x02) { lock (verrou) { fenetre = IntPtr.Zero; finie = true; } PostQuitMessage(0); return IntPtr.Zero; }
            return DefWindowProcW(f, message, w, l);
        }

        static void Peindre(IntPtr f)
        {
            Dessin_ p; Zone r;
            IntPtr hdc = BeginPaint(f, out p);
            GetClientRect(f, out r);
            IntPtr brosse = CreateSolidBrush(Fond);
            FillRect(hdc, ref r, brosse);
            DeleteObject(brosse);
            int h = r.B, cote = h / 6, milieu = r.D / 2;
            IntPtr icone = LoadImageW(GetModuleHandleW(null), (IntPtr)32512, 1, cote, cote, 0);
            if (icone != IntPtr.Zero) { DrawIconEx(hdc, milieu - cote / 2, h * 26 / 100, icone, cote, cote, 0, IntPtr.Zero, 3); DestroyIcon(icone); }
            SetBkMode(hdc, 1);
            Ecrire(hdc, "Bonjour", h / 13, 600, Marine, r, h * 48 / 100);
            Ecrire(hdc, "PC Facile arrive, patientez un instant.", h / 26, 400, Gris, r, h * 60 / 100);
            EndPaint(f, ref p);
        }

        static void Ecrire(IntPtr hdc, string texte, int hauteur, int graisse, int couleur, Zone r, int y)
        {
            IntPtr police = CreateFontW(-hauteur, 0, 0, 0, graisse, 0, 0, 0, 1, 0, 0, 5, 0, "Segoe UI"), avant = SelectObject(hdc, police);
            SetTextColor(hdc, couleur);
            r.H = y;
            DrawTextW(hdc, texte, -1, ref r, 0x801 | 0x20);   // centré, sur une ligne, sans soulignement
            SelectObject(hdc, avant);
            DeleteObject(police);
        }
    }
}
