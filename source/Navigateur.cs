// Le navigateur intégré de PC Facile (moteur WebView2) et ses protections :
//   - publicités bloquées (liste de domaines intégrée, plus bloquer.txt dans le dossier des réglages)
//     et emplacements publicitaires masqués, protection renforcée contre le pistage ;
//   - bandeaux de cookies refusés automatiquement (« Tout refuser », « Continuer sans accepter ») ;
//   - pas de fenêtre surgissante : un lien qui veut ouvrir une fenêtre s'ouvre à la place ;
//   - notifications, localisation, presse-papiers refusés ; caméra et micro réservés aux sites de visio ;
//   - programmes téléchargés (.exe, .msi, scripts...) bloqués ;
//   - messages en rafale (fausses alertes) coupés au troisième ;
//   - liens qui veulent lancer un programme du poste bloqués ;
//   - pas de clic droit, pas d'outils de développement, filtre SmartScreen actif.
// La barre de PC Facile (Accueil, J'ai un doute...) reste toujours visible au-dessus de la page :
// une fausse alerte en plein écran ne peut pas la cacher.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Drawing;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Dis21.PcFacile
{
    class Navigateur
    {
        static readonly string[] Dangereux = {
            ".exe", ".msi", ".msix", ".msixbundle", ".appx", ".appinstaller", ".application", ".bat", ".cmd", ".com",
            ".scr", ".pif", ".cpl", ".dll", ".ps1", ".psm1", ".vbs", ".vbe", ".js", ".jse", ".wsf", ".wsh", ".hta",
            ".jar", ".lnk", ".url", ".reg", ".iso", ".img", ".vhd", ".vhdx", ".apk", ".msp", ".scf", ".inf" };

        // Sites de visio : les seuls à qui la caméra et le micro sont accordés.
        static readonly string[] SitesVisio = {
            "web.whatsapp.com", "meet.jit.si", "meet.google.com", "teams.microsoft.com", "teams.live.com", "zoom.us", "whereby.com" };

        // Emplacements publicitaires courants, masqués dans les pages (Google, Taboola, Outbrain...).
        const string MasquerPubs =
            "(function(){try{var s=document.createElement('style');s.textContent='" +
            "#tads,#tadsb,#bottomads,[data-text-ad],.adsbygoogle,ins.adsbygoogle,[id^=\"google_ads_iframe\"]," +
            "[id^=\"div-gpt-ad\"],[id^=\"taboola-\"],.trc_related_container,.OUTBRAIN,.ob-widget,[data-widget-id^=\"AR_\"]" +
            "{display:none!important}';(document.head||document.documentElement).appendChild(s);}catch(e){}})();";

        // Bandeaux de cookies : le script cherche, dans un bandeau de consentement reconnu, le bouton
        // « Tout refuser » ou « Continuer sans accepter » et clique dessus (dans la page et dans ses
        // cadres, pendant les 20 premières secondes). Les petites barres d'information sans bouton de
        // refus sont simplement masquées. Rien n'est jamais accepté à la place de la personne.
        const string RefuserCookies = @"(function(){
if (window.__pcfacileCookies) return; window.__pcfacileCookies = true;
var BANDEAU = /cookie|consent|cmp|didomi|onetrust|gdpr|rgpd|privacy|tarteaucitron|axeptio|sp_message|qc-cmp|usercentrics|cybot|sirdata|truste|osano|iubenda|klaro/i;
var REFUS = ['toutrefuser','refusertout','refuser','jerefuse','refuseretfermer','refusertouslescookies','refuserlescookies','toutrejeter','rejeter','nonmerci',
  'continuersansaccepter','continuersansaccepterlescookies','continuersansconsentir','uniquementlesnecessaires','necessairesuniquement',
  'rejectall','reject','decline','declineall','continuewithoutaccepting','onlynecessary','necessaryonly'];
var MASQUER = '#cookie-law-info-bar,.cc-window,#cookie-notice,#cookiescript_injected,.cookie-notice-container{display:none!important}';
function norm(s){ return (s||'').toLowerCase().normalize('NFD').replace(/[̀-ͯ]/g,'').replace(/[^a-z]/g,''); }
var h = location.hostname;
var pageConsent = /(^|\.)consent\.(google|youtube)\./.test(h) || /privacy-mgmt|sourcepoint|didomi|onetrust|cookielaw|quantcast|consensu|cookiebot|usercentrics/.test(h);
var google = /(^|\.)(google|youtube)\.[a-z.]+$/.test(h);
function dansBandeau(el){
  if (pageConsent) return true;
  for (var n = el; n && n !== document.documentElement; n = n.parentElement){
    var t = (n.id||'') + ' ' + (typeof n.className === 'string' ? n.className : '') + ' ' + ((n.getAttribute && n.getAttribute('aria-label'))||'');
    if (BANDEAU.test(t)) return true;
    if (google && n.getAttribute && n.getAttribute('role') === 'dialog') return true;
  }
  return false;
}
function visible(el){ var r = el.getBoundingClientRect(); return r.width > 0 && r.height > 0; }
var fait = false;
function essayer(){
  if (fait || !document.body) return;
  var els = document.querySelectorAll('button,a,[role=button],input[type=button],input[type=submit],span[class*=without],span[class*=disagree]');
  for (var i = 0; i < els.length; i++){
    var el = els[i];
    var t = norm(el.innerText || el.value || el.getAttribute('aria-label') || el.title);
    if (!t || t.length > 45 || REFUS.indexOf(t) < 0 || !visible(el) || !dansBandeau(el)) continue;
    fait = true;
    el.click();
    try { window.chrome.webview.postMessage('pcfacile:cookies'); } catch(e) {}
    return;
  }
}
var debut = Date.now(), minuteur = null;
function planifier(){ if (fait || minuteur || Date.now() - debut > 20000) return; minuteur = setTimeout(function(){ minuteur = null; essayer(); }, 250); }
function demarrer(){
  try { var s = document.createElement('style'); s.textContent = MASQUER; (document.head||document.documentElement).appendChild(s); } catch(e) {}
  essayer();
  try { new MutationObserver(planifier).observe(document.documentElement, { childList: true, subtree: true }); } catch(e) {}
  var n = 0, iv = setInterval(function(){ essayer(); if (fait || ++n > 20) clearInterval(iv); }, 1000);
}
if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', demarrer); else demarrer();
})();";

        readonly WebView2 vue = new WebView2();
        readonly Reglages reglages;
        readonly HashSet<string> pubs;
        readonly List<DateTime> dialogues = new List<DateTime>();
        string adresseEnAttente;
        bool pret;

        public int Bloquees, CookiesRefuses;
        public event Action<string> Message;   // texte à montrer dans la barre de PC Facile
        public event MethodInvoker Change;     // titre, adresse ou historique modifiés
        public event Action<string> Echec;     // le moteur n'a pas démarré : adresse à ouvrir autrement

        // Le chargeur de WebView2 est dans le dossier préparé par Moteur ; renvoie vrai si le moteur
        // d'Edge (WebView2 Runtime) est présent sur le poste.
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool Initialiser(string dossierChargeur)
        {
            CoreWebView2Environment.SetLoaderDllFolderPath(dossierChargeur);
            return !string.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString());
        }

        public Navigateur(Reglages r)
        {
            reglages = r;
            pubs = r.BloqueurPub ? ChargerPubs() : new HashSet<string>();
            vue.Visible = false;
            vue.DefaultBackgroundColor = Color.White;
            vue.CoreWebView2InitializationCompleted += Initialise;
        }

        // Environnement créé à la main : c'est le seul moyen d'autoriser les extensions (uBlock).
        // Les données (connexions, mots de passe) sont gardées d'une fois sur l'autre.
        public async void Demarrer()
        {
            try
            {
                CoreWebView2EnvironmentOptions options = new CoreWebView2EnvironmentOptions();
                options.Language = "fr-FR";   // uBlock active ainsi la Liste FR de lui-même
                options.AreBrowserExtensionsEnabled = UblockVoulu;
                CoreWebView2Environment environnement = await CoreWebView2Environment.CreateAsync(null, Moteur.DossierDonnees, options);
                await vue.EnsureCoreWebView2Async(environnement);
            }
            catch
            {
                if (!pret && Echec != null) Echec(adresseEnAttente);
            }
        }

        bool UblockVoulu { get { return reglages.BloqueurPub && Moteur.DossierUblock != null; } }
        string idUblock;
        public bool UblockActif { get { return idUblock != null; } }

        // Installe uBlock Origin Lite dans le profil du navigateur, ou le remplace par la version
        // rangée dans ce programme si elle a changé (repère : ublock-installe.txt).
        async System.Threading.Tasks.Task ChargerUblock(CoreWebView2 c)
        {
            if (!UblockVoulu) return;
            try
            {
                string repere = Path.Combine(Moteur.DossierDonnees, "ublock-installe.txt");
                string installe = File.Exists(repere) ? File.ReadAllText(repere).Trim() : "";
                CoreWebView2BrowserExtension trouve = null;
                foreach (CoreWebView2BrowserExtension x in await c.Profile.GetBrowserExtensionsAsync())
                    if (x.Name.IndexOf("uBlock", StringComparison.OrdinalIgnoreCase) >= 0) trouve = x;
                if (trouve != null && installe != Moteur.VersionUblockActive) { await trouve.RemoveAsync(); trouve = null; }
                if (trouve == null)
                {
                    trouve = await c.Profile.AddBrowserExtensionAsync(Moteur.DossierUblock);
                    Directory.CreateDirectory(Moteur.DossierDonnees);
                    File.WriteAllText(repere, Moteur.VersionUblockActive);
                }
                if (!trouve.IsEnabled) await trouve.EnableAsync(true);
                idUblock = trouve.Id;
                Prevenir();
            }
            catch (Exception ex)
            {
                idUblock = null;
                System.Diagnostics.Debug.WriteLine("uBlock : " + ex.Message);
            }
        }

        // Page de réglages d'uBlock (pour le technicien).
        public void OuvrirReglagesUblock()
        {
            if (idUblock != null) vue.CoreWebView2.Navigate("chrome-extension://" + idUblock + "/dashboard.html");
            else Dire("uBlock n'est pas chargé dans ce navigateur.");
        }

        public Control Vue { get { return vue; } }
        public bool PeutRevenir { get { return pret && vue.CoreWebView2.CanGoBack; } }
        public string Titre { get { return pret ? vue.CoreWebView2.DocumentTitle : ""; } }

        public string Site
        {
            get
            {
                Uri u;
                if (!pret || !Uri.TryCreate(vue.CoreWebView2.Source, UriKind.Absolute, out u) || !u.Scheme.StartsWith("http")) return "";
                string h = u.Host;
                return h.StartsWith("www.") ? h.Substring(4) : h;
            }
        }

        public void Aller(string adresse)
        {
            if (adresse == "pcfacile:ublock")   // réglages d'uBlock (technicien, essais)
            {
                if (pret) OuvrirReglagesUblock(); else adresseEnAttente = adresse;
                return;
            }
            if (!pret) { adresseEnAttente = adresse; return; }
            try { vue.CoreWebView2.Navigate(adresse); }
            catch { Dire("Cette adresse ne s'ouvre pas."); }
        }

        // Un mot ou une phrase : recherche ; quelque chose comme « meteofrance.com » : le site.
        public void Chercher(string texte)
        {
            texte = (texte ?? "").Trim();
            if (texte.Length == 0) return;
            if (texte.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || texte.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) { Aller(texte); return; }
            if (texte.IndexOf(' ') < 0 && texte.IndexOf('.') > 0 && !texte.EndsWith(".")) { Aller("https://" + texte); return; }
            Aller("https://www.google.fr/search?q=" + Uri.EscapeDataString(texte));
        }

        public void Revenir() { if (PeutRevenir) vue.CoreWebView2.GoBack(); }

        public void Vider() { if (pret) vue.CoreWebView2.Navigate("about:blank"); }

        public void Imprimer() { if (pret) vue.CoreWebView2.ShowPrintUI(CoreWebView2PrintDialogKind.Browser); }

        // Taille du texte des pages, en pourcentage, gardée dans les réglages.
        public void Zoomer(int ecart)
        {
            reglages.ZoomInternet = Math.Max(80, Math.Min(250, reglages.ZoomInternet + ecart));
            vue.ZoomFactor = reglages.ZoomInternet / 100.0;
            reglages.Enregistrer();
            Dire("Taille des pages : " + reglages.ZoomInternet + " %");
        }

        void Dire(string texte)
        {
            if (Message != null) Message(texte);
        }

        void Prevenir()
        {
            if (Change != null) Change();
        }

        void Initialise(object sender, CoreWebView2InitializationCompletedEventArgs e)
        {
            if (!e.IsSuccess)
            {
                if (Echec != null) Echec(adresseEnAttente);
                return;
            }
            CoreWebView2 c = vue.CoreWebView2;
            CoreWebView2Settings s = c.Settings;
            s.AreDefaultContextMenusEnabled = false;
            s.AreDevToolsEnabled = false;
            s.IsStatusBarEnabled = false;
            s.AreBrowserAcceleratorKeysEnabled = false;   // pas de Ctrl+N, F12... ; copier et coller restent possibles
            s.AreDefaultScriptDialogsEnabled = false;
            s.IsPasswordAutosaveEnabled = true;
            s.IsGeneralAutofillEnabled = true;
            s.IsReputationCheckingRequired = true;         // SmartScreen
            try { c.Profile.PreferredTrackingPreventionLevel = CoreWebView2TrackingPreventionLevel.Strict; } catch { }
            vue.ZoomFactor = reglages.ZoomInternet / 100.0;

            c.NewWindowRequested += FenetreDemandee;
            c.NavigationStarting += NavigationDemandee;
            c.PermissionRequested += PermissionDemandee;
            c.DownloadStarting += Telechargement;
            c.ScriptDialogOpening += DialogueDemande;
            c.DocumentTitleChanged += delegate { Prevenir(); };
            c.SourceChanged += delegate { Prevenir(); };
            c.HistoryChanged += delegate { Prevenir(); };
            c.ProcessFailed += delegate { Dire("La page a eu un problème. Touchez Accueil puis rouvrez Internet."); };
            if (reglages.RefusCookies)
            {
                c.AddScriptToExecuteOnDocumentCreatedAsync(RefuserCookies);
                c.WebMessageReceived += delegate (object o, CoreWebView2WebMessageReceivedEventArgs m)
                {
                    string texte;
                    try { texte = m.TryGetWebMessageAsString(); } catch { return; }
                    if (texte == "pcfacile:cookies") { CookiesRefuses++; Dire("Cookies refusés pour vous sur ce site."); }
                };
            }
            if (pubs.Count > 0)
            {
                c.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All, CoreWebView2WebResourceRequestSourceKinds.All);
                c.WebResourceRequested += RequeteWeb;
                c.AddScriptToExecuteOnDocumentCreatedAsync(MasquerPubs);
            }

            Terminer(c);
        }

        // uBlock d'abord, pour que la première page soit déjà filtrée.
        async void Terminer(CoreWebView2 c)
        {
            await ChargerUblock(c);
            pret = true;
            if (adresseEnAttente != null) { string a = adresseEnAttente; adresseEnAttente = null; Aller(a); }
        }

        // ------------------------------------------------------------ protections

        bool Bloque(string adresse)
        {
            if (pubs.Count == 0) return false;
            Uri u;
            if (!Uri.TryCreate(adresse, UriKind.Absolute, out u) || u.HostNameType != UriHostNameType.Dns) return false;
            string h = u.Host.ToLowerInvariant();
            while (true)
            {
                if (pubs.Contains(h)) return true;
                int point = h.IndexOf('.');
                if (point < 0) return false;
                h = h.Substring(point + 1);
            }
        }

        void RequeteWeb(object sender, CoreWebView2WebResourceRequestedEventArgs e)
        {
            if (!Bloque(e.Request.Uri)) return;
            Bloquees++;
            e.Response = vue.CoreWebView2.Environment.CreateWebResourceResponse(null, 403, "Bloque", "");
        }

        void FenetreDemandee(object sender, CoreWebView2NewWindowRequestedEventArgs e)
        {
            e.Handled = true;   // jamais de nouvelle fenêtre
            if (Bloque(e.Uri)) { Bloquees++; return; }
            if (e.IsUserInitiated) Aller(e.Uri);
        }

        void NavigationDemandee(object sender, CoreWebView2NavigationStartingEventArgs e)
        {
            Uri u;
            if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out u)) return;
            string schema = u.Scheme.ToLowerInvariant();
            if (schema == "mailto")
            {
                e.Cancel = true;
                if (Programme.Demo) Dire("Mode démonstration : la messagerie s'ouvrirait ici.");
                else { string erreur; Actions.Ouvrir(e.Uri, out erreur); }
                return;
            }
            bool pageUblock = schema == "chrome-extension" && idUblock != null && u.Host == idUblock;   // réglages, page de blocage
            if (schema != "http" && schema != "https" && schema != "about" && schema != "data" && schema != "blob" && !pageUblock)
            {
                e.Cancel = true;
                Dire("Ce lien voulait lancer un programme de l'ordinateur : bloqué par sécurité.");
                return;
            }
            if (Bloque(e.Uri))
            {
                e.Cancel = true;
                Bloquees++;
                Dire("Publicité bloquée.");
            }
        }

        void PermissionDemandee(object sender, CoreWebView2PermissionRequestedEventArgs e)
        {
            bool visio = false;
            if (e.PermissionKind == CoreWebView2PermissionKind.Camera || e.PermissionKind == CoreWebView2PermissionKind.Microphone)
            {
                Uri u;
                if (Uri.TryCreate(e.Uri, UriKind.Absolute, out u))
                    foreach (string site in SitesVisio)
                        if (u.Host.Equals(site, StringComparison.OrdinalIgnoreCase) || u.Host.EndsWith("." + site, StringComparison.OrdinalIgnoreCase)) visio = true;
            }
            e.State = visio ? CoreWebView2PermissionState.Allow : CoreWebView2PermissionState.Deny;
        }

        void Telechargement(object sender, CoreWebView2DownloadStartingEventArgs e)
        {
            string nom = Path.GetFileName(e.ResultFilePath);
            string extension = Path.GetExtension(e.ResultFilePath).ToLowerInvariant();
            if (Array.IndexOf(Dangereux, extension) >= 0)
            {
                e.Cancel = true;
                Dire("Fichier bloqué par sécurité : « " + nom + " ». En cas de besoin, appelez DIS21.");
                return;
            }
            if (Programme.Demo)
            {
                e.Cancel = true;
                Dire("Mode démonstration : « " + nom + " » n'est pas enregistré.");
                return;
            }
            e.Handled = true;   // pas de volet de téléchargement d'Edge
            Dire("« " + nom + " » est enregistré dans Téléchargements.");
        }

        // Messages des pages (alerte, confirmation). Une page qui en enchaîne plusieurs est
        // presque toujours une arnaque : au-delà de deux en trente secondes, ils sont coupés.
        void DialogueDemande(object sender, CoreWebView2ScriptDialogOpeningEventArgs e)
        {
            CoreWebView2Deferral attente = e.GetDeferral();
            vue.BeginInvoke(new MethodInvoker(delegate
            {
                try { Repondre(e); }
                catch { }
                finally { attente.Complete(); }
            }));
        }

        void Repondre(CoreWebView2ScriptDialogOpeningEventArgs e)
        {
            if (e.Kind == CoreWebView2ScriptDialogKind.Beforeunload) { e.Accept(); return; }
            DateTime maintenant = DateTime.Now;
            dialogues.RemoveAll(delegate (DateTime d) { return (maintenant - d).TotalSeconds > 30; });
            dialogues.Add(maintenant);
            if (dialogues.Count > 2 || e.Kind == CoreWebView2ScriptDialogKind.Prompt)
            {
                Dire("Cette page insiste avec des messages : c'est souvent une arnaque. Touchez « J'ai un doute ».");
                return;
            }
            Form fenetre = vue.FindForm();
            string titre = "Message du site " + Site;
            if (e.Kind == CoreWebView2ScriptDialogKind.Confirm)
            {
                if (MessageBox.Show(fenetre, e.Message, titre, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) e.Accept();
            }
            else MessageBox.Show(fenetre, e.Message, titre, MessageBoxButtons.OK, MessageBoxIcon.None);
        }

        // Liste intégrée (pubs.txt), complétée par bloquer.txt dans le dossier des réglages.
        static HashSet<string> ChargerPubs()
        {
            HashSet<string> domaines = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            byte[] octets = Marque.Ressource("pubs.txt");
            List<string> lignes = new List<string>();
            if (octets != null) lignes.AddRange(new UTF8Encoding(false).GetString(octets).Split('\n'));
            try
            {
                string ajouts = Path.Combine(Reglages.Dossier, "bloquer.txt");
                if (!Programme.Demo && File.Exists(ajouts)) lignes.AddRange(File.ReadAllLines(ajouts));
            }
            catch { }
            foreach (string brute in lignes)
            {
                string ligne = brute.Trim().TrimStart('﻿').ToLowerInvariant();
                if (ligne.Length == 0 || ligne.StartsWith("#")) continue;
                if (ligne.StartsWith("www.")) ligne = ligne.Substring(4);
                domaines.Add(ligne);
            }
            return domaines;
        }
    }
}
