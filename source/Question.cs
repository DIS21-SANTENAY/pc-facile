// L'unique écran où PC Facile pose une question : un titre, une explication, deux ou trois grands boutons.
// Il remplace les petites fenêtres grises de Windows et du navigateur : la personne lit et répond
// toujours au même endroit, et les boutons n'ont jamais un nom de machine (« OK », « Annuler »).
//
// Si elle s'en va sans répondre (Échap, bouton flottant Accueil), Abandon est appelé : la page web ou
// l'action qui attendait reçoit la réponse la plus prudente.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Dis21.PcFacile
{
    class Choix
    {
        public string Titre, SousTitre, Icone;
        public Allure Allure;
        public MethodInvoker Action;
    }

    class Question
    {
        public string Titre = "", Texte = "", Icone;
        public string Cadre;                 // texte d'un site, montré entre guillemets dans un cadre
        public string Note;                  // mise en garde, sous le cadre
        public MethodInvoker Abandon;
        public readonly List<Choix> Choix = new List<Choix>();

        public void Ajouter(string titre, string sousTitre, string icone, Allure allure, MethodInvoker action)
        {
            Choix c = new Choix();
            c.Titre = titre; c.SousTitre = sousTitre; c.Icone = icone; c.Allure = allure; c.Action = action;
            Choix.Add(c);
        }
    }

    partial class FenetreAccueil
    {
        Question question;

        void Demander(Question q)
        {
            Question ancienne = question;
            question = null;
            if (ancienne != null && ancienne.Abandon != null) ancienne.Abandon();
            question = q;
            AllerA(Page.Question);
        }

        void Repondre(Choix c)
        {
            question = null;   // répondu : Abandon ne sera pas appelé
            c.Action();
        }

        void PageQuestion(Graphics g, int W, int H, float haut)
        {
            Question q = question;
            if (q == null) { BoutonRetour(g, W, H); return; }
            float l = Math.Min(1300 * kb, W - 112 * kb), x = (W - l) / 2, p = 48 * kb, li = l - 2 * p;
            Font ft = Marque.Titre(40 * kt, true), fx = Marque.Texte(27 * kt, false), fc = Marque.Texte(25 * kt, true), fn = Marque.Texte(24 * kt, false);
            string cadre = q.Cadre;
            if (cadre != null && cadre.Length > 420) cadre = cadre.Substring(0, 400).TrimEnd() + "...";

            float hi = q.Icone != null ? 84 * kb : 0;
            ft = Ajuster(g, q.Titre, ft, li - (hi > 0 ? hi + 26 * kb : 0), true);
            float ht = Math.Max(ft.GetHeight(g), hi);
            float hx = q.Texte.Length > 0 ? g.MeasureString(q.Texte, fx, (int)li).Height + 6 : 0;
            float hc = cadre != null ? Math.Min(240 * kb, g.MeasureString(cadre, fc, (int)(li - 48 * kb)).Height + 40 * kb) : 0;
            float hn = q.Note != null ? g.MeasureString(q.Note, fn, (int)li).Height + 6 : 0;
            float hb = 116 * kb, e = 24 * kb, v = 24 * kb;
            float total = p + ht + (hx > 0 ? v + hx : 0) + (hc > 0 ? v + hc : 0) + (hn > 0 ? v + hn : 0) + v * 1.6f + hb + p;
            float y = haut + Math.Max(20 * kb, (H - haut - total) / 2);
            Carte(g, new RectangleF(x, y, l, total), Color.White, Marque.GrisClair, 1.5f * kb, 28 * kb);

            y += p;
            float xt = x + p;
            if (hi > 0)
            {
                RectangleF rond = new RectangleF(xt, y, hi, hi);
                using (SolidBrush b = new SolidBrush(Marque.Bleu)) g.FillEllipse(b, rond);
                Dessin.Icone(g, q.Icone, RectangleF.Inflate(rond, -hi * 0.25f, -hi * 0.25f), Color.White);
                xt += hi + 26 * kb;
            }
            Texte(g, q.Titre, ft, Marque.Marine, new RectangleF(xt, y, x + l - p - xt + 6, ht), StringAlignment.Near, StringAlignment.Center);
            y += ht;
            if (hx > 0) { y += v; Texte(g, q.Texte, fx, Marque.Gris, new RectangleF(x + p, y, li + 6, hx), StringAlignment.Near, StringAlignment.Near, true); y += hx; }
            if (hc > 0)
            {
                y += v;
                RectangleF rc = new RectangleF(x + p, y, li, hc);
                Carte(g, rc, Marque.Fond, Marque.GrisClair, 1.5f * kb, 14 * kb);
                Texte(g, cadre, fc, Marque.Marine, RectangleF.Inflate(rc, -24 * kb, -16 * kb), StringAlignment.Near, StringAlignment.Near, true);
                y += hc;
            }
            if (hn > 0) { y += v; Texte(g, q.Note, fn, Marque.Rouge, new RectangleF(x + p, y, li + 6, hn), StringAlignment.Near, StringAlignment.Near, true); y += hn; }
            y += v * 1.6f;
            int n = q.Choix.Count;
            float lb = (li - e * (n - 1)) / Math.Max(1, n);
            float police = 30;
            foreach (Choix c in q.Choix)   // la même taille de lettres sur tous les boutons
            {
                float dispo = lb - 52 * kb - (c.Icone != null ? 74 * kb : 0);
                while (police > 20 && g.MeasureString(c.Titre, Marque.Titre(police * kt, true)).Width > dispo) police -= 1;
            }
            for (int i = 0; i < n; i++)
            {
                Choix c = q.Choix[i];
                Bouton(g, new RectangleF(x + p + i * (lb + e), y, lb, hb), c.Titre, c.SousTitre, c.Icone, c.Allure, delegate { Repondre(c); }, police);
            }
        }
    }
}
