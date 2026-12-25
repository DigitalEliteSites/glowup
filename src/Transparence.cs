// GlowUp, reglage « Liquid Glass » : du plus transparent au plus teinte, en direct sur la fenetre elle-meme. C# 5 / WPF.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace GlowUp
{
    // La goutte de verre qui remplace le bouton d'un curseur tant qu'on le tient : elle grossit la piste qu'elle survole.
    class Goutte : Canvas
    {
        readonly ScaleTransform z = new ScaleTransform(.5, .5); readonly TranslateTransform t = new TranslateTransform(); const double L = 42, H = 28;
        public Goutte(double epaisseur)
        {
            Width = L; Height = H; IsHitTestVisible = false; Opacity = 0; HorizontalAlignment = HorizontalAlignment.Left; VerticalAlignment = VerticalAlignment.Center; RenderTransformOrigin = new Point(.5, .5); var g = new TransformGroup(); g.Children.Add(z); g.Children.Add(t); RenderTransform = g;
            var ombre = new Border { Width = L + 4, Height = H + 4, CornerRadius = new CornerRadius(H / 2 + 2), Background = Dessin.B("#1E000000") }; SetLeft(ombre, -2); SetTop(ombre, 0); Children.Add(ombre);
            var fond = new Canvas { Width = L, Height = H, Clip = new RectangleGeometry(new Rect(0, 0, L, H), H / 2, H / 2), Background = new LinearGradientBrush(Dessin.C("#4DFFFFFF"), Dessin.C("#26FFFFFF"), 90) }; Children.Add(fond); double e = epaisseur * 2.1;
            var a = new Rectangle { Width = L / 2 + 1, Height = e, Fill = Brushes.White }; SetTop(a, (H - e) / 2); var b = new Rectangle { Width = L / 2, Height = e, Fill = Dessin.B("#4DFFFFFF") }; SetLeft(b, L / 2); SetTop(b, (H - e) / 2); fond.Children.Add(a); fond.Children.Add(b);
            fond.Children.Add(new Rectangle { Width = L, Height = H, Fill = new RadialGradientBrush(new GradientStopCollection { new GradientStop(Dessin.C("#00FFFFFF"), .62), new GradientStop(Dessin.C("#66FFFFFF"), 1) }) });
            Children.Add(new Border { Width = L, Height = H, CornerRadius = new CornerRadius(H / 2), BorderThickness = new Thickness(1.2), BorderBrush = new LinearGradientBrush(new GradientStopCollection { new GradientStop(Dessin.C("#F2FFFFFF"), 0), new GradientStop(Dessin.C("#40FFFFFF"), .5), new GradientStop(Dessin.C("#CCFFFFFF"), 1) }, new Point(.2, 0), new Point(.8, 1)) });
        }
        public void Suivre(double centre) { Margin = new Thickness(centre - L / 2, 0, 0, 0); }
        public void Tenir(bool oui)
        {
            BeginAnimation(OpacityProperty, Ui.Anim(Opacity, oui ? 1 : 0, oui ? 90 : 220)); var a = new DoubleAnimation(oui ? 1 : .5, TimeSpan.FromMilliseconds(oui ? 300 : 220)) { EasingFunction = oui ? (IEasingFunction)new BackEase { Amplitude = .6, EasingMode = EasingMode.EaseOut } : new CubicEase { EasingMode = EasingMode.EaseOut } }; z.BeginAnimation(ScaleTransform.ScaleXProperty, a); z.BeginAnimation(ScaleTransform.ScaleYProperty, a);
        }
        // Lachee, elle s'etire dans le sens du geste puis reprend sa forme.
        public void Etirer(double v) { z.BeginAnimation(ScaleTransform.ScaleXProperty, null); z.BeginAnimation(ScaleTransform.ScaleYProperty, null); double e = Math.Min(.22, Math.Abs(v)); z.ScaleX = 1 + e; z.ScaleY = 1 - e * .55; }
    }

    class ReglageVerre : Window
    {
        static ReglageVerre ouvert; public static void Montrer() { if (ouvert == null) { ouvert = new ReglageVerre(null); ouvert.Closed += delegate { ouvert = null; }; } Ui.Devant(ouvert); }
        const int M = Verre.Marge + 4; const double L = 352, H = 236; readonly Grid corps = new Grid { Width = L, Height = H, Margin = new Thickness(M), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top }; readonly Glissiere curseur = new Glissiere(L - 52, true); readonly TextBlock[] noms = new TextBlock[3]; readonly DispatcherTimer apres = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(170) }; Image fond; byte[] brut; double x, y; readonly bool essai;
        static TextBlock T(string t, double taille, FontWeight p, double o) { return new TextBlock { Text = t, FontSize = taille, FontWeight = p, Opacity = o, TextWrapping = TextWrapping.Wrap }; }
        ReglageVerre(Zone exemple)
        {
            essai = exemple != null; Ui.Preparer(this, true); Topmost = false; Title = "GlowUp - Liquid Glass"; Width = L + 2 * M; Height = H + 2 * M; x = Math.Round((SystemParameters.PrimaryScreenWidth - L) / 2); y = Math.Round((SystemParameters.PrimaryScreenHeight - H) / 2 - 30); Left = x - M; Top = y - M; TextElement.SetFontFamily(corps, Police.Texte); TextElement.SetForeground(corps, Brushes.White); TextOptions.SetTextFormattingMode(corps, TextFormattingMode.Display);
            var z = exemple ?? Verre.Ecran((int)x - M, (int)y - M, (int)L + 2 * M, (int)H + 2 * M, 0); brut = (byte[])z.Px.Clone(); corps.Children.Add(new Grid()); Vitrer();
            var feu = new Canvas { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top }; for (int i = 0; i < 3; i++) { var e = new Ellipse { Width = 12, Height = 12, Fill = Dessin.B(i == 0 ? "#FF5F57" : "#6EFFFFFF") }; Canvas.SetLeft(e, 16 + 20 * i); Canvas.SetTop(e, 16); feu.Children.Add(e); if (i == 0) { e.Cursor = Cursors.Hand; e.MouseLeftButtonUp += delegate { Close(); }; } }
            var p = new StackPanel { Margin = new Thickness(26, 12, 26, 0) }; var titre = T("Liquid Glass", 13.5, FontWeights.SemiBold, 1); titre.HorizontalAlignment = HorizontalAlignment.Center; p.Children.Add(titre); var aide = T(Tr._("Déplace-moi : le verre plie ce qu’il y a derrière."), 11.5, FontWeights.Normal, .78); aide.TextAlignment = TextAlignment.Center; aide.Margin = new Thickness(0, 12, 0, 18); p.Children.Add(aide);
            curseur.HorizontalAlignment = HorizontalAlignment.Left; curseur.Valeur = Verre.Opacite; curseur.Change = delegate(double v) { double c = v < .05 ? 0 : v > .95 ? 1 : Math.Abs(v - .5) < .045 ? .5 : v; if (c != v) curseur.Valeur = c; Regler(c); }; p.Children.Add(curseur);
            var reperes = new Canvas { Height = 6 }; for (int i = 0; i < 3; i++) { var e = new Ellipse { Width = 4, Height = 4, Fill = Brushes.White, Opacity = .55 }; Canvas.SetLeft(e, 10 + i * (L - 52 - 24) / 2); reperes.Children.Add(e); } p.Children.Add(reperes);
            var n = new Grid { Margin = new Thickness(0, 5, 0, 16) }; string[] mots = { Tr._("Transparent"), Tr._("Moyen"), Tr._("Teinté") }; for (int i = 0; i < 3; i++) { int k = i; var m = noms[i] = T(mots[i], 11.5, FontWeights.Medium, .7); m.HorizontalAlignment = new[] { HorizontalAlignment.Left, HorizontalAlignment.Center, HorizontalAlignment.Right }[i]; m.Cursor = Cursors.Hand; m.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Aller(k / 2.0); }; n.Children.Add(m); } p.Children.Add(n);
            p.Children.Add(new Rectangle { Height = 1, Fill = Dessin.B("#2EFFFFFF"), Margin = new Thickness(0, 0, 0, 14) }); var rangee = new Grid { Background = Brushes.Transparent, Cursor = Cursors.Hand }; var texte = new StackPanel { Margin = new Thickness(0, 0, 56, 0) }; texte.Children.Add(T(Tr._("Verre vivant"), 13, FontWeights.Medium, 1)); texte.Children.Add(T(Tr._("Il suit ce qui bouge derrière : une vidéo, une page qui défile."), 11, FontWeights.Normal, .72)); var levier = new Levier(() => Reglages.Lire("verrevif")); rangee.Children.Add(texte); rangee.Children.Add(levier);
            rangee.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; }; rangee.MouseLeftButtonUp += delegate { Reglages.Ecrire("verrevif", !Reglages.Lire("verrevif")); levier.Relire(); Vitrer(); }; p.Children.Add(rangee); corps.Children.Add(p); corps.Children.Add(feu); Content = corps; Marquer();
            apres.Tick += delegate { apres.Stop(); Garder(); }; KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Escape) Close(); }; Closing += delegate { if (apres.IsEnabled) { apres.Stop(); Garder(); } };
            corps.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { if (e.OriginalSource is Ellipse) return; try { DragMove(); } catch (InvalidOperationException) { } };
        }
        void Marquer() { double v = Verre.Opacite; for (int i = 0; i < 3; i++) noms[i].Opacity = Math.Abs(v - i / 2.0) < .05 ? 1 : .62; }
        void Aller(double v) { curseur.Glisser(v, Regler); }
        // Cette fenetre change tout de suite ; le Dock et les widgets, tailles une fois pour toutes, un court instant apres.
        void Regler(double v) { Verre.Opacite = v; Marquer(); if (Direct.Possible) Direct.Reteinter(); apres.Stop(); apres.Start(); }
        void Garder() { if (essai) return; Reglages.Ecrire("verre", ((int)Math.Round(Verre.Opacite * 100)).ToString()); if (!Direct.Possible) Vitrer(); if (LeDock.Moi != null) LeDock.Moi.Rafraichir(); Widgets.Retailler(); }
        void Vitrer() { var z = new Zone { X = (int)x - M, Y = (int)y - M, L = (int)L + 2 * M, H = (int)H + 2 * M, Px = (byte[])brut.Clone(), Vive = !essai }; Verre.Flouter(z, 14); fond = Verre.Plaque(Verre.Cuire(z, x, y, L, H, 26, .22, .45)); corps.Children.RemoveAt(0); corps.Children.Insert(0, fond); }
        public static System.Windows.Media.Imaging.BitmapSource Apercu()
        {
            double x = Math.Round((SystemParameters.PrimaryScreenWidth - L) / 2) - M, y = Math.Round((SystemParameters.PrimaryScreenHeight - H) / 2 - 30) - M; var z = Verre.Papier((int)x, (int)y, (int)L + 2 * M, (int)H + 2 * M, 0); var r = new ReglageVerre(z); r.Content = null; r.curseur.Tenue(); var g = Spotlight.Fenetre(); r.corps.HorizontalAlignment = HorizontalAlignment.Left; r.corps.VerticalAlignment = VerticalAlignment.Top; r.corps.Margin = new Thickness(x + M, y + M, 0, 0); g.Children.Add(r.corps); return new System.Windows.Media.Imaging.CroppedBitmap(Dessin.Rendu(g, 1366, 768), new Int32Rect((int)x - 40, (int)y - 40, (int)L + 2 * M + 80, (int)H + 2 * M + 80));
        }
    }
}
