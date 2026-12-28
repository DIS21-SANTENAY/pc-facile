// Apprendre : de courtes leçons pour oser se servir de Windows, et le bouton discret « Aller sur Windows ».
// Cinq sortes d'étapes :
//   lire      une explication et un dessin
//   geste     un exercice dessiné ici, sans aucun risque (cliquer, glisser, écrire, une fausse fenêtre)
//   jeu       un jeu d'apprentissage (AccueilJeux.cs) : paires, trier, ordre, mot, chasse, ballons, puzzle, lettres
//   quiz      une situation, deux ou trois réponses, toujours une explication
//   windows   le geste pour de vrai : PC Facile se met de côté et un petit guide reste à l'écran
// On peut s'arrêter quand on veut, passer une étape, revenir en arrière : rien n'est noté ni jugé.
// Le contenu est dans lecons.json, les rouages (guide, contrôles, cahier d'essai) dans Lecons.cs.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Dis21.PcFacile
{
    partial class FenetreAccueil
    {
        bool surWindows;                       // PC Facile s'est mis de côté : le bouton Accueil reste à l'écran
        GuideWindows guide;

        ModuleLecon lecon;
        int etapeVue, reponseChoisie = -1;
        bool etapeFaite, aideVue;
        readonly System.Windows.Forms.Timer animation = new System.Windows.Forms.Timer();   // en marche seulement devant un jeu qui bouge
        Exercice exercice;
        TextBox champLecon;
        RectangleF cadreLecon;

        EtapeLecon Etape { get { return lecon == null || etapeVue >= lecon.etapes.Count ? null : lecon.etapes[etapeVue]; } }

        // ------------------------------------------------------------ aller sur Windows, et en revenir

        void PreparerLecons()
        {
            champLecon = NouveauChamp(false, 120);
            animation.Interval = 40;
            animation.Tick += delegate { TicJeu(); };
            champLecon.TextChanged += delegate { ExerciceEcrire e = exercice as ExerciceEcrire; if (e != null && page == Page.Lecon) { e.Lire(champLecon.Text); SuiteExercice(); } };
            champLecon.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; if (etapeFaite) EtapeSuivante(); } };
            // Rappelé par la barre des tâches plutôt que par le bouton Accueil : c'est un retour aussi.
            SizeChanged += delegate { if (surWindows && WindowState != FormWindowState.Minimized && Visible) { surWindows = false; FermerGuide(); Invalidate(); } };
        }

        void ProposerWindows()
        {
            Question q = new Question();
            q.Icone = "ecran";
            q.Titre = "Aller sur Windows ?";
            q.Texte = "Windows, c'est l'écran habituel de l'ordinateur, celui que montrent vos proches. PC Facile se met de côté sans se fermer.\n\nPour revenir ici, cliquez sur le bouton bleu Accueil, tout en haut de l'écran.";
            q.Ajouter("Aller sur Windows", "", "ecran", Allure.Plein, AllerSurWindows);
            if (Lecons.Modules.Count > 0) q.Ajouter("M'entraîner d'abord", "", "livre", Allure.Contour, delegate { OuvrirTheme(""); });
            q.Ajouter("Rester ici", "", "maison", Allure.Contour, delegate { AllerA(Page.Accueil); });
            Demander(q);
        }

        void AllerSurWindows()
        {
            AllerA(Page.Accueil);
            SeMettreDeCote();
        }

        void SeMettreDeCote()
        {
            WindowState = FormWindowState.Minimized;
            surWindows = true;   // après la réduction : SizeChanged ne doit pas y voir un retour
            if (flottant.IsDisposed) flottant = new BoutonAccueil(this);
            flottant.Montrer();
        }

        void FermerGuide()
        {
            if (guide == null) return;
            GuideWindows g = guide;
            guide = null;
            g.Close();
            g.Dispose();
        }

        void DemarrerGuide()
        {
            if (Etape == null || Etape.type != "windows") return;
            FermerGuide();
            SeMettreDeCote();
            guide = new GuideWindows(kbEcran, kbEcran * reglages.Facteur, delegate { BeginInvoke(new MethodInvoker(SuiteDuGuide)); }, delegate { BeginInvoke(new MethodInvoker(RevenirALaLecon)); });
            guide.Montrer(Etape, EnteteGuide);
        }

        // L'échelle de l'écran : quand la fenêtre est réduite, kb ne veut plus rien dire.
        static float kbEcran { get { Rectangle r = Screen.PrimaryScreen.Bounds; return Math.Min(r.Width / 1600f, r.Height / 900f); } }
        string EnteteGuide { get { return lecon.titre + ", étape " + (etapeVue + 1) + " sur " + lecon.etapes.Count; } }

        // Plusieurs étapes de suite dans Windows : le guide enchaîne sans repasser par PC Facile.
        void SuiteDuGuide()
        {
            if (guide == null || lecon == null) return;
            if (etapeVue + 1 < lecon.etapes.Count && lecon.etapes[etapeVue + 1].type == "windows")
            {
                PoserEtape(etapeVue + 1);
                guide.Montrer(Etape, EnteteGuide);
                return;
            }
            EtapeSuivante();
            RevenirALaLecon();
        }

        void RevenirALaLecon()
        {
            FermerGuide();
            Page voulue = page == Page.Apprendre ? Page.Apprendre : Page.Lecon;
            Montrer();
            AllerA(voulue);
        }

        // ------------------------------------------------------------ la liste des leçons

        string themeVu = "";                   // le thème ouvert, vide sur la page des thèmes

        void OuvrirTheme(string id) { themeVu = id; AllerA(Page.Apprendre); }

        void PageApprendre(Graphics g, int W, int H, float haut)
        {
            if (Lecons.Modules.Count == 0) { TitrePage(g, "Apprendre", "", 56 * kb, haut + 24 * kb, W - 112 * kb); BoutonRetour(g, W, H); return; }
            if (themeVu.Length == 0) PageThemes(g, W, H, haut); else PageTheme(g, W, H, haut);
        }

        // Les thèmes, avec ce qui est déjà fait dans chacun, et la leçon à reprendre.
        void PageThemes(Graphics g, int W, int H, float haut)
        {
            float m = 56 * kb, y = haut + 24 * kb, bas = H - 158 * kb, e = 22 * kb;
            int faites = Lecons.Modules.FindAll(delegate (ModuleLecon x) { return x.theme != "jeux" && Lecons.Finie(x); }).Count;
            string mot = faites == 0 ? "Choisissez ce qui vous intéresse. Rien ne peut s'abîmer, et vous vous arrêtez quand vous voulez." : faites == 1 ? "Vous avez déjà fait une leçon. Choisissez ce qui vous intéresse." : "Vous avez déjà fait " + faites + " leçons. Choisissez ce qui vous intéresse.";
            y = TitrePage(g, "Apprendre", mot, m, y, W - 2 * m) - 4 * kb;
            const int colonnes = 4;
            int n = Lecons.Themes.Length + 1, lignes = (n + colonnes - 1) / colonnes;
            float l = (W - 2 * m - (colonnes - 1) * e) / colonnes, h = (bas - y - (lignes - 1) * e) / lignes;
            for (int i = 0; i < n; i++)
            {
                bool cours = i == Lecons.Themes.Length;   // la dernière carte : le livret, à lire ou à imprimer
                string[] t = cours ? new string[] { "", "Le cours à lire", CoursClavier.Titre, "clavier" } : Lecons.Themes[i];
                List<ModuleLecon> siens = Lecons.DuTheme(t[0]);
                int fait = siens.FindAll(Lecons.Finie).Count;
                int ligne = i / colonnes, dansLigne = ligne == lignes - 1 ? n - ligne * colonnes : colonnes;
                RectangleF r = new RectangleF(m + (colonnes - dansLigne) * (l + e) / 2 + (i % colonnes) * (l + e), y + ligne * (h + e), l, h);
                bool actif = Active(zones.Count), jeu = t[0] == "jeux", tout = !cours && fait == siens.Count;
                Carte(g, r, actif ? Marque.FondSurvol : Color.White, actif || jeu ? Marque.Bleu : Marque.GrisClair, (actif ? 4 : jeu ? 3 : 1.5f) * kb, 24 * kb);
                Selection(g, r, zones.Count, 24 * kb);
                float d = Math.Min(h * 0.33f, 110 * kb) / Math.Max(1, reglages.Facteur * reglages.Facteur * 0.9f), lt = r.Width - 36 * kb, xt = r.X + 18 * kb;
                RectangleF rond = new RectangleF(r.X + (l - d) / 2, r.Y + h * 0.07f, d, d);
                using (SolidBrush b = new SolidBrush(tout ? Marque.Vert : actif || jeu ? Marque.Marine : Marque.Bleu)) g.FillEllipse(b, rond);
                Dessin.Icone(g, tout ? "coche" : t[3], RectangleF.Inflate(rond, -d * 0.25f, -d * 0.25f), Color.White);
                string etat = cours ? CoursClavier.Pages + " pages, s'imprime aussi" : jeu ? siens.Count + " jeux" : fait == 0 ? siens.Count + " leçons" : tout ? "Toutes faites, bravo" : fait + (fait > 1 ? " faites sur " : " faite sur ") + siens.Count;
                Font ft = Ajuster(g, t[1], Marque.Titre(30 * kt, true), lt, true), fd = Ajuster(g, etat, Marque.Texte(20 * kt, true), lt, false);
                float ht = ft.GetHeight(g), hd = fd.GetHeight(g), yt = rond.Bottom + 6 * kb, bt = r.Bottom - (fait > 0 && !jeu ? 20 : 8) * kb - hd;
                Texte(g, t[1], ft, Marque.Marine, new RectangleF(xt, yt, lt, ht), StringAlignment.Center, StringAlignment.Near);
                RectangleF rs = new RectangleF(xt, yt + ht, lt, Math.Max(10, bt - yt - ht));
                TexteQuiTient(g, t[2], 22 * kt, rs.Size, false, Marque.Gris, rs, StringAlignment.Center, StringAlignment.Center);
                Texte(g, etat, fd, tout ? Marque.Vert : Marque.Bleu, new RectangleF(xt, bt, lt, hd + 6 * kb), StringAlignment.Center, StringAlignment.Near);
                if (!jeu && fait > 0)
                {
                    RectangleF trait = new RectangleF(r.X + l * 0.16f, r.Bottom - 18 * kb, l * 0.68f, 8 * kb);
                    Carte(g, trait, Marque.GrisClair, Color.White, 0, 4 * kb);
                    Carte(g, new RectangleF(trait.X, trait.Y, Math.Max(trait.Height, trait.Width * fait / siens.Count), trait.Height), Marque.Vert, Color.White, 0, 4 * kb);
                }
                string id = t[0];
                if (cours) Ajouter(r, ProposerCours); else Ajouter(r, delegate { OuvrirTheme(id); });
            }
            ModuleLecon suite = Lecons.Conseillee;
            float lb = (W - 2 * m - e) / 2, yb = H - 134 * kb, hb = 100 * kb;
            if (suite == null) { BoutonRetour(g, W, H); return; }
            int reprise = Lecons.Reprise(suite);
            Bouton(g, new RectangleF(m, yb, lb, hb), (reprise > 0 ? "Reprendre : " : faites == 0 ? "Commencer par : " : "La suite : ") + suite.titre, reprise > 0 ? "Étape " + (reprise + 1) + " sur " + suite.etapes.Count : suite.minutes + " minutes", suite.icone, Allure.Plein, delegate { themeVu = suite.theme; OuvrirLecon(suite); });
            BoutonRetour(g, new RectangleF(m + lb + e, yb, lb, hb));
        }

        // ------------------------------------------------------------ le cours sur le clavier, en PDF

        void ProposerCours()
        {
            Question q = new Question();
            q.Icone = "clavier";
            q.Titre = "Le cours sur le clavier";
            q.Texte = "« " + CoursClavier.Titre + " » est un livret de DIS21 : " + CoursClavier.Pages + " pages faciles à lire, avec des exercices et leurs réponses." + (internetIntegre ? "\n\nLisez-le ici, à l'écran, ou imprimez-le pour le garder à côté de l'ordinateur." : "");
            q.Ajouter(internetIntegre ? "Le lire ici" : "Le lire", "", "livre", Allure.Plein, delegate { LireCours(false); });
            if (internetIntegre) q.Ajouter("L'imprimer", "", "imprimante", Allure.Contour, delegate { if (LireCours(false)) ImprimerPage(); });
            q.Ajouter("Revenir aux leçons", "", null, Allure.Contour, delegate { OuvrirTheme(""); });
            Demander(q);
        }

        // Vrai s'il est ouvert ici, dans PC Facile.
        bool LireCours(bool aideMemoire)
        {
            Papier p;
            try { p = CoursClavier.Preparer(aideMemoire); }
            catch (Exception ex)
            {
                Journal.Noter("cours non ouvert : " + ex.Message);
                OuvrirTheme("");
                Bulle("Le cours ne s'ouvre pas. Appelez DIS21 au " + Marque.Telephone + ".", true);
                return false;
            }
            OuvrirTheme("");   // s'il s'ouvre dans un autre logiciel, c'est ici qu'elle reviendra
            LirePapier(p);
            return LitUnPapier && page == Page.Internet;
        }

        void PageTheme(Graphics g, int W, int H, float haut)
        {
            float m = 56 * kb, y = haut + 24 * kb, bas = H - 158 * kb;
            string[] theme = Array.Find(Lecons.Themes, delegate (string[] t) { return t[0] == themeVu; });
            bool jeux = themeVu == "jeux";
            y = TitrePage(g, theme[1], jeux ? "Pour s'exercer en s'amusant. Pas de chronomètre, pas de points perdus." : "De courtes leçons, à votre rythme. Rien ne peut s'abîmer, et vous vous arrêtez quand vous voulez.", m, y, W - 2 * m) - 8 * kb;
            List<ModuleLecon> tous = Lecons.DuTheme(themeVu);
            int colonnes = tous.Count <= 4 ? 2 : 3;
            int lignes = Math.Max(1, (tous.Count + colonnes - 1) / colonnes);
            float e = 18 * kb, l = (W - 2 * m - (colonnes - 1) * e) / colonnes, h = Math.Min((bas - y - (lignes - 1) * e) / lignes, 230 * kb);
            y += (bas - y - lignes * h - (lignes - 1) * e) / 2;
            ModuleLecon conseillee = jeux ? null : tous.Find(delegate (ModuleLecon x) { return !Lecons.Finie(x); });
            for (int i = 0; i < tous.Count; i++)
            {
                ModuleLecon x = tous[i];
                RectangleF r = new RectangleF(m + (i % colonnes) * (l + e), y + (i / colonnes) * (h + e), l, h);
                bool actif = Active(zones.Count), finie = Lecons.Finie(x), suite = x == conseillee;
                Carte(g, r, actif ? Marque.FondSurvol : Color.White, actif || suite ? Marque.Bleu : Marque.GrisClair, (actif ? 4 : suite ? 3 : 1.5f) * kb, 22 * kb);
                Selection(g, r, zones.Count, 22 * kb);
                float d = Math.Min(76 * kb, h * 0.5f), xt = r.X + 22 * kb + d + 20 * kb, lt = r.Right - 18 * kb - xt;
                RectangleF rond = new RectangleF(r.X + 22 * kb, r.Y + (h - d) / 2, d, d);
                using (SolidBrush b = new SolidBrush(finie ? Marque.Vert : actif ? Marque.Marine : Marque.Bleu)) g.FillEllipse(b, rond);
                Dessin.Icone(g, finie ? "coche" : x.icone, RectangleF.Inflate(rond, -d * 0.25f, -d * 0.25f), Color.White);
                Font ft = Ajuster(g, x.titre, Marque.Titre(26 * kt, true), lt, true), fs = Marque.Texte(20 * kt, false), fd = Marque.Texte(19 * kt, true);
                string etat = jeux && Lecons.Reprise(x) == 0 ? (finie ? "Déjà gagné, à rejouer quand vous voulez" : "À vous de jouer") : finie ? "Déjà faite, à refaire quand vous voulez" : Lecons.Reprise(x) > 0 ? (jeux ? "Commencé, partie " : "Commencée, étape ") + (Lecons.Reprise(x) + 1) + " sur " + x.etapes.Count : suite ? "À faire maintenant, " + x.minutes + " minutes" : x.minutes + " minutes";
                fd = Ajuster(g, etat, fd, lt, false);
                float ht = ft.GetHeight(g), hd = fd.GetHeight(g), place = h - ht - hd - 14 * kb;
                fs = QuiTient(g, x.sousTitre, 20 * kt, new SizeF(lt, place), false);
                float hs = g.MeasureString(x.sousTitre, fs, (int)lt).Height + 2;
                float yt = r.Y + (h - ht - hs - hd - 6 * kb) / 2;
                Texte(g, x.titre, ft, Marque.Marine, new RectangleF(xt, yt, lt, ht), StringAlignment.Near, StringAlignment.Near);
                Texte(g, x.sousTitre, fs, Marque.Gris, new RectangleF(xt, yt + ht, lt + 2, hs + 2), StringAlignment.Near, StringAlignment.Near, true);
                Texte(g, etat, fd, finie ? Marque.Vert : suite ? Marque.Bleu : Marque.Gris, new RectangleF(xt, yt + ht + hs + 6 * kb, lt, hd), StringAlignment.Near, StringAlignment.Near);
                Ajouter(r, delegate { OuvrirLecon(x); });
            }
            Bouton(g, PlaceRetour(W, H), "Revenir aux thèmes", "", "livre", Allure.Contour, delegate { OuvrirTheme(""); });
        }

        void OuvrirLecon(ModuleLecon m)
        {
            lecon = m;
            if (m.etapes.Exists(delegate (EtapeLecon e) { return e.ouvrir == "cahier"; }) && Lecons.Reprise(m) == 0) Lecons.PreparerCahier();
            int reprise = Lecons.Reprise(m);
            PoserEtape(reprise);
            AllerA(Page.Lecon);
            if (reprise > 0) Bulle("Vous reprenez là où vous en étiez.");
        }

        // ------------------------------------------------------------ une étape

        void PoserEtape(int n)
        {
            etapeVue = n;
            reponseChoisie = -1;
            etapeFaite = Etape.type == "lire";
            aideVue = false;
            exercice = Etape.type == "geste" || Etape.type == "jeu" ? Fabriquer(Etape) : null;
            champLecon.Text = "";
            Lecons.Noter(lecon, n, false);
        }

        void EtapeSuivante()
        {
            if (lecon == null) return;
            if (etapeVue + 1 >= lecon.etapes.Count)
            {
                Lecons.Noter(lecon, 0, true);
                string titre = lecon.titre;
                bool jeu = lecon.theme == "jeux";
                themeVu = lecon.theme;
                lecon = null; exercice = null;
                AllerA(Page.Apprendre);
                Bulle((jeu ? "Jeu terminé : " : "Leçon terminée : ") + titre + ". Bravo !");
                return;
            }
            PoserEtape(etapeVue + 1);
            AllerA(Page.Lecon);
        }

        void SuiteExercice()
        {
            if (exercice != null && exercice.Fini) etapeFaite = true;
            if (exercice != null && exercice.Rates >= 3 && !exercice.EnColonnes) aideVue = true;
            Invalidate();
        }

        void MontrerChampLecon()
        {
            if (champLecon == null) return;
            champLecon.Visible = page == Page.Lecon && exercice is ExerciceEcrire;
            animation.Enabled = page == Page.Lecon && exercice != null && exercice.Anime && !etapeFaite;
        }

        bool PlacerChampLecon()
        {
            if (page != Page.Lecon) return false;
            if (champLecon.Visible) PlacerChamp(champLecon, cadreLecon, 40);
            return true;
        }

        // La plus grande taille, jusqu'à « taille », qui fait tenir le texte dans le cadre.
        static Font QuiTient(Graphics g, string texte, float taille, SizeF cadre, bool gras)
        {
            Font f = Marque.Texte(taille, gras);
            float voulue = taille;
            while (taille > 11 && (MotTropLarge(g, texte, f, cadre.Width) || g.MeasureString(Marque.Lier(g, texte, f, (int)cadre.Width), f, (int)cadre.Width).Height > cadre.Height)) { taille *= 0.94f; f = Marque.Texte(taille, gras); }
            if (Programme.Fixe && taille < voulue * 0.7f) Programme.Reduits.Add((int)(100 * taille / voulue) + " % : " + texte);
            return f;
        }

        // Un mot plus large que son cadre serait coupé n'importe où (« Sauvega-rde » sur une carte étroite).
        static bool MotTropLarge(Graphics g, string texte, Font f, float largeur)
        {
            foreach (string mot in (texte ?? "").Split(' ', '\n'))
                if (mot.Length > 5 && g.MeasureString(mot, f).Width > largeur) return true;
            return false;
        }

        static void TexteQuiTient(Graphics g, string texte, float taille, SizeF cadre, bool gras, Color couleur, RectangleF r, StringAlignment horizontal, StringAlignment vertical)
        {
            Font f = QuiTient(g, texte, taille, cadre, gras);
            Texte(g, Marque.Lier(g, texte, f, (int)cadre.Width), f, couleur, r, horizontal, vertical, true);
        }

        void PageLecon(Graphics g, int W, int H, float haut, bool capture)
        {
            EtapeLecon e = Etape;
            if (e == null) { BoutonRetour(g, W, H); return; }
            float m = 56 * kb, y = haut + 18 * kb, bas = H - 140 * kb, ec = 24 * kb;
            int n = lecon.etapes.Count;

            // Où elle en est : le nom de la leçon et un trait par étape.
            Font fl = Marque.Texte(22 * kt, true);
            string ou = lecon.titre + (lecon.titre.EndsWith("?") ? (lecon.theme == "jeux" ? " Partie " : " Étape ") : lecon.theme == "jeux" ? ", partie " : ", étape ") + (etapeVue + 1) + " sur " + n;
            float lo = g.MeasureString(ou, fl).Width + 20 * kb, hl = fl.GetHeight(g), lt = (W - 2 * m - lo) / n;
            Texte(g, ou, fl, Marque.Gris, new RectangleF(m, y, lo, hl), StringAlignment.Near, StringAlignment.Near);
            for (int i = 0; i < n; i++) Carte(g, new RectangleF(m + lo + i * lt + 3 * kb, y + hl / 2 - 5 * kb, lt - 6 * kb, 10 * kb), i < etapeVue ? Marque.Vert : i == etapeVue ? Marque.Bleu : Marque.GrisClair, Color.White, 0, 5 * kb);
            y += hl + 6 * kb;
            Font ft = Ajuster(g, e.titre, Marque.Titre(38 * kt, true), W - 2 * m, true);
            Texte(g, e.titre, ft, Marque.Marine, new RectangleF(m, y, W - 2 * m, ft.GetHeight(g)), StringAlignment.Near, StringAlignment.Near);
            y += ft.GetHeight(g) + 14 * kb;
            RectangleF zone = new RectangleF(m, y, W - 2 * m, bas - y);

            if (exercice != null && exercice.EnColonnes) EtapeJeu(g, e, zone, capture);
            else if (e.type == "geste" && exercice != null) EtapeGeste(g, e, zone, capture);
            else if (e.type == "quiz") EtapeQuiz(g, e, zone);
            else
            {
                float lg = zone.Width * 0.5f, p = 40 * kb;
                RectangleF gauche = new RectangleF(zone.X, y, lg - ec / 2, zone.Height), droite = new RectangleF(zone.X + lg + ec / 2, y, zone.Width - lg - ec / 2, zone.Height);
                Carte(g, gauche, Color.White, Marque.GrisClair, 1.5f * kb, 24 * kb);
                RectangleF dedans = RectangleF.Inflate(gauche, -p, -p * 0.8f);
                TexteQuiTient(g, e.texte, 32 * kt, dedans.Size, false, Marque.Marine, dedans, StringAlignment.Near, StringAlignment.Center);
                Carte(g, droite, e.type == "windows" ? Marque.FondSurvol : Color.White, Marque.GrisClair, 1.5f * kb, 24 * kb);
                if (e.type == "windows")
                {
                    RectangleF rt = new RectangleF(droite.X + p, droite.Y + p * 0.8f, droite.Width - 2 * p, droite.Height - 2 * p - 120 * kb);
                    string mot = "Cette fois, c'est dans le vrai Windows. PC Facile se met de côté et un petit panneau vous accompagne, avec la même consigne. Vous pouvez arrêter à tout moment.";
                    TexteQuiTient(g, mot, 28 * kt, rt.Size, false, Marque.Marine, rt, StringAlignment.Near, StringAlignment.Center);
                    Bouton(g, new RectangleF(droite.X + p, droite.Bottom - p - 110 * kb, droite.Width - 2 * p, 110 * kb), "J'y vais", "Le panneau s'ouvre à droite de l'écran", "ecran", Allure.Plein, DemarrerGuide, 34);
                }
                else Schema(g, string.IsNullOrEmpty(e.dessin) ? "aucun" : e.dessin, RectangleF.Inflate(droite, -36 * kb, -30 * kb), etapeVue == n - 1);
            }

            float yb = H - 122 * kb, hb = 92 * kb, lb = (W - 2 * m - 2 * ec) / 3;
            Bouton(g, new RectangleF(m, yb, lb, hb), "Arrêter pour l'instant", "Vous reprendrez ici", null, Allure.Discret, delegate { AllerA(Page.Apprendre); }, 26);
            Bouton(g, new RectangleF(m + lb + ec, yb, lb, hb), lecon.theme == "jeux" ? "Partie d'avant" : "Étape d'avant", "", null, etapeVue > 0 ? Allure.Contour : Allure.Inactif, delegate { PoserEtape(etapeVue - 1); AllerA(Page.Lecon); }, 28);
            bool derniere = etapeVue == n - 1;
            Bouton(g, new RectangleF(m + 2 * (lb + ec), yb, lb, hb), !etapeFaite ? (lecon.theme == "jeux" ? "Passer cette partie" : "Passer cette étape") : derniere ? (lecon.theme == "jeux" ? "Terminer le jeu" : "Terminer la leçon") : "Continuer", "", etapeFaite ? "coche" : null, etapeFaite ? Allure.Plein : Allure.Contour, EtapeSuivante, etapeFaite ? 32 : 26);
        }

        void EtapeGeste(Graphics g, EtapeLecon e, RectangleF z, bool capture)
        {
            float hx = Math.Min(z.Height * 0.27f, g.MeasureString(e.texte, Marque.Texte(27 * kt, false), (int)z.Width).Height + 4);
            RectangleF consigne = new RectangleF(z.X, z.Y, z.Width, hx);
            TexteQuiTient(g, e.texte, 27 * kt, new SizeF(z.Width, hx), false, Marque.Marine, consigne, StringAlignment.Near, StringAlignment.Near);
            float hm = 96 * kb, y = z.Y + hx + 12 * kb;
            RectangleF jeu = new RectangleF(z.X, y, z.Width, z.Bottom - y - hm - 12 * kb), mot = new RectangleF(z.X, z.Bottom - hm, z.Width, hm);
            Carte(g, jeu, Color.White, etapeFaite ? Marque.Vert : Marque.GrisClair, (etapeFaite ? 4 : 2) * kb, 24 * kb);
            exercice.Dessiner(g, jeu, capture);

            bool aide = aideVue && !etapeFaite && e.aide.Length > 0;
            string texte = etapeFaite ? (e.bravo.Length > 0 ? e.bravo : "C'est réussi.") : aide ? e.aide : exercice.Mot;
            Color fond = etapeFaite ? Marque.Vert : Marque.FondSurvol;
            float lb = etapeFaite || aide || e.aide.Length == 0 ? 0 : 270 * kb;
            RectangleF bande = new RectangleF(mot.X, mot.Y, mot.Width - (lb > 0 ? lb + 16 * kb : 0), mot.Height), dedans = RectangleF.Inflate(bande, -24 * kb, -8 * kb);
            Carte(g, bande, fond, fond, 0, 18 * kb);
            TexteQuiTient(g, texte, (etapeFaite ? 28 : 24) * kt, dedans.Size, etapeFaite, etapeFaite ? Color.White : Marque.Marine, dedans, StringAlignment.Near, StringAlignment.Center);
            if (lb > 0) Bouton(g, new RectangleF(mot.Right - lb, mot.Y, lb, mot.Height), "Un peu d'aide", "", null, Allure.Contour, delegate { aideVue = true; Invalidate(); }, 24);
        }

        void EtapeQuiz(Graphics g, EtapeLecon e, RectangleF z)
        {
            int n = e.choix.Count;
            float hx = z.Height * 0.27f, ec = 12 * kb, he = z.Height * 0.22f, hc = (z.Height - hx - he - (n + 1) * ec) / Math.Max(1, n);
            hc = Math.Min(hc, 104 * kb);
            TexteQuiTient(g, e.texte, 28 * kt, new SizeF(z.Width, hx), false, Marque.Marine, new RectangleF(z.X, z.Y, z.Width, hx), StringAlignment.Near, StringAlignment.Center);
            float y = z.Y + hx + ec;
            for (int i = 0; i < n; i++)
            {
                int rang = i;
                ReponseLecon c = e.choix[i];
                RectangleF r = new RectangleF(z.X, y, z.Width, hc);
                bool choisie = reponseChoisie == i, actif = Active(zones.Count);
                Color bord = choisie ? (c.juste ? Marque.Vert : Marque.Marine) : actif ? Marque.Bleu : Marque.GrisClair;
                Carte(g, r, choisie || actif ? Marque.FondSurvol : Color.White, bord, (choisie || actif ? 4 : 2) * kb, 18 * kb);
                Selection(g, r, zones.Count, 18 * kb);
                float d = Math.Min(46 * kb, hc * 0.62f);
                RectangleF rond = new RectangleF(r.X + 22 * kb, r.Y + (hc - d) / 2, d, d);
                using (Pen p = new Pen(bord, 3 * kb)) g.DrawEllipse(p, rond);
                if (choisie && c.juste) { using (SolidBrush b = new SolidBrush(Marque.Vert)) g.FillEllipse(b, rond); Dessin.Icone(g, "coche", RectangleF.Inflate(rond, -d * 0.24f, -d * 0.24f), Color.White); }
                else if (choisie) using (SolidBrush b = new SolidBrush(Marque.Marine)) g.FillEllipse(b, RectangleF.Inflate(rond, -d * 0.26f, -d * 0.26f));
                float lt = r.Right - rond.Right - 44 * kb;
                Texte(g, c.texte, Ajuster(g, c.texte, Marque.Texte(27 * kt, true), lt, false), Marque.Marine, new RectangleF(rond.Right + 20 * kb, r.Y, lt + 4, hc), StringAlignment.Near, StringAlignment.Center);
                Ajouter(r, delegate { reponseChoisie = rang; if (c.juste) etapeFaite = true; Invalidate(); });
                y += hc + ec;
            }
            bool repondu = reponseChoisie >= 0 && reponseChoisie < n, juste = repondu && e.choix[reponseChoisie].juste;
            RectangleF mot = new RectangleF(z.X, y, z.Width, z.Bottom - y), dedans = RectangleF.Inflate(mot, -24 * kb, -8 * kb);
            string texte = repondu ? e.choix[reponseChoisie].explication + (juste ? "" : " Vous pouvez choisir une autre réponse.") : "Cliquez sur la réponse qui vous paraît la bonne. Vous pouvez en essayer plusieurs.";
            Color fond = juste ? Marque.Vert : Marque.FondSurvol;
            Carte(g, mot, fond, fond, 0, 18 * kb);
            TexteQuiTient(g, texte, 25 * kt, dedans.Size, juste, juste ? Color.White : Marque.Marine, dedans, StringAlignment.Near, StringAlignment.Center);
        }

        // ------------------------------------------------------------ les exercices

        Exercice Fabriquer(EtapeLecon e)
        {
            switch (e.exercice)
            {
                case "clic": return new ExerciceClic(this);
                case "double-clic": return new ExerciceDoubleClic(this);
                case "clic-droit": return new ExerciceClicDroit(this);
                case "molette": return new ExerciceMolette(this);
                case "glisser": return new ExerciceGlisser(this);
                case "ecrire": return new ExerciceEcrire(this, e.texteAttendu);
                case "paires": return new JeuPaires(this, e);
                case "trier": return new JeuTrier(this, e);
                case "ordre": return new JeuOrdre(this, e);
                case "mot": return new JeuMot(this, e);
                case "chasse": return new JeuChasse(this, e);
                case "ballons": return new JeuBallons(this, e);
                case "puzzle": return new JeuPuzzle(this, e);
                case "lettres": return new JeuLettres(this, e);
                default: return new ExerciceFenetre(this, e.exercice, lecon.id == "arnaques");
            }
        }

        // Un exercice se dessine dans son cadre et reçoit la souris. Chaque geste renvoie vrai s'il faut redessiner.
        abstract class Exercice
        {
            protected readonly FenetreAccueil a;
            protected RectangleF cadre;
            public bool Fini;
            public int Rates;               // après trois essais sans effet, l'aide s'affiche toute seule
            public string Mot = "";         // ce qui est dit sous l'exercice
            public bool Attente;            // une manche est gagnée : le bouton « Suite » amène la suivante
            public string Dernier = "";     // ce que la dernière bonne réponse a appris
            protected Exercice(FenetreAccueil a) { this.a = a; }
            public RectangleF Zone { get { return cadre; } }
            public virtual bool EnColonnes { get { return false; } }   // les jeux : consigne à gauche, jeu en grand à droite
            public virtual bool Anime { get { return false; } }
            public virtual bool AuClavier { get { return false; } }
            public virtual string Question { get { return ""; } }
            public virtual void Suivre() { }
            public virtual void Avancer() { }
            public virtual void Exemple() { }                          // une partie commencée, pour les captures
            public virtual bool Taper(char c) { return false; }
            public virtual bool Lacher() { return false; }             // la souris a été retirée en plein glisser
            protected float K { get { return a.kb; } }
            public abstract void Dessiner(Graphics g, RectangleF r, bool capture);
            public virtual bool Bouger(Point p) { return false; }
            public virtual bool Appuyer(Point p, MouseButtons b, int clics) { return false; }
            public virtual bool Relacher(Point p, MouseButtons b) { return false; }
            public virtual bool Rouler(int cran) { return false; }
            protected bool Rater(Point p, string mot) { if (!cadre.Contains(p)) return false; Rates++; Mot = mot; return true; }
            protected static PointF Milieu(RectangleF r) { return new PointF(r.X + r.Width / 2, r.Y + r.Height / 2); }
        }

        class ExerciceClic : Exercice
        {
            static readonly float[] X = { 0.2f, 0.75f, 0.45f, 0.88f, 0.12f }, Y = { 0.4f, 0.65f, 0.3f, 0.28f, 0.72f }, D = { 130, 115, 100, 88, 78 };
            int fait;
            public ExerciceClic(FenetreAccueil a) : base(a) { Mot = "Cliquez sur le rond bleu."; }
            RectangleF Rond(int i) { float d = Math.Min(D[i] * K, cadre.Height * 0.5f); return new RectangleF(cadre.X + cadre.Width * X[i] - d / 2, cadre.Y + cadre.Height * Y[i] - d / 2, d, d); }
            public override void Dessiner(Graphics g, RectangleF r, bool capture)
            {
                cadre = r;
                for (int i = 0; i < 5 && i <= fait; i++)
                {
                    RectangleF o = Rond(i);
                    using (SolidBrush b = new SolidBrush(i < fait ? Marque.Vert : Marque.Bleu)) g.FillEllipse(b, o);
                    if (i < fait) Dessin.Icone(g, "coche", RectangleF.Inflate(o, -o.Width * 0.27f, -o.Width * 0.27f), Color.White);
                }
            }
            public override bool Appuyer(Point p, MouseButtons b, int clics)
            {
                if (Fini) return false;
                if (b != MouseButtons.Left) return Rater(p, "C'était le bouton droit. Appuyez sur celui de gauche.");
                RectangleF o = Rond(fait);
                PointF c = Milieu(o);
                if ((p.X - c.X) * (p.X - c.X) + (p.Y - c.Y) * (p.Y - c.Y) > o.Width * o.Width / 4) return Rater(p, "Presque. Posez la pointe de la flèche sur le rond, puis appuyez.");
                fait++;
                Fini = fait == 5;
                Mot = "Bien. Encore " + (5 - fait) + ".";
                return true;
            }
        }

        class ExerciceDoubleClic : Exercice
        {
            readonly bool[] ouverts = new bool[3];
            static readonly string[] Noms = { "Photos", "Recettes", "Vacances" };
            public ExerciceDoubleClic(FenetreAccueil a) : base(a) { Mot = "Deux clics rapprochés sur un dossier."; }
            RectangleF Place(int i) { float d = Math.Min(cadre.Height * 0.62f, cadre.Width * 0.2f); return new RectangleF(cadre.X + cadre.Width * (0.2f + 0.3f * i) - d / 2, cadre.Y + (cadre.Height - d) * 0.35f, d, d); }
            public override void Dessiner(Graphics g, RectangleF r, bool capture)
            {
                cadre = r;
                for (int i = 0; i < 3; i++)
                {
                    RectangleF p = Place(i);
                    a.Dossier(g, p, ouverts[i]);
                    Texte(g, Noms[i], Marque.Titre(26 * a.kt, true), ouverts[i] ? Marque.Vert : Marque.Marine, new RectangleF(p.X - 60 * K, p.Bottom, p.Width + 120 * K, 40 * a.kt), StringAlignment.Center, StringAlignment.Near);
                }
            }
            public override bool Appuyer(Point p, MouseButtons b, int clics)
            {
                if (Fini) return false;
                for (int i = 0; i < 3; i++)
                {
                    if (!Place(i).Contains(p)) continue;
                    if (ouverts[i]) return false;
                    if (b != MouseButtons.Left) return Rater(p, "C'était le bouton droit. Le double-clic se fait avec celui de gauche.");
                    if (clics < 2) { Mot = "Un premier clic. Il en faut deux, bien rapprochés."; return true; }
                    ouverts[i] = true;
                    int reste = 3 - Array.FindAll(ouverts, delegate (bool o) { return o; }).Length;
                    Fini = reste == 0;
                    Mot = "Il est ouvert. Encore " + reste + ".";
                    return true;
                }
                return Rater(p, "Placez la flèche sur un dossier, puis cliquez deux fois.");
            }
        }

        class ExerciceClicDroit : Exercice
        {
            static readonly string[] Lignes = { "Ouvrir", "Copier", "Imprimer" };
            bool menu;
            PointF ou;
            int choisi = -1, survole = -1;
            public ExerciceClicDroit(FenetreAccueil a) : base(a) { Mot = "Commencez par un clic avec le bouton droit sur le dessin."; }
            RectangleF Image { get { float h = cadre.Height * 0.72f; return new RectangleF(cadre.X + cadre.Width * 0.24f, cadre.Y + (cadre.Height - h) / 2, h * 1.3f, h); } }
            RectangleF Ligne(int i)
            {
                float l = 260 * K, h = Math.Min(56 * a.kt, cadre.Height * 0.24f);
                float x = Math.Min(ou.X, cadre.Right - l - 10 * K), y = Math.Min(ou.Y, cadre.Bottom - 3 * h - 14 * K);
                return new RectangleF(x, y + i * h, l, h);
            }
            public override void Dessiner(Graphics g, RectangleF r, bool capture)
            {
                cadre = r;
                a.Carte(g, Image, Marque.FondSurvol, Marque.Bleu, 3 * K, 14 * K);
                Dessin.Icone(g, "photos", RectangleF.Inflate(Image, -Image.Width * 0.2f, -Image.Height * 0.16f), Marque.Bleu);
                if (choisi >= 0) Texte(g, "Vous avez choisi : " + Lignes[choisi], Marque.Titre(28 * a.kt, true), Marque.Vert, new RectangleF(Image.Right + 40 * K, cadre.Y, cadre.Right - Image.Right - 60 * K, cadre.Height), StringAlignment.Near, StringAlignment.Center, true);
                if (!menu) return;
                RectangleF un = Ligne(0), tout = RectangleF.Inflate(new RectangleF(un.X, un.Y, un.Width, un.Height * 3), 4 * K, 4 * K);
                a.Carte(g, tout, Color.White, Marque.Marine, 2 * K, 8 * K);
                for (int i = 0; i < 3; i++)
                {
                    RectangleF l = Ligne(i);
                    if (i == survole) using (SolidBrush b = new SolidBrush(Marque.FondSurvol)) g.FillRectangle(b, l);
                    Texte(g, Lignes[i], Marque.Texte(25 * a.kt, false), Marque.Marine, new RectangleF(l.X + 18 * K, l.Y, l.Width - 20 * K, l.Height), StringAlignment.Near, StringAlignment.Center);
                }
            }
            public override bool Bouger(Point p)
            {
                int s = -1;
                if (menu) for (int i = 0; i < 3; i++) if (Ligne(i).Contains(p)) s = i;
                if (s == survole) return false;
                survole = s;
                return true;
            }
            public override bool Appuyer(Point p, MouseButtons b, int clics)
            {
                if (Fini) return false;
                if (menu && b == MouseButtons.Left)
                {
                    for (int i = 0; i < 3; i++) if (Ligne(i).Contains(p)) { choisi = i; menu = false; Fini = true; return true; }
                    menu = false;
                    return Rater(p, "Le menu s'est refermé, c'est normal quand on clique à côté. Refaites un clic droit sur le dessin.");
                }
                if (!Image.Contains(p)) return Rater(p, "Placez la flèche sur le dessin, puis appuyez sur le bouton droit.");
                if (b != MouseButtons.Right) return Rater(p, "C'était le bouton gauche. Le menu vient avec celui de droite.");
                menu = true; ou = p; survole = -1;
                Mot = "Voilà le menu. Choisissez une ligne avec le bouton gauche.";
                return true;
            }
        }

        class ExerciceMolette : Exercice
        {
            static readonly string[] Lignes = { "La blanquette de Lucie", "Coupez la viande en gros dés.", "Couvrez d'eau froide, avec une pincée de sel.", "Portez doucement à ébullition.", "Retirez la mousse avec une cuillère.",
                "Ajoutez deux carottes et un oignon.", "Ajoutez un bouquet de thym et de laurier.", "Laissez cuire une heure et demie, à petit feu.", "Dans une autre casserole, faites fondre le beurre.", "Mélangez avec la farine, sans laisser brunir.",
                "Versez trois louches de bouillon.", "Remuez jusqu'à ce que la sauce épaississe.", "Ajoutez les champignons et la crème.", "Remettez la viande dans la sauce.", "Un filet de citron, et c'est prêt.", "Vous êtes tout en bas de la page." };
            float place;
            public ExerciceMolette(FenetreAccueil a) : base(a) { Mot = "Tournez la molette vers vous."; }
            float Pas { get { return 58 * a.kt; } }
            float Maximum { get { return Math.Max(1, Lignes.Length * Pas + 40 * K - cadre.Height); } }
            public override void Dessiner(Graphics g, RectangleF r, bool capture)
            {
                cadre = r;
                RectangleF dedans = RectangleF.Inflate(r, -6 * K, -10 * K);
                GraphicsState etat = g.Save();
                g.SetClip(dedans);
                for (int i = 0; i < Lignes.Length; i++)
                {
                    bool fort = i == 0 || i == Lignes.Length - 1;
                    Texte(g, Lignes[i], fort ? Marque.Titre(30 * a.kt, true) : Marque.Texte(27 * a.kt, false), i == Lignes.Length - 1 ? Marque.Vert : Marque.Marine, new RectangleF(r.X + 50 * K, r.Y + 20 * K + i * Pas - place, r.Width - 130 * K, Pas), StringAlignment.Near, StringAlignment.Center);
                }
                g.Restore(etat);
                float hb = dedans.Height - 20 * K, part = Math.Min(1, cadre.Height / (Lignes.Length * Pas)), hc = hb * part;
                a.Carte(g, new RectangleF(r.Right - 40 * K, dedans.Y + 10 * K, 18 * K, hb), Marque.Fond, Marque.GrisClair, 1.5f * K, 9 * K);
                a.Carte(g, new RectangleF(r.Right - 40 * K, dedans.Y + 10 * K + (hb - hc) * place / Maximum, 18 * K, hc), Marque.Bleu, Marque.Bleu, 0, 9 * K);
            }
            public override bool Rouler(int cran)
            {
                float avant = place;
                place = Math.Max(0, Math.Min(Maximum, place - cran / 120f * Pas * 1.1f));
                if (place >= Maximum - 2) Fini = true;
                else if (cran > 0 && avant <= 0) Mot = "Vous êtes déjà en haut. Tournez dans l'autre sens, vers vous.";
                else Mot = "C'est cela, continuez jusqu'en bas.";
                return true;
            }
            public override bool Appuyer(Point p, MouseButtons b, int clics)
            {
                if (Fini || !cadre.Contains(p)) return false;
                if (b == MouseButtons.Middle) Mot = "Vous avez appuyé sur la molette. Faites-la rouler, sans appuyer.";
                return true;
            }
        }

        class ExerciceGlisser : Exercice
        {
            readonly bool[] rangees = new bool[3];
            int tenue = -1;
            PointF prise, ou;
            public ExerciceGlisser(FenetreAccueil a) : base(a) { Mot = "Attrapez une photo avec le bouton gauche, sans lâcher."; }
            RectangleF Photo(int i) { float d = Math.Min(cadre.Height * 0.5f, cadre.Width * 0.13f); return new RectangleF(cadre.X + cadre.Width * (0.06f + 0.16f * i), cadre.Y + (cadre.Height - d) * (i == 1 ? 0.75f : 0.3f), d, d); }
            RectangleF Boite { get { float d = Math.Min(cadre.Height * 0.8f, cadre.Width * 0.28f); return new RectangleF(cadre.Right - d - cadre.Width * 0.06f, cadre.Y + (cadre.Height - d) / 2, d, d); } }
            public override void Dessiner(Graphics g, RectangleF r, bool capture)
            {
                cadre = r;
                bool dessus = tenue >= 0 && Boite.Contains(ou.X, ou.Y);
                a.Dossier(g, Boite, dessus || Fini);
                int n = Array.FindAll(rangees, delegate (bool x) { return x; }).Length;
                Texte(g, n == 0 ? "Mes photos" : n + (n > 1 ? " photos" : " photo"), Marque.Titre(26 * a.kt, true), Marque.Marine, new RectangleF(Boite.X, Boite.Bottom - Boite.Height * 0.42f, Boite.Width, 44 * a.kt), StringAlignment.Center, StringAlignment.Near);
                for (int i = 0; i < 3; i++)
                {
                    if (rangees[i]) continue;
                    RectangleF p = Photo(i);
                    if (i == tenue) p.Location = new PointF(ou.X - prise.X, ou.Y - prise.Y);
                    a.Carte(g, p, Color.White, i == tenue ? Marque.Bleu : Marque.GrisClair, (i == tenue ? 5 : 3) * K, 10 * K);
                    Dessin.Icone(g, "photos", RectangleF.Inflate(p, -p.Width * 0.16f, -p.Height * 0.16f), Marque.Bleu);
                }
            }
            public override bool Appuyer(Point p, MouseButtons b, int clics)
            {
                if (Fini) return false;
                for (int i = 0; i < 3; i++)
                {
                    RectangleF q = Photo(i);
                    if (rangees[i] || !q.Contains(p)) continue;
                    if (b != MouseButtons.Left) return Rater(p, "C'était le bouton droit. On attrape avec celui de gauche.");
                    tenue = i; ou = p; prise = new PointF(p.X - q.X, p.Y - q.Y);
                    Mot = "Vous la tenez. Amenez-la sur le dossier, puis relâchez.";
                    return true;
                }
                return Rater(p, "Placez d'abord la flèche sur une photo.");
            }
            public override bool Bouger(Point p)
            {
                if (tenue < 0) return false;
                ou = p;
                return true;
            }
            public override bool Relacher(Point p, MouseButtons b)
            {
                if (tenue < 0 || b != MouseButtons.Left) return false;
                int i = tenue;
                tenue = -1;
                if (!Boite.Contains(p.X, p.Y)) { Rates++; Mot = "La photo est revenue à sa place, rien n'est perdu. Gardez le bouton enfoncé jusqu'au dossier."; return true; }
                rangees[i] = true;
                Fini = Array.TrueForAll(rangees, delegate (bool x) { return x; });
                Mot = "Elle est rangée. Au tour de la suivante.";
                return true;
            }
        }

        class ExerciceEcrire : Exercice
        {
            readonly string attendu;
            public ExerciceEcrire(FenetreAccueil a, string attendu) : base(a) { this.attendu = attendu ?? ""; Mot = "Écrivez dans la case, exactement comme au-dessus."; }
            public override void Dessiner(Graphics g, RectangleF r, bool capture)
            {
                cadre = r;
                Font f = Ajuster(g, attendu, Marque.Titre(56 * a.kt, true), r.Width - 100 * K, true);
                float hc = Math.Min(96 * K * Math.Max(1, a.reglages.Facteur), r.Height * 0.4f), l = Math.Min(r.Width - 100 * K, 1000 * K);
                Texte(g, attendu, f, Marque.Bleu, new RectangleF(r.X, r.Y + 8 * K, r.Width, r.Height - hc - 40 * K), StringAlignment.Center, StringAlignment.Center);
                a.cadreLecon = new RectangleF(r.X + (r.Width - l) / 2, r.Bottom - hc - 26 * K, l, hc);
                a.ChampDessine(g, a.cadreLecon, a.champLecon, capture, null, 40);
            }
            public static string Nu(string t)
            {
                StringBuilder s = new StringBuilder();
                foreach (char c in t.Normalize(NormalizationForm.FormD)) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) s.Append(c);
                return s.ToString();
            }
            public void Lire(string texte)
            {
                if (Fini) return;
                string t = texte.Trim().Replace('\u2019', '\'');
                if (t == attendu) { Fini = true; return; }
                if (t.Length == 0) { Mot = "Écrivez dans la case, exactement comme au-dessus."; return; }
                if (attendu.StartsWith(t, StringComparison.Ordinal)) { Mot = "C'est bien parti, continuez."; return; }
                if (attendu.StartsWith(t, StringComparison.CurrentCultureIgnoreCase)) Mot = t == t.ToUpper(Francais) && t.Length > 2 ? "Tout sort en majuscules : appuyez une fois sur la touche Verr Maj, à gauche du clavier, puis recommencez." : "Regardez les majuscules : une lettre est grande au lieu de petite, ou le contraire.";
                else if (Nu(attendu).StartsWith(Nu(t), StringComparison.CurrentCultureIgnoreCase)) Mot = "Les lettres sont bonnes, il ne manque qu'un accent.";
                else if (t.Replace(" ", "") == attendu.Substring(0, Math.Min(attendu.Length, t.Length)).Replace(" ", "") || attendu.Replace(" ", "").StartsWith(t.Replace(" ", ""))) Mot = "Il manque une espace entre deux mots, ou il y en a une de trop.";
                else Mot = "Une lettre n'est pas la bonne. Effacez-la avec Retour arrière, puis reprenez.";
            }
        }

        // Une fausse fenêtre : les trois boutons ont la même place et la même forme que dans Windows.
        class ExerciceFenetre : Exercice
        {
            readonly string but;
            readonly bool alerte;
            PointF decalage, prise;
            bool tenue;
            int survole = -1;
            RectangleF[] boutons = new RectangleF[3];
            public ExerciceFenetre(FenetreAccueil a, string but, bool alerte) : base(a)
            {
                this.but = but; this.alerte = alerte;
                Mot = but == "fenetre-deplacer" ? "Attrapez la bande du haut avec le bouton gauche." : "Les trois boutons sont en haut à droite de la fenêtre.";
            }
            RectangleF Place
            {
                get
                {
                    if (Fini && but == "fenetre-agrandir") return RectangleF.Inflate(cadre, -8 * K, -8 * K);
                    float l = cadre.Width * 0.5f, h = cadre.Height * 0.76f;
                    RectangleF r = new RectangleF(cadre.X + (cadre.Width - l) / 2 + decalage.X, cadre.Y + (cadre.Height - h) / 2 + decalage.Y, l, h);
                    r.X = Math.Max(cadre.X + 6 * K, Math.Min(cadre.Right - l - 6 * K, r.X));
                    r.Y = Math.Max(cadre.Y + 6 * K, Math.Min(cadre.Bottom - h - 6 * K, r.Y));
                    return r;
                }
            }
            public override void Dessiner(Graphics g, RectangleF r, bool capture)
            {
                cadre = r;
                if (Fini && (but == "fenetre-reduire" || but == "fenetre-fermer"))
                {
                    if (but == "fenetre-reduire")
                    {
                        RectangleF barre = new RectangleF(r.X + 8 * K, r.Bottom - 66 * K, r.Width - 16 * K, 58 * K);
                        a.Carte(g, barre, Marque.GrisClair, Marque.GrisClair, 0, 14 * K);
                        a.Carte(g, new RectangleF(barre.X + barre.Width / 2 - 110 * K, barre.Y + 7 * K, 220 * K, 44 * K), Color.White, Marque.Bleu, 3 * K, 8 * K);
                        Texte(g, "Ma recette", Marque.Texte(22 * K, true), Marque.Marine, new RectangleF(barre.X + barre.Width / 2 - 110 * K, barre.Y + 7 * K, 220 * K, 44 * K), StringAlignment.Center, StringAlignment.Center);
                    }
                    else Dessin.Icone(g, "coche", RectangleF.Inflate(r, -r.Width * 0.4f, -r.Height * 0.3f), Marque.Vert);
                    return;
                }
                boutons = a.FausseFenetre(g, Place, alerte ? "Alerte" : "Ma recette", survole, -1);
                RectangleF p = Place, dedans = new RectangleF(p.X + 26 * K, p.Y + 70 * K, p.Width - 52 * K, p.Height - 84 * K);
                string texte = alerte ? "Attention, votre ordinateur est en danger ! Appelez tout de suite ce numéro." : "Coupez la viande en gros dés, couvrez d'eau froide et laissez cuire à petit feu.";
                TexteQuiTient(g, texte, 27 * a.kt, dedans.Size, alerte, alerte ? Marque.Rouge : Marque.Marine, dedans, StringAlignment.Near, StringAlignment.Center);
            }
            public override bool Bouger(Point p)
            {
                if (tenue) { decalage = new PointF(p.X - prise.X, p.Y - prise.Y); return true; }
                int s = -1;
                for (int i = 0; i < 3; i++) if (boutons[i].Contains(p)) s = i;
                if (s == survole || Fini) return false;
                survole = s;
                return true;
            }
            public override bool Appuyer(Point p, MouseButtons b, int clics)
            {
                if (Fini) return false;
                if (b != MouseButtons.Left) return Rater(p, "C'était le bouton droit. Appuyez sur celui de gauche.");
                string[] gestes = { "fenetre-reduire", "fenetre-agrandir", "fenetre-fermer" };
                string[] roles = { "Le petit trait met la fenêtre de côté.", "Le carré agrandit la fenêtre.", "La croix ferme la fenêtre." };
                for (int i = 0; i < 3; i++)
                {
                    if (!boutons[i].Contains(p)) continue;
                    if (gestes[i] == but) { Fini = true; return true; }
                    return Rater(p, roles[i] + (but == "fenetre-deplacer" ? " Attrapez plutôt la bande, loin des boutons." : " Ici, on cherche " + (but == "fenetre-reduire" ? "le petit trait." : but == "fenetre-agrandir" ? "le carré." : "la croix.")));
                }
                RectangleF f = Place;
                if (but == "fenetre-deplacer" && new RectangleF(f.X, f.Y, f.Width, 54 * K).Contains(p)) { tenue = true; prise = new PointF(p.X - decalage.X, p.Y - decalage.Y); Mot = "Vous la tenez. Bougez la souris, puis lâchez."; return true; }
                return Rater(p, but == "fenetre-deplacer" ? "Attrapez la fenêtre par la bande tout en haut." : "Visez l'un des trois boutons, en haut à droite de la fenêtre.");
            }
            public override bool Relacher(Point p, MouseButtons b)
            {
                if (!tenue) return false;
                tenue = false;
                if (Math.Abs(decalage.X) + Math.Abs(decalage.Y) > 60 * K) Fini = true;
                else { Rates++; Mot = "Elle n'a presque pas bougé. Gardez le bouton enfoncé pendant le mouvement."; }
                return true;
            }
        }

        // ------------------------------------------------------------ les dessins

        // Renvoie les cadres des boutons réduire, agrandir et fermer. « montre » : bouton à mettre en valeur.
        RectangleF[] FausseFenetre(Graphics g, RectangleF r, string titre, int survole, int montre)
        {
            float hb = Math.Min(54 * kb, r.Height * 0.26f), lb = hb * 1.25f;
            Carte(g, r, Color.White, Marque.Marine, 2.5f * kb, 10 * kb);
            using (GraphicsPath forme = Marque.Arrondi(new RectangleF(r.X, r.Y, r.Width, hb + 10 * kb), 10 * kb))
            using (SolidBrush b = new SolidBrush(Marque.FondSurvol))
            {
                GraphicsState etat = g.Save();
                g.SetClip(new RectangleF(r.X, r.Y, r.Width, hb));
                g.FillPath(b, forme);
                g.Restore(etat);
            }
            using (Pen p = new Pen(Marque.GrisClair, 1.5f * kb)) g.DrawLine(p, r.X, r.Y + hb, r.Right, r.Y + hb);
            Texte(g, titre, Marque.Texte(hb * 0.44f, true), Marque.Marine, new RectangleF(r.X + 18 * kb, r.Y, Math.Max(10, r.Width - 3 * lb - 24 * kb), hb), StringAlignment.Near, StringAlignment.Center);
            RectangleF[] places = new RectangleF[3];
            for (int i = 0; i < 3; i++)
            {
                RectangleF c = places[i] = new RectangleF(r.Right - (3 - i) * lb, r.Y, lb, hb);
                bool fort = i == survole || i == montre;
                if (fort) using (SolidBrush b = new SolidBrush(i == 2 ? Marque.Rouge : Marque.Ciel)) g.FillRectangle(b, RectangleF.Inflate(c, -2 * kb, -3 * kb));
                float s = hb * 0.3f, x = c.X + (lb - s) / 2, y = c.Y + (hb - s) / 2;
                using (Pen p = new Pen(fort && i == 2 ? Color.White : Marque.Marine, Math.Max(1.5f, 2.5f * kb)))
                {
                    if (i == 0) g.DrawLine(p, x, y + s / 2, x + s, y + s / 2);
                    else if (i == 1) g.DrawRectangle(p, x, y, s, s);
                    else { g.DrawLine(p, x, y, x + s, y + s); g.DrawLine(p, x + s, y, x, y + s); }
                }
            }
            return places;
        }

        void Dossier(Graphics g, RectangleF r, bool ouvert)
        {
            float s = Math.Min(r.Width, r.Height), x = r.X + (r.Width - s) / 2, y = r.Y + (r.Height - s) / 2;
            Func<float, float, PointF> P = delegate (float a, float b) { return new PointF(x + a * s, y + b * s); };
            using (SolidBrush dos = new SolidBrush(Marque.Bleu))
            using (SolidBrush devant = new SolidBrush(Marque.Ciel))
            {
                g.FillPolygon(dos, new PointF[] { P(0.05f, 0.18f), P(0.4f, 0.18f), P(0.48f, 0.28f), P(0.95f, 0.28f), P(0.95f, 0.85f), P(0.05f, 0.85f) });
                if (ouvert) Carte(g, new RectangleF(x + 0.2f * s, y + 0.06f * s, 0.55f * s, 0.6f * s), Color.White, Marque.Marine, 2 * kb, 4 * kb);
                g.FillPolygon(devant, ouvert ? new PointF[] { P(0.0f, 0.48f), P(0.88f, 0.48f), P(0.95f, 0.85f), P(0.05f, 0.85f) } : new PointF[] { P(0.05f, 0.36f), P(0.95f, 0.36f), P(0.95f, 0.85f), P(0.05f, 0.85f) });
            }
        }

        // Le dessin d'une étape « lire ». Tout est décrit dans un cadre de 100 sur 70.
        void Schema(Graphics g, string nom, RectangleF r, bool fin)
        {
            float s = Math.Min(r.Width / 100, r.Height / 70), x0 = r.X + (r.Width - 100 * s) / 2, y0 = r.Y + (r.Height - 70 * s) / 2;
            Func<float, float, float, float, RectangleF> R = delegate (float x, float y, float l, float h) { return new RectangleF(x0 + x * s, y0 + y * s, l * s, h * s); };
            Action<string, float, float, float, float, float, Color> T = delegate (string t, float taille, float x, float y, float l, float h, Color c)
            { Texte(g, t, Ajuster(g, t, Marque.Texte(taille * s, true), l * s, false), c, R(x, y, l, h), StringAlignment.Center, StringAlignment.Center); };
            if (nom.StartsWith("clavier-")) { Clavier(g, nom, r); return; }
            if (nom.StartsWith("scene:"))
            {
                string[] n = nom.Split(':');
                DessinerScene(g, n[1], r);
                if (n.Length > 2) Entourer(g, n[1], n[2], r, Marque.Rouge);
                return;
            }
            switch (nom)
            {
                case "souris-gauche": case "souris-droite": case "souris-molette": Souris(g, R(31, 2, 38, 58), nom.Substring(7)); T(nom == "souris-gauche" ? "Le bouton gauche" : nom == "souris-droite" ? "Le bouton droit" : "La molette", 5, 10, 61, 80, 9, Marque.Marine); break;
                case "souris-glisser":
                    Souris(g, R(4, 8, 30, 46), "gauche");
                    Carte(g, R(42, 8, 17, 17), Color.White, Marque.Bleu, 0.6f * s, 1.5f * s);
                    Dessin.Icone(g, "photos", R(44, 10, 13, 13), Marque.Bleu);
                    using (Pen p = new Pen(Marque.Bleu, 0.9f * s)) { p.DashStyle = DashStyle.Dash; g.DrawBezier(p, R(60, 18, 0, 0).Location, R(72, 18, 0, 0).Location, R(82, 22, 0, 0).Location, R(82, 34, 0, 0).Location); }
                    Dossier(g, R(66, 32, 32, 32), true);
                    T("Bouton gauche enfoncé", 4.4f, 0, 56, 40, 9, Marque.Marine);
                    break;
                case "fenetre":
                {
                    RectangleF[] b = FausseFenetre(g, R(4, 20, 92, 48), "Ma recette", -1, -1);
                    string[] mots = { "Réduire", "Agrandir", "Fermer" };
                    float[] places = { 28, 52, 78 };
                    for (int i = 0; i < 3; i++)
                    {
                        T(mots[i], 5, places[i], 2, 22, 8, Marque.Marine);
                        using (Pen p = new Pen(Marque.Bleu, 0.6f * s)) g.DrawLine(p, R(places[i] + 11, 10, 0, 0).Location, new PointF(b[i].X + b[i].Width / 2, b[i].Y - 0.5f * s));
                    }
                    for (int i = 0; i < 4; i++) Carte(g, R(10, 40 + i * 6, i == 3 ? 40 : 74, 2), Marque.GrisClair, Color.White, 0, s);
                    break;
                }
                case "bureau": case "barre-taches": case "demarrer": case "corbeille":
                    if (nom == "corbeille") { Dessin.Icone(g, "corbeille", R(27, 4, 46, 46), Marque.Bleu); T("Corbeille", 6.5f, 20, 53, 60, 12, Marque.Marine); break; }
                    Carte(g, R(2, 2, 96, 60), Marque.Marine, Marque.Marine, 0, 3 * s);
                    using (SolidBrush b = new SolidBrush(Marque.Ciel)) g.FillRectangle(b, R(5, 5, 90, 45));
                    using (SolidBrush b = new SolidBrush(Color.White)) g.FillRectangle(b, R(5, 50, 90, 9));
                    string[] icones = { "corbeille", "documents", "photos" };
                    for (int i = 0; i < 3; i++) Dessin.Icone(g, icones[i], R(9, 8 + i * 13.5f, 9, 9), Marque.Marine);
                    Carreaux(g, R(35, 51.5f, 6, 6));
                    Dessin.Icone(g, "documents", R(45, 51.5f, 6, 6), Marque.Bleu);
                    Dessin.Icone(g, "internet", R(54, 51.5f, 6, 6), Marque.Bleu);
                    T("10:30", 3.6f, 82, 50, 12, 9, Marque.Marine);
                    if (nom == "bureau") T("Le bureau", 8, 25, 17, 65, 16, Marque.Marine);
                    else if (nom == "barre-taches")
                    {
                        using (Pen p = new Pen(Marque.Rouge, 1.2f * s)) g.DrawRectangle(p, x0 + 4 * s, y0 + 49 * s, 92 * s, 11 * s);
                        T("La barre des tâches", 6.5f, 22, 32, 72, 12, Marque.Marine);
                    }
                    else
                    {
                        Carte(g, R(24, 10, 50, 37), Color.White, Marque.Marine, 0.5f * s, 2 * s);
                        Carte(g, R(28, 13, 42, 6), Marque.FondSurvol, Marque.GrisClair, 0.4f * s, 3 * s);
                        for (int i = 0; i < 8; i++) Dessin.Icone(g, Dessin.Noms[i], R(29 + (i % 4) * 11, 23 + (i / 4) * 11, 7, 7), Marque.Bleu);
                        using (Pen p = new Pen(Marque.Rouge, 1.2f * s)) g.DrawEllipse(p, R(32.5f, 49, 11, 11));
                    }
                    T(nom == "demarrer" ? "Le bouton Démarrer, en bas à gauche ou au milieu" : "", 4.2f, 0, 62.5f, 100, 8, Marque.Marine);
                    break;
                case "dossier":
                    Dossier(g, R(22, 0, 56, 56), true);
                    T("Un dossier, avec une feuille dedans", 5, 0, 58, 100, 10, Marque.Marine);
                    break;
                case "enregistrer":
                    FausseFenetre(g, R(4, 4, 92, 60), "Enregistrer sous", -1, -1);
                    string[] lieux = { "Bureau", "Documents", "Images" };
                    for (int i = 0; i < 3; i++) { if (i == 1) Carte(g, R(7, 27, 24, 7), Marque.Ciel, Marque.Ciel, 0, s); T(lieux[i], 4, 7, 19 + i * 8, 24, 7, Marque.Marine); }
                    T("Nom du fichier :", 4, 7, 44, 30, 7, Marque.Marine);
                    Carte(g, R(38, 44, 54, 7), Color.White, Marque.Bleu, 0.6f * s, s);
                    T("Lettre Marie", 4.2f, 38, 44, 54, 7, Marque.Marine);
                    Carte(g, R(66, 54, 26, 7.5f), Marque.Bleu, Marque.Bleu, 0, 1.5f * s);
                    T("Enregistrer", 4, 66, 54, 26, 7.5f, Color.White);
                    break;
                case "copier-coller":
                    for (int i = 0; i < 2; i++)
                    {
                        Carte(g, R(8 + i * 48, 4, 36, 48), Color.White, Marque.Marine, 0.6f * s, 1.5f * s);
                        for (int k = 0; k < 4; k++) Carte(g, R(12 + i * 48, 10 + k * 6, k == 3 ? 18 : 28, 2), Marque.GrisClair, Color.White, 0, s);
                        Carte(g, R(12 + i * 48, i == 0 ? 22 : 38, 28, 6), Marque.Ciel, Marque.Bleu, 0.4f * s, s);
                        T(i == 0 ? "Copier" : "Coller", 6, 8 + i * 48, 55, 36, 12, Marque.Marine);
                    }
                    break;
                case "onglets": case "adresse-site":
                    bool ong = nom == "onglets";
                    Carte(g, R(3, 8, 94, 56), Color.White, Marque.Marine, 0.6f * s, 2 * s);
                    string[] titres = { "La météo", "Recettes", "La mairie" };
                    for (int i = 0; i < 3; i++) { Carte(g, R(6 + i * 25, 10, 24, 8), i == 1 ? Marque.Ciel : Marque.FondSurvol, ong ? Marque.Bleu : Marque.GrisClair, (ong ? 0.8f : 0.4f) * s, 1.5f * s); T(titres[i], 3.8f, 6 + i * 25, 10, 24, 8, Marque.Marine); }
                    Carte(g, R(6, 21, 88, 9), Marque.Fond, ong ? Marque.GrisClair : Marque.Bleu, (ong ? 0.4f : 1.2f) * s, 4 * s);
                    T("recettes-exemple.fr", 4.6f, 8, 21, 84, 9, Marque.Marine);
                    for (int i = 0; i < 4; i++) Carte(g, R(10, 36 + i * 6, i == 3 ? 40 : 78, 2.4f), Marque.GrisClair, Color.White, 0, s);
                    T(ong ? "Trois onglets : trois pages ouvertes" : "L'adresse du site, en haut", 4.4f, 0, 64.5f, 100, 6, Marque.Marine);
                    break;
                case "cadenas":
                    using (Pen p = new Pen(Marque.Marine, 5 * s)) { g.DrawArc(p, R(36, 5, 28, 34), 180, 180); g.DrawLine(p, R(36, 21, 0, 0).Location, R(36, 32, 0, 0).Location); g.DrawLine(p, R(64, 21, 0, 0).Location, R(64, 32, 0, 0).Location); }
                    Carte(g, R(26, 30, 48, 36), Marque.Bleu, Marque.Bleu, 0, 4 * s);
                    using (SolidBrush b = new SolidBrush(Color.White)) { g.FillEllipse(b, R(45, 39, 10, 10)); g.FillRectangle(b, R(48, 46, 4, 11)); }
                    break;
                default:
                    using (SolidBrush b = new SolidBrush(fin ? Marque.Vert : Marque.Bleu)) g.FillEllipse(b, R(22, 7, 56, 56));
                    Dessin.Icone(g, fin ? "coche" : lecon.icone, R(37, 22, 26, 26), Color.White);
                    break;
            }
        }

        static void Carreaux(Graphics g, RectangleF r)
        {
            float c = Math.Min(r.Width, r.Height) * 0.46f;
            using (SolidBrush b = new SolidBrush(Marque.Bleu)) for (int i = 0; i < 4; i++) g.FillRectangle(b, r.X + (i % 2) * (r.Width - c), r.Y + (i / 2) * (r.Height - c), c, c);
        }

        void Souris(Graphics g, RectangleF r, string partie)
        {
            float l = Math.Min(r.Width, r.Height * 0.66f), h = l / 0.66f, x = r.X + (r.Width - l) / 2, y = r.Y + (r.Height - h) / 2, ep = Math.Max(2f, l * 0.025f), coupe = y + h * 0.42f;
            using (GraphicsPath corps = Marque.Arrondi(new RectangleF(x, y, l, h), l * 0.48f))
            using (Pen p = new Pen(Marque.Marine, ep))
            using (SolidBrush fort = new SolidBrush(Marque.Bleu))
            {
                g.FillPath(Brushes.White, corps);
                if (partie != "molette")
                {
                    GraphicsState etat = g.Save();
                    g.SetClip(new RectangleF(partie == "gauche" ? x : x + l / 2, y, l / 2, coupe - y));
                    g.FillPath(fort, corps);
                    g.Restore(etat);
                }
                g.DrawPath(p, corps);
                g.DrawLine(p, x, coupe, x + l, coupe);
                g.DrawLine(p, x + l / 2, y, x + l / 2, coupe);
            }
            Carte(g, new RectangleF(x + l * 0.43f, y + h * 0.12f, l * 0.14f, h * 0.19f), partie == "molette" ? Marque.Bleu : Color.White, Marque.Marine, ep, l * 0.07f);
        }

        // Un clavier français, avec les touches de la leçon mises en couleur et nommées en dessous.
        void Clavier(Graphics g, string nom, RectangleF r)
        {
            string[] fortes; string legende;
            switch (nom)
            {
                case "clavier-majuscule": fortes = new string[] { "Maj" }; legende = "Maj : la touche existe à gauche et à droite"; break;
                case "clavier-arobase": fortes = new string[] { "Alt Gr", "à" }; legende = "Alt Gr et la touche à : elle porte aussi 0 et @"; break;
                case "clavier-entree": fortes = new string[] { "Entrée" }; legende = "La touche Entrée, à droite"; break;
                case "clavier-effacer": fortes = new string[] { "Retour" }; legende = "Retour arrière, en haut à droite"; break;
                default: fortes = new string[] { "Espace" }; legende = "La barre d'espace, tout en bas"; break;
            }
            Clavier(g, fortes, legende, r);
        }

        void Clavier(Graphics g, string[] fortes, string legende, RectangleF r)
        {
            string[][] rangs = {
                new string[] { "²", "&", "é", "\"", "'", "(", "-", "è", "_", "ç", "à", ")", "=", "Retour:2" },
                new string[] { "Tab:1.5", "A", "Z", "E", "R", "T", "Y", "U", "I", "O", "P", "^", "$", "Entrée:1.5" },
                new string[] { "Verr Maj:1.8", "Q", "S", "D", "F", "G", "H", "J", "K", "L", "M", "ù", "*", "Entrée:1.2" },
                new string[] { "Maj:1.3", "<", "W", "X", "C", "V", "B", "N", ",", ";", ":", "!", "Maj:2.7" },
                new string[] { "Ctrl:1.4", "Win:1.2", "Alt:1.2", "Espace:6.6", "Alt Gr:1.6", "Ctrl:3" } };
            float u = Math.Min(r.Width / 15.2f, r.Height / 6.6f), l = 15 * u, x0 = r.X + (r.Width - l) / 2, y = r.Y + (r.Height - 6.4f * u) / 2;
            Carte(g, new RectangleF(x0 - 0.2f * u, y - 0.2f * u, l + 0.4f * u, 5.4f * u), Marque.Fond, Marque.Marine, Math.Max(1.5f, 0.05f * u), 0.25f * u);
            for (int i = 0; i < rangs.Length; i++)
            {
                float x = x0;
                foreach (string t in rangs[i])
                {
                    int d = t.LastIndexOf(':');
                    bool large = d > 0;
                    string mot = large ? t.Substring(0, d) : t;
                    float lt = (large ? float.Parse(t.Substring(d + 1), CultureInfo.InvariantCulture) : 1) * u;
                    bool fort = Array.IndexOf(fortes, mot) >= 0;
                    RectangleF c = new RectangleF(x + 0.05f * u, y + i * u + 0.05f * u, lt - 0.1f * u, 0.9f * u);
                    Carte(g, c, fort ? Marque.Bleu : Color.White, fort ? Marque.Marine : Marque.GrisClair, Math.Max(1f, 0.03f * u), 0.12f * u);
                    if (mot == "Win") Carreaux(g, new RectangleF(c.X + (c.Width - 0.4f * u) / 2, c.Y + 0.25f * u, 0.4f * u, 0.4f * u));
                    else if (mot == "à")
                    {
                        Font f = Marque.Texte(0.32f * u, true);
                        Color e = fort ? Color.White : Marque.Marine;
                        Texte(g, "0", f, e, new RectangleF(c.X, c.Y, c.Width / 2, c.Height / 2), StringAlignment.Center, StringAlignment.Center);
                        Texte(g, "à", f, e, new RectangleF(c.X, c.Y + c.Height / 2, c.Width / 2, c.Height / 2), StringAlignment.Center, StringAlignment.Center);
                        Texte(g, "@", f, e, new RectangleF(c.X + c.Width / 2, c.Y + c.Height / 2, c.Width / 2, c.Height / 2), StringAlignment.Center, StringAlignment.Center);
                    }
                    else if (mot != "Espace" || fort) Texte(g, mot, Ajuster(g, mot, Marque.Texte((large ? 0.36f : 0.44f) * u, true), c.Width, false), fort ? Color.White : Marque.Marine, c, StringAlignment.Center, StringAlignment.Center);
                    x += lt;
                }
            }
            Texte(g, legende, Ajuster(g, legende, Marque.Texte(0.6f * u, true), r.Width, false), Marque.Marine, new RectangleF(r.X, y + 5.5f * u, r.Width, 0.9f * u), StringAlignment.Center, StringAlignment.Center);
        }

        // ------------------------------------------------------------ captures

        // « lecon:souris:3 » prépare la troisième étape de la leçon sur la souris ; « reussie » la montre faite.
        void PreparerEtatLecon(string etat)
        {
            if (etat == "windows") { ProposerWindows(); return; }
            if (etat == "cours") { ProposerCours(); return; }
            if (etat == "cours-imprimer") { PoserImpression("Imprimante d'exemple", "Imprimer le cours ?", FeuillesCours, delegate { }, delegate { }); return; }
            themeVu = etat.StartsWith("theme:") ? etat.Substring(6) : "";
            if (!etat.StartsWith("lecon:")) return;
            string[] m = etat.Split(':');
            lecon = Lecons.Modules.Find(delegate (ModuleLecon x) { return x.id == m[1]; });
            if (lecon == null) return;
            PoserEtape(Math.Min(lecon.etapes.Count, int.Parse(m[2])) - 1);
            if (m.Length > 3) { reponseChoisie = Etape.choix.FindIndex(delegate (ReponseLecon c) { return c.juste; }); etapeFaite = m[3] == "reussie"; if (exercice != null) { exercice.Fini = etapeFaite; if (!etapeFaite) exercice.Exemple(); } }
        }

        public Bitmap PhotographierGuide(string module, int etape)
        {
            ModuleLecon m = Lecons.Modules.Find(delegate (ModuleLecon x) { return x.id == module; });
            using (GuideWindows g = new GuideWindows(1, reglages.Facteur, delegate { }, delegate { })) return g.Photographier(m.etapes[etape - 1], m.titre + ", étape " + etape + " sur " + m.etapes.Count);
        }
    }
}
