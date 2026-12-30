// GlowUp, « Modifier les widgets » : la feuille du bas d'ecran d'ou l'on ajoute, colore et range les widgets. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace GlowUp
{
    class GalerieWidgets : Vitre
    {
        const double L = 912, H = 372, Gauche = 206; const int M = Verre.Marge; static GalerieWidgets ouverte; static string dernier = "meteo"; const double Lv = L - Gauche - 1;
        readonly Grid tout = new Grid(); readonly TranslateTransform glisse = new TranslateTransform(); readonly StackPanel liste = new StackPanel { Margin = new Thickness(10, 0, 0, 0), Width = Gauche - 14 }; readonly StackPanel vues = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top }; readonly TranslateTransform file = new TranslateTransform(); readonly Ressort defile = new Ressort(); double trop; readonly Points points = new Points(false) { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 46) }; readonly StackPanel styles = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(Gauche + 14, 0, 0, 14), Height = 30 };
        readonly TextBlock nom = new TextBlock { FontSize = 17, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(Gauche + 18, 15, 0, 0) }; readonly TextBlock aide = new TextBlock { FontSize = 12, Opacity = .62, VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 19, 22, 0) }; readonly Border rendre; readonly List<Module> essais = new List<Module>(); readonly DispatcherTimer veille = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        bool ferme, range; Cadre porte; Point depart; FrameworkElement pris; string prisTaille, prisType; int calme;

        public static void Basculer() { if (ouverte != null) { ouverte.Finir(true); return; } ouverte = new GalerieWidgets(false); ouverte.Venir(); }
        public static bool Ouverte { get { return ouverte != null; } }

        GalerieWidgets(bool essai)
        {
            Ui.Preparer(this, true); Title = "GlowUp - widgets"; FontFamily = Police.Texte; double le = SystemParameters.PrimaryScreenWidth, he = SystemParameters.PrimaryScreenHeight, gx = Math.Round((le - L) / 2), gy = he - H - 12; Left = gx - M; Top = gy - M; Width = L + 2 * M; Height = H + 2 * M; tout.Width = L; tout.Height = H; tout.Margin = new Thickness(M); tout.HorizontalAlignment = HorizontalAlignment.Left; tout.VerticalAlignment = VerticalAlignment.Top; tout.RenderTransform = glisse;
            TextElement.SetFontFamily(tout, Police.Texte); TextElement.SetForeground(tout, Brushes.White); TextElement.SetFontSize(tout, 13); TextOptions.SetTextFormattingMode(tout, TextFormattingMode.Display); tout.Children.Add(Verre.Plaque(Verre.Cuire(Verre.Papier((int)gx, (int)gy, (int)L, (int)H, 26), gx, gy, L, H, 26, .6, .5)));
            tout.Children.Add(new Border { Width = 1, Background = Dessin.B("#24FFFFFF"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(Gauche, 14, 0, 14) }); var t = new TextBlock { Text = Tr._("Widgets"), FontSize = 13, FontWeight = FontWeights.SemiBold, Opacity = .6, Margin = new Thickness(20, 14, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top }; tout.Children.Add(t);
            liste.HorizontalAlignment = HorizontalAlignment.Left; liste.VerticalAlignment = VerticalAlignment.Top; liste.Margin = new Thickness(10, 38, 0, 0); tout.Children.Add(liste); tout.Children.Add(nom); nom.HorizontalAlignment = HorizontalAlignment.Left; aide.Text = Tr._("Clique pour l’ajouter, ou fais-le glisser sur le bureau"); tout.Children.Add(aide); vues.RenderTransform = file; var vitre = new Canvas { Margin = new Thickness(Gauche + 1, 40, 0, 0), Width = Lv, Height = H - 98, ClipToBounds = true, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Background = Brushes.Transparent }; vitre.Children.Add(vues); tout.Children.Add(vitre); tout.Children.Add(points); tout.Children.Add(styles);
            defile.Bouge = delegate { file.X = -defile.X; points.Pos = trop > 0 ? defile.X / trop * (points.N - 1) : 0; }; vitre.MouseWheel += delegate(object o, MouseWheelEventArgs e) { Defiler(-e.Delta * (Math.Abs(e.Delta) >= 120 ? 1.6 : 1.1)); }; SourceInitialized += delegate { HwndSource.FromHwnd(new WindowInteropHelper(this).Handle).AddHook(delegate(IntPtr k, int m, IntPtr w, IntPtr l, ref bool fait) { if (m == 0x20E) { fait = true; Defiler((short)((w.ToInt64() >> 16) & 0xFFFF) * 1.1); } return IntPtr.Zero; }); };
            var fini = Pilule(Tr._("Terminé"), true); fini.HorizontalAlignment = HorizontalAlignment.Right; fini.VerticalAlignment = VerticalAlignment.Bottom; fini.Margin = new Thickness(0, 0, 18, 14); fini.MouseLeftButtonUp += delegate { Finir(true); }; tout.Children.Add(fini); rendre = Pilule(Tr._("Remettre le widget retiré"), false); rendre.HorizontalAlignment = HorizontalAlignment.Right; rendre.VerticalAlignment = VerticalAlignment.Top; rendre.Margin = new Thickness(0, 12, 18, 0); rendre.Visibility = Visibility.Collapsed; rendre.MouseLeftButtonUp += delegate { Widgets.Rendre(); Voir(); }; tout.Children.Add(rendre);
            Content = tout; Categories(); Styles(); if (!essai) Montrer();
            KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Escape) Finir(true); else if (e.Key == Key.Z && Keyboard.Modifiers == ModifierKeys.Control) { Widgets.Rendre(); Voir(); } else if (e.Key == Key.Down || e.Key == Key.Up) { var fa = Catalogue.Familles; int i = Array.FindIndex(fa, m => m.Type == dernier), n = fa.Length; dernier = fa[(i + (e.Key == Key.Down ? 1 : n - 1)) % n].Type; Categories(); Montrer(); } else if (e.Key == Key.Right || e.Key == Key.Left) Defiler(e.Key == Key.Right ? 260 : -260); };
            MouseMove += Porter; MouseLeftButtonUp += delegate { Poser(); }; LostMouseCapture += delegate { Poser(); }; Closing += delegate { ferme = true; veille.Stop(); defile.Arreter(); foreach (var m in essais) m.Ferme = true; if (ouverte == this) ouverte = null; Widgets.Edition = false; };
            // Cliquer sur le fond d'ecran ou revenir dans une appli termine l'edition, comme sur le Mac.
            veille.Tick += delegate { uint p; W32.GetWindowThreadProcessId(W32.GetForegroundWindow(), out p); if (p == Moi || p == 0) { calme = 0; return; } if (++calme > 2) Finir(false); };
        }
        static readonly uint Moi = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;

        // --- arrivee et depart ---
        async void Venir()
        {
            if (!Reglages.Lire("widgets")) { Reglages.Ecrire("widgets", true); Widgets.Appliquer(); } range = Expose.Visibles(); if (range) { W32.ToucheWin(0x44); await System.Threading.Tasks.Task.Delay(420); }
            LeDock.Verifier(); glisse.Y = H + 40; Ui.Devant(this); Aller(0, 340); Widgets.Edition = true; veille.Start();
        }
        void Finir(bool revenir)
        {
            if (ferme) return; veille.Stop(); Widgets.Edition = false; if (ouverte == this) ouverte = null; Aller(H + 40, 230); var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(240) }; t.Tick += delegate { t.Stop(); Close(); LeDock.Verifier(); if (revenir && range && !Expose.Visibles()) W32.ToucheWin(0x44); }; t.Start();
        }
        void Aller(double y, int ms) { glisse.BeginAnimation(TranslateTransform.YProperty, Ui.Anim(glisse.Y, y, ms)); }
        void Voir() { rendre.Visibility = Widgets.Retire != null ? Visibility.Visible : Visibility.Collapsed; aide.Visibility = Widgets.Retire != null ? Visibility.Collapsed : Visibility.Visible; }
        public static void Prevenir() { if (ouverte != null) ouverte.Voir(); }

        // --- colonne de gauche ---
        void Categories()
        {
            liste.Children.Clear(); foreach (var m in Catalogue.Familles)
            {
                var x = m; bool ici = m.Type == dernier; var d = new DockPanel(); var i = new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(5), Background = Dessin.B(m.Couleur), Child = new Sym(m.Signe, 12, Brushes.White), Margin = new Thickness(7, 0, 8, 0) }; DockPanel.SetDock(i, Dock.Left); d.Children.Add(i); d.Children.Add(new TextBlock { Text = Catalogue.NomFamille(m), VerticalAlignment = VerticalAlignment.Center, FontSize = 12.5 });
                var b = new Border { Height = 24.5, CornerRadius = new CornerRadius(8), Child = d, Background = ici ? Dessin.B("#0A6CFF") : Brushes.Transparent }; b.MouseEnter += delegate { if (!ici) b.Background = Dessin.B("#22FFFFFF"); }; b.MouseLeave += delegate { if (!ici) b.Background = Brushes.Transparent; }; b.MouseLeftButtonUp += delegate { dernier = x.Type; Categories(); Montrer(); }; liste.Children.Add(b);
            }
        }

        // --- apercus vivants, dans chaque taille ---
        void Montrer()
        {
            foreach (var m in essais) m.Ferme = true; essais.Clear(); vues.Children.Clear(); var famille = Catalogue.Tous.Where(m => m.Groupe == dernier).ToList(); nom.Text = Catalogue.NomFamille(famille[0]); double k = famille.Any(m => m.Tailles.Contains("grand")) ? .75 : .98; bool seul = famille.Count == 1;
            foreach (var modele in famille) foreach (var ta in modele.Tailles)
            {
                var o = modele; string taille = ta; var f = new Fiche { Type = o.Type, Taille = ta }; var m = o.Creer(); m.F = f; m.Essai = true; var g = new Grid { Width = f.L, Height = f.H, Background = Brushes.Transparent, Cursor = Cursors.Hand }; Image fond = null; m.Refait = delegate { if (fond != null) g.Children.Remove(fond); fond = Verre.Plaque(m.T.Carte(f.L, f.H, true)); g.Children.Insert(0, fond); }; m.Vue.IsHitTestVisible = false; m.Refaire(); g.Children.Add(m.Vue); essais.Add(m); m.Battre(true);
                var zoom = new ScaleTransform(1, 1); g.RenderTransform = zoom; g.RenderTransformOrigin = new Point(.5, .5); g.MouseEnter += delegate { Zoomer(zoom, 1.04); }; g.MouseLeave += delegate { Zoomer(zoom, 1); }; g.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; pris = g; prisTaille = taille; prisType = o.Type; depart = e.GetPosition(this); Zoomer(zoom, .97); CaptureMouse(); };
                var p = new StackPanel { Margin = new Thickness(11, 0, 11, 0), VerticalAlignment = VerticalAlignment.Bottom }; p.Children.Add(new Viewbox { Width = f.L * k, Height = f.H * k, Child = g, Stretch = Stretch.Uniform, ClipToBounds = false }); p.Children.Add(new TextBlock { Text = seul ? Catalogue.Taille(ta) : o.Nom, FontSize = seul ? 12 : 11.5, Opacity = .7, TextAlignment = TextAlignment.Center, Margin = new Thickness(-9, 7, -9, 0), Width = seul ? double.NaN : f.L * k + 18, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = o.Nom + " · " + Catalogue.Taille(ta) }); vues.Children.Add(p);
            }
            // Trop de modeles pour la largeur : la rangee defile, avec ses points.
            vues.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); double lv = vues.DesiredSize.Width, hv = vues.DesiredSize.Height; bool deborde = lv > Lv; trop = deborde ? lv + 20 - Lv : 0; Canvas.SetLeft(vues, deborde ? 10 : (Lv - lv) / 2); Canvas.SetTop(vues, Math.Max(4, (H - 98 - (deborde ? 12 : 0) - hv) / 2)); points.N = deborde ? (int)Math.Ceiling(lv / Lv) : 1; points.Margin = new Thickness(Gauche + (Lv - points.Width) / 2, 0, 0, 46); points.BeginAnimation(OpacityProperty, null); points.Opacity = deborde ? 1 : 0; defile.Poser(0);
        }
        void Defiler(double d) { if (trop <= 0) return; defile.Vers(Math.Max(0, Math.Min(trop, defile.But + d)), Math.Abs(d) > 120 ? 12 : 30); }
        static void Zoomer(ScaleTransform z, double v) { var a = Ui.Anim(z.ScaleX, v, 170); z.BeginAnimation(ScaleTransform.ScaleXProperty, a); z.BeginAnimation(ScaleTransform.ScaleYProperty, a); }

        // --- clic : le widget trouve sa place ; glisser : il suit la souris, la feuille s'efface ---
        void Porter(object o, MouseEventArgs e)
        {
            if (pris == null) return; var p = e.GetPosition(this); if (porte == null) { if ((p - depart).Length < 7) return; porte = Widgets.Ajouter(prisType, prisTaille, Coin(p)); Aller(H + 40, 200); } var c = Coin(p); porte.Aller(c.X, c.Y);
        }
        Point Coin(Point p) { var f = new Fiche { Taille = prisTaille }; return new Point(Left + p.X - f.L / 2, Top + p.Y - f.H / 2); }
        void Poser()
        {
            if (pris == null) return; var g = pris; pris = null; if (IsMouseCaptured) ReleaseMouseCapture(); Zoomer((ScaleTransform)g.RenderTransform, 1); if (porte != null) { porte.Lacher(); porte = null; Aller(0, 300); return; }
            var c = Widgets.Ajouter(prisType, prisTaille, null); if (c.F.Y + c.F.H < Top + M) return; Aller(H + 40, 220); var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1300) }; t.Tick += delegate { t.Stop(); if (!ferme && ouverte == this && porte == null) Aller(0, 300); }; t.Start(); // il s'est pose sous la feuille : on le laisse voir
        }

        // --- couleurs ---
        void Styles()
        {
            styles.Children.Clear(); string c = Theme.Commun, g = Theme.Genres(c); Action<string> mettre = delegate(string s) { Reglages.Ecrire("wstyle", s); if (s.StartsWith("teinte")) Reglages.Ecrire("wteinte", s); Styles(); Widgets.Repeindre(); foreach (var m in essais) m.Refaire(); };
            Action<string, string, Brush, string> choix = delegate(string t, string genre, Brush pastille, string valeur)
            {
                bool ici = g == genre; var p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(7, 0, 12, 0) }; p.Children.Add(new Ellipse { Width = 16, Height = 16, Fill = pastille, Stroke = Dessin.B("#80FFFFFF"), StrokeThickness = 1, Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center }); p.Children.Add(new TextBlock { Text = t, FontSize = 12.5, FontWeight = ici ? FontWeights.SemiBold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center });
                var b = new Border { Height = 28, CornerRadius = new CornerRadius(14), Child = p, Margin = new Thickness(0, 0, 4, 0), Background = Dessin.B(ici ? "#3CFFFFFF" : "#00FFFFFF") }; b.MouseEnter += delegate { if (!ici) b.Background = Dessin.B("#1EFFFFFF"); }; b.MouseLeave += delegate { if (!ici) b.Background = Brushes.Transparent; }; b.MouseLeftButtonUp += delegate { mettre(valeur); }; styles.Children.Add(b);
            };
            string te = Reglages.Texte("wteinte", "teinte:#0A84FF"); choix(Tr._("En couleurs"), "couleur", new LinearGradientBrush(new GradientStopCollection { new GradientStop(Dessin.C("#FF375F"), 0), new GradientStop(Dessin.C("#FF9F0A"), .35), new GradientStop(Dessin.C("#30D158"), .65), new GradientStop(Dessin.C("#0A84FF"), 1) }, 45), "couleur");
            choix(Tr._("Sombre"), "sombre", Dessin.B("#1C1C1E"), "sombre"); choix(Tr._("Transparent"), "clair", Dessin.B("#30FFFFFF"), "clair"); choix(Tr._("Teinté"), "teinte", Dessin.B(te.Substring(7)), te); if (g != "teinte") return;
            for (int i = 0; i < Theme.Teintes.GetLength(0); i++) { string h = Theme.Teintes[i, 0]; bool ici = c == "teinte:" + h; var b = new Border { Width = 24, Height = 24, CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2), BorderBrush = ici ? Brushes.White : Brushes.Transparent, Background = Brushes.Transparent, Child = new Ellipse { Fill = Dessin.B(h), Margin = new Thickness(2) }, ToolTip = Theme.Teintes[i, 1], VerticalAlignment = VerticalAlignment.Center }; b.MouseLeftButtonUp += delegate { mettre("teinte:" + h); }; styles.Children.Add(b); }
        }

        public static Border Pilule(string t, bool bleu)
        {
            string a = bleu ? Ton.Code : "#26FFFFFF", b = bleu ? Ton.Code == "#0A7AFF" ? "#2B82FF" : a : "#42FFFFFF"; var p = new Border { Height = 28, CornerRadius = new CornerRadius(14), Background = Dessin.B(a), Padding = new Thickness(15, 0, 15, 0), Child = new TextBlock { Text = t, FontSize = 12.5, FontWeight = bleu ? FontWeights.SemiBold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center } }; p.MouseEnter += delegate { p.Background = Dessin.B(b); }; p.MouseLeave += delegate { p.Background = Dessin.B(a); }; return p;
        }
        public static BitmapSource Apercu(string type)
        {
            dernier = type; WMeteo.Direct = true; var g = new GalerieWidgets(true); g.Montrer(); g.Content = null; g.tout.Margin = new Thickness(g.Left + M, g.Top + M, 0, 0); var f = Spotlight.Fenetre(); TextElement.SetFontFamily(f, Police.Texte); Widgets.Dessiner(f); f.Children.Add(g.tout); return Dessin.Rendu(f, 1366, 768);
        }
    }
}
