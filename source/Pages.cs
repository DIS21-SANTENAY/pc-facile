// « Mes pages » : les pages d'Internet gardées pour la personne, montrées en grandes cartes quand elle
// ouvre Internet. Le technicien en pose d'avance (impôts, Ameli, banque) ; elle ajoute les siennes avec
// « Garder cette page ». Fichier pages.txt, à côté de reglages.txt :
//   page=technicien|Les impôts|https://www.impots.gouv.fr
//   page=elle|Blanquette de veau|https://...

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Dis21.PcFacile
{
    class PageGardee
    {
        public string Titre = "", Adresse = "";
        public bool Technicien;
        public PageGardee(string titre, string adresse, bool technicien) { Titre = titre; Adresse = adresse; Technicien = technicien; }
    }

    static class PagesGardees
    {
        public const int Maximum = 8;
        static List<PageGardee> liste;

        static string Fichier { get { return Path.Combine(Reglages.Dossier, "pages.txt"); } }

        public static List<PageGardee> Liste
        {
            get
            {
                if (liste == null) liste = Charger();
                return liste;
            }
        }

        static List<PageGardee> Charger()
        {
            List<PageGardee> pages = new List<PageGardee>();
            if (!Programme.Demo)
                try
                {
                    if (File.Exists(Fichier))
                    {
                        foreach (string brute in File.ReadAllLines(Fichier, Encoding.UTF8))
                        {
                            if (!brute.StartsWith("page=")) continue;
                            string[] m = brute.Substring(5).Split(new char[] { '|' }, 3);
                            if (m.Length == 3 && m[1].Trim().Length > 0 && EstAdresse(m[2].Trim())) pages.Add(new PageGardee(m[1].Trim(), m[2].Trim(), m[0].Trim() == "technicien"));
                        }
                        return pages;
                    }
                }
                catch (Exception ex) { Journal.Noter("pages gardées illisibles : " + ex.Message); }
            pages.Add(new PageGardee("Les impôts", "https://www.impots.gouv.fr", true));
            pages.Add(new PageGardee("Ameli, ma santé", "https://www.ameli.fr", true));
            if (Programme.Demo)
            {
                pages.Add(new PageGardee("Ma banque", "https://www.banque-exemple.fr", true));
                pages.Add(new PageGardee("Blanquette de veau à l'ancienne", "https://www.recettes-exemple.fr/blanquette", false));
                pages.Add(new PageGardee("Tricoter une écharpe", "https://www.tricot-exemple.fr/echarpe", false));
            }
            return pages;
        }

        public static bool EstAdresse(string a)
        {
            return a.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || a.StartsWith("http://", StringComparison.OrdinalIgnoreCase);
        }

        public static bool Enregistrer()
        {
            if (Programme.Demo) return true;
            StringBuilder t = new StringBuilder();
            t.AppendLine("# Pages d'Internet gardées dans PC Facile : page=technicien ou elle|titre|adresse");
            foreach (PageGardee p in Liste) t.AppendLine("page=" + (p.Technicien ? "technicien" : "elle") + "|" + p.Titre.Replace("|", " ") + "|" + p.Adresse);
            return Reglages.EcrireSurement(Fichier, t.ToString());
        }

        public static PageGardee Trouver(string adresse)
        {
            string a = Comparable(adresse);
            foreach (PageGardee p in Liste) if (Comparable(p.Adresse) == a) return p;
            return null;
        }

        // Deux adresses sont la même page sans tenir compte de http ou https, de www, de la barre finale ni de l'ancre.
        static string Comparable(string adresse)
        {
            string a = Regex.Replace(adresse ?? "", @"^https?://(www\.)?", "", RegexOptions.IgnoreCase);
            int ancre = a.IndexOf('#');
            if (ancre >= 0) a = a.Substring(0, ancre);
            return a.TrimEnd('/').ToLowerInvariant();
        }

        // Ce qu'il faut garder d'une page : derrière une connexion, l'adresse exacte ne marcherait plus
        // demain, on garde donc l'entrée du site.
        public static PageGardee Preparer(string titre, string adresse, string site, out bool entree)
        {
            Uri u;
            entree = false;
            if (!Uri.TryCreate(adresse, UriKind.Absolute, out u)) return null;
            if (Regex.IsMatch(u.Host, @"(^|\.)(impots\.gouv\.fr|ameli\.fr|caf\.fr|ants\.gouv\.fr|lassuranceretraite\.fr)$", RegexOptions.IgnoreCase)
                || Regex.IsMatch(u.PathAndQuery, "login|connexion|session|token|authent|espace-?client|mon-?compte", RegexOptions.IgnoreCase))
            {
                adresse = u.Scheme + "://" + (site.EndsWith("gouv.fr") || u.Host.StartsWith("www.") ? "www." + site : u.Host) + "/";
                titre = site;   // le titre de l'article ne dirait pas où mène l'entrée du site
                entree = true;
            }
            return new PageGardee(TitreCourt(titre, site), adresse, false);
        }

        // « Blanquette de veau à l'ancienne : la meilleure recette | Un site » devient « Blanquette de veau à l'ancienne ».
        static string TitreCourt(string titre, string site)
        {
            string t = Regex.Replace(titre ?? "", @"\s+", " ").Trim();
            foreach (string coupe in Regex.Split(t, @" [-\u2013\u2014|\u00b7:] "))
                if (coupe.Trim().Length >= 6) { t = coupe.Trim(); break; }
            if (t.Length == 0) t = site;
            return t.Length > 46 ? t.Substring(0, 44).TrimEnd() + "..." : t;
        }
    }

    // Réglage des pages par le technicien : un tableau titre et adresse, comme pour les boutons.
    class FenetrePages : Form
    {
        readonly DataGridView grille = new DataGridView();

        public FenetrePages()
        {
            Text = "Pages d'Internet proposées" + (Programme.Demo ? " (démonstration)" : "");
            Icon = Marque.Icone();
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.None;   // mise à l'échelle par Echelle.Ajuster, en fin de constructeur
            Font = Echelle.Police(13);
            BackColor = Color.White;
            ClientSize = new Size(760, 400);
            Label aide = new Label();
            aide.Text = "Ces cartes s'affichent quand la personne ouvre Internet. Pensez à sa banque et à sa mutuelle. Huit pages au plus, celles qu'elle garde elle-même comprises.";
            aide.ForeColor = Marque.Marine;
            aide.SetBounds(20, 14, 720, 40);
            grille.SetBounds(20, 60, 720, 270);
            grille.AllowUserToResizeRows = false;
            grille.RowHeadersVisible = false;
            grille.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grille.MultiSelect = false;
            grille.BackgroundColor = Color.White;
            DataGridViewTextBoxColumn titre = new DataGridViewTextBoxColumn(); titre.HeaderText = "Titre"; titre.Width = 240;
            DataGridViewTextBoxColumn adresse = new DataGridViewTextBoxColumn(); adresse.HeaderText = "Adresse (https://...)"; adresse.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            grille.Columns.AddRange(new DataGridViewColumn[] { titre, adresse });
            foreach (PageGardee p in PagesGardees.Liste) grille.Rows[grille.Rows.Add(p.Titre, p.Adresse)].Tag = p;
            Button ok = new Button(); ok.Text = "Enregistrer"; ok.SetBounds(520, 348, 110, 34); ok.Click += delegate { Valider(); };
            Button annuler = new Button(); annuler.Text = "Annuler"; annuler.DialogResult = DialogResult.Cancel; annuler.SetBounds(640, 348, 100, 34);
            Button supprimer = new Button(); supprimer.Text = "Supprimer"; supprimer.SetBounds(20, 348, 110, 34);
            supprimer.Click += delegate { if (grille.CurrentRow != null && !grille.CurrentRow.IsNewRow) grille.Rows.Remove(grille.CurrentRow); };
            Controls.AddRange(new Control[] { aide, grille, ok, annuler, supprimer });
            CancelButton = annuler;
            Echelle.Ajuster(this);
        }

        void Valider()
        {
            grille.EndEdit();
            List<PageGardee> pages = new List<PageGardee>();
            foreach (DataGridViewRow r in grille.Rows)
            {
                if (r.IsNewRow) continue;
                string t = Convert.ToString(r.Cells[0].Value ?? "").Trim(), a = Convert.ToString(r.Cells[1].Value ?? "").Trim();
                if (t.Length == 0 && a.Length == 0) continue;
                if (a.Length > 0 && a.IndexOf("://") < 0) a = "https://" + a;
                Uri u;
                if (t.Length == 0 || !PagesGardees.EstAdresse(a) || !Uri.TryCreate(a, UriKind.Absolute, out u))
                {
                    MessageBox.Show(this, "Il manque un titre ou une adresse valable sur la ligne « " + (t.Length > 0 ? t : a) + " ».", "PC Facile", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                PageGardee ancienne = r.Tag as PageGardee;
                pages.Add(new PageGardee(t, a, ancienne == null || ancienne.Technicien));
            }
            if (pages.Count > PagesGardees.Maximum)
            {
                MessageBox.Show(this, "Huit pages au plus : enlevez-en " + (pages.Count - PagesGardees.Maximum) + ".", "PC Facile", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            PagesGardees.Liste.Clear();
            PagesGardees.Liste.AddRange(pages);
            if (!PagesGardees.Enregistrer()) MessageBox.Show(this, "Les pages n'ont pas pu être enregistrées.", "PC Facile", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
