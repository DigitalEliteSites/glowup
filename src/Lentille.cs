// GlowUp, Liquid Glass : le verre plie ce qu'il y a derriere lui, et le suit quand ca bouge. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace GlowUp
{
    // Une plaque de verre. Sa forme est calculee une seule fois (ou chaque point du bord regarde, combien de lumiere il recoit),
    // puis appliquee a chaque nouvelle image du fond : c'est ce qui permet de suivre une video sans fatiguer le PC.
    class Lentille
    {
        struct Point { public int O; public float X, Y, Dx, Dy, Nx, Ny, Net, Lueur, Filet, A, Sa; }
        const int M = Verre.Marge; static readonly float[] courbe = Courber();
        public readonly int L, H; public readonly byte[] Px; readonly double X, Y, Lv, Hv;
        readonly double voile; readonly Point[] bord; readonly int[] debut, fin; [ThreadStatic] static float[] ligne;

        // Ce que le verre devie, du bord (0) a la fin du biseau (1) : bord bombe en « carre arrondi », indice 1,5, loi de Snell.
        static float[] Courber()
        {
            var c = new float[257]; for (int i = 0; i <= 256; i++)
            {
                double x = Math.Max(.0005, i / 256.0), q = 1 - Math.Pow(1 - x, 4), haut = Math.Pow(q, .25), pente = Math.Pow(1 - x, 3) * Math.Pow(q, -.75) * .9, a = Math.Atan(pente), b = Math.Asin(Math.Sin(a) / 1.5);
                c[i] = (float)(Math.Tan(a - b) * (.9 * haut + .9));
            } return c;
        }

        public Lentille(Zone z, double x, double y, double l, double h, double r, double v, double ombre)
        {
            X = x; Y = y; Lv = l; Hv = h; voile = v; L = (int)Math.Ceiling(l) + 2 * M; H = (int)Math.Ceiling(h) + 2 * M; r = Math.Min(r, Math.Min(l, h) / 2); Px = new byte[L * H * 4]; debut = new int[H]; fin = new int[H];
            // Plus la plaque est grande, plus le verre est epais et plus il plie : c'est ainsi qu'Apple le decrit.
            double biseau = Biseau(l, h); var rangs = new List<Point>[H];
            Parallel.For(0, H, j =>
            {
                var p = new List<Point>(); debut[j] = -1; for (int i = 0; i < L; i++)
                {
                    double ax = i + .5 - M - l / 2, ay = j + .5 - M - h / 2, nx, ny, dist = Verre.Distance(ax, ay, l, h, r, out nx, out ny), d = -dist, a = Math.Max(0, Math.Min(1, d + .5)), sa = 0; int o = (j * L + i) * 4;
                    if (a < 1)
                    {
                        double qx, qy, e = Verre.Distance(ax, ay - 4, l, h, r, out qx, out qy) / (M - 4.0); e = 1 - (e + .35) / 1.35; e = e < 0 ? 0 : e > 1 ? 1 : e;
                        sa = e * e * (3 - 2 * e) * ombre; if (dist > 0 && dist < 1.4) sa += .16 * (1.4 - dist) / 1.4; if (a <= 0) { Px[o + 3] = (byte)(Math.Min(1, sa) * 255); continue; }
                    }
                    if (d >= biseau) { if (debut[j] < 0) debut[j] = i; fin[j] = i + 1; continue; }
                    double u = Math.Max(0, d / biseau), dev = courbe[(int)(u * 256)] * biseau, t = 1 - u, filet = Math.Max(0, 1 - Math.Abs(d - .85) / .95);
                    p.Add(new Point { O = o, X = (float)(ax + l / 2), Y = (float)(ay + h / 2), Dx = (float)(nx * dev), Dy = (float)(ny * dev), Nx = (float)nx, Ny = (float)ny, Net = (float)Math.Min(1, t * t * 1.5), Lueur = (float)(t * t * t), Filet = (float)filet, A = (float)a, Sa = (float)Math.Min(1, sa) });
                } rangs[j] = p;
            }); bord = rangs.SelectMany(p => p).ToArray();
        }

        public static double Biseau(double l, double h) { double p = Math.Min(l, h); return Math.Min(p / 2, Math.Max(11, Math.Min(26, 9 + p * .075))); }
        // Plus le fond est clair, plus la teinte monte ; le curseur « Liquid Glass » decale le tout.
        public static double Teinter(Zone z, double x, double y, double l, double h, double voile)
        {
            double k = Verre.Opacite, clair = z.Clarte(x, y, l, h), mv = k <= .5 ? .26 + k * 1.08 : .8 + (k - .5) * 2.1, t = Math.Max(voile * mv, clair < .02 ? 0 : (1 - (.62 - .22 * k) / clair) * (.75 + .4 * k)); return Math.Max(0, Math.Min(.55 + .37 * k, t));
        }
        public static double Vivacite { get { return 1.55 - .45 * Verre.Opacite; } }
        public static double Seuil(double voile) { return (voile >= .3 ? 92 : voile >= .15 ? 112 : 999) * (1.25 - .5 * Verre.Opacite); }

        public void Rendre(Zone z)
        {
            double ta = Teinter(z, X, Y, Lv, Hv, voile), sat = Vivacite, reste = 1 - .88 * ta, seuil = Seuil(voile); float fa = (float)(sat * reste), fb = (float)((1 - sat) * reste + .10 * ta), fc = (float)(14 * ta + 5); var frein = new float[256];
            for (int g = 0; g < 256; g++) { double gt = g * (1 - ta) + (g * .22 + 14) * ta; frein[g] = (float)(gt > seuil ? (seuil + (gt - seuil) * .3) / gt : 1); }
            int s = z.S, lp = z.Lp, hp = z.Hp; byte[] flou = z.Px, net = z.Net ?? z.Px; int ln = z.Net == null ? lp : z.L, hn = z.Net == null ? hp : z.H, sn = z.Net == null ? s : 1; float pas = 1f / s, px0 = (float)((X - z.X) / s - .5), py0 = (float)((Y - z.Y) / s - .5), nx0 = (float)((X - z.X) / sn - .5), ny0 = (float)((Y - z.Y) / sn - .5);
            // l'interieur : tout droit, ligne par ligne
            Parallel.For(0, H, j =>
            {
                int a = debut[j], b = fin[j]; if (a < 0) return; var q = ligne; if (q == null || q.Length < lp * 3 + 3) ligne = q = new float[lp * 3 + 3];
                float y = py0 + (j + .5f - M) * pas; y = y < 0 ? 0 : y > hp - 1.001f ? Math.Max(0, hp - 1.001f) : y; int y0 = (int)y; float fy = y - y0; int o0 = y0 * lp * 4, o1 = Math.Min(y0 + 1, hp - 1) * lp * 4; float x = px0 + (a + .5f - M) * pas, xm = Math.Max(0, lp - 1.001f);
                int ia = Math.Max(0, (int)x), ib = Math.Min(lp - 1, (int)(px0 + (b + .5f - M) * pas) + 1); for (int i = ia; i <= ib; i++) for (int c = 0; c < 3; c++) q[i * 3 + c] = flou[o0 + i * 4 + c] * (1 - fy) + flou[o1 + i * 4 + c] * fy;
                float blanc = .05f * (1 - (j - M) / (float)Hv); int o = (j * L + a) * 4; for (int i = a; i < b; i++, x += pas, o += 4)
                {
                    float xx = x < 0 ? 0 : x > xm ? xm : x; int i0 = (int)xx, i1 = Math.Min(i0 + 1, lp - 1) * 3; float fx = xx - i0; i0 *= 3; float cb = q[i0] + (q[i1] - q[i0]) * fx, cg = q[i0 + 1] + (q[i1 + 1] - q[i0 + 1]) * fx, cr = q[i0 + 2] + (q[i1 + 2] - q[i0 + 2]) * fx;
                    float g = .114f * cb + .587f * cg + .299f * cr, m = frein[(int)g], w = fb * g + fc; Px[o] = Octet((fa * cb + w) * m, blanc); Px[o + 1] = Octet((fa * cg + w) * m, blanc); Px[o + 2] = Octet((fa * cr + w) * m, blanc); Px[o + 3] = 255;
                }
            });
            // le bord : la lentille, les couleurs qui se separent un peu, le filet de lumiere
            float lx = (float)Math.Cos(-1.06), ly = (float)Math.Sin(-1.06); const int Lot = 4096; Parallel.For(0, (bord.Length + Lot - 1) / Lot, n =>
            {
                float b = 0, g = 0, r = 0, b2 = 0, g2 = 0, r2 = 0; for (int i = n * Lot, e = Math.Min(bord.Length, i + Lot); i < e; i++)
                {
                    var p = bord[i]; float dx = p.Dx, dy = p.Dy, ux = p.X - dx, uy = p.Y - dy; Tirer(flou, lp, hp, px0 + ux * pas, py0 + uy * pas, ref b, ref g, ref r);
                    if (p.Net > .04f) { float x = nx0 + ux / sn, y = ny0 + uy / sn, ex = dx * .05f, ey = dy * .05f, bb = 0, gg = 0, rr = 0; Tirer(net, ln, hn, x, y, ref b2, ref g2, ref r2); if (dx * dx + dy * dy > 4) { Tirer(net, ln, hn, x + ex, y + ey, ref bb, ref gg, ref r2); Tirer(net, ln, hn, x - ex, y - ey, ref b2, ref gg, ref rr); } b += (b2 - b) * p.Net; g += (g2 - g) * p.Net; r += (r2 - r) * p.Net; }
                    float v = .114f * b + .587f * g + .299f * r, m = frein[(int)v], w = fb * v + fc, cote = p.Nx * lx + p.Ny * ly, lum = cote * cote; if (cote < 0) lum *= .72f; float blanc = p.Filet * (.13f + .74f * lum) + p.Lueur * (.05f + .17f * lum) + .05f * (1 - p.Y / (float)Hv); if (blanc > .93f) blanc = .93f; m *= 1 + p.Lueur * .30f; if (p.Sa > 0) Px[p.O + 3] = (byte)(255 * (p.A + (1 - p.A) * p.Sa)); else Px[p.O + 3] = 255;
                    Px[p.O] = (byte)(Octet((fa * b + w) * m, blanc) * p.A); Px[p.O + 1] = (byte)(Octet((fa * g + w) * m, blanc) * p.A); Px[p.O + 2] = (byte)(Octet((fa * r + w) * m, blanc) * p.A);
                }
            });
        }
        static byte Octet(float v, float blanc) { v += (255 - v) * blanc; return v <= 0 ? (byte)0 : v >= 255 ? (byte)255 : (byte)v; }
        static void Tirer(byte[] s, int l, int h, float x, float y, ref float b, ref float g, ref float r)
        {
            if (x > l - 1.001f) x = l - 1.001f; if (y > h - 1.001f) y = h - 1.001f; if (x < 0) x = 0; if (y < 0) y = 0; int i = (int)x, j = (int)y, o = (j * l + i) * 4, p = l > 1 ? 4 : 0, q = h > 1 ? l * 4 : 0; float u = x - i, v = y - j, a0 = (1 - u) * (1 - v), a1 = u * (1 - v), a2 = (1 - u) * v, a3 = u * v; int o1 = o + p, o2 = o + q, o3 = o2 + p;
            b = s[o] * a0 + s[o1] * a1 + s[o2] * a2 + s[o3] * a3; g = s[o + 1] * a0 + s[o1 + 1] * a1 + s[o2 + 1] * a2 + s[o3 + 1] * a3; r = s[o + 2] * a0 + s[o1 + 2] * a1 + s[o2 + 2] * a2 + s[o3 + 2] * a3;
        }
        public BitmapSource Fixe() { var s = BitmapSource.Create(L, H, 96, 96, PixelFormats.Pbgra32, null, Px, L * 4); s.Freeze(); return s; }
    }

    // Pour les essais : le meme verre a trois transparences, sur du texte, des couleurs et du blanc. GlowUp.exe --apercu-verre fichier.png [image de fond]
    static class Echantillon
    {
        public static BitmapSource Apercu(string f, bool nu = false)
        {
            const int L = 1320, H = 620; var fond = new Canvas { Width = L, Height = H, Background = Brushes.White }; if (f != null) fond.Children.Add(new Image { Source = new BitmapImage(new Uri(f)), Width = L, Height = H, Stretch = Stretch.UniformToFill });
            for (int k = 0; k < 3; k++)
            {
                double x = k * 440; if (f == null)
                {
                    var c = new Border { Width = 220, Height = H, Background = Dessin.B("#1B1D22") }; Canvas.SetLeft(c, x); fond.Children.Add(c); string[] t = { "#FF3B30", "#FF9500", "#34C759", "#0A84FF", "#AF52DE" }; for (int n = 0; n < 5; n++) { var o = new System.Windows.Shapes.Ellipse { Width = 74, Height = 74, Fill = Dessin.B(t[n]) }; Canvas.SetLeft(o, x + 20 + n * 82); Canvas.SetTop(o, 176); fond.Children.Add(o); }
                    for (int n = 0; n < 34; n++) { var m = new TextBlock { Text = "Le verre plie les mots qui passent dessous, puis les remet droits en son milieu", FontFamily = Police.Texte, FontSize = 13, Width = 420, Foreground = Brushes.Gray, TextWrapping = TextWrapping.NoWrap }; Canvas.SetLeft(m, x + 8); Canvas.SetTop(m, 6 + n * 18); if (n < 9 || n > 13) fond.Children.Add(m); }
                }
            }
            var b = Dessin.Rendu(fond, L, H); if (nu) return b; var px = new byte[L * H * 4]; new FormatConvertedBitmap(b, PixelFormats.Bgr32, null, 0).CopyPixels(px, L * 4, 0); var g = new Canvas { Width = L, Height = H }; g.Children.Add(new Image { Source = b, Width = L, Height = H }); TextElement(g);
            for (int k = 0; k < 3; k++)
            {
                double x = k * 440, avant = Verre.Opacite; Verre.Opacite = k / 2.0; try { foreach (var p in new[] { new[] { 24, 26, 392, 56, 28, .34, 14 }, new[] { 24, 104, 138, 64, 32, .16, 7 }, new[] { 176, 104, 64, 64, 32, .16, 7 }, new[] { 24, 190, 392, 72, 24, .10, 8 }, new[] { 24, 290, 210, 300, 13, .46, 14 }, new[] { 254, 290, 162, 162, 26, .12, 9 }, new[] { 254, 470, 162, 120, 30, .16, 7 } })
                {
                    var z = new Zone { X = 0, Y = 0, L = L, H = H, Px = (byte[])px.Clone() }; Verre.Flouter(z, (int)p[6]); var v = Verre.Plaque(Verre.Cuire(z, x + p[0], p[1], p[2], p[3], p[4], p[5], .35)); Canvas.SetLeft(v, x + p[0]); Canvas.SetTop(v, p[1]); g.Children.Add(v);
                    var m = new TextBlock { Text = new[] { "Transparent", "Moyen", "Teinté" }[k] + (p[3] > 200 ? "\nMenu\nOuvrir\nRenommer\nCopier" : ""), FontSize = p[3] > 200 ? 13 : 15, LineHeight = 26, Foreground = Brushes.White }; Canvas.SetLeft(m, x + p[0] + 18); Canvas.SetTop(m, p[1] + 16); if (p[2] > 100) g.Children.Add(m);
                } } finally { Verre.Opacite = avant; }
            }
            return Dessin.Rendu(g, L, H);
        }
        // Des plaques de toutes les tailles, ouvertes et fermees sans arret pendant « s » secondes. « casse » : on tue la loupe au milieu, trois fois.
        public static void Malmener(string f, int s, bool casse)
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; var al = new Random(7); var t0 = System.Diagnostics.Stopwatch.StartNew(); Window w = null; int ouvertes = 0, tues = 0; var j = new List<string>(); var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(420) }; app.DispatcherUnhandledException += delegate(object o, DispatcherUnhandledExceptionEventArgs e) { j.Add("EXCEPTION " + e.Exception); e.Handled = true; };
            t.Tick += delegate
            {
                if (t0.Elapsed.TotalSeconds > s) { t.Stop(); if (w != null) w.Close(); var p = System.Diagnostics.Process.GetCurrentProcess(); j.Add("plaques " + ouvertes + ", captures " + Direct.Relevees + ", images " + Direct.Images + ", " + Direct.Etat); j.Add("processeur " + Math.Round(p.TotalProcessorTime.TotalSeconds / t0.Elapsed.TotalSeconds * 100, 1) + " % d'un coeur, memoire " + p.PrivateMemorySize64 / 1048576 + " Mo"); System.IO.File.WriteAllLines(f, j); app.Shutdown(); return; }
                if (casse && t0.Elapsed.TotalSeconds > (tues + 1) * s / 4.0) { tues++; var moi = System.Diagnostics.Process.GetCurrentProcess(); foreach (var q in System.Diagnostics.Process.GetProcessesByName(moi.ProcessName)) if (q.Id != moi.Id && q.StartTime > moi.StartTime) { q.Kill(); j.Add("loupe tuee a " + Math.Round(t0.Elapsed.TotalSeconds, 1) + " s ; " + Direct.Etat); } }
                if (w == null || al.Next(3) == 0) { if (w != null) w.Close(); w = new Window(); Ui.Preparer(w, true); w.Title = "Essai Aura verre"; w.ShowActivated = false; w.IsHitTestVisible = false; w.Left = al.Next(0, 500); w.Top = al.Next(30, 200); w.Width = 720; w.Height = 560; w.Content = new Grid(); w.Show(); }
                int l = al.Next(60, 680), h = al.Next(40, 520); var z = Verre.Ecran((int)w.Left, (int)w.Top, 720, 560, al.Next(2) == 0 ? 14 : 7); var g = new Grid { Margin = new Thickness(Verre.Marge) }; g.Children.Add(Verre.Plaque(Verre.Cuire(z, w.Left + Verre.Marge, w.Top + Verre.Marge, l, h, 28, .34, .4))); w.Content = g; ouvertes++;
            }; t.Start(); app.Run();
        }
        // Une fenetre de « n » tuiles (1 = une seule grande plaque) posee « s » secondes : combien ca coute, et a qui.
        public static void Mesurer(string f, int s, int n)
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; var w = new Window(); Ui.Preparer(w, true); w.Title = "Essai Aura mesure"; w.ShowActivated = false; w.IsHitTestVisible = false; w.Left = 500; w.Top = 40; w.Width = n == 1 ? 712 : 372; w.Height = n == 1 ? 560 : 700; int l = (int)w.Width - 32, h = (int)w.Height - 32; var z = Verre.Ecran(500, 40, (int)w.Width, (int)w.Height, n == 1 ? 14 : 7); var g = new Grid { Margin = new Thickness(16) };
            if (n == 1) g.Children.Add(Verre.Plaque(Verre.Cuire(z, 516, 56, l, h, 28, .34, .4))); else for (int k = 0; k < n; k++) { int x = k % 4 * 82, y = k / 4 * 82; var c = new Grid { Width = 70, Height = 70, Margin = new Thickness(x, y, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top }; c.Children.Add(Verre.Plaque(Verre.Cuire(z, 516 + x, 56 + y, 70, 70, 35, .16, .3))); g.Children.Add(c); }
            w.Content = g; w.Show(); var p = System.Diagnostics.Process.GetCurrentProcess(); var a0 = new Dictionary<int, double>(); double tot = 0; int im = 0, re = 0; double at = 0; uint ui = Direct.GetCurrentThreadId(); var ch = new System.Diagnostics.Stopwatch(); var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.5) }; t.Tick += delegate
            {
                p.Refresh(); if (!ch.IsRunning) { foreach (System.Diagnostics.ProcessThread x in p.Threads) try { a0[x.Id] = x.TotalProcessorTime.TotalMilliseconds; } catch (Exception) { } tot = p.TotalProcessorTime.TotalMilliseconds; im = Direct.Images; re = Direct.Relevees; at = Direct.Attente; ch.Start(); t.Interval = TimeSpan.FromSeconds(s); return; }
                t.Stop(); double d = ch.Elapsed.TotalMilliseconds; var j = new List<string> { "tuiles " + n + " : captures " + Math.Round((Direct.Relevees - re) / d * 1000, 1) + "/s, images " + Math.Round((Direct.Images - im) / d * 1000, 1) + "/s, attente par capture " + Math.Round((Direct.Attente - at) / Math.Max(1, Direct.Relevees - re), 1) + " ms, total " + Math.Round((p.TotalProcessorTime.TotalMilliseconds - tot) / d * 100, 1) + " % d'un coeur" };
                foreach (System.Diagnostics.ProcessThread x in p.Threads) try { double q = x.TotalProcessorTime.TotalMilliseconds - (a0.ContainsKey(x.Id) ? a0[x.Id] : 0); if (q / d > .004) j.Add("   " + (x.Id == ui ? "fenetre" : x.Id == Direct.Numero ? "verre" : "fil " + x.Id) + " " + Math.Round(q / d * 100, 1) + " %"); } catch (Exception) { }
                foreach (var q in System.Diagnostics.Process.GetProcessesByName(p.ProcessName)) if (q.Id != p.Id) j.Add("   loupe " + Math.Round(q.TotalProcessorTime.TotalMilliseconds) + " ms depuis son lancement, " + q.PrivateMemorySize64 / 1048576 + " Mo"); System.IO.File.WriteAllLines(f, j); w.Close(); app.Shutdown();
            }; t.Start(); app.Run();
        }
        // Le meme tableau pose a l'ecran avec du verre en direct, photographie a l'ecran (la carte graphique ne se photographie pas autrement). « o » : 0 transparent, .5, 1 teinte.
        public static void Montrer(string f, double o, bool bouge)
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; Verre.Opacite = o; const int L = 1320, H = 620; var fond = new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, ShowActivated = false, Topmost = true, Left = 20, Top = 40, Width = L, Height = H, Title = "Essai Aura fond" };
            var im = new Image { Source = Apercu(null, true), Stretch = Stretch.None, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top }; fond.Content = new Grid { Children = { im }, ClipToBounds = true }; fond.Show(); var w = new Window(); Ui.Preparer(w, true); w.Title = "Essai Aura verre"; w.ShowActivated = false; w.IsHitTestVisible = false; w.Left = 20; w.Top = 40; w.Width = 440; w.Height = H; var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) }; int n = 0; t.Tick += delegate
            {
                n++; if (n == 1) { var z = Verre.Ecran(20, 40, 440, H, 12); var g = new Canvas(); foreach (var p in new[] { new[] { 24, 26, 392, 56, 28, .34 }, new[] { 24, 104, 138, 64, 32, .16 }, new[] { 176, 104, 64, 64, 32, .16 }, new[] { 24, 190, 392, 72, 24, .10 }, new[] { 24, 290, 210, 300, 13, .46 }, new[] { 254, 290, 162, 162, 26, .12 }, new[] { 254, 470, 162, 120, 30, .16 } }) { var v = Verre.Plaque(Verre.Cuire(z, 20 + p[0], 40 + p[1], p[2], p[3], p[4], p[5], .35)); Canvas.SetLeft(v, p[0]); Canvas.SetTop(v, p[1]); g.Children.Add(v); } w.Content = g; w.Show(); if (bouge) im.RenderTransform = new TranslateTransform(-190, 0); }
                if (n == 5) { t.Stop(); using (var b = new System.Drawing.Bitmap(440, H)) { using (var gr = System.Drawing.Graphics.FromImage(b)) gr.CopyFromScreen(20, 40, 0, 0, b.Size); b.Save(f); } System.IO.File.WriteAllText(f + ".txt", "images " + Direct.Images + ", captures " + Direct.Relevees + ", " + Direct.Etat + ", possible " + Direct.Possible); app.Shutdown(); }
            }; t.Start(); app.Run();
        }
        // Ouvre et ferme « n » fois le centre de controle ou la recherche : images par seconde pendant l'ouverture, plus long arret, memoire.
        public static void Ouvertures(string f, int n, string quoi)
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; Applis.Lire(null); var j = new List<string>(); var ch = System.Diagnostics.Stopwatch.StartNew(); TimeSpan der = TimeSpan.Zero; double avant = 0, trou = 0; int im = 0, k = 0; bool compte = false; Action ouvrir = quoi == "recherche" ? new Action(Spotlight.Basculer) : Centre.Basculer;
            CompositionTarget.Rendering += delegate(object o, EventArgs e) { var t = ((RenderingEventArgs)e).RenderingTime; if (t == der || !compte) return; der = t; double q = ch.Elapsed.TotalMilliseconds; if (im++ > 0) trou = Math.Max(trou, q - avant); avant = q; };
            var tic = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) }; int etape = 0; double debut = 0; tic.Tick += delegate
            {
                tic.Stop(); if (etape == 0) { im = 0; trou = 0; compte = true; debut = ch.Elapsed.TotalMilliseconds; ouvrir(); j.Add("ouverture en " + Math.Round(ch.Elapsed.TotalMilliseconds - debut) + " ms de preparation"); etape = 1; tic.Interval = TimeSpan.FromMilliseconds(750); }
                else if (etape == 1) { compte = false; j[j.Count - 1] += ", " + Math.Round(im / (ch.Elapsed.TotalMilliseconds - debut) * 1000) + " images/s, plus long arret " + Math.Round(trou) + " ms"; ouvrir(); etape = 0; tic.Interval = TimeSpan.FromMilliseconds(700); if (++k == 2 || k == n) { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); var p = System.Diagnostics.Process.GetCurrentProcess(); j.Add("   memoire " + p.PrivateMemorySize64 / 1048576 + " Mo, poignees " + p.HandleCount + ", dont geree " + GC.GetTotalMemory(true) / 1048576 + " Mo"); } if (k == n) { System.IO.File.WriteAllLines(f, j); app.Shutdown(); return; } }
                tic.Start();
            }; tic.Start(); app.Run();
        }
        static void TextElement(Canvas g) { System.Windows.Documents.TextElement.SetFontFamily(g, Police.Texte); }
    }
}
