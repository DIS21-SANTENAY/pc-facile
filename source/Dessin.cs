// Icônes de PC Facile, dessinées au trait : aucun fichier image ni caractère spécial,
// le rendu est le même sur tous les postes et à toutes les tailles.
// Chaque icône est décrite dans un carré de côté 1, puis agrandie à la taille voulue.

using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Dis21.PcFacile
{
    static class Dessin
    {
        // Icônes proposées dans les réglages pour les boutons de l'accueil.
        public static readonly string[] Noms = {
            "internet", "mail", "photos", "documents", "visio", "telephone", "meteo",
            "actualites", "musique", "jeux", "ecran", "programme", "etoile", "livre", "carnet" };

        public static void Icone(Graphics g, string nom, RectangleF r, Color c)
        {
            float s = Math.Min(r.Width, r.Height);
            float x = r.X + (r.Width - s) / 2, y = r.Y + (r.Height - s) / 2;
            Func<float, float, PointF> P = delegate (float a, float b) { return new PointF(x + a * s, y + b * s); };
            Func<float, float, float, float, RectangleF> R = delegate (float a, float b, float l, float h) { return new RectangleF(x + a * s, y + b * s, l * s, h * s); };

            GraphicsState etat = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(c, Math.Max(1.5f, s * 0.085f)))
            using (SolidBrush b = new SolidBrush(c))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
                switch (nom ?? "")
                {
                    case "internet":
                        g.DrawEllipse(p, R(0.08f, 0.08f, 0.84f, 0.84f));
                        g.DrawEllipse(p, R(0.32f, 0.08f, 0.36f, 0.84f));
                        g.DrawLine(p, P(0.08f, 0.5f), P(0.92f, 0.5f));
                        g.DrawLine(p, P(0.15f, 0.29f), P(0.85f, 0.29f));
                        g.DrawLine(p, P(0.15f, 0.71f), P(0.85f, 0.71f));
                        break;

                    case "mail":
                        using (GraphicsPath f = Marque.Arrondi(R(0.06f, 0.2f, 0.88f, 0.6f), s * 0.08f)) g.DrawPath(p, f);
                        g.DrawLines(p, new PointF[] { P(0.12f, 0.28f), P(0.5f, 0.56f), P(0.88f, 0.28f) });
                        break;

                    case "photos":
                        using (GraphicsPath f = Marque.Arrondi(R(0.06f, 0.14f, 0.88f, 0.72f), s * 0.08f)) g.DrawPath(p, f);
                        g.FillEllipse(b, R(0.6f, 0.27f, 0.16f, 0.16f));
                        g.FillPolygon(b, new PointF[] { P(0.14f, 0.79f), P(0.37f, 0.5f), P(0.55f, 0.7f), P(0.67f, 0.58f), P(0.86f, 0.79f) });
                        break;

                    case "documents":
                        g.DrawPolygon(p, new PointF[] { P(0.06f, 0.2f), P(0.38f, 0.2f), P(0.47f, 0.3f), P(0.94f, 0.3f), P(0.94f, 0.82f), P(0.06f, 0.82f) });
                        g.DrawLine(p, P(0.06f, 0.42f), P(0.94f, 0.42f));
                        break;

                    case "visio":
                        using (GraphicsPath f = Marque.Arrondi(R(0.04f, 0.26f, 0.6f, 0.48f), s * 0.08f)) g.DrawPath(p, f);
                        g.DrawPolygon(p, new PointF[] { P(0.72f, 0.44f), P(0.95f, 0.3f), P(0.95f, 0.7f), P(0.72f, 0.56f) });
                        break;

                    case "telephone":
                        using (GraphicsPath f = Combine(x, y, s)) g.FillPath(b, f);
                        break;

                    case "meteo":
                        g.DrawEllipse(p, R(0.2f, 0.16f, 0.32f, 0.32f));
                        for (int i = 0; i < 8; i++)
                        {
                            double a = i * Math.PI / 4;
                            float ca = (float)Math.Cos(a), sa = (float)Math.Sin(a);
                            g.DrawLine(p, P(0.36f + 0.24f * ca, 0.32f + 0.24f * sa), P(0.36f + 0.31f * ca, 0.32f + 0.31f * sa));
                        }
                        using (GraphicsPath nuage = new GraphicsPath())
                        {
                            nuage.AddEllipse(R(0.34f, 0.46f, 0.3f, 0.3f));
                            nuage.AddEllipse(R(0.52f, 0.38f, 0.36f, 0.36f));
                            nuage.AddPath(Marque.Arrondi(R(0.24f, 0.6f, 0.72f, 0.24f), s * 0.12f), false);
                            nuage.FillMode = FillMode.Winding;
                            g.FillPath(b, nuage);
                        }
                        break;

                    case "actualites":
                        using (GraphicsPath f = Marque.Arrondi(R(0.12f, 0.1f, 0.76f, 0.8f), s * 0.07f)) g.DrawPath(p, f);
                        g.FillRectangle(b, R(0.25f, 0.23f, 0.5f, 0.13f));
                        g.DrawLine(p, P(0.27f, 0.5f), P(0.73f, 0.5f));
                        g.DrawLine(p, P(0.27f, 0.63f), P(0.73f, 0.63f));
                        g.DrawLine(p, P(0.27f, 0.76f), P(0.55f, 0.76f));
                        break;

                    case "musique":
                        g.FillEllipse(b, R(0.12f, 0.64f, 0.27f, 0.2f));
                        g.FillEllipse(b, R(0.55f, 0.56f, 0.27f, 0.2f));
                        g.DrawLine(p, P(0.37f, 0.72f), P(0.37f, 0.2f));
                        g.DrawLine(p, P(0.8f, 0.64f), P(0.8f, 0.12f));
                        using (Pen large = new Pen(c, s * 0.12f)) { large.StartCap = LineCap.Round; large.EndCap = LineCap.Round; g.DrawLine(large, P(0.37f, 0.2f), P(0.8f, 0.12f)); }
                        break;

                    case "jeux":
                        using (GraphicsPath f = Marque.Arrondi(R(0.1f, 0.1f, 0.8f, 0.8f), s * 0.14f)) g.DrawPath(p, f);
                        foreach (PointF point in new PointF[] { P(0.32f, 0.32f), P(0.68f, 0.32f), P(0.5f, 0.5f), P(0.32f, 0.68f), P(0.68f, 0.68f) })
                            g.FillEllipse(b, point.X - s * 0.07f, point.Y - s * 0.07f, s * 0.14f, s * 0.14f);
                        break;

                    case "ecran":
                        using (GraphicsPath f = Marque.Arrondi(R(0.06f, 0.12f, 0.88f, 0.58f), s * 0.07f)) g.DrawPath(p, f);
                        g.DrawLine(p, P(0.5f, 0.72f), P(0.5f, 0.84f));
                        g.DrawLine(p, P(0.3f, 0.86f), P(0.7f, 0.86f));
                        break;

                    case "programme":
                        foreach (PointF coin in new PointF[] { P(0.12f, 0.12f), P(0.54f, 0.12f), P(0.12f, 0.54f), P(0.54f, 0.54f) })
                            using (GraphicsPath f = Marque.Arrondi(new RectangleF(coin.X, coin.Y, s * 0.34f, s * 0.34f), s * 0.07f)) g.FillPath(b, f);
                        break;

                    case "livre":
                        g.DrawLines(p, new PointF[] { P(0.5f, 0.26f), P(0.36f, 0.17f), P(0.06f, 0.17f), P(0.06f, 0.78f), P(0.36f, 0.78f), P(0.5f, 0.87f), P(0.64f, 0.78f), P(0.94f, 0.78f), P(0.94f, 0.17f), P(0.64f, 0.17f), P(0.5f, 0.26f) });
                        g.DrawLine(p, P(0.5f, 0.26f), P(0.5f, 0.86f));
                        break;

                    case "souris":
                        using (GraphicsPath f = Marque.Arrondi(R(0.24f, 0.05f, 0.52f, 0.9f), s * 0.25f)) g.DrawPath(p, f);
                        g.DrawLine(p, P(0.5f, 0.2f), P(0.5f, 0.38f));
                        break;

                    case "clavier":
                        using (GraphicsPath f = Marque.Arrondi(R(0.04f, 0.2f, 0.92f, 0.6f), s * 0.08f)) g.DrawPath(p, f);
                        for (int i = 0; i < 8; i++) g.FillRectangle(b, R(0.17f + 0.18f * (i % 4), 0.33f + 0.14f * (i / 4), 0.1f, 0.08f));
                        g.DrawLine(p, P(0.32f, 0.67f), P(0.68f, 0.67f));
                        break;

                    case "fenetre":
                        using (GraphicsPath f = Marque.Arrondi(R(0.06f, 0.14f, 0.88f, 0.72f), s * 0.06f)) g.DrawPath(p, f);
                        g.DrawLine(p, P(0.06f, 0.36f), P(0.94f, 0.36f));
                        g.FillEllipse(b, R(0.78f, 0.21f, 0.08f, 0.08f));
                        break;

                    case "cle":
                        g.DrawEllipse(p, R(0.06f, 0.3f, 0.4f, 0.4f));
                        g.DrawLines(p, new PointF[] { P(0.46f, 0.5f), P(0.94f, 0.5f), P(0.94f, 0.68f) });
                        g.DrawLine(p, P(0.74f, 0.5f), P(0.74f, 0.66f));
                        break;

                    case "carnet":
                        using (GraphicsPath f = Marque.Arrondi(R(0.18f, 0.08f, 0.72f, 0.84f), s * 0.08f)) g.DrawPath(p, f);
                        for (int i = 0; i < 3; i++) g.DrawLine(p, P(0.09f, 0.28f + 0.22f * i), P(0.25f, 0.28f + 0.22f * i));
                        g.FillEllipse(b, R(0.45f, 0.26f, 0.2f, 0.2f));
                        using (GraphicsPath f = new GraphicsPath()) { f.AddArc(R(0.35f, 0.52f, 0.4f, 0.4f), 180, 180); f.CloseFigure(); g.FillPath(b, f); }
                        break;

                    case "crayon":
                        g.DrawPolygon(p, new PointF[] { P(0.1f, 0.9f), P(0.16f, 0.66f), P(0.7f, 0.12f), P(0.88f, 0.3f), P(0.34f, 0.84f) });
                        g.DrawLine(p, P(0.58f, 0.24f), P(0.76f, 0.42f));
                        break;

                    case "trombone":
                        g.DrawLines(p, new PointF[] { P(0.64f, 0.3f), P(0.64f, 0.66f) });
                        g.DrawArc(p, R(0.36f, 0.52f, 0.28f, 0.28f), 0, 180);
                        g.DrawLine(p, P(0.36f, 0.66f), P(0.36f, 0.26f));
                        g.DrawArc(p, R(0.36f, 0.06f, 0.4f, 0.4f), 180, 180);
                        g.DrawLine(p, P(0.76f, 0.26f), P(0.76f, 0.68f));
                        g.DrawArc(p, R(0.24f, 0.42f, 0.52f, 0.52f), 0, 180);
                        g.DrawLine(p, P(0.24f, 0.68f), P(0.24f, 0.36f));
                        break;

                    case "corbeille":
                        g.DrawLine(p, P(0.14f, 0.24f), P(0.86f, 0.24f));
                        g.DrawLines(p, new PointF[] { P(0.38f, 0.22f), P(0.38f, 0.1f), P(0.62f, 0.1f), P(0.62f, 0.22f) });
                        g.DrawLines(p, new PointF[] { P(0.22f, 0.26f), P(0.28f, 0.92f), P(0.72f, 0.92f), P(0.78f, 0.26f) });
                        g.DrawLine(p, P(0.42f, 0.4f), P(0.43f, 0.76f));
                        g.DrawLine(p, P(0.58f, 0.4f), P(0.57f, 0.76f));
                        break;

                    case "maison":
                        g.DrawLines(p, new PointF[] { P(0.08f, 0.5f), P(0.5f, 0.12f), P(0.92f, 0.5f) });
                        g.DrawLines(p, new PointF[] { P(0.2f, 0.4f), P(0.2f, 0.88f), P(0.8f, 0.88f), P(0.8f, 0.4f) });
                        g.DrawLines(p, new PointF[] { P(0.42f, 0.88f), P(0.42f, 0.64f), P(0.58f, 0.64f), P(0.58f, 0.88f) });
                        break;

                    case "doute":
                        using (GraphicsPath f = new GraphicsPath())
                        {
                            f.AddLine(P(0.5f, 0.05f), P(0.88f, 0.19f));
                            f.AddLine(P(0.88f, 0.19f), P(0.88f, 0.46f));
                            f.AddBezier(P(0.88f, 0.46f), P(0.88f, 0.7f), P(0.7f, 0.86f), P(0.5f, 0.95f));
                            f.AddBezier(P(0.5f, 0.95f), P(0.3f, 0.86f), P(0.12f, 0.7f), P(0.12f, 0.46f));
                            f.AddLine(P(0.12f, 0.46f), P(0.12f, 0.19f));
                            f.CloseFigure();
                            g.DrawPath(p, f);
                        }
                        // Point d'interrogation dessiné : un arc, une petite descente, un point.
                        g.DrawArc(p, R(0.37f, 0.25f, 0.26f, 0.24f), 180, 250);
                        g.DrawLine(p, P(0.5f, 0.5f), P(0.5f, 0.58f));
                        g.FillEllipse(b, R(0.45f, 0.67f, 0.1f, 0.1f));
                        break;

                    case "eteindre":
                        g.DrawArc(p, R(0.14f, 0.18f, 0.72f, 0.72f), -60, 300);
                        g.DrawLine(p, P(0.5f, 0.06f), P(0.5f, 0.46f));
                        break;

                    case "agrandir":
                    case "reduire":
                        // Loupe avec un plus ou un moins : taille du texte des pages.
                        g.DrawEllipse(p, R(0.08f, 0.08f, 0.62f, 0.62f));
                        g.DrawLine(p, P(0.62f, 0.62f), P(0.9f, 0.9f));
                        g.DrawLine(p, P(0.24f, 0.39f), P(0.54f, 0.39f));
                        if (nom == "agrandir") g.DrawLine(p, P(0.39f, 0.24f), P(0.39f, 0.54f));
                        break;

                    case "imprimante":
                        g.DrawLines(p, new PointF[] { P(0.26f, 0.34f), P(0.26f, 0.1f), P(0.74f, 0.1f), P(0.74f, 0.34f) });
                        using (GraphicsPath f = Marque.Arrondi(R(0.06f, 0.34f, 0.88f, 0.38f), s * 0.07f)) g.DrawPath(p, f);
                        g.DrawPolygon(p, new PointF[] { P(0.26f, 0.56f), P(0.74f, 0.56f), P(0.74f, 0.9f), P(0.26f, 0.9f) });
                        g.FillEllipse(b, R(0.74f, 0.44f, 0.08f, 0.08f));
                        break;

                    case "croix":
                        g.DrawLine(p, P(0.22f, 0.22f), P(0.78f, 0.78f));
                        g.DrawLine(p, P(0.22f, 0.78f), P(0.78f, 0.22f));
                        break;

                    case "coche":
                        g.DrawLines(p, new PointF[] { P(0.16f, 0.52f), P(0.4f, 0.76f), P(0.86f, 0.26f) });
                        break;

                    default:   // étoile
                        PointF[] pointes = new PointF[10];
                        for (int i = 0; i < 10; i++)
                        {
                            double a = -Math.PI / 2 + i * Math.PI / 5;
                            float rayon = i % 2 == 0 ? 0.46f : 0.19f;
                            pointes[i] = P(0.5f + rayon * (float)Math.Cos(a), 0.53f + rayon * (float)Math.Sin(a));
                        }
                        g.FillPolygon(b, pointes);
                        break;
                }
            }
            g.Restore(etat);
        }

        // Combiné de téléphone (forme classique, la plus reconnue), tracé sur une grille de 24.
        static GraphicsPath Combine(float x, float y, float s)
        {
            float k = s / 24f;
            Func<float, float, PointF> Q = delegate (float a, float b) { return new PointF(x + a * k, y + b * k); };
            GraphicsPath f = new GraphicsPath();
            f.AddBezier(Q(6.62f, 10.79f), Q(8.06f, 13.62f), Q(10.38f, 15.93f), Q(13.21f, 17.38f));
            f.AddLine(Q(13.21f, 17.38f), Q(15.41f, 15.18f));
            f.AddBezier(Q(15.41f, 15.18f), Q(15.68f, 14.91f), Q(16.08f, 14.82f), Q(16.43f, 14.94f));
            f.AddBezier(Q(16.43f, 14.94f), Q(17.55f, 15.31f), Q(18.76f, 15.51f), Q(20f, 15.51f));
            f.AddBezier(Q(20f, 15.51f), Q(20.55f, 15.51f), Q(21f, 15.96f), Q(21f, 16.51f));
            f.AddLine(Q(21f, 16.51f), Q(21f, 20f));
            f.AddBezier(Q(21f, 20f), Q(21f, 20.55f), Q(20.55f, 21f), Q(20f, 21f));
            f.AddBezier(Q(20f, 21f), Q(10.61f, 21f), Q(3f, 13.39f), Q(3f, 4f));
            f.AddBezier(Q(3f, 4f), Q(3f, 3.45f), Q(3.45f, 3f), Q(4f, 3f));
            f.AddLine(Q(4f, 3f), Q(7.5f, 3f));
            f.AddBezier(Q(7.5f, 3f), Q(8.05f, 3f), Q(8.5f, 3.45f), Q(8.5f, 4f));
            f.AddBezier(Q(8.5f, 4f), Q(8.5f, 5.25f), Q(8.7f, 6.45f), Q(9.07f, 7.57f));
            f.AddBezier(Q(9.07f, 7.57f), Q(9.18f, 7.92f), Q(9.1f, 8.31f), Q(8.82f, 8.59f));
            f.CloseFigure();
            return f;
        }
    }
}
