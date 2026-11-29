// PC Facile, par DIS21 : un écran d'accueil simple pour les personnes qui ont du mal avec l'ordinateur.
//
//   PcFacile.exe                       lancement normal
//   PcFacile.exe --demo                démonstration : réglages fictifs, rien n'est ouvert, fermé,
//                                      envoyé ni enregistré ; Alt+F4 ferme le programme
//   PcFacile.exe --captures DOSSIER    enregistre une image de chaque écran dans DOSSIER, puis s'arrête
//   PcFacile.exe --ouvrir ADRESSE      ouvre directement cette page dans Internet (essais, avec --demo)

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
[assembly: AssemblyVersion("2.1.0.0")]
[assembly: AssemblyFileVersion("2.1.0.0")]

namespace Dis21.PcFacile
{
    static class Programme
    {
        public static bool Demo;

        [STAThread]
        static void Main(string[] args)
        {
            string captures = null, ouvrir = null;
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].ToLowerInvariant();
                if (a == "--demo") Demo = true;
                else if (a == "--captures" && i + 1 < args.Length) { Demo = true; captures = args[++i]; }
                else if (a == "--ouvrir" && i + 1 < args.Length) ouvrir = args[++i];
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Reglages reglages = Demo ? Reglages.Demonstration() : Reglages.Charger();

            if (captures != null) { Capturer(reglages, captures); return; }
            Moteur.Preparer();
            if (Array.IndexOf(args, "--sans-ublock") >= 0) Moteur.DossierUblock = null;   // essais de comparaison
            // uBlock se met à jour seul une fois par semaine ; --maj-ublock vérifie tout de suite (essais),
            // --maj-ublock-tout télécharge même une version plus ancienne que celle en service (essais).
            if (reglages.BloqueurPub)
                MiseAJourUblock.Lancer(Array.IndexOf(args, "--maj-ublock") >= 0 || Array.IndexOf(args, "--maj-ublock-tout") >= 0,
                                       Array.IndexOf(args, "--maj-ublock-tout") >= 0);   // navigateur intégré : sinon, Internet s'ouvre dans le navigateur habituel

            // Une seule copie à la fois : relancer le programme ramène simplement l'accueil devant.
            string nom = Demo ? "DIS21-PcFacile-Demo" : "DIS21-PcFacile";
            bool premier;
            using (Mutex unique = new Mutex(true, @"Local\" + nom, out premier))
            {
                if (!premier)
                {
                    try { EventWaitHandle.OpenExisting(@"Local\" + nom + "-Montrer").Set(); } catch { }
                    return;
                }
                using (EventWaitHandle signal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\" + nom + "-Montrer"))
                {
                    FenetreAccueil accueil = new FenetreAccueil(reglages);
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

        static void Capturer(Reglages reglages, string dossier)
        {
            Directory.CreateDirectory(dossier);
            using (FenetreAccueil accueil = new FenetreAccueil(reglages))
            {
                string[] noms = { "accueil", "internet", "appeler-dis21", "etre-rappele", "doute", "eteindre" };
                Page[] pages = { Page.Accueil, Page.Internet, Page.Aide, Page.Rappel, Page.Doute, Page.Eteindre };
                for (int i = 0; i < pages.Length; i++)
                    using (Bitmap image = accueil.Photographier(pages[i], 1600, 900))
                        image.Save(Path.Combine(dossier, noms[i] + ".png"), ImageFormat.Png);
                using (Bitmap image = accueil.Photographier(Page.Accueil, 1280, 1024))
                    image.Save(Path.Combine(dossier, "accueil-ecran-carre.png"), ImageFormat.Png);
            }
            using (FenetreReglages fenetre = new FenetreReglages(reglages))
            {
                // Affichée hors de l'écran, le temps de la photographier avec tous ses contrôles.
                fenetre.StartPosition = FormStartPosition.Manual;
                fenetre.Location = new Point(-5000, -5000);
                fenetre.ShowInTaskbar = false;
                fenetre.Show();
                Application.DoEvents();
                using (Bitmap image = new Bitmap(fenetre.Width, fenetre.Height))
                {
                    fenetre.DrawToBitmap(image, new Rectangle(0, 0, fenetre.Width, fenetre.Height));
                    image.Save(Path.Combine(dossier, "reglages.png"), ImageFormat.Png);
                }
            }
            using (BoutonAccueil bouton = new BoutonAccueil(null))
            using (Bitmap image = new Bitmap(bouton.Width, bouton.Height))
            {
                bouton.DrawToBitmap(image, new Rectangle(0, 0, bouton.Width, bouton.Height));
                image.Save(Path.Combine(dossier, "bouton-accueil.png"), ImageFormat.Png);
            }
        }
    }
}
