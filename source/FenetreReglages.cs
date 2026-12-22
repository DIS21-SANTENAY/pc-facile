// Réglages du technicien DIS21 : la personne, ses boutons, la taille du texte, le démarrage
// avec Windows, l'installation sur le poste. Fenêtre classique : elle n'est pas faite pour le client.

using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Dis21.PcFacile
{
    class FenetreReglages : Form
    {
        readonly Reglages reglages;
        readonly TextBox prenom = new TextBox(), client = new TextBox(), telephone = new TextBox(), aide = new TextBox(), code = new TextBox();
        readonly ComboBox taille = new ComboBox();
        readonly CheckBox boutonAccueil = new CheckBox(), demarrage = new CheckBox(), bloqueur = new CheckBox(), cookies = new CheckBox();
        readonly DataGridView tuiles = new DataGridView();
        public bool Quitter;

        public FenetreReglages(Reglages r)
        {
            reglages = r;
            Text = "PC Facile, réglages DIS21" + (Programme.Demo ? " (démonstration)" : "");
            Icon = Marque.Icone();
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96, 96);
            Font = new Font("Segoe UI", 9.75f);
            BackColor = Color.White;
            ClientSize = new Size(920, 700);

            // Bandeau aux couleurs de DIS21.
            Panel bandeau = new Panel();
            bandeau.SetBounds(0, 0, 920, 64);
            bandeau.BackColor = Marque.Marine;
            Label titre = new Label();
            titre.Text = "Réglages de PC Facile";
            titre.ForeColor = Color.White;
            titre.Font = new Font("Segoe UI Semibold", 15f);
            titre.SetBounds(20, 14, 500, 34);
            Label coordonnees = new Label();
            coordonnees.Text = Marque.Societe + ", " + Marque.Telephone;
            coordonnees.ForeColor = Marque.Ciel;
            coordonnees.TextAlign = ContentAlignment.MiddleRight;
            coordonnees.SetBounds(540, 14, 360, 34);
            bandeau.Controls.Add(titre);
            bandeau.Controls.Add(coordonnees);
            Controls.Add(bandeau);

            int y = 80;
            Etiquette("Prénom affiché (« Bonjour ... »)", 20, y); prenom.SetBounds(20, y + 22, 280, 26);
            Etiquette("Nom du client (pour DIS21)", 320, y); client.SetBounds(320, y + 22, 280, 26);
            Etiquette("Téléphone du client", 620, y); telephone.SetBounds(620, y + 22, 280, 26);
            Controls.AddRange(new Control[] { prenom, client, telephone });
            y += 62;

            Etiquette("Taille du texte", 20, y);
            taille.DropDownStyle = ComboBoxStyle.DropDownList;
            taille.Items.AddRange(new object[] { "Normale", "Grande", "Très grande" });
            taille.SetBounds(20, y + 22, 280, 26);
            boutonAccueil.Text = "Bouton « Accueil » toujours visible en haut de l'écran";
            boutonAccueil.SetBounds(320, y + 22, 340, 26);
            bloqueur.Text = "Bloquer les publicités dans Internet";
            bloqueur.SetBounds(670, y + 22, 240, 26);
            Controls.AddRange(new Control[] { taille, boutonAccueil, bloqueur });
            y += 64;

            Etiquette("Boutons de l'accueil (dans l'ordre d'affichage)", 20, y);
            y += 24;
            tuiles.SetBounds(20, y, 880, 184);
            tuiles.AllowUserToAddRows = false;
            tuiles.AllowUserToResizeRows = false;
            tuiles.RowHeadersVisible = false;
            tuiles.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            tuiles.MultiSelect = false;
            tuiles.BackgroundColor = Color.White;
            tuiles.BorderStyle = BorderStyle.FixedSingle;
            DataGridViewCheckBoxColumn cVisible = new DataGridViewCheckBoxColumn(); cVisible.HeaderText = "Affiché"; cVisible.Width = 62;
            DataGridViewTextBoxColumn cLibelle = new DataGridViewTextBoxColumn(); cLibelle.HeaderText = "Libellé"; cLibelle.Width = 160;
            DataGridViewComboBoxColumn cIcone = new DataGridViewComboBoxColumn(); cIcone.HeaderText = "Icône"; cIcone.Width = 110;
            cIcone.Items.AddRange(Dessin.Noms); cIcone.FlatStyle = FlatStyle.Flat;
            DataGridViewTextBoxColumn cCible = new DataGridViewTextBoxColumn(); cCible.HeaderText = "Ce qui s'ouvre"; cCible.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            tuiles.Columns.AddRange(new DataGridViewColumn[] { cVisible, cLibelle, cIcone, cCible });
            tuiles.DataError += delegate (object s, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };
            Controls.Add(tuiles);

            y += 190;
            int bx = 20;
            Bouton("Ajouter", bx, y, delegate { int i = tuiles.Rows.Add(true, "Nouveau bouton", "etoile", "https://"); Choisir(i); });
            Bouton("Supprimer", bx += 124, y, delegate { if (Ligne() >= 0) tuiles.Rows.RemoveAt(Ligne()); });
            Bouton("Monter", bx += 124, y, delegate { Deplacer(-1); });
            Bouton("Descendre", bx += 124, y, delegate { Deplacer(1); });
            Bouton("Programme...", bx += 138, y, ChoisirProgramme);
            Bouton("Dossier...", bx += 124, y, ChoisirDossier);
            Bouton("Essayer", bx += 124, y, Essayer);
            y += 36;

            // Mes mails : c'est maintenant, pendant que le technicien est là, qu'il faut savoir ce qui s'ouvrira.
            string messagerie = Actions.MessagerieAuto();
            Label mails = new Label();
            Action dire = delegate
            {
            CompteMail compte = CompteMail.Charger();
            mails.Text = compte != null ? "Mes mails s'ouvre dans PC Facile : " + compte.Adresse + "." : messagerie != null ? "Mes mails (mail:auto) ouvrira : " + Actions.NomMessagerie(messagerie) + "."
                : "Aucune messagerie sur ce poste : réglez-la avec le bouton Messagerie, à droite.";
            mails.ForeColor = compte != null || messagerie != null ? Marque.Vert : Marque.Rouge;
            };
            dire();
            mails.SetBounds(20, y + 4, 600, 22);
            Button reglerMails = new Button();
            reglerMails.Text = "Messagerie...";
            reglerMails.SetBounds(638, y, 128, 30);
            reglerMails.Click += delegate { using (FenetreCompte f = new FenetreCompte(client.Text.Trim())) f.ShowDialog(this); dire(); };
            Button pages = new Button();
            pages.Text = "Pages d'Internet...";
            pages.SetBounds(772, y, 128, 30);
            pages.Click += delegate { using (FenetrePages f = new FenetrePages()) f.ShowDialog(this); };
            Controls.AddRange(new Control[] { mails, reglerMails, pages });
            y += 32;

            Label aideCible = new Label();
            aideCible.Text = "Ce qui s'ouvre : internet: (Mes pages), une adresse web, dossier:Documents (Mes papiers), dossier:Images (Mes photos), dossier:Musique, "
                           + "mail:auto (Mes mails), carnet:, apprendre:, windows:, whatsapp:, ou le chemin d'un programme. Avec externe: devant, hors de PC Facile.";
            aideCible.ForeColor = Marque.Gris;
            aideCible.SetBounds(20, y, 880, 38);
            Controls.Add(aideCible);
            y += 40;

            Etiquette("Aide à distance : programme ou adresse ouvert par le bouton « Montrer mon écran » (vide : pas de bouton)", 20, y);
            aide.SetBounds(20, y + 22, 740, 26);
            Bouton("Parcourir...", 772, y + 20, delegate
            {
                using (OpenFileDialog d = new OpenFileDialog())
                {
                    d.Filter = "Programmes (*.exe)|*.exe|Tous les fichiers|*.*";
                    if (d.ShowDialog(this) == DialogResult.OK) aide.Text = d.FileName;
                }
            });
            Label isl = new Label();
            isl.Text = Actions.IslPresent() ? "ISL AlwaysOn est installé sur ce poste : le technicien peut s'y connecter." : "ISL AlwaysOn n'est pas installé sur ce poste.";
            isl.ForeColor = Marque.Gris;
            isl.SetBounds(20, y + 50, 740, 20);
            Controls.AddRange(new Control[] { aide, isl });
            y += 76;

            Etiquette("Nouveau code technicien (vide : inchangé)", 20, y);
            code.SetBounds(20, y + 22, 280, 26);
            code.UseSystemPasswordChar = true;
            demarrage.Text = "Démarrer PC Facile avec Windows";
            demarrage.SetBounds(320, y + 22, 280, 26);
            cookies.Text = "Refuser les cookies automatiquement";
            cookies.SetBounds(610, y + 22, 300, 26);
            Controls.AddRange(new Control[] { demarrage, code, cookies });
            y += 62;

            ClientSize = new Size(920, y + 56);
            Panel bas = new Panel();
            bas.SetBounds(0, y, 920, 56);
            bas.BackColor = Marque.Fond;
            Controls.Add(bas);
            Button installer = BoutonBas("Installer sur ce poste", 20, 170, Installer);
            Button quitter = BoutonBas("Quitter PC Facile", 200, 150, delegate
            {
                if (MessageBox.Show(this, "Fermer PC Facile ? La personne retrouvera le bureau Windows habituel.", "PC Facile",
                                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                { Quitter = true; Close(); }
            });
            Button enregistrer = BoutonBas("Enregistrer", 680, 110, Enregistrer);
            enregistrer.BackColor = Marque.Bleu; enregistrer.ForeColor = Color.White; enregistrer.FlatStyle = FlatStyle.Flat;
            enregistrer.FlatAppearance.BorderSize = 0;
            Button annuler = BoutonBas("Annuler", 800, 100, delegate { Close(); });
            bas.Controls.AddRange(new Control[] { installer, quitter, enregistrer, annuler });
            if (Programme.Demo)
            {
                Label demo = new Label();
                demo.Text = "Démonstration : rien n'est enregistré ni installé.";
                demo.ForeColor = Marque.Rouge;
                demo.SetBounds(366, 19, 300, 20);
                bas.Controls.Add(demo);
            }
            CancelButton = annuler;

            Remplir();
        }

        void Remplir()
        {
            prenom.Text = reglages.Prenom;
            client.Text = reglages.NomClient;
            telephone.Text = reglages.TelephoneClient;
            taille.SelectedIndex = Math.Max(0, Math.Min(2, reglages.Taille));
            boutonAccueil.Checked = reglages.BoutonAccueil;
            bloqueur.Checked = reglages.BloqueurPub;
            cookies.Checked = reglages.RefusCookies;
            aide.Text = reglages.AideDistance;
            demarrage.Checked = Programme.Demo || Actions.DemarrageAutomatique();
            foreach (Tuile t in reglages.Tuiles)
            {
                string icone = Array.IndexOf(Dessin.Noms, t.Icone) >= 0 ? t.Icone : "etoile";
                tuiles.Rows.Add(t.Visible, t.Libelle, icone, t.Cible);
            }
        }

        void Enregistrer()
        {
            if (!Garder()) return;
            DialogResult = DialogResult.OK;
            Close();
        }

        // Enregistre ce qui est saisi. Faux si le fichier n'a pas pu être écrit.
        bool Garder()
        {
            tuiles.EndEdit();
            reglages.Prenom = prenom.Text.Trim();
            reglages.NomClient = client.Text.Trim();
            reglages.TelephoneClient = telephone.Text.Trim();
            reglages.Taille = taille.SelectedIndex;
            reglages.BoutonAccueil = boutonAccueil.Checked;
            reglages.BloqueurPub = bloqueur.Checked;   // pris en compte au prochain démarrage de PC Facile
            reglages.RefusCookies = cookies.Checked;
            reglages.AideDistance = aide.Text.Trim();
            if (code.Text.Length > 0) reglages.ChangerCode(code.Text);
            reglages.Tuiles.Clear();
            foreach (DataGridViewRow ligne in tuiles.Rows)
            {
                Tuile t = new Tuile();
                t.Visible = ligne.Cells[0].Value is bool && (bool)ligne.Cells[0].Value;
                t.Libelle = Convert.ToString(ligne.Cells[1].Value ?? "").Trim();
                t.Icone = Convert.ToString(ligne.Cells[2].Value ?? "etoile");
                t.Cible = Convert.ToString(ligne.Cells[3].Value ?? "").Trim();
                if (t.Libelle.Length > 0) reglages.Tuiles.Add(t);
            }
            if (!Programme.Demo)
            {
                try
                {
                    if (demarrage.Checked != Actions.DemarrageAutomatique()) Actions.DemarrageAutomatique(demarrage.Checked, Application.ExecutablePath);
                }
                catch (Exception ex) { MessageBox.Show(this, "Démarrage avec Windows non modifié : " + ex.Message, "PC Facile"); }
                if (!reglages.Enregistrer())
                {
                    MessageBox.Show(this, "Les réglages n'ont pas pu être enregistrés dans " + Reglages.Fichier + ".", "PC Facile", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
            }
            return true;
        }

        void Installer()
        {
            if (Programme.Demo)
            {
                MessageBox.Show(this, "Mode démonstration : rien n'est installé.", "PC Facile");
                return;
            }
            if (prenom.Text.Trim().Length == 0 || telephone.Text.Trim().Length == 0)
                if (MessageBox.Show(this, "Prénom ou téléphone vide : DIS21 ne saura pas bien qui demande à être rappelé.\n\nInstaller quand même ?", "PC Facile",
                                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            if (!Garder()) return;   // installer sans enregistrer perdrait tout ce qui vient d'être saisi
            try
            {
                string chemin = Actions.Installer();
                demarrage.Checked = true;
                MessageBox.Show(this, "PC Facile est installé dans :\n" + chemin + "\n\nIl démarrera avec Windows, et un raccourci « PC Facile » est sur le bureau.",
                                "PC Facile", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Installation impossible : " + ex.Message, "PC Facile", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        int Ligne()
        {
            return tuiles.CurrentRow == null ? -1 : tuiles.CurrentRow.Index;
        }

        void Choisir(int i)
        {
            if (i < 0 || i >= tuiles.Rows.Count) return;
            tuiles.ClearSelection();
            tuiles.CurrentCell = tuiles.Rows[i].Cells[1];
            tuiles.Rows[i].Selected = true;
        }

        void Deplacer(int sens)
        {
            int i = Ligne();
            int j = i + sens;
            if (i < 0 || j < 0 || j >= tuiles.Rows.Count) return;
            tuiles.EndEdit();
            DataGridViewRow ligne = tuiles.Rows[i];
            tuiles.Rows.RemoveAt(i);
            tuiles.Rows.Insert(j, ligne);
            Choisir(j);
        }

        void ChoisirProgramme()
        {
            int i = Ligne();
            if (i < 0) return;
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = "Programmes et raccourcis (*.exe;*.lnk)|*.exe;*.lnk|Tous les fichiers|*.*";
                d.DereferenceLinks = false;
                if (d.ShowDialog(this) == DialogResult.OK) tuiles.Rows[i].Cells[3].Value = d.FileName;
            }
        }

        void ChoisirDossier()
        {
            int i = Ligne();
            if (i < 0) return;
            using (FolderBrowserDialog d = new FolderBrowserDialog())
            {
                if (d.ShowDialog(this) == DialogResult.OK) tuiles.Rows[i].Cells[3].Value = "dossier:" + d.SelectedPath;
            }
        }

        void Essayer()
        {
            int i = Ligne();
            if (i < 0) return;
            tuiles.EndEdit();
            string cible = Convert.ToString(tuiles.Rows[i].Cells[3].Value ?? "");
            if (Programme.Demo) { MessageBox.Show(this, "Mode démonstration : « " + cible + " » s'ouvrirait.", "PC Facile"); return; }
            string erreur;
            if (!Actions.Ouvrir(cible, out erreur)) MessageBox.Show(this, "Ne s'ouvre pas : " + erreur, "PC Facile", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        void Etiquette(string texte, int x, int y)
        {
            Label l = new Label();
            l.Text = texte;
            l.ForeColor = Marque.Marine;
            l.AutoSize = true;
            l.Location = new Point(x, y);
            Controls.Add(l);
        }

        void Bouton(string texte, int x, int y, MethodInvoker action)
        {
            Button b = new Button();
            b.Text = texte;
            b.SetBounds(x, y, x == 772 ? 128 : 118, 30);
            b.Click += delegate { action(); };
            Controls.Add(b);
        }

        static Button BoutonBas(string texte, int x, int largeur, MethodInvoker action)
        {
            Button b = new Button();
            b.Text = texte;
            b.SetBounds(x, 11, largeur, 34);
            b.Click += delegate { action(); };
            return b;
        }
    }
}
