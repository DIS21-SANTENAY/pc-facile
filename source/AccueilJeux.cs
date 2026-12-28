// Les jeux d'apprentissage des leçons, et les écrans dessinés (scenes.txt) qui servent aussi d'illustrations.
//   paires     retrouver deux cartes qui vont ensemble          cartes : texte (ou icone), reponse
//   trier      mettre chaque carte dans le bon panier           paniers ; cartes : texte, reponse = panier
//   ordre      cliquer sur les gestes dans l'ordre              cartes : texte, dans le bon ordre
//   mot        retrouver un mot, lettre par lettre              cartes : texte = définition, reponse = MOT
//   chasse     « Où est-ce ? » sur un écran dessiné             scene ; cartes : texte = question, reponse = repère
//   ballons    viser des ballons qui passent                    niveau 1 à 3 ; texteAttendu : clic, double ou droit
//   puzzle     glisser les morceaux d'une image                 scene = image ; niveau 1 à 4
//   lettres    trouver les touches du clavier                   cartes : texte à taper ; niveau 2 : sans montrer
// Aucun temps limité, aucun point perdu : une erreur donne une explication, et l'on recommence.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text;
using System.Windows.Forms;

namespace Dis21.PcFacile
{
    class ElementScene
    {
        public string Genre = "", Texte = "", Repere = "", Nom = "";
        public RectangleF Place;
    }

    static class Scenes
    {
        static Dictionary<string, List<ElementScene>> toutes;

        public static List<ElementScene> Lire(string nom)
        {
            if (toutes == null)
            {
                toutes = new Dictionary<string, List<ElementScene>>();
                List<ElementScene> en = null;
                byte[] octets = Marque.Ressource("scenes.txt");
                foreach (string brute in (octets == null ? "" : new UTF8Encoding(false).GetString(octets)).Split('\n'))
                {
                    string l = brute.Trim().TrimStart('\uFEFF');
                    if (l.Length == 0 || l[0] == '#') continue;
                    if (l[0] == '[') { toutes[l.Trim('[', ']')] = en = new List<ElementScene>(); continue; }
                    string[] p = l.Split('|');
                    if (p.Length < 2 || en == null) continue;
                    string[] n = p[1].Trim().Split(' ');
                    ElementScene e = new ElementScene();
                    e.Genre = p[0].Trim();
                    e.Place = new RectangleF(Nombre(n[0]), Nombre(n[1]), Nombre(n[2]), Nombre(n[3]));
                    if (p.Length > 2) e.Texte = p[2].Trim();
                    if (p.Length > 3) e.Repere = p[3].Trim();
                    if (p.Length > 4) e.Nom = p[4].Trim();
                    en.Add(e);
                }
            }
            List<ElementScene> s;
            return toutes.TryGetValue(nom ?? "", out s) ? s : new List<ElementScene>();
        }

        static float Nombre(string t) { return float.Parse(t, CultureInfo.InvariantCulture); }
    }

    partial class FenetreAccueil
    {
        // ------------------------------------------------------------ les écrans dessinés

        static RectangleF CadreScene(RectangleF r, out float s)
        {
            s = Math.Min(r.Width / 100, r.Height / 60);
            return new RectangleF(r.X + (r.Width - 100 * s) / 2, r.Y + (r.Height - 60 * s) / 2, 100 * s, 60 * s);
        }

        static RectangleF PlaceScene(ElementScene e, RectangleF cadre, float s)
        {
            RectangleF p = e.Genre == "fenetre" ? new RectangleF(e.Place.Right - 7, e.Place.Y, 7, 6.4f) : e.Place;   // d'une fenêtre, on ne désigne que la croix
            return new RectangleF(cadre.X + p.X * s, cadre.Y + p.Y * s, p.Width * s, p.Height * s);
        }

        void DessinerScene(Graphics g, string nom, RectangleF r)
        {
            float s;
            RectangleF cadre = CadreScene(r, out s);
            foreach (ElementScene e in Scenes.Lire(nom))
                DessinerElement(g, e, new RectangleF(cadre.X + e.Place.X * s, cadre.Y + e.Place.Y * s, e.Place.Width * s, e.Place.Height * s), s);
        }

        // Entoure un repère : montrer où se trouve quelque chose, ou confirmer qu'on l'a trouvé.
        void Entourer(Graphics g, string nom, string repere, RectangleF r, Color couleur)
        {
            float s;
            RectangleF cadre = CadreScene(r, out s);
            foreach (ElementScene e in Scenes.Lire(nom))
                if (e.Repere == repere)
                {
                    RectangleF c = RectangleF.Inflate(PlaceScene(e, cadre, s), 0.7f * s, 0.7f * s);
                    using (GraphicsPath forme = Marque.Arrondi(c, 1.6f * s))
                    using (Pen p = new Pen(couleur, 0.8f * s)) g.DrawPath(p, forme);
                    break;   // le premier suffit : les autres éléments du même repère ne font que l'étiqueter
                }
        }

        void MotScene(Graphics g, string t, float taille, bool gras, Color c, RectangleF r, StringAlignment cote)
        {
            if (t.Length == 0) return;
            Texte(g, t, Ajuster(g, t, Marque.Texte(taille, gras), r.Width, false), c, new RectangleF(r.X, r.Y, r.Width + 2, r.Height), cote, StringAlignment.Center);
        }

        void DessinerElement(Graphics g, ElementScene e, RectangleF r, float s)
        {
            float trait = 0.4f * s, h = Math.Min(r.Height * 0.66f, 3.9f * s);
            StringAlignment M = StringAlignment.Center, G = StringAlignment.Near;
            RectangleF marge = new RectangleF(r.X + 1.4f * s, r.Y, Math.Max(1, r.Width - 2.8f * s), r.Height);
            Func<float, float, PointF> P = delegate (float x, float y) { return new PointF(r.X + x * r.Width, r.Y + y * r.Height); };
            using (Pen p = new Pen(Marque.Marine, 0.55f * s))
            using (SolidBrush marine = new SolidBrush(Marque.Marine))
            using (SolidBrush bleu = new SolidBrush(Marque.Bleu))
            {
                p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
                switch (e.Genre)
                {
                    case "ecran": Carte(g, r, Marque.FondSurvol, Marque.Marine, 1.2f * s, 2 * s); break;
                    case "page": Carte(g, r, Marque.Fond, Marque.GrisClair, trait, s); break;
                    case "barre": Carte(g, r, Color.White, Color.White, 0, s); break;
                    case "nuit": Carte(g, r, Marque.Marine, Marque.Marine, 0, s); break;
                    case "nuage": Carte(g, r, Marque.FondSurvol, Color.White, trait, s); break;
                    case "pale": Carte(g, r, Marque.FondSurvol, Marque.FondSurvol, 0, s * 0.6f); break;
                    case "carte": Carte(g, r, Color.White, Marque.GrisClair, trait, s); break;
                    case "neuf": Carte(g, r, Color.White, Marque.Bleu, 0.6f * s, s); break;
                    case "telephone": Carte(g, r, Marque.Marine, Marque.Marine, 0, 4 * s); Carte(g, RectangleF.Inflate(r, -1.8f * s, -3 * s), Color.White, Color.White, 0, s); break;
                    case "fenetre":
                        Carte(g, r, Color.White, Marque.Marine, trait, s);
                        using (SolidBrush b = new SolidBrush(Marque.FondSurvol)) g.FillRectangle(b, r.X + trait, r.Y + trait, r.Width - 2 * trait, 6.4f * s);
                        MotScene(g, e.Texte, 3.4f * s, true, Marque.Marine, new RectangleF(r.X + 2 * s, r.Y, 50 * s, 6.6f * s), G);
                        float cy = r.Y + 3.3f * s, u = 0.9f * s;
                        g.DrawLine(p, r.Right - 17.5f * s - u, cy, r.Right - 17.5f * s + u, cy);
                        g.DrawRectangle(p, r.Right - 10.5f * s - u, cy - u, 2 * u, 2 * u);
                        g.DrawLine(p, r.Right - 3.5f * s - u, cy - u, r.Right - 3.5f * s + u, cy + u);
                        g.DrawLine(p, r.Right - 3.5f * s + u, cy - u, r.Right - 3.5f * s - u, cy + u);
                        break;
                    case "onglet": case "ongletpale": Carte(g, r, e.Genre == "onglet" ? Color.White : Marque.FondSurvol, Marque.GrisClair, trait, s); MotScene(g, e.Texte, 3 * s, e.Genre == "onglet", Marque.Marine, marge, M); break;
                    case "champ": Carte(g, r, Color.White, Marque.Bleu, trait, 1.2f * s); MotScene(g, e.Texte, h, false, Marque.Marine, marge, G); break;
                    case "bouton": Carte(g, r, Color.White, Marque.Marine, trait, 1.6f * s); MotScene(g, e.Texte, h * 0.92f, true, Marque.Marine, marge, M); break;
                    case "plein": Carte(g, r, Marque.Bleu, Marque.Bleu, 0, 1.6f * s); MotScene(g, e.Texte, h * 0.92f, true, Color.White, marge, M); break;
                    case "rouge": Carte(g, r, Marque.Rouge, Marque.Rouge, 0, 1.6f * s); MotScene(g, e.Texte, h * 0.92f, true, Color.White, marge, M); break;
                    case "wifibouton": Carte(g, r, Marque.Bleu, Marque.Bleu, 0, 1.6f * s); MotScene(g, e.Texte, h * 0.8f, true, Color.White, marge, M); break;
                    case "texte": MotScene(g, e.Texte, h, true, Marque.Marine, r, M); break;
                    case "textegros": MotScene(g, e.Texte, r.Height * 0.8f, true, Marque.Marine, r, M); break;
                    case "texteblanc": MotScene(g, e.Texte, h, true, Color.White, r, M); break;
                    case "grosrouge": MotScene(g, e.Texte, r.Height * 0.7f, true, Marque.Rouge, r, M); break;
                    case "gras": MotScene(g, e.Texte, Math.Min(r.Height * 0.72f, 4.6f * s), true, Marque.Marine, r, G); break;
                    case "gauche": MotScene(g, e.Texte, h, false, Marque.Marine, r, G); break;
                    case "lien":
                        Font fl = Ajuster(g, e.Texte, Marque.Texte(h, false), r.Width, false);
                        Texte(g, e.Texte, fl, Marque.Bleu, new RectangleF(r.X, r.Y, r.Width + 2, r.Height), G, StringAlignment.Center);
                        float ll = Math.Min(r.Width, g.MeasureString(e.Texte, fl).Width);
                        using (Pen q = new Pen(Marque.Bleu, 0.25f * s)) g.DrawLine(q, r.X + 0.5f * s, r.Bottom - 0.4f * s, r.X + ll - 0.5f * s, r.Bottom - 0.4f * s);
                        break;
                    case "para": TexteQuiTient(g, e.Texte, 3.8f * s, r.Size, false, Marque.Marine, new RectangleF(r.X, r.Y, r.Width + 2, r.Height + 2), G, StringAlignment.Center); break;
                    case "gris": for (float y = r.Y; y + 1.4f * s <= r.Bottom; y += 3.6f * s) Carte(g, new RectangleF(r.X, y, y + 5 * s > r.Bottom ? r.Width * 0.55f : r.Width, 1.4f * s), Marque.GrisClair, Color.White, 0, 0.7f * s); break;
                    case "icone": Dessin.Icone(g, e.Texte, r, e.Texte == "corbeille" || e.Texte == "documents" ? Marque.Marine : Marque.Bleu); break;
                    case "dossier": Dossier(g, r, false); break;
                    case "carreaux": Carreaux(g, r); break;
                    case "photo": Carte(g, r, Marque.Ciel, Marque.Marine, trait, s); Dessin.Icone(g, "photos", RectangleF.Inflate(r, -r.Width * 0.16f, -r.Height * 0.16f), Marque.Marine); break;
                    case "feuille":
                        Carte(g, r, Color.White, Marque.Marine, trait, 0.6f * s);
                        for (int i = 0; i < 4; i++) g.FillRectangle(marine, r.X + r.Width * 0.16f, r.Y + r.Height * (0.2f + 0.18f * i), r.Width * (i == 3 ? 0.4f : 0.68f), Math.Max(1, 0.35f * s));
                        break;
                    case "rondmail": g.FillEllipse(bleu, r); Dessin.Icone(g, "mail", RectangleF.Inflate(r, -r.Width * 0.22f, -r.Height * 0.22f), Color.White); break;
                    case "case": Carte(g, r, Color.White, Marque.Marine, 0.5f * s, 0.6f * s); break;
                    case "bas": g.FillPolygon(marine, new PointF[] { P(0, 0), P(1, 0), P(0.5f, 1) }); break;
                    case "gauchef": g.DrawLines(p, new PointF[] { P(0.5f, 0.1f), P(0.1f, 0.5f), P(0.5f, 0.9f) }); g.DrawLine(p, P(0.1f, 0.5f), P(0.95f, 0.5f)); break;
                    case "droitef": g.DrawLines(p, new PointF[] { P(0.5f, 0.1f), P(0.9f, 0.5f), P(0.5f, 0.9f) }); g.DrawLine(p, P(0.05f, 0.5f), P(0.9f, 0.5f)); break;
                    case "tourne": g.DrawArc(p, RectangleF.Inflate(r, -r.Width * 0.08f, -r.Height * 0.08f), 0, 290); g.DrawLines(p, new PointF[] { P(0.9f, 0.05f), P(0.72f, 0.12f), P(0.86f, 0.36f) }); break;
                    case "points": for (int i = 0; i < 3; i++) g.FillEllipse(marine, r.X + r.Width / 2 - 0.5f * s, r.Y + r.Height * (0.1f + 0.35f * i), s, s); break;
                    case "defile": Carte(g, r, Marque.Fond, Marque.GrisClair, 0.3f * s, r.Width / 2); Carte(g, new RectangleF(r.X, r.Y, r.Width, r.Height * 0.35f), Marque.Bleu, Marque.Bleu, 0, r.Width / 2); break;
                    case "curseur": g.FillRectangle(bleu, r.X, r.Y + r.Height / 2 - 0.4f * s, r.Width, 0.8f * s); g.FillEllipse(bleu, r.X + r.Width * 0.45f, r.Y + r.Height / 2 - 1.9f * s, 3.8f * s, 3.8f * s); break;
                    case "rond": g.FillEllipse(Brushes.White, r); break;
                    case "rondrouge": using (SolidBrush b = new SolidBrush(Marque.Rouge)) g.FillEllipse(b, r); break;
                    case "croixblanche": Dessin.Icone(g, "croix", r, Color.White); break;
                    case "wifi": for (int i = 0; i < 3; i++) { float d = r.Width * (0.45f + 0.5f * i); g.DrawArc(p, r.X + (r.Width - d) / 2, r.Bottom - d / 2 - 0.4f * s, d, d, 225, 90); } g.FillEllipse(marine, r.X + r.Width / 2 - 0.45f * s, r.Bottom - 0.9f * s, 0.9f * s, 0.9f * s); break;
                    case "son": g.FillPolygon(marine, new PointF[] { P(0.05f, 0.35f), P(0.25f, 0.35f), P(0.5f, 0.1f), P(0.5f, 0.9f), P(0.25f, 0.65f), P(0.05f, 0.65f) }); g.DrawArc(p, r.X + r.Width * 0.4f, r.Y + r.Height * 0.25f, r.Width * 0.4f, r.Height * 0.5f, -60, 120); break;
                    case "soleil": g.DrawEllipse(p, RectangleF.Inflate(r, -r.Width * 0.27f, -r.Height * 0.27f)); for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4; g.DrawLine(p, P(0.5f + 0.38f * (float)Math.Cos(a), 0.5f + 0.38f * (float)Math.Sin(a)), P(0.5f + 0.5f * (float)Math.Cos(a), 0.5f + 0.5f * (float)Math.Sin(a))); } break;
                    case "oeil": g.DrawArc(p, r.X, r.Y + r.Height * 0.1f, r.Width, r.Height * 1.3f, 215, 110); g.DrawArc(p, r.X, r.Y - r.Height * 0.4f, r.Width, r.Height * 1.3f, 35, 110); g.FillEllipse(marine, r.X + r.Width / 2 - 0.8f * s, r.Y + r.Height / 2 - 0.8f * s, 1.6f * s, 1.6f * s); break;
                    case "visage":
                        using (SolidBrush b = new SolidBrush(Marque.Ciel)) { g.FillEllipse(b, r.X + r.Width * 0.3f, r.Y + r.Height * 0.1f, r.Width * 0.4f, r.Height * 0.42f); g.FillPie(b, r.X + r.Width * 0.1f, r.Y + r.Height * 0.56f, r.Width * 0.8f, r.Height * 0.86f, 180, 180); }
                        break;
                    case "camera": Dessin.Icone(g, "visio", r, Marque.Marine); break;
                    case "micro":
                        using (GraphicsPath f = Marque.Arrondi(new RectangleF(r.X + r.Width * 0.34f, r.Y, r.Width * 0.32f, r.Height * 0.58f), r.Width * 0.16f)) g.FillPath(marine, f);
                        g.DrawArc(p, r.X + r.Width * 0.18f, r.Y + r.Height * 0.12f, r.Width * 0.64f, r.Height * 0.62f, 10, 160);
                        g.DrawLine(p, P(0.5f, 0.76f), P(0.5f, 0.98f));
                        break;
                }
            }
        }

        // ------------------------------------------------------------ la mise en page des jeux

        // À gauche ce qu'il faut faire et ce qui vient de se passer, à droite le jeu en grand.
        void EtapeJeu(Graphics g, EtapeLecon e, RectangleF z, bool capture)
        {
            float lg = z.Width * 0.33f, ec = 24 * kb, y = z.Y;
            RectangleF jeu = new RectangleF(z.X + lg + ec, z.Y, z.Width - lg - ec, z.Height);
            Carte(g, jeu, Color.White, etapeFaite ? Marque.Vert : Marque.GrisClair, (etapeFaite ? 4 : 2) * kb, 24 * kb);
            exercice.Dessiner(g, RectangleF.Inflate(jeu, -18 * kb, -18 * kb), capture);

            string question = etapeFaite ? "" : exercice.Question;
            bool suite = exercice.Attente && !etapeFaite, aide = aideVue && !etapeFaite && !suite && e.aide.Length > 0;
            float hb = 76 * kb, bas = z.Bottom;
            if (suite) { Bouton(g, new RectangleF(z.X, bas - hb, lg, hb), "Suite", "", "coche", Allure.Plein, delegate { exercice.Suivre(); SuiteExercice(); }, 28); bas -= hb + 12 * kb; }
            else if (!etapeFaite && !aide && e.aide.Length > 0) { Bouton(g, new RectangleF(z.X, bas - hb, lg, hb), "Un peu d'aide", "", null, Allure.Contour, delegate { aideVue = true; selection = -1; Invalidate(); }, 24); bas -= hb + 12 * kb; }

            float hx = Math.Min((bas - y) * (question.Length > 0 ? 0.34f : 0.5f), g.MeasureString(e.texte, Marque.Texte(24 * kt, false), (int)lg).Height + 4);
            TexteQuiTient(g, e.texte, 24 * kt, new SizeF(lg, hx), false, Marque.Marine, new RectangleF(z.X, y, lg + 2, hx + 2), StringAlignment.Near, StringAlignment.Near);
            y += hx + 10 * kb;
            if (question.Length > 0)
            {
                float hq = Math.Min((bas - y) * 0.52f, g.MeasureString(question, Marque.Texte(29 * kt, true), (int)(lg - 36 * kb)).Height + 34 * kb);
                RectangleF rq = new RectangleF(z.X, y, lg, hq), dq = RectangleF.Inflate(rq, -18 * kb, -12 * kb);
                Carte(g, rq, Color.White, Marque.Bleu, 3 * kb, 18 * kb);
                TexteQuiTient(g, question, 29 * kt, dq.Size, true, Marque.Bleu, dq, StringAlignment.Near, StringAlignment.Center);
                y += hq + 10 * kb;
            }
            string mot = etapeFaite ? (e.bravo.Length > 0 ? e.bravo : "C'est réussi.") : aide ? e.aide : exercice.Mot;
            if (etapeFaite && exercice.Dernier.Length > 0) mot = exercice.Dernier + "\n\n" + mot;
            mot = Lecons.Typographie(mot);
            Color fond = etapeFaite || suite ? Marque.Vert : Marque.FondSurvol;
            RectangleF bande = new RectangleF(z.X, y, lg, bas - y), dedans = RectangleF.Inflate(bande, -20 * kb, -10 * kb);
            Carte(g, bande, fond, fond, 0, 18 * kb);
            TexteQuiTient(g, mot, 25 * kt, dedans.Size, etapeFaite || suite, etapeFaite || suite ? Color.White : Marque.Marine, dedans, StringAlignment.Near, StringAlignment.Center);
        }

        // Fait avancer ce qui bouge (les ballons), seulement quand c'est affiché.
        void TicJeu()
        {
            if (page != Page.Lecon || exercice == null || !exercice.Anime || etapeFaite) { animation.Enabled = false; return; }
            if (WindowState == FormWindowState.Minimized) return;
            exercice.Avancer();
            Invalidate(Rectangle.Truncate(exercice.Zone));
        }

        // Quand seul le jeu bouge, on ne redessine que lui : un vieil ordinateur suit sans peine.
        bool JeuSeul(PaintEventArgs e)
        {
            if (page != Page.Lecon || exercice == null || !exercice.Anime || etapeFaite || e.ClipRectangle.IsEmpty || !Rectangle.Truncate(exercice.Zone).Contains(e.ClipRectangle)) return false;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Color.White);
            exercice.Dessiner(e.Graphics, exercice.Zone, false);
            return true;
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            if (page == Page.Lecon && exercice != null && !champLecon.Visible)
            {
                if (e.KeyChar == '\r' && etapeFaite && exercice.AuClavier) { e.Handled = true; EtapeSuivante(); }
                else if (e.KeyChar == '\r' && exercice.Attente) { e.Handled = true; exercice.Suivre(); SuiteExercice(); }
                else if (exercice.Taper(e.KeyChar)) { e.Handled = true; aideVue = false; selection = -1; SuiteExercice(); }   // sans bouton choisi, Entrée fera la suite
            }
            base.OnKeyPress(e);
        }

        // ------------------------------------------------------------ ce que les jeux ont en commun

        abstract class Jeu : Exercice
        {
            static readonly Random hasard = new Random();
            protected readonly EtapeLecon e;
            protected Jeu(FenetreAccueil a, EtapeLecon e) : base(a) { this.e = e; }
            public override bool EnColonnes { get { return true; } }
            // Un ordre au hasard ; toujours le même pour les captures.
            protected static List<int> Melange(int n)
            {
                List<int> l = new List<int>();
                for (int i = 0; i < n; i++) l.Add(i);
                Random h = Programme.Fixe ? new Random(7) : hasard;
                for (int i = n - 1; i > 0; i--) { int j = h.Next(i + 1), t = l[i]; l[i] = l[j]; l[j] = t; }
                return l;
            }
            protected bool Refuser(string mot) { Rates++; Mot = mot; return true; }
        }

        // ------------------------------------------------------------ les paires

        class JeuPaires : Jeu
        {
            readonly List<int> ordre;           // 2 x rang de la paire, + 1 pour la seconde carte
            readonly bool[] trouvees;
            int premiere = -1, seconde = -1, survole = -1;
            public JeuPaires(FenetreAccueil a, EtapeLecon e) : base(a, e) { ordre = Melange(e.cartes.Count * 2); trouvees = new bool[e.cartes.Count]; Mot = "Cliquez sur une carte pour la retourner."; }
            RectangleF Place(int i)
            {
                int n = ordre.Count, c = n <= 6 ? 3 : 4, l = (n + c - 1) / c;
                float x = 14 * K, w = (cadre.Width - (c - 1) * x) / c, h = (cadre.Height - (l - 1) * x) / l;
                float manque = i / c == l - 1 ? (l * c - n) * (w + x) / 2 : 0;   // la dernière rangée, incomplète, reste au milieu
                return new RectangleF(cadre.X + manque + (i % c) * (w + x), cadre.Y + (i / c) * (h + x), w, h);
            }
            public override void Dessiner(Graphics g, RectangleF r, bool capture)
            {
                cadre = r;
                for (int i = 0; i < ordre.Count; i++)
                {
                    RectangleF p = Place(i);
                    CarteJeu c = e.cartes[ordre[i] / 2];
                    bool trouvee = trouvees[ordre[i] / 2] || Fini, visible = trouvee || i == premiere || i == seconde;
                    if (!visible)
                    {
                        a.Carte(g, p, i == survole ? Marque.Marine : Marque.Bleu, Marque.Marine, 0, 14 * K);
                        float d = Math.Min(p.Width, p.Height) * 0.34f;
                        Dessin.Icone(g, "etoile", new RectangleF(p.X + (p.Width - d) / 2, p.Y + (p.Height - d) / 2, d, d), Marque.Ciel);
                        continue;
                    }
                    a.Carte(g, p, trouvee ? Color.White : Marque.FondSurvol, trouvee ? Marque.Vert : Marque.Bleu, 4 * K, 14 * K);
                    RectangleF q = RectangleF.Inflate(p, -8 * K, -8 * K);
                    bool image = ordre[i] % 2 == 0 && c.icone.Length > 0;
                    if (image)
                    {
                        float d = Math.Min(q.Width, q.Height * (c.texte.Length > 0 ? 0.6f : 0.8f));
                        Dessin.Icone(g, c.icone, new RectangleF(q.X + (q.Width - d) / 2, c.texte.Length > 0 ? q.Y : q.Y + (q.Height - d) / 2, d, d), Marque.Bleu);
                        q = new RectangleF(q.X, q.Y + d + 4 * K, q.Width, Math.Max(1, q.Height - d - 4 * K));
                    }
                    string t = ordre[i] % 2 == 0 ? c.texte : c.reponse;
                    if (t.Length > 0) TexteQuiTient(g, t, 27 * a.kt, q.Size, ordre[i] % 2 == 0, Marque.Marine, q, StringAlignment.Center, StringAlignment.Center);
                }
            }
            public override bool Bouger(Point p)
            {
                int s = -1;
                for (int i = 0; i < ordre.Count; i++) if (Place(i).Contains(p)) s = i;
                if (s == survole || Fini) return false;
                survole = s;
                return true;
            }
            public override bool Appuyer(Point p, MouseButtons b, int clics)
            {
                if (Fini || b != MouseButtons.Left) return false;
                for (int i = 0; i < ordre.Count; i++)
                {
                    if (!Place(i).Contains(p)) continue;
                    if (trouvees[ordre[i] / 2] || (seconde < 0 ? i == premiere : clics > 1 && (i == premiere || i == seconde))) return false;   // le second clic d'un double-clic ne retourne rien
                    if (seconde >= 0) { premiere = seconde = -1; }   // les deux cartes différentes se retournent au clic suivant
                    if (premiere < 0) { premiere = i; Mot = "Cherchez maintenant la carte qui va avec."; return true; }
                    seconde = i;
                    if (ordre[premiere] / 2 != ordre[i] / 2) { Mot = "Ces deux cartes ne vont pas ensemble. Retenez leur place, puis cliquez sur une autre."; return true; }
                    CarteJeu c = e.cartes[ordre[i] / 2];
                    trouvees[ordre[i] / 2] = true;
                    premiere = seconde = -1;
                    Mot = "Une paire. " + c.explication;
                    if (Array.TrueForAll(trouvees, delegate (bool t) { return t; })) { Fini = true; Dernier = c.explication; }
                    return true;
                }
                return false;
            }
            public override void Exemple() { trouvees[ordre[1] / 2] = true; for (int i = 0; i < ordre.Count; i++) if (!trouvees[ordre[i] / 2]) { premiere = i; break; } Mot = "Cherchez maintenant la carte qui va avec."; }
        }

        // ------------------------------------------------------------ trier

        class JeuTrier : Jeu
        {
            readonly List<int> ordre;
            int rang, survole = -1, choisi = -1;
            bool tenue;
            PointF prise, ou;
            public JeuTrier(FenetreAccueil a, EtapeLecon e) : base(a, e) { ordre = Melange(e.cartes.Count); Mot = "Cliquez sur le panier qui convient, ou glissez la carte dedans."; }
            CarteJeu Carte { get { return e.cartes[ordre[Math.Min(rang, ordre.Count - 1)]]; } }
            RectangleF Panier(int i) { int n = e.paniers.Count; float x = 16 * K, w = (cadre.Width - (n - 1) * x) / n, h = cadre.Height * 0.34f; return new RectangleF(cadre.X + i * (w + x), cadre.Bottom - h, w, h); }
            RectangleF Fiche { get { return new RectangleF(cadre.X + cadre.Width * 0.08f, cadre.Y + 34 * K, cadre.Width * 0.84f, cadre.Height * 0.62f - 44 * K); } }
            public override void Dessiner(Graphics g, RectangleF r, bool capture)
            {
                cadre = r;
                Texte(g, Fini ? "Tout est trié" : "Carte " + (rang + 1) + " sur " + ordre.Count, Marque.Texte(20 * a.kt, true), Marque.Gris, new RectangleF(r.X, r.Y - 4 * K, r.Width, 32 * a.kt), StringAlignment.Center, StringAlignment.Near);
                int juste = e.paniers.IndexOf(Carte.reponse);
                for (int i = 0; i < e.paniers.Count; i++)
                {
                    RectangleF p = Panier(i);
                    bool bon = (Attente || Fini) && i == juste, dessus = !Attente && !Fini && (i == survole || (tenue && p.Contains(ou)));
                    a.Carte(g, p, bon ? Marque.Vert : dessus ? Marque.Ciel : Marque.FondSurvol, bon ? Marque.Vert : Marque.Bleu, 3 * K, 18 * K);
                    TexteQuiTient(g, e.paniers[i], 30 * a.kt, new SizeF(p.Width - 24 * K, p.Height - 16 * K), true, bon ? Color.White : Marque.Marine, RectangleF.Inflate(p, -12 * K, -8 * K), StringAlignment.Center, StringAlignment.Center);
                }
                RectangleF f = Fiche;
                if (tenue) f.Location = new PointF(ou.X - prise.X, ou.Y - prise.Y);
                a.Carte(g, f, Color.White, Attente || Fini ? Marque.Vert : tenue ? Marque.Bleu : Marque.Marine, (tenue ? 5 : 3) * K, 18 * K);
                RectangleF t = RectangleF.Inflate(f, -24 * K, -14 * K);
                if (Carte.icone.Length > 0) { float d = Math.Min(t.Height * 0.7f, 90 * K); Dessin.Icone(g, Carte.icone, new RectangleF(t.X, t.Y + (t.Height - d) / 2, d, d), Marque.Bleu); t = new RectangleF(t.X + d + 20 * K, t.Y, t.Width - d - 20 * K, t.Height); }
                TexteQuiTient(g, Carte.texte, 32 * a.kt, t.Size, false, Marque.Marine, t, StringAlignment.Center, StringAlignment.Center);
            }
            bool Choisir(int i)
            {
                if (e.paniers[i] != Carte.reponse)
                {
                    bool encore = choisi == i;
                    choisi = i;
                    return Refuser("Pas dans « " + e.paniers[i] + " ». " + (encore ? "Essayez un autre panier." : Carte.explication));
                }
                Mot = "Oui. " + Carte.explication;
                if (rang + 1 >= ordre.Count) { Fini = true; Dernier = Mot; } else Attente = true;
                return true;
            }
            public override void Suivre() { if (!Attente) return; Attente = false; rang++; choisi = -1; Mot = "Et celle-ci ?"; }
            public override bool Bouger(Point p)
            {
                if (tenue) { ou = p; return true; }
                int s = -1;
                for (int i = 0; i < e.paniers.Count; i++) if (Panier(i).Contains(p)) s = i;
                if (s == survole) return false;
                survole = s;
                return true;
            }
            public override bool Appuyer(Point p, MouseButtons b, int clics)
            {
                if (Fini || Attente || b != MouseButtons.Left) return false;
                for (int i = 0; i < e.paniers.Count; i++) if (Panier(i).Contains(p)) return Choisir(i);
                if (!Fiche.Contains(p)) return false;
                tenue = true; ou = p; prise = new PointF(p.X - Fiche.X, p.Y - Fiche.Y);
                return true;
            }
            public override bool Relacher(Point p, MouseButtons b)
            {
                if (!tenue || b != MouseButtons.Left) return false;
                tenue = false;
                for (int i = 0; i < e.paniers.Count; i++) if (Panier(i).Contains(p)) return Choisir(i);
                Mot = "Amenez la carte sur un panier, ou cliquez directement sur le panier.";
                return true;
            }
            public override bool Lacher() { if (!tenue) return false; tenue = false; return true; }
            public override void Exemple() { Choisir(e.paniers.IndexOf(Carte.reponse)); }
        }

        // ------------------------------------------------------------ dans l'ordre

        class JeuOrdre : Jeu
        {
            readonly List<int> ordre;
            int fait, survole = -1;
            public JeuOrdre(FenetreAccueil a, EtapeLecon e) : base(a, e)
            {
                ordre = Melange(e.cartes.Count);
                bool range = true;
                for (int i = 0; i < ordre.Count; i++) range &= ordre[i] == i;
                if (range) ordre.Reverse();
                Mot = "Cliquez d'abord sur ce qui se fait en premier.";
            }
            RectangleF Place(int i) { int n = ordre.Count; float x = 12 * K, h = (cadre.Height - (n - 1) * x) / n; return new RectangleF(cadre.X, cadre.Y + i * (h + x), cadre.Width, h); }
            public override void Dessiner(Graphics g, RectangleF r, bool capture)
            {
                cadre = r;
                for (int i = 0; i < ordre.Count; i++)
                {
                    RectangleF p = Place(i);
                    int c = Fini ? i : ordre[i];   // tout est trouvé : la suite se relit dans le bon ordre
                    bool place = c < fait || Fini;
                    a.Carte(g, p, place ? Color.White : i == survole ? Marque.FondSurvol : Color.White, place ? Marque.Vert : i == survole ? Marque.Bleu : Marque.GrisClair, (place || i == survole ? 4 : 2) * K, 14 * K);
                    float d = Math.Min(p.Height * 0.66f, 56 * K);
                    RectangleF rond = new RectangleF(p.X + 20 * K, p.Y + (p.Height - d) / 2, d, d);
                    if (place) { using (SolidBrush b = new SolidBrush(Marque.Vert)) g.FillEllipse(b, rond); Texte(g, (c + 1).ToString(), Marque.Titre(d * 0.56f, true), Color.White, rond, StringAlignment.Center, StringAlignment.Center); }
                    else using (Pen q = new Pen(Marque.GrisClair, 3 * K)) g.DrawEllipse(q, rond);
                    RectangleF t = new RectangleF(rond.Right + 20 * K, p.Y + 4 * K, p.Right - rond.Right - 36 * K, p.Height - 8 * K);
                    TexteQuiTient(g, e.cartes[c].texte, 27 * a.kt, t.Size, false, Marque.Marine, t, StringAlignment.Near, StringAlignment.Center);
                }
            }
            public override bool Bouger(Point p)
            {
                int s = -1;
                for (int i = 0; i < ordre.Count; i++) if (Place(i).Contains(p) && ordre[i] >= fait) s = i;
                if (s == survole || Fini) return false;
                survole = s;
                return true;
            }
            public override bool Appuyer(Point p, MouseButtons b, int clics)
            {
                if (Fini || b != MouseButtons.Left) return false;
                for (int i = 0; i < ordre.Count; i++)
                {
                    if (!Place(i).Contains(p) || ordre[i] < fait) continue;
                    if (ordre[i] != fait) return Refuser("Pas encore celle-ci. Il y a quelque chose à faire avant.");
                    CarteJeu c = e.cartes[fait];
                    fait++; survole = -1;
                    Mot = "Oui, en numéro " + fait + ". " + (c.explication.Length > 0 ? c.explication : "Et ensuite ?");
                    if (fait == ordre.Count) { Fini = true; Dernier = c.explication; }
                    return true;
                }
                return false;
            }
            public override void Exemple() { fait = 2; Mot = "Oui, en numéro 2. Et ensuite ?"; }
        }

        // ------------------------------------------------------------ le mot mystère

        class JeuMot : Jeu
        {
            int rang, trouvees, survole = -1;
            List<char> lettres = new List<char>();
            readonly List<int> prises = new List<int>();
            public override bool AuClavier { get { return true; } }
            public JeuMot(FenetreAccueil a, EtapeLecon e) : base(a, e) { Preparer(); }
            string Cherche { get { return e.cartes[rang].reponse; } }
            public override string Question { get { return e.cartes[rang].texte; } }
            void Preparer()
            {
                trouvees = 0; prises.Clear();
                List<char> l = new List<char>(Cherche);
                foreach (char c in "RSTLNEIAOUMPC") if (l.Count < Math.Min(16, Cherche.Length + 3) && Cherche.IndexOf(c) < 0) l.Add(c);
                lettres.Clear();
                foreach (int i in Melange(l.Count)) lettres.Add(l[i]);
                Mot = "Cliquez sur la première lettre, ou tapez-la au clavier.";
            }
            RectangleF Case(int i) { int n = Cherche.Length; float w = Math.Min(92 * K, (cadre.Width - 10 * K * (n - 1)) / n), h = Math.Min(cadre.Height * 0.26f, w * 1.25f), x = cadre.X + (cadre.Width - n * w - (n - 1) * 10 * K) / 2; return new RectangleF(x + i * (w + 10 * K), cadre.Y + cadre.Height * 0.08f, w, h); }
            RectangleF Lettre(int i)
            {
                int c = Math.Min(8, (lettres.Count + 1) / 2 < 5 ? 5 : (lettres.Count + 1) / 2), l = (lettres.Count + c - 1) / c;
                float x = 14 * K, h = Math.Min(104 * K, (cadre.Height * 0.52f - (l - 1) * x) / l), w = Math.Min(h * 1.1f, (cadre.Width - (c - 1) * x) / c), x0 = cadre.X + (cadre.Width - c * w - (c - 1) * x) / 2;
                return new RectangleF(x0 + (i % c) * (w + x), cadre.Y + cadre.Height * 0.46f + (i / c) * (h + x), w, h);
            }
            public override void Dessiner(Graphics g, RectangleF r, bool capture)
            {
                cadre = r;
                for (int i = 0; i < Cherche.Length; i++)
                {
                    RectangleF c = Case(i);
                    bool la = i < trouvees || Fini;
                    a.Carte(g, c, la ? Marque.FondSurvol : Color.White, la ? Marque.Vert : i == trouvees ? Marque.Bleu : Marque.GrisClair, (la || i == trouvees ? 4 : 2) * K, 10 * K);
                    if (la) Texte(g, Cherche[i].ToString(), Marque.Titre(c.Height * 0.62f, true), Marque.Marine, c, StringAlignment.Center, StringAlignment.Center);
                }
                if (e.cartes.Count > 1) Texte(g, "Mot " + (rang + 1) + " sur " + e.cartes.Count, Marque.Texte(20 * a.kt, true), Marque.Gris, new RectangleF(r.X, r.Y + r.Height * 0.37f, r.Width, 30 * a.kt), StringAlignment.Center, StringAlignment.Near);
                if (Attente || Fini) return;
                for (int i = 0; i < lettres.Count; i++)
                {
                    if (prises.Contains(i)) continue;
                    RectangleF c = Lettre(i);
                    a.Carte(g, c, i == survole ? Marque.Marine : Marque.Bleu, Marque.Marine, 0, 12 * K);
                    Texte(g, lettres[i].ToString(), Marque.Titre(c.Height * 0.52f, true), Color.White, c, StringAlignment.Center, StringAlignment.Center);
                }
            }
            bool Poser(int i)
            {
                if (lettres[i] != Cherche[trouvees]) return Refuser(Cherche.IndexOf(lettres[i], trouvees) >= 0 ? "Cette lettre est bien dans le mot, mais pas à cette place." : "Cette lettre n'est pas dans la suite du mot. Essayez-en une autre.");
                prises.Add(i); trouvees++; survole = -1;
                Mot = "Bien. La suivante ?";
                if (trouvees < Cherche.Length) return true;
                Mot = e.cartes[rang].explication.Length > 0 ? e.cartes[rang].explication : "Le mot est complet.";
                if (rang + 1 >= e.cartes.Count) { Fini = true; Dernier = Mot; } else Attente = true;
                return true;
            }
            public override void Suivre() { if (!Attente) return; Attente = false; rang++; Preparer(); }
            public override bool Taper(char c)
            {
                if (Fini || Attente || !char.IsLetter(c)) return false;
                char m = char.ToUpperInvariant(ExerciceEcrire.Nu(c.ToString())[0]);
                for (int i = 0; i < lettres.Count; i++) if (lettres[i] == m && !prises.Contains(i)) return Poser(i);
                return Refuser("La lettre " + m + " n'est pas dans la suite du mot.");
            }
            public override bool Bouger(Point p)
            {
                int s = -1;
                if (!Attente && !Fini) for (int i = 0; i < lettres.Count; i++) if (!prises.Contains(i) && Lettre(i).Contains(p)) s = i;
                if (s == survole) return false;
                survole = s;
                return true;
            }
            public override bool Appuyer(Point p, MouseButtons b, int clics)
            {
                if (Fini || Attente || b != MouseButtons.Left) return false;
                for (int i = 0; i < lettres.Count; i++) if (!prises.Contains(i) && Lettre(i).Contains(p)) return Poser(i);
                return false;
            }
            public override void Exemple() { for (int n = 0; n < 2 && trouvees + 1 < Cherche.Length; n++) Taper(Cherche[trouvees]); }
        }

        // ------------------------------------------------------------ où est-ce ?

        class JeuChasse : Jeu
        {
            int rang, erreurs;
            string trouve = "";
            public JeuChasse(FenetreAccueil a, EtapeLecon e) : base(a, e) { Mot = "Cherchez sur l'écran dessiné, puis cliquez dessus."; }
            public override string Question { get { return e.cartes[rang].texte; } }
            public override void Dessiner(Graphics g, RectangleF r, bool capture)
            {
                cadre = r;
                a.DessinerScene(g, e.scene, r);
                if (trouve.Length > 0) a.Entourer(g, e.scene, trouve, r, Marque.Vert);
                else if (erreurs >= 2 || (a.aideVue && !Fini)) a.Entourer(g, e.scene, e.cartes[rang].reponse, r, Marque.Rouge);
            }
            public override void Suivre() { if (!Attente) return; Attente = false; rang++; erreurs = 0; Rates = 0; a.aideVue = false; trouve = ""; Mot = "Cherchez, puis cliquez dessus."; }
            public override bool Appuyer(Point p, MouseButtons b, int clics)
            {
                if (Fini || Attente || b != MouseButtons.Left) return false;
                float s;
                RectangleF c = CadreScene(cadre, out s);
                ElementScene vu = null;
                CarteJeu carte = e.cartes[rang];
                // Une petite cible se vise mal : on accepte un peu à côté de la bonne.
                foreach (ElementScene x in Scenes.Lire(e.scene))
                    if (x.Repere.Length > 0 && PlaceScene(x, c, s).Contains(p.X, p.Y)) vu = x;
                foreach (ElementScene x in Scenes.Lire(e.scene))
                    if (x.Repere == carte.reponse && RectangleF.Inflate(PlaceScene(x, c, s), 1.2f * s, 1.2f * s).Contains(p.X, p.Y) && (vu == null || vu.Repere == carte.reponse || vu.Place.Width * vu.Place.Height > x.Place.Width * x.Place.Height)) vu = x;
                // Un détail posé sur la bonne réponse (le trombone d'un mail) compte pour elle, sauf quand elle couvre presque tout l'écran.
                foreach (ElementScene x in Scenes.Lire(e.scene))
                    if (x.Repere == carte.reponse && x.Place.Width * x.Place.Height < 2400 && PlaceScene(x, c, s).Contains(p.X, p.Y)) vu = x;
                if (vu == null) return c.Contains(p.X, p.Y) && Refuser("Rien à cet endroit. Regardez bien tout l'écran.");
                if (vu.Repere != carte.reponse) { erreurs++; return Refuser("Ici, c'est " + vu.Nom + "." + (erreurs >= 2 ? " Regardez ce qui est entouré." : " Cherchez encore.")); }
                trouve = carte.reponse;
                Mot = "Oui, c'est là. " + carte.explication;
                if (rang + 1 >= e.cartes.Count) { Fini = true; Dernier = Mot; } else Attente = true;
                return true;
            }
            public override void Exemple() { trouve = e.cartes[rang].reponse; Attente = true; Mot = "Oui, c'est là. " + e.cartes[rang].explication; }
        }

        // ------------------------------------------------------------ les ballons

        class JeuBallons : Jeu
        {
            readonly List<PointF> places = new List<PointF>();   // en fractions du cadre
            readonly List<bool> eclates = new List<bool>();
            readonly string geste;
            readonly int total;
            float temps;
            public JeuBallons(FenetreAccueil a, EtapeLecon e) : base(a, e)
            {
                geste = e.texteAttendu.Length > 0 ? e.texteAttendu : "clic";
                total = 6 + 2 * Niveau;
                List<int> m = Melange(total);
                for (int i = 0; i < total; i++) { places.Add(new PointF((i + 0.5f) / total, 0.15f + 0.8f * m[i] / total)); eclates.Add(false); }
                Mot = geste == "double" ? "Deux clics rapprochés pour éclater un ballon." : geste == "droit" ? "Cette fois, c'est le bouton droit de la souris." : "Visez un ballon et cliquez.";
            }
            int Niveau { get { return Math.Max(1, Math.Min(3, e.niveau)); } }
            float D { get { return Math.Min(cadre.Width / total * 1.05f, (Niveau == 1 ? 130 : Niveau == 2 ? 108 : 88) * K); } }
            RectangleF Ballon(int i)
            {
                float y = (places[i].Y - temps * (0.05f + 0.012f * (i % 3))) % 1.25f;
                if (y < -0.2f) y += 1.25f;
                return new RectangleF(cadre.X + (cadre.Width - D) * places[i].X + (float)Math.Sin(temps * 0.8 + i) * 10 * K, cadre.Y + y * cadre.Height, D, D * 1.12f);
            }
            public override bool Anime { get { return true; } }
            public override void Avancer() { temps += 0.07f * (0.7f + 0.3f * Niveau); }
            public override void Dessiner(Graphics g, RectangleF r, bool capture)
            {
                cadre = r;
                GraphicsState etat = g.Save();
                g.SetClip(Rectangle.Truncate(r), CombineMode.Intersect);   // la partie redessinée seule, ni plus ni moins
                Color[] teintes = { Marque.Bleu, Marque.Rouge, Marque.Vert, Marque.Marine };
                for (int i = 0; i < total; i++)
                {
                    if (eclates[i] || Fini) continue;
                    RectangleF b = Ballon(i);
                    using (Pen p = new Pen(Marque.Gris, 2 * K)) g.DrawBezier(p, b.X + b.Width / 2, b.Bottom, b.X + b.Width * 0.3f, b.Bottom + 20 * K, b.X + b.Width * 0.7f, b.Bottom + 36 * K, b.X + b.Width / 2, b.Bottom + 56 * K);
                    using (SolidBrush q = new SolidBrush(teintes[i % 4])) { g.FillEllipse(q, b); g.FillPolygon(q, new PointF[] { new PointF(b.X + b.Width / 2, b.Bottom - 3 * K), new PointF(b.X + b.Width / 2 - 8 * K, b.Bottom + 9 * K), new PointF(b.X + b.Width / 2 + 8 * K, b.Bottom + 9 * K) }); }
                    using (SolidBrush q = new SolidBrush(Color.FromArgb(90, 255, 255, 255))) g.FillEllipse(q, b.X + b.Width * 0.2f, b.Y + b.Height * 0.14f, b.Width * 0.24f, b.Height * 0.28f);
                }
                g.Restore(etat);
                if (Fini) Dessin.Icone(g, "coche", RectangleF.Inflate(r, -r.Width * 0.38f, -r.Height * 0.28f), Marque.Vert);
            }
            public override bool Appuyer(Point p, MouseButtons b, int clics)
            {
                if (Fini || !cadre.Contains(p)) return false;
                for (int i = total - 1; i >= 0; i--)
                {
                    if (eclates[i] || !RectangleF.Inflate(Ballon(i), 4 * K, 4 * K).Contains(p)) continue;
                    if (geste == "droit" ? b != MouseButtons.Right : b != MouseButtons.Left) return Refuser(geste == "droit" ? "C'était le bouton gauche. Essayez avec celui de droite." : "C'était le bouton droit. Essayez avec celui de gauche.");
                    if (geste == "double" && clics < 2) { Mot = "Un clic. Il en faut un second, tout de suite après."; return true; }
                    eclates[i] = true;
                    int reste = eclates.FindAll(delegate (bool x) { return !x; }).Count;
                    Fini = reste == 0;
                    Mot = "Éclaté. Encore " + reste + ".";
                    return true;
                }
                Mot = "Juste à côté. Prenez votre temps, les ballons reviennent toujours.";
                return true;
            }
        }

        // ------------------------------------------------------------ le puzzle

        class JeuPuzzle : Jeu
        {
            readonly int colonnes, lignes;
            readonly PointF[] ou;               // coin de chaque morceau, en fractions du cadre
            readonly bool[] poses;
            readonly List<int> pile = new List<int>();   // le dernier est au-dessus
            Bitmap image;
            int tenu = -1;
            PointF prise;
            public JeuPuzzle(FenetreAccueil a, EtapeLecon e) : base(a, e)
            {
                int[][] t = { new int[] { 2, 2 }, new int[] { 3, 2 }, new int[] { 3, 3 }, new int[] { 4, 3 } };
                int n = Math.Max(1, Math.Min(4, e.niveau)) - 1;
                colonnes = t[n][0]; lignes = t[n][1];
                ou = new PointF[colonnes * lignes]; poses = new bool[ou.Length];
                List<int> m = Melange(ou.Length);
                int parRang = colonnes > 3 ? 3 : colonnes > 2 ? 2 : 1, rangs = (ou.Length + parRang - 1) / parRang;
                for (int i = 0; i < ou.Length; i++)
                {
                    int k = m[i];
                    ou[i] = new PointF(0.66f + (k % parRang) * (0.34f - 0.62f / colonnes) / Math.Max(1, parRang - 1), (k / parRang) * (1f - 0.98f / lignes) / Math.Max(1, rangs - 1));
                    pile.Add(i);
                }
                pile.Sort(delegate (int x, int y) { return m[x].CompareTo(m[y]); });   // le plus bas est au-dessus : on voit le haut de chacun
                Mot = "Attrapez un morceau avec le bouton gauche, sans lâcher, et amenez-le à sa place.";
            }
            RectangleF Tableau { get { float w = cadre.Width * 0.62f, h = Math.Min(cadre.Height * 0.98f, w * 0.78f); return new RectangleF(cadre.X, cadre.Y + (cadre.Height - h) / 2, w, h); } }
            SizeF Taille { get { return new SizeF(Tableau.Width / colonnes, Tableau.Height / lignes); } }
            PointF But(int i) { return new PointF(Tableau.X + (i % colonnes) * Taille.Width, Tableau.Y + (i / colonnes) * Taille.Height); }
            RectangleF Piece(int i) { PointF p = poses[i] || Fini ? But(i) : new PointF(cadre.X + ou[i].X * cadre.Width, cadre.Y + ou[i].Y * cadre.Height); return new RectangleF(p, Taille); }
            public override void Dessiner(Graphics g, RectangleF r, bool capture)
            {
                cadre = r;
                Size t = Size.Round(Tableau.Size);
                if (t.Width < 1 || t.Height < 1) return;
                if (image == null || image.Size != t)
                {
                    if (image != null) image.Dispose();
                    image = new Bitmap(t.Width, t.Height);
                    using (Graphics h = Graphics.FromImage(image)) { h.SmoothingMode = SmoothingMode.AntiAlias; Tableaux.Peindre(h, e.scene, t.Width, t.Height); }
                }
                a.Carte(g, Tableau, Marque.Fond, Marque.Marine, 2 * K, 0);
                using (Pen p = new Pen(Marque.GrisClair, 2 * K)) { for (int i = 1; i < colonnes; i++) g.DrawLine(p, Tableau.X + i * Taille.Width, Tableau.Y, Tableau.X + i * Taille.Width, Tableau.Bottom); for (int i = 1; i < lignes; i++) g.DrawLine(p, Tableau.X, Tableau.Y + i * Taille.Height, Tableau.Right, Tableau.Y + i * Taille.Height); }
                foreach (bool pose in new bool[] { true, false })
                    foreach (int i in pile)
                    {
                        if ((poses[i] || Fini) != pose) continue;
                        RectangleF p = Piece(i);
                        g.DrawImage(image, p, new RectangleF((i % colonnes) * Taille.Width, (i / colonnes) * Taille.Height, Taille.Width, Taille.Height), GraphicsUnit.Pixel);
                        if (!pose) using (Pen q = new Pen(i == tenu ? Marque.Bleu : Color.White, (i == tenu ? 5 : 3) * K)) g.DrawRectangle(q, p.X, p.Y, p.Width, p.Height);
                    }
            }
            public override bool Appuyer(Point p, MouseButtons b, int clics)
            {
                if (Fini) return false;
                for (int k = pile.Count - 1; k >= 0; k--)
                {
                    int i = pile[k];
                    if (poses[i] || !Piece(i).Contains(p)) continue;
                    if (b != MouseButtons.Left) return Refuser("C'était le bouton droit. On attrape avec celui de gauche.");
                    tenu = i; prise = new PointF(p.X - Piece(i).X, p.Y - Piece(i).Y);
                    pile.RemoveAt(k); pile.Add(i);
                    Mot = "Vous le tenez. Lâchez-le quand il est au bon endroit.";
                    return true;
                }
                return false;
            }
            public override bool Bouger(Point p)
            {
                if (tenu < 0) return false;
                float x = Math.Max(cadre.X, Math.Min(cadre.Right - Taille.Width, p.X - prise.X)), y = Math.Max(cadre.Y, Math.Min(cadre.Bottom - Taille.Height, p.Y - prise.Y));
                ou[tenu] = new PointF((x - cadre.X) / cadre.Width, (y - cadre.Y) / cadre.Height);
                return true;
            }
            public override bool Relacher(Point p, MouseButtons b)
            {
                if (tenu < 0 || b != MouseButtons.Left) return false;
                int i = tenu;
                RectangleF r = Piece(i);
                tenu = -1;
                PointF but = But(i);
                if (Math.Abs(r.X - but.X) < Taille.Width * 0.4f && Math.Abs(r.Y - but.Y) < Taille.Height * 0.4f)
                {
                    poses[i] = true;
                    int reste = Array.FindAll(poses, delegate (bool x) { return !x; }).Length;
                    Fini = reste == 0;
                    Mot = "Il est à sa place. Encore " + reste + ".";
                    return true;
                }
                if (Tableau.Contains(Milieu(r))) { Rates++; Mot = "Ce n'est pas tout à fait sa place. Regardez les bords de l'image."; }
                else Mot = "Vous pouvez le reprendre quand vous voulez.";
                return true;
            }
            public override bool Lacher() { if (tenu < 0) return false; tenu = -1; Mot = "Vous pouvez le reprendre quand vous voulez."; return true; }
            public override void Exemple() { poses[0] = true; Mot = "Il est à sa place. Encore " + (poses.Length - 1) + "."; }
        }

        // ------------------------------------------------------------ les lettres du clavier

        class JeuLettres : Jeu
        {
            int rang, place, erreurs;
            public override bool AuClavier { get { return true; } }
            public JeuLettres(FenetreAccueil a, EtapeLecon e) : base(a, e) { Dire(); }
            string Voulu { get { return e.cartes[rang].texte; } }
            void Dire()
            {
                string l; Touches(Voulu[place], out l);
                Mot = e.niveau >= 2 && erreurs == 0 ? "À vous de trouver la touche." : l;
            }
            // Les touches à presser pour obtenir un signe, et comment le dire.
            static string[] Touches(char c, out string comment)
            {
                if (c == ' ') { comment = "La barre d'espace, tout en bas."; return new string[] { "Espace" }; }
                if (c == '@') { comment = "Gardez Alt Gr enfoncée, puis appuyez sur la touche à."; return new string[] { "Alt Gr", "à" }; }
                int n = "&é\"'(-è_çà".IndexOf(c);
                if (n >= 0) { comment = "La touche « " + c + " », sur la rangée des chiffres."; return new string[] { c.ToString() }; }
                n = "1234567890".IndexOf(c);
                if (n >= 0) { comment = "Gardez Maj enfoncée, puis appuyez sur la touche du " + c + ", tout en haut."; return new string[] { "Maj", "&é\"'(-è_çà"[n].ToString() }; }
                n = "?./".IndexOf(c);
                if (n >= 0) { comment = "Gardez Maj enfoncée, puis appuyez sur la touche « " + ",;:"[n] + " »."; return new string[] { "Maj", ",;:"[n].ToString() }; }
                if (char.IsUpper(c)) { comment = "Gardez Maj enfoncée, puis appuyez sur la touche " + c + "."; return new string[] { "Maj", c.ToString() }; }
                comment = "La touche " + char.ToUpper(c, Francais) + ".";
                return new string[] { char.IsLetter(c) && c != 'ù' ? char.ToUpper(c, Francais).ToString() : c.ToString() };
            }
            public override void Dessiner(Graphics g, RectangleF r, bool capture)
            {
                cadre = r;
                float w = Math.Min(86 * K, r.Width / Math.Max(1, Voulu.Length)), h = r.Height * 0.24f, x = r.X + (r.Width - w * Voulu.Length) / 2;
                for (int i = 0; i < Voulu.Length; i++)
                {
                    RectangleF c = new RectangleF(x + i * w + 3 * K, r.Y + 4 * K, w - 6 * K, h);
                    bool fait = i < place || Fini, ici = i == place && !Fini;
                    a.Carte(g, c, ici ? Marque.Bleu : fait ? Marque.FondSurvol : Color.White, fait ? Marque.Vert : ici ? Marque.Marine : Marque.GrisClair, (fait ? 3 : 2) * K, 8 * K);
                    string t = Voulu[i] == ' ' ? "" : Voulu[i].ToString();
                    if (t.Length > 0) Texte(g, t, Marque.Texte(Math.Min(h * 0.6f, w * 0.72f), true), ici ? Color.White : Marque.Marine, c, StringAlignment.Center, StringAlignment.Center);
                }
                string l;
                string[] fortes = Fini || Attente || (e.niveau >= 2 && erreurs == 0 && !a.aideVue) ? new string[0] : Touches(Voulu[place], out l);
                a.Clavier(g, fortes, e.cartes.Count > 1 ? "Mot " + (rang + 1) + " sur " + e.cartes.Count : "", new RectangleF(r.X, r.Y + h + 14 * K, r.Width, r.Height - h - 14 * K));
            }
            public override bool Taper(char c)
            {
                if (Fini || Attente || char.IsControl(c)) return false;
                char v = Voulu[place];
                if (c == '\u2019') c = '\'';
                if (c != v)
                {
                    erreurs++;
                    string l; Touches(v, out l);
                    if (char.IsLetter(v) && char.ToLower(c, Francais) == char.ToLower(v, Francais)) return Refuser(char.IsUpper(v) ? "C'est la bonne touche, mais il faut une majuscule. " + l : "C'est la bonne touche, mais en majuscule. Appuyez une fois sur Verr Maj, à gauche, puis recommencez.");
                    if ((!char.IsLetter(c) || !char.IsLetter(v)) && Control.IsKeyLocked(Keys.CapsLock)) return Refuser("Verr Maj est allumée. Appuyez une fois dessus, à gauche, puis recommencez.");   // é devient 2
                    return Refuser("Vous avez tapé « " + c + " ». " + l);
                }
                place++; erreurs = 0; a.aideVue = false;
                if (place < Voulu.Length) { Dire(); return true; }
                Mot = e.cartes[rang].explication.Length > 0 ? e.cartes[rang].explication : "C'est écrit.";
                if (rang + 1 >= e.cartes.Count) { Fini = true; Dernier = Mot; } else { Attente = true; place = Voulu.Length; }
                return true;
            }
            public override void Suivre() { if (!Attente) return; Attente = false; rang++; place = 0; erreurs = 0; Dire(); }
            public override bool Appuyer(Point p, MouseButtons b, int clics)
            {
                if (Fini || Attente || !cadre.Contains(p)) return false;
                Mot = "Ce clavier est un dessin. Tapez sur votre vrai clavier.";
                return true;
            }
            public override void Exemple() { for (int n = 0; n < 2 && place + 1 < Voulu.Length; n++) Taper(Voulu[place]); }
        }
    }

    // Les images des puzzles, dessinées aux couleurs de PC Facile.
    static class Tableaux
    {
        public static void Peindre(Graphics g, string nom, float W, float H)
        {
            Func<float, float, PointF> P = delegate (float x, float y) { return new PointF(x * W, y * H); };
            Action<Color, float, float, float, float> rond = delegate (Color c, float x, float y, float l, float h) { using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, x * W, y * H, l * W, h * H); };
            Action<Color, float, float, float, float> bloc = delegate (Color c, float x, float y, float l, float h) { using (SolidBrush b = new SolidBrush(c)) g.FillRectangle(b, x * W, y * H, l * W, h * H); };
            Action<Color, PointF[]> forme = delegate (Color c, PointF[] p) { using (SolidBrush b = new SolidBrush(c)) g.FillPolygon(b, p); };
            Color ciel = Marque.Ciel, vert = Color.FromArgb(0x6f, 0xb3, 0x8a), rose = Color.FromArgb(0xe4, 0x9a, 0xa6), brun = Color.FromArgb(0x7a, 0x5c, 0x52), blanc = Color.White;
            g.Clear(ciel);
            rond(blanc, 0.76f, 0.06f, 0.14f, 0.18f);
            rond(blanc, 0.08f, 0.12f, 0.2f, 0.1f); rond(blanc, 0.15f, 0.08f, 0.14f, 0.12f); rond(blanc, 0.44f, 0.16f, 0.18f, 0.09f); rond(blanc, 0.5f, 0.12f, 0.12f, 0.1f);
            switch (nom)
            {
                case "mer":
                    bloc(Marque.Bleu, 0, 0.58f, 1, 0.42f);
                    for (int i = 0; i < 9; i++) using (Pen p = new Pen(ciel, H * 0.012f)) g.DrawArc(p, (0.02f + 0.11f * i) * W, (0.66f + 0.09f * (i % 3)) * H, 0.1f * W, 0.06f * H, 200, 140);
                    forme(Marque.Rouge, new PointF[] { P(0.3f, 0.6f), P(0.74f, 0.6f), P(0.66f, 0.74f), P(0.38f, 0.74f) });
                    bloc(brun, 0.505f, 0.2f, 0.014f, 0.4f);
                    forme(blanc, new PointF[] { P(0.53f, 0.22f), P(0.72f, 0.55f), P(0.53f, 0.55f) });
                    forme(Marque.FondSurvol, new PointF[] { P(0.49f, 0.28f), P(0.49f, 0.55f), P(0.34f, 0.55f) });
                    forme(vert, new PointF[] { P(0, 0.58f), P(0.1f, 0.44f), P(0.22f, 0.58f) });
                    break;
                case "fleurs":
                    bloc(vert, 0, 0.7f, 1, 0.3f);
                    Color[] c = { Marque.Rouge, blanc, rose, Marque.Bleu, Marque.Rouge };
                    for (int i = 0; i < 5; i++)
                    {
                        float x = 0.12f + 0.19f * i, y = i % 2 == 0 ? 0.42f : 0.52f;
                        bloc(Marque.Vert, x - 0.006f, y, 0.012f, 0.94f - y);
                        rond(Marque.Vert, x, y + 0.24f, 0.08f, 0.05f);
                        for (int k = 0; k < 6; k++) { double t = k * Math.PI / 3; rond(c[i], x - 0.035f + 0.045f * (float)Math.Cos(t), y - 0.045f + 0.06f * (float)Math.Sin(t), 0.07f, 0.09f); }
                        rond(Marque.Marine, x - 0.025f, y - 0.032f, 0.05f, 0.064f);
                    }
                    break;
                case "chat":
                    bloc(rose, 0, 0.74f, 1, 0.26f);
                    rond(Marque.Rouge, 0.12f, 0.68f, 0.76f, 0.26f);
                    rond(Marque.Gris, 0.24f, 0.44f, 0.46f, 0.42f);
                    rond(Marque.Gris, 0.52f, 0.28f, 0.26f, 0.32f);
                    forme(Marque.Gris, new PointF[] { P(0.545f, 0.36f), P(0.55f, 0.2f), P(0.63f, 0.3f) }); forme(Marque.Gris, new PointF[] { P(0.755f, 0.36f), P(0.75f, 0.2f), P(0.67f, 0.3f) });
                    rond(blanc, 0.585f, 0.39f, 0.05f, 0.06f); rond(blanc, 0.665f, 0.39f, 0.05f, 0.06f); rond(Marque.Marine, 0.602f, 0.4f, 0.02f, 0.045f); rond(Marque.Marine, 0.682f, 0.4f, 0.02f, 0.045f);
                    forme(rose, new PointF[] { P(0.635f, 0.475f), P(0.665f, 0.475f), P(0.65f, 0.5f) });
                    using (Pen p = new Pen(blanc, H * 0.008f)) for (int i = 0; i < 3; i++) { g.DrawLine(p, P(0.61f, 0.49f + 0.02f * i), P(0.52f, 0.47f + 0.03f * i)); g.DrawLine(p, P(0.69f, 0.49f + 0.02f * i), P(0.78f, 0.47f + 0.03f * i)); }
                    using (Pen p = new Pen(Marque.Gris, H * 0.05f)) { p.StartCap = p.EndCap = LineCap.Round; g.DrawBezier(p, P(0.28f, 0.72f), P(0.1f, 0.8f), P(0.08f, 0.5f), P(0.18f, 0.44f)); }
                    break;
                default:   // la maison
                    rond(vert, -0.2f, 0.5f, 0.8f, 0.8f); rond(Marque.Vert, 0.4f, 0.56f, 0.9f, 0.8f); bloc(Marque.Vert, 0, 0.82f, 1, 0.18f);
                    bloc(Marque.FondSurvol, 0.3f, 0.46f, 0.36f, 0.36f);
                    bloc(brun, 0.56f, 0.24f, 0.05f, 0.14f);
                    forme(Marque.Rouge, new PointF[] { P(0.26f, 0.47f), P(0.48f, 0.24f), P(0.7f, 0.47f) });
                    bloc(Marque.Bleu, 0.44f, 0.6f, 0.09f, 0.22f); rond(blanc, 0.505f, 0.71f, 0.014f, 0.018f);
                    foreach (float x in new float[] { 0.34f, 0.56f }) { bloc(Marque.Marine, x - 0.006f, 0.542f, 0.082f, 0.116f); bloc(ciel, x, 0.55f, 0.033f, 0.1f); bloc(ciel, x + 0.037f, 0.55f, 0.033f, 0.1f); }
                    bloc(brun, 0.83f, 0.58f, 0.03f, 0.26f); rond(vert, 0.75f, 0.34f, 0.19f, 0.32f); rond(Marque.Rouge, 0.79f, 0.44f, 0.025f, 0.032f); rond(Marque.Rouge, 0.87f, 0.5f, 0.025f, 0.032f); rond(Marque.Rouge, 0.84f, 0.4f, 0.025f, 0.032f);
                    break;
            }
        }
    }
}
