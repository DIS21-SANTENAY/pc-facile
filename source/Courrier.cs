// Les mails de la personne, sans autre logiciel : relever, lire, écrire, jeter (IMAP et SMTP).
// Le dialogue avec les serveurs est confié à MailKit et MimeKit (licence MIT, rangés dans le programme).
//
//   CompteMail   l'adresse et les serveurs, réglés par le technicien ; le mot de passe est chiffré par
//                Windows pour la session de la personne (DPAPI), dans courrier.txt à côté des réglages
//   Boite        ce que PC Facile demande à une messagerie ; BoiteImap pour de vrai, BoiteDemo inventée
//   Facteur      un seul fil, qui fait ces demandes l'une après l'autre sans figer l'écran
//
// Aucun contenu de mail n'est écrit sur le disque, sauf le brouillon en cours et les pièces jointes ouvertes.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Dis21.PcFacile
{
    // Bibliothèques rangées dans le programme (mail.zip), chargées en mémoire à la demande.
    static class Bibliotheques
    {
        static readonly Dictionary<string, Assembly> chargees = new Dictionary<string, Assembly>(StringComparer.OrdinalIgnoreCase);

        public static void Preparer()
        {
            AppDomain.CurrentDomain.AssemblyResolve += delegate (object s, ResolveEventArgs e)
            {
                string nom = new AssemblyName(e.Name).Name;
                if (nom == "System.ValueTuple") return typeof(object).Assembly;   // déjà dans .NET Framework 4.8
                lock (chargees)
                {
                    Assembly a;
                    if (chargees.TryGetValue(nom, out a)) return a;
                    byte[] zip = Marque.Ressource("mail.zip");
                    if (zip == null) return null;
                    using (System.IO.Compression.ZipArchive archive = new System.IO.Compression.ZipArchive(new MemoryStream(zip)))
                    {
                        System.IO.Compression.ZipArchiveEntry entree = archive.GetEntry(nom + ".dll");
                        if (entree == null) return null;
                        using (Stream flux = entree.Open())
                        using (MemoryStream copie = new MemoryStream())
                        {
                            flux.CopyTo(copie);
                            return chargees[nom] = Assembly.Load(copie.ToArray());
                        }
                    }
                }
            };
        }

        public static void Charger(params string[] noms) { foreach (string nom in noms) Assembly.Load(nom); }
    }

    class CompteMail
    {
        public string Adresse = "", Nom = "", Utilisateur = "", MotDePasse = "";
        public string Entrant = "", Sortant = "";
        public int PortEntrant = 993, PortSortant = 465;

        public static CompteMail Essai;   // --messagerie, avec --demo

        public void PourEssai(int entrant, int sortant)
        {
            Adresse = Utilisateur = "francoise@exemple.fr"; Nom = "Françoise Exemple"; MotDePasse = "essai-local";
            Entrant = Sortant = "127.0.0.1"; PortEntrant = entrant; PortSortant = sortant;
        }

        // Pour savoir si quelque chose a changé ; reste en mémoire.
        public string Resume { get { return string.Join("\n", new string[] { Adresse, Nom, Utilisateur, MotDePasse, Entrant, Sortant, PortEntrant.ToString(), PortSortant.ToString() }); } }

        static string Fichier { get { return Path.Combine(Reglages.Dossier, "courrier.txt"); } }

        public static bool Existe { get { return !Programme.Demo && File.Exists(Fichier); } }

        public static CompteMail Charger()
        {
            if (Programme.Demo || !File.Exists(Fichier)) return null;
            try
            {
                CompteMail c = new CompteMail();
                foreach (string ligne in File.ReadAllLines(Fichier, Encoding.UTF8))
                {
                    int egal = ligne.IndexOf('=');
                    if (egal <= 0 || ligne.StartsWith("#")) continue;
                    string v = ligne.Substring(egal + 1).Trim();
                    switch (ligne.Substring(0, egal).Trim())
                    {
                        case "adresse": c.Adresse = v; break;
                        case "nom": c.Nom = v; break;
                        case "utilisateur": c.Utilisateur = v; break;
                        case "entrant": c.Entrant = v; break;
                        case "sortant": c.Sortant = v; break;
                        case "port_entrant": int.TryParse(v, out c.PortEntrant); break;
                        case "port_sortant": int.TryParse(v, out c.PortSortant); break;
                        case "mot_de_passe": c.MotDePasse = Dechiffrer(v); break;
                    }
                }
                return c.Adresse.Length > 0 && c.Entrant.Length > 0 ? c : null;
            }
            catch (Exception ex) { Journal.Noter("compte de messagerie illisible : " + ex.Message); return null; }
        }

        public bool Enregistrer()
        {
            if (Programme.Demo) return true;
            StringBuilder t = new StringBuilder();
            t.AppendLine("# Compte de messagerie de PC Facile. Le mot de passe est chiffré par Windows pour cette session.");
            t.AppendLine("adresse=" + Adresse);
            t.AppendLine("nom=" + Nom);
            t.AppendLine("utilisateur=" + Utilisateur);
            t.AppendLine("entrant=" + Entrant);
            t.AppendLine("port_entrant=" + PortEntrant);
            t.AppendLine("sortant=" + Sortant);
            t.AppendLine("port_sortant=" + PortSortant);
            t.AppendLine("mot_de_passe=" + Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(MotDePasse), Sel, DataProtectionScope.CurrentUser)));
            return Reglages.EcrireSurement(Fichier, t.ToString());
        }

        public static bool Enleve;   // le compte vient d'être enlevé : le mail commencé part avec lui

        public static void Effacer()
        {
            if (Programme.Demo) return;
            Enleve = true;
            foreach (string f in new string[] { Fichier, Fichier + ".bak" }) try { File.Delete(f); } catch { }
        }

        static readonly byte[] Sel = Encoding.UTF8.GetBytes("PC Facile, courrier");

        static string Dechiffrer(string base64)
        {
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(base64), Sel, DataProtectionScope.CurrentUser));
        }

        // Serveurs des fournisseurs courants : fin d'adresse, serveur entrant, serveur sortant, port sortant, remarque.
        static readonly string[][] Fournisseurs = {
            new string[] { "orange.fr wanadoo.fr voila.fr", "imap.orange.fr", "smtp.orange.fr", "465", "" },
            new string[] { "free.fr", "imap.free.fr", "smtp.free.fr", "465", "Free demande d'activer l'envoi par SMTP authentifié dans l'espace abonné." },
            new string[] { "sfr.fr neuf.fr cegetel.net 9online.fr club-internet.fr", "imap.sfr.fr", "smtp.sfr.fr", "465", "" },
            new string[] { "bbox.fr", "imap.bbox.fr", "smtp.bbox.fr", "465", "" },
            new string[] { "laposte.net", "imap.laposte.net", "smtp.laposte.net", "465", "" },
            new string[] { "gmail.com googlemail.com", "imap.gmail.com", "smtp.gmail.com", "465", "Gmail refuse le mot de passe habituel : activez la validation en deux étapes, puis créez un « mot de passe d'application » dans le compte Google et saisissez-le ici." },
            new string[] { "yahoo.fr yahoo.com ymail.com", "imap.mail.yahoo.com", "smtp.mail.yahoo.com", "465", "Yahoo demande un « mot de passe d'application », à créer dans la sécurité du compte." },
            new string[] { "icloud.com me.com mac.com", "imap.mail.me.com", "smtp.mail.me.com", "587", "Apple demande un « mot de passe pour application », à créer sur le site du compte Apple." },
            new string[] { "gmx.fr gmx.com", "imap.gmx.com", "mail.gmx.com", "465", "Activez l'accès IMAP dans les réglages GMX." },
            new string[] { "outlook.com outlook.fr hotmail.com hotmail.fr live.com live.fr msn.com", "", "", "", "Microsoft n'accepte plus de mot de passe pour ces adresses dans les autres logiciels : gardez Outlook ou l'adresse https://outlook.live.com pour le bouton Mes mails." } };

        // Remplit les serveurs d'après l'adresse. Renvoie la remarque pour le technicien, ou null si le fournisseur est inconnu.
        public string Deviner()
        {
            string domaine = Adresse.Substring(Adresse.IndexOf('@') + 1).Trim().ToLowerInvariant();
            Utilisateur = Adresse;
            foreach (string[] f in Fournisseurs)
            {
                if (Array.IndexOf(f[0].Split(' '), domaine) < 0) continue;
                Entrant = f[1]; Sortant = f[2]; PortEntrant = 993;
                PortSortant = f[3].Length > 0 ? int.Parse(f[3]) : 465;
                if (domaine == "free.fr") Utilisateur = Adresse.Substring(0, Adresse.IndexOf('@'));
                return f[4];
            }
            Entrant = Sortant = "mail." + domaine;
            PortEntrant = 993; PortSortant = 465;
            return null;
        }
    }

    // Une ligne de la liste.
    class Mail
    {
        public string Id = "", De = "", Adresse = "", Objet = "";
        public DateTime Date;
        public bool Lu, Jointes, Envoye;
    }

    class PieceJointe
    {
        public string Nom;
        public MimeEntity Contenu;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFileW(string nom, uint acces, uint partage, IntPtr securite, uint creation, uint attributs, IntPtr modele);

        // La marque que posent les navigateurs : Word et Excel ouvrent alors le papier en mode protégé, sans macros.
        static void MarquerVenuDInternet(string chemin)
        {
            try
            {
                using (Microsoft.Win32.SafeHandles.SafeFileHandle h = CreateFileW(chemin + ":Zone.Identifier", 0x40000000, 0, IntPtr.Zero, 2, 0x80, IntPtr.Zero))
                    if (!h.IsInvalid)
                        using (FileStream z = new FileStream(h, FileAccess.Write)) { byte[] o = Encoding.ASCII.GetBytes("[ZoneTransfer]\r\nZoneId=3\r\n"); z.Write(o, 0, o.Length); }
            }
            catch (Exception ex) { Journal.Noter("marque Internet : " + ex.GetType().Name); }
        }

        // Enregistre dans Téléchargements, sans rien écraser. Renvoie le chemin.
        public string Enregistrer()
        {
            string nom = Regex.Replace(Nom ?? "", "[\\\\/:*?\"<>|\\x00-\\x1f]", "_").Trim(' ', '.');
            if (nom.Length == 0) nom = "papier";
            if (nom.Length > 120) nom = nom.Substring(0, 100) + Path.GetExtension(nom);
            Directory.CreateDirectory(Fichiers.Telechargements);
            string chemin = Path.Combine(Fichiers.Telechargements, nom);
            for (int n = 2; File.Exists(chemin); n++) chemin = Path.Combine(Fichiers.Telechargements, Path.GetFileNameWithoutExtension(nom) + " (" + n + ")" + Path.GetExtension(nom));
            using (FileStream f = new FileStream(chemin, FileMode.CreateNew))
            {
                MimePart part = Contenu as MimePart;
                if (part != null) { if (part.Content != null) part.Content.DecodeTo(f); }
                else ((MessagePart)Contenu).Message.WriteTo(f);
            }
            MarquerVenuDInternet(chemin);
            return chemin;
        }
    }

    // Un mail ouvert, prêt à montrer.
    class MailOuvert
    {
        public Mail Resume;
        public MimeMessage Message;
        public string Html;                // page complète
        public bool ImagesDuWeb;           // le mail contient des images à aller chercher sur Internet
        public bool MontrerImages;
        public readonly List<PieceJointe> Pieces = new List<PieceJointe>();
        public readonly Dictionary<string, MimePart> Internes = new Dictionary<string, MimePart>(StringComparer.OrdinalIgnoreCase);   // images « cid: »

        public const string Origine = "https://mail.pcfacile.invalid/";

        public MailOuvert(Mail resume, MimeMessage message)
        {
            Resume = resume;
            Message = message;
            foreach (MimeEntity e in message.BodyParts)
            {
                MimePart p = e as MimePart;
                if (p != null && !string.IsNullOrEmpty(p.ContentId) && p.ContentType.MediaType.Equals("image", StringComparison.OrdinalIgnoreCase)) Internes[p.ContentId] = p;
            }
            foreach (MimeEntity e in Redaction.Jointes(message, false))
            {
                MimePart p = e as MimePart;
                if (p == null && !(e is MessagePart)) continue;
                PieceJointe piece = new PieceJointe();
                piece.Contenu = e;
                piece.Nom = p != null ? p.FileName : (string.IsNullOrEmpty(((MessagePart)e).Message.Subject) ? "mail" : ((MessagePart)e).Message.Subject) + ".eml";
                if (string.IsNullOrEmpty(piece.Nom)) piece.Nom = "papier" + (p != null ? Extension(p.ContentType.MimeType) : "");
                Pieces.Add(piece);
            }
            Html = Mettre(Redaction.Morceaux(message, "html"));
        }

        static string Extension(string type)
        {
            switch (type.ToLowerInvariant()) { case "image/jpeg": return ".jpg"; case "image/png": return ".png"; case "application/pdf": return ".pdf"; default: return ""; }
        }

        // Le texte est agrandi et aéré ; les scripts sont interdits par la page et par le navigateur.
        string Mettre(List<TextPart> morceaux)
        {
            const string style = "<style>html{background:#fff}body{font-family:'Segoe UI',sans-serif;font-size:21px;line-height:1.5;color:#18365e;margin:24px 32px;max-width:1100px;overflow-wrap:break-word}img{max-width:100%;height:auto}</style>";
            string tete = "<!doctype html><html><head><meta charset=\"utf-8\"><base target=\"_blank\">" + style + "</head><body>";
            StringBuilder corps = new StringBuilder();
            foreach (TextPart p in morceaux)
            {
                string t = Redaction.Lire(p);
                if (t.Trim().Length == 0) continue;
                if (p.IsHtml) { corps.Append(Assainir(t)); continue; }
                string net = Regex.Replace(System.Net.WebUtility.HtmlEncode(t.Trim()), @"https?://[^\s<>""]+", delegate (Match m) { return "<a href=\"" + m.Value + "\">" + m.Value + "</a>"; });
                corps.Append("<div style=\"white-space:pre-wrap\">" + net + "</div>");
            }
            if (corps.Length == 0) corps.Append("<i>Ce mail ne contient pas de texte.</i>");
            return tete + corps + "</body></html>";
        }

        string Assainir(string html)
        {
            // Le contenu des scripts part d'abord, en avançant toujours. Un script jamais refermé perd seulement son
            // nom : la suite du mail reste lisible.
            StringBuilder sans = new StringBuilder();
            Regex debut = new Regex(@"<script\b[^<>]*>", RegexOptions.IgnoreCase);
            int ici = 0;
            for (Match m = debut.Match(html); m.Success; m = debut.Match(html, ici))
            {
                int fin = m.Index + m.Length;
                if (!Regex.IsMatch(m.Value, @"[\s""']/>$"))
                {
                    fin = html.IndexOf("</script", fin, StringComparison.OrdinalIgnoreCase);
                    if (fin < 0) break;
                    fin = html.IndexOf('>', fin) + 1;
                    if (fin == 0) fin = html.Length;
                }
                sans.Append(html, ici, m.Index - ici);
                ici = fin;
            }
            html = sans.Append(html, ici, html.Length - ici).ToString();
            // Les balises interdites changent de nom, en un seul passage : rien ne peut se recomposer, et un mail
            // fait pour cela ne bloque pas le programme.
            html = Regex.Replace(html, @"<(/?)(script|iframe|object|embed|form|base|meta|link)\b", "<$1x-$2", RegexOptions.IgnoreCase);
            html = Regex.Replace(html, @"(src\s*=\s*[""']?)cid:([^""'\s>]+)", delegate (Match m) { return m.Groups[1].Value + Origine + "cid/" + Uri.EscapeDataString(System.Net.WebUtility.HtmlDecode(m.Groups[2].Value)); }, RegexOptions.IgnoreCase);
            ImagesDuWeb |= Regex.IsMatch(html, @"(src|background)\s*=\s*[""']?https?://|url\(\s*[""']?https?://", RegexOptions.IgnoreCase);
            return html;
        }
    }

    abstract class Boite
    {
        public abstract string Adresse { get; }
        public abstract List<Mail> Relever(bool envoyes);
        public abstract MailOuvert Ouvrir(Mail m);
        public abstract void Jeter(Mail m);
        public abstract void Ecarter(Mail m);            // vers les indésirables
        public abstract void Envoyer(MimeMessage m);
        public virtual void GarderCopie(MimeMessage m) { }   // dans les mails envoyés, une fois le mail parti
        public virtual void Fermer() { }

        // Ce qu'il faut dire à la personne quand une demande échoue.
        public static string Expliquer(Exception ex)
        {
            if (ex is AuthenticationException) return "Votre messagerie demande une vérification. Ce n'est pas votre faute : appelez DIS21 au " + Marque.Telephone + ".";
            if (ex is SocketException || ex is IOException || ex is TimeoutException || ex is OperationCanceledException || ex is ServiceNotConnectedException || ex is SslHandshakeException)
                return "Votre boîte aux lettres ne répond pas. Internet est peut-être coupé : réessayez dans un moment.";
            SmtpCommandException smtp = ex as SmtpCommandException;
            if (smtp != null && smtp.ErrorCode == SmtpErrorCode.RecipientNotAccepted) return "Cette adresse n'existe pas ou est mal écrite" + (smtp.Mailbox != null ? " : " + smtp.Mailbox.Address : "") + ".";
            if (smtp != null && smtp.StatusCode == SmtpStatusCode.ExceededStorageAllocation) return "Ce mail est trop lourd. Enlevez une photo ou un papier, puis recommencez.";
            return "Cela n'a pas marché. Réessayez, et si cela continue, appelez DIS21 au " + Marque.Telephone + ".";
        }
    }

    class BoiteImap : Boite
    {
        const int Nombre = 150;            // les derniers mails suffisent : on ne télécharge pas dix ans de courrier
        readonly CompteMail compte;
        ImapClient client;

        public BoiteImap(CompteMail c) { compte = c; }
        public override string Adresse { get { return compte.Adresse; } }

        // Le port 0 ou « localhost » ne sert qu'aux essais sur une fausse messagerie, sans chiffrement.
        static SecureSocketOptions Securite(string serveur, int port)
        {
            if (serveur == "127.0.0.1") return SecureSocketOptions.None;
            return port == 993 || port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
        }

        ImapClient Connecter()
        {
            if (client != null)
            {
                try { if (client.IsConnected && client.IsAuthenticated) { client.NoOp(); return client; } } catch { }
                Fermer();
            }
            ImapClient c = new ImapClient();
            try
            {
                c.Timeout = 25000;
                c.CheckCertificateRevocation = false;   // une liste de révocation injoignable bloquerait tout ; le certificat, lui, est vérifié
                c.Connect(compte.Entrant, compte.PortEntrant, Securite(compte.Entrant, compte.PortEntrant));
                c.Authenticate(compte.Utilisateur, compte.MotDePasse);
            }
            catch { c.Dispose(); throw; }
            return client = c;
        }

        public override void Fermer()
        {
            if (client == null) return;
            try { if (client.IsConnected) client.Disconnect(true); } catch { }
            try { client.Dispose(); } catch { }
            client = null;
        }

        static IMailFolder Special(ImapClient c, SpecialFolder genre, params string[] noms)
        {
            try { IMailFolder f = c.GetFolder(genre); if (f != null) return f; } catch { }
            try
            {
                List<IMailFolder> tous = new List<IMailFolder>(c.GetFolders(c.PersonalNamespaces[0]));
                foreach (string nom in noms) foreach (IMailFolder f in tous) if (f.Name.Equals(nom, StringComparison.OrdinalIgnoreCase)) return f;
            }
            catch { }
            return null;
        }

        IMailFolder Dossier(bool envoyes)
        {
            ImapClient c = Connecter();
            IMailFolder d = envoyes ? Special(c, SpecialFolder.Sent, "Sent", "Envoyés", "Messages envoyés", "Éléments envoyés", "Sent Messages", "Sent Items", "OUTBOX") : c.Inbox;
            if (d != null && !d.IsOpen) d.Open(FolderAccess.ReadWrite);
            return d;
        }

        public override List<Mail> Relever(bool envoyes)
        {
            List<Mail> liste = new List<Mail>();
            IMailFolder d = Dossier(envoyes);
            if (d == null) return liste;
            d.Check();
            if (d.Count == 0) return liste;
            foreach (IMessageSummary s in d.Fetch(Math.Max(0, d.Count - Nombre), -1, MessageSummaryItems.UniqueId | MessageSummaryItems.Envelope | MessageSummaryItems.Flags | MessageSummaryItems.InternalDate | MessageSummaryItems.BodyStructure))
            {
                if (s.Flags.HasValue && (s.Flags.Value & MessageFlags.Deleted) != 0) continue;
                Mail m = new Mail();
                m.Id = s.UniqueId.Id.ToString();
                m.Envoye = envoyes;
                Correspondant(envoyes ? s.Envelope.To : s.Envelope.From, m);
                m.Objet = Net(s.Envelope.Subject, "Sans objet");
                DateTimeOffset? date = s.InternalDate ?? s.Envelope.Date;
                m.Date = date.HasValue ? date.Value.LocalDateTime : DateTime.Now;
                m.Lu = envoyes || (s.Flags.HasValue && (s.Flags.Value & MessageFlags.Seen) != 0);
                // Un papier envoyé d'un iPhone n'est pas déclaré comme joint ; un logo de signature n'en est pas un.
                foreach (BodyPartBasic p in s.BodyParts)
                    if (p.IsAttachment || (!string.IsNullOrEmpty(p.FileName) && !(p.ContentType.IsMimeType("image", "*") && !string.IsNullOrEmpty(p.ContentId)))) { m.Jointes = true; break; }
                liste.Add(m);
            }
            liste.Sort(delegate (Mail a, Mail b) { return b.Date.CompareTo(a.Date); });
            return liste;
        }

        public static void Correspondant(InternetAddressList adresses, Mail m)
        {
            foreach (InternetAddress a in adresses)
            {
                MailboxAddress boite = a as MailboxAddress;
                if (boite == null) continue;
                m.Adresse = boite.Address ?? "";
                m.De = Net(boite.Name, m.Adresse);
                return;
            }
            m.De = "Quelqu'un";
        }

        static string Net(string texte, string sinon)
        {
            texte = Regex.Replace(texte ?? "", @"[\s\p{Cc}\p{Cf}]+", " ").Trim();   // ni retour à la ligne, ni caractère invisible
            return texte.Length > 0 ? texte : sinon;
        }

        public override MailOuvert Ouvrir(Mail m)
        {
            IMailFolder d = Dossier(m.Envoye);
            UniqueId id = new UniqueId(uint.Parse(m.Id));
            MailOuvert o = new MailOuvert(m, d.GetMessage(id));
            if (!m.Lu) d.AddFlags(id, MessageFlags.Seen, true);
            return o;
        }

        void Deplacer(Mail m, SpecialFolder genre, string aCreer, params string[] noms)
        {
            ImapClient c = Connecter();
            IMailFolder cible = Special(c, genre, noms);
            if (cible == null) cible = c.GetFolder(c.PersonalNamespaces[0]).Create(aCreer, true);   // jamais d'effacement définitif
            Dossier(m.Envoye).MoveTo(new UniqueId(uint.Parse(m.Id)), cible);
        }

        public override void Jeter(Mail m) { Deplacer(m, SpecialFolder.Trash, "Corbeille", "Trash", "Corbeille", "Deleted", "Deleted Messages", "Deleted Items", "Éléments supprimés"); }
        public override void Ecarter(Mail m) { Deplacer(m, SpecialFolder.Junk, "Indésirables", "Junk", "Spam", "Indésirables", "Courrier indésirable", "Bulk", "QUARANTAINE"); }

        public override void Envoyer(MimeMessage m)
        {
            using (SmtpClient s = new SmtpClient())
            {
                s.Timeout = 60000;
                s.CheckCertificateRevocation = false;
                s.LocalDomain = "[127.0.0.1]";   // sans le nom de l'ordinateur
                s.Connect(compte.Sortant, compte.PortSortant, Securite(compte.Sortant, compte.PortSortant));
                if ((s.Capabilities & SmtpCapabilities.Authentication) != 0) s.Authenticate(compte.Utilisateur, compte.MotDePasse);
                s.Send(m);
                try { s.Disconnect(true); } catch { }
            }
        }

        // Le mail est parti : ne pas pouvoir en garder une copie n'est pas un échec.
        public override void GarderCopie(MimeMessage m)
        {
            if (compte.Sortant.EndsWith("gmail.com")) return;   // Gmail range lui-même la copie
            try { IMailFolder d = Dossier(true); if (d != null) d.Append(m, MessageFlags.Seen); }
            catch (Exception ex) { Journal.Noter("copie du mail envoyé : " + ex.GetType().Name); }
        }

        // Essai complet pour le technicien : réception puis envoi, sans rien envoyer.
        public static string Essayer(CompteMail c)
        {
            BoiteImap b = new BoiteImap(c);
            int n;
            try { n = b.Dossier(false).Count; }
            finally { b.Fermer(); }
            using (SmtpClient s = new SmtpClient())
            {
                s.Timeout = 25000;
                s.CheckCertificateRevocation = false;
                s.LocalDomain = "[127.0.0.1]";   // sans le nom de l'ordinateur
                s.Connect(c.Sortant, c.PortSortant, Securite(c.Sortant, c.PortSortant));
                if ((s.Capabilities & SmtpCapabilities.Authentication) != 0) s.Authenticate(c.Utilisateur, c.MotDePasse);
                s.Disconnect(true);
            }
            return n + (n > 1 ? " mails" : " mail") + " dans la boîte, envoi accepté.";
        }
    }

    // Messagerie inventée pour la démonstration et les captures. Rien ne part, rien n'est lu ailleurs.
    class BoiteDemo : Boite
    {
        readonly List<Mail> recus = new List<Mail>(), partis = new List<Mail>();
        readonly Dictionary<string, MimeMessage> contenus = new Dictionary<string, MimeMessage>();

        public override string Adresse { get { return "francoise@exemple.fr"; } }

        public BoiteDemo()
        {
            DateTime j = DateTime.Today;
            Ajouter("Lucie", "lucie@exemple.fr", "Dimanche midi", j.AddMinutes(2), false, "Coucou maman,\n\nOn vient dimanche midi avec les enfants. Paul demande si tu peux faire ta blanquette.\n\nJe t'ai mis une photo du petit devant le sapin.\n\nGros bisous,\nLucie", null, "Photo du sapin.jpg");
            Ajouter("Service Livraison", "colis@suivi-livraison-verif.com", "Votre colis est bloqué, dernier rappel", j.AddMinutes(1), false, null, "<h2>Votre colis est en attente</h2><p>Un paiement de 1,99 euro est nécessaire pour le débloquer. Sans réponse sous 24 heures, il sera retourné.</p><p><a href=\"https://suivi-livraison-verif.com/payer\">Payer maintenant</a></p><p style=\"color:#667\">Exemple de mail frauduleux, inventé pour la démonstration.</p>", null);
            Ajouter("Mairie", "accueil@mairie-exemple.fr", "Inscription au repas de quartier", j.AddDays(-1).AddHours(10), true, "Bonjour Madame,\n\nVotre inscription au repas de quartier est bien notée, pour deux personnes.\n\nCordialement,\nL'accueil de la mairie", null, null);
            Ajouter("Club de tricot", "bonjour@tricot-exemple.fr", "Le modèle de l'écharpe", j.AddDays(-2).AddHours(16), true, null, "<h2>Le modèle du mois</h2><p>Voici le modèle de l'écharpe dont nous avons parlé jeudi. Il faut trois pelotes et des aiguilles numéro 5.</p><p>À jeudi, avec vos aiguilles !</p>", "Modèle de l'écharpe.pdf");
            Ajouter("Paul", "paul@exemple.fr", "Merci pour le livre", j.AddDays(-5).AddHours(18), true, "Merci mamie, le livre est super, je l'ai déjà fini !\n\nPaul", null, null);
            Ajouter("Assurance", "contact@assurance-exemple.fr", "Votre attestation est disponible", j.AddDays(-9).AddHours(9), true, "Bonjour,\n\nVotre attestation d'assurance habitation est jointe à ce mail.\n\nCordialement", null, "Attestation d'assurance.pdf");
        }

        void Ajouter(string de, string adresse, string objet, DateTime date, bool lu, string texte, string html, string piece)
        {
            MimeMessage m = new MimeMessage();
            m.From.Add(new MailboxAddress(de, adresse));
            m.To.Add(new MailboxAddress("Françoise", Adresse));
            m.Subject = objet;
            BodyBuilder corps = new BodyBuilder();
            corps.TextBody = texte;
            corps.HtmlBody = html;
            if (piece != null)
            {
                string modele = piece.EndsWith(".jpg") ? Path.Combine(Exemples.Dossier, "Images", "Photo 1.jpg") : Path.Combine(Exemples.Dossier, "Documents", "Garantie du lave-linge.pdf");
                if (File.Exists(modele)) corps.Attachments.Add(piece, File.ReadAllBytes(modele));
            }
            m.Body = corps.ToMessageBody();
            Mail r = new Mail();
            r.Id = (contenus.Count + 1).ToString(); r.De = de; r.Adresse = adresse; r.Objet = objet; r.Date = date; r.Lu = lu; r.Jointes = piece != null;
            recus.Add(r);
            contenus[r.Id] = m;
        }

        public override List<Mail> Relever(bool envoyes) { return new List<Mail>(envoyes ? partis : recus); }
        public override MailOuvert Ouvrir(Mail m) { return new MailOuvert(m, contenus[m.Id]); }
        public override void Jeter(Mail m) { recus.RemoveAll(delegate (Mail x) { return x.Id == m.Id; }); partis.RemoveAll(delegate (Mail x) { return x.Id == m.Id; }); }
        public override void Ecarter(Mail m) { Jeter(m); }

        public override void Envoyer(MimeMessage m)
        {
            Thread.Sleep(900);
            Mail r = new Mail();
            r.Id = (contenus.Count + 1).ToString(); r.Objet = m.Subject; r.Date = DateTime.Now; r.Lu = true; r.Envoye = true;
            BoiteImap.Correspondant(m.To, r);
            contenus[r.Id] = m;
            partis.Insert(0, r);
        }
    }

    // Fait les demandes à la boîte l'une après l'autre, hors du fil de l'écran, et rend la réponse à l'écran.
    class Facteur
    {
        readonly Control ecran;
        readonly System.Collections.Concurrent.BlockingCollection<Action> file = new System.Collections.Concurrent.BlockingCollection<Action>();

        public Facteur(Control ecran)
        {
            this.ecran = ecran;
            Thread fil = new Thread(delegate () { foreach (Action a in file.GetConsumingEnumerable()) try { a(); } catch (Exception ex) { Journal.Noter("facteur : " + ex.GetType().Name); } });
            fil.IsBackground = true;
            fil.Start();
        }

        public void Demander<T>(Func<T> travail, Action<T> reussi, Action<Exception> rate)
        {
            file.Add(delegate
            {
                T r = default(T);
                Exception souci = null;
                try { r = travail(); }
                catch (Exception ex) { souci = ex; Journal.Noter("messagerie : " + ex.GetType().Name + (ex is AuthenticationException ? " (identifiant ou mot de passe refusé)" : "")); }
                try { ecran.BeginInvoke(new MethodInvoker(delegate { if (souci == null) reussi(r); else rate(souci); })); } catch { }
            });
        }
    }

    // ------------------------------------------------------------------ le carnet d'adresses

    class Personne
    {
        public string Nom = "", Mail = "", Telephone = "";
        public Personne() { }
        public Personne(string nom, string mail, string telephone) { Nom = nom; Mail = mail; Telephone = telephone; }
    }

    // carnet.txt, à côté des réglages : personne=nom|mail|téléphone
    static class Carnet
    {
        static List<Personne> liste;
        static string Fichier { get { return Path.Combine(Reglages.Dossier, "carnet.txt"); } }

        public static List<Personne> Liste
        {
            get
            {
                if (liste != null) return liste;
                liste = new List<Personne>();
                if (Programme.Demo)
                {
                    liste.Add(new Personne("Docteur Martin", "cabinet@docteur-exemple.fr", "03 80 00 00 01"));
                    liste.Add(new Personne("Jeanne, la voisine", "", "03 80 00 00 02"));
                    liste.Add(new Personne("Lucie", "lucie@exemple.fr", "06 00 00 00 03"));
                    liste.Add(new Personne("Paul", "paul@exemple.fr", ""));
                }
                else
                    try
                    {
                        if (File.Exists(Fichier))
                            foreach (string l in File.ReadAllLines(Fichier, Encoding.UTF8))
                            {
                                if (!l.StartsWith("personne=")) continue;
                                string[] m = l.Substring(9).Split('|');
                                if (m.Length >= 3 && m[0].Trim().Length > 0) liste.Add(new Personne(m[0].Trim(), m[1].Trim(), m[2].Trim()));
                            }
                    }
                    catch (Exception ex) { Journal.Noter("carnet illisible : " + ex.Message); }
                Ranger();
                return liste;
            }
        }

        public static void Ranger() { liste.Sort(delegate (Personne a, Personne b) { return string.Compare(a.Nom, b.Nom, StringComparison.CurrentCultureIgnoreCase); }); }

        public static bool Enregistrer()
        {
            Ranger();
            if (Programme.Demo) return true;
            StringBuilder t = new StringBuilder("# Carnet d'adresses de PC Facile : personne=nom|mail|téléphone\r\n");
            foreach (Personne p in Liste) t.AppendLine("personne=" + Propre(p.Nom) + "|" + Propre(p.Mail) + "|" + Propre(p.Telephone));
            return Reglages.EcrireSurement(Fichier, t.ToString());
        }

        static string Propre(string s) { return Regex.Replace(s ?? "", @"[|\r\n]+", " ").Trim(); }

        public static Personne ParMail(string adresse)
        {
            foreach (Personne p in Liste) if (p.Mail.Length > 0 && p.Mail.Equals((adresse ?? "").Trim(), StringComparison.OrdinalIgnoreCase)) return p;
            return null;
        }

        // Une personne d'après ce qui est écrit : le nom exact, sinon le seul nom qui commence ainsi.
        public static Personne ParNom(string nom)
        {
            nom = Nu(nom);
            Personne exacte = null, debut = null;
            int exactes = 0, debuts = 0;
            foreach (Personne p in Liste)
            {
                if (p.Mail.Length == 0) continue;
                string n = Nu(p.Nom);
                if (n == nom) { exacte = p; exactes++; }
                else if (nom.Length >= 2 && n.StartsWith(nom, StringComparison.Ordinal)) { debut = p; debuts++; }
            }
            if (exactes > 0) return exactes == 1 ? exacte : null;   // deux homonymes : on ne devine pas
            return debuts == 1 ? debut : null;
        }

        // Combien de personnes avec une adresse portent exactement ce nom.
        public static int Homonymes(string nom) { nom = Nu(nom); return Liste.FindAll(delegate (Personne p) { return p.Mail.Length > 0 && Nu(p.Nom) == nom; }).Count; }

        // Ce qu'il faut écrire dans la case À : le nom s'il désigne cette personne à coup sûr, sinon son adresse.
        public static string Ecrit(Personne p) { return p.Nom.IndexOfAny(new char[] { ',', ';', '@' }) < 0 && ParNom(p.Nom) == p ? p.Nom : p.Mail; }

        // Sans majuscules ni accents : « paul lefevre » trouve Paul Lefèvre.
        public static string Nu(string t)
        {
            StringBuilder s = new StringBuilder();
            foreach (char c in (t ?? "").Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD))
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) s.Append(c == '\u2019' ? '\'' : c);
            return s.ToString();
        }

        // Reprise d'un ancien carnet par le technicien : fichier .vcf (cartes de visite) ou .csv (Thunderbird, Outlook, Gmail).
        public static int Importer(string chemin)
        {
            string texte = File.ReadAllText(chemin, Encoding.UTF8);
            if (texte.IndexOf('\uFFFD') >= 0) texte = File.ReadAllText(chemin, Encoding.GetEncoding(1252));
            List<Personne> lues = chemin.EndsWith(".vcf", StringComparison.OrdinalIgnoreCase) ? LireVcf(texte) : LireCsv(texte);
            int n = 0;
            foreach (Personne p in lues)
            {
                if (p.Nom.Length == 0) p.Nom = p.Mail;
                if (p.Nom.Length == 0 || (p.Mail.Length > 0 && ParMail(p.Mail) != null)) continue;
                if (p.Mail.Length == 0 && (p.Telephone.Length == 0 || Liste.Exists(delegate (Personne x) { return Nu(x.Nom) == Nu(p.Nom) && Regex.Replace(x.Telephone, @"\D", "") == Regex.Replace(p.Telephone, @"\D", ""); }))) continue;
                Liste.Add(p);
                n++;
            }
            if (n > 0) Enregistrer();
            return n;
        }

        static List<Personne> LireVcf(string texte)
        {
            List<Personne> r = new List<Personne>();
            Personne p = null;
            texte = Regex.Replace(texte, "\r?\n[ \t]", "");   // lignes repliées
            foreach (string l in Regex.Split(texte, "\r?\n"))
            {
                int d = l.IndexOf(':');
                if (d < 0) continue;
                string cle = l.Substring(0, d).ToUpperInvariant(), v = l.Substring(d + 1).Replace("\\,", ",").Replace("\\;", ";").Trim();
                if (cle.Contains("QUOTED-PRINTABLE")) v = Regex.Replace(v, "(=[0-9A-F]{2})+", delegate (Match m) { byte[] o = new byte[m.Length / 3]; for (int i = 0; i < o.Length; i++) o[i] = Convert.ToByte(m.Value.Substring(i * 3 + 1, 2), 16); return Encoding.UTF8.GetString(o); });
                cle = Regex.Replace(cle.Split(';')[0], @"^ITEM\d+\.", "");
                if (cle == "BEGIN") p = new Personne();
                else if (p == null) continue;
                else if (cle == "FN") p.Nom = v;
                else if (cle == "EMAIL" && p.Mail.Length == 0) p.Mail = v;
                else if (cle == "TEL" && p.Telephone.Length == 0) p.Telephone = v;
                else if (cle == "END") { r.Add(p); p = null; }
            }
            return r;
        }

        static List<Personne> LireCsv(string texte)
        {
            List<Personne> r = new List<Personne>();
            List<string> lignes = new List<string>();
            string cours = null;
            foreach (string l in Regex.Split(texte.Trim(), "\r?\n"))
            {
                cours = cours == null ? l : cours + " " + l;
                if (cours.Split('"').Length % 2 == 1) { lignes.Add(cours); cours = null; }   // sinon une adresse entre guillemets continue à la ligne suivante
            }
            if (cours != null) lignes.Add(cours);
            if (lignes.Count < 2) return r;
            char sep = lignes[0].Split(';').Length > lignes[0].Split(',').Length ? ';' : lignes[0].IndexOf('\t') >= 0 ? '\t' : ',';
            List<string> titres = Decouper(lignes[0].ToLowerInvariant(), sep);
            int nom = Colonne(titres, "^nom à afficher", "^display name", "^nom complet$", "^name$"), prenom = Colonne(titres, "^prénom", "^first name", "^given name"), famille = Colonne(titres, "^nom de famille", "^last name", "^family name", "^nom$");
            int mail = Colonne(titres, "^(première )?adresse électronique", "^primary email", "^e-?mail 1 - value", "^e-?mail address$", "^adresse de messagerie$", "^adresse e-?mail", "^e-?mail$", "^mail$", "électronique|messagerie|e-?mail(?!.*(type|label|name))");
            int tel = Colonne(titres, "portable|mobile", "^phone 1 - value"), fixe = Colonne(titres, "^(?!t[ée]l[ée](copie|x|avert)).*(tél|phone).*(personnel|domicile|home)|home phone", "^t[ée]l(?![ée](copie|x|avert))(?!.*(portable|mobile))", "phone(?!.*(type|label|mobile))");
            for (int i = 1; i < lignes.Count; i++)
            {
                List<string> c = Decouper(lignes[i], sep);
                Func<int, string> v = delegate (int k) { return k >= 0 && k < c.Count ? c[k].Trim() : ""; };
                string n = v(nom);
                if (n.Length == 0) n = (v(prenom) + " " + v(famille)).Trim();
                r.Add(new Personne(n, v(mail), v(tel).Length > 0 ? v(tel) : v(fixe)));
            }
            return r;
        }

        static int Colonne(List<string> titres, params string[] noms)
        {
            foreach (string n in noms) { int i = titres.FindIndex(delegate (string t) { return Regex.IsMatch(t.Trim(), n); }); if (i >= 0) return i; }
            return -1;
        }

        static List<string> Decouper(string ligne, char sep)
        {
            List<string> r = new List<string>();
            StringBuilder s = new StringBuilder();
            bool dedans = false;
            for (int i = 0; i < ligne.Length; i++)
            {
                char x = ligne[i];
                if (x == '"') { if (dedans && i + 1 < ligne.Length && ligne[i + 1] == '"') { s.Append('"'); i++; } else dedans = !dedans; }
                else if (x == sep && !dedans) { r.Add(s.ToString()); s.Clear(); }
                else s.Append(x);
            }
            r.Add(s.ToString());
            return r;
        }
    }

    // ------------------------------------------------------------------ préparer un envoi

    static class Redaction
    {
        public static bool AdresseValable(string a) { return Regex.IsMatch(a, @"^[^\s@<>,;]+@[^\s@<>,;]+\.[^\s@<>,;]{2,}$"); }

        // Comprend « Lucie, paul@orange.fr ». Renvoie null et la raison si quelque chose ne va pas.
        public static List<MailboxAddress> Destinataires(string texte, out string souci)
        {
            souci = null;
            List<MailboxAddress> r = new List<MailboxAddress>();
            string nom = (texte ?? "").Trim();
            Personne entiere = Carnet.ParNom(nom);   // « Jeanne, la voisine » contient une virgule
            string[] morceaux = entiere != null ? new string[] { nom } : Regex.Split(nom, "[,;]");
            foreach (string brut in morceaux)
            {
                string m = brut.Trim();
                if (m.Length == 0) continue;
                if (m.IndexOf('@') >= 0)
                {
                    if (!AdresseValable(m)) { souci = "L'adresse « " + m + " » n'est pas complète. Elle ressemble à : prenom.nom@orange.fr"; return null; }
                    Personne connue = Carnet.ParMail(m);
                    if (!r.Exists(delegate (MailboxAddress x) { return x.Address.Equals(m, StringComparison.OrdinalIgnoreCase); })) r.Add(new MailboxAddress(connue != null ? connue.Nom : "", m));
                    continue;
                }
                Personne p = Carnet.ParNom(m);
                if (p == null && Carnet.Homonymes(m) > 1) { souci = "Plusieurs personnes s'appellent « " + m + " ». Choisissez la bonne dans Mon carnet."; return null; }
                if (p == null) { souci = "« " + m + " » n'est pas dans votre carnet avec une adresse mail. Choisissez dans Mon carnet, ou écrivez l'adresse avec le signe @."; return null; }
                if (!r.Exists(delegate (MailboxAddress x) { return x.Address.Equals(p.Mail, StringComparison.OrdinalIgnoreCase); })) r.Add(new MailboxAddress(p.Nom, p.Mail));
            }
            if (r.Count == 0) { souci = "À qui voulez-vous écrire ? Cliquez sur Mon carnet, ou écrivez une adresse."; return null; }
            return r;
        }

        // « reponse » et « suivi » : le mail auquel on répond, ou que l'on fait suivre, recopié sous le texte.
        public static MimeMessage Composer(string nom, string adresse, List<MailboxAddress> a, string objet, string texte, List<string> pieces, MimeMessage reponse, MimeMessage suivi)
        {
            MimeMessage m = new MimeMessage();
            m.From.Add(new MailboxAddress(nom, adresse));
            m.To.AddRange(a);
            m.Subject = objet;
            m.MessageId = MimeKit.Utils.MimeUtils.GenerateMessageId(adresse.Substring(adresse.LastIndexOf('@') + 1));   // sinon le nom de l'ordinateur partirait
            MimeMessage origine = reponse ?? suivi;
            BodyBuilder corps = new BodyBuilder();
            string bas = "";
            if (origine != null)
            {
                string cite = "";
                foreach (TextPart p in Morceaux(origine, "plain")) cite += (cite.Length > 0 ? "\n" : "") + (p.IsHtml ? SansBalises(Lire(p)) : Lire(p));   // un vrai texte garde ses « <3 »
                cite = Regex.Replace(cite, @"\n\s*\n\s*\n+", "\n\n").Trim();
                bas = "\r\n\r\n" + (reponse != null ? "Le " + origine.Date.LocalDateTime.ToString("d MMMM yyyy", new System.Globalization.CultureInfo("fr-FR")) + ", " + Auteur(origine) + " a écrit :" : "Mail de " + Auteur(origine) + " : " + origine.Subject)
                    + "\r\n> " + cite.Replace("\r", "").Replace("\n", "\r\n> ");
            }
            corps.TextBody = (texte ?? "").Replace("\r\n", "\n").Replace("\n", "\r\n") + bas;
            if (reponse != null && !string.IsNullOrEmpty(reponse.MessageId))
            {
                m.InReplyTo = reponse.MessageId;
                foreach (string id in reponse.References) m.References.Add(id);
                m.References.Add(reponse.MessageId);
            }
            if (suivi != null) foreach (MimeEntity e in AFaireSuivre(suivi)) corps.Attachments.Add(e);
            foreach (string chemin in pieces) corps.Attachments.Add(NomPiece(chemin), Alleger(chemin));
            m.Body = corps.ToMessageBody();
            return m;
        }

        // Le texte d'un mail, morceau par morceau et dans l'ordre : une photo glissée au milieu le coupe en plusieurs,
        // et un même mail peut mêler texte simple et page mise en forme. « genre », html ou plain, choisit seulement
        // entre les versions proposées d'un même texte.
        public static List<TextPart> Morceaux(MimeMessage m, string genre)
        {
            List<TextPart> r = new List<TextPart>();
            Ramasser(m.Body, genre, false, r);
            return r;
        }

        static void Ramasser(MimeEntity e, string genre, bool auChoix, List<TextPart> r)
        {
            Multipart groupe = e as Multipart;
            TextPart p = e as TextPart;
            if (groupe is MultipartAlternative)
            {
                MimeEntity choix = null, autre = null;
                foreach (MimeEntity x in groupe)
                {
                    if (Contient(x, genre)) choix = x;
                    else if (Contient(x, genre == "html" ? "plain" : "html")) autre = x;
                }
                if (choix != null || autre != null) Ramasser(choix ?? autre, genre, true, r);
            }
            else if (groupe != null) foreach (MimeEntity x in groupe) Ramasser(x, genre, auChoix, r);
            // Un texte qui porte un nom de fichier est un papier joint, sauf s'il est le mail lui-même.
            else if (EstTexte(p) && (string.IsNullOrEmpty(p.FileName) || r.Count == 0)) r.Add(p);
        }

        static bool EstTexte(TextPart p) { return p != null && !p.IsAttachment && (p.ContentType.IsMimeType("text", "html") || p.ContentType.IsMimeType("text", "plain")); }

        static bool Contient(MimeEntity e, string genre)
        {
            Multipart groupe = e as Multipart;
            if (groupe != null) { foreach (MimeEntity x in groupe) if (Contient(x, genre)) return true; return false; }
            TextPart p = e as TextPart;
            return EstTexte(p) && p.ContentType.IsMimeType("text", genre) && Lire(p).Trim().Length > 0;
        }

        // Les lignes coupées par Thunderbird ou Apple (« format=flowed ») sont recollées, sinon les liens cassent.
        public static string Lire(TextPart p)
        {
            string t = p.Text ?? "", d;
            if (!p.IsFlowed) return t;
            MimeKit.Text.FlowedToText f = new MimeKit.Text.FlowedToText();
            f.DeleteSpace = p.ContentType.Parameters.TryGetValue("delsp", out d) && d.Equals("yes", StringComparison.OrdinalIgnoreCase);
            return f.Convert(t);
        }

        // Les papiers et les photos d'un mail, déclarés joints ou non (les iPhone et les Mac ne le font pas).
        public static List<MimeEntity> Jointes(MimeMessage m, bool imagesDuTexte)
        {
            List<MimeEntity> r = new List<MimeEntity>();
            List<TextPart> texte = Morceaux(m, "html"), simple = Morceaux(m, "plain");
            string html = "";
            if (!imagesDuTexte) foreach (TextPart t in texte) if (t.IsHtml) html += t.Text;
            foreach (MimeEntity e in m.BodyParts)
            {
                MimePart p = e as MimePart;
                if (e is MessagePart && ((MessagePart)e).Message == null) continue;   // mail joint, mais vide
                if (e is TextPart && (texte.Contains((TextPart)e) || simple.Contains((TextPart)e))) continue;
                if (p != null && !p.IsAttachment && string.IsNullOrEmpty(p.FileName) && !p.ContentType.IsMimeType("image", "*") && !p.ContentType.IsMimeType("application", "*")) continue;
                if (!imagesDuTexte && p != null && !string.IsNullOrEmpty(p.ContentId) && html.IndexOf("cid:" + p.ContentId, StringComparison.OrdinalIgnoreCase) >= 0) continue;   // déjà dans le texte
                r.Add(e);
            }
            return r;
        }

        // Un fichier dangereux reçu n'est pas transmis à un proche.
        public static List<MimeEntity> AFaireSuivre(MimeMessage suivi)
        {
            return Jointes(suivi, true).FindAll(delegate (MimeEntity e) { MimePart p = e as MimePart; return p == null || !Navigateur.EstDangereux(p.FileName); });
        }

        static string SansBalises(string html)
        {
            // En avançant toujours : un style jamais refermé avale la suite, comme dans un navigateur.
            StringBuilder reste = new StringBuilder();
            Regex debut = new Regex(@"<(style|script)\b", RegexOptions.IgnoreCase);
            for (int ici = 0; ici < html.Length; )
            {
                Match m = debut.Match(html, ici);
                reste.Append(html, ici, (m.Success ? m.Index : html.Length) - ici);
                if (!m.Success) break;
                int fin = html.IndexOf("</" + m.Groups[1].Value, m.Index, StringComparison.OrdinalIgnoreCase);
                if (fin < 0) break;
                ici = fin;   // la balise de fin part avec les autres
            }
            string h = Regex.Replace(reste.ToString(), @"<br\s*/?>|</p>|</div>|</h\d>|</tr>", "\n", RegexOptions.IgnoreCase).Replace("&nbsp;", " ");
            return System.Net.WebUtility.HtmlDecode(Regex.Replace(h, "<[^<>]+>", ""));
        }

        static string Auteur(MimeMessage m)
        {
            Mail x = new Mail();
            BoiteImap.Correspondant(m.From, x);
            return x.De;
        }

        // Ce que pèsera le mail, à peu près : une photo réduite compte pour un méga-octet.
        public static long Poids(List<string> pieces, MimeMessage suivi)
        {
            long total = 0;
            foreach (string c in pieces) try { total += AReduire(c) ? 1000000 : new FileInfo(c).Length; } catch { }
            if (suivi != null)
                foreach (MimeEntity e in AFaireSuivre(suivi))
                {
                    MimePart p = e as MimePart;
                    if (p != null && p.Content != null && p.Content.Stream != null && p.Content.Stream.CanSeek) total += p.Content.Stream.Length * 3 / 4;
                }
            return total;
        }

        static bool AReduire(string chemin)
        {
            string e = Path.GetExtension(chemin).ToLowerInvariant();
            return e == ".heic" || e == ".heif" || e == ".bmp" || ((e == ".jpg" || e == ".jpeg" || e == ".png") && new FileInfo(chemin).Length > 2000000);
        }

        static string NomPiece(string chemin) { return AReduire(chemin) ? Path.GetFileNameWithoutExtension(chemin) + ".jpg" : Path.GetFileName(chemin); }

        // Une photo de téléphone pèse 4 à 10 Mo : réduite, elle reste belle et le mail passe partout.
        static byte[] Alleger(string chemin)
        {
            if (AReduire(chemin))
                using (Bitmap b = Fichiers.ChargerImage(chemin, 2000, 2000))
                    if (b != null)
                        using (MemoryStream s = new MemoryStream())
                        {
                            EncoderParameters q = new EncoderParameters(1);
                            q.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 88L);
                            foreach (ImageCodecInfo c in ImageCodecInfo.GetImageEncoders()) if (c.FormatID == ImageFormat.Jpeg.Guid) b.Save(s, c, q);
                            return s.ToArray();
                        }
            return File.ReadAllBytes(chemin);
        }
    }
}
