// GlowUp, modules : applis, Spotlight, Launchpad, centre de controle, reglages, curseur. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Data.OleDb;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

namespace GlowUp
{
    static class Reglages
    {
        static readonly string F = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "reglages.txt"), Double = F + ".avant"; static List<string> l; static readonly Dictionary<string, string> cles = new Dictionary<string, string>(StringComparer.Ordinal);
        // Gardes en memoire : le Dock les consulte a chaque image. GlowUp est seul a ecrire ce fichier.
        static List<string> Lignes { get { lock (F) { if (l == null) { if (rate != 0 && unchecked(Environment.TickCount - rate) < 1500) return new List<string>(); var n = Charger(); if (n == null) { rate = Environment.TickCount | 1; return new List<string>(); } Prendre(n); } return l; } } } static int rate, ecrit; static Timer bientot;
        static void Prendre(List<string> n) { l = n; cles.Clear(); foreach (var x in n) { int i = x.IndexOf('='); if (i > 0 && !cles.ContainsKey(x.Substring(0, i))) cles[x.Substring(0, i)] = x.Substring(i + 1); } }
        // Un antivirus peut tenir le fichier un instant : on insiste. Abime par une coupure de courant, il laisse la place a la copie d'avant. Null : illisible, et alors on n'ecrit surtout pas par-dessus.
        static List<string> Charger()
        {
            for (int i = 0; ; i++) try { var n = File.Exists(F) ? File.ReadAllLines(F).ToList() : null; if (Sain(n) || !File.Exists(Double)) return n != null && n.Any(x => x.IndexOf('\0') >= 0) ? new List<string>() : n ?? new List<string>(); var d = File.ReadAllLines(Double).ToList(); return Sain(d) ? d : new List<string>(); }
                catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; if (i == 8) return null; Thread.Sleep(30); }
        }
        static bool Sain(List<string> n) { return n != null && n.Any(x => x.IndexOf('=') > 0) && !n.Any(x => x.IndexOf('\0') >= 0); }
        // Ecrit a cote, puis echange d'un coup : une coupure au mauvais moment ne laisse jamais un fichier a moitie ecrit.
        static void Garder()
        {
            if (bientot != null) return; if (ecrit == 0 || unchecked(Environment.TickCount - ecrit) >= 400) { Poser(); return; } // un curseur qu'on fait glisser : une ecriture de temps en temps, pas cent
            bientot = new Timer(delegate { Finir(); }, null, 400, Timeout.Infinite); if (!veille) { veille = true; AppDomain.CurrentDomain.ProcessExit += delegate { Finir(); }; }
        }
        static bool veille; public static void Finir() { lock (F) { if (bientot == null) return; bientot.Dispose(); bientot = null; Poser(); } }
        static void Poser()
        {
            ecrit = Environment.TickCount | 1; string neuf = F + ".neuf"; for (int i = 0; ; i++) try { File.WriteAllLines(neuf, l); if (File.Exists(F)) File.Replace(neuf, F, Double, true); else File.Move(neuf, F); return; }
                catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; if (i < 4) { Thread.Sleep(20); continue; } try { File.WriteAllLines(F, l); } catch (Exception x) { Journal.Noter("reglages", x.Message); } return; }
        }
        public static bool Lire(string k) { return Texte(k, "1") != "0"; }
        public static bool Lire(string k, bool defaut) { return Texte(k, defaut ? "1" : "0") != "0"; }
        public static void Ecrire(string k, bool v) { Ecrire(k, v ? "1" : "0"); }
        public static string Texte(string k, string defaut) { string v; lock (F) { if (l == null) { var n = Lignes; } return cles.TryGetValue(k, out v) ? v : defaut; } }
        public static void Provisoire(string k, string v) { lock (F) { var n = Sans(k); n.Add(k + "=" + v); Prendre(n); } } static List<string> Sans(string k) { string d = k + "="; return Lignes.Where(x => !x.StartsWith(d, StringComparison.Ordinal)).ToList(); } // sans toucher au fichier (apercus)
        public static void Ecrire(string k, string v) { lock (F) { var n = Sans(k); if (l == null) { Journal.Noter("reglages", "illisibles"); return; } n.Add(k + "=" + v); Prendre(n); if (!essai) Garder(); } } static readonly bool essai = Environment.GetEnvironmentVariable("GLOWUP_MUET") != null; // un essai ne touche pas aux vrais reglages
    }

    // Toutes les fenetres de GlowUp. Des qu'un outil de Windows ecoute, WPF decrit chaque bouton pour les lecteurs d'ecran et retient l'ouverture d'un panneau : on ne le fait que si un lecteur d'ecran sert vraiment.
    class Vitre : Window
    {
        class Description : WindowAutomationPeer { public Description(Window w) : base(w) { } protected override List<AutomationPeer> GetChildrenCore() { return W32.LecteurEcran ? base.GetChildrenCore() : null; } }
        protected override AutomationPeer OnCreateAutomationPeer() { return new Description(this); }
    }

    static class Ui
    {
        public static readonly FontFamily Texte = Police.Texte;
        public static readonly FontFamily Icones = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");

        // Les bulles d'aide : petites, sombres et arrondies, a la place du rectangle blanc de Windows.
        public static void Bulles(Application a)
        {
            var b = new FrameworkElementFactory(typeof(Border)); b.SetValue(Border.CornerRadiusProperty, new CornerRadius(6)); b.SetValue(Border.BackgroundProperty, Dessin.B("#F22E2E36")); b.SetValue(Border.BorderBrushProperty, Dessin.B("#38FFFFFF")); b.SetValue(Border.BorderThicknessProperty, new Thickness(1)); b.SetValue(Border.PaddingProperty, new Thickness(8, 3, 8, 4)); b.SetValue(FrameworkElement.MaxWidthProperty, 280.0); b.AppendChild(new FrameworkElementFactory(typeof(ContentPresenter)));
            var s = new Style(typeof(ToolTip)); s.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(ToolTip)) { VisualTree = b })); s.Setters.Add(new Setter(Control.ForegroundProperty, Brushes.White)); s.Setters.Add(new Setter(Control.FontFamilyProperty, Texte)); s.Setters.Add(new Setter(Control.FontSizeProperty, 11.5)); s.Setters.Add(new Setter(ToolTip.HasDropShadowProperty, false)); s.Setters.Add(new Setter(TextOptions.TextFormattingModeProperty, TextFormattingMode.Display)); a.Resources[typeof(ToolTip)] = s;
        }
        public static void Preparer(Window w, bool transparente)
        {
            w.WindowStyle = WindowStyle.None; w.ResizeMode = ResizeMode.NoResize; w.ShowInTaskbar = false; w.Topmost = true;
            w.AllowsTransparency = transparente; w.Background = transparente ? Brushes.Transparent : Dessin.B("#101226");
            w.FontFamily = Texte; w.Foreground = Brushes.White; w.FontSize = 13;
            w.SourceInitialized += delegate { var h = new WindowInteropHelper(w).Handle; W32.SetWindowLong(h, -20, W32.GetWindowLong(h, -20) | 0x80); };
        }

        public static void Devant(Window w)
        {
            w.Show(); var h = new WindowInteropHelper(w).Handle;
            if (W32.GetForegroundWindow() != h)
            {
                // Touche non attribuee : donne a GlowUp le droit de passer au premier plan.
                W32.keybd_event(0xE8, 0, 0, UIntPtr.Zero); W32.keybd_event(0xE8, 0, 2, UIntPtr.Zero); W32.SetForegroundWindow(h);
            }
            w.Activate();
        }

        public static TextBlock Glyphe(string g, double t) { return new TextBlock { Text = g, FontFamily = Icones, FontSize = t, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center }; }

        public static Grid Panneau(UIElement contenu, double rayon)
        {
            var g = new Grid { Margin = new Thickness(24) };
            g.Children.Add(new Border { CornerRadius = new CornerRadius(rayon), Background = Dessin.B("#F51F1F2C"), Effect = new DropShadowEffect { BlurRadius = 26, ShadowDepth = 5, Direction = 270, Opacity = .5 } });
            g.Children.Add(new Border { CornerRadius = new CornerRadius(rayon), BorderBrush = Dessin.B("#3CFFFFFF"), BorderThickness = new Thickness(1), Child = contenu });
            return g;
        }

        public static TextBox Champ(double taille)
        {
            return new TextBox { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Brushes.White, CaretBrush = Brushes.White, FontSize = taille, FontFamily = Texte, SelectionBrush = Dessin.B("#2F7CF6"), VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(0) };
        }

        // Un element grossit un peu quand la souris passe sur « zone », et s'enfonce quand on appuie.
        public static void Grossir(UIElement zone, FrameworkElement e, double v)
        {
            var z = new ScaleTransform(1, 1); e.RenderTransform = z; e.RenderTransformOrigin = new Point(.5, .5); Action<double, IEasingFunction, int> vers = (c, f, ms) => { var a = new DoubleAnimation(c, TimeSpan.FromMilliseconds(ms)) { EasingFunction = f }; z.BeginAnimation(ScaleTransform.ScaleXProperty, a); z.BeginAnimation(ScaleTransform.ScaleYProperty, a); };
            var ressort = new BackEase { Amplitude = .8, EasingMode = EasingMode.EaseOut }; var doux = new CubicEase { EasingMode = EasingMode.EaseOut }; zone.MouseEnter += delegate { vers(v, ressort, 240); }; zone.MouseLeave += delegate { vers(1, doux, 180); }; zone.PreviewMouseLeftButtonDown += delegate { vers(2 - v - .02, doux, 80); }; zone.PreviewMouseLeftButtonUp += delegate { vers(v, ressort, 260); };
        }
        // Un bouton s'eclaire et grossit au passage de la souris.
        public static void Reagir(Border b, double v)
        {
            Brush avant = null; b.MouseEnter += delegate { var s = b.Background as SolidColorBrush; avant = b.Background; if (s != null || avant == null) { var c = s == null || s.Color.A == 0 ? Color.FromArgb(0, 255, 255, 255) : s.Color; b.Background = new SolidColorBrush(Color.FromArgb((byte)Math.Min(255, c.A + 30), c.R, c.G, c.B)); } }; b.MouseLeave += delegate { b.Background = avant; }; Grossir(b, b, v);
        }

        public static DoubleAnimation Anim(double a, double b, int ms) { return new DoubleAnimation(a, b, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }; }
    }

    // ---------- Catalogue des applis ----------
    class Appli { public bool Double; /* meme nom et meme programme qu'une autre : montree une seule fois */ public string Nom, Cle, Id, Chemin; public volatile ImageSource Icone; public int Habit; }

    static class Applis
    {
        [StructLayout(LayoutKind.Sequential)] struct TAILLE { public int X, Y; }
        [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IFabrique { [PreserveSig] int GetImage(TAILLE t, int drapeaux, out IntPtr h); }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHCreateItemFromParsingName(string p, IntPtr b, ref Guid i, [MarshalAs(UnmanagedType.Interface)] out IFabrique o);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);

        static readonly Regex exclus = new Regex(@"^aide\b|desinstall|uninstall|readme|lisez|release notes|website|site web|manuel|documentation|licen[sc]e|changelog|\bhelp\b|\bfaq", RegexOptions.Compiled);
        public static volatile List<Appli> Liste = new List<Appli>();
        public static Action Changement;
        static DateTime lu = DateTime.MinValue; static int enCours;

        public static string Sain(string s) { return s.Any(char.IsSurrogate) ? Regex.Replace(s, @"[\uD800-\uDBFF](?![\uDC00-\uDFFF])|(?<![\uD800-\uDBFF])[\uDC00-\uDFFF]", " ") : s; } // une moitie d'emoji ferait echouer la suite
        public static string Norm(string s)
        {
            var b = new StringBuilder();
            foreach (char c in Sain(s).Normalize(NormalizationForm.FormD)) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) b.Append(char.ToLowerInvariant(c));
            return b.ToString().Trim();
        }

        public static void Rafraichir(Dispatcher d)
        {
            if ((DateTime.Now - lu).TotalMinutes < 10 || Interlocked.Exchange(ref enCours, 1) == 1) return;
            var t = new Thread(delegate()
            {
                try { Lire(d); } catch (Exception e) { Debug.WriteLine(e); } finally { enCours = 0; }
            }) { IsBackground = true, Priority = ThreadPriority.BelowNormal };
            t.SetApartmentState(ApartmentState.STA); t.Start();
        }

        public static void Lire(Dispatcher d)
        {
            var avant = new Dictionary<string, Appli>(); foreach (var a in Liste) avant[a.Id] = a;
            var l = new List<Appli>(); dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
            foreach (dynamic i in sh.NameSpace("shell:AppsFolder").Items())
            {
                string n = i.Name, id = i.Path, k = Norm(n); Appli a;
                if (exclus.IsMatch(k) || id.StartsWith("http", StringComparison.OrdinalIgnoreCase)) continue;
                if (!avant.TryGetValue(id, out a)) { a = new Appli { Nom = n, Cle = k, Id = id }; try { a.Chemin = i.ExtendedProperty("System.Link.TargetParsingPath") as string; } catch (Exception e) { Debug.WriteLine(e); } } l.Add(a);
            }
            l.Sort((x, y) => string.Compare(x.Nom, y.Nom, StringComparison.CurrentCultureIgnoreCase));
            Jumelles(l); Liste = l; Prevenir(d); Garnir(l, d); lu = DateTime.Now; Retenir(l); var ancien = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icones", "tuiles"); try { if (Directory.Exists(ancien)) Directory.Delete(ancien, true); } catch (IOException e) { Debug.WriteLine(e); } // cache des versions d'avant
        }
        // Un programme qui s'est mis a jour laisse parfois deux raccourcis identiques. Les lanceurs de sites (chrome_proxy) partagent leur programme sans etre les memes.
        static void Jumelles(List<Appli> l) { var vus = new HashSet<string>(StringComparer.OrdinalIgnoreCase); foreach (var a in l) a.Double = !string.IsNullOrEmpty(a.Chemin) && !a.Chemin.EndsWith("_proxy.exe", StringComparison.OrdinalIgnoreCase) && !vus.Add(a.Nom + "|" + a.Chemin); }
        static void Garnir(List<Appli> l, Dispatcher d)
        {
            int c = 0; foreach (var a in l) if (a.Icone == null || a.Habit != Habits.Version) { a.Habit = Habits.Version; a.Icone = IconeCache(a.Id, true) ?? a.Icone; if (++c % 28 == 0) Prevenir(d); } Prevenir(d);
        }
        // La liste est gardee d'une fois sur l'autre : Launchpad et la recherche sont prets tout de suite, et la lecture complete (trois secondes de travail) attend que Windows ait fini de demarrer.
        static string Memoire { get { return System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icones", "liste.txt"); } }
        static void Retenir(List<Appli> l)
        {
            try { Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Memoire)); File.WriteAllLines(Memoire, l.Where(a => (a.Id + a.Nom).IndexOf('\t') < 0).Select(a => a.Id + "\t" + a.Nom + "\t" + a.Chemin)); } catch (IOException e) { Debug.WriteLine(e); } catch (UnauthorizedAccessException e) { Debug.WriteLine(e); }
        }
        public static void Rappeler() { if (File.Exists(Memoire)) Liste = File.ReadAllLines(Memoire).Select(x => x.Split('\t')).Where(x => x.Length == 3 && x[0].Length > 0 && x[1].Length > 0).Select(x => new Appli { Id = x[0], Nom = x[1], Cle = Norm(x[1]) }).ToList(); } // essais : les noms seulement
        public static bool Commencer(Dispatcher d)
        {
            List<Appli> l; try { if (!File.Exists(Memoire)) return false; l = File.ReadAllLines(Memoire).Select(x => x.Split('\t')).Where(x => x.Length == 3 && x[0].Length > 0 && x[1].Length > 0).Select(x => new Appli { Id = x[0], Nom = x[1], Cle = Norm(x[1]), Chemin = x[2].Length > 0 ? x[2] : null }).ToList(); } catch (IOException) { return false; }
            if (l.Count == 0 || Interlocked.Exchange(ref enCours, 1) == 1) return false; Jumelles(l); Liste = l; var t = new Thread(delegate() { try { Garnir(l, d); } catch (Exception e) { Debug.WriteLine(e); } finally { enCours = 0; } }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; t.SetApartmentState(ApartmentState.STA); t.Start(); return true;
        }
        static void Prevenir(Dispatcher d) { if (d != null) d.BeginInvoke(new Action(delegate { if (Changement != null) Changement(); })); }

        // Miniature du fichier s'il en a une, sinon son icone.
        public static ImageSource Miniature(string chemin, int t) { return Icone(chemin, t, 0); }
        public static ImageSource Icone(string chemin, int t) { return Icone(chemin, t, 4); }
        static ImageSource Icone(string chemin, int t, int drapeaux)
        {
            IFabrique f; var g = new Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"); IntPtr h;
            if (SHCreateItemFromParsingName(chemin, IntPtr.Zero, ref g, out f) != 0) return null;
            try
            {
                if (f.GetImage(new TAILLE { X = t, Y = t }, drapeaux, out h) != 0) return null;
                try
                {
                    var s = Imaging.CreateBitmapSourceFromHBitmap(h, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    int w = s.PixelWidth, ht = s.PixelHeight; var px = new byte[w * ht * 4];
                    if (s.Format.BitsPerPixel != 32) { s.Freeze(); return s; }
                    s.CopyPixels(px, w * 4, 0); bool alpha = false, direct = false;
                    for (int i = 3; i < px.Length && !alpha; i += 4) alpha = px[i] != 0;
                    // Une couleur plus forte que son opacite prouve que l'image n'est pas « premultipliee ».
                    for (int i = 3; i < px.Length && !direct; i += 4) direct = px[i - 1] > px[i] || px[i - 2] > px[i] || px[i - 3] > px[i];
                    var r = BitmapSource.Create(w, ht, 96, 96, !alpha ? PixelFormats.Bgr32 : direct ? PixelFormats.Bgra32 : PixelFormats.Pbgra32, null, px, w * 4); r.Freeze(); return r;
                }
                finally { DeleteObject(h); }
            }
            finally { Marshal.ReleaseComObject(f); }
        }

        // Changement d'habit : celles qui sont deja pretes d'abord, d'un seul coup ; les autres sont fabriquees ensuite.
        public static void Vetir()
        {
            if (LeDock.Moi != null) LeDock.Moi.Vetir(); var d = Application.Current == null ? null : Application.Current.Dispatcher; int v = Habits.Version; var t = new Thread(delegate()
            {
                try
                {
                    var l = Liste; var pretes = new List<KeyValuePair<Appli, ImageSource>>(); foreach (var a in l) { if (v != Habits.Version) return; var i = IconeCache(a.Id, false); if (i != null) pretes.Add(new KeyValuePair<Appli, ImageSource>(a, i)); }
                    foreach (var p in pretes) { p.Key.Icone = p.Value; p.Key.Habit = v; } Prevenir(d); int c = 0; foreach (var a in l.Where(x => x.Habit != v).ToList()) { if (v != Habits.Version) return; a.Habit = v; a.Icone = IconeCache(a.Id, true) ?? a.Icone; if (++c % 12 == 0) Prevenir(d); } if (c > 0) Prevenir(d);
                }
                catch (Exception e) { Journal.Noter("habits", e); }
            }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; t.SetApartmentState(ApartmentState.STA); t.Start();
        }

        // Icones gardees dans « icones\clair » et « icones\sombre » (30 jours) : la lecture lente n'a lieu qu'une fois, pas a chaque demarrage.
        static string Gardee(string id) { using (var h = System.Security.Cryptography.SHA1.Create()) return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(id))).Replace("-", "") + ".png"; }
        static BitmapSource Ouvrir(string f) { BitmapSource b; using (var s = new MemoryStream(File.ReadAllBytes(f))) b = new PngBitmapDecoder(s, BitmapCreateOptions.PreservePixelFormat | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad).Frames[0]; b.Freeze(); return b; }
        // L'icone dans ses vraies couleurs, meme quand le style choisi est transparent : sur une page blanche, elle ne se verrait pas.
        static readonly Dictionary<string, ImageSource> nettes = new Dictionary<string, ImageSource>();
        public static ImageSource Nette(Appli a)
        {
            if (Habits.Clair || a.Id == null) return a.Icone; ImageSource i; if (nettes.TryGetValue(a.Id, out i)) return i; i = Tuile.Maison(a.Id); try { string f = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icones", "clair", Gardee(a.Id)); if (i == null && File.Exists(f)) i = Ouvrir(f); } catch (Exception e) { Journal.Noter("icone", e.Message); } return nettes[a.Id] = i ?? a.Icone;
        }
        public static BitmapSource IconeCache(string id) { return IconeCache(id, true); }
        public static BitmapSource IconeCache(string id, bool creer)
        {
            BitmapSource i = Tuile.Maison(id); if (i != null) return i; string nom = Gardee(id); bool clair = Habits.Clair;
            string racine = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icones"), fc = System.IO.Path.Combine(racine, "clair", nom), fs = System.IO.Path.Combine(racine, "sombre", nom), f = clair ? fc : fs;
            try
            {
                if (File.Exists(f) && (DateTime.Now - File.GetLastWriteTime(f)).TotalDays < 30)
                {
                    var b = Ouvrir(f); return clair ? b : Habits.Finir(b);
                }
            }
            catch (Exception e) { Debug.WriteLine(e); } // fichier abime : on relit l'icone d'origine
            if (!creer) return null; i = IconeSure("shell:AppsFolder\\" + id, 128, 1500, ApartmentState.MTA) as BitmapSource; if (i == null) return null; BitmapSource jour = Tuile.Habiller(i, false), nuit = Tuile.Habiller(i, true);
            try { Directory.CreateDirectory(System.IO.Path.GetDirectoryName(fc)); Directory.CreateDirectory(System.IO.Path.GetDirectoryName(fs)); Dessin.Png(jour, fc); Dessin.Png(nuit, fs); } catch (IOException e) { Debug.WriteLine(e); }
            return clair ? jour : Habits.Finir(nuit);
        }

        // Une icone qui ne repond pas (vu avec l'appli Camera) est abandonnee : elle ne bloque pas les suivantes.
        public static ImageSource IconeSure(string chemin, int t, int delai, ApartmentState etat) { return IconeSure(chemin, t, delai, etat, false); }
        public static ImageSource IconeSure(string chemin, int t, int delai, ApartmentState etat, bool miniature)
        {
            ImageSource r = null; var f = new Thread(delegate() { try { r = Icone(chemin, t, miniature ? 0 : 4); } catch (Exception e) { Debug.WriteLine(e); } }) { IsBackground = true, Priority = ThreadPriority.BelowNormal };
            f.SetApartmentState(etat); f.Start(); return f.Join(delai) ? r : null;
        }

        // Mesure la lecture de chaque icone, au fil de l'eau : GlowUp.exe --diag-applis fichier STA|MTA
        public static void Diagnostiquer(string f, string etat)
        {
            var e = etat == "STA" ? ApartmentState.STA : ApartmentState.MTA;
            using (var w = new StreamWriter(f) { AutoFlush = true })
            {
                dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")); var ids = new List<string>();
                foreach (dynamic i in sh.NameSpace("shell:AppsFolder").Items()) ids.Add((string)i.Path);
                ids = ids.OrderBy(x => x.Contains("WindowsCamera") ? 0 : 1).ToList(); var tout = Stopwatch.StartNew(); int vides = 0;
                foreach (var id in ids) { var t = Stopwatch.StartNew(); var ic = IconeSure("shell:AppsFolder\\" + id, 64, 1500, e); if (ic == null) vides++; w.WriteLine(t.ElapsedMilliseconds + " ms " + (ic == null ? "SANS " : "ok ") + id); }
                w.WriteLine("FIN " + ids.Count + " applis, " + vides + " sans icone, " + tout.ElapsedMilliseconds + " ms");
            }
        }

        public static void Lancer(Appli a) { Process.Start("explorer.exe", "\"shell:AppsFolder\\" + a.Id + "\""); }

        public static double Note(Appli a, string q)
        {
            double n = 0; var mots = a.Cle.Split(new[] { ' ', '-', '.', '_' }, StringSplitOptions.RemoveEmptyEntries);
            if (a.Cle == q) n = 100;
            else if (a.Cle.StartsWith(q)) n = 90;
            else if (mots.Any(m => m.StartsWith(q))) n = 75;
            else if (q.Length > 1 && string.Concat(mots.Select(m => m.Substring(0, 1))).StartsWith(q)) n = 65;
            else if (q.Length > 1 && a.Cle.Contains(q)) n = 55;
            return n == 0 ? 0 : n - a.Cle.Length / 50.0;
        }
    }

    // ---------- Calculatrice ----------
    class Calcul
    {
        string s; int i;
        public static bool Essayer(string t, out double r)
        {
            r = 0;
            if (!Regex.IsMatch(t, @"^[\d\s+\-*/().,^%×÷x]+$") || !Regex.IsMatch(t, @"\d.*[+\-*/^×÷x%]")) return false;
            try
            {
                var c = new Calcul { s = t.Replace(" ", "").Replace(',', '.').Replace('×', '*').Replace('x', '*').Replace('÷', '/') };
                r = c.Somme(); return c.i == c.s.Length && !double.IsNaN(r) && !double.IsInfinity(r);
            }
            catch (FormatException) { return false; }
        }
        bool Suit(char c) { if (i < s.Length && s[i] == c) { i++; return true; } return false; }
        double Somme()
        {
            double v = Produit();
            while (i < s.Length && (s[i] == '+' || s[i] == '-'))
            {
                char o = s[i++]; int d = i; double b = Produit();
                if (Regex.IsMatch(s.Substring(d, i - d), @"^[\d.]+%$")) b *= v; // 100+10% = 110
                v = o == '+' ? v + b : v - b;
            }
            return v;
        }
        double Produit() { double v = Facteur(); while (true) { if (Suit('*')) v *= Facteur(); else if (Suit('/')) v /= Facteur(); else return v; } }
        double Facteur() { if (Suit('-')) return -Facteur(); if (Suit('+')) return Facteur(); double b = Atome(); return Suit('^') ? Math.Pow(b, Facteur()) : b; }
        double Atome()
        {
            double v;
            if (Suit('(')) { v = Somme(); if (!Suit(')')) throw new FormatException(); }
            else { int d = i; while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++; v = double.Parse(s.Substring(d, i - d), CultureInfo.InvariantCulture); }
            while (Suit('%')) v /= 100; return v;
        }
    }

    // ---------- Recherche facon Spotlight ----------
    class Resultat { public string Titre, Detail, Glyphe, Genre = "Actions", Verbe, Signe, Couleur, Mots, Partie, Chemin; public ImageSource Icone; public Appli Appli; public Action Agir; public Func<bool?> Etat; public bool Reste; public double Note; }

    partial class Spotlight : Vitre
    {
        static Spotlight ouvert;
        public static Action<string> Commande;
        readonly TextBox champ = Ui.Champ(22);
        readonly TextBlock indice = new TextBlock { Text = Tr._("Rechercher une appli, un fichier, un calcul…"), FontSize = 22, Foreground = Dessin.B("#70FFFFFF"), IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 0, 0, 0) };
        readonly StackPanel liste = new StackPanel { Margin = new Thickness(8, 0, 8, 0) }; readonly Border trait = new Border { Height = 1, Background = Dessin.B("#24FFFFFF"), Margin = new Thickness(18, 0, 18, 7) }; readonly Canvas toile = new Canvas(); readonly Grid corps = new Grid(); readonly List<Plaque> ronds = new List<Plaque>(); Image verre; Zone zone; string verreDe;
        const double Large = 680, Tete = 56, Ligne = 40; const int M = Verre.Marge;
        readonly DispatcherTimer attente = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) };
        List<Resultat> locaux = new List<Resultat>(), fichiers = new List<Resultat>(), affiches = new List<Resultat>();
        int sel, version; bool ferme;

        public static void Basculer() { if (ouvert != null) { ouvert.Quitter(); return; } var m = Encoche.Moi; if (m != null && m.Tendue) return; if (m != null && m.Deplie && Barre.EncocheVisible) { m.Tendre(); return; } ouvert = Neuf(); Ui.Devant(ouvert); ouvert.champ.Focus(); }


        public static void Montrer(string q) { if (ouvert != null) ouvert.Quitter(); Basculeur.Couvrir(); ouvert = Neuf(); Ui.Devant(ouvert); ouvert.champ.Focus(); ouvert.champ.Text = q; ouvert.champ.CaretIndex = q.Length; }

        public static Spotlight Vide() { return new Spotlight(); } static Spotlight Neuf() { var s = Avance.Prendre(() => new Spotlight()); s.Garnir(false); return s; }
        Spotlight() { Ui.Preparer(this, true); Title = "GlowUp - recherche"; } public Spotlight(bool apercu) : this() { Garnir(apercu); }
        void Garnir(bool apercu)
        {
            ile = apercu ? Encoche.Choisie : Encoche.Ile && Barre.EncocheVisible; Rubriquer(); if (ile) Jaillir(apercu); else Etaler(apercu);
            champ.TextChanged += delegate { Chercher(); };
            attente.Tick += delegate { attente.Stop(); ChercherFichiers(); };
            PreviewKeyDown += Touche; Closing += delegate { ferme = true; }; Deactivated += delegate { Quitter(); };
            Closed += delegate { attente.Stop(); if (ouvert == this) ouvert = null; };
            Applis.Rafraichir(Dispatcher);
        }
        // Au milieu de l'ecran, tout en verre. Sortie de la Dynamic Island : voir IlotRecherche.cs.
        void Etaler(bool apercu)
        {
            Width = Large + 2 * M; Height = 560; Left = Math.Round((SystemParameters.PrimaryScreenWidth - Width) / 2); Top = Math.Round(SystemParameters.PrimaryScreenHeight * .19);
            zone = apercu ? Verre.Papier((int)Left, (int)Top, (int)Width, (int)Height, 14) : Verre.Ecran((int)Left, (int)Top, (int)Width, (int)Height, 14); Canvas.SetLeft(corps, M); Canvas.SetTop(corps, M); toile.Children.Add(corps); Content = toile;
            var tete = new Grid { Height = Tete, Margin = new Thickness(20, 0, 20, 0), VerticalAlignment = VerticalAlignment.Top };
            tete.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(38) }); tete.ColumnDefinitions.Add(new ColumnDefinition()); Indiquer(); indice.TextTrimming = TextTrimming.CharacterEllipsis;
            loupe = new Sym("loupe", 23, Dessin.B("#D9FFFFFF")); loupe.HorizontalAlignment = HorizontalAlignment.Left; tete.Children.Add(loupe); Grid.SetColumn(champ, 1); Grid.SetColumn(indice, 1); tete.Children.Add(indice); tete.Children.Add(champ);
            var pile = new StackPanel(); pile.Children.Add(tete); pile.Children.Add(trait); jetons.Margin = new Thickness(0, 0, 0, 12); pile.Children.Add(jetons); pile.Children.Add(rouleau); corps.Children.Add(pile);
            for (int n = 0; n < 4; n++) { int k = n; var b = new Plaque(M + Large - (4 - n) * 66 + 10, M, Tete, Tete, Tete / 2); b.Cuire(zone, Left, Top, .30); b.Poser(new Border { Width = Tete, Height = Tete, Child = new Sym(SignesRub[n], 24, Brushes.White), IsHitTestVisible = false }, 0, 0); b.ToolTip = Tr._(NomsRub[n]); b.Clic = delegate { Choisir(k); }; toile.Children.Add(b); ronds.Add(b); } Habiller();
            if (!apercu) { corps.BeginAnimation(OpacityProperty, Ui.Anim(0, 1, 120)); for (int n = 0; n < 4; n++) ronds[n].Entrer(40 + n * 35); }
        }

        // Repos : une pilule et quatre ronds. Pendant la frappe ou dans une rubrique : un panneau large, haut comme ce qu'il montre.
        void Habiller()
        {
            bool plein = champ.Text.Length > 0 || rub >= 0; total = Emplir(Large - 16); double vu = Math.Min(Voir, total), l = plein ? Large : Large - 4 * 66, h = plein ? Tete + 46 + vu + (total > Voir ? 0 : 8) : Tete; string cle = l + "x" + h; corps.Width = l; corps.Height = h; rouleau.Height = vu; trait.Visibility = jetons.Visibility = rouleau.Visibility = plein ? Visibility.Visible : Visibility.Hidden;
            foreach (var b in ronds) b.Visibility = plein ? Visibility.Collapsed : Visibility.Visible; Viser(true); if (neuf) Poindre(); if (cle == verreDe) return; verreDe = cle; if (verre != null) corps.Children.Remove(verre); verre = Verre.Plaque(Verre.Cuire(zone, Left + M, Top + M, l, h, 28, .34, .42)); corps.Children.Insert(0, verre); rouleau.Clip = new RectangleGeometry(new Rect(0, -40, Large, vu + 40 + (total > Voir ? 0 : 8)), 28, 28);
        }

        void Quitter() { Quitter(null); }
        void Quitter(Action apres) { if (ferme) return; ferme = true; if (ile) { Rentrer(apres); return; } if (!IsLoaded) { Close(); if (apres != null) apres(); return; } var f = Ui.Anim(1, 0, 110); f.Completed += delegate { Close(); if (apres != null) apres(); }; toile.BeginAnimation(OpacityProperty, f); }

        void Touche(object o, KeyEventArgs e)
        {
            if (Clavier(e)) { }
            else if (e.Key == Key.Escape) { if (champ.Text.Length > 0) champ.Clear(); else Quitter(); }
            else if (e.Key == Key.Down && affiches.Count > 0) { sel = (sel + 1) % affiches.Count; Viser(true); }
            else if (e.Key == Key.Up && affiches.Count > 0) { sel = (sel + affiches.Count - 1) % affiches.Count; Viser(true); }
            else if (e.Key == Key.Enter && affiches.Count > 0) Agir(affiches[sel]);
            else if (e.Key == Key.Tab && ile) Completer();
            else return;
            e.Handled = true;
        }

        void Agir(Resultat r)
        {
            if (r.Genre == "IA") { string q = champ.Text; Quitter(delegate { IA.Demander(q); }); return; }
            if (r.Reste) { try { r.Agir(); } catch (Exception e) { Journal.Noter("action", e); } Relire(); champ.Focus(); return; } // un interrupteur : la recherche reste ouverte
            Quitter(delegate { try { r.Agir(); } catch (Exception e) { Alerte.Dire(Tr._("Impossible d’ouvrir « ") + r.Titre + Tr._(" »"), e.Message); } });
        }

        static Resultat Action(string t, string d, string g, Action a) { return new Resultat { Titre = t, Detail = d, Glyphe = g, Agir = a }; }
        static void Ouvrir(string f) { Process.Start(new ProcessStartInfo(f) { UseShellExecute = true }); }

        void Chercher()
        {
            string brut = champ.Text.Trim(), q = Applis.Norm(brut); version++; attente.Stop();
            indice.Visibility = champ.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            bool f = q.Length >= 2 && (rub < 0 || rub == Fich); locaux = rub >= 0 ? Contenu(q) : Locaux(brut, q); fichiers = f ? fichiers.Where(x => Contient(Applis.Norm(x.Titre), q)).ToList() : new List<Resultat>(); sel = 0; Remonter(); Afficher();
            if (f) attente.Start();
        }

        static ImageSource bille;
        static List<Resultat> Locaux(string brut, string q)
        {
            var r = new List<Resultat>(); if (q.Length == 0) return r; double v;
            if (Calcul.Essayer(q, out v))
            {
                string t = Math.Round(v, 10).ToString("#,0.##########", Tr.C);
                r.Add(new Resultat { Titre = "= " + t, Detail = Tr._("Entrée pour copier"), Glyphe = "\uE8EF", Verbe = Tr._("Copier"), Note = 200, Agir = delegate { Clipboard.SetText(Math.Round(v, 10).ToString(Tr.C)); } });
            }
            foreach (var x in Applis.Liste)
            {
                if (x.Double) continue;
                double n = Applis.Note(x, q); if (n > 0) { var a = DeAppli(x); a.Note = n; r.Add(a); }
            }
            foreach (var x in Actions()) { x.Note = Noter(x, q) - 1; x.Partie = null; if (x.Note > 0) r.Add(x); } r.AddRange(Comprendre(q)); r.AddRange(Proposer(q));
            r = r.OrderByDescending(x => x.Note).Take(6).ToList(); if (IA.Prete && brut.Length > 2) { if (bille == null) bille = Dessin.Rendu(new Etincelle(30), 30, 30); r.Add(new Resultat { Titre = brut, Detail = IA.Nom, Icone = bille, Genre = "IA", Verbe = Tr._("Demander à ") + IA.Nom, Agir = delegate { } }); }
            var web = Action(Tr._("Rechercher « ") + brut + Tr._(" » sur le Web"), Tr._("Navigateur"), "\uE774", delegate { Ouvrir("https://www.google.com/search?q=" + Uri.EscapeDataString(brut)); }); web.Genre = "Web"; web.Verbe = Tr._("Rechercher sur le Web"); r.Add(web);
            return r;
        }

        void ChercherFichiers()
        {
            int v = version, n = rub == Fich ? 40 : 5; string q = champ.Text;
            Task.Run(delegate { return Indexes(q, n); }).ContinueWith(t =>
            {
                if (v != version || ferme || t.IsFaulted) return;
                fichiers = t.Result; Afficher();
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        // Interroge l'index de recherche local de Windows. Rien ne sort du PC.
        public static List<Resultat> Indexes(string q, int combien)
        {
            var mots = Regex.Replace(q, @"[^\p{L}\p{N}]", " ").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (mots.Length == 0) return new List<Resultat>(); Func<string, string> mot = m => "CONTAINS(System.FileName, '\"" + m + "*\"')"; var r = Interroger(string.Join(" AND ", mots.Select(mot)), combien, combien, f => true);
            // Un nom entier (« devis-R5.final.pdf ») n'est pas toujours decoupe de la meme facon dans l'index : son plus long mot le retrouve.
            if (r.Count == 0 && mots.Length > 1) r = Interroger(mot(mots.OrderByDescending(m => m.Length).First()), 80, combien, f => f.IndexOf(q.Trim(), StringComparison.CurrentCultureIgnoreCase) >= 0); return r;
        }
        static List<Resultat> Interroger(string cond, int combien, int max, Func<string, bool> garde)
        {
            var r = new List<Resultat>();
            using (var c = new OleDbConnection("Provider=Search.CollatorDSO;Extended Properties='Application=Windows'"))
            {
                c.Open();
                using (var k = new OleDbCommand("SELECT TOP " + combien + " System.ItemUrl FROM SystemIndex WHERE scope='file:' AND " + cond + " ORDER BY System.DateModified DESC", c))
                using (var l = k.ExecuteReader())
                    while (r.Count < max && l.Read())
                    {
                        string f = Convert.ToString(l[0]); if (!f.StartsWith("file:")) continue;
                        f = f.Substring(5).Replace('/', '\\'); if (!garde(System.IO.Path.GetFileName(f))) continue; r.Add(DeFichier(f, System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(f))));
                    }
            }
            return r;
        }

        void Afficher()
        {
            affiches = rub >= 0 ? locaux.Concat(fichiers.Where(f => !locaux.Any(x => string.Equals(x.Chemin, f.Chemin, StringComparison.OrdinalIgnoreCase)))).ToList() : locaux.Take(Math.Max(0, locaux.Count - 1)).Concat(fichiers).Concat(locaux.Skip(Math.Max(0, locaux.Count - 1))).ToList(); if (ile) Garnir(); else Habiller();
        }

        public static void Chauffer() { if (ouvert != null) return; var s = new Spotlight(true); Chauffe.Monter(s, s.toile, s.Width, s.Height); }
        public BitmapSource Apercu(string q, int r)
        {
            Exemples(); rub = r; PeindreJetons(); Indiquer(); champ.Text = q; Chercher(); attente.Stop(); if (ile) { toile.Measure(new Size(Width, Height)); toile.Arrange(new Rect(0, 0, Width, Height)); Viser(false); } liste.BeginAnimation(OpacityProperty, null); liste.RenderTransform = null; Content = null; toile.Margin = new Thickness(Left, Top, 0, 0); var g = Fenetre(); g.Children.Add(toile); return Dessin.Rendu(g, 1366, 768);
        }
        public static Grid Fenetre() { var g = new Grid(); TextElement.SetForeground(g, Brushes.White); TextElement.SetFontFamily(g, Ui.Texte); g.Children.Add(new Image { Source = Dessin.ImageFond(1366), Stretch = Stretch.UniformToFill }); return g; }
    }

    // ---------- Launchpad ----------
    class Launchpad : Vitre
    {
        const int Col = 7, Lig = 4;
        static Launchpad ouvert; public static bool Ouvert { get { return ouvert != null; } } static volatile ImageSource flou; static volatile string flouDe;
        readonly double L = SystemParameters.PrimaryScreenWidth, H = SystemParameters.PrimaryScreenHeight;
        readonly Grid racine = new Grid(), contenu = new Grid();
        readonly StackPanel pages = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left }, points = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        readonly TranslateTransform glisse = new TranslateTransform();
        readonly TextBox champ = Ui.Champ(14);
        readonly Dictionary<Appli, Image> images = new Dictionary<Appli, Image>();
        List<Appli> filtrees = new List<Appli>(); int page, nb; bool ferme; DateTime molette; readonly DispatcherTimer suite = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(360) };

        public static void Basculer() { if (ouvert != null) { ouvert.Quitter(null); return; } ouvert = new Launchpad(); Ui.Devant(ouvert); Barre.Couronner(); ouvert.champ.Focus(); ouvert.Entrer(); }

        public Launchpad()
        {
            Ui.Preparer(this, false); Title = "GlowUp - Launchpad"; Left = 0; Top = 0; Width = L; Height = H;
            racine.Children.Add(new Image { Source = Flou(), Stretch = Stretch.Fill }); racine.Children.Add(new Rectangle { Fill = Dessin.B(Habits.Nuit ? "#8C07080F" : "#4D080A1C") });
            contenu.RowDefinitions.Add(new RowDefinition { Height = new GridLength(96) }); contenu.RowDefinitions.Add(new RowDefinition()); contenu.RowDefinitions.Add(new RowDefinition { Height = new GridLength(64) });

            var indice = new TextBlock { Text = Tr._("Rechercher"), FontSize = 14, Opacity = .55, IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Center };
            var saisie = new Grid(); saisie.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) }); saisie.ColumnDefinitions.Add(new ColumnDefinition());
            saisie.Children.Add(Ui.Glyphe("\uE721", 13)); Grid.SetColumn(champ, 1); Grid.SetColumn(indice, 1); indice.Margin = new Thickness(6, 0, 0, 0); champ.Margin = new Thickness(4, 0, 0, 0); saisie.Children.Add(indice); saisie.Children.Add(champ);
            var boite = new Border { Child = saisie, Width = 250, Height = 32, CornerRadius = new CornerRadius(9), Background = Dessin.B("#30FFFFFF"), BorderBrush = Dessin.B("#40FFFFFF"), BorderThickness = new Thickness(1), Padding = new Thickness(8, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            boite.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; }; contenu.Children.Add(boite);
            pages.RenderTransform = glisse; var zone = new Canvas { ClipToBounds = true }; zone.Children.Add(pages); Grid.SetRow(zone, 1); contenu.Children.Add(zone);
            Grid.SetRow(points, 2); contenu.Children.Add(points); racine.Children.Add(contenu); racine.Background = Brushes.Black; Content = racine;

            champ.TextChanged += delegate { indice.Visibility = champ.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; page = 0; Remplir(); };
            racine.MouseLeftButtonUp += delegate { Quitter(null); }; PreviewKeyDown += Touche; Closing += delegate { ferme = true; suite.Stop(); }; Deactivated += delegate { Quitter(null); };
            suite.Tick += delegate { suite.Interval = TimeSpan.FromMilliseconds(45); for (int i = 0; i < nb; i++) if (Garnir(i)) return; suite.Stop(); };
            MouseWheel += delegate(object o, MouseWheelEventArgs e) { if ((DateTime.Now - molette).TotalMilliseconds < 260) return; molette = DateTime.Now; Aller(page + (e.Delta < 0 ? 1 : -1)); };
            Action maj = Actualiser; Applis.Changement += maj; Closed += delegate { Applis.Changement -= maj; if (ouvert == this) ouvert = null; };
            Applis.Rafraichir(Dispatcher); Remplir();
        }

        // Le fond flou est prepare a part des que le fond d'ecran change : l'ouverture ne l'attend pas.
        public static void Preparer() { var f = new Thread(delegate() { try { Thread.Sleep(4000); Flou(); } catch (Exception e) { Journal.Noter("launchpad", e.Message); } }) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "flou" }; f.SetApartmentState(ApartmentState.STA); f.Start(); }
        public static void Chauffer() { if (ouvert != null) return; var p = new Launchpad(); Chauffe.Monter(p, p.racine, p.L, p.H); }
        static ImageSource Flou()
        {
            string de = Dessin.CheminFond; if (flou != null && flouDe == de) return flou;
            var i = new Image { Source = Dessin.ImageFond((int)SystemParameters.PrimaryScreenWidth), Stretch = Stretch.Fill, Width = 402, Height = 252, Margin = new Thickness(-30), Effect = new BlurEffect { Radius = 26, KernelType = KernelType.Gaussian } };
            var g = new Grid { ClipToBounds = true }; g.Children.Add(i); var r = Dessin.Rendu(g, 342, 192); r.Freeze(); flou = r; flouDe = de; return r;
        }

        void Entrer()
        {
            var e = new ScaleTransform(1.12, 1.12, L / 2, H / 2); contenu.RenderTransform = e;
            contenu.BeginAnimation(OpacityProperty, Ui.Anim(0, 1, 200)); e.BeginAnimation(ScaleTransform.ScaleXProperty, Ui.Anim(1.12, 1, 260)); e.BeginAnimation(ScaleTransform.ScaleYProperty, Ui.Anim(1.12, 1, 260)); suite.Start();
        }

        void Quitter(Appli a)
        {
            if (ferme) return; ferme = true; if (a != null) Applis.Lancer(a);
            var f = Ui.Anim(1, 0, 130); f.Completed += delegate { Close(); }; contenu.BeginAnimation(OpacityProperty, f);
        }

        void Touche(object o, KeyEventArgs e)
        {
            bool vide = champ.Text.Length == 0;
            if (e.Key == Key.Escape) { if (vide) Quitter(null); else champ.Clear(); }
            else if (e.Key == Key.Enter && !vide && filtrees.Count > 0) Quitter(filtrees[0]);
            else if (e.Key == Key.PageDown || (e.Key == Key.Right && vide)) Aller(page + 1);
            else if (e.Key == Key.PageUp || (e.Key == Key.Left && vide)) Aller(page - 1);
            else return;
            e.Handled = true;
        }

        void Aller(int p)
        {
            p = Math.Max(0, Math.Min(nb - 1, p)); page = p; Garnir(p); glisse.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-p * L, TimeSpan.FromMilliseconds(320)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
            for (int i = 0; i < points.Children.Count; i++) points.Children[i].Opacity = i == p ? 1 : .35;
        }

        List<Appli> vues;
        void Actualiser()
        {
            if (Applis.Liste != vues) { bool pareil = Applis.Liste.Count == vues.Count && Applis.Liste.Zip(vues, (a, b) => a == b).All(x => x); vues = Applis.Liste; if (!pareil) { Remplir(); return; } }
            foreach (var k in images) if (k.Key.Icone != null && k.Value.Source != k.Key.Icone) k.Value.Source = k.Key.Icone;
        }

        void Remplir()
        {
            string q = Applis.Norm(champ.Text); var tout = Applis.Liste; vues = tout; images.Clear(); pages.Children.Clear(); points.Children.Clear();
            filtrees = q.Length == 0 ? tout.Where(a => !a.Double).ToList() : tout.Where(a => !a.Double).Select(a => new { a, n = Applis.Note(a, q) }).Where(x => x.n > 0).OrderByDescending(x => x.n).Select(x => x.a).ToList();
            nb = Math.Max(1, (filtrees.Count + Col * Lig - 1) / (Col * Lig));
            for (int p = 0; p < nb; p++)
            {
                pages.Children.Add(new UniformGrid { Columns = Col, Rows = Lig, Width = L - 180, Height = H - 160, Margin = new Thickness(90, 0, 90, 0) }); int n = p;
                var pt = new Border { Background = Brushes.Transparent, Padding = new Thickness(6), Child = new Ellipse { Width = 7, Height = 7, Fill = Brushes.White } };
                pt.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Aller(n); }; points.Children.Add(pt);
            }
            points.Visibility = nb > 1 ? Visibility.Visible : Visibility.Hidden; page = Math.Min(page, nb - 1); Aller(page); if (IsLoaded && !ferme) suite.Start();
        }
        bool Garnir(int p) { var g = (UniformGrid)pages.Children[p]; if (g.Children.Count > 0) return false; foreach (var a in filtrees.Skip(p * Col * Lig).Take(Col * Lig)) g.Children.Add(Case(a)); return g.Children.Count > 0; }

        FrameworkElement Case(Appli a)
        {
            var im = new Image { Width = 78, Height = 78, Source = a.Icone, RenderTransformOrigin = new Point(.5, .5) }; var z = new ScaleTransform(1, 1); im.RenderTransform = z; images[a] = im; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
            var t = new TextBlock { Text = a.Nom, FontSize = 12.5, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 6, 0, 0), MaxWidth = 132 };
            var s = new StackPanel { Background = Brushes.Transparent, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Width = 136 }; s.Children.Add(im); s.MouseLeftButtonDown += delegate { im.Opacity = .6; }; s.Children.Add(t);
            s.MouseEnter += delegate { z.BeginAnimation(ScaleTransform.ScaleXProperty, Ui.Anim(1, 1.12, 130)); z.BeginAnimation(ScaleTransform.ScaleYProperty, Ui.Anim(1, 1.12, 130)); };
            s.MouseLeave += delegate { im.Opacity = 1; z.BeginAnimation(ScaleTransform.ScaleXProperty, Ui.Anim(1.12, 1, 130)); z.BeginAnimation(ScaleTransform.ScaleYProperty, Ui.Anim(1.12, 1, 130)); };
            s.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Quitter(a); };
            return s;
        }

        public BitmapSource Apercu() { Content = null; glisse.BeginAnimation(TranslateTransform.XProperty, null); TextElement.SetForeground(racine, Brushes.White); TextElement.SetFontFamily(racine, Ui.Texte); return Dessin.Rendu(racine, (int)L, (int)H); }
    }

    // ---------- Son et luminosite ----------
    static class Materiel
    {
        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown), ComImport]
        interface IEnumerateur { int a(); [PreserveSig] int GetDefaultAudioEndpoint(int flux, int role, out IPeripherique p); }
        [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown), ComImport]
        interface IPeripherique { [PreserveSig] int Activate(ref Guid i, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); [PreserveSig] int OpenPropertyStore(int acces, out IFiche f); }
        [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown), ComImport]
        interface IFiche { int a(); int b(); [PreserveSig] int GetValue(ref CLE k, out VALEUR v); }
        [StructLayout(LayoutKind.Sequential, Pack = 4)] struct CLE { public Guid Id; public int N; }
        [StructLayout(LayoutKind.Sequential)] struct VALEUR { public ushort Vt, a, b, c; public IntPtr V, W; }
        [Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown), ComImport]
        interface IVolume
        {
            int a(); int b(); int c(); int d();
            [PreserveSig] int SetMasterVolumeLevelScalar(float v, IntPtr ctx); int e(); [PreserveSig] int GetMasterVolumeLevelScalar(out float v);
            int f(); int g(); int h(); int i(); [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, IntPtr ctx); [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
        }
        static IVolume Sortie()
        {
            IPeripherique p; object o; var g = typeof(IVolume).GUID; var e = (IEnumerateur)new Enumerateur();
            if (e.GetDefaultAudioEndpoint(0, 1, out p) != 0 || p.Activate(ref g, 23, IntPtr.Zero, out o) != 0) return null;
            return (IVolume)o;
        }
        public static double Volume
        {
            get { var s = Sortie(); float v; return s != null && s.GetMasterVolumeLevelScalar(out v) == 0 ? v : -1; }
            set { var s = Sortie(); if (s == null) return; s.SetMasterVolumeLevelScalar((float)Math.Max(0, Math.Min(1, value)), IntPtr.Zero); if (value > 0) s.SetMute(false, IntPtr.Zero); }
        }

        public static bool Muet
        {
            get { var s = Sortie(); bool m; return s != null && s.GetMute(out m) == 0 && m; }
            set { var s = Sortie(); if (s != null) s.SetMute(value, IntPtr.Zero); }
        }
        // Le son sort-il par un casque ou des ecouteurs ? (PKEY_AudioEndpoint_FormFactor : 3 = casque, 5 = casque avec micro). Garde trois secondes.
        static bool casque; static DateTime casqueLu;
        public static bool Casque
        {
            get
            {
                if ((DateTime.Now - casqueLu).TotalSeconds < 3) return casque; casqueLu = DateTime.Now; IPeripherique p; IFiche f; VALEUR v; var k = new CLE { Id = new Guid("1DA5D803-D492-4EDD-8C23-E0C0FFEE7F0E"), N = 0 };
                casque = ((IEnumerateur)new Enumerateur()).GetDefaultAudioEndpoint(0, 1, out p) == 0 && p.OpenPropertyStore(0, out f) == 0 && f.GetValue(ref k, out v) == 0 && v.Vt == 19 && ((v.V.ToInt64() & 0xFF) == 3 || (v.V.ToInt64() & 0xFF) == 5); return casque;
            }
        }

        public static double LireLuminosite()
        {
            try { using (var s = new ManagementObjectSearcher("root\\wmi", "SELECT CurrentBrightness FROM WmiMonitorBrightness")) foreach (ManagementObject o in s.Get()) return Convert.ToDouble(o["CurrentBrightness"]) / 100; }
            catch (ManagementException) { }
            return -1;
        }
        static int voulue = -1, actif;
        public static void Luminosite(double v)
        {
            Interlocked.Exchange(ref voulue, (int)Math.Round(Math.Max(.05, Math.Min(1, v)) * 100)); // jamais moins de 5 % : l'ecran reste lisible
            if (Interlocked.Exchange(ref actif, 1) == 1) return;
            Task.Run(delegate
            {
                try
                {
                    int x;
                    while ((x = Interlocked.Exchange(ref voulue, -1)) >= 0)
                        using (var s = new ManagementObjectSearcher("root\\wmi", "SELECT * FROM WmiMonitorBrightnessMethods")) foreach (ManagementObject o in s.Get()) o.InvokeMethod("WmiSetBrightness", new object[] { 0u, (byte)x });
                }
                catch (ManagementException e) { Debug.WriteLine(e); }
                finally { actif = 0; } if (Thread.VolatileRead(ref voulue) >= 0) Luminosite(voulue / 100.0); // demandee juste au moment de finir
            });
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, string l, uint f, uint t, out IntPtr r);
        public static string Cle = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        public static bool Sombre
        {
            get { using (var k = Registry.CurrentUser.OpenSubKey(Cle)) return k == null || Convert.ToInt32(k.GetValue("AppsUseLightTheme", 1)) == 0; }
            set
            {
                using (var k = Registry.CurrentUser.CreateSubKey(Cle)) { k.SetValue("AppsUseLightTheme", value ? 0 : 1, RegistryValueKind.DWord); k.SetValue("SystemUsesLightTheme", value ? 0 : 1, RegistryValueKind.DWord); }
                Task.Run(delegate { IntPtr r; SendMessageTimeout(new IntPtr(0xFFFF), 0x1A, IntPtr.Zero, "ImmersiveColorSet", 2, 500, out r); });
            }
        }

        [StructLayout(LayoutKind.Sequential)] class MEM { public uint taille = 64, charge; public ulong a, b, c, d, e, f, g; }
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In, Out] MEM m);
        [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long repos, out long noyau, out long util);
        static long r0, t0;
        public static double Memoire() { var m = new MEM(); return GlobalMemoryStatusEx(m) ? m.charge / 100.0 : 0; }
        public static double Processeur()
        {
            long r, n, u; GetSystemTimes(out r, out n, out u); long t = n + u, dt = t - t0, dr = r - r0; bool premier = t0 == 0; t0 = t; r0 = r;
            return premier || dt <= 0 ? 0 : Math.Max(0, Math.Min(1, 1 - (double)dr / dt));
        }
    }

    // Autotest : calculs, puis son et luminosite (chaque valeur est remise comme avant).
    static class Autotest
    {
        public static void Lancer(string f)
        {
            using (var w = new StreamWriter(f) { AutoFlush = true })
            {
                var cas = new Dictionary<string, double> { { "2+3*4", 14 }, { "(2+3)*4", 20 }, { "-2^2", -4 }, { "2^3^2", 512 }, { "100+10%", 110 }, { "200-25%", 150 }, { "200*15%", 30 }, { "1,5x2", 3 }, { "10/4", 2.5 }, { "7-2-1", 4 } };
                foreach (var c in cas) { double r; bool ok = Calcul.Essayer(c.Key, out r) && Math.Abs(r - c.Value) < 1e-9; w.WriteLine((ok ? "ok    " : "ECHEC ") + c.Key + " = " + r); }
                Main.Essayer((q, ok) => w.WriteLine((ok ? "ok    " : "ECHEC ") + q)); foreach (var n in new[] { "2026", "1/0", "3+", "(2", "photoshop" }) { double r; w.WriteLine((Calcul.Essayer(n, out r) ? "ECHEC " : "ok    ") + "refuse : " + n); }
                double v = Materiel.Volume, cible = v > .5 ? v - .1 : v + .1; Materiel.Volume = cible; double lu = Materiel.Volume; Materiel.Volume = v;
                w.WriteLine((Math.Abs(lu - cible) < .02 && Math.Abs(Materiel.Volume - v) < .02 ? "ok    " : "ECHEC ") + "volume " + v.ToString("P0") + " -> " + lu.ToString("P0") + " -> " + Materiel.Volume.ToString("P0"));
                double l = Materiel.LireLuminosite(), cl = l > .5 ? l - .1 : l + .1; Materiel.Luminosite(cl); Thread.Sleep(1500); double ll = Materiel.LireLuminosite(); Materiel.Luminosite(l); Thread.Sleep(1500); double lf = Materiel.LireLuminosite();
                w.WriteLine((Math.Abs(ll - cl) < .02 && Math.Abs(lf - l) < .02 ? "ok    " : "ECHEC ") + "luminosite " + l.ToString("P0") + " -> " + ll.ToString("P0") + " -> " + lf.ToString("P0"));
                string s = Bt.Verifier(); w.WriteLine((s == Tr._("Souris") + ", G102 LIGHTSYNC" ? "ok    " : "ECHEC ") + "souris branchees : " + s + " ; ici : " + Bt.Presentes);
                w.WriteLine("FIN");
            }
        }
    }

    // ---------- Curseur de souris : fleche noire a lisere blanc ----------
    static class Fleche
    {
        public static void Ecrire(string f)
        {
            int[] tailles = { 32, 48, 64 }; var blocs = tailles.Select(Image).ToArray(); int pos = 6 + 16 * tailles.Length;
            using (var w = new BinaryWriter(File.Create(f)))
            {
                w.Write((short)0); w.Write((short)2); w.Write((short)tailles.Length);
                for (int i = 0; i < tailles.Length; i++)
                {
                    int t = tailles[i]; w.Write((byte)t); w.Write((byte)t); w.Write((short)0); w.Write((short)(4 * t / 32)); w.Write((short)(2 * t / 32)); w.Write(blocs[i].Length); w.Write(pos); pos += blocs[i].Length;
                }
                foreach (var b in blocs) w.Write(b);
            }
        }
        public static RenderTargetBitmap Dessiner(int t)
        {
            var v = new DrawingVisual(); double z = t / 32.0;
            using (var d = v.RenderOpen())
            {
                d.PushTransform(new ScaleTransform(z, z));
                d.DrawGeometry(Brushes.Black, new Pen(Brushes.White, 1.5) { LineJoin = PenLineJoin.Round }, Geometry.Parse("M 4.6,2.8 L 4.6,20.6 L 8.7,16.8 L 11.5,23.3 L 14.6,22 L 11.8,15.6 L 17.4,15.4 Z"));
            }
            var r = new RenderTargetBitmap(t, t, 96, 96, PixelFormats.Pbgra32); r.Render(v); return r;
        }
        static byte[] Image(int t)
        {
            var px = new byte[t * t * 4]; new FormatConvertedBitmap(Dessiner(t), PixelFormats.Bgra32, null, 0).CopyPixels(px, t * 4, 0);
            var m = new MemoryStream(); var w = new BinaryWriter(m); int masque = (t + 31) / 32 * 4 * t;
            w.Write(40); w.Write(t); w.Write(t * 2); w.Write((short)1); w.Write((short)32); w.Write(0); w.Write(px.Length + masque); w.Write(0L); w.Write(0L);
            for (int y = t - 1; y >= 0; y--) w.Write(px, y * t * 4, t * 4);
            w.Write(new byte[masque]); return m.ToArray();
        }
    }
}
