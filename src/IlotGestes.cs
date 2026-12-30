// GlowUp, Dynamic Island et encoche : elle reagit a la souris. Elle gonfle quand on arrive, se tend quand on la tire (un geste vers la gauche : morceau suivant, vers la droite : precedent),
// ses bulles tiennent a elle par un col liquide qui s'amincit et casse, et le minuteur a sa petite capsule a cote. Tout est noir uni : de simples courbes, pas de nuanceur. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace GlowUp
{
    // Le col entre deux ronds noirs, comme entre deux gouttes. « v » : sa force, de 0 (casse) a .5 (soudes).
    class Col
    {
        public double X1, Y1, R1, X2, Y2, R2, V;
        public void Dessiner(DrawingContext d, Brush b)
        {
            var c1 = new Point(X1, Y1); var c2 = new Point(X2, Y2); var e = c2 - c1; double t = e.Length; if (V < .05 || R1 < 1 || R2 < 1 || t < .5 || t <= Math.Abs(R1 - R2)) return; double u1 = 0, u2 = 0; if (t < R1 + R2) { u1 = Math.Acos(Borner((R1 * R1 + t * t - R2 * R2) / (2 * R1 * t))); u2 = Math.Acos(Borner((R2 * R2 + t * t - R1 * R1) / (2 * R2 * t))); }
            double a = Math.Atan2(e.Y, e.X), z = Math.Acos(Borner((R1 - R2) / t)), a1 = a + u1 + (z - u1) * V, b1 = a - u1 - (z - u1) * V, a2 = a + Math.PI - u2 - (Math.PI - u2 - z) * V, b2 = a - Math.PI + u2 + (Math.PI - u2 - z) * V; Point p1 = c1 + D(a1, R1), q1 = c1 + D(b1, R1), p2 = c2 + D(a2, R2), q2 = c2 + D(b2, R2); double k = Math.Min(V * 2.4, (p1 - p2).Length / (R1 + R2)) * Math.Min(1, t * 2 / (R1 + R2)), h1 = R1 * k, h2 = R2 * k; var g = new StreamGeometry();
            using (var x = g.Open()) { x.BeginFigure(p1, true, true); x.BezierTo(p1 + D(a1 - Math.PI / 2, h1), p2 + D(a2 + Math.PI / 2, h2), p2, true, true); x.LineTo(c2, true, true); x.LineTo(q2, true, true); x.BezierTo(q2 + D(b2 - Math.PI / 2, h2), q1 + D(b1 + Math.PI / 2, h1), q1, true, true); x.LineTo(c1, true, true); } g.Freeze(); d.DrawGeometry(b, null, g);
        }
        static Vector D(double a, double r) { return new Vector(Math.Cos(a) * r, Math.Sin(a) * r); } static double Borner(double v) { return Math.Max(-1, Math.Min(1, v)); }
    }

    // Un compte a rebours dont seul le chiffre qui change roule. Tous les chiffres ont la meme largeur : rien ne tremble.
    class Compteur : StackPanel
    {
        readonly double taille, large, haut; readonly FontWeight poids; readonly Brush encre; readonly FontFamily police; string texte = "";
        public Compteur(double taille, FontWeight poids, Brush encre, FontFamily police, string t)
        {
            this.taille = taille; this.poids = poids; this.encre = encre; this.police = police; Orientation = Orientation.Horizontal; for (int i = 0; i < 10; i++) { var s = Lettre((char)('0' + i)).DesiredSize; large = Math.Max(large, s.Width); haut = Math.Max(haut, s.Height); } Text = t;
        }
        TextBlock Lettre(char c) { var b = new TextBlock { Text = c.ToString(), FontSize = taille, FontWeight = poids, Foreground = encre, FontFamily = police, HorizontalAlignment = HorizontalAlignment.Center }; b.Measure(new Size(999, 999)); return b; }
        public string Text
        {
            get { return texte; }
            set
            {
                if (value == texte) return; var avant = texte; texte = value; if (avant.Length != value.Length) { Children.Clear(); foreach (char c in value) { var g = new Grid { Height = haut, ClipToBounds = true }; if (char.IsDigit(c)) g.Width = large; g.Children.Add(Lettre(c)); Children.Add(g); } return; }
                for (int i = 0; i < value.Length; i++) if (value[i] != avant[i]) { var g = (Grid)Children[i]; if (!IsVisible) { g.Children.Clear(); g.Children.Add(Lettre(value[i])); continue; } while (g.Children.Count > 1) g.Children.RemoveAt(0); var a = (TextBlock)g.Children[0]; var n = Lettre(value[i]); g.Children.Add(n); Rouler(a, 0, -haut * .7, 0, delegate { g.Children.Remove(a); }); Rouler(n, haut * .7, 0, 1, null); }
            }
        }
        static void Rouler(TextBlock t, double de, double a, double o, Action fin) { var m = new TranslateTransform(); t.RenderTransform = m; var d = Ui.Anim(de, a, 300); if (fin != null) d.Completed += delegate { fin(); }; m.BeginAnimation(TranslateTransform.YProperty, d); t.BeginAnimation(OpacityProperty, Ui.Anim(1 - o, o, 240)); }
    }

    partial class Encoche
    {
        // --- le col liquide : pendant un mouvement seulement ---
        DateTime colDebut, colFin; bool colMarche, colSort; readonly TranslateTransform bT = new TranslateTransform(); readonly ScaleTransform bZ = new ScaleTransform(1, 1); DateTime seme;
        static double Pente(double t, double a, double b) { t = Math.Max(0, Math.Min(1, (t - a) / (b - a))); return t * t * (3 - 2 * t); }
        void Couler(double ms) { if (essai || !ile && bulle.Visibility != Visibility.Visible) return; var f = DateTime.Now.AddMilliseconds(ms); if (f > colFin) colFin = f; if (colMarche) { return; } colMarche = true; CompositionTarget.Rendering += Couler; }
        void Couler(object o, EventArgs e)
        {
            var n = DateTime.Now; bool fini = n > colFin || ferme; var l = new List<Col>(); double m = racine.ActualWidth / 2;
            if (bullee || bulle.Visibility == Visibility.Visible) { double r = bH / 2, w = bulle.ActualWidth > 0 ? bulle.ActualWidth : bL, bord = forme.X + forme.L / 2; bT.X = bord + forme.G + w / 2; double t = (n - colDebut).TotalMilliseconds, v = colSort ? 1 - Pente(t, 190, 430) : Pente(t, 0, 60); if (!fini && v > 0 && ile) { double q = Math.Min(forme.H, forme.L) / 2; l.Add(new Col { X1 = m + bord - q, Y1 = T0 + forme.H / 2, R1 = q, X2 = m + bT.X - (w / 2 - r) * bZ.ScaleX, Y2 = T0 + r, R2 = r * bZ.ScaleX, V = .5 * v }); } }
            if (!fini && chapelet.Visibility == Visibility.Visible) { double t = (n - seme).TotalMilliseconds, mi = (bulles.Count - 1) / 2.0, bas = T0 + forme.H; for (int i = 0; i < bulles.Count; i++) { var b = bulles[i]; double d = semees ? 150 + Math.Abs(i - mi) * 40 : 0, v = semees ? (t < d ? 0 : 1 - Pente(t - d, 130, 330)) : Pente(t, 0, 40), r = Calibre / 2 * b.Z.ScaleX, x = m + (i - mi) * (Calibre + Jour) + b.T.X, y = chute.Y + Calibre / 2 + b.T.Y; if (v > 0 && y + r > bas - 2) l.Add(new Col { X1 = Math.Max(m - forme.L / 2 + r, Math.Min(m + forme.L / 2 - r, x)), Y1 = bas - r * 1.02, R1 = r, X2 = x, Y2 = y, R2 = r, V = .46 * v }); } }
            bool avait = forme.Cols != null && forme.Cols.Count > 0; forme.Cols = l; if (avait || l.Count > 0) forme.InvalidateVisual(); if (!fini) return; colMarche = false; CompositionTarget.Rendering -= Couler;
        }

        // Le minuteur a sa place a lui, a cote : une petite capsule qui se detache du flanc, comme sur l'iPhone. Il ne prend jamais celle de la musique ni de l'ilot. Au repos, l'anneau seul ; sous la souris, les chiffres sortent ; un clic l'ouvre.
        Grid bAnneau; Compteur bCompte; double bL; bool devoile; readonly DispatcherTimer retrait = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(260) }; bool Temps { get { return Reglages.Lire("minuteurtemps"); } } double bH { get { return ile ? H0 : H0 - 4; } } double Fente { get { return ile ? 5 : 8; } }
        public double Cote { get { return Minuteur ? Fente + bH + (!Temps ? 0 : Restant.Length > 5 ? 62 : 46) : 0; } } // la place gardee a droite, chiffres sortis
        void Buller()
        {
            bool oui = Minuteur && !ouverte && !niveau && !cede && annonce == null && !Transfere; if (oui)
            {
                double d = bH - 9; if (cercle == null)
                {
                    var tg = new TransformGroup(); tg.Children.Add(bZ); tg.Children.Add(bT); bulle.RenderTransformOrigin = new Point(.5, .5); bulle.RenderTransform = tg; cercle = new System.Windows.Shapes.Path { Stroke = Dessin.B("#FF9F0A"), StrokeThickness = 2.2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, IsHitTestVisible = false };
                }
                if (cercle.Parent != null) ((Canvas)cercle.Parent).Children.Remove(cercle); bulle.Children.Clear(); bulle.Children.Add(new Border { Background = Brushes.Black, CornerRadius = new CornerRadius(bH / 2) }); bAnneau = new Grid { IsHitTestVisible = false, ClipToBounds = true }; bulle.Children.Add(bAnneau); bAnneau.Children.Add(new System.Windows.Shapes.Ellipse { Width = d, Height = d, Stroke = Dessin.B("#4DFF9F0A"), StrokeThickness = 2.2, Margin = new Thickness(4.5, 0, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center }); var v = new Canvas(); v.Children.Add(cercle); bAnneau.Children.Add(v);
                bCompte = null; devoile = devoile && Temps && bulle.IsMouseOver; if (devoile) Chiffrer();
                bulle.Height = bH; bulle.Margin = new Thickness(0, ile ? T0 : 2, 0, 0); bL = Mesurer(); bulle.BeginAnimation(WidthProperty, null); bulle.Width = bL; Cerner();
            }
            else devoile = false;
            if (oui == bullee) { if (oui) { if (essai) Figer(); else Couler(450); } return; } bullee = oui; if (oui) bulle.Visibility = Visibility.Visible; if (essai) { Figer(); bulle.Visibility = oui ? Visibility.Visible : Visibility.Collapsed; return; } Detacher(oui, null);
        }
        string Restant { get { return Duree((finMinuteur - DateTime.Now).Add(TimeSpan.FromSeconds(.9))); } }
        void Chiffrer() { bCompte = new Compteur(ile ? 11.5 : 11, FontWeights.SemiBold, Dessin.B("#FF9F0A"), Police.Texte, Restant) { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(bH + .5, 0, 0, 1) }; bAnneau.Children.Add(bCompte); }
        // La souris arrive : la capsule s'allonge vers la droite et le temps apparait ; elle part : il ne reste que l'anneau.
        void Devoiler(bool oui)
        {
            if (oui == devoile || bAnneau == null || oui && (!bullee || !Temps)) return; devoile = oui; var vieux = bCompte; var g = bAnneau; bCompte = null;
            if (oui) { if (vieux != null) g.Children.Remove(vieux); Chiffrer(); bCompte.Opacity = 0; var a = Ui.Anim(0, 1, 200); a.BeginTime = TimeSpan.FromMilliseconds(80); bCompte.BeginAnimation(OpacityProperty, a); } else if (vieux != null) { var a = Ui.Anim(vieux.Opacity, 0, 110); a.Completed += delegate { g.Children.Remove(vieux); }; vieux.BeginAnimation(OpacityProperty, a); }
            bL = Mesurer(); bulle.BeginAnimation(WidthProperty, new DoubleAnimation(bulle.ActualWidth, bL, TimeSpan.FromMilliseconds(oui ? 460 : 280)) { EasingFunction = oui ? (IEasingFunction)new Elan { Rebond = .4 } : new CubicEase { EasingMode = EasingMode.EaseInOut } }); Couler(oui ? 520 : 340);
        }
        double Mesurer() { if (bCompte == null) return bH; bCompte.Measure(new Size(999, 999)); return Math.Ceiling(bCompte.DesiredSize.Width + 8.5); }
        // Chaque seconde : le temps qui roule, l'anneau qui se vide ; « 9:59 » apres « 10:00 » : la capsule se resserre.
        void Compter() { Cerner(); if (bCompte == null) return; bCompte.Text = Restant; double l = Mesurer(); if (Math.Abs(l - bL) < .5) return; bL = l; bulle.BeginAnimation(WidthProperty, Ui.Anim(bulle.ActualWidth, l, 240)); Couler(320); }
        void Figer() { forme.G = Fente; bT.X = Corps / 2 + Fente + bL / 2; }
        // Elle sort du flanc, le col s'etire puis casse ; en rentrant elle s'y refond.
        void Detacher(bool sort, Action fin)
        {
            colDebut = DateTime.Now; colSort = sort; var a = new DoubleAnimation(sort ? -bL : forme.G, sort ? Fente : -bL - 1, TimeSpan.FromMilliseconds(sort ? 640 : 190)) { EasingFunction = sort ? (IEasingFunction)new Elan { Rebond = .62 } : new CubicEase { EasingMode = EasingMode.EaseIn } }; a.Completed += delegate { if (!sort && !bullee) bulle.Visibility = Visibility.Collapsed; if (fin != null) fin(); }; forme.BeginAnimation(Decoupe.GProperty, a);
            var z = Ui.Anim(sort ? .62 : 1, sort ? 1 : .8, sort ? 360 : 190); bZ.BeginAnimation(ScaleTransform.ScaleXProperty, z); bZ.BeginAnimation(ScaleTransform.ScaleYProperty, z); if (sort && bAnneau != null) Nettoyer(bAnneau, 150, 220, 6); Couler(sort ? 760 : 260);
        }

        // --- la souris sur l'ilot ferme : il gonfle, penche un peu vers elle, et se tend quand on le tire ---
        readonly TranslateTransform rT = new TranslateTransform(); readonly ScaleTransform rZ = new ScaleTransform(1, 1); bool gonfle, appuye, glisse, regle; double deX, tireX; BlurEffect voileR; DateTime attend = DateTime.MinValue;
        bool Calme_ { get { return !ouverte && !cede && !niveau && !ferme; } }
        void Sentir()
        {
            var g = new TransformGroup(); g.Children.Add(rZ); g.Children.Add(rT); bref.RenderTransformOrigin = new Point(.5, .5); bref.RenderTransform = g;
            MouseMove += delegate(object o, MouseEventArgs e)
            {
                if (regle) { Jauger_(e); return; } if (!appuye) { if (ouverte || !ile) return; if (!gonfle && Calme_ && (DateTime.Now - clos).TotalMilliseconds > 600) Gonfler(true); if (gonfle) Pencher((e.GetPosition(this).X - ActualWidth / 2) / Math.Max(20, Largeur) * 5, 160); return; } double d = e.GetPosition(this).X - deX; if (!glisse && Math.Abs(d) < 5) return; if (!glisse) { glisse = true; survol.Stop(); }
                tireX = Math.Sign(d) * 46 * (1 - 1 / (Math.Abs(d) * .7 / 46 + 1)); forme.BeginAnimation(Decoupe.LProperty, null); forme.BeginAnimation(Decoupe.XProperty, null); rT.BeginAnimation(TranslateTransform.XProperty, null); forme.L = Largeur + 6 + Math.Abs(tireX) * .42; forme.X = tireX * .3; rT.X = tireX * .72; Flouter(Musical ? Math.Min(7, Math.Abs(tireX) * .2) : 0, 0); if (bullee) Couler(120);
            };
            MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { if (regle) { regle = false; ReleaseMouseCapture(); e.Handled = true; return; } if (!appuye) return; bool g2 = glisse; double x = tireX; e.Handled = true; Lacher_(); if (!g2) { if (ile) Toucher(); else Ouvrir(null); } else if (Math.Abs(x) > 15 && Musical && Reglages.Lire("ilotglisse")) Sauter(x < 0); };
            LostMouseCapture += delegate { regle = false; if (appuye) Lacher_(); };
        }
        void Appuyer(MouseButtonEventArgs e)
        {
            if (niveau) { if (nJauge != null && nJauge.IsVisible) { regle = true; CaptureMouse(); Jauger_(e); } return; } appuye = true; glisse = false; tireX = 0; deX = e.GetPosition(this).X; CaptureMouse(); if (!Calme_) return; var z = Ui.Anim(rZ.ScaleX, .95, 90); rZ.BeginAnimation(ScaleTransform.ScaleXProperty, z); rZ.BeginAnimation(ScaleTransform.ScaleYProperty, z); if (annonce == null) Forme(Largeur - 3, H0 - (ile ? 1 : 0), ile ? 0 : 8, ile ? 0 : 3.5, 90, false);
        }
        void Lacher_() { appuye = false; bool g = glisse; glisse = false; ReleaseMouseCapture(); if (!Calme_) { rT.BeginAnimation(TranslateTransform.XProperty, null); rT.X = 0; forme.BeginAnimation(Decoupe.XProperty, null); forme.X = 0; Flouter(0, 0); return; } if (!IsMouseOver) gonfle = false; Pencher(0, g ? 520 : 200); Flouter(0, 220); Gonfler(gonfle); }
        void Pencher(double x, int ms) { IEasingFunction f = ms > 400 ? (IEasingFunction)new Elan { Rebond = .6 } : new CubicEase { EasingMode = EasingMode.EaseOut }; var a = new DoubleAnimation(Math.Max(-4, Math.Min(4, x)), TimeSpan.FromMilliseconds(ms)) { EasingFunction = f }; forme.BeginAnimation(Decoupe.XProperty, a); rT.BeginAnimation(TranslateTransform.XProperty, a); if (bullee) Couler(ms + 60); }
        // Un rien plus grand quand la souris arrive : on sent qu'on peut la toucher.
        void Gonfler(bool oui)
        {
            gonfle = oui && !ouverte && Reglages.Lire("ilotvie"); double v = gonfle ? 1.07 : 1; var z = new DoubleAnimation(v, TimeSpan.FromMilliseconds(oui ? 460 : 260)) { EasingFunction = new Elan { Rebond = oui ? .5 : .1 } }; rZ.BeginAnimation(ScaleTransform.ScaleXProperty, z); rZ.BeginAnimation(ScaleTransform.ScaleYProperty, z); if (!gonfle) Pencher(0, 260); if (!Calme_) return; if (gonfle && annonce == null) Forme(Largeur + (ile ? 9 : 8), Haut + 3, ile ? 0 : 9, ile ? 0 : 4, ile ? 420 : 200, ile); else if (ile) Forme(Largeur, Haut, 0, 0, 360, true); else Reposer(180);
        }
        void Flouter(double r, int ms) { if (voileR == null) { if (r <= 0) return; voileR = new BlurEffect { Radius = 0, RenderingBias = RenderingBias.Performance }; } if (r > 0) bref.Effect = voileR; if (ms == 0) { voileR.BeginAnimation(BlurEffect.RadiusProperty, null); voileR.Radius = r; if (r <= 0) bref.Effect = null; return; } var a = Ui.Anim(voileR.Radius, r, ms); a.Completed += delegate { if (r <= 0 && voileR.Radius < .3) bref.Effect = null; }; voileR.BeginAnimation(BlurEffect.RadiusProperty, a); }

        // Le geste a porte : la pochette se floute en attendant le nouveau morceau, puis il arrive net.
        FrameworkElement rPochette; Brush rImage;
        async void Sauter(bool suivant)
        {
            attend = DateTime.Now.AddSeconds(1.8); if (rPochette != null) { var f = new BlurEffect { RenderingBias = RenderingBias.Performance }; rPochette.Effect = f; f.BeginAnimation(BlurEffect.RadiusProperty, Ui.Anim(0, 8, 160)); rPochette.BeginAnimation(OpacityProperty, Ui.Anim(1, .5, 160)); } if (vague != null) vague.Calmer(true);
            try { await Musique.Agir(suivant ? "avance" : "recul"); await System.Threading.Tasks.Task.Delay(320); Ecouter(); await System.Threading.Tasks.Task.Delay(1500); } catch (Exception e) { Journal.Noter("encoche", e.Message); } if (ferme || ouverte || DateTime.Now < attend) return; if (attend != DateTime.MinValue) { attend = DateTime.MinValue; if (rPochette != null) Nettoyer(rPochette, 0, 220, 8); if (vague != null) vague.Calmer(false); }
        }
        // Une autre pochette vient d'arriver : l'ancienne s'efface dessous, la nouvelle devient nette.
        void Changer(Border p)
        {
            var avant = rImage; rPochette = p; rImage = p.Background; bool autre = avant != null && avant is ImageBrush && rImage is ImageBrush && ((ImageBrush)avant).ImageSource != ((ImageBrush)rImage).ImageSource; if (essai || ouverte || (!autre && attend == DateTime.MinValue)) return; attend = DateTime.MinValue; if (autre) { var v = new Border { Width = p.Width, Height = p.Height, CornerRadius = p.CornerRadius, Background = avant, HorizontalAlignment = p.HorizontalAlignment, VerticalAlignment = p.VerticalAlignment, Margin = p.Margin, Opacity = .5 }; bref.Children.Add(v); var o = Ui.Anim(.5, 0, 260); o.Completed += delegate { bref.Children.Remove(v); }; v.BeginAnimation(OpacityProperty, o); }
            Nettoyer(p, 0, 300, 9); var z = new ScaleTransform(.8, .8); p.RenderTransformOrigin = new Point(.5, .5); p.RenderTransform = z; var a = new DoubleAnimation(.8, 1, TimeSpan.FromMilliseconds(460)) { EasingFunction = new Elan { Rebond = .5 } }; z.BeginAnimation(ScaleTransform.ScaleXProperty, a); z.BeginAnimation(ScaleTransform.ScaleYProperty, a);
        }
        void Aviver() { var f = new BlurEffect { Radius = 8, RenderingBias = RenderingBias.Performance }; bref.Effect = f; var r = Ui.Anim(8, 0, 260); r.BeginTime = TimeSpan.FromMilliseconds(120); r.Completed += delegate { if (bref.Effect == f) bref.Effect = null; }; f.BeginAnimation(BlurEffect.RadiusProperty, r); }
        // De flou a net, en apparaissant.
        static void Nettoyer(UIElement e, int retard, int ms, double flou)
        {
            Eclore(e, retard, ms); var f = new BlurEffect { Radius = flou, RenderingBias = RenderingBias.Performance }; e.Effect = f; var r = Ui.Anim(flou, 0, ms + 80); r.BeginTime = TimeSpan.FromMilliseconds(retard); r.Completed += delegate { if (e.Effect == f) e.Effect = null; }; f.BeginAnimation(BlurEffect.RadiusProperty, r);
        }

        // --- le volume se tire : appuyer sur la jauge et glisser ---
        void Jauger_(MouseEventArgs e)
        {
            if (nJauge == null || !nJauge.IsVisible) return; double v = Math.Max(0, Math.Min(1, e.GetPosition(nJauge).X / Math.Max(1, nJauge.ActualWidth))); if (nNom.StartsWith("soleil")) Materiel.Luminosite(v); else { if (Materiel.Muet && v > 0) Materiel.Muet = false; Materiel.Volume = v; } nv = v; nEteint = false; nSigne.Montrer(nNom, v, false); if (iSigne != null) iSigne.Montrer(nNom, v, false); nJauge.Aller(v, false); if (nFin != null) { nFin.Stop(); nFin.Start(); }
        }
        // Deux doigts de cote sur le pave tactile, au-dessus de l'ilot : le meme geste.
        int cote; DateTime coteA, coteFin; void Balayer(int d) { var n = DateTime.Now; if ((n - coteA).TotalMilliseconds > 260) cote = 0; coteA = n; if (!Calme_ || !Musical || !IsMouseOver || n < coteFin || !Reglages.Lire("ilotglisse")) return; cote += d; Pencher(-cote / 30.0, 120); if (Math.Abs(cote) < 160) return; bool s = cote > 0; cote = 0; coteFin = n.AddMilliseconds(900); Pencher(0, 520); Sauter(s); }

        // --- le lecteur ouvert : tirer l'avancee, choisir la sortie ---
        void Avancer_(Canvas d, double x, double y, double w)
        {
            var z = Poser(d, new Border { Width = w, Height = 18, Background = Brushes.Transparent, Cursor = Cursors.Hand }, x, y - 6.7); Action<double> aller = v => { v = Math.Max(0, Math.Min(1, v)); positionMs = v * dureeMs; luA = DateTime.Now; Avancer(); }; z.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; tire = true; z.CaptureMouse(); aller(e.GetPosition(z).X / w); }; z.MouseMove += delegate(object o, MouseEventArgs e) { if (z.IsMouseCaptured) aller(e.GetPosition(z).X / w); };
            z.MouseLeftButtonUp += async delegate(object o, MouseButtonEventArgs e) { e.Handled = true; if (!z.IsMouseCaptured) return; double v = e.GetPosition(z).X / w; z.ReleaseMouseCapture(); aller(v); await Musique.Aller(positionMs); }; z.LostMouseCapture += delegate { tire = false; };
        }
        void Sortir(Canvas d, double x, double y)
        {
            var b = new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(12), Background = Brushes.Transparent, Child = new Sym("sortie", 19, Dessin.B("#99FFFFFF")), ToolTip = Tr._("Sortie audio") }; Ui.Grossir(b, (FrameworkElement)b.Child, 1.14); b.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; var q = b.PointToScreen(new Point(0, 34)); MenuVerre.Ouvrir(q.X, q.Y, Choix_(), false, delegate { if (ouverte) depart.Start(); }); }; Poser(d, b, x, y);
        }
        static IEnumerable<Article> Choix_() { yield return Article.Entete(Tr._("Sortie")); foreach (var p in Sorties.Liste(false)) { var x = p; yield return Article.Choix(x.Nom, x.Ici, delegate { Sorties.Choisir(x.Id); }); } }
    }
}
