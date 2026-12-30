// GlowUp, menus en verre : utilises par la barre de menus et par le Dock. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace GlowUp
{
    class Article
    {
        public class Bouton { public string Symbole, Nom; public Action Agir; }
        public string Texte, Raccourci, Signe; public Action Agir; public bool Coche, Trait, Titre, Grise; public Bouton[] Boutons; public Func<IEnumerable<Article>> Enfants;
        public static Article Sep { get { return new Article { Trait = true }; } }
        public static Article De(string t, Action a) { var p = t.Split('\t'); return new Article { Texte = p[0], Raccourci = p.Length > 1 ? p[1] : null, Agir = a }; }
        public static Article Choix(string t, bool c, Action a) { var r = De(t, a); r.Coche = c; return r; }
        public static Article Bascule(string t, string cle, Action apres) { return Choix(t, Reglages.Lire(cle), delegate { Reglages.Ecrire(cle, !Reglages.Lire(cle)); if (apres != null) apres(); }); }
        public Article Avec(string signe) { Signe = signe; return this; } // un petit dessin devant le mot, comme dans les menus du dernier macOS
        public static Article Entete(string t) { return new Article { Texte = t, Titre = true, Grise = true }; }
        public static Article Info(string t) { return new Article { Texte = t, Grise = true }; }
        public static Article Rang(params Bouton[] b) { return new Article { Boutons = b }; } // une rangee d'icones
        public static Article Sous(string t, Func<IEnumerable<Article>> l) { return new Article { Texte = t, Enfants = l }; } // un sous-menu
    }

    class MenuVerre : Vitre
    {
        public static MenuVerre Ouvert; public static bool Essai; const double Ligne = 24, M = Verre.Marge;
        List<Article> articles; readonly List<Border> lignes = new List<Border>(); Action fini; int sel = -1, surQui = -1; bool ferme; IntPtr avant; MenuVerre parent, enfant; readonly DispatcherTimer retard = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };

        // x, y : point d'ancrage a l'ecran ; versHaut : le menu s'ouvre au-dessus du point, centre sur x (cas du Dock).
        public static MenuVerre Ouvrir(double x, double y, IEnumerable<Article> l, bool versHaut, Action fini)
        {
            if (Ouvert != null) Ouvert.Quitter(null); var m = Avance.Prendre(() => new MenuVerre(false)); m.Garnir(x, y, l.ToList(), versHaut, fini, null); Ouvert = m; Ui.Devant(m); return m;
        }

        // Essai : le menu seul, a poser sur une image du bureau.
        public static FrameworkElement Apercu(double x, double y, List<Article> l) { Essai = true; var m = new MenuVerre(false); m.Garnir(x, y, l, false, null, null); var h = (Grid)m.Content; m.Content = null; h.Margin = new Thickness(m.Left + M, m.Top + M, 0, 0); return h; }
        public static MenuVerre Vide() { return new MenuVerre(false); }
        // La fenetre seule. Un sous-menu ne prend jamais le clavier.
        MenuVerre(bool sous)
        {
            Ui.Preparer(this, true); Title = "GlowUp - menu"; FontFamily = Police.Texte; ShowActivated = !sous;
            if (sous) SourceInitialized += delegate { var k = new WindowInteropHelper(this).Handle; W32.SetWindowLong(k, -20, W32.GetWindowLong(k, -20) | 0x08000000); HwndSource.FromHwnd(k).AddHook(delegate(IntPtr w, int m, IntPtr p, IntPtr q, ref bool fait) { if (m != 0x21) return IntPtr.Zero; fait = true; return new IntPtr(3); }); };
        }
        void Garnir(double x, double y, List<Article> l, bool versHaut, Action f, MenuVerre pere)
        {
            articles = l; fini = f; parent = pere; avant = W32.GetForegroundWindow();
            bool coches = l.Any(a => a.Coche), signes = l.Any(a => a.Signe != null); var pile = new StackPanel { Margin = new Thickness(5) };
            for (int i = 0; i < l.Count; i++)
            {
                var a = l[i]; Border b;
                if (a.Trait) b = new Border { Height = 1, Margin = new Thickness(11, 5, 11, 5), Background = Dessin.B("#30FFFFFF") }; else if (a.Boutons != null) b = Rangee(a.Boutons);
                else
                {
                    var d = new DockPanel { LastChildFill = true };
                    if (coches) { var c = new Grid { Width = 17 }; if (a.Coche) c.Children.Add(new Sym("fait", 13, Brushes.White)); DockPanel.SetDock(c, Dock.Left); d.Children.Add(c); }
                    if (signes) { var c = new Grid { Width = 23 }; if (a.Signe != null) c.Children.Add(new Sym(a.Signe, 14.5, Brushes.White) { HorizontalAlignment = HorizontalAlignment.Left }); DockPanel.SetDock(c, Dock.Left); d.Children.Add(c); }
                    if (a.Enfants != null) { var fl = new Path { Data = Geometry.Parse("M 0,0 L 4,4 L 0,8"), Stroke = Brushes.White, StrokeThickness = 1.6, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, Opacity = .75, Margin = new Thickness(26, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }; DockPanel.SetDock(fl, Dock.Right); d.Children.Add(fl); }
                    if (a.Raccourci != null) { var r = new TextBlock { Text = a.Raccourci, Opacity = .6, Margin = new Thickness(26, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }; DockPanel.SetDock(r, Dock.Right); d.Children.Add(r); }
                    d.Children.Add(new TextBlock { Text = a.Texte, MaxWidth = 340, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, FontSize = a.Titre ? 11.5 : 13, FontWeight = a.Titre ? FontWeights.SemiBold : FontWeights.Normal, Opacity = a.Grise ? .55 : 1 });
                    b = new Border { Height = Ligne, CornerRadius = new CornerRadius(7), Padding = new Thickness(coches ? 5 : 11, 0, 11, 0), Background = Brushes.Transparent, Child = d }; int n = i;
                    if (!a.Grise) { b.MouseEnter += delegate { Choisir(n); }; b.MouseLeave += delegate { if (enfant == null || surQui != n) Choisir(-1); }; b.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; if (articles[n].Enfants != null) Deplier(n); else Valider(n); }; }
                }
                lignes.Add(b); pile.Children.Add(b);
            }
            TextOptions.SetTextFormattingMode(pile, TextFormattingMode.Display); pile.MinWidth = 180; var h = new Grid(); System.Windows.Documents.TextElement.SetFontFamily(h, Police.Texte); System.Windows.Documents.TextElement.SetFontSize(h, 13); h.Children.Add(pile); h.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double lm = Math.Ceiling(h.DesiredSize.Width), hm = Math.Ceiling(h.DesiredSize.Height), le = SystemParameters.PrimaryScreenWidth, he = SystemParameters.PrimaryScreenHeight;
            double gx = Math.Round(versHaut ? x - lm / 2 : x), gy = Math.Round(versHaut ? y - hm : y); if (pere != null && gx + lm > le - 6) gx = pere.Left + M - lm + 4; gx = Math.Max(6, Math.Min(le - lm - 6, gx)); gy = Math.Max(4, Math.Min(he - hm - 4, gy));
            Left = gx - M; Top = gy - M; Width = lm + 2 * M; Height = hm + 2 * M;
            int ex = (int)Math.Max(0, gx), ey = (int)Math.Max(0, gy); int zl = (int)Math.Min(lm, le - ex), zh = (int)Math.Min(hm, he - ey); var z = Essai ? Verre.Papier(ex, ey, zl, zh, 14) : Verre.Ecran(ex, ey, zl, zh, 14);
            var fond = Verre.Plaque(Verre.Cuire(z, gx, gy, lm, hm, 13, .46, .42)); h.Children.Insert(0, fond); h.Width = lm; h.Height = hm; h.Margin = new Thickness(M); h.HorizontalAlignment = HorizontalAlignment.Left; h.VerticalAlignment = VerticalAlignment.Top; Content = h; if (Essai) return;
            Closing += delegate { ferme = true; retard.Stop(); Replier(); if (Ouvert == this) Ouvert = null; }; Closed += delegate { if (fini != null) fini(); }; Deactivated += delegate { if (parent == null) Quitter(null); }; KeyDown += Touche; retard.Tick += delegate { retard.Stop(); if (sel >= 0 && articles[sel].Enfants != null) Deplier(sel); else if (sel >= 0) Replier(); };
            if (pere != null) { MouseEnter += delegate { pere.retard.Stop(); pere.Choisir(pere.surQui); pere.retard.Stop(); }; }
            if (pere == null) { depuis = Souris; veille.Tick += delegate { Veiller(); }; veille.Start(); Closed += delegate { veille.Stop(); }; }
            var t = new ScaleTransform(1, .97, 0, versHaut ? hm : 0); h.RenderTransform = t; t.BeginAnimation(ScaleTransform.ScaleYProperty, Ui.Anim(.97, 1, 110)); h.BeginAnimation(OpacityProperty, Ui.Anim(0, 1, 90));
        }

        // Rangee d'icones : le nom du bouton survole s'affiche en bulle.
        Border Rangee(Article.Bouton[] l)
        {
            var s = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }; foreach (var x in l) { var a = x; var b = new Border { Width = 46, Height = 32, CornerRadius = new CornerRadius(8), Background = Brushes.Transparent, Child = new Sym(a.Symbole, 23, Brushes.White), ToolTip = a.Nom }; ToolTipService.SetInitialShowDelay(b, 350); b.MouseEnter += delegate { b.Background = Ton.Accent; }; b.MouseLeave += delegate { b.Background = Brushes.Transparent; }; b.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Quitter(a.Agir); }; s.Children.Add(b); }
            return new Border { Child = s, Padding = new Thickness(4, 2, 4, 4) };
        }

        // --- sous-menu : une seconde fenetre qui ne prend jamais le clavier ---
        void Deplier(int n)
        {
            retard.Stop(); if (enfant != null && surQui == n) return; Replier(); surQui = n; var p = lignes[n].TranslatePoint(new Point(lignes[n].ActualWidth, 0), this); enfant = new MenuVerre(true); enfant.Garnir(Left + p.X + 1, Top + p.Y - 5, articles[n].Enfants().ToList(), false, null, this); enfant.Show();
        }
        void Replier() { if (enfant == null) return; var e = enfant; enfant = null; surQui = -1; e.Close(); }

        // La souris part ailleurs, ou un doigt touche a cote : le menu s'efface tout seul. Tant qu'elle reste pres de l'endroit ou il s'est ouvert, il attend.
        readonly DispatcherTimer veille = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(40) }; Point depuis; bool venue, relache; DateTime partie = DateTime.MinValue; const double Autour = 26;
        static Point Souris { get { var p = System.Windows.Forms.Cursor.Position; return new Point(p.X, p.Y); } }
        bool Dedans(Point ecran, double autour)
        {
            if (enfant != null && enfant.IsLoaded && enfant.Dedans(ecran, autour)) return true; var p = PointFromScreen(ecran); return p.X >= M - autour && p.Y >= M - autour && p.X <= Width - M + autour && p.Y <= Height - M + autour;
        }
        void Veiller()
        {
            if (ferme || !IsLoaded) return; var p = Souris; bool dans = Dedans(p, 0), appui = ((W32.GetAsyncKeyState(1) | W32.GetAsyncKeyState(2) | W32.GetAsyncKeyState(4)) & 0x8000) != 0; if (dans) venue = true; if (!appui) relache = true; else if (relache && !dans) { Quitter(null); return; }
            if (Dedans(p, Autour) || (p - depuis).Length < (venue ? 14 : 60)) { partie = DateTime.MinValue; return; } if (partie == DateTime.MinValue) partie = DateTime.Now; else if ((DateTime.Now - partie).TotalMilliseconds > 280) Quitter(null);
        }

        void Choisir(int n) { sel = n; retard.Stop(); if (n >= 0 && (enfant != null || articles[n].Enfants != null)) retard.Start(); for (int i = 0; i < lignes.Count; i++) if (!articles[i].Trait && articles[i].Boutons == null) lignes[i].Background = i == n ? Ton.Accent : Brushes.Transparent; }
        void Touche(object o, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) { Quitter(null); W32.SetForegroundWindow(avant); }
            else if (enfant != null && e.Key == Key.Left) Replier(); else if (enfant != null && (e.Key == Key.Up || e.Key == Key.Down || (e.Key == Key.Enter && enfant.sel >= 0))) enfant.Touche(o, e); else if (sel >= 0 && articles[sel].Enfants != null && (e.Key == Key.Right || e.Key == Key.Enter)) { Deplier(sel); enfant.Choisir(0); }
            else if (e.Key == Key.Enter && sel >= 0) Valider(sel);
            else if (e.Key == Key.Down || e.Key == Key.Up) { int d = e.Key == Key.Down ? 1 : articles.Count - 1, n = sel < 0 ? (d == 1 ? articles.Count - 1 : 0) : sel; for (int k = 0; k < articles.Count; k++) { n = (n + d) % articles.Count; if (!articles[n].Trait && !articles[n].Grise && articles[n].Boutons == null) break; } Choisir(n); }
            else return; e.Handled = true;
        }
        // Comme sur le Mac : la ligne choisie clignote une fois avant que l'action parte.
        void Valider(int n)
        {
            var a = articles[n].Agir; int k = 0; var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(55) };
            t.Tick += delegate { k++; if (k == 1) lignes[n].Background = Brushes.Transparent; else if (k == 2) lignes[n].Background = Ton.Accent; else { t.Stop(); var r = this; while (r.parent != null) r = r.parent; r.Quitter(a); } }; t.Start();
        }
        public void Quitter(Action apres)
        {
            if (ferme) return; ferme = true; if (Ouvert == this) Ouvert = null; if (apres != null) W32.SetForegroundWindow(avant); Close();
            if (apres != null) Application.Current.Dispatcher.BeginInvoke(new Action(delegate { try { apres(); } catch (Exception e) { Journal.Noter("menu", e); } }), DispatcherPriority.ApplicationIdle);
        }
    }
}
