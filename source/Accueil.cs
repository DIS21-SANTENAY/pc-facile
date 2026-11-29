// L'écran d'accueil de PC Facile, en plein écran. Tout y est dessiné à la main (comme l'outil
// Assistance DIS21) pour garder de très grands boutons, des couleurs franches et aucun piège :
// un seul clic partout, pas de menu caché, pas de clic droit.
//
// Pages : l'accueil (les boutons de la personne), Internet (navigateur intégré, voir Navigateur.cs),
// Appeler DIS21, Être rappelé, J'ai un doute, Éteindre. Chaque page se dessine dans Dessiner(), qui sert aussi aux captures d'écran du
// mode démonstration.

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
    enum Page { Accueil, Internet, Aide, Rappel, Doute, Eteindre }

    enum Allure { Plein, Contour, Discret }

    class Zone
    {
        public RectangleF Cadre;
        public MethodInvoker Action;
    }

    class FenetreAccueil : Form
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
        DateTime bloqueJusqua;              // anti double-clic : une seule ouverture à la fois

        string bulle = "";
        DateTime finBulle;
        string minuteAffichee = "";

        readonly TextBox champTelephone, champMessage;
        RectangleF cadreTelephone, cadreMessage;
        bool depuisDoute;
        string etatEnvoi = "";              // "", "envoi", "ok", "erreur"
        string texteEnvoi = "";
        string resultatDoute = "";

        RectangleF cadreLogo;
        bool appuiLogo;
        DateTime debutAppuiLogo;
        bool reglagesOuverts, fermetureAutorisee;

        readonly System.Windows.Forms.Timer horloge = new System.Windows.Forms.Timer();
        readonly BoutonAccueil flottant;

        // Navigateur intégré, créé au premier usage, et sa barre (boutons, recherche, nom du site).
        bool internetIntegre;
        Navigateur navigateur;
        readonly TextBox champRecherche;
        RectangleF cadreRecherche;
        float hauteurBarre;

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
            champTelephone.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Envoyer(); } };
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
            champRecherche.HandleCreated += delegate { SendMessage(champRecherche.Handle, 0x1501, (IntPtr)1, "Chercher sur Internet"); };
            Controls.Add(champRecherche);
            internetIntegre = Moteur.Pret;

            horloge.Interval = 250;
            horloge.Tick += delegate { Tic(); };
            horloge.Start();

            flottant = new BoutonAccueil(this);
        }

        // ---------------------------------------------------------------- navigation

        public void Montrer()
        {
            if (IsDisposed) return;
            if (InvokeRequired) { BeginInvoke(new MethodInvoker(Montrer)); return; }
            if (!Visible) Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            if (page != Page.Rappel || etatEnvoi == "ok") AllerA(Page.Accueil);
            TopMost = true; TopMost = false;   // passe devant les autres fenêtres
            Activate();
            PrendreLaMain();
        }

        // Windows refuse le premier plan à un programme lancé en arrière-plan : on se rattache
        // un instant à la fenêtre qui a la main pour pouvoir la prendre.
        void PrendreLaMain()
        {
            IntPtr devant = GetForegroundWindow();
            if (devant == Handle) return;
            uint filDevant = GetWindowThreadProcessId(devant, IntPtr.Zero), notreFil = GetCurrentThreadId();
            bool rattache = filDevant != 0 && filDevant != notreFil && AttachThreadInput(notreFil, filDevant, true);
            BringWindowToTop(Handle);
            SetForegroundWindow(Handle);
            SetFocus(Handle);   // sans cela, la fenêtre est devant mais le clavier ne lui parvient pas
            if (rattache) AttachThreadInput(notreFil, filDevant, false);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            TopMost = true; TopMost = false;
            PrendreLaMain();
        }

        void AllerA(Page nouvelle)
        {
            if (nouvelle == Page.Rappel && page != Page.Rappel)
            {
                etatEnvoi = ""; texteEnvoi = "";
                champTelephone.Text = reglages.TelephoneClient;
                champMessage.Text = "";
            }
            if (nouvelle == Page.Doute && page != Page.Doute) resultatDoute = "";
            if (nouvelle != Page.Rappel) depuisDoute = depuisDoute && nouvelle == Page.Doute;
            page = nouvelle;
            bulle = "";
            if (navigateur != null) navigateur.Vue.Visible = page == Page.Internet;
            champRecherche.Visible = page == Page.Internet;
            survol = -1;
            selection = clavier ? 0 : -1;
            champTelephone.Visible = champMessage.Visible = page == Page.Rappel;
            if (page == Page.Rappel) BeginInvoke(new MethodInvoker(delegate { champTelephone.Focus(); champTelephone.SelectionStart = champTelephone.Text.Length; }));
            else ActiveControl = null;
            Invalidate();
        }

        void Bulle(string texte)
        {
            bulle = texte;
            finBulle = DateTime.Now.AddSeconds(7);
            Invalidate();
        }

        void Tic()
        {
            string minute = DateTime.Now.ToString("HH:mm");
            if (minute != minuteAffichee) Invalidate();
            if (bulle.Length > 0 && DateTime.Now > finBulle) { bulle = ""; Invalidate(); }
            if (appuiLogo && (DateTime.Now - debutAppuiLogo).TotalSeconds >= 3)
            {
                appuiLogo = false;
                OuvrirReglages();
            }
        }

        void Lancer(Tuile t)
        {
            if (DateTime.Now < bloqueJusqua) return;
            bloqueJusqua = DateTime.Now.AddSeconds(2.5);
            string cible = (t.Cible ?? "").Trim();
            if (internetIntegre && (cible.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || cible.StartsWith("http://", StringComparison.OrdinalIgnoreCase)))
            {
                OuvrirInternet(cible);
                return;
            }
            if (Programme.Demo) { Bulle("Mode démonstration : « " + t.Libelle + " » s'ouvrirait ici."); return; }
            string erreur;
            if (Actions.Ouvrir(t.Cible, out erreur)) Bulle("« " + t.Libelle + " » s'ouvre, patientez un instant.");
            else Bulle("Ce bouton ne répond pas. Appelez DIS21 au " + Marque.Telephone + ".");
        }

        public void OuvrirAuDemarrage(string adresse)
        {
            if (internetIntegre) OuvrirInternet(adresse);
        }

        void OuvrirInternet(string adresse)
        {
            if (navigateur == null)
            {
                navigateur = new Navigateur(reglages);
                navigateur.Message += delegate (string texte) { Bulle(texte); };
                navigateur.Change += delegate { if (page == Page.Internet) Invalidate(new Rectangle(0, 0, ClientSize.Width, (int)hauteurBarre + 2)); };
                navigateur.Echec += InternetEnPanne;
                Controls.Add(navigateur.Vue);
                navigateur.Demarrer();
            }
            navigateur.Aller(adresse);
            AllerA(Page.Internet);
        }

        // Le moteur d'Edge n'a pas démarré : on revient au navigateur habituel, pour de bon.
        void InternetEnPanne(string adresse)
        {
            internetIntegre = false;
            if (navigateur != null) { Controls.Remove(navigateur.Vue); navigateur = null; }
            AllerA(Page.Accueil);
            string erreur;
            if (!string.IsNullOrEmpty(adresse) && !Programme.Demo && Actions.Ouvrir(adresse, out erreur)) Bulle("Internet s'ouvre dans le navigateur habituel.");
            else Bulle("Internet ne s'ouvre pas. Appelez DIS21 au " + Marque.Telephone + ".");
        }

        void Chercher()
        {
            if (navigateur == null) return;
            navigateur.Chercher(champRecherche.Text);
            champRecherche.Text = "";
            navigateur.Vue.Focus();
        }

        void FermerPageInquietante()
        {
            if (DateTime.Now < bloqueJusqua) return;
            bloqueJusqua = DateTime.Now.AddSeconds(1.5);
            int fermes = Actions.FermerNavigateurs(Programme.Demo);
            if (navigateur != null) { navigateur.Vider(); fermes++; }
            if (Programme.Demo) resultatDoute = "Mode démonstration : la page Internet de PC Facile est vidée, les autres navigateurs restent ouverts.";
            else if (fermes > 0) resultatDoute = "C'est fait : Internet est fermé. Tout va bien.";
            else resultatDoute = "Internet était déjà fermé. Tout va bien.";
            Montrer();
            page = Page.Doute;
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
            fermetureAutorisee = true;
            try { Actions.Eteindre(); }
            catch { fermetureAutorisee = false; AllerA(Page.Accueil); Bulle("L'ordinateur n'a pas pu s'éteindre. Appelez DIS21 au " + Marque.Telephone + "."); }
        }

        void Envoyer()
        {
            if (etatEnvoi == "envoi" || etatEnvoi == "ok") return;
            string telephone = champTelephone.Text.Trim();
            int chiffres = 0;
            foreach (char c in telephone) if (char.IsDigit(c)) chiffres++;
            if (chiffres < 10)
            {
                etatEnvoi = "erreur";
                texteEnvoi = "Il manque votre numéro de téléphone (10 chiffres).";
                Invalidate();
                champTelephone.Focus();
                return;
            }
            string message = champMessage.Text.Trim();
            if (depuisDoute) message = "J'ai eu un doute (message ou alerte suspecte)." + (message.Length > 0 ? " " + message : "");
            message = "Demande envoyée depuis PC Facile. " + message;
            string nom = reglages.NomClient.Length > 0 ? reglages.NomClient : reglages.Prenom;

            etatEnvoi = "envoi";
            texteEnvoi = "Envoi en cours, patientez un instant.";
            Invalidate();

            if (Programme.Demo)
            {
                System.Windows.Forms.Timer attente = new System.Windows.Forms.Timer();
                attente.Interval = 1200;
                attente.Tick += delegate { attente.Stop(); attente.Dispose(); FinEnvoi(true, "", telephone); };
                attente.Start();
                return;
            }
            Thread envoi = new Thread(delegate ()
            {
                string reponse;
                bool reussi = Actions.DemanderRappel(nom, telephone, message, poste, out reponse);
                try { BeginInvoke(new MethodInvoker(delegate { FinEnvoi(reussi, reponse, telephone); })); } catch { }
            });
            envoi.IsBackground = true;
            envoi.Start();
        }

        void FinEnvoi(bool reussi, string reponse, string telephone)
        {
            if (reussi)
            {
                etatEnvoi = "ok";
                texteEnvoi = Programme.Demo ? "Mode démonstration : rien n'a été envoyé." : "C'est envoyé. DIS21 vous rappelle très vite.";
                if (reglages.TelephoneClient.Length == 0) { reglages.TelephoneClient = telephone; reglages.Enregistrer(); }
            }
            else
            {
                etatEnvoi = "erreur";
                texteEnvoi = "La demande n'est pas partie. Appelez le " + Marque.Telephone + "."
                           + (reponse.Length > 0 ? " (" + reponse + ")" : "");
            }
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
            flottant.Hide();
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
                    if (fenetre.Quitter)
                    {
                        fermetureAutorisee = true;
                        Close();
                        return;
                    }
                }
            }
            finally
            {
                reglagesOuverts = false;
                Invalidate();
            }
        }

        // ---------------------------------------------------------------- fenêtre et clavier

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            flottant.Hide();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            appuiLogo = false;
            if (!reglagesOuverts && reglages.BoutonAccueil && Visible && !IsDisposed) flottant.Montrer();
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
            flottant.Close();
            base.OnFormClosing(e);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys touches)
        {
            if (touches == (Keys.Control | Keys.Shift | Keys.F12) || touches == (Keys.Control | Keys.Alt | Keys.R)) { OuvrirReglages(); return true; }
            if (touches == Keys.Escape && page != Page.Accueil) { AllerA(Page.Accueil); return true; }
            bool saisie = ActiveControl is TextBox;
            if (!saisie)
            {
                if (touches == Keys.Tab || touches == Keys.Right || touches == Keys.Down) { Deplacer(1); return true; }
                if (touches == (Keys.Shift | Keys.Tab) || touches == Keys.Left || touches == Keys.Up) { Deplacer(-1); return true; }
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
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (survol != -1) { survol = -1; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && cadreLogo.Contains(e.Location)) { appuiLogo = true; debutAppuiLogo = DateTime.Now; }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            appuiLogo = false;
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            int z = ZoneSous(e.Location);
            if (z < 0) return;
            clavier = false;
            selection = -1;
            zones[z].Action();
        }

        // ---------------------------------------------------------------- dessin

        protected override void OnPaint(PaintEventArgs e)
        {
            Dessiner(e.Graphics, ClientSize.Width, ClientSize.Height, false);
            PlacerChamps();
        }

        // Image d'une page, pour les captures du mode démonstration (README, essais).
        public Bitmap Photographier(Page p, int largeur, int hauteur)
        {
            page = p;
            survol = -1; selection = -1;
            if (p == Page.Doute) resultatDoute = "";
            Bitmap image = new Bitmap(largeur, hauteur);
            using (Graphics g = Graphics.FromImage(image)) Dessiner(g, largeur, hauteur, true);
            return image;
        }

        void PlacerChamps()
        {
            if (page == Page.Internet)
            {
                int haut = (int)Math.Ceiling(hauteurBarre);
                Rectangle zone = new Rectangle(0, haut, ClientSize.Width, Math.Max(0, ClientSize.Height - haut));
                if (navigateur != null && navigateur.Vue.Bounds != zone) navigateur.Vue.Bounds = zone;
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
            kb = Math.Min(W / 1600f, H / 900f);
            kt = kb * reglages.Facteur;
            g.Clear(Marque.Fond);

            float haut = page == Page.Internet ? BarreInternet(g, W, capture) : DessinerEntete(g, W);
            switch (page)
            {
                case Page.Accueil: PageAccueil(g, W, H, haut); break;
                case Page.Internet: if (capture) ApercuPage(g, W, H, haut); break;
                case Page.Aide: PageAide(g, W, H, haut); break;
                case Page.Rappel: PageRappel(g, W, H, haut, capture); break;
                case Page.Doute: PageDoute(g, W, H, haut); break;
                case Page.Eteindre: PageEteindre(g, W, H, haut); break;
            }

            if (bulle.Length > 0 && !capture && page != Page.Internet)
            {
                Font f = Marque.Texte(24 * kt, true);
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
            float xh = W - 44 * kb - th.Width;

            string bonjour = reglages.Prenom.Length > 0 ? "Bonjour " + reglages.Prenom : "Bonjour";
            string date = maintenant.ToString("dddd d MMMM yyyy", Francais);
            Font fb = Marque.Titre(38 * kt, true), fd = Marque.Texte(23 * kt, false);
            float x = cadreLogo.Right + 48 * kb;
            float hb = fb.GetHeight(g), hd = fd.GetHeight(g);
            float y = (h - hb - hd) / 2;
            RectangleF zoneTexte = new RectangleF(x, y, Math.Max(10, xh - x - 20 * kb), hb);
            Texte(g, bonjour, fb, Marque.Marine, zoneTexte, StringAlignment.Near, StringAlignment.Near);
            Texte(g, date, fd, Marque.Gris, new RectangleF(x, y + hb, zoneTexte.Width, hd), StringAlignment.Near, StringAlignment.Near);

            using (SolidBrush b = new SolidBrush(Marque.Marine)) g.DrawString(minuteAffichee, fh, b, xh, (h - th.Height) / 2);
            return h;
        }

        // Barre du haut de la page Internet. Première ligne : Accueil, Page précédente, recherche,
        // J'ai un doute. Seconde ligne : le nom du site (pour repérer un faux site) ou le dernier
        // message, et à droite Agrandir, Réduire, Imprimer.
        float BarreInternet(Graphics g, int W, bool capture)
        {
            float h1 = 104 * kb, h2 = 64 * kb;
            hauteurBarre = h1 + h2;
            g.FillRectangle(Brushes.White, 0, 0, W, h1);
            float m = 16 * kb, e = 12 * kb, y = 16 * kb, hb = h1 - 32 * kb;

            float x = m;
            Bouton(g, new RectangleF(x, y, 200 * kb, hb), "Accueil", "", "maison", Allure.Plein, delegate { AllerA(Page.Accueil); }, 28);
            x += 200 * kb + e;
            bool retour = navigateur != null && navigateur.PeutRevenir;
            Bouton(g, new RectangleF(x, y, 280 * kb, hb), "Page précédente", "", null, retour ? Allure.Contour : Allure.Discret,
                   delegate { if (navigateur != null) navigateur.Revenir(); }, 28);
            x += 280 * kb + e;

            float ld = 260 * kb;
            float xd = W - m - ld;
            Bouton(g, new RectangleF(xd, y, ld, hb), "J'ai un doute", "", "doute", Allure.Contour, delegate { depuisDoute = true; AllerA(Page.Doute); }, 28);
            float lc = 190 * kb;
            cadreRecherche = new RectangleF(x, y, Math.Max(80 * kb, xd - e - lc - e - x), hb);
            Champ(g, cadreRecherche, champRecherche.Focused);
            if (capture)
                Texte(g, "Chercher sur Internet", Marque.Texte(26 * kt, false), Marque.Gris, RectangleF.Inflate(cadreRecherche, -16 * kb, 0), StringAlignment.Near, StringAlignment.Center);
            Bouton(g, new RectangleF(cadreRecherche.Right + e, y, lc, hb), "Chercher", "", null, Allure.Plein, Chercher, 28);

            // Seconde ligne.
            RectangleF ligne = new RectangleF(0, h1, W, h2);
            bool message = bulle.Length > 0 && !capture;
            using (SolidBrush b = new SolidBrush(message ? Marque.Marine : Marque.FondSurvol)) g.FillRectangle(b, ligne);
            using (Pen p = new Pen(Marque.GrisClair, Math.Max(1f, kb))) g.DrawLine(p, 0, hauteurBarre, W, hauteurBarre);

            float hp = h2 - 14 * kb, yp = h1 + 7 * kb;
            float xp = W - m;
            float li = 190 * kb, la = 180 * kb;
            xp -= li;
            Bouton(g, new RectangleF(xp, yp, li, hp), "Imprimer", "", "imprimante", Allure.Discret, delegate { if (navigateur != null) navigateur.Imprimer(); }, 22);
            xp -= e + la;
            Bouton(g, new RectangleF(xp, yp, la, hp), "Réduire", "", "reduire", Allure.Discret, delegate { if (navigateur != null) navigateur.Zoomer(-10); }, 22);
            xp -= e + la;
            Bouton(g, new RectangleF(xp, yp, la, hp), "Agrandir", "", "agrandir", Allure.Discret, delegate { if (navigateur != null) navigateur.Zoomer(10); }, 22);
            xp -= 2 * e;

            Font fi = Marque.Texte(22 * kt, true), fn = Marque.Texte(22 * kt, false);
            RectangleF texte = new RectangleF(m + 8 * kb, h1, Math.Max(0, xp - m - 8 * kb), h2);
            if (message)
            {
                Texte(g, bulle, fi, Color.White, texte, StringAlignment.Near, StringAlignment.Center);
                return hauteurBarre;
            }
            string site = capture ? "meteofrance.com" : (navigateur != null ? navigateur.Site : "");
            string titre = capture ? "Météo-France : prévisions météo gratuites" : (navigateur != null ? navigateur.Titre : "");
            int bloquees = capture ? 14 : (navigateur != null ? navigateur.Bloquees : 0);
            string droite = bloquees > 0 ? bloquees + (bloquees > 1 ? " publicités bloquées" : " publicité bloquée") : "";
            float ldroite = droite.Length > 0 ? g.MeasureString(droite, fn).Width + 10 * kb : 0;
            if (droite.Length > 0) Texte(g, droite, fn, Marque.Gris, texte, StringAlignment.Far, StringAlignment.Center);
            float lsite = 0;
            if (site.Length > 0)
            {
                string vous = "Vous êtes sur " + site;
                lsite = Math.Min(g.MeasureString(vous, fi).Width + 6 * kb, Math.Max(0, texte.Width - ldroite));
                Texte(g, vous, fi, Marque.Marine, new RectangleF(texte.X, texte.Y, lsite, h2), StringAlignment.Near, StringAlignment.Center);
                lsite += 16 * kb;
            }
            if (titre.Length > 0 && titre != site)
                Texte(g, titre, fn, Marque.Gris, new RectangleF(texte.X + lsite, texte.Y, Math.Max(0, texte.Width - lsite - ldroite - 20 * kb), h2), StringAlignment.Near, StringAlignment.Center);
            return hauteurBarre;
        }

        // Pour les captures : la page web ne peut pas être photographiée hors écran.
        void ApercuPage(Graphics g, int W, int H, float haut)
        {
            g.FillRectangle(Brushes.White, 0, haut + 1, W, H - haut);
            Texte(g, "La page du site s'affiche ici, en grand, sans publicités.", Marque.Titre(30 * kt, false), Marque.GrisClair,
                  new RectangleF(0, haut, W, H - haut), StringAlignment.Center, StringAlignment.Center);
        }

        void PageAccueil(Graphics g, int W, int H, float haut)
        {
            float bande = 156 * kb;
            List<Tuile> visibles = reglages.Tuiles.FindAll(delegate (Tuile t) { return t.Visible; });
            int n = visibles.Count;

            float gx = 56 * kb, gy = haut + 44 * kb;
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
            Bouton(g, rD, "J'ai un doute", "Un message bizarre, une alerte", "doute", Allure.Contour, delegate { depuisDoute = true; AllerA(Page.Doute); });
            Bouton(g, rE, "Éteindre", "", "eteindre", Allure.Discret, delegate { AllerA(Page.Eteindre); });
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
            Ajouter(r, delegate { Lancer(t); });
        }

        void PageAide(Graphics g, int W, int H, float haut)
        {
            float m = 56 * kb, y = haut + 34 * kb;
            y = TitrePage(g, "Votre technicien DIS21 est là pour vous aider", null, m, y, W - 2 * m);
            float bas = H - 168 * kb;
            float e = 30 * kb;
            float lg = (W - 2 * m - e) * 0.52f, ld = W - 2 * m - e - lg;

            // Par téléphone : la carte principale.
            RectangleF rg = new RectangleF(m, y, lg, bas - y);
            Carte(g, rg, Marque.Bleu, Marque.Bleu, 0, 26 * kb);
            float p = 44 * kb;
            Font f1 = Marque.Titre(30 * kt, false);
            Font f2 = Ajuster(g, Marque.Telephone, Marque.Titre(76 * kt, true), rg.Width - 2 * p, false);
            Font f3 = Marque.Texte(25 * kt, false);
            float h1 = f1.GetHeight(g), h2 = f2.GetHeight(g), h3 = f3.GetHeight(g);
            float icone = 64 * kb;
            float bloc = icone + 22 * kb + h1 + 6 * kb + h2 + 18 * kb + h3;
            float yy = rg.Y + Math.Max(p, (rg.Height - bloc) / 2);
            Dessin.Icone(g, "telephone", new RectangleF(rg.X + p, yy, icone, icone), Color.White);
            yy += icone + 22 * kb;
            Texte(g, "Appelez-nous au", f1, Color.White, new RectangleF(rg.X + p, yy, rg.Width - 2 * p, h1), StringAlignment.Near, StringAlignment.Near);
            yy += h1 + 6 * kb;
            Texte(g, Marque.Telephone, f2, Color.White, new RectangleF(rg.X + p, yy, rg.Width - 2 * p, h2), StringAlignment.Near, StringAlignment.Near);
            yy += h2 + 18 * kb;
            Texte(g, "En cas d'urgence : " + Marque.Urgences, f3, Color.FromArgb(225, 238, 250), new RectangleF(rg.X + p, yy, rg.Width - 2 * p, h3), StringAlignment.Near, StringAlignment.Near);

            // Être rappelé, puis aide à distance.
            float hc = (bas - y - e) / 2;
            RectangleF r1 = new RectangleF(rg.Right + e, y, ld, hc);
            RectangleF r2 = new RectangleF(rg.Right + e, y + hc + e, ld, hc);
            float pc = 30 * kb;

            Carte(g, r1, Color.White, Marque.GrisClair, 1.5f * kb, 22 * kb);
            float yc = SousTitre(g, "Être rappelé", "Laissez votre numéro : DIS21 vous rappelle.", r1, pc);
            float hbtn = Math.Min(78 * kb, r1.Bottom - pc - yc);
            Bouton(g, new RectangleF(r1.X + pc, r1.Bottom - pc - hbtn, r1.Width - 2 * pc, hbtn), "Être rappelé", "", "telephone", Allure.Plein,
                   delegate { AllerA(Page.Rappel); });

            Carte(g, r2, Color.White, Marque.GrisClair, 1.5f * kb, 22 * kb);
            string explication = islPresent
                ? "Votre technicien peut voir votre écran pour vous aider. Donnez-lui le nom de cet ordinateur :"
                : "Votre technicien vous expliquera comment lui montrer votre écran. Nom de cet ordinateur :";
            yc = SousTitre(g, "Aide à distance", explication, r2, pc);
            Font fp = Marque.Titre(34 * kt, true);
            float hp = fp.GetHeight(g);
            bool bouton = reglages.AideDistance.Length > 0;
            float lnom = bouton ? (r2.Width - 2 * pc) * 0.5f : r2.Width - 2 * pc;
            Texte(g, poste, Ajuster(g, poste, fp, lnom, false), Marque.Bleu, new RectangleF(r2.X + pc, r2.Bottom - pc - hp, lnom, hp), StringAlignment.Near, StringAlignment.Near);
            if (bouton)
            {
                float hb2 = Math.Min(70 * kb, r2.Bottom - pc - yc);
                Bouton(g, new RectangleF(r2.X + pc + lnom + 16 * kb, r2.Bottom - pc - hb2, r2.Width - 2 * pc - lnom - 16 * kb, hb2),
                       "Ouvrir l'aide", "", "ecran", Allure.Contour, OuvrirAideDistance);
            }

            BoutonRetour(g, W, H);
        }

        void PageRappel(Graphics g, int W, int H, float haut, bool capture)
        {
            float m = 56 * kb, y = haut + 34 * kb;
            y = TitrePage(g, "Être rappelé par DIS21", "DIS21 reçoit votre demande tout de suite et vous rappelle.", m, y, W - 2 * m);
            float bas = H - 168 * kb;
            RectangleF carte = new RectangleF(m, y, W - 2 * m, bas - y);
            Carte(g, carte, Color.White, Marque.GrisClair, 1.5f * kb, 24 * kb);
            float p = 40 * kb;
            float x = carte.X + p, l = carte.Width - 2 * p;
            float yy = carte.Y + p * 0.8f;

            Font fl = Marque.Titre(26 * kt, true);
            float hl = fl.GetHeight(g);
            Texte(g, "Votre numéro de téléphone", fl, Marque.Marine, new RectangleF(x, yy, l, hl), StringAlignment.Near, StringAlignment.Near);
            yy += hl + 10 * kb;
            float hc = Math.Max(Marque.Texte(30 * kt, false).GetHeight(g) + 26 * kb, 64 * kb);
            cadreTelephone = new RectangleF(x, yy, Math.Min(620 * kb, l), hc);
            Champ(g, cadreTelephone, champTelephone.Focused);
            if (capture) Texte(g, "06 12 34 56 78", Marque.Texte(30 * kt, false), Marque.Marine, RectangleF.Inflate(cadreTelephone, -16 * kb, 0), StringAlignment.Near, StringAlignment.Center);
            yy += hc + 24 * kb;

            Texte(g, "Que se passe-t-il ? Vous pouvez laisser vide.", fl, Marque.Marine, new RectangleF(x, yy, l, hl), StringAlignment.Near, StringAlignment.Near);
            yy += hl + 10 * kb;
            float hbtn = 84 * kb;
            float hm = Math.Max(60 * kb, carte.Bottom - p * 0.8f - hbtn - 24 * kb - yy);
            cadreMessage = new RectangleF(x, yy, l, hm);
            Champ(g, cadreMessage, champMessage.Focused);
            if (capture) Texte(g, "Mon imprimante ne marche plus.", Marque.Texte(26 * kt, false), Marque.Marine,
                               new RectangleF(cadreMessage.X + 16 * kb, cadreMessage.Y + 12 * kb, cadreMessage.Width - 32 * kb, cadreMessage.Height - 24 * kb), StringAlignment.Near, StringAlignment.Near);
            yy += hm + 24 * kb;

            float lb = Math.Min(480 * kb, l * 0.45f);
            Bouton(g, new RectangleF(x, yy, lb, hbtn), "Envoyer ma demande", "", "coche", Allure.Plein, Envoyer);
            if (texteEnvoi.Length > 0)
            {
                Color couleur = etatEnvoi == "ok" ? Marque.Vert : (etatEnvoi == "erreur" ? Marque.Rouge : Marque.Gris);
                Texte(g, texteEnvoi, Marque.Texte(25 * kt, true), couleur, new RectangleF(x + lb + 30 * kb, yy, l - lb - 30 * kb, hbtn), StringAlignment.Near, StringAlignment.Center);
            }
            BoutonRetour(g, W, H);
        }

        void PageDoute(Graphics g, int W, int H, float haut)
        {
            float m = 56 * kb, y = haut + 30 * kb;
            y = TitrePage(g, "Vous avez bien fait de vous arrêter", "Prenez votre temps : rien ne presse, même si un message dit le contraire.", m, y, W - 2 * m);

            string[] regles = {
                "Ne donnez aucun code, aucun mot de passe, aucun numéro de carte.",
                "N'appelez pas le numéro d'une alerte : Microsoft ne vous appelle jamais.",
                "Ne payez rien et n'installez rien qu'on vous demande." };
            float e = 26 * kb;
            float lc = (W - 2 * m - 2 * e) / 3;
            float hcarte = Math.Min(200 * kb, (H - 168 * kb - y) * 0.45f);
            Font fr = Marque.Texte(25 * kt, true);
            for (int i = 0; i < 3; i++)
            {
                RectangleF r = new RectangleF(m + i * (lc + e), y, lc, hcarte);
                Carte(g, r, Color.White, Marque.GrisClair, 1.5f * kb, 22 * kb);
                float d = 58 * kb;
                RectangleF rond = new RectangleF(r.X + 26 * kb, r.Y + 26 * kb, d, d);
                using (SolidBrush b = new SolidBrush(Marque.Bleu)) g.FillEllipse(b, rond);
                Texte(g, (i + 1).ToString(), Marque.Titre(30 * kb, true), Color.White, rond, StringAlignment.Center, StringAlignment.Center);
                Texte(g, regles[i], fr, Marque.Marine, new RectangleF(rond.Right + 22 * kb, r.Y + 22 * kb, r.Right - rond.Right - 44 * kb, r.Height - 44 * kb),
                      StringAlignment.Near, StringAlignment.Center);
            }
            y += hcarte + 34 * kb;

            float hb = 112 * kb;
            float lb = (W - 2 * m - e) / 2;
            Bouton(g, new RectangleF(m, y, lb, hb), "Fermer la page inquiétante", "Internet se ferme, vous ne perdez rien", "croix", Allure.Plein, FermerPageInquietante);
            Bouton(g, new RectangleF(m + lb + e, y, lb, hb), "Prévenir DIS21", "DIS21 vous rappelle", "telephone", Allure.Contour,
                   delegate { depuisDoute = true; AllerA(Page.Rappel); });
            y += hb + 22 * kb;
            if (resultatDoute.Length > 0)
                Texte(g, resultatDoute, Marque.Titre(28 * kt, true), Marque.Vert, new RectangleF(m, y, W - 2 * m, 50 * kb), StringAlignment.Center, StringAlignment.Near);

            BoutonRetour(g, W, H);
        }

        void PageEteindre(Graphics g, int W, int H, float haut)
        {
            float centre = haut + (H - haut) * 0.36f;
            Font ft = Marque.Titre(50 * kt, true), fs = Marque.Texte(27 * kt, false);
            float ht = ft.GetHeight(g), hs = fs.GetHeight(g);
            Texte(g, "Voulez-vous éteindre l'ordinateur ?", ft, Marque.Marine, new RectangleF(40 * kb, centre - ht, W - 80 * kb, ht), StringAlignment.Center, StringAlignment.Near);
            Texte(g, "Pensez à enregistrer vos documents avant.", fs, Marque.Gris, new RectangleF(40 * kb, centre + 10 * kb, W - 80 * kb, hs), StringAlignment.Center, StringAlignment.Near);
            float lb = Math.Min(500 * kb, (W - 140 * kb) / 2), hb = 118 * kb, e = 36 * kb;
            float y = centre + hs + 70 * kb;
            float x = (W - 2 * lb - e) / 2;
            Bouton(g, new RectangleF(x, y, lb, hb), "Oui, éteindre", "", "eteindre", Allure.Plein, Eteindre);
            Bouton(g, new RectangleF(x + lb + e, y, lb, hb), "Non, revenir", "", "maison", Allure.Contour, delegate { AllerA(Page.Accueil); });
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
            Font ft = Marque.Titre(30 * kt, true), fx = Marque.Texte(23 * kt, false);
            float ht = ft.GetHeight(g);
            Texte(g, titre, ft, Marque.Marine, new RectangleF(r.X + p, r.Y + p * 0.8f, r.Width - 2 * p, ht), StringAlignment.Near, StringAlignment.Near);
            float y = r.Y + p * 0.8f + ht + 6 * kb;
            SizeF taille = g.MeasureString(texte, fx, (int)(r.Width - 2 * p));
            Texte(g, texte, fx, Marque.Gris, new RectangleF(r.X + p, y, r.Width - 2 * p, taille.Height + 2), StringAlignment.Near, StringAlignment.Near);
            return y + taille.Height + 10 * kb;
        }

        void BoutonRetour(Graphics g, int W, int H)
        {
            float l = Math.Min(W * 0.44f, 700 * kb), h = 100 * kb;
            Bouton(g, new RectangleF((W - l) / 2, H - 134 * kb, l, h), "Revenir à l'accueil", "", "maison", Allure.Contour, delegate { AllerA(Page.Accueil); });
        }

        void Bouton(Graphics g, RectangleF r, string titre, string sousTitre, string icone, Allure allure, MethodInvoker action)
        {
            Bouton(g, r, titre, sousTitre, icone, allure, action, 30);
        }

        void Bouton(Graphics g, RectangleF r, string titre, string sousTitre, string icone, Allure allure, MethodInvoker action, float police)
        {
            bool actif = Active(zones.Count);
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
                default:
                    fond = actif ? Marque.FondSurvol : Color.White; bord = actif ? Marque.Bleu : Marque.GrisClair; texte = Marque.Marine; texte2 = Marque.Gris; ep = (actif ? 4 : 1.5f) * kb;
                    break;
            }
            float rayon = Math.Min(20 * kb, r.Height / 2);
            Carte(g, r, fond, bord, ep, rayon);
            Selection(g, r, zones.Count, rayon);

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
            Ajouter(r, action);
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

        static void Texte(Graphics g, string texte, Font police, Color couleur, RectangleF r, StringAlignment horizontal, StringAlignment vertical)
        {
            using (StringFormat format = new StringFormat())
            using (SolidBrush b = new SolidBrush(couleur))
            {
                format.Alignment = horizontal;
                format.LineAlignment = vertical;
                format.Trimming = StringTrimming.EllipsisWord;
                if (r.Height < police.GetHeight() * 2.3f) format.FormatFlags |= StringFormatFlags.NoWrap;   // cadre d'une seule ligne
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
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96, 96);
            Font = new Font("Segoe UI", 10f);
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
        }
    }
}
