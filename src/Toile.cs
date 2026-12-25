// GlowUp, l'atelier : des fonds d'ecran calcules point par point sur ce PC, a la taille exacte de l'ecran. Rien a telecharger, et un tirage au hasard n'existe nulle part ailleurs. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GlowUp
{
    static class Toile
    {
        struct K
        {
            public double R, G, B; public K(double r, double g, double b) { R = r; G = g; B = b; }
            public static K operator +(K a, K b) { return new K(a.R + b.R, a.G + b.G, a.B + b.B); } public static K operator *(K a, double k) { return new K(a.R * k, a.G * k, a.B * k); }
        }
        static K H(string s) { int n = Convert.ToInt32(s, 16); return new K((n >> 16) / 255.0, ((n >> 8) & 255) / 255.0, (n & 255) / 255.0); }
        static K[] Quatre(string s) { return s.Split(' ').Select(H).ToArray(); }
        static K Mele(K a, K b, double t) { t = t < 0 ? 0 : t > 1 ? 1 : t; return a * (1 - t) + b * t; }
        static double Lisse(double a, double b, double x) { x = (x - a) / (b - a); x = x < 0 ? 0 : x > 1 ? 1 : x; return x * x * (3 - 2 * x); }

        // Chaque teinte : fond, profond, vif, lumiere.
        static readonly Dictionary<string, K[]> teintes = new Dictionary<string, K[]>
        {
            { "graphite", Quatre("050506 26262C C6C6D2 FFFFFF") }, { "ocean", Quatre("010716 0A2F7A 1F86FF A9E4FF") }, { "braise", Quatre("120205 7A1410 FF5A1F FFD6A0") }, { "foret", Quatre("010F0A 0A4A34 27B878 D9FFD0") },
            { "lilas", Quatre("0B0418 3C2388 9A66FF FFD0F6") }, { "rose", Quatre("16030E 8E1A52 FF5C8E FFDCD2") }, { "or", Quatre("0E0901 6B4304 F2AE2E FFF3C8") }, { "aurore", Quatre("020A18 123A6B 21C7A8 E9B8FF") }
        };
        public static readonly string[] Styles = { "tubes", "soie", "anneaux", "brume" };
        // Les tirages deja choisis : ils sont dans la galerie de chaque GlowUp.
        public static readonly string[][] Choisis =
        {
            new[] { "tubes:graphite:23", "Tubes graphite" }, new[] { "tubes:ocean:28", "Tubes océan" }, new[] { "tubes:braise:5", "Tubes braise" }, new[] { "soie:lilas:4", "Soie lilas" }, new[] { "soie:aurore:9", "Soie aurore" }, new[] { "soie:rose:2", "Soie rose" },
            new[] { "anneaux:ocean:6", "Anneaux de verre" }, new[] { "anneaux:or:8", "Anneaux d’or" }, new[] { "brume:heure:1", "Montagnes" }
        };
        // « soie:lilas:48213 » se lit « Soie lilas nº 48213 » : le nom suffit a refaire la meme image sur un autre PC.
        public static string Nom(string cle)
        {
            foreach (var c in Choisis) if (c[0] == cle) return Tr._(c[1]); var p = cle.Split(':'); string s = Tr._(p[0] == "tubes" ? "Tubes" : p[0] == "soie" ? "Soie" : p[0] == "anneaux" ? "Anneaux de verre" : "Montagnes"); return s + " nº " + p[2];
        }
        public static string Hasard() { var r = new Random(); string s = Styles[r.Next(Styles.Length)]; return s + ":" + (s == "brume" ? "heure" : teintes.Keys.ElementAt(r.Next(teintes.Count))) + ":" + r.Next(100, 100000); }
        public static bool Valide(string c) { var p = (c ?? "").Split(':'); int n; return p.Length == 3 && Array.IndexOf(Styles, p[0]) >= 0 && (p[0] == "brume" || teintes.ContainsKey(p[1])) && int.TryParse(p[2], out n) && n >= 0; }
        public static bool SuitLHeure(string c) { return c.StartsWith("brume"); }

        public static BitmapSource Peindre(string cle, int w, int h, int moment)
        {
            var p = cle.Split(':'); int g = int.Parse(p[2]); var r = new Random(g * 7919 + 17 * Array.IndexOf(Styles, p[0])); double l = (double)w / h, e = 1.0 / h; K[] t; if (!teintes.TryGetValue(p[1], out t)) t = teintes["graphite"];
            Func<double, double, K> f = p[0] == "tubes" ? Tubes(r, t, l, e) : p[0] == "soie" ? Soie(r, t, l) : p[0] == "anneaux" ? Anneaux(r, t, l, e) : Brume(r, moment, l, e); var o = new byte[w * h * 4];
            Parallel.For(0, h, delegate(int y)
            {
                uint n = (uint)(y * 1973 + 9277) | 1; int q = y * w * 4; for (int x = 0; x < w; x++, q += 4)
                {
                    var c = f((x + .5) * e, (y + .5) * e); n = n * 1664525 + 1013904223; double b = ((n >> 16) & 255) / 255.0 - .5; // un grain invisible, contre les marches dans les degrades
                    o[q] = Octet(c.B, b); o[q + 1] = Octet(c.G, b); o[q + 2] = Octet(c.R, b);
                }
            });
            var i = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, o, w * 4); i.Freeze(); return i;
        }
        static byte Octet(double v, double b) { v = v * 255 + b * 1.6; return v <= 0 ? (byte)0 : v >= 255 ? (byte)255 : (byte)(v + .5); }

        // --- des tuyaux polis qui se croisent, eclaires du haut ---
        class Tuyau
        {
            public double[] X, Y; public double R; // points a angle droit, rayon des coudes
            // Le vecteur qui va du milieu du tuyau au point demande.
            public double Vers(double x, double y, out double dx, out double dy)
            {
                double m = 1e9; dx = dy = 0; int n = X.Length; for (int i = 0; i < n - 1; i++)
                {
                    double ax = X[i], ay = Y[i], bx = X[i + 1], by = Y[i + 1], lg = Math.Abs(bx - ax) + Math.Abs(by - ay), ux = (bx - ax) / lg, uy = (by - ay) / lg, d0 = i > 0 ? R : 0, d1 = i < n - 2 ? lg - R : lg, s = (x - ax) * ux + (y - ay) * uy; s = s < d0 ? d0 : s > d1 ? d1 : s;
                    double vx = x - ax - ux * s, vy = y - ay - uy * s, d = vx * vx + vy * vy; if (d < m) { m = d; dx = vx; dy = vy; }
                    if (i == n - 2) continue; double lg2 = Math.Abs(X[i + 2] - bx) + Math.Abs(Y[i + 2] - by), wx = (X[i + 2] - bx) / lg2, wy = (Y[i + 2] - by) / lg2, ox = bx - ux * R + wx * R, oy = by - uy * R + wy * R, px = x - ox, py = y - oy; if (px * ux + py * uy < 0 || px * wx + py * wy > 0) continue;
                    double lp = Math.Sqrt(px * px + py * py); if (lp < 1e-6) continue; double k = (lp - R) / lp; vx = px * k; vy = py * k; d = vx * vx + vy * vy; if (d < m) { m = d; dx = vx; dy = vy; }
                }
                return Math.Sqrt(m);
            }
        }
        static Func<double, double, K> Tubes(Random r, K[] t, double l, double e)
        {
            double ep = .135 + r.NextDouble() * .03, pas = ep * 2.12; var l1 = new List<Tuyau>(); int nx = (int)Math.Ceiling(l / pas) + 1, ny = (int)Math.Ceiling(1 / pas) + 1; double ox = -r.NextDouble() * pas, oy = -r.NextDouble() * pas * .6; Func<int, double> gx = i => ox + i * pas, gy = i => oy + i * pas;
            for (int k = 0; k < 7; k++)
            {
                bool gauche = k % 2 == 0, bas = r.Next(2) == 0; int a = 1 + r.Next(Math.Max(1, nx - 2)), b = r.Next(ny), c = r.Next(ny); double loin = gauche ? -.6 : l + .6, bout = bas ? 1.6 : -.6; if (Math.Abs(b - c) < 2) c = (b + 2) % (ny + 1); int a2 = a + (gauche ? 2 : -2);
                l1.Add(k % 3 == 2 ? new Tuyau { R = pas, X = new[] { loin, gx(a), gx(a), gauche ? l + .6 : -.6 }, Y = new[] { gy(b), gy(b), gy(c), gy(c) } } : new Tuyau { R = pas, X = new[] { loin, gx(a), gx(a) }, Y = new[] { gy(b), gy(b), bout } });
            }
            var tu = l1.ToArray(); int nb = tu.Length; double lx = -.42, ly = -.72, lz = .55, hx = -.27, hy = -.46, hz = .845;
            return delegate(double x, double y)
            {
                double ombre = 1; for (int i = 0; i < nb; i++)
                {
                    double dx, dy, d = tu[i].Vers(x, y, out dx, out dy); if (d < ep)
                    {
                        double nX = dx / ep, nY = dy / ep, z = Math.Sqrt(Math.Max(0, 1 - nX * nX - nY * nY)), dif = Math.Max(0, nX * lx + nY * ly + z * lz), spec = Math.Max(0, nX * hx + nY * hy + z * hz), rim = 1 - z, fond = 1 - .085 * i, lum = 1.12 + .50 * (1 - y) * (.6 + .4 * x / l);
                        spec = Math.Pow(spec, 46); var c = t[0] * .8 + t[1] * (.10 + .85 * dif * dif) + t[2] * (.74 * Math.Pow(rim, 1.7) * (.35 + .65 * Lisse(-.9, .7, -(nX * .5 + nY)))) + t[3] * (.20 * spec); return Mele(c * (fond * lum), t[0] * .5, Lisse(ep - 1.6 * e, ep, d)) * ombre;
                    }
                    double s = (d - ep) / .085; if (s < 2.5) ombre *= 1 - .72 * Math.Exp(-s * s * 1.6);
                }
                return Mele(t[0], t[1], .30 * (1 - y)) * ombre;
            };
        }

        // --- un tissu brillant qui ondule : la lumiere suit la pente des plis ---
        static Func<double, double, K> Soie(Random r, K[] t, double l)
        {
            double a = .35 + r.NextDouble() * .5, ca = Math.Cos(a), sa = Math.Sin(a); var ph = Enumerable.Range(0, 8).Select(i => r.NextDouble() * 6.283).ToArray(); double f1 = 2.2 + r.NextDouble() * 1.2, f2 = 1.1 + r.NextDouble() * .7;
            Func<double, double, double> ht = delegate(double x, double y)
            {
                double u = x * ca + y * sa, v = -x * sa + y * ca; v += .16 * Math.Sin(u * f2 * 1.7 + ph[0]) + .07 * Math.Sin(u * f2 * 3.9 + ph[1] + v * 2); u += .10 * Math.Sin(v * 3.1 + ph[2]);
                double s = Math.Sin(v * f1 * 3.1 + ph[3] + .9 * Math.Sin(u * f2 + ph[4])); return .115 * s * Math.Sqrt(Math.Abs(s) + .05) + .050 * Math.Sin(v * f1 * 7.3 + u * 1.9 + ph[5]) + .012 * Math.Sin(v * 41 + 5 * Math.Sin(u * 2 + ph[6]));
            };
            double lx = -.50, ly = -.62, lz = .60;
            return delegate(double x, double y)
            {
                const double d = .002; double z = ht(x, y), gx = (ht(x + d, y) - z) / d, gy = (ht(x, y + d) - z) / d, n = 1 / Math.Sqrt(gx * gx + gy * gy + 1), nx = -gx * n, ny = -gy * n; double dif = Math.Max(0, nx * lx + ny * ly + n * lz), brille = Math.Pow(Math.Max(0, nx * -.28 + ny * -.35 + n * .89), 26), creux = Lisse(-.17, .15, z), q = .5 + .5 * Math.Sin(x * 1.3 / l * 3 + y * 2.2 + ph[7]);
                var b = Mele(t[1], t[2], .20 + .75 * dif * (.55 + .45 * q)); b = Mele(t[0], b, .16 + .84 * dif) * (.45 + .65 * creux); return b + t[3] * (.34 * brille * creux) + t[2] * (.10 * (1 - n) * creux);
            };
        }

        // --- de grands anneaux de verre poses sur une lumiere : le fond se tord a travers ---
        static Func<double, double, K> Anneaux(Random r, K[] t, double l, double e)
        {
            double sx = l * (.25 + .5 * r.NextDouble()), sy = .2 + .5 * r.NextDouble(), tx = l - sx + .2 * (r.NextDouble() - .5), ty = 1 - sy; Func<double, double, K> fond = delegate(double x, double y)
            {
                double a = Math.Sqrt((x - sx) * (x - sx) * .7 + (y - sy) * (y - sy)), b = Math.Sqrt((x - tx) * (x - tx) * .6 + (y - ty) * (y - ty)); return t[0] + t[1] * (.95 * Math.Exp(-a * a * 2.1)) + t[2] * (.62 * Math.Exp(-b * b * 5.2)) + t[3] * (.16 * Math.Exp(-a * a * 11));
            };
            int n = 4 + r.Next(2); var cx = new double[n]; var cy = new double[n]; var ra = new double[n]; var ep = new double[n]; for (int i = 0; i < n; i++) { cx[i] = l * (.1 + .8 * ((i * .618 + r.NextDouble() * .22) % 1)); cy[i] = .08 + .84 * r.NextDouble(); ra[i] = .20 + .34 * r.NextDouble(); ep[i] = .055 + .06 * r.NextDouble(); }
            return delegate(double x, double y)
            {
                var fait = fond(x, y); for (int i = n - 1; i >= 0; i--) // du plus loin au plus proche
                {
                    double px = x - cx[i], py = y - cy[i], lp = Math.Sqrt(px * px + py * py) + 1e-9, s = lp - ra[i], d = Math.Abs(s); if (d < ep[i])
                    {
                        double k = s / ep[i], nx = px / lp * k, ny = py / lp * k, z = Math.Sqrt(Math.Max(0, 1 - k * k)), rim = 1 - z; double gx = x - nx * .42 * rim - nx * .10, gy = y - ny * .42 * rim - ny * .10; var c = fond(gx, gy); for (int j = i + 1; j < n; j++) { double q = Math.Abs(Math.Sqrt((gx - cx[j]) * (gx - cx[j]) + (gy - cy[j]) * (gy - cy[j])) - ra[j]); if (q < ep[j]) { double w = q / ep[j]; c = c + t[2] * (.13 * w * w * Lisse(1, .72, w)); } }
                        double sp = Math.Pow(Math.Max(0, nx * -.38 + ny * -.62 + z * .69), 60), bas = Math.Pow(Math.Max(0, nx * .5 + ny * .72 + z * .35), 14), bord = Math.Pow(rim, 3); c = c * (1.10 + .15 * z) + t[2] * (.30 * bord) + t[3] * (.55 * sp + .22 * bas + .20 * Math.Pow(rim, 7)); fait = Mele(c, fait, Lisse(ep[i] - 1.6 * e, ep[i], d)); continue;
                    }
                    double o = (d - ep[i]) / .06; if (o < 2.5) fait = fait * (1 - .28 * Math.Exp(-o * o * 1.5));
                }
                return fait;
            };
        }

        // --- des montagnes dans la brume, a l'heure qu'il est : nuit, aube, jour, soir ---
        static readonly K[][] ciels = { Quatre("050A1E 16264F 0A1226 C9D6FF"), Quatre("5C6FA8 FFC9A8 2B2F55 FFE9C9"), Quatre("2F7FD6 D4ECFF 1B4468 FFFFFF"), Quatre("3A2A63 FF8A55 1E1433 FFD39A") }; // haut du ciel, horizon, premier plan, astre
        static double Bruit(double x, int g) { double i = Math.Floor(x), f = x - i; f = f * f * (3 - 2 * f); return Tirage(i, g) * (1 - f) + Tirage(i + 1, g) * f; }
        static double Tirage(double i, int g) { double v = Math.Sin(i * 127.1 + g * 311.7) * 43758.5453; return v - Math.Floor(v); }
        static Func<double, double, K> Brume(Random r, int moment, double l, double e)
        {
            var c = ciels[moment]; int g = r.Next(1000); double ax = l * (.22 + .56 * r.NextDouble()), ay = moment == 0 ? .20 : moment == 2 ? .17 : .43, taille = moment == 0 ? .042 : moment == 2 ? .036 : .062; const int n = 6;
            return delegate(double x, double y)
            {
                double da = Math.Sqrt((x - ax) * (x - ax) + (y - ay) * (y - ay)), halo = Math.Exp(-da * (moment == 0 ? 6 : 3.2)); var ciel = Mele(c[0], c[1], Math.Pow(Math.Min(1, y / .62), 1.35)) + c[3] * (halo * (moment == 0 ? .22 : .34)); ciel = Mele(c[3] * 1.05, ciel, Lisse(taille - 1.5 * e, taille + e, da)); if (moment == 0 && da < taille * 1.1) { double cr = Bruit(x * 90, g) * Bruit(y * 90, g + 3); ciel = ciel * (1 - .16 * cr); }
                if (moment == 0) { double gx = Math.Floor(x * 70), gy = Math.Floor(y * 70), h = Tirage(gx + gy * 57, g + 9); if (h > .93) { double ex = (gx + .2 + .6 * Tirage(gy, g + (int)gx)) / 70 - x, ey = (gy + .2 + .6 * Tirage(gx, g + (int)gy)) / 70 - y; ciel = ciel + c[3] * ((h - .93) * 13 * Math.Exp(-(ex * ex + ey * ey) / (e * e * 1.1)) * Lisse(.62, .2, y)); } }
                for (int i = 0; i < n; i++)
                {
                    double k = (double)i / (n - 1), fr = 1.5 + 1.1 * (1 - k), u = x * fr + i * 13.7, cr = .47 + .105 * i - (.21 - .07 * k) * (Bruit(u, g + i) - .35) - .055 * Bruit(u * 2.7, g + i + 40) - .022 * Bruit(u * 7.1, g + i + 80) - .008 * Bruit(u * 19, g + i + 120) - .003 * Bruit(u * 47, g + i + 160); double d = y - cr; if (d < -e) continue;
                    var loin = Mele(c[1], c[0], .28); var p = Mele(loin, c[2], .14 + .86 * Math.Pow(k, 1.25)); double brume = Lisse(.02, .30, d) * (1 - .82 * k); p = Mele(p, Mele(c[1], c[3], .18), brume * .72); p = p + c[3] * (.10 * (1 - k) * Math.Exp(-d * 30) * (.4 + halo)); ciel = Mele(ciel, p, Lisse(-e, e, d));
                }
                return ciel;
            };
        }

        // Le fond pret a poser, garde a cote des autres ; seuls les anciens tirages au hasard sont effaces.
        public static string Preparer(string dossier, string cle, int w, int h, int moment)
        {
            string d = Path.Combine(dossier, "dessin-" + cle.Replace(':', '-') + (SuitLHeure(cle) ? "-" + moment : "") + "-" + w + "x" + h + ".png"); if (File.Exists(d)) return d; Directory.CreateDirectory(dossier); string tmp = d + ".tmp"; Dessin.Png(Peindre(cle, w, h, moment), tmp); if (File.Exists(d)) File.Delete(tmp); else File.Move(tmp, d);
            foreach (var f in new DirectoryInfo(dossier).GetFiles("dessin-*.png").OrderByDescending(x => x.LastWriteTimeUtc).Skip(24)) try { f.Delete(); } catch (IOException) { } return d;
        }
        // Essai : tous les tirages choisis sur une planche, ou un seul en grand.
        public static BitmapSource Planche(string cle, int moment)
        {
            if (cle != null) return Peindre(cle, 1366, 768, moment); var v = new DrawingVisual(); int n = 0; using (var d = v.RenderOpen()) { var l = Choisis.Select(x => x[0]).Concat(new[] { "brume:heure:1", "brume:heure:1", "brume:heure:1" }); string essai = Environment.GetEnvironmentVariable("GLOWUP_TIRAGES"); if (essai != null) l = essai.Split(' '); foreach (var c in l) { d.DrawImage(Peindre(c, 448, 252, n < 9 ? moment : new[] { 0, 1, 3 }[n % 3]), new Rect(n % 3 * 455, n / 3 * 259, 448, 252)); n++; } } var r = new RenderTargetBitmap(1358, 1029, 96, 96, PixelFormats.Pbgra32); r.Render(v); return r;
        }
    }
}
