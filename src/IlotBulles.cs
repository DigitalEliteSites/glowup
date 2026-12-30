// GlowUp, Dynamic Island : les bulles qui se detachent sous l'ilot ouvert. Tout ce qu'il sait faire est la, a un clic : musique, recherche, minuteur, etagere, Bluetooth.
// Elles sortent du bas de l'ilot l'une apres l'autre et y rentrent quand il se referme ; le nom de celle qu'on survole s'affiche dessous, comme dans le Dock : rien ne bouge sous la souris. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace GlowUp
{
    partial class Encoche
    {
        class Bulle { public string Quoi; public Border Etui, Corps, Compte; public Grid Place; public string Titre; public readonly ScaleTransform Z = new ScaleTransform(1, 1); public readonly TranslateTransform T = new TranslateTransform(); public readonly ScaleTransform Loupe = new ScaleTransform(1, 1); }
        const double Jour = 7; // l'espace entre l'ilot et ses bulles, et entre deux bulles
        readonly StackPanel chapelet = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Visibility = Visibility.Collapsed };
        readonly Border pont = new Border { Background = Dessin.B("#01000000"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Visibility = Visibility.Collapsed }; // la souris passe de l'ilot aux bulles sans que rien ne se referme
        readonly TextBlock nomme = new TextBlock { FontSize = 11, FontWeight = FontWeights.Medium, Foreground = Brushes.White }; Border etiquette; readonly TranslateTransform lateral = new TranslateTransform();
        readonly TranslateTransform chute = new TranslateTransform(); readonly List<Bulle> bulles = new List<Bulle>(); bool semees; string moule;
        double Calibre { get { return 2 * Math.Round(17.2 * Z); } } double Chute { get { return Math.Round(T0 + HO * Z + Jour); } }

        void Fondre()
        {
            string m = Calibre + "|" + AvecBt + "|" + Pont.Actif; if (m == moule) return; moule = m; double t = Calibre; bulles.Clear(); chapelet.Children.Clear(); chapelet.RenderTransform = chute;
            if (etiquette == null) { var tg = new TransformGroup(); tg.Children.Add(chute); tg.Children.Add(lateral); etiquette = new Border { Background = Dessin.B("#EB000000"), CornerRadius = new CornerRadius(9), Padding = new Thickness(8, 2, 8, 3), Child = nomme, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false, Opacity = 0, RenderTransform = tg }; racine.Children.Add(etiquette); }
            etiquette.Margin = new Thickness(0, t + 8, 0, 0);
            foreach (var x in new[] { "accueil", "recherche", "minuteur", "etagere", "iphone", "bluetooth" })
            {
                if (x == "bluetooth" && !AvecBt || x == "iphone" && !Pont.Actif) continue; var b = new Bulle { Quoi = x, Place = new Grid { Width = t, Height = t } }; b.Corps = new Border { Width = t, Height = t, CornerRadius = new CornerRadius(t / 2), BorderBrush = lisere, BorderThickness = new Thickness(.8), Child = b.Place };
                b.Compte = new Border { Background = Dessin.B("#0A84FF"), CornerRadius = new CornerRadius(7), MinWidth = 14, Height = 14, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, -3, -3, 0), IsHitTestVisible = false, Visibility = Visibility.Collapsed, Child = new TextBlock { FontSize = 9.5, FontWeight = FontWeights.Bold, Foreground = Brushes.White, TextAlignment = TextAlignment.Center, Margin = new Thickness(3, 0, 3, 0) } };
                var g = new Grid { RenderTransform = b.Loupe, RenderTransformOrigin = new Point(.5, .35) }; g.Children.Add(b.Corps); g.Children.Add(b.Compte); var tr = new TransformGroup(); tr.Children.Add(b.Z); tr.Children.Add(b.T); b.Etui = new Border { Background = Dessin.B("#01000000"), Padding = new Thickness(Jour / 2, 0, Jour / 2, 5), Child = g, RenderTransform = tr, RenderTransformOrigin = new Point(.5, .5) }; Ui.Grossir(b.Etui, b.Place, 1.14);
                var q = b; b.Etui.MouseEnter += delegate { Nommer(q); Loucher(q); if (q.Quoi != onglet) q.Corps.Background = Dessin.B("#2C2C30"); }; b.Etui.MouseLeave += delegate { Nommer(null); Loucher(null); if (q.Quoi != onglet) q.Corps.Background = Brushes.Black; };
                b.Etui.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; if (!ouverte) return; if (q.Quoi == "recherche") Spotlight.Basculer(); else Aller(q.Quoi); }; if (x == "etagere" || x == "iphone") b.Etui.DragEnter += delegate(object o, DragEventArgs e) { if (!e.Data.GetDataPresent(DataFormats.FileDrop) || tire) return; e.Handled = true; depart.Stop(); Nommer(q); if (ouverte) Aller(q.Quoi); }; bulles.Add(b); chapelet.Children.Add(b.Etui);
            }
        }
        // La bulle visee grossit, ses voisines la suivent un peu : le geste du Dock, en petit.
        static readonly Brush lisere = Dessin.B("#1FFFFFFF"); static readonly Pen lisereF = new Pen(lisere, 1);
        void Loucher(Bulle v)
        {
            int n = v == null || !semees ? -9 : bulles.IndexOf(v); for (int i = 0; i < bulles.Count; i++) { int e = Math.Abs(i - n); double z = n < 0 ? 1 : e == 0 ? 1.18 : e == 1 ? 1.05 : 1; var a = new DoubleAnimation(z, TimeSpan.FromMilliseconds(n < 0 ? 240 : 380)) { EasingFunction = new Elan { Rebond = n < 0 ? 0 : .5 } }; bulles[i].Loupe.BeginAnimation(ScaleTransform.ScaleXProperty, a); bulles[i].Loupe.BeginAnimation(ScaleTransform.ScaleYProperty, a); }
        }
        void Nommer(Bulle b)
        {
            if (etiquette == null) return; if (b == null) { etiquette.BeginAnimation(OpacityProperty, Ui.Anim(etiquette.Opacity, 0, 140)); return; } if (!semees) return; nomme.Text = b.Titre; double x = (bulles.IndexOf(b) - (bulles.Count - 1) / 2.0) * (Calibre + Jour); bool la = etiquette.Opacity > .05; if (la) lateral.BeginAnimation(TranslateTransform.XProperty, Ui.Anim(lateral.X, x, 160)); else { lateral.BeginAnimation(TranslateTransform.XProperty, null); lateral.X = x; } etiquette.BeginAnimation(OpacityProperty, Ui.Anim(etiquette.Opacity, 1, 140));
        }
        // Celle du panneau affiche est blanche ; le minuteur qui tourne, le Bluetooth qui sert et l'etagere qui contient quelque chose se voient aussi.
        void Marquer()
        {
            foreach (var b in bulles)
            {
                bool actif = b.Quoi == onglet; string s = b.Quoi == "accueil" ? (morceau != null ? "note" : "maison") : b.Quoi == "recherche" ? "loupe" : b.Quoi == "etagere" ? "plateau" : b.Quoi == "iphone" ? "telephone" : b.Quoi, c = actif ? "#000000" : b.Quoi == "minuteur" && Minuteur ? "#FF9F0A" : b.Quoi == "bluetooth" && onde == true && Bt.Liste.Any(a => a.Connecte) ? "#409CFF" : "#FFFFFF";
                b.Place.Children.Clear(); b.Place.Children.Add(new Sym(s, Math.Round(Calibre * .5), Dessin.B(c))); b.Titre = b.Quoi == "accueil" ? (morceau != null ? Tr._("Musique") : Tr._("Aujourd’hui")) : b.Quoi == "recherche" ? Tr._("Rechercher") : b.Quoi == "minuteur" ? Tr._("Minuteur") : b.Quoi == "etagere" ? Tr._("Étagère") : b.Quoi == "iphone" ? "iPhone" : "Bluetooth";
                b.Corps.Background = actif ? Dessin.B("#F5F5F7") : b.Etui.IsMouseOver ? Dessin.B("#2C2C30") : Brushes.Black; int n = b.Quoi == "etagere" ? etagere.Count : b.Quoi == "iphone" ? Pont.Depots.Count(d => !d.Pris) : 0; b.Compte.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed; if (n > 0) ((TextBlock)b.Compte.Child).Text = n.ToString();
            }
        }
        static void Pousser(Animatable o, DependencyProperty p, double a, double b, int retard, int ms)
        {
            var k = new DoubleAnimationUsingKeyFrames(); k.KeyFrames.Add(new DiscreteDoubleKeyFrame(a, KeyTime.FromTimeSpan(TimeSpan.Zero))); k.KeyFrames.Add(new DiscreteDoubleKeyFrame(a, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(retard)))); k.KeyFrames.Add(new EasingDoubleKeyFrame(b, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(retard + ms))) { EasingFunction = new BackEase { Amplitude = .42, EasingMode = EasingMode.EaseOut } }); o.BeginAnimation(p, k);
        }
        void Semer(bool oui)
        {
            if (oui && !ile) return; if (oui == semees) { if (oui) Suivre(240); return; } semees = oui; seme = DateTime.Now; Couler(oui ? 760 : 240); if (oui) { Fondre(); Marquer(); chute.BeginAnimation(TranslateTransform.YProperty, null); chute.Y = Chute; Ponter(); chapelet.Visibility = pont.Visibility = Visibility.Visible; if (essai) return; } double milieu = (bulles.Count - 1) / 2.0, haut = -(Calibre + Jour + 5);
            for (int i = 0; i < bulles.Count; i++)
            {
                var b = bulles[i]; double cote = (milieu - i) * (Calibre + Jour); if (oui) { int r = 150 + (int)(Math.Abs(i - milieu) * 40); Pousser(b.T, TranslateTransform.XProperty, cote * .75, 0, r, 380); Pousser(b.T, TranslateTransform.YProperty, haut, 0, r, 380); Pousser(b.Z, ScaleTransform.ScaleXProperty, .4, 1, r, 340); Pousser(b.Z, ScaleTransform.ScaleYProperty, .4, 1, r, 340); Eclore(b.Etui, r, 90); continue; }
                b.T.BeginAnimation(TranslateTransform.XProperty, Ui.Anim(b.T.X, cote * .8, 220)); b.T.BeginAnimation(TranslateTransform.YProperty, Ui.Anim(b.T.Y, haut, 120)); b.Z.BeginAnimation(ScaleTransform.ScaleXProperty, Ui.Anim(b.Z.ScaleX, .4, 170)); b.Z.BeginAnimation(ScaleTransform.ScaleYProperty, Ui.Anim(b.Z.ScaleY, .4, 170)); b.Etui.BeginAnimation(OpacityProperty, Ui.Anim(b.Etui.Opacity, 0, 170));
            }
            if (oui) return; chute.BeginAnimation(TranslateTransform.YProperty, Ui.Anim(chute.Y, T0 + H0 / 2, 260)); if (etiquette != null) etiquette.BeginAnimation(OpacityProperty, Ui.Anim(etiquette.Opacity, 0, 60)); pont.Visibility = Visibility.Collapsed; var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) }; t.Tick += delegate { t.Stop(); if (!semees) chapelet.Visibility = Visibility.Collapsed; }; t.Start();
        }
        void Ranger() { semees = false; if (etiquette != null) Voir(etiquette, 0); chapelet.Visibility = pont.Visibility = Visibility.Collapsed; }
        void Ponter() { double y = Chute; pont.Margin = new Thickness(0, y - Jour - 3, 0, 0); pont.Height = Calibre + Jour + 9; pont.Width = bulles.Count * (Calibre + Jour) + 24; }
        // L'ilot change de taille : ses bulles restent accrochees dessous, et son contenu ne depasse jamais du noir.
        void Suivre(int ms)
        {
            if (!semees) return; Marquer(); Ponter(); chute.BeginAnimation(TranslateTransform.YProperty, Ui.Anim(chute.Y, Chute, ms));
        }
        void Cadrer(int ms)
        {
            double l = ouvert.Width, h = ouvert.Height, l0 = forme.L, h0 = forme.H; if (double.IsNaN(l) || double.IsNaN(h) || (Math.Abs(l - l0) < 1 && Math.Abs(h - h0) < 1)) return; var g = new RectangleGeometry(new Rect((l - l0) / 2, 0, l0, h0), 26 * Z, 26 * Z); ouvert.Clip = g; var a = new RectAnimation(new Rect((l - l0) / 2, 0, l0, h0), new Rect(0, 0, l, h), TimeSpan.FromMilliseconds(ms)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }; a.Completed += delegate { if (ouvert.Clip == g) ouvert.Clip = null; }; g.BeginAnimation(RectangleGeometry.RectProperty, a);
        }

        // La recherche demandee depuis l'ilot ouvert : il prend lui-meme la forme de la capsule de recherche, puis elle s'installe exactement a sa place.
        public bool Deplie { get { return ile && ouverte; } } public bool Tendue; public Size Allure { get { return new Size(forme.L, forme.H); } }
        public void Tendre()
        {
            Tendue = true; ouverte = false; cede = true; depart.Stop(); clos = DateTime.Now; rafraichir = null; ecoule = reste = null; rang = null; vu = null; Voir(bref, 0); Semer(false); Creuser(); ouvert.BeginAnimation(OpacityProperty, Ui.Anim(ouvert.Opacity, 0, 90)); Forme(Spotlight.CL, Spotlight.CH, 0, 0, 250, false);
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(262) }; t.Tick += delegate { t.Stop(); Tendue = false; if (ferme) return; ouvert.Visibility = Visibility.Collapsed; ouvert.Children.Clear(); mPochette = null; try { Spotlight.Basculer(); } catch (Exception e) { Journal.Noter("recherche", e); Relacher(); } }; t.Start();
        }

        // Rien ne joue : la date et le temps qu'il fait.
        void Aujourdhui(Canvas c)
        {
            var j = DateTime.Now; var s = Mot(j.ToString("dddd", Tr.C).ToUpper(Tr.C), 10.5, FontWeights.SemiBold, "#FF453A", 80); Poser(c, s, 20, 27); var n = Mot(j.Day.ToString(), 52, FontWeights.Light, "#FFFFFF", 84); n.FontFamily = Police.Titre; Poser(c, n, 17, 34); Poser(c, Mot(j.ToString("MMMM", Tr.C), 11.5, FontWeights.Medium, "#99FFFFFF", 80), 20, 106);
            Poser(c, new Rectangle { Width = 1, Height = 92, Fill = Dessin.B("#26FFFFFF") }, 102, 28); Meteo(Poser(c, new Canvas { Width = 146, Height = 110 }, 117, 25)); Relier(c);
        }
    }
}
