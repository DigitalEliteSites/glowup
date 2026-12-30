// GlowUp, widgets du bureau : le cadre (fenetre posee sur le fond), les styles, la liste gardee dans reglages.txt. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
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
    // Un widget tel qu'il est garde dans reglages.txt : type;taille;x;y;style;option
    class Fiche
    {
        public string Type, Taille, Style = "", Option = ""; public double X, Y;
        public double L { get { return Taille == "petit" ? 155 : 322; } }
        public double H { get { return Taille == "grand" ? 322 : 155; } }
        static string N(double v) { return v.ToString("0.#", CultureInfo.InvariantCulture); }
        public string Ligne { get { return string.Join(";", new[] { Type, Taille, N(X), N(Y), Style, Uri.EscapeDataString(Option) }); } }
        public static Fiche Lire(string s)
        {
            var p = s.Split(';'); double x, y; if (p.Length != 6 || !Catalogue.Existe(p[0]) || !double.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out x) || !double.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out y)) return null;
            return new Fiche { Type = p[0], Taille = Catalogue.De(p[0]).Tailles.Contains(p[1]) ? p[1] : Catalogue.De(p[0]).Tailles[0], X = x, Y = y, Style = p[4], Option = Uri.UnescapeDataString(p[5]) };
        }
    }

    class Modele { public string Type, Nom, Signe, Couleur, Groupe; public string[] Tailles; public Func<Module> Creer; }

    static class Catalogue
    {
        static readonly string[] P = { "petit" }, PM = { "petit", "moyen" }, PMG = { "petit", "moyen", "grand" }, PG = { "petit", "grand" }, Mo = { "moyen" };
        static Modele M(string t, string n, string s, string c, string[] l, Func<Module> f) { return M(t, n, s, c, l, f, t); }
        // « groupe » : les widgets d'une meme famille se presentent ensemble dans la galerie, sous le nom du premier.
        static Modele M(string t, string n, string s, string c, string[] l, Func<Module> f, string groupe) { return new Modele { Type = t, Nom = n, Signe = s, Couleur = c, Tailles = l, Creer = f, Groupe = groupe }; }
        public static readonly Modele[] Tous = {
            M("meteo", Tr._("Météo"), "eclaircie", "#3A8DDE", PMG, () => new WMeteo()),
            M("calendrier", Tr._("Calendrier"), "calendrier", "#FF453A", PM, () => new WCalendrier()),
            M("jour", Tr._("Date du jour"), "calendrier", "#8E8E93", P, () => new WJour(), "calendrier"),
            M("cadran", Tr._("Grand cadran"), "horloge", "#FF9F0A", PG, () => new WCadran()), M("epure", Tr._("Cadran épuré"), "horloge", "#FF9F0A", PG, () => new WEpure(), "cadran"), M("chiffres", Tr._("Heure en chiffres"), "horloge", "#FF9F0A", PM, () => new WChiffres(), "cadran"), M("volets", Tr._("Horloge à volets"), "horloge", "#FF9F0A", PM, () => new WVolets(), "cadran"),
            M("horloges", Tr._("Horloges du monde"), "horloge", "#FF9F0A", PM, () => new WHorloges(), "cadran"), M("fuseaux", Tr._("Fuseaux horaires"), "horloge", "#FF9F0A", Mo, () => new WFuseaux(), "cadran"), M("lettres", Tr._("Heure en lettres"), "horloge", "#FF9F0A", PM, () => new WLettres(), "cadran"),
            M("musique", Tr._("Musique"), "note", "#FF375F", PM, () => new WMusique("musique")),
            M("photo", Tr._("Photos"), "photo", "#30B0C7", PMG, () => new WPhoto()),
            M("rappels", Tr._("Liste à cocher"), "liste", "#0A84FF", PMG, () => new WRappels()),
            M("note", Tr._("Note"), "texte", "#E0A800", PMG, () => new WNote()),
            M("compte", Tr._("Compte à rebours"), "sablier", "#E8436A", PM, () => new WCompte()),
            M("systeme", Tr._("Mon PC"), "puce", "#5E5CE6", PM, () => new WSysteme()),
            M("batterie", Tr._("Batterie"), "portable", "#30D158", P, () => new WMusique("batterie")),
            M("raccourcis", Tr._("Raccourcis"), "grille", "#BF5AF2", PM, () => new WRaccourcis()),
            M("pile", Tr._("Pile intelligente"), "pile", "#64748B", PM, () => new WMusique("pile")) };
        public static bool Existe(string t) { return Tous.Any(m => m.Type == t); }
        public static Modele De(string t) { return Tous.First(m => m.Type == t); }
        public static Modele[] Familles { get { return Tous.Where(m => m.Groupe == m.Type).ToArray(); } }
        public static string NomFamille(Modele m) { return m.Type == "cadran" ? Tr._("Horloge") : m.Nom; }
        public static string Taille(string t) { return t == "petit" ? Tr._("Petit") : t == "moyen" ? Tr._("Moyen") : Tr._("Grand"); }
    }

    // Les quatre styles du Mac : par defaut (en couleurs), sombre, transparent, teinte.
    class Theme
    {
        public string Genre; public Brush Fond, Encre, Accent, Sur, Trait; public Color Teinte; public bool Clair; // Clair : encre foncee sur fond clair
        public bool Verre { get { return Genre == "clair"; } }
        public static readonly string[,] Teintes = { { "#0A84FF", Tr._("Bleu") }, { "#BF5AF2", Tr._("Violet") }, { "#FF375F", Tr._("Rose") }, { "#FF453A", Tr._("Rouge") }, { "#FF9F0A", Tr._("Orange") }, { "#FFD60A", Tr._("Jaune") }, { "#30D158", Tr._("Vert") }, { "#A1A1A6", Tr._("Graphite") } };
        public static string Commun { get { return Reglages.Texte("wstyle", "couleur"); } }
        public static string Genres(string s) { return s.StartsWith("teinte") ? "teinte" : s; }

        public static Color Meler(Color a, Color b, double k) { return Color.FromRgb((byte)(a.R + (b.R - a.R) * k), (byte)(a.G + (b.G - a.G) * k), (byte)(a.B + (b.B - a.B) * k)); }
        public static Brush Uni(Color c, double alpha) { var b = new SolidColorBrush(Color.FromArgb((byte)(255 * alpha), c.R, c.G, c.B)); b.Freeze(); return b; }
        public static Brush Pente(Color a, Color b) { var g = new LinearGradientBrush(a, b, 65); g.Freeze(); return g; }

        // palette : haut, bas, encre, accent du widget en couleurs ; null = blanc ou anthracite selon l'apparence de Windows
        public static Theme Pour(string style, string[] palette, string accent)
        {
            if (style.Length == 0) style = Commun; var t = new Theme { Genre = Genres(style) }; var blanc = Colors.White; var ac = Dessin.C(accent);
            if (t.Genre == "clair") { t.Fond = Uni(blanc, .16); t.Encre = t.Accent = Brushes.White; t.Sur = Dessin.B("#1B2A8C"); t.Trait = Uni(blanc, .2); t.Teinte = blanc; }
            else if (t.Genre == "teinte")
            {
                var c = Dessin.C(style.Length > 7 ? style.Substring(7) : "#0A84FF"); t.Teinte = c; t.Fond = Pente(Meler(Dessin.C("#1E1E22"), c, .20), Meler(Dessin.C("#101013"), c, .10)); t.Encre = Uni(Meler(c, blanc, .42), 1); t.Accent = Uni(Meler(c, blanc, .1), 1); t.Sur = Dessin.B("#101013"); t.Trait = Uni(c, .26);
            }
            else if (t.Genre == "sombre" || (palette == null && Materiel.Sombre)) { t.Fond = Pente(Dessin.C("#34343A"), Dessin.C("#1A1A1D")); t.Encre = Brushes.White; t.Accent = Uni(ac, 1); t.Sur = Brushes.White; t.Trait = Uni(blanc, .17); t.Teinte = ac; }
            else if (palette == null) { t.Fond = Pente(Colors.White, Dessin.C("#F1F2F6")); t.Encre = Dessin.B("#1C1C1E"); t.Accent = Uni(ac, 1); t.Sur = Brushes.White; t.Trait = Uni(Colors.Black, .12); t.Teinte = ac; t.Clair = true; }
            else { t.Fond = Pente(Dessin.C(palette[0]), Dessin.C(palette[1])); var e = Dessin.C(palette[2]); t.Encre = Uni(e, 1); t.Accent = Uni(Dessin.C(palette[3]), 1); t.Sur = Dessin.B(palette[0]); t.Trait = Uni(e, .22); t.Teinte = ac; t.Clair = e.R + e.G + e.B < 380; }
            return t;
        }

        // Le fond arrondi, son filet et son ombre, cuits en une image qui deborde de Verre.Marge.
        public BitmapSource Carte(double l, double h, bool ombre)
        {
            var g = new Grid { Margin = new Thickness(GlowUp.Verre.Marge), Width = l, Height = h }; var r = new CornerRadius(Cadre.Rayon);
            g.Children.Add(new Border { CornerRadius = r, Background = Fond, Effect = ombre && !Verre ? new DropShadowEffect { BlurRadius = 17, ShadowDepth = 4, Direction = 270, Opacity = .42 } : null });
            g.Children.Add(new Border { CornerRadius = r, BorderThickness = new Thickness(1), BorderBrush = Clair ? Uni(Colors.White, .7) : Uni(Colors.White, Verre ? .3 : .13) });
            var b = Dessin.Rendu(g, (int)l + 2 * GlowUp.Verre.Marge, (int)h + 2 * GlowUp.Verre.Marge); b.Freeze(); return b;
        }
    }

    // Le contenu d'un widget. Le meme sert sur le bureau et dans la galerie.
    abstract class Module
    {
        public Fiche F; public Theme T; public readonly Grid Vue = new Grid(); protected Canvas C; public bool Essai, Ferme; public Action Refait = delegate { }, Garde = delegate { };
        public double L { get { return F.L; } } public double H { get { return F.H; } } protected bool Petit { get { return F.Taille == "petit"; } } protected bool Grand { get { return F.Taille == "grand"; } }
        protected virtual string[] Palette() { return null; } protected virtual string Accent { get { return "#0A84FF"; } }
        protected abstract void Dessiner();
        public virtual void Battre(bool minute) { }
        public virtual Action Clic { get { return null; } }
        // Defilement : un module a plusieurs pages (« Tourner » en change), ou bien il defile lui-meme (« Rouler » rend vrai).
        public virtual int Pages { get { return 1; } } public virtual double Position { get { return 0; } } public virtual bool Defile { get { return Pages > 1; } }
        public virtual bool Rouler(int delta) { return false; } public virtual void Tourner(int sens) { } public virtual void Quitte() { }
        public Action<double> Avance = delegate { }; public Action<int, Action> Glisse = delegate(int s, Action a) { a(); }; protected static int Tour(int i, int n) { return n < 1 ? 0 : (i % n + n) % n; }
        public virtual IEnumerable<Article> Options() { yield break; }
        public void Refaire() { T = Theme.Pour(F.Style, Palette(), Accent); Repasser(); Refait(); }
        // Redessine le contenu sans refaire le fond.
        protected void Repasser()
        {
            if (T == null) return; Vue.Children.Clear(); Vue.Width = L; Vue.Height = H; C = new Canvas(); Vue.Children.Add(C);
            TextElement.SetFontFamily(Vue, Police.Texte); TextElement.SetForeground(Vue, T.Encre); TextOptions.SetTextFormattingMode(Vue, TextFormattingMode.Ideal); Dessiner();
        }
        protected void Changer(string option) { F.Option = option; Garde(); Refaire(); Battre(true); }

        protected static TextBlock Mot(string t, double s, FontWeight p, double op) { return new TextBlock { Text = t, FontSize = s, FontWeight = p, Opacity = op, TextTrimming = TextTrimming.CharacterEllipsis }; }
        protected TextBlock Mot(string t, double s, FontWeight p, double op, double large, TextAlignment a) { var m = Mot(t, s, p, op); m.Width = large; m.TextAlignment = a; return m; }
        protected E Poser<E>(E e, double x, double y) where E : UIElement { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); C.Children.Add(e); return e; }
        protected static Color Hex(string c) { return Dessin.C(c); }
        // Couleur propre a un element : gardee en couleurs et en sombre, fondue dans les autres styles.
        protected Brush Propre(string c) { return T.Verre ? Brushes.White : T.Genre == "teinte" ? T.Accent : Dessin.B(c); }

        // Element cliquable a l'interieur du widget : un halo suit la souris, le clic ne deplace pas le widget.
        protected Border Touche(UIElement contenu, double l, double h, double rayon, Action a)
        {
            var b = new Border { Width = l, Height = h, CornerRadius = new CornerRadius(rayon), Background = Brushes.Transparent, Child = contenu, RenderTransformOrigin = new Point(.5, .5) }; if (Essai) { b.IsHitTestVisible = false; return b; } var t = new ScaleTransform(1, 1); b.RenderTransform = t;
            Action<double, int> zoom = (v, ms) => { t.BeginAnimation(ScaleTransform.ScaleXProperty, Ui.Anim(t.ScaleX, v, ms)); t.BeginAnimation(ScaleTransform.ScaleYProperty, Ui.Anim(t.ScaleY, v, ms)); };
            b.MouseEnter += delegate { b.Background = T.Trait; }; b.MouseLeave += delegate { b.Background = Brushes.Transparent; zoom(1, 140); };
            b.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; zoom(.86, 80); }; b.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; zoom(1, 180); try { a(); } catch (Exception x) { Journal.Noter("widget", x); } }; return b;
        }
        protected void Anneau(double x, double y, double d, double e, double part, Brush b)
        {
            Poser(new Ellipse { Width = d, Height = d, Stroke = T.Trait, StrokeThickness = e }, x, y); if (part <= 0) return; double a = Math.Min(.9999, part) * 2 * Math.PI, r = (d - e) / 2, cx = x + d / 2, cy = y + d / 2;
            var f = new PathFigure { StartPoint = new Point(cx, cy - r) }; f.Segments.Add(new ArcSegment(new Point(cx + r * Math.Sin(a), cy - r * Math.Cos(a)), new Size(r, r), 0, a > Math.PI, SweepDirection.Clockwise, true));
            C.Children.Add(new Path { Data = new PathGeometry(new[] { f }), Stroke = b, StrokeThickness = e, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
        }
        protected void Jauge(double x, double y, double l, double h, double part, Brush b)
        {
            Poser(new Border { Width = l, Height = h, CornerRadius = new CornerRadius(h / 2), Background = T.Trait }, x, y); Poser(new Border { Width = Math.Max(h, l * Math.Max(0, Math.Min(1, part))), Height = h, CornerRadius = new CornerRadius(h / 2), Background = b }, x, y);
        }
        // Une image prend la teinte du widget quand il est teinte.
        protected Brush Image(ImageSource i)
        {
            var s = i as BitmapSource; if (T.Genre != "teinte" || s == null) return new ImageBrush(i) { Stretch = Stretch.UniformToFill };
            var g = new FormatConvertedBitmap(s, PixelFormats.Gray8, null, 0); int w = g.PixelWidth, h = g.PixelHeight; var px = new byte[w * h]; g.CopyPixels(px, w, 0); var q = new byte[w * h * 4]; var c = T.Teinte;
            for (int k = 0; k < px.Length; k++) { double v = px[k] / 255.0; q[k * 4] = (byte)(c.B * v * .8 + 255 * v * v * .2); q[k * 4 + 1] = (byte)(c.G * v * .8 + 255 * v * v * .2); q[k * 4 + 2] = (byte)(c.R * v * .8 + 255 * v * v * .2); }
            var r = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, q, w * 4); r.Freeze(); return new ImageBrush(r) { Stretch = Stretch.UniformToFill };
        }
    }

    // La fenetre qui porte un widget, posee sur le fond d'ecran, sous toutes les autres.
    class Cadre : Vitre
    {
        public const double Rayon = 25; const int M = 26; public readonly Module Mod; public Fiche F { get { return Mod.F; } }
        readonly Grid racine = new Grid { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(M), RenderTransformOrigin = new Point(.5, .5) }; readonly ScaleTransform zoom = new ScaleTransform(1, 1); readonly RotateTransform danse = new RotateTransform();
        readonly RadialGradientBrush lueur = new RadialGradientBrush { MappingMode = BrushMappingMode.Absolute, RadiusX = 130, RadiusY = 130 }; readonly Border reflet; readonly Border moins; readonly Grid fond = new Grid(); readonly Points points = new Points(true) { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 5, 0) }; Image plaque; Point prise; bool appui, deplace;

        public Cadre(Module m)
        {
            Mod = m; Ui.Preparer(this, true); Topmost = false; ShowActivated = false; Title = "GlowUp - " + F.Type; FontFamily = Police.Texte; var g = new TransformGroup(); g.Children.Add(zoom); g.Children.Add(danse); racine.RenderTransform = g; Content = racine;
            reflet = new Border { CornerRadius = new CornerRadius(Rayon), Background = lueur, Opacity = 0, IsHitTestVisible = false };
            moins = new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(11), Background = Dessin.B("#F2E5E5EA"), Child = new Sym("moins", 15, Dessin.B("#1C1C1E")), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(-7, -7, 0, 0), Visibility = Visibility.Collapsed, ToolTip = Tr._("Retirer ce widget") };
            moins.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; }; moins.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Widgets.Retirer(this); };
            racine.Background = Brushes.Transparent; fond.Children.Add(Mod.Vue); racine.Children.Add(fond); racine.Children.Add(reflet); racine.Children.Add(points); racine.Children.Add(moins); Mod.Garde = Widgets.Sauver; Mod.Refait = Habiller; Mod.Glisse = Glisser; Mod.Avance = delegate(double p) { points.N = Mod.Pages; points.BeginAnimation(Points.PosProperty, null); points.Pos = p; }; Dimensionner(); Mod.Refaire();
            SourceInitialized += delegate { var k = new WindowInteropHelper(this).Handle; W32.SetWindowLong(k, -20, W32.GetWindowLong(k, -20) | 0x08000080); W32.SetWindowLongPtr(k, -8, W32.FindWindow("Progman", null)); HwndSource.FromHwnd(k).AddHook(Bas); W32.SetWindowPos(k, new IntPtr(1), 0, 0, 0, 0, 0x13); };
            MouseEnter += delegate { if (Gonfle) Grandir(1.045, 280, true); if (Reglages.Lire("wreflet")) reflet.BeginAnimation(OpacityProperty, Ui.Anim(reflet.Opacity, 1, 180)); if (tour == null) Mod.Avance(Mod.Position); points.Montrer(!Widgets.Edition); }; MouseLeave += delegate { if (!appui) Grandir(1, 220, false); reflet.BeginAnimation(OpacityProperty, Ui.Anim(reflet.Opacity, 0, 260)); points.Montrer(false); Mod.Quitte(); };
            MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { appui = true; deplace = false; prise = e.GetPosition(this); Grandir(.975, 90, false); CaptureMouse(); }; MouseMove += Bouger; LostMouseCapture += delegate { if (appui) Lacher(); };
            MouseLeftButtonUp += delegate { if (!appui) return; bool clic = !deplace; Lacher(); ReleaseMouseCapture(); if (clic && !Widgets.Edition && Mod.Clic != null) try { Mod.Clic(); } catch (Exception x) { Journal.Noter("widget", x); } };
            MouseRightButtonUp += delegate(object o, MouseButtonEventArgs e) { var q = e.GetPosition(this); MenuVerre.Ouvrir(Left + q.X, Top + q.Y, Menu(), false, null); }; MouseWheel += delegate(object o, MouseWheelEventArgs e) { Rouler(e.Delta); }; Closing += delegate { Mod.Ferme = true; };
        }
        // Un ecran plus petit qu'hier ne fait pas perdre un widget : il revient au bord.
        public void Rentrer() { double x = Math.Max(0, Math.Min(SystemParameters.PrimaryScreenWidth - F.L, F.X)), y = Math.Max(32, Math.Min(SystemParameters.PrimaryScreenHeight - F.H, F.Y)); if (x != F.X || y != F.Y) { F.X = x; F.Y = y; Left = x - M; Top = y - M; } Recuire(); }
        void Dimensionner() { Title = "GlowUp - " + F.Type; Width = F.L + 2 * M; Height = F.H + 2 * M; Left = F.X - M; Top = F.Y - M; racine.Width = F.L; racine.Height = F.H; }
        void Grandir(double v, int ms, bool ressort)
        {
            var a = new DoubleAnimation(v, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ressort ? (IEasingFunction)new BackEase { Amplitude = .7, EasingMode = EasingMode.EaseOut } : new CubicEase { EasingMode = EasingMode.EaseOut } }; zoom.BeginAnimation(ScaleTransform.ScaleXProperty, a); zoom.BeginAnimation(ScaleTransform.ScaleYProperty, a);
        }

        // Fond du widget : verre taille dans le fond d'ecran, ou carte de couleur.
        public void Habiller()
        {
            if (plaque != null) fond.Children.Remove(plaque); double x = F.X, y = F.Y, l = F.L, h = F.H; var c = Mod.T.Clair ? Colors.Black : Colors.White; lueur.GradientStops.Clear(); lueur.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(Mod.T.Clair ? 26 : 88), c.R, c.G, c.B), 0)); lueur.GradientStops.Add(new GradientStop(Color.FromArgb(0, c.R, c.G, c.B), 1));
            plaque = Verre.Plaque(Mod.T.Verre ? Verre.Cuire(Verre.Papier((int)x - 24, (int)y - 24, (int)l + 48, (int)h + 48, 9), x, y, l, h, Rayon, .12, .26) : Mod.T.Carte(l, h, true)); fond.Children.Insert(0, plaque);
        }
        public void Recuire() { if (Mod.T.Verre) Habiller(); }

        // --- defilement ---
        Canvas tour; int cumul; bool passe; DateTime roule = DateTime.MinValue;
        // Un cran de molette, ou un geste sur le pave tactile, tourne une page ; il faut relever les doigts pour la suivante.
        void Rouler(int delta)
        {
            if (Widgets.Edition || appui || Mod.Rouler(delta) || !Mod.Defile) return; var m = DateTime.Now; if ((m - roule).TotalMilliseconds > 200) { cumul = 0; passe = false; } roule = m; bool cran = Math.Abs(delta) >= 120; if (passe && !cran) return; cumul += delta; if (Math.Abs(cumul) < 50) return; int s = cumul > 0 ? -1 : 1; cumul = 0; passe = !cran; Glisser(s, delegate { Mod.Tourner(s); });
        }
        BitmapSource Cliche() { fond.UpdateLayout(); var r = new RenderTargetBitmap((int)F.L, (int)F.H, 96, 96, PixelFormats.Pbgra32); r.Render(fond); r.Freeze(); return r; }
        // L'ancienne page sort, la nouvelle entre : deux cliches qui glissent dans la carte, puis on rend la main au vrai contenu.
        void Glisser(int sens, Action changer)
        {
            if (tour != null) Finir(tour); double h = F.H, avant = points.Pos; Image a = new Image { Source = Cliche() }; changer(); Image b = new Image { Source = Cliche() }; var g = new TranslateTransform(); var moi = tour = new Canvas { Width = F.L, Height = h, Clip = new RectangleGeometry(new Rect(0, 0, F.L, h), Rayon, Rayon), IsHitTestVisible = false }; var c = new Canvas { RenderTransform = g }; Canvas.SetTop(b, sens * (h + 8)); c.Children.Add(a); c.Children.Add(b); tour.Children.Add(c); racine.Children.Insert(1, tour); Mod.Vue.Opacity = 0;
            var f = new QuinticEase { EasingMode = EasingMode.EaseOut }; var d = TimeSpan.FromMilliseconds(460); var n = new DoubleAnimation(0, -sens * (h + 8), d) { EasingFunction = f }; n.Completed += delegate { Finir(moi); }; g.BeginAnimation(TranslateTransform.YProperty, n); points.N = Mod.Pages; if (Mod.Pages > 1) points.BeginAnimation(Points.PosProperty, new DoubleAnimation(avant, avant + sens, d) { EasingFunction = f });
        }
        void Finir(Canvas c) { if (c != tour) return; racine.Children.Remove(tour); tour = null; Mod.Vue.Opacity = 1; Mod.Avance(Mod.Position); }
        public void Retailler(string t) { F.Taille = t; Rentrer(); Dimensionner(); Mod.Refaire(); Mod.Battre(true); }

        // Edition : le widget fremit et montre son bouton « retirer », comme sur l'iPhone.
        public void Editer(bool oui)
        {
            Mod.Vue.IsHitTestVisible = !oui; if (oui) points.Montrer(false); moins.Visibility = oui ? Visibility.Visible : Visibility.Collapsed; if (!oui) { danse.BeginAnimation(RotateTransform.AngleProperty, null); return; } double v = F.L > 200 ? .35 : .7;
            var a = new DoubleAnimation(-v, v, TimeSpan.FromMilliseconds(135)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, BeginTime = TimeSpan.FromMilliseconds(Math.Abs(F.X * 7 + F.Y * 3) % 130) }; Timeline.SetDesiredFrameRate(a, 24); danse.BeginAnimation(RotateTransform.AngleProperty, a);
        }

        IntPtr Bas(IntPtr k, int m, IntPtr w, IntPtr lp, ref bool fait)
        {
            if (m == 0x46) { var p = (W32.WINDOWPOS)Marshal.PtrToStructure(lp, typeof(W32.WINDOWPOS)); if ((p.flags & 4) == 0) { p.hwndInsertAfter = new IntPtr(1); Marshal.StructureToPtr(p, lp, false); } } else if (m == 0x21) { fait = true; return new IntPtr(3); } else if (m == 0x20E) { fait = true; Rouler(-(short)((w.ToInt64() >> 16) & 0xFFFF)); } return IntPtr.Zero;
        }

        // --- deplacement ---
        void Bouger(object o, MouseEventArgs e)
        {
            var p = e.GetPosition(this); lueur.Center = lueur.GradientOrigin = new Point(p.X - M, p.Y - M); if (!appui) return; if (!deplace && (p - prise).Length < 6) return; if (!deplace) { deplace = true; Grandir(1.05, 160, false); }
            Aller(Left + p.X - prise.X + M, Top + p.Y - prise.Y + M);
        }
        // S'aligne sur ses voisins quand il en est tout pres, sinon sur un quadrillage de 8 points.
        public void Aller(double x, double y)
        {
            x = Math.Max(0, Math.Min(SystemParameters.PrimaryScreenWidth - F.L, Widgets.Aimant(this, x, true))); y = Math.Max(32, Math.Min(SystemParameters.PrimaryScreenHeight - F.H, Widgets.Aimant(this, y, false))); F.X = x; F.Y = y; Left = x - M; Top = y - M;
        }
        // Rejoint la place que « Ranger les widgets » vient de lui donner.
        public void Voler()
        {
            double x = F.X - M, y = F.Y - M; if (Math.Abs(Left - x) < .5 && Math.Abs(Top - y) < .5) return; var e = new QuinticEase { EasingMode = EasingMode.EaseInOut }; var d = TimeSpan.FromMilliseconds(520); var a = new DoubleAnimation(Left, x, d) { EasingFunction = e }; var b = new DoubleAnimation(Top, y, d) { EasingFunction = e };
            b.Completed += delegate { BeginAnimation(LeftProperty, null); BeginAnimation(TopProperty, null); Left = x; Top = y; Recuire(); }; BeginAnimation(LeftProperty, a); BeginAnimation(TopProperty, b);
        }
        // « wgrossir » et « wreflet » (Reglages, Widgets) : se soulever sous la souris, et la lumiere blanche qui la suit.
        static bool Gonfle { get { return Reglages.Lire("wgrossir"); } }
        public void Lacher() { appui = false; Grandir(IsMouseOver && Gonfle ? 1.045 : 1, 200, false); if (!deplace && !Widgets.Edition) return; deplace = false; Recuire(); Widgets.Sauver(); }
        public void Apparaitre() { zoom.BeginAnimation(ScaleTransform.ScaleXProperty, null); racine.BeginAnimation(OpacityProperty, Ui.Anim(0, 1, 200)); zoom.ScaleX = zoom.ScaleY = .7; Grandir(1, 380, true); }
        public void Disparaitre(Action fin) { var a = Ui.Anim(1, 0, 170); a.Completed += delegate { fin(); }; Grandir(.6, 170, false); racine.BeginAnimation(OpacityProperty, a); }

        // --- clic droit ---
        IEnumerable<Article> Menu()
        {
            yield return Article.Entete(Catalogue.De(F.Type).Nom); bool propre = false; foreach (var a in Mod.Options()) { propre = true; yield return a; } if (propre) yield return Article.Sep;
            var t = Catalogue.De(F.Type).Tailles; if (t.Length > 1) { foreach (var x in t) { string v = x; yield return Article.Choix(Catalogue.Taille(v), F.Taille == v, delegate { Retailler(v); Widgets.Sauver(); }); } yield return Article.Sep; }
            yield return Article.Sous(Tr._("Couleur"), Couleurs); yield return Article.Sep; yield return Article.De(Tr._("Retirer ce widget"), delegate { Widgets.Retirer(this); }); yield return Article.De(Tr._("Modifier les widgets…"), GalerieWidgets.Basculer); foreach (var a in Widgets.MenuRanger()) yield return a;
        }
        IEnumerable<Article> Couleurs()
        {
            Func<string, string, Article> c = (nom, v) => Article.Choix(nom, F.Style == v, delegate { F.Style = v; Widgets.Sauver(); Mod.Refaire(); }); yield return c(Tr._("Comme les autres"), ""); yield return Article.Sep;
            yield return c(Tr._("En couleurs"), "couleur"); yield return c(Tr._("Sombre"), "sombre"); yield return c(Tr._("Transparent"), "clair"); yield return Article.Sep; for (int i = 0; i < Theme.Teintes.GetLength(0); i++) yield return c(Theme.Teintes[i, 1], "teinte:" + Theme.Teintes[i, 0]);
        }
    }

    static class Widgets
    {
        static readonly List<Cadre> tous = new List<Cadre>(); static List<Fiche> fiches; static DispatcherTimer t; static bool edition, sombre; const double Ecart = 12, Bord = 20, Large = 322; // deux petits et l'ecart font exactement un moyen

        // --- la liste, dans reglages.txt ---
        static List<Fiche> Fiches
        {
            get
            {
                if (fiches != null) return fiches; var s = Reglages.Texte("fiches", null); fiches = s != null ? s.Split('|').Select(Fiche.Lire).Where(f => f != null).ToList() : Anciennes(); return fiches;
            }
        }
        static Fiche F(string type, string taille, double x, double y) { return new Fiche { Type = type, Taille = taille, X = x, Y = y }; }
        // Les icones du bureau sont a gauche dans Windows : quand elles sont affichees, les widgets se rangent a droite pour ne rien couvrir.
        static List<Fiche> Origine() { var l = Depart(); if (MenuBureau.Icones) foreach (var f in l) f.X = SystemParameters.PrimaryScreenWidth - f.X - f.L; return l; }
        static List<Fiche> Depart() { return new List<Fiche> { F("calendrier", "petit", Bord, 48), F("horloges", "moyen", Bord + 155 + Ecart, 48), F("meteo", "moyen", Bord, 48 + 155 + Ecart), F("pile", "petit", Bord + Large + Ecart, 48 + 155 + Ecart) }; }
        // Reprend les places choisies avec les premieres versions de GlowUp.
        static List<Fiche> Anciennes()
        {
            var l = Origine(); foreach (var f in l) { var p = Reglages.Texte("w-" + f.Type, "").Split(','); double x, y; if (p.Length == 2 && double.TryParse(p[0], out x) && double.TryParse(p[1], out y)) { f.X = x; f.Y = y; } } return l.Where(f => Reglages.Lire("w-" + f.Type + "-oui")).ToList();
        }
        public static void Sauver() { Reglages.Ecrire("fiches", string.Join("|", Fiches.Select(f => f.Ligne))); }

        // --- sur le bureau ---
        static Cadre Ouvrir(Fiche f) { var m = Catalogue.De(f.Type).Creer(); m.F = f; var c = new Cadre(m); tous.Add(c); c.Rentrer(); c.Show(); m.Battre(true); return c; }
        public static void Appliquer()
        {
            if (!Reglages.Lire("widgets")) { Fermer(); return; } if (tous.Count > 0 && tous.All(c => W32.IsWindow(new WindowInteropHelper(c).Handle))) { foreach (var c in tous) c.Rentrer(); return; }
            Fermer(); sombre = Materiel.Sombre; foreach (var f in Fiches.ToList()) try { Ouvrir(f); } catch (Exception e) { Journal.Noter("widget " + f.Type, e); }
            int min = DateTime.Now.Minute; t = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(3) };
            t.Tick += delegate { bool m = DateTime.Now.Minute != min; min = DateTime.Now.Minute; if (Materiel.Sombre != sombre) { sombre = !sombre; Repeindre(); } foreach (var c in tous.ToList()) try { c.Mod.Battre(m); } catch (Exception e) { Journal.Noter("widget " + c.F.Type, e); } }; t.Start();
        }
        public static void Fermer() { if (t != null) { t.Stop(); t = null; } foreach (var c in tous) c.Close(); tous.Clear(); }
        public static void Retailler() { foreach (var c in tous) c.Recuire(); }
        public static void Repeindre() { foreach (var c in tous) c.Mod.Refaire(); }
        public static Fiche Retire; // le dernier widget retire, tant que GlowUp tourne

        public static Cadre Ajouter(string type, string taille, Point? ou)
        {
            if (!Reglages.Lire("widgets")) { Reglages.Ecrire("widgets", true); Appliquer(); } if (t == null) Appliquer(); var f = F(type, taille, 0, 0); var p = ou ?? Libre(f.L, f.H); f.X = p.X; f.Y = p.Y; Fiches.Add(f); if (ou == null) Sauver(); var c = Ouvrir(f); if (edition) c.Editer(true); c.Apparaitre(); return c;
        }
        public static void Retirer(Cadre c) { tous.Remove(c); Fiches.Remove(c.F); Retire = c.F; Sauver(); c.Disparaitre(c.Close); GalerieWidgets.Prevenir(); }
        public static void Rendre() { if (Retire == null) return; var f = Retire; Retire = null; Fiches.Add(f); Sauver(); var c = Ouvrir(f); c.Editer(edition); c.Apparaitre(); }
        public static bool Edition { get { return edition; } set { edition = value; foreach (var c in tous) c.Editer(value); } }

        // Premiere place libre, de gauche a droite (de droite a gauche si les icones du bureau sont affichees) puis de haut en bas, au-dessus du Dock.
        static Point Libre(double l, double h)
        {
            double le = SystemParameters.PrimaryScreenWidth, he = SystemParameters.PrimaryScreenHeight - 92; bool droite = MenuBureau.Icones; foreach (double pas in new[] { 155 + Ecart, 8.0 }) for (double y = 48; y + h <= he; y += pas) for (double d = Bord; d + l <= le - 10; d += pas) { double x = droite ? le - d - l : d; var r = new Rect(x - 7, y - 7, l + 14, h + 14); if (!Fiches.Any(f => r.IntersectsWith(new Rect(f.X, f.Y, f.L, f.H)))) return new Point(x, y); }
            return new Point((le - l) / 2, (he - h) / 2);
        }
        public static double Aimant(Cadre c, double v, bool x)
        {
            double mieux = x ? Math.Round(v / 8) * 8 : Math.Round((v - 28) / 8) * 8 + 28, d = 11, t = x ? c.F.L : c.F.H; foreach (var o in Fiches) { if (o == c.F) continue; double a = x ? o.X : o.Y, s = x ? o.L : o.H; foreach (double k in new[] { a, a + s + Ecart, a - Ecart - t, a + s - t }) if (Math.Abs(k - v) < d) { d = Math.Abs(k - v); mieux = k; } } return mieux;
        }

        // --- « Ranger les widgets » : des colonnes alignees le long des bords, de l'exterieur vers le milieu, qui laissent voir le fond d'ecran ---
        class Colonne { public double X, Y = 48; public Fiche Seul; }
        static void Placer(List<Fiche> l, double le, double bas, bool icones)
        {
            var g = new List<Colonne>(); var d = new List<Colonne>(); double a = Bord, b = le - Bord - Large; while (a <= b) { d.Add(new Colonne { X = b }); if (b - a >= Large + Ecart) g.Add(new Colonne { X = a }); a += Large + Ecart; b -= Large + Ecart; }
            var x0 = l.ToDictionary(f => f, f => f.X);
            foreach (var f in l.OrderBy(q => Math.Round(q.Y / 84)).ThenBy(q => q.X).ToList())
            {
                // chacun reste de son cote ; si la colonne est pleine, il passe en face, puis vers le milieu. Les icones de Windows gardent la gauche.
                var c = new List<Colonne>(); if (icones) { c.AddRange(d); c.AddRange(Enumerable.Reverse(g)); } else { bool gauche = x0[f] + f.L / 2 < le / 2; var p = gauche ? g : d; var s = gauche ? d : g; for (int i = 0; i < Math.Max(p.Count, s.Count); i++) { if (i < p.Count) c.Add(p[i]); if (i < s.Count) c.Add(s[i]); } }
                bool petit = f.L < Large; foreach (var k in c)
                {
                    double pas = 155 + Ecart; if (petit && k.Seul != null) { var v = k.Seul; bool avant = x0[f] < x0[v]; f.Y = v.Y; f.X = k.X + (avant ? 0 : pas); v.X = k.X + (avant ? pas : 0); k.Seul = null; break; }
                    if (k.Y + f.H > bas) continue; f.Y = k.Y; f.X = petit && d.Contains(k) ? k.X + pas : k.X; k.Y += f.H + Ecart; if (petit) k.Seul = f; break;
                }
            }
        }
        public static void Ranger()
        {
            var avant = string.Join("|", Fiches.Select(f => f.Ligne)); Placer(Fiches, SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight - 92, MenuBureau.Icones); if (string.Join("|", Fiches.Select(f => f.Ligne)) == avant) return;
            Reglages.Ecrire("fichesavant", avant); Sauver(); foreach (var c in tous) c.Voler();
        }
        // Echange avec la disposition d'avant : on peut aller et venir entre les deux.
        static void Revenir() { var a = Reglages.Texte("fichesavant", ""); if (a.Length == 0) return; Reglages.Ecrire("fichesavant", string.Join("|", Fiches.Select(f => f.Ligne))); Reglages.Ecrire("fiches", a); Fermer(); fiches = null; Retire = null; Appliquer(); foreach (var c in tous) c.Apparaitre(); }
        public static IEnumerable<Article> MenuRanger() { if (!Reglages.Lire("widgets") || Fiches.Count == 0) yield break; yield return Article.De(Tr._("Ranger les widgets"), Ranger); if (Reglages.Texte("fichesavant", "").Length > 0) yield return Article.De(Tr._("Reprendre l’ancienne disposition"), Revenir); }

        // Pour les apercus : un widget, ou tous ceux de reglages.txt, dessines dans une grille au lieu du bureau.
        static void Dessiner(Grid g, Fiche f)
        {
            var mod = Catalogue.De(f.Type).Creer(); mod.F = f; mod.Essai = true; mod.Refaire(); mod.Battre(true); var tout = new Grid { Width = f.L, Height = f.H, Margin = new Thickness(f.X, f.Y, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            tout.Children.Add(Verre.Plaque(mod.T.Verre ? Verre.Cuire(Verre.Papier((int)f.X - 24, (int)f.Y - 24, (int)f.L + 48, (int)f.H + 48, 9), f.X, f.Y, f.L, f.H, Cadre.Rayon, .12, .26) : mod.T.Carte(f.L, f.H, true))); tout.Children.Add(mod.Vue); g.Children.Add(tout);
        }
        public static void Dessiner(Grid g) { foreach (var f in Fiches) Dessiner(g, f); }
        public static BitmapSource Apercu(string style)
        {
            WMeteo.Direct = true; Reglages.Provisoire("wstyle", style); var g = Spotlight.Fenetre(); TextElement.SetFontFamily(g, Police.Texte); double x = 20, y = 44, bas = 0; foreach (var m in Catalogue.Tous) foreach (var ta in m.Tailles)
            {
                var f = F(m.Type, ta, 0, 0); if (x + f.L > 1356) { x = 20; y += bas + 14; bas = 0; } f.X = x; f.Y = y; Dessiner(g, f); x += f.L + 14; bas = Math.Max(bas, f.H);
            }
            return Dessin.Rendu(g, 1366, (int)(y + bas + 30));
        }
    }
}
