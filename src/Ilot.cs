// GlowUp, Dynamic Island : l'autre style de l'encoche, d'apres le MacBook Pro 2026. Une petite capsule qui flotte dans la barre ; elle s'allonge pour la musique,
// grossit pour le volume et la luminosite, devient un lecteur quand on clique, avale le pointeur qui passe dessous, et la recherche en sort. C# 5 / WPF.
// Les cotes viennent des images d'Apple et de photos de la machine, en points, puis a l'echelle de l'ecran. Le reste (musique, voyants, etagere) est commun avec Encoche.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Path = System.Windows.Shapes.Path;

namespace GlowUp
{
    static partial class W32
    {
        [StructLayout(LayoutKind.Sequential)] struct ICONE { public int icone, x, y; public IntPtr masque, couleur; }
        [DllImport("user32.dll")] static extern bool GetIconInfo(IntPtr h, out ICONE i);
        // La fleche en cours (celle de Windows ou une autre) et le point exact ou elle clique.
        public static BitmapSource Fleche(out int x, out int y)
        {
            x = y = 0; IntPtr c = LoadCursor(IntPtr.Zero, 32512); ICONE i; if (c == IntPtr.Zero || !GetIconInfo(c, out i)) return null; x = i.x; y = i.y; if (i.masque != IntPtr.Zero) DeleteObject(i.masque); if (i.couleur != IntPtr.Zero) DeleteObject(i.couleur);
            var b = Imaging.CreateBitmapSourceFromHIcon(c, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); b.Freeze(); return b;
        }
    }

    // Les six barres de la musique, teintees par la pochette.
    class Vagues : FrameworkElement
    {
        static readonly double[] gabarit = { .42, .72, .96, 1, .78, .45 }; static readonly Random al = new Random(); readonly double[] v = new double[6]; readonly double l, pas; readonly Brush c;
        public Vagues(double largeur, double ecart, double haut, Brush couleur, bool joue) { l = largeur; pas = ecart; c = couleur; Width = 5 * pas + l; Height = haut; IsHitTestVisible = false; for (int i = 0; i < 6; i++) v[i] = joue ? .85 : 0; }
        bool calme; public void Calmer(bool oui) { calme = oui; Battre(); }
        public void Battre() { for (int i = 0; i < 6; i++) v[i] = calme ? .16 : .3 + .7 * al.NextDouble(); InvalidateVisual(); }
        protected override void OnRender(DrawingContext d) { for (int i = 0; i < 6; i++) { double a = Math.Max(l, 2 * Math.Round(Height * gabarit[i] * v[i] / 2)); d.DrawRoundedRectangle(c, null, new Rect(i * pas, (Height - a) / 2, l, a), l / 2, l / 2); } }
    }

    partial class Encoche
    {
        public static bool Choisie { get { return Reglages.Texte("encocheforme", "encoche") == "ilot"; } }
        public static bool Ile { get { return Moi != null && Moi.ile; } }
        public double Bord { get { return T0; } } public double Repos { get { return H0; } } public double Pleine { get { return Corps; } }

        // --- cotes : 57 x 32 points sur la machine d'Apple, pour une barre de 45 ; ici la barre fait 28 ---
        void Etalonner() { string t = Reglages.Texte("ilottaille", "moyenne"); bool p = t == "petite", g = t == "grande"; L0 = p ? 36 : g ? 44 : 40; H0 = p ? 20 : g ? 24 : 22; T0 = p ? 4 : g ? 2 : 3; Z = p ? .8 : g ? 1 : .9; droite = "rien"; ligne = Reglages.Lire("ilotbt"); }
        double Haut { get { return ile && niveau ? 2 * Math.Round(43 * Z) : H0; } }
        const double Retour = .16; // en se refermant, la capsule rebondit moins : elle reste assez large pour ce qu'elle porte
        double Rayon { get { return (ouverte ? 30 : 43) * Z; } }
        double HauteurIle { get { return onglet == "minuteur" ? (Minuteur ? 86 : 110) : 147 + (Rangee ? 32 : 0); } }
        double Ecart(int rang) { return ile ? (rang == 0 ? -.02 : -.24) * L0 : rang == 0 ? 15 : 26; } // les voyants : a droite de l'objectif sur l'encoche, a sa gauche dans l'ilot
        bool Raccord { get { return Musical && !niveau && annonce == null && !cede && !Transfere; } } // la pochette de la capsule devient celle du lecteur
        void Fixer(double l, double h)
        {
            foreach (var p in new[] { Decoupe.LProperty, Decoupe.HProperty, Decoupe.RProperty, Decoupe.EProperty, Decoupe.TProperty, Decoupe.KProperty }) forme.BeginAnimation(p, null); forme.L = l; forme.H = h; forme.R = ile ? Rayon : 8; forme.K = ile ? Rayon : 0; forme.E = ile ? 0 : 3.5; forme.T = T0;
        }

        // --- ce que l'ilot a en plus de l'encoche ---
        readonly Border trou = new Border { Background = Dessin.B("#01000000"), Cursor = Cursors.None, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Visibility = Visibility.Collapsed };
        readonly Grid bulle = new Grid { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Visibility = Visibility.Collapsed, Background = Brushes.Transparent }; Path cercle; bool bullee; Image fleche; Vagues vague; double suspendu; bool cede; public bool Cede { get { return cede; } }
        FrameworkElement mPochette, mVagues, mReste; string vu;
        void Amenager()
        {
            racine.Children.Insert(0, pont); racine.Children.Insert(1, chapelet); racine.Children.Insert(2, bulle); racine.Children.Add(trou); bulle.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; survol.Stop(); }; bulle.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Chronometrer(); }; bulle.MouseEnter += delegate { survol.Stop(); retrait.Stop(); Devoiler(true); }; bulle.MouseLeave += delegate { retrait.Start(); if (IsMouseOver && !ouverte && (!ile || Reglages.Lire("ilotsurvol", false))) survol.Start(); }; retrait.Tick += delegate { retrait.Stop(); if (!bulle.IsMouseOver) Devoiler(false); }; trou.MouseEnter += delegate(object o, MouseEventArgs e) { Avaler(e.GetPosition(racine)); }; trou.MouseLeave += delegate { if (fleche != null) fleche.Visibility = Visibility.Collapsed; }; Percer(false);
        }
        // Place l'objectif et les voyants. Sur la machine d'Apple l'objectif est decale a droite dans l'ilot, et presque invisible.
        void Percer(bool anime)
        {
            var m = new Thickness(ile ? .44 * L0 : 0, ile ? T0 + H0 / 2 - 2.5 : 6, 0, 0); objectif.Width = objectif.Height = ile ? 5 : 7; objectif.Opacity = ile ? .85 : 1; objectif.Fill = new RadialGradientBrush(Dessin.C(ile ? "#2C4678" : "#26304E"), Dessin.C(ile ? "#0B111E" : "#08080C")) { GradientOrigin = new Point(.35, .3) }; if (anime) objectif.BeginAnimation(MarginProperty, new ThicknessAnimation(m, TimeSpan.FromMilliseconds(420)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }); else { objectif.BeginAnimation(MarginProperty, null); objectif.Margin = m; }
            bref.Margin = ouvert.Margin = new Thickness(0, T0, 0, 0); vert.Haut = orange.Haut = ile ? T0 + H0 / 2 - 9 : .5; if (!essai) Voyants(false); trou.Width = L0; trou.Height = T0 + H0; Creuser();
        }
        void Creuser() { trou.Visibility = ile && !essai && !ouverte && !niveau && !cede && annonce == null && Reglages.Lire("ilottrou") ? Visibility.Visible : Visibility.Collapsed; }

        // L'encoche rentre dans le bord et l'ilot s'en detache, ou l'inverse.
        void Muer()
        {
            suspendu = 0; onglet = "accueil"; vu = null; Ranger(); if (ouverte) { ouverte = false; clos = DateTime.Now; rafraichir = null; ecoule = reste = null; rang = null; ouvert.Visibility = Visibility.Collapsed; ouvert.Children.Clear(); } Voir(bref, 1); if (ligne) Lancer(); Tailler(); bullee = false; bulle.Visibility = Visibility.Collapsed; if (!ile) bref.VerticalAlignment = VerticalAlignment.Top; Percer(true); Abreger(); if (!ile) Eclore(bref, 230, 200); Reposer(480); Barre.Encocher();
        }
        public static void Alterner() { Reglages.Ecrire("encocheforme", Choisie ? "encoche" : "ilot"); Appliquer(); }
        static IEnumerable<Article> OptionsIle()
        {
            if (Moi != null) { yield return Article.Sous(Tr._("Minuteur"), Durees); yield return Article.De(Tr._("Étagère"), delegate { if (Moi != null) Moi.Ouvrir("etagere"); }); if (AvecBt) yield return Article.De(Tr._("Appareils Bluetooth"), delegate { if (Moi != null) Moi.Ouvrir("bluetooth"); }); yield return Article.Sep; }
            yield return Article.Entete(Tr._("Taille")); yield return Regle(Tr._("Petite"), "ilottaille", "petite", "moyenne"); yield return Regle(Tr._("Moyenne"), "ilottaille", "moyenne", "moyenne"); yield return Regle(Tr._("Grande"), "ilottaille", "grande", "moyenne"); yield return Article.Sep;
            yield return Article.Bascule(Tr._("Appareils connectés"), "ilotbt", Appliquer); yield return Article.Choix(Tr._("Ouvrir au survol"), Reglages.Lire("ilotsurvol", false), delegate { Reglages.Ecrire("ilotsurvol", !Reglages.Lire("ilotsurvol", false)); Appliquer(); }); yield return Article.Bascule(Tr._("Aspirer le pointeur"), "ilottrou", Appliquer); yield return Article.Bascule(Tr._("Garder en plein écran"), "encocheplein", Appliquer);
        }
        static IEnumerable<Article> Durees()
        {
            foreach (int m in new[] { 1, 5, 10, 15, 25, 45 }) { int n = m; yield return Article.De(n + Tr._(" min"), delegate { if (Moi != null) Moi.Partir(n); }); } if (Moi != null && Moi.Minuteur) { yield return Article.Sep; yield return Article.De(Tr._("Arrêter"), delegate { if (Moi != null) Moi.Partir(0); }); }
        }
        // La duree choisie la derniere fois ; le bouton qui lance celle de la reglette ; et l'ouverture depuis le centre de controle.
        static int Derniere { get { int n; return int.TryParse(Reglages.Texte("minuteurmin", "15"), out n) && n > 0 && n <= Reglette.Max ? n : 15; } }
        Border Depart(Reglette r, double l, double ht, double t)
        {
            var b = new Border { Width = l, Height = ht, CornerRadius = new CornerRadius(ht / 2), Background = Dessin.B("#47FF9F0A"), Cursor = Cursors.Hand, Child = new TextBlock { Text = Tr._("Démarrer"), FontSize = t, FontWeight = FontWeights.SemiBold, Foreground = Dessin.B("#FF9F0A"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 1) } }; Ui.Grossir(b, b, 1.04); b.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; int m = r.Minutes; if (m != Derniere) Reglages.Ecrire("minuteurmin", m.ToString()); Partir(m); }; return b;
        }
        public static void Chronometrer() { if (Moi == null || Moi.ferme || !Barre.EncocheVisible) { Agenda.Minuter(); return; } if (Moi.ile) { Moi.Ouvrir("minuteur"); return; } Moi.droite = "minuteur"; Moi.Ouvrir("accueil"); }
        public static void Minuter(double minutes) { if (Moi != null) Moi.Partir(minutes); else Agenda.Compter(minutes); }
        void Partir(double minutes)
        {
            suspendu = 0; dureeMinuteur = minutes * 60; finMinuteur = minutes == 0 ? DateTime.MinValue : DateTime.Now.AddMinutes(minutes); if (ouverte) { Remplir(); Ajuster(260); } else if (!niveau && !cede && annonce == null) { Abreger(); Reposer(340); }
        }

        // --- la souris : rien ne s'ouvre au survol (sauf reglage) ; un clic ouvre l'ilot et ses bulles ; la molette ouvre la recherche ---
        void Toucher() { if (niveau) return; if (cede) Spotlight.Basculer(); else Ouvrir(null); }
        int tour; DateTime roule;
        void Rouler(object o, MouseWheelEventArgs e)
        {
            if (!ile || ouverte || niveau) return; e.Handled = true; var n = DateTime.Now; if ((n - roule).TotalMilliseconds > 500) tour = 0; roule = n; if (tour < 0) return; tour += Math.Abs(e.Delta); if (tour >= 120) { tour = -1; Spotlight.Basculer(); }
        }
        // Le pointeur passe sous la camera : il est aspire, comme par un trou noir.
        void Avaler(Point p)
        {
            if (!ile || ouverte || !IsVisible) return; int x, y; BitmapSource b = null; try { b = W32.Fleche(out x, out y); } catch (Exception e) { Journal.Noter("fleche", e.Message); return; } if (b == null) return;
            if (fleche == null) { fleche = new Image { IsHitTestVisible = false, Stretch = Stretch.None, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top }; racine.Children.Add(fleche); }
            fleche.Source = b; fleche.Margin = new Thickness(p.X - x, p.Y - y, 0, 0); fleche.Visibility = Visibility.Visible; var z = new ScaleTransform(1, 1, x, y); var r = new RotateTransform(0, x, y); var t = new TranslateTransform(); var g = new TransformGroup(); g.Children.Add(z); g.Children.Add(r); g.Children.Add(t); fleche.RenderTransform = g;
            Func<double, double, DoubleAnimation> vers = (a, c) => new DoubleAnimation(a, c, TimeSpan.FromMilliseconds(300)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } }; var fin = vers(1, 0); fin.Completed += delegate { fleche.Visibility = Visibility.Collapsed; if (ouverte || niveau || cede || annonce != null || ferme) return; Forme(Largeur + 5, H0 + 2, 0, 0, 90, false); var k = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(95) }; k.Tick += delegate { k.Stop(); if (!ouverte && !niveau && !cede && annonce == null && !ferme) Reposer(260); }; k.Start(); };
            z.BeginAnimation(ScaleTransform.ScaleXProperty, vers(1, .3)); z.BeginAnimation(ScaleTransform.ScaleYProperty, fin); r.BeginAnimation(RotateTransform.AngleProperty, vers(0, 150)); t.BeginAnimation(TranslateTransform.XProperty, vers(0, racine.ActualWidth / 2 - p.X)); t.BeginAnimation(TranslateTransform.YProperty, vers(0, T0 + H0 / 2 - p.Y));
        }

        // --- la recherche sort de l'ilot, puis y rentre : pendant ce temps il lui laisse la place ---
        public void Ceder() { if (ouverte) Fermer(); cede = true; bref.BeginAnimation(OpacityProperty, Ui.Anim(bref.Opacity, 0, 80)); Buller(); Creuser(); }
        public void Rentrer(double l, double h) { if (!cede) return; Fixer(l, h); }
        public void Relacher() { if (!cede) return; cede = false; vu = null; if (ferme) return; Abreger(); Reposer(300); Rattraper(); }
        public void Rattraper() { if (!attendue || ferme) return; attendue = false; if (venue != null) { montre = "f"; Ouvrir("arrivee"); Tenir(6000); } } // un fichier est arrive pendant que la place etait prise
        public bool Etendue { get { return ouverte; } }

        static void Voir(UIElement e, double v) { e.BeginAnimation(OpacityProperty, null); e.Opacity = v; }
        // Le contenu n'apparait qu'une fois la capsule assez grande pour lui.
        public static void Eclore(UIElement e, int retard, int ms)
        {
            var a = new DoubleAnimationUsingKeyFrames(); a.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero))); a.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(retard)))); a.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(retard + ms)))); e.BeginAnimation(OpacityProperty, a);
        }

        // --- la capsule fermee ---
        SigneNiveau iSigne; double iTaille;
        void Resumer()
        {
            vague = null; jaugeTr = null; Creuser(); bref.Width = Largeur; bref.Height = Haut; bref.VerticalAlignment = VerticalAlignment.Top; bref.HorizontalAlignment = HorizontalAlignment.Center; bref.IsHitTestVisible = false; if (cede) return;
            string quoi = niveau ? "niveau" : annonce != null ? "annonce" : Transfere ? "transfert" : Musical ? "musique" : ""; bool neuf = quoi != vu; vu = quoi; if (neuf && !ouverte && !essai) { Eclore(bref, 130, 170); if (quoi != "") Aviver(); }
            if (niveau)
            {
                double t = Math.Round(34 * Z), l = Math.Round(227 * Z / 16) * 16; if (iSigne == null || iTaille != t) { iSigne = new SigneNiveau(t, Brushes.Black) { HorizontalAlignment = HorizontalAlignment.Left }; iTaille = t; } iSigne.Margin = new Thickness(Math.Round(21 * Z), 0, 0, 0); iSigne.Montrer(nNom, nv, nEteint); bref.Children.Add(iSigne);
                nJauge = new Jauge(l, 6, true) { HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(Math.Round(71 * Z), 0, 0, 0) }; nJauge.Aller(nv, false); bref.Children.Add(nJauge); return;
            }
            if (annonce != null) { bref.Children.Add(annonce); return; } if (Transfere) { Capsuler(); return; }
            if (Musical)
            {
                double t = Math.Round(H0 * .64); var p = Pochette(t, t * .26); p.HorizontalAlignment = HorizontalAlignment.Left; p.VerticalAlignment = VerticalAlignment.Center; p.Margin = new Thickness(7, 0, 0, 0); Changer(p); bref.Children.Add(p); vague = new Vagues(1, 2, 10, Teinte(), true) { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) }; bref.Children.Add(vague); if (!essai) ondes.Start(); return;
            }
        }
        void Cerner() { Arc(cercle, 4.5, 4.5, bH - 9, 2.2, dureeMinuteur <= 0 ? 1 : (finMinuteur - DateTime.Now).TotalSeconds / dureeMinuteur); }

        // La couleur des barres : celle qui domine dans la pochette, eclaircie pour rester lisible sur du noir.
        BitmapSource teintee; Brush teinte;
        Brush Teinte()
        {
            var m = morceau == null ? null : morceau.Image; if (m == null) return Dessin.B("#FF9FB4"); if (m == teintee) return teinte; teintee = m; teinte = Dessin.B("#E8E8EC"); const int N = 12;
            try
            {
                var s = new FormatConvertedBitmap(new TransformedBitmap(m, new ScaleTransform((double)N / m.PixelWidth, (double)N / m.PixelHeight)), PixelFormats.Bgr32, null, 0); int w = s.PixelWidth, h = s.PixelHeight; var px = new byte[w * h * 4]; s.CopyPixels(px, w * 4, 0); double r = 0, v = 0, b = 0, n = 0;
                for (int i = 0; i < px.Length; i += 4) { double mx = Math.Max(px[i], Math.Max(px[i + 1], px[i + 2])), mn = Math.Min(px[i], Math.Min(px[i + 1], px[i + 2])), p = .02 + (mx - mn) / 255 * (mx / 255); b += px[i] * p; v += px[i + 1] * p; r += px[i + 2] * p; n += p; }
                r /= n; v /= n; b /= n; double haut = Math.Max(r, Math.Max(v, b)), bas = Math.Min(r, Math.Min(v, b)), sat = haut < 1 ? 0 : Math.Min(.58, (haut - bas) / haut); Func<double, byte> f = c => (byte)Math.Round(245 * (1 - (haut - bas < 1 ? 0 : (haut - c) / (haut - bas) * sat))); teinte = new SolidColorBrush(Color.FromRgb(f(r), f(v), f(b))); teinte.Freeze();
            }
            catch (Exception e) { Journal.Noter("teinte", e.Message); } return teinte;
        }

        // --- le lecteur, aux cotes d'Apple : 275 x 147 ---
        static TextBlock Ligne(string t, double s, FontWeight p, string couleur, double l) { var b = Mot(t, s, p, couleur, l); b.Height = 18; b.LineHeight = 18; b.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; return b; }
        void Lecteur(Canvas c)
        {
            const double B = 178; var ton = Teinte() as SolidColorBrush; if (ton != null && morceau.Image != null) { var k = ton.Color; Func<byte, double, GradientStop> a = (f, o) => new GradientStop(Color.FromArgb(f, k.R, k.G, k.B), o); Poser(c, new Rectangle { Width = LO, Height = HO, IsHitTestVisible = false, Fill = new RadialGradientBrush(new GradientStopCollection { a(74, 0), a(26, .5), a(0, 1) }) { MappingMode = BrushMappingMode.Absolute, Center = new Point(40, 40), GradientOrigin = new Point(40, 40), RadiusX = 200, RadiusY = 118 } }, 0, 0); } /* la pochette eclaire doucement le noir autour d'elle */ var d = Poser(c, new Canvas { Width = LO, Height = HB }, 0, 0); piste = B; var po = Pochette(48, 10); Poser(c, po, 15.5, 15.5); bool joue = morceau.Joue; if (morceau.Source != null) { po.Cursor = Cursors.Hand; po.MouseLeftButtonUp += delegate { Barre.Ouvrir("explorer.exe", "shell:AppsFolder\\" + morceau.Source); }; }
            bool mots = Chante; Defiler(d, morceau.Titre, 13.5, FontWeights.SemiBold, "#FFFFFF", mots ? 14.5 : 31); Defiler(d, morceau.Artiste, mots ? 12 : 13, FontWeights.Normal, "#99FFFFFF", mots ? 30 : 46.5); if (mots) Chanter(d, 73.5, 46.5, 158, 12.5);
            vague = Poser(c, new Vagues(2, 3.2, 12, Teinte(), joue), 241, 34); mPochette = po; mVagues = vague; mReste = d; if (joue && !essai) ondes.Start();
            Poser(d, new Border { Width = B, Height = 4.6, CornerRadius = new CornerRadius(2.3), Background = Dessin.B("#24FFFFFF") }, 48.5, 80.7); if (dureeMs > 0) { avancee = Poser(d, new Border { Width = 0, Height = 4.6, CornerRadius = new CornerRadius(2.3), Background = Dessin.B("#A6FFFFFF") }, 48.5, 80.7); ecoule = Poser(d, Ligne("", 10.5, FontWeights.Medium, "#99FFFFFF", 38), 15, 74); reste = Poser(d, Ligne("", 10.5, FontWeights.Medium, "#99FFFFFF", 42), 218, 74); reste.TextAlignment = TextAlignment.Right; Avancer(); Avancer_(d, 48.5, 80.7, B); }
            double x = 137.5 - 72 - 26; foreach (var q in new[] { "recul", joue ? "pauselarge" : "lecture", "avance" }) { string k = q; bool m = q == "pauselarge" || q == "lecture"; var b = new Border { Width = 52, Height = 40, CornerRadius = new CornerRadius(14), Background = Brushes.Transparent, Child = new Sym(q, m ? 37 : 30, Dessin.B("#EBEBEF")) }; Ui.Grossir(b, (FrameworkElement)b.Child, 1.12); b.MouseLeftButtonUp += delegate { Commander(k, m ? (Sym)b.Child : null); }; Poser(d, b, x, 98); x += 72; }
            Sortir(d, 229, 101); Relier(d);
        }
        // Ce qui est connecte en ce moment, sous la musique.
        void Relier(Canvas d) { if (!Rangee) return; var g = Poser(d, new Grid { Width = 243, Height = 26 }, 16, 142); rang = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }; g.Children.Add(rang); RemplirRang(); }
        // Un titre trop long pour sa place defile, avec une pause a chaque tour ; un titre court ne bouge pas.
        void Defiler(Canvas d, string t, double taille, FontWeight p, string couleur, double y)
        {
            const double W = 158, trou = 34; var a = Ligne(t, taille, p, couleur, 0); a.Measure(new Size(double.PositiveInfinity, 18)); double l = a.DesiredSize.Width; if (l <= W || essai) { a.Width = W; Poser(d, a, 73.5, y); return; }
            var c = Poser(d, new Canvas { Width = W, Height = 18, ClipToBounds = true, OpacityMask = new LinearGradientBrush(new GradientStopCollection { new GradientStop(Colors.Transparent, 0), new GradientStop(Colors.Black, .055), new GradientStop(Colors.Black, .93), new GradientStop(Colors.Transparent, 1) }, new Point(0, 0), new Point(W + 10, 0)) { MappingMode = BrushMappingMode.Absolute } }, 73.5 - 10, y); c.Width = W + 10; var b = Ligne(t, taille, p, couleur, 0); var f = new Canvas(); Poser(f, a, 10, 0); Poser(f, b, 10 + l + trou, 0); c.Children.Add(f); var m = new TranslateTransform(); f.RenderTransform = m;
            double s = (l + trou) / 26; var k = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever }; k.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero))); k.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(2)))); k.KeyFrames.Add(new LinearDoubleKeyFrame(-l - trou, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(2 + s)))); Timeline.SetDesiredFrameRate(k, 30); Action voir = delegate { m.BeginAnimation(TranslateTransform.XProperty, c.IsVisible ? k : null); }; c.IsVisibleChanged += delegate { voir(); }; if (c.IsVisible) voir(); // encoche fermee : rien ne defile dans le vide
        }
        async void Commander(string quoi, Sym signe) { try { if (signe != null) signe.Nom = morceau.Joue ? "lecture" : "pauselarge"; await Musique.Agir(quoi); await System.Threading.Tasks.Task.Delay(260); Ecouter(); } catch (Exception e) { Journal.Noter("encoche", e); } }

        // Le lecteur se deplie depuis la capsule : la petite pochette grandit jusqu'a sa place, et refait le chemin inverse.
        static void Glisser(FrameworkElement e, double dx, double dy, double s, bool aller, int ms)
        {
            var z = new ScaleTransform(); var t = new TranslateTransform(); var g = new TransformGroup(); g.Children.Add(z); g.Children.Add(t); e.RenderTransform = g; Func<double, double, DoubleAnimation> v = (a, b) => new DoubleAnimation(aller ? a : b, aller ? b : a, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new BackEase { Amplitude = aller ? .28 : Retour, EasingMode = EasingMode.EaseOut } };
            z.BeginAnimation(ScaleTransform.ScaleXProperty, v(s, 1)); z.BeginAnimation(ScaleTransform.ScaleYProperty, v(s, 1)); t.BeginAnimation(TranslateTransform.XProperty, v(dx, 0)); t.BeginAnimation(TranslateTransform.YProperty, v(dy, 0));
        }
        // Rien ne depasse de la capsule pendant qu'elle change de taille : le contenu est coupe a sa forme, au meme rythme.
        void Rogner(bool aller, int ms)
        {
            double l = ouvert.Width, h = ouvert.Height, c = Corps; if (double.IsNaN(l) || double.IsNaN(h)) return; Rect petit = new Rect((l - c) / 2, 0, c, H0), grand = new Rect(0, 0, l, h); var g = new RectangleGeometry(aller ? grand : petit, 26 * Z, 26 * Z); ouvert.Clip = g; var a = new RectAnimation(aller ? petit : grand, aller ? grand : petit, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new BackEase { Amplitude = aller ? .28 : Retour, EasingMode = EasingMode.EaseOut } }; if (aller) a.Completed += delegate { if (ouvert.Clip == g) ouvert.Clip = null; }; g.BeginAnimation(RectangleGeometry.RectProperty, a);
        }
        void Raccorder(bool aller, int ms)
        {
            double c = Corps, t = Math.Round(H0 * .64), g = -LO * Z / 2; Glisser(mPochette, (-c / 2 + 7 - g - 15.5 * Z) / Z, ((H0 - t) / 2 - 15.5 * Z) / Z, t / (48 * Z), aller, ms); Glisser(mVagues, (c / 2 - 19 - g - 241 * Z) / Z, (H0 / 2 - 5 - 34 * Z) / Z, 11 / (18 * Z), aller, ms);
        }
        void Deplier() { Voir(bref, 0); ouvert.RenderTransform = Transform.Identity; Voir(ouvert, 1); if (mPochette == null) return; Raccorder(true, 380); Eclore(mReste, 110, 190); }
        void Replier() { Voir(ouvert, 1); mReste.BeginAnimation(OpacityProperty, Ui.Anim(mReste.Opacity, 0, 90)); Raccorder(false, 400); }

        // Le minuteur, comme sur l'iPhone : pause et arret a gauche, le temps en grand a droite.
        void Rebours(Canvas c)
        {
            if (!Minuteur)
            {
                var lu = Mot(Derniere + ":00", 33, FontWeights.Normal, "#FF9F0A", 141); lu.FontFamily = Police.Titre; lu.TextAlignment = TextAlignment.Right; Poser(c, lu, 116, 59); var regle = new Reglette(247, Derniere) { Change = delegate(int m) { lu.Text = m + ":00"; } }; Poser(c, regle, 14, 15); Poser(c, Depart(regle, 104, 34, 13), 16, 63); return;
            }
            var p = Rond(suspendu > 0 ? "lecture" : "pause", "#FF9F0A", "#4DFF9F0A", 23); p.MouseLeftButtonUp += delegate { if (suspendu > 0) { finMinuteur = DateTime.Now.AddSeconds(suspendu); suspendu = 0; } else suspendu = Math.Max(1, (finMinuteur - DateTime.Now).TotalSeconds); Remplir(); }; Poser(c, p, 14, 25); var s = Rond("croix", "#FFFFFF", "#38FFFFFF", 23); s.MouseLeftButtonUp += delegate { Partir(0); Fermer(); }; Poser(c, s, 62, 25);
            var r = finMinuteur - DateTime.Now; compte = new Compteur(33, FontWeights.Normal, Dessin.B("#FF9F0A"), Police.Titre, Duree(r)); var l = Mot(r.TotalMinutes >= 60 ? "" : Tr._("Minuteur"), 11, FontWeights.Medium, "#FF9F0A", 0); l.VerticalAlignment = VerticalAlignment.Bottom; l.Margin = new Thickness(0, 0, 5, 7); var g = new StackPanel { Orientation = Orientation.Horizontal, FlowDirection = FlowDirection.LeftToRight, HorizontalAlignment = HorizontalAlignment.Right }; g.Children.Add(l); g.Children.Add(compte); Poser(c, new Grid { Width = 148, Height = 44, Children = { g } }, 109, 25); g.VerticalAlignment = VerticalAlignment.Center;
        }
        static Border Rond(string signe, string trait, string fond, double t) { var b = new Border { Width = 44, Height = 44, CornerRadius = new CornerRadius(22), Background = Dessin.B(fond), Child = new Sym(signe, t, Dessin.B(trait)) }; Ui.Grossir(b, b, 1.06); return b; }

        // Les etats de l'ilot pour l'apercu.
        static void DemontrerIle(Action<bool, Action<Encoche>> ajoute, Action<Encoche> joue)
        {
            foreach (var n in new[] { "", "petite", "grande" }) { string t = n == "" ? "moyenne" : n; ajoute(false, delegate(Encoche e) { Reglages.Provisoire("ilottaille", t); e.Relire(); e.Percer(false); e.Abreger(); }); ajoute(true, delegate(Encoche e) { joue(e); e.Abreger(); }); } Reglages.Provisoire("ilottaille", "moyenne");
            ajoute(false, delegate(Encoche e) { e.Percer(false); e.vert.Montrer(true, e.Ecart(0), false); }); ajoute(true, delegate(Encoche e) { joue(e); e.Abreger(); e.vert.Montrer(true, e.Ecart(0), false); e.orange.Montrer(true, e.Ecart(1), false); });
            ajoute(false, delegate(Encoche e) { e.dureeMinuteur = 900; e.finMinuteur = DateTime.Now.AddMinutes(12.2); e.Abreger(); }); ajoute(true, delegate(Encoche e) { joue(e); e.dureeMinuteur = 900; e.finMinuteur = DateTime.Now.AddMinutes(10); e.Abreger(); });
            ajoute(false, delegate(Encoche e) { e.Annoncer(null, Tr._("En charge"), Tr.Pour(86), "#30D158", true); }); ajoute(true, delegate(Encoche e) { e.Annoncer("ecouteurs", "Aurora Buds", Tr.Pour(80), "#30D158", false); });
            ajoute(false, delegate(Encoche e) { e.Niveau("hp", .5625, false); }); ajoute(true, delegate(Encoche e) { e.Niveau("soleil", .75, false); }); ajoute(false, delegate(Encoche e) { e.Niveau("hp", .3, true); }); ajoute(true, delegate(Encoche e) { e.Niveau("ecouteurs", .4, false); });
            ajoute(false, delegate(Encoche e) { joue(e); e.ligne = false; e.Ouvrir("accueil"); }); ajoute(true, delegate(Encoche e) { joue(e); e.Ouvrir("accueil"); }); ajoute(false, delegate(Encoche e) { e.dureeMinuteur = 900; e.finMinuteur = DateTime.Now.AddMinutes(12.2); e.Ouvrir("minuteur"); }); ajoute(true, delegate(Encoche e) { e.Ouvrir("minuteur"); });
            ajoute(false, delegate(Encoche e) { e.niveau = true; e.nv = .5625; e.nSigne.Montrer("hp", .5625, false); joue(e); e.Ouvrir("accueil"); }); ajoute(true, delegate(Encoche e) { e.Ouvrir("bluetooth"); }); ajoute(false, delegate(Encoche e) { e.Ouvrir("accueil"); }); ajoute(true, delegate(Encoche e) { e.Ouvrir("etagere"); }); DemontrerPont(ajoute); DemontrerAvis(ajoute);
        }
    }
}
