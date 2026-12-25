// GlowUp, code QR (norme ISO 18004) : octets, correction d'erreurs moyenne, versions 1 a 10. De quoi mettre l'adresse du pont devant l'appareil photo d'un iPhone. C# 5.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Media;

namespace GlowUp
{
    static class Qr
    {
        static readonly int[] parBloc = { 0, 10, 16, 26, 18, 24, 16, 18, 22, 22, 26 }, blocs = { 0, 1, 1, 1, 2, 2, 4, 4, 4, 5, 5 };
        static int Brut(int v) { int r = (16 * v + 128) * v + 64; if (v >= 2) { int a = v / 7 + 2; r -= (25 * a - 10) * a - 55; if (v >= 7) r -= 36; } return r / 8; } // octets de la version, donnees et correction
        static int Utile(int v) { return Brut(v) - parBloc[v] * blocs[v]; }
        static int Fois(int x, int y) { int z = 0; for (int i = 7; i >= 0; i--) { z = (z << 1) ^ ((z >> 7) * 0x11D); z ^= ((y >> i) & 1) * x; } return z; }
        static byte[] Diviseur(int n) { var r = new byte[n]; r[n - 1] = 1; int q = 1; for (int i = 0; i < n; i++) { for (int j = 0; j < n; j++) { r[j] = (byte)Fois(r[j], q); if (j + 1 < n) r[j] ^= r[j + 1]; } q = Fois(q, 2); } return r; }
        static byte[] Reste(byte[] d, byte[] g) { var r = new byte[g.Length]; foreach (var b in d) { int f = b ^ r[0]; Array.Copy(r, 1, r, 0, r.Length - 1); r[r.Length - 1] = 0; for (int i = 0; i < r.Length; i++) r[i] ^= (byte)Fois(g[i], f); } return r; }

        public static bool[,] Tracer(string texte)
        {
            var o = Encoding.UTF8.GetBytes(texte); int v = 1; while (v <= 10 && 4 + (v < 10 ? 8 : 16) + 8 * o.Length > Utile(v) * 8) v++; if (v > 10) throw new ArgumentException("trop long");
            var bits = new List<bool>(); Action<int, int> met = (x, n) => { for (int i = n - 1; i >= 0; i--) bits.Add(((x >> i) & 1) == 1); }; met(4, 4); met(o.Length, v < 10 ? 8 : 16); foreach (var b in o) met(b, 8); int cap = Utile(v) * 8; met(0, Math.Min(4, cap - bits.Count)); while (bits.Count % 8 != 0) bits.Add(false); for (int p = 0xEC; bits.Count < cap; p ^= 0xEC ^ 0x11) met(p, 8);
            var d = new byte[bits.Count / 8]; for (int i = 0; i < bits.Count; i++) if (bits[i]) d[i >> 3] |= (byte)(128 >> (i & 7));
            int nb = blocs[v], ec = parBloc[v], tout = Brut(v), courts = nb - tout % nb, lc = tout / nb; var g = Diviseur(ec); var l = new List<byte[]>(); for (int i = 0, k = 0; i < nb; i++) { int n = lc - ec + (i < courts ? 0 : 1); var x = d.Skip(k).Take(n).ToArray(); k += n; l.Add(x.Concat(i < courts ? new byte[1] : new byte[0]).Concat(Reste(x, g)).ToArray()); }
            var s = new List<byte>(); for (int i = 0; i < l[0].Length; i++) for (int j = 0; j < nb; j++) if (i != lc - ec || j >= courts) s.Add(l[j][i]);
            int t = 4 * v + 17; bool[,] m = new bool[t, t], f = new bool[t, t]; Action<int, int, bool> pose = (x, y, n) => { m[x, y] = n; f[x, y] = true; }; for (int i = 0; i < t; i++) { pose(6, i, i % 2 == 0); pose(i, 6, i % 2 == 0); }
            foreach (var c in new[] { new[] { 3, 3 }, new[] { t - 4, 3 }, new[] { 3, t - 4 } }) for (int a = -4; a <= 4; a++) for (int b = -4; b <= 4; b++) { int x = c[0] + a, y = c[1] + b, r = Math.Max(Math.Abs(a), Math.Abs(b)); if (x >= 0 && x < t && y >= 0 && y < t) pose(x, y, r != 2 && r != 4); }
            if (v > 1) { int n = v / 7 + 2, pas = (v * 4 + n * 2 + 1) / (n * 2 - 2) * 2; var p = new int[n]; p[0] = 6; for (int i = n - 1, q = t - 7; i >= 1; i--, q -= pas) p[i] = q; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (!(i == 0 && j == 0) && !(i == 0 && j == n - 1) && !(i == n - 1 && j == 0)) for (int a = -2; a <= 2; a++) for (int b = -2; b <= 2; b++) pose(p[i] + a, p[j] + b, Math.Max(Math.Abs(a), Math.Abs(b)) != 1); }
            Action<int> forme = k => { int x = k, r = x; for (int i = 0; i < 10; i++) r = (r << 1) ^ ((r >> 9) * 0x537); int z = (x << 10 | r) ^ 0x5412; Func<int, bool> bit = i => ((z >> i) & 1) == 1; for (int i = 0; i <= 5; i++) pose(8, i, bit(i)); pose(8, 7, bit(6)); pose(8, 8, bit(7)); pose(7, 8, bit(8)); for (int i = 9; i < 15; i++) pose(14 - i, 8, bit(i)); for (int i = 0; i < 8; i++) pose(t - 1 - i, 8, bit(i)); for (int i = 8; i < 15; i++) pose(8, t - 15 + i, bit(i)); pose(8, t - 8, true); }; forme(0); // « moyenne » s'ecrit 00
            if (v >= 7) { int r = v; for (int i = 0; i < 12; i++) r = (r << 1) ^ ((r >> 11) * 0x1F25); int z = v << 12 | r; for (int i = 0; i < 18; i++) { bool n = ((z >> i) & 1) == 1; int a = t - 11 + i % 3, b = i / 3; pose(a, b, n); pose(b, a, n); } }
            int w = 0; for (int dr = t - 1; dr >= 1; dr -= 2) { if (dr == 6) dr = 5; for (int k = 0; k < t; k++) for (int j = 0; j < 2; j++) { int x = dr - j, y = ((dr + 1) & 2) == 0 ? t - 1 - k : k; if (!f[x, y] && w < s.Count * 8) { m[x, y] = ((s[w >> 3] >> (7 - (w & 7))) & 1) == 1; w++; } } }
            int choix = 0, moins = int.MaxValue; for (int k = 0; k < 8; k++) { Voiler(m, f, k); forme(k); int p = Peine(m, t); if (p < moins) { moins = p; choix = k; } Voiler(m, f, k); } Voiler(m, f, choix); forme(choix); return m;
        }
        static void Voiler(bool[,] m, bool[,] f, int k)
        {
            int t = m.GetLength(0); for (int y = 0; y < t; y++) for (int x = 0; x < t; x++) { bool i = k == 0 ? (x + y) % 2 == 0 : k == 1 ? y % 2 == 0 : k == 2 ? x % 3 == 0 : k == 3 ? (x + y) % 3 == 0 : k == 4 ? (x / 3 + y / 2) % 2 == 0 : k == 5 ? x * y % 2 + x * y % 3 == 0 : k == 6 ? (x * y % 2 + x * y % 3) % 2 == 0 : ((x + y) % 2 + x * y % 3) % 2 == 0; if (i && !f[x, y]) m[x, y] = !m[x, y]; }
        }
        // La norme prefere le masque qui evite les longues lignes, les paves unis et les faux reperes.
        static int Peine(bool[,] m, int t)
        {
            int p = 0, noirs = 0; var repere = new[] { true, false, true, true, true, false, true, false, false, false, false }; for (int s = 0; s < 2; s++) for (int a = 0; a < t; a++) { int suite = 0; bool avant = false; for (int b = 0; b < t; b++) { bool c = s == 0 ? m[b, a] : m[a, b]; if (b > 0 && c == avant) { suite++; if (suite == 5) p += 3; else if (suite > 5) p++; } else { suite = 1; avant = c; } if (b + 10 < t) { bool u = true, w = true; for (int i = 0; i < 11 && (u || w); i++) { bool e = s == 0 ? m[b + i, a] : m[a, b + i]; if (e != repere[i]) u = false; if (e != repere[10 - i]) w = false; } if (u) p += 40; if (w) p += 40; } } }
            for (int y = 0; y < t; y++) for (int x = 0; x < t; x++) { if (m[x, y]) noirs++; if (x + 1 < t && y + 1 < t && m[x, y] == m[x + 1, y] && m[x, y] == m[x, y + 1] && m[x, y] == m[x + 1, y + 1]) p += 3; } int n = t * t; return p + (Math.Abs(noirs * 20 - n * 10) + n - 1) / n * 10 - 10;
        }
    }

    // Le code, noir sur blanc, avec sa marge : des carres pleins, sans fantaisie, pour que l'appareil photo le lise du premier coup.
    class CodeQr : FrameworkElement
    {
        readonly Geometry g; readonly int t;
        public CodeQr(string texte, double cote)
        {
            Width = Height = cote; IsHitTestVisible = false; var m = Qr.Tracer(texte); t = m.GetLength(0); var s = new StreamGeometry(); using (var x = s.Open()) for (int y = 0; y < t; y++) for (int i = 0; i < t; i++) { if (!m[i, y]) continue; int a = i; while (i + 1 < t && m[i + 1, y]) i++; x.BeginFigure(new Point(a, y), true, true); x.PolyLineTo(new[] { new Point(i + 1, y), new Point(i + 1, y + 1), new Point(a, y + 1) }, false, false); } s.Freeze(); g = s;
        }
        protected override void OnRender(DrawingContext d)
        {
            double z = Math.Max(1, Math.Floor(Width / (t + 5))), o = Math.Round((Width - z * t) / 2); d.DrawRoundedRectangle(Brushes.White, null, new Rect(0, 0, Width, Width), 14, 14); d.PushGuidelineSet(new GuidelineSet(new[] { o }, new[] { o })); d.PushTransform(new MatrixTransform(z, 0, 0, z, o, o)); d.DrawGeometry(Brushes.Black, null, g); d.Pop(); d.Pop();
        }
    }
}
