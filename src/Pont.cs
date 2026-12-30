// GlowUp, pont avec l'iPhone : une petite porte sur le Wi-Fi de la maison. Le telephone y depose des photos, des fichiers ou du texte, et y prend ce que le PC lui prepare.
// Aucun compte, aucun service entre les deux. La porte ne s'ouvre qu'apres l'accord de Windows (pare-feu), sur les Wi-Fi choisis, et seulement aux telephones acceptes un par un (Telephones.cs). C# 5.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows;
using Microsoft.Win32;

namespace GlowUp
{
    // Ce qui arrive du telephone.
    class Arrivee
    {
        public string Nom, Chemin, Texte, De; public long Taille, Recu; public bool Finie, Ratee, Rangee; public int Rang = 1, Total = 1; public string Lot; public DateTime Quand = DateTime.Now;
        static readonly string[] images = { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".heic", ".heif", ".bmp", ".tif", ".tiff", ".dng" }, films = { ".mov", ".mp4", ".m4v", ".avi", ".mkv", ".webm" };
        public static bool EstImage(string f) { return images.Contains(System.IO.Path.GetExtension(f ?? "").ToLowerInvariant()); }
        public static bool EstFilm(string f) { return films.Contains(System.IO.Path.GetExtension(f ?? "").ToLowerInvariant()); }
        public bool Lien { get { Uri u; return Texte != null && Texte.Length < 2000 && Uri.TryCreate(Texte.Trim(), UriKind.Absolute, out u) && (u.Scheme == "http" || u.Scheme == "https"); } }
    }
    // Ce que le PC met a disposition du telephone.
    class Depot
    {
        public readonly object Porte = new object(); public byte[] Leger; public string Id, Billet, Nom, Chemin; public long Taille; public DateTime Quand = DateTime.Now; public bool Pris, Ignore; public int Depuis; // Depuis : quand il a ete pris ou ignore
        byte[] vignette; public byte[] Vignette
        {
            get
            {
                lock (this)
                {
                    if (vignette != null) return vignette; try { var i = (Applis.Miniature(Chemin, 256) ?? Applis.Icone(Chemin, 128)) as System.Windows.Media.Imaging.BitmapSource; if (i != null) { bool photo = System.IO.Path.GetExtension(Nom).ToLowerInvariant() != ".png" && (Arrivee.EstImage(Nom) || Arrivee.EstFilm(Nom)); System.Windows.Media.Imaging.BitmapEncoder e; if (photo) e = new System.Windows.Media.Imaging.JpegBitmapEncoder { QualityLevel = 84 }; else e = new System.Windows.Media.Imaging.PngBitmapEncoder(); e.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(i)); var m = new MemoryStream(); e.Save(m); vignette = m.ToArray(); } } catch (Exception x) { Journal.Noter("pont", x.Message); } return vignette = vignette ?? new byte[0];
                }
            }
        }
    }

    static class Pont
    {
        // Une grande image part d'abord en version legere (3000 points au plus) : aussi nette sur l'ecran de l'iPhone, dix fois plus rapide a arriver. L'original reste a un geste.
        const long Lourde = 1500000; const int Cote = 3000;
        static byte[] Leger(Depot d)
        {
            lock (d.Porte)
            {
                if (d.Leger != null) return d.Leger; byte[] o = new byte[0]; try
                {
                    string x = System.IO.Path.GetExtension(d.Nom).ToLowerInvariant(); if (d.Taille > Lourde && d.Taille < 200L << 20 && x != ".gif" && !x.StartsWith(".hei")) using (var f = new FileStream(d.Chemin, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    {
                        var c = System.Windows.Media.Imaging.BitmapDecoder.Create(f, System.Windows.Media.Imaging.BitmapCreateOptions.DelayCreation | System.Windows.Media.Imaging.BitmapCreateOptions.IgnoreColorProfile, System.Windows.Media.Imaging.BitmapCacheOption.None).Frames[0]; int l = c.PixelWidth, h = c.PixelHeight; int sens = 1; var md = c.Metadata as System.Windows.Media.Imaging.BitmapMetadata; try { object v = md == null ? null : md.GetQuery("System.Photo.Orientation"); if (v != null) sens = Convert.ToInt32(v); } catch (Exception) { }
                        double k = Math.Min(1, (double)Cote / Math.Max(l, h)); f.Position = 0; var i = new System.Windows.Media.Imaging.BitmapImage(); i.BeginInit(); i.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad; i.CreateOptions = System.Windows.Media.Imaging.BitmapCreateOptions.IgnoreColorProfile; if (k < 1) i.DecodePixelWidth = Math.Max(1, (int)Math.Round(l * k)); i.StreamSource = f; i.EndInit(); i.Freeze();
                        System.Windows.Media.Imaging.BitmapSource b = i; if (b.Format != System.Windows.Media.PixelFormats.Bgr32 && b.Format != System.Windows.Media.PixelFormats.Bgr24) { b = new System.Windows.Media.Imaging.FormatConvertedBitmap(b, System.Windows.Media.PixelFormats.Bgr32, null, 0); b.Freeze(); }
                        double tour = sens == 3 || sens == 4 ? 180 : sens == 6 || sens == 5 ? 90 : sens == 8 || sens == 7 ? 270 : 0; if (tour != 0) { b = new System.Windows.Media.Imaging.TransformedBitmap(b, new System.Windows.Media.RotateTransform(tour)); b.Freeze(); }
                        var e = new System.Windows.Media.Imaging.JpegBitmapEncoder { QualityLevel = 90 }; e.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(b)); var m = new MemoryStream(); e.Save(m); if (m.Length < d.Taille) o = m.ToArray();
                    }
                }
                catch (Exception e) { Journal.Noter("pont", "image legere : " + e.Message); } return d.Leger = o;
            }
        }
        public const int Port = 5290; public const string Regle = "GlowUp iPhone";
        public enum Etats { Inconnu, Eteint, Pare_feu, Sans_reseau, Autre_reseau, Ouvert, Panne }
        public static volatile Etats Etat = Etats.Inconnu; public static event Action Change; public static event Action<Arrivee> Bouge; public static event Action<Depot> Parti;
        public static string Adresse; static string reseau; static TcpListener porte; static readonly object verrou = new object(); static readonly List<Depot> depots = new List<Depot>(); static int version = 1;
        public static DateTime Vu; public static string Qui; public static string Dossier; // dernier passage du telephone, son genre, dossier d'arrivee
        public static void Prevenir() { var f = Change; if (f != null) f(); }

        // ---------- le jeton : 128 bits dans le code a viser. Il vit un quart d'heure, sert une fois, et ne donne que le droit de demander ----------
        static string jeton; static int jetonDe;
        public static string Jeton { get { lock (verrou) { if (jeton == null || Environment.TickCount - jetonDe > 600000) { jeton = Tirer(); jetonDe = Environment.TickCount; } return jeton; } } }
        static bool EstJeton(string c) { lock (verrou) return jeton != null && Environment.TickCount - jetonDe < 900000 && Pareil(jeton, c); }
        public static void Bruler() { lock (verrou) jeton = null; }
        public static int Hasard(int n) { var o = new byte[4]; using (var r = RandomNumberGenerator.Create()) r.GetBytes(o); return (int)(BitConverter.ToUInt32(o, 0) % (uint)n); }
        public static string Tirer() { const string A = "abcdefghijkmnpqrstuvwxyz23456789"; var o = new byte[26]; using (var r = RandomNumberGenerator.Create()) r.GetBytes(o); return new string(o.Select(x => A[x & 31]).ToArray()); }
        // Quelque chose a change : les pages ouvertes qui attendent repartent, et l'ilot se met a jour.
        public static void Reveiller() { lock (verrou) { version++; Monitor.PulseAll(verrou); } Prevenir(); }
        static bool? feint; public static bool Relie { get { return feint ?? Telephones.Un; } }
        public static string Racine { get { return "http://" + Adresse + ":" + Port + "/" + Jeton + "/"; } }
        public static bool Actif { get { return Reglages.Lire("iphone"); } }

        // ---------- ouvrir et fermer ----------
        static Timer bientot; static int suivi;
        public static void Lancer()
        {
            if (Interlocked.Exchange(ref suivi, 1) == 0) { bientot = new Timer(delegate { try { Regler(); } catch (Exception e) { Journal.Noter("pont", e); } }, null, Timeout.Infinite, Timeout.Infinite); NetworkChange.NetworkAddressChanged += delegate { bientot.Change(1500, Timeout.Infinite); }; }
            bientot.Change(0, Timeout.Infinite);
        }
        static readonly object reglage = new object(); // a part : demander au pare-feu ou a la box peut prendre une seconde, l'interface n'attend jamais dessus
        static void Regler()
        {
            lock (reglage)
            {
                var e = Etats.Ouvert; string ici = null, qui = null; if (!Actif) e = Etats.Eteint; else if (Essai) ici = "127.0.0.1"; else if (!Autorise()) e = Etats.Pare_feu; else if ((ici = Ici(out qui)) == null) e = Etats.Sans_reseau; else { reseau = qui; if (!Connus.Contains(qui)) e = Etats.Autre_reseau; }
                if (porte != null && (e != Etats.Ouvert || ici != Adresse)) { try { porte.Stop(); } catch (SocketException) { } porte = null; }
                if (ici != null) Adresse = ici; if (e == Etats.Ouvert && porte == null) { try { var p = new TcpListener(IPAddress.Parse(ici), Port); p.Start(16); porte = p; Accueillir(p); } catch (SocketException x) { Journal.Noter("pont", x.Message); e = Etats.Panne; } }
                Etat = e;
            }
            Prevenir();
        }
        static bool Essai { get { return Reglages.Lire("iphoneessai", false); } } // essais : la porte ne s'ouvre que sur ce PC, sans toucher au pare-feu

        // L'adresse de ce PC sur le Wi-Fi (ou le cable), et une empreinte de ce reseau : celle de sa box.
        [DllImport("iphlpapi.dll")] static extern int SendARP(uint ou, uint de, byte[] mac, ref int n);
        static string Ici(out string empreinte)
        {
            empreinte = null; foreach (var i in NetworkInterface.GetAllNetworkInterfaces().Where(x => x.OperationalStatus == OperationalStatus.Up && (x.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 || x.NetworkInterfaceType == NetworkInterfaceType.Ethernet)).OrderBy(x => x.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? 0 : 1))
            {
                var p = i.GetIPProperties(); var g = p.GatewayAddresses.Select(x => x.Address).FirstOrDefault(x => x.AddressFamily == AddressFamily.InterNetwork && !x.Equals(IPAddress.Any)); var a = p.UnicastAddresses.Select(x => x.Address).FirstOrDefault(x => x.AddressFamily == AddressFamily.InterNetwork); if (g == null || a == null || !Prive(a)) continue;
                var m = new byte[6]; int n = 6; if (SendARP(BitConverter.ToUInt32(g.GetAddressBytes(), 0), 0, m, ref n) != 0 || n != 6) m = g.GetAddressBytes(); using (var s = SHA256.Create()) empreinte = BitConverter.ToString(s.ComputeHash(m), 0, 8).Replace("-", ""); return a.ToString();
            }
            return null;
        }
        static bool Prive(IPAddress a) { var o = a.GetAddressBytes(); return o.Length == 4 && (o[0] == 10 || (o[0] == 172 && o[1] >= 16 && o[1] < 32) || (o[0] == 192 && o[1] == 168) || (o[0] == 169 && o[1] == 254) || o[0] == 127); }
        static string[] Connus { get { return Reglages.Texte("iphonereseaux", "").Split(','); } }
        public static void Accepter() { if (reseau != null) Reglages.Ecrire("iphonereseaux", string.Join(",", Connus.Where(x => x.Length > 0 && x != reseau).Concat(new[] { reseau }).Reverse().Take(12).Reverse())); Lancer(); }

        // ---------- le pare-feu : tant que Windows n'a pas dit oui, on n'ecoute pas (sinon il note un refus definitif) ----------
        static string Exe { get { return Process.GetCurrentProcess().MainModule.FileName; } }
        public static bool Autorise()
        {
            try { dynamic p = Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg.FwPolicy2")), r = p.Rules.Item(Regle); return r.Enabled && r.Action == 1 && r.Direction == 1 && string.Equals((string)r.ApplicationName, Exe, StringComparison.OrdinalIgnoreCase); }
            catch (FileNotFoundException) { return false; } catch (COMException) { return false; }
        }
        // Windows demande le mot de passe administrateur lui-meme ; GlowUp ne le voit jamais. Seul GlowUp, sur ce port, et seulement depuis le meme reseau.
        public static void Autoriser(IntPtr h, Action<bool> fini)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = false; try
                {
                    var i = new ProcessStartInfo("netsh.exe", "advfirewall firewall add rule name=\"" + Regle + "\" dir=in action=allow program=\"" + Exe + "\" protocol=TCP localport=" + Port + " remoteip=localsubnet profile=private,public") { UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden, ErrorDialog = true, ErrorDialogParentHandle = h }; // sans fenetre mere au premier plan, la demande de Windows resterait cachee dans la barre des taches
                    using (var p = Process.Start(i)) if (p != null) p.WaitForExit(60000); ok = Autorise(); if (ok) { string q; if (Ici(out q) != null) { reseau = q; Accepter(); } }
                }
                catch (System.ComponentModel.Win32Exception e) { if (e.NativeErrorCode != 1223) Journal.Noter("pont", e.Message); } catch (Exception e) { Journal.Noter("pont", e); } Lancer(); if (fini != null) fini(ok);
            });
        }

        // ---------- du PC vers le telephone ----------
        const int Regret = 900000; // un quart d'heure pour changer d'avis, ou pour qu'un telechargement se termine
        static bool Offert(Depot d) { return !d.Pris && !d.Ignore && File.Exists(d.Chemin); }
        static void Trier() { depots.RemoveAll(d => (d.Pris || d.Ignore) && Environment.TickCount - d.Depuis > Regret || (DateTime.Now - d.Quand).TotalHours > 24); } // sous le verrou ; rien ne reste offert plus d'un jour
        // Dans l'ilot : ce qui attend, et ce qui vient d'etre pris (coche verte, une minute).
        public static List<Depot> Depots { get { lock (verrou) { Trier(); return depots.Where(d => Offert(d) || d.Pris && Environment.TickCount - d.Depuis < 60000 && File.Exists(d.Chemin)).ToList(); } } }
        public static int Deposer(IEnumerable<string> fichiers)
        {
            int n = 0; lock (verrou) { foreach (var f0 in fichiers) { if (!File.Exists(f0)) continue; string f = System.IO.Path.GetFullPath(f0); depots.RemoveAll(d => d.Chemin == f); var d0 = new Depot { Id = Tirer().Substring(0, 10), Billet = Tirer(), Nom = System.IO.Path.GetFileName(f), Chemin = f, Taille = new FileInfo(f).Length }; depots.Insert(0, d0); n++; bool tot = n <= 6 && Arrivee.EstImage(d0.Nom); ThreadPool.QueueUserWorkItem(delegate { var v = d0.Vignette; if (tot) Leger(d0); }); } while (depots.Count > 40) depots.RemoveAt(40); if (n > 0) { version++; Monitor.PulseAll(verrou); } } if (n > 0) Prevenir(); return n;
        }
        public static void Retirer(string id) { lock (verrou) { depots.RemoveAll(d => id == null || d.Id == id); version++; Monitor.PulseAll(verrou); } Prevenir(); }

        // Le telephone ecarte une image, ou change d'avis. Le fichier du PC n'est jamais touche.
        static void Ecarter(string id, string quoi) { Depot d; lock (verrou) { d = depots.FirstOrDefault(x => x.Id == id); if (d == null) return; d.Ignore = quoi == "ignorer"; d.Pris = quoi == "pris"; d.Depuis = Environment.TickCount; } Reveiller(); var p = Parti; if (d.Pris && p != null) p(d); }

        // ---------- un visiteur ----------
        // L'iPhone garde sa connexion ouverte et y pose toutes ses questions : en rouvrir une a chaque fois coutait plusieurs allers-retours par le Wi-Fi, pour chaque vignette et chaque morceau de video.
        [ThreadStatic] static bool tenir, tenue, tete; [ThreadStatic] static Flot corps;
        static int presents; static readonly Dictionary<string, int[]> fautes = new Dictionary<string, int[]>();
        static async void Accueillir(TcpListener p)
        {
            while (true)
            {
                TcpClient c; try { c = await p.AcceptTcpClientAsync().ConfigureAwait(false); } catch (ObjectDisposedException) { return; } catch (SocketException) { if (porte != p) return; continue; } catch (InvalidOperationException) { return; }
                if (Volatile.Read(ref presents) >= 64) { c.Close(); continue; } Interlocked.Increment(ref presents); var v = c;
                new Thread(delegate() { try { Servir(v); } catch (IOException) { } catch (SocketException) { } catch (ObjectDisposedException) { } catch (Exception e) { Journal.Noter("pont", e); } finally { Interlocked.Decrement(ref presents); v.Close(); } }, 262144) { IsBackground = true, Name = "pont" }.Start();
            }
        }
        static bool Banni(string ip) { lock (fautes) { int[] f; return fautes.TryGetValue(ip, out f) && f[0] >= 20 && Environment.TickCount - f[1] < 600000; } }
        static void Faute(string ip) { lock (fautes) { int[] f; if (!fautes.TryGetValue(ip, out f) || Environment.TickCount - f[1] > 600000) { if (fautes.Count > 200) fautes.Clear(); fautes[ip] = f = new int[2]; } f[0]++; f[1] = Environment.TickCount; } }
        public static bool Pareil(string a, string b) { int d = a.Length ^ b.Length; for (int i = 0; i < a.Length && i < b.Length; i++) d |= a[i] ^ b[i]; return d == 0; }

        static void Servir(TcpClient c)
        {
            c.ReceiveTimeout = c.SendTimeout = 30000; c.NoDelay = true; c.SendBufferSize = 2 << 20; var ou = ((IPEndPoint)c.Client.RemoteEndPoint).Address; string ip = ou.ToString(); if (!Prive(ou) || Banni(ip)) return;
            using (var s = c.GetStream()) for (int tour = 0; tour < 400; tour++)
            {
                c.ReceiveTimeout = tour == 0 ? 30000 : 20000; var q = Requete.Lire(s); if (q == null || Banni(ip)) return; c.ReceiveTimeout = 30000; corps = q.Corps as Flot; tenir = q.Dure; tenue = false; tete = q.Verbe == "HEAD"; string[] m = q.Chemin.TrimStart('/').Split(new[] { '/' }, 3); string page = m.Length > 1 ? m[1] : "", reste = m.Length > 2 ? m[2] : "", carte = Essai && q.Entete("x-carte") != "" ? q.Entete("x-carte") : Telephones.Carte(ou), a = q.Entete("user-agent"), genre = a.Contains("iPad") ? "iPad" : a.Contains("Android") ? "Android" : "iPhone";
                var ap = Telephones.Trouver(m[0]); bool invite = ap == null && EstJeton(m[0]), billet = m[0] == "f" && page.Length == 26, ping = m[0] == "ping" && m.Length == 1; if (ap != null || invite) { var deja = invite && page == "" ? Telephones.Par(carte) : null; if (deja != null) Bruler(); if (deja != null || m.Length == 1 && !q.Chemin.EndsWith("/")) { Repondre(s, 302, "text/plain", new byte[0], "Location: /" + (deja == null ? m[0] : deja.Cle) + "/\r\n"); if (tenue) continue; Finir(c, s); return; } } // un telephone deja accepte retrouve sa page sans rien redemander
                if (ping) Texte(s, "GlowUp", "Access-Control-Allow-Origin: *\r\n"); else if (m[0] == "icone.png" && m.Length == 1) Repondre(s, 200, "image/png", Icone(), Longtemps); else if (billet) Billet(s, q, page, carte, ip);
                else if (invite) Relier(s, q, page, genre, carte, null);
                else if (ap == null) { if (m[0].Length > 0 && !m[0].StartsWith("apple-touch") && !m[0].StartsWith("favicon")) Faute(ip); if (page == "" && q.Entete("accept").Contains("text/html")) Repondre(s, 404, "text/html; charset=utf-8", Page("perdu", ""), Garde); else Repondre(s, 404, "text/plain", new byte[0], null); }
                else if (!Telephones.Admis(ap, carte)) Relier(s, q, page, genre, carte, ap);
                else { bool app = a.Contains("Mozilla"), neuf = false; if (page != "ping") { Vu = DateTime.Now; neuf = Telephones.Passer(ap, app ? genre : null, !app && (page == "envoyer" || page == "presse")); Qui = ap.Genre; } Aiguiller(s, q, page, reste, ap); if (neuf) Reveiller(); }
                if (tenue) continue; Finir(c, s); return;
            }
        }
        // Le reste d'un envoi refuse est lu un instant : couper net effacerait la reponse avant que le telephone la lise.
        static void Finir(TcpClient c, NetworkStream s) { try { c.Client.Shutdown(SocketShutdown.Send); c.ReceiveTimeout = 700; var t = new byte[32768]; for (int i = 0; i < 64 && s.Read(t, 0, t.Length) > 0; i++) { } } catch (IOException) { } catch (SocketException) { } }

        // Pas encore accepte : la page explique, demande, et attend le oui du PC. Rien d'autre n'est servi.
        static void Relier(Stream s, Requete q, string page, string genre, string carte, Appareil pour)
        {
            if (q.Verbe == "GET" && page == "") { Repondre(s, 200, "text/html; charset=utf-8", Page("relier", ""), Garde); return; } if (q.Verbe == "GET" && page == "icone.png") { Repondre(s, 200, "image/png", Icone(), Longtemps); return; }
            if (page != "relier") { if (pour != null && q.Verbe == "POST" && page == "envoyer" || pour != null && page == "presse") Telephones.Demander(genre, carte, pour); Repondre(s, 403, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes(Tr._("Dis oui sur le PC, puis recommence")), null); return; }
            if (q.Verbe == "POST") { var d = Telephones.Demander(genre, carte, pour); Repondre(s, 200, "application/json", Encoding.ASCII.GetBytes(d == null ? "{\"occupe\":true}" : "{\"id\":\"" + d.Id + "\",\"nombre\":" + d.Nombre + "}"), null); return; }
            var r = Telephones.Suivre(q.Parametre("id"), carte, 25000); Repondre(s, r == null ? 404 : 200, "application/json", Encoding.ASCII.GetBytes(r == null ? "{}" : !r.Dit.HasValue ? "{\"dit\":null}" : r.Dit.Value ? "{\"dit\":true,\"cle\":\"" + r.Cle + "\"}" : "{\"dit\":false}"), null); if (r != null && r.Dit == true) Bruler();
        }
        // Un billet n'ouvre qu'un fichier, et seulement depuis un telephone accepte : l'adresse qui s'affiche dans Safari ne donne donc rien d'autre.
        static void Billet(Stream s, Requete q, string billet, string carte, string ip)
        {
            Depot d; lock (verrou) { d = null; foreach (var x in depots) if (Pareil(x.Billet, billet)) d = x; } if (d == null || !File.Exists(d.Chemin) || !Telephones.Connue(carte) || q.Verbe != "GET" && q.Verbe != "HEAD") { if (d == null) Faute(ip); Repondre(s, 404, "text/plain", new byte[0], null); return; } Vu = DateTime.Now; Donner(s, q, d, q.Parametre("garder") == "1");
        }

        const string Garde = "Content-Security-Policy: default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; img-src 'self' blob: data:; media-src 'self' blob:; connect-src 'self' http:; frame-ancestors 'none'; base-uri 'none'; form-action 'none'\r\n", Longtemps = "Cache-Control: private, max-age=86400\r\n";
        static void Aiguiller(Stream s, Requete q, string page, string reste, Appareil ap)
        {
            if (q.Verbe == "POST" && page == "envoyer") { Recevoir(s, q); return; } if (q.Verbe == "POST" && (page == "ignorer" || page == "remettre" || page == "pris")) { Ecarter(q.Parametre("id") ?? "", page); Repondre(s, 204, "text/plain", new byte[0], null); return; }
            // Un raccourci regle sur POST par erreur est servi quand meme : ce qu'il envoie est lu, puis oublie.
            if (q.Verbe == "POST" && page == "presse") { var t = new byte[65536]; long lu = 0; int k; while (lu < 64L << 20 && (k = q.Corps.Read(t, 0, t.Length)) > 0) lu += k; Presse(s, false, false); return; }
            if (q.Verbe != "GET" && q.Verbe != "HEAD") { Repondre(s, 405, "text/plain", new byte[0], null); return; }
            switch (page)
            {
                case "": var pg = Page("app", ap.Cle, Nouvelles(ap)); string plus = "Cache-Control: private, max-age=604800\r\n" + Garde; if (q.Entete("accept-encoding").IndexOf("gzip", StringComparison.OrdinalIgnoreCase) >= 0) { var z = new MemoryStream(); using (var g0 = new System.IO.Compression.GZipStream(z, System.IO.Compression.CompressionLevel.Optimal, true)) g0.Write(pg, 0, pg.Length); pg = z.ToArray(); plus += "Content-Encoding: gzip\r\n"; } Repondre(s, 200, "text/html; charset=utf-8", pg, plus); return;
                case "ping": Texte(s, "GlowUp", "Access-Control-Allow-Origin: *\r\n"); return;
                case "icone.png": Repondre(s, 200, "image/png", Icone(), Longtemps); return;
                case "attendre": Attendre(s, q, ap); return;
                case "vignette": Depot g; lock (verrou) g = depots.FirstOrDefault(x => x.Id == reste); var o = g == null ? new byte[0] : g.Vignette; Repondre(s, o.Length == 0 ? 404 : 200, o.Length > 0 && o[0] == 0xFF ? "image/jpeg" : "image/png", o, Longtemps); return;
                case "net": Depot n0; lock (verrou) n0 = depots.FirstOrDefault(x => x.Id == reste.Split('/')[0]); if (n0 == null || !File.Exists(n0.Chemin)) { Repondre(s, 404, "text/plain", new byte[0], null); return; } var o0 = Leger(n0); if (o0.Length == 0) Donner(s, q, n0, false); else Repondre(s, 200, "image/jpeg", o0, Joint(System.IO.Path.GetFileNameWithoutExtension(n0.Nom) + ".jpg", false)); return;
                case "presse": Presse(s, q.Parametre("page") == "1", q.Parametre("texte") == "1"); return;
                case "fichier": Depot d; lock (verrou) d = depots.FirstOrDefault(x => x.Id == reste.Split('/')[0]); if (d == null || !File.Exists(d.Chemin)) Repondre(s, 404, "text/plain", new byte[0], null); else Donner(s, q, d, q.Parametre("garder") == "1"); return;
                default: Repondre(s, 404, "text/plain", new byte[0], null); return;
            }
        }

        // ---------- reponses ----------
        static readonly Dictionary<int, string> phrases = new Dictionary<int, string> { { 200, "OK" }, { 204, "No Content" }, { 206, "Partial Content" }, { 302, "Found" }, { 400, "Bad Request" }, { 403, "Forbidden" }, { 404, "Not Found" }, { 405, "Method Not Allowed" }, { 413, "Payload Too Large" }, { 416, "Range Not Satisfiable" }, { 500, "Internal Server Error" }, { 507, "Insufficient Storage" } };
        static void Entete(Stream s, int code, string genre, long n, string plus) { tenue = tenir && (corps == null || corps.Fini); var b = Encoding.ASCII.GetBytes("HTTP/1.1 " + code + " " + phrases[code] + "\r\nContent-Type: " + genre + "\r\nContent-Length: " + n + (plus != null && plus.StartsWith("Cache-Control") ? "" : "\r\nCache-Control: no-store") + "\r\nX-Content-Type-Options: nosniff\r\nReferrer-Policy: no-referrer\r\nConnection: " + (tenue ? "keep-alive\r\nKeep-Alive: timeout=18" : "close") + "\r\n" + plus + "\r\n"); s.Write(b, 0, b.Length); }
        static void Repondre(Stream s, int code, string genre, byte[] corps, string plus) { Entete(s, code, genre, corps.Length, plus); if (!tete) s.Write(corps, 0, corps.Length); }
        static void Texte(Stream s, string t, string plus) { Repondre(s, 200, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes(t), plus); }
        static string Mime(string f)
        {
            string e = System.IO.Path.GetExtension(f).ToLowerInvariant(); if (e == ".jpg" || e == ".jpeg") return "image/jpeg"; if (e == ".png") return "image/png"; if (e == ".mov") return "video/quicktime"; if (e == ".mp4" || e == ".m4v") return "video/mp4"; if (e == ".pdf") return "application/pdf"; if (e == ".heic") return "image/heic"; if (e == ".txt") return "text/plain; charset=utf-8"; if (e == ".mp3") return "audio/mpeg"; if (e == ".m4a") return "audio/mp4";
            if (e == ".htm" || e == ".html" || e == ".svg" || e == ".js" || e == ".xml" || e == ".xhtml") return "application/octet-stream"; // jamais affiche comme une page de ce site
            using (var k = Registry.ClassesRoot.OpenSubKey(e.Length > 1 ? e : ".bin")) { var v = k == null ? null : k.GetValue("Content Type") as string; return string.IsNullOrEmpty(v) || v.Any(x => x < 32 || x > 126) ? "application/octet-stream" : v; }
        }
        static string Joint(string nom, bool garder) { string simple = new string(nom.Select(x => x < 32 || x > 126 || x == '"' || x == '\\' ? '_' : x).ToArray()); return "Content-Disposition: " + (garder ? "attachment" : "inline") + "; filename=\"" + simple + "\"; filename*=UTF-8''" + Uri.EscapeDataString(nom) + "\r\n"; }
        static void Donner(Stream s, Requete q, Depot d, bool garder)
        {
            using (var f = new FileStream(d.Chemin, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1, FileOptions.SequentialScan))
            {
                long n = f.Length, a = 0, b = n - 1; string marque = "\"" + n.ToString("x") + "-" + File.GetLastWriteTimeUtc(d.Chemin).Ticks.ToString("x") + "\"", r = q.Entete("range"), si = q.Entete("if-range"); if (si != "" && si != marque) r = ""; bool part = false; if (r.StartsWith("bytes=") && r.IndexOf(',') < 0) { var x = r.Substring(6).Split('-'); long u, v; bool ou = long.TryParse(x[0], out u), ov = x.Length > 1 && long.TryParse(x[1], out v); v = ov ? long.Parse(x[1]) : 0; if (ou || ov) { part = true; if (ou) { a = u; if (ov) b = Math.Min(b, v); } else a = Math.Max(0, n - v); } if (part && (a > b || a >= n)) { Repondre(s, 416, "text/plain", new byte[0], "Content-Range: bytes */" + n + "\r\n"); return; } }
                Entete(s, part ? 206 : 200, Mime(d.Nom), b - a + 1, "Accept-Ranges: bytes\r\nETag: " + marque + "\r\n" + (part ? "Content-Range: bytes " + a + "-" + b + "/" + n + "\r\n" : "") + Joint(d.Nom, garder)); if (q.Verbe == "HEAD") return; f.Position = a; long reste = b - a + 1, parti = 0; var t = new byte[262144]; int k; var montre = Stopwatch.StartNew(); if (s.CanTimeout) s.WriteTimeout = 120000; try { while (reste > 0 && (k = f.Read(t, 0, (int)Math.Min(t.Length, reste))) > 0) { s.Write(t, 0, k); reste -= k; parti += k; } } finally { if (parti > 3000000) Journal.Noter("pont", (reste == 0 ? "donne " : "coupe apres ") + (parti / 1e6).ToString("0.0") + " Mo en " + montre.Elapsed.TotalSeconds.ToString("0.0") + " s"); } if (reste > 0) tenue = false; if (s.CanTimeout) s.WriteTimeout = 30000;
                if (reste == 0 && b == n - 1 && garder && !d.Pris) { lock (verrou) { d.Pris = true; d.Depuis = Environment.TickCount; } Reveiller(); var p = Parti; if (p != null) p(d); } // regarder ne prend pas : seulement telecharger
            }
        }

        // La page demande « quoi de neuf ? » et la reponse attend qu'il y ait du neuf : pas de question repetee chaque seconde.
        static void Attendre(Stream s, Requete q, Appareil ap)
        {
            int v; int.TryParse(q.Parametre("v"), out v); lock (verrou) { var fin = Environment.TickCount + (q.Parametre("vite") == "1" ? 0 : 25000); while (version == v) { int r = fin - Environment.TickCount; if (r <= 0) break; Monitor.Wait(verrou, r); } } if (!Telephones.Encore(ap)) Repondre(s, 404, "text/plain", new byte[0], null); else Repondre(s, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(Nouvelles(ap)), null);
        }
        static string Nouvelles(Appareil ap)
        {
            List<Depot> l; int w; lock (verrou) { Trier(); w = version; l = depots.Where(Offert).ToList(); } var j = new StringBuilder("{\"v\":" + w + ",\"page\":\"" + Edition + "\",\"raccourci\":" + (ap.Raccourci ? "true" : "false") + ",\"depots\":["); for (int i = 0; i < l.Count; i++) j.Append(i > 0 ? "," : "").Append("{\"id\":\"" + l[i].Id + "\",\"billet\":\"" + l[i].Billet + "\",\"nom\":" + Json(l[i].Nom) + ",\"taille\":" + l[i].Taille + ",\"genre\":\"" + (Arrivee.EstImage(l[i].Nom) ? "image" : Arrivee.EstFilm(l[i].Nom) ? "film" : "fichier") + "\"}"); return j + "]}";
        }
        static string Json(string t) { var b = new StringBuilder("\""); foreach (char c in t) { if (c == '"' || c == '\\') b.Append('\\').Append(c); else if (c < 32 || c == '<' || c == '\u2028' || c == '\u2029') b.Append("\\u" + ((int)c).ToString("x4")); else b.Append(c); } return b.Append('"').ToString(); }

        // Le presse-papiers du PC, lu seulement quand le telephone le demande. Ce qu'un gestionnaire de mots de passe marque comme secret n'est jamais donne.
        // Pour la page : le texte, l'image, ou le fichier. Pour le raccourci : toujours du texte, sinon une phrase qui dit quoi faire.
        static void Presse(Stream s, bool page, bool seul)
        {
            string texte = null; string[] fichier = null; byte[] image = null; bool vue = false; Sur(delegate
            {
                var o = Clipboard.GetDataObject(); if (o == null || o.GetDataPresent("ExcludeClipboardContentFromMonitorProcessing") || o.GetDataPresent("Clipboard Viewer Ignore")) return; if (Clipboard.ContainsFileDropList()) { var l = Clipboard.GetFileDropList(); var ici = l.Cast<string>().Where(File.Exists).Take(30).ToArray(); if (ici.Length > 0) fichier = ici; } else if (Clipboard.ContainsText()) texte = Clipboard.GetText(); else if (Clipboard.ContainsImage()) { vue = true; if (!page || seul) return; var i = Clipboard.GetImage(); if (i != null) { var e = new System.Windows.Media.Imaging.PngBitmapEncoder(); e.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(new System.Windows.Media.Imaging.FormatConvertedBitmap(i, System.Windows.Media.PixelFormats.Bgr32, null, 0))); var m = new MemoryStream(); e.Save(m); image = m.ToArray(); } }
            });
            if (page && seul && texte == null) { Repondre(s, 204, "text/plain", new byte[0], null); return; }
            if (page) { if (texte != null) Texte(s, texte.Length > 200000 ? texte.Substring(0, 200000) : texte, null); else if (image != null) Repondre(s, 200, "image/png", image, null); else if (fichier != null) { Deposer(fichier.Reverse()); Repondre(s, 204, "text/plain", new byte[0], null); } else Repondre(s, 204, "text/plain", new byte[0], "X-Vide: 1\r\n"); return; }
            Texte(s, texte != null ? texte : vue ? Tr._("Sur le PC, c'est une image : ouvre Mon PC pour la prendre") : fichier != null ? Tr._("Sur le PC, c'est un fichier : ouvre Mon PC pour le prendre") : Tr._("Rien n'est copié sur le PC"), null);
        }
        // Le presse-papiers appartient souvent a une autre application pendant quelques millisecondes : on insiste un peu.
        // Sur un fil a lui : l'interface n'attend jamais dessus.
        static bool Sur(Action a) { bool ok = false; var t = new Thread(delegate() { for (int i = 0; i < 20 && !ok; i++) try { a(); ok = true; } catch (ExternalException) { Thread.Sleep(25); } catch (Exception e) { Journal.Noter("pont", e.Message); return; } }); t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join(); return ok; }
        public static bool Copier(string t) { return Sur(delegate { Clipboard.SetText(t); }); }

        // ---------- reception ----------
        [DllImport("shell32.dll")] static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid g, uint f, IntPtr j, out IntPtr p);
        public static string Telechargements { get { if (Dossier != null) return Dossier; string x = Reglages.Texte("iphonedossier", ""); return x != "" && Directory.Exists(x) ? x : DossierWindows; } } // ou arrivent les photos de l'iPhone
        public static string DossierWindows { get { if (Dossier != null) return Dossier; IntPtr p; if (SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0, IntPtr.Zero, out p) != 0) return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"); try { return Marshal.PtrToStringUni(p); } finally { Marshal.FreeCoTaskMem(p); } } }
        const long Maximum = 8L << 30, Marge = 512L << 20;
        static void Recevoir(Stream s, Requete q)
        {
            if (q.Taille > Maximum) { Repondre(s, 413, "text/plain", new byte[0], null); return; } if (q.Entete("expect").IndexOf("100-continue", StringComparison.OrdinalIgnoreCase) >= 0) { var k = Encoding.ASCII.GetBytes("HTTP/1.1 100 Continue\r\n\r\n"); s.Write(k, 0, k.Length); }
            var d = new DriveInfo(System.IO.Path.GetPathRoot(Telechargements)); if (d.AvailableFreeSpace < Math.Max(0, q.Taille) + Marge) { Repondre(s, 507, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes(Tr._("Plus assez de place sur le PC")), null); return; }
            string genre = q.Entete("content-type"), qui = Qui; int rang, total; int.TryParse(q.Parametre("rang"), out rang); int.TryParse(q.Parametre("total"), out total); string lot = q.Parametre("lot"); int n = 0; var faits = new List<Arrivee>();
            if (genre.StartsWith("multipart/form-data", StringComparison.OrdinalIgnoreCase))
            {
                string b = Requete.Attribut(genre, "boundary"); if (b == null) { Repondre(s, 400, "text/plain", new byte[0], null); return; } var p = new Parties(q.Corps, b); lot = lot ?? Tirer().Substring(0, 8); while (p.Suivante()) { n++; var a = Prendre(p, p.Nom, p.Genre, -1, qui, lot, n, Math.Max(n, total)); if (a != null) faits.Add(a); }
            }
            else { var a = Prendre(q.Corps, q.Parametre("nom") ?? Requete.Attribut(q.Entete("content-disposition"), "filename"), genre, q.Taille, qui, lot, Math.Max(1, rang), Math.Max(1, total)); if (a != null) faits.Add(a); }
            Texte(s, faits.Count == 0 ? Tr._("Rien à recevoir") : faits.Any(a => a.Ratee) ? Tr._("Envoi interrompu") : faits[0].Texte != null ? Tr._("Copié sur ton PC") : Tr._("Arrivé sur ton PC"), null);
        }
        static Arrivee Prendre(Stream corps, string nom, string genre, long taille, string qui, string lot, int rang, int total)
        {
            genre = (genre ?? "").Split(';')[0].Trim().ToLowerInvariant(); bool texte = genre.StartsWith("text/") && (string.IsNullOrEmpty(nom) || nom.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)) || (genre == "" && nom == null); var a = new Arrivee { De = qui, Lot = lot, Rang = rang, Total = total, Taille = taille };
            if (texte && taille <= 400000)
            {
                var m = new MemoryStream(); var t = new byte[8192]; int k; while (m.Length <= 400000 && (k = corps.Read(t, 0, t.Length)) > 0) m.Write(t, 0, k); if (m.Length > 400000) return null; string x = Encoding.UTF8.GetString(m.ToArray()).Trim('\uFEFF', '\0'); if (genre == "text/html") x = WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(x, "<[^>]*>", "")).Trim(); if (x.Trim().Length == 0) return null; a.Texte = x; a.Taille = a.Recu = m.Length; a.Finie = Copier(x.Replace("\r\n", "\n").Replace("\n", "\r\n")); a.Ratee = !a.Finie; Dire(a); return a;
            }
            a.Nom = Propre(nom, genre); string dossier = Telechargements, part = System.IO.Path.Combine(dossier, "~" + Tirer().Substring(0, 8) + ".glowup"); Dire(a); try
            {
                Directory.CreateDirectory(dossier); using (var f = new FileStream(part, FileMode.CreateNew, FileAccess.Write, FileShare.None, 131072)) { var t = new byte[131072]; int k, dit = Environment.TickCount; long libre = new DriveInfo(System.IO.Path.GetPathRoot(dossier)).AvailableFreeSpace - Marge; while ((k = corps.Read(t, 0, t.Length)) > 0) { a.Recu += k; if (a.Recu > Maximum || a.Recu > libre) throw new IOException("place"); f.Write(t, 0, k); if (Environment.TickCount - dit > 90) { dit = Environment.TickCount; Dire(a); } } }
                if (taille >= 0 && a.Recu != taille || a.Recu == 0) throw new IOException("incomplet"); a.Taille = a.Recu; if (!Arrivee.EstImage(a.Nom) && !Arrivee.EstFilm(a.Nom)) Marquer(part); a.Chemin = Poser(part, dossier, a.Nom); a.Nom = System.IO.Path.GetFileName(a.Chemin); a.Finie = true;
            }
            catch (Exception e) { a.Ratee = true; try { File.Delete(part); } catch (IOException) { } if (!(e is IOException)) Journal.Noter("pont", e); } Dire(a); return a;
        }
        static void Dire(Arrivee a) { var f = Bouge; if (f != null) f(a); }
        // Les photos vont dans Images et les videos dans Videos ; le reste est deja a sa place. Rend le nouveau chemin.
        public static string Lieu(string f) { return Arrivee.EstImage(f) ? Environment.GetFolderPath(Environment.SpecialFolder.MyPictures) : Arrivee.EstFilm(f) ? Environment.GetFolderPath(Environment.SpecialFolder.MyVideos) : ""; }
        public static bool Classee(string f) { string l = Lieu(f); return l == "" || string.Equals(System.IO.Path.GetDirectoryName(f), l, StringComparison.OrdinalIgnoreCase); }
        public static string Classer(string f) { if (Classee(f) || !File.Exists(f)) return f; string l = Lieu(f); Directory.CreateDirectory(l); return Poser(f, l, System.IO.Path.GetFileName(f)); }
        // Le meme fichier, envoye deux fois (l'iPhone recommence quand une reponse se perd) : un seul reste.
        static bool Pareils(string a, string b)
        {
            try
            {
                if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase) || !File.Exists(b) || new FileInfo(a).Length != new FileInfo(b).Length) return false; using (var x = new FileStream(a, FileMode.Open, FileAccess.Read, FileShare.Read, 1, FileOptions.SequentialScan)) using (var y = new FileStream(b, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1, FileOptions.SequentialScan))
                {
                    var p = new byte[262144]; var q = new byte[262144]; int n; while ((n = x.Read(p, 0, p.Length)) > 0) { int m = 0, k; while (m < n && (k = y.Read(q, m, n - m)) > 0) m += k; if (m != n) return false; for (int i = 0; i < n; i++) if (p[i] != q[i]) return false; } return true;
                }
            }
            catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; }
        }
        // Jamais un fichier existant remplace : « photo.jpg », puis « photo 2.jpg ».
        static string Poser(string part, string dossier, string nom)
        {
            foreach (var l in new[] { dossier, Lieu(nom) }) if (l != "") { string deja = System.IO.Path.Combine(l, nom); if (Pareils(part, deja)) { File.Delete(part); return deja; } }
            string b = System.IO.Path.GetFileNameWithoutExtension(nom), x = System.IO.Path.GetExtension(nom); for (int i = 1; ; i++) { string f = System.IO.Path.Combine(dossier, i == 1 ? nom : b + " " + i + x); if (File.Exists(f) || Directory.Exists(f)) { if (i > 9999) throw new IOException("nom"); continue; } try { File.Move(part, f); return f; } catch (IOException) { if (!File.Exists(f)) throw; } }
        }
        // Un nom venu d'ailleurs : ni dossier, ni caractere interdit, ni nom reserve par Windows.
        public static string Propre(string nom, string genre)
        {
            string n = (nom ?? "").Replace('\\', '/').Split('/').Last(); n = new string(n.Where(c => c >= 32 && c != '\u202E' && c != '\u202D' && c != '\u200F').Select(c => "<>:\"|?*".IndexOf(c) >= 0 ? '_' : c).ToArray()).Trim().TrimEnd('.', ' '); if (System.Text.RegularExpressions.Regex.IsMatch(n, @"^(con|prn|aux|nul|com\d|lpt\d)(\..*)?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) n = "_" + n;
            string x = System.IO.Path.GetExtension(n); if (n.Length > 120) n = n.Substring(0, 120 - Math.Min(20, x.Length)) + (x.Length <= 20 ? x : ""); if (n.Length > 0 && n != x) return x.Length > 0 ? n : n + Extension(genre); return (genre.StartsWith("image/") ? "Photo " : genre.StartsWith("video/") ? Tr._("Vidéo ") : Tr._("Fichier ")) + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss") + (x.Length > 1 ? x : Extension(genre));
        }
        static string Extension(string g) { return g == "image/jpeg" ? ".jpg" : g == "image/png" ? ".png" : g == "image/heic" ? ".heic" : g == "image/heif" ? ".heif" : g == "image/gif" ? ".gif" : g == "image/webp" ? ".webp" : g == "video/quicktime" ? ".mov" : g == "video/mp4" ? ".mp4" : g == "application/pdf" ? ".pdf" : g == "text/plain" ? ".txt" : g == "application/zip" ? ".zip" : ""; }
        // Un document venu d'un autre appareil porte la meme marque qu'un telechargement : Windows et Office restent prudents en l'ouvrant.
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string f, uint a, uint p, IntPtr s, uint c, uint d, IntPtr m);
        static void Marquer(string f) { using (var h = CreateFile(f + ":Zone.Identifier", 0x40000000, 0, IntPtr.Zero, 2, 0x80, IntPtr.Zero)) if (!h.IsInvalid) using (var w = new FileStream(h, FileAccess.Write)) { var b = Encoding.ASCII.GetBytes("[ZoneTransfer]\r\nZoneId=3\r\n"); w.Write(b, 0, b.Length); } }

        public static void Feindre(Etats e, bool relie) { Etat = e; Adresse = "192.168.1.20"; feint = relie; jeton = "exempleexempleexempleexempl".Substring(0, 26); jetonDe = Environment.TickCount; Vu = DateTime.MinValue; } // apercus
        // Dans les essais, un fichier « oui » ou « non » tient lieu de clic sur le PC. La porte seule, sur ce PC uniquement, sans interface : GlowUp.exe --pont-essai dossier code (s'arrete quand « fin » apparait dans le dossier)
        public static void Eprouver(string dossier, string code)
        {
            Telephones.Essai = true; Reglages.Provisoire("iphoneessai", "1"); Reglages.Provisoire("iphone", "1"); Reglages.Provisoire("iphoneappareils", code + "~iPhone~ici~0~0"); Dossier = dossier; jeton = new string(code.Reverse().ToArray()); jetonDe = Environment.TickCount; string j = System.IO.Path.Combine(dossier, "evenements.txt"); Bouge += delegate(Arrivee a) { lock (j) File.AppendAllText(j, (a.Finie ? "fini" : a.Ratee ? "rate" : "en cours") + "\t" + a.Nom + "\t" + a.Recu + "/" + a.Taille + "\t" + a.Rang + "/" + a.Total + "\t" + a.De + "\r\n"); };
            Deposer(Directory.GetFiles(dossier, "depot*")); Lancer(); while (!File.Exists(System.IO.Path.Combine(dossier, "fin"))) { Thread.Sleep(100); foreach (var r in new[] { "oui", "non" }) { string f = System.IO.Path.Combine(dossier, r); if (File.Exists(f) && Telephones.Attente != null) { File.WriteAllText(System.IO.Path.Combine(dossier, "nombre.txt"), Telephones.Attente.Nombre.ToString()); File.Delete(f); Telephones.Trancher(r == "oui"); } } } File.WriteAllText(System.IO.Path.Combine(dossier, "etat.txt"), Etat + " " + Autorise());
        }

        // ---------- la page ouverte par le telephone ----------
        static byte[] Page(string mode, string cle, string etat = "null")
        {
            using (var r = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("iphone.html")) using (var l = new StreamReader(r, Encoding.UTF8)) return Encoding.UTF8.GetBytes(l.ReadToEnd().Replace("{{nom}}", Nomme).Replace("{{port}}", Port.ToString()).Replace("{{code}}", cle).Replace("{{adresse}}", Adresse ?? "").Replace("{{langue}}", Tr.Francais ? "fr" : "en").Replace("{{mode}}", mode).Replace("\"{{etat}}\"", etat).Replace("{{edition}}", Edition).Replace("{{quand}}", ((long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds).ToString()));
        }
        // L'edition de la page : l'iPhone garde la sienne et l'ouvre sans attendre ; si le PC en a une plus recente, elle se remplace.
        static string edition; static string Edition { get { if (edition == null) using (var r = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("iphone.html")) using (var h = SHA256.Create()) edition = BitConverter.ToString(h.ComputeHash(r), 0, 5).Replace("-", "").ToLowerInvariant(); return edition + (Adresse ?? "").Replace(".", ""); } }
        static string Nomme { get { return new string(Dns.GetHostName().Where(c => c < 128 && (char.IsLetterOrDigit(c) || c == '-')).ToArray()); } }
        static byte[] icone;
        static byte[] Icone()
        {
            if (icone != null) return icone; byte[] o = null; var t = new Thread(delegate() { var g = new System.Windows.Controls.Grid { Background = new System.Windows.Media.LinearGradientBrush(Dessin.C("#4FA8FF"), Dessin.C("#1456E0"), 90) }; g.Children.Add(new Sym("portable", 118, System.Windows.Media.Brushes.White) { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }); var e = new System.Windows.Media.Imaging.PngBitmapEncoder(); e.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(Dessin.Rendu(g, 180, 180))); var m = new MemoryStream(); e.Save(m); o = m.ToArray(); }); t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join(); return icone = o ?? new byte[0];
        }
    }

    // Une demande du telephone : la premiere ligne, les en-tetes, et le corps lu au fur et a mesure.
    class Requete
    {
        public string Verbe = "GET", Chemin = "/"; public long Taille; public Stream Corps = Stream.Null; readonly Dictionary<string, string> tetes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase), par = new Dictionary<string, string>();
        public bool Dure; // la connexion peut servir encore
        public string Entete(string k) { string v; return tetes.TryGetValue(k, out v) ? v : ""; }
        public string Parametre(string k) { string v; return par.TryGetValue(k, out v) ? v : null; }
        public static Requete Lire(Stream s)
        {
            var t = new byte[16384]; int n = 0, fin = -1; while (fin < 0) { if (n == t.Length) return null; int k = s.Read(t, n, t.Length - n); if (k <= 0) return null; int de = Math.Max(0, n - 3); n += k; for (int i = de; i + 3 < n; i++) if (t[i] == 13 && t[i + 1] == 10 && t[i + 2] == 13 && t[i + 3] == 10) { fin = i; break; } }
            var l = Encoding.UTF8.GetString(t, 0, fin).Split(new[] { "\r\n" }, StringSplitOptions.None); var p = l[0].Split(' '); if (p.Length != 3 || !p[2].StartsWith("HTTP/1.") || !p[1].StartsWith("/")) return null; var q = new Requete { Verbe = p[0] }; foreach (var x in l.Skip(1)) { int i = x.IndexOf(':'); if (i > 0) q.tetes[x.Substring(0, i).Trim()] = x.Substring(i + 1).Trim(); }
            int o = p[1].IndexOf('?'); q.Chemin = o < 0 ? p[1] : p[1].Substring(0, o); if (o >= 0) foreach (var x in p[1].Substring(o + 1).Split('&')) { int i = x.IndexOf('='); if (i > 0) q.par[x.Substring(0, i)] = Clair(x.Substring(i + 1)); }
            var debut = new MemoryStream(t, fin + 4, n - fin - 4, false); bool bouts = q.Entete("transfer-encoding").IndexOf("chunked", StringComparison.OrdinalIgnoreCase) >= 0; long c; q.Taille = bouts ? -1 : long.TryParse(q.Entete("content-length"), out c) && c >= 0 ? c : 0; q.Corps = new Flot(debut, s, q.Taille); q.Dure = p[2] == "HTTP/1.1" && q.Entete("connection").IndexOf("close", StringComparison.OrdinalIgnoreCase) < 0 && (bouts || n - fin - 4 <= q.Taille); return q;
        }
        static string Clair(string t) { return Uri.UnescapeDataString(t.Replace('+', ' ')); }
        // Un attribut d'en-tete : boundary=…, filename="…", ou filename*=UTF-8''…
        public static string Attribut(string e, string k)
        {
            if (string.IsNullOrEmpty(e)) return null; var m = System.Text.RegularExpressions.Regex.Match(e, @"[;\s]" + k + @"\*=(?:UTF-8|utf-8)''([^;\s]+)"); if (m.Success) return Uri.UnescapeDataString(m.Groups[1].Value); m = System.Text.RegularExpressions.Regex.Match(e, @"[;\s]" + k + "=(?:\"((?:[^\"\\\\]|\\\\.)*)\"|([^;\\s]+))", System.Text.RegularExpressions.RegexOptions.IgnoreCase); return !m.Success ? null : m.Groups[1].Success ? System.Text.RegularExpressions.Regex.Replace(m.Groups[1].Value, @"\\(.)", "$1") : m.Groups[2].Value;
        }
    }

    // Le corps d'une demande : une longueur connue, ou des morceaux annonces un par un.
    class Flot : Stream
    {
        readonly Stream debut, suite; long reste; readonly bool bouts; bool fini, premier = true;
        public bool Fini { get { return fini || !bouts && reste == 0; } }
        public Flot(Stream d, Stream s, long n) { debut = d; suite = s; bouts = n < 0; reste = bouts ? 0 : n; }
        int Puiser(byte[] t, int o, int n) { int k = debut.Read(t, o, n); return k > 0 ? k : suite.Read(t, o, n); }
        string Ligne() { var b = new StringBuilder(); var u = new byte[1]; while (b.Length < 200) { if (Puiser(u, 0, 1) <= 0) throw new IOException("coupe"); if (u[0] == 10) return b.ToString().Trim(); b.Append((char)u[0]); } throw new IOException("ligne"); }
        public override int Read(byte[] t, int o, int n)
        {
            if (fini || n == 0) return 0; if (bouts && reste == 0) { if (!premier) Ligne(); premier = false; reste = long.Parse(Ligne().Split(';')[0], NumberStyles.HexNumber); if (reste < 0) throw new IOException("bout"); if (reste == 0) { while (Ligne().Length > 0) { } fini = true; return 0; } } if (reste == 0) { fini = true; return 0; } int k = Puiser(t, o, (int)Math.Min(n, reste)); if (k <= 0) throw new IOException("coupe"); reste -= k; return k;
        }
        public override bool CanRead { get { return true; } } public override bool CanSeek { get { return false; } } public override bool CanWrite { get { return false; } } public override long Length { get { throw new NotSupportedException(); } } public override long Position { get { throw new NotSupportedException(); } set { throw new NotSupportedException(); } }
        public override void Flush() { } public override long Seek(long a, SeekOrigin b) { throw new NotSupportedException(); } public override void SetLength(long v) { throw new NotSupportedException(); } public override void Write(byte[] a, int b, int c) { throw new NotSupportedException(); }
    }

    // Un formulaire a plusieurs fichiers : chaque partie se lit comme un flot, sans jamais tout garder en memoire.
    class Parties : Stream
    {
        readonly Stream s; readonly byte[] borne, tampon = new byte[196608]; int a, b; bool fin, ouvert, bord; public string Nom, Genre; // bord : on vient de passer une separation
        public Parties(Stream s, string borne) { this.s = s; this.borne = Encoding.UTF8.GetBytes("\r\n--" + borne); tampon[0] = 13; tampon[1] = 10; b = 2; }
        bool Remplir() { if (a > 0) { Buffer.BlockCopy(tampon, a, tampon, 0, b - a); b -= a; a = 0; } if (b == tampon.Length) return false; int k = s.Read(tampon, b, tampon.Length - b); if (k <= 0) return false; b += k; return true; }
        int Chercher(byte[] m) { for (int i = a; i + m.Length <= b; i++) { int j = 0; while (j < m.Length && tampon[i + j] == m[j]) j++; if (j == m.Length) return i; } return -1; }
        public bool Suivante()
        {
            if (fin) return false; var poubelle = new byte[32768]; if (ouvert) while (Read(poubelle, 0, poubelle.Length) > 0) { } if (!bord) { int i; while ((i = Chercher(borne)) < 0) { a = Math.Max(a, b - borne.Length + 1); if (!Remplir()) return false; } a = i + borne.Length; } bord = false;
            while (b - a < 2) if (!Remplir()) { fin = true; return false; } if (tampon[a] == '-' && tampon[a + 1] == '-') { fin = true; while (s.Read(poubelle, 0, poubelle.Length) > 0) { } return false; }
            var vide = new byte[] { 13, 10, 13, 10 }; int e; while ((e = Chercher(vide)) < 0) { if (b - a > 16384 || !Remplir()) { fin = true; return false; } } string t = Encoding.UTF8.GetString(tampon, a, e - a); a = e + 4; ouvert = true; Nom = Genre = null;
            foreach (var l in t.Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries)) { if (l.StartsWith("Content-Disposition:", StringComparison.OrdinalIgnoreCase)) Nom = Requete.Attribut(l, "filename"); else if (l.StartsWith("Content-Type:", StringComparison.OrdinalIgnoreCase)) Genre = l.Substring(13).Trim(); } if (Nom == null && Genre == null) Genre = "text/plain"; return true;
        }
        public override int Read(byte[] t, int o, int n)
        {
            if (!ouvert) return 0; while (true)
            {
                int i = Chercher(borne); if (i == a) { a += borne.Length; ouvert = false; bord = true; return 0; } int libre = i > a ? i - a : b - a - borne.Length + 1; if (libre > 0) { int k = Math.Min(n, libre); Buffer.BlockCopy(tampon, a, t, o, k); a += k; return k; } if (!Remplir()) throw new IOException("coupe");
            }
        }
        public override bool CanRead { get { return true; } } public override bool CanSeek { get { return false; } } public override bool CanWrite { get { return false; } } public override long Length { get { throw new NotSupportedException(); } } public override long Position { get { throw new NotSupportedException(); } set { throw new NotSupportedException(); } }
        public override void Flush() { } public override long Seek(long a, SeekOrigin b) { throw new NotSupportedException(); } public override void SetLength(long v) { throw new NotSupportedException(); } public override void Write(byte[] a, int b, int c) { throw new NotSupportedException(); }
    }
}
