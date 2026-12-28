// Les papiers et les photos de la personne, sans l'Explorateur de Windows.
//   Papiers : Téléchargements, Documents et Bureau réunis, le plus récent en haut.
//   Photos  : Images et Téléchargements, sous-dossiers compris, les plus récentes d'abord.
// On ne fait que lire : rien n'est déplacé, renommé ni effacé. Les fichiers OneDrive restés en ligne
// sont listés sans être ouverts, pour ne pas lancer de téléchargement.
// En démonstration, tout vient d'un dossier d'exemples fabriqué dans %TEMP%\PcFacile-demo.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Wic = System.Windows.Media.Imaging;

namespace Dis21.PcFacile
{
    class Papier
    {
        public string Chemin;
        public string Nom;       // sans l'extension
        public DateTime Date;
        public bool EnLigne;     // fichier OneDrive pas encore présent sur l'ordinateur
        public bool Cours;       // le cours de DIS21, ouvert depuis Apprendre
        public string Extension { get { return Path.GetExtension(Chemin).ToLowerInvariant(); } }
        public bool EstImage { get { return Array.IndexOf(Fichiers.TypesPhotos, Extension) >= 0; } }
        public bool SeLitIci { get { return Extension == ".pdf" || Extension == ".txt" || EstImage; } }
    }

    static class Fichiers
    {
        public static readonly string[] TypesPhotos = { ".jpg", ".jpeg", ".png", ".heic", ".heif", ".webp", ".bmp", ".gif", ".tif", ".tiff" };
        public static readonly string[] TypesPapiers = { ".pdf", ".doc", ".docx", ".odt", ".rtf", ".txt", ".xls", ".xlsx", ".ods", ".jpg", ".jpeg", ".png", ".heic", ".heif", ".webp", ".bmp", ".gif", ".tif", ".tiff" };
        static readonly CultureInfo Francais = new CultureInfo("fr-FR");
        const int Maximum = 20000;   // garde-fou : au-delà, on s'arrête de chercher

        [DllImport("shell32.dll")]
        static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid dossier, uint options, IntPtr jeton, out IntPtr chemin);

        // Le vrai dossier Téléchargements, même s'il a été déplacé.
        public static string Telechargements
        {
            get
            {
                if (Programme.Demo) return Path.Combine(Exemples.Dossier, "Telechargements");
                IntPtr p = IntPtr.Zero;
                try
                {
                    if (SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0, IntPtr.Zero, out p) == 0) return Marshal.PtrToStringUni(p);
                }
                catch { }
                finally { if (p != IntPtr.Zero) Marshal.FreeCoTaskMem(p); }
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            }
        }

        public static List<Papier> Papiers()
        {
            List<Papier> liste = new List<Papier>();
            if (Programme.Demo) Parcourir(Exemples.Dossier, "Images", 3, TypesPapiers, 0, liste);
            else
            {
                Parcourir(Telechargements, null, 1, TypesPapiers, 0, liste);
                Parcourir(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), null, 3, TypesPapiers, 0, liste);
                Parcourir(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), null, 1, TypesPapiers, 0, liste);
            }
            // Le plus récent : arrivé ou modifié en dernier.
            Ranger(liste);
            return liste;
        }

        public static List<Papier> Photos()
        {
            List<Papier> liste = new List<Papier>();
            if (Programme.Demo) Parcourir(Path.Combine(Exemples.Dossier, "Images"), null, 3, TypesPhotos, 0, liste);
            else
            {
                Parcourir(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), null, 8, TypesPhotos, 15000, liste);
                Parcourir(Telechargements, null, 1, TypesPhotos, 60000, liste);   // plus gros : écarte les logos et les icônes
            }
            // La date de prise de vue suit en général la date de modification, que la copie conserve.
            foreach (Papier p in liste) try { p.Date = File.GetLastWriteTime(p.Chemin); } catch { }
            Ranger(liste);
            return liste;
        }

        static void Ranger(List<Papier> liste)
        {
            // Le même fichier peut être vu deux fois (Bureau placé dans Documents, par exemple).
            HashSet<string> vus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            liste.RemoveAll(delegate (Papier p) { return !vus.Add(p.Chemin); });
            liste.Sort(delegate (Papier a, Papier b)
            {
                int c = b.Date.CompareTo(a.Date);
                return c != 0 ? c : string.Compare(a.Nom, b.Nom, StringComparison.CurrentCultureIgnoreCase);
            });
        }

        static void Parcourir(string dossier, string sauf, int profondeur, string[] types, long tailleMinimale, List<Papier> liste)
        {
            if (string.IsNullOrEmpty(dossier) || liste.Count >= Maximum) return;
            DirectoryInfo d;
            FileInfo[] fichiers;
            try { d = new DirectoryInfo(dossier); if (!d.Exists) return; fichiers = d.GetFiles(); }
            catch { return; }
            foreach (FileInfo f in fichiers)
            {
                try
                {
                    if (Array.IndexOf(types, f.Extension.ToLowerInvariant()) < 0) continue;
                    if ((f.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue;
                    if (f.Name.StartsWith("~") || f.Name.StartsWith(".") || f.Length < tailleMinimale) continue;
                    Papier p = new Papier();
                    p.Chemin = f.FullName;
                    p.Nom = Path.GetFileNameWithoutExtension(f.Name).Replace('_', ' ').Trim();
                    p.Date = f.CreationTime > f.LastWriteTime ? f.CreationTime : f.LastWriteTime;
                    p.EnLigne = ((int)f.Attributes & 0x441000) != 0;   // hors ligne, ou à rapatrier de OneDrive à l'ouverture
                    liste.Add(p);
                    if (liste.Count >= Maximum) return;
                }
                catch { }
            }
            if (profondeur <= 1) return;
            DirectoryInfo[] sous;
            try { sous = d.GetDirectories(); } catch { return; }
            foreach (DirectoryInfo s in sous)
            {
                try
                {
                    if ((s.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0 || s.Name.StartsWith(".") || s.Name == sauf) continue;
                    Parcourir(s.FullName, sauf, profondeur - 1, types, tailleMinimale, liste);
                }
                catch { }
            }
        }

        // « aujourd'hui à 14:20 », « hier », « le 12 décembre », « le 3 mars 2025 ».
        public static string Quand(DateTime date)
        {
            DateTime jour = DateTime.Today;
            if (date.Date == jour) return "aujourd'hui à " + date.ToString("HH:mm");
            if (date.Date == jour.AddDays(-1)) return "hier";
            string premier = date.Day == 1 ? "1er" : date.Day.ToString();
            return "le " + premier + " " + date.ToString(date.Year == jour.Year ? "MMMM" : "MMMM yyyy", Francais);
        }

        // ------------------------------------------------------------------ images

        // Charge une image réduite pour tenir dans « largeur x hauteur », dans le bon sens. null si illisible.
        // Le composant d'image de Windows sait lire les photos d'iPhone (HEIC) quand l'extension est installée.
        public static Bitmap ChargerImage(string chemin, int largeur, int hauteur)
        {
            try { return ParWindows(chemin, largeur, hauteur); }
            catch { }
            try { return ParGdi(chemin, largeur, hauteur); }
            catch { return null; }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static Bitmap ParWindows(string chemin, int largeur, int hauteur)
        {
            using (FileStream flux = new FileStream(chemin, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                Wic.BitmapDecoder lecteur = Wic.BitmapDecoder.Create(flux, Wic.BitmapCreateOptions.DelayCreation | Wic.BitmapCreateOptions.IgnoreColorProfile, Wic.BitmapCacheOption.None);
                Wic.BitmapFrame cadre = lecteur.Frames[0];
                int l = cadre.PixelWidth, h = cadre.PixelHeight, sens = 1;
                string type = Path.GetExtension(chemin).ToLowerInvariant();
                if (type != ".heic" && type != ".heif")   // Windows remet déjà ces photos dans le bon sens
                    try
                    {
                        Wic.BitmapMetadata infos = cadre.Metadata as Wic.BitmapMetadata;
                        object o = infos == null ? null : infos.GetQuery("System.Photo.Orientation");
                        if (o is ushort) sens = (ushort)o;
                    }
                    catch { }
                bool couchee = sens >= 5;
                double k = Math.Min(1.0, Math.Min(largeur / (double)(couchee ? h : l), hauteur / (double)(couchee ? l : h)));
                flux.Position = 0;
                Wic.BitmapImage image = new Wic.BitmapImage();
                image.BeginInit();
                image.CacheOption = Wic.BitmapCacheOption.OnLoad;
                image.CreateOptions = Wic.BitmapCreateOptions.IgnoreColorProfile;
                image.DecodePixelWidth = Math.Max(1, (int)Math.Round(l * k));
                image.StreamSource = flux;
                image.EndInit();
                image.Freeze();
                using (MemoryStream copie = new MemoryStream())
                {
                    Wic.BitmapEncoder encodeur = type == ".jpg" || type == ".jpeg" || type == ".heic" || type == ".heif"
                        ? (Wic.BitmapEncoder)new Wic.BmpBitmapEncoder() : new Wic.PngBitmapEncoder();
                    encodeur.Frames.Add(Wic.BitmapFrame.Create(image));
                    encodeur.Save(copie);
                    copie.Position = 0;
                    using (Image brute = Image.FromStream(copie)) return Copier(brute, brute.Width, brute.Height, sens);
                }
            }
        }

        static Bitmap ParGdi(string chemin, int largeur, int hauteur)
        {
            using (FileStream flux = new FileStream(chemin, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (Image image = Image.FromStream(flux, false, false))
            {
                int sens = 1;
                try { if (Array.IndexOf(image.PropertyIdList, 0x112) >= 0) sens = image.GetPropertyItem(0x112).Value[0]; } catch { }
                bool couchee = sens >= 5;
                double k = Math.Min(1.0, Math.Min(largeur / (double)(couchee ? image.Height : image.Width), hauteur / (double)(couchee ? image.Width : image.Height)));
                return Copier(image, Math.Max(1, (int)(image.Width * k)), Math.Max(1, (int)(image.Height * k)), sens);
            }
        }

        static Bitmap Copier(Image source, int l, int h, int sens)
        {
            Bitmap copie = new Bitmap(l, h, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(copie))
            {
                g.Clear(Color.White);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(source, new Rectangle(0, 0, l, h));
            }
            RotateFlipType[] tours = { RotateFlipType.RotateNoneFlipNone, RotateFlipType.RotateNoneFlipNone, RotateFlipType.RotateNoneFlipX, RotateFlipType.Rotate180FlipNone,
                                       RotateFlipType.Rotate180FlipX, RotateFlipType.Rotate90FlipX, RotateFlipType.Rotate90FlipNone, RotateFlipType.Rotate270FlipX, RotateFlipType.Rotate270FlipNone };
            if (sens >= 2 && sens <= 8) copie.RotateFlip(tours[sens]);
            return copie;
        }
    }

    // Papiers et photos inventés pour la démonstration et les captures : aucun fichier du poste n'est montré.
    static class Exemples
    {
        public static string Dossier { get { return Path.Combine(Journal.DossierDemo, "exemples"); } }

        public static void Preparer()
        {
            try
            {
                if (Directory.Exists(Dossier)) Directory.Delete(Dossier, true);
                string t = Directory.CreateDirectory(Path.Combine(Dossier, "Telechargements")).FullName;
                string d = Directory.CreateDirectory(Path.Combine(Dossier, "Documents")).FullName;
                string i = Directory.CreateDirectory(Path.Combine(Dossier, "Images")).FullName;
                DateTime jour = DateTime.Today;
                Pdf(Path.Combine(t, "Attestation d'assurance habitation.pdf"), "Attestation d'assurance habitation", jour.AddMinutes(1));
                Pdf(Path.Combine(t, "Facture d'électricité.pdf"), "Facture d'électricité", jour.AddDays(-1).AddHours(10));
                Autre(Path.Combine(d, "Lettre à la mairie.docx"), jour.AddDays(-4));
                Pdf(Path.Combine(d, "Recette de la blanquette.pdf"), "Recette de la blanquette de veau", jour.AddDays(-9));
                Autre(Path.Combine(d, "Liste pour Noël.txt"), jour.AddDays(-12));
                Pdf(Path.Combine(d, "Garantie du lave-linge.pdf"), "Garantie du lave-linge", jour.AddDays(-40));
                Pdf(Path.Combine(d, "Contrat de la mutuelle.pdf"), "Contrat de la mutuelle", jour.AddDays(-75));
                Pdf(Path.Combine(d, "Avis de taxe foncière.pdf"), "Avis de taxe foncière", jour.AddDays(-430));
                for (int n = 0; n < 11; n++) Photo(Path.Combine(i, "Photo " + (n + 1) + ".jpg"), n, jour.AddDays(-3 - n * 9).AddHours(15));
            }
            catch (Exception ex) { Journal.Noter("exemples : " + ex.Message); }
        }

        static void Dater(string chemin, DateTime date)
        {
            File.SetCreationTime(chemin, date);
            File.SetLastWriteTime(chemin, date);
        }

        static void Autre(string chemin, DateTime date)
        {
            File.WriteAllText(chemin, "Exemple de PC Facile.\r\n\r\nUn livre pour Paul\r\nUne écharpe pour Lucie\r\nDes chocolats pour les voisins\r\n", new UTF8Encoding(true));
            Dater(chemin, date);
        }

        // Un vrai PDF d'une page, écrit à la main : assez pour essayer la lecture et l'impression.
        static void Pdf(string chemin, string titre, DateTime date)
        {
            Encoding latin = Encoding.GetEncoding(1252);
            Func<string, string> proteger = delegate (string s) { return s.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)"); };
            string contenu = "BT /F1 26 Tf 60 760 Td (" + proteger(titre) + ") Tj ET\n"
                           + "BT /F1 14 Tf 60 715 Td (Exemple fabriqué par PC Facile pour la démonstration.) Tj ET\n"
                           + "BT /F1 14 Tf 60 690 Td (Ce papier n'a aucune valeur.) Tj ET\n";
            string[] objets = {
                "<< /Type /Catalog /Pages 2 0 R >>",
                "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
                "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
                "<< /Length " + latin.GetByteCount(contenu) + " >>\nstream\n" + contenu + "endstream",
                "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>" };
            StringBuilder pdf = new StringBuilder("%PDF-1.4\n");
            List<int> places = new List<int>();
            for (int n = 0; n < objets.Length; n++)
            {
                places.Add(latin.GetByteCount(pdf.ToString()));
                pdf.Append(n + 1).Append(" 0 obj\n").Append(objets[n]).Append("\nendobj\n");
            }
            int table = latin.GetByteCount(pdf.ToString());
            pdf.Append("xref\n0 6\n0000000000 65535 f \n");
            foreach (int p in places) pdf.Append(p.ToString("0000000000")).Append(" 00000 n \n");
            pdf.Append("trailer\n<< /Size 6 /Root 1 0 R >>\nstartxref\n").Append(table).Append("\n%%EOF\n");
            File.WriteAllBytes(chemin, latin.GetBytes(pdf.ToString()));
            Dater(chemin, date);
        }

        // Petits paysages dessinés, dans les tons bleus, verts et roses.
        static void Photo(string chemin, int n, DateTime date)
        {
            Color[] ciels = { Color.FromArgb(150, 200, 235), Color.FromArgb(235, 200, 215), Color.FromArgb(120, 160, 215), Color.FromArgb(200, 225, 240) };
            Color[] monts = { Color.FromArgb(90, 140, 120), Color.FromArgb(70, 105, 150), Color.FromArgb(110, 95, 145), Color.FromArgb(60, 120, 110) };
            bool debout = n % 4 == 2;
            int l = debout ? 900 : 1200, h = debout ? 1200 : 900;
            using (Bitmap b = new Bitmap(l, h, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (LinearGradientBrush ciel = new LinearGradientBrush(new Rectangle(0, 0, l, h), ciels[n % 4], Color.White, 90f)) g.FillRectangle(ciel, 0, 0, l, h);
                    using (SolidBrush blanc = new SolidBrush(Color.FromArgb(230, Color.White))) g.FillEllipse(blanc, l * (0.15f + 0.06f * (n % 9)), h * 0.12f, h * 0.14f, h * 0.14f);
                    for (int c = 0; c < 3; c++)
                    {
                        Color m = monts[(n + c) % 4];
                        float y = h * (0.45f + 0.15f * c), a = h * (0.16f - 0.03f * c);
                        List<PointF> points = new List<PointF>();
                        points.Add(new PointF(0, h));
                        for (int x = 0; x <= 20; x++) points.Add(new PointF(l * x / 20f, y - a * (float)Math.Sin(x * 0.55 + n * 1.3 + c * 2)));
                        points.Add(new PointF(l, h));
                        using (SolidBrush pinceau = new SolidBrush(Color.FromArgb(255, m.R * (6 - c) / 6, m.G * (6 - c) / 6, m.B * (6 - c) / 6))) g.FillPolygon(pinceau, points.ToArray());
                    }
                }
                b.Save(chemin, ImageFormat.Jpeg);
            }
            Dater(chemin, date);
        }
    }
}
