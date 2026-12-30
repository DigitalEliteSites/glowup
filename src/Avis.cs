// GlowUp, avis : les notifications de Windows (WhatsApp, Chrome, Teams…) dans l'encoche ou l'ilot. C# 5 / WPF.
// Windows previent par un signal ; rien n'est relu en boucle. Rien n'est ecrit nulle part : ni nom, ni message, ni journal.
// La banniere de Windows, en bas a droite, est rendue invisible quand l'ilot montre la meme chose (voir Banniere, a la fin).
// Une application « discrete » : son texte est jete ici, a la lecture. Il ne va jamais plus loin, quel que soit le reglage.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;
using Path = System.Windows.Shapes.Path;

namespace GlowUp
{
    class Avis { public DateTime Quand; public uint Id; public string Appli, Nom, Titre, Texte; public bool Secret, Appel; public ImageSource Image; }

    static class Notifs
    {
        delegate int Signal(ulong nom, uint tampon, IntPtr type, IntPtr contexte, IntPtr donnees, uint n);
        [DllImport("ntdll.dll")] static extern int RtlSubscribeWnfStateChangeNotification(out IntPtr s, ulong nom, uint tampon, Signal f, IntPtr contexte, IntPtr type, uint groupe, uint reserve);
        [DllImport("ntdll.dll")] static extern int NtQueryWnfStateData(ref ulong nom, IntPtr type, IntPtr portee, out uint tampon, byte[] b, ref uint n);
        const ulong NOMBRE = 0x0D83063EA3BC1035UL, CALME = 0x0D83063EA3BF1C75UL;
        static Signal garde; static IntPtr abonne; static HashSet<uint> vus; static int occupe; static volatile bool encore; static readonly ConcurrentDictionary<string, ImageSource> images = new ConcurrentDictionary<string, ImageSource>();
        public static event Action<Avis> Arrive; public static event Action<uint> Parti;
        public static bool Actif { get { return Reglages.Lire("avis"); } }
        public static volatile bool Permis = true;

        public static void Lancer()
        {
            Banniere.Regler(); if (!Actif) { vus = null; return; } Regarder(); if (garde != null) return; Signal f = delegate { Regarder(); return 0; };
            try { if (RtlSubscribeWnfStateChangeNotification(out abonne, NOMBRE, 0, f, IntPtr.Zero, IntPtr.Zero, 0, 0) == 0) garde = f; else Journal.Noter("avis", "signal refuse"); } catch (EntryPointNotFoundException) { Journal.Noter("avis", "signal absent"); }
        }
        // « Ne pas deranger » de Windows : rien ne sort non plus dans l'ilot.
        public static bool Calme { get { try { ulong q = CALME; uint t, n = 16; var b = new byte[16]; return NtQueryWnfStateData(ref q, IntPtr.Zero, IntPtr.Zero, out t, b, ref n) == 0 && n >= 4 && BitConverter.ToInt32(b, 0) != 0; } catch (EntryPointNotFoundException) { return false; } } }

        // Tout ce qui attend, le plus recent d'abord : pour le volet de l'heure. Lu a l'ouverture du volet, jamais garde sur le disque.
        public static async Task<List<Avis>> Tous()
        {
            var r = new List<Avis>(); var e = UserNotificationListener.Current; var s = e.GetAccessStatus(); if (s == UserNotificationListenerAccessStatus.Unspecified) s = await e.RequestAccessAsync().Fin(); Permis = s == UserNotificationListenerAccessStatus.Allowed; if (!Permis) return r;
            foreach (var n in (await e.GetNotificationsAsync(NotificationKinds.Toast).Fin()).OrderByDescending(x => x.CreationTime).Take(40)) { var a = Faire(n); if (a == null) continue; a.Quand = n.CreationTime.LocalDateTime; a.Image = await Portrait(a.Appli, n); r.Add(a); } return r;
        }
        public static void Jeter(uint n) { Task.Run(delegate { try { UserNotificationListener.Current.RemoveNotification(n); } catch (Exception e) { Journal.Noter("avis", e.GetType().Name); } }); }
        public static void Vider() { Task.Run(delegate { try { UserNotificationListener.Current.ClearNotifications(); } catch (Exception e) { Journal.Noter("avis", e.GetType().Name); } }); }

        // Un seul regard a la fois ; un signal recu pendant ce temps en demande un autre.
        static void Regarder()
        {
            encore = true; if (Interlocked.CompareExchange(ref occupe, 1, 0) != 0) return; Task.Run(async delegate
            {
                try { while (encore) { encore = false; await Lire(); } } catch (Exception e) { Banniere.Montrer(); Journal.Noter("avis", e.GetType().Name + " " + e.HResult.ToString("X8")); } finally { Interlocked.Exchange(ref occupe, 0); } if (encore) Regarder();
            });
        }
        static async Task Lire()
        {
            if (!Actif) return; var e = UserNotificationListener.Current; var s = e.GetAccessStatus(); if (s == UserNotificationListenerAccessStatus.Unspecified) s = await e.RequestAccessAsync().Fin(); bool oui = s == UserNotificationListenerAccessStatus.Allowed; if (oui != Permis) { Permis = oui; Banniere.Regler(); } if (!oui) return;
            var l = await e.GetNotificationsAsync(NotificationKinds.Toast).Fin(); var avant = vus; vus = new HashSet<uint>(l.Select(n => n.Id)); if (avant == null) return;
            var p = Parti; if (p != null) foreach (uint i in avant) if (!vus.Contains(i)) p(i);
            var neufs = l.Where(n => !avant.Contains(n.Id)).OrderBy(n => n.CreationTime).ToList(); if (neufs.Count == 0) return; if (Calme) { Banniere.Montrer(); return; } // une alarme ou un appel prioritaire passe quand meme : Windows le montre
            foreach (var n in neufs) { var a = (DateTimeOffset.Now - n.CreationTime).TotalSeconds < 90 ? Faire(n) : null; if (a == null) { Banniere.Montrer(); continue; } Banniere.Prise(); a.Image = await Portrait(a.Appli, n); var f = Arrive; if (f != null) f(a); }
        }

        static readonly string[] systeme = { "Windows.SystemToast.", "Microsoft.ScreenSketch", "windows.immersivecontrolpanel" };
        static readonly HashSet<string> sonne = new HashSet<string> { "Appel", "Call", "Llamada", "Chiamata", "Chamada", "Звонок", "通话", "通話", "مكالمة" }; // le titre d'un appel, dans plusieurs langues
        static readonly Regex entrant = new Regex(@"appel\b.*\bentrant|vous appelle|t.appelle|incoming\b.*\bcall|is calling", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        // Les applications discretes, « avisdiscrets » = nom|nom>adresse : reconnues a leur nom, ou a l'adresse du site quand elles passent par un navigateur.
        static readonly char[] barre = { '|' }; static string[][] Discretes { get { return Reglages.Texte("avisdiscrets", "").Split(barre, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split('>')).ToArray(); } }
        static bool Meme(string nom, string q) { return nom != null && nom.StartsWith(q, StringComparison.OrdinalIgnoreCase) && (nom.Length == q.Length || !char.IsLetterOrDigit(nom[q.Length])); } // « Nom » vaut aussi pour « Nom Beta »
        static string Discret(string nom, List<string> t) { foreach (var p in Discretes) if (Meme(nom, p[0]) || t.Any(x => x.Trim() == p[0] || p.Length > 1 && p[1] != "" && x.IndexOf(p[1], StringComparison.OrdinalIgnoreCase) >= 0)) return p[0]; return null; }
        // Une appli dont on cache les messages, reconnue au titre de sa fenetre.
        public static bool Discrete(string titre) { return Discretes.Any(p => p[0].Trim().Length > 2 && System.Text.RegularExpressions.Regex.IsMatch(titre ?? "", @"(?:^|[^\w])" + System.Text.RegularExpressions.Regex.Escape(p[0].Trim()) + @"(?:$|[^\w])")); }
        public static bool EstDiscret(string nom) { return Discretes.Any(p => Meme(nom, p[0])); }
        public static void Taire(string nom) { var l = Discretes.ToList(); if (l.RemoveAll(p => Meme(nom, p[0])) == 0) l.Add(new[] { nom }); Reglages.Ecrire("avisdiscrets", string.Join("|", l.Select(p => string.Join(">", p)))); }
        static Avis Faire(UserNotification n)
        {
            string id = "", nom = ""; try { id = n.AppInfo.AppUserModelId; nom = n.AppInfo.DisplayInfo.DisplayName; } catch (Exception) { } var t = new List<string>(); try { var v = n.Notification.Visual.GetBinding(KnownNotificationBindings.ToastGeneric); if (v != null) t = v.GetTextElements().Select(x => (x.Text ?? "").Trim()).Where(x => x != "").ToList(); } catch (Exception) { }
            if (systeme.Any(x => id.StartsWith(x, StringComparison.OrdinalIgnoreCase))) return null; string q = Discret(nom, t); bool site = q != null && !Meme(nom, q); if (!Noter(site ? q.ToLowerInvariant() : id, q ?? nom)) return null; return Composer(n.Id, id, q ?? nom, t, q != null);
        }
        public static Avis Composer(uint n, string id, string nom, List<string> t, bool discret)
        {
            var a = new Avis { Id = n, Appli = id, Nom = nom, Secret = discret }; if (discret) { a.Appel = t.Any(x => sonne.Contains(x) || x.Length < 120 && entrant.IsMatch(x)); a.Titre = nom; a.Texte = a.Appel ? Tr._("Appel") : Tr._("Nouvelle notification"); return a; }
            a.Appel = t.Any(x => x.Length < 120 && entrant.IsMatch(x)); if (!Reglages.Lire("avistexte") || t.Count == 0) { a.Titre = nom; a.Texte = a.Appel ? Tr._("Appel") : Tr._("Nouvelle notification"); return a; }
            a.Titre = Une(t[0], 80); a.Texte = t.Count > 1 ? Une(string.Join(" · ", t.Skip(1).Take(2)), 260) : nom; return a;
        }
        static string Une(string t, int n) { t = Regex.Replace(t, @"\s+", " "); return t.Length > n ? t.Substring(0, n) + "…" : t; }

        // --- les applications deja vues, et celles qu'on ne veut pas ici : « avisapplis » = 1>identite>nom|0>identite>nom ---
        static readonly object verrou = new object();
        public static List<string[]> Applications { get { return Reglages.Texte("avisapplis", "").Split('|').Select(x => x.Split('>')).Where(x => x.Length == 3).ToList(); } }
        static bool Noter(string id, string nom)
        {
            if (id == "") return true; id = id.Replace('|', ' ').Replace('>', ' '); lock (verrou) { var l = Applications; var x = l.FirstOrDefault(y => y[1] == id); if (x != null) return x[0] != "0"; l.Add(new[] { "1", id, Une((nom == "" ? id : nom).Replace('|', ' ').Replace('>', ' '), 40) }); Garder(l.Skip(Math.Max(0, l.Count - 24))); return true; }
        }
        static void Garder(IEnumerable<string[]> l) { Reglages.Ecrire("avisapplis", string.Join("|", l.Select(x => string.Join(">", x)))); }
        public static void Basculer(string id) { lock (verrou) { var l = Applications; foreach (var x in l) if (x[1] == id) x[0] = x[0] == "0" ? "1" : "0"; Garder(l); } }

        // L'icone que Windows montre pour cette application ; a defaut, celle donnee avec la notification.
        static async Task<ImageSource> Portrait(string id, UserNotification n)
        {
            ImageSource i; if (images.TryGetValue(id, out i)) return i; try { if (id != "") i = Applis.IconeSure("shell:AppsFolder\\" + id, 96, 900, ApartmentState.MTA); } catch (Exception) { }
            if (i == null) try { using (var f = await n.AppInfo.DisplayInfo.GetLogo(new Windows.Foundation.Size(96, 96)).OpenReadAsync().Fin()) i = await Attente.Image(f, 96); } catch (Exception) { } if (i != null) { if (i.CanFreeze && !i.IsFrozen) i.Freeze(); images[id] = i; } return i;
        }

        // --- un clic : la fenetre deja ouverte passe devant, sinon l'application se lance ; la notification est alors rangee ---
        [StructLayout(LayoutKind.Sequential, Pack = 4)] struct Cle { public Guid G; public uint N; }
        [StructLayout(LayoutKind.Sequential)] struct Valeur { public ushort T, A, B, C; public IntPtr P, Q; }
        [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IProprietes { int Combien(out uint n); int Cle(uint i, out Cle k); [PreserveSig] int GetValue(ref Cle k, out Valeur v); }
        [DllImport("shell32.dll")] static extern int SHGetPropertyStoreForWindow(IntPtr h, ref Guid g, [MarshalAs(UnmanagedType.Interface)] out IProprietes s);
        [DllImport("ole32.dll")] static extern int PropVariantClear(ref Valeur v);
        static string Identite(IntPtr h)
        {
            var g = typeof(IProprietes).GUID; IProprietes s; if (SHGetPropertyStoreForWindow(h, ref g, out s) != 0 || s == null) return null; var k = new Cle { G = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), N = 5 }; Valeur v; string r = null; try { if (s.GetValue(ref k, out v) == 0) { if (v.T == 31) r = Marshal.PtrToStringUni(v.P); PropVariantClear(ref v); } } finally { Marshal.ReleaseComObject(s); } return r;
        }
        public static void Ouvrir(Avis a)
        {
            if (string.IsNullOrEmpty(a.Appli)) return; IntPtr h = LeDock.Fenetres().FirstOrDefault(x => string.Equals(Identite(x), a.Appli, StringComparison.OrdinalIgnoreCase)); if (h != IntPtr.Zero) LeDock.Montrer(h); else Barre.Ouvrir("explorer.exe", "shell:AppsFolder\\" + a.Appli);
            if (a.Appel || a.Id == 0) return; uint n = a.Id; Task.Run(delegate { try { UserNotificationListener.Current.RemoveNotification(n); } catch (Exception) { } });
        }
    }

    // La banniere de Windows, en bas a droite : invisible par defaut, rendue des que l'ilot ne montre pas la meme chose (application non choisie,
    // alarme, ilot occupe, lecture impossible) et pour un appel, car « Accepter » et « Refuser » sont dessus. Aucun reglage de Windows n'est touche.
    static class Banniere
    {
        static readonly HashSet<string> titres = new HashSet<string> { "Nouvelle notification", "New notification", "Neue Benachrichtigung", "Nueva notificación", "Notificación nueva", "Nova notificação", "Nuova notifica", "Nieuwe melding" }; // le titre de la fenetre suit la langue de Windows
        static readonly W32.WinEventProc rappel = Evenement; static Dispatcher fil; static DispatcherTimer doute; static IntPtr w, crochet; static bool montre; static int ilots; static long couvert;
        public static bool Gardee { get { return Reglages.Lire("avisbanniere", false); } }

        public static void Compter(int n) { fil = Dispatcher.CurrentDispatcher; ilots += n; Regler(); }
        public static void Regler()
        {
            if (Ailleurs(Regler)) return; try
            {
                if (ilots > 0 && Notifs.Actif && Notifs.Permis && !Gardee)
                {
                    if (doute == null) { doute = new DispatcherTimer(); doute.Tick += delegate { doute.Stop(); Trancher(); }; } if (crochet == IntPtr.Zero) crochet = W32.SetWinEventHook(0x8017, 0x8018, IntPtr.Zero, rappel, 0, 0, 0); if (!W32.IsWindow(w)) { w = Fenetres().FirstOrDefault(); montre = false; } if (!montre) Voiler(true); return;
                }
                if (crochet != IntPtr.Zero) W32.UnhookWinEvent(crochet); crochet = IntPtr.Zero; if (doute != null) doute.Stop(); montre = false; Rendre(w); w = IntPtr.Zero;
            }
            catch (Exception e) { Journal.Noter("banniere", e); }
        }
        // Si GlowUp a ete coupe net : « GlowUp.exe --taches », appele par la restauration.
        public static void Rendre() { foreach (var h in Fenetres()) Rendre(h); }
        static void Rendre(IntPtr h) { if (!W32.IsWindow(h)) return; int ex = W32.GetWindowLong(h, -20); if ((ex & 0x80000) == 0) return; W32.SetLayeredWindowAttributes(h, 0, 255, 2); W32.SetWindowLong(h, -20, ex & ~0x80020); }

        static bool Ailleurs(Action a) { if (fil == null) return true; if (fil.CheckAccess()) return false; fil.BeginInvoke(a); return true; }
        static bool Est(IntPtr h) { return W32.Classe(h) == "Windows.UI.Core.CoreWindow" && titres.Contains(W32.Titre(h)); }
        static IEnumerable<IntPtr> Fenetres() { IntPtr h = IntPtr.Zero; for (int i = 0; i < 200 && (h = W32.FindWindowEx(IntPtr.Zero, h, "Windows.UI.Core.CoreWindow", null)) != IntPtr.Zero; i++) if (Est(h)) yield return h; }
        static void Voiler(bool o)
        {
            if (!W32.IsWindow(w)) return; int ex = W32.GetWindowLong(w, -20), n = o ? ex | 0x80020 : ex & ~0x20; if (n != ex) W32.SetWindowLong(w, -20, n); if ((n & 0x80000) != 0) W32.SetLayeredWindowAttributes(w, 0, (byte)(o ? 0 : 255), 2); // 0x20 : la souris passe au travers
        }
        static void Attendre(int ms) { doute.Stop(); doute.Interval = TimeSpan.FromMilliseconds(ms); doute.Start(); }
        // L'ilot s'en occupe. Plusieurs a la suite : Windows sort ses bannieres l'une apres l'autre, chacune compte.
        public static void Prise() { long t = DateTime.Now.Ticks; Interlocked.Exchange(ref couvert, Math.Max(t, Interlocked.Read(ref couvert)) + 8 * TimeSpan.TicksPerSecond); }
        public static void Montrer() { if (Ailleurs(Montrer) || crochet == IntPtr.Zero) return; montre = true; Voiler(false); Attendre(3000); }
        // La fenetre se montre ou se cache ; Windows peut aussi l'avoir recreee.
        static void Evenement(IntPtr k, uint e, IntPtr h, int o, int c, uint t, uint ms)
        {
            if (o != 0 || c != 0 || h == IntPtr.Zero || crochet == IntPtr.Zero) return; try
            {
                if (h != w) { if (W32.IsWindow(w) || !Est(h)) return; w = h; if (!montre) Voiler(true); } if (e == 0x8017) { montre = false; doute.Stop(); Voiler(true); } else if (!montre) Attendre(1500);
            }
            catch (Exception x) { Journal.Noter("banniere", x); }
        }
        // Une banniere dont l'ilot n'a pas entendu parler : on la rend. Rendue pour rien (Windows n'en a pas sorti) : on la reprend.
        static void Trancher() { if (!W32.IsWindow(w)) { montre = false; return; } bool dehors = !W32.Voilee(w); if (montre) { if (!dehors) { montre = false; Voiler(true); } } else if (dehors && DateTime.Now.Ticks > Interlocked.Read(ref couvert)) Montrer(); }
    }

    partial class Encoche
    {
        Avis avis; double avisHaut = 66; const string Combine = "M 6.6,10.8 C 8,13.6 10.4,15.9 13.2,17.4 L 15.4,15.2 C 15.7,14.9 16.1,14.8 16.4,15 C 17.5,15.4 18.7,15.6 20,15.6 C 20.6,15.6 21,16 21,16.6 V 20 C 21,20.6 20.6,21 20,21 C 10.6,21 3,13.4 3,4 C 3,3.4 3.4,3 4,3 H 7.5 C 8.1,3 8.5,3.4 8.5,4 C 8.5,5.3 8.7,6.5 9.1,7.6 C 9.2,7.9 9.1,8.3 8.8,8.6 Z";
        bool Carte { get { return onglet == "arrivee" || onglet == "avis"; } } // un petit panneau qui sort et rentre tout seul
        void Avertir()
        {
            Action<Avis> arrive = a => Dispatcher.BeginInvoke(new Action(delegate { if (ferme) return; bool pris = false; try { pris = Aviser(a); } catch (Exception e) { Journal.Noter("avis", e.GetType().Name); } if (!pris || a.Appel) Banniere.Montrer(); })); Action<uint> parti = i => Dispatcher.BeginInvoke(new Action(delegate { if (ferme || avis == null || avis.Id != i) return; if (ouverte && onglet == "avis") Fermer(); avis = null; }));
            Notifs.Arrive += arrive; Notifs.Parti += parti; Closing += delegate { Notifs.Arrive -= arrive; Notifs.Parti -= parti; Banniere.Compter(-1); }; Banniere.Compter(1); Notifs.Lancer();
        }
        // Faux : l'ilot n'a pas pu la montrer, la banniere de Windows s'en charge.
        bool Aviser(Avis a)
        {
            if (cede || Transfere || frappe) return false; bool la = ouverte && onglet == "avis"; if (la && avis != null && avis.Appel && !a.Appel) return false; // un appel qui sonne garde sa place
            if (ouverte && !la && !a.Appel && (IsMouseOver || tire || onglet == "arrivee")) return false; avis = a; Mesurer(a); if (la) { Remplir(); Ajuster(220); ouvert.BeginAnimation(OpacityProperty, Ui.Anim(.25, 1, 200)); } else Ouvrir("avis"); Tenir(a.Appel ? 60000 : 5500); return true;
        }
        void Mesurer(Avis a) { var t = Mot(a.Texte, 12, FontWeights.Normal, "#FFFFFF", 0); t.FontFamily = Police.Texte; t.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); avisHaut = !a.Appel && t.DesiredSize.Width > 222 ? 80 : 66; }
        // L'icone, qui, quoi. Toute la carte se clique. Un appel reste tant qu'il sonne : on repond dans l'application.
        void Notifier(Canvas c)
        {
            var a = avis; if (a == null) return; double y = (avisHaut - 42) / 2; var fond = Poser(c, new Border { Width = LO, Height = avisHaut, Background = Brushes.Transparent, Cursor = Cursors.Hand }, 0, 0); fond.MouseLeftButtonUp += delegate { Repondre(a); };
            var im = a.Image != null ? (UIElement)new Image { Source = a.Image, Width = 42, Height = 42, IsHitTestVisible = false } : new Border { Width = 42, Height = 42, CornerRadius = new CornerRadius(10), Background = a.Secret ? new LinearGradientBrush(Dessin.C("#4FA8FF"), Dessin.C("#1456E0"), 90) : (Brush)Dessin.B("#3A3A40"), IsHitTestVisible = false, Child = new TextBlock { Text = (a.Nom ?? "").Length > 0 ? a.Nom.Substring(0, 1).ToUpper() : "•", FontSize = 20, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); Poser(c, im, 17, y);
            double l = a.Appel ? 156 : 222; var t1 = Poser(c, Mot(a.Titre, 13.5, FontWeights.SemiBold, "#FFFFFF", l), 71, avisHaut > 66 ? 13 : 15); t1.IsHitTestVisible = false; var t2 = Mot(a.Texte, 12, FontWeights.Normal, a.Appel ? "#30D158" : "#A6FFFFFF", l); t2.TextWrapping = TextWrapping.Wrap; t2.LineHeight = 16; t2.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; t2.MaxHeight = avisHaut > 66 ? 32 : 16; t2.IsHitTestVisible = false; Poser(c, t2, 71, avisHaut > 66 ? 33 : 35);
            if (!a.Appel) { var x = Pastille("croix", 11, false); x.Width = 22; x.ToolTip = Tr._("Fermer"); x.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Fermer(); }; Poser(c, x, LO - 38, (avisHaut - 20) / 2); return; }
            Func<string, string, double, UIElement, Border> rond = (aide, couleur, gauche, dedans) => { var b = new Border { Width = 36, Height = 36, CornerRadius = new CornerRadius(18), Background = Dessin.B(couleur), Child = dedans, ToolTip = aide, Cursor = Cursors.Hand }; Ui.Reagir(b, 1.08); return Poser(c, b, gauche, (avisHaut - 36) / 2); };
            var non = rond(Tr._("Cacher (l’appel continue de sonner)"), "#3A3A40", LO - 96, new Sym("croix", 13, Brushes.White)); non.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Fermer(); };
            var cb = new Path { Data = Geometry.Parse(Combine), Fill = Brushes.White, Width = 18, Height = 18, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, RenderTransformOrigin = new Point(.5, .5) }; var oui = rond(Tr._("Ouvrir pour répondre"), "#30D158", LO - 52, cb); oui.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Repondre(a); };
            if (essai) return; var r = new RotateTransform(); cb.RenderTransform = r; var v = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(1500), RepeatBehavior = new RepeatBehavior(40) }; Timeline.SetDesiredFrameRate(v, 24); int[] angles = { 0, -14, 14, -11, 11, -6, 0 }; for (int i = 0; i < angles.Length; i++) v.KeyFrames.Add(new LinearDoubleKeyFrame(angles[i], KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(i * 80)))); r.BeginAnimation(RotateTransform.AngleProperty, v); cb.Unloaded += delegate { r.BeginAnimation(RotateTransform.AngleProperty, null); };
        }
        void Repondre(Avis a) { if (tire) return; Fermer(); try { Notifs.Ouvrir(a); } catch (Exception e) { Journal.Noter("avis", e.GetType().Name); } }

        public static IEnumerable<Article> MenuAvis()
        {
            yield return Article.Bascule(Tr._("Afficher en haut de l’écran"), "avis", Notifs.Lancer); if (!Notifs.Permis) { yield return Article.De(Tr._("Autoriser dans Windows…"), delegate { Barre.Ouvrir("ms-settings:privacy-notifications"); }); yield break; }
            yield return Article.Bascule(Tr._("Avec le nom et le message"), "avistexte", null); yield return Article.Choix(Tr._("Garder aussi la bannière de Windows"), Banniere.Gardee, delegate { Reglages.Ecrire("avisbanniere", !Banniere.Gardee); Banniere.Regler(); }); yield return Article.Sep; yield return Article.Entete(Tr._("Applications")); var l = Notifs.Applications.OrderBy(x => x[2], StringComparer.CurrentCultureIgnoreCase).ToList(); if (l.Count == 0) yield return Article.Info(Tr._("Elles apparaissent ici à leur première notification"));
            foreach (var x in l) { string id = x[1]; yield return Article.Choix(x[2] + (Notifs.EstDiscret(x[2]) ? Tr._(" · toujours discret") : ""), x[0] != "0", delegate { Notifs.Basculer(id); }); }
            if (l.Count > 0) yield return Article.Sous(Tr._("Toujours discrètes (ni nom ni message)"), delegate { return l.Select(x => Article.Choix(x[2], Notifs.EstDiscret(x[2]), delegate { Notifs.Taire(x[2]); })); });
            yield return Article.Sep; yield return Article.De(Tr._("Essayer un message"), delegate { Montre(false); }); yield return Article.De(Tr._("Essayer un appel"), delegate { Montre(true); }); yield return Article.De(Tr._("Réglages Notifications…"), delegate { Preferences.Ouvrir("notifications"); });
        }
        static Avis Exemple(bool appel) { return new Avis { Nom = "GlowUp", Titre = appel ? "Awa" : "Awa", Texte = appel ? Tr._("Appel vocal entrant") : Tr._("On se retrouve à 18 h devant la gare ?"), Appel = appel }; }
        public static void Montre(bool appel) { if (Moi == null) return; Moi.Aviser(Exemple(appel)); if (appel) Moi.Tenir(9000); }
        static void DemontrerAvis(Action<bool, Action<Encoche>> ajoute)
        {
            Action<Encoche, Avis> pose = (e, a) => { e.avis = a; e.Mesurer(a); e.Ouvrir("avis"); }; ajoute(true, e => pose(e, Exemple(false))); ajoute(false, e => pose(e, new Avis { Nom = "Messages", Titre = "Famille", Texte = "Moussa : je passe prendre le pain, dites-moi si vous voulez autre chose pour ce soir avant que ça ferme, sinon je rentre" }));
            ajoute(true, e => pose(e, Exemple(true))); ajoute(false, e => pose(e, Notifs.Composer(0, "", "Messages", new List<string> { "Messages", "Awa : texte qui ne doit jamais sortir" }, true))); ajoute(true, e => pose(e, Notifs.Composer(0, "", "Messages", new List<string> { "Messages", "Appel" }, true)));
        }
    }
}
