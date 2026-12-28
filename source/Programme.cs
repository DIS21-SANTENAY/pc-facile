// PC Facile, par DIS21 : un écran d'accueil simple pour les personnes qui ont du mal avec l'ordinateur.
//
//   PcFacile.exe                       lancement normal
//   PcFacile.exe --demo                démonstration : réglages, papiers et photos inventés ; rien n'est ouvert,
//                                      fermé, imprimé, envoyé ni enregistré ; Alt+F4 ferme le programme
//   PcFacile.exe --captures DOSSIER    enregistre une image de chaque écran dans DOSSIER, puis s'arrête
//                --format L H T        ... en L x H pixels, avec la taille de texte T (0, 1 ou 2)
//                --echelle 150         ... fenêtres de réglages comme sur un Windows réglé à 150 %
//                --toutes-les-lecons   ... et une image de chaque étape des leçons
// Pour les essais, avec --demo :
//   --ouvrir ADRESSE                   ouvre directement cette page dans Internet
//   --fixe                             les jeux gardent toujours le même ordre
//   --sans-internet                    fait comme si la box était débranchée
//   --messagerie IMAP SMTP             une fausse messagerie sur ce poste (127.0.0.1), à ces deux ports
//   --dossier DOSSIER                  sans --demo aussi : réglages, carnet et compte rangés dans ce dossier
//   --essai-maj ADRESSE                avec --dossier : cherche les nouvelles versions sur un faux GitHub de ce poste
//   --sans-ublock, --maj-ublock, --maj-ublock-tout   voir Moteur.cs et MiseAJour.cs

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("PC Facile")]
[assembly: AssemblyProduct("PC Facile")]
[assembly: AssemblyDescription("Écran d'accueil simplifié, par DIS21")]
[assembly: AssemblyCompany("DIS21")]
[assembly: AssemblyCopyright("DIS21, Santenay")]
[assembly: AssemblyVersion(Dis21.PcFacile.Programme.Version + ".0")]
[assembly: AssemblyFileVersion(Dis21.PcFacile.Programme.Version + ".0")]

namespace Dis21.PcFacile
{
    static class Programme
    {
        public const string Version = "3.1.0";   // trois nombres, comme la Release (v3.1.0) : la mise à jour automatique les compare
        public static bool Demo;
        public static bool Fixe;                 // captures : les jeux gardent toujours le même ordre
        public static readonly System.Collections.Generic.List<string> Reduits = new System.Collections.Generic.List<string>();   // captures : textes qu'il a fallu beaucoup réduire
        static FenetreAccueil accueil;

        [STAThread]
        static void Main(string[] args)
        {
            Bibliotheques.Preparer();   // avant tout : les écrans des mails ont besoin de MailKit
            Demarrer(args);
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static void Demarrer(string[] args)
        {
            string captures = null, ouvrir = null, serveurMaj = null, lancee = null;
            int largeur = 1600, hauteur = 900, taille = -1;
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].ToLowerInvariant();
                if (a == "--demo") Demo = true;
                else if (a == "--captures" && i + 1 < args.Length) { Demo = Fixe = true; captures = args[++i]; }
                else if (a == "--ouvrir" && i + 1 < args.Length) ouvrir = args[++i];
                else if (a == "--sans-internet") Connexion.Coupee = true;
                else if (a == "--fixe") Fixe = true;
                else if (a == "--essai-maj" && i + 1 < args.Length) serveurMaj = args[++i];
                else if (a == "--lancee" && i + 1 < args.Length) lancee = args[++i];   // par le programme installé, qui attend que l'accueil s'affiche
                else if (a == "--dossier" && i + 1 < args.Length) Reglages.DossierEssai = Path.GetFullPath(args[++i]);
                else if (a == "--messagerie" && i + 2 < args.Length) { CompteMail.Essai = new CompteMail(); CompteMail.Essai.PourEssai(int.Parse(args[++i]), int.Parse(args[++i])); }
                else if (a == "--echelle" && i + 1 < args.Length) Echelle.Essai = int.Parse(args[++i]) / 100f;
                else if (a == "--format" && i + 3 < args.Length) { largeur = int.Parse(args[++i]); hauteur = int.Parse(args[++i]); taille = int.Parse(args[++i]); }
            }

            // Une erreur imprévue ne doit jamais montrer à la personne la fenêtre technique de Windows.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate (object s, ThreadExceptionEventArgs e)
            {
                Journal.Noter("erreur : " + e.Exception);
                if (accueil != null) accueil.ApresErreur();
            };
            AppDomain.CurrentDomain.UnhandledException += delegate (object s, UnhandledExceptionEventArgs e) { Journal.Noter("erreur fatale : " + e.ExceptionObject); };

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (captures != null)
            {
                Exemples.Preparer();
                Reglages fictifs = Reglages.Demonstration();
                if (taille >= 0) fictifs.Taille = taille;
                Capturer(fictifs, captures, largeur, hauteur);
                return;
            }

            // Une seule copie à la fois : relancer le programme ramène simplement l'accueil devant.
            string nom = Reglages.DossierEssai != null ? "DIS21-PcFacile-Essai-" + Reglages.DossierEssai.ToLowerInvariant().GetHashCode().ToString("x8") : Demo ? "DIS21-PcFacile-Demo" : "DIS21-PcFacile";   // un essai par dossier : ils peuvent tourner ensemble
            if (serveurMaj != null && Reglages.DossierEssai != null) MiseAJourProgramme.PourEssai(serveurMaj);
            if (MiseAJourProgramme.Relayer(nom, args)) return;   // une version plus récente, rangée à côté, a pris la main
            bool premier;
            using (Mutex unique = new Mutex(true, @"Local\" + nom, out premier))
            {
                if (!premier)
                {
                    try { EventWaitHandle.OpenExisting(@"Local\" + nom + "-Montrer").Set(); } catch { }
                    return;
                }
                if (Demo) Exemples.Preparer();
                Reglages reglages = Demo ? Reglages.Demonstration() : Reglages.Charger();
                if (taille >= 0 && Demo) reglages.Taille = taille;
                Moteur.SansUblock = !reglages.BloqueurPub || Array.IndexOf(args, "--sans-ublock") >= 0;   // --sans-ublock : essais de comparaison
                Moteur.Preparer();   // navigateur intégré : sinon, Internet s'ouvre dans le navigateur habituel
                // uBlock se met à jour seul une fois par semaine ; --maj-ublock vérifie tout de suite (essais),
                // --maj-ublock-tout télécharge même une version plus ancienne que celle en service (essais).
                if (!Moteur.SansUblock)
                    MiseAJourUblock.Lancer(Array.IndexOf(args, "--maj-ublock") >= 0 || Array.IndexOf(args, "--maj-ublock-tout") >= 0,
                                           Array.IndexOf(args, "--maj-ublock-tout") >= 0);

                using (EventWaitHandle signal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\" + nom + "-Montrer"))
                {
                    accueil = new FenetreAccueil(reglages);
                    accueil.Shown += delegate { accueil.BeginInvoke(new MethodInvoker(delegate { MiseAJourProgramme.AccueilAffiche(lancee); })); };
                    accueil.FormClosed += delegate { MiseAJourProgramme.Confirmer(); };
                    MiseAJourProgramme.Surveiller(reglages);
                    if (ouvrir != null) accueil.Shown += delegate { accueil.OuvrirAuDemarrage(ouvrir); };
                    Thread ecoute = new Thread(delegate ()
                    {
                        while (true)
                        {
                            signal.WaitOne();
                            try { if (accueil.IsHandleCreated) accueil.Montrer(); } catch { }
                        }
                    });
                    ecoute.IsBackground = true;
                    ecoute.Start();
                    Application.Run(accueil);
                }
            }
        }

        static void Capturer(Reglages reglages, string dossier, int largeur, int hauteur)
        {
            Directory.CreateDirectory(dossier);
            // nom de l'image, état à préparer, page
            object[][] ecrans = {
                new object[] { "accueil", "", Page.Accueil },
                new object[] { "accueil-lettre-ouverte", "ouvert", Page.Accueil },
                new object[] { "mes-pages", "", Page.Depart },
                new object[] { "internet", "", Page.Internet },
                new object[] { "internet-coupe", "coupe", Page.Panne },
                new object[] { "site-en-panne", "site", Page.Panne },
                new object[] { "site-pas-sur", "certificat", Page.Panne },
                new object[] { "message-d-un-site", "message", Page.Question },
                new object[] { "quitter-une-page", "quitter", Page.Question },
                new object[] { "papier-arrive", "papier", Page.Question },
                new object[] { "mes-papiers", "", Page.Papiers },
                new object[] { "mes-photos", "", Page.Photos },
                new object[] { "photo", "", Page.Photo },
                new object[] { "imprimer", "imprimer", Page.Question },
                new object[] { "appeler-dis21", "", Page.Aide },
                new object[] { "etre-rappele", "", Page.Rappel },
                new object[] { "demande-partie", "envoye", Page.Rappel },
                new object[] { "doute", "", Page.Doute },
                new object[] { "doute-page-fermee", "ferme", Page.Doute },
                new object[] { "eteindre", "", Page.Eteindre },
                new object[] { "eteindre-lettre-ouverte", "ouvert", Page.Eteindre },
                new object[] { "extinction", "", Page.Arret },
                new object[] { "mes-mails", "courrier", Page.Courrier },
                new object[] { "lire-un-mail", "mail", Page.Mail },
                new object[] { "lien-dans-un-mail", "lien", Page.Question },
                new object[] { "ecrire-un-mail", "ecrire", Page.Ecrire },
                new object[] { "mail-parti", "mailparti", Page.Ecrire },
                new object[] { "mon-carnet", "carnet", Page.Carnet },
                new object[] { "choisir-dans-le-carnet", "choisir", Page.Carnet },
                new object[] { "une-personne", "personne", Page.Personne },
                new object[] { "ajouter-quelqu-un", "fiche", Page.Fiche },
                new object[] { "aller-sur-windows", "windows", Page.Question },
                new object[] { "apprendre", "", Page.Apprendre },
                new object[] { "apprendre-un-theme", "theme:base", Page.Apprendre },
                new object[] { "apprendre-les-jeux", "theme:jeux", Page.Apprendre },
                new object[] { "lecon-lire", "lecon:clavier:9", Page.Lecon },
                new object[] { "lecon-geste", "lecon:souris:10", Page.Lecon },
                new object[] { "lecon-ecrire", "lecon:clavier:10", Page.Lecon },
                new object[] { "lecon-fenetre", "lecon:fenetres:3", Page.Lecon },
                new object[] { "lecon-quiz", "lecon:arnaques:2", Page.Lecon },
                new object[] { "lecon-quiz-reussi", "lecon:arnaques:3:reussie", Page.Lecon },
                new object[] { "jeu-ou-est-ce", "lecon:jeu-ou:1:exemple", Page.Lecon },
                new object[] { "jeu-trier", "lecon:jeu-arnaque:1:exemple", Page.Lecon },
                new object[] { "jeu-puzzle", "lecon:jeu-puzzles:2:exemple", Page.Lecon },
                new object[] { "lecon-dans-windows", "lecon:fenetres:8", Page.Lecon } };
            using (FenetreAccueil ecran = new FenetreAccueil(reglages))
            {
                ecran.PreparerCaptures();
                foreach (object[] e in ecrans)
                {
                    ecran.PreparerEtat((string)e[1]);
                    using (Bitmap image = ecran.Photographier((Page)e[2], largeur, hauteur))
                        image.Save(Path.Combine(dossier, e[0] + ".png"), ImageFormat.Png);
                }
                ecran.PreparerEtat("");
                using (Bitmap image = ecran.PhotographierGuide("fenetres", 8)) image.Save(Path.Combine(dossier, "guide-windows.png"), ImageFormat.Png);
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "--toutes-les-lecons") >= 0)   // relecture de toutes les étapes
                    foreach (ModuleLecon m in Lecons.Modules)
                        for (int n = 1; n <= m.etapes.Count; n++)
                        {
                            ecran.PreparerEtat("lecon:" + m.id + ":" + n);
                            using (Bitmap image = ecran.Photographier(Page.Lecon, largeur, hauteur)) image.Save(Path.Combine(dossier, "lecon-" + m.id + "-" + n.ToString("00") + ".png"), ImageFormat.Png);
                            if (m.etapes[n - 1].type != "jeu") continue;
                            foreach (string etat in new string[] { "exemple", "reussie" })
                            {
                                ecran.PreparerEtat("lecon:" + m.id + ":" + n + ":" + etat);
                                using (Bitmap image = ecran.Photographier(Page.Lecon, largeur, hauteur)) image.Save(Path.Combine(dossier, "lecon-" + m.id + "-" + n.ToString("00") + "-" + etat + ".png"), ImageFormat.Png);
                            }
                        }
            }
            File.WriteAllLines(Path.Combine(dossier, "textes-reduits.txt"), Reduits.ToArray(), System.Text.Encoding.UTF8);
            Echelle.EcranEssai = new Size(largeur, hauteur - 48);   // sans la barre des tâches
            using (FenetreCode fenetre = new FenetreCode()) Photographier(fenetre, Path.Combine(dossier, "reglages-code.png"));
            using (FenetreReglages fenetre = new FenetreReglages(reglages)) Photographier(fenetre, Path.Combine(dossier, "reglages.png"));
            using (FenetreCompte fenetre = new FenetreCompte("Françoise Exemple")) Photographier(fenetre, Path.Combine(dossier, "reglages-messagerie.png"));
            using (FenetrePages fenetre = new FenetrePages()) Photographier(fenetre, Path.Combine(dossier, "reglages-pages.png"));
            using (BoutonAccueil bouton = new BoutonAccueil(null))
            using (Bitmap image = new Bitmap(bouton.Width, bouton.Height))
            {
                bouton.DrawToBitmap(image, new Rectangle(0, 0, bouton.Width, bouton.Height));
                image.Save(Path.Combine(dossier, "bouton-accueil.png"), ImageFormat.Png);
            }
        }

        // Fenêtre classique : affichée hors de l'écran, le temps de la photographier avec tous ses contrôles.
        static void Photographier(Form fenetre, string fichier)
        {
            fenetre.StartPosition = FormStartPosition.Manual;
            fenetre.Location = new Point(-5000, -5000);
            fenetre.ShowInTaskbar = false;
            fenetre.Show();
            Application.DoEvents();
            using (Bitmap image = new Bitmap(fenetre.Width, fenetre.Height))
            {
                fenetre.DrawToBitmap(image, new Rectangle(0, 0, fenetre.Width, fenetre.Height));
                image.Save(fichier, ImageFormat.Png);
            }
        }
    }
}
