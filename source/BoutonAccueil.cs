// Petit bouton « Accueil » qui reste visible en haut de l'écran quand une autre fenêtre
// (Internet, les mails...) passe devant PC Facile. Un clic ramène l'écran d'accueil.
// Il ne prend jamais la main au clavier et n'apparaît ni dans la barre des tâches ni dans Alt+Tab.

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Dis21.PcFacile
{
    class BoutonAccueil : Form
    {
        readonly FenetreAccueil accueil;
        bool survol;
        float k = 1;

        public BoutonAccueil(FenetreAccueil accueil)
        {
            this.accueil = accueil;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Marque.Bleu;
            Cursor = Cursors.Hand;
            Text = "Accueil";
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            using (Graphics g = CreateGraphics()) k = g.DpiX / 96f;
            Placer();
        }

        void Placer()
        {
            Size = new Size((int)(214 * k), (int)(54 * k));
            Rectangle zone = Screen.PrimaryScreen.WorkingArea;
            // À droite du milieu : le milieu de la barre de titre porte la recherche d'Outlook et de Word, la
            // gauche les onglets des navigateurs, l'extrême droite les boutons de la fenêtre.
            Location = new Point(zone.X + (int)(zone.Width * 0.70f) - Width / 2, zone.Y);
            // Coins arrondis en bas seulement : le bouton « pend » du haut de l'écran.
            using (GraphicsPath forme = new GraphicsPath())
            {
                float r = 16 * k;
                forme.AddLine(0, 0, Width, 0);
                forme.AddLine(Width, 0, Width, Height - r);
                forme.AddArc(Width - 2 * r, Height - 2 * r, 2 * r, 2 * r, 0, 90);
                forme.AddArc(0, Height - 2 * r, 2 * r, 2 * r, 90, 90);
                forme.CloseFigure();
                Region = new Region(forme);
            }
        }

        public void Montrer()
        {
            if (IsDisposed) return;
            Placer();
            if (!Visible) Show();
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000 | 0x00000080 | 0x00000008;   // sans activation, fenêtre outil, toujours devant
                return cp;
            }
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); survol = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); survol = false; Invalidate(); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button == MouseButtons.Left) accueil.Montrer();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush fond = new SolidBrush(survol ? Marque.Marine : Marque.Bleu)) g.FillRectangle(fond, ClientRectangle);
            float ti = 26 * k;
            Font f = Marque.Titre(21 * k, true);
            SizeF t = g.MeasureString("Accueil", f);
            float total = ti + 12 * k + t.Width;
            float x = (Width - total) / 2;
            Dessin.Icone(g, "maison", new RectangleF(x, (Height - ti) / 2, ti, ti), Color.White);
            using (SolidBrush b = new SolidBrush(Color.White)) g.DrawString("Accueil", f, b, x + ti + 12 * k, (Height - t.Height) / 2);
        }
    }
}
