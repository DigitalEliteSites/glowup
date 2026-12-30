// GlowUp, Dock : icones agrandies sous la souris, rebond au lancement, bulles, menus, reorganisation. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using WF = System.Windows.Forms;

namespace GlowUp
{
    static partial class W32
    {
        [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint c);
        [DllImport("user32.dll")] public static extern bool RegisterShellHookWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool DeregisterShellHookWindow(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool SetProp(IntPtr h, string n, IntPtr v);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr RemoveProp(IntPtr h, string n);
        public static bool Voilee(IntPtr h) { int v; return DwmGetWindowAttribute(h, 14, out v, 4) == 0 && v != 0; }

        [StructLayout(LayoutKind.Sequential, Pack = 4)] struct CLE { public Guid g; public uint n; }
        [StructLayout(LayoutKind.Explicit, Size = 24)] struct VAR { [FieldOffset(0)] public ushort vt; [FieldOffset(8)] public IntPtr p; }
        [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMagasin { [PreserveSig] int GetCount(out uint n); [PreserveSig] int GetAt(uint i, out CLE k); [PreserveSig] int GetValue(ref CLE k, out VAR v); }
        [DllImport("shell32.dll")] static extern int SHGetPropertyStoreForWindow(IntPtr h, ref Guid i, [MarshalAs(UnmanagedType.Interface)] out IMagasin o);
        [DllImport("ole32.dll")] static extern int PropVariantClear(ref VAR v);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetApplicationUserModelId(IntPtr p, ref int n, StringBuilder s);
        // Identite d'application declaree par la fenetre, ou par son processus.
        public static string Identite(IntPtr h)
        {
            var g = new Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"); IMagasin m;
            if (SHGetPropertyStoreForWindow(h, ref g, out m) == 0 && m != null) try { var k = new CLE { g = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), n = 5 }; VAR v; if (m.GetValue(ref k, out v) == 0) try { if (v.vt == 31 && v.p != IntPtr.Zero) return Marshal.PtrToStringUni(v.p); } finally { PropVariantClear(ref v); } } finally { Marshal.ReleaseComObject(m); }
            uint pid; GetWindowThreadProcessId(h, out pid); IntPtr p = OpenProcess(0x1000, false, pid); if (p == IntPtr.Zero) return null; try { int n = 512; var s = new StringBuilder(n); return GetApplicationUserModelId(p, ref n, s) == 0 ? s.ToString() : null; } finally { CloseHandle(p); }
        }
        [StructLayout(LayoutKind.Sequential)] struct CORBEILLE { public int taille; public long octets, nombre; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHQueryRecycleBin(string r, ref CORBEILLE c);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern int SHEmptyRecycleBin(IntPtr h, string r, uint f);
        public static bool CorbeillePleine() { var c = new CORBEILLE(); c.taille = Marshal.SizeOf(c); return SHQueryRecycleBin(null, ref c) == 0 && c.nombre > 0; }
    }

    class Element
    {
        public string Cle, Nom, Exe; public Appli Appli; public bool Garde, Fixe; public List<IntPtr> Fenetres = new List<IntPtr>(); public Action Clic;
        public Image Vue; public Ellipse Point; public TranslateTransform Saut = new TranslateTransform(); public ScaleTransform Zoom = new ScaleTransform(1, 1); public double X, Z = 1, Apparition = 1; public DateTime Lance, Depuis; public BitmapSource Brut; public IntPtr Mini; // Mini : fenetre reduite, posee a droite du trait
    }

    // La barre des taches de Windows laisse la place au Dock : elle passe en masquage automatique, le reglage prevu par Windows, et redevient visible quand
    // GlowUp se ferme. « taches=visible » dans reglages.txt retient qu'il faut la rendre, meme apres une coupure. Deja masquee par l'utilisateur : on n'y touche pas.
    static class Taches
    {
        static int Etat { get { var d = new W32.APPBARDATA(); d.cbSize = Marshal.SizeOf(d); return (int)W32.SHAppBarMessage(4, ref d).ToInt64(); } }
        static void Poser(int e) { var d = new W32.APPBARDATA { hWnd = W32.FindWindow("Shell_TrayWnd", null), lParam = new IntPtr(e) }; d.cbSize = Marshal.SizeOf(d); W32.SHAppBarMessage(10, ref d); }
        public static void Ranger() { int e = Etat; if ((e & 1) != 0) return; Reglages.Ecrire("taches", "visible"); Poser(e | 1); }
        public static void Rendre() { Decouvrir(); if (Reglages.Texte("taches", "") != "visible") return; Poser(Etat & ~1); Reglages.Ecrire("taches", ""); }

        // Rangee, elle remonte des qu'une application l'appelle (elle clignote, elle s'ouvre, elle finit un travail). Tant que GlowUp tourne, elle est donc
        // aussi rendue transparente et laisse passer les clics : on ne la voit jamais. Elle redevient normale quand GlowUp se ferme.
        static IntPtr couverte; static DateTime demandee = DateTime.MinValue; public static bool Couverte { get { return couverte != IntPtr.Zero; } }
        public static void Couvrir()
        {
            var h = W32.FindWindow("Shell_TrayWnd", null); if (h == IntPtr.Zero) { couverte = h; return; }
            if (demandee != DateTime.MinValue) { if ((DateTime.Now - demandee).TotalSeconds < 2.5 || !Garde.Rangee(h)) return; demandee = DateTime.MinValue; }
            if (h == couverte && Garde.EstVoilee(h)) return; Garde.Voiler(h, true); couverte = h;
        }
        static void Decouvrir() { if (couverte == IntPtr.Zero) return; var h = couverte; couverte = IntPtr.Zero; Garde.Voiler(h, false); }
        // Demandee dans le menu du Dock : elle se montre, et se recache quand elle redescend.
        public static void Montrer() { demandee = DateTime.Now; Decouvrir(); W32.ToucheWin(0x54); }
    }

    // Bande invisible de 3 px tout en bas : elle montre le Dock et empeche la barre des taches de sortir a sa place.
    class Lisiere : Vitre
    {
        public Lisiere()
        {
            Title = "GlowUp - lisière"; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Topmost = true; AllowsTransparency = true; Background = Dessin.B("#01000000");
            Left = 0; Height = 3; Top = SystemParameters.PrimaryScreenHeight - 3; Width = SystemParameters.PrimaryScreenWidth;
            SourceInitialized += delegate { var h = new WindowInteropHelper(this).Handle; W32.SetWindowLong(h, -20, W32.GetWindowLong(h, -20) | 0x08000080); };
        }
    }

    class LeDock : Vitre
    {
        const double Pas = 1.27, Zone = 118; int Reserve { get { return (int)Math.Round(S + 40); } } public static LeDock Moi;
        double S = 46, HautDock, Rayon; const double BasDock = 7;
        readonly Canvas racine = new Canvas(), scene = new Canvas(); readonly Image fg = new Image(), fm = new Image { Stretch = Stretch.Fill }, fd = new Image(); readonly TranslateTransform glisse = new TranslateTransform(); Image vif; double vifX, but; int photo, serie; bool vole, passe; DateTime passeA = DateTime.MinValue; bool Perce { get { return vif != null || photo != 0; } } // taille dans la fenetre qu'il recouvre, et non dans le fond d'ecran
        readonly Border bulle = new Border { CornerRadius = new CornerRadius(8), Background = Dessin.B("#D8343440"), BorderBrush = Dessin.B("#38FFFFFF"), BorderThickness = new Thickness(1), Padding = new Thickness(10, 4, 10, 5), IsHitTestVisible = false, Visibility = Visibility.Hidden }; readonly TextBlock mot = new TextBlock { Foreground = Brushes.White, FontSize = 13 };
        readonly Rectangle trait = new Rectangle { Width = 1, Fill = Dessin.B("#66FFFFFF"), IsHitTestVisible = false }; readonly Border prise = new Border { Background = Dessin.B("#01000000") };
        readonly Lisiere lisiere = new Lisiere(); readonly DispatcherTimer veille = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) }; readonly int msgShell = W32.RegisterWindowMessage("SHELLHOOK"), msgBarre = W32.RegisterWindowMessage("GlowUpDock");
        List<Element> tout = new List<Element>(); IntPtr hwnd; double souris = double.NaN, base0, largeur, taux; bool rendu, montre = true, dessus, fixe, inscrit, ferme, pleine; Element survol, tire; Point depart; bool bouge; DateTime sortie = DateTime.MinValue, corbeille = DateTime.MinValue; BitmapSource plaque; string plaqueDe; int jour;
        static readonly uint moi = (uint)Process.GetCurrentProcess().Id;

        // --- ce que la fenetre Reglages change : la taille (de 32 a 64 points), la force de l'agrandissement, les points sous les apps ouvertes ---
        static double Part(string cle, double d) { int v; return int.TryParse(Reglages.Texte(cle, ""), out v) ? Math.Max(0, Math.Min(100, v)) / 100.0 : d; }
        static double taille = -1, loupe = -1; bool attend;
        public static double Taille { get { if (taille < 0) taille = Part("docktaille", .4375); return taille; } set { taille = Math.Max(0, Math.Min(1, value)); if (Moi != null) Moi.Retailler(); } }
        public static double Loupe { get { if (loupe < 0) loupe = Part("dockloupe", .5); return loupe; } set { loupe = Math.Max(0, Math.Min(1, value)); } }
        double Force { get { return Math.Min(.2 + Loupe * .84, Zone / S - 1); } }
        void Retailler() { if (attend) return; attend = true; Dispatcher.BeginInvoke(new Action(delegate { attend = false; if (ferme) return; bool pris = vif != null; if (pris) Vitrer(false); Disposer(); Sortir(true); if (pris || revitre != null && revitre.IsEnabled) Revitrer(); }), DispatcherPriority.Background); }
        // Le verre revient une fois la taille choisie, a partir d'une image prise sans le Dock : sinon ses propres icones se refletaient dedans.
        DispatcherTimer revitre; void Revitrer()
        {
            if (revitre == null) { revitre = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(360) }; revitre.Tick += delegate { revitre.Stop(); if (ferme || !montre || vif != null || !couvert || !EnVerre) return; Verre.Effacer(this); try { Vitrer(true); } finally { Verre.Rendre(this); } }; } revitre.Stop(); revitre.Start();
        }
        public static void Recaler() { if (Moi == null || !Moi.inscrit) return; Moi.Inscrire(false); Moi.Inscrire(true); }
        public static void Pointer() { if (Moi != null) Moi.Fenetrer(); }
        public static void Reprendre() { if (Moi != null) Moi.Revenir(); }
        void Revenir() { Reglages.Ecrire("dock", Reglages.Texte("dockdefaut", Defaut)); foreach (var k in tout) Demonter(k); tout.Clear(); Charger(); Fenetrer(); }

        public LeDock()
        {
            Moi = this; Title = "GlowUp - Dock"; Ui.Preparer(this, true); ShowActivated = false; FontFamily = Police.Texte; fixe = Reglages.Texte("dockfixe", "0") == "1";
            Left = 0; Width = SystemParameters.PrimaryScreenWidth; Height = 178; Top = SystemParameters.PrimaryScreenHeight - Height; Content = racine;
            racine.Children.Add(scene); scene.RenderTransform = glisse; scene.Children.Add(prise); foreach (var i in new[] { fg, fm, fd }) { i.IsHitTestVisible = false; scene.Children.Add(i); } scene.Children.Add(trait); bulle.Child = mot; Panel.SetZIndex(bulle, 9); racine.Children.Add(bulle);
            jour = DateTime.Now.Day; Charger();
            MouseMove += delegate(object o, MouseEventArgs e) { Bouger(e.GetPosition(racine)); }; MouseLeave += delegate { if (tire == null) { souris = double.NaN; dessus = false; sortie = DateTime.Now; Survoler(null); Animer(); Dans(530, Veiller); } };
            MouseLeftButtonDown += Appuyer; MouseLeftButtonUp += Relacher; MouseRightButtonUp += delegate(object o, MouseButtonEventArgs e) { Menu(Sous(e.GetPosition(racine))); };
            SourceInitialized += delegate { hwnd = new WindowInteropHelper(this).Handle; W32.SetWindowLong(hwnd, -20, W32.GetWindowLong(hwnd, -20) | 0x08000000); HwndSource.FromHwnd(hwnd).AddHook(Messages); W32.RegisterShellHookWindow(hwnd); if (fixe) Inscrire(true); };
            lisiere.MouseEnter += delegate { Sortir(true); }; Loaded += delegate { lisiere.Show(); Fenetrer(); }; Applis.Changement += Fenetrer;
            veille.Tick += delegate { Veiller(); }; veille.Start();
            Closing += delegate { ferme = true; veille.Stop(); Applis.Changement -= Fenetrer; CompositionTarget.Rendering -= Image; W32.DeregisterShellHookWindow(hwnd); Inscrire(false); lisiere.Close(); if (Moi == this) Moi = null; };
        }

        // --- contenu ---
        static Element Fixe(string cle, string nom, ImageSource i, Action a) { return new Element { Cle = cle, Nom = nom, Fixe = true, Garde = true, Clic = a, Vue = new Image { Source = i } }; }
        Element DeAppli(string id) { var a = Applis.Liste.FirstOrDefault(x => x.Id == id) ?? new Appli { Id = id, Nom = Nommer(id), Cle = "" }; var e = new Element { Cle = "app:" + id, Nom = a.Nom, Appli = a, Vue = new Image { Source = a.Icone ?? Applis.IconeCache(id) } }; return e; }
        static string Nommer(string id) { return id.Split('!')[0].Split('\\').Last().Replace(".exe", "").Split('_')[0]; }

        // Une appli absente du PC est simplement sautee. « dockdefaut= » dans reglages.txt remplace cette liste.
        const string Defaut = "explorateur|launchpad|navigateur|app:Microsoft.OutlookForWindows_8wekyb3d8bbwe!Microsoft.OutlookforWindows|calendrier|app:Microsoft.Windows.Photos_8wekyb3d8bbwe!App|app:SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify|app:5319275A.WhatsAppDesktop_cv1g1gvanyjgm!App|app:Microsoft.VisualStudioCode|app:Microsoft.WindowsStore_8wekyb3d8bbwe!App|app:Microsoft.WindowsCalculator_8wekyb3d8bbwe!App|reglages";
        static string Navigateur()
        {
            try
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\https\UserChoice")) if (k != null)
                    using (var a = Microsoft.Win32.Registry.ClassesRoot.OpenSubKey(k.GetValue("ProgId") + @"\Application")) if (a != null) { var id = a.GetValue("AppUserModelID") as string; if (!string.IsNullOrEmpty(id)) return id; }
            }
            catch (Exception e) { Journal.Noter("navigateur", e.Message); }
            return "MSEdge";
        }
        const string DeWindows = "app:windows.immersivecontrolpanel_cw5n1h2txyewy!microsoft.windows.immersivecontrolpanel";
        static Element Engrenage() { return new Element { Cle = "reglages", Nom = Tr._("Réglages"), Clic = delegate { Preferences.Ouvrir(null); }, Vue = new Image { Source = Tuile.Reglages() } }; }
        void Charger()
        {
            // Une seule fois : l'engrenage du Dock ouvre nos Reglages, comme sur le Mac. Ceux de Windows restent a un clic, dans la page General.
            if (Reglages.Lire("dockengrenage")) { Reglages.Ecrire("dockengrenage", false); string d = Reglages.Texte("dock", ""); if (d.Split('|').Contains(DeWindows)) Reglages.Ecrire("dock", string.Join("|", d.Split('|').Select(k => k == DeWindows ? "reglages" : k))); }
            foreach (var x in Reglages.Texte("dock", Reglages.Texte("dockdefaut", Defaut)).Split('|').Distinct())
            {
                string c = x == "navigateur" ? "app:" + Navigateur() : x; Element e = null; if (c == "explorateur") e = Fixe(c, Tr._("Explorateur"), Tuile.Explorateur(), delegate { Barre.Ouvrir("explorer.exe"); }); else if (c == "launchpad") e = Fixe(c, Tr._("Launchpad"), Tuile.Launchpad(), Launchpad.Basculer); else if (c == "calendrier") e = Fixe(c, Tr._("Calendrier"), Tuile.Calendrier(DateTime.Now), Agenda.Basculer);
                else if (c == "reglages") { e = Engrenage(); e.Garde = true; } else if (c.StartsWith("app:")) { e = DeAppli(c.Substring(4)); e.Garde = true; if (e.Vue.Source == null) continue; } if (e != null) tout.Add(e);
            }
            if (!tout.Any(e => e.Cle == "explorateur")) tout.Insert(0, Fixe("explorateur", Tr._("Explorateur"), Tuile.Explorateur(), delegate { Barre.Ouvrir("explorer.exe"); }));
            tout.Add(Fixe("telechargements", Tr._("Téléchargements"), Tuile.Telechargements(), delegate { Pile.Basculer(Centre(tout.First(x => x.Cle == "telechargements"))); })); tout.Add(Fixe("corbeille", Tr._("Corbeille"), Tuile.Corbeille(false), delegate { Barre.Ouvrir("explorer.exe", "shell:RecycleBinFolder"); }));
            foreach (var e in tout) Monter(e); Disposer(); if (Accueil.EnCours) { montre = false; premier = true; glisse.Y = HautDock + BasDock + 20; }
        }
        void Monter(Element e)
        {
            e.Vue.Stretch = Stretch.Fill; e.Vue.IsHitTestVisible = false; RenderOptions.SetBitmapScalingMode(e.Vue, BitmapScalingMode.HighQuality); var t = new TransformGroup(); t.Children.Add(e.Zoom); t.Children.Add(e.Saut); e.Vue.RenderTransform = t; e.Vue.RenderTransformOrigin = new Point(.5, 1);
            e.Point = new Ellipse { Width = 4, Height = 4, Fill = Dessin.B("#E6FFFFFF"), IsHitTestVisible = false, Opacity = 0 }; scene.Children.Add(e.Vue); scene.Children.Add(e.Point);
        }
        void Demonter(Element e) { scene.Children.Remove(e.Vue); scene.Children.Remove(e.Point); }
        void Sauver() { Reglages.Ecrire("dock", string.Join("|", tout.Where(e => e.Garde && e.Cle != "telechargements" && e.Cle != "corbeille").Select(e => e.Cle))); }

        // --- fenetres ouvertes ---
        public static List<IntPtr> Fenetres()
        {
            var l = new List<IntPtr>(); W32.EnumWindows(delegate(IntPtr h, IntPtr p)
            {
                if (!W32.IsWindowVisible(h)) return true; int ex = W32.GetWindowLong(h, -20); if ((ex & 0x80) != 0 || ((ex & 0x08000000) != 0 && (ex & 0x40000) == 0)) return true; if (W32.GetWindow(h, 4) != IntPtr.Zero && (ex & 0x40000) == 0) return true;
                uint pid; W32.GetWindowThreadProcessId(h, out pid); if (pid == moi && h != Preferences.Poignee || W32.Voilee(h) || W32.Titre(h).Length == 0) return true; var c = W32.Classe(h); if (c == "Progman" || c == "WorkerW" || c == "Windows.UI.Core.CoreWindow" || c.IndexOf("Windhawk", StringComparison.OrdinalIgnoreCase) >= 0) return true; l.Add(h); return true;
            }, IntPtr.Zero); return l;
        }

        readonly Dictionary<IntPtr, string> cles = new Dictionary<IntPtr, string>();
        string CleDe(IntPtr h, out string exe)
        {
            string c; if (h == Preferences.Poignee) { exe = null; return "reglages"; } if (cles.TryGetValue(h, out c)) { exe = null; return c; } uint pid; W32.GetWindowThreadProcessId(h, out pid); exe = W32.CheminProcessus(pid); if (W32.Classe(h) == "CabinetWClass") return cles[h] = "explorateur";
            string id = W32.Identite(h), f = exe; var liste = Applis.Liste; if (liste.Count == 0) return id != null ? "app:" + id : "exe:" + f; // catalogue pas encore lu : on ne memorise pas
            var a = id == null ? null : liste.FirstOrDefault(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase)); if (a == null && f != null && !f.EndsWith("ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase)) a = liste.FirstOrDefault(x => string.Equals(x.Chemin, f, StringComparison.OrdinalIgnoreCase));
            return cles[h] = a != null ? "app:" + a.Id : "exe:" + f;
        }

        // Les applications ouvertes, de la plus recente a la plus ancienne, avec leurs fenetres dans le meme ordre.
        public static List<Groupe> Groupes()
        {
            var l = new List<Groupe>(); if (Moi == null) return SansDock(); foreach (var h in Fenetres()) { string exe, c = Moi.CleDe(h, out exe); var g = l.FirstOrDefault(x => x.Cle == c); if (g == null) { var e = Moi.tout.FirstOrDefault(x => x.Cle == c); l.Add(g = new Groupe { Cle = c, Nom = e == null ? W32.Titre(h) : e.Nom, Icone = e == null ? null : e.Vue.Source }); } g.Fenetres.Add(h); } return l;
        }

        // Le Dock est coupe : les memes groupes, sans lui.
        static List<Groupe> SansDock()
        {
            var l = new List<Groupe>(); foreach (var h in Fenetres())
            {
                uint pid; W32.GetWindowThreadProcessId(h, out pid); string f = W32.CheminProcessus(pid), id = W32.Identite(h); bool hote = f != null && f.EndsWith("ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase); var a = W32.Classe(h) == "CabinetWClass" ? null : Applis.Liste.FirstOrDefault(x => id != null && string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase)) ?? (hote ? null : Applis.Liste.FirstOrDefault(x => string.Equals(x.Chemin, f, StringComparison.OrdinalIgnoreCase)));
                string c = h == Preferences.Poignee ? "reglages" : W32.Classe(h) == "CabinetWClass" ? "explorateur" : a != null ? "app:" + a.Id : hote ? "fenetre:" + h : "exe:" + f; var g = l.FirstOrDefault(x => x.Cle == c); if (g == null) l.Add(g = new Groupe { Cle = c, Nom = a != null ? a.Nom : W32.Titre(h) }); g.Fenetres.Add(h);
            }
            return l;
        }

        void Fenetrer()
        {
            if (ferme) return; try
            {
                var l = Fenetres(); foreach (var k in cles.Keys.Where(k => !l.Contains(k)).ToList()) cles.Remove(k); foreach (var e in tout) e.Fenetres.Clear(); bool change = false, points = Reglages.Lire("dockpoints");
                foreach (var h in l)
                {
                    string exe, c = CleDe(h, out exe); var e = tout.FirstOrDefault(x => x.Cle == c);
                    if (e == null)
                    {
                        if (Applis.Liste.Count == 0 && (DateTime.Now - naissance).TotalSeconds < 15) continue; // catalogue en cours de lecture : l'appli est peut-etre deja dans le Dock
                        if (c == "reglages") e = Engrenage(); else if (c.StartsWith("app:")) e = DeAppli(c.Substring(4)); else { e = new Element { Cle = c, Nom = W32.Titre(h), Vue = new Image() }; }
                        if (c != "reglages" && exe == null) { uint pid; W32.GetWindowThreadProcessId(h, out pid); exe = W32.CheminProcessus(pid); } e.Exe = exe; if (e.Vue.Source == null) IconeExe(e, exe); e.Apparition = 0; tout.Insert(Droite, e); Monter(e); change = true;
                    }
                    e.Fenetres.Add(h);
                }
                foreach (var e in tout.Where(x => x.Mini != IntPtr.Zero ? !W32.IsWindow(x.Mini) || (!W32.IsIconic(x.Mini) && (DateTime.Now - x.Depuis).TotalSeconds > 1.5) : !x.Garde && x.Fenetres.Count == 0 && x != tire).ToList()) { if (e.Mini != IntPtr.Zero) Genie.Oublier(e.Mini); tout.Remove(e); Demonter(e); change = true; }
                foreach (var e in tout) { if (e.Appli != null && e.Appli.Cle == "" && Applis.Liste.Count > 0) { var vrai = Applis.Liste.FirstOrDefault(q => q.Id == e.Appli.Id); if (vrai != null) { e.Appli = vrai; e.Nom = vrai.Nom; } else e.Appli.Cle = "?"; } if (e.Appli != null && e.Appli.Icone != null && (e.Vue.Source == null || e.Appli.Habit == Habits.Version) && e.Vue.Source != e.Appli.Icone) e.Vue.Source = e.Appli.Icone; if (e.Fenetres.Count > 0) e.Lance = DateTime.MinValue; e.Point.Opacity = points && e.Fenetres.Count > 0 ? 1 : 0; }
                if (change) Disposer(); Couvrir(l); Indiquer(l);
            }
            catch (Exception x) { Journal.Noter("dock", x); }
        }
        void IconeExe(Element e, string f)
        {
            if (f == null) return; Task.Run(delegate { var i = Applis.IconeSure(f, 128, 1500, ApartmentState.MTA) as BitmapSource; return i; }).ContinueWith(t => Dispatcher.BeginInvoke(new Action(delegate { if (t.IsFaulted || t.Result == null || e.Vue.Source != null) return; e.Brut = t.Result; e.Vue.Source = Habiller(e.Brut); })));
            try { var n = FileVersionInfo.GetVersionInfo(f).FileDescription; if (!string.IsNullOrWhiteSpace(n)) e.Nom = n.Trim(); } catch (FileNotFoundException) { }
        }

        static BitmapSource Habiller(BitmapSource b) { return Habits.Clair ? Tuile.Habiller(b, false) : Habits.Finir(Tuile.Habiller(b, true)); }
        // Nouvel habit (mode sombre, icones teintees...) : les icones maison et celles deja pretes changent tout de suite, les autres suivent.
        public void Vetir()
        {
            if (ferme) return; foreach (var e in tout)
            {
                if (e.Mini != IntPtr.Zero) continue; var i = e.Cle == "explorateur" ? Tuile.Explorateur() : e.Cle == "launchpad" ? Tuile.Launchpad() : e.Cle == "reglages" ? Tuile.Reglages() : e.Cle == "calendrier" ? Tuile.Calendrier(DateTime.Now) : e.Cle == "telechargements" ? Tuile.Telechargements() : e.Cle == "corbeille" ? Tuile.Corbeille(pleine) : e.Brut != null ? Habiller(e.Brut) : e.Appli != null ? Applis.IconeCache(e.Appli.Id, false) : null; if (i != null) e.Vue.Source = i;
            }
        }

        // --- disposition ---
        double Reel(Element e) { return S * Pas * e.Apparition; }
        void Disposer()
        {
            double n = tout.Count, dispo = Width - 60; S = Math.Min(32 + Taille * 32, (dispo - 30) / (n * Pas)); HautDock = S + 24; Rayon = Math.Min(24, HautDock * .34);
            foreach (var e in tout) { e.Vue.Width = e.Vue.Height = S; } Peindre(); Animer();
        }
        const double Marge = 9, Coupure = 17;
        void Peindre()
        {
            double total = tout.Sum(e => Reel(e)) + 2 * Marge + Coupure; base0 = (Width - total) / 2; int dr = Droite; double yb = Height - BasDock - HautDock, bas = Height - BasDock - 13; var z = new double[tout.Count]; double x = base0 + Marge, plus = 0, force = Force; bool grossit = taux > .001 && Reglages.Lire("loupe");
            var c0 = new double[tout.Count]; for (int i = 0; i < tout.Count; i++) { if (i == dr) x += Coupure; double w = Reel(tout[i]); c0[i] = x + w / 2; x += w; }
            for (int i = 0; i < tout.Count; i++) { double d = grossit && !double.IsNaN(derniere) ? Math.Abs(c0[i] - derniere) : Zone; z[i] = 1 + (d < Zone ? taux * force * Math.Pow(Math.Cos(d / Zone * Math.PI / 2), 2) : 0); plus += Reel(tout[i]) * (z[i] - 1); }
            // L'icone sous la souris reste sous la souris : on repartit l'elargissement de part et d'autre.
            double avant = 0; if (grossit && !double.IsNaN(derniere)) for (int i = 0; i < tout.Count; i++) { double w = Reel(tout[i]), g = c0[i] - w / 2; avant += w * (z[i] - 1) * Math.Max(0, Math.Min(1, (derniere - g) / w)); }
            double gauche = base0 - avant; largeur = total + plus; x = gauche + Marge;
            for (int i = 0; i < tout.Count; i++)
            {
                var e = tout[i]; if (i == dr) { Canvas.SetLeft(trait, Math.Round(x + Coupure / 2)); Canvas.SetTop(trait, yb + 12); trait.Height = HautDock - 24; x += Coupure; }
                double w = Reel(e) * z[i]; e.X = x + w / 2; e.Z = z[i]; if (e != tire || !bouge) { Canvas.SetLeft(e.Vue, e.X - S / 2); Canvas.SetTop(e.Vue, bas - S); } e.Zoom.ScaleX = e.Zoom.ScaleY = z[i] * Math.Max(.01, e.Apparition); Canvas.SetLeft(e.Point, e.X - 2); Canvas.SetTop(e.Point, Height - BasDock - 8.5); x += w;
            }
            Fond(gauche, yb, largeur); Canvas.SetLeft(prise, gauche); Canvas.SetTop(prise, yb); prise.Width = largeur; prise.Height = HautDock + BasDock; prise.CornerRadius = new CornerRadius(Rayon, Rayon, 0, 0);
            if (survol != null && bulle.Visibility == Visibility.Visible) { bulle.Measure(new Size(400, 60)); Canvas.SetLeft(bulle, Math.Max(4, survol.X - bulle.DesiredSize.Width / 2)); Canvas.SetTop(bulle, bas - S * survol.Z - 40); }
        }
        // Verre cuit une seule fois a la largeur de repos, puis etire au milieu pendant l'agrandissement.
        void Fond(double x, double y, double l)
        {
            double repos = Math.Round(tout.Count * S * Pas + 2 * Marge + Coupure); string cle = Dessin.CheminFond + "|" + repos + "|" + HautDock + Habits.Nuit + photo + EnVerre; const int M = Verre.Marge; int cap = (int)Rayon + 14 + M;
            if (cle != plaqueDe) { plaqueDe = cle; int gx = (int)((Width - repos) / 2), gy = (int)(SystemParameters.PrimaryScreenHeight - BasDock - HautDock); plaque = !EnVerre ? Plein(repos, Math.Round(HautDock), Rayon) : photo != 0 ? Verre.Cuire(Photo(gx - 20, gy - 20, (int)repos + 40, (int)HautDock + 27), gx, gy, repos, HautDock, Rayon, Habits.Nuit ? .40 : .16, .34) : Verre.Cuire(Verre.Papier(gx - 20, gy - 20, (int)repos + 40, (int)HautDock + 40, 8), gx, gy, repos, HautDock, Rayon, Habits.Nuit ? .46 : .10, .30); int lp = plaque.PixelWidth, hp = plaque.PixelHeight; fg.Source = new CroppedBitmap(plaque, new Int32Rect(0, 0, cap, hp)); fm.Source = new CroppedBitmap(plaque, new Int32Rect(cap, 0, lp - 2 * cap, hp)); fd.Source = new CroppedBitmap(plaque, new Int32Rect(lp - cap, 0, cap, hp)); fg.Width = fd.Width = cap; fg.Height = fm.Height = fd.Height = hp; }
            var encre = EnVerre || Habits.Nuit ? clair : fonce; if (trait.Fill != encre) trait.Fill = encre; foreach (var e in tout) if (e.Point.Fill != encre) e.Point.Fill = encre;
            if (vif != null) { Direct.Tailler(vif, x - vifX, l); return; }
            double j = .3; if (!EnVerre) { double d = Math.Round(x + l); x = Math.Round(x); l = d - x; y = Math.Round(y); j = 0; } // plaque pleine : au pixel pres, sinon les raccords se voient
            Canvas.SetLeft(fg, x - M); Canvas.SetLeft(fd, x + l + M - cap); Canvas.SetLeft(fm, x - M + cap - j); fm.Width = Math.Max(1, l + 2 * M - 2 * cap + 2 * j); foreach (var i in new[] { fg, fm, fd }) Canvas.SetTop(i, y - M);
        }

        // Le Dock sans Liquid Glass : une plaque pleine, comme « Reduire la transparence » sur un Mac. Reglage « dockverre ».
        static readonly Brush clair = Dessin.B("#B0FFFFFF"), fonce = Dessin.B("#80000000");
        public static bool EnVerre { get { return Reglages.Lire("dockverre", true); } }
        public static void Vitre(bool oui) { Reglages.Ecrire("dockverre", oui); if (Moi != null) Moi.Rafraichir(); }
        static BitmapSource Plein(double l, double h, double r)
        {
            const int M = Verre.Marge; bool nuit = Habits.Nuit; var v = new DrawingVisual();
            using (var d = v.RenderOpen())
            {
                var o = Dessin.B(nuit ? "#06000000" : "#04000000"); for (int i = 12; i > 0; i--) d.DrawRoundedRectangle(o, null, new Rect(M - i, M - i + 3, l + 2 * i, h + 2 * i), r + i, r + i);
                d.DrawRoundedRectangle(Dessin.B(nuit ? "#2B2B2E" : "#EFEFF2"), null, new Rect(M, M, l, h), r, r); d.DrawRoundedRectangle(null, new Pen(Dessin.B(nuit ? "#38FFFFFF" : "#26000000"), 1), new Rect(M + .5, M + .5, l - 1, h - 1), r - .5, r - .5);
            }
            var b = new RenderTargetBitmap((int)l + 2 * M, (int)h + 2 * M, 96, 96, PixelFormats.Pbgra32); b.Render(v); b.Freeze(); return b;
        }

        // Sans verre en direct : une photo de ce qu'il recouvre, prise sans lui.
        Zone Photo(int x, int y, int l, int h) { if (montre) Verre.Effacer(this); try { var z = Verre.Ecran(x, y, l, h, 11); z.Vive = false; return z; } finally { if (montre) Verre.Rendre(this); } }
        static void Dans(int ms, Action a) { var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) }; t.Tick += delegate { t.Stop(); a(); }; t.Start(); }
        // Quand il remonte par-dessus une fenetre, le Dock est taille dans cette fenetre, et la suit. Pose sur le bureau, il garde son verre fixe, qui ne coute rien.
        void Vitrer(bool oui)
        {
            if (oui && !EnVerre) return;
            if (!oui && photo != 0) { photo = 0; if (vif == null) { Peindre(); return; } } if (oui == (vif != null) || (oui && (!couvert || !IsLoaded))) return; if (oui && !Direct.Possible) { if (photo == 0) { photo = ++serie; Peindre(); } return; } if (oui)
            {
                try
                {
                    double g = Math.Max(0, base0 - 130), l = Math.Min(Width, Width - base0 + 130) - g, yb = Height - BasDock - HautDock; const int m = Verre.Marge; var z = Verre.Ecran((int)g, (int)(Top + yb) - 8, (int)l, (int)HautDock + 15, 11); vifX = Math.Floor(g) + 8; var i = Verre.Plaque(Verre.Cuire(z, vifX, Top + yb, l - 16, HautDock, Rayon, Habits.Nuit ? .40 : .16, .34)); i.Margin = new Thickness(0); Canvas.SetLeft(i, vifX - m); Canvas.SetTop(i, yb - m); scene.Children.Insert(1, i); vif = i; Direct.Glisser(i, glisse.Y);
                }
                catch (Exception e) { Journal.Noter("dock", e); return; }
            }
            else { scene.Children.Remove(vif); vif = null; }
            fg.Visibility = fm.Visibility = fd.Visibility = oui ? Visibility.Hidden : Visibility.Visible; Peindre();
        }

        // --- animation : la boucle ne tourne que pendant un mouvement ---
        double derniere = double.NaN; void Animer() { if (rendu || ferme) return; rendu = true; CompositionTarget.Rendering += Image; }
        void Image(object o, EventArgs a)
        {
            double cible = double.IsNaN(souris) ? 0 : 1; bool actif = false; if (!double.IsNaN(souris)) { if (double.IsNaN(derniere) || taux < .02) derniere = souris; else derniere += (souris - derniere) * .55; if (Math.Abs(derniere - souris) > .3) actif = true; else derniere = souris; }
            taux += (cible - taux) * .24; if (Math.Abs(cible - taux) < .004) taux = cible; else actif = true; foreach (var e in tout) if (e.Apparition < 1) { e.Apparition = Math.Min(1, e.Apparition + .09); actif = true; }
            Peindre(); if (!actif) { rendu = false; CompositionTarget.Rendering -= Image; if (taux == 0) derniere = double.NaN; }
        }

        // --- souris ---
        Element Sous(Point p) { if (p.Y < Height - BasDock - HautDock - S * .7) return null; foreach (var e in tout) if (Math.Abs(p.X - e.X) < S * Pas * e.Z / 2) return p.Y > Height - BasDock - 13 - S * e.Z - 4 ? e : null; return null; }
        void Bouger(Point p)
        {
            if (!montre && tire == null && !(Barre.Cachee && !Barre.Immerge)) Sortir(true); dessus = true; souris = p.X; if (tire != null) { if (!bouge && (p - depart).Length > 7) { bouge = true; Survoler(null); Panel.SetZIndex(tire.Vue, 5); } if (bouge) Tirer(p); return; } Survoler(Sous(p)); Animer();
        }
        void Survoler(Element e)
        {
            if (e == survol) return; survol = e; if (e == null) { bulle.Visibility = Visibility.Hidden; return; } mot.Text = e.Nom; bulle.Visibility = Visibility.Visible; bulle.Measure(new Size(400, 60)); Peindre();
        }
        void Appuyer(object o, MouseButtonEventArgs e) { tire = Sous(e.GetPosition(racine)); if (tire == null) return; depart = e.GetPosition(racine); bouge = false; tire.Vue.Opacity = .62; CaptureMouse(); }
        void Tirer(Point p)
        {
            souris = double.NaN; bool fixeAuBout = tire.Cle == "telechargements" || tire.Cle == "corbeille" || tire.Mini != IntPtr.Zero; Canvas.SetLeft(tire.Vue, p.X - S / 2); Canvas.SetTop(tire.Vue, Math.Min(Height - BasDock - 13 - S, p.Y - S / 2)); if (fixeAuBout) return; bool dehors = p.Y < Height - 150 && !tire.Fixe; tire.Vue.Opacity = dehors ? .35 : 1;
            int i = tout.IndexOf(tire), n = i; for (int k = 0; k < Droite; k++) if (Math.Abs(tout[k].X - p.X) < S * Pas / 2) n = k; if (n != i) { tout.RemoveAt(i); tout.Insert(n, tire); Peindre(); } Animer();
        }
        void Relacher(object o, MouseButtonEventArgs e)
        {
            var t = tire; if (t == null) return; tire = null; ReleaseMouseCapture(); t.Vue.Opacity = 1; Panel.SetZIndex(t.Vue, 0); var p = e.GetPosition(racine);
            if (bouge) { bouge = false; if (p.Y < Height - 150 && !t.Fixe && t.Garde) Retirer(t); else { if (!t.Garde && (t.Appli != null || t.Cle == "reglages") && tout.IndexOf(t) < Droite - 1) t.Garde = true; Sauver(); } Disposer(); if (!IsMouseOver) { souris = double.NaN; dessus = false; } return; }
            if (Sous(p) == t) Activer(t);
        }
        void Retirer(Element t) { t.Garde = false; Sauver(); Fenetrer(); }

        // --- fenetres reduites : une miniature avec l'icone de l'application, entre le trait et Telechargements ---
        int Droite { get { int i = tout.FindIndex(e => e.Mini != IntPtr.Zero || e.Cle == "telechargements"); return i < 0 ? tout.Count : i; } }
        public Point Accueillir(IntPtr h, BitmapSource photo, string titre)
        {
            var app = tout.FirstOrDefault(x => x.Fenetres.Contains(h)); if (!tout.Any(x => x.Mini == h)) { var e = new Element { Cle = "mini:" + h, Mini = h, Nom = titre, Depuis = DateTime.Now, Apparition = 0, Vue = new Image { Source = Miniature(photo, app == null ? null : app.Vue.Source) }, Clic = delegate { Genie.Rendre(h); } }; tout.Insert(tout.FindIndex(x => x.Cle == "telechargements"), e); Monter(e); Disposer(); } Montrer(); Indiquer(Fenetres()); return Place(h);
        }
        public void Congedier(IntPtr h) { var e = tout.FirstOrDefault(x => x.Mini == h); if (e == null) return; tout.Remove(e); Demonter(e); if (survol == e) Survoler(null); Disposer(); Montrer(); }
        public void Montrer() { Sortir(true); }
        // Pour ceux qui gardent le module « genie » de Windhawk : son auteur a prevu que le Dock lui dise ou se trouve chaque icone.
        readonly Dictionary<IntPtr, int> indiques = new Dictionary<IntPtr, int>();
        void Indiquer(List<IntPtr> l)
        {
            if (hwnd == IntPtr.Zero) return; if (indiques.Count == 0) W32.SetProp(hwnd, "WinMac.Dock.GenieEdge.v2", new IntPtr(1)); int m = Ici(Milieu(tout.Count / 2)); W32.SetProp(hwnd, "WinMac.Dock.GenieCenter.v2", new IntPtr(m)); W32.SetProp(hwnd, "WinMac.Dock.GenieIconPixels.v2", new IntPtr((int)S));
            foreach (var h in l) { int i = tout.FindIndex(x => x.Mini == h); if (i < 0) i = tout.FindIndex(x => x.Fenetres.Contains(h)); if (i < 0) continue; int p = Ici(Milieu(i)), a; if (indiques.TryGetValue(h, out a) && a == p) continue; indiques[h] = p; W32.SetProp(hwnd, "WinMac.Dock.GenieItem." + ((uint)h.ToInt64()).ToString("X"), new IntPtr(p)); }
            foreach (var h in indiques.Keys.Where(k => !l.Contains(k)).ToList()) { indiques.Remove(h); W32.RemoveProp(hwnd, "WinMac.Dock.GenieItem." + ((uint)h.ToInt64()).ToString("X")); }
        }
        static int Ici(Point p) { return ((int)p.Y << 16) | ((int)p.X & 0xFFFF); }
        Point Milieu(int i) { double pas = S * Pas, g = (Width - tout.Count * pas - 2 * Marge - Coupure) / 2; return new Point(g + Marge + (i >= Droite ? Coupure : 0) + (i + .5) * pas, Top + Height - BasDock - 13 - S * .5); }
        // Milieu de la miniature une fois le Dock au repos.
        public Point Place(IntPtr h)
        {
            int i = tout.FindIndex(x => x.Mini == h); if (i < 0) i = tout.Count - 2; var p = Milieu(i); p.Y -= S * .3; return p;
        }
        static BitmapSource Miniature(BitmapSource p, ImageSource icone)
        {
            var v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality); double z = Math.Min(118.0 / p.PixelWidth, 104.0 / p.PixelHeight), l = p.PixelWidth * z, ht = p.PixelHeight * z; var r = new Rect((128 - l) / 2, 116 - ht, l, ht);
            using (var d = v.RenderOpen()) { d.PushClip(new RectangleGeometry(r, 6, 6)); d.DrawImage(p, r); d.Pop(); d.DrawRoundedRectangle(null, new Pen(Dessin.B("#55FFFFFF"), 1.4), r, 6, 6); if (icone != null) d.DrawImage(icone, new Rect(74, 74, 54, 54)); } var b = new RenderTargetBitmap(128, 128, 96, 96, PixelFormats.Pbgra32); b.Render(v); b.Freeze(); return b;
        }

        void Activer(Element e)
        {
            if (e.Mini != IntPtr.Zero) { e.Clic(); return; }
            if (e.Fenetres.Count > 0) { var av = W32.GetForegroundWindow(); int i = e.Fenetres.IndexOf(av); if (i >= 0 && e.Fenetres.Count == 1) { Genie.Reduire(av); return; } Montrer(e.Fenetres[i < 0 ? 0 : (e.Fenetres.Count - 1)]); return; }
            if (e.Clic != null) { e.Clic(); if (e.Cle == "explorateur") Bondir(e); return; } Bondir(e); try { if (e.Appli != null) Applis.Lancer(e.Appli); else if (e.Exe != null) Barre.Ouvrir(e.Exe); } catch (Exception er) { Journal.Noter("lancer", er); }
        }
        public static void Montrer(IntPtr h) { if (W32.IsIconic(h) && Genie.Contient(h)) { Genie.Rendre(h); return; } if (W32.IsIconic(h)) W32.ShowWindow(h, 9); W32.SetForegroundWindow(h); }
        void Bondir(Element e)
        {
            if (!Reglages.Lire("dockrebond")) return;
            e.Lance = DateTime.Now.AddSeconds(8); var monte = new DoubleAnimation(0, -S * .5, TimeSpan.FromMilliseconds(330)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }, AutoReverse = true };
            monte.Completed += delegate { e.Saut.BeginAnimation(TranslateTransform.YProperty, null); if (!ferme && e.Lance > DateTime.Now) Bondir2(e, monte); }; e.Saut.BeginAnimation(TranslateTransform.YProperty, monte);
        }
        void Bondir2(Element e, DoubleAnimation m) { var fin = e.Lance; e.Saut.BeginAnimation(TranslateTransform.YProperty, null); Bondir(e); e.Lance = fin; }

        Point Centre(Element e) { return new Point(e.X, Top + Height - BasDock - HautDock); }
        void Menu(Element e)
        {
            var l = new List<Article>(); double x = souris; if (e != null) x = e.X; Survoler(null);
            if (e == null) { l.Add(Article.Choix(Tr._("Toujours afficher le Dock"), fixe, delegate { Fixer(!fixe); })); l.Add(Article.Bascule(Tr._("Agrandissement"), "loupe", null)); l.Add(Article.Choix("Liquid Glass", EnVerre, delegate { Vitre(!EnVerre); })); l.Add(Article.Sous(Tr._("Style des icônes"), Habits.Menu)); l.Add(Article.Sep); l.Add(Article.De(Tr._("Barre des tâches Windows\t⊞ T"), delegate { Taches.Montrer(); })); l.Add(Article.Sep); l.Add(Article.De(Tr._("Réglages du Dock…"), delegate { Preferences.Ouvrir("dock"); })); }
            else if (e.Mini != IntPtr.Zero) { l.Add(Article.De(Tr._("Ouvrir"), e.Clic)); l.Add(Article.De(Tr._("Fermer la fenêtre"), delegate { W32.PostMessage(e.Mini, 0x112, new IntPtr(0xF060), IntPtr.Zero); })); }
            else
            {
                foreach (var f in e.Fenetres.Take(10)) { var h = f; l.Add(Article.Choix(W32.Titre(h), h == W32.GetForegroundWindow(), delegate { Montrer(h); })); } if (l.Count > 0) l.Add(Article.Sep);
                if (e.Cle == "corbeille") { l.Add(Article.De(Tr._("Ouvrir"), e.Clic)); l.Add(Article.De(Tr._("Vider la corbeille…"), delegate { Poubelle.Vider(); corbeille = DateTime.MinValue; })); }
                else if (e.Cle == "telechargements") l.Add(Article.De(Tr._("Ouvrir dans l’Explorateur"), delegate { Barre.Ouvrir(Pile.Dossier); }));
                else
                {
                    if (e.Fenetres.Count > 0 && (e.Appli != null || e.Cle == "explorateur")) l.Add(Article.De(Tr._("Nouvelle fenêtre"), delegate { if (e.Appli != null) Applis.Lancer(e.Appli); else Barre.Ouvrir("explorer.exe"); })); else if (e.Fenetres.Count == 0) l.Add(Article.De(Tr._("Ouvrir"), delegate { Activer(e); }));
                    if (e.Appli != null || e.Cle == "reglages") l.Add(Article.Choix(Tr._("Garder dans le Dock"), e.Garde, delegate { if (e.Garde) Retirer(e); else { e.Garde = true; Sauver(); } }));
                    string lieu = e.Exe ?? (e.Appli != null ? e.Appli.Chemin : null); if (lieu != null && File.Exists(lieu) && e.Cle != "explorateur") l.Add(Article.De(Tr._("Afficher dans l’Explorateur"), delegate { Process.Start("explorer.exe", "/select,\"" + lieu + "\""); }));
                    if (e.Fenetres.Count > 0) { l.Add(Article.Sep); l.Add(Article.De(Tr._("Masquer"), delegate { foreach (var h in e.Fenetres.ToList()) W32.ShowWindow(h, 6); })); l.Add(Article.De(Tr._("Quitter"), delegate { foreach (var h in e.Fenetres.ToList()) W32.PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); })); }
                }
            }
            MenuVerre.Ouvrir(x, Top + Height - BasDock - HautDock - 8, l, true, delegate { sortie = DateTime.Now; });
        }

        // --- presence : le Dock s'efface quand une fenetre occupe sa place, et revient au bord bas de l'ecran ---
        bool couvert, premier; readonly DateTime naissance = DateTime.Now;
        void Couvrir(List<IntPtr> l)
        {
            couvert = false; if (fixe) return; double g = base0, d = base0 + (Width - 2 * base0), h = SystemParameters.PrimaryScreenHeight - BasDock - HautDock + 6;
            foreach (var f in l) { W32.RECT r; if (!W32.IsIconic(f) && W32.GetWindowRect(f, out r) && r.B > h && r.L < d && r.R > g && r.T < SystemParameters.PrimaryScreenHeight) { couvert = true; return; } }
        }
        void Veiller()
        {
            if (ferme) return; Taches.Couvrir(); if (jour != DateTime.Now.Day) { jour = DateTime.Now.Day; var c = tout.FirstOrDefault(x => x.Cle == "calendrier"); if (c != null) c.Vue.Source = Tuile.Calendrier(DateTime.Now); }
            Fenetrer(); if (Barre.Cachee && !Barre.Immerge) { Sortir(false); lisiere.Visibility = Visibility.Hidden; return; } if (lisiere.Visibility != Visibility.Visible) lisiere.Visibility = Visibility.Visible;
            var hl = new WindowInteropHelper(lisiere).Handle; if (hl != IntPtr.Zero) W32.SetWindowPos(hl, new IntPtr(-1), 0, 0, 0, 0, 0x13);
            if (EnVerre && couvert && montre && !Perce && !passe && (DateTime.Now - passeA).TotalSeconds > 2) { passe = true; passeA = DateTime.Now; Dans(170, Recouvrir); }
            if (fixe || !couvert) Sortir(true); else if (montre && !passe && !dessus && tire == null && MenuVerre.Ouvert == null && !Pile.Ouverte && (DateTime.Now - sortie).TotalMilliseconds > 500 && !lisiere.IsMouseOver && !Expose.Ouvert) Sortir(false);
            if ((DateTime.Now - corbeille).TotalSeconds > 15) { corbeille = DateTime.Now; Task.Run(delegate { return W32.CorbeillePleine(); }).ContinueWith(t => Dispatcher.BeginInvoke(new Action(delegate { if (ferme || t.IsFaulted || t.Result == pleine) return; pleine = t.Result; tout.Last().Vue.Source = Tuile.Corbeille(pleine); }))); }
        }
        // Une fenetre vient de s'ouvrir sur lui : son verre prend l'image de cette fenetre, puis il s'en va.
        void Recouvrir()
        {
            passe = false; if (ferme || !couvert || !montre || Perce) return; Verre.Effacer(this); try { Vitrer(true); } finally { Verre.Rendre(this); } sortie = DateTime.Now.AddMilliseconds(-330); Dans(200, Veiller);
        }
        void Sortir(bool oui)
        {
            if (GalerieWidgets.Ouverte) oui = false; if (oui && Accueil.EnCours) return; if (oui) { sortie = DateTime.Now; if (!montre) W32.SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x13); } if (oui == montre) { if (oui && !couvert && Perce) Vitrer(false); return; } if (oui) Vitrer(true); montre = oui; if (!oui) Survoler(null);
            // Il part doucement, file, puis se pose : jamais d'un coup sec. Rappele en route, il repart de la ou il est.
            but = oui ? 0 : HautDock + BasDock + 20; var a = new DoubleAnimationUsingKeyFrames(); a.KeyFrames.Add(new SplineDoubleKeyFrame(but, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(premier ? 760 : oui ? 440 : 560)), oui ? new KeySpline(.22, .8, .24, 1) : new KeySpline(.45, 0, .25, 1))); glisse.BeginAnimation(TranslateTransform.YProperty, a); premier = false; if (!vole) { vole = true; CompositionTarget.Rendering += Voler; }
        }
        void Voler(object o, EventArgs e)
        {
            if (vif != null) Direct.Glisser(vif, glisse.Y); if (!ferme && Math.Abs(glisse.Y - but) > .01) return; vole = false; CompositionTarget.Rendering -= Voler; if (!montre && Perce) Vitrer(false);
        }

        public static void Verifier() { if (Moi != null) Moi.Veiller(); }

        // --- mode « toujours visible » : la place du Dock est reservee, les fenetres s'arretent au-dessus ---
        public static void Fixer(bool oui) { Reglages.Ecrire("dockfixe", oui ? "1" : "0"); if (Moi == null) return; Moi.fixe = oui; Moi.Inscrire(oui); if (oui) Moi.Sortir(true); }
        void Inscrire(bool oui)
        {
            if (oui == inscrit || hwnd == IntPtr.Zero) return; inscrit = oui; var d = new W32.APPBARDATA { hWnd = hwnd, uCallbackMessage = msgBarre, uEdge = 3 }; d.cbSize = Marshal.SizeOf(d); if (!oui) { W32.SHAppBarMessage(1, ref d); return; }
            W32.SHAppBarMessage(0, ref d); var e = WF.Screen.PrimaryScreen.Bounds; d.rc.R = e.Width; d.rc.B = e.Height; d.rc.T = e.Height - Reserve; W32.SHAppBarMessage(2, ref d); d.rc.T = d.rc.B - Reserve; W32.SHAppBarMessage(3, ref d);
        }

        public void OuvrirPile() { Sortir(true); Pile.Basculer(Centre(tout.First(x => x.Cle == "telechargements"))); }
        public void Rafraichir() { plaqueDe = null; if (vif != null || (photo != 0 && !EnVerre)) Vitrer(false); Peindre(); }
        IntPtr Messages(IntPtr h, int m, IntPtr w, IntPtr l, ref bool fait)
        {
            if (ferme) return IntPtr.Zero; if (m == 0x21) { fait = true; return new IntPtr(3); }
            if (m == msgShell) { int c = w.ToInt32() & 0x7FFF; if (c == 1 || c == 2 || c == 4) Dispatcher.BeginInvoke(new Action(Veiller), DispatcherPriority.Background); else if (w.ToInt32() == 0x8006) { var e = tout.FirstOrDefault(x => x.Fenetres.Contains(l)); if (e != null && l != W32.GetForegroundWindow() && e.Lance < DateTime.Now) { Bondir(e); e.Lance = DateTime.Now.AddSeconds(1.6); } } }
            return IntPtr.Zero;
        }

        public static BitmapSource Apercu(double sourisX)
        {
            Applis.Lire(null); var d = new LeDock(); foreach (var e in d.tout) e.Apparition = 1; d.Disposer(); if (sourisX > 0) { d.souris = d.derniere = sourisX; d.taux = 1; d.Peindre(); d.Survoler(d.tout.FirstOrDefault(e => Math.Abs(e.X - sourisX) < d.S * Pas * e.Z / 2)); d.Peindre(); }
            d.Content = null; d.racine.Margin = new Thickness(0, 768 - d.Height, 0, 0); var g = Spotlight.Fenetre(); System.Windows.Documents.TextElement.SetFontFamily(g, Police.Texte); g.Children.Add(d.racine); return Dessin.Rendu(g, 1366, 768);
        }
    }

    // Pile « Telechargements » : les derniers fichiers en grille, avec leur miniature.
    class Pile : Vitre
    {
        public static string Dossier { get { return Pont.DossierWindows; } } static Pile ouverte; static DateTime clos; bool ferme; public static bool Ouverte { get { return ouverte != null; } }
        public static void Basculer(Point p) { if (ouverte != null) { ouverte.Quitter(); return; } if ((DateTime.Now - clos).TotalMilliseconds < 300) return; ouverte = Avance.Prendre(() => new Pile()); ouverte.Garnir(p); Ui.Devant(ouverte); }
        void Quitter() { if (ferme) return; ferme = true; clos = DateTime.Now; if (ouverte == this) ouverte = null; var f = Ui.Anim(1, 0, 110); f.Completed += delegate { Close(); }; ((UIElement)Content).BeginAnimation(OpacityProperty, f); }
        public static Pile Vide() { return new Pile(); } Pile() { Ui.Preparer(this, true); Title = "GlowUp - téléchargements"; FontFamily = Police.Texte; }
        void Garnir(Point p)
        {
            const int M = Verre.Marge; const double C = 92; FileSystemInfo[] f;
            try { f = new DirectoryInfo(Dossier).GetFileSystemInfos().Where(q => (q.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0).OrderByDescending(q => q.LastWriteTime).Take(11).ToArray(); } catch (Exception e) { Journal.Noter("pile", e); f = new FileSystemInfo[0]; }
            int n = f.Length + 1, col = Math.Min(4, n), lig = (n + col - 1) / col; double l = col * C + 24, h = lig * 98 + 24, x = Math.Max(8, Math.Min(SystemParameters.PrimaryScreenWidth - l - 8, p.X - l / 2)), y = p.Y - h - 12; Left = x - M; Top = y - M; Width = l + 2 * M; Height = h + 2 * M;
            var g = new Grid { Width = l, Height = h, Margin = new Thickness(M), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top }; g.Children.Add(Verre.Plaque(Verre.Cuire(Verre.Ecran((int)x, (int)y, (int)l, (int)h, 16), x, y, l, h, 22, .40, .4))); var w = new WrapPanel { Margin = new Thickness(12) }; g.Children.Add(w); Content = g;
            var images = new List<Image>(); foreach (var i in f) { var a = i; var im = new Image { Width = 48, Height = 48, Stretch = Stretch.Uniform }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); w.Children.Add(Case(im, a.Name, delegate { Barre.Ouvrir(a.FullName); })); images.Add(im); }
            // Une miniature apres l'autre : toutes a la fois, elles retenaient l'ouverture.
            Task.Run(delegate { for (int k = 0; k < f.Length && !ferme; k++) { ImageSource m; try { m = Applis.Miniature(f[k].FullName, 96); } catch (Exception e) { Journal.Noter("pile", e.Message); continue; } var im = images[k]; Dispatcher.BeginInvoke(new Action(delegate { im.Source = m; })); } });
            w.Children.Add(Case(new Border { Width = 48, Height = 48, CornerRadius = new CornerRadius(24), Background = Dessin.B("#30FFFFFF"), Child = new Sym("envoyer", 24, Brushes.White) }, f.Length == 0 ? Tr._("Dossier vide") : Tr._("Tout afficher"), delegate { Barre.Ouvrir(Dossier); }));
            Closing += delegate { ferme = true; clos = DateTime.Now; }; Deactivated += delegate { Quitter(); }; Closed += delegate { if (ouverte == this) ouverte = null; }; KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Escape) Quitter(); };
            var z = new ScaleTransform(.8, .8, p.X - x, h); g.RenderTransform = z; var an = Ui.Anim(.8, 1, 240); an.EasingFunction = new BackEase { Amplitude = .25, EasingMode = EasingMode.EaseOut }; z.BeginAnimation(ScaleTransform.ScaleXProperty, an); z.BeginAnimation(ScaleTransform.ScaleYProperty, an); g.BeginAnimation(OpacityProperty, Ui.Anim(0, 1, 140));
        }
        Border Case(FrameworkElement i, string t, Action a)
        {
            var s = new StackPanel(); s.Children.Add(i); s.Children.Add(new TextBlock { Text = t, FontSize = 11.5, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, MaxHeight = 30, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(2, 5, 2, 0) });
            var b = new Border { Child = s, Width = 92, Height = 98, Padding = new Thickness(4, 7, 4, 0), CornerRadius = new CornerRadius(12), Background = Brushes.Transparent, ToolTip = t }; b.MouseEnter += delegate { b.Background = Dessin.B("#26FFFFFF"); }; b.MouseLeave += delegate { b.Background = Brushes.Transparent; }; b.MouseLeftButtonUp += delegate { Quitter(); a(); }; return b;
        }
    }
}
