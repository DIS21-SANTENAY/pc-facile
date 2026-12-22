// Charte et coordonnées de DIS21 pour PC Facile. Tout ce qui est propre à la société se change ici.
// Les tailles de police sont en pixels : l'écran d'accueil calcule lui-même sa mise à l'échelle.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Dis21
{
    public static class Marque
    {
        public const string Societe = "DIS21";
        public const string Devise = "L'expert informatique proche de vous";
        public const string Telephone = "03 80 26 70 21";
        public const string Urgences = "07 56 88 08 08";
        public const string Courriel = "technicien@dis21.fr";
        public const string Site = "www.dis21.fr";

        // Bouton « Être rappelé » : même relais que l'outil Assistance DIS21, avec une clé propre à PC Facile.
        // KLARIO crée une demande dans Support et secrétariat ; la page de dis21.fr (courriel) sert de secours.
        public const string RelaisAide = "https://klario.dis21.fr/assistance_ingest.php";
        public const string RelaisAideSecours = "https://www.dis21.fr/assistance/demande.php";

        // La clé n'est pas dans le code (le dépôt est public) : compiler.ps1 range dans le programme le
        // fichier cle-aide.txt, exclu de Git. Sans lui, le bouton « Être rappelé » renvoie vers le téléphone.
        static string cleAide;
        public static string CleAide
        {
            get
            {
                if (cleAide == null)
                {
                    byte[] octets = Ressource("cle-aide.txt");
                    cleAide = octets == null ? "" : new System.Text.UTF8Encoding(false).GetString(octets).Trim().TrimStart('\uFEFF');
                }
                return cleAide;
            }
        }

        public static readonly Color Bleu = Color.FromArgb(0x32, 0x71, 0xb7);
        public static readonly Color Marine = Color.FromArgb(0x18, 0x36, 0x5e);
        public static readonly Color Ciel = Color.FromArgb(0x90, 0xcd, 0xf4);
        public static readonly Color Vert = Color.FromArgb(0x1e, 0x7b, 0x4b);
        public static readonly Color Rouge = Color.FromArgb(0xb4, 0x23, 0x2a);
        public static readonly Color Gris = Color.FromArgb(0x4f, 0x5b, 0x6b);
        public static readonly Color GrisClair = Color.FromArgb(0xc9, 0xd3, 0xe0);
        public static readonly Color Fond = Color.FromArgb(0xf3, 0xf7, 0xfc);
        public static readonly Color FondSurvol = Color.FromArgb(0xe3, 0xef, 0xfb);

        static PrivateFontCollection polices;
        static FontFamily familleTitre, familleTitreGras;
        static bool policesChargees;
        static readonly Dictionary<string, Font> cachePolices = new Dictionary<string, Font>();
        static Image logoRectangle;

        public static byte[] Ressource(string nom)
        {
            using (Stream flux = Assembly.GetExecutingAssembly().GetManifestResourceStream(nom))
            {
                if (flux == null) return null;
                byte[] octets = new byte[flux.Length];
                int lus = 0;
                while (lus < octets.Length)
                {
                    int n = flux.Read(octets, lus, octets.Length - lus);
                    if (n <= 0) break;
                    lus += n;
                }
                return octets;
            }
        }

        public static Image LogoRectangle
        {
            get
            {
                if (logoRectangle == null)
                {
                    byte[] octets = Ressource("logo-rectangle.png");
                    if (octets != null) try { logoRectangle = Image.FromStream(new MemoryStream(octets)); } catch { }
                }
                return logoRectangle;
            }
        }

        public static Icon Icone()
        {
            try { return Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location); } catch { return null; }
        }

        // Montserrat est intégrée au programme : elle n'existe pas sur un Windows neuf.
        static void ChargerPolices()
        {
            if (policesChargees) return;
            policesChargees = true;
            try
            {
                polices = new PrivateFontCollection();
                foreach (string nom in new string[] { "Montserrat-Regular.ttf", "Montserrat-SemiBold.ttf" })
                {
                    byte[] octets = Ressource(nom);
                    if (octets == null) continue;
                    IntPtr memoire = Marshal.AllocCoTaskMem(octets.Length);   // doit rester allouée tant que la police sert
                    Marshal.Copy(octets, 0, memoire, octets.Length);
                    polices.AddMemoryFont(memoire, octets.Length);
                }
                foreach (FontFamily famille in polices.Families)
                {
                    if (famille.Name.IndexOf("Semi", StringComparison.OrdinalIgnoreCase) >= 0) familleTitreGras = famille;
                    else familleTitre = famille;
                }
            }
            catch { }
        }

        // Police des titres (Montserrat), taille en pixels. À utiliser avec Graphics.DrawString.
        public static Font Titre(float pixels, bool gras)
        {
            pixels = Arrondir(pixels);
            string cle = "t" + pixels + gras;
            Font police;
            if (cachePolices.TryGetValue(cle, out police)) return police;
            ChargerPolices();
            try
            {
                FontFamily famille = gras ? (familleTitreGras ?? familleTitre) : (familleTitre ?? familleTitreGras);
                if (famille != null)
                {
                    FontStyle style = FontStyle.Regular;
                    if (gras && familleTitreGras == null && famille.IsStyleAvailable(FontStyle.Bold)) style = FontStyle.Bold;
                    if (!famille.IsStyleAvailable(style)) style = FontStyle.Bold;
                    police = new Font(famille, pixels, style, GraphicsUnit.Pixel);
                }
            }
            catch { police = null; }
            if (police == null) police = new Font(gras ? "Segoe UI Semibold" : "Segoe UI", pixels, GraphicsUnit.Pixel);
            cachePolices[cle] = police;
            return police;
        }

        // Police du texte courant (Segoe UI, présente sur tous les Windows), taille en pixels.
        public static Font Texte(float pixels, bool gras)
        {
            pixels = Arrondir(pixels);
            string cle = "x" + pixels + gras;
            Font police;
            if (cachePolices.TryGetValue(cle, out police)) return police;
            police = new Font(gras ? "Segoe UI Semibold" : "Segoe UI", pixels, GraphicsUnit.Pixel);
            cachePolices[cle] = police;
            return police;
        }

        // Windows coupe « double-cliquer » avant son trait d'union : ces lignes sont donc coupées ici, aux espaces.
        public static string Lier(Graphics g, string texte, Font f, float largeur)
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(texte ?? "", @"\p{L}-\p{L}")) return texte;
            System.Text.StringBuilder tout = new System.Text.StringBuilder();
            foreach (string paragraphe in texte.Replace("\r\n", "\n").Split('\n'))
            {
                if (tout.Length > 0) tout.Append('\n');
                string ligne = "";
                foreach (string mot in paragraphe.Split(' '))
                {
                    string essai = ligne.Length == 0 ? mot : ligne + " " + mot;
                    if (ligne.Length > 0 && g.MeasureString(essai, f).Width > largeur) { tout.Append(ligne).Append('\n'); ligne = mot; }
                    else ligne = essai;
                }
                tout.Append(ligne);
            }
            return tout.ToString();
        }

        // Demi-pixel près : évite de créer une police pour chaque taille calculée.
        static float Arrondir(float pixels)
        {
            return Math.Max(6f, (float)Math.Round(pixels * 2) / 2f);
        }

        public static GraphicsPath Arrondi(RectangleF r, float rayon)
        {
            GraphicsPath forme = new GraphicsPath();
            float d = Math.Min(rayon * 2, Math.Min(r.Width, r.Height));
            if (d <= 0.5f) { forme.AddRectangle(r); return forme; }
            forme.AddArc(r.X, r.Y, d, d, 180, 90);
            forme.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            forme.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            forme.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            forme.CloseFigure();
            return forme;
        }
    }
}
