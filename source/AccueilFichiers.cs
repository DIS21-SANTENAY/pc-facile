// Mes papiers et Mes photos : de grandes lignes et de grandes vignettes, un seul clic, le plus récent
// d'abord. La personne ne voit jamais l'Explorateur de Windows. Et l'impression, en une question.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace Dis21.PcFacile
{
    partial class FenetreAccueil
    {
        List<Papier> papiers, photos;       // null : recherche en cours
        int premierPapier, premierePhoto;   // premier élément montré
        int papiersParPage = 5;
        const int PhotosParPage = 8;
        readonly Dictionary<string, Bitmap> vignettes = new Dictionary<string, Bitmap>();   // null : illisible
        int tourVignettes, tourPhoto;       // une demande plus récente annule la précédente
        int photoVue = -1;
        Bitmap photoGrande;
        bool photoIllisible;
        string espaceAvantPapier;           // page web (ou mail) d'où l'on est venu lire un papier, sinon null
        Page origineImage = Page.Photos;    // l'écran d'où l'image a été ouverte
        int tourPhotos;                     // une recherche de photos en retard ne remplace pas ce qui est affiché

        // ------------------------------------------------------------ Mes papiers

        // Le nom du bouton de l'accueil : sur les postes installés avant la version 3, c'est « Mes documents ».
        string NomPapiers
        {
            get
            {
                foreach (Tuile t in reglages.Tuiles) if (t.Visible && (t.Cible ?? "").Trim().ToLowerInvariant() == "dossier:documents") return t.Libelle;
                return "Mes papiers";
            }
        }

        void OuvrirPapiers()
        {
            premierPapier = 0;
            RelirePapiers();
            AllerA(Page.Papiers);
        }

        void RelirePapiers()
        {
            Thread fil = new Thread(delegate ()
            {
                List<Papier> liste = Fichiers.Papiers();
                try { BeginInvoke(new MethodInvoker(delegate { papiers = liste; if (premierPapier >= liste.Count) premierPapier = 0; if (page == Page.Papiers) Invalidate(); })); } catch { }
            });
            fil.IsBackground = true;
            fil.Start();
        }

        void LirePapier(Papier p)
        {
            if (choixPourMail) { Joindre(p.Chemin); return; }
            if (p.EstImage) { origineImage = page; tourPhotos++; photos = new List<Papier>(new Papier[] { p }); MontrerPhoto(0); return; }
            if (p.SeLitIci && internetIntegre)
            {
                espaceAvantPapier = page == Page.Papiers || p.Cours || navigateur == null ? null : navigateur.EspaceActif;
                Internet().LirePapier(p.Chemin);
                if (navigateur == null) return;
                papierLu = p;
                AllerA(Page.Internet);
                return;
            }
            if (Programme.Demo) { Bulle("Mode démonstration : ce papier s'ouvrirait dans son logiciel."); return; }
            string erreur;
            if (Actions.Ouvrir(p.Chemin, out erreur)) Bulle("Votre papier s'ouvre. Pour revenir ici, cliquez sur Accueil, en haut de l'écran.", true);
            else { Journal.Noter("papier non ouvert : " + erreur); Bulle("Ce papier ne s'ouvre pas ici. DIS21 peut arranger cela : " + Marque.Telephone + ".", true); }
        }

        void FermerPapier()
        {
            navigateur.Fermer("papiers");
            bool cours = papierLu.Cours;
            papierLu = null;
            if (espaceAvantPapier != null && navigateur.AUnePage(espaceAvantPapier))
            {
                navigateur.EspaceActif = espaceAvantPapier;
                AllerA(espaceAvantPapier == "courrier" ? Page.Mail : Page.Internet);
            }
            else { navigateur.EspaceActif = EspaceInternet; if (cours) OuvrirTheme(""); else OuvrirPapiers(); }
        }

        // Un téléchargement vient de finir : on le dit en grand, avec les gestes utiles.
        void PapierArrive(string chemin, string site, bool devant)
        {
            Papier p = new Papier();
            p.Chemin = chemin;
            p.Nom = Path.GetFileNameWithoutExtension(chemin).Replace('_', ' ').Trim();
            p.Date = DateTime.Now;
            string ext = p.Extension, de = site.Length > 0 ? " du site " + site : "";
            bool connu = Array.IndexOf(Fichiers.TypesPapiers, ext) >= 0;
            if (page == Page.Papiers) RelirePapiers();
            // Elle est passée à autre chose : un mot suffit, on ne lui prend pas l'écran.
            if (page != Page.Depart && !(page == Page.Internet && devant))
            {
                Bulle(connu ? "Un papier est arrivé" + de + ". Il est dans " + NomPapiers + "." : "Un fichier est arrivé" + de + ", mais PC Facile ne sait pas le montrer.", true);
                return;
            }
            Page retour = page;
            Question q = new Question();
            q.Icone = "documents";
            q.Titre = "Votre papier est arrivé";
            q.Cadre = p.Nom;
            q.Texte = (de.Length > 0 ? "Il vient" + de + ". " : "") + (connu ? "Vous le retrouverez à l'accueil, dans " + NomPapiers + "." : "PC Facile ne sait pas montrer ce genre de papier. DIS21 peut vous aider : " + Marque.Telephone + ".");
            if (connu) q.Ajouter("Le lire", "", "documents", Allure.Plein, delegate { AllerA(retour); LirePapier(p); });
            if (ext == ".pdf" && internetIntegre) q.Ajouter("L'imprimer", "", "imprimante", Allure.Contour, delegate { AllerA(retour); LirePapier(p); ImprimerPage(); });
            q.Ajouter(connu ? "Plus tard" : "D'accord", "", null, Allure.Contour, delegate { AllerA(retour); });
            Demander(q);
        }

        void PagePapiers(Graphics g, int W, int H, float haut)
        {
            float m = 56 * kb, y = haut + 24 * kb, bas = H - 158 * kb;
            y = TitrePage(g, choixPourMail ? "Quel papier voulez-vous joindre ?" : NomPapiers, "Le plus récent est en haut. Cliquez une fois sur un papier pour " + (choixPourMail ? "le joindre à votre mail." : "l'ouvrir."), m, y, W - 2 * m) - 8 * kb;
            if (papiers == null || papiers.Count == 0)
            {
                Texte(g, papiers == null ? "PC Facile cherche vos papiers, un instant." : "Aucun papier pour l'instant. Ceux que vous recevez par Internet se rangeront ici.", Marque.Titre(30 * kt, true), Marque.Marine,
                      new RectangleF(m + 100 * kb, y, W - 2 * m - 200 * kb, bas - y), StringAlignment.Center, StringAlignment.Center, true);
                BoutonRetour(g, W, H);
                return;
            }
            float e = 12 * kb, hl = Math.Max(82 * kb, 78 * kt);
            papiersParPage = Math.Max(3, (int)((bas - y + e) / (hl + e)));
            hl = (bas - y + e) / papiersParPage - e;
            Font fn = Marque.Titre(28 * kt, true), fd = Marque.Texte(23 * kt, false);
            float ld = 380 * kb * Math.Min(1.15f, reglages.Facteur);
            for (int i = 0; i < papiersParPage && premierPapier + i < papiers.Count; i++)
            {
                Papier p = papiers[premierPapier + i];
                RectangleF r = new RectangleF(m, y + i * (hl + e), W - 2 * m, hl);
                bool actif = Active(zones.Count);
                Carte(g, r, actif ? Marque.FondSurvol : Color.White, actif ? Marque.Bleu : Marque.GrisClair, actif ? 4 * kb : 1.5f * kb, 18 * kb);
                Selection(g, r, zones.Count, 18 * kb);
                float d = Math.Min(56 * kb, hl * 0.66f);
                RectangleF rond = new RectangleF(r.X + 22 * kb, r.Y + (hl - d) / 2, d, d);
                using (SolidBrush b = new SolidBrush(actif ? Marque.Marine : Marque.Bleu)) g.FillEllipse(b, rond);
                Dessin.Icone(g, p.EstImage ? "photos" : "actualites", RectangleF.Inflate(rond, -d * 0.25f, -d * 0.25f), Color.White);
                float xn = rond.Right + 22 * kb;
                Texte(g, p.Nom, fn, Marque.Marine, new RectangleF(xn, r.Y, r.Right - ld - 24 * kb - xn, hl), StringAlignment.Near, StringAlignment.Center);
                Texte(g, Majuscule(Fichiers.Quand(p.Date)), fd, Marque.Gris, new RectangleF(r.Right - ld - 10 * kb, r.Y, ld - 14 * kb, hl), StringAlignment.Far, StringAlignment.Center);
                Ajouter(r, delegate { LirePapier(p); });
            }
            Feuilleter(g, W, H, "Plus récents", "Plus anciens", premierPapier > 0, premierPapier + papiersParPage < papiers.Count,
                       delegate { premierPapier = Math.Max(0, premierPapier - papiersParPage); },
                       delegate { premierPapier += papiersParPage; });
        }

        static string Majuscule(string t) { return t.Length == 0 ? t : t.Substring(0, 1).ToUpper(Francais) + t.Substring(1); }

        // En bas : précédents, retour à l'accueil, suivants. Les boutons sans suite restent pâles.
        void Feuilleter(Graphics g, int W, int H, string avant, string apres, bool ilYAvant, bool ilYApres, MethodInvoker reculer, MethodInvoker avancer)
        {
            float m = 56 * kb, e = 24 * kb, l = (W - 2 * m - 2 * e) / 3, y = H - 134 * kb, h = 100 * kb;
            if (!ilYAvant && !ilYApres) { BoutonRetour(g, W, H); return; }
            Bouton(g, new RectangleF(m, y, l, h), avant, "", null, ilYAvant ? Allure.Contour : Allure.Inactif, delegate { reculer(); depuisPage.Reset(); depuisPage.Start(); Invalidate(); });
            BoutonRetour(g, new RectangleF(m + l + e, y, l, h));
            Bouton(g, new RectangleF(m + 2 * (l + e), y, l, h), apres, "", null, ilYApres ? Allure.Contour : Allure.Inactif, delegate { avancer(); depuisPage.Reset(); depuisPage.Start(); Invalidate(); });
        }

        // ------------------------------------------------------------ Mes photos

        void OuvrirPhotos()
        {
            premierePhoto = 0;
            photos = null;
            int tour = ++tourPhotos;
            Thread fil = new Thread(delegate ()
            {
                List<Papier> liste = Fichiers.Photos();
                try { BeginInvoke(new MethodInvoker(delegate { if (tour != tourPhotos) return; photos = liste; if (page == Page.Photos) { ChargerVignettes(); Invalidate(); } })); } catch { }
            });
            fil.IsBackground = true;
            fil.Start();
            AllerA(Page.Photos);
        }

        // Prépare les vignettes de la page affichée, et d'avance celles de la suivante.
        void ChargerVignettes()
        {
            if (photos == null) return;
            int tour = ++tourVignettes;
            // On ne garde en mémoire que les pages voisines.
            HashSet<string> utiles = new HashSet<string>();
            List<Papier> aFaire = new List<Papier>();
            for (int i = Math.Max(0, premierePhoto - PhotosParPage); i < Math.Min(photos.Count, premierePhoto + 2 * PhotosParPage); i++) utiles.Add(photos[i].Chemin);
            foreach (string c in new List<string>(vignettes.Keys)) if (!utiles.Contains(c)) { if (vignettes[c] != null) vignettes[c].Dispose(); vignettes.Remove(c); }
            for (int i = premierePhoto; i < Math.Min(photos.Count, premierePhoto + 2 * PhotosParPage); i++)
                if (!vignettes.ContainsKey(photos[i].Chemin) && !photos[i].EnLigne) aFaire.Add(photos[i]);
            if (aFaire.Count == 0) return;
            int l = (int)(420 * kb), h = (int)(300 * kb);
            Thread fil = new Thread(delegate ()
            {
                foreach (Papier p in aFaire)
                {
                    if (tour != tourVignettes) return;
                    string chemin = p.Chemin;
                    Bitmap image = Fichiers.ChargerImage(chemin, l, h);
                    try
                    {
                        BeginInvoke(new MethodInvoker(delegate
                        {
                            if (vignettes.ContainsKey(chemin)) { if (image != null) image.Dispose(); return; }
                            vignettes[chemin] = image;
                            if (page == Page.Photos) Invalidate();
                        }));
                    }
                    catch { if (image != null) image.Dispose(); return; }
                }
            });
            fil.IsBackground = true;
            fil.SetApartmentState(ApartmentState.STA);
            fil.Start();
        }

        void PagePhotos(Graphics g, int W, int H, float haut)
        {
            float m = 56 * kb, y = haut + 24 * kb, bas = H - 158 * kb;
            y = TitrePage(g, choixPourMail ? "Quelle photo voulez-vous joindre ?" : "Mes photos", "Cliquez sur une photo pour la " + (choixPourMail ? "joindre à votre mail." : "voir en grand."), m, y, W - 2 * m) - 8 * kb;
            if (photos == null || photos.Count == 0)
            {
                Texte(g, photos == null ? "PC Facile cherche vos photos, un instant." : "Il n'y a pas encore de photo ici. DIS21 peut y mettre celles de votre téléphone : " + Marque.Telephone + ".", Marque.Titre(30 * kt, true), Marque.Marine,
                      new RectangleF(m + 100 * kb, y, W - 2 * m - 200 * kb, bas - y), StringAlignment.Center, StringAlignment.Center, true);
                BoutonRetour(g, W, H);
                return;
            }
            float e = 18 * kb, l = (W - 2 * m - 3 * e) / 4, h = (bas - y - e) / 2;
            Font fd = Marque.Texte(20 * kt, false);
            float hd = fd.GetHeight(g) + 6 * kb;
            for (int i = 0; i < PhotosParPage && premierePhoto + i < photos.Count; i++)
            {
                int rang = premierePhoto + i;
                Papier p = photos[rang];
                RectangleF r = new RectangleF(m + (i % 4) * (l + e), y + (i / 4) * (h + e), l, h);
                bool actif = Active(zones.Count);
                Carte(g, r, actif ? Marque.FondSurvol : Color.White, actif ? Marque.Bleu : Marque.GrisClair, actif ? 4 * kb : 1.5f * kb, 18 * kb);
                Selection(g, r, zones.Count, 18 * kb);
                RectangleF place = new RectangleF(r.X + 10 * kb, r.Y + 10 * kb, l - 20 * kb, h - hd - 14 * kb);
                Bitmap image;
                if (vignettes.TryGetValue(p.Chemin, out image) && image != null) DessinerImage(g, image, place);
                else
                {
                    float d = Math.Min(place.Width, place.Height) * 0.4f;
                    Dessin.Icone(g, "photos", new RectangleF(place.X + (place.Width - d) / 2, place.Y + (place.Height - d) / 2, d, d), Marque.GrisClair);
                }
                string date = Fichiers.Quand(p.Date);
                if (date.StartsWith("le ")) date = date.Substring(3);
                Texte(g, Majuscule(date), fd, Marque.Gris, new RectangleF(r.X + 6 * kb, r.Bottom - hd - 2 * kb, l - 12 * kb, hd), StringAlignment.Center, StringAlignment.Center);
                Ajouter(r, delegate { if (choixPourMail) Joindre(p.Chemin); else { origineImage = Page.Photos; MontrerPhoto(rang); } });
            }
            Feuilleter(g, W, H, "Photos plus récentes", "Photos plus anciennes", premierePhoto > 0, premierePhoto + PhotosParPage < photos.Count,
                       delegate { premierePhoto = Math.Max(0, premierePhoto - PhotosParPage); ChargerVignettes(); },
                       delegate { premierePhoto += PhotosParPage; ChargerVignettes(); });
        }

        static void DessinerImage(Graphics g, Image image, RectangleF place)
        {
            float k = Math.Min(place.Width / image.Width, place.Height / image.Height);
            float l = image.Width * k, h = image.Height * k;
            g.DrawImage(image, place.X + (place.Width - l) / 2, place.Y + (place.Height - h) / 2, l, h);
        }

        void MontrerPhoto(int rang)
        {
            LibererPhoto();
            photoVue = rang;
            if (photos.Count > 1) { premierePhoto = rang / PhotosParPage * PhotosParPage; ChargerVignettes(); }
            AllerA(Page.Photo);
            int tour = ++tourPhoto;
            string chemin = photos[rang].Chemin;
            int l = ClientSize.Width, h = ClientSize.Height;
            Thread fil = new Thread(delegate ()
            {
                Bitmap image = Fichiers.ChargerImage(chemin, l, h);
                try
                {
                    BeginInvoke(new MethodInvoker(delegate
                    {
                        if (tour != tourPhoto || photoGrande != null) { if (image != null) image.Dispose(); return; }
                        photoGrande = image;
                        photoIllisible = image == null;
                        Invalidate();
                    }));
                }
                catch { if (image != null) image.Dispose(); }
            });
            fil.IsBackground = true;
            fil.SetApartmentState(ApartmentState.STA);
            fil.Start();
        }

        void LibererPhoto()
        {
            tourPhoto++;
            photoIllisible = false;
            if (photoGrande != null) { photoGrande.Dispose(); photoGrande = null; }
        }

        void PagePhoto(Graphics g, int W, int H, float haut)
        {
            if (photos == null || photoVue < 0 || photoVue >= photos.Count) { BoutonRetour(g, W, H); return; }
            float bande = 132 * kb;
            RectangleF place = new RectangleF(20 * kb, 20 * kb, W - 40 * kb, H - bande - 30 * kb);
            Bitmap image = photoGrande;
            if (image == null && !photoIllisible) vignettes.TryGetValue(photos[photoVue].Chemin, out image);   // la vignette en attendant
            if (image != null) DessinerImage(g, image, place);
            else Texte(g, photoIllisible ? "Cette photo ne s'ouvre pas ici. DIS21 peut arranger cela : " + Marque.Telephone + "." : "La photo arrive, un instant.", Marque.Titre(32 * kt, true), Marque.Marine,
                       place, StringAlignment.Center, StringAlignment.Center, true);
            bool seule = origineImage != Page.Photos;
            float m = 24 * kb, e = 18 * kb, y = H - bande + 14 * kb, h = 100 * kb, l = (W - 2 * m - 3 * e) / 4;
            if (!seule)
            {
                Bouton(g, new RectangleF(m, y, l, h), "Photo précédente", "", null, photoVue > 0 ? Allure.Contour : Allure.Inactif, delegate { MontrerPhoto(photoVue - 1); }, 28);
                Bouton(g, new RectangleF(m + l + e, y, l, h), "Photo suivante", "", null, photoVue + 1 < photos.Count ? Allure.Contour : Allure.Inactif, delegate { MontrerPhoto(photoVue + 1); }, 28);
            }
            Bouton(g, new RectangleF(m + 2 * (l + e), y, l, h), "Imprimer", "", "imprimante", photoGrande != null ? Allure.Contour : Allure.Inactif, ImprimerPhoto, 28);
            Bouton(g, new RectangleF(m + 3 * (l + e), y, l, h), !seule ? "Revenir aux photos" : origineImage == Page.Papiers ? "Revenir aux papiers" : origineImage == Page.Mail ? "Revenir à mon mail" : "Revenir à ma page", "", null, Allure.Plein, delegate
            {
                if (seule) photos = null;
                if (origineImage == Page.Papiers) RelirePapiers();
                AllerA(origineImage);
            }, 28);
        }

        // ------------------------------------------------------------ imprimer

        // Ce qu'on propose d'imprimer : le bouton, sa précision, les pages (vide : toutes ; sinon à partir de la première, voir Navigateur.Imprimer).
        static readonly string[][] UneFeuille = { new string[] { "Oui, imprimer", "", "" } };
        static readonly string[][] Feuilles = { new string[] { "Tout imprimer", "", "" }, new string[] { "Une seule feuille", "La première", "1" } };
        static readonly string[][] FeuillesCours = { new string[] { "Tout le cours", CoursClavier.Pages + " pages", "" }, new string[] { "L'aide-mémoire", "Une seule page", "aide-mémoire" } };

        // Pose la question, vérifie qu'il y a une vraie imprimante. « imprimer » reçoit l'imprimante et les pages choisies.
        void DemanderImpression(string titre, string[][] feuilles, MethodInvoker retour, Action<string, string> imprimer)
        {
            if (Programme.Demo) { PoserImpression(Imprimante.ParDefaut(), titre, feuilles, retour, imprimer); return; }
            // Une imprimante partagée et éteinte peut mettre longtemps à répondre : on n'attend pas sur l'écran.
            Page depuis = page;
            Bulle("Un instant, PC Facile cherche l'imprimante.", true);
            Thread fil = new Thread(delegate ()
            {
                string trouvee = Imprimante.ParDefaut();
                try { BeginInvoke(new MethodInvoker(delegate { if (page == depuis) PoserImpression(trouvee, titre, feuilles, retour, imprimer); })); } catch { }
            });
            fil.IsBackground = true;
            fil.Start();
        }

        void PoserImpression(string imprimante, string titre, string[][] feuilles, MethodInvoker retour, Action<string, string> imprimer)
        {
            Question q = new Question();
            q.Icone = "imprimante";
            if (imprimante == null)
            {
                q.Titre = "Aucune imprimante n'est réglée";
                q.Texte = "DIS21 peut la brancher et la régler avec vous : " + Marque.Telephone + ".";
                q.Ajouter("Me faire rappeler", "", "telephone", Allure.Contour, delegate { AllerA(Page.Rappel); });
                q.Ajouter("D'accord", "", null, Allure.Plein, retour);
                Demander(q);
                return;
            }
            q.Titre = titre;
            q.Texte = "Sur l'imprimante " + Imprimante.NomCourt(imprimante) + ". Vérifiez qu'elle est allumée et qu'elle a du papier.";
            if (feuilles == FeuillesCours) q.Texte += "\n\nTout le cours prend " + CoursClavier.Pages + " feuilles, moitié moins en recto verso. L'aide-mémoire résume l'essentiel sur une seule.";
            foreach (string[] f in feuilles)
            {
                string pages = f[2];
                q.Ajouter(f[0], f[1], null, f == feuilles[0] ? Allure.Plein : Allure.Contour, delegate { retour(); imprimer(imprimante, pages); });
            }
            q.Ajouter("Ne pas imprimer", "", null, Allure.Contour, retour);
            Demander(q);
        }

        void ImprimerPage()
        {
            if (navigateur == null || navigateur.Active == null) return;
            Page retour = page;
            bool aide = LitUnPapier && papierLu.Cours && papierLu.Nom == CoursClavier.AideMemoire, cours = LitUnPapier && papierLu.Cours && !aide;
            DemanderImpression(retour == Page.Mail ? "Imprimer ce mail ?" : aide ? "Imprimer l'aide-mémoire ?" : cours ? "Imprimer le cours ?" : LitUnPapier ? "Imprimer ce papier ?" : "Imprimer cette page ?", aide ? UneFeuille : cours ? FeuillesCours : Feuilles, delegate { AllerA(retour); }, delegate (string imprimante, string pages)
            {
                if (page != retour || navigateur == null || navigateur.Active == null) return;   // la page a disparu entre-temps
                bool seule = pages == "aide-mémoire";
                if (seule) { pages = ""; if (!LireCours(true)) return; }   // un PDF à part : on voit à l'écran ce qui s'imprime
                if (Programme.Demo) { Bulle("Mode démonstration : rien n'est imprimé."); return; }
                Bulle(aide || seule ? "PC Facile envoie l'aide-mémoire à l'imprimante." : cours ? "PC Facile envoie le cours à l'imprimante." : "PC Facile envoie la page à l'imprimante.");
                navigateur.Imprimer(imprimante, pages, FinImpression);
            });
        }

        void ImprimerPhoto()
        {
            string chemin = photos[photoVue].Chemin;
            int rang = photoVue;
            DemanderImpression("Imprimer cette photo ?", UneFeuille, delegate { AllerA(Page.Photo); if (photoGrande == null) MontrerPhoto(rang); }, delegate (string imprimante, string pages)
            {
                if (Programme.Demo) { Bulle("Mode démonstration : rien n'est imprimé."); return; }
                Bulle("PC Facile envoie la photo à l'imprimante.");
                Thread fil = new Thread(delegate ()
                {
                    bool parti = true;
                    try { Imprimante.Photo(chemin); }
                    catch (Exception ex) { parti = false; Journal.Noter("impression d'une photo : " + ex.Message); }
                    try { BeginInvoke(new MethodInvoker(delegate { FinImpression(parti); })); } catch { }
                });
                fil.IsBackground = true;
                fil.SetApartmentState(ApartmentState.STA);
                fil.Start();
            });
        }

        void FinImpression(bool parti)
        {
            if (parti) Bulle("C'est envoyé à l'imprimante.");
            else Bulle("L'imprimante ne répond pas. Vérifiez qu'elle est allumée, puis recommencez.", true);
        }

        // ------------------------------------------------------------ captures

        // Remplit les écrans pour les photographier hors de l'écran (mode démonstration).
        public void PreparerCaptures()
        {
            internetIntegre = true;   // les captures montrent le programme complet, moteur web ou non
            mailsRecus = boite.Relever(false);
            papiers = Fichiers.Papiers();
            photos = Fichiers.Photos();
            foreach (Papier p in photos) vignettes[p.Chemin] = Fichiers.ChargerImage(p.Chemin, 420, 300);
            photoVue = 1;
            photoGrande = Fichiers.ChargerImage(photos[1].Chemin, 1600, 900);
        }

        public void PreparerEtat(string etat)
        {
            question = null; ouvertes = new List<FenetreOuverte>(); etatPanne = ""; etatEnvoi = ""; texteEnvoi = ""; resultatDoute = ""; douteDepuisInternet = false;
            FenetreOuverte lettre = new FenetreOuverte();
            lettre.Titre = "Lettre à la mairie";
            switch (etat)
            {
                case "coupe": case "site": case "certificat": etatPanne = etat; break;
                case "ouvert": ouvertes.Add(lettre); break;
                case "envoye": etatEnvoi = "ok"; texteEnvoi = "06 12 34 56 78"; break;
                case "ferme": resultatDoute = "C'est fait. La page est fermée et ne reviendra pas."; break;
                default: PreparerEtatCourrier(etat); PreparerEtatLecon(etat); break;
                case "message": MessageDuSite("verif-compte.com", "ALERTE ! Votre ordinateur est bloqué. Appelez immédiatement le support au 01 00 00 00 00.", false, delegate { }); break;
                case "quitter": QuitterLaPage("impots.gouv.fr", delegate { }); break;
                case "imprimer": DemanderImpression("Imprimer cette page ?", Feuilles, delegate { }, delegate { }); break;
                case "papier":
                    page = Page.Internet;
                    PapierArrive(Path.Combine(Fichiers.Telechargements, "Attestation d'assurance habitation.pdf"), "assurance-exemple.fr", true);
                    break;
            }
        }
    }
}
