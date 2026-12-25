// GlowUp, la famille des horloges : grand cadran, cadran epure, heure en chiffres, fuseaux, volets et heure en lettres. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace GlowUp
{
    // Ce qu'elles ont en commun : l'heure de ce PC ou celle d'une ville, et un reveil a la seconde ou a la minute juste.
    abstract class WHeure : Module
    {
        DispatcherTimer t; int minute = -1; protected virtual bool Secondes { get { return false; } } protected override string Accent { get { return "#FF9F0A"; } }
        protected string Ville { get { return F.Option.Length > 0 ? F.Option.Split(';')[0] : null; } }
        protected DateTime Ici { get { var n = Essai ? DateTime.Today.AddHours(10).AddMinutes(9).AddSeconds(35) : DateTime.Now; if (F.Option.Length == 0) return n; try { return TimeZoneInfo.ConvertTime(n, TimeZoneInfo.FindSystemTimeZoneById(F.Option.Split(';')[1])); } catch (Exception e) { Journal.Noter("horloge", e.Message); F.Option = ""; return n; } } }
        protected string Jour(string fr, string en) { var a = Ici; return Tr.C.TextInfo.ToTitleCase(a.ToString(Tr.Francais ? fr : en, Tr.C)).Replace(".", ""); }
        public override Action Clic { get { return delegate { Barre.Ouvrir("ms-clock:"); }; } }
        public override void Battre(bool m) { if (t == null && !Essai) { t = new DispatcherTimer(DispatcherPriority.Background); t.Tick += delegate { t.Stop(); if (Ferme) return; if (!Barre.Cachee) Suivre(); Armer(); }; Armer(); } if (m) Suivre(); }
        void Armer() { var n = DateTime.Now; t.Interval = TimeSpan.FromMilliseconds(Secondes ? 1008 - n.Millisecond : 60010 - n.Second * 1000 - n.Millisecond); t.Start(); }
        void Suivre() { var n = Ici; if (n.Minute != minute) { minute = n.Minute; Minute(); } if (Secondes) Seconde(n); }
        protected virtual void Minute() { Repasser(); } protected virtual void Seconde(DateTime n) { }
        public override IEnumerable<Article> Options()
        {
            yield return Article.Choix(Tr._("Heure de ce PC"), F.Option.Length == 0, delegate { minute = -1; Changer(""); }); yield return Article.De(Tr._("Choisir une ville…"), delegate { Villes.Demander(Tr._("Ville pour l’horloge"), Ville ?? "", delegate(Dictionary<string, object> v) { minute = -1; Changer(((string)v["name"]).Replace(";", " ") + ";" + Villes.Fuseau((string)v["timezone"])); }); });
        }
        // Une aiguille qui part du centre ; la tige est fine, le corps epais, comme sur les montres d'Apple.
        protected RotateTransform Aiguille(double c, double l, double e, double tige, double a, Brush b)
        {
            var r = new RotateTransform(a, c, c); if (tige > 0) C.Children.Add(new Line { X1 = c, Y1 = c, X2 = c, Y2 = c - tige - 2, Stroke = b, StrokeThickness = e * .42, RenderTransform = r }); C.Children.Add(new Line { X1 = c, Y1 = c - tige, X2 = c, Y2 = c - l, Stroke = b, StrokeThickness = e, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, RenderTransform = r }); return r;
        }
        protected RotateTransform Trotteuse(double c, double l, double k, double a)
        {
            var o = Propre("#FF9F0A"); var r = new RotateTransform(a, c, c); C.Children.Add(new Line { X1 = c, Y1 = c + 11 * k, X2 = c, Y2 = c - l, Stroke = o, StrokeThickness = 1.5 * k, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, RenderTransform = r }); Rond(c, 3.4 * k, o); Rond(c, 1.4 * k, T.Fond is SolidColorBrush ? Brushes.White : T.Fond); return r;
        }
        void Rond(double c, double r, Brush b) { Poser(new Ellipse { Width = 2 * r, Height = 2 * r, Fill = b }, c - r, c - r); }
    }

    // Le cadran occupe toute la carte : graduations le long du bord, douze chiffres, trotteuse.
    class WCadran : WHeure
    {
        RotateTransform sec; protected override bool Secondes { get { return true; } } protected override void Seconde(DateTime n) { if (sec != null) sec.Angle = n.Second * 6; }
        // Distance du centre au bord d'un carre aux coins ronds, dans la direction a.
        static double Bord(double a, double demi) { return demi / Math.Pow(Math.Pow(Math.Abs(Math.Sin(a)), 7) + Math.Pow(Math.Abs(Math.Cos(a)), 7), 1.0 / 7); }
        protected override void Dessiner()
        {
            double k = L / 155, c = L / 2; var n = Ici; var g = new StreamGeometry(); var h = new StreamGeometry(); using (var x = g.Open()) using (var y = h.Open()) for (int i = 0; i < 60; i++)
            {
                double a = i * Math.PI / 30, s = Math.Sin(a), o = -Math.Cos(a), r = Bord(a, 68 * k), q = r - (i % 5 == 0 ? 7 : 5) * k; var z = i % 5 == 0 ? y : x; z.BeginFigure(new Point(c + s * r, c + o * r), false, false); z.LineTo(new Point(c + s * q, c + o * q), true, false);
            }
            g.Freeze(); h.Freeze(); C.Children.Add(new Path { Data = g, Stroke = T.Encre, StrokeThickness = 1.1 * k, Opacity = .34 }); C.Children.Add(new Path { Data = h, Stroke = T.Encre, StrokeThickness = 2 * k, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Opacity = .85 });
            for (int i = 1; i <= 12; i++) { double a = i * Math.PI / 6, r = Bord(a, 51 * k); if (i % 3 != 0) r *= .97; var m = Mot(i.ToString(), 15.5 * k, FontWeights.SemiBold, 1, 30 * k, TextAlignment.Center); m.FontFamily = Police.Titre; Poser(m, c + Math.Sin(a) * r - 15 * k, c - Math.Cos(a) * r - 9.4 * k); }
            if (Ville != null) { var v = Mot(Ville.ToUpper(Tr.C), 8.2 * k, FontWeights.SemiBold, .6, 70 * k, TextAlignment.Center); Poser(v, c - 35 * k, c + 17 * k); }
            Aiguille(c, 31 * k, 5.4 * k, 9 * k, (n.Hour % 12 + n.Minute / 60.0) * 30, T.Encre); Aiguille(c, 49 * k, 5.4 * k, 9 * k, n.Minute * 6, T.Encre); sec = Trotteuse(c, 56 * k, k, n.Second * 6);
        }
    }

    // Des batons, une date dans son guichet, et rien de plus.
    class WEpure : WHeure
    {
        RotateTransform sec; protected override bool Secondes { get { return true; } } protected override void Seconde(DateTime n) { if (sec != null) sec.Angle = n.Second * 6; } protected override string[] Palette() { return new[] { "#29324A", "#0D1018", "#FFFFFF", "#FF9F0A" }; }
        protected override void Dessiner()
        {
            double k = L / 155, c = L / 2; var n = Ici; for (int i = 0; i < 12; i++) { bool q = i % 3 == 0; if (i == 3) continue; double a = i * 30; C.Children.Add(new Line { X1 = c, Y1 = c - 62 * k, X2 = c, Y2 = c - (q ? 47 : 53) * k, Stroke = T.Encre, Opacity = q ? 1 : .55, StrokeThickness = (q ? 4.2 : 2.6) * k, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, RenderTransform = new RotateTransform(a, c, c) }); }
            var d = Mot(n.Day.ToString(), 13 * k, FontWeights.SemiBold, 1, 24 * k, TextAlignment.Center); d.Foreground = T.Accent; d.FontFamily = Police.Titre; Poser(d, c + 42 * k, c - 8 * k); if (Ville != null) Poser(Mot(Ville, 9 * k, FontWeights.SemiBold, .65, 80 * k, TextAlignment.Center), c - 40 * k, c + 21 * k);
            Aiguille(c, 33 * k, 6.4 * k, 0, (n.Hour % 12 + n.Minute / 60.0) * 30, T.Encre); Aiguille(c, 54 * k, 4.6 * k, 0, n.Minute * 6, T.Encre); sec = Trotteuse(c, 60 * k, k, n.Second * 6);
        }
    }

    // L'heure en grand. Le fond suit le ciel : nuit, aube, jour, soir.
    class WChiffres : WHeure
    {
        int teinte = -1; static int Moment(int h) { return h < 6 || h >= 21 ? 0 : h < 9 ? 1 : h < 17 ? 2 : 3; }
        protected override string[] Palette() { teinte = Moment(Ici.Hour); return teinte == 0 ? new[] { "#111A3D", "#2E2A5E", "#FFFFFF", "#B9C2FF" } : teinte == 1 ? new[] { "#4C6FB8", "#F0A07A", "#FFFFFF", "#FFF1E2" } : teinte == 2 ? new[] { "#1E78D6", "#5FB4EE", "#FFFFFF", "#E6F5FF" } : new[] { "#4A3A8C", "#EE7B5B", "#FFFFFF", "#FFE9D6" }; }
        protected override void Minute() { if (teinte != Moment(Ici.Hour)) Refaire(); else Repasser(); }
        protected override void Dessiner()
        {
            var n = Ici; bool g = !Petit; var v = Mot(Ville ?? Jour("dddd", "dddd"), g ? 14 : 13, FontWeights.SemiBold, 1, L - 36, TextAlignment.Left); v.Foreground = T.Accent; Poser(v, g ? 20 : 18, g ? 15 : 16); string h = Tr.Francais ? n.ToString("HH:mm") : n.ToString("t", Tr.C).Split(' ')[0];
            var t = Mot(h, g ? 88 : 48, g ? FontWeights.Medium : FontWeights.SemiBold, 1); t.FontFamily = Police.Titre; Poser(t, g ? 16 : 16, g ? 24 : 44); Poser(Mot(Ville != null ? Jour("ddd d MMMM", "ddd, MMM d") : Jour("d MMMM", "MMMM d"), g ? 13 : 12, FontWeights.Medium, .85, L - 36, TextAlignment.Left), g ? 20 : 18, g ? 125 : 118);
        }
    }

    // Quatre villes en liste, l'heure a droite.
    class WFuseaux : WHorloges
    {
        protected override int Vues { get { return 1; } }
        protected override void Dessiner()
        {
            var l = Lieux(); var ici = DateTime.Now; for (int i = 0; i < 4; i++)
            {
                double y = 11 + i * 34; var t = TimeZoneInfo.ConvertTime(ici, TimeZoneInfo.FindSystemTimeZoneById(l[i][1])); int d = (t.Date - ici.Date).Days, k = (int)Math.Round((t - ici).TotalHours); bool jour = t.Hour >= 7 && t.Hour < 20; if (i > 0) Poser(new Border { Width = 286, Height = 1, Background = T.Trait, Opacity = .7 }, 18, y - 1.5);
                bool peint = T.Genre == "couleur" || T.Genre == "sombre"; Poser(new Sym(jour ? "soleil" : "lune", 15, peint ? Dessin.B(jour ? "#FF9F0A" : "#7D7AFF") : T.Encre), 18, y + 8); Poser(Mot(l[i][0], 13.5, FontWeights.SemiBold, 1, 120, TextAlignment.Left), 41, y + 6); Poser(Mot((d == 0 ? Tr._("Aujourd’hui") : d > 0 ? Tr._("Demain") : Tr._("Hier")) + (k == 0 ? "" : ", " + (k > 0 ? "+" : "−") + Math.Abs(k) + " h"), 10.5, FontWeights.Medium, .55, 90, TextAlignment.Right), 138, y + 8.5);
                var h = Mot(Tr.Francais ? t.ToString("HH:mm") : t.ToString("t", Tr.C), Tr.Francais ? 21 : 17, FontWeights.SemiBold, 1, 74, TextAlignment.Right); h.FontFamily = Police.Titre; Poser(h, 230, y + (Tr.Francais ? 1.5 : 4));
            }
        }
    }

    // Deux volets qui basculent a chaque minute, comme les vieux reveils.
    class WVolets : WHeure
    {
        class Carte : Grid
        {
            readonly double l, h, taille; readonly Brush encre, haut, bas; string dit; readonly Border[] moities = new Border[4]; // haut neuf, bas ancien, haut qui tombe, bas qui arrive
            public Carte(double large, double haute, double corps, Brush e, Brush a, Brush b) { l = large; h = haute; taille = corps; encre = e; haut = a; bas = b; Width = l; Height = h; HorizontalAlignment = HorizontalAlignment.Left; VerticalAlignment = VerticalAlignment.Top; }
            Border Moitie(string t, bool enHaut)
            {
                double r = h * .13, m = h / 2 - .75; var c = new Canvas { Width = l, Height = m, ClipToBounds = true }; var x = new TextBlock { Text = t, FontFamily = Police.Titre, FontWeight = FontWeights.SemiBold, FontSize = taille, Foreground = encre, Width = l, TextAlignment = TextAlignment.Center }; x.Measure(new Size(l, 400)); Canvas.SetTop(x, (h - x.DesiredSize.Height) / 2 - (enHaut ? 0 : h / 2 + .75)); c.Children.Add(x);
                return new Border { Width = l, Height = m, CornerRadius = enHaut ? new CornerRadius(r, r, 0, 0) : new CornerRadius(0, 0, r, r), Background = enHaut ? haut : bas, Child = c, VerticalAlignment = enHaut ? VerticalAlignment.Top : VerticalAlignment.Bottom, RenderTransformOrigin = new Point(.5, enHaut ? 1 : 0), RenderTransform = new ScaleTransform(1, 1) };
            }
            public void Montrer(string t, bool anime)
            {
                if (t == dit) return; string avant = dit; dit = t; Children.Clear(); Children.Add(Moitie(t, true)); if (!anime || avant == null) { Children.Add(Moitie(t, false)); return; } Children.Add(Moitie(avant, false)); var a = Moitie(avant, true); var b = Moitie(t, false); ((ScaleTransform)b.RenderTransform).ScaleY = 0; Children.Add(b); Children.Add(a);
                var chute = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(230)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn } }; chute.Completed += delegate { Children.Remove(a); var pose = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260)) { EasingFunction = new BounceEase { Bounces = 1, Bounciness = 6, EasingMode = EasingMode.EaseOut } }; ((ScaleTransform)b.RenderTransform).BeginAnimation(ScaleTransform.ScaleYProperty, pose); }; ((ScaleTransform)a.RenderTransform).BeginAnimation(ScaleTransform.ScaleYProperty, chute);
            }
        }
        Carte heure, minutes; TextBlock jour; protected override string[] Palette() { return new[] { "#1D1D20", "#0A0A0B", "#F5F5F7", "#FF9F0A" }; }
        protected override void Minute() { if (heure == null || jour == null) { Repasser(); return; } Lire(true); }
        void Lire(bool anime) { var n = Ici; heure.Montrer(Tr.Francais ? n.ToString("HH") : (n.ToString("t", Tr.C).Split(':')[0]), anime); minutes.Montrer(n.ToString("mm"), anime); jour.Text = (Ville != null ? Ville + " · " : "") + (Petit || Ville != null ? Jour("ddd d MMM", "ddd, MMM d") : Jour("dddd d MMMM", "dddd, MMMM d")); }
        protected override void Dessiner()
        {
            bool peint = T.Genre == "couleur" || T.Genre == "sombre"; Brush a = peint ? Theme.Pente(Dessin.C("#3E3E44"), Dessin.C("#303035")) : T.Trait, b = peint ? Theme.Pente(Dessin.C("#2B2B30"), Dessin.C("#222226")) : T.Trait; double l = Petit ? 62 : 138, h = Petit ? 84 : 104, y = Petit ? 21 : 13, e = Petit ? 7 : 10, x = (L - 2 * l - e) / 2, t = Petit ? 45 : 82;
            heure = Poser(new Carte(l, h, t, T.Encre, a, b), x, y); minutes = Poser(new Carte(l, h, t, T.Encre, a, b), x + l + e, y); jour = Poser(Mot("", Petit ? 11.5 : 13, FontWeights.SemiBold, .75, L - 24, TextAlignment.Center), 12, Petit ? 117 : 126); Lire(false);
        }
    }

    // L'heure ecrite en toutes lettres.
    class WLettres : WHeure
    {
        protected override string[] Palette() { return new[] { "#F6E9DA", "#EBD3BB", "#3A2A1E", "#C2552D" }; }
        static readonly string[] fr = "zéro,une,deux,trois,quatre,cinq,six,sept,huit,neuf,dix,onze,douze,treize,quatorze,quinze,seize,dix-sept,dix-huit,dix-neuf,vingt".Split(','), dizFr = { "", "", "vingt", "trente", "quarante", "cinquante" }, en = "zero,one,two,three,four,five,six,seven,eight,nine,ten,eleven,twelve,thirteen,fourteen,fifteen,sixteen,seventeen,eighteen,nineteen,twenty".Split(','), dizEn = { "", "", "twenty", "thirty", "forty", "fifty" };
        static string Dire(int n) { var u = Tr.Francais ? fr : en; if (n <= 20) return u[n]; string d = (Tr.Francais ? dizFr : dizEn)[n / 10]; return n % 10 == 0 ? d : d + (Tr.Francais && n % 10 == 1 ? " et " : "-") + u[n % 10]; }
        static string Maj(string s) { return char.ToUpper(s[0]) + s.Substring(1); }
        public static string[] Phrase(int h, int m)
        {
            if (Tr.Francais) return new[] { h == 0 ? "Minuit" : h == 12 ? "Midi" : Maj(Dire(h)) + (h == 1 ? " heure" : " heures"), m == 0 ? "" : m == 15 ? "et quart" : m == 30 ? (h % 12 == 0 ? "et demi" : "et demie") : Dire(m) };
            if (m == 0) return new[] { h == 0 ? "Midnight" : h == 12 ? "Noon" : Maj(Dire((h + 11) % 12 + 1)), h % 12 == 0 ? "" : "o’clock" }; return new[] { Maj(Dire((h + 11) % 12 + 1)), m == 15 ? "fifteen" : (m < 10 ? "oh " : "") + Dire(m) };
        }
        protected override void Dessiner()
        {
            var n = Ici; var p = Phrase(n.Hour, n.Minute); double s = Petit ? 23 : 37, x = Petit ? 17 : 21, l = L - x - 10; var a = Mot(Tr._("Il est"), Petit ? 12 : 13, FontWeights.SemiBold, .6); Poser(a, x, Petit ? 15 : 17); var pile = new StackPanel { Width = l }; double haut = Petit ? 34 : 38;
            for (int i = 0; i < 2; i++) { if (p[i].Length == 0) continue; var m = Mot(p[i], s, FontWeights.Bold, 1); m.FontFamily = Police.Titre; m.TextTrimming = TextTrimming.None; m.TextWrapping = Petit ? TextWrapping.Wrap : TextWrapping.NoWrap; m.LineHeight = s * 1.1; m.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; if (i == 1) m.Foreground = T.Accent; if (!Petit) { m.Measure(new Size(999, 99)); if (m.DesiredSize.Width > l) { m.FontSize = Math.Floor(s * l / m.DesiredSize.Width); } } pile.Children.Add(m); }
            pile.Measure(new Size(l, 400)); double place = H - haut - (Petit ? 12 : 34); if (pile.DesiredSize.Height > place) pile.LayoutTransform = new ScaleTransform(place / pile.DesiredSize.Height, place / pile.DesiredSize.Height); Poser(pile, x, haut);
            if (!Petit) Poser(Mot((Ville != null ? Ville + " · " : "") + Jour("dddd d MMMM", "dddd, MMMM d"), 12.5, FontWeights.SemiBold, .6, l, TextAlignment.Left), x, 124);
        }
    }
}
