// GlowUp, la fenetre Reglages, sur le modele de « Reglages Systeme » du Mac : liste a gauche, cartes a droite, recherche, retour. Le contenu des pages est dans Pages.cs. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Linq;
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
    // Les couleurs de la fenetre, claires ou sombres comme Windows, et la couleur d'accent choisie.
    static class Ton
    {
        public static bool Nuit; public static Brush Fond, Voile, Carte, Filet, Encre, Gris, Pale, Piste, Bouton, Appui, Survol, Champ, Lisiere_, Lien;
        public static readonly string[,] Accents = { { "", "Multicolore" }, { "#0A7AFF", "Bleu" }, { "#953D96", "Violet" }, { "#F74F9E", "Rose" }, { "#E0383E", "Rouge" }, { "#F7821B", "Orange" }, { "#FFC726", "Jaune" }, { "#62BA46", "Vert" }, { "#8C8C8C", "Graphite" } };
        static string code; static Brush accent; public static event Action Change;
        public static string Code { get { var c = Reglages.Texte("accent", ""); return c.Length == 7 && c[0] == '#' ? c : "#0A7AFF"; } }
        public static Brush Accent { get { string c = Code; if (c != code) { accent = Dessin.B(c); code = c; } return accent; } }
        public static void Choisir(string c) { Reglages.Ecrire("accent", c); if (Change != null) Change(); }
        static Brush D(string clair, string sombre) { return Dessin.B(Nuit ? sombre : clair); }
        public static void Lire()
        {
            Nuit = Materiel.Sombre; Fond = D("#FFFFFF", "#1E1E20"); Voile = D("#E8F8F8FA", "#D62A2A2D"); Carte = D("#F6F6F7", "#29292C"); Filet = D("#14000000", "#17FFFFFF"); Encre = D("#E0000000", "#EBFFFFFF"); Gris = D("#85000000", "#8CFFFFFF"); Pale = D("#42000000", "#47FFFFFF");
            Piste = D("#1C000000", "#2EFFFFFF"); Bouton = D("#12000000", "#24FFFFFF"); Appui = D("#24000000", "#3DFFFFFF"); Survol = D("#0B000000", "#12FFFFFF"); Champ = D("#12000000", "#1FFFFFFF"); Lisiere_ = D("#1F000000", "#2EFFFFFF"); Lien = D("#0067DB", "#4A9EFF");
        }
    }

    // Une ligne de reglage : un nom, une petite explication, et ce qui se regle a droite (ou dessous).
    class Rang
    {
        public string Nom, Aide, Mots = "", Vers, Signe, Couleur, Lien, Point; public Func<FrameworkElement> Droite, Dessous, Dessin; public Action Clic, AuLien; public ImageSource Image; public bool Haut, Discret;
        public bool Tete, Creux, Muet; public Func<bool> Coche; public Action<bool> Cocher, Passe; // Passe : la souris entre sur le rang ou en sort ; Tete : le grand rang du haut d'une page ; Coche : une case a gauche ; Creux : la place de la case, vide ; Muet : le nom ne sert qu'a la recherche
        public Rang Avec(string mots) { Mots = mots; return this; }
        public Rang Suite(string mot, Action a) { Lien = mot; AuLien = a; return this; }
        public Rang Dit() { Discret = false; return this; } // l'explication se lit d'emblee ; sinon elle vient quand la souris s'attarde
    }
    // Sous : le petit texte gris sous le titre ; Pied : les boutons sous la carte, a droite ; Nu : un dessin pose sans carte.
    class Bloc { public string Titre, Note, Sous; public List<Rang> Rangs = new List<Rang>(), Cites = new List<Rang>(); /* Cites : ce que la recherche trouve sans que la page le montre */ public Func<FrameworkElement[]> Pied; public Func<FrameworkElement> Nu, ADroite; }
    class Page { public string Cle, Nom, Signe, Couleur, Mere, Resume; public bool Grande; public int Groupe; public Func<IEnumerable<Bloc>> Blocs; public Func<FrameworkElement> Icone; public Action Vivre; public Func<string> Etat; }

    // --- les commandes, dessinees comme sur le dernier macOS ---
    class Bascule : Grid
    {
        readonly Border fond, plein, bouton; readonly TranslateTransform glisse = new TranslateTransform(); readonly ScaleTransform z = new ScaleTransform(1, 1); bool etat; public Action<bool> Change;
        public bool Etat { get { return etat; } }
        public Bascule(bool v)
        {
            etat = v; Width = 36; Height = 22; Background = Brushes.Transparent; HorizontalAlignment = HorizontalAlignment.Right; VerticalAlignment = VerticalAlignment.Center;
            fond = new Border { Height = 16, CornerRadius = new CornerRadius(8), Background = Ton.Piste }; plein = new Border { Height = 16, CornerRadius = new CornerRadius(8), Background = Ton.Accent, Opacity = v ? 1 : 0 };
            bouton = new Border { Width = 22, Height = 14, CornerRadius = new CornerRadius(7), Background = Brushes.White, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(1, 0, 0, 0), RenderTransformOrigin = new Point(.5, .5) };
            var g = new TransformGroup(); g.Children.Add(z); g.Children.Add(glisse); bouton.RenderTransform = g; glisse.X = v ? 12 : 0; Children.Add(fond); Children.Add(plein); Children.Add(bouton);
            MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; CaptureMouse(); Gonfler(1.12, 110); }; MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; if (!IsMouseCaptured) return; ReleaseMouseCapture(); if (IsMouseOver) { Mettre(!etat); if (Change != null) Change(etat); } else Gonfler(1, 160); };
        }
        void Gonfler(double v, int ms) { z.BeginAnimation(ScaleTransform.ScaleXProperty, Ui.Anim(z.ScaleX, v, ms)); z.BeginAnimation(ScaleTransform.ScaleYProperty, Ui.Anim(z.ScaleY, v, ms)); }
        static DoubleAnimationUsingKeyFrames Bosse(double milieu) { var a = new DoubleAnimationUsingKeyFrames(); var e = new CubicEase { EasingMode = EasingMode.EaseOut }; a.KeyFrames.Add(new EasingDoubleKeyFrame(milieu, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(120)), e)); a.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(380)), e)); return a; }
        // Le bouton devient une goutte de verre le temps de changer de cote.
        public void Mettre(bool v)
        {
            if (v == etat) { Gonfler(1, 160); return; } etat = v; glisse.BeginAnimation(TranslateTransform.XProperty, Ui.Anim(glisse.X, v ? 12 : 0, 240)); plein.BeginAnimation(OpacityProperty, Ui.Anim(plein.Opacity, v ? 1 : 0, 220)); z.BeginAnimation(ScaleTransform.ScaleXProperty, Bosse(1.42)); z.BeginAnimation(ScaleTransform.ScaleYProperty, Bosse(1.3)); bouton.BeginAnimation(OpacityProperty, Bosse(.72));
        }
    }

    class Curseur : Grid
    {
        readonly Border piste, plein, bouton; readonly ScaleTransform z = new ScaleTransform(1, 1); double v; readonly double l; public Action<double> Change; public double[] Crans; const double B = 20;
        public Curseur(double large, double valeur, double[] crans)
        {
            l = large; Crans = crans; Width = l; Height = 24; Background = Brushes.Transparent; VerticalAlignment = VerticalAlignment.Center;
            piste = new Border { Height = 5, CornerRadius = new CornerRadius(2.5), Background = Ton.Piste, VerticalAlignment = VerticalAlignment.Center }; plein = new Border { Height = 5, CornerRadius = new CornerRadius(2.5), Background = Ton.Accent, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
            bouton = new Border { Width = B, Height = 16, CornerRadius = new CornerRadius(8), Background = Brushes.White, BorderBrush = Dessin.B("#1A000000"), BorderThickness = new Thickness(.5), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, RenderTransform = z, RenderTransformOrigin = new Point(.5, .5), Effect = new DropShadowEffect { BlurRadius = 5, ShadowDepth = 1, Direction = 270, Opacity = .28 } };
            Children.Add(piste); Children.Add(plein); if (crans != null) { var c = new Canvas { IsHitTestVisible = false }; foreach (double k in crans) { var e = new Ellipse { Width = 3, Height = 3, Fill = Ton.Pale }; Canvas.SetLeft(e, B / 2 + k * (l - B) - 1.5); Canvas.SetTop(e, 20); c.Children.Add(e); } Children.Add(c); } Children.Add(bouton); Valeur = valeur;
            MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { CaptureMouse(); Tenir(true); Suivre(e); e.Handled = true; }; MouseMove += delegate(object o, MouseEventArgs e) { if (IsMouseCaptured) Suivre(e); }; MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { if (!IsMouseCaptured) return; ReleaseMouseCapture(); e.Handled = true; }; LostMouseCapture += delegate { Tenir(false); };
        }
        void Tenir(bool oui) { bouton.BeginAnimation(OpacityProperty, Ui.Anim(bouton.Opacity, oui ? .82 : 1, 140)); foreach (var p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) z.BeginAnimation(p, Ui.Anim(z.ScaleX, oui ? 1.38 : 1, oui ? 160 : 240)); }
        void Suivre(MouseEventArgs e) { double x = Math.Max(0, Math.Min(1, (e.GetPosition(this).X - B / 2) / (l - B))); if (Crans != null) foreach (double k in Crans) if (Math.Abs(k - x) < .03) x = k; if (x == v) return; Valeur = x; if (Change != null) Change(x); }
        public double Valeur { get { return v; } set { v = Math.Max(0, Math.Min(1, value)); plein.Width = B / 2 + v * (l - B); bouton.Margin = new Thickness(v * (l - B), 0, 0, 0); } }
        public bool Tenu { get { return IsMouseCaptured; } }
    }

    // La case a cocher : bleue et cochee, ou grise et vide.
    class Case : Grid
    {
        readonly Border vide, pleine; bool etat; public Action<bool> Change;
        public Case(bool v)
        {
            etat = v; Width = Height = 16; Background = Brushes.Transparent; VerticalAlignment = VerticalAlignment.Center; vide = new Border { CornerRadius = new CornerRadius(4.5), Background = Ton.Piste }; Children.Add(vide);
            pleine = new Border { CornerRadius = new CornerRadius(4.5), Background = Ton.Accent, Opacity = v ? 1 : 0, Child = new System.Windows.Shapes.Path { Data = Geometry.Parse("M 4.2,8.3 L 6.9,11.2 L 11.8,4.9"), Stroke = Brushes.White, StrokeThickness = 1.9, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round } }; Children.Add(pleine);
            MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Opacity = .75; }; MouseLeave += delegate { Opacity = 1; }; MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Opacity = 1; Basculer(); };
        }
        public void Basculer() { etat = !etat; pleine.BeginAnimation(OpacityProperty, Ui.Anim(pleine.Opacity, etat ? 1 : 0, 110)); if (Change != null) Change(etat); }
    }

    // Les onglets : celui qui est choisi est plein, de la couleur d'accent.
    class Onglets : Grid
    {
        public Onglets(string[] noms, int choisi, double large, Action<int> change)
        {
            Height = 24; HorizontalAlignment = HorizontalAlignment.Center; VerticalAlignment = VerticalAlignment.Center; Children.Add(new Border { CornerRadius = new CornerRadius(6), Background = Ton.Bouton }); var s = new StackPanel { Orientation = Orientation.Horizontal }; Children.Add(s);
            for (int i = 0; i < noms.Length; i++) { int n = i; bool la = i == choisi; var m = new TextBlock { Text = noms[i], FontSize = 12.5, Foreground = la ? Brushes.White : Ton.Encre, FontWeight = FontWeights.Medium, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; TextElement.SetFontFamily(m, Police.Texte); m.Measure(new Size(400, 40)); var b = new Border { Width = large > 0 ? large / noms.Length : Math.Ceiling(m.DesiredSize.Width) + 28, CornerRadius = new CornerRadius(6), Background = la ? Ton.Accent : Brushes.Transparent, Child = m }; s.Children.Add(b); b.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; if (!la) change(n); }; }
        }
    }

    // L'icone de la page IA : une etincelle blanche sur un degrade.
    class Etincelle : FrameworkElement
    {
        static Geometry trace; public Etincelle(double t) { Width = Height = t; IsHitTestVisible = false; }
        static Geometry Trace { get { if (trace != null) return trace; var g = Geometry.Parse("M 10.6,4.6 C 11.2,9.6 12.6,11 17.6,11.6 C 12.6,12.2 11.2,13.6 10.6,18.6 C 10,13.6 8.6,12.2 3.6,11.6 C 8.6,11 10,9.6 10.6,4.6 Z M 17.6,14.6 C 17.9,16.8 18.6,17.5 20.8,17.8 C 18.6,18.1 17.9,18.8 17.6,21 C 17.3,18.8 16.6,18.1 14.4,17.8 C 16.6,17.5 17.3,16.8 17.6,14.6 Z"); g.Freeze(); return trace = g; } }
        protected override void OnRender(DrawingContext d)
        {
            double t = Width; var f = new LinearGradientBrush(new GradientStopCollection { new GradientStop(Dessin.C("#FF9A3C"), 0), new GradientStop(Dessin.C("#FF4F79"), .34), new GradientStop(Dessin.C("#B44CF0"), .66), new GradientStop(Dessin.C("#2F8CFF"), 1) }, new Point(0, 0), new Point(1, 1)); d.DrawRoundedRectangle(f, new Pen(Dessin.B("#30FFFFFF"), .6), new Rect(0, 0, t, t), t * .27, t * .27);
            d.PushTransform(new ScaleTransform(t / 24, t / 24)); d.DrawGeometry(Brushes.White, null, Trace); d.Pop();
        }
    }

    // --- la fenetre ---
    class Preferences : Vitre
    {
        const int M = 30; const double L = 745, Bord = 225, Rayon = 24, Tete = 56, Retrait = 8, Large = L - Bord - 40; public const double Carte = Large; static Preferences ouverte; static string derniere = "apparence"; public static IntPtr Poignee;
        double H; readonly Grid tout = new Grid(), corps = new Grid(); readonly ScaleTransform zoom = new ScaleTransform(1, 1); Defileur liste, page; Border choisie; TextBox champ; StackPanel menu; Grid scene; TextBlock titre; Border precedent, suivant; ImageBrush derriere; Canvas feux; readonly List<string> passe = new List<string>(), futur = new List<string>(); string ici; bool ferme, sombre; readonly bool essai; string surligne; readonly DispatcherTimer rythme = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };

        public static void Ouvrir(string cle)
        {
            if (ouverte != null && ouverte.ferme) { var v = ouverte; ouverte = null; v.Close(); } // elle s'efface encore : on en ouvre une autre
            if (ouverte == null) { var w = ouverte = new Preferences(false, cle ?? derniere); w.Closed += delegate { if (ouverte != null && ouverte != w) return; ouverte = null; Poignee = IntPtr.Zero; }; ouverte.Show(); Ui.Devant(ouverte); return; }
            if (cle != null && cle != ouverte.ici) ouverte.Aller(cle, true); if (Poignee != IntPtr.Zero && W32.IsIconic(Poignee)) LeDock.Montrer(Poignee); else Ui.Devant(ouverte);
        }
        public static bool Ouverte { get { return ouverte != null; } }
        // La page affichee se redessine (un reglage a change ailleurs, ou il en fait apparaitre d'autres). Le defilement reste ou il est.
        public static void Revoir() { if (ouverte != null && !ouverte.ferme) ouverte.Dispatcher.BeginInvoke(new Action(delegate { if (ouverte != null && !ouverte.ferme) ouverte.Peindre(false); }), DispatcherPriority.Background); }
        public static void Apres(int ms, Action a) { var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) }; t.Tick += delegate { t.Stop(); try { a(); } catch (Exception e) { Journal.Noter("reglages", e); } }; t.Start(); }
        public static bool Est(string cle) { return ouverte != null && ouverte.ici == cle; }

        Preferences(bool ap, string cle)
        {
            essai = ap; Title = Tr._("Réglages"); WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.CanMinimize; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = true; FontFamily = Police.Texte; FontSize = 13; H = Math.Min(618, SystemParameters.WorkArea.Height - 26); try { Icon = Tuile.Reglages(); } catch (Exception e) { Journal.Noter("reglages", e.Message); }
            var z = SystemParameters.WorkArea; Width = L + 2 * M; Height = H + 2 * M; Left = Math.Round(z.Left + (z.Width - L) / 2) - M; Top = Math.Round(z.Top + (z.Height - H) / 2) - M; Content = tout; tout.RenderTransform = zoom; tout.RenderTransformOrigin = new Point(.5, .5); TextOptions.SetTextFormattingMode(tout, TextFormattingMode.Display); TextElement.SetFontFamily(tout, Police.Texte); TextElement.SetFontSize(tout, 13);
            Monter(); Aller(Pages.De(cle) == null ? "apparence" : cle, false); if (ap) return;
            SourceInitialized += delegate { Poignee = new WindowInteropHelper(this).Handle; }; LocationChanged += delegate { Suivre(); }; Activated += delegate { Allumer(); }; Deactivated += delegate { Allumer(); };
            Closing += delegate { ferme = true; rythme.Stop(); Ton.Change -= Repeindre; }; Ton.Change += Repeindre; Closed += delegate { liste.Arreter(); page.Arreter(); };
            rythme.Tick += delegate { if (WindowState == WindowState.Minimized) return; if (Materiel.Sombre != sombre) { Repeindre(); return; } var p = Pages.De(ici); if (p != null && p.Vivre != null) try { p.Vivre(); } catch (Exception e) { Journal.Noter("reglages", e); } }; rythme.Start(); Sommer();
            PreviewKeyDown += Touche; Loaded += delegate { zoom.BeginAnimation(ScaleTransform.ScaleXProperty, Ui.Anim(.965, 1, 200)); zoom.BeginAnimation(ScaleTransform.ScaleYProperty, Ui.Anim(.965, 1, 200)); tout.BeginAnimation(OpacityProperty, Ui.Anim(0, 1, 150)); };
        }
        // Tout change de couleur d'un coup : l'ancienne image s'efface par-dessus la nouvelle.
        void Repeindre()
        {
            double a = page.Place, b = liste.Place; Image v = null; if (IsLoaded && WindowState != WindowState.Minimized) { var r = new RenderTargetBitmap((int)Width, (int)Height, 96, 96, PixelFormats.Pbgra32); r.Render(tout); r.Freeze(); v = new Image { Source = r, Stretch = Stretch.None, IsHitTestVisible = false }; }
            Monter(); Peindre(false); liste.Poser(b); page.Poser(a); if (v == null) return; tout.Children.Add(v); var f = Ui.Anim(1, 0, 260); f.Completed += delegate { tout.Children.Remove(v); }; v.BeginAnimation(OpacityProperty, f);
        }
        public static void Rhabiller() { if (ouverte != null && !ouverte.ferme) ouverte.Dispatcher.BeginInvoke(new Action(delegate { if (ouverte != null && !ouverte.ferme) ouverte.Repeindre(); }), DispatcherPriority.Background); }
        void Fermer() { if (ferme) return; ferme = true; var a = Ui.Anim(1, 0, 120); a.Completed += delegate { Close(); }; zoom.BeginAnimation(ScaleTransform.ScaleXProperty, Ui.Anim(1, .97, 130)); zoom.BeginAnimation(ScaleTransform.ScaleYProperty, Ui.Anim(1, .97, 130)); tout.BeginAnimation(OpacityProperty, a); }
        void Touche(object o, KeyEventArgs e)
        {
            bool c = (Keyboard.Modifiers & ModifierKeys.Control) != 0, a = (Keyboard.Modifiers & ModifierKeys.Alt) != 0; var k = e.Key == Key.System ? e.SystemKey : e.Key;
            if (c && (k == Key.W || k == Key.Q)) Fermer(); else if (c && k == Key.F) { champ.Focus(); champ.SelectAll(); } else if (k == Key.Escape) { if (blocs != null) Replier(true); else if (champ.Text.Length > 0) champ.Text = ""; else Keyboard.ClearFocus(); } else if (a && k == Key.Left) Reculer(); else if (a && k == Key.Right) Avancer();
            else if (k == Key.Enter && blocs != null) Replier(true); else if ((k == Key.Down || k == Key.Up) && champ.Text.Length == 0 && blocs == null) { var l = Pages.Toutes.Where(x => x.Mere == null).ToList(); int i = l.FindIndex(x => x.Cle == Racine(ici)); i += k == Key.Down ? 1 : -1; if (i >= 0 && i < l.Count) Aller(l[i].Cle, true); } else return; e.Handled = true;
        }
        static string Racine(string cle) { var p = Pages.De(cle); while (p != null && p.Mere != null) p = Pages.De(p.Mere); return p == null ? cle : p.Cle; }

        // --- le cadre ---
        static TextBlock T(string t, double taille, FontWeight p, Brush b) { return new TextBlock { Text = t, FontSize = taille, FontWeight = p, Foreground = b, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center }; }
        void Monter()
        {
            Ton.Lire(); sombre = Ton.Nuit; tout.Children.Clear(); corps.Children.Clear(); if (liste != null) { liste.Arreter(); page.Arreter(); } TextElement.SetForeground(tout, Ton.Encre);
            tout.Children.Add(new Border { Margin = new Thickness(M), CornerRadius = new CornerRadius(Rayon), Background = Ton.Fond, Effect = new DropShadowEffect { BlurRadius = 30, ShadowDepth = 7, Direction = 270, Opacity = Ton.Nuit ? .55 : .34 }, CacheMode = new BitmapCache() });
            corps.Margin = new Thickness(M); tout.Children.Add(corps); tout.Children.Add(new Border { Margin = new Thickness(M), CornerRadius = new CornerRadius(Rayon), BorderBrush = Ton.Lisiere_, BorderThickness = new Thickness(1), IsHitTestVisible = false });
            // A gauche, un panneau pose dans la fenetre : le fond d'ecran se devine a travers la liste, et suit la fenetre quand on la deplace.
            var gauche = panneau = new Grid { Width = Bord - Retrait, Margin = new Thickness(Retrait, Retrait, 0, Retrait), HorizontalAlignment = HorizontalAlignment.Left }; ImageSource f = null; try { f = Dessin.FondReduit(64); } catch (Exception e) { Journal.Noter("reglages", e.Message); } derriere = f == null ? null : new ImageBrush(f) { ViewportUnits = BrushMappingMode.Absolute, Stretch = Stretch.Fill, TileMode = TileMode.None }; Suivre();
            gauche.Children.Add(new Rectangle { Fill = derriere == null ? Ton.Carte : (Brush)derriere }); gauche.Children.Add(new Rectangle { Fill = Ton.Voile }); corps.Children.Add(new Border { Width = Bord - Retrait, Margin = gauche.Margin, HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(Dedans), Background = Ton.Fond, Effect = new DropShadowEffect { BlurRadius = 16, ShadowDepth = 1, Direction = 270, Opacity = Ton.Nuit ? .32 : .13 }, CacheMode = new BitmapCache() }); corps.Children.Add(gauche); corps.Children.Add(new Border { Width = Bord - Retrait, Margin = gauche.Margin, HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(Dedans), BorderBrush = Ton.Nuit ? Dessin.B("#30FFFFFF") : Dessin.B("#12000000"), BorderThickness = new Thickness(.8), IsHitTestVisible = false }); Tailler(); corps.MouseLeftButtonDown -= Trainer; corps.MouseLeftButtonDown += Trainer; corps.Background = Ton.Fond;
            menu = new StackPanel { Margin = new Thickness(10, 0, 10, 12) }; liste = new Defileur(menu, 1) { Margin = new Thickness(0, 90, 0, 0) }; gauche.Children.Add(liste); gauche.Children.Add(Recherche()); gauche.Children.Add(Feux());
            var droite = new Grid { Margin = new Thickness(Bord, 0, 0, 0) }; scene = new Grid { Margin = new Thickness(20, Tete, 20, 20) }; page = new Defileur(scene, 2); droite.Children.Add(page); corps.Children.Add(droite); var c = Ton.Nuit ? Dessin.C("#1E1E20") : Colors.White;
            droite.Children.Add(new Rectangle { Height = Tete, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false, Fill = new LinearGradientBrush(new GradientStopCollection { new GradientStop(c, 0), new GradientStop(Color.FromArgb(242, c.R, c.G, c.B), .72), new GradientStop(Color.FromArgb(0, c.R, c.G, c.B), 1) }, 90) });
            var nav = new Border { Width = 73, Height = 36, CornerRadius = new CornerRadius(18), Background = Ton.Nuit ? Dessin.B("#F0303033") : Dessin.B("#F5FCFCFC"), BorderBrush = Ton.Lisiere_, BorderThickness = new Thickness(.8), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(8, 8, 0, 0), Effect = new DropShadowEffect { BlurRadius = 9, ShadowDepth = 1, Direction = 270, Opacity = .13 } };
            var paire = new Grid(); precedent = Fleche("M 6,0 L 0,6 L 6,12", Reculer); suivant = Fleche("M 0,0 L 6,6 L 0,12", Avancer); suivant.HorizontalAlignment = HorizontalAlignment.Right; precedent.HorizontalAlignment = HorizontalAlignment.Left; paire.Children.Add(precedent); paire.Children.Add(suivant); paire.Children.Add(new Rectangle { Width = 1, Height = 18, Fill = Ton.Lisiere_ }); nav.Child = paire; droite.Children.Add(nav);
            titre = T("", 15, FontWeights.SemiBold, Ton.Encre); var haut_ = new StackPanel { Height = 36, Margin = new Thickness(93, 8, 20, 0), VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false }; sous = T("", 11, FontWeights.Normal, Ton.Gris); haut_.Children.Add(titre); haut_.Children.Add(sous); droite.Children.Add(haut_); Lister(); if (blocs != null) Etendre(false);
        }
        const double Dedans = Rayon - Retrait + 1; Grid panneau; TextBlock sous;
        void Tailler() { corps.Clip = new RectangleGeometry(new Rect(0, 0, L, H), Rayon, Rayon); panneau.Clip = new RectangleGeometry(new Rect(0, 0, Bord - Retrait, H - 2 * Retrait), Dedans, Dedans); }
        Border Fleche(string trace, Action a)
        {
            var p = new System.Windows.Shapes.Path { Data = Geometry.Parse(trace), Stroke = Ton.Encre, StrokeThickness = 2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; var b = new Border { Width = 35, CornerRadius = new CornerRadius(16), Margin = new Thickness(1), Background = Brushes.Transparent, Child = p };
            b.MouseEnter += delegate { b.Background = Ton.Survol; }; b.MouseLeave += delegate { b.Background = Brushes.Transparent; }; b.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; b.Background = Ton.Appui; }; b.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; b.Background = Ton.Survol; a(); }; return b;
        }
        void Suivre() { if (derriere != null) derriere.Viewport = new Rect(-(Left + M + Retrait), -(Top + M + Retrait), SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight); }
        void Trainer(object o, MouseButtonEventArgs e)
        {
            var p = e.GetPosition(corps); if (p.Y > Tete && p.X > Bord) { Keyboard.ClearFocus(); return; } if (e.ClickCount == 2 && p.Y < Tete) { Agrandir(); return; } Keyboard.ClearFocus(); try { DragMove(); } catch (InvalidOperationException) { }
        }
        UIElement Feux()
        {
            feux = new Canvas { Width = 74, Height = 30, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(6, 4, 0, 0), Background = Brushes.Transparent }; string[] signes = { "M 4.4,4.4 L 9.6,9.6 M 9.6,4.4 L 4.4,9.6", "M 3.8,7 H 10.2", "M 7,3.8 V 10.2 M 3.8,7 H 10.2" }; Action[] faire = { Fermer, delegate { Genie.Reduire(Poignee); }, Agrandir };
            for (int i = 0; i < 3; i++) { int n = i; var b = new Border { Width = 14, Height = 14, CornerRadius = new CornerRadius(7), BorderThickness = new Thickness(.5), BorderBrush = Dessin.B("#26000000"), Child = new System.Windows.Shapes.Path { Data = Geometry.Parse(signes[i]), Stroke = Dessin.B("#99000000"), StrokeThickness = 1.2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Opacity = 0, Margin = new Thickness(-.5) } }; Canvas.SetLeft(b, 5 + 23 * i); Canvas.SetTop(b, 7); feux.Children.Add(b); b.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; b.Opacity = .7; }; b.MouseLeave += delegate { b.Opacity = 1; }; b.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; b.Opacity = 1; faire[n](); }; }
            feux.MouseEnter += delegate { Allumer(); }; feux.MouseLeave += delegate { Allumer(); }; Allumer(); return feux;
        }
        void Allumer() { if (feux == null) return; bool s = feux.IsMouseOver, a = s || IsActive || essai; string[] c = { "#FF5F57", "#FEBC2E", "#28C840" }; for (int i = 0; i < 3; i++) { var b = (Border)feux.Children[i]; b.Background = a ? Dessin.B(c[i]) : Ton.Pale; b.Child.Opacity = s ? 1 : 0; } }
        // Le bouton vert allonge la fenetre : la largeur ne change pas.
        void Agrandir()
        {
            var z = SystemParameters.WorkArea; double plein = z.Height - 12, petit = Math.Min(618, z.Height - 26); bool grand = H > petit + 2; H = grand ? petit : plein; Height = H + 2 * M; Top = Math.Round(z.Top + (z.Height - H) / 2) - M; Tailler(); page.Poser(page.Place);
        }
        // Une image de la fenetre seule, sans ce qu'il y a autour : le genie du Dock s'en sert.
        public static BitmapSource Photo() { if (ouverte == null) return null; var o = ouverte; var r = new RenderTargetBitmap((int)o.Width, (int)o.Height, 96, 96, PixelFormats.Pbgra32); r.Render(o.tout); r.Freeze(); return r; }

        // --- la liste de gauche et la recherche ---
        UIElement Recherche()
        {
            champ = new TextBox { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Ton.Encre, CaretBrush = Ton.Accent, FontSize = 13, SelectionBrush = Ton.Accent, VerticalContentAlignment = VerticalAlignment.Center, Margin = new Thickness(27, 0, 24, 0), FontFamily = Police.Texte }; var indice = T(Tr._("Rechercher"), 13, FontWeights.Normal, Ton.Gris); indice.Margin = new Thickness(29, 0, 0, 1); indice.IsHitTestVisible = false;
            var vider = new Border { Width = 16, Height = 16, CornerRadius = new CornerRadius(8), Background = Ton.Pale, Child = new Sym("croix", 9, Ton.Fond), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 8, 0), Visibility = Visibility.Collapsed }; vider.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; champ.Text = ""; };
            var g = new Grid(); g.Children.Add(new Sym("loupe", 15, Ton.Gris) { HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(9, 0, 0, 0) }); g.Children.Add(indice); g.Children.Add(champ); g.Children.Add(vider);
            champ.TextChanged += delegate { bool v = champ.Text.Length == 0; indice.Visibility = v ? Visibility.Visible : Visibility.Hidden; vider.Visibility = v ? Visibility.Collapsed : Visibility.Visible; Lister(); liste.Poser(0); }; champ.KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Enter && trouves.Count > 0) { e.Handled = true; trouves[0](); } };
            var b = new Border { Height = 28, CornerRadius = new CornerRadius(14), Background = Ton.Champ, Margin = new Thickness(10, 52, 10, 0), VerticalAlignment = VerticalAlignment.Top, Child = g }; b.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; champ.Focus(); }; return b;
        }
        readonly List<Action> trouves = new List<Action>();
        public static Border Icone(Page p, double t)
        {
            if (p.Icone != null) { var i = p.Icone(); i.Width = i.Height = t; return new Border { Width = t, Height = t, CornerRadius = new CornerRadius(t * .28), ClipToBounds = false, Child = i }; } return Icone(p.Signe, p.Couleur, t);
        }
        // Toujours en couleurs : on retrouve une page a sa couleur.
        public static Border Icone(string signe, string couleur, double t)
        {
            var c = Dessin.C(couleur ?? "#8E8E93"); var fond = new LinearGradientBrush(Color.FromRgb((byte)Math.Min(255, c.R + 22), (byte)Math.Min(255, c.G + 22), (byte)Math.Min(255, c.B + 22)), c, 90); return new Border { Width = t, Height = t, CornerRadius = new CornerRadius(t * .28), Background = fond, BorderBrush = Dessin.B("#18FFFFFF"), BorderThickness = new Thickness(.6), Child = new Sym(signe, t * .7, Brushes.White) };
        }
        void Lister()
        {
            choisie = null; menu.Children.Clear(); trouves.Clear(); string q = Applis.Norm(champ.Text), racine = Racine(ici); if (q.Length > 0) { Trouver(q); return; } int groupe = -1; foreach (var p in Pages.Toutes.Where(x => x.Mere == null))
            {
                var x = p; if (groupe >= 0 && p.Groupe != groupe) menu.Children.Add(new Border { Height = 13 }); groupe = p.Groupe; bool sel = p.Cle == racine; if (p.Cle == "profil") menu.Children.Add(new Border { Height = 2 }); if (p.Cle == "profil") { menu.Children.Add(Compte(p, sel)); continue; } var s = new StackPanel { Orientation = Orientation.Horizontal }; var i = Icone(p, 20); i.Margin = new Thickness(7, 0, 6, 0); s.Children.Add(i); var m = T(p.Nom, 13, sel ? FontWeights.SemiBold : FontWeights.Normal, sel ? Brushes.White : Ton.Encre); m.Measure(new Size(400, 40)); if (sel && m.DesiredSize.Width > Bord - 68) m.FontWeight = FontWeights.Normal; s.Children.Add(m); menu.Children.Add(Ligne(s, 32, sel, delegate { Aller(x.Cle, true); }));
            }
        }
        // La page ouverte d'ailleurs peut etre plus bas dans la liste : elle vient se montrer.
        void Suivie(bool doux) { var b = choisie; if (b == null || !b.IsDescendantOf(menu)) return; double y = b.TranslatePoint(new Point(0, 0), menu).Y, h = liste.ActualHeight; if (h < 60 || y >= liste.Place && y + b.Height <= liste.Place + h - 6) return; y = Math.Max(0, y - h / 2); if (doux) liste.Aller(y); else liste.Poser(y); }
        Border Ligne(UIElement e, double h, bool sel, Action a) { var b = new Border { Height = h, CornerRadius = new CornerRadius(8), Child = e, Background = sel ? Ton.Accent : Brushes.Transparent }; if (sel) choisie = b; b.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs m) { m.Handled = true; a(); }; if (!sel) { b.MouseEnter += delegate { b.Background = Ton.Survol; }; b.MouseLeave += delegate { b.Background = Brushes.Transparent; }; } return b; }
        // En haut de la liste, toi : ta photo Windows (ou ton initiale) et ton prenom.
        public static FrameworkElement Portrait(double t)
        {
            string f = Profil.Photo; var g = new Grid { Width = t, Height = t }; var o = new Ellipse { Fill = new LinearGradientBrush(Dessin.C("#A9B4C6"), Dessin.C("#7C879B"), 90) }; g.Children.Add(o); if (f != null) try { o.Fill = new ImageBrush(Dessin.Decoder(f, (int)(t * 2))) { Stretch = Stretch.UniformToFill }; return g; } catch (Exception e) { Journal.Noter("reglages", e.Message); }
            string n = Profil.Nom; if (n == "") g.Children.Add(new Sym("personne", t * .62, Brushes.White)); else g.Children.Add(new TextBlock { Text = n.Substring(0, 1).ToUpper(Tr.C), FontFamily = Police.Titre, FontSize = t * .46, FontWeight = FontWeights.Medium, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }); return g;
        }
        UIElement Compte(Page p, bool sel) { var s = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(7, 0, 0, 0) }; var i = Portrait(38); i.Margin = new Thickness(0, 0, 8, 0); s.Children.Add(i); var t = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; t.Children.Add(T(Profil.Nom == "" ? Tr._("Ton nom") : Profil.Nom, 13, FontWeights.SemiBold, sel ? Brushes.White : Ton.Encre)); t.Children.Add(T(Tr._("Compte GlowUp"), 11, FontWeights.Normal, sel ? Dessin.B("#D0FFFFFF") : Ton.Gris)); s.Children.Add(t); return Ligne(s, 50, sel, delegate { Aller("profil", true); }); }
        // Toutes les pages, lues une fois pour la recherche : la refaire a chaque lettre ralentirait la frappe.
        List<Tuple<Page, List<Bloc>>> sommaire; DateTime sommee;
        // Prepare a l'avance, une page a la fois, quand la fenetre n'a rien d'autre a faire.
        async void Sommer() { var r = new List<Tuple<Page, List<Bloc>>>(); await System.Threading.Tasks.Task.Delay(900); foreach (var p in Pages.Toutes) { if (ferme || sommaire != null) return; var x = p; await Dispatcher.InvokeAsync(delegate { try { r.Add(Tuple.Create(x, x.Blocs().ToList())); } catch (Exception e) { Journal.Noter("reglages " + x.Cle, e); } }, DispatcherPriority.ApplicationIdle); } sommee = DateTime.Now; sommaire = r; }
        List<Tuple<Page, List<Bloc>>> Sommaire()
        {
            if (sommaire != null && (DateTime.Now - sommee).TotalSeconds < 300) return sommaire; var r = new List<Tuple<Page, List<Bloc>>>(); foreach (var p in Pages.Toutes) try { r.Add(Tuple.Create(p, p.Blocs().ToList())); } catch (Exception e) { Journal.Noter("reglages " + p.Cle, e); } sommee = DateTime.Now; return sommaire = r;
        }
        void Trouver(string q)
        {
            var mots = q.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); int n = 0; var l = new List<Tuple<int, Page, Rang>>(); foreach (var c in Sommaire())
            {
                var p = c.Item1; var b = c.Item2; string np = Applis.Norm(p.Nom); if (mots.All(m => np.Contains(m))) l.Add(Tuple.Create(0, p, (Rang)null));
                foreach (var r in b.SelectMany(k => k.Rangs.Concat(k.Cites))) { if (string.IsNullOrEmpty(r.Nom)) continue; string nr = Applis.Norm(r.Nom), t = nr + " " + Applis.Norm((r.Aide ?? "") + " " + (r.Mots ?? "")); if (mots.All(m => t.Contains(m))) l.Add(Tuple.Create(nr.StartsWith(q) ? 1 : mots.All(m => nr.Contains(m)) ? 2 : 3, p, r)); }
            }
            foreach (var x in l.OrderBy(k => k.Item1).Take(24))
            {
                var p = x.Item2; var r = x.Item3; var s = new StackPanel { Orientation = Orientation.Horizontal }; var i = Icone(p, 20); i.Margin = new Thickness(9, 0, 8, 0); s.Children.Add(i); var t = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Width = Bord - 74 }; t.Children.Add(T(r == null ? p.Nom : r.Nom, 12.5, r == null ? FontWeights.SemiBold : FontWeights.Normal, Ton.Encre)); if (r != null) t.Children.Add(T(p.Nom, 10.5, FontWeights.Normal, Ton.Gris)); s.Children.Add(t); Action a = delegate { bool pli = r != null && r.Muet && r.Clic != null; surligne = r == null || pli ? null : r.Nom; Aller(p.Cle, true); if (pli) r.Clic(); }; trouves.Add(a); menu.Children.Add(Ligne(s, r == null ? 32 : 38, false, a)); n++;
            }
            if (n == 0) { var v = T(Tr._("Aucun résultat"), 12.5, FontWeights.Normal, Ton.Gris); v.HorizontalAlignment = HorizontalAlignment.Center; v.Margin = new Thickness(0, 24, 0, 0); menu.Children.Add(v); }
        }

        // --- aller d'une page a l'autre ---
        public static void Vers(string cle) { if (ouverte != null) ouverte.Aller(cle, true); else Ouvrir(cle); }
        void Aller(string cle, bool garde) { if (Pages.De(cle) == null) return; Replier(false); if (cle == ici) { Peindre(true); return; } bool fille = Pages.De(cle).Mere == ici; if (garde && ici != null) { passe.Add(ici); futur.Clear(); } Poser(cle, fille ? 26 : 0); }
        void Reculer() { if (passe.Count == 0) return; string c = passe[passe.Count - 1]; passe.RemoveAt(passe.Count - 1); futur.Add(ici); Poser(c, -26); }
        void Avancer() { if (futur.Count == 0) return; string c = futur[futur.Count - 1]; futur.RemoveAt(futur.Count - 1); passe.Add(ici); Poser(c, 26); }
        void Poser(string cle, double decalage)
        {
            ici = cle; if (Pages.De(cle).Mere == null) derniere = cle; Lister(); Peindre(true); if (!essai) Dispatcher.BeginInvoke(new Action(delegate { Suivie(IsLoaded); }), DispatcherPriority.Loaded); var p = Pages.De(cle); if (p.Vivre != null && !essai) Apres(30, p.Vivre); if (essai) return; scene.BeginAnimation(OpacityProperty, Ui.Anim(0, 1, 170)); if (decalage != 0) { var t = new TranslateTransform(); scene.RenderTransform = t; t.BeginAnimation(TranslateTransform.XProperty, Ui.Anim(decalage, 0, 240)); }
        }
        void Etat(Border b, bool oui) { b.Child.Opacity = oui ? 1 : .28; b.IsHitTestVisible = oui; }

        void Peindre(bool haut)
        {
            var p = Pages.De(ici); if (p == null) return; titre.Text = p.Grande ? "" : p.Nom; string e_ = p.Etat == null ? null : p.Etat(); sous.Text = e_ ?? ""; titre.Margin = new Thickness(0, string.IsNullOrEmpty(e_) ? 9 : 2, 0, 0); Etat(precedent, passe.Count > 0); Etat(suivant, futur.Count > 0); double place = page.Place; scene.Children.Clear(); var pile = new StackPanel(); scene.Children.Add(pile);
            if (p.Grande) pile.Children.Add(Frontispice(p)); else if (p.Resume != null) pile.Children.Add(Carte_(Dresser(new Rang { Nom = p.Nom, Aide = p.Resume, Tete = true, Signe = p.Signe, Couleur = p.Couleur, Dessin = p.Icone })));
            var voir = Garnir(pile, p.Blocs, p.Cle); page.Poser(haut ? 0 : place); if (blocs != null) Etendre(false); if (voir != null) { var v = voir; Dispatcher.BeginInvoke(new Action(delegate { if (!v.IsDescendantOf(scene)) return; double y = v.TranslatePoint(new Point(0, 0), scene).Y + Tete; page.Aller(Math.Max(0, y - 150)); var e = new Rectangle { Fill = Ton.Accent, RadiusX = 10, RadiusY = 10, IsHitTestVisible = false, Opacity = 0 }; ((Grid)v).Children.Insert(0, e); var k = new DoubleAnimationUsingKeyFrames(); k.KeyFrames.Add(new LinearDoubleKeyFrame(.28, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(260)))); k.KeyFrames.Add(new LinearDoubleKeyFrame(.28, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(900)))); k.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1500)))); e.BeginAnimation(OpacityProperty, k); }), DispatcherPriority.Loaded); } surligne = null;
        }
        static Border Carte_(UIElement e) { return new Border { CornerRadius = new CornerRadius(12), Background = Ton.Carte, Child = e, Margin = new Thickness(0, 0, 0, 11) }; }
        static StackPanel Rangee(IEnumerable<FrameworkElement> l) { var c = new StackPanel(); foreach (var r in l) { if (c.Children.Count > 0) c.Children.Add(new Rectangle { Height = 1, Fill = Ton.Filet, Margin = new Thickness(10, 0, 10, 0) }); c.Children.Add(r); } return c; }
        // Une carte a part, a cote d'un dessin.
        public static FrameworkElement Boite(IEnumerable<Rang> l) { return Carte_(Rangee(l.Select(Dresser))); }
        // Les cartes d'une page ou d'une feuille. Rend le rang que la recherche a trouve, pour l'eclairer.
        FrameworkElement Garnir(StackPanel pile, Func<IEnumerable<Bloc>> source, string cle)
        {
            FrameworkElement voir = null; List<Bloc> l; try { l = source().ToList(); } catch (Exception e) { Journal.Noter("reglages " + cle, e); l = new List<Bloc>(); }
            for (int n = 0; n < l.Count; n++)
            {
                var b = l[n]; if (b.Titre != null)
                {
                    var g = new Grid { Margin = new Thickness(10, pile.Children.Count == 0 ? 6 : 17, 4, b.Sous == null ? 9 : 2) }; g.Children.Add(T(b.Titre, 13, FontWeights.SemiBold, Ton.Encre)); if (b.ADroite != null) { var d = b.ADroite(); d.HorizontalAlignment = HorizontalAlignment.Right; g.Children.Add(d); } pile.Children.Add(g);
                }
                if (b.Sous != null) pile.Children.Add(new TextBlock { Text = b.Sous, FontSize = 11, LineHeight = 14, Foreground = Ton.Gris, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(10, 0, 10, 9) });
                if (b.Nu != null) try { pile.Children.Add(b.Nu()); } catch (Exception e) { Journal.Noter("reglages " + cle, e); }
                if (b.Rangs.Count > 0)
                {
                    var faits = new List<FrameworkElement>(); foreach (var x in b.Rangs) { FrameworkElement r; try { r = Dresser(x); } catch (Exception e) { Journal.Noter("reglages " + cle, e); continue; } if (surligne != null && x.Nom == surligne) voir = r; faits.Add(r); }
                    var k = Carte_(Rangee(faits)); if (b.Note != null) k.Margin = new Thickness(0, 0, 0, 6); pile.Children.Add(k);
                }
                if (b.Note != null) pile.Children.Add(new TextBlock { Text = b.Note, FontSize = 11, LineHeight = 14, Foreground = Ton.Gris, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(10, 0, 10, 12) });
                if (b.Pied != null) { var s = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 1, 0, 12) }; foreach (var x in b.Pied()) { x.Margin = new Thickness(8, 0, 0, 0); s.Children.Add(x); } pile.Children.Add(s); }
            }
            return voir;
        }
        // Le haut de « General » : une grande icone au milieu, le nom, une phrase.
        FrameworkElement Frontispice(Page p)
        {
            var s = new StackPanel { Margin = new Thickness(40, 20, 40, 18) }; var i = Icone(p, 52); i.HorizontalAlignment = HorizontalAlignment.Center; s.Children.Add(i); s.Children.Add(new TextBlock { Text = p.Nom, FontSize = 19, FontWeight = FontWeights.Bold, FontFamily = Police.Titre, Foreground = Ton.Encre, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 9, 0, 0) }); if (p.Resume != null) s.Children.Add(new TextBlock { Text = p.Resume, FontSize = 11.5, LineHeight = 15, Foreground = Ton.Gris, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 3, 0, 0) }); return Carte_(s);
        }
        static FrameworkElement Dresser(Rang r)
        {
            bool tait = r.Discret && r.Aide != null; string aide = tait ? null : r.Aide; bool icone = r.Signe != null || r.Image != null || r.Dessin != null; var g = new Grid { MinHeight = icone && !r.Tete ? 43 : 38, Background = Brushes.Transparent }; if (tait) { g.ToolTip = new TextBlock { Text = r.Aide, TextWrapping = TextWrapping.Wrap, MaxWidth = 262 }; ToolTipService.SetInitialShowDelay(g, 650); } var d = new DockPanel { Margin = r.Tete ? new Thickness(10, 10, 10, 10) : new Thickness(10, 7, 10, 7), LastChildFill = true }; bool haut = r.Haut || r.Dessous != null && !r.Muet || r.Tete; Case coche = null;
            if (r.Coche != null) { coche = new Case(r.Coche()) { Margin = new Thickness(3, 0, 8, 0), Change = r.Cocher }; DockPanel.SetDock(coche, Dock.Left); d.Children.Add(coche); } else if (r.Creux) { var c = new Border { Width = 27 }; DockPanel.SetDock(c, Dock.Left); d.Children.Add(c); }
            if (icone) { double t = r.Tete ? 28 : 20; FrameworkElement i; if (r.Dessin != null) { i = r.Dessin(); if (!r.Tete && i.Width > 40) t = i.Width; else i.Width = i.Height = t; } else if (r.Image != null) i = new Border { Width = 22, Height = 22, Child = new Image { Source = r.Image, Stretch = Stretch.Uniform } }; else i = Icone(r.Signe, r.Couleur, t); i.Margin = new Thickness(r.Tete || r.Coche != null || r.Creux ? 0 : 1, 0, r.Tete ? 9 : 7, 0); i.VerticalAlignment = r.Tete ? VerticalAlignment.Top : VerticalAlignment.Center; DockPanel.SetDock(i, Dock.Left); d.Children.Add(i); }
            if (r.Vers != null || r.Clic != null && r.Droite == null) { var f = new System.Windows.Shapes.Path { Data = Geometry.Parse("M 0,0 L 4.5,4.5 L 0,9"), Stroke = Ton.Pale, StrokeThickness = 1.8, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, Margin = new Thickness(8, 0, 2, 0), VerticalAlignment = VerticalAlignment.Center }; DockPanel.SetDock(f, Dock.Right); d.Children.Add(f); }
            if (r.Droite != null) { var e = r.Droite(); e.Margin = new Thickness(14, e.Margin.Top, 0, e.Margin.Bottom); if (haut && r.Dessous == null) e.VerticalAlignment = VerticalAlignment.Top; DockPanel.SetDock(e, Dock.Right); d.Children.Add(e); }
            var s = new StackPanel { Background = Brushes.Transparent, VerticalAlignment = haut && r.Dessous == null ? VerticalAlignment.Top : VerticalAlignment.Center }; if (!string.IsNullOrEmpty(r.Nom) && !r.Muet) { var n = T(r.Nom, 13, FontWeights.Normal, Ton.Encre); n.TextWrapping = TextWrapping.Wrap; n.TextTrimming = TextTrimming.None; s.Children.Add(n); }
            if (aide != null || r.Lien != null) { var m = new TextBlock { FontSize = 11, LineHeight = 14, Foreground = Ton.Gris, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 1, 0, 0) }; if (r.Point != null) { m.Inlines.Add(new InlineUIContainer(new Ellipse { Width = 7, Height = 7, Fill = Dessin.B(r.Point), Margin = new Thickness(0, 0, 5, 1) })); m.LineHeight = double.NaN; } if (aide != null) m.Inlines.Add(new Run(aide)); if (r.Lien != null) { if (aide != null) m.Inlines.Add(new Run(" ")); var k = new Run(r.Lien) { Foreground = Ton.Lien, Cursor = Cursors.Hand }; k.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; }; k.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; r.AuLien(); }; m.Inlines.Add(k); } s.Children.Add(m); } d.Children.Add(s);
            if (coche != null) { s.MouseLeftButtonUp += delegate { coche.Basculer(); }; } if (r.Dessous == null) g.Children.Add(d); else { var v = new StackPanel(); if (!r.Muet && (!string.IsNullOrEmpty(r.Nom) || aide != null || r.Droite != null)) v.Children.Add(d); var q = r.Dessous(); v.Children.Add(q); g.Children.Add(v); }
            if (r.Passe != null) { g.MouseEnter += delegate { r.Passe(true); }; g.MouseLeave += delegate { r.Passe(false); }; } Action a = r.Vers != null ? delegate { Vers(r.Vers); } : r.Clic; if (a != null) { g.MouseEnter += delegate { g.Background = Ton.Survol; }; g.MouseLeave += delegate { g.Background = Brushes.Transparent; }; g.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; a(); }; g.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; }; } return g;
        }

        // --- les feuilles : « Options d'horloge… », « Details… ». Elles se posent sur la page, qui s'assombrit derriere. ---
        string titreFeuille; Func<IEnumerable<Bloc>> blocs; Grid feuille; Defileur vue; Grid carton;
        public static void Feuille(string titre, Func<IEnumerable<Bloc>> b) { if (ouverte == null || ouverte.ferme) return; ouverte.titreFeuille = titre; ouverte.blocs = b; ouverte.Etendre(true); }
        public static void Plier() { if (ouverte != null) ouverte.Replier(true); }
        void Etendre(bool neuve)
        {
            double place = vue == null ? 0 : vue.Place; if (feuille != null) corps.Children.Remove(feuille); if (vue != null) vue.Arreter(); feuille = new Grid { Background = Dessin.B(Ton.Nuit ? "#66000000" : "#29000000") }; feuille.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; if (e.OriginalSource == feuille) Replier(true); };
            var pile = new StackPanel { Margin = new Thickness(20, 0, 20, 4), Width = 440 }; Garnir(pile, blocs, "feuille"); pile.Measure(new Size(480, 4000)); double h = Math.Min(pile.DesiredSize.Height, H - 170); vue = new Defileur(pile, 2) { Height = h };
            var t = T(titreFeuille, 15, FontWeights.SemiBold, Ton.Encre); t.Margin = new Thickness(30, 18, 20, 12); var fin = Pages.Pilule(Tr._("Terminé"), true, delegate { Replier(true); }); fin.Margin = new Thickness(0, 6, 20, 18); var s = new StackPanel(); s.Children.Add(t); s.Children.Add(vue); s.Children.Add(fin);
            carton = new Grid { Width = 480, UseLayoutRounding = true, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, RenderTransformOrigin = new Point(.5, .5) }; // l'ombre est a part : posee sur le texte, elle le rendrait flou
            carton.Children.Add(new Border { CornerRadius = new CornerRadius(18), Background = Ton.Fond, BorderBrush = Ton.Lisiere_, BorderThickness = new Thickness(.8), Effect = new DropShadowEffect { BlurRadius = 34, ShadowDepth = 6, Direction = 270, Opacity = Ton.Nuit ? .6 : .28 } }); carton.Children.Add(s); feuille.Children.Add(carton); corps.Children.Add(feuille);
            if (!neuve) { vue.Poser(place); return; } if (essai) return; var z = new ScaleTransform(1, 1); carton.RenderTransform = z; z.BeginAnimation(ScaleTransform.ScaleXProperty, Ui.Anim(.94, 1, 190)); z.BeginAnimation(ScaleTransform.ScaleYProperty, Ui.Anim(.94, 1, 190)); feuille.BeginAnimation(OpacityProperty, Ui.Anim(0, 1, 140));
        }
        void Replier(bool doux) { if (blocs == null) return; blocs = null; var f = feuille; feuille = null; if (vue != null) vue.Arreter(); vue = null; if (f == null) return; if (!doux || essai) { corps.Children.Remove(f); return; } f.IsHitTestVisible = false; var a = Ui.Anim(1, 0, 130); a.Completed += delegate { corps.Children.Remove(f); }; f.BeginAnimation(OpacityProperty, a); }

        // --- images d'essai ---
        public static void Chauffer() { if (ouverte != null) return; string d = derniere; var p = new Preferences(true, d); derniere = d; p.liste.Arreter(); p.page.Arreter(); Chauffe.Monter(p, p.tout, p.Width, p.Height); }
        public static BitmapSource Apercu(string cle, bool nuit, string recherche)
        {
            string essaiCle = @"Software\GlowUp-essai-" + System.Diagnostics.Process.GetCurrentProcess().Id; Materiel.Cle = essaiCle; using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Materiel.Cle)) k.SetValue("AppsUseLightTheme", nuit ? 0 : 1); try
            {
                Pages.Essayer(cle); var p = new Preferences(true, cle); double bas = 0; if (recherche != null && recherche.StartsWith("+")) bas = double.Parse(recherche); else if (recherche != null && recherche.StartsWith("=")) { var q = Pages.Pli(recherche.Substring(1)); p.titreFeuille = q.Item1; p.blocs = q.Item2; p.Etendre(false); } else if (recherche != null) p.champ.Text = recherche; p.Content = null; var f = Spotlight.Fenetre(); p.tout.HorizontalAlignment = HorizontalAlignment.Left; p.tout.VerticalAlignment = VerticalAlignment.Top; p.tout.Width = p.Width; p.tout.Height = p.Height; p.tout.Margin = new Thickness(p.Left, p.Top, 0, 0); f.Children.Add(p.tout); f.Measure(new Size(1366, 768)); f.Arrange(new Rect(0, 0, 1366, 768)); f.UpdateLayout(); p.page.Poser(bas); p.Suivie(false); f.UpdateLayout(); return Dessin.Rendu(f, 1366, 768);
            }
            finally { Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(essaiCle, false); }
        }
    }

    // Un defilement souple avec sa fine barre, qui n'apparait que pendant le mouvement.
    class Defileur : Grid
    {
        readonly ScrollViewer v = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false }; readonly Ressort r = new Ressort(); readonly Border barre = new Border { Width = 6, CornerRadius = new CornerRadius(3), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Opacity = 0 }; readonly DispatcherTimer repos = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) }; double prise = double.NaN, depart;
        public Defileur(UIElement contenu, double marge)
        {
            v.Content = contenu; Children.Add(v); barre.Background = Ton.Pale; barre.Margin = new Thickness(0, 4, marge + 1, 4); Children.Add(barre); r.Bouge = delegate { v.ScrollToVerticalOffset(r.X); Placer(); }; repos.Tick += delegate { repos.Stop(); if (!barre.IsMouseOver && double.IsNaN(prise)) barre.BeginAnimation(OpacityProperty, Ui.Anim(barre.Opacity, 0, 260)); };
            PreviewMouseWheel += delegate(object o, MouseWheelEventArgs e) { e.Handled = true; if (v.ScrollableHeight <= 0) return; double pas = Math.Sign(e.Delta) * Math.Max(56, Math.Min(260, Math.Abs(e.Delta) * .9)); if (!r.Marche) r.Poser(v.VerticalOffset); r.Vers(Borner(r.But - pas), 20); Montrer(); };
            barre.MouseEnter += delegate { Montrer(); }; barre.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; r.Poser(v.VerticalOffset); prise = e.GetPosition(this).Y; depart = v.VerticalOffset; barre.CaptureMouse(); }; barre.MouseMove += delegate(object o, MouseEventArgs e) { if (!double.IsNaN(prise)) r.Poser(Borner(depart + (e.GetPosition(this).Y - prise) * v.ScrollableHeight / Math.Max(1, ActualHeight - 8 - barre.Height))); }; barre.MouseLeftButtonUp += delegate { barre.ReleaseMouseCapture(); }; barre.LostMouseCapture += delegate { prise = double.NaN; repos.Start(); };
        }
        double Borner(double y) { return Math.Max(0, Math.Min(v.ScrollableHeight, y)); }
        void Montrer() { if (v.ScrollableHeight <= 0) return; Placer(); if (barre.Opacity < 1) barre.BeginAnimation(OpacityProperty, Ui.Anim(barre.Opacity, 1, 120)); repos.Stop(); repos.Start(); }
        void Placer() { double h = ActualHeight - 8; if (h <= 0 || v.ScrollableHeight <= 0) { barre.Height = 0; return; } double t = Math.Max(28, h * v.ViewportHeight / (v.ViewportHeight + v.ScrollableHeight)); barre.Height = t; barre.Margin = new Thickness(0, 4 + (h - t) * v.VerticalOffset / v.ScrollableHeight, barre.Margin.Right, 0); }
        public double Place { get { return v.VerticalOffset; } }
        public void Remonter() { r.Arreter(); r.Poser(0); v.ScrollToVerticalOffset(0); }
        public void Poser(double y) { v.UpdateLayout(); r.Poser(Borner(y)); }
        public void Aller(double y) { if (!r.Marche) r.Poser(v.VerticalOffset); r.Vers(Borner(y), 14); Montrer(); }
        public void Arreter() { r.Arreter(); repos.Stop(); }
    }
}
