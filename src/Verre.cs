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
        public int X, Y, L, H; public byte[] Px;
        public void Lire(double x, double y, double[] c)
        {
            x -= X + .5; y -= Y + .5; if (x < 0) x = 0; if (y < 0) y = 0; if (x > L - 1.001) x = L - 1.001; if (y > H - 1.001) y = H - 1.001;
            int i = (int)x, j = (int)y; double u = x - i, v = y - j; int o = (j * L + i) * 4, p = L > 1 ? 4 : 0, q = H > 1 ? L * 4 : 0;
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

        public static Zone Ecran(int x, int y, int l, int h, int flou)
        {
            using (var b = new D.Bitmap(l, h, D.Imaging.PixelFormat.Format32bppRgb))
            {
                using (var g = D.Graphics.FromImage(b)) g.CopyFromScreen(x, y, 0, 0, new D.Size(l, h));
                var d = b.LockBits(new D.Rectangle(0, 0, l, h), D.Imaging.ImageLockMode.ReadOnly, D.Imaging.PixelFormat.Format32bppRgb);
                var z = new Zone { X = x, Y = y, L = l, H = h, Px = new byte[l * h * 4] };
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

        // Trois passages de moyenne glissante : tres proche d'un flou gaussien, et rapide.
        static void Flouter(Zone z, int r)
        {
            if (r < 1) return; var a = z.Px; var b = new byte[a.Length];
            for (int p = 0; p < 3; p++) { Passe(a, b, z.L, z.H, 4, z.L * 4, r); Passe(b, a, z.H, z.L, z.L * 4, 4, r); }
        }
        static void Passe(byte[] s, byte[] d, int n, int lignes, int pas, int saut, int r)
        {
            int t = 2 * r + 1;
            System.Threading.Tasks.Parallel.For(0, lignes, j =>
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

        // Le verre : refraction au bord (la lentille), teinte adaptee a la clarte du fond, filet de lumiere, ombre portee.
        // L'image rendue deborde de « Marge » pixels de chaque cote (pour l'ombre). « voile » : opacite minimale de la teinte.
        public static BitmapSource Cuire(Zone z, double x, double y, double l, double h, double r, double voile, double ombre)
        {
            const int M = Marge; int L = (int)Math.Ceiling(l) + 2 * M, H = (int)Math.Ceiling(h) + 2 * M; r = Math.Min(r, Math.Min(l, h) / 2);
            double bord = Math.Min(Math.Max(10, r), 20), force = bord * 1.25, clair = z.Clarte(x, y, l, h);
            double ta = Math.Max(voile, clair < .02 ? 0 : 1 - .40 / clair); if (ta > .72) ta = .72; double seuil = voile >= .4 ? 84 : voile >= .15 ? 100 : 999;
            var px = new byte[L * H * 4];
            System.Threading.Tasks.Parallel.For(0, H, j =>
            {
                var c = new double[3]; var c2 = new double[3];
                for (int i = 0; i < L; i++)
                {
                    double ax = i + .5 - M - l / 2, ay = j + .5 - M - h / 2, nx, ny, dist = Distance(ax, ay, l, h, r, out nx, out ny), d = -dist;
                    double a = d + .5; a = a < 0 ? 0 : a > 1 ? 1 : a; int o = (j * L + i) * 4; double sa = 0;
                    if (a < 1)
                    {
                        double qx, qy, e = Distance(ax, ay - 4, l, h, r, out qx, out qy) / (M - 4.0); e = 1 - (e + .35) / 1.35; e = e < 0 ? 0 : e > 1 ? 1 : e;
                        sa = e * e * (3 - 2 * e) * ombre; if (dist > 0 && dist < 1.4) sa = Math.Max(sa, .16 * (1.4 - dist) / 1.4 + sa);
                    }
                    if (a <= 0) { px[o + 3] = (byte)(sa * 255); continue; }
                    double t = 1 - d / bord; t = t < 0 ? 0 : t > 1 ? 1 : t; double lentille = force * (1 - Math.Sqrt(Math.Max(0, 1 - t * t)));
                    double sx = x + l / 2 + ax, sy = y + h / 2 + ay; z.Lire(sx - nx * lentille, sy - ny * lentille, c);
                    if (lentille > .8) { z.Lire(sx - nx * lentille * 1.12, sy - ny * lentille * 1.12, c2); c[2] = c2[2]; z.Lire(sx - nx * lentille * .9, sy - ny * lentille * .9, c2); c[0] = c2[0]; }
                    double g = .114 * c[0] + .587 * c[1] + .299 * c[2];
                    double lum = Math.Abs(nx * .36 - ny * .93), filet = 1 - Math.Abs(d - .9) / 1.0; if (filet < 0) filet = 0;
                    double blanc = filet * (.16 + .62 * Math.Pow(lum, 1.7)) + t * t * t * (.05 + .10 * lum) + .035 * (1 - (ay + h / 2) / h); if (blanc > .9) blanc = .9;
                    double gt = g * (1 - ta) + (g * .22 + 14) * ta, frein = gt > seuil ? (seuil + (gt - seuil) * .25) / gt : 1; // un fond tres clair est retenu, le texte blanc reste lisible (sauf Dock et widgets, poses sur le fond d'ecran)
                    for (int k = 0; k < 3; k++)
                    {
                        double v = g + (c[k] - g) * 1.22; v = v * (1 - ta) + (g * .10 + v * .12 + 14) * ta; v *= frein; v += (255 - v) * blanc; v = v < 0 ? 0 : v > 255 ? 255 : v;
                        px[o + k] = (byte)(v * a);
                    }
                    px[o + 3] = (byte)(255 * (a + (1 - a) * sa));
                }
            });
            var s = BitmapSource.Create(L, H, 96, 96, PixelFormats.Pbgra32, null, px, L * 4); s.Freeze(); return s;
        }

        // Distance signee au bord d'un rectangle arrondi (negative dedans) et direction vers l'exterieur.
        static double Distance(double x, double y, double l, double h, double r, out double nx, out double ny)
        {
            double qx = Math.Abs(x) - (l / 2 - r), qy = Math.Abs(y) - (h / 2 - r), sx = x < 0 ? -1 : 1, sy = y < 0 ? -1 : 1;
            if (qx > 0 && qy > 0) { double n = Math.Sqrt(qx * qx + qy * qy); nx = sx * qx / n; ny = sy * qy / n; return n - r; }
            if (qx > qy) { nx = sx; ny = 0; return qx - r; }
            nx = 0; ny = sy; return qy - r;
        }

        public static Image Plaque(BitmapSource b) { return new Image { Source = b, Width = b.PixelWidth, Height = b.PixelHeight, Margin = new Thickness(-Marge), Stretch = Stretch.None, IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top }; }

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
            { "croix", new object[] { "M 7,7 L 17,17 M 17,7 L 7,17", 2.4 } },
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
            { "pile", new object[] { "M 7,9 H 17 A 2.2,2.2 0 0 1 19.2,11.2 V 18.4 A 2.2,2.2 0 0 1 17,20.6 H 7 A 2.2,2.2 0 0 1 4.8,18.4 V 11.2 A 2.2,2.2 0 0 1 7,9 Z", 0.0, "M 6.6,6.2 H 17.4 M 8.6,3.4 H 15.4", 1.7 } },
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
        public const int Taille = 128; const double Bord = 6, Cote = Taille - 2 * Bord;
        static Brush Degrade(string a, string b) { var g = new LinearGradientBrush(Dessin.C(a), Dessin.C(b), 90); g.Freeze(); return g; }

        public static BitmapSource Rendre(Action<DrawingContext> f, string haut, string bas)
        {
            var v = new DrawingVisual(); var forme = Verre.Carre(Bord, Bord - 1, Cote);
            using (var d = v.RenderOpen())
            {
                for (int i = 4; i >= 1; i--) d.DrawGeometry(Dessin.B("#0E000000"), new Pen(Dessin.B("#0E000000"), i * 1.6), Verre.Carre(Bord, Bord + 1, Cote));
                d.DrawGeometry(Degrade(haut, bas), null, forme); d.PushClip(forme); f(d); d.Pop();
                var rim = new LinearGradientBrush(Dessin.C("#8CFFFFFF"), Dessin.C("#1EFFFFFF"), 90); d.DrawGeometry(null, new Pen(rim, 1.6), Verre.Carre(Bord + .8, Bord - .2, Cote - 1.6));
            }
            var r = new RenderTargetBitmap(Taille, Taille, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r;
        }

        // Une icone deja carree remplit la tuile ; les autres sont centrees sur un fond clair (ou sombre si elles sont blanches).
        public static BitmapSource Habiller(BitmapSource s)
        {
            var c = new FormatConvertedBitmap(s, PixelFormats.Bgra32, null, 0); int l = c.PixelWidth, h = c.PixelHeight; var px = new byte[l * h * 4]; c.CopyPixels(px, l * 4, 0);
            int x0 = l, y0 = h, x1 = -1, y1 = -1; double plein = 0, clair = 0, n = 0;
            for (int y = 0; y < h; y++) for (int x = 0; x < l; x++)
                {
                    int o = (y * l + x) * 4; if (px[o + 3] < 24) continue; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y;
                    if (px[o + 3] > 200) plein++; double mi = Math.Min(px[o], Math.Min(px[o + 1], px[o + 2])); if (mi > 205) clair++; n++;
                }
            if (x1 < 0) return s; double lb = x1 - x0 + 1, hb = y1 - y0 + 1; bool carre = Math.Abs(lb - hb) <= Math.Max(2, .05 * Math.Max(lb, hb)) && plein / (lb * hb) > .93; bool blanche = n > 0 && clair / n > .9;
            var coupe = new CroppedBitmap(c, new Int32Rect(x0, y0, (int)lb, (int)hb)); double z = carre ? Cote + 1 : Cote * .74, m = z / Math.Max(lb, hb); double w = lb * m, k = hb * m;
            return Rendre(delegate(DrawingContext d) { var im = new DrawingGroup(); RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); im.Children.Add(new ImageDrawing(coupe, new Rect((Taille - w) / 2, (Taille - 2 - k) / 2, w, k))); d.DrawDrawing(im); }, blanche ? "#5B6070" : "#FFFFFF", blanche ? "#2A2D38" : "#E6E8EF");
        }

        public static FormattedText Texte(string t, double taille, FontWeight p, Brush b, FontFamily f) { return new FormattedText(t, Tr.C, FlowDirection.LeftToRight, new Typeface(f, FontStyles.Normal, p, FontStretches.Normal), taille, b, null, TextFormattingMode.Ideal) { TextAlignment = TextAlignment.Center }; }

        // Un dossier ouvert ; « perso\\explorateur.png » (128 x 128) prend sa place.
        public static BitmapSource Explorateur()
        {
            try { var f = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "perso", "explorateur.png"); if (System.IO.File.Exists(f)) { var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.UriSource = new Uri(f); b.EndInit(); b.Freeze(); return b; } } catch (Exception e) { Journal.Noter("explorateur", e.Message); }
            return Rendre(delegate(DrawingContext d)
            {
                d.DrawGeometry(Dessin.B("#A6E3F6FF"), null, Geometry.Parse("M 26,42 Q 26,34 34,34 L 49,34 Q 53,34 55.5,37 L 59,41 L 94,41 Q 102,41 102,49 L 102,84 L 26,84 Z"));
                d.DrawGeometry(Degrade("#FFFFFF", "#CFE8FF"), null, Geometry.Parse("M 26,58 Q 26,51 33,51 L 95,51 Q 102,51 102,58 L 102,86 Q 102,94 94,94 L 34,94 Q 26,94 26,86 Z"));
            }, "#35C2FF", "#0A6CF1");
        }

        public static BitmapSource Launchpad()
        {
            string[] c = { "#FF5F57", "#FF9F0A", "#FFD60A", "#34C759", "#32ADE6", "#0A84FF", "#5E5CE6", "#BF5AF2", "#FF375F" };
            return Rendre(delegate(DrawingContext d) { for (int i = 0; i < 9; i++) { var g = Verre.Carre(27 + i % 3 * 27, 26 + i / 3 * 27, 20); d.DrawGeometry(Dessin.B(c[i]), null, g); } }, "#FFFFFF", "#E3E6EE");
        }

        public static BitmapSource Calendrier(DateTime j)
        {
            string mois = j.ToString("MMM", Tr.C).TrimEnd('.').ToUpper();
            return Rendre(delegate(DrawingContext d) { d.DrawText(Texte(mois, 21, FontWeights.SemiBold, Dessin.B("#FF3B30"), Police.Texte), new Point(64, 17)); d.DrawText(Texte(j.Day.ToString(), 66, FontWeights.Regular, Dessin.B("#1C1C1E"), Police.Titre), new Point(64, 34)); }, "#FFFFFF", "#F0F1F5");
        }

        public static BitmapSource Reglages()
        {
            return Rendre(delegate(DrawingContext d)
            {
                var centre = new Point(64, 63); d.DrawEllipse(Degrade("#4A4D57", "#2A2C33"), null, centre, 45, 45); var clair = Degrade("#F2F3F7", "#B9BCC6");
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
        readonly Border eclat, reflet; readonly RadialGradientBrush lueur = new RadialGradientBrush(Color.FromArgb(70, 255, 255, 255), Color.FromArgb(0, 255, 255, 255)) { MappingMode = BrushMappingMode.Absolute, RadiusX = 85, RadiusY = 85 }; readonly ScaleTransform z = new ScaleTransform(1, 1); public Action Clic; bool appui;
        public Plaque(double x, double y, double l, double h, double r)
        {
            Width = l; Height = h; HorizontalAlignment = HorizontalAlignment.Left; VerticalAlignment = VerticalAlignment.Top; Margin = new Thickness(x, y, 0, 0); Rayon = r;
            RenderTransform = z; RenderTransformOrigin = new Point(.5, .5); Background = Brushes.Transparent; Clip = null;
            eclat = new Border { CornerRadius = new CornerRadius(r), Background = Brushes.White, Opacity = 0, IsHitTestVisible = false };
            // Un reflet suit la souris sur chaque plaque ; celles qui se cliquent s'eclairent et grossissent aussi.
            reflet = new Border { CornerRadius = new CornerRadius(r), Background = lueur, Opacity = 0, IsHitTestVisible = false }; MouseMove += delegate(object o, MouseEventArgs e) { lueur.Center = lueur.GradientOrigin = e.GetPosition(this); };
            MouseEnter += delegate { reflet.BeginAnimation(OpacityProperty, Ui.Anim(reflet.Opacity, 1, 150)); if (Clic == null) return; eclat.BeginAnimation(OpacityProperty, Ui.Anim(eclat.Opacity, .1, 120)); var a = new DoubleAnimation(1.04, TimeSpan.FromMilliseconds(260)) { EasingFunction = new BackEase { Amplitude = .7, EasingMode = EasingMode.EaseOut } }; z.BeginAnimation(ScaleTransform.ScaleXProperty, a); z.BeginAnimation(ScaleTransform.ScaleYProperty, a); };
            MouseLeave += delegate { appui = false; reflet.BeginAnimation(OpacityProperty, Ui.Anim(reflet.Opacity, 0, 240)); eclat.BeginAnimation(OpacityProperty, Ui.Anim(eclat.Opacity, 0, 180)); Echelle(1, 180); };
            MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { if (Clic == null) return; appui = true; eclat.BeginAnimation(OpacityProperty, Ui.Anim(eclat.Opacity, .16, 80)); Echelle(.955, 90); e.Handled = true; };
            MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { if (!appui) return; appui = false; eclat.BeginAnimation(OpacityProperty, Ui.Anim(eclat.Opacity, .08, 160)); Rebond(); e.Handled = true; if (Clic != null) Clic(); };
        }
        public double Rayon;
        public void Cuire(Zone zone, double ox, double oy, double voile) { Children.Insert(0, Verre.Plaque(Verre.Cuire(zone, ox + Margin.Left, oy + Margin.Top, Width, Height, Rayon, voile, .30))); Children.Insert(1, eclat); Children.Insert(2, reflet); }
        void Echelle(double v, int ms) { z.BeginAnimation(ScaleTransform.ScaleXProperty, Ui.Anim(z.ScaleX, v, ms)); z.BeginAnimation(ScaleTransform.ScaleYProperty, Ui.Anim(z.ScaleY, v, ms)); }
        void Rebond()
        {
            var a = new DoubleAnimation(z.ScaleX, 1, TimeSpan.FromMilliseconds(420)) { EasingFunction = new ElasticEase { Oscillations = 1, Springiness = 6, EasingMode = EasingMode.EaseOut } };
            z.BeginAnimation(ScaleTransform.ScaleXProperty, a); z.BeginAnimation(ScaleTransform.ScaleYProperty, a);
        }
        public void Entrer(int retard)
        {
            Opacity = 0; var o = Ui.Anim(0, 1, 190); o.BeginTime = TimeSpan.FromMilliseconds(retard); BeginAnimation(OpacityProperty, o);
            var a = Ui.Anim(.86, 1, 300); a.EasingFunction = new BackEase { Amplitude = .35, EasingMode = EasingMode.EaseOut }; a.BeginTime = o.BeginTime; z.BeginAnimation(ScaleTransform.ScaleXProperty, a); z.BeginAnimation(ScaleTransform.ScaleYProperty, a);
        }
        public void Poser(FrameworkElement e, double x, double y) { e.HorizontalAlignment = HorizontalAlignment.Left; e.VerticalAlignment = VerticalAlignment.Top; e.Margin = new Thickness(x, y, 0, 0); Children.Add(e); }
    }
}

namespace GlowUp
{
    // Planche de controle : tous les symboles et toutes les tuiles maison sur une image.
    static class Planche
    {
        public static BitmapSource Tout()
        {
            var g = new WrapPanel { Background = Dessin.B("#2B3A78"), Width = 1100 };
            foreach (var n in Sym.Noms) { var s = new StackPanel { Width = 78, Margin = new Thickness(4) }; s.Children.Add(new Sym(n, 48, Brushes.White)); s.Children.Add(new TextBlock { Text = n, Foreground = Brushes.White, FontSize = 11, FontFamily = Police.Texte, TextAlignment = TextAlignment.Center }); g.Children.Add(s); }
            foreach (var b in new[] { Tuile.Explorateur(), Tuile.Launchpad(), Tuile.Calendrier(DateTime.Now), Tuile.Reglages(), Tuile.Telechargements(), Tuile.Corbeille(false), Tuile.Corbeille(true) }) g.Children.Add(new Image { Source = b, Width = 128, Height = 128, Margin = new Thickness(6) });
            return Dessin.Rendu(g, 1100, 760);
        }
    }
}
