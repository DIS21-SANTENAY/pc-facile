// Le navigateur intégré de PC Facile (moteur WebView2).
//
// Rien de ce que la personne a commencé ne doit se perdre :
//   - chaque bouton de l'accueil a son « espace » : La météo ne remplace pas la page des impôts ;
//   - un lien qui ouvre une fenêtre, une recherche ou une page gardée s'empile par-dessus la page en
//     cours ; « Page précédente » y ramène telle qu'elle était ;
//   - une page qui demande à ne pas être quittée (formulaire commencé) est écoutée.
// Et ses protections :
//   - publicités bloquées (uBlock Origin Lite, liste intégrée, bloquer.txt dans le dossier des réglages)
//     et emplacements publicitaires masqués, protection renforcée contre le pistage ;
//   - bandeaux de cookies refusés automatiquement (« Tout refuser », « Continuer sans accepter ») ;
//   - fenêtres surgissantes non demandées refusées ;
//   - notifications, localisation, presse-papiers refusés ; caméra et micro réservés aux sites de visio ;
//   - programmes téléchargés (.exe, .msi, scripts...) bloqués ;
//   - messages en rafale (fausses alertes) : au troisième, la page « J'ai un doute » s'ouvre ;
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
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Dis21.PcFacile
{
    // Une page ouverte.
    class Vue
    {
        public readonly WebView2 Controle = new WebView2();
        public string Espace = "";
        public bool Prete;                  // moteur prêt et protections en place
        public bool Contenu;                // quelque chose est arrivé à l'écran
        public bool EnChargement;
        public DateTime Debut = DateTime.Now;
        public string Attente;              // adresse demandée avant que le moteur soit prêt
        public string Derniere = "";        // dernière adresse demandée
        public string EnPanne;              // null, "reseau" ou "certificat"
        public double ZoomPapier = 1;
        public string FichierPermis;        // seul fichier du poste que cette vue a le droit de montrer
        public bool Liberee, Filtree, Imprime;
        public Action<bool> Reponse;        // question du site restée sans réponse
        public bool PageErreur;             // le moteur affiche sa propre page d'erreur
        public bool Saisie;                 // la personne a commencé à écrire dans la page
        public MailOuvert Mail;             // cette vue montre un mail, sans script ni image venue d'Internet
        public readonly string Jeton = Guid.NewGuid().ToString("N");   // reconnaît les messages de notre script
        public DateTime DernierDepart, DerniereRelance;
        public readonly List<DateTime> Dialogues = new List<DateTime>();
    }

    class Navigateur
    {
        const int MaximumVues = 5;          // pages empilées par espace : au-delà, on libère la mémoire

        static readonly string[] Dangereux = {
            ".exe", ".msi", ".msix", ".msixbundle", ".appx", ".appinstaller", ".application", ".bat", ".cmd", ".com",
            ".scr", ".pif", ".cpl", ".dll", ".ps1", ".psm1", ".vbs", ".vbe", ".js", ".jse", ".wsf", ".wsh", ".hta",
            ".jar", ".lnk", ".url", ".reg", ".iso", ".img", ".vhd", ".vhdx", ".apk", ".msp", ".scf", ".inf",
            ".docm", ".dotm", ".xlsm", ".xltm", ".xlam", ".xll", ".pptm", ".potm", ".ppam", ".one", ".chm", ".msc", ".gadget", ".rdp",
            ".library-ms", ".search-ms", ".settingcontent-ms", ".diagcab", ".theme", ".ace" };

        // Sites de visio : les seuls à qui la caméra et le micro sont accordés.
        static readonly string[] SitesVisio = {
            "web.whatsapp.com", "meet.jit.si", "meet.google.com", "teams.microsoft.com", "teams.live.com", "zoom.us", "whereby.com" };

        // Emplacements publicitaires courants, masqués dans les pages (Google, Taboola, Outbrain...).
        const string MasquerPubs =
            "(function(){try{var s=document.createElement('style');s.textContent='" +
            "#tads,#tadsb,#bottomads,[data-text-ad],.adsbygoogle,ins.adsbygoogle,[id^=\"google_ads_iframe\"]," +
            "[id^=\"div-gpt-ad\"],[id^=\"taboola-\"],.trc_related_container,.OUTBRAIN,.ob-widget,[data-widget-id^=\"AR_\"]" +
            "{display:none!important}';(document.head||document.documentElement).appendChild(s);}catch(e){}})();";

        // Un numéro de téléphone ou une adresse de courrier n'est pas une autre page : sans ce script, un
        // formulaire commencé demanderait « voulez-vous vraiment quitter ? » pour un simple numéro. Il
        // signale aussi qu'elle a commencé à écrire. Le jeton, propre à chaque vue, reste inconnu des sites.
        const string SuivreLaPage = @"(function(){
if (window !== window.top || !window.chrome || !window.chrome.webview) return;
var envoyer = window.chrome.webview.postMessage.bind(window.chrome.webview), saisie = false;
document.addEventListener('click', function(e){
  var a = e.isTrusted && e.target && e.target.closest ? e.target.closest('a[href]') : null;
  if (!a || !/^(tel|mailto):/i.test(a.href)) return;
  e.preventDefault();
  envoyer('JETON:' + a.href);
}, true);
document.addEventListener('input', function(e){
  var t = e.target;
  if (!e.isTrusted || saisie || !t || t.type === 'search' || t.type === 'password' || (t.closest && t.closest('[role=search]'))) return;
  saisie = true; envoyer('JETON:saisie');
}, true);
document.addEventListener('submit', function(e){ if (e.isTrusted) { saisie = false; envoyer('JETON:envoye'); } }, true);
})();";

        // Hébergeurs où n'importe qui fabrique une page : le nom montré garde celui de la page.
        static readonly string[] Hebergeurs = {
            "free.fr", "web.app", "firebaseapp.com", "github.io", "blogspot.com", "blogspot.fr", "pages.dev", "workers.dev", "vercel.app", "netlify.app",
            "wixsite.com", "weebly.com", "wordpress.com", "over-blog.com", "e-monsite.com", "jimdofree.com", "jimdosite.com", "webnode.fr", "webnode.page",
            "myshopify.com", "azurewebsites.net", "windows.net", "amazonaws.com", "cloudfront.net", "herokuapp.com", "glitch.me", "godaddysites.com",
            "square.site", "sites.google.com", "docs.google.com", "drive.google.com", "forms.gle", "orange-business.com", "pagesperso-orange.fr" };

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

        readonly Control fenetre;
        readonly Reglages reglages;
        readonly HashSet<string> pubs;
        readonly Dictionary<string, List<Vue>> espaces = new Dictionary<string, List<Vue>>();
        readonly List<Vue> aLiberer = new List<Vue>();                       // vues retirées dont un téléchargement ou une impression dure encore
        readonly Dictionary<CoreWebView2DownloadOperation, Vue> telechargements = new Dictionary<CoreWebView2DownloadOperation, Vue>();
        Task<CoreWebView2Environment> environnement;
        Task ublock;
        bool visible;
        Rectangle zone;

        public string EspaceActif = "";
        public event Action<string, bool> Message;            // texte pour la barre ; vrai : reste jusqu'au prochain clic
        public event MethodInvoker Change;                    // adresse, chargement ou page affichée modifiés
        public event Action<string, string> Echec;            // le moteur n'a pas démarré : espace, adresse
        public event Action<string> Panne;                    // la page affichée ne s'ouvre pas : "reseau" ou "certificat"
        public event Action<string, string> MoteurArrete;     // le moteur d'Edge s'est arrêté : espace, adresse
        public event Action<string, string, bool, Action<bool>> MessageDuSite;   // site, texte, oui ou non attendu, réponse
        public event Action<string, Action<bool>> QuitterPage;                   // la page demande à ne pas être quittée
        public event MethodInvoker Insistance;                // messages en rafale
        public event Action<string, string, bool> PapierArrive;   // chemin du fichier téléchargé, site, page encore devant
        public event Action<string> LienDuPapier;             // lien cliqué dans un papier : à ouvrir dans Internet
        public event Action<string> LienDuMail;               // lien cliqué dans un mail
        public event MethodInvoker PapierPerdu;

        // Le chargeur de WebView2 est dans le dossier préparé par Moteur ; renvoie vrai si le moteur
        // d'Edge (WebView2 Runtime) est présent sur le poste.
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool Initialiser(string dossierChargeur)
        {
            CoreWebView2Environment.SetLoaderDllFolderPath(dossierChargeur);
            return !string.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString());
        }

        public Navigateur(Control fenetre, Reglages r)
        {
            this.fenetre = fenetre;
            reglages = r;
            pubs = r.BloqueurPub ? ChargerPubs() : new HashSet<string>();
        }

        // ------------------------------------------------------------ espaces et pages empilées

        Vue Sommet(string espace)
        {
            List<Vue> pile;
            return espaces.TryGetValue(espace ?? "", out pile) && pile.Count > 0 ? pile[pile.Count - 1] : null;
        }

        public Vue Active { get { return Sommet(EspaceActif); } }

        public bool AUnePage(string espace) { return Sommet(espace) != null; }

        // Montre une adresse. S'il y a déjà une page dans cet espace, la nouvelle se pose par-dessus,
        // sauf si « remplacer » (mêmes résultats de recherche, météo périmée).
        public void Ouvrir(string espace, string adresse, bool remplacer)
        {
            EspaceActif = espace;
            Vue v = Sommet(espace);
            bool neuve = v == null || !remplacer;
            if (neuve) v = Empiler(espace);
            Aller(v, adresse);   // l'adresse attend dans la vue que le moteur soit prêt
            Disposer();
            if (neuve) Preparer(v);
        }

        // Ouvre un papier du poste (PDF, texte) dans son propre espace.
        public void LirePapier(string chemin)
        {
            Fermer("papiers");
            EspaceActif = "papiers";
            Vue v = Empiler("papiers");
            v.FichierPermis = chemin;
            Aller(v, new Uri(chemin).AbsoluteUri);
            Disposer();
            Preparer(v);
        }

        Vue Empiler(string espace)
        {
            List<Vue> pile;
            if (!espaces.TryGetValue(espace, out pile)) espaces[espace] = pile = new List<Vue>();
            // Trop de pages : on libère la plus ancienne des intermédiaires, jamais la première ni la dernière.
            // Une page où elle a commencé à écrire n'est jamais sacrifiée.
            for (int i = 1; pile.Count >= MaximumVues && i < pile.Count - 1; i++)
                if (!pile[i].Saisie) { Vue vieille = pile[i]; pile.RemoveAt(i); Liberer(vieille); break; }
            Vue v = new Vue();
            v.Espace = espace;
            v.Controle.DefaultBackgroundColor = Color.White;
            v.Controle.Visible = false;
            pile.Add(v);
            fenetre.Controls.Add(v.Controle);
            return v;
        }

        // Page précédente : dans la page, sinon la page du dessous. Faux s'il n'y a plus rien derrière.
        public bool Revenir()
        {
            Vue v = Active;
            if (v == null) return false;
            try
            {
                if (v.Prete && v.Controle.CoreWebView2.CanGoBack)
                {
                    bool panne = v.EnPanne != null;
                    v.EnPanne = null;
                    if (panne) v.EnChargement = true;
                    v.Controle.CoreWebView2.GoBack();
                    return true;
                }
            }
            catch { }
            List<Vue> pile = espaces[EspaceActif];
            if (pile.Count < 2) return false;
            if (v.Saisie && v.EnPanne == null && QuitterPage != null) QuitterPage(NomPrincipal(Adresse), delegate (bool oui) { if (oui && !v.Liberee) Retirer(v); });
            else Retirer(v);
            return true;
        }

        // La page la plus à l'avant, fermée pour de bon.
        public void FermerDessus()
        {
            Vue v = Active;
            if (v == null) return;
            Oublier(v);
            Retirer(v);
        }

        // Toutes les pages d'Internet, sauf un papier ou un mail en cours de lecture. Vrai s'il y en avait.
        public bool FermerSites()
        {
            bool fait = false;
            foreach (Vue v in new List<Vue>(aLiberer)) if (v.Espace != "papiers" && v.Espace != "courrier") { Oublier(v); aLiberer.Remove(v); Detruire(v); }
            foreach (string e in new List<string>(espaces.Keys))
            {
                if (e == "papiers" || e == "courrier") continue;
                foreach (Vue v in espaces[e]) Oublier(v);
                Fermer(e);
                fait = true;
            }
            return fait;
        }

        // Arrête ce que cette page télécharge, sans rien annoncer.
        void Oublier(Vue v)
        {
            v.Imprime = false;   // une page douteuse se ferme tout de suite, même si elle s'imprimait
            foreach (CoreWebView2DownloadOperation o in new List<CoreWebView2DownloadOperation>(telechargements.Keys))
                if (telechargements[o] == v) { telechargements.Remove(o); try { o.Cancel(); } catch { } }
        }

        // L'espace d'une page où elle a commencé à écrire, sinon null.
        public string EspaceEnSaisie
        {
            get
            {
                foreach (string e in espaces.Keys) { Vue v = Sommet(e); if (v.Saisie) return e; }
                return null;
            }
        }

        public static bool EstDangereux(string nom)
        {
            string e = "";
            try { e = Path.GetExtension((nom ?? "").TrimEnd('.', ' ')).ToLowerInvariant().Trim(); } catch { return true; }   // Windows oublie les points et espaces de la fin
            return Array.IndexOf(Dangereux, e) >= 0;
        }

        public bool PapierEnRoute { get { return telechargements.Count > 0; } }

        void Retirer(Vue v)
        {
            List<Vue> pile;
            if (espaces.TryGetValue(v.Espace, out pile)) { pile.Remove(v); if (pile.Count == 0) espaces.Remove(v.Espace); }
            Liberer(v);
            Disposer();
            Prevenir();
        }

        public void Fermer(string espace)
        {
            List<Vue> pile;
            if (!espaces.TryGetValue(espace ?? "", out pile)) return;
            espaces.Remove(espace);
            foreach (Vue v in pile) Liberer(v);
        }

        public void ToutFermer()
        {
            foreach (string e in new List<string>(espaces.Keys)) Fermer(e);
            foreach (Vue v in new List<Vue>(aLiberer)) Detruire(v);
            aLiberer.Clear();
            telechargements.Clear();
        }

        void Liberer(Vue v)
        {
            if (v.Reponse != null) v.Reponse(false);   // ne jamais laisser une page attendre
            v.Controle.Visible = false;
            if (Occupee(v)) { Taire(v, true); aLiberer.Add(v); return; }   // le papier arrive, ou part à l'imprimante, par cette vue
            Detruire(v);
        }

        bool Occupee(Vue v) { return v.Imprime || telechargements.ContainsValue(v); }

        // Une vue retirée pendant qu'elle travaillait : son travail fini, elle s'en va.
        void LibererSiFini(Vue v)
        {
            if (aLiberer.Contains(v) && !Occupee(v)) { aLiberer.Remove(v); Detruire(v); }
        }

        void Detruire(Vue v)
        {
            if (v.Liberee) return;
            v.Liberee = true;
            try { fenetre.Controls.Remove(v.Controle); v.Controle.Dispose(); }
            catch (Exception ex) { Journal.Noter("fermeture d'une page : " + ex.Message); }
        }

        // Place et montre la page active, cache et rend muettes les autres. Tant que rien n'est arrivé,
        // la vue attend hors de l'écran : PC Facile peut écrire « patientez » à sa place.
        public void Afficher(bool montrer, Rectangle place)
        {
            visible = montrer;
            zone = place;
            Disposer();
        }

        void Disposer()
        {
            Vue active = Active;
            foreach (List<Vue> pile in espaces.Values)
                foreach (Vue v in pile)
                {
                    bool ici = visible && v == active;
                    if (ici)
                    {
                        Agrandir(v);
                        Rectangle place = v.Contenu && v.EnPanne == null ? zone : new Rectangle(zone.X, zone.Bottom + 4000, zone.Width, zone.Height);
                        if (v.Controle.Bounds != place) v.Controle.Bounds = place;
                    }
                    if (v.Controle.Visible != ici) v.Controle.Visible = ici;
                    Taire(v, !ici);
                }
        }

        // Sur un grand écran, les pages grossissent comme les boutons de PC Facile.
        public double Echelle = 1;

        void Agrandir(Vue v)
        {
            if (!v.Prete) return;
            double z = Math.Min(5.0, Echelle * (v.FichierPermis != null ? v.ZoomPapier : reglages.ZoomInternet / 100.0));
            try { if (Math.Abs(v.Controle.ZoomFactor - z) > 0.01) v.Controle.ZoomFactor = z; } catch { }
        }

        static void Taire(Vue v, bool muet)
        {
            try { if (v.Prete && v.Controle.CoreWebView2.IsMuted != muet) v.Controle.CoreWebView2.IsMuted = muet; } catch { }
        }

        // ------------------------------------------------------------ préparation d'une vue

        // Environnement créé à la main : c'est le seul moyen d'autoriser les extensions (uBlock).
        // Les données (connexions, mots de passe) sont gardées d'une fois sur l'autre.
        Task<CoreWebView2Environment> Environnement()
        {
            if (environnement == null || environnement.IsFaulted || environnement.IsCanceled)
            {
                CoreWebView2EnvironmentOptions options = new CoreWebView2EnvironmentOptions();
                options.Language = "fr-FR";   // uBlock active ainsi la Liste FR de lui-même
                options.AreBrowserExtensionsEnabled = reglages.BloqueurPub;
                environnement = CoreWebView2Environment.CreateAsync(null, Moteur.DossierDonnees, options);
            }
            return environnement;
        }

        async void Preparer(Vue v)
        {
            bool rate = false;
            try { await Equiper(v); }
            catch (Exception ex) { rate = true; Journal.Noter("le navigateur ne démarre pas : " + ex.Message); }
            if (v.Liberee) return;
            if (rate)
            {
                string adresse = v.Attente ?? v.Derniere;
                Retirer(v);
                if (Echec != null) Echec(v.Espace, adresse);
                return;
            }
            Filtrer(v);
            if (v.Attente != null) { string a = v.Attente; v.Attente = null; Aller(v, a); }
            Disposer();
        }

        async Task Equiper(Vue v)
        {
            CoreWebView2Environment env = await Environnement();
            await v.Controle.EnsureCoreWebView2Async(env);
            if (v.Liberee) return;
            await Configurer(v);
            if (v.Liberee) return;
            // uBlock d'abord, pour que la première page soit déjà filtrée.
            if (ublock == null || (ublock.IsCompleted && ublockRate && essaisUblock < 3)) { ublockRate = false; essaisUblock++; ublock = ChargerUblock(v.Controle.CoreWebView2); }
            await ublock;
            if (v.Liberee) return;
            v.Prete = true;
        }

        string idUblock;
        bool ublockRate;        // la vue qui le chargeait a été fermée, par exemple : la suivante réessaie
        int essaisUblock;

        // Installe uBlock Origin Lite dans le profil du navigateur, ou le remplace par la version
        // rangée dans ce programme si elle a changé (repère : ublock-installe.txt).
        async Task ChargerUblock(CoreWebView2 c)
        {
            if (!reglages.BloqueurPub) return;
            await Moteur.UblockPret;
            if (Moteur.DossierUblock == null) return;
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
            }
            catch (Exception ex)
            {
                idUblock = null;
                ublockRate = true;
                Journal.Noter("uBlock non chargé : " + ex.Message);
            }
        }

        // À la fin, les scripts de protection sont en place : la page ne se charge qu'ensuite.
        async Task Configurer(Vue v)
        {
            CoreWebView2 c = v.Controle.CoreWebView2;
            CoreWebView2Settings s = c.Settings;
            if (v.Mail != null) s.IsScriptEnabled = false;   // un mail n'a aucun programme à faire tourner
            s.AreDefaultContextMenusEnabled = false;
            s.AreDevToolsEnabled = false;
            s.IsStatusBarEnabled = false;
            s.AreBrowserAcceleratorKeysEnabled = false;   // pas de Ctrl+N, F12... ; copier et coller restent possibles
            s.AreDefaultScriptDialogsEnabled = false;
            s.IsPasswordAutosaveEnabled = true;
            s.IsGeneralAutofillEnabled = true;
            s.IsReputationCheckingRequired = true;         // SmartScreen
            // Lecture d'un PDF : ne garder que l'utile dans la barre d'Edge (loupes, numéro de page, enregistrer).
            try
            {
                s.HiddenPdfToolbarItems = CoreWebView2PdfToolbarItems.Bookmarks | CoreWebView2PdfToolbarItems.FullScreen | CoreWebView2PdfToolbarItems.MoreSettings
                    | CoreWebView2PdfToolbarItems.PageLayout | CoreWebView2PdfToolbarItems.Rotate | CoreWebView2PdfToolbarItems.SaveAs | CoreWebView2PdfToolbarItems.Search
                    | CoreWebView2PdfToolbarItems.Print | (v.FichierPermis != null ? CoreWebView2PdfToolbarItems.Save : CoreWebView2PdfToolbarItems.None);
            }
            catch { }
            try { c.Profile.PreferredTrackingPreventionLevel = CoreWebView2TrackingPreventionLevel.Strict; } catch { }


            c.NewWindowRequested += delegate (object o, CoreWebView2NewWindowRequestedEventArgs e) { FenetreDemandee(v, e); };
            c.WindowCloseRequested += delegate { PlusTard(delegate { if (!v.Liberee && espaces.ContainsKey(v.Espace) && espaces[v.Espace].Count > 1) Retirer(v); }); };
            c.NavigationStarting += delegate (object o, CoreWebView2NavigationStartingEventArgs e) { NavigationDemandee(v, e); };
            c.NavigationCompleted += delegate (object o, CoreWebView2NavigationCompletedEventArgs e) { NavigationFinie(v, e); };
            c.ContentLoading += delegate (object o, CoreWebView2ContentLoadingEventArgs e)
            {
                v.PageErreur = e.IsErrorPage;
                if (!e.IsErrorPage && c.Source != "about:blank") { v.Contenu = true; Disposer(); Prevenir(); }
            };
            // Lien vers un programme du poste, y compris depuis un cadre de la page : jamais la fenêtre d'Edge.
            c.LaunchingExternalUriScheme += delegate (object o, CoreWebView2LaunchingExternalUriSchemeEventArgs e)
            {
                e.Cancel = true;
                Uri u;
                if (e.IsUserInitiated && visible && v == Active && Uri.TryCreate(e.Uri, UriKind.Absolute, out u)) PlusTard(delegate { LienSpecial(v, u); });
            };
            c.PermissionRequested += PermissionDemandee;
            c.DownloadStarting += delegate (object o, CoreWebView2DownloadStartingEventArgs e) { Telechargement(v, e); };
            c.ScriptDialogOpening += delegate (object o, CoreWebView2ScriptDialogOpeningEventArgs e) { DialogueDemande(v, e); };
            c.DocumentTitleChanged += delegate { Prevenir(); };
            c.SourceChanged += delegate { Prevenir(); };
            c.HistoryChanged += delegate { Prevenir(); };
            c.ProcessFailed += delegate (object o, CoreWebView2ProcessFailedEventArgs e) { Defaillance(v, e.ProcessFailedKind); };
            c.WebMessageReceived += delegate (object o, CoreWebView2WebMessageReceivedEventArgs e)
            {
                string m;
                Uri lien;
                try { m = e.TryGetWebMessageAsString(); } catch { return; }
                // N'importe quelle page peut écrire ici : sans le jeton de cette vue, on n'écoute pas.
                if (m == null || m.Length > 2000 || !m.StartsWith(v.Jeton + ":")) return;
                m = m.Substring(v.Jeton.Length + 1);
                if (m == "saisie") v.Saisie = true;
                else if (m == "envoye") v.Saisie = false;
                else if (visible && v == Active && Regex.IsMatch(m, "^(tel|mailto):", RegexOptions.IgnoreCase) && Uri.TryCreate(m, UriKind.Absolute, out lien)) LienSpecial(v, lien);
            };
            if (v.Mail != null) return;
            List<Task> scripts = new List<Task>();
            scripts.Add(c.AddScriptToExecuteOnDocumentCreatedAsync(SuivreLaPage.Replace("JETON", v.Jeton)));
            if (reglages.RefusCookies) scripts.Add(c.AddScriptToExecuteOnDocumentCreatedAsync(RefuserCookies));
            if (pubs.Count > 0) scripts.Add(c.AddScriptToExecuteOnDocumentCreatedAsync(MasquerPubs));
            await Task.WhenAll(scripts);
        }

        // Le filtre des publicités, ou pour un mail le contenu lui-même. Dans une fenêtre demandée par une
        // page, il n'est retenu que s'il est posé après NewWindow (documentation de WebView2).
        void Filtrer(Vue v)
        {
            if (v.Filtree || (v.Mail == null && pubs.Count == 0)) return;
            v.Filtree = true;
            CoreWebView2 c = v.Controle.CoreWebView2;
            c.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All, CoreWebView2WebResourceRequestSourceKinds.All);
            c.WebResourceRequested += delegate (object o, CoreWebView2WebResourceRequestedEventArgs e)
            {
                if (v.Mail != null) e.Response = MorceauDeMail(c, v.Mail, e.Request.Uri, e.ResourceContext) ?? e.Response;
                else if (Bloque(e.Request.Uri)) e.Response = c.Environment.CreateWebResourceResponse(null, 403, "Bloque", "");
            };
        }

        // Tout ce qu'un mail affiche vient d'ici. Une image lointaine préviendrait l'expéditeur que le mail a
        // été ouvert : elle n'est cherchée que si la personne l'a demandé, et rien d'autre ne l'est jamais.
        CoreWebView2WebResourceResponse MorceauDeMail(CoreWebView2 c, MailOuvert m, string adresse, CoreWebView2WebResourceContext genre)
        {
            const string Regle = "default-src 'none'; style-src 'unsafe-inline'; img-src https: http: data:; font-src data:; form-action 'none'; base-uri 'none'";
            if (adresse.StartsWith(MailOuvert.Origine, StringComparison.OrdinalIgnoreCase))
            {
                string reste = adresse.Substring(MailOuvert.Origine.Length);
                if (reste.StartsWith("cid/"))
                {
                    MimeKit.MimePart image;
                    if (m.Internes.TryGetValue(Uri.UnescapeDataString(reste.Substring(4)), out image) && image.Content != null)
                    {
                        MemoryStream octets = new MemoryStream();
                        image.Content.DecodeTo(octets);
                        octets.Position = 0;
                        return c.Environment.CreateWebResourceResponse(octets, 200, "OK", "Content-Type: " + image.ContentType.MimeType);
                    }
                    return c.Environment.CreateWebResourceResponse(null, 404, "Absent", "");
                }
                return c.Environment.CreateWebResourceResponse(new MemoryStream(Encoding.UTF8.GetBytes(m.Html)), 200, "OK",
                    "Content-Type: text/html; charset=utf-8\r\nContent-Security-Policy: " + Regle + "\r\nReferrer-Policy: no-referrer");
            }
            if (genre == CoreWebView2WebResourceContext.Image && m.MontrerImages && !Bloque(adresse)) return null;
            return adresse.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ? null : c.Environment.CreateWebResourceResponse(null, 403, "Bloque", "");
        }

        // Montre un mail dans son propre espace.
        public void LireMail(MailOuvert m)
        {
            Fermer("courrier");
            EspaceActif = "courrier";
            Vue v = Empiler("courrier");
            v.Mail = m;
            Aller(v, MailOuvert.Origine);
            Disposer();
            Preparer(v);
        }

        // ------------------------------------------------------------ ce que la barre montre et demande

        public string Adresse
        {
            get { Vue v = Active; try { return v != null && v.Prete ? v.Controle.CoreWebView2.Source : ""; } catch { return ""; } }
        }

        public string Titre
        {
            get { Vue v = Active; try { return v != null && v.Prete ? v.Controle.CoreWebView2.DocumentTitle : ""; } catch { return ""; } }
        }

        // Le nom qui compte dans une adresse : « cfspart.impots.gouv.fr » se dit « impots.gouv.fr », et un faux
        // « impots.gouv.fr.verif-compte.com » se montre pour ce qu'il est, « verif-compte.com ».
        public string Site { get { return NomPrincipal(Adresse); } }

        public static string NomPrincipal(string adresse)
        {
            Uri u;
            if (!Uri.TryCreate(adresse ?? "", UriKind.Absolute, out u) || !u.Scheme.StartsWith("http")) return "";
            if (u.HostNameType != UriHostNameType.Dns) return u.Host;
            string[] m = u.Host.ToLowerInvariant().Split('.');
            if (m.Length <= 2) return string.Join(".", m);
            string hote = string.Join(".", m);
            foreach (string h in Hebergeurs)
            {
                if (hote == h) return h;
                if (!hote.EndsWith("." + h)) continue;
                string page = hote.Substring(0, hote.Length - h.Length - 1);
                page = page.Substring(page.LastIndexOf('.') + 1);
                return page == "www" ? h : page + "." + h;
            }
            string fin = m[m.Length - 2] + "." + m[m.Length - 1];
            bool double_ = Regex.IsMatch(fin, @"^(gouv|asso|nom|com|prd|tm)\.fr$|^(co|org|gov|ac)\.uk$|^(com|net|org|gov|edu)\.[a-z]{2}$");
            return (double_ ? m[m.Length - 3] + "." : "") + fin;
        }

        // Mots cherchés si la page affichée est une page de résultats de Google, sinon null.
        public string Recherche
        {
            get
            {
                Match r = Regex.Match(Adresse, @"^https?://(www\.)?google\.[a-z.]+/search\?(.*&)?q=([^&#]*)", RegexOptions.IgnoreCase);
                return r.Success ? Uri.UnescapeDataString(r.Groups[3].Value.Replace('+', ' ')) : null;
            }
        }

        // Un mot ou une phrase : recherche ; « meteofrance.com » : le site ; « jean@orange.fr » : recherche.
        public static string AdresseDe(string texte)
        {
            texte = (texte ?? "").Trim();
            if (PagesGardees.EstAdresse(texte)) return texte;
            if (Regex.IsMatch(texte, @"^[^\s@/]+\.(fr|com|org|net|eu|info|be|ch|lu|ca|uk|de|es|it|tv|io|app|shop|re|nc|gp|mq|gf|pf|bzh|paris|alsace|corsica|bio|pro|bnpparibas|coop|gouv\.fr)(/\S*)?$", RegexOptions.IgnoreCase))
                return "https://" + texte;
            return "https://www.google.fr/search?q=" + Uri.EscapeDataString(texte);
        }

        void Aller(Vue v, string adresse)
        {
            v.Derniere = adresse;
            v.Debut = DateTime.Now;
            v.EnPanne = null;
            if (!v.Prete) { v.Attente = adresse; v.EnChargement = true; return; }
            try
            {
                if (adresse == "pcfacile:ublock")   // réglages d'uBlock (technicien, essais)
                {
                    if (idUblock != null) v.Controle.CoreWebView2.Navigate("chrome-extension://" + idUblock + "/dashboard.html");
                    else Dire("uBlock n'est pas chargé dans ce navigateur.", false);
                    return;
                }
                v.Controle.CoreWebView2.Navigate(adresse);
            }
            catch { v.EnChargement = false; Dire("Cette adresse ne s'ouvre pas.", false); }
        }

        public void Reessayer()
        {
            Vue v = Active;
            if (v == null) return;
            v.EnChargement = true;
            Aller(v, v.Derniere);
        }

        public void DonnerLaMain() { Vue v = Active; if (v != null && v.Controle.Visible) v.Controle.Focus(); }

        // Taille du texte des pages, gardée dans les réglages. Faux si on est déjà au bout.
        public bool Zoomer(int ecart)
        {
            Vue v = Active;
            if (v == null) return false;
            if (v.FichierPermis != null)
            {
                double z = Math.Max(0.6, Math.Min(3.0, v.ZoomPapier + ecart / 100.0));
                bool bouge = Math.Abs(z - v.ZoomPapier) > 0.01;
                v.ZoomPapier = z;
                Agrandir(v);
                return bouge;
            }
            int avant = reglages.ZoomInternet;
            reglages.ZoomInternet = Math.Max(80, Math.Min(250, reglages.ZoomInternet + ecart));
            foreach (List<Vue> pile in espaces.Values) foreach (Vue autre in pile) Agrandir(autre);
            if (reglages.ZoomInternet == avant) return false;
            reglages.Enregistrer();
            return true;
        }

        // Imprime la page affichée, sans le panneau de réglages d'Edge. « fini » reçoit vrai si c'est parti.
        // « pages » : vide pour toutes, sinon « 1 » ou « 1-3 ». Sur un PDF, une plage qui ne commence pas à la page 1
        // laisse Edge suspendu pour toujours, sans erreur : en faire un fichier à part.
        public async void Imprimer(string imprimante, string pages, Action<bool> fini)
        {
            Vue v = Active;
            bool parti = false, panneau = false;
            if (v == null) { fini(false); return; }
            if (v.Imprime) { Dire("L'impression est déjà en cours, patientez un instant.", true); return; }
            v.Imprime = true;
            // Le papier vient peut-être juste de s'ouvrir : une impression immédiate sortirait une feuille blanche.
            // Une page d'Internet, elle, peut charger très longtemps un détail : on n'attend pas.
            if (v.FichierPermis != null)
            {
                for (int i = 0; i < 150 && !v.Liberee && (!v.Prete || v.EnChargement); i++) await Task.Delay(200);
                await Task.Delay(500);
            }
            if (v.Liberee) return;   // tout a été fermé entre-temps
            if (!v.Prete) { v.Imprime = false; PlusTard(delegate { LibererSiFini(v); }); fini(false); return; }
            try
            {
                CoreWebView2 c = v.Controle.CoreWebView2;
                CoreWebView2PrintSettings p = c.Environment.CreatePrintSettings();
                p.PrinterName = imprimante;
                p.ShouldPrintBackgrounds = false;
                p.ShouldPrintHeaderAndFooter = false;
                if (pages.Length > 0) p.PageRanges = pages;
                CoreWebView2PrintStatus etat = await c.PrintAsync(p);
                parti = etat == CoreWebView2PrintStatus.Succeeded;
                if (etat == CoreWebView2PrintStatus.OtherError) panneau = true;
            }
            catch (Exception ex) { panneau = true; Journal.Noter("impression : " + ex.Message); }
            finally { v.Imprime = false; }
            // Certains documents refusent l'impression directe : on passe alors par le panneau d'Edge.
            if (v.Liberee) return;
            if (panneau && !aLiberer.Contains(v))
                try { v.Controle.CoreWebView2.ShowPrintUI(CoreWebView2PrintDialogKind.Browser); return; } catch { }
            PlusTard(delegate { LibererSiFini(v); });
            fini(parti);
        }

        void Dire(string texte, bool important)
        {
            if (Message != null) Message(texte, important);
        }

        void Prevenir()
        {
            if (Change != null) Change();
        }

        void PlusTard(MethodInvoker action)
        {
            try { if (fenetre.IsHandleCreated && !fenetre.IsDisposed) fenetre.BeginInvoke(action); } catch { }
        }

        // ------------------------------------------------------------ navigation et pannes

        void NavigationDemandee(Vue v, CoreWebView2NavigationStartingEventArgs e)
        {
            Uri u;
            if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out u)) return;
            bool web = u.Scheme == "http" || u.Scheme == "https";
            // Un lien cliqué dans un papier ou dans un mail s'ouvre dans Internet, avec le nom du site et J'ai un doute.
            if (v.Mail != null && !e.Uri.StartsWith(MailOuvert.Origine, StringComparison.OrdinalIgnoreCase)) { e.Cancel = true; if (e.IsUserInitiated) Suivre(LienDuMail, e.Uri); return; }
            if (v.FichierPermis != null && web) { e.Cancel = true; Suivre(LienDuPapier, e.Uri); return; }
            if ((u.Scheme == "tel" || u.Scheme == "mailto") && (!e.IsUserInitiated || !visible || v != Active)) { e.Cancel = true; return; }   // lancé par la page, pas par elle
            if (LienSpecial(v, u)) { e.Cancel = true; return; }
            if (Bloque(e.Uri)) { e.Cancel = true; return; }   // publicité : en silence
            if (u.Scheme != "about") v.Derniere = e.Uri;
            v.EnChargement = true;
            v.EnPanne = null;
            v.PageErreur = false;
            v.Saisie = false;
            v.Debut = DateTime.Now;
            Prevenir();
        }

        void Suivre(Action<string> suite, string adresse)
        {
            PlusTard(delegate { if (suite != null) suite(adresse); });   // pas pendant l'évènement de la vue
        }

        // Liens qui ne sont pas des pages : courrier, téléphone, programmes. Vrai s'il faut arrêter là.
        bool LienSpecial(Vue v, Uri u)
        {
            switch (u.Scheme.ToLowerInvariant())
            {
                case "http": case "https": case "about": case "data": case "blob": return false;
                case "file":
                    if (v.FichierPermis != null && string.Equals(u.LocalPath, v.FichierPermis, StringComparison.OrdinalIgnoreCase)) return false;
                    return true;   // un site n'a pas à ouvrir un fichier de l'ordinateur
                case "chrome-extension":
                    if (idUblock != null && u.Host == idUblock) return false;   // réglages, page de blocage d'uBlock
                    break;
                case "mailto":
                    if (LienDuMail != null) Suivre(LienDuMail, u.AbsoluteUri);
                    return true;
                case "tel":
                    // Une fausse alerte peut se couvrir d'un numéro : c'est le site qui parle, pas PC Facile.
                    string site = NomPrincipal(Adresse);
                    Dire((site.Length > 0 ? "Le site " + site : "Cette page") + " affiche ce numéro : " + NumeroLisible(u) + ". Si la page vous fait peur, ne l'appelez pas.", true);
                    return true;
            }
            Dire("Ce lien voulait ouvrir autre chose qu'une page. PC Facile l'a arrêté, tout va bien.", true);
            return true;
        }

        public static string NumeroLisible(Uri u)
        {
            string n = Regex.Replace(Uri.UnescapeDataString(u.OriginalString.Substring(4)), @"[^\d+]", "");
            if (n.StartsWith("+33")) n = "0" + n.Substring(3);
            return Regex.IsMatch(n, @"^\d{10}$") ? Regex.Replace(n, @"(\d\d)(?=\d)", "$1 ") : n;
        }

        void NavigationFinie(Vue v, CoreWebView2NavigationCompletedEventArgs e)
        {
            v.EnChargement = false;
            if (!e.IsSuccess)
            {
                switch (e.WebErrorStatus)
                {
                    case CoreWebView2WebErrorStatus.Disconnected:
                    case CoreWebView2WebErrorStatus.HostNameNotResolved:
                    case CoreWebView2WebErrorStatus.CannotConnect:
                    case CoreWebView2WebErrorStatus.ServerUnreachable:
                    case CoreWebView2WebErrorStatus.Timeout:
                        v.EnPanne = "reseau"; break;
                    case CoreWebView2WebErrorStatus.CertificateCommonNameIsIncorrect:
                    case CoreWebView2WebErrorStatus.CertificateExpired:
                    case CoreWebView2WebErrorStatus.CertificateIsInvalid:
                    case CoreWebView2WebErrorStatus.CertificateRevoked:
                    case CoreWebView2WebErrorStatus.ClientCertificateContainsErrors:
                        v.EnPanne = "certificat"; break;
                }
                if (v.EnPanne == null && v.PageErreur && e.WebErrorStatus != CoreWebView2WebErrorStatus.OperationCanceled) v.EnPanne = "reseau";   // toute autre page d'erreur du moteur
                if (v.EnPanne != null) { Disposer(); if (visible && v == Active && Panne != null) Panne(v.EnPanne); }
            }
            Prevenir();
        }

        void Defaillance(Vue v, CoreWebView2ProcessFailedKind genre)
        {
            if (genre == CoreWebView2ProcessFailedKind.BrowserProcessExited)
            {
                string espace = EspaceActif, adresse = Active == null ? "" : Active.Derniere;
                Journal.Noter("le moteur du navigateur s'est arrêté");
                PlusTard(delegate { if (!v.Liberee && MoteurArrete != null) MoteurArrete(espace, adresse); });
            }
            else if (genre == CoreWebView2ProcessFailedKind.RenderProcessExited)
            {
                Journal.Noter("une page s'est arrêtée");
                PlusTard(delegate
                {
                    if (v.Liberee) return;
                    if ((DateTime.Now - v.DerniereRelance).TotalSeconds < 60)
                    {
                        if (v == Active) Dire("Internet a un souci. Éteignez l'ordinateur puis rallumez-le. Si cela continue, appelez le " + Marque.Telephone + ".", true);
                        return;
                    }
                    v.DerniereRelance = DateTime.Now;
                    try { v.Controle.CoreWebView2.Reload(); } catch { return; }
                    if (v == Active) Dire("La page s'était arrêtée, la revoici.", false);
                });
            }
        }

        // Nouvelle fenêtre demandée par la page. Celles que la personne n'a pas voulues sont refusées ;
        // les autres s'empilent : la page d'où elle vient reste intacte dessous.
        async void FenetreDemandee(Vue parente, CoreWebView2NewWindowRequestedEventArgs e)
        {
            e.Handled = true;
            Uri u;
            if (Bloque(e.Uri) || !e.IsUserInitiated) return;
            if (parente.Mail != null) { Suivre(LienDuMail, e.Uri); return; }
            if (Uri.TryCreate(e.Uri, UriKind.Absolute, out u))
            {
                if (parente.FichierPermis != null && u.Scheme.StartsWith("http")) { Suivre(LienDuPapier, e.Uri); return; }
                if (LienSpecial(parente, u)) return;
            }
            // Fenêtre vide que le site remplit lui-même (un reçu, une facture) : aucun chargement ne le dira.
            bool vide = string.IsNullOrEmpty(e.Uri) || e.Uri.StartsWith("about:blank", StringComparison.OrdinalIgnoreCase);
            CoreWebView2Deferral attente = e.GetDeferral();
            Vue v = Empiler(parente.Espace);
            v.EnChargement = true;
            v.Derniere = e.Uri;
            Disposer();
            Prevenir();
            bool rate = false;
            try
            {
                await Equiper(v);
                if (v.Liberee) rate = true;
                else
                {
                    e.NewWindow = v.Controle.CoreWebView2;
                    Filtrer(v);

                }
            }
            catch (Exception ex) { rate = true; Journal.Noter("nouvelle page : " + ex.Message); }
            finally { try { attente.Complete(); } catch { } }
            if (rate && !v.Liberee) Retirer(v);
            Disposer();
            if (vide && !rate) MontrerQuandRemplie(v);
        }

        // Une fenêtre vide peut aussi ne servir qu'à télécharger : on ne la montre qu'une fois écrite.
        async void MontrerQuandRemplie(Vue v)
        {
            const string Remplie = "!!document.body && (document.body.childElementCount > 0 || document.body.innerText.trim().length > 0)";
            for (int i = 0; i < 120 && !v.Liberee && !v.Contenu; i++)
            {
                await Task.Delay(500);
                try { if (v.Liberee || v.Contenu || await v.Controle.CoreWebView2.ExecuteScriptAsync(Remplie) != "true") continue; }
                catch { return; }
                if (v.Liberee) return;
                v.Contenu = true;
                v.EnChargement = false;
                Disposer();
                Prevenir();
            }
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

        void Telechargement(Vue v, CoreWebView2DownloadStartingEventArgs e)
        {
            if (v.Mail != null) { e.Handled = true; e.Cancel = true; return; }   // les papiers d'un mail passent par ses pièces jointes, jamais par un lien
            string extension = "";
            try { extension = Path.GetExtension(e.ResultFilePath).ToLowerInvariant(); } catch { }
            e.Handled = true;   // pas de volet de téléchargement d'Edge
            v.EnChargement = false;
            if (Array.IndexOf(Dangereux, extension) >= 0)
            {
                e.Cancel = true;
                Dire("Ce fichier pouvait être dangereux, il n'a pas été gardé.", true);
                RangerVueVide(v);
                return;
            }
            if (Programme.Demo)   // en démonstration, rien dans les dossiers de la personne
            {
                Directory.CreateDirectory(Fichiers.Telechargements);
                e.ResultFilePath = Path.Combine(Fichiers.Telechargements, Path.GetFileName(e.ResultFilePath));
            }
            CoreWebView2DownloadOperation operation = e.DownloadOperation;
            telechargements[operation] = v;
            string espace = v.Espace, site = NomPrincipal(v.Controle.CoreWebView2.Source);
            if (site.Length == 0) site = NomPrincipal(operation.Uri);
            Dire("Votre papier arrive, patientez un instant.", true);
            operation.StateChanged += delegate
            {
                CoreWebView2DownloadState etat = operation.State;
                if (etat == CoreWebView2DownloadState.InProgress) return;
                string chemin = operation.ResultFilePath;
                PlusTard(delegate
                {
                    if (!telechargements.Remove(operation)) return;
                    LibererSiFini(v);
                    if (etat == CoreWebView2DownloadState.Completed) { if (PapierArrive != null) PapierArrive(chemin, site, visible && EspaceActif == espace); }
                    else if (PapierPerdu != null) PapierPerdu();
                });
            };
            RangerVueVide(v);
        }

        // Une fenêtre ouverte seulement pour télécharger reste blanche : on revient à la page du dessous.
        void RangerVueVide(Vue v)
        {
            PlusTard(delegate
            {
                List<Vue> pile;
                if (!v.Contenu && !v.Liberee && espaces.TryGetValue(v.Espace, out pile) && pile.Count > 1 && pile.Contains(v)) Retirer(v);
            });
        }

        // Messages des pages : alerte, confirmation, « voulez-vous vraiment quitter ». PC Facile les montre
        // dans son propre écran ; la page attend la réponse.
        void DialogueDemande(Vue v, CoreWebView2ScriptDialogOpeningEventArgs e)
        {
            CoreWebView2Deferral attente = e.GetDeferral();
            CoreWebView2ScriptDialogKind genre = e.Kind;
            string texte = e.Message ?? "";
            bool repondu = false;
            v.Reponse = delegate (bool oui)
            {
                if (repondu) return;
                repondu = true;
                v.Reponse = null;
                try { if (oui) e.Accept(); } catch { }
                try { attente.Complete(); } catch { }
            };
            Action<bool> repondre = v.Reponse;
            PlusTard(delegate
            {
                try { Questionner(v, genre, texte, repondre); }
                catch (Exception ex) { Journal.Noter("message d'un site : " + ex.Message); repondre(false); }
            });
        }

        void Questionner(Vue v, CoreWebView2ScriptDialogKind genre, string texte, Action<bool> repondre)
        {
            bool devant = visible && v == Active;
            DateTime maintenant = DateTime.Now;
            string site = NomPrincipal(v.Controle.CoreWebView2.Source);
            if (genre == CoreWebView2ScriptDialogKind.Beforeunload)
            {
                // Une page qui redemande dans les 30 secondes cherche plutôt à retenir : on la quitte.
                bool insiste = (maintenant - v.DernierDepart).TotalSeconds < 30;
                if (!devant || insiste || QuitterPage == null) repondre(true);
                else QuitterPage(site, delegate (bool oui) { v.DernierDepart = oui ? DateTime.Now : DateTime.MinValue; repondre(oui); });
                return;
            }
            if (!devant) { repondre(false); return; }
            v.Dialogues.RemoveAll(delegate (DateTime d) { return (maintenant - d).TotalSeconds > 30; });
            v.Dialogues.Add(maintenant);
            if (v.Dialogues.Count > 2)
            {
                repondre(false);
                if (Insistance != null) Insistance();
                return;
            }
            if (genre == CoreWebView2ScriptDialogKind.Prompt || MessageDuSite == null) { repondre(false); return; }
            MessageDuSite(site, texte, genre == CoreWebView2ScriptDialogKind.Confirm, repondre);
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
