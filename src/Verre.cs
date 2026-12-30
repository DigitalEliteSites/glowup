// GlowUp, fondations visuelles : police, moteur de verre « Liquid Glass », symboles, icones en carre arrondi. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using D = System.Drawing;

namespace GlowUp
{
    static class Police
    {
        static readonly string Dossier = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "polices") + "\\";
        public static readonly FontFamily Texte = Charger("Inter"), Titre = Charger("Inter Display");
        static FontFamily Charger(string n)
        {
            const string secours = "Segoe UI Variable Text, Segoe UI";
            return File.Exists(Dossier + "Inter-Regular.ttf") ? new FontFamily(new Uri(Dossier), "./#" + n + ", " + secours) : new FontFamily(secours);
        }
    }

    // Une portion d'ecran (ou de fond d'ecran), nette puis floutee, dans laquelle le verre puise ses couleurs.
    class Zone
    {
        // Px : version floutee, reduite « S » fois quand le flou est grand (on n'y voit rien et c'est bien plus rapide) ; Net : version nette, pour le bord du verre.
        public int X, Y, L, H, S = 1; public byte[] Px, Net, Petit, Brouillon; public bool Vive; public object Scene; public int Flou; public readonly int Ne = Environment.TickCount;
        public int Lp { get { return (L + S - 1) / S; } } public int Hp { get { return (H + S - 1) / S; } }
        public void Lire(double x, double y, double[] c)
        {
            int lp = Lp, hp = Hp; x = (x - X) / S - .5; y = (y - Y) / S - .5; if (x > lp - 1.001) x = lp - 1.001; if (y > hp - 1.001) y = hp - 1.001; if (x < 0) x = 0; if (y < 0) y = 0;
            int i = (int)x, j = (int)y; double u = x - i, v = y - j; int o = (j * lp + i) * 4, p = lp > 1 ? 4 : 0, q = hp > 1 ? lp * 4 : 0;
            for (int k = 0; k < 3; k++) c[k] = (Px[o + k] * (1 - u) + Px[o + p + k] * u) * (1 - v) + (Px[o + q + k] * (1 - u) + Px[o + q + p + k] * u) * v;
        }
        public double Clarte(double x, double y, double l, double h)
        {
            double s = 0; int n = 0; var c = new double[3];
            for (double j = y + 4; j < y + h; j += 8) for (double i = x + 4; i < x + l; i += 8) { Lire(i, j, c); s += .114 * c[0] + .587 * c[1] + .299 * c[2]; n++; }
            return n == 0 ? .3 : s / n / 255;
        }
    }

    static class Verre
    {
        public const int Marge = 16;

        // Une fenetre a nous qui va laisser sa place : elle ne doit pas se retrouver dans le verre de celle qui la remplace.
        [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr h, uint a); [DllImport("dwmapi.dll")] static extern int DwmFlush();
        public static void Effacer(Window w) { var h = new System.Windows.Interop.WindowInteropHelper(w).Handle; if (h != IntPtr.Zero && SetWindowDisplayAffinity(h, 0x11)) { DwmFlush(); DwmFlush(); } }
        public static void Rendre(Window w) { var h = new System.Windows.Interop.WindowInteropHelper(w).Handle; if (h != IntPtr.Zero) SetWindowDisplayAffinity(h, 0); }
        public static Zone Ecran(int x, int y, int l, int h, int flou)
        {
            using (var b = new D.Bitmap(l, h, D.Imaging.PixelFormat.Format32bppRgb))
            {
                using (var g = D.Graphics.FromImage(b)) g.CopyFromScreen(x, y, 0, 0, new D.Size(l, h));
                var d = b.LockBits(new D.Rectangle(0, 0, l, h), D.Imaging.ImageLockMode.ReadOnly, D.Imaging.PixelFormat.Format32bppRgb);
                var z = new Zone { X = x, Y = y, L = l, H = h, Px = new byte[l * h * 4], Vive = true };
                try { for (int j = 0; j < h; j++) Marshal.Copy(d.Scan0 + j * d.Stride, z.Px, j * l * 4, l * 4); } finally { b.UnlockBits(d); }
                Flouter(z, flou); return z;
            }
        }

        public static Zone Papier(int x, int y, int l, int h, int flou)
        {
            int le = (int)SystemParameters.PrimaryScreenWidth, he = (int)SystemParameters.PrimaryScreenHeight;
            x = Math.Max(0, Math.Min(le - 2, x)); y = Math.Max(0, Math.Min(he - 2, y)); l = Math.Min(l, le - x); h = Math.Min(h, he - y);
            var z = new Zone { X = x, Y = y, L = l, H = h, Px = new byte[l * h * 4] }; var s = Dessin.ImageFond(le) as BitmapSource;
            if (s == null) { for (int i = 0; i < z.Px.Length; i++) z.Px[i] = 60; return z; }
            if (s.Format != PixelFormats.Bgr32) s = new FormatConvertedBitmap(s, PixelFormats.Bgr32, null, 0);
            int dy = Math.Max(0, (s.PixelHeight - he) / 2); h = Math.Min(h, s.PixelHeight - dy - y); l = Math.Min(l, s.PixelWidth - x);
            s.CopyPixels(new Int32Rect(x, y + dy, l, h), z.Px, z.L * 4, 0); Flouter(z, flou); return z;
        }

        // La transparence du verre, de 0 (transparent) a 1 (teinte), comme le curseur « Liquid Glass » de macOS 27.
        static double opacite = -1; public static double Opacite { get { if (opacite < 0) { int v; opacite = int.TryParse(Reglages.Texte("verre", "50"), out v) ? Math.Max(0, Math.Min(100, v)) / 100.0 : .5; } return opacite; } set { opacite = Math.Max(0, Math.Min(1, value)); } }

        // Trois passages de moyenne glissante : tres proche d'un flou gaussien, et rapide. Un grand flou se fait sur une image reduite.
        public static void Flouter(Zone z, int r)
        {
            z.Flou = r; if (r < 1) return; if (r > 3) { double k = Opacite; r = Math.Max(1, (int)Math.Round(r * (k <= .5 ? .22 + k * .86 : .65 + (k - .5) * 1.7))); z.Net = z.Px; }
            int s = r >= 9 ? 4 : r >= 4 ? 3 : z.Vive ? 2 : 1; if (s > 1) Reduire(z, s); else if (z.Net != null) { if (z.Petit == null || z.Petit.Length != z.Px.Length) z.Petit = new byte[z.Px.Length]; Buffer.BlockCopy(z.Px, 0, z.Petit, 0, z.Px.Length); z.Px = z.Petit; } r = Math.Max(1, (int)Math.Round((double)r / s));
            int l = z.Lp, h = z.Hp; var a = z.Px; if (z.Brouillon == null || z.Brouillon.Length != a.Length) z.Brouillon = new byte[a.Length]; var b = z.Brouillon; for (int p = 0; p < 3; p++) { Passe(a, b, l, h, 4, l * 4, r); Passe(b, a, h, l, l * 4, 4, r); }
        }
        static void Reduire(Zone z, int s)
        {
            var n = z.Px; int l = z.L, h = z.H; z.S = s; int lp = z.Lp, hp = z.Hp; if (z.Petit == null || z.Petit.Length != lp * hp * 4) z.Petit = new byte[lp * hp * 4]; var d = z.Petit; Lignes(hp, l * h > 500000, j =>
            {
                for (int i = 0; i < lp; i++) { int b = 0, g = 0, r = 0, c = 0, xe = Math.Min(l, (i + 1) * s), ye = Math.Min(h, (j + 1) * s); for (int y = j * s; y < ye; y++) for (int x = i * s, o = (y * l + x) * 4; x < xe; x++, o += 4) { b += n[o]; g += n[o + 1]; r += n[o + 2]; c++; } int q = (j * lp + i) * 4; d[q] = (byte)(b / c); d[q + 1] = (byte)(g / c); d[q + 2] = (byte)(r / c); }
            }); z.Px = d;
        }
        // Petite image : un seul fil suffit, reveiller les autres couterait plus que le travail.
        static void Lignes(int n, bool grand, Action<int> a) { if (grand) System.Threading.Tasks.Parallel.For(0, n, a); else for (int j = 0; j < n; j++) a(j); }
        static void Passe(byte[] s, byte[] d, int n, int lignes, int pas, int saut, int r)
        {
            int t = 2 * r + 1; Lignes(lignes, n * lignes > 60000, j =>
            {
                for (int k = 0; k < 3; k++)
                {
                    int o = j * saut + k, somme = s[o] * (r + 1);
                    for (int i = 1; i <= r; i++) somme += s[o + Math.Min(i, n - 1) * pas];
                    for (int i = 0; i < n; i++)
                    {
                        d[o + i * pas] = (byte)(somme / t);
                        somme += s[o + Math.Min(i + r + 1, n - 1) * pas] - s[o + Math.Max(i - r, 0) * pas];
                    }
                }
            });
        }

        // Le verre : voir Lentille.cs. L'image rendue deborde de « Marge » pixels de chaque cote (pour l'ombre). « voile » : opacite minimale de la teinte.
        // Taille dans l'ecran (Zone.Vive), il suit ensuite ce qui bouge derriere lui ; taille dans le fond d'ecran, il est fixe.
        public static BitmapSource Cuire(Zone z, double x, double y, double l, double h, double r, double voile, double ombre)
        {
            if (z.Vive && Direct.Possible) return Direct.Preparer(z, x, y, l, h, r, voile, ombre); var v = new Lentille(z, x, y, l, h, r, voile, ombre); v.Rendre(z); return v.Fixe();
        }

        // Distance signee au bord d'un rectangle arrondi (negative dedans) et direction vers l'exterieur.
        public static double Distance(double x, double y, double l, double h, double r, out double nx, out double ny)
        {
            double qx = Math.Abs(x) - (l / 2 - r), qy = Math.Abs(y) - (h / 2 - r), sx = x < 0 ? -1 : 1, sy = y < 0 ? -1 : 1;
            if (qx > 0 && qy > 0) { double n = Math.Sqrt(qx * qx + qy * qy); nx = sx * qx / n; ny = sy * qy / n; return n - r; }
            if (qx > qy) { nx = sx; ny = 0; return qx - r; }
            nx = 0; ny = sy; return qy - r;
        }

        public static Image Plaque(BitmapSource b) { var i = new Image { Source = b, Width = b.PixelWidth, Height = b.PixelHeight, Margin = new Thickness(-Marge, -Marge, -Marge, -Marge - Direct.Dessous(b)), Stretch = Stretch.None, IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top }; Direct.Brancher(i); return i; }

        // Contour a courbure continue (« squircle »), comme les icones du Mac.
        public static StreamGeometry Carre(double x, double y, double t)
        {
            var g = new StreamGeometry(); double c = t / 2;
            using (var s = g.Open())
                for (int i = 0; i <= 96; i++)
                {
                    double a = i * Math.PI / 48, u = Math.Cos(a), v = Math.Sin(a); const double n = 2 / 5.0;
                    var p = new Point(x + c + c * Math.Sign(u) * Math.Pow(Math.Abs(u), n), y + c + c * Math.Sign(v) * Math.Pow(Math.Abs(v), n));
                    if (i == 0) s.BeginFigure(p, true, true); else s.LineTo(p, true, true);
                }
            g.Freeze(); return g;
        }
    }

    // Symboles dessines sur une grille de 24 : (trace, epaisseur) ; epaisseur 0 = forme pleine, negative = forme pleine a 45 % d'opacite.
    class Sym : FrameworkElement
    {
        static readonly Dictionary<string, object[]> T = new Dictionary<string, object[]> {
            { "ouvrir", new object[] { "M 10.6,4.6 H 6.4 A 2.4,2.4 0 0 0 4,7 V 17.6 A 2.4,2.4 0 0 0 6.4,20 H 17 A 2.4,2.4 0 0 0 19.4,17.6 V 13.4 M 14.4,4 H 20 V 9.6 M 19.6,4.4 L 11.4,12.6", 1.8 } },
            { "bulle", new object[] { "M 5.8,4.6 H 18.2 A 2.6,2.6 0 0 1 20.8,7.2 V 14.2 A 2.6,2.6 0 0 1 18.2,16.8 H 11.2 L 6.8,20.4 V 16.8 H 5.8 A 2.6,2.6 0 0 1 3.2,14.2 V 7.2 A 2.6,2.6 0 0 1 5.8,4.6 Z", 1.7 } },
            { "info", new object[] { "M 12,2.8 A 9.2,9.2 0 1 1 11.99,2.8 Z", 1.7, "M 12,11 V 16.6", 2.0, "M 12,7.4 V 7.5", 2.5 } },
            { "crayon", new object[] { "M 4.4,19.6 L 5.4,15.2 L 15.6,5 A 2.4,2.4 0 0 1 19,8.4 L 8.8,18.6 Z M 13.6,7 L 17,10.4", 1.7 } },
            { "boite", new object[] { "M 4.6,8.4 V 18 A 1.8,1.8 0 0 0 6.4,19.8 H 17.6 A 1.8,1.8 0 0 0 19.4,18 V 8.4 M 3,4.4 H 21 V 8.4 H 3 Z M 9.8,12 H 14.2", 1.7 } },
            { "double", new object[] { "M 9.4,8 H 18.4 A 1.8,1.8 0 0 1 20.2,9.8 V 18.8 A 1.8,1.8 0 0 1 18.4,20.6 H 9.4 A 1.8,1.8 0 0 1 7.6,18.8 V 9.8 A 1.8,1.8 0 0 1 9.4,8 Z M 5.2,16 A 1.6,1.6 0 0 1 3.8,14.4 V 5.6 A 1.8,1.8 0 0 1 5.6,3.8 H 14.4 A 1.6,1.6 0 0 1 16,5.2 M 13.9,11.4 V 17.2 M 11,14.3 H 16.8", 1.6 } },
            { "oeil", new object[] { "M 2.2,12 C 4.6,7.6 8,5.4 12,5.4 C 16,5.4 19.4,7.6 21.8,12 C 19.4,16.4 16,18.6 12,18.6 C 8,18.6 4.6,16.4 2.2,12 Z", 1.7, "M 12,8.9 A 3.1,3.1 0 1 1 11.99,8.9 Z", 0.0 } },
            { "ciseaux", new object[] { "M 6.2,14.6 A 2.8,2.8 0 1 1 6.19,14.6 Z M 17.8,14.6 A 2.8,2.8 0 1 1 17.79,14.6 Z M 7.8,15 L 16.4,3.4 M 16.2,15 L 7.6,3.4", 1.7 } },
            { "invite", new object[] { "M 5,4.2 H 19 A 2.2,2.2 0 0 1 21.2,6.4 V 17.6 A 2.2,2.2 0 0 1 19,19.8 H 5 A 2.2,2.2 0 0 1 2.8,17.6 V 6.4 A 2.2,2.2 0 0 1 5,4.2 Z M 6.8,8.8 L 10,12 L 6.8,15.2 M 12,15.4 H 16.6", 1.7 } },
            { "wifi", new object[] { "M 1.9,9.6 A 14.2,14.2 0 0 1 22.1,9.6", 2.7, "M 5.5,13.3 A 9.2,9.2 0 0 1 18.5,13.3", 2.7, "M 12,19.9 L 8.9,16.8 A 4.4,4.4 0 0 1 15.1,16.8 Z", 0.0 } },
            { "bluetooth", new object[] { "M 6.8,7.4 L 17.2,16.6 L 12,21.4 L 12,2.6 L 17.2,7.4 L 6.8,16.6", 1.9 } },
            { "partage", new object[] { "M 5.3,18.6 A 9.6,9.6 0 1 1 18.7,18.6", 1.8, "M 7.7,16 A 6.1,6.1 0 1 1 16.3,16", 1.8, "M 9.9,13.7 A 2.9,2.9 0 1 1 14.1,13.7", 1.7, "M 12,13.2 L 16.6,21 L 7.4,21 Z", 0.0 } },
            { "apparence", new object[] { "M 12,2.6 A 9.4,9.4 0 1 1 11.99,2.6 Z", 1.9, "M 12,2.6 A 9.4,9.4 0 0 0 12,21.4 L 12,16.6 A 4.6,4.6 0 0 1 12,7.4 Z", 0.0, "M 12,7.4 A 4.6,4.6 0 0 1 12,16.6 Z", 0.0 } },
            { "lune", new object[] { "M 20.6,14.9 A 9.2,9.2 0 1 1 9.4,3.2 A 7.4,7.4 0 0 0 20.6,14.9 Z", 0.0 } },
            { "fenetres", new object[] { "M 1.6,5 h 3.4 v 3.6 h -3.4 Z M 1.6,10.2 h 3.4 v 3.6 h -3.4 Z M 1.6,15.4 h 3.4 v 3.6 h -3.4 Z", 0.0, "M 10.2,5 H 20.4 A 2.2,2.2 0 0 1 22.6,7.2 V 16.8 A 2.2,2.2 0 0 1 20.4,19 H 10.2 A 2.2,2.2 0 0 1 8,16.8 V 7.2 A 2.2,2.2 0 0 1 10.2,5 Z", 1.8 } },
            { "projeter", new object[] { "M 17,6.6 V 5.8 A 2,2 0 0 0 15,3.8 H 4 A 2,2 0 0 0 2,5.8 V 13 A 2,2 0 0 0 4,15 H 5.4", 1.9, "M 9,8.6 H 20 A 2,2 0 0 1 22,10.6 V 18 A 2,2 0 0 1 20,20 H 9 A 2,2 0 0 1 7,18 V 10.6 A 2,2 0 0 1 9,8.6 Z", 1.9 } },
            { "soleil", new object[] { "M 12,7.4 A 4.6,4.6 0 1 1 11.99,7.4 Z", 0.0, "M 12,1.6 V 4 M 12,20 V 22.4 M 1.6,12 H 4 M 20,12 H 22.4 M 4.65,4.65 L 6.35,6.35 M 17.65,17.65 L 19.35,19.35 M 4.65,19.35 L 6.35,17.65 M 17.65,6.35 L 19.35,4.65", 1.9 } },
            { "soleilbas", new object[] { "M 12,7.8 A 4.2,4.2 0 1 1 11.99,7.8 Z", 0.0, "M 12,3 V 3.1 M 12,20.9 V 21 M 3,12 H 3.1 M 20.9,12 H 21 M 5.6,5.6 L 5.7,5.7 M 18.3,18.3 L 18.4,18.4 M 5.6,18.4 L 5.7,18.3 M 18.3,5.7 L 18.4,5.6", 2.0 } },
            { "son0", new object[] { "M 7,8.7 H 10 L 15,4.2 V 19.8 L 10,15.3 H 7 Z", 0.0, "M 7,8.7 H 10 L 15,4.2 V 19.8 L 10,15.3 H 7 Z", 1.4 } },
            { "son", new object[] { "M 2,8.9 H 4.8 L 9.6,4.6 V 19.4 L 4.8,15.1 H 2 Z", 0.0, "M 2,8.9 H 4.8 L 9.6,4.6 V 19.4 L 4.8,15.1 H 2 Z", 1.3, "M 12.9,9.2 A 4.4,4.4 0 0 1 12.9,14.8 M 15.9,6.9 A 8,8 0 0 1 15.9,17.1 M 18.9,4.6 A 11.8,11.8 0 0 1 18.9,19.4", 1.8 } },
            { "hp", new object[] { "M 2,8.9 H 4.8 L 9.6,4.6 V 19.4 L 4.8,15.1 H 2 Z", 0.0, "M 2,8.9 H 4.8 L 9.6,4.6 V 19.4 L 4.8,15.1 H 2 Z", 1.3, "M 12.9,9.2 A 4.4,4.4 0 0 1 12.9,14.8", 1.9, "M 15.9,6.9 A 8,8 0 0 1 15.9,17.1", 1.9, "M 18.9,4.6 A 11.8,11.8 0 0 1 18.9,19.4", 1.9 } },
            { "muet", new object[] { "M 3,8.9 H 6 L 11,4.4 V 19.6 L 6,15.1 H 3 Z", 0.0, "M 15,9.4 L 20.2,14.6 M 20.2,9.4 L 15,14.6", 1.9 } },
            { "sortie", new object[] { "M 6.4,17.7 A 8.6,8.6 0 1 1 17.6,17.7", 1.7, "M 8.4,14.9 A 5.2,5.2 0 1 1 15.6,14.9", 1.7, "M 12,13.4 L 16.8,20.6 H 7.2 Z", 0.0 } },
            { "calcul", new object[] { "M 7.6,2.6 H 16.4 A 2.4,2.4 0 0 1 18.8,5 V 19 A 2.4,2.4 0 0 1 16.4,21.4 H 7.6 A 2.4,2.4 0 0 1 5.2,19 V 5 A 2.4,2.4 0 0 1 7.6,2.6 Z", 1.8, "M 8,5.8 H 16 V 8.8 H 8 Z", 0.0, "M 8.9,12 V 12.1 M 12,12 V 12.1 M 15.1,12 V 12.1 M 8.9,15 V 15.1 M 12,15 V 15.1 M 15.1,15 V 15.1 M 8.9,18 V 18.1 M 12,18 V 18.1 M 15.1,18 V 18.1", 1.9 } },
            { "minuteur", new object[] { "M 12,3 A 9,9 0 1 1 5.4,5.9", 1.9, "M 12,3 V 6.4", 1.9, "M 7.6,8 L 12.6,12.4", 2.2, "M 12,10.6 A 1.6,1.6 0 1 1 11.99,10.6 Z", 0.0 } },
            { "capture", new object[] { "M 3,7.6 V 5.4 A 2.4,2.4 0 0 1 5.4,3 H 7.6 M 16.4,3 H 18.6 A 2.4,2.4 0 0 1 21,5.4 V 7.6 M 21,16.4 V 18.6 A 2.4,2.4 0 0 1 18.6,21 H 16.4 M 7.6,21 H 5.4 A 2.4,2.4 0 0 1 3,18.6 V 16.4", 1.9, "M 12,8.2 A 3.8,3.8 0 1 1 11.99,8.2 Z", 0.0 } },
            { "nocturne", new object[] { "M 12,7.4 A 4.6,4.6 0 1 1 11.99,7.4 Z", 1.8, "M 12,7.4 A 4.6,4.6 0 0 0 12,16.6 Z", 0.0, "M 12,1.8 V 3.8 M 12,20.2 V 22.2 M 1.8,12 H 3.8 M 20.2,12 H 22.2 M 4.8,4.8 L 6.2,6.2 M 17.8,17.8 L 19.2,19.2 M 4.8,19.2 L 6.2,17.8 M 17.8,6.2 L 19.2,4.8", 1.8 } },
            { "cadenas", new object[] { "M 6.6,10.6 H 17.4 A 1.8,1.8 0 0 1 19.2,12.4 V 19 A 1.8,1.8 0 0 1 17.4,20.8 H 6.6 A 1.8,1.8 0 0 1 4.8,19 V 12.4 A 1.8,1.8 0 0 1 6.6,10.6 Z", 0.0, "M 8,10.4 V 7.4 A 4,4 0 0 1 16,7.4 V 10.4", 2.0 } },
            { "grille", new object[] { "M 4.4,3.4 H 9 A 1,1 0 0 1 10,4.4 V 9 A 1,1 0 0 1 9,10 H 4.4 A 1,1 0 0 1 3.4,9 V 4.4 A 1,1 0 0 1 4.4,3.4 Z M 15,3.4 H 19.6 A 1,1 0 0 1 20.6,4.4 V 9 A 1,1 0 0 1 19.6,10 H 15 A 1,1 0 0 1 14,9 V 4.4 A 1,1 0 0 1 15,3.4 Z M 4.4,14 H 9 A 1,1 0 0 1 10,15 V 19.6 A 1,1 0 0 1 9,20.6 H 4.4 A 1,1 0 0 1 3.4,19.6 V 15 A 1,1 0 0 1 4.4,14 Z M 15,14 H 19.6 A 1,1 0 0 1 20.6,15 V 19.6 A 1,1 0 0 1 19.6,20.6 H 15 A 1,1 0 0 1 14,19.6 V 15 A 1,1 0 0 1 15,14 Z", 0.0 } },
            { "bureau", new object[] { "M 4.4,4.4 H 19.6 A 2,2 0 0 1 21.6,6.4 V 15.6 A 2,2 0 0 1 19.6,17.6 H 4.4 A 2,2 0 0 1 2.4,15.6 V 6.4 A 2,2 0 0 1 4.4,4.4 Z", 1.8, "M 6.6,14 H 17.4", 2.2, "M 9,21 H 15", 1.8 } },
            { "reglages", new object[] { "M 12,8.2 A 3.8,3.8 0 1 1 11.99,8.2 Z", 1.8, "M 12,2.4 V 5 M 12,19 V 21.6 M 2.4,12 H 5 M 19,12 H 21.6 M 5.2,5.2 L 7,7 M 17,17 L 18.8,18.8 M 5.2,18.8 L 7,17 M 17,7 L 18.8,5.2", 2.6, "M 12,5 A 7,7 0 1 1 11.99,5 Z", 1.8 } },
            { "lecture", new object[] { "M 7,4.6 L 19.4,12 L 7,19.4 Z", 0.0, "M 7,4.6 L 19.4,12 L 7,19.4 Z", 1.8 } },
            { "pauselarge", new object[] { "M 6.4,4.1 H 10.2 V 19.9 H 6.4 Z M 13.8,4.1 H 17.6 V 19.9 H 13.8 Z", 0.0, "M 6.4,4.1 H 10.2 V 19.9 H 6.4 Z M 13.8,4.1 H 17.6 V 19.9 H 13.8 Z", 1.0 } },
            { "pause", new object[] { "M 8.2,5.4 V 18.6 M 15.8,5.4 V 18.6", 3.8 } },
            { "avance", new object[] { "M 2.4,6.4 L 11.4,12 L 2.4,17.6 Z M 12.4,6.4 L 21.4,12 L 12.4,17.6 Z", 0.0, "M 2.4,6.4 L 11.4,12 L 2.4,17.6 Z M 12.4,6.4 L 21.4,12 L 12.4,17.6 Z", 1.3 } },
            { "recul", new object[] { "M 21.6,6.4 L 12.6,12 L 21.6,17.6 Z M 11.6,6.4 L 2.6,12 L 11.6,17.6 Z", 0.0, "M 21.6,6.4 L 12.6,12 L 21.6,17.6 Z M 11.6,6.4 L 2.6,12 L 11.6,17.6 Z", 1.3 } },
            { "note", new object[] { "M 9.4,17.4 V 5.8 L 19,3.8 V 15.4", 1.9, "M 6.8,14.8 A 2.7,2.7 0 1 1 6.79,14.8 Z M 16.4,12.8 A 2.7,2.7 0 1 1 16.39,12.8 Z", 0.0 } },
            { "centre", new object[] { "M 6.6,3.2 H 17.4 A 4,4 0 0 1 17.4,11.2 H 6.6 A 4,4 0 0 1 6.6,3.2 Z", 1.7, "M 7,5 A 2.2,2.2 0 1 1 6.99,5 Z", 0.0, "M 6.6,12.8 H 17.4 A 4,4 0 0 1 17.4,20.8 H 6.6 A 4,4 0 0 1 6.6,12.8 Z M 17,14.4 A 2.4,2.4 0 1 0 17.01,14.4 Z", 0.0 } },
            { "portable", new object[] { "M 5.6,5 H 18.4 A 1.8,1.8 0 0 1 20.2,6.8 V 16 H 3.8 V 6.8 A 1.8,1.8 0 0 1 5.6,5 Z", 1.8, "M 1.8,18.6 H 22.2", 2.0 } },
            { "dossier", new object[] { "M 3,7 A 2,2 0 0 1 5,5 H 9 L 11.2,7.4 H 19 A 2,2 0 0 1 21,9.4 V 17 A 2,2 0 0 1 19,19 H 5 A 2,2 0 0 1 3,17 Z M 3.4,10.8 H 20.6", 1.7 } },
            { "actions", new object[] { "M 12,3.4 L 20.4,8.4 L 12,13.4 L 3.6,8.4 Z", 1.7, "M 3.6,13 L 12,18 L 20.4,13", 1.7 } },
            { "presse", new object[] { "M 9,3 H 15.4 L 19.6,7.2 V 15.6 A 1.6,1.6 0 0 1 18,17.2 H 9 A 1.6,1.6 0 0 1 7.4,15.6 V 4.6 A 1.6,1.6 0 0 1 9,3 Z M 15.2,3.2 V 7.4 H 19.4", 1.6, "M 5,7.4 V 19 A 2,2 0 0 0 7,21 H 15.6", 1.6 } },
            { "loupe", new object[] { "M 10.4,3.4 A 7,7 0 1 1 10.39,3.4 Z", 2.0, "M 15.6,15.6 L 21,21", 2.4 } },
            { "eclair", new object[] { "M 13.6,2 L 5.4,13.4 H 11 L 10,22 L 18.6,10.2 H 12.8 Z", 0.0 } },
            { "lien", new object[] { "M 9.4,14.6 L 14.6,9.4", 1.9, "M 11,7.4 L 13.6,4.8 A 3.96,3.96 0 0 1 19.2,10.4 L 16.6,13 M 13,16.6 L 10.4,19.2 A 3.96,3.96 0 0 1 4.8,13.6 L 7.4,11", 1.9 } },
            { "poubelle", new object[] { "M 4.8,7 H 19.2 M 9.4,6.8 V 5 A 1.4,1.4 0 0 1 10.8,3.6 H 13.2 A 1.4,1.4 0 0 1 14.6,5 V 6.8 M 6.6,7.2 L 7.5,19 A 1.8,1.8 0 0 0 9.3,20.6 H 14.7 A 1.8,1.8 0 0 0 16.5,19 L 17.4,7.2 M 10.2,11 V 16.6 M 13.8,11 V 16.6", 1.7 } },
            { "marche", new object[] { "M 12,2.8 V 11.6 M 7.2,5.9 A 8.2,8.2 0 1 0 16.8,5.9", 2.1 } },
            { "relancer", new object[] { "M 19.6,12.4 A 7.6,7.6 0 1 1 17,6.7 M 17.6,2.8 V 7.2 H 13.2", 2.0 } },
            { "coche", new object[] { "M 5.5,12.8 L 10,17.2 L 18.6,7.4", 2.6 } },
            { "croix", new object[] { "M 7,7 L 17,17 M 17,7 L 7,17", 2.4 } },
            { "reduire", new object[] { "M 13.6,5.4 V 10.4 H 18.6 M 10.4,18.6 V 13.6 H 5.4", 2.2, "M 13.8,10.2 L 18.8,5.2 M 10.2,13.8 L 5.2,18.8", 2.0 } },
            { "epingle", new object[] { "M 9,3.8 H 15 L 14.4,9.6 C 16.6,10.6 17.6,12 17.8,14 H 6.2 C 6.4,12 7.4,10.6 9.6,9.6 Z M 12,14.2 V 20.6", 1.7 } },
            { "agrandir", new object[] { "M 13.4,5.6 H 18.4 V 10.6 M 10.6,18.4 H 5.6 V 13.4", 2.2, "M 17.6,6.4 L 13.4,10.6 M 6.4,17.6 L 10.6,13.4", 2.0 } },
            { "envoyer", new object[] { "M 12,15 V 3 M 8,6.6 L 12,2.8 L 16,6.6", 1.7, "M 8.4,9.6 H 6 V 21 H 18 V 9.6 H 15.6", 1.7 } },
            { "tourner", new object[] { "M 4,10 H 14 V 20.4 H 4 Z", 1.7, "M 12,5 H 16 A 4,4 0 0 1 20,9 V 12 M 14.4,2.4 L 11.6,5 L 14.4,7.6", 1.7 } },
            { "moins", new object[] { "M 7,12 H 17", 2.6 } }, { "plus", new object[] { "M 7,12 H 17 M 12,7 V 17", 2.6 } },
            { "maison", new object[] { "M 3.6,11.4 L 12,4 L 20.4,11.4 M 5.8,10.4 V 19 A 1.4,1.4 0 0 0 7.2,20.4 H 16.8 A 1.4,1.4 0 0 0 18.2,19 V 10.4", 1.9, "M 10,20 V 14.6 H 14 V 20", 1.7 } },
            { "plateau", new object[] { "M 3.2,13.4 L 6,5.8 A 1.8,1.8 0 0 1 7.6,4.8 H 16.4 A 1.8,1.8 0 0 1 18,5.8 L 20.8,13.4 V 17.4 A 2,2 0 0 1 18.8,19.4 H 5.2 A 2,2 0 0 1 3.2,17.4 Z M 3.4,13.4 H 8 A 4,3.4 0 0 0 16,13.4 H 20.6", 1.8 } },
            { "camera", new object[] { "M 4,6 H 13.4 A 2.4,2.4 0 0 1 15.8,8.4 V 15.6 A 2.4,2.4 0 0 1 13.4,18 H 4 A 2.4,2.4 0 0 1 1.6,15.6 V 8.4 A 2.4,2.4 0 0 1 4,6 Z M 17.2,10.8 L 21.4,7.6 A .8,.8 0 0 1 22.6,8.2 V 15.8 A .8,.8 0 0 1 21.4,16.4 L 17.2,13.2 Z", 0.0 } },
            { "micro", new object[] { "M 12,2.4 A 3.4,3.4 0 0 1 15.4,5.8 V 11.4 A 3.4,3.4 0 0 1 8.6,11.4 V 5.8 A 3.4,3.4 0 0 1 12,2.4 Z", 0.0, "M 5.6,11 A 6.4,6.4 0 0 0 18.4,11 M 12,17.6 V 21.2 M 8.6,21.2 H 15.4", 1.8 } },
            { "t-gauche", new object[] { "M 5.2,4.6 H 18.8 A 2.6,2.6 0 0 1 21.4,7.2 V 16.8 A 2.6,2.6 0 0 1 18.8,19.4 H 5.2 A 2.6,2.6 0 0 1 2.6,16.8 V 7.2 A 2.6,2.6 0 0 1 5.2,4.6 Z", 1.5, "M 5,7 H 11.4 V 17 H 5 Z", 0.0 } },
            { "t-droite", new object[] { "M 5.2,4.6 H 18.8 A 2.6,2.6 0 0 1 21.4,7.2 V 16.8 A 2.6,2.6 0 0 1 18.8,19.4 H 5.2 A 2.6,2.6 0 0 1 2.6,16.8 V 7.2 A 2.6,2.6 0 0 1 5.2,4.6 Z", 1.5, "M 12.6,7 H 19 V 17 H 12.6 Z", 0.0 } },
            { "t-haut", new object[] { "M 5.2,4.6 H 18.8 A 2.6,2.6 0 0 1 21.4,7.2 V 16.8 A 2.6,2.6 0 0 1 18.8,19.4 H 5.2 A 2.6,2.6 0 0 1 2.6,16.8 V 7.2 A 2.6,2.6 0 0 1 5.2,4.6 Z", 1.5, "M 5,7 H 19 V 11.6 H 5 Z", 0.0 } },
            { "t-bas", new object[] { "M 5.2,4.6 H 18.8 A 2.6,2.6 0 0 1 21.4,7.2 V 16.8 A 2.6,2.6 0 0 1 18.8,19.4 H 5.2 A 2.6,2.6 0 0 1 2.6,16.8 V 7.2 A 2.6,2.6 0 0 1 5.2,4.6 Z", 1.5, "M 5,12.4 H 19 V 17 H 5 Z", 0.0 } },
            { "t-plein", new object[] { "M 5.2,4.6 H 18.8 A 2.6,2.6 0 0 1 21.4,7.2 V 16.8 A 2.6,2.6 0 0 1 18.8,19.4 H 5.2 A 2.6,2.6 0 0 1 2.6,16.8 V 7.2 A 2.6,2.6 0 0 1 5.2,4.6 Z", 1.5, "M 5,7 H 19 V 17 H 5 Z", 0.0 } },
            { "t-centre", new object[] { "M 5.2,4.6 H 18.8 A 2.6,2.6 0 0 1 21.4,7.2 V 16.8 A 2.6,2.6 0 0 1 18.8,19.4 H 5.2 A 2.6,2.6 0 0 1 2.6,16.8 V 7.2 A 2.6,2.6 0 0 1 5.2,4.6 Z", 1.5, "M 8.2,9.4 H 15.8 V 14.6 H 8.2 Z", 0.0 } },
            { "t-duo", new object[] { "M 5.2,4.6 H 18.8 A 2.6,2.6 0 0 1 21.4,7.2 V 16.8 A 2.6,2.6 0 0 1 18.8,19.4 H 5.2 A 2.6,2.6 0 0 1 2.6,16.8 V 7.2 A 2.6,2.6 0 0 1 5.2,4.6 Z", 1.5, "M 5,7 H 11.3 V 17 H 5 Z M 12.7,7 H 19 V 17 H 12.7 Z", 0.0 } },
            { "t-quatre", new object[] { "M 5.2,4.6 H 18.8 A 2.6,2.6 0 0 1 21.4,7.2 V 16.8 A 2.6,2.6 0 0 1 18.8,19.4 H 5.2 A 2.6,2.6 0 0 1 2.6,16.8 V 7.2 A 2.6,2.6 0 0 1 5.2,4.6 Z", 1.5, "M 5,7 H 11.3 V 11.4 H 5 Z M 12.7,7 H 19 V 11.4 H 12.7 Z M 5,12.6 H 11.3 V 17 H 5 Z M 12.7,12.6 H 19 V 17 H 12.7 Z", 0.0 } },
            { "fait", new object[] { "M 5.4,12.6 L 10,17.2 L 18.8,7.4", 2.6 } },
            { "nuage", new object[] { "M 6.6,19 A 4.6,4.6 0 0 1 6.2,9.8 A 6.2,6.2 0 0 1 17.9,9.3 A 4.9,4.9 0 0 1 17.4,19 Z", 0.0 } },
            { "eclaircie", new object[] { "M 17,3 A 3.4,3.4 0 1 1 16.99,3 Z", 0.0, "M 17,.6 V .7 M 21.4,2.3 L 21.5,2.2 M 23,6.5 H 23.1 M 12.5,2.3 L 12.4,2.2", 1.5, "M 6.2,20 A 4.4,4.4 0 0 1 5.8,11.2 A 5.9,5.9 0 0 1 16.4,10.9 A 4.6,4.6 0 0 1 16,20 Z", 0.0 } },
            { "eclaircienuit", new object[] { "M 22.4,7.6 A 5,5 0 1 1 16.4,.9 A 4,4 0 0 0 22.4,7.6 Z", 0.0, "M 6.2,20.6 A 4.4,4.4 0 0 1 5.8,11.8 A 5.9,5.9 0 0 1 16.4,11.5 A 4.6,4.6 0 0 1 16,20.6 Z", 0.0 } },
            { "pluie", new object[] { "M 6.6,14.4 A 4.3,4.3 0 0 1 6.2,5.8 A 6,6 0 0 1 17.6,5.4 A 4.5,4.5 0 0 1 17.2,14.4 Z", 0.0, "M 8,17.4 L 6.6,21 M 12.4,17.4 L 11,21 M 16.8,17.4 L 15.4,21", 1.8 } },
            { "neige", new object[] { "M 6.6,14.4 A 4.3,4.3 0 0 1 6.2,5.8 A 6,6 0 0 1 17.6,5.4 A 4.5,4.5 0 0 1 17.2,14.4 Z", 0.0, "M 7.4,17.8 V 17.9 M 12,17.8 V 17.9 M 16.6,17.8 V 17.9 M 9.7,21 V 21.1 M 14.3,21 V 21.1", 2.1 } },
            { "orage", new object[] { "M 6.6,14 A 4.3,4.3 0 0 1 6.2,5.4 A 6,6 0 0 1 17.6,5 A 4.5,4.5 0 0 1 17.2,14 Z", 0.0, "M 12.8,14.6 L 9.2,19 H 12 L 10.8,23 L 15.2,17.8 H 12.6 L 13.8,14.6 Z", 0.0 } },
            { "calendrier", new object[] { "M 5.4,4.8 H 18.6 A 2.2,2.2 0 0 1 20.8,7 V 18.4 A 2.2,2.2 0 0 1 18.6,20.6 H 5.4 A 2.2,2.2 0 0 1 3.2,18.4 V 7 A 2.2,2.2 0 0 1 5.4,4.8 Z", 1.8, "M 3.6,9.6 H 20.4", 1.8, "M 8,2.8 V 6 M 16,2.8 V 6", 1.9, "M 8,13.4 V 13.5 M 12,13.4 V 13.5 M 16,13.4 V 13.5 M 8,17 V 17.1 M 12,17 V 17.1", 2.0 } },
            { "horloge", new object[] { "M 12,2.8 A 9.2,9.2 0 1 1 11.99,2.8 Z", 1.9, "M 12,6.8 V 12 L 15.6,14.2", 2.0 } },
            { "photo", new object[] { "M 5,4.4 H 19 A 2.4,2.4 0 0 1 21.4,6.8 V 17.2 A 2.4,2.4 0 0 1 19,19.6 H 5 A 2.4,2.4 0 0 1 2.6,17.2 V 6.8 A 2.4,2.4 0 0 1 5,4.4 Z", 1.8, "M 3.4,17.6 L 8.6,12 L 12,15.4 L 15.4,11.6 L 20.6,17 V 18.8 H 3.4 Z", 0.0, "M 8,7.4 A 1.7,1.7 0 1 1 7.99,7.4 Z", 0.0 } },
            { "liste", new object[] { "M 9.6,6 H 20.6 M 9.6,12 H 20.6 M 9.6,18 H 20.6", 2.0, "M 3,6 L 4.4,7.4 L 6.6,4.6 M 3,12 L 4.4,13.4 L 6.6,10.6", 1.7, "M 4.7,18 V 18.1", 2.8 } },
            { "texte", new object[] { "M 4.4,6 H 19.6 M 4.4,10 H 19.6 M 4.4,14 H 19.6 M 4.4,18 H 13", 2.0 } },
            { "sablier", new object[] { "M 6,3.4 H 18 M 6,20.6 H 18", 2.0, "M 7.4,3.8 V 6.6 C 7.4,9.4 12,10.6 12,12 C 12,13.4 7.4,14.6 7.4,17.4 V 20.2 M 16.6,3.8 V 6.6 C 16.6,9.4 12,10.6 12,12 C 12,13.4 16.6,14.6 16.6,17.4 V 20.2", 1.7, "M 9,19.6 C 9,17.4 12,16.6 12,15.4 C 12,16.6 15,17.4 15,19.6 Z", 0.0 } },
            { "puce", new object[] { "M 7.6,6 H 16.4 A 1.6,1.6 0 0 1 18,7.6 V 16.4 A 1.6,1.6 0 0 1 16.4,18 H 7.6 A 1.6,1.6 0 0 1 6,16.4 V 7.6 A 1.6,1.6 0 0 1 7.6,6 Z", 1.8, "M 9.6,9.6 H 14.4 V 14.4 H 9.6 Z", 0.0, "M 9,2.6 V 5.4 M 12,2.6 V 5.4 M 15,2.6 V 5.4 M 9,18.6 V 21.4 M 12,18.6 V 21.4 M 15,18.6 V 21.4 M 2.6,9 H 5.4 M 2.6,12 H 5.4 M 2.6,15 H 5.4 M 18.6,9 H 21.4 M 18.6,12 H 21.4 M 18.6,15 H 21.4", 1.5 } },
            { "batterie", new object[] { "M 4.7,6.4 H 17 A 3.3,3.3 0 0 1 20.3,9.7 V 14.3 A 3.3,3.3 0 0 1 17,17.6 H 4.7 A 3.3,3.3 0 0 1 1.4,14.3 V 9.7 A 3.3,3.3 0 0 1 4.7,6.4 Z", 1.5, "M 5.1,8.7 H 16.6 A 1.4,1.4 0 0 1 18,10.1 V 13.9 A 1.4,1.4 0 0 1 16.6,15.3 H 5.1 A 1.4,1.4 0 0 1 3.7,13.9 V 10.1 A 1.4,1.4 0 0 1 5.1,8.7 Z", 0.0, "M 21.8,9.9 A 2.3,2.3 0 0 1 21.8,14.1 Z", 0.0 } },
            { "pile", new object[] { "M 7,9 H 17 A 2.2,2.2 0 0 1 19.2,11.2 V 18.4 A 2.2,2.2 0 0 1 17,20.6 H 7 A 2.2,2.2 0 0 1 4.8,18.4 V 11.2 A 2.2,2.2 0 0 1 7,9 Z", 0.0, "M 6.6,6.2 H 17.4 M 8.6,3.4 H 15.4", 1.7 } },
            { "casque", new object[] { "M 4.2,14.6 V 12.2 A 7.8,7.8 0 0 1 19.8,12.2 V 14.6", 1.9, "M 4.2,13.2 H 6.4 A 1.4,1.4 0 0 1 7.8,14.6 V 18.8 A 1.4,1.4 0 0 1 6.4,20.2 H 5.6 A 2.4,2.4 0 0 1 3.2,17.8 V 14.2 A 1,1 0 0 1 4.2,13.2 Z M 19.8,13.2 H 17.6 A 1.4,1.4 0 0 0 16.2,14.6 V 18.8 A 1.4,1.4 0 0 0 17.6,20.2 H 18.4 A 2.4,2.4 0 0 0 20.8,17.8 V 14.2 A 1,1 0 0 0 19.8,13.2 Z", 0.0 } },
            { "ecouteurs", new object[] { "M 6.4,3.8 A 3.7,3.7 0 0 1 10.1,7.5 V 19 A 1.4,1.4 0 0 1 7.3,19 V 11.1 A 3.7,3.7 0 1 1 6.4,3.8 Z M 17.6,3.8 A 3.7,3.7 0 0 0 13.9,7.5 V 19 A 1.4,1.4 0 0 0 16.7,19 V 11.1 A 3.7,3.7 0 1 0 17.6,3.8 Z", 0.0 } },
            { "enceinte", new object[] { "M 8,2.6 H 16 A 2.4,2.4 0 0 1 18.4,5 V 19 A 2.4,2.4 0 0 1 16,21.4 H 8 A 2.4,2.4 0 0 1 5.6,19 V 5 A 2.4,2.4 0 0 1 8,2.6 Z", 1.8, "M 12,10.8 A 3.5,3.5 0 1 1 11.99,10.8 Z", 1.8, "M 12,5.2 A 1.35,1.35 0 1 1 11.99,5.2 Z", 0.0 } },
            { "souris", new object[] { "M 12,2.8 A 5.8,5.8 0 0 1 17.8,8.6 V 15.4 A 5.8,5.8 0 0 1 6.2,15.4 V 8.6 A 5.8,5.8 0 0 1 12,2.8 Z", 1.8, "M 12,6.6 V 9.6", 2.0 } },
            { "clavier", new object[] { "M 3.8,6.2 H 20.2 A 2,2 0 0 1 22.2,8.2 V 15.8 A 2,2 0 0 1 20.2,17.8 H 3.8 A 2,2 0 0 1 1.8,15.8 V 8.2 A 2,2 0 0 1 3.8,6.2 Z", 1.7, "M 5.6,10 V 10.1 M 8.8,10 V 10.1 M 12,10 V 10.1 M 15.2,10 V 10.1 M 18.4,10 V 10.1 M 8,14 H 16", 1.9 } },
            { "manette", new object[] { "M 7.6,6.4 H 16.4 A 5,5 0 0 1 21.2,10.4 L 22.2,15.6 A 2.6,2.6 0 0 1 17.8,17.8 L 15.6,15.2 H 8.4 L 6.2,17.8 A 2.6,2.6 0 0 1 1.8,15.6 L 2.8,10.4 A 5,5 0 0 1 7.6,6.4 Z", 1.7, "M 8,9 V 12.4 M 6.3,10.7 H 9.7", 1.6, "M 15,11.8 V 11.9 M 17,9.6 V 9.7", 2.2 } },
            { "montre", new object[] { "M 8.4,6.4 H 15.6 A 2.2,2.2 0 0 1 17.8,8.6 V 15.4 A 2.2,2.2 0 0 1 15.6,17.6 H 8.4 A 2.2,2.2 0 0 1 6.2,15.4 V 8.6 A 2.2,2.2 0 0 1 8.4,6.4 Z", 1.8, "M 8.8,6 L 9.4,2.6 H 14.6 L 15.2,6 Z M 8.8,18 L 9.4,21.4 H 14.6 L 15.2,18 Z", 0.0 } },
            { "telephone", new object[] { "M 8.4,2.6 H 15.6 A 2.2,2.2 0 0 1 17.8,4.8 V 19.2 A 2.2,2.2 0 0 1 15.6,21.4 H 8.4 A 2.2,2.2 0 0 1 6.2,19.2 V 4.8 A 2.2,2.2 0 0 1 8.4,2.6 Z", 1.8, "M 10.6,18.4 H 13.4", 1.6 } },
            { "options", new object[] { "M 5.4,12 V 12.1 M 12,12 V 12.1 M 18.6,12 V 12.1", 3.6 } },
            { "retour", new object[] { "M 14.8,4.8 L 7.6,12 L 14.8,19.2", 2.3 } },
            { "suite", new object[] { "M 9.2,4.8 L 16.4,12 L 9.2,19.2", 2.3 } },
            { "visage", new object[] { "M 12,2.8 A 9.2,9.2 0 1 1 11.99,2.8 Z M 7.8,14.2 A 4.8,4.8 0 0 0 16.2,14.2", 1.8, "M 8.9,8.6 A 1.2,1.4 0 1 1 8.89,8.6 Z M 15.1,8.6 A 1.2,1.4 0 1 1 15.09,8.6 Z", 0.0 } },
            { "avion", new object[] { "M 12,1.8 C 13.2,1.8 13.9,3.2 13.9,5 V 8.9 L 21.6,13.6 V 15.8 L 13.9,13.4 V 18 L 16.4,20 V 21.8 L 12,20.6 L 7.6,21.8 V 20 L 10.1,18 V 13.4 L 2.4,15.8 V 13.6 L 10.1,8.9 V 5 C 10.1,3.2 10.8,1.8 12,1.8 Z", 0.0 } },
            { "globe", new object[] { "M 12,2.8 A 9.2,9.2 0 1 1 11.99,2.8 Z M 12,2.8 C 7,7.4 7,16.6 12,21.2 M 12,2.8 C 17,7.4 17,16.6 12,21.2 M 3.2,9.2 H 20.8 M 3.2,14.8 H 20.8", 1.5 } },
            { "acces", new object[] { "M 12,2.6 A 9.4,9.4 0 1 1 11.99,2.6 Z", 1.5, "M 12,5.4 A 1.6,1.6 0 1 1 11.99,5.4 Z", 0.0, "M 7.2,9.8 L 12,10.7 L 16.8,9.8 M 12,10.7 V 13.6 M 12,13.6 L 9.8,18.4 M 12,13.6 L 14.2,18.4", 1.7 } },
            { "bouclier", new object[] { "M 12,2.6 C 14.4,4.4 17,5.2 19.8,5.4 V 11.4 C 19.8,16.2 16.6,19.6 12,21.4 C 7.4,19.6 4.2,16.2 4.2,11.4 V 5.4 C 7,5.2 9.6,4.4 12,2.6 Z", 0.0 } },
            { "disque", new object[] { "M 5.6,6 H 18.4 A 1.8,1.8 0 0 1 20,7 L 21.6,13 V 17 A 1.8,1.8 0 0 1 19.8,18.8 H 4.2 A 1.8,1.8 0 0 1 2.4,17 V 13 L 4,7 A 1.8,1.8 0 0 1 5.6,6 Z", 1.7, "M 2.8,13 H 21.2", 1.5, "M 17.6,15.9 V 16", 2.2 } },
            { "imprimante", new object[] { "M 7,8.4 V 3.8 H 17 V 8.4 M 7,17 H 5 A 2,2 0 0 1 3,15 V 10.4 A 2,2 0 0 1 5,8.4 H 19 A 2,2 0 0 1 21,10.4 V 15 A 2,2 0 0 1 19,17 H 17 M 7,13.6 H 17 V 20.4 H 7 Z", 1.7 } },
            { "ethernet", new object[] { "M 8.4,7 L 3.6,12 L 8.4,17 M 15.6,7 L 20.4,12 L 15.6,17 M 9,12 V 12.1 M 12,12 V 12.1 M 15,12 V 12.1", 2.0 } },
            { "mouvement", new object[] { "M 14.4,5.6 A 6.4,6.4 0 1 1 14.39,5.6 Z", 0.0, "M 8.6,4.6 A 8,8 0 0 0 8.6,19.4 M 4.8,6.6 A 8,8 0 0 0 4.8,17.4", 1.5 } },
            { "carte", new object[] { "M 4.6,4.8 H 19.4 A 2.2,2.2 0 0 1 21.6,7 V 17 A 2.2,2.2 0 0 1 19.4,19.2 H 4.6 A 2.2,2.2 0 0 1 2.4,17 V 7 A 2.2,2.2 0 0 1 4.6,4.8 Z", 1.7, "M 8.2,8.4 A 2,2 0 1 1 8.19,8.4 Z M 4.9,15.8 C 5,13.8 6.4,13 8.2,13 C 10,13 11.4,13.8 11.5,15.8 Z", 0.0, "M 14,10 H 18.6 M 14,14 H 18.6", 1.6 } },
            { "personne", new object[] { "M 12,3.2 A 4.4,4.4 0 1 1 11.99,3.2 Z M 3.6,20.6 C 3.6,16 7.2,13.8 12,13.8 C 16.8,13.8 20.4,16 20.4,20.6 Z", 0.0 } },
            { "cloche", new object[] { "M 12,2.4 C 8.2,2.4 6,5.2 6,8.8 V 12.4 L 3.9,16.6 H 20.1 L 18,12.4 V 8.8 C 18,5.2 15.8,2.4 12,2.4 Z M 9.2,18.4 A 2.9,2.9 0 0 0 14.8,18.4 Z", 0.0 } },
            { "dock", new object[] { "M 4.6,4.2 H 19.4 A 2.2,2.2 0 0 1 21.6,6.4 V 17.6 A 2.2,2.2 0 0 1 19.4,19.8 H 4.6 A 2.2,2.2 0 0 1 2.4,17.6 V 6.4 A 2.2,2.2 0 0 1 4.6,4.2 Z", 1.7, "M 5.4,13.6 h 3.4 v 3.4 h -3.4 Z M 10.3,13.6 h 3.4 v 3.4 h -3.4 Z M 15.2,13.6 h 3.4 v 3.4 h -3.4 Z", 0.0 } },
            { "barre", new object[] { "M 4.6,4.2 H 19.4 A 2.2,2.2 0 0 1 21.6,6.4 V 17.6 A 2.2,2.2 0 0 1 19.4,19.8 H 4.6 A 2.2,2.2 0 0 1 2.4,17.6 V 6.4 A 2.2,2.2 0 0 1 4.6,4.2 Z", 1.7, "M 3,5.4 H 21 V 9.6 H 3 Z", 0.0 } },
            { "ile", new object[] { "M 6.8,7.4 H 17.2 A 4.6,4.6 0 0 1 17.2,16.6 H 6.8 A 4.6,4.6 0 0 1 6.8,7.4 Z", 1.8, "M 16.9,10 A 2,2 0 1 1 16.89,10 Z", 0.0 } },
            { "fleur", new object[] { "M 12,3 A 3,3 0 1 1 11.99,3 Z M 17.2,6 A 3,3 0 1 1 17.19,6 Z M 17.2,12 A 3,3 0 1 1 17.19,12 Z M 12,15 A 3,3 0 1 1 11.99,15 Z M 6.8,12 A 3,3 0 1 1 6.79,12 Z M 6.8,6 A 3,3 0 1 1 6.79,6 Z", 1.5, "M 12,10 A 2,2 0 1 1 11.99,10 Z", 0.0 } },
            { "widgets", new object[] { "M 5.2,3.4 H 8.8 A 1.8,1.8 0 0 1 10.6,5.2 V 18.8 A 1.8,1.8 0 0 1 8.8,20.6 H 5.2 A 1.8,1.8 0 0 1 3.4,18.8 V 5.2 A 1.8,1.8 0 0 1 5.2,3.4 Z M 15.2,3.4 H 18.8 A 1.8,1.8 0 0 1 20.6,5.2 V 8.8 A 1.8,1.8 0 0 1 18.8,10.6 H 15.2 A 1.8,1.8 0 0 1 13.4,8.8 V 5.2 A 1.8,1.8 0 0 1 15.2,3.4 Z M 15.2,13.4 H 18.8 A 1.8,1.8 0 0 1 20.6,15.2 V 18.8 A 1.8,1.8 0 0 1 18.8,20.6 H 15.2 A 1.8,1.8 0 0 1 13.4,18.8 V 15.2 A 1.8,1.8 0 0 1 15.2,13.4 Z", 0.0 } },
            { "main", new object[] { "M 7.6,13.4 V 6.2 A 1.3,1.3 0 0 1 10.2,6.2 V 11 M 10.2,11 V 4.1 A 1.3,1.3 0 0 1 12.8,4.1 V 11 M 12.8,11 V 5 A 1.3,1.3 0 0 1 15.4,5 V 11.6 M 15.4,11.6 V 7.6 A 1.3,1.3 0 0 1 18,7.6 V 14.2 C 18,18.6 15.8,21.2 12.2,21.2 C 9.2,21.2 7.6,19.6 6,16.8 L 3.9,13.1 A 1.35,1.35 0 0 1 6.2,11.7 L 7.6,13.8", 1.7 } },
            { "pave", new object[] { "M 4.8,4.6 H 19.2 A 2.2,2.2 0 0 1 21.4,6.8 V 17.2 A 2.2,2.2 0 0 1 19.2,19.4 H 4.8 A 2.2,2.2 0 0 1 2.6,17.2 V 6.8 A 2.2,2.2 0 0 1 4.8,4.6 Z", 1.8, "M 3,14.8 H 21 M 12,14.8 V 19", 1.5 } },
            { "verreclair", new object[] { "M 9.4,9 H 18.6 A 2.6,2.6 0 0 1 21.2,11.6 V 16.4 A 2.6,2.6 0 0 1 18.6,19 H 9.4 A 2.6,2.6 0 0 1 6.8,16.4 V 11.6 A 2.6,2.6 0 0 1 9.4,9 Z", 1.6, "M 4.6,14.6 A 2.4,2.4 0 0 1 2.8,12.2 V 7.6 A 2.6,2.6 0 0 1 5.4,5 H 14.6 A 2.4,2.4 0 0 1 17,6.8", 1.6 } },
            { "verreteinte", new object[] { "M 9.4,9 H 18.6 A 2.6,2.6 0 0 1 21.2,11.6 V 16.4 A 2.6,2.6 0 0 1 18.6,19 H 9.4 A 2.6,2.6 0 0 1 6.8,16.4 V 11.6 A 2.6,2.6 0 0 1 9.4,9 Z", 0.0, "M 4.6,14.6 A 2.4,2.4 0 0 1 2.8,12.2 V 7.6 A 2.6,2.6 0 0 1 5.4,5 H 14.6 A 2.4,2.4 0 0 1 17,6.8 H 9 A 4,4 0 0 0 4.6,10.8 Z", 0.0 } },
            { "brume", new object[] { "M 6.6,13 A 4.3,4.3 0 0 1 6.2,4.4 A 6,6 0 0 1 17.6,4 A 4.5,4.5 0 0 1 17.2,13 Z", 0.0, "M 4,16.6 H 20 M 6.4,20.4 H 17.6", 1.8 } } };

        static readonly Dictionary<string, Geometry> cache = new Dictionary<string, Geometry>();
        string nom; Brush couleur;
        public Sym(string n, double t, Brush c) { nom = n; couleur = c; Width = Height = t; VerticalAlignment = VerticalAlignment.Center; HorizontalAlignment = HorizontalAlignment.Center; IsHitTestVisible = false; }
        public string Nom { get { return nom; } set { if (nom != value) { nom = value; InvalidateVisual(); } } }
        public Brush Couleur { get { return couleur; } set { couleur = value; InvalidateVisual(); } }
        protected override void OnRender(DrawingContext d) { d.PushTransform(new ScaleTransform(Width / 24, Height / 24)); Tracer(d, nom, couleur); d.Pop(); }
        public static IEnumerable<string> Noms { get { return T.Keys; } }
        public static void Tracer(DrawingContext d, string nom, Brush c) { Tracer(d, nom, i => c); }
        // Une couleur par morceau du symbole (0, 1, 2...).
        public static void Tracer(DrawingContext d, string nom, Func<int, Brush> couleur)
        {
            object[] t; if (!T.TryGetValue(nom, out t)) return;
            for (int i = 0; i < t.Length; i += 2)
            {
                Geometry g; string s = (string)t[i]; lock (cache) if (!cache.TryGetValue(s, out g)) { g = Geometry.Parse(s); g.Freeze(); cache[s] = g; }
                double e = (double)t[i + 1]; var c = couleur(i / 2); if (e == 0) d.DrawGeometry(c, null, g); else d.DrawGeometry(null, new Pen(c, e) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }, g);
            }
        }
    }

    // Icones en carre arrondi : les icones Windows sont posees sur une tuile ; quelques icones maison sont dessinees ici.
    static class Tuile
    {
        public const int Taille = 128; public const double Bord = 6, Cote = Taille - 2 * Bord;
        static Brush Degrade(string a, string b) { var g = new LinearGradientBrush(Dessin.C(a), Dessin.C(b), 90); g.Freeze(); return g; }

        // Une icone maison, dans l'habit du moment : sur anthracite, puis transparente ou teintee s'il le faut.
        static BitmapSource Vetir(Action<DrawingContext> f, string haut, string bas) { return Habits.Clair ? Rendre(f, haut, bas, false) : Habits.Finir(Rendre(f, Habits.Haut, Habits.Bas, true)); }
        public static BitmapSource Rendre(Action<DrawingContext> f, string haut, string bas) { return Rendre(f, haut, bas, false); }
        public static BitmapSource Rendre(Action<DrawingContext> f, string haut, string bas, bool sombre)
        {
            var v = new DrawingVisual(); var forme = Verre.Carre(Bord, Bord - 1, Cote);
            using (var d = v.RenderOpen())
            {
                for (int i = 4; i >= 1; i--) d.DrawGeometry(Dessin.B("#0E000000"), new Pen(Dessin.B("#0E000000"), i * 1.6), Verre.Carre(Bord, Bord + 1, Cote));
                d.DrawGeometry(Degrade(haut, bas), null, forme); d.PushClip(forme); f(d); d.Pop();
                var rim = new LinearGradientBrush(Dessin.C(sombre ? "#4CFFFFFF" : "#8CFFFFFF"), Dessin.C(sombre ? "#16FFFFFF" : "#1EFFFFFF"), 90); d.DrawGeometry(null, new Pen(rim, 1.6), Verre.Carre(Bord + .8, Bord - .2, Cote - 1.6));
            }
            var r = new RenderTargetBitmap(Taille, Taille, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r;
        }

        // Une icone deja carree remplit la tuile ; les autres sont centrees sur un fond clair (sombre si elles sont blanches, ou en habit sombre).
        public static BitmapSource Habiller(BitmapSource s, bool sombre)
        {
            var c = new FormatConvertedBitmap(s, PixelFormats.Bgra32, null, 0); int l = c.PixelWidth, h = c.PixelHeight; var px = new byte[l * h * 4]; c.CopyPixels(px, l * 4, 0);
            int x0 = l, y0 = h, x1 = -1, y1 = -1; double plein = 0, clair = 0, n = 0;
            for (int y = 0; y < h; y++) for (int x = 0; x < l; x++)
                {
                    int o = (y * l + x) * 4; if (px[o + 3] < 24) continue; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y;
                    if (px[o + 3] > 200) plein++; double mi = Math.Min(px[o], Math.Min(px[o + 1], px[o + 2])); if (mi > 205) clair++; n++;
                }
            if (x1 < 0) return s; int lb = x1 - x0 + 1, hb = y1 - y0 + 1;
            // Une vieille petite icone arrive au milieu d'un cadre vide pose par Windows : on enleve le cadre.
            if (n < .3 * lb * hb && lb > 60 && hb > 60)
            {
                int a0 = l, b0 = h, a1 = -1, b1 = -1; const int C = 5; for (int y = y0 + C; y <= y1 - C; y++) for (int x = x0 + C; x <= x1 - C; x++) if (px[(y * l + x) * 4 + 3] >= 24) { a0 = Math.Min(a0, x); a1 = Math.Max(a1, x); b0 = Math.Min(b0, y); b1 = Math.Max(b1, y); }
                if (a1 >= 0 && Math.Max(a1 - a0, b1 - b0) < .6 * Math.Max(lb, hb)) { x0 = a0; x1 = a1; y0 = b0; y1 = b1; lb = x1 - x0 + 1; hb = y1 - y0 + 1; }
            } bool egal = Math.Abs(lb - hb) <= Math.Max(2, .05 * Math.Max(lb, hb)); double part = plein / ((double)lb * hb); bool carre = egal && part > .93; bool blanche = n > 0 && clair / n > .9;
            var q = new byte[lb * hb * 4]; for (int y = 0; y < hb; y++) Buffer.BlockCopy(px, ((y0 + y) * l + x0) * 4, q, y * lb * 4, lb * 4);
            // Un carre arrondi dont le fond est uni est deja une icone d'application : il prend toute la tuile, sa couleur va jusqu'aux bords.
            var fond = egal && part > .85 && lb >= 40 ? Habits.Fond(q, lb, hb) : null; bool tuile = carre || fond != null, garde = false; string haut = blanche ? "#5B6070" : "#FFFFFF", bas = blanche ? "#2A2D38" : "#E6E8EF";
            if (fond != null) { haut = Couleur(fond, 0); bas = Couleur(fond, 1); } if (sombre) { if (!tuile || fond != null) q = Habits.Detourer(q, lb, hb, fond, fond == null && part > .86, out garde); if (!garde) { haut = Habits.Haut; bas = Habits.Bas; } }
            var coupe = BitmapSource.Create(lb, hb, 96, 96, PixelFormats.Bgra32, null, q, lb * 4); double z = tuile ? Cote + 1 : Cote * .74, m = Math.Min(tuile ? 99 : 2.4, z / Math.Max(lb, hb)), w = lb * m, k = hb * m;
            return Rendre(delegate(DrawingContext d) { var im = new DrawingGroup(); RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); im.Children.Add(new ImageDrawing(coupe, new Rect((Taille - w) / 2, (Taille - 2 - k) / 2, w, k))); d.DrawDrawing(im); if (sombre && tuile && fond == null) d.DrawRectangle(Dessin.B("#33000000"), null, new Rect(0, 0, Taille, Taille)); }, haut, bas, sombre);
        }
        static string Couleur(double[][] f, double y) { Func<int, byte> v = k => (byte)Math.Max(0, Math.Min(255, f[k][0] + f[k][1] / 2 + f[k][2] * y)); return Color.FromRgb(v(2), v(1), v(0)).ToString(); }

        public static FormattedText Texte(string t, double taille, FontWeight p, Brush b, FontFamily f) { return new FormattedText(t, Tr.C, FlowDirection.LeftToRight, new Typeface(f, FontStyles.Normal, p, FontStretches.Normal), taille, b, null, TextFormattingMode.Ideal) { TextAlignment = TextAlignment.Center }; }

        // Un dossier ouvert ; « perso\\explorateur.png » (128 x 128) prend sa place, « explorateur-sombre.png » en habit sombre.
        public static BitmapSource Explorateur()
        {
            bool nuit = !Habits.Clair; string dossier = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "perso"); try { var f = System.IO.Path.Combine(dossier, "explorateur-sombre.png"); if (!nuit || !System.IO.File.Exists(f)) f = System.IO.Path.Combine(dossier, "explorateur.png"); if (System.IO.File.Exists(f)) { var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.UriSource = new Uri(f); b.EndInit(); b.Freeze(); return Habits.Finir(b); } } catch (Exception e) { Journal.Noter("explorateur", e.Message); }
            return Vetir(delegate(DrawingContext d)
            {
                d.DrawGeometry(Dessin.B(nuit ? "#0A6CF1" : "#A6E3F6FF"), null, Geometry.Parse("M 26,42 Q 26,34 34,34 L 49,34 Q 53,34 55.5,37 L 59,41 L 94,41 Q 102,41 102,49 L 102,84 L 26,84 Z"));
                d.DrawGeometry(nuit ? Degrade("#5CC8FF", "#1C86FF") : Degrade("#FFFFFF", "#CFE8FF"), null, Geometry.Parse("M 26,58 Q 26,51 33,51 L 95,51 Q 102,51 102,58 L 102,86 Q 102,94 94,94 L 34,94 Q 26,94 26,86 Z"));
            }, "#35C2FF", "#0A6CF1");
        }

        public static BitmapSource Launchpad()
        {
            string[] c = { "#FF5F57", "#FF9F0A", "#FFD60A", "#34C759", "#32ADE6", "#0A84FF", "#5E5CE6", "#BF5AF2", "#FF375F" };
            return Vetir(delegate(DrawingContext d) { for (int i = 0; i < 9; i++) { var g = Verre.Carre(27 + i % 3 * 27, 26 + i / 3 * 27, 20); d.DrawGeometry(Dessin.B(c[i]), null, g); } }, "#FFFFFF", "#E3E6EE");
        }

        public static BitmapSource Calendrier(DateTime j)
        {
            string mois = j.ToString("MMM", Tr.C).TrimEnd('.').ToUpper(); var encre = Dessin.B(Habits.Clair ? "#1C1C1E" : "#FFFFFF");
            return Vetir(delegate(DrawingContext d) { d.DrawText(Texte(mois, 21, FontWeights.SemiBold, Dessin.B("#FF3B30"), Police.Texte), new Point(64, 17)); d.DrawText(Texte(j.Day.ToString(), 66, FontWeights.Regular, encre, Police.Titre), new Point(64, 34)); }, "#FFFFFF", "#F0F1F5");
        }

        public static BitmapSource Reglages()
        {
            bool nuit = !Habits.Clair; return Vetir(delegate(DrawingContext d)
            {
                var centre = new Point(64, 63); if (!nuit) d.DrawEllipse(Degrade("#4A4D57", "#2A2C33"), null, centre, 45, 45); var clair = Degrade("#F2F3F7", "#B9BCC6");
                for (int i = 0; i < 24; i++) { d.PushTransform(new RotateTransform(i * 15, 64, 63)); d.DrawRoundedRectangle(clair, null, new Rect(61.6, 20.5, 4.8, 9), 1.6, 1.6); d.Pop(); }
                d.DrawEllipse(null, new Pen(clair, 6), centre, 33, 33); d.DrawEllipse(null, new Pen(clair, 4.4), centre, 11, 11);
                for (int i = 0; i < 6; i++) { d.PushTransform(new RotateTransform(i * 60, 64, 63)); d.DrawLine(new Pen(clair, 4.6), new Point(64, 51), new Point(64, 33)); d.Pop(); }
            }, "#C9CCD6", "#8A8E9B");
        }

        public static BitmapSource Maison(string id)
        {
            if (id.StartsWith("windows.immersivecontrolpanel")) return Reglages();
            if (id == "Microsoft.Windows.Explorer") return Explorateur();
            return null;
        }

        static BitmapSource Libre(Action<DrawingContext> f) { var v = new DrawingVisual(); using (var d = v.RenderOpen()) f(d); var r = new RenderTargetBitmap(Taille, Taille, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r; }

        public static BitmapSource Telechargements()
        {
            return Libre(delegate(DrawingContext d)
            {
                d.DrawGeometry(Degrade("#3FA9E8", "#2B8FD6"), null, Geometry.Parse("M 14,26 Q 14,18 22,18 H 46 Q 51,18 54,22 L 58,27 H 106 Q 114,27 114,35 V 60 H 14 Z"));
                d.DrawRoundedRectangle(Dessin.B("#30000000"), null, new Rect(12, 38, 104, 72), 10, 10); d.DrawRoundedRectangle(Degrade("#8FD8FF", "#4DB4F2"), null, new Rect(12, 36, 104, 72), 10, 10); d.DrawLine(new Pen(Dessin.B("#90FFFFFF"), 1.6), new Point(20, 37), new Point(108, 37));
                var p = new Pen(Dessin.B("#1F7DBB"), 5.6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
                d.DrawEllipse(null, new Pen(Dessin.B("#1F7DBB"), 4.4), new Point(64, 72), 22, 22); d.DrawLine(p, new Point(64, 61), new Point(64, 82)); d.DrawGeometry(null, p, Geometry.Parse("M 55.5,74 L 64,82.5 L 72.5,74"));
            });
        }

        public static BitmapSource Corbeille(bool pleine)
        {
            return Libre(delegate(DrawingContext d)
            {
                var corps = Geometry.Parse("M 26,24 L 34,106 Q 35,114 43,114 H 85 Q 93,114 94,106 L 102,24 Z");
                d.DrawGeometry(Degrade("#B8EDF1F8", "#90C2CAD8"), null, corps);
                if (pleine)
                {
                    d.PushClip(corps); string[] c = { "#FFFFFF", "#E8EBF2", "#F6F7FB", "#DDE2EC", "#FFFFFF" };
                    string[] t = { "M 30,34 L 52,20 L 66,40 L 50,60 L 32,54 Z", "M 58,26 L 86,18 L 98,40 L 78,56 L 60,48 Z", "M 36,58 L 62,50 L 74,74 L 52,90 L 38,80 Z", "M 66,54 L 94,48 L 92,78 L 72,84 Z", "M 44,86 L 74,78 L 88,96 L 78,112 L 46,110 Z" };
                    for (int i = 0; i < t.Length; i++) { var g = Geometry.Parse(t[i]); d.DrawGeometry(Dessin.B(c[i]), new Pen(Dessin.B("#28405070"), 1.4), g); } d.Pop();
                }
                var p = new Pen(Dessin.B("#55FFFFFF"), 2.2); for (int i = 0; i < 6; i++) d.DrawLine(p, new Point(37 + i * 10.8, 36), new Point(41.5 + i * 9, 104));
                d.DrawGeometry(null, new Pen(Dessin.B("#90FFFFFF"), 2), corps); d.DrawEllipse(Dessin.B(pleine ? "#00000000" : "#4A5E6A80"), new Pen(Degrade("#FFFFFF", "#C4CCDA"), 4), new Point(64, 24), 39, 7.4);
            });
        }
    }

    // Une plaque de verre qui reagit au doigt : elle s'eclaire au survol et s'enfonce au clic.
    class Plaque : Grid
    {
        readonly Border eclat, reflet; readonly RadialGradientBrush lueur = new RadialGradientBrush(Color.FromArgb(70, 255, 255, 255), Color.FromArgb(0, 255, 255, 255)) { MappingMode = BrushMappingMode.Absolute, RadiusX = 85, RadiusY = 85 }; Image vitre; static event Action<Plaque, Point, bool> Onde; readonly ScaleTransform z = new ScaleTransform(1, 1); public Action Clic; bool appui;
        public Plaque(double x, double y, double l, double h, double r)
        {
            Width = l; Height = h; HorizontalAlignment = HorizontalAlignment.Left; VerticalAlignment = VerticalAlignment.Top; Margin = new Thickness(x, y, 0, 0); Rayon = r;
            RenderTransform = z; RenderTransformOrigin = new Point(.5, .5); Background = Brushes.Transparent; Clip = null;
            eclat = new Border { CornerRadius = new CornerRadius(r), Background = Brushes.White, Opacity = 0, IsHitTestVisible = false };
            // Un reflet suit la souris sur chaque plaque ; celles qui se cliquent s'eclairent et grossissent aussi.
            reflet = new Border { CornerRadius = new CornerRadius(r), Background = lueur, Opacity = 0, IsHitTestVisible = false }; MouseMove += delegate(object o, MouseEventArgs e) { lueur.Center = lueur.GradientOrigin = e.GetPosition(this); };
            MouseEnter += delegate { reflet.BeginAnimation(OpacityProperty, Ui.Anim(reflet.Opacity, 1, 150)); if (Clic == null) return; eclat.BeginAnimation(OpacityProperty, Ui.Anim(eclat.Opacity, .1, 120)); var a = new DoubleAnimation(Doser(1.04), TimeSpan.FromMilliseconds(260)) { EasingFunction = new BackEase { Amplitude = .7, EasingMode = EasingMode.EaseOut } }; z.BeginAnimation(ScaleTransform.ScaleXProperty, a); z.BeginAnimation(ScaleTransform.ScaleYProperty, a); };
            MouseLeave += delegate { if (appui) Eteindre(); appui = false; reflet.BeginAnimation(OpacityProperty, Ui.Anim(reflet.Opacity, 0, 240)); eclat.BeginAnimation(OpacityProperty, Ui.Anim(eclat.Opacity, 0, 180)); Echelle(1, 180); };
            MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { if (Clic == null) return; appui = true; bool vif = Direct.Toucher(vitre, e.GetPosition(this), .95, false); eclat.BeginAnimation(OpacityProperty, Ui.Anim(eclat.Opacity, vif ? .05 : .16, 80)); if (vif && Onde != null) Onde(this, PointToScreen(e.GetPosition(this)), false); Echelle(Doser(vif ? 1.085 : .955), vif ? 170 : 90); e.Handled = true; };
            Loaded += delegate { Onde -= Recevoir; Onde += Recevoir; }; Unloaded += delegate { Onde -= Recevoir; };
            MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { if (!appui) return; appui = false; Eteindre(); eclat.BeginAnimation(OpacityProperty, Ui.Anim(eclat.Opacity, .08, 160)); Rebond(); e.Handled = true; if (Clic != null) Clic(); };
        }
        double Doser(double v) { return 1 + (v - 1) * Math.Min(1, 100 / Math.Max(Width, Height)); } // une grande plaque ne grossit pas de plus de pixels qu'une petite
        // Pour le verre liquide (Nappe.cs) : cacher son propre verre, et dire ou elle en est.
        public void Nue(bool oui) { if (vitre != null) vitre.Opacity = oui ? 0 : 1; }
        // Un verre qu'on remplace : l'ancien sans son contenu, le neuf d'abord presque invisible (voir Centre.Relayer). L'opacite se met autour du verre :
        // sur l'image elle-meme, WPF l'applique avant l'effet, et le verre devient noir au lieu de s'effacer.
        readonly Grid tour = new Grid { IsHitTestVisible = false }; public void Verre_(double o) { tour.Opacity = o; } public void Paraitre() { tour.Opacity = 1; var a = Ui.Anim(0, 1, 180); a.FillBehavior = FillBehavior.Stop; tour.BeginAnimation(OpacityProperty, a); }
        public void Depouiller() { Clic = null; ToolTip = null; IsHitTestVisible = false; while (Children.Count > 3) Children.RemoveAt(3); }
        public double Grandeur { get { return z.ScaleX; } } EffetVerre Effet { get { return vitre == null ? null : vitre.Effect as EffetVerre; } }
        public double Teinte { get { var e = Effet; return e == null ? 0 : (double)e.GetValue(EffetVerre.TeinteProperty); } }
        public System.Windows.Media.Media3D.Point4D Lueur { get { var e = Effet; return e == null ? new System.Windows.Media.Media3D.Point4D() : (System.Windows.Media.Media3D.Point4D)e.GetValue(EffetVerre.DoigtProperty); } }
        public void Laisser() { if (appui) Eteindre(); appui = false; Echelle(1, 200); } // l'appui est devenu un geste : plus de clic
        void Eteindre() { Direct.Toucher(vitre, new Point(), 0, true); if (Onde != null) Onde(this, new Point(), true); }
        // La lumiere d'une plaque qu'on touche deborde un peu sur ses voisines.
        void Recevoir(Plaque de, Point p, bool lache) { if (de == this || vitre == null || !IsVisible) return; if (lache) { Direct.Toucher(vitre, p, 0, true); return; } p = PointFromScreen(p); double dx = Math.Max(0, Math.Max(-p.X, p.X - Width)), dy = Math.Max(0, Math.Max(-p.Y, p.Y - Height)), d = Math.Sqrt(dx * dx + dy * dy); if (d < 90) Direct.Toucher(vitre, p, .6 * (1 - d / 110), false); }
        public double Rayon;
        public void Cuire(Zone zone, double ox, double oy, double voile) { tour.Children.Add(vitre = Verre.Plaque(Verre.Cuire(zone, ox + Margin.Left, oy + Margin.Top, Width, Height, Rayon, voile, .30))); Children.Insert(0, tour); Children.Insert(1, eclat); Children.Insert(2, reflet); }
        void Echelle(double v, int ms) { z.BeginAnimation(ScaleTransform.ScaleXProperty, Ui.Anim(z.ScaleX, v, ms)); z.BeginAnimation(ScaleTransform.ScaleYProperty, Ui.Anim(z.ScaleY, v, ms)); }
        public void Soulever(bool oui) { Echelle(oui ? 1.06 : 1, 150); BeginAnimation(OpacityProperty, Ui.Anim(Opacity, oui ? .92 : 1, 150)); }
        void Rebond()
        {
            var a = new DoubleAnimation(z.ScaleX, 1, TimeSpan.FromMilliseconds(420)) { EasingFunction = new ElasticEase { Oscillations = 1, Springiness = 6, EasingMode = EasingMode.EaseOut } };
            z.BeginAnimation(ScaleTransform.ScaleXProperty, a); z.BeginAnimation(ScaleTransform.ScaleYProperty, a);
        }
        public void Entrer(int retard)
        {
            Opacity = 0; var o = Ui.Anim(0, 1, 190); o.BeginTime = TimeSpan.FromMilliseconds(retard); BeginAnimation(OpacityProperty, o);
            var a = Ui.Anim(.86, 1, 300); a.EasingFunction = new BackEase { Amplitude = .35, EasingMode = EasingMode.EaseOut }; a.BeginTime = o.BeginTime; z.BeginAnimation(ScaleTransform.ScaleXProperty, a); z.BeginAnimation(ScaleTransform.ScaleYProperty, a);
            // Le temps d'entrer, la tuile bouge comme une image toute faite ; ensuite elle est de nouveau dessinee en vrai.
            if (vitre != null && vitre.Effect != null) { CacheMode = new BitmapCache { SnapsToDevicePixels = true }; var f = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(retard + 420) }; f.Tick += delegate { f.Stop(); CacheMode = null; }; f.Start(); }
        }
        public void Poser(FrameworkElement e, double x, double y) { e.HorizontalAlignment = HorizontalAlignment.Left; e.VerticalAlignment = VerticalAlignment.Top; e.Margin = new Thickness(x, y, 0, 0); Children.Add(e); }
    }
}

namespace GlowUp
{
    // Planche de controle : tous les symboles et toutes les tuiles maison sur une image.
    static class Planche
    {
        // Les icones du PC en clair puis en sombre, l'une a cote de l'autre : GlowUp.exe --apercu-icones fichier.png [page]
        public static BitmapSource Icones(int page)
        {
            dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")); var ids = new List<string>(); foreach (dynamic i in sh.NameSpace("shell:AppsFolder").Items()) { string id = i.Path; if (!id.StartsWith("http")) ids.Add(id); } ids.Sort();
            var g = new WrapPanel { Background = Dessin.B("#3A4C80"), Width = 1260 }; const int N = 54; for (int k = page * N; k < Math.Min(ids.Count, (page + 1) * N); k++)
            {
                var b = Applis.IconeSure("shell:AppsFolder\\" + ids[k], 128, 1500, System.Threading.ApartmentState.MTA) as BitmapSource; if (b == null) continue; var s = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 4, 6, 4) };
                foreach (var t in new[] { Tuile.Habiller(b, false), Tuile.Habiller(b, true) }) { var im = new Image { Source = t, Width = 64, Height = 64 }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); s.Children.Add(im); } s.Children.Insert(0, new TextBlock { Text = k.ToString(), FontSize = 9, Foreground = Brushes.White, Width = 14 }); g.Children.Add(s);
            }
            return Dessin.Rendu(g, 1260, 660);
        }
        public static BitmapSource Tout()
        {
            var g = new WrapPanel { Background = Dessin.B("#2B3A78"), Width = 1100 };
            foreach (var n in Sym.Noms) { var s = new StackPanel { Width = 78, Margin = new Thickness(4) }; s.Children.Add(new Sym(n, 48, Brushes.White)); s.Children.Add(new TextBlock { Text = n, Foreground = Brushes.White, FontSize = 11, FontFamily = Police.Texte, TextAlignment = TextAlignment.Center }); g.Children.Add(s); }
            foreach (var b in new[] { Tuile.Explorateur(), Tuile.Launchpad(), Tuile.Calendrier(DateTime.Now), Tuile.Reglages(), Tuile.Telechargements(), Tuile.Corbeille(false), Tuile.Corbeille(true) }) g.Children.Add(new Image { Source = b, Width = 128, Height = 128, Margin = new Thickness(6) });
            return Dessin.Rendu(g, 1100, 760);
        }
    }
}
