// GlowUp, la page Apparence des Reglages : clair, sombre ou automatique, teinte du Liquid Glass, couleur d'accent, style des icones et des widgets. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace GlowUp
{
    // Clair le jour, sombre la nuit : le « Auto » du Mac. L'heure du soleil est calculee ici, a partir de la ville de la meteo ou du fuseau horaire.
    static class Aube
    {
        public static bool Auto { get { return Reglages.Lire("apparenceauto", false); } }
        public static void Choisir(int n) { Reglages.Ecrire("apparenceauto", n == 2); if (n < 2) { if (Materiel.Sombre != (n == 1)) Materiel.Sombre = n == 1; return; } Reglages.Ecrire("aube", ""); Suivre(); }
        // Le changement ne se fait qu'au passage du jour a la nuit : si tu changes a la main entre les deux, ton choix tient jusqu'au suivant.
        public static void Suivre()
        {
            if (!Auto) return; string n = Nuit(DateTime.Now) ? "nuit" : "jour"; if (n == Reglages.Texte("aube", "")) return; Reglages.Ecrire("aube", n); if (Materiel.Sombre != (n == "nuit")) Materiel.Sombre = n == "nuit";
        }
        static bool Nuit(DateTime m) { double a, b, h = m.TimeOfDay.TotalHours; Heures(m, out a, out b); return h < a || h >= b; }
        static void Heures(DateTime m, out double lever, out double coucher)
        {
            if (Reglages.Texte("aubemode", "soleil") == "fixe") { lever = 7; coucher = 20; return; } double decale = TimeZoneInfo.Local.GetUtcOffset(m).TotalHours, lat = 46, lon = TimeZoneInfo.Local.BaseUtcOffset.TotalHours * 15; if (TimeZoneInfo.Local.Id == "Romance Standard Time") { lat = 48.85; lon = 2.35; }
            var v = Reglages.Texte("ville", "").Split(';'); double x, y; if (v.Length == 3 && double.TryParse(v[1], NumberStyles.Float, CultureInfo.InvariantCulture, out x) && double.TryParse(v[2], NumberStyles.Float, CultureInfo.InvariantCulture, out y)) { lat = x; lon = y; }
            const double R = Math.PI / 180; double b = 2 * Math.PI * (m.DayOfYear - 81) / 364, d = 23.44 * R * Math.Sin(b), temps = 9.87 * Math.Sin(2 * b) - 7.53 * Math.Cos(b) - 1.5 * Math.Sin(b), midi = 12 + decale - lon / 15 - temps / 60, c = (Math.Sin(-.833 * R) - Math.Sin(lat * R) * Math.Sin(d)) / (Math.Cos(lat * R) * Math.Cos(d)), demi = c >= 1 ? 0 : c <= -1 ? 12 : Math.Acos(c) / R / 15; lever = midi - demi; coucher = midi + demi;
        }
        static string Lire(double h) { return DateTime.Today.AddHours(Math.Max(0, Math.Min(23.99, h))).ToString("HH:mm"); }
        public static string Dit { get { double a, b; Heures(DateTime.Now, out a, out b); return Tr._("Sombre de ") + Lire(b) + Tr._(" à ") + Lire(a); } }
    }

    // Le petit nuage des vignettes de style.
    class Temps : FrameworkElement
    {
        readonly Brush soleil, nuage; public Temps(double t, Brush s, Brush n) { Width = Height = t; soleil = s; nuage = n; HorizontalAlignment = HorizontalAlignment.Center; VerticalAlignment = VerticalAlignment.Center; IsHitTestVisible = false; }
        protected override void OnRender(DrawingContext d) { d.PushTransform(new ScaleTransform(Width / 24, Height / 24)); Sym.Tracer(d, "eclaircie", i => i == 2 ? nuage : soleil); d.Pop(); }
    }

    static partial class Pages
    {
        static IEnumerable<Bloc> Apparence_()
        {
            bool auto = Aube.Auto; int[] ordre = { 2, 0, 1 }; int choisi = auto ? 0 : Materiel.Sombre ? 2 : 1; // Aube compte autrement : 0 clair, 1 sombre, 2 auto
            yield return B(null, new Rang { Nom = Tr._("Apparence"), Aide = auto ? Aube.Dit : null, Haut = true, Droite = delegate { return Vignettes(new[] { Tr._("Auto"), Tr._("Clair"), Tr._("Sombre") }, n => Fenetrette(ordre[n]), choisi, 7, 9, delegate(int n) { Aube.Choisir(ordre[n]); Preferences.Rhabiller(); }); } }.Avec("theme mode nuit jour sombre clair dark"),
                !auto ? null : Choix(Tr._("Passer en sombre"), null, "aubemode", "soleil", new[] { "soleil", "fixe" }, new[] { Tr._("Au coucher du soleil"), Tr._("De 20 h à 7 h") }, delegate { Aube.Choisir(2); }),
                new Rang { Nom = "Liquid Glass", Aide = Tr._("Transparent ou teinté : le Dock, les menus, le centre de contrôle et les widgets suivent."), Haut = true, Droite = Vitrage }.Avec("teinte verre transparence transparent"),
                Oui(Tr._("Verre vivant"), Tr._("Il suit ce qui bouge derrière : une vidéo, une page qui défile."), "verrevif", true, null).Avec("liquid glass direct"));
            yield return B(Tr._("Thème"), new Rang { Nom = Tr._("Couleur"), Haut = true, Droite = Couleurs }.Avec("accent bleu violet rose rouge orange jaune vert graphite"));
            yield return B(null, Habit(), Style(true));
        }

        // Un tout petit bureau : le fond, un menu, une fenetre et ses trois pastilles. « Auto » montre les deux moities.
        static FrameworkElement Fenetrette(int n)
        {
            if (n < 2) return Demi(n == 1, 67, 0); var g = new Grid(); g.Children.Add(Demi(false, 67, 0)); var d = Demi(true, 67, 0); d.Clip = new RectangleGeometry(new Rect(33.5, 0, 34, 44)); g.Children.Add(d); return g;
        }
        static FrameworkElement Demi(bool nuit, double l, double x)
        {
            var g = new Grid(); g.Children.Add(new Rectangle { Fill = Fond == null ? Ton.Piste : (Brush)new ImageBrush(Fond) { Stretch = Stretch.UniformToFill } }); if (nuit) g.Children.Add(new Rectangle { Fill = Dessin.B("#73000014") }); g.Children.Add(new Border { Height = 5, VerticalAlignment = VerticalAlignment.Top, Background = nuit ? Dessin.B("#66000000") : Dessin.B("#73FFFFFF") });
            g.Children.Add(new Border { Width = 36, Height = 11, CornerRadius = new CornerRadius(3), Background = nuit ? Dessin.B("#F0303036") : Dessin.B("#F0F4F4F6"), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(4, 7, 0, 0), Child = new Border { CornerRadius = new CornerRadius(2), Margin = new Thickness(2.5), Background = Ton.Accent } });
            var f = new Border { CornerRadius = new CornerRadius(6, 0, 0, 0), Background = nuit ? Dessin.B("#1E1E20") : Brushes.White, Margin = new Thickness(18, 22, 0, 0) }; var s = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(7, 6, 0, 0), VerticalAlignment = VerticalAlignment.Top }; foreach (string c in new[] { "#FF5F57", "#FEBC2E", "#28C840" }) s.Children.Add(new Ellipse { Width = 6, Height = 6, Fill = Dessin.B(c), Margin = new Thickness(0, 0, 4, 0) }); f.Child = s; g.Children.Add(f); return Cadre(l, 44, 7, g);
        }

        // --- Liquid Glass : un exemple qui change pendant qu'on tire le curseur ---
        static Zone Morceau(int l, int h)
        {
            var z = new Zone { L = l, H = h, Px = new byte[l * h * 4] }; var s = Fond as BitmapSource; if (s == null) { for (int i = 0; i < z.Px.Length; i++) z.Px[i] = 120; return z; }
            double k = Math.Max((double)l / s.PixelWidth, (double)h / s.PixelHeight), w = s.PixelWidth * k, e = s.PixelHeight * k; var v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality); using (var d = v.RenderOpen()) d.DrawImage(s, new Rect((l - w) / 2, (h - e) / 2, w, e)); var r = new RenderTargetBitmap(l, h, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.CopyPixels(z.Px, l * 4, 0); return z;
        }
        static FrameworkElement Vitrage()
        {
            const int L = 268, H = 156; var s = new StackPanel { Width = L }; var g = new Grid { Width = L, Height = 178, Clip = new RectangleGeometry(new Rect(0, 0, L, 178), 10, 10), Background = Ton.Fond }; var z = Morceau(L, H); var net = BitmapSource.Create(L, H, 96, 96, PixelFormats.Bgr32, null, z.Px, L * 4); net.Freeze(); g.Children.Add(new Image { Source = net, Stretch = Stretch.None, VerticalAlignment = VerticalAlignment.Top });
            g.Children.Add(new TextBlock { Text = Tr._("Ton fond d’écran"), FontSize = 14, FontWeight = FontWeights.Bold, Foreground = Ton.Encre, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(14, 0, 0, 2) }); var vitres = new Canvas(); g.Children.Add(vitres); var brut = z.Px;
            Action cuire = delegate
            {
                vitres.Children.Clear(); double[,] f = { { 9, 9, 74 }, { 90, 9, 36 }, { 133, 9, 126 } }; const int m = Verre.Marge; var w = new Zone { L = L, H = H, Px = (byte[])brut.Clone() }; Verre.Flouter(w, 12); for (int i = 0; i < 3; i++) { var p = new Image { Source = Verre.Cuire(w, f[i, 0], f[i, 1], f[i, 2], 36, 18, .14, .3), Stretch = Stretch.None }; Canvas.SetLeft(p, f[i, 0] - m); Canvas.SetTop(p, f[i, 1] - m); vitres.Children.Add(p); }
                Action<FrameworkElement, double, double> mets = (e, x, y) => { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); vitres.Children.Add(e); }; mets(new Sym("envoyer", 17, Brushes.White), 20, 18.5); mets(new Sym("options", 17, Brushes.White), 54, 18.5); mets(new Sym("double", 17, Brushes.White), 99.5, 18.5); mets(new Sym("loupe", 15, Brushes.White), 145, 19.5); mets(new TextBlock { Text = Tr._("Rechercher"), FontSize = 12.5, Foreground = Dessin.B("#D9FFFFFF") }, 166, 18.5);
            };
            cuire(); s.Children.Add(g); var bas = new Grid { Margin = new Thickness(0, 9, 0, 0) }; var gl = new Sym("verreclair", 17, Ton.Gris) { HorizontalAlignment = HorizontalAlignment.Left }; var dr = new Sym("verreteinte", 17, Ton.Gris) { HorizontalAlignment = HorizontalAlignment.Right }; var c = new Curseur(L - 48, Verre.Opacite, new[] { 0, .5, 1 }) { HorizontalAlignment = HorizontalAlignment.Center }; bas.Children.Add(gl); bas.Children.Add(dr); bas.Children.Add(c); s.Children.Add(bas);
            // Le verre qui vit change tout de suite ; le Dock et les widgets, tailles une fois pour toutes, un court instant apres.
            var apres = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) }; apres.Tick += delegate { apres.Stop(); Reglages.Ecrire("verre", ((int)Math.Round(Verre.Opacite * 100)).ToString()); if (LeDock.Moi != null) LeDock.Moi.Rafraichir(); Widgets.Retailler(); }; c.Change = delegate(double v) { Verre.Opacite = v; cuire(); if (Direct.Possible) Direct.Reteinter(); apres.Stop(); apres.Start(); };
            var mots = new Grid { Margin = new Thickness(24, 3, 24, 0) }; mots.Children.Add(new TextBlock { Text = Tr._("Transparent"), FontSize = 11, Foreground = Ton.Gris }); mots.Children.Add(new TextBlock { Text = Tr._("Teinté"), FontSize = 11, Foreground = Ton.Gris, HorizontalAlignment = HorizontalAlignment.Right }); s.Children.Add(mots); return s;
        }

        // --- la couleur d'accent ---
        static Brush Roue()
        {
            var g = new DrawingGroup(); using (var d = g.Open()) for (int i = 0; i < 48; i++) { double a = i * Math.PI / 24 - Math.PI / 2, b = a + Math.PI / 24 + .03; var f = new PathFigure { StartPoint = new Point(50, 50), IsClosed = true }; f.Segments.Add(new LineSegment(new Point(50 + 70 * Math.Cos(a), 50 + 70 * Math.Sin(a)), false)); f.Segments.Add(new LineSegment(new Point(50 + 70 * Math.Cos(b), 50 + 70 * Math.Sin(b)), false)); d.DrawGeometry(new SolidColorBrush(Teinte(i / 48.0)), null, new PathGeometry(new[] { f })); }
            return new DrawingBrush(g) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, 100, 100) };
        }
        static Color Teinte(double h) { Func<double, byte> f = n => { double k = (n + h * 6) % 6, v = 1 - .78 * Math.Max(0, Math.Min(1, Math.Min(k, 4 - k))); return (byte)(255 * v); }; return Color.FromRgb(f(5), f(3), f(1)); }
        static FrameworkElement Pastille(Brush b, double t, bool ici, string nom, Action a)
        {
            var p = new Grid { Width = t + 12, Height = t + 12, Background = Brushes.Transparent, ToolTip = nom }; p.Children.Add(new Ellipse { Width = t, Height = t, Fill = b, Stroke = Dessin.B("#1F000000"), StrokeThickness = .7 }); if (ici) p.Children.Add(new Ellipse { Width = t + 8, Height = t + 8, Stroke = Ton.Accent, StrokeThickness = 2.5 });
            p.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; if (!ici) a(); }; return p;
        }
        static FrameworkElement Couleurs()
        {
            string c = Reglages.Texte("accent", ""); var s = new StackPanel { Margin = new Thickness(0, -3, -5, 0) }; var r = new StackPanel { Orientation = Orientation.Horizontal }; int n = Ton.Accents.GetLength(0), ici = 0; for (int i = 0; i < n; i++) { string k = Ton.Accents[i, 0]; if (k == c) ici = i; r.Children.Add(Pastille(i == 0 ? Roue() : Dessin.B(k), 21, k == c, Tr._(Ton.Accents[i, 1]), delegate { Ton.Choisir(k); })); } s.Children.Add(r);
            var mot = new TextBlock { Text = Tr._(Ton.Accents[ici, 1]), FontSize = 11, Foreground = Ton.Gris, Width = 90, TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(ici * 33 + 16.5 - 45, 1, -40, 0) }; s.Children.Add(mot); return s;
        }

        // --- les icones et les widgets ---
        static FrameworkElement Nuage(string style, Color teinte)
        {
            Brush f, so = Dessin.B("#FFD02E"), nu = Brushes.White; if (style == "sombre") f = new LinearGradientBrush(Dessin.C(Habits.Haut), Dessin.C(Habits.Bas), 90); else if (style == "clair") { f = new LinearGradientBrush(Dessin.C("#B7BBC2"), Dessin.C("#8B9099"), 90); so = nu = Dessin.B("#F2FFFFFF"); } else if (style == "teinte") { var h = Color.FromRgb((byte)(teinte.R * .24), (byte)(teinte.G * .24), (byte)(teinte.B * .24)); f = new SolidColorBrush(h); so = nu = new SolidColorBrush(teinte); }
            else if (style == "auto") { f = new LinearGradientBrush(new GradientStopCollection { new GradientStop(Dessin.C("#3E9BFF"), .5), new GradientStop(Dessin.C("#1C1C1F"), .5) }, 0); } else f = new LinearGradientBrush(Dessin.C("#4FA9FF"), Dessin.C("#1767E0"), 90);
            return new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(8), Background = f, BorderBrush = Dessin.B("#26FFFFFF"), BorderThickness = new Thickness(.7), Child = new Temps(22, so, nu) };
        }
        static FrameworkElement Teintes(string choisie, Action<string> change) { var r = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, -5, 0) }; for (int i = 0; i < Theme.Teintes.GetLength(0); i++) { string t = Theme.Teintes[i, 0]; r.Children.Add(Pastille(Dessin.B(t), 16, t == choisie, Theme.Teintes[i, 1], delegate { change(t); })); } return r; }
        static Rang Habit()
        {
            string[] v = { "auto", "clair", "sombre", "transparent", "teinte" }, n = { Tr._("Auto"), Tr._("Couleurs"), Tr._("Sombre"), Tr._("Verre"), Tr._("Teinté") }; string c = Habits.Choix; int i = Math.Max(0, Array.IndexOf(v, c)); string teinte = Reglages.Texte("iconesteinte", "#0A84FF"); Action<string> mettre = delegate(string x) { Habits.Choisir(x); Preferences.Rhabiller(); };
            return new Rang { Nom = Tr._("Style des icônes"), Haut = true, Droite = delegate { var s = new StackPanel(); s.Children.Add(Vignettes(n, k => Nuage(k == 1 ? "couleur" : k == 3 ? "clair" : v[k], Dessin.C(teinte)), i, 8, 8, k => mettre(v[k]))); if (c == "teinte") s.Children.Add(Teintes(teinte, delegate(string t) { Reglages.Ecrire("iconesteinte", t); mettre("teinte"); })); return s; } }.Avec("dock applications teinte sombre transparent");
        }
        static Rang Style(bool court)
        {
            string[] v = { "couleur", "sombre", "clair", "teinte" }, n = { Tr._("Couleurs"), Tr._("Sombre"), Tr._("Verre"), Tr._("Teinté") }; string brut = Theme.Commun, g = Theme.Genres(brut), te = Reglages.Texte("wteinte", "teinte:#0A84FF"), coul = te.Length > 7 ? te.Substring(7) : "#0A84FF"; int i = Math.Max(0, Array.IndexOf(v, g)); Action<string> mettre = delegate(string x) { Reglages.Ecrire("wstyle", x); if (x.StartsWith("teinte")) Reglages.Ecrire("wteinte", x); Widgets.Repeindre(); Preferences.Revoir(); };
            return new Rang { Nom = Tr._("Style des widgets"), Haut = true, Droite = delegate { var s = new StackPanel(); s.Children.Add(Vignettes(n, k => Nuage(v[k], Dessin.C(coul)), i, 8, 8, k => mettre(v[k] == "teinte" ? "teinte:" + coul : v[k]))); if (g == "teinte") s.Children.Add(Teintes(coul, delegate(string t) { mettre("teinte:" + t); })); return s; } }.Avec("couleur sombre verre teinte");
        }
    }
}
