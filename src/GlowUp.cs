// GlowUp : barre de menus + animation d'accueil. C# 5 / WPF (.NET Framework integre a Windows).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using WF = System.Windows.Forms;

// GlowUp raisonne en pixels d'un ecran a 100 % : au-dela, Windows agrandit lui-meme tout l'ensemble.
[assembly: DisableDpiAwareness]

namespace GlowUp
{
    static partial class W32
    {
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential)] public struct APPBARDATA { public int cbSize; public IntPtr hWnd; public int uCallbackMessage; public int uEdge; public RECT rc; public IntPtr lParam; }
        [StructLayout(LayoutKind.Sequential)] public struct WINDOWPOS { public IntPtr hwnd, hwndInsertAfter; public int x, y, cx, cy; public uint flags; }
        public delegate void WinEventProc(IntPtr hook, uint evt, IntPtr hwnd, int idObject, int idChild, uint thread, uint time);
        public delegate bool EnumProc(IntPtr h, IntPtr l);

        [DllImport("shell32.dll")] public static extern IntPtr SHAppBarMessage(int msg, ref APPBARDATA d);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint f);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(uint pid);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc p, IntPtr l);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr mod, WinEventProc p, uint pid, uint tid, uint flags);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
        [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int RegisterWindowMessage(string s);
        [DllImport("user32.dll")] public static extern bool LockWorkStation();
        [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
        [DllImport("kernel32.dll")] public static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
        [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern bool QueryFullProcessImageName(IntPtr h, int f, StringBuilder s, ref int n);

        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
        [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr h);
        [DllImport("kernel32.dll")] public static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] public static extern bool TerminateProcess(IntPtr h, uint code);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int k);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool SystemParametersInfo(int a, int b, StringBuilder c, int d);

        public static string Classe(IntPtr h) { var s = new StringBuilder(256); GetClassName(h, s, 256); return s.ToString(); }
        public static string Titre(IntPtr h) { var s = new StringBuilder(256); GetWindowText(h, s, 256); return s.ToString(); }
        public static void ToucheWin(byte vk)
        {
            keybd_event(0x5B, 0, 0, UIntPtr.Zero); keybd_event(vk, 0, 0, UIntPtr.Zero);
            keybd_event(vk, 0, 2, UIntPtr.Zero); keybd_event(0x5B, 0, 2, UIntPtr.Zero);
        }
        public static string CheminProcessus(uint pid)
        {
            IntPtr p = OpenProcess(0x1000, false, pid);
            if (p == IntPtr.Zero) return null;
            try { int n = 1024; var s = new StringBuilder(n); return QueryFullProcessImageName(p, 0, s, ref n) ? s.ToString() : null; }
            finally { CloseHandle(p); }
        }
    }

    static class Dessin
    {
        public static Color C(string s) { return (Color)ColorConverter.ConvertFromString(s); }
        public static Brush B(string s) { var b = new SolidColorBrush(C(s)); b.Freeze(); return b; }

        static LinearGradientBrush Degrade(Point a, Point b, params object[] t)
        {
            var g = new LinearGradientBrush { StartPoint = a, EndPoint = b };
            for (int i = 0; i < t.Length; i += 2) g.GradientStops.Add(new GradientStop(C((string)t[i]), Convert.ToDouble(t[i + 1])));
            return g;
        }

        static DrawingVisual Vague(string trace, Brush b, double ombre)
        {
            var v = new DrawingVisual();
            using (var d = v.RenderOpen())
            {
                var g = Geometry.Parse(trace);
                d.DrawGeometry(b, null, g);
                d.DrawGeometry(null, new Pen(Degrade(new Point(0, 0), new Point(1, 0), "#00FFFFFF", 0, "#66FFFFFF", .45, "#00FFFFFF", 1), 1.2), g);
            }
            v.Effect = new DropShadowEffect { BlurRadius = 70, ShadowDepth = 14, Direction = 100, Opacity = ombre, Color = C("#0A0620") };
            return v;
        }

        static readonly string[] Ambiances = { "nuit", "aube", "jour", "soir" };
        // Chaque ambiance : ciel (5 couleurs), 2 halos, puis 4 vagues.
        static readonly string[][] Palettes = {
            new[] { "#03050F", "#080D28", "#121A46", "#23296A", "#343A84", "#40708CFF", "#30284A9C", "#141C52", "#20296E", "#333C92", "#4A55B0", "#0F1644", "#192160", "#292F80", "#3D459C", "#0A1034", "#12184C", "#1E2468", "#2C3284", "#060A24", "#0C1138", "#161A50" },
            new[] { "#2B3A78", "#6C6FB8", "#D79BC0", "#FFC3A8", "#FFE3B8", "#A0FFE0B0", "#506FA0FF", "#8C86D8", "#D9A0C8", "#FFB8A0", "#FFD9A8", "#6C78D0", "#B488CC", "#F08FA0", "#FFB890", "#4A5CB8", "#8A6CC0", "#D87898", "#F59A88", "#34409A", "#6A54AC", "#A85E98" },
            new[] { "#0E5FD8", "#2F8CF0", "#6FBCFA", "#B6E3FF", "#E6F7FF", "#80FFFFFF", "#5060B0FF", "#3AA0F5", "#58C0F0", "#7ADCE0", "#B8F0D8", "#2380EC", "#38A4E8", "#50C8D4", "#8CE4C8", "#1560D8", "#2484DC", "#34AACC", "#5CCCB8", "#0E48B4", "#1866C4", "#2488B8" },
            new[] { "#0B1030", "#25205F", "#6B2F86", "#E0637A", "#FFB27A", "#90FF6FA5", "#703C6BFF", "#4A3FC4", "#A54BB0", "#FF8C78", "#FFC48A", "#2E3BB8", "#7A3DB4", "#E2587F", "#FF9A76", "#1B2A8C", "#4C2F9E", "#A83A8C", "#E0607A", "#0E1650", "#2A2070", "#5E2A78" }
        };
        public static string Ambiance { get { return Fonds.Ambiance; } }

        // Fond d'ecran original, dessine en 1366x768 et rendu en double definition.
        public static BitmapSource Fond(string nom)
        {
            var racine = new ContainerVisual(); foreach (var v in Couches(nom)) racine.Children.Add(v);
            var r = new RenderTargetBitmap(2732, 1536, 192, 192, PixelFormats.Pbgra32); r.Render(racine); return Grain(r);
        }

        public static List<DrawingVisual> Couches(string nom)
        {
            var c = Palettes[Array.IndexOf(Ambiances, nom)]; bool nuit = nom == "nuit";
            var racine = new List<DrawingVisual>(); var ciel = new DrawingVisual();
            using (var d = ciel.RenderOpen())
            {
                d.DrawRectangle(Degrade(new Point(.2, 0), new Point(.75, 1), c[0], 0, c[1], .32, c[2], .6, c[3], .85, c[4], 1), null, new Rect(0, 0, 1366, 768));
                d.DrawEllipse(new RadialGradientBrush(C(c[5]), C("#00" + c[5].Substring(3))), null, new Point(985, 330), 520, 380);
                d.DrawEllipse(new RadialGradientBrush(C(c[6]), C("#00" + c[6].Substring(3))), null, new Point(180, 200), 520, 400);
                if (nuit)
                {
                    var al = new Random(11);
                    for (int i = 0; i < 170; i++) { double t = .4 + al.NextDouble() * al.NextDouble() * 1.3; d.DrawEllipse(new SolidColorBrush(Color.FromArgb((byte)al.Next(70, 235), 255, 255, 255)), null, new Point(al.NextDouble() * 1366, 32 + al.NextDouble() * 400), t, t); }
                    d.DrawEllipse(new RadialGradientBrush(C("#60C8D4FF"), C("#00C8D4FF")), null, new Point(1085, 170), 170, 170);
                    d.DrawGeometry(B("#F4F1E4"), null, new CombinedGeometry(GeometryCombineMode.Exclude, new EllipseGeometry(new Point(1085, 170), 40, 40), new EllipseGeometry(new Point(1067, 158), 35, 35)));
                }
            }
            racine.Add(ciel); Point g0 = new Point(0, 0), d1 = new Point(1, .35);
            racine.Add(Vague("M -60,470 C 200,300 420,560 700,410 C 930,285 1130,250 1430,360 L 1430,840 L -60,840 Z", Degrade(g0, d1, c[7], 0, c[8], .45, c[9], .8, c[10], 1), .35));
            racine.Add(Vague("M -60,540 C 180,640 390,430 640,500 C 900,575 1080,400 1430,450 L 1430,840 L -60,840 Z", Degrade(g0, d1, c[11], 0, c[12], .4, c[13], .78, c[14], 1), .45));
            racine.Add(Vague("M -60,660 C 200,520 450,700 720,600 C 960,510 1170,640 1430,545 L 1430,840 L -60,840 Z", Degrade(g0, d1, c[15], 0, c[16], .42, c[17], .8, c[18], 1), .5));
            racine.Add(Vague("M -60,715 C 260,770 520,640 800,700 C 1040,750 1220,680 1430,650 L 1430,840 L -60,840 Z", Degrade(g0, d1, c[19], 0, c[20], .45, c[21], 1), .55));
            return racine;
        }

        // Leger grain : evite les bandes visibles dans les degrades sur une dalle 6 bits.
        public static BitmapSource Grain(BitmapSource s) { return Grain(s, true); }
        public static BitmapSource Grain(BitmapSource s, bool opaque)
        {
            int w = s.PixelWidth, h = s.PixelHeight, pas = w * 4; var px = new byte[pas * h];
            s.CopyPixels(px, pas, 0); var al = new Random(7);
            for (int i = 0; i < px.Length; i += 4)
            {
                int n = al.Next(-3, 4);
                int a = opaque ? 255 : px[i + 3]; for (int k = 0; k < 3; k++) { int v = px[i + k] + (a < 255 ? 0 : n); px[i + k] = (byte)(v < 0 ? 0 : v > a ? a : v); }
                px[i + 3] = (byte)a;
            }
            var g = BitmapSource.Create(w, h, 96, 96, opaque ? PixelFormats.Bgr32 : PixelFormats.Pbgra32, null, px, pas); g.Freeze(); return g;
        }

        public static void Png(BitmapSource b, string f)
        {
            var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b));
            using (var s = File.Create(f)) e.Save(s);
        }

        public static RenderTargetBitmap Rendu(FrameworkElement e, int w, int h)
        {
            e.Measure(new Size(w, h)); e.Arrange(new Rect(0, 0, w, h)); e.UpdateLayout();
            var r = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); r.Render(e); return r;
        }

        public static string CheminFond { get { return Fonds.Chemin; } }

        public static ImageSource ImageFond(int largeur)
        {
            if (!File.Exists(CheminFond)) return null;
            var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad;
            i.DecodePixelWidth = largeur; i.UriSource = new Uri(CheminFond); i.EndInit(); i.Freeze(); return i;
        }
    }

    // ---------- Animation d'accueil : le mot « bonjour » s'ecrit a la main ----------
    class Accueil : Window
    {
        // « bonjour » en francais, « hello » ailleurs.
        static readonly string Mot = !Tr.Francais ? "M 14,196 C 46,176 82,112 86,66 C 88,38 70,34 63,62 C 56,98 54,150 50,200 C 56,164 74,134 93,134 C 112,135 103,166 102,182 C 101,204 120,203 138,186 "
            + "C 160,172 188,160 186,145 C 184,130 162,130 153,152 C 144,180 158,202 180,200 C 198,198 212,188 224,172 "
            + "C 252,140 272,98 272,66 C 272,38 254,36 248,66 C 241,102 234,150 240,180 C 244,206 266,204 284,180 "
            + "C 308,146 330,98 330,66 C 330,38 312,36 306,66 C 299,102 292,150 298,180 C 302,206 324,204 340,186 "
            + "C 350,158 366,134 384,134 C 364,132 348,152 349,174 C 351,204 386,206 398,180 C 407,156 400,136 384,134 C 392,152 414,150 434,136" : "M 14,196 C 46,176 82,112 86,66 C 88,38 70,34 63,62 C 55,98 52,146 54,176 C 56,206 90,208 101,180 C 110,154 100,132 82,138 "
            + "C 92,154 116,152 136,142 C 146,136 156,133 164,134 C 142,130 124,150 125,173 C 127,204 162,206 174,180 C 183,156 176,136 162,134 C 170,152 192,150 212,136 "
            + "C 210,156 206,178 203,199 C 208,166 226,134 243,134 C 260,135 250,168 250,183 C 250,204 268,202 284,182 C 292,170 298,152 303,136 "
            + "C 300,168 297,200 292,228 C 286,266 256,276 252,254 C 249,234 290,214 322,186 C 328,158 342,136 360,134 C 340,132 324,152 325,174 C 327,204 362,206 374,180 C 383,156 376,136 360,134 "
            + "C 368,152 392,150 412,136 C 406,158 396,197 414,200 C 432,202 450,168 456,136 C 451,160 444,198 460,200 C 476,201 490,170 499,134 "
            + "C 500,148 516,150 530,142 C 523,162 515,198 533,200 C 548,201 564,186 576,168";

        readonly Grid racine = new Grid();
        readonly System.Windows.Shapes.Path trait;
        readonly Ellipse point;
        readonly TextBlock prenom;
        readonly double tirets;

        bool ferme; public static bool EnCours; // le Dock attend la fin du mot pour monter

        public Accueil()
        {
            EnCours = true; Closed += delegate { EnCours = false; };
            WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true;
            Left = 0; Top = 0; Width = SystemParameters.PrimaryScreenWidth; Height = SystemParameters.PrimaryScreenHeight;
            Background = Dessin.B("#0B1030"); AllowsTransparency = true; Cursor = Cursors.None; Title = "GlowUp - accueil";

            var img = Dessin.ImageFond((int)Width);
            if (img != null) racine.Children.Add(new Image { Source = img, Stretch = Stretch.UniformToFill });
            racine.Children.Add(new Rectangle { Fill = Dessin.B("#59070A20") });

            var g = PathGeometry.CreateFromGeometry(Geometry.Parse(Mot));
            const double ep = 11; tirets = Longueur(g) / ep + 1;
            trait = new System.Windows.Shapes.Path
            {
                Data = g, Stroke = Brushes.White, StrokeThickness = ep, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
                StrokeDashCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, StrokeDashArray = new DoubleCollection(new[] { tirets, tirets + 4 })
            };
            point = new Ellipse { Width = 14, Height = 14, Fill = Brushes.White };
            var mot = new Canvas { Width = Tr.Francais ? 590 : 448, Height = 290 }; point.Visibility = Tr.Francais ? Visibility.Visible : Visibility.Collapsed;
            mot.Children.Add(trait); mot.Children.Add(point); Canvas.SetLeft(point, 303); Canvas.SetTop(point, 92);

            prenom = new TextBlock
            {
                Text = Reglages.Texte("prenom", Environment.UserName.Split(' ')[0]), Foreground = Brushes.White, FontSize = 25, FontWeight = FontWeights.Light,
                FontFamily = Police.Titre, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 14, 0, 0)
            };
            var pile = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            pile.Children.Add(mot); pile.Children.Add(prenom);
            racine.Children.Add(pile);
            Content = racine;
            MouseDown += delegate { Sortir(); }; KeyDown += delegate { Sortir(); };
            Loaded += delegate { Jouer(); };
        }

        static double Longueur(PathGeometry g)
        {
            double t = 0;
            foreach (var f in g.GetFlattenedPathGeometry(.2, ToleranceType.Absolute).Figures)
            {
                var p = f.StartPoint;
                foreach (var s in f.Segments)
                {
                    var pl = s as PolyLineSegment; var l = s as LineSegment;
                    if (pl != null) foreach (var q in pl.Points) { t += (q - p).Length; p = q; }
                    if (l != null) { t += (l.Point - p).Length; p = l.Point; }
                }
            }
            return t;
        }

        static DoubleAnimation Anim(double a, double b, int debut, int duree, IEasingFunction e)
        {
            return new DoubleAnimation(a, b, TimeSpan.FromMilliseconds(duree)) { BeginTime = TimeSpan.FromMilliseconds(debut), EasingFunction = e };
        }

        void Jouer()
        {
            trait.StrokeDashOffset = tirets; trait.Opacity = 0; point.Opacity = 0; prenom.Opacity = 0;
            trait.BeginAnimation(OpacityProperty, Anim(0, 1, 250, 60, null));
            trait.BeginAnimation(Shape.StrokeDashOffsetProperty, Anim(tirets, 0, 250, 2100, new SineEase { EasingMode = EasingMode.EaseInOut }));
            point.BeginAnimation(OpacityProperty, Anim(0, 1, 2350, 180, null));
            prenom.BeginAnimation(OpacityProperty, Anim(0, .92, 2350, 500, null));
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(3500) };
            t.Tick += delegate { t.Stop(); Sortir(); }; t.Start();
        }

        void Sortir()
        {
            if (ferme) return; ferme = true; EnCours = false;
            var a = Anim(1, 0, 0, 550, new CubicEase { EasingMode = EasingMode.EaseInOut });
            a.Completed += delegate { Close(); };
            BeginAnimation(OpacityProperty, a);
        }

        public BitmapSource Apercu(int w, int h) { trait.StrokeDashOffset = 0; Content = null; return Dessin.Rendu(racine, w, h); }
    }

    // Toute erreur imprevue est notee dans journal.txt (remis a zero au-dela de 200 Ko).
    static class Journal
    {
        public static void Noter(string ou, object e)
        {
            try { var j = new FileInfo(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "journal.txt")); if (j.Exists && j.Length > 200000) j.Delete(); File.AppendAllText(j.FullName, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + "[" + ou + "] " + e + "\r\n\r\n"); }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    static class Programme
    {
        [STAThread]
        static int Main(string[] a)
        {
            string mode = a.Length > 0 ? a[0] : "";
            if (mode == "--fond") { Dessin.Png(Dessin.Fond(a[1]), a[2]); return 0; }
            if (mode == "--curseur") { Fleche.Ecrire(a[1]); return 0; }
            if (mode == "--apercu-recherche") { Applis.Lire(null); Dessin.Png(new Spotlight(true).Apercu(a.Length > 2 ? a[2] : ""), a[1]); return 0; }
            if (mode == "--apercu-launchpad") { Applis.Lire(null); Dessin.Png(new Launchpad().Apercu(), a[1]); return 0; }
            if (mode == "--diag-applis") { Applis.Diagnostiquer(a[1], a[2]); return 0; }
            if (mode == "--autotest") { Autotest.Lancer(a[1]); return 0; }
            if (mode == "--apercu-centre") { Dessin.Png(Centre.Apercu(null, a.Length > 2), a[1]); return 0; }
            if (mode == "--apercu-dock") { Dessin.Png(LeDock.Apercu(a.Length > 2 ? double.Parse(a[2]) : 0), a[1]); W32.TerminateProcess(W32.GetCurrentProcess(), 0); }
            if (mode == "--apercu-widgets") { Dessin.Png(Widgets.Apercu(a.Length > 2 ? a[2] : "couleur"), a[1]); return 0; }
            if (mode == "--apercu-galerie-widgets") { Dessin.Png(GalerieWidgets.Apercu(a.Length > 2 ? a[2] : "meteo"), a[1]); return 0; }
            if (mode == "--apercu-oeil") { CoupOeil.Apercu(a[1], a[2]); return 0; }
            if (mode == "--verrou-lire") { File.WriteAllText(a[1], Verrou.Actuel() ?? "", new UTF8Encoding(false)); return 0; }
            if (mode == "--taches") { Taches.Rendre(); return 0; }
            if (mode == "--verrou") { Verrou.Poser(a[1]).Wait(); return 0; }
            if (mode == "--apercu-symboles") { Dessin.Png(Planche.Tout(), a[1]); return 0; }
            if (mode == "--apercu-galerie") { Dessin.Png(Galerie.Apercu(), a[1]); return 0; }
            if (mode == "--apercu-fenetres") { Dessin.Png(Expose.Apercu(), a[1]); return 0; }
            if (mode == "--apercu-apropos") { Dessin.Png(APropos.Apercu(), a[1]); return 0; }
            if (mode == "--apercu-genie") { Dessin.Png(Lampe.Planche(new BitmapImage(new Uri(a[2])), new Rect(200, 90, 800, 520), new Point(930, 712)), a[1]); return 0; }
            if (mode == "--apercu-encoche") { Encoche.Demontrer(a[1]); W32.TerminateProcess(W32.GetCurrentProcess(), 0); }
            if (mode == "--apercu-accueil") { Dessin.Png(new Accueil().Apercu(1366, 768), a[1]); return 0; }
            if (mode == "--apercu-barre") { Dessin.Png(new Barre().Apercu(1366), a[1]); return 0; }

            AppDomain.CurrentDomain.UnhandledException += delegate(object o, UnhandledExceptionEventArgs e) { Journal.Noter("fatale", e.ExceptionObject); };
            var stop = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\GlowUpStop");
            string[] ordres = { "launchpad", "recherche", "centre", "menu", "pile", "panne", "fenetres", "galerie", "widgets", "encoche", "bureau", "apropos", "genie" };
            var signaux = Array.ConvertAll(ordres, o => new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\GlowUp-" + o));
            int no = Array.IndexOf(ordres, mode.TrimStart('-')); if (no >= 0) { signaux[no].Set(); return 0; }
            if (mode == "--quitter") { stop.Set(); return 0; }
            bool seul; var verrou = new Mutex(true, "Local\\GlowUpUnique", out seul); if (!seul) return 0;
            stop.Reset();

            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            app.DispatcherUnhandledException += delegate(object o, DispatcherUnhandledExceptionEventArgs e) { Journal.Noter("interface", e.Exception); e.Handled = true; };
            var barre = new Barre(); app.MainWindow = barre;
            ThreadPool.RegisterWaitForSingleObject(stop, delegate { app.Dispatcher.BeginInvoke(new Action(barre.Close)); }, null, -1, true);
            for (int i = 0; i < ordres.Length; i++) { string o = ordres[i]; ThreadPool.RegisterWaitForSingleObject(signaux[i], delegate { app.Dispatcher.BeginInvoke(new Action(delegate { barre.Executer(o); })); }, null, -1, false); }
            app.Startup += delegate
            {
                Taches.Ranger(); barre.Show(); if (mode == "--demarrage") new Accueil().Show(); LeDock dock = null; string fond = null;
                Barre.Applique = delegate { FondAnime.Appliquer(Reglages.Lire("anime") && Fonds.Vagues); Widgets.Appliquer(); if (dock != null && fond != Dessin.CheminFond) dock.Rafraichir(); fond = Dessin.CheminFond; };
                app.Dispatcher.BeginInvoke(new Action(delegate { try { dock = new LeDock(); dock.Show(); Barre.Applique(); } catch (Exception e) { Journal.Noter("demarrage", e); } }), DispatcherPriority.Background);
            };
            int r = app.Run(); GC.KeepAlive(verrou); FondAnime.Arreter();
            W32.TerminateProcess(W32.GetCurrentProcess(), (uint)r); return r; // la barre est deja rendue a Windows : rien a attendre des fils de lecture
        }
    }
}
