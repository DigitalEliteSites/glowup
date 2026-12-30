// GlowUp, effet genie : une fenetre reduite est aspiree par le Dock, y devient une miniature, et en ressort quand on clique dessus. C# 5 / WPF.
using System;
using System.Collections.Generic;
using GI = System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using GD = System.Drawing;

namespace GlowUp
{
    static partial class W32
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern ushort GlobalAddAtom(string n);
        [StructLayout(LayoutKind.Sequential)] struct ANIM { public int cb, actif; }
        [StructLayout(LayoutKind.Sequential)] public struct MARGES { public int G, D, H, B; }
        [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")] static extern bool Animations(int a, int n, ref ANIM v, int f);
        [DllImport("gdi32.dll")] public static extern int GetPixel(IntPtr dc, int x, int y);
        [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr dc, uint f);
        [DllImport("dwmapi.dll")] public static extern int DwmExtendFrameIntoClientArea(IntPtr h, ref MARGES m);
        // Coupe l'animation de Windows le temps d'un geste. Rien n'est enregistre : elle est rendue juste apres.
        public static void SansAnimation(Action a)
        {
            var v = new ANIM(); v.cb = Marshal.SizeOf(v); bool lu = Animations(0x48, v.cb, ref v, 0); int avant = v.actif; if (lu && avant != 0) { v.actif = 0; Animations(0x49, v.cb, ref v, 0); }
            try { a(); } finally { if (lu && avant != 0) { v.actif = avant; Animations(0x49, v.cb, ref v, 0); } }
        }
    }

    static class Genie
    {
        class Etat { public BitmapSource Photo; public Rect Ou; }
        static readonly Dictionary<IntPtr, Etat> reduites = new Dictionary<IntPtr, Etat>(); static DateTime vu; static bool mod;
        public static bool Contient(IntPtr h) { return reduites.ContainsKey(h); }
        public static void Oublier(IntPtr h) { reduites.Remove(h); }
        // Si le module « genie » de Windhawk tourne, il anime deja chaque fenetre : on lui laisse le mouvement pour ne pas en voir deux.
        static bool Module
        {
            get
            {
                if ((DateTime.Now - vu).TotalSeconds < 5) return mod; vu = DateTime.Now; mod = false; if (Reglages.Texte("genie", "") == "glowup") { Reclamer(); return false; }
                using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Windhawk\Engine\Mods\macos-minimize-animation")) if (k != null && 0.Equals(k.GetValue("Disabled", 0))) mod = System.Diagnostics.Process.GetProcessesByName("windhawk").Length > 0;
                return mod;
            }
        }

        // « genie=glowup » dans reglages.txt : l'effet de GlowUp a la place de celui du module, par le signal que son auteur a prevu pour les Docks.
        static EventWaitHandle signal;
        static void Reclamer() { if (signal != null) return; W32.GlobalAddAtom("WinMac.Dock.GenieLookup.v3"); signal = new EventWaitHandle(true, EventResetMode.ManualReset, "Local\\WinMac.Dock.UseDefaultMinimize.v1"); }

        public static BitmapSource Photographier(IntPtr h, W32.RECT c, bool seule = false)
        {
            int l = c.R - c.L, ht = c.B - c.T; if (l < 8 || ht < 8) return null; if (h == Preferences.Poignee) return Preferences.Photo(); W32.RECT r; W32.GetWindowRect(h, out r);
            using (var b = new GD.Bitmap(l, ht, GI.PixelFormat.Format32bppRgb))
            {
                using (var g = GD.Graphics.FromImage(b))
                {
                    if (!seule && W32.GetForegroundWindow() == h && c.L >= 0 && c.T >= 0) g.CopyFromScreen(c.L, c.T, 0, 0, new GD.Size(l, ht));
                    else using (var e = new GD.Bitmap(r.R - r.L, r.B - r.T, GI.PixelFormat.Format32bppRgb)) { using (var ge = GD.Graphics.FromImage(e)) { var dc = ge.GetHdc(); bool ok = W32.PrintWindow(h, dc, 2); ge.ReleaseHdc(dc); if (!ok) return null; } g.DrawImageUnscaled(e, r.L - c.L, r.T - c.T); }
                }
                var pa = Pastilles.De(h); if (pa != null) using (pa.Image) if (l > pa.Large && W32.GetForegroundWindow() != h) using (var g = GD.Graphics.FromImage(b)) g.DrawImageUnscaled(pa.Image, l - pa.Large - pa.Bord, pa.Bord);
                var d = b.LockBits(new GD.Rectangle(0, 0, l, ht), GI.ImageLockMode.ReadOnly, GI.PixelFormat.Format32bppRgb); try { var s = BitmapSource.Create(l, ht, 96, 96, PixelFormats.Bgr32, null, d.Scan0, d.Stride * ht, d.Stride); s.Freeze(); if (W32.IsZoomed(h)) return s; return Arrondir(s); } finally { b.UnlockBits(d); }
            }
        }
        static BitmapSource Arrondir(BitmapSource s)
        {
            var v = new DrawingVisual(); var r = new Rect(0, 0, s.PixelWidth, s.PixelHeight); using (var d = v.RenderOpen()) { d.PushClip(new RectangleGeometry(r, 8, 8)); d.DrawImage(s, r); } var t = new RenderTargetBitmap(s.PixelWidth, s.PixelHeight, 96, 96, PixelFormats.Pbgra32); t.Render(v); t.Freeze(); return t;
        }

        public static void Reduire(IntPtr h)
        {
            if (!W32.IsWindow(h) || W32.IsIconic(h)) return; var c = W32.Cadre(h); BitmapSource p = null; try { p = Photographier(h, c); } catch (Exception e) { Journal.Noter("photo", e); }
            var dock = LeDock.Moi; if (p == null || dock == null) { W32.ShowWindow(h, 6); return; } var ou = new Rect(c.L, c.T, c.R - c.L, c.B - c.T); reduites[h] = new Etat { Photo = p, Ou = ou }; Point but = dock.Accueillir(h, p, W32.Titre(h));
            if (Module) { W32.PostMessage(h, 0x112, new IntPtr(0xF020), IntPtr.Zero); return; }
            Lampe.Jouer(p, ou, but, false, delegate { W32.SansAnimation(delegate { W32.ShowWindow(h, 6); }); }, null);
        }
        public static void Rendre(IntPtr h)
        {
            Etat e; bool connu = reduites.TryGetValue(h, out e); var dock = LeDock.Moi; if (!W32.IsIconic(h) || !connu || dock == null || Module) { reduites.Remove(h); if (!W32.IsIconic(h)) W32.SetForegroundWindow(h); else if (Module) { uint pid; W32.GetWindowThreadProcessId(h, out pid); W32.AllowSetForegroundWindow(pid); W32.PostMessage(h, 0x112, new IntPtr(0xF120), IntPtr.Zero); Activer(h, 0); } else { W32.ShowWindow(h, 9); W32.SetForegroundWindow(h); } if (dock != null) dock.Congedier(h); return; }
            Point de = dock.Place(h); reduites.Remove(h); dock.Congedier(h); Lampe.Jouer(e.Photo, e.Ou, de, true, null, delegate { W32.SansAnimation(delegate { W32.ShowWindow(h, 9); }); W32.SetForegroundWindow(h); });
        }
        // La fenetre rendue doit aussi redevenir la fenetre active, sinon le clavier reste au bureau.
        static void Activer(IntPtr h, int n)
        {
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) }; t.Tick += delegate { if (++n > 25 || !W32.IsWindow(h)) { t.Stop(); return; } if (W32.IsIconic(h)) return; t.Stop(); if (Barre.EstBureau(W32.GetForegroundWindow()) || W32.Classe(W32.GetForegroundWindow()) == "Shell_TrayWnd") W32.SetForegroundWindow(h); }; t.Start();
        }
        // Essai : joue l'effet au-dessus d'une fenetre sans la reduire, et rend le temps moyen d'une image.
        public static void Essayer(IntPtr h, bool retour) { var c = W32.Cadre(h); var p = Photographier(h, c); Lampe.Jouer(p, new Rect(c.L, c.T, c.R - c.L, c.B - c.T), LeDock.Moi == null ? new Point(900, 700) : LeDock.Moi.Place(IntPtr.Zero), retour, null, null); }
    }

    // La fenetre transparente ou l'image se deforme. Le dessin est confie a la puce graphique : 440 facettes, une seule image.
    class Lampe : Vitre
    {
        const int N = 44, C = 10, Duree = 430; const double Large = 40; readonly MeshGeometry3D maille = new MeshGeometry3D(); readonly Rect de; readonly Point but; readonly bool retour; readonly Action debut, fin; DateTime t0 = DateTime.MinValue, guet = DateTime.MinValue; bool fini; int images; Border temoin; Color marque; int tx, ty;
        public static void Jouer(BitmapSource p, Rect ou, Point but, bool retour, Action debut, Action fin) { new Lampe(p, ou, but, retour, debut, fin).Show(); }

        Lampe(BitmapSource p, Rect ou, Point b, bool r, Action d, Action f)
        {
            de = ou; but = b; retour = r; debut = d; fin = f; Title = "GlowUp - genie"; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Topmost = true; Background = Brushes.Transparent; IsHitTestVisible = false;
            Left = 0; Top = 0; Width = SystemParameters.PrimaryScreenWidth; Height = SystemParameters.PrimaryScreenHeight; var s = Scene(p, Width, Height, maille); Former(maille, de, but, retour ? 1 : 0); Content = !retour && d != null ? Temoin(s) : s;
            SourceInitialized += delegate
            {
                var h = new WindowInteropHelper(this).Handle; W32.SetWindowLong(h, -20, W32.GetWindowLong(h, -20) | 0x080000A0); HwndSource.FromHwnd(h).CompositionTarget.BackgroundColor = Colors.Transparent; var m = new W32.MARGES { G = -1, D = -1, H = -1, B = -1 }; W32.DwmExtendFrameIntoClientArea(h, ref m); int v = 1; W32.DwmSetWindowAttribute(h, 33, ref v, 4); v = unchecked((int)0xFFFFFFFE); W32.DwmSetWindowAttribute(h, 34, ref v, 4); v = 1; W32.DwmSetWindowAttribute(h, 3, ref v, 4);
            };
            CompositionTarget.Rendering += Image; Closed += delegate { CompositionTarget.Rendering -= Image; };
        }
        // Un point de trois pixels, a peine plus clair que ce qu'il couvre : quand on le voit a l'ecran, l'image est vraiment affichee et la fenetre peut partir sans trou.
        UIElement Temoin(UIElement s)
        {
            tx = (int)(de.X + de.Width / 2); ty = (int)(de.Y + de.Height / 2); int c = Pixel(); if (c < 0) return s; Func<int, byte> v = delegate(int x) { return (byte)(x > 127 ? x - 11 : x + 11); }; marque = Color.FromRgb(v(c & 255), v((c >> 8) & 255), v((c >> 16) & 255));
            temoin = new Border { Width = 3, Height = 3, Background = new SolidColorBrush(marque), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(tx - 1, ty - 1, 0, 0), SnapsToDevicePixels = true }; var g = new Grid(); g.Children.Add(s); g.Children.Add(temoin); return g;
        }
        int Pixel() { IntPtr e = W32.GetDC(IntPtr.Zero); try { return W32.GetPixel(e, tx, ty); } finally { W32.ReleaseDC(IntPtr.Zero, e); } }
        bool Paru()
        {
            if (temoin == null) return true; if (guet == DateTime.MinValue) guet = DateTime.Now; int c = Pixel(); bool vu = c >= 0 && Math.Abs((c & 255) - marque.R) < 3 && Math.Abs(((c >> 8) & 255) - marque.G) < 3 && Math.Abs(((c >> 16) & 255) - marque.B) < 3; if (!vu && (DateTime.Now - guet).TotalMilliseconds < 350) return false; temoin.Visibility = Visibility.Collapsed; temoin = null; return true;
        }
        public static Viewport3D Scene(BitmapSource p, double l, double h, MeshGeometry3D m)
        {
            var tex = new PointCollection(); var tri = new Int32Collection(); for (int i = 0; i <= N; i++) for (int j = 0; j <= C; j++) { tex.Add(new Point((double)j / C, (double)i / N)); if (i == N || j == C) continue; int k = i * (C + 1) + j, s0 = k + C + 1; foreach (int q in new[] { k, s0, k + 1, k + 1, s0, s0 + 1 }) tri.Add(q); }
            m.TextureCoordinates = tex; m.TriangleIndices = tri; var pin = new ImageBrush(p) { ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, 1, 1) }; RenderOptions.SetBitmapScalingMode(pin, BitmapScalingMode.Linear); RenderOptions.SetCachingHint(pin, CachingHint.Cache);
            var g = new Model3DGroup(); g.Children.Add(new AmbientLight(Colors.White)); g.Children.Add(new GeometryModel3D(m, new DiffuseMaterial(pin)) { BackMaterial = new DiffuseMaterial(pin) });
            var s = new Viewport3D { Width = l, Height = h, ClipToBounds = false, Camera = new OrthographicCamera(new Point3D(l / 2, -h / 2, 100), new Vector3D(0, 0, -1), new Vector3D(0, 1, 0), l) }; s.Children.Add(new ModelVisual3D { Content = g }); return s;
        }
        static double Doux(double x) { x = Math.Max(0, Math.Min(1, x)); return x * x * (3 - 2 * x); }
        // t de 0 (fenetre en place) a 1 (avalee par le Dock) : le bas se resserre d'abord, puis tout glisse le long de la courbe.
        public static void Former(MeshGeometry3D m, Rect r, Point but, double t)
        {
            if (Reglages.Texte("genieeffet", "genie") == "echelle") { Rapetisser(m, r, but, t); return; } double a = Doux(t / .5), b = Doux((t - .22) / .78); b = b * b * .35 + b * .65; double bas = Math.Max(r.Bottom, but.Y), fond = bas + (but.Y - bas) * a, h = r.Height; var p = new Point3DCollection((N + 1) * (C + 1));
            for (int i = 0; i <= N; i++) { double y = Math.Min(fond, r.Top + h * i / N + b * (fond - r.Top)), k = a * Doux((y - r.Top) / Math.Max(1, fond - r.Top)); double g = r.Left + (but.X - Large / 2 - r.Left) * k, d = r.Right + (but.X + Large / 2 - r.Right) * k; for (int j = 0; j <= C; j++) p.Add(new Point3D(g + (d - g) * j / C, -y, 0)); }
            m.Positions = p;
        }
        // « Effet echelle » : la fenetre rapetisse simplement jusqu'a sa place.
        static void Rapetisser(MeshGeometry3D m, Rect r, Point but, double t)
        {
            double k = Doux(t), z = 1 - k * (1 - Large / Math.Max(Large, r.Width)), cx = r.Left + r.Width / 2 + (but.X - r.Left - r.Width / 2) * k, cy = r.Top + r.Height / 2 + (but.Y - r.Top - r.Height / 2) * k; var p = new Point3DCollection((N + 1) * (C + 1)); for (int i = 0; i <= N; i++) for (int j = 0; j <= C; j++) p.Add(new Point3D(cx + ((double)j / C - .5) * r.Width * z, -(cy + ((double)i / N - .5) * r.Height * z), 0)); m.Positions = p;
        }
        void Image(object o, EventArgs a)
        {
            if (fini) return; if (++images < 3) return; // la premiere image doit etre a l'ecran avant de toucher a la vraie fenetre
            if (t0 == DateTime.MinValue) { if (!Paru()) return; if (debut != null) debut(); t0 = DateTime.Now; return; } double t = (DateTime.Now - t0).TotalMilliseconds / Duree; if (t < 1) { Former(maille, de, but, retour ? 1 - t : t); return; }
            fini = true; Former(maille, de, but, retour ? 0 : 1); if (fin != null) fin(); var c = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(retour ? 90 : 20) }; c.Tick += delegate { c.Stop(); Close(); }; c.Start(); if (Reglages.Lire("mesures", false)) Journal.Noter("genie", images + " images en " + (int)(DateTime.Now - t0).TotalMilliseconds + " ms");
        }
        public static BitmapSource Planche(BitmapSource p, Rect ou, Point but)
        {
            var g = new UniformGrid2(); foreach (double t in new[] { 0, .15, .3, .45, .6, .75, .88, 1 }) { var m = new MeshGeometry3D(); var v = Scene(p, 1366, 768, m); Former(m, ou, but, t); g.Ajouter(Dessin.Rendu(v, 1366, 768)); } return g.Finir();
        }
        class UniformGrid2 { readonly List<BitmapSource> l = new List<BitmapSource>(); public void Ajouter(BitmapSource b) { l.Add(b); } public BitmapSource Finir() { var v = new DrawingVisual(); using (var d = v.RenderOpen()) { d.DrawRectangle(Dessin.B("#4A5FB8"), null, new Rect(0, 0, 1366, 1536)); for (int i = 0; i < l.Count; i++) d.DrawImage(l[i], new Rect(i % 2 * 683, i / 2 * 384, 676, 380)); } var r = new RenderTargetBitmap(1366, 1536, 96, 96, PixelFormats.Pbgra32); r.Render(v); return r; } }
    }
}
