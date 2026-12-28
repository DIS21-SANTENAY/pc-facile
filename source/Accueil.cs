// L'écran d'accueil de PC Facile, en plein écran. Tout y est dessiné à la main (comme l'outil
// Assistance DIS21) pour garder de très grands boutons, des couleurs franches et aucun piège :
// un seul clic partout, pas de menu caché, pas de clic droit.
//
// Chaque page se dessine dans Dessiner(), qui sert aussi aux captures du mode démonstration.
//   Accueil.cs          navigation, accueil, aide de DIS21, J'ai un doute, Éteindre, éléments communs
//   AccueilInternet.cs  Mes pages, la barre d'Internet, les pannes, les messages des sites
//   AccueilFichiers.cs  Mes papiers, Mes photos, l'impression
//   AccueilCourrier.cs  Mes mails (lire, écrire, joindre) et Mon carnet
//   AccueilLecons.cs    Apprendre : les leçons, les exercices, et le passage vers Windows
//   Question.cs         l'unique écran où PC Facile pose une question

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Dis21.PcFacile
{
    enum Page { Accueil, Depart, Internet, Panne, Question, Papiers, Photos, Photo, Aide, Rappel, Doute, Eteindre, Arret,
                Courrier, Mail, Ecrire, Carnet, Personne, Fiche, Apprendre, Lecon }

    enum Allure { Plein, Contour, Discret, Inactif }

    class Zone
    {
        public RectangleF Cadre;
        public MethodInvoker Action;
    }

    partial class FenetreAccueil : Form
    {
        static readonly CultureInfo Francais = new CultureInfo("fr-FR");

        readonly Reglages reglages;
        readonly string poste;
        readonly bool islPresent;
        Page page = Page.Accueil;

        // Zones cliquables, recalculées à chaque dessin (dans l'ordre de la touche Tab).
        readonly List<Zone> zones = new List<Zone>();
        int survol = -1, selection = -1;
        bool clavier;                       // la sélection n'est montrée qu'après usage du clavier
        DateTime bloqueJusqua;              // anti double-clic : le même bouton n'ouvre pas deux fois
        Tuile derniereTuile;
        readonly System.Diagnostics.Stopwatch depuisPage = System.Diagnostics.Stopwatch.StartNew();   // temps passé sur la page

        string bulle = "";
        bool bulleImportante;               // reste jusqu'au prochain clic ou changement de page
        DateTime finBulle;
        string minuteAffichee = "";

        readonly TextBox champTelephone, champMessage;
        RectangleF cadreTelephone, cadreMessage;
        bool depuisDoute;                   // la demande de rappel vient de la page « J'ai un doute »
        bool douteDepuisInternet;           // la page douteuse est encore ouverte derrière
        bool douteDepuisMail;               // le doute porte sur le mail ouvert
        string etatEnvoi = "";              // "", "envoi", "ok", "erreur"
        string texteEnvoi = "";
        string resultatDoute = "";
        bool formatage;                     // le programme est en train d'espacer les chiffres du numéro
        List<FenetreOuverte> ouvertes = new List<FenetreOuverte>();
        DateTime prochainReleve, arretDemande;

        RectangleF cadreLogo;
        bool appuiLogo;
        DateTime debutAppuiLogo;
        bool reglagesOuverts, fermetureAutorisee;

        readonly System.Windows.Forms.Timer horloge = new System.Windows.Forms.Timer();
        BoutonAccueil flottant;

        readonly TextBox champRecherche;
        RectangleF cadreRecherche;

        float kb, kt;   // échelle de la mise en page, échelle du texte (taille choisie dans les réglages)

        [DllImport("user32.dll")]
        static extern bool SetForegroundWindow(IntPtr fenetre);
        [DllImport("user32.dll")]
        static extern bool BringWindowToTop(IntPtr fenetre);
        [DllImport("user32.dll")]
        static extern IntPtr SetFocus(IntPtr fenetre);
        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr fenetre, IntPtr processus);
        [DllImport("user32.dll")]
        static extern bool AttachThreadInput(uint fil, uint autreFil, bool rattacher);
        [DllImport("kernel32.dll")]
        static extern uint GetCurrentThreadId();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr fenetre, int message, IntPtr w, string l);

        public FenetreAccueil(Reglages r)
        {
            reglages = r;
            poste = Programme.Demo ? "PC-SALON" : Environment.MachineName;
            islPresent = Programme.Demo || Actions.IslPresent();
            fermetureAutorisee = Programme.Demo;

            Text = "PC Facile";
            Icon = Marque.Icone();
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = Screen.PrimaryScreen.Bounds;
            BackColor = Marque.Fond;
            KeyPreview = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            champTelephone = new TextBox();
            champTelephone.BorderStyle = BorderStyle.None;
            champTelephone.Visible = false;
            champTelephone.MaxLength = 30;
            champTelephone.KeyDown += ToucheTelephone;
            champTelephone.TextChanged += delegate { EspacerNumero(); if (etatEnvoi == "erreur") { etatEnvoi = ""; texteEnvoi = ""; Invalidate(); } };
            champMessage = new TextBox();
            champMessage.BorderStyle = BorderStyle.None;
            champMessage.Multiline = true;
            champMessage.Visible = false;
            champMessage.MaxLength = 1000;
            Controls.Add(champTelephone);
            Controls.Add(champMessage);

            champRecherche = new TextBox();
            champRecherche.BorderStyle = BorderStyle.None;
            champRecherche.Visible = false;
            champRecherche.MaxLength = 300;
            champRecherche.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Chercher(); } };
            champRecherche.HandleCreated += delegate { SendMessage(champRecherche.Handle, 0x1501, (IntPtr)1, "Écrivez ici ce que vous cherchez"); };
            champRecherche.MouseUp += delegate { if (champRecherche.SelectionLength == 0 && !rechercheTouchee) champRecherche.SelectAll(); rechercheTouchee = true; };
            champRecherche.LostFocus += delegate { rechercheTouchee = false; };
            Controls.Add(champRecherche);
            PreparerCourrier();
            PreparerLecons();

            horloge.Interval = 250;
            horloge.Tick += delegate { Tic(); };
            horloge.Start();

            flottant = new BoutonAccueil(this);
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += EcranChange;
            Mesurer(ClientSize.Width, ClientSize.Height);
        }

        bool rechercheTouchee;

        // Téléviseur branché, définition modifiée : la fenêtre suit l'écran.
        void EcranChange(object sender, EventArgs e)
        {
            try { if (IsHandleCreated && !IsDisposed) BeginInvoke(new MethodInvoker(delegate { Bounds = Screen.PrimaryScreen.Bounds; Invalidate(); })); } catch { }
        }

        void Mesurer(int W, int H)
        {
            kb = Math.Max(0.1f, Math.Min(W / 1600f, H / 900f));
            kt = kb * reglages.Facteur;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (reglages == null || champRecherche == null) return;
            Mesurer(ClientSize.Width, ClientSize.Height);
            AfficherInternet();
        }

        // ---------------------------------------------------------------- navigation

        public void Montrer() { Montrer(false); }

        // « memePage » : passer devant sans quitter la page où elle est.
        public void Montrer(bool memePage)
        {
            if (IsDisposed) return;
            if (InvokeRequired) { BeginInvoke(new MethodInvoker(delegate { Montrer(memePage); })); return; }
            if (memePage && Visible && WindowState != FormWindowState.Minimized) { PasserDevant(); return; }
            if (!Visible) Show();
            FermerGuide();
            surWindows = false;
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            if (page != Page.Rappel || etatEnvoi == "ok") AllerA(Page.Accueil);
            RegarderFenetres();
            TopMost = true; TopMost = false;   // passe devant les autres fenêtres
            Activate();
            PrendreLaMain();
        }

        // Windows refuse le premier plan à un programme lancé en arrière-plan : on se rattache
        // un instant à la fenêtre qui a la main pour pouvoir la prendre.
        [DllImport("user32.dll")]
        static extern IntPtr SendMessageTimeout(IntPtr f, uint message, IntPtr w, IntPtr l, uint options, uint delai, out IntPtr r);

        // Se rattacher à une fenêtre figée nous figerait avec elle, et c'est à l'allumage que les programmes se figent le plus.
        static bool Repond(IntPtr f) { IntPtr r; return SendMessageTimeout(f, 0, IntPtr.Zero, IntPtr.Zero, 2, 100, out r) != IntPtr.Zero; }

        void PrendreLaMain()
        {
            IntPtr devant = GetForegroundWindow();
            if (devant == Handle) return;
            uint filDevant = GetWindowThreadProcessId(devant, IntPtr.Zero), notreFil = GetCurrentThreadId();
            bool rattache = filDevant != 0 && filDevant != notreFil && Repond(devant) && AttachThreadInput(notreFil, filDevant, true);
            BringWindowToTop(Handle);
            SetForegroundWindow(Handle);
            SetFocus(Handle);   // sans cela, la fenêtre est devant mais le clavier ne lui parvient pas
            if (rattache) AttachThreadInput(notreFil, filDevant, false);
        }

        void PasserDevant()
        {
            TopMost = true; TopMost = false;
            PrendreLaMain();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            PasserDevant();
        }

        // ---------------------------------------------------------------- juste après l'allumage

        readonly System.Diagnostics.Stopwatch depuisOuverture = System.Diagnostics.Stopwatch.StartNew();
        readonly uint saisieAvant = DerniereSaisie();
        DateTime prochainRappel;
        bool suitePrete;

        [StructLayout(LayoutKind.Sequential)]
        struct Saisie { public int Taille; public uint Heure; }
        [DllImport("user32.dll")]
        static extern bool GetLastInputInfo(ref Saisie s);
        static uint DerniereSaisie()
        {
            Saisie s = new Saisie();
            s.Taille = 8;
            return GetLastInputInfo(ref s) ? s.Heure : 0;
        }

        // PC Facile s'affiche avant la barre des tâches, le bureau et les autres programmes, qui viennent ensuite se poser
        // dessus. Tant que la personne n'a touché ni souris ni clavier, il repasse devant ; ensuite, seulement devant le bureau.
        void ResterDevant(DateTime maintenant)
        {
            if (!Programme.AuDemarrage || depuisOuverture.Elapsed.TotalSeconds > 120 || maintenant < prochainRappel) return;
            if (surWindows || reglagesOuverts || WindowState == FormWindowState.Minimized || GetForegroundWindow() == Handle) return;
            if (DerniereSaisie() != saisieAvant && !Fenetres.BureauDevant()) return;
            prochainRappel = maintenant.AddSeconds(1);
            PasserDevant();
        }

        // Une fois l'accueil affiché : le moteur d'Internet et les bibliothèques de mail se chargent en arrière-plan.
        public void PreparerLaSuite()
        {
            if (suitePrete) return;
            bool mails = CompteMail.Existe;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                try { if (Moteur.Pret && mails) Bibliotheques.Charger("MimeKit", "MailKit"); } catch { }
                try { BeginInvoke(new MethodInvoker(FinirPreparation)); } catch (InvalidOperationException) { }
            });
        }

        // Un bouton choisi avant la fin : on le dit, et on attend.
        void FinirPreparation()
        {
            if (suitePrete) return;
            if (!Moteur.Fini) { Bulle("Un petit instant, l'ordinateur vient de s'allumer."); Update(); }
            bool pret = Moteur.Pret;
            suitePrete = true;
            ReglerBoite();
            if (pret) Invalidate();
        }

        void AllerA(Page nouvelle)
        {
            // La page web a disparu entre-temps (moteur arrêté) : on la rouvre, sinon Mes pages.
            if (nouvelle == Page.Internet && (navigateur == null || navigateur.Active == null))
            {
                string adresse = adresseARouvrir;
                adresseARouvrir = null;
                if (adresse != null && internetIntegre) { AllerSur(espaceARouvrir, adresse, true); return; }
                nouvelle = internetIntegre ? Page.Depart : Page.Accueil;
            }
            if (nouvelle == Page.Mail && (mailResume == null || (mailLu != null && (navigateur == null || !navigateur.AUnePage("courrier"))))) nouvelle = Page.Courrier;
            if (nouvelle != Page.Depart && nouvelle != Page.Question) enlever = false;
            if (nouvelle != Page.Papiers && nouvelle != Page.Photos && nouvelle != Page.Carnet && nouvelle != Page.Fiche) choixPourMail = false;
            if (nouvelle != Page.Doute && nouvelle != Page.Question) douteDepuisMail = false;
            if (page == Page.Ecrire) GarderBrouillon();
            Question enSuspens = nouvelle == Page.Question ? null : question;
            if (enSuspens != null) question = null;
            if (nouvelle == Page.Rappel && page != Page.Rappel && etatEnvoi != "envoi")
            {
                // Ce qu'elle avait commencé à écrire est encore là, tant que ce n'est pas parti.
                if (etatEnvoi == "ok" || champTelephone.Text.Length == 0) champTelephone.Text = reglages.TelephoneClient;
                if (etatEnvoi == "ok") champMessage.Text = "";
                etatEnvoi = ""; texteEnvoi = "";
            }
            if (nouvelle == Page.Doute && page != Page.Doute) resultatDoute = "";
            if (nouvelle != Page.Rappel) depuisDoute = depuisDoute && nouvelle == Page.Doute;
            if (page == Page.Photo && nouvelle != Page.Photo && nouvelle != Page.Question) LibererPhoto();
            page = nouvelle;
            bulle = ""; bulleImportante = false;
            survol = -1;
            selection = clavier ? 0 : -1;
            depuisPage.Reset(); depuisPage.Start();
            if (page == Page.Accueil || page == Page.Eteindre) RegarderFenetres();
            if (page == Page.Mail && navigateur != null) navigateur.EspaceActif = "courrier";
            AfficherInternet();
            champRecherche.Visible = page == Page.Depart || (page == Page.Internet && !LitUnPapier);
            champTelephone.Visible = champMessage.Visible = page == Page.Rappel && etatEnvoi != "ok" && etatEnvoi != "envoi";
            if (page == Page.Depart) champRecherche.Text = "";
            MontrerChampsCourrier();
            MontrerChampLecon();
            if (page == Page.Rappel) Saisir(champTelephone);
            else if (page == Page.Depart) Saisir(champRecherche);
            else if (page == Page.Ecrire) { if (champA.Visible) Saisir(champA.Text.Length == 0 ? champA : champTexte); }
            else if (page == Page.Fiche) Saisir(champNom);
            else if (page == Page.Lecon && champLecon.Visible) Saisir(champLecon);
            else ActiveControl = null;
            if (page == Page.Internet) SuivreRecherche();
            Invalidate();
            if (enSuspens != null && enSuspens.Abandon != null) enSuspens.Abandon();   // la page qui attendait reçoit « non »
            // La page est tombée en panne pendant qu'elle était ailleurs.
            if (page == Page.Internet && navigateur != null && navigateur.Active != null && navigateur.Active.EnPanne != null) MontrerPanne(navigateur.Active.EnPanne);
        }

        void Saisir(TextBox champ)
        {
            if (!IsHandleCreated) return;
            BeginInvoke(new MethodInvoker(delegate { if (champ.Visible) { champ.Focus(); champ.Select(champ.Text.Length, 0); if (champ.Multiline) champ.ScrollToCaret(); } }));
        }

        void Bulle(string texte) { Bulle(texte, false); }

        void Bulle(string texte, bool important)
        {
            bulle = texte;
            bulleImportante = important;
            finBulle = DateTime.Now.AddSeconds(7);
            Invalidate();
        }

        void Tic()
        {
            DateTime maintenant = DateTime.Now;
            string minute = maintenant.ToString("HH:mm");
            if (minute != minuteAffichee) { minuteAffichee = minute; if (page != Page.Internet && page != Page.Depart && page != Page.Photo && page != Page.Mail) Invalidate(); }
            if (bulle.Length > 0 && !bulleImportante && maintenant > finBulle) { bulle = ""; Invalidate(); }
            if (appuiLogo && (maintenant - debutAppuiLogo).TotalSeconds >= 3)
            {
                appuiLogo = false;
                OuvrirReglages();
                return;
            }
            // Sur l'accueil et avant d'éteindre, ce qui est resté ouvert est relu de temps en temps.
            if ((page == Page.Accueil || page == Page.Eteindre) && maintenant > prochainReleve && ContainsFocus) RegarderFenetres();
            // L'arrêt a été annulé (un programme l'a refusé, ou la personne) : on le dit et on repart.
            if (page == Page.Arret && (maintenant - arretDemande).TotalSeconds > 30)
            {
                AllerA(Page.Accueil);
                Bulle("L'ordinateur est resté allumé.", true);
            }
            ResterDevant(maintenant);
            TicInternet(maintenant);
            TicCourrier(maintenant);
        }

        void RegarderFenetres()
        {
            prochainReleve = DateTime.Now.AddSeconds(4);
            List<FenetreOuverte> liste = Fenetres.Lister();
            bool pareil = liste.Count == ouvertes.Count;
            for (int i = 0; pareil && i < liste.Count; i++) pareil = liste[i].Poignee == ouvertes[i].Poignee && liste[i].Titre == ouvertes[i].Titre;
            if (pareil) return;
            ouvertes = liste;
            Invalidate();
        }

        void Lancer(Tuile t)
        {
            if (t == derniereTuile && DateTime.Now < bloqueJusqua) return;
            derniereTuile = t;
            FinirPreparation();
            bloqueJusqua = DateTime.Now.AddSeconds(2.5);   // après l'attente : les clics faits pendant ce temps arrivent maintenant
            string cible = (t.Cible ?? "").Trim();
            string simple = cible.ToLowerInvariant();

            // « https://www.google.fr » : l'ancien réglage du bouton Internet, encore présent sur les postes installés.
            if (simple == "internet:" || (t.Icone == "internet" && System.Text.RegularExpressions.Regex.IsMatch(simple, @"^https?://(www\.)?google\.[a-z.]+/?$"))) { OuvrirInternet(); return; }
            if (PagesGardees.EstAdresse(cible) && internetIntegre) { OuvrirSite(t, cible); return; }
            if (simple == "dossier:documents") { OuvrirPapiers(); return; }
            if (simple == "dossier:images" || simple == "dossier:photos") { OuvrirPhotos(); return; }
            if (simple == "mail:auto") { if (CourrierIci) OuvrirCourrier(); else OuvrirMails(t); return; }
            if (simple == "carnet:") { OuvrirCarnet(Page.Accueil); return; }
            if (simple == "apprendre:") { themeVu = ""; AllerA(Page.Apprendre); return; }
            if (simple == "windows:") { ProposerWindows(); return; }
            LancerProgramme(cible, "« " + t.Libelle + " » arrive, patientez un instant.");
        }

        // Ouvre un programme, ou le ramène devant s'il est déjà ouvert.
        void LancerProgramme(string cible, string annonce)
        {
            if (Programme.Demo) { Bulle("Mode démonstration : un autre programme s'ouvrirait ici."); return; }
            FenetreOuverte deja = cible.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? Fenetres.Trouver(cible) : null;
            if (deja != null) { Bulle("C'était déjà ouvert, le voici."); Fenetres.Ramener(deja); return; }
            string erreur;
            bool ouvert = Actions.Ouvrir(cible, out erreur);
            bloqueJusqua = DateTime.Now.AddSeconds(2.5);   // de même pour ceux faits pendant l'ouverture
            if (ouvert) { Bulle(annonce); return; }
            Journal.Noter("un bouton ne s'ouvre pas : " + erreur);
            Bulle("Ce bouton ne répond pas. Appelez DIS21 au " + Marque.Telephone + ".", true);
        }

        void OuvrirMails(Tuile t)
        {
            string programme = Actions.MessagerieAuto();
            if (programme != null) { LancerProgramme(programme, "Vos mails arrivent, patientez un instant."); return; }
            Question q = new Question();
            q.Icone = "mail";
            q.Titre = "Vos mails ne sont pas encore installés ici";
            q.Texte = "Ce n'est pas une panne et rien n'est perdu. DIS21 s'en occupe avec vous.";
            q.Ajouter("Me faire rappeler", "", "telephone", Allure.Plein, delegate { AllerA(Page.Rappel); });
            q.Ajouter("Revenir à l'accueil", "", "maison", Allure.Contour, delegate { AllerA(Page.Accueil); });
            Demander(q);
        }

        // Ferme la page douteuse pour de bon : la vue est détruite, on ne peut plus y revenir.
        void FermerPageInquietante()
        {
            if (douteDepuisInternet && navigateur != null && navigateur.Active != null)
            {
                navigateur.FermerDessus();
                resultatDoute = "C'est fait. La page est fermée et ne reviendra pas.";
            }
            else
            {
                // Depuis l'accueil, on ne sait pas laquelle inquiète : toutes les pages d'Internet sont fermées.
                bool fait = navigateur != null && navigateur.FermerSites();
                if (!Programme.Demo && Actions.FermerNavigateurs(false) > 0) fait = true;
                resultatDoute = fait ? "C'est fait. Toutes les pages d'Internet sont fermées." : "Il n'y avait plus rien d'ouvert. Tout va bien.";
            }
            adresseARouvrir = null;
            douteDepuisInternet = false;
            TopMost = true; TopMost = false;
            Activate();
            PrendreLaMain();
            Invalidate();
        }

        void Eteindre()
        {
            if (Programme.Demo)
            {
                AllerA(Page.Accueil);
                Bulle("Mode démonstration : l'ordinateur reste allumé.");
                return;
            }
            arretDemande = DateTime.Now;
            AllerA(Page.Arret);
            Update();
            try { Actions.Eteindre(); }
            catch (Exception ex)
            {
                Journal.Noter("extinction : " + ex.Message);
                AllerA(Page.Accueil);
                Bulle("L'ordinateur n'a pas pu s'éteindre. Appelez DIS21 au " + Marque.Telephone + ".", true);
            }
        }

        // Les touches du haut du clavier écrivent des chiffres avec ou sans la touche Majuscule : sur un
        // clavier français, taper 06 sans y penser donnerait « à- ».
        void ToucheTelephone(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Envoyer(); return; }
            if (e.Control || e.Alt || e.KeyCode < Keys.D0 || e.KeyCode > Keys.D9) return;
            e.SuppressKeyPress = true;
            champTelephone.SelectedText = ((char)('0' + (e.KeyCode - Keys.D0))).ToString();
        }

        static string Chiffres(string texte)
        {
            System.Text.StringBuilder c = new System.Text.StringBuilder();
            foreach (char x in texte ?? "") if (x >= '0' && x <= '9') c.Append(x);
            return c.ToString();
        }

        // « 0612345678 » devient « 06 12 34 56 78 » au fil de la frappe, sans déplacer le curseur.
        void EspacerNumero()
        {
            if (formatage) return;
            string brut = champTelephone.Text;
            string net = Chiffres(brut);
            if (brut.TrimStart().StartsWith("+") || net.Length > 10) return;   // numéro étranger : on n'y touche pas
            int avant = Chiffres(brut.Substring(0, Math.Min(champTelephone.SelectionStart, brut.Length))).Length;
            System.Text.StringBuilder joli = new System.Text.StringBuilder();
            for (int i = 0; i < net.Length; i++) { if (i > 0 && i % 2 == 0) joli.Append(' '); joli.Append(net[i]); }
            if (joli.ToString() == brut) return;
            formatage = true;
            champTelephone.Text = joli.ToString();
            champTelephone.SelectionStart = Math.Min(joli.Length, avant + Math.Max(0, (avant - 1) / 2));
            formatage = false;
        }

        void Envoyer()
        {
            if (etatEnvoi == "envoi" || etatEnvoi == "ok") return;
            string telephone = champTelephone.Text.Trim();
            int chiffres = Chiffres(telephone).Length;
            bool etranger = telephone.StartsWith("+") || telephone.StartsWith("00") || telephone == reglages.TelephoneClient;
            if (chiffres < 10 || (chiffres > 10 && !etranger))
            {
                etatEnvoi = "erreur";
                texteEnvoi = chiffres == 0 ? "Écrivez votre numéro de téléphone dans la première case."
                    : "Il y a " + chiffres + (chiffres > 1 ? " chiffres" : " chiffre") + ", il en faut 10. Vérifiez votre numéro.";
                Invalidate();
                champTelephone.Focus();
                return;
            }
            string message = champMessage.Text.Trim();
            if (depuisDoute) message = "J'ai eu un doute (message ou alerte suspecte)." + (message.Length > 0 ? " " + message : "");
            message = "Demande envoyée depuis PC Facile " + Programme.Version + ". " + message;
            string nom = reglages.NomClient.Length > 0 ? reglages.NomClient : reglages.Prenom;

            etatEnvoi = "envoi";
            texteEnvoi = "Votre demande part, patientez un instant.";
            champTelephone.Visible = champMessage.Visible = false;
            Invalidate();

            if (Programme.Demo)
            {
                System.Windows.Forms.Timer attente = new System.Windows.Forms.Timer();
                attente.Interval = 1200;
                attente.Tick += delegate { attente.Stop(); attente.Dispose(); FinEnvoi(!Connexion.Coupee, Connexion.Coupee, telephone); };
                attente.Start();
                return;
            }
            Thread envoi = new Thread(delegate ()
            {
                string reponse = "";
                bool coupe = !Connexion.EstLa();   // évite deux fois vingt secondes d'attente pour rien
                bool reussi = !coupe && Actions.DemanderRappel(nom, telephone, message, poste, out reponse);
                if (!reussi) Journal.Noter("demande de rappel non partie : " + (coupe ? "Internet coupé" : reponse));
                try { BeginInvoke(new MethodInvoker(delegate { FinEnvoi(reussi, coupe, telephone); })); } catch { }
            });
            envoi.IsBackground = true;
            envoi.Start();
        }

        void FinEnvoi(bool reussi, bool coupe, string telephone)
        {
            if (reussi)
            {
                etatEnvoi = "ok";
                texteEnvoi = telephone;
                if (reglages.TelephoneClient.Length == 0) { reglages.TelephoneClient = telephone; reglages.Enregistrer(); }
                if (page != Page.Rappel) Bulle("Votre demande est bien partie, DIS21 vous rappellera.", true);
            }
            else
            {
                etatEnvoi = "erreur";
                texteEnvoi = coupe ? "Internet est coupé, la demande ne peut pas partir. Composez le " + Marque.Telephone + " sur votre téléphone."
                                   : "La demande n'est pas partie. Appelez le " + Marque.Telephone + ".";
                champTelephone.Visible = champMessage.Visible = page == Page.Rappel;
                if (page != Page.Rappel) Bulle(texteEnvoi, true);
            }
            depuisPage.Reset(); depuisPage.Start();
            Invalidate();
        }

        void OuvrirAideDistance()
        {
            if (Programme.Demo) { Bulle("Mode démonstration : l'aide à distance s'ouvrirait ici."); return; }
            string erreur;
            if (!Actions.Ouvrir(reglages.AideDistance, out erreur))
                Bulle("L'aide à distance ne s'ouvre pas. Appelez DIS21 au " + Marque.Telephone + ".");
        }

        // Réglages du technicien : appui long sur le logo, ou Ctrl+Maj+F12 (Ctrl+Alt+R en secours, souvent pris par un autre logiciel), puis le code.
        void OuvrirReglages()
        {
            if (reglagesOuverts) return;
            reglagesOuverts = true;
            if (!flottant.IsDisposed) flottant.Hide();
            try
            {
                using (FenetreCode code = new FenetreCode())
                {
                    if (code.ShowDialog(this) != DialogResult.OK) return;
                    if (!reglages.CodeValide(code.Code))
                    {
                        MessageBox.Show(this, "Code incorrect.", "PC Facile", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }
                using (FenetreReglages fenetre = new FenetreReglages(reglages))
                {
                    fenetre.ShowDialog(this);
                    PreparerCourrier();   // le compte de messagerie vient peut-être de changer
                    if (fenetre.Quitter)
                    {
                        Demarrage.NoterQuitte();
                        fermetureAutorisee = true;
                        Close();
                        return;
                    }
                }
            }
            finally
            {
                reglagesOuverts = false;
                Mesurer(ClientSize.Width, ClientSize.Height);
                AfficherInternet();
                Invalidate();
            }
        }

        // ---------------------------------------------------------------- fenêtre et clavier

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            if (!flottant.IsDisposed) flottant.Hide();
            if (page == Page.Accueil || page == Page.Eteindre) RegarderFenetres();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            LacherExercice();
            appuiLogo = false;
            if (reglagesOuverts || !(reglages.BoutonAccueil || surWindows) || !Visible || IsDisposed) return;
            if (flottant.IsDisposed) flottant = new BoutonAccueil(this);
            flottant.Montrer();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Alt+F4 ne ferme pas l'accueil : la personne y revient simplement.
            if (e.CloseReason == CloseReason.UserClosing && !fermetureAutorisee)
            {
                e.Cancel = true;
                AllerA(Page.Accueil);
                return;
            }
            base.OnFormClosing(e);
        }

        // Ici seulement : un arrêt de Windows peut encore être annulé pendant OnFormClosing.
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= EcranChange;
            if (!flottant.IsDisposed) flottant.Close();
            FermerGuide();
            base.OnFormClosed(e);
        }

        // Une erreur imprévue a été rattrapée : la personne retrouve l'accueil, jamais une fenêtre de Windows.
        public void ApresErreur()
        {
            try
            {
                question = null;
                AllerA(Page.Accueil);
                Bulle("Un petit problème est arrivé. Vous pouvez continuer.", true);
            }
            catch { }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys touches)
        {
            if (touches == (Keys.Control | Keys.Shift | Keys.F12) || touches == (Keys.Control | Keys.Alt | Keys.R)) { OuvrirReglages(); return true; }
            if (page == Page.Arret) return true;
            if (touches == Keys.Escape && page != Page.Accueil) { AllerA(Page.Accueil); return true; }
            bool saisie = ActiveControl is TextBox;
            if (!saisie)
            {
                if (page == Page.Lecon && exercice != null && exercice.AuClavier && (msg.LParam.ToInt64() & 0x40000000) != 0) return true;   // une touche gardée enfoncée ne compte qu'une fois
                if (touches == Keys.Tab || touches == Keys.Right || touches == Keys.Down) { Deplacer(1); return true; }
                if (touches == (Keys.Shift | Keys.Tab) || touches == Keys.Left || touches == Keys.Up) { Deplacer(-1); return true; }
                if (page == Page.Lecon && exercice != null && exercice.AuClavier && !etapeFaite && (touches == Keys.Space || (touches == Keys.Enter && selection < 0))) return base.ProcessCmdKey(ref msg, touches);   // la barre d'espace est une réponse
                if ((touches == Keys.Enter || touches == Keys.Space) && selection >= 0 && selection < zones.Count)
                {
                    zones[selection].Action();
                    return true;
                }
            }
            else if (touches == Keys.Escape) { AllerA(Page.Accueil); return true; }
            return base.ProcessCmdKey(ref msg, touches);
        }

        void Deplacer(int sens)
        {
            if (zones.Count == 0) return;
            clavier = true;
            selection = selection < 0 ? (sens > 0 ? 0 : zones.Count - 1) : (selection + sens + zones.Count) % zones.Count;
            Invalidate();
        }

        int ZoneSous(Point p)
        {
            for (int i = zones.Count - 1; i >= 0; i--) if (zones[i].Cadre.Contains(p)) return i;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int z = ZoneSous(e.Location);
            if (z != survol) { survol = z; Cursor = z >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
            if (page == Page.Lecon && exercice != null && exercice.Bouger(e.Location)) SuiteExercice();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (survol != -1) { survol = -1; Invalidate(); }
        }

        Point appui;   // là où le bouton gauche a été enfoncé

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && cadreLogo.Contains(e.Location)) { appuiLogo = true; debutAppuiLogo = DateTime.Now; }
            if (e.Button == MouseButtons.Left) appui = e.Location;
            if (page != Page.Lecon || exercice == null || !exercice.Appuyer(e.Location, e.Button, e.Clicks)) return;
            if (exercice.EnColonnes) aideVue = false;   // un nouvel essai : le conseil demandé laisse la place à la réponse du jeu
            SuiteExercice();
        }

        // Windows retire la souris au programme (Alt+Tab, écran verrouillé) : ce qui était tenu se pose, sans être jugé.
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture && (MouseButtons & MouseButtons.Left) == 0) LacherExercice();
        }

        void LacherExercice() { if (page == Page.Lecon && exercice != null && exercice.Lacher()) SuiteExercice(); }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (page == Page.Lecon && exercice != null && exercice.Rouler(e.Delta)) SuiteExercice();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            appuiLogo = false;
            if (page == Page.Lecon && exercice != null && exercice.Relacher(e.Location, e.Button)) SuiteExercice();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            int z = ZoneSous(e.Location);
            if (z < 0 || !zones[z].Cadre.Contains(appui)) return;   // un glisser lâché sur un bouton n'est pas un clic
            if (depuisPage.ElapsedMilliseconds < 600) return;   // second clic d'un double-clic : la page vient de changer dessous
            clavier = false;
            selection = -1;
            if (bulleImportante) { bulle = ""; bulleImportante = false; Invalidate(); }
            zones[z].Action();
        }

        // ---------------------------------------------------------------- dessin

        protected override void OnPaint(PaintEventArgs e)
        {
            if (JeuSeul(e)) return;
            Dessiner(e.Graphics, ClientSize.Width, ClientSize.Height, false);
            PlacerChamps();
        }

        // Image d'une page, pour les captures du mode démonstration (README, essais).
        public Bitmap Photographier(Page p, int largeur, int hauteur)
        {
            page = p;
            survol = -1; selection = -1;
            Bitmap image = new Bitmap(largeur, hauteur);
            using (Graphics g = Graphics.FromImage(image)) Dessiner(g, largeur, hauteur, true);
            return image;
        }

        void PlacerChamps()
        {
            if (PlacerChampsCourrier() || PlacerChampLecon()) return;
            if (page == Page.Internet || page == Page.Depart)
            {
                Font pr = Marque.Texte(26 * kt, false);
                if (!champRecherche.Font.Equals(pr)) champRecherche.Font = pr;
                Rectangle rr = Rectangle.Round(new RectangleF(cadreRecherche.X + 16 * kb, cadreRecherche.Y + (cadreRecherche.Height - champRecherche.PreferredHeight) / 2,
                                                              cadreRecherche.Width - 32 * kb, champRecherche.PreferredHeight));
                if (champRecherche.Bounds != rr) champRecherche.Bounds = rr;
                return;
            }
            if (page != Page.Rappel) return;
            float marge = 16 * kb;
            Font police = Marque.Texte(30 * kt, false);
            if (!champTelephone.Font.Equals(police)) { champTelephone.Font = police; champMessage.Font = Marque.Texte(26 * kt, false); }
            Rectangle tel = Rectangle.Round(new RectangleF(cadreTelephone.X + marge, cadreTelephone.Y + (cadreTelephone.Height - champTelephone.PreferredHeight) / 2,
                                                           cadreTelephone.Width - 2 * marge, champTelephone.PreferredHeight));
            Rectangle msg = Rectangle.Round(RectangleF.Inflate(cadreMessage, -marge, -marge * 0.7f));
            if (champTelephone.Bounds != tel) champTelephone.Bounds = tel;
            if (champMessage.Bounds != msg) champMessage.Bounds = msg;
        }

        void Dessiner(Graphics g, int W, int H, bool capture)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = capture ? TextRenderingHint.AntiAliasGridFit : TextRenderingHint.ClearTypeGridFit;
            zones.Clear();
            Mesurer(W, H);
            g.Clear(Marque.Fond);

            cadreLogo = RectangleF.Empty;   // l'appui long du technicien ne vaut que là où le logo est affiché
            float haut = page == Page.Photo ? 0 : page == Page.Internet || page == Page.Depart ? BarreInternet(g, W, capture) : page == Page.Mail ? BarreMail(g, W, capture) : DessinerEntete(g, W);
            switch (page)
            {
                case Page.Accueil: PageAccueil(g, W, H, haut); break;
                case Page.Depart: PageDepart(g, W, H, haut); break;
                case Page.Internet: PageInternet(g, W, H, haut, capture); break;
                case Page.Panne: PagePanne(g, W, H, haut); break;
                case Page.Question: PageQuestion(g, W, H, haut); break;
                case Page.Papiers: PagePapiers(g, W, H, haut); break;
                case Page.Photos: PagePhotos(g, W, H, haut); break;
                case Page.Photo: PagePhoto(g, W, H, haut); break;
                case Page.Aide: PageAide(g, W, H, haut); break;
                case Page.Rappel: PageRappel(g, W, H, haut, capture); break;
                case Page.Doute: PageDoute(g, W, H, haut); break;
                case Page.Eteindre: PageEteindre(g, W, H, haut); break;
                case Page.Arret: PageArret(g, W, H, haut); break;
                case Page.Courrier: PageCourrier(g, W, H, haut); break;
                case Page.Mail: PageMail(g, W, H, haut, capture); break;
                case Page.Ecrire: PageEcrire(g, W, H, haut, capture); break;
                case Page.Carnet: PageCarnet(g, W, H, haut); break;
                case Page.Personne: PagePersonne(g, W, H, haut); break;
                case Page.Fiche: PageFiche(g, W, H, haut, capture); break;
                case Page.Apprendre: PageApprendre(g, W, H, haut); break;
                case Page.Lecon: PageLecon(g, W, H, haut, capture); break;
            }

            if (bulle.Length > 0 && page != Page.Internet && page != Page.Mail)
            {
                Font f = Ajuster(g, bulle, Marque.Texte(24 * kt, true), W - 180 * kb, false);
                SizeF t = g.MeasureString(bulle, f);
                RectangleF r = new RectangleF((W - t.Width) / 2 - 30 * kb, haut + 14 * kb, t.Width + 60 * kb, t.Height + 22 * kb);
                Carte(g, r, Marque.Marine, Marque.Marine, 0, r.Height / 2);
                using (SolidBrush b = new SolidBrush(Color.White)) g.DrawString(bulle, f, b, r.X + 30 * kb, r.Y + 11 * kb);
            }
        }

        float DessinerEntete(Graphics g, int W)
        {
            float h = 128 * kb;
            g.FillRectangle(Brushes.White, 0, 0, W, h);
            using (Pen p = new Pen(Marque.GrisClair, Math.Max(1f, kb))) g.DrawLine(p, 0, h, W, h);

            Image logo = Marque.LogoRectangle;
            float lh = 96 * kb;
            float lw = logo != null ? lh * logo.Width / logo.Height : lh;
            cadreLogo = new RectangleF(34 * kb, (h - lh) / 2, lw, lh);
            if (logo != null) g.DrawImage(logo, cadreLogo);

            DateTime maintenant = DateTime.Now;
            minuteAffichee = maintenant.ToString("HH:mm");
            Font fh = Marque.Titre(58 * kt, true);
            SizeF th = g.MeasureString(minuteAffichee, fh);
            float xh = W - 44 * kb - th.Width, xg = xh;
            if (page == Page.Accueil)
            {
                // Discret, mais toujours là : Windows n'est pas interdit, PC Facile est juste plus simple.
                float lw2 = 236 * kb;
                xg = xh - lw2 - 20 * kb;
                Bouton(g, new RectangleF(xg, (h - 50 * kb) / 2, lw2, 50 * kb), "Aller sur Windows", "", null, Allure.Discret, ProposerWindows, 20);
            }

            string bonjour = reglages.Prenom.Length > 0 ? "Bonjour " + reglages.Prenom : "Bonjour";
            string date = maintenant.ToString("dddd d MMMM yyyy", Francais);
            Font fb = Marque.Titre(38 * kt, true), fd = Marque.Texte(23 * kt, false);
            float x = cadreLogo.Right + 48 * kb;
            float hb = fb.GetHeight(g), hd = fd.GetHeight(g);
            float y = (h - hb - hd) / 2;
            RectangleF zoneTexte = new RectangleF(x, y, Math.Max(10, xg - x - 20 * kb), hb);
            Texte(g, bonjour, fb, Marque.Marine, zoneTexte, StringAlignment.Near, StringAlignment.Near);
            Texte(g, date, fd, Marque.Gris, new RectangleF(x, y + hb, zoneTexte.Width, hd), StringAlignment.Near, StringAlignment.Near);

            using (SolidBrush b = new SolidBrush(Marque.Marine)) g.DrawString(minuteAffichee, fh, b, xh, (h - th.Height) / 2);
            return h;
        }

        void PageAccueil(Graphics g, int W, int H, float haut)
        {
            float bande = 156 * kb;
            haut = BandeOuverte(g, W, haut);
            List<Tuile> visibles = reglages.Tuiles.FindAll(delegate (Tuile t) { return t.Visible; });
            int n = visibles.Count;

            float gx = 56 * kb, gy = haut + (ouvertes.Count > 0 ? 24 : 44) * kb;
            float gw = W - 2 * gx, gh = H - bande - gy - 8 * kb;
            if (n == 0)
            {
                Texte(g, "Aucun bouton n'est réglé. Appelez DIS21 au " + Marque.Telephone + ".", Marque.Titre(30 * kt, true), Marque.Marine,
                      new RectangleF(gx, gy, gw, gh), StringAlignment.Center, StringAlignment.Center);
            }
            else
            {
                int colonnes = n <= 4 ? n : (n <= 6 ? 3 : 4);
                int lignes = (n + colonnes - 1) / colonnes;
                float ecart = 28 * kb;
                float tw = (gw - ecart * (colonnes - 1)) / colonnes;
                float th = (gh - ecart * (lignes - 1)) / lignes;
                th = Math.Min(th, tw * 0.8f);
                float total = lignes * th + (lignes - 1) * ecart;
                float y0 = gy + (gh - total) / 2;
                for (int i = 0; i < n; i++)
                {
                    int ligne = i / colonnes, colonne = i % colonnes;
                    int dansLigne = ligne == lignes - 1 ? n - ligne * colonnes : colonnes;
                    float decalage = (colonnes - dansLigne) * (tw + ecart) / 2;
                    RectangleF r = new RectangleF(gx + decalage + colonne * (tw + ecart), y0 + ligne * (th + ecart), tw, th);
                    DessinerTuile(g, r, visibles[i]);
                }
            }

            // Bande du bas : les trois boutons toujours présents.
            float m = 56 * kb, e = 26 * kb;
            float L = W - 2 * m - 2 * e;
            float hb = 110 * kb, yb = H - bande + (bande - hb) / 2 - 8 * kb;
            RectangleF rA = new RectangleF(m, yb, L * 0.38f, hb);
            RectangleF rD = new RectangleF(rA.Right + e, yb, L * 0.37f, hb);
            RectangleF rE = new RectangleF(rD.Right + e, yb, L - rA.Width - rD.Width, hb);
            Bouton(g, rA, "Appeler DIS21", Marque.Telephone, "telephone", Allure.Plein, delegate { AllerA(Page.Aide); });
            Bouton(g, rD, "J'ai un doute", "Un message bizarre, une alerte", "doute", Allure.Contour, delegate { douteDepuisInternet = false; depuisDoute = true; AllerA(Page.Doute); });
            Bouton(g, rE, "Éteindre", "", "eteindre", Allure.Discret, delegate { AllerA(Page.Eteindre); });
        }

        // « Toujours ouvert, rien n'est perdu » : les fenêtres des autres programmes, à un clic. Rien si tout est fermé.
        float BandeOuverte(Graphics g, int W, float haut)
        {
            if (ouvertes.Count == 0) return haut;
            float h = 76 * kb, m = 56 * kb, e = 16 * kb;
            using (SolidBrush b = new SolidBrush(Marque.FondSurvol)) g.FillRectangle(b, 0, haut + 1, W, h);
            Font f = Marque.Texte(22 * kt, true);
            string annonce = "Toujours ouvert, rien n'est perdu :";
            float l = g.MeasureString(annonce, f).Width + 6 * kb;
            Texte(g, annonce, f, Marque.Marine, new RectangleF(m, haut, l, h), StringAlignment.Near, StringAlignment.Center);
            int n = Math.Min(3, ouvertes.Count);
            float x = m + l + e, lb = Math.Min(420 * kb, (W - m - x - e * (n - 1)) / n);
            for (int i = 0; i < n; i++)
            {
                FenetreOuverte ouverte = ouvertes[i];
                Bouton(g, new RectangleF(x + i * (lb + e), haut + 10 * kb, lb, h - 20 * kb), ouverte.Titre, "", null, Allure.Contour, delegate { Fenetres.Ramener(ouverte); }, 23);
            }
            return haut + h;
        }

        void DessinerTuile(Graphics g, RectangleF r, Tuile t)
        {
            bool actif = Active(zones.Count);
            Carte(g, r, actif ? Marque.FondSurvol : Color.White, actif ? Marque.Bleu : Marque.GrisClair, actif ? 4 * kb : 1.5f * kb, 24 * kb);
            Selection(g, r, zones.Count, 24 * kb);

            Font f = Ajuster(g, t.Libelle, Marque.Titre(36 * kt, true), r.Width - 28 * kb, true);
            float hl = f.GetHeight(g);
            float d = Math.Min(r.Height - hl - 70 * kb, Math.Min(r.Width * 0.42f, 150 * kb));
            d = Math.Max(d, 30 * kb);
            float bloc = d + 20 * kb + hl;
            float y0 = r.Y + (r.Height - bloc) / 2;
            RectangleF rond = new RectangleF(r.X + (r.Width - d) / 2, y0, d, d);
            using (SolidBrush b = new SolidBrush(actif ? Marque.Marine : Marque.Bleu)) g.FillEllipse(b, rond);
            Dessin.Icone(g, t.Icone, RectangleF.Inflate(rond, -d * 0.25f, -d * 0.25f), Color.White);
            Texte(g, t.Libelle, f, Marque.Marine, new RectangleF(r.X + 14 * kb, y0 + d + 20 * kb, r.Width - 28 * kb, hl * 1.05f), StringAlignment.Center, StringAlignment.Near);
            int nouveaux = CourrierIci && (t.Cible ?? "").Trim().Equals("mail:auto", StringComparison.OrdinalIgnoreCase) ? MailsNonLus : 0;
            if (nouveaux > 0)
            {
                string mot = nouveaux == 1 ? "1 nouveau" : nouveaux + " nouveaux";
                Font fn = Marque.Texte(22 * kt, true);
                SizeF tn = g.MeasureString(mot, fn);
                RectangleF pastille = new RectangleF(r.Right - tn.Width - 38 * kb, r.Y + 14 * kb, tn.Width + 24 * kb, tn.Height + 8 * kb);
                Carte(g, pastille, Marque.Vert, Marque.Vert, 0, pastille.Height / 2);
                Texte(g, mot, fn, Color.White, pastille, StringAlignment.Center, StringAlignment.Center);
            }
            Ajouter(r, delegate { Lancer(t); });
        }

        // L'aide de DIS21. Le numéro est une affiche, pas un bouton : c'est au téléphone qu'on le compose.
        void PageAide(Graphics g, int W, int H, float haut)
        {
            float m = 56 * kb, y = haut + 34 * kb;
            y = TitrePage(g, "DIS21 est là pour vous aider", null, m, y, W - 2 * m);
            float bas = H - 168 * kb;
            float e = 30 * kb;
            float lg = (W - 2 * m - e) * 0.52f, ld = W - 2 * m - e - lg;

            RectangleF rg = new RectangleF(m, y, lg, bas - y);
            Carte(g, rg, Color.White, Marque.GrisClair, 1.5f * kb, 26 * kb);
            float p = 44 * kb;
            Font f1 = Marque.Titre(30 * kt, true);
            Font f2 = Ajuster(g, Marque.Telephone, Marque.Titre(80 * kt, true), rg.Width - 2 * p, false);
            Font f3 = Marque.Texte(26 * kt, false);
            string consigne = "Prenez votre téléphone et composez le :";
            f1 = Ajuster(g, consigne, f1, rg.Width - 2 * p, true);
            float h1 = f1.GetHeight(g), h2 = f2.GetHeight(g), h3 = f3.GetHeight(g);
            float icone = 70 * kb;
            float bloc = icone + 26 * kb + h1 + 10 * kb + h2 + 24 * kb + h3;
            float yy = rg.Y + Math.Max(p, (rg.Height - bloc) / 2);
            Dessin.Icone(g, "telephone", new RectangleF(rg.X + p, yy, icone, icone), Marque.Bleu);
            yy += icone + 26 * kb;
            Texte(g, consigne, f1, Marque.Marine, new RectangleF(rg.X + p, yy, rg.Width - p, h1), StringAlignment.Near, StringAlignment.Near);
            yy += h1 + 10 * kb;
            Texte(g, Marque.Telephone, f2, Marque.Marine, new RectangleF(rg.X + p, yy, rg.Width - p, h2), StringAlignment.Near, StringAlignment.Near);
            yy += h2 + 24 * kb;
            Texte(g, "Urgence : " + Marque.Urgences, f3, Marque.Gris, new RectangleF(rg.X + p, yy, rg.Width - 2 * p, h3), StringAlignment.Near, StringAlignment.Near);

            float pc = 30 * kb;
            float hc = (bas - y - e) * 0.56f;
            RectangleF r1 = new RectangleF(rg.Right + e, y, ld, hc);
            RectangleF r2 = new RectangleF(rg.Right + e, y + hc + e, ld, bas - y - e - hc);
            Carte(g, r1, Color.White, Marque.GrisClair, 1.5f * kb, 22 * kb);
            float yc = SousTitre(g, "Vous préférez qu'on vous appelle ?", "Laissez votre numéro, DIS21 vous téléphone.", r1, pc);
            float hbtn = Math.Min(92 * kb, r1.Bottom - pc - yc);
            Bouton(g, new RectangleF(r1.X + pc, r1.Bottom - pc - hbtn, r1.Width - 2 * pc, hbtn), "Me faire rappeler", "", "telephone", Allure.Plein,
                   delegate { AllerA(Page.Rappel); });

            Carte(g, r2, Color.White, Marque.GrisClair, 1.5f * kb, 22 * kb);
            SousTitre(g, "Si le technicien vous le demande", "Le nom de cet ordinateur est :", r2, pc);
            Font fp = Marque.Titre(32 * kt, true);
            float hp = fp.GetHeight(g);
            bool bouton = reglages.AideDistance.Length > 0;
            float lnom = bouton ? (r2.Width - 2 * pc) * 0.48f : r2.Width - 2 * pc;
            Texte(g, poste, Ajuster(g, poste, fp, lnom, false), Marque.Bleu, new RectangleF(r2.X + pc, r2.Bottom - pc * 0.8f - hp, lnom + 6, hp), StringAlignment.Near, StringAlignment.Near);
            if (bouton)
                Bouton(g, new RectangleF(r2.X + pc + lnom + 16 * kb, r2.Bottom - pc * 0.8f - 66 * kb, r2.Width - 2 * pc - lnom - 16 * kb, 66 * kb),
                       "Montrer mon écran", "", "ecran", Allure.Contour, OuvrirAideDistance, 24);

            BoutonRetour(g, W, H);
        }

        void PageRappel(Graphics g, int W, int H, float haut, bool capture)
        {
            float m = 56 * kb, y = haut + 34 * kb;
            float bas = H - 168 * kb;
            if (etatEnvoi == "ok")
            {
                CarteReussite(g, new RectangleF(m, y + 10 * kb, W - 2 * m, bas - y - 10 * kb), Programme.Demo ? "Démonstration : rien n'est parti" : "Votre demande est bien partie",
                              "DIS21 vous rappellera au " + texteEnvoi + ", pendant les heures d'ouverture.\nVous n'avez plus rien à faire.");
                BoutonRetour(g, W, H);
                return;
            }

            y = TitrePage(g, "Me faire rappeler par DIS21", "Laissez votre numéro, nous vous téléphonons dès que possible.", m, y, W - 2 * m);
            RectangleF carte = new RectangleF(m, y, W - 2 * m, bas - y);
            Carte(g, carte, Color.White, Marque.GrisClair, 1.5f * kb, 24 * kb);
            float p = 40 * kb;
            float x = carte.X + p, l = carte.Width - 2 * p;
            float yy = carte.Y + p * 0.7f;
            bool envoi = etatEnvoi == "envoi";

            Font fl = Marque.Titre(26 * kt, true);
            float hl = fl.GetHeight(g);
            Texte(g, "Votre numéro de téléphone", fl, Marque.Marine, new RectangleF(x, yy, l, hl), StringAlignment.Near, StringAlignment.Near);
            yy += hl + 8 * kb;
            float hc = Math.Max(Marque.Texte(30 * kt, false).GetHeight(g) + 26 * kb, 64 * kb);
            cadreTelephone = new RectangleF(x, yy, Math.Min(460 * kb, l), hc);
            Champ(g, cadreTelephone, champTelephone.Focused);
            if (capture || envoi) Texte(g, capture ? "06 12 34 56 78" : champTelephone.Text, Marque.Texte(30 * kt, false), Marque.Marine, RectangleF.Inflate(cadreTelephone, -16 * kb, 0), StringAlignment.Near, StringAlignment.Center);
            // Pavé numérique éteint : elle tape, rien ne s'écrit. On le lui dit avant qu'elle ne cherche.
            if (!capture && !envoi && !IsKeyLocked(Keys.NumLock))
                Texte(g, "Si les chiffres de droite n'écrivent rien, utilisez ceux du haut du clavier.", Marque.Texte(21 * kt, false), Marque.Gris,
                      new RectangleF(cadreTelephone.Right + 26 * kb, yy, x + l - cadreTelephone.Right - 26 * kb, hc), StringAlignment.Near, StringAlignment.Center, true);
            yy += hc + 20 * kb;

            Texte(g, "Que se passe-t-il ? Vous pouvez laisser vide.", fl, Marque.Marine, new RectangleF(x, yy, l, hl), StringAlignment.Near, StringAlignment.Near);
            yy += hl + 8 * kb;
            float hbtn = 84 * kb;
            float hm = Math.Max(60 * kb, carte.Bottom - p * 0.7f - hbtn - 20 * kb - yy);
            cadreMessage = new RectangleF(x, yy, l, hm);
            Champ(g, cadreMessage, champMessage.Focused);
            if (capture || envoi) Texte(g, capture ? "Mon imprimante ne marche plus." : champMessage.Text, Marque.Texte(26 * kt, false), Marque.Marine,
                               new RectangleF(cadreMessage.X + 16 * kb, cadreMessage.Y + 12 * kb, cadreMessage.Width - 32 * kb, cadreMessage.Height - 24 * kb), StringAlignment.Near, StringAlignment.Near);
            yy += hm + 20 * kb;

            float lb = Math.Min(480 * kb, l * 0.45f);
            Bouton(g, new RectangleF(x, yy, lb, hbtn), envoi ? "Un instant..." : "Envoyer ma demande", "", "coche", envoi ? Allure.Inactif : Allure.Plein, Envoyer);
            if (texteEnvoi.Length > 0)
                Texte(g, texteEnvoi, Marque.Texte(24 * kt, true), etatEnvoi == "erreur" ? Marque.Rouge : Marque.Gris,
                      new RectangleF(x + lb + 30 * kb, yy - 6 * kb, l - lb - 30 * kb, hbtn + 12 * kb), StringAlignment.Near, StringAlignment.Center, true);
            BoutonRetour(g, W, H);
        }

        void PageDoute(Graphics g, int W, int H, float haut)
        {
            float m = 56 * kb, y = haut + 26 * kb;
            y = TitrePage(g, "Vous avez bien fait de vous arrêter", "Prenez votre temps : rien ne presse, même si un message dit le contraire.", m, y, W - 2 * m);
            float bas = H - 158 * kb, e = 26 * kb;

            if (resultatDoute.Length > 0)
            {
                RectangleF fini = new RectangleF(m, y, W - 2 * m, bas - y);
                Carte(g, fini, Color.White, Marque.GrisClair, 1.5f * kb, 24 * kb);
                Font f1 = Ajuster(g, resultatDoute, Marque.Titre(36 * kt, true), fini.Width - 220 * kb, true);
                float d = 84 * kb, p = 44 * kb;
                RectangleF rond = new RectangleF(fini.X + p, fini.Y + p, d, d);
                using (SolidBrush b = new SolidBrush(Marque.Vert)) g.FillEllipse(b, rond);
                Dessin.Icone(g, "coche", RectangleF.Inflate(rond, -d * 0.26f, -d * 0.26f), Color.White);
                Texte(g, resultatDoute, f1, Marque.Marine, new RectangleF(rond.Right + 26 * kb, fini.Y + p, fini.Right - rond.Right - 50 * kb, d), StringAlignment.Near, StringAlignment.Center);
                float yf = rond.Bottom + 34 * kb, hb1 = 104 * kb;
                Texte(g, "Vous avez donné un code ou un numéro de carte ? Appelez votre banque tout de suite, puis DIS21 au " + Marque.Telephone + ".", Marque.Texte(28 * kt, true), Marque.Rouge,
                      new RectangleF(fini.X + p, yf, fini.Width - 2 * p, fini.Bottom - p - hb1 - 16 * kb - yf), StringAlignment.Near, StringAlignment.Near, true);
                Bouton(g, new RectangleF(fini.X + p, fini.Bottom - p - hb1, Math.Min(620 * kb, fini.Width - 2 * p), hb1), "Demander à DIS21", "Laissez votre numéro, on vous rappelle", "telephone", Allure.Contour,
                       delegate { depuisDoute = true; AllerA(Page.Rappel); });
                BoutonRetour(g, W, H);
                return;
            }

            string[] regles = {
                "Ne donnez ni code, ni mot de passe, ni numéro de carte à une alerte ou à quelqu'un qui vous appelle.",
                "N'appelez pas le numéro affiché. Microsoft n'affiche jamais de numéro à appeler.",
                "Ne payez rien. N'installez rien." };
            float lc = (W - 2 * m - 2 * e) / 3;
            float hb = 116 * kb;
            float hcarte = Math.Min(260 * kb, bas - y - 28 * kb - hb);
            Font fr = Marque.Texte(25 * kt, true);
            for (int i = 0; i < 3; i++)
            {
                RectangleF r = new RectangleF(m + i * (lc + e), y, lc, hcarte);
                Carte(g, r, Color.White, Marque.GrisClair, 1.5f * kb, 22 * kb);
                float d = 58 * kb;
                RectangleF rond = new RectangleF(r.X + 22 * kb, r.Y + 24 * kb, d, d);
                using (SolidBrush b = new SolidBrush(Marque.Bleu)) g.FillEllipse(b, rond);
                Texte(g, (i + 1).ToString(), Marque.Titre(30 * kb, true), Color.White, rond, StringAlignment.Center, StringAlignment.Center);
                Texte(g, regles[i], fr, Marque.Marine, new RectangleF(rond.Right + 16 * kb, r.Y + 14 * kb, r.Right - rond.Right - 26 * kb, r.Height - 28 * kb),
                      StringAlignment.Near, StringAlignment.Center, true);
            }
            y += hcarte + 28 * kb;

            float lb = (W - 2 * m - e) / 2;
            if (douteDepuisMail) Bouton(g, new RectangleF(m, y, lb, hb), "Écarter ce mail", "Il part avec les indésirables", "croix", Allure.Plein, EcarterMail);
            else Bouton(g, new RectangleF(m, y, lb, hb), douteDepuisInternet ? "Fermer la page inquiétante" : "Fermer les pages d'Internet", "Vos photos et vos papiers ne risquent rien", "croix", Allure.Plein, FermerPageInquietante);
            Bouton(g, new RectangleF(m + lb + e, y, lb, hb), "Demander à DIS21", "Laissez votre numéro, on vous rappelle", "telephone", Allure.Contour,
                   delegate { depuisDoute = true; AllerA(Page.Rappel); });

            if (douteDepuisMail || (douteDepuisInternet && navigateur != null && navigateur.AUnePage(navigateur.EspaceActif)))
            {
                RectangleF d = new RectangleF(m, H - 134 * kb, lb, 100 * kb);
                if (douteDepuisMail) Bouton(g, d, "Tout va bien, revenir à mon mail", "", "mail", Allure.Discret, delegate { AllerA(Page.Mail); });
                else Bouton(g, d, "Tout va bien, revenir à ma page", "", "internet", Allure.Discret, delegate { AllerA(Page.Internet); });
                Bouton(g, new RectangleF(m + lb + e, H - 134 * kb, lb, 100 * kb), "Revenir à l'accueil", "", "maison", Allure.Discret, delegate { AllerA(Page.Accueil); });
            }
            else BoutonRetour(g, W, H);
        }

        // Éteindre : si quelque chose est resté ouvert, le dire et proposer d'y retourner.
        void PageEteindre(Graphics g, int W, int H, float haut)
        {
            string saisie = navigateur == null ? null : navigateur.EspaceEnSaisie;
            bool papier = navigateur != null && navigateur.PapierEnRoute;
            bool reste = ouvertes.Count > 0 || saisie != null;
            FenetreOuverte premiere = ouvertes.Count > 0 ? ouvertes[0] : null;
            float centre = haut + (H - haut) * (reste ? 0.27f : 0.34f);
            Font ft = Marque.Titre(48 * kt, true), fs = Marque.Texte(27 * kt, false);
            float ht = ft.GetHeight(g), hs = fs.GetHeight(g);
            string noms = "";
            for (int i = 0; i < Math.Min(3, ouvertes.Count); i++) noms += (i == 0 ? "" : ", ") + ouvertes[i].Titre;
            Texte(g, reste ? "Il reste quelque chose d'ouvert" : "Voulez-vous éteindre l'ordinateur ?", ft, Marque.Marine, new RectangleF(40 * kb, centre - ht, W - 80 * kb, ht), StringAlignment.Center, StringAlignment.Near);
            string texte = premiere != null ? noms + ".\nSi vous venez d'écrire dedans, retournez-y d'abord pour l'enregistrer."
                         : saisie != null ? "Vous avez commencé à écrire sur une page d'Internet.\nSi vous éteignez, ce que vous avez écrit sera perdu."
                         : papier ? "Un papier est en train d'arriver, attendez encore un instant."
                         : BrouillonEnCours ? "Le mail que vous avez commencé est gardé, vous le retrouverez." : "Vous pouvez éteindre sans crainte.";
            float hTexte = reste ? hs * 3.1f : hs;
            Texte(g, texte, fs, Marque.Gris, new RectangleF(80 * kb, centre + 10 * kb, W - 160 * kb, hTexte), StringAlignment.Center, StringAlignment.Near, true);
            float lb = Math.Min(520 * kb, (W - 140 * kb) / 2), hb = 118 * kb, e = 36 * kb;
            float y = centre + hTexte + 50 * kb;
            float x = (W - 2 * lb - e) / 2;
            if (reste)
            {
                if (premiere != null) Bouton(g, new RectangleF(x, y, lb, hb), "Y retourner", premiere.Titre, "ecran", Allure.Plein, delegate { Fenetres.Ramener(premiere); });
                else Bouton(g, new RectangleF(x, y, lb, hb), "Retourner à ma page", "", "internet", Allure.Plein, delegate { Reprendre(saisie); });
                Bouton(g, new RectangleF(x + lb + e, y, lb, hb), "Éteindre quand même", "", "eteindre", Allure.Contour, Eteindre);
                BoutonRetour(g, W, H);
            }
            else
            {
                Bouton(g, new RectangleF(x, y, lb, hb), "Oui, éteindre", "", "eteindre", Allure.Plein, Eteindre);
                Bouton(g, new RectangleF(x + lb + e, y, lb, hb), "Non, revenir", "", "maison", Allure.Contour, delegate { AllerA(Page.Accueil); });
            }
        }

        void PageArret(Graphics g, int W, int H, float haut)
        {
            Font ft = Marque.Titre(50 * kt, true), fs = Marque.Texte(28 * kt, false);
            float y = haut + (H - haut) * 0.36f;
            Texte(g, "L'ordinateur s'éteint", ft, Marque.Marine, new RectangleF(40 * kb, y, W - 80 * kb, ft.GetHeight(g)), StringAlignment.Center, StringAlignment.Near);
            Texte(g, "Attendez que l'écran soit noir. Ne débranchez rien.", fs, Marque.Gris, new RectangleF(40 * kb, y + ft.GetHeight(g) + 14 * kb, W - 80 * kb, fs.GetHeight(g)), StringAlignment.Center, StringAlignment.Near);
        }

        // ---------------------------------------------------------------- éléments communs

        float TitrePage(Graphics g, string titre, string sousTitre, float x, float y, float l)
        {
            Font ft = Ajuster(g, titre, Marque.Titre(42 * kt, true), l, false);
            float ht = ft.GetHeight(g);
            Texte(g, titre, ft, Marque.Marine, new RectangleF(x, y, l, ht), StringAlignment.Near, StringAlignment.Near);
            y += ht;
            if (!string.IsNullOrEmpty(sousTitre))
            {
                Font fs = Marque.Texte(25 * kt, false);
                float hs = fs.GetHeight(g);
                Texte(g, sousTitre, fs, Marque.Gris, new RectangleF(x, y + 4 * kb, l, hs), StringAlignment.Near, StringAlignment.Near);
                y += hs + 4 * kb;
            }
            return y + 28 * kb;
        }

        // Titre et explication en haut d'une carte ; renvoie l'ordonnée sous le texte.
        float SousTitre(Graphics g, string titre, string texte, RectangleF r, float p)
        {
            Font ft = Ajuster(g, titre, Marque.Titre(30 * kt, true), r.Width - 2 * p, true), fx = Marque.Texte(23 * kt, false);
            float ht = ft.GetHeight(g);
            Texte(g, titre, ft, Marque.Marine, new RectangleF(r.X + p, r.Y + p * 0.8f, r.Width - 2 * p, ht), StringAlignment.Near, StringAlignment.Near);
            float y = r.Y + p * 0.8f + ht + 6 * kb;
            SizeF taille = g.MeasureString(texte, fx, (int)(r.Width - 2 * p));
            Texte(g, texte, fx, Marque.Gris, new RectangleF(r.X + p, y, r.Width - 2 * p + 4, taille.Height + 4), StringAlignment.Near, StringAlignment.Near, true);
            return y + taille.Height + 10 * kb;
        }

        RectangleF PlaceRetour(int W, int H)
        {
            float l = Math.Min(W * 0.44f, 700 * kb);
            return new RectangleF((W - l) / 2, H - 134 * kb, l, 100 * kb);
        }

        void BoutonRetour(Graphics g, int W, int H)
        {
            BoutonRetour(g, PlaceRetour(W, H));
        }

        // Le chemin du retour : l'accueil, sauf si elle choisit quelque chose pour son mail ou vient de ses mails.
        void BoutonRetour(Graphics g, RectangleF r)
        {
            if (choixPourMail) Bouton(g, r, "Revenir à mon mail", "", "mail", Allure.Contour, delegate { AllerA(Page.Ecrire); });
            else if (page == Page.Carnet && retourCarnet == Page.Courrier) Bouton(g, r, "Revenir à mes mails", "", "mail", Allure.Contour, delegate { AllerA(Page.Courrier); });
            else Bouton(g, r, "Revenir à l'accueil", "", "maison", Allure.Contour, delegate { AllerA(Page.Accueil); });
        }

        void Bouton(Graphics g, RectangleF r, string titre, string sousTitre, string icone, Allure allure, MethodInvoker action)
        {
            Bouton(g, r, titre, sousTitre, icone, allure, action, 30);
        }

        void Bouton(Graphics g, RectangleF r, string titre, string sousTitre, string icone, Allure allure, MethodInvoker action, float police)
        {
            bool actif = allure != Allure.Inactif && Active(zones.Count);
            Color fond, bord, texte, texte2;
            float ep;
            switch (allure)
            {
                case Allure.Plein:
                    fond = actif ? Marque.Marine : Marque.Bleu; bord = fond; texte = Color.White; texte2 = Color.FromArgb(225, 238, 250); ep = 0;
                    break;
                case Allure.Contour:
                    fond = actif ? Marque.FondSurvol : Color.White; bord = Marque.Marine; texte = Marque.Marine; texte2 = Marque.Gris; ep = (actif ? 4 : 3) * kb;
                    break;
                case Allure.Inactif:   // rien à faire ici pour l'instant : pâle, sans survol ni clic
                    fond = Marque.Fond; bord = Marque.GrisClair; texte = Color.FromArgb(0x9a, 0xa6, 0xb5); texte2 = texte; ep = 1.5f * kb;
                    break;
                default:
                    fond = actif ? Marque.FondSurvol : Color.White; bord = actif ? Marque.Bleu : Marque.GrisClair; texte = Marque.Marine; texte2 = Marque.Gris; ep = (actif ? 4 : 1.5f) * kb;
                    break;
            }
            float rayon = Math.Min(20 * kb, r.Height / 2);
            Carte(g, r, fond, bord, ep, rayon);
            if (allure != Allure.Inactif) Selection(g, r, zones.Count, rayon);

            float p = Math.Min(26 * kb, r.Height * 0.3f);
            float ti = icone != null ? Math.Min(r.Height * 0.46f, 54 * kb) : 0;
            float ei = icone != null && titre.Length > 0 ? 20 * kb : 0;
            float dispo = r.Width - 2 * p - ti - ei;
            Font ft = Ajuster(g, titre, Marque.Titre(police * kt, true), dispo, false);
            Font fs = Ajuster(g, sousTitre, Marque.Texte(20 * kt, false), dispo, false);
            float ht = ft.GetHeight(g), hs = sousTitre.Length > 0 ? fs.GetHeight(g) : 0;
            float lt = Math.Max(g.MeasureString(titre, ft).Width, sousTitre.Length > 0 ? g.MeasureString(sousTitre, fs).Width : 0);
            lt = Math.Min(lt, dispo);
            float x0 = r.X + Math.Max(p, (r.Width - ti - ei - lt) / 2);
            float cy = r.Y + r.Height / 2;
            if (icone != null) Dessin.Icone(g, icone, new RectangleF(x0, cy - ti / 2, ti, ti), texte);
            float xt = x0 + ti + ei;
            float yt = cy - (ht + hs) / 2;
            Texte(g, titre, ft, texte, new RectangleF(xt, yt, dispo + 4, ht), StringAlignment.Near, StringAlignment.Near);
            if (hs > 0) Texte(g, sousTitre, fs, texte2, new RectangleF(xt, yt + ht, dispo + 4, hs), StringAlignment.Near, StringAlignment.Near);
            if (allure != Allure.Inactif) Ajouter(r, action);
        }

        // La réussite prend toute la place : plus rien à remplir, plus rien à craindre.
        void CarteReussite(Graphics g, RectangleF r, string titre, string texte)
        {
            Carte(g, r, Color.White, Marque.GrisClair, 1.5f * kb, 24 * kb);
            float d = 120 * kb, y = r.Y + r.Height * 0.14f;
            RectangleF rond = new RectangleF(r.X + (r.Width - d) / 2, y, d, d);
            using (SolidBrush b = new SolidBrush(Marque.Vert)) g.FillEllipse(b, rond);
            Dessin.Icone(g, "coche", RectangleF.Inflate(rond, -d * 0.26f, -d * 0.26f), Color.White);
            y += d + 30 * kb;
            Font f1 = Ajuster(g, titre, Marque.Titre(44 * kt, true), r.Width - 60 * kb, true), f2 = Marque.Texte(28 * kt, false);
            Texte(g, titre, f1, Marque.Marine, new RectangleF(r.X, y, r.Width, f1.GetHeight(g)), StringAlignment.Center, StringAlignment.Near);
            y += f1.GetHeight(g) + 16 * kb;
            Texte(g, texte, f2, Marque.Gris, new RectangleF(r.X + 30 * kb, y, r.Width - 60 * kb, f2.GetHeight(g) * 3.2f), StringAlignment.Center, StringAlignment.Near, true);
        }

        void Champ(Graphics g, RectangleF r, bool actif)
        {
            Carte(g, r, Color.White, actif ? Marque.Bleu : Marque.GrisClair, (actif ? 3 : 2) * kb, 12 * kb);
        }

        void Carte(Graphics g, RectangleF r, Color fond, Color bord, float epaisseur, float rayon)
        {
            using (GraphicsPath forme = Marque.Arrondi(r, rayon))
            {
                using (SolidBrush b = new SolidBrush(fond)) g.FillPath(b, forme);
                if (epaisseur > 0) using (Pen p = new Pen(bord, epaisseur)) g.DrawPath(p, forme);
            }
        }

        // Cadre de sélection au clavier, autour de l'élément choisi.
        void Selection(Graphics g, RectangleF r, int indice, float rayon)
        {
            if (!clavier || indice != selection) return;
            RectangleF autour = RectangleF.Inflate(r, 8 * kb, 8 * kb);
            using (GraphicsPath forme = Marque.Arrondi(autour, rayon + 8 * kb))
            using (Pen p = new Pen(Marque.Bleu, 4 * kb)) { p.DashStyle = DashStyle.Dash; g.DrawPath(p, forme); }
        }

        bool Active(int indice)
        {
            return indice == survol || (clavier && indice == selection);
        }

        void Ajouter(RectangleF cadre, MethodInvoker action)
        {
            Zone z = new Zone();
            z.Cadre = cadre;
            z.Action = action;
            zones.Add(z);
        }

        // Réduit la police jusqu'à ce que le texte tienne dans la largeur donnée.
        static Font Ajuster(Graphics g, string texte, Font police, float largeur, bool titre)
        {
            if (string.IsNullOrEmpty(texte) || largeur <= 0) return police;
            float taille = police.Size;
            Font f = police;
            bool estTitre = police.FontFamily.Name.IndexOf("Montserrat", StringComparison.OrdinalIgnoreCase) >= 0 || titre;
            bool gras = police.Bold || police.FontFamily.Name.IndexOf("Semi", StringComparison.OrdinalIgnoreCase) >= 0 || police.Name.IndexOf("Semibold", StringComparison.OrdinalIgnoreCase) >= 0;
            while (g.MeasureString(texte, f).Width > largeur && taille > 12)
            {
                taille *= 0.92f;
                f = estTitre ? Marque.Titre(taille, gras) : Marque.Texte(taille, gras);
            }
            return f;
        }

        static void Texte(Graphics g, string texte, Font police, Color couleur, RectangleF r, StringAlignment horizontal, StringAlignment vertical, bool plusieursLignes = false)
        {
            using (StringFormat format = new StringFormat())
            using (SolidBrush b = new SolidBrush(couleur))
            {
                format.Alignment = horizontal;
                format.LineAlignment = vertical;
                format.Trimming = StringTrimming.EllipsisWord;
                if (!plusieursLignes && r.Height < police.GetHeight(g) * 2.3f) format.FormatFlags |= StringFormatFlags.NoWrap;   // cadre d'une seule ligne
                g.DrawString(texte, police, b, r, format);
            }
        }
    }

    // Petite fenêtre de saisie du code technicien.
    class FenetreCode : Form
    {
        readonly TextBox champ = new TextBox();
        public string Code { get { return champ.Text; } }

        public FenetreCode()
        {
            Text = "PC Facile, réglages DIS21";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.None;   // mise à l'échelle par Echelle.Ajuster, en fin de constructeur
            Font = Echelle.Police(13.33f);
            ClientSize = new Size(360, 150);
            Label l = new Label();
            l.Text = "Code du technicien :";
            l.SetBounds(20, 20, 320, 24);
            champ.UseSystemPasswordChar = true;
            champ.SetBounds(20, 48, 320, 28);
            Button ok = new Button(); ok.Text = "Valider"; ok.DialogResult = DialogResult.OK; ok.SetBounds(150, 98, 92, 32);
            Button annuler = new Button(); annuler.Text = "Annuler"; annuler.DialogResult = DialogResult.Cancel; annuler.SetBounds(248, 98, 92, 32);
            Controls.AddRange(new Control[] { l, champ, ok, annuler });
            AcceptButton = ok; CancelButton = annuler;
            Echelle.Ajuster(this);
        }
    }
}
