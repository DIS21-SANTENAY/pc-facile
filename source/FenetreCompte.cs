// Réglage du compte de messagerie par le technicien : l'adresse suffit le plus souvent, les serveurs
// des fournisseurs courants sont connus. « Essayer » vérifie la réception et l'envoi sans rien envoyer.
// Fenêtre classique, comme les autres réglages : elle n'est pas faite pour le client.

using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace Dis21.PcFacile
{
    class FenetreCompte : Form
    {
        readonly TextBox adresse = new TextBox(), nom = new TextBox(), motDePasse = new TextBox(), utilisateur = new TextBox(), entrant = new TextBox(), sortant = new TextBox();
        readonly NumericUpDown portEntrant = new NumericUpDown(), portSortant = new NumericUpDown();
        readonly Label remarque = new Label(), resultat = new Label();
        readonly Button essayer, enregistrer;
        readonly bool existe;

        public FenetreCompte(string nomClient)
        {
            Text = "PC Facile, compte de messagerie";
            Icon = Marque.Icone();
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96, 96);
            Font = new Font("Segoe UI", 9.75f);
            BackColor = Color.White;
            ClientSize = new Size(640, 470);

            Ligne("Adresse mail du client", 20, 16, 290, adresse);
            Ligne("Nom vu par ses correspondants", 330, 16, 290, nom);
            Ligne("Mot de passe de la messagerie", 20, 78, 290, motDePasse);
            motDePasse.UseSystemPasswordChar = true;
            Ligne("Identifiant (le plus souvent l'adresse)", 330, 78, 290, utilisateur);
            Ligne("Serveur entrant (IMAP)", 20, 140, 200, entrant);
            Port(portEntrant, 230, 162);
            Ligne("Serveur sortant (SMTP)", 330, 140, 200, sortant);
            Port(portSortant, 540, 162);
            portSortant.Value = 465;
            remarque.ForeColor = Marque.Marine;
            remarque.SetBounds(20, 204, 600, 62);
            resultat.SetBounds(20, 312, 600, 60);
            Controls.AddRange(new Control[] { remarque, resultat });

            essayer = Bouton("Essayer", 20, 272, 140, Essayer);
            Bouton("Importer un carnet...", 170, 272, 180, Importer);
            Label aide = new Label();
            aide.Text = "Le mot de passe est chiffré par Windows pour cette session et ne quitte pas l'ordinateur, sauf vers la messagerie. Carnet : fichier .vcf ou .csv de Thunderbird, Outlook, Gmail ou d'un téléphone.";
            aide.ForeColor = Marque.Gris;
            aide.SetBounds(20, 376, 600, 40);
            Controls.Add(aide);
            enregistrer = Bouton("Enregistrer", 390, 426, 120, Enregistrer);
            enregistrer.BackColor = Marque.Bleu; enregistrer.ForeColor = Color.White; enregistrer.FlatStyle = FlatStyle.Flat; enregistrer.FlatAppearance.BorderSize = 0;
            CancelButton = Bouton("Fermer", 520, 426, 100, delegate { Close(); });

            CompteMail c = CompteMail.Charger();
            existe = c != null;
            if (existe)
            {
                Bouton("Enlever ce compte", 20, 426, 160, Enlever);
                adresse.Text = c.Adresse; nom.Text = c.Nom; utilisateur.Text = c.Utilisateur; motDePasse.Text = c.MotDePasse;
                entrant.Text = c.Entrant; sortant.Text = c.Sortant; portEntrant.Value = c.PortEntrant; portSortant.Value = c.PortSortant;
            }
            else { nom.Text = nomClient; remarque.Text = "Saisissez l'adresse : les serveurs se remplissent tout seuls."; }
            adresse.Leave += delegate { if (adresse.Modified) { adresse.Modified = false; Deviner(); } };
        }

        void Ligne(string texte, int x, int y, int l, TextBox champ)
        {
            Label e = new Label();
            e.Text = texte; e.ForeColor = Marque.Marine; e.AutoSize = true; e.Location = new Point(x, y);
            champ.SetBounds(x, y + 22, l, 26);
            Controls.AddRange(new Control[] { e, champ });
        }

        void Port(NumericUpDown champ, int x, int y)
        {
            champ.Minimum = 1; champ.Maximum = 65535; champ.Value = 993;
            champ.SetBounds(x, y, 80, 26);
            Controls.Add(champ);
        }

        Button Bouton(string texte, int x, int y, int l, MethodInvoker action)
        {
            Button b = new Button();
            b.Text = texte;
            b.SetBounds(x, y, l, 32);
            b.Click += delegate { action(); };
            Controls.Add(b);
            return b;
        }

        void Deviner()
        {
            if (!Redaction.AdresseValable(adresse.Text.Trim())) return;
            CompteMail c = new CompteMail();
            c.Adresse = adresse.Text.Trim();
            string mot = c.Deviner();
            utilisateur.Text = c.Utilisateur; entrant.Text = c.Entrant; sortant.Text = c.Sortant;
            portEntrant.Value = c.PortEntrant; portSortant.Value = c.PortSortant;
            remarque.Text = mot == null ? "Fournisseur inconnu : serveurs supposés, à vérifier avant d'essayer." : mot.Length > 0 ? mot : "Fournisseur connu : il ne manque que le mot de passe.";
        }

        CompteMail Lire()
        {
            CompteMail c = new CompteMail();
            c.Adresse = adresse.Text.Trim(); c.Nom = nom.Text.Trim(); c.Utilisateur = utilisateur.Text.Trim(); c.MotDePasse = motDePasse.Text;
            c.Entrant = entrant.Text.Trim(); c.Sortant = sortant.Text.Trim(); c.PortEntrant = (int)portEntrant.Value; c.PortSortant = (int)portSortant.Value;
            if (Redaction.AdresseValable(c.Adresse) && c.Entrant.Length > 0 && c.Sortant.Length > 0 && c.MotDePasse.Length > 0) return c;
            Dire("Il manque l'adresse, le mot de passe ou un serveur.", false);
            return null;
        }

        void Dire(string texte, bool bien) { resultat.ForeColor = bien ? Marque.Vert : Marque.Rouge; resultat.Text = texte; }

        void Essayer()
        {
            CompteMail c = Lire();
            if (c == null) return;
            if (Programme.Demo) { Dire("Mode démonstration : aucun essai n'est fait.", true); return; }
            essayer.Enabled = enregistrer.Enabled = false;
            resultat.ForeColor = Marque.Gris;
            resultat.Text = "Essai en cours, jusqu'à une minute...";
            Thread fil = new Thread(delegate ()
            {
                string mot; bool bien = false;
                try { mot = BoiteImap.Essayer(c); bien = true; }
                catch (Exception ex) { mot = ex is MailKit.Security.AuthenticationException ? "Identifiant ou mot de passe refusé. " + remarqueDe(c) : ex.GetType().Name + " : " + ex.Message; }
                try { BeginInvoke(new MethodInvoker(delegate { essayer.Enabled = enregistrer.Enabled = true; Dire(mot, bien); })); } catch { }
            });
            fil.IsBackground = true;
            fil.Start();
        }

        static string remarqueDe(CompteMail c)
        {
            CompteMail d = new CompteMail();
            d.Adresse = c.Adresse;
            return d.Deviner() ?? "";
        }

        void Enregistrer()
        {
            CompteMail c = Lire();
            if (c == null) return;
            if (!c.Enregistrer()) { Dire("Le compte n'a pas pu être enregistré dans " + Reglages.Dossier + ".", false); return; }
            DialogResult = DialogResult.OK;
            Close();
        }

        void Enlever()
        {
            if (MessageBox.Show(this, "Enlever ce compte de PC Facile ? Les mails restent chez le fournisseur. Le mail commencé, s'il y en a un, sera effacé.", "PC Facile", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            CompteMail.Effacer();
            Close();
        }

        void Importer()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = "Carnets d'adresses (*.vcf;*.csv)|*.vcf;*.csv";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    int n = Carnet.Importer(d.FileName);
                    Dire(n == 0 ? "Aucune nouvelle personne trouvée dans ce fichier." : n + (n > 1 ? " personnes ajoutées" : " personne ajoutée") + " au carnet.", n > 0);
                }
                catch (Exception ex) { Dire("Fichier illisible : " + ex.Message, false); }
            }
        }
    }
}
