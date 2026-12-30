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
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool SystemParametersInfo(int a, int b, StringBuilder c, int d); [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")] static extern bool Demander(int a, int b, out int c, int d);
        static int lecteurVu, lecteur; public static bool LecteurEcran { get { int n = Environment.TickCount; if (lecteurVu == 0 || n - lecteurVu > 3000) { int v; lecteur = Demander(0x46, 0, out v, 0) ? v : 0; lecteurVu = n | 1; } return lecteur != 0; } } // Narrateur, NVDA...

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
            e.Measure(new Size(w, h)); e.Arrange(new Rect(0, 0, w, h)); e.UpdateLayout(); if (Net != 1) { Affiner(e); e.UpdateLayout(); }
            var r = new RenderTargetBitmap((int)(w * Net), (int)(h * Net), 96 * Net, 96 * Net, PixelFormats.Pbgra32); r.Render(e); return r;
        }
        // Des lettres faites pour l'ecran, agrandies, seraient crantees.
        public static void Affiner(DependencyObject e) { if (e is UIElement && TextOptions.GetTextFormattingMode(e) == TextFormattingMode.Display) TextOptions.SetTextFormattingMode(e, TextFormattingMode.Ideal); for (int i = 0; i < VisualTreeHelper.GetChildrenCount(e); i++) Affiner(VisualTreeHelper.GetChild(e, i)); }
        public static double Net = 1; // les apercus en double finesse, pour les images du depot : GLOWUP_NET=2

        public static string CheminFond { get { return Fonds.Chemin; } }

        public static ImageSource ImageFond(int largeur)
        {
            string f = CheminFond; if (!File.Exists(f)) return null; if (largeur != (int)SystemParameters.PrimaryScreenWidth) return Decoder(f, largeur);
            string c = f + "|" + File.GetLastWriteTimeUtc(f).Ticks + "|" + largeur; lock (ecran) { if (c != cleEcran) { fondEcran = Decoder(f, largeur); cleEcran = c; } return fondEcran; }
        }
        // A la taille de l'ecran, l'image sert a tous les verres (Dock, widgets, menus) : la relire a chaque fois figeait l'interface jusqu'a une demi-seconde.
        static readonly object ecran = new object(); static string cleEcran; static ImageSource fondEcran;
        // Une petite copie du fond, tiree de celle qui est deja la : relire la grande photo figeait l'ouverture des Reglages.
        static readonly Dictionary<int, KeyValuePair<string, ImageSource>> petits = new Dictionary<int, KeyValuePair<string, ImageSource>>();
        public static ImageSource FondReduit(int l)
        {
            var b = ImageFond((int)SystemParameters.PrimaryScreenWidth) as BitmapSource; if (b == null) return null; string c = cleEcran; lock (petits) { KeyValuePair<string, ImageSource> p; if (petits.TryGetValue(l, out p) && p.Key == c) return p.Value; double k = l / (double)b.PixelWidth; var r = new WriteableBitmap(new TransformedBitmap(b, new ScaleTransform(k, k))); r.Freeze(); petits[l] = new KeyValuePair<string, ImageSource>(c, r); return r; }
        }
        // Une photo de telephone est souvent couchee : son sens est ecrit dedans.
        public static BitmapSource Redressee(string f, int largeur)
        {
            int a = 0; try { using (var s = System.IO.File.OpenRead(f)) { var d = BitmapDecoder.Create(s, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None); var m = d.Frames[0].Metadata as BitmapMetadata; if (m != null && m.ContainsQuery("System.Photo.Orientation")) { int o = Convert.ToInt32(m.GetQuery("System.Photo.Orientation")); a = o == 6 ? 90 : o == 3 ? 180 : o == 8 ? 270 : 0; } } } catch (Exception) { }
            var b = (BitmapSource)Decoder(f, largeur); if (a == 0) return b; var r = new TransformedBitmap(b, new RotateTransform(a)); r.Freeze(); return r;
        }
        public static ImageSource Decoder(string f, int largeur) { var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.DecodePixelWidth = largeur; i.UriSource = new Uri(f); i.EndInit(); i.Freeze(); return i; }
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
        static int Main(string[] a) { return a.Length == 3 && a[0] == "--verre" ? Loupe.Servir(a[1], int.Parse(a[2])) : Suite(a); } // la loupe ne charge rien d'autre
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static int Suite(string[] a)
        {
            string mode = a.Length > 0 ? a[0] : "";
            { int net; if (mode.StartsWith("--apercu") && int.TryParse(Environment.GetEnvironmentVariable("GLOWUP_NET"), out net) && net > 1 && net < 5) Dessin.Net = net; }
            if (mode == "--fond") { Dessin.Png(Dessin.Fond(a[1]), a[2]); return 0; }
            if (mode == "--curseur") { Fleche.Ecrire(a[1]); return 0; }
            if (mode == "--apercu-recherche") { if (a.Length > 3) Reglages.Provisoire("encocheforme", a[3]); Applis.Lire(null); Dessin.Png(new Spotlight(true).Apercu(a.Length > 2 ? a[2] : "", a.Length > 4 ? int.Parse(a[4]) : -1), a[1]); return 0; }
            if (mode == "--diag-recents") { File.WriteAllText(a[1], Recents.Mesurer()); return 0; }
            if (mode == "--apercu-capture") { Dessin.Png(a[2] == "vignette" ? Vignette.Apercu() : Viseur.Apercu(a[2] == "fenetre"), a[1]); return 0; }
            if (mode == "--apercu-bascule") { Applis.Lire(null); Dessin.Png(PanneauBascule.Apercu(int.Parse(a[2])), a[1]); return 0; }
            if (mode == "--apercu-launchpad") { Applis.Lire(null); Dessin.Png(new Launchpad().Apercu(), a[1]); return 0; }
            if (mode == "--diag-applis") { Applis.Diagnostiquer(a[1], a[2]); return 0; }
            if (mode == "--autotest") { Autotest.Lancer(a[1]); return 0; }
            if (mode == "--bluetooth") { Bt.Diagnostiquer(a[1], a.Length > 2 ? a[2] : null, a.Length > 3 ? a[3] : null); W32.TerminateProcess(W32.GetCurrentProcess(), 0); }
            if (mode == "--apercu-piece") { string q = a.Length > 3 ? a[3] : ""; var g = Spotlight.Fenetre(); g.Children.Add(a[2] == "alerte" ? Alerte.Apercu() : a[2] == "agenda" ? Agenda.Apercu(q == "vide") : a[2] == "activite" ? Activite.Apercu() : Emojis.Apercu(q)); Dessin.Png(Dessin.Rendu(g, 1366, 768), a[1]); return 0; }
            if (mode == "--apercu-reglages") { Dessin.Png(Preferences.Apercu(a.Length > 2 ? a[2] : "apparence", a.Length > 3 && a[3] == "nuit", a.Length > 4 ? a[4] : null), a[1]); return 0; }
            if (mode == "--apercu-centre") { Dessin.Png(Centre.Apercu(null, a.Length > 2 ? a[2] : ""), a[1]); return 0; }
            if (mode == "--apercu-dock") { if (a.Length > 3) Habits.Essai(a[3] == "nuit"); Dessin.Png(LeDock.Apercu(a.Length > 2 ? double.Parse(a[2]) : 0), a[1]); W32.TerminateProcess(W32.GetCurrentProcess(), 0); }
            if (mode == "--apercu-widgets") { Dessin.Png(Widgets.Apercu(a.Length > 2 ? a[2] : "couleur"), a[1]); return 0; }
            if (mode == "--apercu-galerie-widgets") { Dessin.Png(GalerieWidgets.Apercu(a.Length > 2 ? a[2] : "meteo"), a[1]); return 0; }
            if (mode == "--apercu-oeil") { CoupOeil.Apercu(a[1], a[2]); return 0; }
            if (mode == "--verrou-lire") { File.WriteAllText(a[1], Verrou.Actuel() ?? "", new UTF8Encoding(false)); return 0; }
            if (mode == "--taches") { Nuit.Rendre(); Taches.Rendre(); Niveaux.Rendre(); Banniere.Rendre(); Garde.Rendre(); return 0; }
            if (mode == "--verrou") { Verrou.Poser(a[1]).Wait(); return 0; }
            if (mode == "--apercu-icones") { Dessin.Png(Planche.Icones(a.Length > 2 ? int.Parse(a[2]) : 0), a[1]); W32.TerminateProcess(W32.GetCurrentProcess(), 0); }
            if (mode == "--apercu-symboles") { Dessin.Png(Planche.Tout(), a[1]); return 0; }
            if (mode == "--apercu-galerie") { Dessin.Png(Galerie.Apercu(), a[1]); return 0; }
            if (mode == "--apercu-fenetres") { Dessin.Png(Expose.Apercu(), a[1]); return 0; }
            if (mode == "--apercu-apropos") { Dessin.Png(APropos.Apercu(), a[1]); return 0; }
            if (mode == "--apercu-genie") { Dessin.Png(Lampe.Planche(new BitmapImage(new Uri(a[2])), new Rect(200, 90, 800, 520), new Point(930, 712)), a[1]); return 0; }
            if (mode == "--apercu-encoche") { if (a.Length > 3) Encoche.VersEssai = Paroles.Decouper(File.ReadAllText(a[3])); Encoche.Demontrer(a[1], a.Length > 2 && a[2] == "ilot"); W32.TerminateProcess(W32.GetCurrentProcess(), 0); }
            if (mode == "--mesure-verre") { Echantillon.Mesurer(a[1], int.Parse(a[2]), int.Parse(a[3])); return 0; }
            if (mode == "--essai-verre") { Echantillon.Malmener(a[1], int.Parse(a[2]), a.Length > 3); return 0; }
            if (mode == "--apercu-reglage-verre") { Dessin.Png(ReglageVerre.Apercu(), a[1]); return 0; }
            if (mode == "--ouvertures") { if (a.Length > 4) Reglages.Provisoire("verrevif", a[4]); Echantillon.Ouvertures(a[1], int.Parse(a[2]), a.Length > 3 ? a[3] : ""); return 0; }
            if (mode == "--ecran-verre") { Echantillon.Montrer(a[1], int.Parse(a[2]) / 100.0, a.Length > 3); return 0; }
            if (mode == "--apercu-verre") { Dessin.Png(Echantillon.Apercu(a.Length > 2 ? a[2] : null), a[1]); return 0; }
            if (mode == "--doigts-voir") { Doigts.Voir(a[1], int.Parse(a[2])); return 0; }
            if (mode == "--rendre") { Doigts.Rendre(); Demarrage.Retirer(); Lien.Retirer(); Profil.Astuces(true); return 0; }
            if (mode == "--aurevoir") return Adieu.Servir();
            if (mode == "--essai-noms") { Bt.EssayerNoms(a[1]); return 0; }
            if (mode == "--apercu-ecouteurs") { Dessin.Png(CarteEcouteurs.Apercu(), a[1]); return 0; }
            if (mode == "--apercu-aurevoir") { Dessin.Png(Adieu.Apercu(), a[1]); return 0; }
            if (mode == "--apercu-icone") { Dessin.Png(Lien.Image(int.Parse(a[2])), a[1]); return 0; }
            if (mode == "--son") { Carillon.Ecrire(a[1], a[2]); return 0; }
            if (mode == "--session" && !Demarrage.Voulu) { Demarrage.Retirer(); return 0; } // coupe dans les Reglages de Windows
            if (mode == "--pont-essai") { Pont.Eprouver(a[1], a[2]); return 0; }
            if (mode == "--apercu-qr") { Dessin.Png(Dessin.Rendu(new CodeQr(a[2], 126), 126, 126), a[1]); return 0; }
            if (mode == "--apercu-toile") { var w = System.Diagnostics.Stopwatch.StartNew(); Dessin.Png(Toile.Planche(a.Length > 2 && Toile.Valide(a[2]) ? a[2] : null, a.Length > 3 ? int.Parse(a[3]) : 2), a[1]); Journal.Noter("toile", w.ElapsedMilliseconds + " ms"); return 0; }
            if (mode == "--apercu-menu") { Dessin.Png(MenuFichier.Apercu(), a[1]); return 0; }
            if (mode == "--apercu-niveau") { Dessin.Png(Coin.Apercu(), a[1]); return 0; }
            if (mode == "--apercu-accueil") { Dessin.Png(Accueil.Apercu(1366, 768, a.Length > 2 && a[2] == "attente", a.Length > 2 && a[2] == "soir"), a[1]); return 0; }
            if (mode == "--apercu-verrou") { Dessin.Png(Dessin.Rendu(Profil.Dessiner(a.Length > 4 ? a[4] : Dessin.CheminFond, a[2], null, a.Length > 3 ? a[3] : "", 1366, 768), 1366, 768), a[1]); return 0; }
            if (mode == "--apercu-barre") { Dessin.Png(new Barre().Apercu(1366), a[1]); return 0; }

            if (mode == "--relancer" && a.Length > 1) { Relance.Attendre(a[1]); mode = ""; }
            AppDomain.CurrentDomain.UnhandledException += delegate(object o, UnhandledExceptionEventArgs e) { Journal.Noter("fatale", e.ExceptionObject); };
            var stop = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\GlowUpStop");
            string[] ordres = { "launchpad", "recherche", "centre", "menu", "pile", "panne", "fenetres", "galerie", "widgets", "encoche", "ilot", "bureau", "apropos", "genie", "ranger", "capture", "liquid", "iphone", "doigts", "toucher", "surprise", "ia", "reglages" };
            var signaux = Array.ConvertAll(ordres, o => new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\GlowUp-" + o));
            int no = Array.IndexOf(ordres, mode.TrimStart('-')); if (no >= 0) { signaux[no].Set(); return 0; }
            if (mode == "--quitter") { stop.Set(); return 0; }
            bool seul; var verrou = new Mutex(true, "Local\\GlowUpUnique", out seul); if (!seul) { if (mode == "") signaux[Array.IndexOf(ordres, "menu")].Set(); return 0; } // deja ouvert : son menu se deroule, on voit qu'il est la
            bool accueil = mode == "--demarrage" || mode == "--session"; if (accueil || mode == "") Lancee.Prendre(); if (accueil) { Accueil.Lancer(true); Demarrage.AttendreBureau(); }
            stop.Reset();

            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            app.DispatcherUnhandledException += delegate(object o, DispatcherUnhandledExceptionEventArgs e) { Journal.Noter("interface", e.Exception); e.Handled = true; };
            try { Fonds.Poser(false); } catch (Exception e) { Journal.Noter("fond", e.Message); } // d'abord le vrai fond : le verre du Dock et des widgets part de lui
            ThreadPool.QueueUserWorkItem(delegate { try { Dessin.ImageFond((int)SystemParameters.PrimaryScreenWidth); } catch (Exception e) { Journal.Noter("fond", e.Message); } }); // prete quand le Dock en aura besoin
            Ui.Bulles(app); var barre = new Barre(); app.MainWindow = barre;
            ThreadPool.RegisterWaitForSingleObject(stop, delegate { app.Dispatcher.BeginInvoke(new Action(barre.Close)); }, null, -1, true);
            for (int i = 0; i < ordres.Length; i++) { string o = ordres[i]; ThreadPool.RegisterWaitForSingleObject(signaux[i], delegate { app.Dispatcher.BeginInvoke(new Action(delegate { barre.Executer(o); })); }, null, -1, false); }
            app.Startup += delegate
            {
                Taches.Ranger(); Taches.Couvrir(); barre.Show(); Accueil.Dessus(); LeDock dock = null; string fond = null;
                Barre.Applique = delegate { FondAnime.Appliquer(Reglages.Lire("anime") && Fonds.Vagues); Widgets.Appliquer(); if (fond != Dessin.CheminFond) { barre.Contraster(); if (dock != null) dock.Rafraichir(); } if (fond != Dessin.CheminFond) Launchpad.Preparer(); fond = Dessin.CheminFond; };
                app.Dispatcher.BeginInvoke(new Action(delegate { try { dock = new LeDock(); dock.Show(); Accueil.Dessus(); Barre.Applique(); Accueil.Dessus(); } catch (Exception e) { Journal.Noter("demarrage", e); } app.Dispatcher.BeginInvoke(new Action(delegate { Accueil.Pret(); Lien.Verifier(); Chauffe.Lancer(); }), DispatcherPriority.ApplicationIdle); }), DispatcherPriority.Background);
            };
            Lancee.Graver(); int r = app.Run(); GC.KeepAlive(verrou); FondAnime.Arreter();
            W32.TerminateProcess(W32.GetCurrentProcess(), (uint)r); return r; // la barre est deja rendue a Windows : rien a attendre des fils de lecture
        }
    }
}
