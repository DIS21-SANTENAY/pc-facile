// Mes mails et Mon carnet, dans les mêmes grands écrans que le reste.
//   Lire      la liste, puis le mail en grand, ses papiers joints à un clic
//   Écrire    À qui, Sujet, le texte ; un prénom du carnet suffit ; photos et papiers à joindre
//   Carnet    les personnes, leur adresse et leur téléphone
// Un mail commencé est gardé tout seul (brouillon.txt) : elle peut partir et revenir sans rien perdre.
// Un lien reçu par mail n'est jamais ouvert sans demander : c'est par là qu'arrivent les arnaques.
// Le dialogue avec la messagerie est dans Courrier.cs.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using MimeKit;

namespace Dis21.PcFacile
{
    partial class FenetreAccueil
    {
        CompteMail compteMail;
        Boite boite;
        Facteur facteur;
        List<Mail> mailsRecus, mailsEnvoyes;   // null : pas encore relevés
        bool vueEnvoyes, releveEnCours;
        int premierMail, mailsParPage = 5;
        DateTime prochaineReleve = DateTime.Now.AddSeconds(3);
        string souciMail = "";

        Mail mailResume;                       // le mail ouvert : sa ligne dans la liste, puis son contenu
        MailOuvert mailLu;
        string souciLecture = "";

        TextBox champA, champObjet, champTexte, champNom, champCourriel, champNumero;
        RectangleF cadreA, cadreObjet, cadreTexte, cadreNom, cadreCourriel, cadreNumero;
        readonly List<string> pieces = new List<string>();
        MimeMessage reponseA, suiviDe;
        int papiersSuivis, papiersRetenus;    // comptés une seule fois : relire le mail pendant l'envoi l'abîmerait
        string etatMail = "", texteMail = "";   // "", "envoi", "ok", "erreur"
        MailboxAddress aAjouter;                // après l'envoi : destinataire absent du carnet
        bool choixPourMail;                     // Mes photos, Mes papiers et Mon carnet servent à choisir pour le mail
        bool brouillonModifie;
        DateTime prochainBrouillon;

        Personne personne;                      // fiche ouverte
        int premierePersonne, personnesParPage = 5;
        Page retourCarnet = Page.Accueil, retourFiche = Page.Carnet;
        string souciFiche = "";

        bool CourrierIci { get { return boite != null && internetIntegre; } }

        int MailsNonLus
        {
            get { return mailsRecus == null ? 0 : mailsRecus.FindAll(delegate (Mail m) { return !m.Lu; }).Count; }
        }

        bool BrouillonEnCours
        {
            get { return etatMail != "ok" && champA != null && (champA.Text.Trim().Length > 0 || champObjet.Text.Trim().Length > 0 || champTexte.Text.Trim().Length > 0 || pieces.Count > 0); }
        }

        // Appelé au démarrage, et après les réglages du technicien.
        void PreparerCourrier()
        {
            if (champA == null)
            {
                champA = NouveauChamp(false, 400);
                champObjet = NouveauChamp(false, 200);
                champTexte = NouveauChamp(true, 100000);
                champNom = NouveauChamp(false, 80);
                champCourriel = NouveauChamp(false, 120);
                champNumero = NouveauChamp(false, 30);
                foreach (TextBox c in new TextBox[] { champA, champObjet, champTexte })
                    c.TextChanged += delegate { brouillonModifie = true; if (etatMail == "erreur") { etatMail = ""; texteMail = ""; } Invalidate(); };
                foreach (TextBox c in new TextBox[] { champNom, champCourriel, champNumero })
                    c.TextChanged += delegate { if (souciFiche.Length > 0) { souciFiche = ""; Invalidate(); } };
                champA.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; champObjet.Focus(); } };
                champObjet.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; champTexte.Focus(); } };
                champNom.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; champCourriel.Focus(); } };
                champCourriel.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; champNumero.Focus(); } };
                champNumero.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; GarderFiche(); } };
                foreach (TextBox c in new TextBox[] { champA, champObjet, champNom, champCourriel, champNumero }) { c.GotFocus += delegate { Invalidate(); }; c.LostFocus += delegate { Invalidate(); }; }
                facteur = new Facteur(this);
                ReprendreBrouillon();
                if (!Programme.Demo) return;   // la suite après l'affichage de l'accueil : charger MailKit prend du temps
            }
            ReglerBoite();
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        void ReglerBoite()
        {
            CompteMail neuf = CompteMail.Charger();
            bool pareil = neuf != null && compteMail != null && neuf.Resume == compteMail.Resume;
            if (Programme.Demo) { if (boite == null) boite = CompteMail.Essai != null ? (Boite)new BoiteImap(CompteMail.Essai) : new BoiteDemo(); return; }
            if (CompteMail.Enleve) { CompteMail.Enleve = false; ViderMail(); }
            if (pareil) return;
            Boite ancienne = boite;
            if (ancienne != null) facteur.Demander<bool>(delegate { ancienne.Fermer(); return true; }, delegate { }, delegate { });
            compteMail = neuf;
            boite = neuf == null ? null : new BoiteImap(neuf);
            mailsRecus = mailsEnvoyes = null;
            mailResume = null; mailLu = null;
            souciMail = "";
            prochaineReleve = DateTime.Now.AddSeconds(2);
        }

        TextBox NouveauChamp(bool plusieursLignes, int maximum)
        {
            TextBox c = new TextBox();
            c.BorderStyle = BorderStyle.None;
            c.Visible = false;
            c.Multiline = plusieursLignes;
            if (plusieursLignes) { c.AcceptsReturn = true; c.ScrollBars = ScrollBars.Vertical; }
            c.MaxLength = maximum;
            Controls.Add(c);
            return c;
        }

        void MontrerChampsCourrier()
        {
            if (champA == null) return;
            champA.Visible = champObjet.Visible = champTexte.Visible = page == Page.Ecrire && etatMail != "ok" && etatMail != "envoi";
            champNom.Visible = champCourriel.Visible = champNumero.Visible = page == Page.Fiche;
        }

        // Vrai si la page est à nous : les autres champs n'ont pas à être placés.
        bool PlacerChampsCourrier()
        {
            if (page == Page.Ecrire)
            {
                PlacerChamp(champA, cadreA, 28);
                PlacerChamp(champObjet, cadreObjet, 28);
                PlacerChamp(champTexte, cadreTexte, 27);
                return true;
            }
            if (page == Page.Fiche)
            {
                PlacerChamp(champNom, cadreNom, 30);
                PlacerChamp(champCourriel, cadreCourriel, 30);
                PlacerChamp(champNumero, cadreNumero, 30);
                return true;
            }
            return false;
        }

        void PlacerChamp(TextBox c, RectangleF cadre, float taille)
        {
            Font f = Marque.Texte(taille * kt, false);
            if (!c.Font.Equals(f)) c.Font = f;
            RectangleF r = c.Multiline ? RectangleF.Inflate(cadre, -16 * kb, -10 * kb)
                : new RectangleF(cadre.X + 16 * kb, cadre.Y + (cadre.Height - c.PreferredHeight) / 2, cadre.Width - 32 * kb, c.PreferredHeight);
            Rectangle place = Rectangle.Round(r);
            if (place.Width > 0 && place.Height > 0 && c.Bounds != place) c.Bounds = place;
        }

        void TicCourrier(DateTime maintenant)
        {
            if (page == Page.Ecrire && brouillonModifie && maintenant > prochainBrouillon) GarderBrouillon();
            if (!CourrierIci || releveEnCours || maintenant < prochaineReleve) return;
            Relever(false);
        }

        // ------------------------------------------------------------ la liste

        void OuvrirCourrier()
        {
            premierMail = 0;
            vueEnvoyes = false;
            AllerA(Page.Courrier);
            Relever(false);
        }

        bool envoyesVoulus;   // les mails envoyés ont été demandés pendant une autre relève

        void Relever(bool envoyes)
        {
            if (boite == null) return;
            if (releveEnCours) { envoyesVoulus |= envoyes; return; }
            releveEnCours = true;
            if (envoyes) envoyesVoulus = false;
            prochaineReleve = DateTime.Now.AddMinutes(3);
            Boite b = boite;
            facteur.Demander<List<Mail>>(delegate { return b.Relever(envoyes); }, delegate (List<Mail> liste)
            {
                releveEnCours = false;
                if (b != boite) return;
                souciMail = "";
                if (envoyes) mailsEnvoyes = liste; else mailsRecus = liste;
                if (vueEnvoyes == envoyes && premierMail >= liste.Count) premierMail = 0;
                if (page == Page.Courrier || page == Page.Accueil) Invalidate();
                if (vueEnvoyes && (mailsEnvoyes == null || envoyesVoulus)) Relever(true);
            }, delegate (Exception ex)
            {
                releveEnCours = false;
                if (b != boite) return;
                souciMail = Boite.Expliquer(ex);
                // Un mot de passe refusé dix fois de suite ferait bloquer le compte par le fournisseur.
                if (ex is MailKit.Security.AuthenticationException) prochaineReleve = DateTime.Now.AddMinutes(60);
                // Juste après l'allumage, le Wi-Fi n'est pas toujours connecté : on réessaie vite.
                else if (Programme.AuDemarrage && depuisOuverture.Elapsed.TotalMinutes < 3) prochaineReleve = DateTime.Now.AddSeconds(15);
                if (page == Page.Courrier) Invalidate();
            });
        }

        void PageCourrier(Graphics g, int W, int H, float haut)
        {
            float m = 56 * kb, y = haut + 24 * kb, bas = H - 158 * kb, hb = 84 * kb, e = 16 * kb;
            float x = W - m;
            x -= 270 * kb;
            Bouton(g, new RectangleF(x, y, 270 * kb, hb), vueEnvoyes ? "Mails reçus" : "Mails envoyés", "", null, Allure.Discret, delegate
            {
                vueEnvoyes = !vueEnvoyes;
                premierMail = 0;
                souciMail = "";
                Relever(vueEnvoyes);
                AllerA(Page.Courrier);
            }, 26);
            x -= e + 270 * kb;
            Bouton(g, new RectangleF(x, y, 270 * kb, hb), "Mon carnet", "", "carnet", Allure.Contour, delegate { OuvrirCarnet(Page.Courrier); }, 26);
            x -= e + 340 * kb;
            Bouton(g, new RectangleF(x, y, 340 * kb, hb), BrouillonEnCours ? "Finir mon mail" : "Écrire un mail", "", "crayon", Allure.Plein, delegate { Ecrire(); }, 28);
            y = TitrePage(g, vueEnvoyes ? "Mails envoyés" : "Mes mails", "Cliquez sur un mail pour le lire.", m, y, x - m - e) - 8 * kb;
            y = Math.Max(y, haut + 24 * kb + hb + 16 * kb);

            List<Mail> liste = vueEnvoyes ? mailsEnvoyes : mailsRecus;
            if (souciMail.Length > 0)
            {
                if (liste == null || liste.Count == 0)
                {
                    Texte(g, souciMail, Marque.Titre(30 * kt, true), Marque.Marine, new RectangleF(m + 100 * kb, y, W - 2 * m - 200 * kb, bas - y - 130 * kb), StringAlignment.Center, StringAlignment.Center, true);
                    Bouton(g, new RectangleF((W - 420 * kb) / 2, bas - 120 * kb, 420 * kb, 96 * kb), releveEnCours ? "Un instant..." : "Essayer de nouveau", "", null, releveEnCours ? Allure.Inactif : Allure.Plein, delegate { Relever(vueEnvoyes); Invalidate(); });
                    BoutonRetour(g, W, H);
                    return;
                }
                Font fe = Marque.Texte(22 * kt, true);
                Texte(g, souciMail, fe, Marque.Rouge, new RectangleF(m, y - 4 * kb, W - 2 * m, fe.GetHeight(g) * 1.2f), StringAlignment.Near, StringAlignment.Near);
                y += fe.GetHeight(g) * 1.3f;
            }
            if (liste == null || liste.Count == 0)
            {
                Texte(g, liste == null ? "PC Facile va chercher vos mails, un instant." : vueEnvoyes ? "Vous n'avez pas encore envoyé de mail." : "Aucun mail pour l'instant.", Marque.Titre(30 * kt, true), Marque.Marine,
                      new RectangleF(m, y, W - 2 * m, bas - y), StringAlignment.Center, StringAlignment.Center, true);
                BoutonRetour(g, W, H);
                return;
            }
            float ec = 12 * kb, hl = Math.Max(82 * kb, 78 * kt);
            mailsParPage = Math.Max(3, (int)((bas - y + ec) / (hl + ec)));
            hl = (bas - y + ec) / mailsParPage - ec;
            if (premierMail >= liste.Count) premierMail = (liste.Count - 1) / mailsParPage * mailsParPage;   // le dernier mail de la page vient d'être jeté
            float ld = 270 * kb * Math.Min(1.15f, reglages.Facteur), ln = 330 * kb;
            for (int i = 0; i < mailsParPage && premierMail + i < liste.Count; i++)
            {
                Mail mail = liste[premierMail + i];
                RectangleF r = new RectangleF(m, y + i * (hl + ec), W - 2 * m, hl);
                bool actif = Active(zones.Count);
                Carte(g, r, actif ? Marque.FondSurvol : Color.White, actif || !mail.Lu ? Marque.Bleu : Marque.GrisClair, (actif ? 4 : mail.Lu ? 1.5f : 3) * kb, 18 * kb);
                Selection(g, r, zones.Count, 18 * kb);
                float d = Math.Min(56 * kb, hl * 0.66f);
                RectangleF rond = new RectangleF(r.X + 22 * kb, r.Y + (hl - d) / 2, d, d);
                using (SolidBrush b = new SolidBrush(mail.Lu ? Marque.GrisClair : Marque.Bleu)) g.FillEllipse(b, rond);
                Dessin.Icone(g, "mail", RectangleF.Inflate(rond, -d * 0.25f, -d * 0.25f), mail.Lu ? Marque.Marine : Color.White);
                float xn = rond.Right + 20 * kb;
                Texte(g, Court(NomDe(mail), 44), Marque.Titre(26 * kt, !mail.Lu), Marque.Marine, new RectangleF(xn, r.Y, ln, hl), StringAlignment.Near, StringAlignment.Center);
                float xo = xn + ln + 14 * kb, xd = r.Right - ld - 16 * kb;
                float tj = mail.Jointes ? 30 * kb : 0;
                Texte(g, mail.Objet, Marque.Texte(25 * kt, !mail.Lu), Marque.Marine, new RectangleF(xo, r.Y, xd - xo - tj - 12 * kb, hl), StringAlignment.Near, StringAlignment.Center);
                if (mail.Jointes) Dessin.Icone(g, "trombone", new RectangleF(xd - tj, r.Y + (hl - tj) / 2, tj, tj), Marque.Gris);
                Texte(g, Majuscule(Fichiers.Quand(mail.Date)), Marque.Texte(21 * kt, false), Marque.Gris, new RectangleF(xd, r.Y, ld, hl), StringAlignment.Far, StringAlignment.Center);
                Ajouter(r, delegate { OuvrirMail(mail); });
            }
            Feuilleter(g, W, H, "Plus récents", "Plus anciens", premierMail > 0, premierMail + mailsParPage < liste.Count,
                       delegate { premierMail = Math.Max(0, premierMail - mailsParPage); },
                       delegate { premierMail += mailsParPage; });
        }

        // Le nom du carnet passe avant celui que l'expéditeur s'est donné.
        static string NomDe(Mail m)
        {
            Personne p = Carnet.ParMail(m.Adresse);
            if (p != null) return p.Nom;
            return m.De.IndexOf('@') >= 0 && m.Adresse.Length > 0 ? m.Adresse : m.De;   // un nom qui imite une adresse n'est pas montré : la vraie le remplace
        }

        // Avec l'adresse, toujours visible en entier vers sa fin : c'est elle qui trahit un faux « service client ».
        static string Qui(Mail m)
        {
            string nom = NomDe(m), adr = m.Adresse;
            if (adr.Length == 0) return Court(nom, 60);
            bool sansNom = nom == adr;
            if (adr.Length > 56) adr = "..." + adr.Substring(adr.Length - 53);
            if (Carnet.ParMail(m.Adresse) != null) return Court(nom, 40) + " (" + adr + ")";   // elle la connaît : son nom d'abord
            return sansNom ? adr : adr + " (" + Court(nom, 40) + ")";
        }

        const string NoteLien = "Votre banque, les impôts ou un livreur ne demandent jamais un code ni un paiement par un lien. Dans le doute, n'ouvrez pas.";

        // Une relève remplace les listes : le même mail s'y retrouve par son numéro.
        void Retirer(Mail m)
        {
            List<Mail> l = m.Envoye ? mailsEnvoyes : mailsRecus;
            if (l != null) l.RemoveAll(delegate (Mail x) { return x.Id == m.Id; });
        }

        // ------------------------------------------------------------ lire

        void OuvrirMail(Mail m)
        {
            mailResume = m;
            mailLu = null;
            souciLecture = "";
            if (navigateur != null) navigateur.Fermer("courrier");
            AllerA(Page.Mail);
            Boite b = boite;
            facteur.Demander<MailOuvert>(delegate { return b.Ouvrir(m); }, delegate (MailOuvert o)
            {
                m.Lu = true;
                if (b == boite && !m.Envoye && mailsRecus != null) foreach (Mail x in mailsRecus) if (x.Id == m.Id) x.Lu = true;
                if (mailResume != m || b != boite) return;
                mailLu = o;
                // Elle a déjà cliqué sur Jeter ou sur J'ai un doute : le mail reste celui dont on parle.
                bool enSuspens = (page == Page.Doute && douteDepuisMail) || (page == Page.Question && question != null && question.Icone == "corbeille");
                if (page == Page.Mail || enSuspens) MontrerMail();
                else mailResume = null;   // elle est partie avant l'arrivée du mail
            }, delegate (Exception ex)
            {
                if (mailResume != m) return;
                souciLecture = Boite.Expliquer(ex);
                Invalidate();
            });
        }

        void MontrerMail()
        {
            Internet().LireMail(mailLu);
            if (navigateur == null) return;
            AfficherInternet();
            Invalidate();
        }

        bool MailInconnu { get { return mailResume != null && !mailResume.Envoye && mailResume.Adresse.Length > 0 && Carnet.ParMail(mailResume.Adresse) == null; } }
        bool ImagesCachees { get { return mailLu != null && mailLu.ImagesDuWeb && !mailLu.MontrerImages; } }
        bool TroisiemeLigne { get { return mailLu != null && (mailLu.Pieces.Count > 0 || ImagesCachees || MailInconnu); } }
        float HauteurMail { get { return (104 + 100 + (TroisiemeLigne ? 68 : 0)) * kb; } }

        float BarreMail(Graphics g, int W, bool capture)
        {
            float h1 = 104 * kb, m = 16 * kb, e = 12 * kb, y = 16 * kb, hb = h1 - 32 * kb, x = m;
            g.FillRectangle(Brushes.White, 0, 0, W, h1);
            if (mailResume == null) return h1;
            Bouton(g, new RectangleF(x, y, 200 * kb, hb), "Accueil", "", "maison", Allure.Plein, delegate { AllerA(Page.Accueil); }, 28);
            x += 200 * kb + e;
            Bouton(g, new RectangleF(x, y, 330 * kb, hb), "Revenir à mes mails", "", null, Allure.Contour, delegate { AllerA(Page.Courrier); }, 28);
            x += 330 * kb + e;
            bool pret = mailLu != null;
            Bouton(g, new RectangleF(x, y, 230 * kb, hb), mailResume.Envoye ? "Réécrire" : "Répondre", "", "crayon", pret ? Allure.Plein : Allure.Inactif, delegate { Repondre(); }, 28);
            x += 230 * kb + e;
            Bouton(g, new RectangleF(x, y, 250 * kb, hb), "Faire suivre", "", null, pret ? Allure.Contour : Allure.Inactif, FaireSuivre, 28);
            x += 250 * kb + e;
            float ld = 260 * kb, xd = W - m - ld;
            Bouton(g, new RectangleF(xd, y, ld, hb), "J'ai un doute", "", "doute", Allure.Contour, delegate { douteDepuisInternet = false; douteDepuisMail = true; depuisDoute = true; AllerA(Page.Doute); }, 28);
            float lj = Math.Min(190 * kb, xd - e - x);
            Bouton(g, new RectangleF(xd - e - lj, y, lj, hb), "Jeter", "", "corbeille", Allure.Discret, JeterMail, 26);
            using (Pen p = new Pen(Marque.GrisClair, Math.Max(1f, kb))) g.DrawLine(p, 0, h1, W, h1);

            float h2 = 100 * kb, hp = 50 * kb, yp = h1 + (h2 - hp) / 2, xp = W - m;
            bool message = bulle.Length > 0;
            using (SolidBrush b = new SolidBrush(message ? Marque.Marine : Marque.FondSurvol)) g.FillRectangle(b, 0, h1, W, h2);
            string[] noms = { "Imprimer", "Plus petit", "Plus gros" };
            string[] icones = { "imprimante", "reduire", "agrandir" };
            MethodInvoker[] gestes = { ImprimerPage, delegate { Grossir(-10); }, delegate { Grossir(10); } };
            for (int i = 0; i < 3; i++)
            {
                xp -= 184 * kb;
                Bouton(g, new RectangleF(xp, yp, 184 * kb, hp), noms[i], "", icones[i], pret ? Allure.Discret : Allure.Inactif, gestes[i], 22);
                xp -= e;
            }
            float xt = m + 8 * kb, lt = xp - xt;
            if (message) Texte(g, bulle, Marque.Texte(25 * kt, true), Color.White, new RectangleF(xt, h1, lt, h2), StringAlignment.Near, StringAlignment.Center, true);
            else
            {
                Font fo = Marque.Titre(27 * kt, true), fd = Marque.Texte(21 * kt, false);
                float ho = fo.GetHeight(g), hd = fd.GetHeight(g), yt = h1 + (h2 - ho - hd) / 2;
                Texte(g, mailResume.Objet, fo, Marque.Marine, new RectangleF(xt, yt, lt, ho), StringAlignment.Near, StringAlignment.Near);
                Texte(g, (mailResume.Envoye ? "Envoyé à " : "De ") + Qui(mailResume) + ", " + Fichiers.Quand(mailResume.Date), fd, Marque.Gris, new RectangleF(xt, yt + ho, lt, hd), StringAlignment.Near, StringAlignment.Near);
            }
            float fin = h1 + h2;
            if (TroisiemeLigne)
            {
                float h3 = 68 * kb, hq = 50 * kb, yq = fin + (h3 - hq) / 2, xq = m + 8 * kb, droite = W - m;
                g.FillRectangle(Brushes.White, 0, fin, W, h3);
                if (MailInconnu)
                {
                    droite -= 330 * kb;
                    Bouton(g, new RectangleF(droite, yq, 330 * kb, hq), "Ajouter à mon carnet", "", "carnet", Allure.Discret, delegate { NouvelleFiche(new Personne(mailResume.De == mailResume.Adresse ? "" : mailResume.De, mailResume.Adresse, ""), Page.Mail); }, 22);
                    droite -= e;
                }
                if (ImagesCachees)
                {
                    droite -= 270 * kb;
                    Bouton(g, new RectangleF(droite, yq, 270 * kb, hq), "Voir les images", "", "photos", Allure.Discret, delegate { mailLu.MontrerImages = true; MontrerMail(); }, 22);
                    droite -= e;
                }
                int n = mailLu.Pieces.Count;
                if (n > 0)
                {
                    Font fj = Marque.Texte(23 * kt, true);
                    float la = g.MeasureString("Joint :", fj).Width + 6 * kb;
                    Texte(g, "Joint :", fj, Marque.Marine, new RectangleF(xq, fin, la, h3), StringAlignment.Near, StringAlignment.Center);
                    xq += la + 4 * kb;
                    int montres = Math.Min(n, 3);
                    bool plus = n > montres;
                    float lautres = plus ? 150 * kb : 0, lp = Math.Min(380 * kb, (droite - xq - lautres - e * montres) / montres);
                    for (int i = 0; i < montres; i++)
                    {
                        PieceJointe piece = mailLu.Pieces[i];
                        Bouton(g, new RectangleF(xq, yq, lp, hq), Court(piece.Nom, 30), "", "trombone", Allure.Contour, delegate { OuvrirPiece(piece); }, 22);
                        xq += lp + e;
                    }
                    if (plus) Bouton(g, new RectangleF(xq, yq, lautres, hq), "Tout garder", "", null, Allure.Discret, GarderPieces, 20);
                }
                using (Pen p = new Pen(Marque.GrisClair, Math.Max(1f, kb))) g.DrawLine(p, 0, fin + h3, W, fin + h3);
                fin += h3;
            }
            return fin;
        }

        static string Court(string t, int n) { return t.Length <= n ? t : t.Substring(0, n - 3).TrimEnd() + "..."; }

        void PageMail(Graphics g, int W, int H, float haut, bool capture)
        {
            g.FillRectangle(Brushes.White, 0, haut, W, H - haut);
            if (!capture && navigateur != null && mailLu != null && navigateur.Active != null && navigateur.Active.Contenu) return;
            if (capture && mailLu != null)
            {
                // Les captures n'ont pas de moteur web : le texte du mail est dessiné.
                Texte(g, (mailLu.Message.TextBody ?? "").Trim(), Marque.Texte(30 * kb, false), Marque.Marine, new RectangleF(56 * kb, haut + 40 * kb, W - 112 * kb, H - haut - 60 * kb), StringAlignment.Near, StringAlignment.Near, true);
                return;
            }
            Texte(g, souciLecture.Length > 0 ? souciLecture : "Votre mail s'ouvre, patientez un instant.", Marque.Titre(32 * kt, true), Marque.Marine,
                  new RectangleF(100 * kb, haut, W - 200 * kb, (H - haut) * 0.8f), StringAlignment.Center, StringAlignment.Center, true);
        }

        void OuvrirPiece(PieceJointe piece)
        {
            string ext = "";
            try { ext = Path.GetExtension(piece.Nom).ToLowerInvariant(); } catch { }
            if (Navigateur.EstDangereux(piece.Nom) || Array.IndexOf(Fichiers.TypesPapiers, ext) < 0)
            {
                bool danger = Navigateur.EstDangereux(piece.Nom);
                Question q = new Question();
                q.Icone = "doute";
                q.Titre = danger ? "PC Facile n'ouvre pas ce fichier" : "PC Facile ne sait pas montrer ce fichier";
                q.Cadre = piece.Nom;
                q.Texte = danger ? "Ce n'est ni un papier ni une photo : il pourrait abîmer l'ordinateur. Rien n'est arrivé, tout va bien." : "DIS21 peut le regarder avec vous : " + Marque.Telephone + ".";
                q.Ajouter("Revenir à mon mail", "", "mail", Allure.Plein, delegate { AllerA(Page.Mail); });
                q.Ajouter("Demander à DIS21", "", "telephone", Allure.Contour, delegate { AllerA(Page.Rappel); });
                Demander(q);
                return;
            }
            try
            {
                Papier p = new Papier();
                p.Chemin = piece.Enregistrer();
                p.Nom = Path.GetFileNameWithoutExtension(p.Chemin).Replace('_', ' ').Trim();
                p.Date = DateTime.Now;
                LirePapier(p);
            }
            catch (Exception ex) { Journal.Noter("pièce jointe : " + ex.GetType().Name); Bulle("Ce papier ne s'ouvre pas. DIS21 peut vous aider : " + Marque.Telephone + ".", true); }
        }

        void GarderPieces()
        {
            int gardees = 0;
            foreach (PieceJointe p in mailLu.Pieces)
                try { if (Array.IndexOf(Fichiers.TypesPapiers, Path.GetExtension(p.Nom).ToLowerInvariant()) >= 0) { p.Enregistrer(); gardees++; } } catch (Exception ex) { Journal.Noter("pièce jointe : " + ex.GetType().Name); }
            Bulle(gardees > 0 ? "C'est fait. Vous les trouverez à l'accueil, dans " + NomPapiers + "." : "PC Facile n'a pas pu les garder.", true);
        }

        void JeterMail()
        {
            Question q = new Question();
            q.Icone = "corbeille";
            q.Titre = "Jeter ce mail ?";
            q.Cadre = mailResume.Objet;
            q.Texte = "Il part dans la corbeille de votre messagerie. DIS21 peut l'y retrouver pendant quelque temps.";
            q.Ajouter("Oui, le jeter", "", null, Allure.Plein, delegate { Enlever(false); });
            q.Ajouter("Non, le garder", "", null, Allure.Contour, delegate { AllerA(Page.Mail); });
            Demander(q);
        }

        void Enlever(bool indesirable)
        {
            if (mailResume == null || boite == null) { AllerA(Page.Courrier); return; }
            Mail m = mailResume;
            Boite b = boite;
            mailResume = null; mailLu = null;
            if (navigateur != null) navigateur.Fermer("courrier");
            Retirer(m);
            if (!indesirable) { AllerA(Page.Courrier); Bulle("C'est jeté."); }
            facteur.Demander<bool>(delegate { if (indesirable) b.Ecarter(m); else b.Jeter(m); return true; }, delegate { if (b == boite) { Retirer(m); Invalidate(); } }, delegate (Exception ex)   // une relève en cours a pu le remettre
            {
                Relever(m.Envoye);   // il est encore dans la boîte : la liste le remontre
                Bulle("Le mail n'a pas pu être enlevé, il est encore là. Réessayez plus tard.", true);
            });
        }

        void EcarterMail()
        {
            if (mailResume == null || boite == null) { AllerA(Page.Courrier); return; }
            douteDepuisMail = false;
            Enlever(true);
            resultatDoute = "C'est fait. Ce mail est parti avec les indésirables.";
            Invalidate();
        }

        // Un lien cliqué dans un mail, ou une adresse mailto: sur un site.
        void LienDuMail(string adresse)
        {
            if (adresse.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
            {
                // Sans retour à la ligne : il ajouterait des lignes au fichier du mail commencé.
                string a = Regex.Replace(Uri.UnescapeDataString(Regex.Match(adresse.Substring(7), @"^[^?]*").Value), @"\p{Cc}+", " ").Trim();
                Match s = Regex.Match(adresse, @"[?&]subject=([^&]*)", RegexOptions.IgnoreCase);
                string objet = s.Success ? Regex.Replace(Uri.UnescapeDataString(s.Groups[1].Value), @"\p{Cc}+", " ").Trim() : "";
                if (CourrierIci) { Commencer(a, objet, null, null); return; }
                string erreur;
                if (Programme.Demo) Bulle("Mode démonstration : une lettre s'ouvrirait ici.");
                else if (Actions.Ouvrir(adresse, out erreur)) Bulle("Une nouvelle lettre s'ouvre, patientez un instant.");
                return;
            }
            if (page != Page.Mail || !PagesGardees.EstAdresse(adresse)) return;
            string site = Navigateur.NomPrincipal(adresse);
            Question q = new Question();
            q.Icone = "doute";
            q.Titre = "Ouvrir le site " + site + " ?";
            q.Texte = "Ce lien vient du mail de " + Qui(mailResume) + ". Ce nom de site vous dit quelque chose ?";
            q.Note = NoteLien;
            q.Ajouter("Ne pas ouvrir", "", null, Allure.Plein, delegate { AllerA(Page.Mail); });
            q.Ajouter("Ouvrir ce site", "", "internet", Allure.Contour, delegate { AllerSur(EspaceInternet, adresse, false); });
            Demander(q);
        }

        // ------------------------------------------------------------ écrire

        // Reprend le mail commencé, ou une feuille blanche.
        void Ecrire()
        {
            if (etatMail == "ok") ViderMail();
            bool repris = BrouillonEnCours;
            AllerA(Page.Ecrire);
            if (repris) Bulle("Voici le mail que vous aviez commencé.");
        }

        void Repondre()
        {
            MailResumeVers(delegate (string a, string objet) { Commencer(a, Regex.IsMatch(objet, @"^\s*re\s*:", RegexOptions.IgnoreCase) ? objet : "Re : " + objet, mailLu.Message, null); });
        }

        void MailResumeVers(Action<string, string> suite)
        {
            string a = mailResume.Adresse;
            if (!mailResume.Envoye && mailLu.Message.ReplyTo.Count > 0) foreach (MailboxAddress b in mailLu.Message.ReplyTo.Mailboxes) { a = b.Address; break; }
            suite(a, mailResume.Objet);
        }

        void Suivre(MimeMessage m)
        {
            suiviDe = m;
            papiersSuivis = m == null ? 0 : Redaction.AFaireSuivre(m).Count;
            papiersRetenus = m == null ? 0 : Redaction.Jointes(m, true).Count - papiersSuivis;
        }

        void FaireSuivre()
        {
            Commencer("", Regex.IsMatch(mailResume.Objet, @"^\s*(tr|fwd?)\s*:", RegexOptions.IgnoreCase) ? mailResume.Objet : "Tr : " + mailResume.Objet, null, mailLu.Message);
        }

        // Commence un mail ; s'il y en avait déjà un en cours, elle choisit.
        void Commencer(string a, string objet, MimeMessage reponse, MimeMessage suivi)
        {
            if (etatMail == "envoi") { Bulle("Un mail est en train de partir, patientez un instant.", true); return; }
            MethodInvoker neuf = delegate
            {
                ViderMail();
                reponseA = reponse; Suivre(suivi);
                Personne p = Carnet.ParMail(a);
                champA.Text = p != null ? Carnet.Ecrit(p) : a;
                champObjet.Text = objet;
                brouillonModifie = true;
                AllerA(Page.Ecrire);
                Saisir(champA.Text.Length == 0 ? champA : champTexte);
                if (papiersRetenus > 0) Bulle((papiersRetenus > 1 ? "Des fichiers de ce mail ne partiront pas : ils pourraient" : "Un fichier de ce mail ne partira pas : il pourrait") + " abîmer l'ordinateur.", true);
            };
            if (!BrouillonEnCours) { neuf(); return; }
            Page retour = page;
            Question q = new Question();
            q.Icone = "crayon";
            q.Titre = "Vous aviez commencé un autre mail";
            q.Cadre = (champA.Text.Trim().Length > 0 ? "À " + champA.Text.Trim() + ". " : "") + Court(Regex.Replace(champTexte.Text.Trim().Length > 0 ? champTexte.Text.Trim() : champObjet.Text.Trim(), @"\s+", " "), 160);
            q.Texte = "PC Facile en garde un seul à la fois. Que voulez-vous faire ?";
            q.Ajouter("Reprendre l'ancien", "", null, Allure.Plein, delegate { AllerA(Page.Ecrire); });
            q.Ajouter("Le jeter, en écrire un neuf", "", null, Allure.Contour, neuf);
            q.Ajouter("Ne rien faire", "", null, Allure.Discret, delegate { AllerA(retour); });
            Demander(q);
        }

        void ViderMail()
        {
            champA.Text = champObjet.Text = champTexte.Text = "";
            pieces.Clear();
            reponseA = null; Suivre(null);
            aAjouter = null;
            etatMail = texteMail = "";
            brouillonModifie = true;
            GarderBrouillon();
        }

        void Choisir(Page ou)
        {
            if (ou == Page.Photos) OuvrirPhotos();
            else if (ou == Page.Papiers) OuvrirPapiers();
            else { premierePersonne = 0; AllerA(Page.Carnet); }
            choixPourMail = true;
            Invalidate();
        }

        void Joindre(string chemin)
        {
            if (!pieces.Contains(chemin)) pieces.Add(chemin);
            brouillonModifie = true;
            OublierSouci();
            AllerA(Page.Ecrire);
            Bulle("C'est joint à votre mail.");
        }

        void OublierSouci() { if (etatMail == "erreur") { etatMail = ""; texteMail = ""; } }

        // Les personnes du carnet dont le nom commence comme ce qu'elle est en train d'écrire.
        List<Personne> Propositions()
        {
            List<Personne> r = new List<Personne>();
            string debut = Regex.Match(champA.Text, @"[^,;]*$").Value.Trim();
            if (debut.Length == 0 || !champA.Focused) return r;
            foreach (Personne p in Carnet.Liste)
                if (p.Mail.Length > 0 && !p.Nom.Equals(debut, StringComparison.CurrentCultureIgnoreCase) && Regex.IsMatch(p.Nom, @"(^|[\s'-])" + Regex.Escape(debut), RegexOptions.IgnoreCase) && r.Count < 3) r.Add(p);
            return r;
        }

        void AjouterDestinataire(Personne p, bool remplacerDebut)
        {
            string t = champA.Text.Trim().TrimEnd(',', ';').Trim();
            if (remplacerDebut) t = Regex.Replace(champA.Text, @"[^,;]*$", "").Trim().TrimEnd(',', ';').Trim();
            champA.Text = t.Length == 0 ? Carnet.Ecrit(p) : t + ", " + Carnet.Ecrit(p);
            champA.SelectionStart = champA.Text.Length;
        }

        // Choisie dans le carnet : elle prend la place du premier nom que PC Facile n'a pas reconnu, sinon s'ajoute.
        void ChoisirDestinataire(Personne p)
        {
            string t = champA.Text.Trim();
            List<string> noms = new List<string>();
            bool mis = false;
            foreach (string brut in Carnet.ParNom(t) != null ? new string[] { t } : Regex.Split(t, "[,;]"))
            {
                string x = brut.Trim();
                if (x.Length == 0) continue;
                Personne q = Carnet.ParNom(x) ?? Carnet.ParMail(x);
                if (q == p || (!mis && q == null && !Redaction.AdresseValable(x))) { if (!mis) noms.Add(Carnet.Ecrit(p)); mis = true; }
                else noms.Add(x);
            }
            if (!mis) noms.Add(Carnet.Ecrit(p));
            champA.Text = string.Join(", ", noms.ToArray());
        }

        void PageEcrire(Graphics g, int W, int H, float haut, bool capture)
        {
            float m = 56 * kb, y = haut + 18 * kb, e = 14 * kb;
            if (etatMail == "ok")
            {
                float bas = H - 168 * kb;
                CarteReussite(g, new RectangleF(m, y + 10 * kb, W - 2 * m, bas - y - 10 * kb), Programme.Demo ? "Démonstration : rien n'est parti" : "Votre mail est parti", texteMail);
                float lb = (W - 2 * m - 26 * kb) / 2, yb = H - 134 * kb;
                if (aAjouter != null)
                {
                    MailboxAddress a = aAjouter;
                    Bouton(g, new RectangleF(m, yb, lb, 100 * kb), "Garder cette adresse", "Dans mon carnet", "carnet", Allure.Contour, delegate { NouvelleFiche(new Personne(a.Name ?? "", a.Address, ""), Page.Courrier); });
                    Bouton(g, new RectangleF(m + lb + 26 * kb, yb, lb, 100 * kb), "Revenir à mes mails", "", "mail", Allure.Plein, delegate { AllerA(Page.Courrier); });
                }
                else Bouton(g, PlaceRetour(W, H), "Revenir à mes mails", "", "mail", Allure.Plein, delegate { AllerA(Page.Courrier); });
                return;
            }
            bool envoi = etatMail == "envoi";
            string titre = reponseA != null ? "Répondre" : suiviDe != null ? "Faire suivre un mail" : "Écrire un mail";
            Font ft = Marque.Titre(38 * kt, true);
            float ht = Math.Max(ft.GetHeight(g), 60 * kb), lt = Math.Min(g.MeasureString(titre, ft).Width + 30 * kb, W * 0.4f);
            Texte(g, titre, ft, Marque.Marine, new RectangleF(m, y, lt, ht), StringAlignment.Near, StringAlignment.Center);
            RectangleF droite = new RectangleF(m + lt, y, W - 2 * m - lt, ht);
            List<Personne> idees = envoi || capture ? new List<Personne>() : Propositions();
            if (texteMail.Length > 0)
                Texte(g, texteMail, Marque.Texte(23 * kt, true), etatMail == "erreur" ? Marque.Rouge : Marque.Gris, droite, StringAlignment.Near, StringAlignment.Center, true);
            else if (idees.Count > 0)
            {
                Font fi = Marque.Texte(23 * kt, false);
                float li = g.MeasureString("C'est peut-être :", fi).Width + 10 * kb, xi = droite.X + li, l = Math.Min(280 * kb, (droite.Right - xi) / idees.Count - 12 * kb);
                Texte(g, "C'est peut-être :", fi, Marque.Gris, new RectangleF(droite.X, y, li, ht), StringAlignment.Near, StringAlignment.Center);
                foreach (Personne p in idees)
                {
                    Personne choisie = p;
                    Bouton(g, new RectangleF(xi, y + 2 * kb, l, ht - 4 * kb), p.Nom, "", null, Allure.Contour, delegate { AjouterDestinataire(choisie, true); champObjet.Focus(); }, 24);
                    xi += l + 12 * kb;
                }
            }
            y += ht + 10 * kb;

            Font fl = Marque.Titre(26 * kt, true);
            float le = 130 * kb * Math.Min(1.12f, reglages.Facteur), hc = Math.Max(62 * kb, 54 * kt), lc = 290 * kb;
            Texte(g, "À", fl, Marque.Marine, new RectangleF(m, y, le, hc), StringAlignment.Near, StringAlignment.Center);
            cadreA = new RectangleF(m + le, y, W - 2 * m - le - lc - e, hc);
            ChampDessine(g, cadreA, champA, capture || envoi, capture ? "Lucie" : null, 28);
            Bouton(g, new RectangleF(W - m - lc, y, lc, hc), "Mon carnet", "", "carnet", envoi ? Allure.Inactif : Allure.Contour, delegate { Choisir(Page.Carnet); }, 26);
            y += hc + e;
            Texte(g, "Sujet", fl, Marque.Marine, new RectangleF(m, y, le, hc), StringAlignment.Near, StringAlignment.Center);
            cadreObjet = new RectangleF(m + le, y, W - 2 * m - le, hc);
            ChampDessine(g, cadreObjet, champObjet, capture || envoi, capture ? "Dimanche midi" : null, 28);
            y += hc + e;

            float yBas = H - 116 * kb, hp = 64 * kb, yPieces = yBas - hp - 14 * kb;
            cadreTexte = new RectangleF(m, y, W - 2 * m, Math.Max(90 * kb, yPieces - 12 * kb - y));
            ChampDessine(g, cadreTexte, champTexte, capture || envoi, capture ? "Bonjour Lucie,\r\n\r\nAvec plaisir pour dimanche. Je ferai la blanquette.\r\n\r\nJe vous embrasse,\r\nFrançoise" : null, 27);

            Allure joindre = envoi ? Allure.Inactif : Allure.Discret;
            float xp = m;
            Bouton(g, new RectangleF(xp, yPieces, 310 * kb, hp), "Joindre une photo", "", "photos", joindre, delegate { Choisir(Page.Photos); }, 24);
            xp += 310 * kb + e;
            Bouton(g, new RectangleF(xp, yPieces, 310 * kb, hp), "Joindre un papier", "", "documents", joindre, delegate { Choisir(Page.Papiers); }, 24);
            xp += 310 * kb + e;
            List<string> noms = new List<string>();
            if (papiersSuivis > 0) noms.Add(papiersSuivis > 1 ? papiersSuivis + " papiers joints" : "1 papier joint");
            int fixes = noms.Count;
            foreach (string c in pieces) noms.Add(Path.GetFileNameWithoutExtension(c));
            if (noms.Count > 0)
            {
                int n = Math.Min(3, noms.Count);
                float l = Math.Min(300 * kb, (W - m - xp - e * (n - 1)) / n);
                for (int i = 0; i < n; i++)
                {
                    int rang = i - fixes;
                    bool reste = i == n - 1 && noms.Count > n;
                    string nom = reste ? "et " + (noms.Count - n + 1) + " autres" : Court(noms[i], 26);
                    // Cliquer sur ce qui est joint l'enlève, comme le dit la croix.
                    Bouton(g, new RectangleF(xp + i * (l + e), yPieces, l, hp), nom, "", rang < 0 ? "trombone" : "croix", envoi || rang < 0 ? Allure.Inactif : Allure.Contour, delegate { pieces.RemoveAt(rang); brouillonModifie = true; OublierSouci(); Bulle("C'est enlevé de votre mail."); }, 22);
                }
            }

            float hb = 92 * kb, lr = (W - 2 * m - 2 * e) * 0.36f, lv = (W - 2 * m - 2 * e) * 0.24f;
            Bouton(g, new RectangleF(m, yBas, lr, hb), "Finir plus tard", "PC Facile garde votre mail", null, envoi ? Allure.Inactif : Allure.Contour, delegate { AllerA(Page.Courrier); }, 27);
            Bouton(g, new RectangleF(m + lr + e, yBas, lv, hb), "Tout effacer", "", null, envoi || !BrouillonEnCours ? Allure.Inactif : Allure.Discret, EffacerMail, 25);
            float xe = m + lr + lv + 2 * e;
            Bouton(g, new RectangleF(xe, yBas, W - m - xe, hb), envoi ? "Votre mail part..." : "Envoyer", "", "mail", envoi ? Allure.Inactif : Allure.Plein, delegate { EnvoyerMail(false); }, 32);
        }

        // Le cadre d'un champ ; son texte est dessiné quand le vrai champ est caché (captures, envoi).
        void ChampDessine(Graphics g, RectangleF cadre, TextBox champ, bool dessiner, string exemple, float taille)
        {
            Champ(g, cadre, champ.Focused);
            if (!dessiner) return;
            Texte(g, exemple ?? champ.Text, Marque.Texte(taille * kt, false), Marque.Marine, RectangleF.Inflate(cadre, -16 * kb, champ.Multiline ? -10 * kb : 0), StringAlignment.Near,
                  champ.Multiline ? StringAlignment.Near : StringAlignment.Center, champ.Multiline);
        }

        void EffacerMail()
        {
            Question q = new Question();
            q.Icone = "corbeille";
            q.Titre = "Effacer ce que vous avez écrit ?";
            q.Texte = "Le mail commencé disparaîtra, il ne pourra pas être retrouvé.";
            q.Ajouter("Non, le garder", "", null, Allure.Plein, delegate { AllerA(Page.Ecrire); });
            q.Ajouter("Oui, tout effacer", "", null, Allure.Contour, delegate { ViderMail(); AllerA(Page.Courrier); Bulle("C'est effacé."); });
            Demander(q);
        }

        void Refuser(string raison, TextBox champ)
        {
            etatMail = "erreur";
            texteMail = raison;
            Invalidate();
            if (champ != null) champ.Focus();
        }

        void EnvoyerMail(bool sansDemander)
        {
            if (etatMail == "envoi" || etatMail == "ok" || boite == null) return;
            string souci;
            List<MailboxAddress> a = Redaction.Destinataires(champA.Text, out souci);
            if (a == null) { Refuser(souci, champA); return; }
            string texte = champTexte.Text.TrimEnd(), objet = champObjet.Text.Trim();
            if (texte.Trim().Length == 0 && pieces.Count == 0 && suiviDe == null) { Refuser("Votre mail est vide. Écrivez quelques mots dans la grande case.", champTexte); return; }
            foreach (string c in new List<string>(pieces)) if (!File.Exists(c)) { pieces.Remove(c); Refuser("Un papier joint n'existe plus sur l'ordinateur, il est enlevé. Vérifiez, puis renvoyez.", null); return; }
            if (Redaction.Poids(pieces, suiviDe) > 18000000L) { Refuser("Ce mail est trop lourd. Enlevez une photo ou un papier, puis recommencez.", null); return; }
            if (!sansDemander && pieces.Count == 0 && suiviDe == null && Regex.IsMatch(texte, @"ci-joint|pi[eè]ces?\s+jointes?|\bjoins\b", RegexOptions.IgnoreCase))
            {
                Question q = new Question();
                q.Icone = "trombone";
                q.Titre = "Il n'y a rien de joint à ce mail";
                q.Texte = "Vous parlez d'un papier ou d'une photo, mais rien n'est joint. C'est peut-être un oubli.";
                q.Ajouter("Revenir à mon mail", "", "crayon", Allure.Plein, delegate { AllerA(Page.Ecrire); });
                q.Ajouter("L'envoyer comme cela", "", null, Allure.Contour, delegate { AllerA(Page.Ecrire); EnvoyerMail(true); });
                Demander(q);
                return;
            }
            string nom = compteMail != null && compteMail.Nom.Length > 0 ? compteMail.Nom : reglages.NomClient.Length > 0 ? reglages.NomClient : reglages.Prenom;
            if (objet.Length == 0) objet = nom.Length > 0 ? "Un mot de " + nom : "Un mot";
            GarderBrouillon();
            Boite b = boite;
            List<string> jointes = new List<string>(pieces);
            MimeMessage reponse = reponseA, suivi = suiviDe;
            etatMail = "envoi";
            texteMail = "Votre mail part, patientez un instant.";
            MontrerChampsCourrier();
            ActiveControl = null;
            Invalidate();
            facteur.Demander<MimeMessage>(delegate
            {
                MimeMessage m = Redaction.Composer(nom, b.Adresse, a, objet, texte, jointes, reponse, suivi);
                b.Envoyer(m);
                return m;
            }, delegate (MimeMessage m)
            {
                // D'abord dire que c'est parti : la copie dans Mails envoyés peut durer autant que l'envoi.
                MailParti(a);
                facteur.Demander<bool>(delegate { b.GarderCopie(m); return true; }, delegate { if (b == boite && vueEnvoyes) Relever(true); }, delegate { });
            }, delegate (Exception ex)
            {
                etatMail = "erreur";
                texteMail = Boite.Expliquer(ex) + " Votre mail est toujours là.";
                MontrerChampsCourrier();
                if (page != Page.Ecrire) Bulle("Votre mail n'est pas parti, il est gardé dans Mes mails.", true);
                Invalidate();
            });
        }

        void MailParti(List<MailboxAddress> a)
        {
            List<string> noms = new List<string>();
            foreach (MailboxAddress x in a) noms.Add(string.IsNullOrEmpty(x.Name) ? x.Address : x.Name);
            ViderMail();
            etatMail = "ok";
            texteMail = (Programme.Demo ? "Il serait envoyé à " : "Il est envoyé à ") + string.Join(", ", noms.ToArray()) + ".\nVous n'avez plus rien à faire.";
            if (a.Count == 1 && Carnet.ParMail(a[0].Address) == null) aAjouter = a[0];
            bulle = "";
            if (page != Page.Ecrire) { etatMail = texteMail = ""; aAjouter = null; Bulle("Votre mail est bien parti.", true); }
            MontrerChampsCourrier();
            depuisPage.Reset(); depuisPage.Start();
            Invalidate();
        }

        // ------------------------------------------------------------ le mail commencé, gardé sur le disque

        static string FichierBrouillon { get { return Path.Combine(Reglages.Dossier, "brouillon.txt"); } }
        static string FichierOrigine { get { return Path.Combine(Reglages.Dossier, "brouillon-origine.eml"); } }
        MimeMessage origineGardee;

        void GarderBrouillon()
        {
            prochainBrouillon = DateTime.Now.AddSeconds(5);
            if (!brouillonModifie || champA == null) return;
            brouillonModifie = false;
            if (Programme.Demo) return;
            try
            {
                if (!BrouillonEnCours)
                {
                    foreach (string f in new string[] { FichierBrouillon, FichierBrouillon + ".bak", FichierOrigine }) if (File.Exists(f)) File.Delete(f);
                    origineGardee = null;
                    return;
                }
                StringBuilder t = new StringBuilder();
                t.AppendLine("a=" + Regex.Replace(champA.Text, @"[\r\n]+", " "));
                t.AppendLine("objet=" + Regex.Replace(champObjet.Text, @"[\r\n]+", " "));
                t.AppendLine("genre=" + (reponseA != null ? "reponse" : suiviDe != null ? "suivi" : ""));
                foreach (string p in pieces) t.AppendLine("joint=" + p);
                t.AppendLine("texte=");
                t.Append(champTexte.Text);
                Reglages.EcrireSurement(FichierBrouillon, t.ToString());
                MimeMessage origine = reponseA ?? suiviDe;
                if (origine != null && origine != origineGardee) { origine.WriteTo(FichierOrigine); origineGardee = origine; }
            }
            catch (Exception ex) { Journal.Noter("mail commencé non gardé : " + ex.Message); }
        }

        // À part : MimeKit n'est chargé que s'il y a une réponse en attente.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        void ReprendreOrigine(bool reponse)
        {
            origineGardee = MimeMessage.Load(new MemoryStream(File.ReadAllBytes(FichierOrigine)));
            if (reponse) reponseA = origineGardee; else Suivre(origineGardee);
        }

        void ReprendreBrouillon()
        {
            if (Programme.Demo) return;
            try
            {
                if (!File.Exists(FichierBrouillon)) return;
                string t = File.ReadAllText(FichierBrouillon, Encoding.UTF8);
                int coupe = t.IndexOf("texte=\r\n");
                if (coupe < 0) return;
                foreach (string l in Regex.Split(t.Substring(0, coupe), "\r\n"))
                {
                    if (l.StartsWith("a=")) champA.Text = l.Substring(2);
                    else if (l.StartsWith("objet=")) champObjet.Text = l.Substring(6);
                    else if (l.StartsWith("joint=") && File.Exists(l.Substring(6))) pieces.Add(l.Substring(6));
                    else if (l.StartsWith("genre=") && l.Length > 6 && File.Exists(FichierOrigine))
                    {
                        ReprendreOrigine(l == "genre=reponse");
                    }
                }
                champTexte.Text = t.Substring(coupe + 8);
                champTexte.Select(champTexte.Text.Length, 0);   // sinon la première prise de main sélectionne tout, et une lettre l'efface
                brouillonModifie = false;
            }
            catch (Exception ex) { Journal.Noter("mail commencé illisible : " + ex.Message); }
        }

        // ------------------------------------------------------------ Mon carnet

        void OuvrirCarnet(Page retour)
        {
            retourCarnet = retour;
            premierePersonne = 0;
            AllerA(Page.Carnet);
        }

        void PageCarnet(Graphics g, int W, int H, float haut)
        {
            float m = 56 * kb, y = haut + 24 * kb, bas = H - 158 * kb, hb = 84 * kb, la = 380 * kb;
            Bouton(g, new RectangleF(W - m - la, y, la, hb), "Ajouter quelqu'un", "", "carnet", Allure.Plein, delegate { bool choix = choixPourMail; NouvelleFiche(new Personne(), Page.Carnet); choixPourMail = choix; }, 28);
            y = TitrePage(g, choixPourMail ? "À qui voulez-vous écrire ?" : "Mon carnet", choixPourMail ? "Cliquez sur la personne." : "Cliquez sur une personne pour lui écrire ou voir son numéro.", m, y, W - 2 * m - la - 20 * kb) - 8 * kb;
            List<Personne> liste = choixPourMail ? Carnet.Liste.FindAll(delegate (Personne p) { return p.Mail.Length > 0; }) : Carnet.Liste;
            if (liste.Count == 0)
            {
                Texte(g, "Votre carnet est encore vide. Cliquez sur Ajouter quelqu'un pour y mettre un proche.", Marque.Titre(30 * kt, true), Marque.Marine, new RectangleF(m + 100 * kb, y, W - 2 * m - 200 * kb, bas - y), StringAlignment.Center, StringAlignment.Center, true);
                BoutonRetour(g, W, H);
                return;
            }
            if (premierePersonne >= liste.Count) premierePersonne = 0;
            float e = 12 * kb, hl = Math.Max(82 * kb, 78 * kt);
            personnesParPage = Math.Max(3, (int)((bas - y + e) / (hl + e)));
            hl = (bas - y + e) / personnesParPage - e;
            for (int i = 0; i < personnesParPage && premierePersonne + i < liste.Count; i++)
            {
                Personne p = liste[premierePersonne + i];
                RectangleF r = new RectangleF(m, y + i * (hl + e), W - 2 * m, hl);
                bool actif = Active(zones.Count);
                Carte(g, r, actif ? Marque.FondSurvol : Color.White, actif ? Marque.Bleu : Marque.GrisClair, actif ? 4 * kb : 1.5f * kb, 18 * kb);
                Selection(g, r, zones.Count, 18 * kb);
                float d = Math.Min(56 * kb, hl * 0.66f), xn = r.X + 22 * kb + d + 22 * kb, reste = r.Right - 24 * kb - xn;
                Rond(g, new RectangleF(r.X + 22 * kb, r.Y + (hl - d) / 2, d, d), p.Nom, actif);
                Texte(g, p.Nom, Marque.Titre(28 * kt, true), Marque.Marine, new RectangleF(xn, r.Y, reste * 0.4f, hl), StringAlignment.Near, StringAlignment.Center);
                Texte(g, p.Mail, Marque.Texte(23 * kt, false), Marque.Gris, new RectangleF(xn + reste * 0.42f, r.Y, reste * 0.34f, hl), StringAlignment.Near, StringAlignment.Center);
                Texte(g, p.Telephone, Marque.Texte(25 * kt, true), Marque.Marine, new RectangleF(xn + reste * 0.76f, r.Y, reste * 0.24f, hl), StringAlignment.Far, StringAlignment.Center);
                Ajouter(r, delegate
                {
                    if (choixPourMail) { ChoisirDestinataire(p); AllerA(Page.Ecrire); }
                    else { personne = p; AllerA(Page.Personne); }
                });
            }
            Feuilleter(g, W, H, "Avant", "Après", premierePersonne > 0, premierePersonne + personnesParPage < liste.Count,
                       delegate { premierePersonne = Math.Max(0, premierePersonne - personnesParPage); },
                       delegate { premierePersonne += personnesParPage; });
        }

        void Rond(Graphics g, RectangleF r, string nom, bool actif)
        {
            using (SolidBrush b = new SolidBrush(actif ? Marque.Marine : Marque.Bleu)) g.FillEllipse(b, r);
            Texte(g, nom.Length > 0 ? nom.Substring(0, 1).ToUpper(Francais) : "", Marque.Titre(r.Height * 0.5f, true), Color.White, r, StringAlignment.Center, StringAlignment.Center);
        }

        void PagePersonne(Graphics g, int W, int H, float haut)
        {
            Personne p = personne;
            if (p == null) { BoutonRetour(g, W, H); return; }
            float m = 56 * kb, y = haut + 40 * kb, bas = H - 168 * kb;
            RectangleF r = new RectangleF(m, y, W - 2 * m, bas - y);
            Carte(g, r, Color.White, Marque.GrisClair, 1.5f * kb, 24 * kb);
            float pad = 48 * kb, d = 110 * kb, x = r.X + pad + d + 36 * kb, l = r.Right - pad - x, yy = r.Y + pad;
            Rond(g, new RectangleF(r.X + pad, yy, d, d), p.Nom, false);
            Font fn = Ajuster(g, p.Nom, Marque.Titre(46 * kt, true), l, true), ft = Marque.Titre(56 * kt, true), fx = Marque.Texte(27 * kt, false);
            Texte(g, p.Nom, fn, Marque.Marine, new RectangleF(x, yy, l, fn.GetHeight(g)), StringAlignment.Near, StringAlignment.Near);
            yy += fn.GetHeight(g) + 6 * kb;
            if (p.Mail.Length > 0) { Texte(g, p.Mail, fx, Marque.Gris, new RectangleF(x, yy, l, fx.GetHeight(g)), StringAlignment.Near, StringAlignment.Near); yy += fx.GetHeight(g); }
            yy += 26 * kb;
            if (p.Telephone.Length > 0)
            {
                Texte(g, "Son numéro, à composer sur votre téléphone :", fx, Marque.Gris, new RectangleF(x, yy, l, fx.GetHeight(g)), StringAlignment.Near, StringAlignment.Near);
                yy += fx.GetHeight(g) + 4 * kb;
                Texte(g, p.Telephone, Ajuster(g, p.Telephone, ft, l, true), Marque.Marine, new RectangleF(x, yy, l, ft.GetHeight(g)), StringAlignment.Near, StringAlignment.Near);
            }
            float hb = 104 * kb, e = 24 * kb, lb = (r.Width - 2 * pad - 2 * e) / 3, yb = r.Bottom - pad - hb;
            bool peut = p.Mail.Length > 0 && CourrierIci;
            Bouton(g, new RectangleF(r.X + pad, yb, lb, hb), "Lui écrire", "", "crayon", peut ? Allure.Plein : Allure.Inactif, delegate { Commencer(p.Mail, "", null, null); });
            Bouton(g, new RectangleF(r.X + pad + lb + e, yb, lb, hb), "Corriger", "Nom, adresse, téléphone", null, Allure.Contour, delegate { ModifierFiche(p); });
            Bouton(g, new RectangleF(r.X + pad + 2 * (lb + e), yb, lb, hb), "Enlever du carnet", "", "corbeille", Allure.Discret, delegate { EnleverPersonne(p); }, 26);
            Bouton(g, PlaceRetour(W, H), "Revenir à mon carnet", "", "carnet", Allure.Contour, delegate { AllerA(Page.Carnet); });
        }

        void EnleverPersonne(Personne p)
        {
            Question q = new Question();
            q.Icone = "corbeille";
            q.Titre = "Enlever « " + p.Nom + " » du carnet ?";
            q.Texte = "Son adresse et son numéro seront effacés du carnet. Vos mails, eux, restent là.";
            q.Ajouter("Non, garder", "", null, Allure.Plein, delegate { AllerA(Page.Personne); });
            q.Ajouter("Oui, enlever", "", null, Allure.Contour, delegate { Carnet.Liste.Remove(p); Carnet.Enregistrer(); personne = null; AllerA(Page.Carnet); Bulle("C'est enlevé."); });
            Demander(q);
        }

        void NouvelleFiche(Personne p, Page retour) { ModifierFiche(p); retourFiche = retour; }

        void ModifierFiche(Personne p)
        {
            personne = p;
            retourFiche = Page.Personne;
            champNom.Text = p.Nom;
            champCourriel.Text = p.Mail;
            champNumero.Text = p.Telephone;
            souciFiche = "";
            AllerA(Page.Fiche);
        }

        void PageFiche(Graphics g, int W, int H, float haut, bool capture)
        {
            bool nouvelle = personne == null || !Carnet.Liste.Contains(personne);
            float m = 56 * kb, y = haut + 30 * kb, bas = H - 158 * kb;
            y = TitrePage(g, nouvelle ? "Ajouter quelqu'un à mon carnet" : "Corriger cette personne", "Le nom, puis l'adresse mail ou le téléphone. Ce que vous n'avez pas peut rester vide.", m, y, W - 2 * m);
            RectangleF r = new RectangleF(m, y, W - 2 * m, bas - y);
            Carte(g, r, Color.White, Marque.GrisClair, 1.5f * kb, 24 * kb);
            float p = 36 * kb, le = 330 * kb * Math.Min(1.15f, reglages.Facteur), hc = Math.Max(66 * kb, 58 * kt), e = Math.Max(8 * kb, Math.Min(26 * kb, (r.Height - 2 * p - 3 * hc - 50 * kb) / 3));
            string[] noms = { "Son nom", "Son adresse mail", "Son téléphone" }, exemples = { "Lucie", "lucie@exemple.fr", "06 00 00 00 03" };
            TextBox[] champs = { champNom, champCourriel, champNumero };
            Font fl = Marque.Titre(27 * kt, true);
            float yy = r.Y + p;
            for (int i = 0; i < 3; i++)
            {
                RectangleF cadre = new RectangleF(r.X + p + le, yy, r.Width - 2 * p - le, hc);
                Texte(g, noms[i], fl, Marque.Marine, new RectangleF(r.X + p, yy, le, hc), StringAlignment.Near, StringAlignment.Center);
                ChampDessine(g, cadre, champs[i], capture, capture ? exemples[i] : null, 30);
                if (i == 0) cadreNom = cadre; else if (i == 1) cadreCourriel = cadre; else cadreNumero = cadre;
                yy += hc + e;
            }
            Texte(g, souciFiche, Marque.Texte(24 * kt, true), Marque.Rouge, new RectangleF(r.X + p, yy - 6 * kb, r.Width - 2 * p, r.Bottom - yy), StringAlignment.Near, StringAlignment.Near, true);
            float lb = (W - 2 * m - 26 * kb) / 2, yb = H - 134 * kb;
            Bouton(g, new RectangleF(m, yb, lb, 100 * kb), "Ne rien changer", "", null, Allure.Contour, delegate { bool choix = choixPourMail; AllerA(retourFiche); if (page == Page.Carnet) choixPourMail = choix; });
            Bouton(g, new RectangleF(m + lb + 26 * kb, yb, lb, 100 * kb), "Garder dans mon carnet", "", "coche", Allure.Plein, GarderFiche);
        }

        void GarderFiche()
        {
            string nom = champNom.Text.Trim(), mail = champCourriel.Text.Trim(), tel = champNumero.Text.Trim();
            if (nom.Length == 0) { souciFiche = "Écrivez d'abord son nom, comme vous l'appelez."; champNom.Focus(); Invalidate(); return; }
            if (mail.Length == 0 && tel.Length == 0) { souciFiche = "Il manque son adresse mail ou son téléphone."; champCourriel.Focus(); Invalidate(); return; }
            if (mail.Length > 0 && !Redaction.AdresseValable(mail)) { souciFiche = "L'adresse mail n'est pas complète. Elle ressemble à : prenom.nom@orange.fr"; champCourriel.Focus(); Invalidate(); return; }
            Personne autre = mail.Length > 0 ? Carnet.ParMail(mail) : null;
            if (autre != null && autre != personne) { souciFiche = "Cette adresse est déjà dans votre carnet, au nom de « " + autre.Nom + " »."; Invalidate(); return; }
            string chiffres = Chiffres(tel);
            if (chiffres.Length == 10 && !tel.StartsWith("+")) tel = Regex.Replace(chiffres, @"(\d\d)(?=\d)", "$1 ");
            if (personne == null) personne = new Personne();
            personne.Nom = nom; personne.Mail = mail; personne.Telephone = tel;
            if (!Carnet.Liste.Contains(personne)) Carnet.Liste.Add(personne);
            bool garde = Carnet.Enregistrer();
            bool choix = choixPourMail;
            AllerA(retourFiche);
            if (page == Page.Carnet) choixPourMail = choix;
            Bulle(garde ? "C'est gardé dans votre carnet." : "Le carnet n'a pas pu être enregistré. Appelez DIS21 au " + Marque.Telephone + ".", !garde);
        }

        // ------------------------------------------------------------ captures

        void PreparerEtatCourrier(string etat)
        {
            etatMail = texteMail = ""; aAjouter = null; mailResume = null; mailLu = null; choixPourMail = false; vueEnvoyes = false;
            if (mailsRecus == null) mailsRecus = boite.Relever(false);
            switch (etat)
            {
                case "mail":
                    mailResume = mailsRecus[0];
                    mailLu = boite.Ouvrir(mailResume);
                    break;
                case "mailparti": etatMail = "ok"; texteMail = "Il serait envoyé à Lucie.\nVous n'avez plus rien à faire."; break;
                case "lien":
                    mailResume = mailsRecus[1];
                    page = Page.Mail;
                    LienDuMail("https://suivi-livraison-verif.com/payer");
                    break;
                case "choisir": choixPourMail = true; break;
                case "personne": personne = Carnet.Liste.Find(delegate (Personne p) { return p.Nom == "Lucie"; }); break;
                case "fiche": personne = null; break;
            }
        }
    }
}
