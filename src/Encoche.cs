// GlowUp, encoche : la decoupe noire en haut de l'ecran, comme sur un MacBook Pro. Au repos elle ne fait que porter la camera et son voyant ;
// elle s'etire pour la musique, la charge ou un minuteur, et s'ouvre quand la souris s'y pose. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using WF = System.Windows.Forms;

namespace GlowUp
{
    // Camera et micro : Windows note dans le registre quelle application s'en sert en ce moment (heure de fin a zero). Lecture seule.
    static class Capteurs
    {
        const string Racine = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\";
        public static string Qui(string quoi) // « webcam » ou « microphone » ; null si personne
        {
            foreach (var chemin in new[] { Racine + quoi, Racine + quoi + @"\NonPackaged" })
                using (var k = Registry.CurrentUser.OpenSubKey(chemin))
                {
                    if (k == null) continue;
                    foreach (var n in k.GetSubKeyNames()) using (var s = k.OpenSubKey(n))
                        {
                            object v = s == null ? null : s.GetValue("LastUsedTimeStop"); if (!(v is long) || (long)v != 0) continue;
                            string f = n.Split('#').Last(); return f.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? System.IO.Path.GetFileNameWithoutExtension(f) : f.Split('_')[0].Split('.').Last();
                        }
                }
            return null;
        }
    }

    // Le contour noir : coins du haut evases, coins du bas arrondis.
    class Decoupe : FrameworkElement
    {
        static DependencyProperty P(string n, double d) { return DependencyProperty.Register(n, typeof(double), typeof(Decoupe), new FrameworkPropertyMetadata(d, FrameworkPropertyMetadataOptions.AffectsRender)); }
        public static readonly DependencyProperty LProperty = P("L", 168), HProperty = P("H", 25), RProperty = P("R", 8), EProperty = P("E", 3.5);
        public double L { get { return (double)GetValue(LProperty); } set { SetValue(LProperty, value); } }
        public double H { get { return (double)GetValue(HProperty); } set { SetValue(HProperty, value); } }
        public double R { get { return (double)GetValue(RProperty); } set { SetValue(RProperty, value); } }
        public double E { get { return (double)GetValue(EProperty); } set { SetValue(EProperty, value); } }
        static readonly Brush noir = Brushes.Black;
        protected override void OnRender(DrawingContext d)
        {
            double c = ActualWidth / 2, g = c - L / 2, r = c + L / 2, k = .55; var s = new StreamGeometry();
            using (var x = s.Open())
            {
                x.BeginFigure(new Point(g - E, 0), true, true); x.BezierTo(new Point(g - E * (1 - k), 0), new Point(g, E * (1 - k)), new Point(g, E), true, true); x.LineTo(new Point(g, H - R), true, true);
                x.BezierTo(new Point(g, H - R * (1 - k)), new Point(g + R * (1 - k), H), new Point(g + R, H), true, true); x.LineTo(new Point(r - R, H), true, true); x.BezierTo(new Point(r - R * (1 - k), H), new Point(r, H - R * (1 - k)), new Point(r, H - R), true, true);
                x.LineTo(new Point(r, E), true, true); x.BezierTo(new Point(r, E * (1 - k)), new Point(r + E * (1 - k), 0), new Point(r + E, 0), true, true);
            }
            s.Freeze(); if (H > 60) for (int i = 5; i >= 1; i--) d.DrawGeometry(null, new Pen(Dessin.B("#12000000"), i * 5) { LineJoin = PenLineJoin.Round }, s); d.DrawGeometry(noir, null, s);
        }
    }

    class Encoche : Window
    {
        public static Encoche Moi; public const double L0 = 168, H0 = 25; const double LO = 540, HO = 178;
        readonly Grid racine = new Grid(); readonly Decoupe forme = new Decoupe(); readonly Grid bref = new Grid(), ouvert = new Grid { Opacity = 0, Visibility = Visibility.Collapsed }; readonly Ellipse voyant, objectif;
        readonly DispatcherTimer survol = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(190) }, depart = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(420) }, pouls = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }, ondes = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(170) };
        bool ouverte, ferme, secteur, tire; string onglet = "accueil", cle; Morceau morceau; DateTime finMinuteur = DateTime.MinValue, annonceFin = DateTime.MinValue; int tours; readonly List<string> etagere = new List<string>(); IntPtr h; UIElement annonce; readonly Rectangle[] barres = new Rectangle[4]; readonly Random al = new Random();
        TextBlock compte, temps; Border avancee; double dureeMs, positionMs; DateTime luA;

        public Encoche()
        {
            Moi = this; Title = "GlowUp - encoche"; Ui.Preparer(this, true); ShowActivated = false; FontFamily = Police.Texte; Top = 0; Tailler(false); Content = racine; AllowDrop = true; secteur = Secteur;
            TextElement.SetFontFamily(racine, Police.Texte); TextElement.SetForeground(racine, Brushes.White); TextElement.SetFontSize(racine, 12.5); TextOptions.SetTextFormattingMode(racine, TextFormattingMode.Display); racine.Children.Add(forme);
            objectif = new Ellipse { Width = 7, Height = 7, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 6, 0, 0), Stroke = Dessin.B("#1D1D24"), StrokeThickness = 1, Fill = new RadialGradientBrush(Dessin.C("#26304E"), Dessin.C("#08080C")) { GradientOrigin = new Point(.35, .3) }, IsHitTestVisible = false };
            voyant = new Ellipse { Width = 4, Height = 4, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(40, 7.5, 0, 0), Fill = Dessin.B("#30D158"), Opacity = 0, IsHitTestVisible = false };
            racine.Children.Add(bref); racine.Children.Add(ouvert); racine.Children.Add(objectif); racine.Children.Add(voyant);
            SourceInitialized += delegate { h = new WindowInteropHelper(this).Handle; W32.SetWindowLong(h, -20, W32.GetWindowLong(h, -20) | 0x08000080); HwndSource.FromHwnd(h).AddHook(Messages); };
            MouseEnter += delegate { depart.Stop(); if (!ouverte) { Forme(Largeur + 8, H0 + 3, 9, 4, 180, false); survol.Start(); } }; MouseLeave += delegate { survol.Stop(); if (ouverte) depart.Start(); else Reposer(180); };
            MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { if (!ouverte) { survol.Stop(); Ouvrir(null); e.Handled = true; } }; survol.Tick += delegate { survol.Stop(); if (IsMouseOver) Ouvrir(null); };
            depart.Tick += delegate { if (tire || MenuVerre.Ouvert != null) return; depart.Stop(); if (!IsMouseOver) Fermer(); };
            DragEnter += delegate(object o, DragEventArgs e) { if (!e.Data.GetDataPresent(DataFormats.FileDrop) || tire) return; depart.Stop(); if (!ouverte || onglet != "etagere") Ouvrir("etagere"); }; DragOver += delegate(object o, DragEventArgs e) { e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) && !tire ? DragDropEffects.Link : DragDropEffects.None; e.Handled = true; }; DragLeave += delegate { if (ouverte) depart.Start(); };
            Drop += delegate(object o, DragEventArgs e) { var f = e.Data.GetData(DataFormats.FileDrop) as string[]; if (f == null || tire) return; foreach (var x in f) if (!etagere.Contains(x)) etagere.Add(x); Remplir(); depart.Start(); };
            ondes.Tick += delegate { foreach (var b in barres) if (b != null) b.Height = 4 + al.NextDouble() * 10; }; pouls.Tick += delegate { Battre(); }; pouls.Start(); Closing += delegate { ferme = true; survol.Stop(); depart.Stop(); pouls.Stop(); ondes.Stop(); if (Moi == this) Moi = null; };
        }
        static bool Secteur { get { return WF.SystemInformation.PowerStatus.PowerLineStatus == WF.PowerLineStatus.Online; } }
        static int Charge { get { return (int)Math.Round(WF.SystemInformation.PowerStatus.BatteryLifePercent * 100); } }
        public IntPtr Poignee { get { return h; } }
        IntPtr Messages(IntPtr k, int m, IntPtr w, IntPtr l, ref bool fait) { if (m == 0x21) { fait = true; return new IntPtr(3); } return IntPtr.Zero; }

        // --- taille et mouvement ---
        void Tailler(bool grand) { double l = grand ? LO + 60 : 400, ht = grand ? HO + 34 : 34; if (Width == l && Height == ht) return; Width = l; Height = ht; Left = Math.Round((SystemParameters.PrimaryScreenWidth - l) / 2); }
        double Largeur { get { return annonce != null ? L0 + 172 : Place; } }
        public double Place { get { return (morceau != null && morceau.Joue) || Minuteur ? L0 + 70 : L0; } } // ce que les menus de la barre doivent contourner
        bool Minuteur { get { return finMinuteur != DateTime.MinValue; } }
        void Forme(double l, double ht, double r, double e, int ms, bool ressort)
        {
            IEasingFunction f = ressort ? (IEasingFunction)new BackEase { Amplitude = .28, EasingMode = EasingMode.EaseOut } : new CubicEase { EasingMode = EasingMode.EaseOut }; var d = TimeSpan.FromMilliseconds(ms);
            forme.BeginAnimation(Decoupe.LProperty, new DoubleAnimation(l, d) { EasingFunction = f }); forme.BeginAnimation(Decoupe.HProperty, new DoubleAnimation(ht, d) { EasingFunction = f }); forme.BeginAnimation(Decoupe.RProperty, new DoubleAnimation(r, d)); forme.BeginAnimation(Decoupe.EProperty, new DoubleAnimation(e, d));
        }
        void Reposer(int ms) { Forme(Largeur, H0, 8, 3.5, ms, false); }

        public void Ouvrir(string o)
        {
            if (ferme) return; if (o != null) onglet = o; bool deja = ouverte; ouverte = true; Tailler(true); Remplir(); if (deja) return; bref.BeginAnimation(OpacityProperty, Ui.Anim(1, 0, 90)); Forme(LO, HO, 26, 9, 380, true);
            ouvert.Visibility = Visibility.Visible; var a = Ui.Anim(0, 1, 200); a.BeginTime = TimeSpan.FromMilliseconds(130); ouvert.BeginAnimation(OpacityProperty, a); var t = new ScaleTransform(.94, .94, LO / 2 + 30, 0); ouvert.RenderTransform = t; var z = Ui.Anim(.94, 1, 320); z.BeginTime = TimeSpan.FromMilliseconds(60); t.BeginAnimation(ScaleTransform.ScaleXProperty, z); t.BeginAnimation(ScaleTransform.ScaleYProperty, z);
            var garde = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) }; garde.Tick += delegate { garde.Stop(); if (ouverte && !IsMouseOver && !tire) depart.Start(); }; garde.Start();
        }
        public void Fermer()
        {
            if (!ouverte) return; ouverte = false; ouvert.BeginAnimation(OpacityProperty, Ui.Anim(ouvert.Opacity, 0, 110)); Forme(Largeur, H0, 8, 3.5, 300, false); Abreger();
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(320) }; t.Tick += delegate { t.Stop(); if (ouverte || ferme) return; ouvert.Visibility = Visibility.Collapsed; ouvert.Children.Clear(); Tailler(false); }; t.Start(); var a = Ui.Anim(0, 1, 160); a.BeginTime = TimeSpan.FromMilliseconds(180); bref.BeginAnimation(OpacityProperty, a);
        }

        // --- chaque seconde ---
        async void Battre()
        {
            tours++; try
            {
                if (secteur != Secteur) { secteur = Secteur; Annoncer(secteur ? Tr._("En charge") : Tr._("Sur batterie"), Tr.Pour(Charge), secteur ? "#30D158" : "#FFFFFF", secteur); }
                if (annonce != null && DateTime.Now > annonceFin) { annonce = null; if (!ouverte) { Abreger(); Reposer(300); } }
                if (Minuteur) { var r = finMinuteur - DateTime.Now; if (r.TotalSeconds <= 0) { finMinuteur = DateTime.MinValue; System.Media.SystemSounds.Exclamation.Play(); Annoncer(Tr._("Minuteur"), Tr._("Terminé"), "#FF9F0A", false); if (ouverte) Remplir(); } else if (compte != null) compte.Text = Duree(r.Add(TimeSpan.FromSeconds(.9))); }
                if (temps != null && morceau != null && dureeMs > 0) Avancer(); if (tours % 2 != 0) return;
                bool cam = Capteurs.Qui("webcam") != null; voyant.BeginAnimation(OpacityProperty, Ui.Anim(voyant.Opacity, cam ? 1 : 0, 250));
                if (Barre.Cachee && !ouverte) return; var m = await Musique.Lire(false); if (ferme) return; string c = m == null ? null : m.Titre + "|" + m.Artiste + "|" + m.Joue; if (m != null) { dureeMs = m.Duree; positionMs = m.Position; luA = DateTime.Now; }
                if (c == cle) return; cle = c; if (m != null) m = await Musique.Lire(true) ?? m; if (ferme) return; morceau = m; if (ouverte) { if (onglet == "accueil") Remplir(); } else if (annonce == null) { Abreger(); Reposer(320); }
            }
            catch (Exception e) { Journal.Noter("encoche", e); }
        }
        public void Annoncer(string gauche, string droite, string couleur, bool charge)
        {
            var g = new Grid(); var a = new TextBlock { Text = gauche, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(13, 0, 0, 1) }; var d = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 11, 1) };
            d.Children.Add(new TextBlock { Text = droite, Foreground = Dessin.B(couleur), FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center }); if (charge) d.Children.Add(new Sym("eclair", 12, Dessin.B(couleur)) { Margin = new Thickness(3, 0, 0, 0) });
            g.Children.Add(a); g.Children.Add(d); annonce = g; annonceFin = DateTime.Now.AddSeconds(3.2); if (!ouverte) { Abreger(); Forme(Largeur, H0, 9, 4, 420, true); }
        }

        // --- encoche fermee : une aile de chaque cote de la camera ---
        void Abreger()
        {
            bref.Children.Clear(); ondes.Stop(); compte = null; bref.Height = H0; bref.VerticalAlignment = VerticalAlignment.Top; bref.Width = Largeur; bref.HorizontalAlignment = HorizontalAlignment.Center; bref.IsHitTestVisible = false; if (annonce != null) { bref.Children.Add(annonce); bref.BeginAnimation(OpacityProperty, Ui.Anim(0, 1, 260)); return; }
            if (Minuteur) { bref.Children.Add(new Sym("minuteur", 15, Dessin.B("#FF9F0A")) { HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(11, 0, 0, 0) }); compte = new TextBlock { Foreground = Dessin.B("#FF9F0A"), FontSize = 11, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 7, 1), Text = Duree(finMinuteur - DateTime.Now) }; bref.Children.Add(compte); return; }
            if (morceau == null || !morceau.Joue) return; var p = Pochette(17, 4.5); p.HorizontalAlignment = HorizontalAlignment.Left; p.VerticalAlignment = VerticalAlignment.Center; p.Margin = new Thickness(10, 0, 0, 1); bref.Children.Add(p); var s = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 11, 1), Height = 15 };
            for (int i = 0; i < 4; i++) { barres[i] = new Rectangle { Width = 2.4, Height = 5 + i % 2 * 5, RadiusX = 1.2, RadiusY = 1.2, Margin = new Thickness(0, 0, 1.8, 0), VerticalAlignment = VerticalAlignment.Center, Fill = Dessin.B("#30D158") }; s.Children.Add(barres[i]); } bref.Children.Add(s); if (!Barre.Cachee) ondes.Start();
        }
        Border Pochette(double t, double r)
        {
            var b = new Border { Width = t, Height = t, CornerRadius = new CornerRadius(r) }; if (morceau != null && morceau.Image != null) b.Background = new ImageBrush(morceau.Image) { Stretch = Stretch.UniformToFill }; else { b.Background = new LinearGradientBrush(Dessin.C("#FF5E7A"), Dessin.C("#B4359C"), 60); b.Child = new Sym("note", t * .5, Brushes.White); } return b;
        }
        static string Duree(TimeSpan t) { if (t < TimeSpan.Zero) t = TimeSpan.Zero; return (int)t.TotalMinutes + ":" + t.Seconds.ToString("00"); }

        // --- encoche ouverte ---
        void Remplir()
        {
            ouvert.Children.Clear(); compte = null; temps = null; avancee = null; ouvert.Width = LO; ouvert.Height = HO; ouvert.HorizontalAlignment = HorizontalAlignment.Center; ouvert.VerticalAlignment = VerticalAlignment.Top; var c = new Canvas(); ouvert.Children.Add(c);
            double x = 18; foreach (var o in new[] { "accueil", "etagere" }) { string n = o; var b = new Border { Width = 32, Height = 21, CornerRadius = new CornerRadius(10.5), Background = onglet == n ? Dessin.B("#2EFFFFFF") : Brushes.Transparent, Child = new Sym(n == "accueil" ? "maison" : "plateau", 14, onglet == n ? Brushes.White : Dessin.B("#99FFFFFF")) }; Ui.Reagir(b, 1.08); b.MouseLeftButtonUp += delegate { onglet = n; Remplir(); }; Poser(c, b, x, 6); x += 36; }
            if (etagere.Count > 0) Poser(c, new Border { Background = Dessin.B("#0A84FF"), CornerRadius = new CornerRadius(7), MinWidth = 14, Height = 14, Child = new TextBlock { Text = etagere.Count.ToString(), FontSize = 9.5, FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Center, Margin = new Thickness(3, 0, 3, 0) }, IsHitTestVisible = false }, 78, 2);
            var bat = new StackPanel { Orientation = Orientation.Horizontal, Width = 90, FlowDirection = FlowDirection.RightToLeft }; bat.Children.Add(Pile(Charge, Secteur)); bat.Children.Add(new TextBlock { Text = Tr.Pour(Charge), FontSize = 12, FontWeight = FontWeights.Medium, Margin = new Thickness(0, 0, 0, 0), Padding = new Thickness(0, 0, 7, 0), FlowDirection = FlowDirection.LeftToRight, VerticalAlignment = VerticalAlignment.Center }); Poser(c, bat, LO - 108, 9);
            if (onglet == "etagere") Etagere(c); else Accueil(c);
        }
        static FrameworkElement Pile(int n, bool charge)
        {
            var g = new Grid { Width = 27, Height = 13, VerticalAlignment = VerticalAlignment.Center, FlowDirection = FlowDirection.LeftToRight }; g.Children.Add(new Border { Width = 24, HorizontalAlignment = HorizontalAlignment.Left, BorderBrush = Dessin.B("#80FFFFFF"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(1), Child = new Border { Width = Math.Max(2, 20 * n / 100.0), HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(2), Background = Dessin.B(charge ? "#30D158" : n <= 20 ? "#FF453A" : "#FFFFFF") } });
            g.Children.Add(new Border { Width = 1.8, Height = 4.4, CornerRadius = new CornerRadius(0, 1.4, 1.4, 0), Background = Dessin.B("#80FFFFFF"), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center }); return g;
        }
        static T Poser<T>(Canvas c, T e, double x, double y) where T : UIElement { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); c.Children.Add(e); return e; }
        static TextBlock Mot(string t, double s, FontWeight p, string couleur, double l) { var b = new TextBlock { Text = t, FontSize = s, FontWeight = p, Foreground = Dessin.B(couleur), TextTrimming = TextTrimming.CharacterEllipsis }; if (l > 0) b.Width = l; return b; }

        void Accueil(Canvas c)
        {
            var po = Pochette(92, 14); Poser(c, po, 24, 50); if (morceau != null && morceau.Source != null) { po.Cursor = Cursors.Hand; Ui.Grossir(po, po, 1.05); po.MouseLeftButtonUp += delegate { Barre.Ouvrir("explorer.exe", "shell:AppsFolder\\" + morceau.Source); }; }
            if (morceau == null) { Poser(c, Mot(Tr._("Rien en lecture"), 14, FontWeights.SemiBold, "#FFFFFF", 0), 132, 66); var i = Mot(Tr._("Lance un morceau ou une vidéo : les commandes s’affichent ici."), 11.5, FontWeights.Normal, "#8EFFFFFF", 176); i.TextWrapping = TextWrapping.Wrap; Poser(c, i, 132, 88); }
            else
            {
                Poser(c, Mot(morceau.Titre, 14, FontWeights.SemiBold, "#FFFFFF", 180), 132, 50); Poser(c, Mot(morceau.Artiste, 12.5, FontWeights.Normal, "#99FFFFFF", 180), 132, 70);
                if (dureeMs > 0) { Poser(c, new Border { Width = 180, Height = 4, CornerRadius = new CornerRadius(2), Background = Dessin.B("#33FFFFFF") }, 132, 95); avancee = Poser(c, new Border { Width = 0, Height = 4, CornerRadius = new CornerRadius(2), Background = Dessin.B("#E6FFFFFF") }, 132, 95); temps = Poser(c, Mot("", 10, FontWeights.Medium, "#80FFFFFF", 180), 132, 102); Avancer(); }
                double x = 148; foreach (var q in new[] { "recul", morceau.Joue ? "pause" : "lecture", "avance" }) { string k = q; bool m = q == "pause" || q == "lecture"; var b = new Border { Width = 44, Height = 34, CornerRadius = new CornerRadius(12), Background = Brushes.Transparent, Child = new Sym(q, m ? 25 : 21, Brushes.White) }; b.MouseEnter += delegate { b.Background = Dessin.B("#1FFFFFFF"); }; b.MouseLeave += delegate { b.Background = Brushes.Transparent; }; Ui.Grossir(b, (FrameworkElement)b.Child, 1.15); b.MouseLeftButtonUp += async delegate { try { if (m) { ((Sym)b.Child).Nom = morceau.Joue ? "lecture" : "pause"; } await Musique.Agir(k); await Task.Delay(260); tours = 1; Battre(); } catch (Exception e) { Journal.Noter("encoche", e); } }; Poser(c, b, x, 118); x += 52; }
            }
            Poser(c, new Rectangle { Width = 1, Height = 100, Fill = Dessin.B("#22FFFFFF") }, 334, 48);
            var f = Tr.C; var j = DateTime.Now; string mois = f.TextInfo.ToTitleCase(j.ToString("MMMM", f)); Poser(c, Mot(mois, 13.5, FontWeights.SemiBold, "#FFFFFF", 0), 352, 48); Poser(c, Mot(j.ToString("yyyy"), 13.5, FontWeights.Normal, "#80FFFFFF", 0), 352 + mois.Length * 8.8 + 7, 48);
            for (int k = -2; k <= 2; k++) { var d = j.AddDays(k); double x = 364 + (k + 2) * 33; var l = Mot(d.ToString("ddd", f).Substring(0, 1).ToUpper(), 10, FontWeights.SemiBold, k == 0 ? "#FF453A" : "#80FFFFFF", 26); l.TextAlignment = TextAlignment.Center; Poser(c, l, x - 13, 70); if (k == 0) Poser(c, new Ellipse { Width = 25, Height = 25, Fill = Dessin.B("#FF453A") }, x - 12.5, 83.5); var n = Mot(d.Day.ToString(), 13, k == 0 ? FontWeights.SemiBold : FontWeights.Normal, k == 0 ? "#FFFFFF" : k > 0 ? "#E0FFFFFF" : "#80FFFFFF", 26); n.TextAlignment = TextAlignment.Center; Poser(c, n, x - 13, 88); }
            if (Minuteur) { Poser(c, new Sym("minuteur", 18, Dessin.B("#FF9F0A")), 352, 126); compte = Poser(c, Mot(Duree(finMinuteur - DateTime.Now), 19, FontWeights.SemiBold, "#FF9F0A", 0), 378, 122); var s = Puce(Tr._("Arrêter"), 58); s.MouseLeftButtonUp += delegate { finMinuteur = DateTime.MinValue; Remplir(); }; Poser(c, s, 460, 122); }
            else { Poser(c, new Sym("minuteur", 16, Dessin.B("#99FFFFFF")), 352, 127); double x = 376; foreach (int m in new[] { 5, 15, 25 }) { int n = m; var b = Puce(m + Tr._(" min"), 46); b.MouseLeftButtonUp += delegate { finMinuteur = DateTime.Now.AddMinutes(n); Remplir(); }; Poser(c, b, x, 123); x += 50; } }
        }
        static Border Puce(string t, double l) { var b = new Border { Width = l, Height = 24, CornerRadius = new CornerRadius(12), Background = Dessin.B("#24FFFFFF"), Child = new TextBlock { Text = t, FontSize = 11.5, FontWeight = FontWeights.Medium, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } }; b.MouseEnter += delegate { b.Background = Dessin.B("#3DFFFFFF"); }; b.MouseLeave += delegate { b.Background = Dessin.B("#24FFFFFF"); }; return b; }
        void Avancer() { double p = positionMs + (morceau.Joue ? (DateTime.Now - luA).TotalMilliseconds : 0); p = Math.Max(0, Math.Min(dureeMs, p)); avancee.Width = Math.Max(4, 180 * p / dureeMs); temps.Text = Duree(TimeSpan.FromMilliseconds(p)) + "  /  " + Duree(TimeSpan.FromMilliseconds(dureeMs)); }

        // L'etagere : on y depose des fichiers le temps de changer de fenetre, puis on les fait glisser ailleurs. Rien n'est copie ni deplace.
        void Etagere(Canvas c)
        {
            etagere.RemoveAll(f => !File.Exists(f) && !Directory.Exists(f)); var cadre = new Rectangle { Width = LO - 44, Height = 118, RadiusX = 16, RadiusY = 16, Stroke = Dessin.B("#40FFFFFF"), StrokeThickness = 1.4, StrokeDashArray = new DoubleCollection(new double[] { 4, 4 }), Fill = Dessin.B("#0DFFFFFF") }; Poser(c, cadre, 22, 42);
            if (etagere.Count == 0) { var s = new StackPanel { Width = LO - 44 }; s.Children.Add(new Sym("plateau", 30, Dessin.B("#B0FFFFFF"))); var a = Mot(Tr._("Dépose des fichiers ici"), 13.5, FontWeights.SemiBold, "#FFFFFF", 0); a.TextAlignment = TextAlignment.Center; a.Margin = new Thickness(0, 6, 0, 2); s.Children.Add(a); var b = Mot(Tr._("Ils t’attendent, puis tu les fais glisser où tu veux."), 11.5, FontWeights.Normal, "#8EFFFFFF", 0); b.TextAlignment = TextAlignment.Center; s.Children.Add(b); Poser(c, s, 22, 60); return; }
            var l = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 0, 8, 0) }; foreach (var x in etagere) { string f = x; l.Children.Add(Vignette(f)); } Poser(c, new ScrollViewer { Content = l, Width = LO - 60, Height = 112, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, PanningMode = PanningMode.HorizontalOnly }, 30, 46);
            var v = Puce(Tr._("Vider"), 52); v.Height = 20; v.MouseLeftButtonUp += delegate { etagere.Clear(); Remplir(); }; Poser(c, v, 118, 6);
        }
        FrameworkElement Vignette(string f)
        {
            var im = new Image { Width = 56, Height = 56, Stretch = Stretch.Uniform }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); var s = new StackPanel { Width = 84, Margin = new Thickness(0, 12, 0, 0), Background = Brushes.Transparent }; s.Children.Add(im); s.Children.Add(new TextBlock { Text = System.IO.Path.GetFileName(f), FontSize = 11, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(4, 5, 4, 0) });
            Task.Run(delegate { return Applis.Miniature(f, 112); }).ContinueWith(t => Dispatcher.BeginInvoke(new Action(delegate { if (!t.IsFaulted) im.Source = t.Result; }))); Point p = new Point(); s.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { p = e.GetPosition(s); if (e.ClickCount == 2) Barre.Ouvrir(f); };
            s.MouseMove += delegate(object o, MouseEventArgs e) { if (e.LeftButton != MouseButtonState.Pressed || tire || (e.GetPosition(s) - p).Length < 6) return; tire = true; try { var l = new StringCollection(); l.Add(f); var d = new DataObject(); d.SetFileDropList(l); if (DragDrop.DoDragDrop(s, d, DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link) != DragDropEffects.None) etagere.Remove(f); } finally { tire = false; Remplir(); depart.Start(); } };
            s.MouseRightButtonUp += delegate(object o, MouseButtonEventArgs e) { var q = e.GetPosition(this); MenuVerre.Ouvrir(Left + q.X, Top + q.Y, new[] { Article.De(Tr._("Ouvrir"), delegate { Barre.Ouvrir(f); }), Article.De(Tr._("Afficher dans l’Explorateur"), delegate { Barre.Ouvrir("explorer.exe", "/select,\"" + f + "\""); }), Article.Sep, Article.De(Tr._("Retirer de l’étagère"), delegate { etagere.Remove(f); if (ouverte) Remplir(); }) }, false, null); }; return s;
        }

        public static void Demontrer(string f)
        {
            var g = new Canvas { Width = 1366, Height = 820, Background = Dessin.B("#5A6FC8") }; double y = 0; Action<Action<Encoche>> ajoute = delegate(Action<Encoche> a) { var e = new Encoche(); e.pouls.Stop(); a(e); e.Content = null; foreach (var p in new[] { Decoupe.LProperty, Decoupe.HProperty, Decoupe.RProperty, Decoupe.EProperty }) e.forme.BeginAnimation(p, null); bool o = e.ouverte; e.forme.L = o ? LO : e.Largeur; e.forme.H = o ? HO : H0; e.forme.R = o ? 26 : 8; e.forme.E = o ? 9 : 3.5; e.ouvert.BeginAnimation(OpacityProperty, null); e.ouvert.Opacity = o ? 1 : 0; e.ouvert.RenderTransform = Transform.Identity; e.bref.BeginAnimation(OpacityProperty, null); e.bref.Opacity = o ? 0 : 1; e.racine.Width = o ? LO + 60 : 400; e.racine.Height = o ? HO + 34 : 34; TextElement.SetFontFamily(e.racine, Police.Texte); Canvas.SetLeft(e.racine, (1366 - e.racine.Width) / 2); Canvas.SetTop(e.racine, y); g.Children.Add(e.racine); y += o ? 200 : 44; };
            var m = new Morceau { Titre = "Aurora", Artiste = "GlowUp", Joue = true, Duree = 214000, Position = 83000 }; ajoute(delegate(Encoche e) { e.voyant.Opacity = 1; e.voyant.BeginAnimation(OpacityProperty, null); }); ajoute(delegate(Encoche e) { e.morceau = m; e.Abreger(); }); ajoute(delegate(Encoche e) { e.Annoncer(Tr._("En charge"), "86 %", "#30D158", true); }); ajoute(delegate(Encoche e) { e.finMinuteur = DateTime.Now.AddMinutes(4.7); e.Abreger(); });
            ajoute(delegate(Encoche e) { e.morceau = m; e.dureeMs = m.Duree; e.positionMs = m.Position; e.luA = DateTime.Now; e.Ouvrir("accueil"); }); ajoute(delegate(Encoche e) { e.finMinuteur = DateTime.Now.AddMinutes(12); e.Ouvrir("accueil"); }); ajoute(delegate(Encoche e) { e.Ouvrir("etagere"); }); Dessin.Png(Dessin.Rendu(g, 1366, 820), f);
        }
    }
}
