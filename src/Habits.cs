// GlowUp, habits des icones : claires, sombres, transparentes ou teintees, comme « Style des icones » sur le Mac. C# 5 / WPF.
// L'icone sombre est tiree de l'icone d'origine : son fond est reconnu puis remplace par le degrade anthracite d'Apple, le dessin garde ses couleurs.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GlowUp
{
    static class Habits
    {
        public const string Haut = "#37373B", Bas = "#161618";
        // « Nuit » : Windows est en mode sombre. Lu une fois, puis a chaque changement signale par le registre (Guet).
        static bool? nuit; public static void Essai(bool n) { nuit = n; } public static bool Nuit { get { if (nuit == null) nuit = Materiel.Sombre; return nuit.Value; } }
        public static void Observer() { bool n = Materiel.Sombre; if (n == Nuit) return; nuit = n; if (Relire()) Applis.Vetir(); if (LeDock.Moi != null) LeDock.Moi.Rafraichir(); }

        static string actuel; public static volatile int Version = 1; public static string Choix { get { return Reglages.Texte("icones", "auto"); } }
        // « clair », « sombre », « transparent » ou « teinte » ; en automatique, l'apparence de Windows decide.
        public static string Actuel { get { if (actuel == null) Relire(); return actuel; } }
        public static bool Relire() { string c = Choix, n = c == "auto" ? (Nuit ? "sombre" : "clair") : c, avant = actuel; actuel = n; bool change = avant != null && avant != n; if (change) Version++; return change; }
        public static bool Clair { get { return Actuel == "clair"; } }
        public static Color Teinte { get { return Dessin.C(Reglages.Texte("iconesteinte", "#0A84FF")); } }
        public static void Choisir(string c) { Reglages.Ecrire("icones", c); if (!Relire() && c == "teinte") Version++; Applis.Vetir(); }

        public static IEnumerable<Article> Menu()
        {
            string c = Choix; yield return Article.Choix(Tr._("Automatique"), c == "auto", delegate { Choisir("auto"); }); yield return Article.Sep;
            yield return Article.Choix(Tr._("Claires"), c == "clair", delegate { Choisir("clair"); }); yield return Article.Choix(Tr._("Sombres"), c == "sombre", delegate { Choisir("sombre"); }); yield return Article.Choix(Tr._("Transparentes"), c == "transparent", delegate { Choisir("transparent"); });
            yield return Article.Sous(Tr._("Teintées"), delegate { return Enumerable.Range(0, Theme.Teintes.GetLength(0)).Select(i => { string t = Theme.Teintes[i, 0]; return Article.Choix(Theme.Teintes[i, 1], c == "teinte" && Reglages.Texte("iconesteinte", "#0A84FF") == t, delegate { Reglages.Ecrire("iconesteinte", t); Choisir("teinte"); }); }); });
        }

        // --- de l'icone d'origine a l'icone sombre ---
        static double Monter(double a, double b, double x) { x = (x - a) / (b - a); x = x < 0 ? 0 : x > 1 ? 1 : x; return x * x * (3 - 2 * x); }
        static double Lum(double b, double g, double r) { return .114 * b + .587 * g + .299 * r; }
        static double Sat(double b, double g, double r) { double h = Math.Max(b, Math.Max(g, r)), l = Math.Min(b, Math.Min(g, r)); return h < 1 ? 0 : (h - l) / h; }

        // Le fond d'une icone pleine, vu comme un degrade : bleu, vert, rouge = a + b.x + c.y ; null si le bord n'est pas uni (photo, dessin).
        public static double[][] Fond(byte[] q, int l, int h)
        {
            var pts = new List<double[]>(); foreach (double m in new[] { .045, .07, .095 }) for (int i = 0; i <= 28; i++)
                {
                    double t = .24 + .52 * i / 28; foreach (var p in new[] { new[] { t, m }, new[] { t, 1 - m }, new[] { m, t }, new[] { 1 - m, t } }) { int x = Math.Min(l - 1, (int)(p[0] * l)), y = Math.Min(h - 1, (int)(p[1] * h)), o = (y * l + x) * 4; if (q[o + 3] > 225) pts.Add(new[] { p[0], p[1], q[o], q[o + 1], q[o + 2] }); }
                }
            if (pts.Count < 200) return null; var tous = pts; double[][] f = null; for (int tour = 0; tour < 3; tour++) { f = new[] { Droite(pts, 2), Droite(pts, 3), Droite(pts, 4) }; var g = f; var pres = tous.Where(p => Ecart(g, p) < 30).ToList(); if (pres.Count < tous.Count * .74) return null; pts = pres; } return f;
        }
        static double Ecart(double[][] f, double[] p) { double e = 0; for (int k = 0; k < 3; k++) e = Math.Max(e, Math.Abs(f[k][0] + f[k][1] * p[0] + f[k][2] * p[1] - p[2 + k])); return e; }
        // Moindres carres : v = a + b.x + c.y
        static double[] Droite(List<double[]> p, int k)
        {
            double n = p.Count, mx = p.Average(q => q[0]), my = p.Average(q => q[1]), mv = p.Average(q => q[k]), xx = 0, yy = 0, xy = 0, xv = 0, yv = 0; foreach (var q in p) { double a = q[0] - mx, b = q[1] - my, v = q[k] - mv; xx += a * a; yy += b * b; xy += a * b; xv += a * v; yv += b * v; }
            double d = xx * yy - xy * xy; if (d < 1e-6) return new[] { mv, 0, 0 }; double bb = (xv * yy - yv * xy) / d, cc = (yv * xx - xv * xy) / d; return new[] { mv - bb * mx - cc * my, bb, cc };
        }
        // La couleur du fond, assez vive pour porter le dessin sur du noir.
        static double[] Vive(double b, double g, double r)
        {
            double h = Math.Max(b, Math.Max(g, r)), l = Math.Min(b, Math.Min(g, r)); if (h - l < 28) return new[] { 238.0, 236, 235 }; double z = 255 / h; b *= z; g *= z; r *= z; double u = Lum(b, g, r), k = u < 118 ? (118 - u) / (255 - u) : 0; return new[] { b + (255 - b) * k, g + (255 - g) * k, r + (255 - r) * k };
        }

        // q : l'icone decoupee au plus juste (bleu, vert, rouge, opacite). Rend le dessin seul, pret a etre pose sur l'anthracite ; « plein » : il occupe toute la tuile.
        public static byte[] Detourer(byte[] q, int l, int h, double[][] f, bool dense, out bool garde)
        {
            var s = (byte[])q.Clone(); garde = false; if (f != null)
            {
                double b0 = f[0][0] + (f[0][1] + f[0][2]) / 2, g0 = f[1][0] + (f[1][1] + f[1][2]) / 2, r0 = f[2][0] + (f[2][1] + f[2][2]) / 2, u0 = Lum(b0, g0, r0); if (u0 < 64 && Math.Max(b0, Math.Max(g0, r0)) < 120) { garde = true; return s; } // deja sombre : on n'y touche pas
                bool blanc = u0 > 205 && Sat(b0, g0, r0) < .16; var vif = Vive(b0, g0, r0); double noirs = 0, tous = 0;
                for (int y = 0; y < h; y += 2) for (int x = 0; x < l; x += 2) { int o = (y * l + x) * 4; if (q[o + 3] < 200) continue; double u = (x + .5) / l, v = (y + .5) / h, e = 0; for (int k = 0; k < 3; k++) e = Math.Max(e, Math.Abs(q[o + k] - f[k][0] - f[k][1] * u - f[k][2] * v)); if (e < 60) continue; tous++; if (Lum(q[o], q[o + 1], q[o + 2]) < 85 && Sat(q[o], q[o + 1], q[o + 2]) < .4) noirs++; }
                bool noir = tous > 0 && noirs / tous > .55; var c = new double[3]; var d = new double[3];
                for (int y = 0; y < h; y++) for (int x = 0; x < l; x++)
                    {
                        int o = (y * l + x) * 4; if (q[o + 3] == 0) continue; double u = (x + .5) / l, v = (y + .5) / h, e = 0, bas = 255, pbas = 255; for (int k = 0; k < 3; k++) { c[k] = Math.Max(0, Math.Min(255, f[k][0] + f[k][1] * u + f[k][2] * v)); e = Math.Max(e, Math.Abs(q[o + k] - c[k])); bas = Math.Min(bas, c[k]); pbas = Math.Min(pbas, q[o + k]); }
                        double m = Monter(12, 58, e); for (int k = 0; k < 3; k++) d[k] = m > .02 ? Math.Max(0, Math.Min(255, (q[o + k] - c[k] * (1 - m)) / m)) : 0;
                        if (!blanc)
                        {
                            // Dessin blanc sur couleur : il prend la couleur du fond, comme sur le Mac (Messages, Telephone).
                            double t = Math.Max(0, Math.Min(1, (pbas - bas) / Math.Max(1, 255 - bas))), r = 0; for (int k = 0; k < 3; k++) r = Math.Max(r, Math.Abs(c[k] + (255 - c[k]) * t - q[o + k])); double autre = Monter(34, 78, r); if (noir && Lum(d[0], d[1], d[2]) < 90) { for (int k = 0; k < 3; k++) d[k] = vif[k]; }
                            else { double a = t * (1 - autre) + m * autre; for (int k = 0; k < 3; k++) d[k] = vif[k] * (1 - autre) + d[k] * autre; m = a; }
                        }
                        for (int k = 0; k < 3; k++) s[o + k] = (byte)d[k]; s[o + 3] = (byte)(q[o + 3] * m);
                    }
                if (!blanc) return s;
            }
            if (dense) return s; // un ecran noir (invite de commandes) reste un ecran noir
            // Ce qui est noir ou gris fonce disparaitrait sur l'anthracite : un dessin tout noir devient blanc, le reste est eclairci.
            double sombres = 0, total = 0; for (int o = 0; o < s.Length; o += 4) { double a = s[o + 3]; if (a < 40) continue; total += a; if (Lum(s[o], s[o + 1], s[o + 2]) < 92 && Sat(s[o], s[o + 1], s[o + 2]) < .38) sombres += a; }
            bool inverse = total > 0 && sombres / total > .62; for (int o = 0; o < s.Length; o += 4)
            {
                if (s[o + 3] < 3) continue; double u = Lum(s[o], s[o + 1], s[o + 2]), t = 1 - Monter(.25, .55, Sat(s[o], s[o + 1], s[o + 2])); if (u < 30) t = Math.Max(t, .75); if (t <= 0) continue; double n = inverse ? 246 - .82 * u : u < 104 ? u + (104 - u) * .62 : u; for (int k = 0; k < 3; k++) { double p = Math.Max(0, Math.Min(255, inverse ? n + (s[o + k] - u) * .4 : s[o + k] + n - u)); s[o + k] = (byte)(s[o + k] * (1 - t) + p * t); }
            }
            return s;
        }

        // --- de l'icone sombre a la transparente ou a la teintee ---
        static readonly byte[] forme = Forme();
        static byte[] Forme() { const int T = Tuile.Taille; var v = new DrawingVisual(); using (var d = v.RenderOpen()) d.DrawGeometry(Brushes.White, null, Verre.Carre(Tuile.Bord, Tuile.Bord - 1, Tuile.Cote)); var r = new RenderTargetBitmap(T, T, 96, 96, PixelFormats.Pbgra32); r.Render(v); var p = new byte[T * T * 4]; r.CopyPixels(p, T * 4, 0); var a = new byte[T * T]; for (int i = 0; i < a.Length; i++) a[i] = p[i * 4 + 3]; return a; }
        public static BitmapSource Finir(BitmapSource sombre)
        {
            string s = Actuel; if (sombre == null || s == "sombre" || s == "clair") return sombre; const int T = Tuile.Taille; if (sombre.PixelWidth != T || sombre.PixelHeight != T) return sombre;
            var p = new byte[T * T * 4]; new FormatConvertedBitmap(sombre, PixelFormats.Bgra32, null, 0).CopyPixels(p, T * 4, 0); var v = new double[T * T]; var haut = new List<double>(); Color c1 = Dessin.C(Haut), c2 = Dessin.C(Bas), te = Teinte; bool verre = s == "transparent";
            for (int y = 0; y < T; y++) for (int x = 0; x < T; x++) { int i = y * T + x, o = i * 4; if (forme[i] < 128) continue; double fond = c1.B + (c2.B - c1.B) * y / T, m = Math.Max(p[o], Math.Max(p[o + 1], p[o + 2])); v[i] = Math.Max(0, .55 * m + .45 * Lum(p[o], p[o + 1], p[o + 2]) - fond - 5); if (v[i] > 12) haut.Add(v[i]); }
            haut.Sort(); double pic = haut.Count < 20 ? 160 : Math.Max(40, haut[(int)(haut.Count * .9)]); var q = new byte[T * T * 4];
            for (int y = 0; y < T; y++) for (int x = 0; x < T; x++)
                {
                    int i = y * T + x, o = i * 4; double a = forme[i] / 255.0, m = Math.Pow(Math.Min(1, v[i] / pic), .85), k = (double)y / T; if (a <= 0) { q[o + 3] = p[o + 3]; continue; }
                    if (verre) { double f = .30 - .12 * k, z = f + (1 - f) * m * .97; q[o] = q[o + 1] = q[o + 2] = (byte)(255 * z * a); q[o + 3] = (byte)(255 * Math.Max(z, p[o + 3] / 255.0 * (1 - a)) * a); }
                    else { double b = 1 - k * .4; q[o] = (byte)(a * ((22 + te.B * .16) * b * (1 - m) + (te.B + (255 - te.B) * .30 * m) * m)); q[o + 1] = (byte)(a * ((22 + te.G * .16) * b * (1 - m) + (te.G + (255 - te.G) * .30 * m) * m)); q[o + 2] = (byte)(a * ((22 + te.R * .16) * b * (1 - m) + (te.R + (255 - te.R) * .30 * m) * m)); q[o + 3] = (byte)(255 * a); }
                }
            var w = new DrawingVisual(); using (var d = w.RenderOpen()) { if (!verre) for (int i = 4; i >= 1; i--) d.DrawGeometry(Dessin.B("#0E000000"), new Pen(Dessin.B("#0E000000"), i * 1.6), Verre.Carre(Tuile.Bord, Tuile.Bord + 1, Tuile.Cote)); var img = BitmapSource.Create(T, T, 96, 96, PixelFormats.Pbgra32, null, q, T * 4); d.DrawImage(img, new Rect(0, 0, T, T)); d.DrawGeometry(null, new Pen(new LinearGradientBrush(Dessin.C(verre ? "#C8FFFFFF" : "#50FFFFFF"), Dessin.C(verre ? "#46FFFFFF" : "#18FFFFFF"), 90), 1.6), Verre.Carre(Tuile.Bord + .8, Tuile.Bord - .2, Tuile.Cote - 1.6)); }
            var r = new RenderTargetBitmap(T, T, 96, 96, PixelFormats.Pbgra32); r.Render(w); r.Freeze(); return r;
        }
    }
}
