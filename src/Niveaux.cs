// GlowUp, niveaux : le volume et la luminosite s'affichent dans l'encoche, comme dans la Dynamic Island du MacBook Pro ; l'affichage de Windows est voile.
// Rien n'est modifie dans Windows : le voile est retire quand GlowUp se ferme ou quand on choisit l'affichage d'origine. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace GlowUp
{
    static partial class W32
    {
        [DllImport("user32.dll")] public static extern IntPtr RegisterPowerSettingNotification(IntPtr h, ref Guid g, int f);
        [DllImport("user32.dll")] public static extern bool UnregisterPowerSettingNotification(IntPtr n);
    }

    static class Niveaux
    {
        const string Fenetre = "XamlExplorerHostIslandWindow"; static Guid gLum = new Guid("aded5e82-b909-4619-9949-f5d71dac0bcb");
        static readonly int msgShell = W32.RegisterWindowMessage("SHELLHOOK"), msgExplorateur = W32.RegisterWindowMessage("TaskbarCreated"); static readonly W32.WinEventProc rappel = Evenement;
        static HwndSource source; static IntPtr h, crochet, alim, volet; static bool visible, voile, ajoute, muet; static double lum = -1, son = -1; static DateTime lumA, toucheA; static int largeurLum; static DispatcherTimer doute, suivi;
        public static string Mode { get { return Reglages.Texte("niveaux", "encoche"); } }

        public static void Regler() { try { if (Mode == "windows") Arreter(); else Demarrer(); } catch (Exception e) { Journal.Noter("niveaux", e); } }
        public static IEnumerable<Article> Options()
        {
            foreach (var x in new[] { new[] { "encoche", Encoche.Choisie ? Tr._("Dans la Dynamic Island") : Tr._("Dans l’encoche") }, new[] { "coin", Tr._("En haut à droite") }, new[] { "windows", Tr._("Affichage de Windows") } }) { string k = x[0]; yield return Article.Choix(x[1], Mode == k, delegate { Reglages.Ecrire("niveaux", k); Regler(); if (k != "windows") MontrerSon(); }); }
        }

        static void Demarrer()
        {
            if (source != null) return; source = new HwndSource(new HwndSourceParameters("GlowUp - niveaux") { WindowStyle = unchecked((int)0x80000000), ExtendedWindowStyle = 0x08000080, Width = 1, Height = 1, PositionX = -200, PositionY = -200 }); source.AddHook(Messages); h = source.Handle;
            doute = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(130) }; doute.Tick += delegate { doute.Stop(); Trancher(); }; suivi = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) }; suivi.Tick += delegate { if (!visible) suivi.Stop(); else if (Bouge()) MontrerSon(); };
            // Les touches de volume passent par ici : l'affichage de Windows ne sort meme pas. Maj + Alt : quart de cran, comme sur le Mac.
            W32.RegisterHotKey(h, 1, 0x4000, 0xAD); W32.RegisterHotKey(h, 2, 0, 0xAE); W32.RegisterHotKey(h, 3, 0, 0xAF); W32.RegisterHotKey(h, 4, 5, 0xAE); W32.RegisterHotKey(h, 5, 5, 0xAF);
            W32.RegisterShellHookWindow(h); alim = W32.RegisterPowerSettingNotification(h, ref gLum, 0); Relever(); Explorateur();
        }
        public static void Arreter()
        {
            if (source == null) return; doute.Stop(); suivi.Stop(); for (int i = 1; i <= 5; i++) W32.UnregisterHotKey(h, i); W32.DeregisterShellHookWindow(h); if (alim != IntPtr.Zero) W32.UnregisterPowerSettingNotification(alim); if (crochet != IntPtr.Zero) W32.UnhookWinEvent(crochet); crochet = alim = IntPtr.Zero;
            Voiler(false); if (ajoute && W32.IsWindow(volet)) W32.SetWindowLong(volet, -20, W32.GetWindowLong(volet, -20) & ~0x80000); ajoute = visible = false; volet = IntPtr.Zero; source.Dispose(); source = null;
        }
        // Si GlowUp a ete coupe net : rend l'affichage de Windows (« GlowUp.exe --taches », appele par la restauration).
        public static void Rendre() { foreach (var w in Volets()) if ((W32.GetWindowLong(w, -20) & 0x80000) != 0) W32.SetLayeredWindowAttributes(w, 0, 255, 2); }

        // --- la fenetre de Windows ---
        static bool Est(IntPtr w) { if ((W32.GetWindowLong(w, -20) & 0x08000008) != 0x08000008 || W32.Classe(w) != Fenetre || W32.Titre(w).Length > 0) return false; W32.RECT r; return W32.GetWindowRect(w, out r) && r.B - r.T < 160 && r.R - r.L < 700; }
        static IEnumerable<IntPtr> Volets() { IntPtr w = IntPtr.Zero; for (int i = 0; i < 50 && (w = W32.FindWindowEx(IntPtr.Zero, w, Fenetre, null)) != IntPtr.Zero; i++) if (Est(w)) yield return w; }
        static void Explorateur()
        {
            if (crochet != IntPtr.Zero) W32.UnhookWinEvent(crochet); uint pid; W32.GetWindowThreadProcessId(W32.FindWindow("Shell_TrayWnd", null), out pid); crochet = pid == 0 ? IntPtr.Zero : W32.SetWinEventHook(0x8001, 0x8003, IntPtr.Zero, rappel, pid, 0, 0); volet = Volets().FirstOrDefault(); visible = voile = false; if (volet != IntPtr.Zero) Voiler(true);
        }
        static void Voiler(bool o)
        {
            voile = o; if (volet == IntPtr.Zero || !W32.IsWindow(volet)) return; int ex = W32.GetWindowLong(volet, -20); if ((ex & 0x80000) == 0) { if (!o) return; W32.SetWindowLong(volet, -20, ex | 0x80000); ajoute = true; } W32.SetLayeredWindowAttributes(volet, 0, (byte)(o ? 0 : 255), 2);
        }
        static void Evenement(IntPtr k, uint e, IntPtr w, int o, int c, uint t, uint ms)
        {
            if (o != 0 || c != 0 || w == IntPtr.Zero || source == null) return; try
            {
                if (e == 0x8001) { if (w == volet) { volet = IntPtr.Zero; visible = false; } return; } if (w != volet && (e == 0x8003 || (volet != IntPtr.Zero && W32.IsWindow(volet)) || !Est(w))) return; if (w != volet) { volet = w; voile = false; }
                if (e == 0x8002) { if (!voile) Voiler(true); visible = true; Paraitre(); } else if (e == 0x8003) { visible = false; doute.Stop(); suivi.Stop(); if (!voile) Voiler(true); }
            }
            catch (Exception x) { Journal.Noter("niveaux", x); }
        }
        // Windows vient de sortir son affichage (voile). Luminosite, volume d'un casque... ou autre chose (mode avion) : dans ce cas on le laisse voir.
        static void Paraitre() { if (Depuis(lumA) < 500 || Depuis(toucheA) < 500) { Retenir(); MontrerLum(); } else doute.Start(); }
        static void Trancher()
        {
            if (!visible || Depuis(lumA) < 700) return; if (Bouge()) { suivi.Start(); MontrerSon(); return; }
            if (largeurLum > 0 && (lum >= .995 || lum <= .11) && Math.Abs(Largeur() - largeurLum) <= 2) { MontrerLum(); return; } Voiler(false);
        }
        static double Depuis(DateTime d) { return (DateTime.Now - d).TotalMilliseconds; }
        static int Largeur() { W32.RECT r; return W32.GetWindowRect(volet, out r) ? r.R - r.L : 0; }
        static void Retenir() { if (visible) largeurLum = Largeur(); }

        // --- les touches ---
        static IntPtr Messages(IntPtr w, int m, IntPtr wp, IntPtr lp, ref bool fait)
        {
            try
            {
                if (m == 0x312) { fait = true; int n = wp.ToInt32(); if (n == 1) { Materiel.Muet = !Materiel.Muet; MontrerSon(); } else Changer(n == 3 || n == 5 ? 1 : -1, n > 3 ? 64 : 16); }
                else if (m == msgShell) { if (wp.ToInt64() == 55) { toucheA = DateTime.Now; if (lum >= 0) MontrerLum(); } }
                else if (m == 0x218 && wp.ToInt64() == 0x8013 && lp != IntPtr.Zero && (Guid)Marshal.PtrToStructure(lp, typeof(Guid)) == gLum) { double v = Marshal.ReadInt32(lp, 20) / 100.0; bool premier = lum < 0; if (v == lum) return IntPtr.Zero; lum = v; if (premier) return IntPtr.Zero; lumA = DateTime.Now; if (visible || Depuis(toucheA) < 800) { Retenir(); MontrerLum(); } }
                else if (m == msgExplorateur) { var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) }; t.Tick += delegate { t.Stop(); if (source != null) Explorateur(); }; t.Start(); }
            }
            catch (Exception e) { Journal.Noter("niveaux", e); } return IntPtr.Zero;
        }
        // Seize crans, comme sur le Mac (on part du plus proche, chaque appui se voit) ; monter le son le remet s'il etait coupe.
        static void Changer(int sens, int crans)
        {
            double v = Materiel.Volume; if (v < 0) return; double n = Math.Max(0, Math.Min(1, (Math.Round(v * crans) + sens) / crans)); Materiel.Volume = n; if (sens > 0 && n > 0 && Materiel.Muet) Materiel.Muet = false; MontrerSon();
        }
        static bool Bouge() { return Math.Abs(Materiel.Volume - son) > .004 || Materiel.Muet != muet; }
        public static void Relever() { if (source == null) return; son = Materiel.Volume; muet = Materiel.Muet; } // appele de temps en temps : le volume a pu changer ailleurs

        // GlowUp vient de changer le son, ou s'apprete a changer la lumiere : on le montre comme pour les touches.
        public static void Annoncer(bool leSon) { if (leSon) MontrerSon(); else toucheA = DateTime.Now; }
        static void MontrerSon()
        {
            son = Materiel.Volume; muet = Materiel.Muet; string signe = "hp", nom = Tr._("Volume"); if (Materiel.Casque) { var a = Bt.Liste.FirstOrDefault(x => x.Connecte && x.Son); signe = a != null && a.Genre != "enceinte" ? a.Genre : "casque"; if (a != null) nom = a.Nom; } Montrer(signe, nom, Math.Max(0, son), muet || son <= .001);
        }
        static void MontrerLum() { if (!voile) Voiler(true); Montrer("soleil", Tr._("Luminosité"), Math.Max(0, lum), false); }
        static void Montrer(string signe, string nom, double v, bool eteint) { if (Mode == "encoche" && Encoche.Moi != null && !Encoche.Moi.Cede && Barre.EncocheVisible) { Barre.Couronner(); Encoche.Moi.Niveau(signe, v, eteint); } else Coin.Montrer(signe, nom, v, eteint); }
    }

    // La jauge blanche, toujours pleine d'un bord a l'autre de son arrondi.
    class Jauge : Grid
    {
        readonly Border plein; readonly double l, ht; double v = -1;
        public Jauge(double largeur, double hauteur) : this(largeur, hauteur, false) { }
        // « crans » : les seize segments d'Apple dans la Dynamic Island, un par appui sur la touche.
        public Jauge(double largeur, double hauteur, bool crans)
        {
            l = largeur; ht = hauteur; Width = l; Height = ht; IsHitTestVisible = false; VerticalAlignment = VerticalAlignment.Center; Clip = new RectangleGeometry(new Rect(0, 0, l, ht), ht / 2, ht / 2); Children.Add(new Border { Background = Dessin.B(crans ? "#57FFFFFF" : "#3DFFFFFF") }); plein = new Border { Background = Brushes.White, HorizontalAlignment = HorizontalAlignment.Left, Width = 0 }; Children.Add(plein); if (crans) for (int i = 1; i < 16; i++) Children.Add(new Border { Background = Brushes.Black, Width = 1, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(Math.Round(l * i / 16 - .5), 0, 0, 0) });
        }
        public void Aller(double x, bool anime) { if (x == v) return; bool neuf = v < 0; v = x; double c = Math.Round(l * Math.Max(0, Math.Min(1, x)) * 2) / 2; if (!anime || neuf) { plein.BeginAnimation(WidthProperty, null); plein.Width = c; } else plein.BeginAnimation(WidthProperty, Ui.Anim(plein.ActualWidth, c, 110)); }
    }

    // Haut-parleur dont les ondes s'allument avec le volume, barre quand le son est coupe ; soleil pour la luminosite ; casque ou ecouteurs s'il y en a.
    class SigneNiveau : FrameworkElement
    {
        string nom = "hp"; double v; bool eteint; readonly Brush fond; static readonly Brush pale = Dessin.B("#52FFFFFF");
        public SigneNiveau(double t, Brush f) { Width = Height = t; fond = f; IsHitTestVisible = false; VerticalAlignment = VerticalAlignment.Center; }
        public void Montrer(string n, double x, bool e) { if (n == nom && x == v && e == eteint) return; nom = n; v = x; eteint = e; InvalidateVisual(); }
        protected override void OnRender(DrawingContext d)
        {
            d.PushTransform(new ScaleTransform(Width / 24, Height / 24)); if (nom != "hp") Sym.Tracer(d, nom, eteint ? pale : Brushes.White); else Sym.Tracer(d, "hp", i => i < 2 || (!eteint && v > (i - 2) * .333) ? Brushes.White : pale);
            if (eteint) { Point a = new Point(3.4, 3.4), b = new Point(20.6, 20.6); if (fond != null) d.DrawLine(new Pen(fond, 5.2), a, b); d.DrawLine(new Pen(Brushes.White, 2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, a, b); } d.Pop();
        }
    }

    // Sans encoche : une pastille de verre en haut a droite, sous la barre, comme sur les autres Mac.
    class Coin : Vitre
    {
        static Coin moi; const double L = 262, H = 60, M = Verre.Marge; readonly Grid tout = new Grid { Width = L, Height = H, Margin = new Thickness(M) }; readonly TextBlock titre = new TextBlock { FontSize = 12.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(20, 9, 20, 0), VerticalAlignment = VerticalAlignment.Top, TextTrimming = TextTrimming.CharacterEllipsis }; readonly SigneNiveau signe = new SigneNiveau(17, null); readonly Jauge jauge = new Jauge(196, 6); readonly DispatcherTimer fin = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) }; bool la;
        Coin()
        {
            Ui.Preparer(this, true); Title = "GlowUp - niveau"; ShowActivated = false; IsHitTestVisible = false; FontFamily = Police.Texte; Width = L + 2 * M; Height = H + 2 * M; Left = SystemParameters.PrimaryScreenWidth - L - 12 - M; Top = 36 - M; tout.HorizontalAlignment = HorizontalAlignment.Left; tout.VerticalAlignment = VerticalAlignment.Top;
            TextElement.SetFontFamily(tout, Police.Texte); TextElement.SetForeground(tout, Brushes.White); TextOptions.SetTextFormattingMode(tout, TextFormattingMode.Display); Content = tout; tout.Children.Add(new Grid()); tout.Children.Add(titre); signe.HorizontalAlignment = jauge.HorizontalAlignment = HorizontalAlignment.Left; signe.VerticalAlignment = jauge.VerticalAlignment = VerticalAlignment.Top; signe.Margin = new Thickness(19, 32, 0, 0); jauge.Margin = new Thickness(45, 38, 0, 0); tout.Children.Add(signe); tout.Children.Add(jauge);
            SourceInitialized += delegate { var k = new WindowInteropHelper(this).Handle; W32.SetWindowLong(k, -20, W32.GetWindowLong(k, -20) | 0x080000A0); }; fin.Tick += delegate { fin.Stop(); la = false; var a = Ui.Anim(tout.Opacity, 0, 260); a.Completed += delegate { if (!la) Hide(); }; tout.BeginAnimation(OpacityProperty, a); };
        }
        void Vitrer(bool ap) { double x = Left + M, y = Top + M; var z = ap ? Verre.Papier((int)x, (int)y, (int)L, (int)H, 22) : Verre.Ecran((int)x, (int)y, (int)L, (int)H, 22); tout.Children.RemoveAt(0); tout.Children.Insert(0, Verre.Plaque(Verre.Cuire(z, x, y, L, H, 24, .5, .45))); }
        public static void Montrer(string s, string nom, double v, bool eteint)
        {
            if (moi == null) moi = new Coin(); var c = moi; c.titre.Text = nom; c.signe.Montrer(s, v, eteint); c.jauge.Aller(eteint ? 0 : v, c.la); c.fin.Stop(); c.fin.Start(); if (c.la) return; if (!c.IsVisible) { c.Vitrer(false); c.tout.BeginAnimation(OpacityProperty, null); c.tout.Opacity = 0; c.Show(); } c.la = true; c.tout.BeginAnimation(OpacityProperty, Ui.Anim(c.tout.Opacity, 1, 140));
        }
        public static BitmapSource Apercu()
        {
            var c = new Coin(); c.Vitrer(true); c.titre.Text = "Aurora Buds"; c.signe.Montrer("hp", .6, false); c.jauge.Aller(.6, false); c.Content = null; c.tout.Margin = new Thickness(c.Left + M, 36, 0, 0); var g = Spotlight.Fenetre(); TextElement.SetFontFamily(g, Police.Texte); g.Children.Add(c.tout); return Dessin.Rendu(g, 1366, 768);
        }
    }
}
