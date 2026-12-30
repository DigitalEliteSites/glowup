// GlowUp, Coup d'oeil : Espace sur un fichier de l'Explorateur montre son contenu sans l'ouvrir. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace GlowUp
{
    static partial class W32
    {
        [StructLayout(LayoutKind.Sequential)] public struct GUI { public int cbSize; public int flags; public IntPtr actif, focus, capture, menu, deplace, caret; public RECT r; }
        [DllImport("user32.dll")] public static extern bool GetGUIThreadInfo(uint t, ref GUI g);
        [DllImport("user32.dll")] public static extern IntPtr GetParent(IntPtr h);
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] static extern int AssocQueryString(int f, int s, string a, string x, StringBuilder o, ref int n);
        public static string Associe(string ext, int quoi) { int n = 260; var s = new StringBuilder(n); return AssocQueryString(0, quoi, ext, null, s, ref n) == 0 ? s.ToString() : null; }
    }

    class CoupOeil : Vitre
    {
        // --- raccourci : Espace n'est pris que si la liste de fichiers de l'Explorateur a le clavier ---
        static IntPtr barre, exploreur; static bool pris, echap; static IntPtr ecoute; static W32.WinEventProc rappel; static CoupOeil ouvert;
        public static void Installer(IntPtr h) { barre = h; rappel = delegate { Prendre(ListeActive()); }; Barre.Premier += delegate(IntPtr f, string c) { Suivre(f, c); }; Suivre(W32.GetForegroundWindow(), W32.Classe(W32.GetForegroundWindow())); }
        public static void Retirer() { Prendre(false); Suivre(IntPtr.Zero, ""); if (ouvert != null) ouvert.Quitter(); }
        static void Suivre(IntPtr f, string c)
        {
            if (ecoute != IntPtr.Zero) { W32.UnhookWinEvent(ecoute); ecoute = IntPtr.Zero; } bool oui = c == "CabinetWClass"; exploreur = oui ? f : IntPtr.Zero; if (ouvert != null && !oui) ouvert.Quitter();
            if (oui) { uint pid; W32.GetWindowThreadProcessId(f, out pid); ecoute = W32.SetWinEventHook(0x8005, 0x8005, IntPtr.Zero, rappel, pid, 0, 0); } Prendre(oui && ListeActive());
        }
        static void Prendre(bool oui) { if (oui == pris) return; if (oui) pris = W32.RegisterHotKey(barre, 3, 0x4000, 0x20); else { W32.UnregisterHotKey(barre, 3); pris = false; } }
        static bool ListeActive()
        {
            var f = W32.GetForegroundWindow(); return f == exploreur && f != IntPtr.Zero && ListeActive(f);
        }
        public static bool ListeActive(IntPtr f)
        {
            if (W32.GetForegroundWindow() != f) return false; uint pid; var g = new W32.GUI(); g.cbSize = Marshal.SizeOf(g); if (!W32.GetGUIThreadInfo(W32.GetWindowThreadProcessId(f, out pid), ref g)) return false;
            string c = W32.Classe(g.focus); if (c != "DirectUIHWND" && c != "SysListView32" && c != "SHELLDLL_DefView" && c != "InputSiteWindowClass") return false; for (var h = g.focus; h != IntPtr.Zero && h != f; h = W32.GetParent(h)) if (W32.Classe(h) == "SHELLDLL_DefView") return true; return false;
        }

        public static void Basculer()
        {
            if (ouvert != null) { ouvert.Quitter(); return; } if (!ListeActive()) { Rendre(); return; } var f = Choisi(exploreur); if (f == null) { Rendre(); return; } Ouvrir(f);
        }
        static void Rendre() { Prendre(false); W32.keybd_event(0x20, 0, 0, UIntPtr.Zero); W32.keybd_event(0x20, 0, 2, UIntPtr.Zero); }
        public static void Fermer() { if (ouvert != null) ouvert.Quitter(); }
        public static void Ouvrir(string f) { var o = new CoupOeil(f); ouvert = o; o.Show(); }

        // --- fichier choisi dans la fenetre (et l'onglet) au premier plan ---
        [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IFournisseur { [PreserveSig] int QueryService(ref Guid s, ref Guid i, [MarshalAs(UnmanagedType.Interface)] out object o); }
        [ComImport, Guid("00000114-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IFenetre { [PreserveSig] int GetWindow(out IntPtr h); }
        static dynamic coquille;
        public static string Choisi(IntPtr fen)
        {
            try { dynamic w = Vue(fen); if (w == null) return null; foreach (dynamic i in w.Document.SelectedItems()) { string p = i.Path; return File.Exists(p) || Directory.Exists(p) ? p : null; } }
            catch (COMException e) { coquille = null; Debug.WriteLine(e); } catch (Microsoft.CSharp.RuntimeBinder.RuntimeBinderException e) { Debug.WriteLine(e); }
            return null;
        }
        // L'onglet affiche d'une fenetre de l'Explorateur ; ou le bureau.
        public static object Vue(IntPtr fen)
        {
                if (coquille == null) coquille = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")); IntPtr onglet = W32.FindWindowEx(fen, IntPtr.Zero, "ShellTabWindowClass", null);
                if (W32.Classe(fen) != "CabinetWClass") { object vide = null; int hw; return coquille.Windows().FindWindowSW(0, ref vide, 8, out hw, 1); }
                foreach (dynamic w in coquille.Windows())
                {
                    if (w == null || new IntPtr(Convert.ToInt64(w.HWND)) != fen) continue; var s = w as IFournisseur; object o; var a = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"); var b = new Guid("00000114-0000-0000-C000-000000000046"); IntPtr h;
                    if (onglet != IntPtr.Zero && s != null && s.QueryService(ref a, ref b, out o) == 0 && ((IFenetre)o).GetWindow(out h) == 0 && h != onglet) continue; return w;
                }
                return null;
        }

        // --- fenetre ---
        const int M = Verre.Marge; const double Tete = 42, B = 8; bool ferme; string fichier; readonly DispatcherTimer suivi = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) }; readonly Grid corps = new Grid(); MediaElement media; DispatcherTimer avance; bool plein; readonly bool apercu; int tour;
        static readonly HashSet<string> Images = new HashSet<string> { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".tif", ".tiff", ".ico", ".webp", ".heic", ".jfif", ".avif" }, Videos = new HashSet<string> { ".mp4", ".mov", ".m4v", ".avi", ".wmv", ".mkv", ".webm", ".3gp" }, Sons = new HashSet<string> { ".mp3", ".m4a", ".wav", ".flac", ".aac", ".wma", ".ogg", ".opus" };
        static readonly HashSet<string> Textes = new HashSet<string> { ".txt", ".md", ".cs", ".js", ".ts", ".tsx", ".jsx", ".json", ".xml", ".html", ".htm", ".css", ".py", ".sh", ".ps1", ".cmd", ".bat", ".ini", ".cfg", ".log", ".csv", ".yml", ".yaml", ".sql", ".java", ".c", ".cpp", ".h", ".php", ".rb", ".go", ".rs", ".toml", ".env", ".gitignore", ".reg", ".srt", ".tex" };

        CoupOeil(string f) : this(f, false) { }
        CoupOeil(string f, bool ap)
        {
            apercu = ap; Ui.Preparer(this, true); Title = "GlowUp - Coup d’œil"; ShowActivated = false; FontFamily = Police.Texte; Content = corps; corps.Margin = new Thickness(M); TextElement.SetFontFamily(corps, Police.Texte); TextElement.SetForeground(corps, Brushes.White); TextElement.SetFontSize(corps, 13);
            SourceInitialized += delegate { var h = new WindowInteropHelper(this).Handle; W32.SetWindowLong(h, -20, W32.GetWindowLong(h, -20) | 0x08000080); HwndSource.FromHwnd(h).AddHook(Messages); }; Closing += delegate { ferme = true; suivi.Stop(); Taire(); if (echap) { W32.UnregisterHotKey(barre, 4); echap = false; } if (ouvert == this) ouvert = null; };
            Montrer(f); if (ap) return; echap = W32.RegisterHotKey(barre, 4, 0x4000, 0x1B);
            suivi.Tick += delegate { if (ferme) return; var n = exploreur == IntPtr.Zero ? null : Choisi(exploreur); if (n != null && n != fichier && !plein) Montrer(n); }; if (exploreur != IntPtr.Zero) suivi.Start();
            var z = new ScaleTransform(.86, .86); corps.RenderTransform = z; corps.RenderTransformOrigin = new Point(.5, .5); var a = Ui.Anim(.86, 1, 240); a.EasingFunction = new BackEase { Amplitude = .2, EasingMode = EasingMode.EaseOut }; z.BeginAnimation(ScaleTransform.ScaleXProperty, a); z.BeginAnimation(ScaleTransform.ScaleYProperty, a); corps.BeginAnimation(OpacityProperty, Ui.Anim(0, 1, 150));
        }
        IntPtr Messages(IntPtr h, int m, IntPtr w, IntPtr l, ref bool fait) { if (m == 0x21) { fait = true; return new IntPtr(3); } return IntPtr.Zero; }
        void Quitter() { if (ferme) return; ferme = true; if (ouvert == this) ouvert = null; suivi.Stop(); Taire(); var f = Ui.Anim(corps.Opacity, 0, 120); f.Completed += delegate { Close(); }; corps.BeginAnimation(OpacityProperty, f); }
        void Taire() { if (avance != null) { avance.Stop(); avance = null; } if (media != null) { media.Close(); media = null; } }

        async void Montrer(string f)
        {
            fichier = f; tour = 0; string ext = System.IO.Path.GetExtension(f).ToLowerInvariant(); Taire(); try
            {
                if (Directory.Exists(f)) { await Fiche(f, true); return; }
                if (Images.Contains(ext)) { var i = await Task.Run(delegate { return LireImage(f); }); if (fichier != f || ferme) return; if (i != null) { Photo(i); return; } }
                if (ext == ".pdf") { var r = await Pdf.Pages(f, 10, 900); if (fichier != f || ferme) return; Pages(r.Item1, r.Item2); return; }
                if (Videos.Contains(ext) || Sons.Contains(ext)) { await Film(f, Videos.Contains(ext)); return; }
                if (Textes.Contains(ext) || ext.Length == 0) { string t = await Task.Run(delegate { return LireTexte(f); }); if (fichier != f || ferme) return; if (t != null) { Texte(t); return; } }
                await Fiche(f, false);
            }
            catch (Exception e) { Journal.Noter("coup d'oeil", e); }
            if (corps.Children.Count == 0 && !ferme) try { await Fiche(f, Directory.Exists(f)); } catch (IOException e) { Journal.Noter("coup d'oeil", e); }
        }

        static BitmapSource LireImage(string f)
        {
            try
            {
                using (var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    var d = BitmapDecoder.Create(s, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None); int l = d.Frames[0].PixelWidth, h = d.Frames[0].PixelHeight, o = 1;
                    try { var m = d.Frames[0].Metadata as BitmapMetadata; if (m != null && m.ContainsQuery("System.Photo.Orientation")) o = Convert.ToInt32(m.GetQuery("System.Photo.Orientation")); } catch (NotSupportedException) { } catch (InvalidOperationException) { }
                    s.Position = 0; var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.IgnoreColorProfile; if (l > 1600 || h > 1600) { if (l >= h) b.DecodePixelWidth = 1600; else b.DecodePixelHeight = 1600; } b.StreamSource = s; b.EndInit(); b.Freeze(); BitmapSource r = b;
                    int a = o == 6 ? 90 : o == 3 ? 180 : o == 8 ? 270 : 0; if (a != 0) { r = new TransformedBitmap(b, new RotateTransform(a)); r.Freeze(); } if (Math.Abs(r.DpiX - 96) > .5) { r = new CachedBitmap(r, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); r.Freeze(); } return r;
                }
            }
            catch (Exception e) { Debug.WriteLine(e); return null; } // format illisible : on montrera la fiche du fichier
        }
        static string LireTexte(string f)
        {
            using (var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { var o = new byte[Math.Min(200000, s.Length)]; int n = s.Read(o, 0, o.Length); for (int i = 0; i < Math.Min(n, 4000); i++) if (o[i] == 0 && !(n > 1 && (o[0] == 0xFF || o[0] == 0xFE))) return null; using (var r = new StreamReader(new MemoryStream(o, 0, n), new UTF8Encoding(false), true)) { var t = r.ReadToEnd(); if (t.Contains('\uFFFD')) t = Encoding.Default.GetString(o, 0, n); return n < s.Length ? t + "\n…" : t; } }
        }

        // Cadre commun : verre teinte par le contenu, deux ronds a gauche, titre, actions a droite.
        void Cadre(FrameworkElement c, double l, double h, BitmapSource teinte, bool sombre)
        {
            double le = SystemParameters.PrimaryScreenWidth, he = SystemParameters.PrimaryScreenHeight; double L = Math.Round(l + 2 * B), H = Math.Round(h + Tete + B), x = Math.Round((le - L) / 2), y = Math.Round(28 + (he - 28 - H) / 2); Left = x - M; Top = y - M; Width = L + 2 * M; Height = H + 2 * M; corps.Children.Clear(); corps.Width = L; corps.Height = H; corps.HorizontalAlignment = HorizontalAlignment.Left; corps.VerticalAlignment = VerticalAlignment.Top;
            var zone = apercu ? Verre.Papier((int)x, (int)y, (int)L, (int)H, 18) : new Zone { X = (int)x, Y = (int)y, L = 2, H = 2, Px = new byte[] { 70, 58, 56, 255, 70, 58, 56, 255, 60, 50, 48, 255, 60, 50, 48, 255 } }; if (teinte != null) zone = Teinter(teinte, (int)x, (int)y, (int)L, (int)H); corps.Children.Add(Verre.Plaque(Verre.Cuire(zone, x, y, L, H, 16, .30, .55)));
            var tete = new DockPanel { Height = Tete, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(12, 0, 10, 0) }; var g = new StackPanel { Orientation = Orientation.Horizontal }; g.Children.Add(Rond("croix", Tr._("Fermer"), Quitter)); g.Children.Add(Rond("agrandir", Tr._("Plein écran"), Agrandir)); DockPanel.SetDock(g, System.Windows.Controls.Dock.Left); tete.Children.Add(g);
            var d = new StackPanel { Orientation = Orientation.Horizontal }; if (c is Image) d.Children.Add(Outil("tourner", Tr._("Faire pivoter"), delegate { tour = (tour + 90) % 360; var im = (Image)c; Photo(Tourner(im)); })); d.Children.Add(Outil("envoyer", Tr._("Montrer dans l’Explorateur"), delegate { Process.Start("explorer.exe", "/select,\"" + fichier + "\""); }));
            string app = Directory.Exists(fichier) ? null : W32.Associe(System.IO.Path.GetExtension(fichier), 4); var ouvrir = new Border { Height = 26, CornerRadius = new CornerRadius(13), Background = Dessin.B("#33FFFFFF"), Padding = new Thickness(13, 0, 13, 0), Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Child = new TextBlock { Text = string.IsNullOrEmpty(app) || app.Length > 26 ? Tr._("Ouvrir") : Tr._("Ouvrir avec ") + app, FontWeight = FontWeights.Medium, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center } }; Survol(ouvrir, "#33FFFFFF", "#55FFFFFF"); ouvrir.MouseLeftButtonUp += delegate { string f = fichier; Quitter(); Barre.Ouvrir(f); }; d.Children.Add(ouvrir); DockPanel.SetDock(d, System.Windows.Controls.Dock.Right); tete.Children.Add(d);
            tete.Children.Add(new TextBlock { Text = System.IO.Path.GetFileName(fichier.TrimEnd('\\')), FontWeight = FontWeights.SemiBold, FontSize = 13.5, Margin = new Thickness(10, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }); corps.Children.Add(tete);
            var b = new Border { Width = Math.Round(l), Height = Math.Round(h), Margin = new Thickness(B, Tete, B, B), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Child = c, Background = sombre ? Dessin.B("#59000000") : Brushes.Transparent, CornerRadius = new CornerRadius(11), Clip = new RectangleGeometry(new Rect(0, 0, Math.Round(l), Math.Round(h)), 11, 11) }; corps.Children.Add(b);
        }
        static Zone Teinter(BitmapSource s, int x, int y, int l, int h)
        {
            var im = new Image { Source = s, Stretch = Stretch.Fill, Width = 64, Height = 40 }; var p = Dessin.Rendu(im, 64, 40); var c = new FormatConvertedBitmap(p, PixelFormats.Bgr32, null, 0); var px = new byte[64 * 40 * 4]; c.CopyPixels(px, 256, 0); var petit = new Zone { X = 0, Y = 0, L = 64, H = 40, Px = px }; var z = new Zone { X = x, Y = y, L = l, H = h, Px = new byte[l * h * 4] }; var k = new double[3];
            for (int j = 0; j < h; j++) for (int i = 0; i < l; i++) { petit.Lire(i * 64.0 / l, j * 40.0 / h, k); int o = (j * l + i) * 4; z.Px[o] = (byte)k[0]; z.Px[o + 1] = (byte)k[1]; z.Px[o + 2] = (byte)k[2]; } return z;
        }
        static BitmapSource Tourner(Image im) { var r = new TransformedBitmap((BitmapSource)im.Source, new RotateTransform(90)); var c = new CachedBitmap(r, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); c.Freeze(); return c; }
        static void Survol(Border b, string n, string s) { b.MouseEnter += delegate { b.Background = Dessin.B(s); }; b.MouseLeave += delegate { b.Background = Dessin.B(n); }; }
        static Border Rond(string s, string aide, Action a) { var b = new Border { Width = 15, Height = 15, CornerRadius = new CornerRadius(7.5), Background = Dessin.B("#D9FFFFFF"), Child = new Sym(s, s == "croix" ? 13 : 11, Dessin.B("#3A3038")), Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center, ToolTip = aide }; b.MouseLeftButtonUp += delegate { a(); }; return b; }
        static Border Outil(string s, string aide, Action a) { var b = new Border { Width = 32, Height = 28, CornerRadius = new CornerRadius(8), Background = Brushes.Transparent, Child = new Sym(s, 19, Brushes.White), Margin = new Thickness(2, 0, 2, 0), VerticalAlignment = VerticalAlignment.Center, ToolTip = aide }; Survol(b, "#01FFFFFF", "#26FFFFFF"); b.MouseLeftButtonUp += delegate { a(); }; return b; }
        double MaxL { get { return plein ? SystemParameters.PrimaryScreenWidth - 40 : 980; } } double MaxH { get { return plein ? SystemParameters.PrimaryScreenHeight - 28 - Tete - 30 : 560; } }
        void Agrandir() { plein = !plein; Montrer(fichier); }

        void Photo(BitmapSource s)
        {
            double z = Math.Min(MaxL / s.PixelWidth, MaxH / s.PixelHeight); if (!plein) z = Math.Min(z, 1.0); double l = Math.Max(380, s.PixelWidth * z), h = Math.Max(220, s.PixelHeight * z); var i = new Image { Source = s, Stretch = s.PixelWidth * z < 380 || s.PixelHeight * z < 220 ? Stretch.None : Stretch.Uniform }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); Cadre(i, l, h, s, false);
        }
        void Texte(string t)
        {
            var b = new TextBox { Text = t, IsReadOnly = true, Focusable = false, BorderThickness = new Thickness(0), Background = Dessin.B("#F21B1C24"), Foreground = Dessin.B("#EDEDF2"), FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 12.5, Padding = new Thickness(16, 14, 8, 14), VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, TextWrapping = TextWrapping.Wrap }; Barres(b); int n = t.Count(c => c == '\n') + 1; Cadre(b, Math.Min(720, MaxL), Math.Min(MaxH, Math.Max(220, n * 16.5 + 40)), null, true);
        }
        void Pages(int total, List<BitmapSource> p)
        {
            double l = Math.Min(MaxL, plein ? 900 : 640); var s = new StackPanel { Margin = new Thickness(0, 10, 0, 10) }; foreach (var i in p) { var im = new Image { Source = i, Width = l - 40, Margin = new Thickness(0, 0, 0, 12), Stretch = Stretch.Uniform }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); s.Children.Add(im); }
            if (total > p.Count) s.Children.Add(new TextBlock { Text = (total - p.Count) + Tr._(" autres pages : ouvre le document pour les lire"), TextAlignment = TextAlignment.Center, Opacity = .7, Margin = new Thickness(0, 4, 0, 10) }); var v = new ScrollViewer { Content = s, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }; Barres(v); Cadre(v, l, MaxH, null, true);
        }
        // Barres de defilement fines, comme sur le Mac.
        static void Barres(Control c)
        {
            c.Resources = (ResourceDictionary)System.Windows.Markup.XamlReader.Parse("<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'><Style TargetType='ScrollBar'><Setter Property='Width' Value='11'/><Setter Property='Background' Value='Transparent'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'><Track x:Name='PART_Track' IsDirectionReversed='True'><Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border CornerRadius='3.5' Background='#80FFFFFF' Width='7' Margin='0,3'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></ControlTemplate></Setter.Value></Setter></Style></ResourceDictionary>");
        }

        async Task Film(string f, bool video)
        {
            var mini = await Task.Run(delegate { return Applis.IconeSure(f, 256, 2500, ApartmentState.MTA, true) as BitmapSource; }); if (fichier != f || ferme) return; double l = video ? 800 : 420, h = video ? 450 : 330; if (video && mini != null && mini.PixelWidth > 40) { double q = (double)mini.PixelWidth / mini.PixelHeight; h = Math.Min(MaxH, 800 / q); l = h * q; l = Math.Max(380, l); if (plein) { h = MaxH; l = Math.Min(MaxL, h * q); } }
            var g = new Grid { Background = video ? Brushes.Black : Brushes.Transparent }; var m = new MediaElement { LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual, ScrubbingEnabled = true, Stretch = Stretch.Uniform, Volume = .8 }; g.Children.Add(m);
            if (!video) { var im = new Image { Source = mini, Width = 170, Height = 170, Margin = new Thickness(0, -50, 0, 0), Clip = new RectangleGeometry(new Rect(0, 0, 170, 170), 14, 14) }; g.Children.Add(im); }
            var jouer = new Sym("pause", 20, Brushes.White); var bj = new Border { Width = 36, Height = 32, Background = Brushes.Transparent, Child = jouer }; var piste = new Glissiere(l - 210); var t1 = new TextBlock { Text = "0:00", FontSize = 11.5, Width = 44, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center }; var t2 = new TextBlock { Text = "", FontSize = 11.5, Width = 48, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Opacity = .7 }; piste.Margin = new Thickness(10, 0, 0, 0);
            var p = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }; p.Children.Add(bj); p.Children.Add(t1); p.Children.Add(piste); p.Children.Add(t2); g.Children.Add(new Border { Child = p, Height = 40, Width = l - 40, CornerRadius = new CornerRadius(20), Background = Dessin.B("#99202028"), BorderBrush = Dessin.B("#30FFFFFF"), BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 14) });
            bool joue = true; Action basc = delegate { joue = !joue; if (joue) m.Play(); else m.Pause(); jouer.Nom = joue ? "pause" : "lecture"; }; bj.MouseLeftButtonUp += delegate { basc(); }; Func<TimeSpan, string> d = x => (int)x.TotalMinutes + ":" + x.Seconds.ToString("00");
            m.MediaFailed += delegate(object o, ExceptionRoutedEventArgs e) { Journal.Noter("lecture", e.ErrorException.Message); t2.Text = Tr._("Illisible"); }; m.MediaEnded += delegate { joue = false; m.Pause(); m.Position = TimeSpan.Zero; jouer.Nom = "lecture"; }; m.MediaOpened += delegate { if (m.NaturalDuration.HasTimeSpan) t2.Text = d(m.NaturalDuration.TimeSpan); };
            piste.Change = delegate(double v) { if (m.NaturalDuration.HasTimeSpan) m.Position = TimeSpan.FromSeconds(m.NaturalDuration.TimeSpan.TotalSeconds * v); }; media = m; Cadre(g, l, h, video ? mini : null, !video); m.Source = new Uri(f); m.Play(); avance = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) }; avance.Tick += delegate { if (!m.NaturalDuration.HasTimeSpan) return; t1.Text = d(m.Position); if (!piste.IsMouseCaptured) piste.Valeur = m.Position.TotalSeconds / Math.Max(.1, m.NaturalDuration.TimeSpan.TotalSeconds); }; avance.Start();
        }

        async Task Fiche(string f, bool dossier)
        {
            var info = await Task.Run(delegate
            {
                var i = Applis.IconeSure(f, 256, 2500, ApartmentState.MTA, true) as BitmapSource; string t, k;
                if (dossier) { int n = 0; try { n = Directory.EnumerateFileSystemEntries(f).Take(10000).Count(); } catch (UnauthorizedAccessException) { } t = n + (n > 1 ? Tr._(" éléments") : Tr._(" élément")); k = Tr._("Dossier"); } else { t = Taille(new FileInfo(f).Length); k = W32.Associe(System.IO.Path.GetExtension(f), 3) ?? Tr._("Document"); }
                return Tuple.Create(i, t, k, File.GetLastWriteTime(f));
            }); if (fichier != f || ferme) return; var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(210) }); g.ColumnDefinitions.Add(new ColumnDefinition()); var im = new Image { Source = info.Item1, Width = 150, Height = 150 }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); g.Children.Add(im);
            var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 20, 0) }; s.Children.Add(new TextBlock { Text = System.IO.Path.GetFileName(f.TrimEnd('\\')), FontFamily = Police.Titre, FontSize = 21, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, MaxHeight = 84, TextTrimming = TextTrimming.CharacterEllipsis }); foreach (var x in new[] { info.Item3, info.Item2, Tr._("Modifié le ") + info.Item4.ToString(Tr._("d MMMM yyyy 'à' HH:mm"), Tr.C) }) s.Children.Add(new TextBlock { Text = x, Opacity = .72, Margin = new Thickness(0, 6, 0, 0) }); Grid.SetColumn(s, 1); g.Children.Add(s); Cadre(g, 560, 230, null, true);
        }
        static string Taille(long o) { string[] u = { Tr._("octets"), Tr._("Ko"), Tr._("Mo"), Tr._("Go"), Tr._("To") }; double v = o; int i = 0; while (v >= 1000 && i < 4) { v /= 1000; i++; } return v.ToString(i == 0 ? "0" : "0.#", Tr.C) + " " + u[i]; }

        // Rendu de controle : ouvre le fichier hors ecran, attend le chargement, puis enregistre l'image.
        public static void Apercu(string f, string png)
        {
            var app = new Application(); app.Startup += delegate
            {
                var c = new CoupOeil(f, true); var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) }; t.Tick += delegate { t.Stop(); c.Content = null; c.corps.Margin = new Thickness(c.Left + M, c.Top + M, 0, 0); var g = Spotlight.Fenetre(); g.Children.Add(c.corps); Dessin.Png(Dessin.Rendu(g, 1366, 768), png); W32.TerminateProcess(W32.GetCurrentProcess(), 0); }; t.Start();
            }; app.Run();
        }
    }
}
