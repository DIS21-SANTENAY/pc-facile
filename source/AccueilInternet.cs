// Internet dans PC Facile : Mes pages (la page de départ), la barre du haut, les pannes expliquées
// et les messages des sites. Le navigateur lui-même est dans Navigateur.cs.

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
        const string EspaceInternet = "internet";

        bool? internetForce;   // captures, ou moteur tombé en panne
        // Attend le moteur s'il se prépare encore : à ne pas appeler en dessinant l'accueil.
        bool internetIntegre { get { return internetForce ?? Moteur.Pret; } set { internetForce = value; } }
        Navigateur navigateur;
        readonly Dictionary<string, DateTime> ouvertDepuis = new Dictionary<string, DateTime>();   // espace : dernière ouverture
        Papier papierLu;
        bool enlever;                       // Mes pages : les cartes servent à enlever
        string etatPanne = "";              // "verification", "coupe", "site", "certificat"
        DateTime prochainEssai, dernierMoteur;
        bool essaiEnCours, attenteLongue;
        string espaceARevoir = EspaceInternet;          // la page quittée pour venir dans Mes pages
        string espaceARouvrir, adresseARouvrir;         // page perdue pendant qu'elle était ailleurs (moteur arrêté)

        bool LitUnPapier { get { return navigateur != null && navigateur.EspaceActif == "papiers" && papierLu != null; } }

        float HauteurBarre { get { return page == Page.Mail ? HauteurMail : (LitUnPapier && page == Page.Internet ? 104 : 168) * kb; } }

        // ------------------------------------------------------------ ouvrir

        Navigateur Internet()
        {
            if (navigateur != null) return navigateur;
            Navigateur n = new Navigateur(this, reglages);
            n.Message += delegate (string texte, bool important) { if (page == Page.Internet) Bulle(texte, important); };
            n.Change += delegate
            {
                if (page != Page.Internet) return;
                SuivreRecherche();
                Invalidate();
                if (n == navigateur && n.Active != null && n.Active.EnPanne != null) MontrerPanne(n.Active.EnPanne);
            };
            n.Echec += InternetEnPanne;
            n.Panne += MontrerPanne;
            n.MoteurArrete += delegate (string espace, string adresse) { if (n == navigateur) RelancerMoteur(espace, adresse); };
            n.MessageDuSite += MessageDuSite;
            n.QuitterPage += QuitterLaPage;
            n.Insistance += delegate { douteDepuisInternet = true; depuisDoute = true; AllerA(Page.Doute); };
            n.PapierArrive += PapierArrive;
            n.LienDuPapier += delegate (string a)
            {
                if (espaceAvantPapier != "courrier" || !LitUnPapier) { AllerSur(EspaceInternet, a, false); return; }
                Question q = new Question();
                q.Icone = "doute";
                q.Titre = "Ouvrir le site " + Navigateur.NomPrincipal(a) + " ?";
                q.Texte = "Ce lien vient d'un papier reçu par mail. Ce nom de site vous dit quelque chose ?";
                q.Note = NoteLien;
                q.Ajouter("Ne pas ouvrir", "", null, Allure.Plein, delegate { AllerA(Page.Internet); });
                q.Ajouter("Ouvrir ce site", "", "internet", Allure.Contour, delegate { AllerSur(EspaceInternet, a, false); });
                Demander(q);
            };
            n.LienDuMail += LienDuMail;
            n.PapierPerdu += delegate { Bulle("Le papier n'est pas arrivé en entier. Vous pouvez recommencer sans risque.", true); };
            return navigateur = n;
        }

        // Montre ou cache les pages web selon l'écran affiché.
        void AfficherInternet()
        {
            if (navigateur == null) return;
            int haut = (int)Math.Ceiling(HauteurBarre);
            using (Graphics g = CreateGraphics()) navigateur.Echelle = Math.Max(1f, kb * 96 / g.DpiX);
            navigateur.Afficher(page == Page.Internet || page == Page.Mail, new Rectangle(0, haut, ClientSize.Width, Math.Max(0, ClientSize.Height - haut)));
        }

        // Bouton Internet de l'accueil : la page en cours si elle existe, sinon Mes pages.
        void OuvrirInternet()
        {
            if (!internetIntegre)
            {
                LancerProgramme("https://www.google.fr", "Internet arrive, patientez un instant.");
                return;
            }
            espaceARevoir = EspaceInternet;
            if (navigateur != null && navigateur.AUnePage(EspaceInternet)) Reprendre(EspaceInternet);
            else AllerA(Page.Depart);
        }

        // La page où l'on revient depuis Mes pages : celle qu'elle vient de quitter, sinon celle d'Internet.
        string PageARevoir()
        {
            if (navigateur == null) return null;
            if (navigateur.AUnePage(espaceARevoir)) return espaceARevoir;
            return navigateur.AUnePage(EspaceInternet) ? EspaceInternet : null;
        }

        // Bouton vers un site (la météo, un webmail...) : chacun garde sa page.
        void OuvrirSite(Tuile t, string adresse)
        {
            string espace = adresse.ToLowerInvariant();
            DateTime ouvert;
            bool fraiche = ouvertDepuis.TryGetValue(espace, out ouvert) && (DateTime.Now - ouvert).TotalMinutes < 60;
            bool perissable = t.Icone == "meteo" || t.Icone == "actualites";   // une météo de ce matin ne sert plus
            if (navigateur != null && navigateur.AUnePage(espace) && (fraiche || !perissable)) { Reprendre(espace); return; }
            AllerSur(espace, adresse, true);
        }

        void Reprendre(string espace)
        {
            navigateur.EspaceActif = espace;
            papierLu = null;
            AllerA(Page.Internet);
            if (page == Page.Internet) Bulle("Vous revoilà sur votre page.");
        }

        void AllerSur(string espace, string adresse, bool remplacer)
        {
            papierLu = null;
            ouvertDepuis[espace] = DateTime.Now;
            Internet().Ouvrir(espace, adresse, remplacer);
            if (navigateur != null) AllerA(Page.Internet);   // sinon le moteur a refusé tout de suite, et c'est déjà dit
        }

        public void OuvrirAuDemarrage(string adresse)
        {
            if (internetIntegre) AllerSur(EspaceInternet, adresse, false);
        }

        void Chercher()
        {
            string texte = champRecherche.Text.Trim();
            if (texte.Length == 0)
            {
                Bulle("Écrivez d'abord ce que vous cherchez.");
                Saisir(champRecherche);
                return;
            }
            // Une recherche en remplace une autre, mais jamais une page de site : elle se pose par-dessus.
            bool surRecherche = page == Page.Internet && navigateur != null && navigateur.Recherche != null;
            string espace = page == Page.Internet && navigateur != null ? navigateur.EspaceActif : EspaceInternet;
            AllerSur(espace, Navigateur.AdresseDe(texte), surRecherche);
            champRecherche.Text = texte;
            if (navigateur != null) navigateur.DonnerLaMain();
        }

        // Garde les mots cherchés dans la case tant qu'on est sur les résultats.
        void SuivreRecherche()
        {
            if (navigateur == null || champRecherche.Focused || navigateur.Active == null || navigateur.Active.EnChargement) return;
            string mots = navigateur.Recherche ?? "";
            if (champRecherche.Text != mots) champRecherche.Text = mots;
        }

        void PagePrecedente()
        {
            if (LitUnPapier) { FermerPapier(); return; }
            string espace = navigateur == null ? "" : navigateur.EspaceActif;
            if (navigateur != null && navigateur.Revenir()) return;
            // Plus rien derrière : Mes pages, ou l'accueil si la page venait d'un bouton de l'accueil.
            AllerA(espace == EspaceInternet ? Page.Depart : Page.Accueil);
        }

        // Le moteur d'Edge n'a pas démarré : on revient au navigateur habituel, pour de bon.
        void InternetEnPanne(string espace, string adresse)
        {
            internetIntegre = false;
            Navigateur ancien = navigateur;
            navigateur = null;
            papierLu = null;
            if (ancien != null) ancien.ToutFermer();
            AllerA(Page.Accueil);
            string erreur;
            Uri u;
            if (espace != "courrier" && Uri.TryCreate(adresse ?? "", UriKind.Absolute, out u) && !Programme.Demo && Actions.Ouvrir(u.IsFile ? u.LocalPath : adresse, out erreur))
                Bulle("La page arrive dans une autre fenêtre, patientez un instant.");
            else Bulle("Internet ne s'ouvre pas. Appelez DIS21 au " + Marque.Telephone + ".", true);
        }

        // Le moteur s'est arrêté en route : on repart de zéro et on rouvre la page, une fois par minute au plus.
        void RelancerMoteur(string espace, string adresse)
        {
            bool devant = page == Page.Internet;
            Navigateur ancien = navigateur;
            navigateur = null;
            ancien.ToutFermer();
            if (!devant)
            {
                bool web = espace != "papiers" && espace != "courrier" && PagesGardees.EstAdresse(adresse);
                espaceARouvrir = web ? espace : null;
                adresseARouvrir = web ? adresse : null;
                if (page == Page.Mail) AllerA(Page.Courrier);
                Invalidate();
                return;
            }
            bool recent = (DateTime.Now - dernierMoteur).TotalSeconds < 60;
            dernierMoteur = DateTime.Now;
            if (recent || !PagesGardees.EstAdresse(adresse))
            {
                AllerA(Page.Accueil);
                if (recent) Bulle("Internet a un souci. Éteignez l'ordinateur puis rallumez-le. Si cela continue, appelez le " + Marque.Telephone + ".", true);
                return;
            }
            AllerSur(espace, adresse, true);
            Bulle("La page s'était arrêtée, la revoici.");
        }

        // ------------------------------------------------------------ pannes

        void MontrerPanne(string nature)
        {
            if (page != Page.Internet) return;
            etatPanne = nature == "certificat" ? "certificat" : "verification";
            AllerA(Page.Panne);
            if (etatPanne == "verification") VerifierConnexion();
        }

        // Est-ce Internet qui est coupé, ou seulement ce site ? On demande à dis21.fr, en arrière-plan.
        void VerifierConnexion()
        {
            if (essaiEnCours) return;
            essaiEnCours = true;
            Thread fil = new Thread(delegate ()
            {
                bool la = Connexion.EstLa();
                try { BeginInvoke(new MethodInvoker(delegate { FinVerification(la); })); } catch { }
            });
            fil.IsBackground = true;
            fil.Start();
        }

        void FinVerification(bool la)
        {
            essaiEnCours = false;
            prochainEssai = DateTime.Now.AddSeconds(15);
            if (page != Page.Panne || etatPanne == "certificat") return;
            bool etaitCoupe = etatPanne == "coupe";
            if (la && etaitCoupe) { Reessayer(); Bulle("Internet est revenu."); return; }
            etatPanne = la ? "site" : "coupe";
            Invalidate();
        }

        void Reessayer()
        {
            if (navigateur == null || navigateur.Active == null) { AllerA(Page.Depart); return; }
            navigateur.Reessayer();
            AllerA(Page.Internet);
        }

        void TicInternet(DateTime maintenant)
        {
            if (page == Page.Panne && etatPanne == "coupe" && maintenant > prochainEssai) VerifierConnexion();
            if (page == Page.Internet && navigateur != null && navigateur.Active != null)
            {
                bool longue = navigateur.Active.EnChargement && (maintenant - navigateur.Active.Debut).TotalSeconds > 10;
                if (longue != attenteLongue) { attenteLongue = longue; Invalidate(); }
            }
        }

        void PagePanne(Graphics g, int W, int H, float haut)
        {
            float m = 56 * kb, y = haut + 30 * kb;
            bool coupe = etatPanne == "coupe";
            if (!coupe)
            {
                string titre = "Un instant, PC Facile regarde ce qui se passe...", texte = "";
                if (etatPanne == "site") { titre = "Ce site ne s'ouvre pas"; texte = "Votre Internet marche. Le site est peut-être en panne, ou son nom est mal écrit."; }
                if (etatPanne == "certificat") { titre = "PC Facile n'ouvre pas ce site"; texte = "Il n'a pas pu prouver qu'il est bien celui qu'il dit être. Ne vous inquiétez pas, rien n'est arrivé à votre ordinateur."; }
                Font ft = Ajuster(g, titre, Marque.Titre(46 * kt, true), W - 2 * m, true), fs = Marque.Texte(28 * kt, false);
                float yt = haut + (H - haut) * 0.24f;
                Texte(g, titre, ft, Marque.Marine, new RectangleF(m, yt, W - 2 * m, ft.GetHeight(g)), StringAlignment.Center, StringAlignment.Near);
                Texte(g, texte, fs, Marque.Gris, new RectangleF(m + 120 * kb, yt + ft.GetHeight(g) + 16 * kb, W - 2 * m - 240 * kb, fs.GetHeight(g) * 3.2f), StringAlignment.Center, StringAlignment.Near, true);
                if (etatPanne == "verification") { BoutonRetour(g, W, H); return; }
                float lb = 480 * kb, yb = yt + ft.GetHeight(g) + fs.GetHeight(g) * 3.2f + 50 * kb;
                if (etatPanne == "site")
                {
                    Bouton(g, new RectangleF((W - 2 * lb - 30 * kb) / 2, yb, lb, 112 * kb), "Essayer de nouveau", "", "internet", Allure.Plein, Reessayer);
                    Bouton(g, new RectangleF((W + 30 * kb) / 2, yb, lb, 112 * kb), "Chercher autre chose", "", null, Allure.Contour, AbandonnerPage);
                }
                else Bouton(g, new RectangleF((W - lb) / 2, yb, lb, 112 * kb), "Chercher autre chose", "", "internet", Allure.Plein, AbandonnerPage);
                BoutonRetour(g, W, H);
                return;
            }

            y = TitrePage(g, "Internet est coupé", "Vous n'avez rien cassé. Voici quoi faire, dans l'ordre.", m, y, W - 2 * m);
            string[] etapes = {
                "Regardez votre box, l'appareil qui apporte Internet chez vous. Est-elle allumée ?",
                "Débranchez sa prise électrique, comptez jusqu'à dix, puis rebranchez-la.",
                "Attendez cinq minutes. PC Facile vérifie tout seul et vous préviendra ici." };
            float bas = H - 158 * kb, ecart = 16 * kb;
            Font fe = Marque.Texte(27 * kt, true), fa = Marque.Texte(23 * kt, false);
            float ha = fa.GetHeight(g) * 2.2f;
            float he = Math.Min(104 * kb, (bas - y - ha - 3 * ecart) / 3);
            for (int i = 0; i < 3; i++)
            {
                RectangleF r = new RectangleF(m, y, W - 2 * m, he);
                Carte(g, r, Color.White, Marque.GrisClair, 1.5f * kb, 20 * kb);
                float d = 56 * kb;
                RectangleF rond = new RectangleF(r.X + 24 * kb, r.Y + (he - d) / 2, d, d);
                using (SolidBrush b = new SolidBrush(Marque.Bleu)) g.FillEllipse(b, rond);
                Texte(g, (i + 1).ToString(), Marque.Titre(30 * kb, true), Color.White, rond, StringAlignment.Center, StringAlignment.Center);
                Texte(g, etapes[i], fe, Marque.Marine, new RectangleF(rond.Right + 24 * kb, r.Y, r.Right - rond.Right - 40 * kb, he), StringAlignment.Near, StringAlignment.Center, true);
                y += he + ecart;
            }
            Texte(g, "Toujours rien ? Appelez DIS21 au " + Marque.Telephone + ". Si le téléphone fixe est muet aussi, c'est normal, il passe par la box : prenez un portable.", fa, Marque.Gris,
                  new RectangleF(m, y, W - 2 * m, ha), StringAlignment.Near, StringAlignment.Near, true);
            float l2 = (W - 2 * m - 26 * kb) / 2;
            Bouton(g, new RectangleF(m, H - 134 * kb, l2, 100 * kb), "Essayer de nouveau", "", "internet", Allure.Plein, Reessayer);
            Bouton(g, new RectangleF(m + l2 + 26 * kb, H - 134 * kb, l2, 100 * kb), "Revenir à l'accueil", "", "maison", Allure.Contour, delegate { AllerA(Page.Accueil); });
        }

        // Quitte une page qui ne s'ouvre pas : celle du dessous si elle existe, sinon Mes pages.
        void AbandonnerPage()
        {
            if (navigateur == null || navigateur.Active == null) { AllerA(Page.Depart); return; }
            if (navigateur.Revenir() && navigateur.Active.EnPanne == null) { AllerA(Page.Internet); return; }
            navigateur.Fermer(navigateur.EspaceActif);
            AllerA(Page.Depart);
        }

        // ------------------------------------------------------------ messages des sites

        void MessageDuSite(string site, string texte, bool ouiOuNon, Action<bool> repondre)
        {
            Question q = new Question();
            q.Titre = site.Length > 0 ? "Le site " + site + " vous dit :" : "Cette page vous dit :";
            q.Cadre = texte.Trim().Length > 0 ? texte.Trim() : "(aucun texte)";
            q.Note = "Ce message vient du site, pas de votre ordinateur. S'il vous fait peur ou vous demande d'appeler un numéro, c'est une arnaque.";
            q.Abandon = delegate { repondre(false); };
            if (ouiOuNon)
            {
                q.Ajouter("Oui", "", null, Allure.Contour, delegate { repondre(true); AllerA(Page.Internet); });
                q.Ajouter("Non", "", null, Allure.Contour, delegate { repondre(false); AllerA(Page.Internet); });
            }
            else q.Ajouter("J'ai lu", "", "coche", Allure.Contour, delegate { repondre(false); AllerA(Page.Internet); });
            q.Ajouter("Ce message m'inquiète", "", "doute", Allure.Plein, delegate { repondre(false); douteDepuisInternet = true; depuisDoute = true; AllerA(Page.Doute); });
            Demander(q);
        }

        void QuitterLaPage(string site, Action<bool> repondre)
        {
            Question q = new Question();
            q.Titre = site.Length > 0 ? "Vous étiez en train d'écrire sur " + site : "Vous étiez en train d'écrire sur cette page";
            q.Texte = "Si vous quittez cette page, ce que vous avez écrit sera perdu.";
            q.Abandon = delegate { repondre(false); };
            q.Ajouter("Reprendre ma page", "", "internet", Allure.Plein, delegate { repondre(false); AllerA(Page.Internet); });
            q.Ajouter("Quitter cette page", "", null, Allure.Contour, delegate { repondre(true); AllerA(Page.Internet); });
            Demander(q);
        }

        // ------------------------------------------------------------ Mes pages

        void GarderPage()
        {
            string adresse = navigateur.Adresse;
            if (!PagesGardees.EstAdresse(adresse)) return;
            if (navigateur.Recherche != null) { Bulle("Ouvrez d'abord la page qui vous plaît, puis cliquez sur Garder cette page."); return; }
            bool entree;
            PageGardee p = PagesGardees.Preparer(navigateur.Titre, adresse, navigateur.Site, out entree);
            if (p == null) return;
            if (PagesGardees.Trouver(p.Adresse) != null) { Bulle("Ce site est déjà dans Mes pages."); return; }
            if (PagesGardees.Liste.Count >= PagesGardees.Maximum)
            {
                bool aElle = PagesGardees.Liste.Exists(delegate (PageGardee x) { return !x.Technicien; });
                Bulle(aElle ? "Vous avez déjà huit pages. Enlevez-en une dans Mes pages pour garder celle-ci."
                            : "Il n'y a plus de place dans Mes pages. DIS21 peut en faire : " + Marque.Telephone + ".");
                return;
            }
            PagesGardees.Liste.Add(p);
            Bulle(!PagesGardees.Enregistrer() ? "Cette page n'a pas pu être gardée. Appelez DIS21 au " + Marque.Telephone + "."
                : entree ? "L'entrée de ce site est gardée dans Mes pages." : "C'est gardé. Vous la retrouverez dans Mes pages.");
        }

        void OuvrirCarte(PageGardee p)
        {
            if (!enlever) { AllerSur(EspaceInternet, p.Adresse, false); return; }
            Question q = new Question();
            q.Titre = "Enlever « " + p.Titre + " » ?";
            q.Texte = "La carte disparaît d'ici. Le site, lui, existe toujours.";
            q.Abandon = delegate { enlever = false; };
            q.Ajouter("Oui, l'enlever", "", "croix", Allure.Plein, delegate { PagesGardees.Liste.Remove(p); PagesGardees.Enregistrer(); enlever = false; AllerA(Page.Depart); Bulle("C'est enlevé."); });
            q.Ajouter("Non, la garder", "", null, Allure.Contour, delegate { enlever = false; AllerA(Page.Depart); });
            Demander(q);
        }

        void PageDepart(Graphics g, int W, int H, float haut)
        {
            List<PageGardee> pages = PagesGardees.Liste;
            float m = 56 * kb, y = haut + 26 * kb;
            y = TitrePage(g, enlever ? "Quelle page voulez-vous enlever ?" : "Que cherchez-vous ?",
                          enlever ? "Cliquez sur la page à enlever." : "Écrivez-le en haut, par exemple : recette blanquette de veau.", m, y, W - 2 * m);
            float bas = H - 30 * kb;
            bool aElle = pages.Exists(delegate (PageGardee p) { return !p.Technicien; });
            float hb = 68 * kb;
            if (aElle || enlever)
            {
                float l = 380 * kb;
                Bouton(g, new RectangleF(W - m - l, H - 26 * kb - hb, l, hb), enlever ? "Finalement, tout garder" : "Enlever une page", "", null, Allure.Discret, delegate { enlever = !enlever; Invalidate(); }, 24);
            }
            bas -= hb + 16 * kb;
            Font fs = Marque.Titre(30 * kt, true);
            if (!enlever)
            {
                Texte(g, "Mes pages", fs, Marque.Marine, new RectangleF(m, y, W - 2 * m, fs.GetHeight(g)), StringAlignment.Near, StringAlignment.Near);
                y += fs.GetHeight(g) + 14 * kb;
            }
            List<PageGardee> visibles = enlever ? pages.FindAll(delegate (PageGardee p) { return !p.Technicien; }) : pages;
            Font fa = Marque.Texte(23 * kt, false);
            if (!aElle && !enlever)
                Texte(g, "Quand une page vous plaît, cliquez sur Garder cette page. Vous la retrouverez ici.", fa, Marque.Gris, new RectangleF(m, H - 26 * kb - hb, W - 2 * m, hb), StringAlignment.Near, StringAlignment.Center, true);
            const int colonnes = 4;
            int lignes = Math.Max(1, (visibles.Count + colonnes - 1) / colonnes);
            float e = 22 * kb, lc = (W - 2 * m - e * (colonnes - 1)) / colonnes, hc = Math.Min(216 * kb, (bas - y - e * (lignes - 1)) / lignes);
            for (int i = 0; i < visibles.Count; i++)
                DessinerCarte(g, new RectangleF(m + (i % colonnes) * (lc + e), y + (i / colonnes) * (hc + e), lc, hc), visibles[i]);
        }

        void DessinerCarte(Graphics g, RectangleF r, PageGardee p)
        {
            bool actif = Active(zones.Count);
            Carte(g, r, actif ? Marque.FondSurvol : Color.White, actif ? Marque.Bleu : Marque.GrisClair, actif ? 4 * kb : 1.5f * kb, 22 * kb);
            Selection(g, r, zones.Count, 22 * kb);
            float d = Math.Min(64 * kb, r.Height * 0.36f), pad = 20 * kb;
            RectangleF rond = new RectangleF(r.X + pad, r.Y + pad, d, d);
            using (SolidBrush b = new SolidBrush(enlever ? Marque.Rouge : (actif ? Marque.Marine : Marque.Bleu))) g.FillEllipse(b, rond);
            if (enlever) Dessin.Icone(g, "croix", RectangleF.Inflate(rond, -d * 0.24f, -d * 0.24f), Color.White);
            else Texte(g, Initiale(p.Titre), Marque.Titre(d * 0.5f, true), Color.White, rond, StringAlignment.Center, StringAlignment.Center);
            Font ft = Marque.Titre(26 * kt, true);
            float yt = rond.Bottom + 10 * kb;
            Texte(g, p.Titre, ft, Marque.Marine, new RectangleF(r.X + pad - 4 * kb, yt, r.Width - 2 * pad + 8 * kb, r.Bottom - yt - 10 * kb), StringAlignment.Near, StringAlignment.Near, true);
            Texte(g, Navigateur.NomPrincipal(p.Adresse), Marque.Texte(19 * kt, false), Marque.Gris, new RectangleF(rond.Right + 12 * kb, rond.Y, r.Right - rond.Right - 20 * kb, d), StringAlignment.Near, StringAlignment.Center);
            Ajouter(r, delegate { OuvrirCarte(p); });
        }

        // Première lettre du mot qui compte : « Les impôts » donne « I ».
        static string Initiale(string titre)
        {
            string t = System.Text.RegularExpressions.Regex.Replace(titre, @"^(les|le|la|l'|ma|mon|mes|un|une)\s*(?=\w{3})", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return t.Length > 0 ? t.Substring(0, 1).ToUpper(Francais) : "";
        }

        // ------------------------------------------------------------ barre et page

        // Première ligne : Accueil, Page précédente, la recherche, J'ai un doute.
        // Seconde ligne (page web) : le nom du site ou un message, puis Garder cette page, Mes pages,
        // Plus gros, Plus petit, Imprimer. En lecture d'un papier, une seule ligne.
        float BarreInternet(Graphics g, int W, bool capture)
        {
            float h1 = 104 * kb;
            float m = 16 * kb, e = 12 * kb, y = 16 * kb, hb = h1 - 32 * kb, x = m;
            g.FillRectangle(Brushes.White, 0, 0, W, h1);
            Bouton(g, new RectangleF(x, y, 200 * kb, hb), "Accueil", "", "maison", Allure.Plein, delegate { AllerA(Page.Accueil); }, 28);
            x += 200 * kb + e;

            if (page == Page.Internet && LitUnPapier)
            {
                Bouton(g, new RectangleF(x, y, 350 * kb, hb), papierLu.Cours ? "Revenir aux leçons" : espaceAvantPapier != null ? "Revenir à ma page" : "Revenir à mes papiers", "", null, Allure.Contour, FermerPapier, 28);
                x += 350 * kb + 2 * e;
                float xb = W - m;
                xb -= 200 * kb;
                Bouton(g, new RectangleF(xb, y, 200 * kb, hb), "Imprimer", "", "imprimante", Allure.Contour, ImprimerPage, 26);
                xb -= e + 212 * kb;
                Bouton(g, new RectangleF(xb, y, 212 * kb, hb), "Plus petit", "", "reduire", Allure.Discret, delegate { Grossir(-20); }, 24);
                xb -= e + 206 * kb;
                Bouton(g, new RectangleF(xb, y, 206 * kb, hb), "Plus gros", "", "agrandir", Allure.Discret, delegate { Grossir(20); }, 24);
                string lu = bulle.Length > 0 ? bulle : "Vous lisez : " + papierLu.Nom;
                Texte(g, lu, Marque.Texte(24 * kt, true), Marque.Marine, new RectangleF(x, 0, xb - x - e, h1), StringAlignment.Near, StringAlignment.Center, true);
                using (Pen p = new Pen(Marque.GrisClair, Math.Max(1f, kb))) g.DrawLine(p, 0, h1, W, h1);
                return h1;
            }

            bool depart = page == Page.Depart;
            string aRevoir = PageARevoir();
            float lp = 280 * kb;
            if (depart) Bouton(g, new RectangleF(x, y, lp, hb), "Revenir à ma page", "", null, aRevoir != null ? Allure.Contour : Allure.Inactif, delegate { Reprendre(aRevoir); }, 28);
            else Bouton(g, new RectangleF(x, y, lp, hb), "Page précédente", "", null, Allure.Contour, PagePrecedente, 28);
            x += lp + e;

            float ld = 260 * kb, xd = W - m - ld, lc = 190 * kb;
            Bouton(g, new RectangleF(xd, y, ld, hb), "J'ai un doute", "", "doute", Allure.Contour, delegate { douteDepuisInternet = !depart; depuisDoute = true; AllerA(Page.Doute); }, 28);
            cadreRecherche = new RectangleF(x, y, Math.Max(80 * kb, xd - e - lc - e - x), hb);
            Champ(g, cadreRecherche, champRecherche.Focused || depart);
            if (capture) Texte(g, depart ? "Écrivez ici ce que vous cherchez" : "", Marque.Texte(26 * kt, false), Marque.Gris, RectangleF.Inflate(cadreRecherche, -16 * kb, 0), StringAlignment.Near, StringAlignment.Center);
            Bouton(g, new RectangleF(cadreRecherche.Right + e, y, lc, hb), "Chercher", "", null, Allure.Plein, Chercher, 28);
            using (Pen p = new Pen(Marque.GrisClair, Math.Max(1f, kb))) g.DrawLine(p, 0, h1, W, h1);
            if (depart) return h1;

            // Seconde ligne.
            float h2 = 64 * kb;
            Vue v = navigateur != null ? navigateur.Active : null;
            bool charge = v != null && v.EnChargement;
            bool message = bulle.Length > 0;
            using (SolidBrush b = new SolidBrush(message ? Marque.Marine : Marque.FondSurvol)) g.FillRectangle(b, 0, h1, W, h2);
            float hp = h2 - 14 * kb, yp = h1 + 7 * kb, xp = W - m;
            string[] noms = { "Imprimer", "Plus petit", "Plus gros" };
            string[] icones = { "imprimante", "reduire", "agrandir" };
            MethodInvoker[] gestes = { ImprimerPage, delegate { Grossir(-10); }, delegate { Grossir(10); } };
            for (int i = 0; i < 3; i++)
            {
                float lb = 184 * kb;
                xp -= lb;
                Bouton(g, new RectangleF(xp, yp, lb, hp), noms[i], "", icones[i], Allure.Discret, gestes[i], 22);
                xp -= e;
            }
            // Un petit mot qui tient à gauche laisse tous les boutons en place.
            float reste = xp - (170 + 250) * kb - 2 * e - m - 8 * kb;
            bool court = message && !bulleImportante && g.MeasureString(bulle, Marque.Texte(20 * kt, true)).Width <= reste;
            if (!message || court)
            {
                string site = capture ? "meteofrance.com" : (navigateur != null ? navigateur.Site : "");
                bool gardee = !capture && navigateur != null && PagesGardees.Trouver(navigateur.Adresse) != null;
                xp -= 170 * kb;
                Bouton(g, new RectangleF(xp, yp, 170 * kb, hp), "Mes pages", "", null, Allure.Discret, delegate { espaceARevoir = navigateur == null ? EspaceInternet : navigateur.EspaceActif; AllerA(Page.Depart); }, 22);
                xp -= e + 250 * kb;
                Bouton(g, new RectangleF(xp, yp, 250 * kb, hp), gardee ? "Page gardée" : "Garder cette page", "", null, gardee || site.Length == 0 ? Allure.Inactif : Allure.Discret, GarderPage, 22);
                xp -= e;
                bool connu = site.Length > 0 && (capture || (v != null && v.Contenu));   // le nom reste juste pendant que la page suivante arrive
                string texte = court ? bulle : connu ? "Vous êtes sur : " + site + (charge ? (attenteLongue ? ", c'est un peu long..." : ", un instant...") : "")
                             : charge ? (attenteLongue ? "C'est un peu long. Cela vient du site, pas de vous." : "La page arrive...") : "";
                RectangleF place = new RectangleF(m + 8 * kb, h1, Math.Max(0, xp - m - 8 * kb), h2);
                Texte(g, texte, Ajuster(g, texte, Marque.Texte(23 * kt, true), place.Width, false), court ? Color.White : Marque.Marine, place, StringAlignment.Near, StringAlignment.Center);
            }
            else
            {
                RectangleF place = new RectangleF(m + 8 * kb, h1, Math.Max(0, xp - m - 8 * kb), h2);
                Texte(g, bulle, Ajuster(g, bulle, Marque.Texte(23 * kt, true), place.Width, false), Color.White, place, StringAlignment.Near, StringAlignment.Center);
            }
            return h1 + h2;
        }

        void Grossir(int ecart)
        {
            if (navigateur == null) return;
            bool bouge = navigateur.Zoomer(ecart);
            Bulle(ecart > 0 ? (bouge ? "C'est écrit plus gros." : "C'est déjà au plus gros.") : (bouge ? "C'est écrit plus petit." : "C'est déjà au plus petit."));
        }

        // Sous la barre : la vue web, ou « patientez » tant que rien n'est arrivé.
        void PageInternet(Graphics g, int W, int H, float haut, bool capture)
        {
            g.FillRectangle(Brushes.White, 0, haut, W, H - haut);
            if (!capture && navigateur != null && navigateur.Active != null && navigateur.Active.Contenu) return;
            string texte = capture ? "La page du site s'affiche ici, en grand, sans publicités." : (LitUnPapier ? (papierLu.Cours ? "Le cours s'ouvre, patientez un instant." : "Votre papier s'ouvre, patientez un instant.") : "Internet s'ouvre, patientez un instant.");
            Texte(g, texte, Marque.Titre(34 * kt, true), capture ? Marque.GrisClair : Marque.Marine, new RectangleF(0, haut, W, (H - haut) * 0.8f), StringAlignment.Center, StringAlignment.Center);
        }
    }
}
