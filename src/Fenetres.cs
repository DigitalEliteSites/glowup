// GlowUp, fenetres : pastilles rouge, jaune et verte, plein ecran, disposition, et clic droit du bureau. Aucune application n'est modifiee :
// de petites fenetres transparentes se posent sur les boutons de Windows et les suivent. Tout vit sur un fil a part. C# 5.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;
using WF = System.Windows.Forms;

namespace GlowUp
{
    static partial class W32
    {
        public delegate IntPtr CrochetProc(int n, IntPtr w, IntPtr l);
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct FONDU { public byte op, drapeaux, alpha, format; }
        [StructLayout(LayoutKind.Sequential)] public struct TAILLE2 { public int L, H; }
        [DllImport("user32.dll")] public static extern IntPtr SetWindowsHookEx(int id, CrochetProc p, IntPtr m, uint t);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string n);
        [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(POINT p);
        [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h, uint f);
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr d);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr d);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr d);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr d, IntPtr o);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
        [DllImport("user32.dll")] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr de, ref POINT p, ref TAILLE2 t, IntPtr src, ref POINT s, int cle, ref FONDU f, int drapeaux);
        [StructLayout(LayoutKind.Sequential)] public struct SUIVI { public int cb, f; public IntPtr h; public int d; }
        [DllImport("user32.dll")] public static extern bool TrackMouseEvent(ref SUIVI s);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT r, int n);
        [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
        [DllImport("user32.dll")] public static extern void mouse_event(uint f, int x, int y, int d, UIntPtr e);
        [DllImport("user32.dll")] public static extern IntPtr LoadCursor(IntPtr i, int n);
        [DllImport("user32.dll")] public static extern IntPtr SetCursor(IntPtr c);
        [DllImport("user32.dll")] public static extern IntPtr MonitorFromWindow(IntPtr h, uint f);
        // Bords visibles d'une fenetre (sans l'ombre ni la marge invisible).
        public static RECT Cadre(IntPtr h) { RECT r; if (DwmGetWindowAttribute(h, 9, out r, 16) != 0) GetWindowRect(h, out r); else if (Echelle > 1) r = new RECT { L = Reel(r.L), T = Reel(r.T), R = Reel(r.R), B = Reel(r.B) }; return r; }
        // DWM et la souris parlent en vrais pixels ; le reste de GlowUp en pixels a 100 %.
        public static readonly double Echelle = Mesurer(); public static int Reel(int v) { return (int)Math.Round(v / Echelle); }
        [DllImport("user32.dll")] public static extern bool EnumChildWindows(IntPtr h, EnumProc f, IntPtr l);
        [DllImport("gdi32.dll")] static extern int GetDeviceCaps(IntPtr d, int i);
        static double Mesurer() { IntPtr d = GetDC(IntPtr.Zero); double vrai = GetDeviceCaps(d, 118), vu = GetDeviceCaps(d, 8); ReleaseDC(IntPtr.Zero, d); return vu > 0 && vrai > vu ? vrai / vu : 1; }
    }

    // Les trois pastilles d'une fenetre.
    class Feux : WF.NativeWindow, IDisposable
    {
        const int D = 13, Pas = 21; public readonly IntPtr Cible; readonly uint pid; public uint Pid { get { return pid; } }
        int gauche, haut; bool zoome, mesure, survol, actif, montree; int sur = -1, appui = -1, essais; Color[] colonne; DateTime echantillon = DateTime.MinValue, rate = DateTime.MinValue, parue = DateTime.MinValue; W32.RECT cadre; string dessine; readonly WF.Timer attente = new WF.Timer { Interval = 480 }; bool reduit, agrandit;
        public Feux(IntPtr h)
        {
            Cible = h; W32.GetWindowThreadProcessId(h, out pid); CreateHandle(new WF.CreateParams { Caption = "GlowUp - pastilles", Style = unchecked((int)0x80000000), ExStyle = 0x08080080, X = -200, Y = -200, Width = 10, Height = 10 });
            attente.Tick += delegate { attente.Stop(); if (sur == 1 && appui < 0) { var r = cadre; int x = CentreX(1), y = haut; Fenetres.Dire(delegate { MenuFenetre.Ouvrir(Cible, x - 14, y + 4); }); } };
        }
        public void Dispose() { Pastilles.Garder(Cible, null); attente.Dispose(); DestroyHandle(); }
        int L { get { return gauche; } } // largeur couverte, depuis le bord droit

        // L'Explorateur et le Terminal ne repondent pas eux-memes : c'est une petite fenetre cachee dans leur barre de titre qui sait ou sont les boutons.
        IntPtr titre; IntPtr Interieure(int y)
        {
            int x = cadre.R - 20, reste = 8; IntPtr r = IntPtr.Zero; W32.EnumChildWindows(Cible, delegate(IntPtr k, IntPtr l) { W32.RECT z; if (!W32.IsWindowVisible(k) || !W32.GetWindowRect(k, out z) || x < z.L || x >= z.R || y < z.T || y >= z.B) return true; if (Toucher(k, x, y) == 20) { r = k; return false; } return --reste > 0; }, IntPtr.Zero); return r;
        }
        int Chercher(IntPtr q, int y, out int min, out int fx)
        {
            min = int.MaxValue; fx = 0; int vide = 0; bool f = false; for (int x = cadre.R - 3; x > cadre.R - 260 && x > cadre.L; x -= 4) { int t = Toucher(q, x, y); if (t == -999) return -1; if (t == 8 || t == 9 || t == 20) { min = x; vide = 0; if (t == 20 && !f) { f = true; fx = x - 12; } } else if (f && ++vide > 3) break; else if (!f && cadre.R - x > 90) break; } return f ? 1 : 0;
        }
        static int Toucher(IntPtr h, int x, int y) { IntPtr r; return W32.SendMessageTimeout(h, 0x84, IntPtr.Zero, new IntPtr((y << 16) | (x & 0xFFFF)), 2, 60, out r) == IntPtr.Zero ? -999 : (int)r.ToInt64(); }
        // Demande a la fenetre elle-meme ou sont ses boutons (reduire 8, agrandir 9, fermer 20).
        bool Mesurer()
        {
            if ((DateTime.Now - rate).TotalSeconds < (essais > 4 ? 30 : 1.2)) return false; cadre = W32.Cadre(Cible); int y = cadre.T + 12, min, fx; titre = Cible; int n = Chercher(titre, y, out min, out fx); if (n == 0 && (titre = Interieure(y)) != IntPtr.Zero) n = Chercher(titre, y, out min, out fx);
            if (n <= 0) { rate = DateTime.Now; essais++; return false; } while (min > cadre.L && Array.IndexOf(new[] { 8, 9, 20 }, Toucher(titre, min - 1, y)) >= 0) min--; int b = cadre.T + 12; while (b < cadre.T + 64 && Toucher(titre, fx, b) == 20) b += 2;
            gauche = cadre.R - min; haut = Math.Max(22, b - cadre.T);
            // Les fenetres classiques repondent avec des boutons plus etroits que ceux dessines par Windows : on prend alors la zone qu'il annonce.
            W32.RECT bt, w; if (W32.DwmGetWindowAttribute(Cible, 5, out bt, 16) == 0 && W32.GetWindowRect(Cible, out w)) { bt.L = W32.Reel(bt.L); bt.B = W32.Reel(bt.B); int large = cadre.R - w.L - bt.L; if (large > gauche && large < gauche * 1.6) { gauche = large; haut = Math.Max(22, Math.Min(40, w.T + bt.B - cadre.T)); } } zoome = W32.IsZoomed(Cible); int st = W32.GetWindowLong(Cible, -16); reduit = (st & 0x20000) != 0; agrandit = (st & 0x10000) != 0; mesure = true; essais = 0; colonne = null; return true;
        }
        // Couleur de la barre de titre, lue juste a cote des boutons.
        void Echantillonner()
        {
            int n = haut; Color[] mieux = null; double note = double.MaxValue; foreach (int dx in new[] { 3, 7, 12, 18 })
            {
                int x = cadre.R - gauche - dx; if (x < cadre.L + 4) continue; var p = new W32.POINT { X = x, Y = cadre.T + n / 2 }; if (W32.GetAncestor(W32.WindowFromPoint(p), 2) != Cible) continue; var c = new Color[n]; double v = 0;
                try { using (var b = new Bitmap(1, n, PixelFormat.Format32bppRgb)) { using (var g = Graphics.FromImage(b)) g.CopyFromScreen(x, cadre.T, 0, 0, new Size(1, n)); for (int i = 0; i < n; i++) { c[i] = b.GetPixel(0, i); if (i > 2) v += Math.Abs(c[i].R - c[i - 1].R) + Math.Abs(c[i].G - c[i - 1].G) + Math.Abs(c[i].B - c[i - 1].B); } } } catch (System.ComponentModel.Win32Exception) { return; }
                if (v < note) { note = v; mieux = c; }
            }
            echantillon = DateTime.Now; if (mieux == null) return; mieux[0] = mieux[Math.Min(3, n - 1)]; mieux[1] = mieux[0]; mieux[2] = mieux[0]; colonne = mieux; if (!actif) repos = mieux;
        }
        int CentreX(int i) { return W32.Cadre(Cible).R - 20 - Pas * (2 - i); } // 0 reduire, 1 agrandir, 2 fermer : meme ordre que Windows

        public void Suivre(bool premier)
        {
            if (mesure && W32.IsZoomed(Cible) != zoome) { mesure = false; essais = 0; rate = DateTime.MinValue; Cacher(); } if (!mesure && !Mesurer()) { Cacher(); return; }
            bool change = actif != premier; actif = premier; cadre = W32.Cadre(Cible); double age = (DateTime.Now - echantillon).TotalMilliseconds, vie = montree ? (DateTime.Now - parue).TotalMilliseconds : 0;
            // Pendant l'animation d'ouverture, on lirait la couleur de ce qui est derriere : la mesure attend un peu, puis se repete.
            if (colonne == null || (vie > 280 && (change || age > (vie < 1800 ? 250 : premier ? 900 : 4000)))) Echantillonner();
            if (colonne == null) { Cacher(); return; } Peindre(); Placer();
        }
        // Une fenetre deja connue passe devant : ses pastilles la suivent dans la meme image, sans attendre le prochain tour.
        public void Devancer() { if (!mesure || colonne == null || W32.IsIconic(Cible) || !W32.IsWindowVisible(Cible) || W32.IsZoomed(Cible) != zoome) return; actif = true; cadre = W32.Cadre(Cible); Peindre(); Placer(); }
        // Pour une fenetre jamais vue (cachee derriere une autre) : la place de ses boutons et la couleur de sa barre, sans la montrer.
        public void Etudier()
        {
            if (!mesure && !Mesurer()) return; if (colonne == null)
            {
                W32.RECT w; if (!W32.GetWindowRect(Cible, out w) || w.R - w.L < 60 || w.B - w.T < 60) return; int x = cadre.R - w.L - gauche - 7; var c = new Color[haut]; using (var b = new Bitmap(w.R - w.L, w.B - w.T, PixelFormat.Format32bppRgb)) { using (var g = Graphics.FromImage(b)) { var dc = g.GetHdc(); bool ok = W32.PrintWindow(Cible, dc, 2); g.ReleaseHdc(dc); if (!ok) return; } if (x < 0 || x >= b.Width) return; for (int i = 0; i < haut; i++) c[i] = b.GetPixel(x, Math.Min(b.Height - 1, Math.Max(3, i) + cadre.T - w.T)); } colonne = c; echantillon = DateTime.MinValue;
            }
            if (dessine == null) Peindre();
        }
        public void Bouger() { if (!montree || W32.IsZoomed(Cible) != zoome) return; cadre = W32.Cadre(Cible); Placer(); }
        void Cacher() { if (!montree && !W32.IsWindowVisible(Handle)) return; montree = false; W32.ShowWindow(Handle, 0); }
        public void Disparaitre() { Cacher(); }
        int Sous0 { get { return Barre.Devoilee && Immersion.Contient(Cible) ? Barre.Hauteur : 0; } } // en plein ecran, elles descendent avec la barre
        void Placer()
        {
            // Juste au-dessus de sa fenetre, jamais au-dessus des autres.
            IntPtr d = W32.GetWindow(Cible, 3); uint f = 0x10; int b = zoome ? 0 : 1; if (d == Handle) f |= 4; else if (d == IntPtr.Zero || ((W32.GetWindowLong(d, -20) & 8) != 0 && (W32.GetWindowLong(Cible, -20) & 8) == 0)) d = IntPtr.Zero;
            W32.SetWindowPos(Handle, d, cadre.R - gauche - b, cadre.T + b + Sous0, 0, 0, f | 1); if (!montree) { montree = true; parue = DateTime.Now; W32.ShowWindow(Handle, 8); }
        }

        void Peindre()
        {
            string k = actif + "|" + survol + "|" + sur + "|" + appui + "|" + gauche + "x" + haut + "|" + zoome; int s = 0; foreach (var c in colonne) s = s * 31 + c.ToArgb(); k += "|" + s; if (k == dessine) return; dessine = k; int l = gauche, h = haut - (zoome ? 0 : 1);
            using (var b = Dessiner(colonne))
            {
                if (!survol) { var r = actif ? Repos() : null; Pastilles.Garder(Cible, new Pastilles { Image = r == null ? (Bitmap)b.Clone() : Dessiner(r), Large = l, Haut = h, Bord = zoome ? 0 : 1 }); }
                IntPtr e = W32.GetDC(IntPtr.Zero), dc = W32.CreateCompatibleDC(e), hb = b.GetHbitmap(Color.FromArgb(0)), av = W32.SelectObject(dc, hb); try { var p = new W32.POINT { X = cadre.R - gauche - (zoome ? 0 : 1), Y = cadre.T + (zoome ? 0 : 1) + Sous0 }; var t = new W32.TAILLE2 { L = l, H = h }; var z = new W32.POINT(); var f = new W32.FONDU { alpha = 255, format = 1 }; W32.UpdateLayeredWindow(Handle, e, ref p, ref t, dc, ref z, 0, ref f, 2); }
                finally { W32.SelectObject(dc, av); W32.DeleteObject(hb); W32.DeleteDC(dc); W32.ReleaseDC(IntPtr.Zero, e); }
            }
        }
        // Sur une miniature, la fenetre n'est plus devant : sa barre a sa couleur « au repos ». Vue une fois, on s'en souvient ; sinon, un fond Mica devient toujours ce gris-la.
        Color[] repos; Color[] Repos()
        {
            if (repos != null && repos.Length == colonne.Length) return repos; int m; if (W32.DwmGetWindowAttribute(Cible, 38, out m, 4) != 0 || m < 2 || W32.Classe(Cible).StartsWith("Chrome_")) return null; var c = colonne[colonne.Length / 2]; var f = .3 * c.R + .59 * c.G + .11 * c.B < 140 ? Color.FromArgb(32, 32, 32) : Color.FromArgb(243, 243, 243); var r = new Color[colonne.Length]; for (int i = 0; i < r.Length; i++) r[i] = f; return r;
        }
        Bitmap Dessiner(Color[] colonne)
        {
            int l = gauche, h = haut - (zoome ? 0 : 1); var b = new Bitmap(l, h, PixelFormat.Format32bppPArgb);
            {
                using (var g = Graphics.FromImage(b))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias; if (!zoome) { var p = new GraphicsPath(); const int r = 14; p.AddLine(0, 0, l - r / 2 - 1, 0); p.AddArc(l - r, 0, r, r, 270, 90); p.AddLine(l, r, l, h); p.AddLine(l, h, 0, h); p.CloseFigure(); g.SetClip(p); }
                    g.SmoothingMode = SmoothingMode.None; for (int y = 0; y < h; y++) using (var t = new SolidBrush(colonne[Math.Min(colonne.Length - 1, y)])) g.FillRectangle(t, 0, y, l, 1); g.ResetClip(); g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    var m = colonne[colonne.Length / 2]; bool sombre = .3 * m.R + .59 * m.G + .11 * m.B < 140; Color gris = sombre ? Color.FromArgb(92, 92, 97) : Color.FromArgb(206, 206, 209); float cy = haut / 2f - (zoome ? 0 : 1);
                    for (int i = 0; i < 3; i++)
                    {
                        bool dispo = i == 0 ? reduit : i == 1 ? agrandit : true; Color c = !dispo || !(actif || survol) ? gris : i == 0 ? Color.FromArgb(254, 188, 46) : i == 1 ? Color.FromArgb(40, 200, 64) : Color.FromArgb(255, 95, 87); if (appui == i && sur == i) c = Color.FromArgb((int)(c.R * .75), (int)(c.G * .75), (int)(c.B * .75)); float cx = l - 20 - Pas * (2 - i) + (zoome ? 0 : 1);
                        using (var t = new SolidBrush(c)) g.FillEllipse(t, cx - D / 2f, cy - D / 2f, D, D); using (var t = new Pen(Color.FromArgb(38, 0, 0, 0), 1)) g.DrawEllipse(t, cx - D / 2f + .5f, cy - D / 2f + .5f, D - 1, D - 1); if (!survol || !dispo) continue;
                        using (var t = new Pen(Color.FromArgb(150, 40, 20, 0), 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) using (var r = new SolidBrush(Color.FromArgb(150, 0, 40, 0)))
                            if (i == 0) g.DrawLine(t, cx - 3.2f, cy, cx + 3.2f, cy); else if (i == 2) { g.DrawLine(t, cx - 2.6f, cy - 2.6f, cx + 2.6f, cy + 2.6f); g.DrawLine(t, cx + 2.6f, cy - 2.6f, cx - 2.6f, cy + 2.6f); }
                            else if (Immersion.Contient(Cible)) { g.FillPolygon(r, new[] { new PointF(cx - .6f, cy + .6f), new PointF(cx - 4.2f, cy + .6f), new PointF(cx - .6f, cy + 4.2f) }); g.FillPolygon(r, new[] { new PointF(cx + .6f, cy - .6f), new PointF(cx + 4.2f, cy - .6f), new PointF(cx + .6f, cy - 4.2f) }); }
                            else { g.FillPolygon(r, new[] { new PointF(cx - 3.2f, cy - 3.2f), new PointF(cx + 1.6f, cy - 3.2f), new PointF(cx - 3.2f, cy + 1.6f) }); g.FillPolygon(r, new[] { new PointF(cx + 3.2f, cy + 3.2f), new PointF(cx - 1.6f, cy + 3.2f), new PointF(cx + 3.2f, cy - 1.6f) }); }
                    }
                }
            }
            return b;
        }
        int Sous(int x, int y) { for (int i = 0; i < 3; i++) if (Math.Abs(x - (gauche - 20 - Pas * (2 - i))) <= 10 && y - haut / 2 <= 12 && (haut / 2 - y <= 12 || cadre.T <= 0)) return i; return -1; } // tout en haut de l'ecran, pousser la souris contre le bord suffit
        protected override void WndProc(ref WF.Message m)
        {
            int x = (short)(m.LParam.ToInt64() & 0xFFFF), y = (short)((m.LParam.ToInt64() >> 16) & 0xFFFF);
            switch (m.Msg)
            {
                case 0x21: m.Result = new IntPtr(3); return;
                case 0x20: W32.SetCursor(W32.LoadCursor(IntPtr.Zero, 32512)); m.Result = new IntPtr(1); return;
                case 0x200: if (!survol) { var s = new W32.SUIVI { f = 2, h = Handle }; s.cb = Marshal.SizeOf(s); W32.TrackMouseEvent(ref s); survol = true; } int n = Sous(x, y); if (n != sur) { sur = n; attente.Stop(); if (n == 1 && agrandit) attente.Start(); } Peindre(); break;
                case 0x2A3: survol = false; sur = -1; appui = -1; attente.Stop(); Peindre(); break;
                case 0x201: appui = Sous(x, y); attente.Stop(); Peindre(); break;
                case 0x202: int a = appui; appui = -1; if (a >= 0 && a == Sous(x, y)) Agir(a); Peindre(); break;
                case 0x205: if (Sous(x, y) >= 0) { int cx = CentreX(1), cy = cadre.T + haut; Fenetres.Dire(delegate { MenuFenetre.Ouvrir(Cible, cx - 14, cy + 2); }); } break;
            }
            base.WndProc(ref m);
        }
        // Comme sur un Mac, fermer la fenetre d'un lecteur n'arrete pas la musique : l'application reste ouverte (son point sous l'icone du Dock), un clic la ramene. « Quitter », dans le Dock, l'arrete vraiment.
        static readonly string[] lecteurs = { "spotify.exe", "applemusic.exe", "itunes.exe", "deezer.exe", "tidal.exe", "amazon music.exe" };
        static bool Musicale(uint p) { return Reglages.Lire("musiquefond") && Array.IndexOf(lecteurs, System.IO.Path.GetFileName(W32.CheminProcessus(p) ?? "").ToLowerInvariant()) >= 0; }
        void Agir(int i)
        {
            if (i == 2) { if (!Musicale(pid)) W32.PostMessage(Cible, 0x112, new IntPtr(0xF060), IntPtr.Zero); else { var h = Cible; Fenetres.Dire(delegate { W32.SansAnimation(delegate { W32.ShowWindow(h, 6); }); }); } } else if (i == 0 && reduit) { Fenetres.Dire(delegate { Genie.Reduire(Cible); }); } else if (i == 1 && agrandit) { bool alt = (W32.GetAsyncKeyState(0x12) & 0x8000) != 0; Fenetres.Dire(delegate { if (alt) W32.ShowWindow(Cible, W32.IsZoomed(Cible) ? 9 : 3); else Immersion.Basculer(Cible); }); }
        }
    }

    // Le dernier dessin des pastilles de chaque fenetre : « Toutes les fenetres » et l'animation du Dock le reposent sur leurs images, sinon les boutons de Windows y reviendraient.
    class Pastilles
    {
        public Bitmap Image; public int Large, Haut, Bord; static readonly Dictionary<IntPtr, Pastilles> toutes = new Dictionary<IntPtr, Pastilles>();
        public static void Garder(IntPtr h, Pastilles p) { lock (toutes) { Pastilles a; if (toutes.TryGetValue(h, out a)) a.Image.Dispose(); if (p == null) toutes.Remove(h); else toutes[h] = p; } }
        public static bool Connait(IntPtr h) { lock (toutes) return toutes.ContainsKey(h); }
        // Une copie, a rendre par celui qui la prend.
        public static Pastilles De(IntPtr h) { if (!Reglages.Lire("pastilles")) return null; lock (toutes) { Pastilles p; return toutes.TryGetValue(h, out p) ? new Pastilles { Image = (Bitmap)p.Image.Clone(), Large = p.Large, Haut = p.Haut, Bord = p.Bord } : null; } }
    }

    // Une petite fenetre transparente hors de l'ecran, que Windows recopie sur la vignette d'une autre.
    class Calque : WF.NativeWindow, IDisposable
    {
        public Calque(Bitmap b)
        {
            CreateHandle(new WF.CreateParams { Caption = "GlowUp - calque", Style = unchecked((int)0x80000000), ExStyle = 0x080800A0, X = -30000, Y = -30000, Width = b.Width, Height = b.Height });
            IntPtr e = W32.GetDC(IntPtr.Zero), dc = W32.CreateCompatibleDC(e), hb = b.GetHbitmap(Color.FromArgb(0)), av = W32.SelectObject(dc, hb); try { var p = new W32.POINT { X = -30000, Y = -30000 }; var t = new W32.TAILLE2 { L = b.Width, H = b.Height }; var z = new W32.POINT(); var f = new W32.FONDU { alpha = 255, format = 1 }; W32.UpdateLayeredWindow(Handle, e, ref p, ref t, dc, ref z, 0, ref f, 2); } finally { W32.SelectObject(dc, av); W32.DeleteObject(hb); W32.DeleteDC(dc); W32.ReleaseDC(IntPtr.Zero, e); } W32.ShowWindow(Handle, 8);
        }
        public void Dispose() { DestroyHandle(); }
    }

    static class Fenetres
    {
        static Thread fil; static WF.Control pont; static Dispatcher interface_; static readonly Dictionary<IntPtr, Feux> feux = new Dictionary<IntPtr, Feux>(); static readonly Dictionary<uint, IntPtr> ecoutes = new Dictionary<uint, IntPtr>(); static readonly W32.WinEventProc rappel = Evenement; static readonly W32.CrochetProc souris = Souris; static IntPtr h1, h2, crochet; static bool avale, laisser, prevu; static WF.Timer suite; static IntPtr passe; static int tours; static volatile bool pastilles, clic; static IntPtr devant; static readonly uint moi = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
        public static void Dire(Action a) { if (interface_ != null) interface_.BeginInvoke(new Action(delegate { try { a(); } catch (Exception e) { Journal.Noter("fenetres", e); } })); }

        public static void Demarrer(Dispatcher d)
        {
            interface_ = d; Regler(); fil = new Thread(delegate()
            {
                pont = new WF.Control(); var h = pont.Handle; WF.Application.ThreadException += delegate(object o, ThreadExceptionEventArgs e) { Journal.Noter("pastilles", e.Exception); }; h1 = W32.SetWinEventHook(3, 3, IntPtr.Zero, rappel, 0, 0, 0); h2 = W32.SetWinEventHook(0x16, 0x17, IntPtr.Zero, rappel, 0, 0, 0);
                var t = new WF.Timer { Interval = 300 }; t.Tick += delegate { Revoir(); }; t.Start();
                // Windows annonce qu'une fenetre passe devant un peu avant de la monter vraiment : on suit de pres pendant ce court instant.
                suite = new WF.Timer { Interval = 15 }; suite.Tick += delegate { Feux f; if (++tours > 14 || W32.GetForegroundWindow() != passe || !feux.TryGetValue(passe, out f)) { suite.Stop(); return; } f.Devancer(); };
                WF.Application.Run(); t.Dispose(); suite.Dispose(); foreach (var f in feux.Values) f.Dispose(); feux.Clear(); foreach (var e in ecoutes.Values) W32.UnhookWinEvent(e); W32.UnhookWinEvent(h1); W32.UnhookWinEvent(h2); if (crochet != IntPtr.Zero) W32.UnhookWindowsHookEx(crochet); pont.Dispose();
            }) { IsBackground = true, Name = "fenetres", Priority = ThreadPriority.AboveNormal }; fil.SetApartmentState(ApartmentState.STA); fil.Start();
        }
        public static void Regler() { pastilles = Reglages.Lire("pastilles"); clic = Reglages.Lire("clicbureau"); }
        public static void Reveiller() { if (pont != null) try { pont.BeginInvoke(new Action(Revoir)); } catch (InvalidOperationException) { } } // tout de suite, sans attendre le prochain tour
        public static void Arreter() { if (pont == null) return; try { pont.BeginInvoke(new Action(WF.Application.ExitThread)); fil.Join(800); } catch (InvalidOperationException) { } }

        static void Evenement(IntPtr k, uint e, IntPtr h, int o, int c, uint t, uint ms)
        {
            if (e == 0x800B) { Feux f; if (o == 0 && c == 0 && h != IntPtr.Zero && feux.TryGetValue(h, out f)) f.Bouger(); return; } Feux q; if (pastilles && h != IntPtr.Zero && feux.TryGetValue(h, out q)) try { if (e == 0x16) q.Disparaitre(); else if (!SansTitre(h)) { q.Devancer(); if (e == 3) { passe = h; tours = 0; suite.Start(); } } } catch (Exception x) { Journal.Noter("pastilles", x); } if (prevu) return; prevu = true; pont.BeginInvoke(new Action(delegate { prevu = false; Revoir(); }));
        }

        // Les fenetres cachees derriere d'autres n'ont peut-etre jamais eu leurs pastilles : on les prepare, puis on previent.
        public static void Etudier(List<IntPtr> l, Action fini)
        {
            if (pont == null || !pastilles) return; try { pont.BeginInvoke(new Action(delegate { foreach (var h in l) try { if (!W32.IsWindow(h) || SansTitre(h) || (W32.GetWindowLong(h, -16) & 0x000B0000) == 0) continue; Feux f; if (!feux.TryGetValue(h, out f)) feux[h] = f = new Feux(h); f.Etudier(); } catch (Exception e) { Journal.Noter("pastilles", e); } Dire(fini); })); } catch (InvalidOperationException) { }
        }

        // Une video en plein ecran n'a plus de barre de titre : ses pastilles s'effacent avec elle.
        static bool SansTitre(IntPtr h) { return (W32.GetWindowLong(h, -16) & 0x00C00000) != 0x00C00000 && Immersion.Remplit(W32.Cadre(h)); }

        // Regarde les fenetres visibles, de la plus haute a la plus basse, et s'arrete a la premiere qui cache toutes les autres.
        static void Revoir()
        {
            try
            {
                var vues = new List<IntPtr>(); bool couvert = false, dossiers = false; var ecran = WF.Screen.PrimaryScreen; var zone = ecran.WorkingArea; IntPtr premier = W32.GetForegroundWindow(); uint pp; W32.GetWindowThreadProcessId(premier, out pp); if (pp == moi) premier = devant; else devant = premier; // un menu de GlowUp ne grise pas la fenetre en cours
                W32.EnumWindows(delegate(IntPtr h, IntPtr p)
                {
                    if (!W32.IsWindowVisible(h) || W32.IsIconic(h)) return true; int ex = W32.GetWindowLong(h, -20), st = W32.GetWindowLong(h, -16); if ((ex & 0x08000080) != 0 && (ex & 0x40000) == 0) return true; if (W32.Voilee(h)) return true; uint pid; W32.GetWindowThreadProcessId(h, out pid); if (pid == moi) return true; string c = W32.Classe(h); if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Windows.UI.Core.CoreWindow" || c.StartsWith("Windhawk.")) return true;
                    if (c == "CabinetWClass") dossiers = true; var r = W32.Cadre(h); if (r.R - r.L < 140 || r.B - r.T < 60) return true; if ((st & 0x000B0000) != 0 && ecran.Bounds.Contains(new Point(r.R - 30, Math.Max(0, r.T + 10)))) vues.Add(h); if (r.L <= zone.Left && r.T <= zone.Top && r.R >= zone.Right && r.B >= zone.Bottom - 2) { couvert = true; return false; } return true;
                }, IntPtr.Zero);
                Immersion.Verifier(vues); if (!pastilles) vues.Clear(); else vues.RemoveAll(SansTitre); foreach (var h in feux.Keys.ToList()) if (!vues.Contains(h)) { if (W32.IsWindow(h)) feux[h].Disparaitre(); else { feux[h].Dispose(); feux.Remove(h); } }
                foreach (var h in vues) { Feux f; if (!feux.TryGetValue(h, out f)) { feux[h] = f = new Feux(h); if (!ecoutes.ContainsKey(f.Pid)) ecoutes[f.Pid] = W32.SetWinEventHook(0x800B, 0x800B, IntPtr.Zero, rappel, f.Pid, 0, 0); } f.Suivre(h == premier); }
                foreach (var p in ecoutes.Keys.ToList()) if (!feux.Values.Any(f => f.Pid == p)) { W32.UnhookWinEvent(ecoutes[p]); ecoutes.Remove(p); }
                bool veut = clic && (!couvert || dossiers); if (veut && crochet == IntPtr.Zero) crochet = W32.SetWindowsHookEx(14, souris, W32.GetModuleHandle(null), 0); else if (!veut && crochet != IntPtr.Zero) { W32.UnhookWindowsHookEx(crochet); crochet = IntPtr.Zero; }
            }
            catch (Exception e) { Journal.Noter("pastilles", e); }
        }

        // Clic droit sur le bureau ou dans une liste de fichiers : le menu de GlowUp a la place de celui de Windows. Tout le reste passe sans y toucher.
        static W32.POINT pose; static IntPtr chez; // chez : la fenetre dont on a pris un fichier ; zero pour le vide du bureau
        static IntPtr Souris(int n, IntPtr w, IntPtr l)
        {
            int m = w.ToInt32(); if (n >= 0 && m == 0x200 && avale)
            {
                // Un glisser avec le bouton droit (deplacer, copier ici) : rendu a l'Explorateur.
                var p = (W32.POINT)Marshal.PtrToStructure(l, typeof(W32.POINT)); if (Math.Abs(W32.Reel(p.X) - pose.X) + Math.Abs(W32.Reel(p.Y) - pose.Y) > 9 && chez != IntPtr.Zero) { avale = false; laisser = true; W32.mouse_event(8, 0, 0, 0, UIntPtr.Zero); }
            }
            else if (n >= 0 && (m == 0x204 || m == 0x205))
            {
                if (m == 0x204) { avale = false; if (laisser) laisser = false; else { var p = (W32.POINT)Marshal.PtrToStructure(l, typeof(W32.POINT)); p.X = W32.Reel(p.X); p.Y = W32.Reel(p.Y); avale = (W32.GetAsyncKeyState(0x10) & 0x8000) == 0 && Prendre(p); pose = p; } if (avale) return new IntPtr(1); }
                else if (avale) { avale = false; var p = (W32.POINT)Marshal.PtrToStructure(l, typeof(W32.POINT)); p.X = W32.Reel(p.X); p.Y = W32.Reel(p.Y); var q = pose; var f = chez; Dire(delegate { if (f == IntPtr.Zero) MenuBureau.Ouvrir(p.X, p.Y); else MenuFichier.Ouvrir(q, f); }); return new IntPtr(1); }
            }
            return W32.CallNextHookEx(crochet, n, w, l);
        }
        static bool Prendre(W32.POINT p)
        {
            IntPtr h = W32.WindowFromPoint(p), racine = W32.GetAncestor(h, 2); string c = W32.Classe(racine); chez = IntPtr.Zero; if (MenuFichier.Concerne(h, racine, c)) { chez = racine; return true; } if (c != "Progman" && c != "WorkerW") return false; if (W32.Classe(h) != "SysListView32") return true; IntPtr r; if (W32.SendMessageTimeout(h, 0x103D, IntPtr.Zero, IntPtr.Zero, 2, 40, out r) == IntPtr.Zero) return false; if ((int)r.ToInt64() >= 0) chez = racine; return true;
        }
        public static void MenuWindows() { laisser = true; var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) }; t.Tick += delegate { t.Stop(); W32.mouse_event(8, 0, 0, 0, UIntPtr.Zero); W32.mouse_event(16, 0, 0, 0, UIntPtr.Zero); }; t.Start(); }
    }

    // Plein ecran : la fenetre prend tout l'ecran, la barre et le Dock s'effacent et reviennent quand la souris touche le bord.
    // Windows refuse de deplacer une fenetre « agrandie » : elle est donc rendue a sa taille normale, puis etendue. Un fond noir se glisse
    // juste derriere elle pour ses coins arrondis, comme les bords d'un ecran de MacBook.
    static class Immersion
    {
        class Etat { public bool Zoome; public W32.RECT Avant; public DateTime Debut, Rate = DateTime.MaxValue; }
        static readonly Dictionary<IntPtr, Etat> pleins = new Dictionary<IntPtr, Etat>(), anciens = new Dictionary<IntPtr, Etat>(); static HashSet<IntPtr> connues; static readonly Dictionary<IntPtr, int> dessous = new Dictionary<IntPtr, int>(); static System.Windows.Window noir; static IntPtr fond; static bool tendu;
        public static bool Contient(IntPtr h) { lock (pleins) return pleins.ContainsKey(h); }
        // Reduite, cachee pres de l'horloge ou restee sur un autre bureau virtuel, une fenetre garde sa place dans « pleins » mais ne se voit plus.
        static bool EnVue(IntPtr h) { return W32.IsWindow(h) && W32.IsWindowVisible(h) && !W32.IsIconic(h) && !W32.Voilee(h); }
        public static bool Derriere { get { lock (pleins) return pleins.Keys.Any(EnVue); } } // une fenetre en plein ecran est encore visible sous la barre
        public static void Basculer(IntPtr h)
        {
            Etat e; lock (pleins) pleins.TryGetValue(h, out e); if (e != null) { Rendre(h, e); return; } if (!W32.IsWindow(h)) return;
            e = new Etat { Zoome = W32.IsZoomed(h), Debut = DateTime.Now }; if (e.Zoome || W32.IsIconic(h)) W32.SansAnimation(delegate { W32.ShowWindow(h, 9); }); W32.RECT c = new W32.RECT(); int g = 7, d = 7, bas = 7, ht = 0;
            for (int i = 0; i < 12; i++) { W32.GetWindowRect(h, out e.Avant); c = W32.Cadre(h); if (c.L >= e.Avant.L && c.L - e.Avant.L < 14 && e.Avant.R - c.R >= 0 && e.Avant.R - c.R < 14 && e.Avant.B >= c.B) { g = c.L - e.Avant.L; d = e.Avant.R - c.R; bas = e.Avant.B - c.B; ht = c.T - e.Avant.T; break; } Thread.Sleep(15); }
            if (Remplit(e.Avant)) { e.Avant = Ordinaire; e.Zoome = true; } // elle remplissait deja tout l'ecran : en sortir doit la rendre a une taille normale
            lock (pleins) pleins[h] = e; var b = WF.Screen.PrimaryScreen.Bounds; W32.SetWindowPos(h, IntPtr.Zero, -g - 1, -ht - 1, b.Width + g + d + 2, b.Height + ht + bas + 2, 0x14); W32.SetForegroundWindow(h); Barre.Revoir(); Suivre(h);
        }
        static void Rendre(IntPtr h, Etat e)
        {
            lock (pleins) pleins.Remove(h); var r = e.Avant; if (r.R > r.L) W32.SetWindowPos(h, IntPtr.Zero, r.L, r.T, r.R - r.L, r.B - r.T, 0x14); if (e.Zoome) W32.SansAnimation(delegate { W32.ShowWindow(h, 3); }); Barre.Revoir(); Suivre(h);
        }
        // Tient le fond noir juste derriere la fenetre en plein ecran qu'on voit, et le retire des qu'on n'en voit plus aucune : sinon il cache le bureau.
        public static void Suivre(IntPtr premier)
        {
            if (!Contient(premier) || !EnVue(premier)) { premier = LeDock.Fenetres().FirstOrDefault(h => Contient(h) && EnVue(h)); if (premier == IntPtr.Zero) { Detendre(); return; } }
            if (noir == null) { noir = new System.Windows.Window { Title = "GlowUp - fond noir", WindowStyle = System.Windows.WindowStyle.None, ResizeMode = System.Windows.ResizeMode.NoResize, ShowInTaskbar = false, ShowActivated = false, Background = System.Windows.Media.Brushes.Black, Left = -32000, Top = -32000, Width = 1, Height = 1 }; noir.SourceInitialized += delegate { var k = fond = new System.Windows.Interop.WindowInteropHelper(noir).Handle; W32.SetWindowLong(k, -20, W32.GetWindowLong(k, -20) | 0x08000080); int v = 1; W32.DwmSetWindowAttribute(k, 33, ref v, 4); W32.DwmSetWindowAttribute(k, 3, ref v, 4); }; noir.Show(); }
            var b = WF.Screen.PrimaryScreen.Bounds; W32.SetWindowPos(fond, premier, 0, 0, b.Width, b.Height, 0x50); tendu = true;
        }
        // Range hors de l'ecran, jamais detruit : Windows note l'ordre des fenetres quand on montre le bureau, et sans ce repere il les rendrait dans le desordre.
        static void Detendre() { if (noir == null || !tendu) return; tendu = false; W32.SetWindowPos(fond, IntPtr.Zero, -32000, -32000, 1, 1, 0x94); }
        public static bool Remplit(W32.RECT c) { var b = WF.Screen.PrimaryScreen.Bounds; return c.T <= 2 && c.L <= 2 && c.R >= b.Width - 2 && c.B >= b.Height - 2; }
        static bool Couvre(IntPtr h) { return !W32.IsZoomed(h) && (W32.GetWindowLong(h, -16) & 0x00C00000) == 0x00C00000 && Remplit(W32.Cadre(h)); }
        static W32.RECT Ordinaire { get { var z = WF.Screen.PrimaryScreen.WorkingArea; int l = z.Width * 4 / 5, t = z.Height * 4 / 5; var r = new W32.RECT { L = z.Left + (z.Width - l) / 2, T = z.Top + (z.Height - t) / 2 }; r.R = r.L + l; r.B = r.T + t; return r; } }
        // Une fenetre qui couvre tout l'ecran EST en plein ecran, quoi qu'il se soit passe entre-temps (reduite puis rendue, GlowUp relance) : on se fie a ce
        // qu'on voit, pas seulement a ce qu'on a note. Et une seule mauvaise lecture, pendant une animation, ne suffit pas a l'en faire sortir.
        public static void Verifier(List<IntPtr> vues)
        {
            bool change = false, depart = connues == null; if (depart) connues = new HashSet<IntPtr>(LeDock.Fenetres()); List<IntPtr> agrandir = new List<IntPtr>(), descendre = new List<IntPtr>(); lock (pleins)
            {
                foreach (var h in vues)
                {
                    bool neuve = connues.Add(h); if (pleins.ContainsKey(h) || !Couvre(h)) continue;
                    if (neuve && !depart && (W32.GetWindowLong(h, -16) & 0x10000) != 0) { agrandir.Add(h); continue; } // une application rouverte a la taille du plein ecran d'hier : agrandie, sous la barre
                    Etat e; if (!anciens.TryGetValue(h, out e)) e = new Etat { Zoome = true, Avant = Ordinaire }; e.Debut = DateTime.Now; e.Rate = DateTime.MaxValue; pleins[h] = e; change = true;
                }
                foreach (var h in pleins.Keys.ToList())
                {
                    var e = pleins[h]; if (W32.IsWindow(h)) { if (W32.IsIconic(h) || !W32.IsWindowVisible(h) || Couvre(h) || (DateTime.Now - e.Debut).TotalMilliseconds < 700) { e.Rate = DateTime.MaxValue; continue; } if (e.Rate == DateTime.MaxValue) e.Rate = DateTime.Now; if ((DateTime.Now - e.Rate).TotalMilliseconds < 800) continue; anciens[h] = e; }
                    pleins.Remove(h); change = true;
                }
                // Comme sur un Mac, aucune fenetre ne garde sa barre de titre sous la barre des menus : elle redescend juste en dessous, sauf pendant qu'on la deplace.
                int haut = WF.Screen.PrimaryScreen.WorkingArea.Top; bool tenue = (W32.GetAsyncKeyState(1) & 0x8000) != 0; foreach (var h in dessous.Keys.ToList()) if (!vues.Contains(h)) dessous.Remove(h);
                foreach (var h in vues)
                {
                    var c = W32.Cadre(h); if (haut <= 0 || c.T >= haut || W32.IsZoomed(h) || pleins.ContainsKey(h) || Couvre(h) || (W32.GetWindowLong(h, -16) & 0x00C00000) != 0x00C00000) { dessous.Remove(h); continue; } if (tenue) continue;
                    int n; dessous.TryGetValue(h, out n); dessous[h] = n = Math.Min(n + 1, 20); if (n == 3 || n == 12) descendre.Add(h);
                }
                foreach (var h in anciens.Keys.ToList()) if (!W32.IsWindow(h)) anciens.Remove(h); if (connues.Count > 400) connues.RemoveWhere(h => !W32.IsWindow(h));
            }
            foreach (var h in descendre)
            {
                var k = h; Fenetres.Dire(delegate { W32.RECT w; if (!W32.GetWindowRect(k, out w)) return; var c = W32.Cadre(k); var z = WF.Screen.PrimaryScreen.WorkingArea; int ht = Math.Min(c.B - c.T, z.Height); W32.SetWindowPos(k, IntPtr.Zero, w.L, z.Top - (c.T - w.T), w.R - w.L, ht + (c.T - w.T) + (w.B - c.B), 0x4014); });
            }
            foreach (var h in agrandir) { var k = h; Fenetres.Dire(delegate { W32.ShowWindow(k, 3); }); } if (change) Fenetres.Dire(delegate { Barre.Revoir(); Suivre(W32.GetForegroundWindow()); }); else if (tendu != Derriere) Fenetres.Dire(delegate { Suivre(W32.GetForegroundWindow()); }); // garde-fou : jamais de fond noir sans sa fenetre
        }
        public static void Finir() { List<KeyValuePair<IntPtr, Etat>> l; lock (pleins) l = pleins.ToList(); foreach (var x in l) if (W32.IsWindow(x.Key)) Rendre(x.Key, x.Value); if (noir != null) { noir.Close(); noir = null; tendu = false; } }
    }

    // Moities, quarts et organisation, comme le menu de la pastille verte.
    static class Tuiles
    {
        const int Ecart = 6;
        static void Mettre(IntPtr h, double x, double y, double l, double ht)
        {
            if (W32.IsZoomed(h) || W32.IsIconic(h)) W32.ShowWindow(h, 9); W32.RECT r; W32.GetWindowRect(h, out r); var c = W32.Cadre(h); W32.SetWindowPos(h, IntPtr.Zero, (int)Math.Round(x) - (c.L - r.L), (int)Math.Round(y) - (c.T - r.T), (int)Math.Round(l) + (c.L - r.L) + (r.R - c.R), (int)Math.Round(ht) + (c.T - r.T) + (r.B - c.B), 0x14);
        }
        public static void Placer(IntPtr h, string ou)
        {
            if (Immersion.Contient(h)) Immersion.Basculer(h); var z = WF.Screen.PrimaryScreen.WorkingArea; double x = z.Left + Ecart, y = z.Top + Ecart, l = z.Width - 2 * Ecart, ht = z.Height - 2 * Ecart, ml = (l - Ecart) / 2, mh = (ht - Ecart) / 2;
            if (ou == "remplir") { W32.ShowWindow(h, 3); return; } if (ou == "centrer") { if (W32.IsZoomed(h)) W32.ShowWindow(h, 9); var c = W32.Cadre(h); double cl = Math.Min(l, c.R - c.L), ch = Math.Min(ht, c.B - c.T); Mettre(h, x + (l - cl) / 2, y + (ht - ch) / 2, cl, ch); return; }
            if (ou == "gauche") Mettre(h, x, y, ml, ht); else if (ou == "droite") Mettre(h, x + ml + Ecart, y, ml, ht); else if (ou == "haut") Mettre(h, x, y, l, mh); else if (ou == "bas") Mettre(h, x, y + mh + Ecart, l, mh);
            else { var f = LeDock.Fenetres().Where(q => !W32.IsIconic(q) && q != h).Take(ou == "duo" ? 1 : 3).ToList(); f.Insert(0, h); bool quatre = ou == "quatre"; for (int i = 0; i < f.Count; i++) { bool seul = !quatre || (f.Count == 3 && i == 0) || f.Count < 3; int col = seul ? i % 2 : f.Count == 3 ? 1 : i % 2, lig = seul ? 0 : f.Count == 3 ? i - 1 : i / 2; Mettre(f[i], x + col * (ml + Ecart), y + lig * (mh + Ecart), ml, seul ? ht : mh); } }
        }
    }

    static class MenuFenetre
    {
        public static void Ouvrir(IntPtr h, double x, double y)
        {
            Func<string, string, string, Article.Bouton> b = (s, n, o) => new Article.Bouton { Symbole = s, Nom = n, Agir = delegate { Tuiles.Placer(h, o); } }; bool p = Immersion.Contient(h); double e = SystemParametersPx;
            MenuVerre.Ouvrir(Math.Min(x, e - 210), y, new[] { Article.Entete(Tr._("Déplacer et redimensionner")), Article.Rang(b("t-gauche", Tr._("Gauche"), "gauche"), b("t-droite", Tr._("Droite"), "droite"), b("t-haut", Tr._("Haut"), "haut"), b("t-bas", Tr._("Bas"), "bas")), Article.Entete(Tr._("Remplir et organiser")), Article.Rang(b("t-plein", Tr._("Remplir"), "remplir"), b("t-centre", Tr._("Centrer"), "centrer"), b("t-duo", Tr._("Deux fenêtres"), "duo"), b("t-quatre", Tr._("Quatre fenêtres"), "quatre")), Article.Sep, Article.De(p ? Tr._("Quitter le plein écran") : Tr._("Plein écran"), delegate { Immersion.Basculer(h); }), Article.De(Tr._("Réduire dans le Dock"), delegate { Genie.Reduire(h); }) }, false, null);
        }
        static double SystemParametersPx { get { return System.Windows.SystemParameters.PrimaryScreenWidth; } }
    }

    static class MenuBureau
    {
        static readonly string Bureau = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        public static bool Icones { get { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced")) return !1.Equals(k.GetValue("HideIcons")); } }
        public static void Basculer() { W32.PostMessage(Vue, 0x111, new IntPtr(0x7402), IntPtr.Zero); }
        static IntPtr Vue { get { IntPtr v = W32.FindWindowEx(W32.FindWindow("Progman", null), IntPtr.Zero, "SHELLDLL_DefView", null); if (v == IntPtr.Zero) W32.EnumWindows(delegate(IntPtr h, IntPtr l) { v = W32.FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null); return v == IntPtr.Zero; }, IntPtr.Zero); return v; } }
        public static void Ouvrir(double x, double y)
        {
            var l = new List<Article> { Article.De(Tr._("Nouveau dossier"), NouveauDossier) }; bool coller = false; try { coller = System.Windows.Clipboard.ContainsFileDropList(); } catch (ExternalException) { } if (coller) l.Add(Article.De(Tr._("Coller l’élément"), Coller)); l.Add(Article.Sep);
            l.Add(Article.De(Tr._("Modifier le fond d’écran…"), Galerie.Basculer)); l.Add(Article.De(Tr._("Modifier les widgets…"), GalerieWidgets.Basculer)); l.AddRange(Widgets.MenuRanger()); l.Add(Article.Choix(Tr._("Afficher les icônes"), Icones, Basculer)); l.Add(Article.Sep);
            l.Add(Article.De(Tr._("Toutes les fenêtres"), Expose.Basculer)); l.Add(Article.De(Tr._("Launchpad"), Launchpad.Basculer)); l.Add(Article.Sep); l.Add(Article.De(Tr._("Ouvrir le Terminal ici"), delegate { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("wt.exe", "-d \"" + Bureau + "\"") { UseShellExecute = true }); } catch (System.ComponentModel.Win32Exception) { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("powershell.exe") { WorkingDirectory = Bureau, UseShellExecute = true }); } }));
            l.Add(Article.De(Tr._("Réglages d’affichage…"), delegate { Preferences.Ouvrir("ecran"); })); l.Add(Article.Sep); l.Add(Article.De(Tr._("Autres options de Windows…"), Fenetres.MenuWindows)); MenuVerre.Ouvrir(x, y, l, false, null);
        }
        static void NouveauDossier() { string d = System.IO.Path.Combine(Bureau, Tr._("Nouveau dossier")), c = d; for (int i = 2; System.IO.Directory.Exists(c) || System.IO.File.Exists(c); i++) c = d + " " + i; System.IO.Directory.CreateDirectory(c); if (!Icones) Barre.Ouvrir("explorer.exe", "/select,\"" + c + "\""); }
        static void Coller() { dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")); s.NameSpace(0).Self.InvokeVerb("Paste"); }
    }
}
