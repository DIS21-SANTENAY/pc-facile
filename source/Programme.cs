// PC Facile, par DIS21 : un écran d'accueil simple pour les personnes qui ont du mal avec l'ordinateur.
//
//   PcFacile.exe                       lancement normal
//   PcFacile.exe --demo                démonstration : réglages, papiers et photos inventés ; rien n'est ouvert,
//                                      fermé, imprimé, envoyé ni enregistré ; Alt+F4 ferme le programme
//   PcFacile.exe --captures DOSSIER    enregistre une image de chaque écran dans DOSSIER, puis s'arrête
//                --format L H T        ... en L x H pixels, avec la taille de texte T (0, 1 ou 2)
//                --echelle 150         ... fenêtres de réglages comme sur un Windows réglé à 150 %
//                --toutes-les-lecons   ... et une image de chaque étape des leçons
//   PcFacile.exe --demarrage           lancé par Windows à l'ouverture de session (Depart.cs)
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
        public const string Version = "3.3.0";   // trois nombres, comme la Release (v3.2.0) : la mise à jour automatique les compare
        public static bool Demo;
        public static bool AuDemarrage;          // lancé par Windows à l'ouverture de session, pas par un clic
        public static bool Fixe;                 // captures : les jeux gardent toujours le même ordre
        public static readonly System.Collections.Generic.List<string> Reduits = new System.Collections.Generic.List<string>();   // captures : textes qu'il a fallu beaucoup réduire
        static FenetreAccueil accueil;
        static string captures, ouvrir, serveurMaj, lancee;
        static int largeur = 1600, hauteur = 900, taille = -1;

        // Jusqu'à Demarrer, rien ne doit utiliser Windows Forms, long à charger sur un disque lent : l'écran d'attente
        // s'affiche avant, et le programme installé passe la main à une version plus récente sans le charger du tout.
        [STAThread]
        static void Main(string[] args)
        {
            Bibliotheques.Preparer();   // avant tout : les écrans des mails ont besoin de MailKit
            LireArguments(args);
            if (captures == null)
            {
                string nom = NomUnique();
                if (serveurMaj != null && Reglages.DossierEssai != null) MiseAJourProgramme.PourEssai(serveurMaj);
                if (AuDemarrage)
                {
                    // Pas dans une version lancée par le programme installé (--lancee) : il compterait un démarrage raté.
                    if (lancee == null && !Demo && Reglages.DossierEssai == null && (Demarrage.Desactive() || Demarrage.DejaQuitte())) return;
                    if (DejaOuvert(nom)) return;   // le second lancement de Windows, en secours, n'a plus rien à faire
                    try { System.Diagnostics.Process.GetCurrentProcess().PriorityClass = System.Diagnostics.ProcessPriorityClass.AboveNormal; } catch { }   // rendue une fois l'accueil affiché
                }
                if (lancee == null && (AuDemarrage || !Demo) && !DejaOuvert(nom)) EcranAttente.Montrer(AuDemarrage ? 0 : 700);
                if (MiseAJourProgramme.Relayer(nom, args)) return;   // une version plus récente, rangée à côté, a pris la main
            }
            Demarrer(args);
        }

        static bool DejaOuvert(string nom)
        {
            Mutex deja;
            try { if (!Mutex.TryOpenExisting(@"Local\" + nom, out deja)) return false; } catch { return false; }
            deja.Dispose();
            return true;
        }

        static string NomUnique()
        {
            return Reglages.DossierEssai != null ? "DIS21-PcFacile-Essai-" + Reglages.DossierEssai.ToLowerInvariant().GetHashCode().ToString("x8") : Demo ? "DIS21-PcFacile-Demo" : "DIS21-PcFacile";   // un essai par dossier : ils peuvent tourner ensemble
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static void LireArguments(string[] args)
        {
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].ToLowerInvariant();
                if (a == "--demo") Demo = true;
                else if (a == Demarrage.Argument) AuDemarrage = true;
                else if (a == "--captures" && i + 1 < args.Length) { Demo = Fixe = true; captures = args[++i]; }
                else if (a == "--ouvrir" && i + 1 < args.Length) ouvrir = args[++i];
                else if (a == "--sans-internet") Connexion.Coupee = true;
                else if (a == "--fixe") Fixe = true;
                else if (a == "--essai-maj" && i + 1 < args.Length) serveurMaj = args[++i];
                else if (a == "--lancee" && i + 1 < args.Length) lancee = args[++i];   // par le programme installé, qui attend que l'accueil s'affiche
                else if (a == "--dossier" && i + 1 < args.Length) Reglages.DossierEssai = Path.GetFullPath(args[++i]);
                else if (a == "--messagerie" && i + 2 < args.Length) { MessagerieEssai(int.Parse(args[++i]), int.Parse(args[++i])); }
                else if (a == "--echelle" && i + 1 < args.Length) EchelleEssai(args[++i]);
                else if (a == "--format" && i + 3 < args.Length) { largeur = int.Parse(args[++i]); hauteur = int.Parse(args[++i]); taille = int.Parse(args[++i]); }
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static void EchelleEssai(string pourCent) { Echelle.Essai = int.Parse(pourCent) / 100f; }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static void MessagerieEssai(int imap, int smtp) { CompteMail.Essai = new CompteMail(); CompteMail.Essai.PourEssai(imap, smtp); }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static void Demarrer(string[] args)
        {
            // Une erreur imprévue ne doit jamais montrer à la personne la fenêtre technique de Windows.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate (object s, ThreadExceptionEventArgs e)
            {
                Journal.Noter("erreur : " + e.Exception);
                if (accueil != null) accueil.ApresErreur();
            };
            AppDomain.CurrentDomain.UnhandledException += delegate (object s, UnhandledExceptionEventArgs e)
            {
                MiseAJourProgramme.EnPanne = true;   // cette version ne doit plus se dire en bonne santé
                Journal.Noter("erreur fatale : " + e.ExceptionObject);
                // Sans attendre Windows, qui peut mettre longtemps à la refermer : la version précédente prend la suite plus vite.
                System.Diagnostics.Process.GetCurrentProcess().Kill();
            };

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
            string nom = NomUnique();
            bool premier;
            using (Mutex unique = new Mutex(true, @"Local\" + nom, out premier))
            {
                if (!premier)
                {
                    EcranAttente.Fermer();
                    try { if (!AuDemarrage) EventWaitHandle.OpenExisting(@"Local\" + nom + "-Montrer").Set(); } catch { }
                    return;
                }
                if (Demo) Exemples.Preparer();
                Reglages reglages = Demo ? Reglages.Demonstration() : Reglages.Charger();
                if (taille >= 0 && Demo) reglages.Taille = taille;
                Moteur.SansUblock = !reglages.BloqueurPub || Array.IndexOf(args, "--sans-ublock") >= 0;   // --sans-ublock : essais de comparaison
                Moteur.Preparer();   // navigateur intégré, préparé pendant que l'accueil s'affiche ; sinon, Internet s'ouvre dans le navigateur habituel
                // uBlock se met à jour seul une fois par semaine ; --maj-ublock vérifie tout de suite (essais),
                // --maj-ublock-tout télécharge même une version plus ancienne que celle en service (essais).
                if (!Moteur.SansUblock)
                    MiseAJourUblock.Lancer(Array.IndexOf(args, "--maj-ublock") >= 0 || Array.IndexOf(args, "--maj-ublock-tout") >= 0,
                                           Array.IndexOf(args, "--maj-ublock-tout") >= 0);

                using (EventWaitHandle signal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\" + nom + "-Montrer"))
                {
                    accueil = new FenetreAccueil(reglages);
                    accueil.Shown += delegate { accueil.BeginInvoke(new MethodInvoker(Affiche)); };
                    accueil.FormClosed += delegate { MiseAJourProgramme.Confirmer(); };
                    MiseAJourProgramme.Surveiller(reglages);
                    if (ouvrir != null) accueil.Shown += delegate { accueil.OuvrirAuDemarrage(ouvrir); };
                    System.Diagnostics.Stopwatch depuis = System.Diagnostics.Stopwatch.StartNew();
                    Thread ecoute = new Thread(delegate ()
                    {
                        while (true)
                        {
                            signal.WaitOne();
                            // Dans les premières minutes, une version 3.1 installée relance PC Facile sans --demarrage : la page ouverte reste.
                            try { if (accueil.IsHandleCreated) accueil.Montrer(AuDemarrage && depuis.Elapsed.TotalMinutes < 4); } catch { }
                        }
                    });
                    ecoute.IsBackground = true;
                    ecoute.Start();
                    Application.Run(accueil);
                }
            }
        }

        // L'accueil est dessiné : l'écran d'attente s'en va, et ce qui n'était pas pressé se prépare.
        static void Affiche()
        {
            accueil.Update();
            EcranAttente.Fermer();
            MiseAJourProgramme.AccueilAffiche(lancee);
            accueil.PreparerLaSuite();
            if (!AuDemarrage) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    System.Diagnostics.Process moi = System.Diagnostics.Process.GetCurrentProcess();
                    moi.PriorityClass = System.Diagnostics.ProcessPriorityClass.Normal;
                    Journal.Noter("démarrage : accueil affiché " + Demarrage.DepuisOuverture().ToString("0.0") + " s après l'ouverture de session, " + (DateTime.Now - moi.StartTime).TotalSeconds.ToString("0.0") + " s après le lancement");
                }
                catch { }
            });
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
                new object[] { "cours-clavier", "cours", Page.Question },
                new object[] { "cours-imprimer", "cours-imprimer", Page.Question },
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
