// GlowUp, la carte des ecouteurs : quand ils se relient a l'ordinateur, une petite plaque de verre sort sous la barre, en haut a droite, avec leur image et leur batterie dessous. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Windows.Devices.Bluetooth.Advertisement;

namespace GlowUp
{
    // Un anneau de batterie : il se remplit en arrivant.
    class Anneau : FrameworkElement
    {
        public static readonly DependencyProperty VProperty = DependencyProperty.Register("V", typeof(double), typeof(Anneau), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender)); static readonly Pen piste = Trait("#30FFFFFF"), vert = Trait("#30D158"), rouge = Trait("#FF453A"); readonly double but; static Pen Trait(string c) { var p = new Pen(Dessin.B(c), 3.2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }; p.Freeze(); return p; }
        public Anneau(double t, double v, bool bouge) { Width = Height = t; but = v; IsHitTestVisible = false; if (!bouge) SetValue(VProperty, v); else { var a = Ui.Anim(0, v, 900); a.BeginTime = TimeSpan.FromMilliseconds(320); BeginAnimation(VProperty, a); } }
        protected override void OnRender(DrawingContext d)
        {
            double r = Width / 2 - 1.6, c = Width / 2, v = Math.Min(.9999, (double)GetValue(VProperty)); d.DrawEllipse(null, piste, new Point(c, c), r, r); if (v < .004) return; double a = 2 * Math.PI * v; var g = new StreamGeometry(); using (var s = g.Open()) { s.BeginFigure(new Point(c, c - r), false, false); s.ArcTo(new Point(c + r * Math.Sin(a), c - r * Math.Cos(a)), new Size(r, r), 0, v > .5, SweepDirection.Clockwise, true, false); } g.Freeze(); d.DrawGeometry(null, but <= .2 ? rouge : vert, g);
        }
    }

    // La charge de chaque oreillette et du boitier : certains ecouteurs (ceux d'Apple et leurs semblables) l'annoncent a la ronde quand on les sort. On ecoute quelques secondes, puis on arrete.
    static class Annonces
    {
        static BluetoothLEAdvertisementWatcher w; static DispatcherTimer fin;
        public static void Guetter(Action<int[]> recu)
        {
            Arreter(); var d = Dispatcher.CurrentDispatcher; short fort = -66; try
            {
                w = new BluetoothLEAdvertisementWatcher(); w.Received += (o, a) => { try { foreach (var m in a.Advertisement.GetManufacturerDataByCompanyId(0x004C)) { var r = Windows.Storage.Streams.DataReader.FromBuffer(m.Data); var b = new byte[m.Data.Length]; r.ReadBytes(b); var p = Lire(b); if (p == null || a.RawSignalStrengthInDBm < fort) continue; fort = a.RawSignalStrengthInDBm; d.BeginInvoke(new Action(delegate { recu(p); })); } } catch (Exception) { } }; w.Start();
                fin = new DispatcherTimer { Interval = TimeSpan.FromSeconds(9) }; fin.Tick += delegate { Arreter(); }; fin.Start();
            }
            catch (Exception e) { Journal.Noter("bluetooth", e.Message); }
        }
        public static void Arreter() { if (fin != null) fin.Stop(); fin = null; if (w == null) return; try { w.Stop(); } catch (Exception) { } w = null; }
        // 07 19 01, modele (2), etat, charge des deux oreillettes, charge du boitier. Un chiffre par element, de 0 a 10 ; 15 : absent.
        public static int[] Lire(byte[] b)
        {
            if (b.Length < 8 || b[0] != 0x07 || b[1] < 0x0F || b[2] != 0x01) return null; bool tourne = (b[5] & 0x20) == 0; Func<int, int> c = x => x <= 10 ? x * 10 : -1; int h = c(b[6] >> 4), l = c(b[6] & 15); var r = new[] { tourne ? h : l, tourne ? l : h, c(b[7] & 15) }; return r.All(x => x < 0) ? null : r;
        }
    }

    // Les images : ecouteurs avec ou sans embouts, casque noir ou blanc (864 x 392, fond transparent). Elles sont dans le programme, calculees pour GlowUp comme une photo de studio.
    // Une image du meme nom dans « perso » (ecouteurs-embouts.png, ecouteurs-sans.png, casque-noir.png, casque-blanc.png) prend leur place. Pour les ecouteurs : la paire a gauche, le boitier a droite.
    static class Portrait
    {
        static readonly string[] noms = { "ecouteurs-embouts", "ecouteurs-sans", "casque-noir", "casque-blanc" }; static readonly BitmapSource[] lus = new BitmapSource[4];
        static int Rang(string genre) { return genre == "casque" ? 2 : 0; }
        public static int Choix(string genre) { return genre == "casque" ? Reglages.Texte("casqueimage", "noir") == "blanc" ? 1 : 0 : Reglages.Texte("ecouteursimage", "embouts") == "sans" ? 1 : 0; }
        public static void Choisir(string genre, int n) { string s = noms[Rang(genre) + n]; Reglages.Ecrire(genre + "image", s.Substring(s.IndexOf('-') + 1)); CarteEcouteurs.Changer(); }
        public static BitmapSource Lire(string genre, int n) { n += Rang(genre); lock (noms) return lus[n] ?? (lus[n] = Ouvrir(noms[n] + ".png")); }
        static BitmapSource Ouvrir(string nom)
        {
            string f = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "perso", nom); int l = Dessin.Net > 1 ? 864 : 432; if (System.IO.File.Exists(f)) try { return (BitmapSource)Dessin.Decoder(f, l); } catch (Exception e) { Journal.Noter("image " + nom, e.Message); }
            using (var s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(nom)) { var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.DecodePixelWidth = l; i.StreamSource = s; i.EndInit(); i.Freeze(); return i; }
        }
        static Image Vue(BitmapSource b, double l, double h) { var i = new Image { Source = b, Width = l, Height = h, Stretch = Stretch.Fill }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); return i; }
        static Image Morceau(BitmapSource b, double l, double h, bool gauche) { int w = b.PixelWidth, c = w * 112 / 216; return gauche ? Vue(new CroppedBitmap(b, new Int32Rect(0, 0, c, b.PixelHeight)), l * c / w, h) : Vue(new CroppedBitmap(b, new Int32Rect(c, 0, w - c, b.PixelHeight)), l * (w - c) / w, h); }
        // Le boitier arrive, puis les ecouteurs en sortent. Le casque se pose, en se balancant un peu.
        public static FrameworkElement Scene(string genre, double l, double h, bool bouge)
        {
            var b = Lire(genre, Choix(genre)); var c = new Canvas { Width = l, Height = h, IsHitTestVisible = false }; bool casque = genre == "casque"; var paire = casque ? null : Morceau(b, l, h, true); var boite = casque ? Vue(b, l, h) : Morceau(b, l, h, false); if (!casque) { Canvas.SetLeft(boite, paire.Width); c.Children.Add(paire); } c.Children.Add(boite); if (!bouge) return c;
            var z = new ScaleTransform(1, 1); var g = new DoubleAnimation(.86, 1, TimeSpan.FromMilliseconds(620)) { EasingFunction = new Elan { Rebond = .45 } }; z.BeginAnimation(ScaleTransform.ScaleXProperty, g); z.BeginAnimation(ScaleTransform.ScaleYProperty, g); boite.RenderTransformOrigin = new Point(.5, .5); boite.RenderTransform = z;
            if (casque) { var r = new RotateTransform(); var tr = new TransformGroup(); tr.Children.Add(z); tr.Children.Add(r); boite.RenderTransformOrigin = new Point(.5, .08); boite.RenderTransform = tr; r.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(-9, 0, TimeSpan.FromMilliseconds(1150)) { EasingFunction = new Elan { Rebond = .6 } }); return c; }
            var t = new TranslateTransform(); var d = TimeSpan.FromMilliseconds(300); paire.RenderTransform = t; paire.Opacity = 0; var o = Ui.Anim(0, 1, 260); o.BeginTime = d; paire.BeginAnimation(UIElement.OpacityProperty, o); t.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(34, 0, TimeSpan.FromMilliseconds(700)) { BeginTime = d, FillBehavior = FillBehavior.HoldEnd, EasingFunction = new Elan { Rebond = .4 } }); return c;
        }
        public static FrameworkElement Vignette(string genre, int n) { var i = Vue(Lire(genre, n), 122, 122 * 98 / 216.0); i.HorizontalAlignment = HorizontalAlignment.Center; i.VerticalAlignment = VerticalAlignment.Center; return i; }
    }

    class CarteEcouteurs : Vitre
    {
        const double L = 232, X0 = 26, Y0 = 22; static CarteEcouteurs ouverte; readonly Canvas toile = new Canvas(); readonly Zone zone; readonly Nappe nappe; readonly DispatcherTimer reste = new DispatcherTimer(); readonly bool essai; Plaque fond; Canvas dedans; Bt.Appareil a; int[] piles; string cle; double haut; bool ferme; FrameworkElement scene; IntPtr h;
        public static bool Voulue(Bt.Appareil a) { return a != null && !a.Fil && (a.Genre == "ecouteurs" || a.Genre == "casque") && Reglages.Lire("carteecouteurs") && !Centre.Visible; }
        public static bool Active(Bt.Appareil a) { return ouverte != null && ouverte.a == a; }
        public static async void Montrer(Bt.Appareil a, bool force = false)
        {
            if (!force && !Voulue(a)) return; try { string g = a.Genre; await Task.Run(delegate { Portrait.Lire(g, Portrait.Choix(g)); }); if (ouverte == null) { ouverte = new CarteEcouteurs(a, false); ouverte.Show(); } else if (ouverte.a != a) { if (ouverte.a.Genre != g) ouverte.scene = null; ouverte.a = a; ouverte.piles = null; ouverte.cle = null; } var c = ouverte; c.Refaire(); if (a.Connecte && a.Genre == "ecouteurs") Annonces.Guetter(delegate(int[] p) { if (c.ferme || c.a != a) return; if (c.piles != null) for (int i = 0; i < 3; i++) if (p[i] < 0) p[i] = c.piles[i]; c.piles = p; c.Refaire(); }); } catch (Exception e) { Journal.Noter("ecouteurs", e); }
        }
        public static void Revoir(Bt.Appareil a) { if (Active(a)) ouverte.Refaire(); }
        public static void Ranger(Bt.Appareil a) { if (Active(a)) ouverte.Quitter(); }
        // Une autre image choisie : la carte ouverte la prend tout de suite.
        public static void Changer() { var c = ouverte; if (c == null || c.ferme) return; c.scene = null; c.cle = null; c.Refaire(); }
        // « Voir la carte », dans les Reglages : les siens, ou un exemple s'il n'en a pas.
        public static void Essayer(string genre) { Montrer(Bt.Liste.Where(x => x.Genre == genre).OrderByDescending(x => x.Connecte).FirstOrDefault() ?? new Bt.Appareil { Nom = genre == "casque" ? Tr._("Ton casque") : Tr._("Tes écouteurs"), Genre = genre, Connecte = true, Pile = 80 }, true); }

        CarteEcouteurs(Bt.Appareil a, bool essai)
        {
            this.a = a; this.essai = essai; Ui.Preparer(this, true); Title = "GlowUp - ecouteurs"; ShowActivated = false; Width = L + 2 * X0; Height = 340; Left = SystemParameters.PrimaryScreenWidth - L - 12 - X0; Top = Barre.Hauteur + 8 - Y0; Content = toile; zone = essai ? Verre.Papier((int)Left, (int)Top, (int)Width, (int)Height, 16) : Verre.Ecran((int)Left, (int)Top, (int)Width, (int)Height, 16); nappe = new Nappe(this, toile, zone, () => fond == null ? new List<Plaque>() : new List<Plaque> { fond });
            SourceInitialized += delegate { h = new WindowInteropHelper(this).Handle; W32.SetWindowLong(h, -20, W32.GetWindowLong(h, -20) | 0x08000080); HwndSource.FromHwnd(h).AddHook(delegate(IntPtr q, int m, IntPtr w, IntPtr l, ref bool f) { if (m == 0x21) { f = true; return new IntPtr(3); } return IntPtr.Zero; }); };
            reste.Tick += delegate { if (IsMouseOver) return; Quitter(); }; Closed += delegate { reste.Stop(); if (ouverte == this) ouverte = null; };
        }
        static TextBlock Mot(string t, double s, FontWeight p, string c) { return new TextBlock { Text = t, FontSize = s, FontWeight = p, Foreground = Dessin.B(c), TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, IsHitTestVisible = false }; }
        void Refaire()
        {
            if (ferme) return; bool bouton = !a.Connecte, cours = a.EnCours && !a.Connecte; string etat = cours ? Tr._("Connexion…") : a.Connecte ? Tr._("Connecté") : a.Souci ?? Tr._("Non connecté"); var l = new List<Tuple<string, int>>(); if (piles != null) { if (piles[0] >= 0) l.Add(Tuple.Create(Tr._("Gauche"), piles[0])); if (piles[1] >= 0) l.Add(Tuple.Create(Tr._("Droite"), piles[1])); if (piles[2] >= 0) l.Add(Tuple.Create(Tr._("Boîtier"), piles[2])); } else if (a.Connecte && a.Pile >= 0) l.Add(Tuple.Create(Tr._("Batterie"), a.Pile));
            string c = a.Nom + "|" + etat + "|" + cours + string.Join(",", l.Select(x => x.Item1 + x.Item2)); if (c == cle) { Tenir(); return; } bool premier = cle == null; cle = c; var vieux = dedans; dedans = new Canvas { Width = L, Height = 300 }; Action<FrameworkElement, double, double> mettre = (e, x, y) => { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); dedans.Children.Add(e); };
            if (scene == null) scene = Portrait.Scene(a.Genre, L - 16, 98, !essai); else ((Canvas)scene.Parent).Children.Remove(scene); mettre(scene, 8, 14); var n = Mot(a.Nom, 14.5, FontWeights.SemiBold, "#FFFFFF"); n.Width = L - 32; mettre(n, 16, 117); var s = Mot(etat, 12, FontWeights.Normal, "#A6FFFFFF"); s.Width = L - 32; mettre(s, 16, 136.5); double yb = 164;
            if (l.Count > 0) { double e = 62, x0 = L / 2 - (l.Count - 1) * e / 2; for (int i = 0; i < l.Count; i++) { double cx = x0 + i * e; mettre(new Anneau(31, l[i].Item2 / 100.0, premier && !essai), cx - 15.5, yb); var p = Mot(Tr.Pour(l[i].Item2), 11.5, FontWeights.SemiBold, "#FFFFFF"); p.Width = e; mettre(p, cx - e / 2, yb + 35); var t = Mot(l[i].Item1, 10.5, FontWeights.Normal, "#8CFFFFFF"); t.Width = e; mettre(t, cx - e / 2, yb + 50); } yb += 74; }
            if (bouton) { var b = new Border { Width = L - 28, Height = 32, CornerRadius = new CornerRadius(16), Background = Dessin.B(cours ? "#30FFFFFF" : Ton.Code), Child = new TextBlock { Text = cours ? Tr._("Connexion…") : a.Souci != null ? Tr._("Réessayer") : Tr._("Connecter"), FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = Dessin.B(cours ? "#8CFFFFFF" : "#FFFFFF"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 1) } }; if (!cours) { b.Cursor = Cursors.Hand; Ui.Reagir(b, 1.02); b.MouseLeftButtonUp += async delegate { try { await Bt.Basculer(a); } catch (Exception x) { Journal.Noter("bluetooth", x); } Refaire(); }; } mettre(b, 14, yb); yb += 46; }
            var croix = new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(11), Background = Dessin.B("#4DFFFFFF"), Cursor = Cursors.Hand, Opacity = 0, ToolTip = Tr._("Fermer"), Child = new Sym("croix", 10, Brushes.White) }; croix.MouseLeftButtonUp += delegate { Quitter(); }; mettre(croix, 9, 9); dedans.Background = Brushes.Transparent; dedans.MouseEnter += delegate { croix.BeginAnimation(OpacityProperty, Ui.Anim(croix.Opacity, 1, 140)); }; dedans.MouseLeave += delegate { croix.BeginAnimation(OpacityProperty, Ui.Anim(croix.Opacity, 0, 200)); };
            Canvas.SetLeft(dedans, X0); Canvas.SetTop(dedans, Y0); Panel.SetZIndex(dedans, 5); toile.Children.Add(dedans); dedans.Height = yb; if (vieux != null) toile.Children.Remove(vieux); if (!essai && premier) Centre.Naitre(dedans, 170, 260, 10); Grandir(yb, premier); Tenir();
        }
        // La plaque change de taille comme une goutte ; a la fin, un verre neuf prend sa place.
        void Grandir(double y, bool premier)
        {
            if (y == haut) return; haut = y; var n = new Plaque(X0, Y0, L, y, 26); n.Cuire(zone, Left, Top, .38); if (essai || !Nappe.Possible) { if (fond != null) toile.Children.Remove(fond); fond = n; toile.Children.Insert(0, n); if (!essai && premier) n.Entrer(0); return; }
            nappe.Eteindre(); var v = fond; if (premier) { v = fond = n; toile.Children.Insert(0, n); } nappe.Allumer(3); nappe.Tete = v; var b = nappe.Liberer(v); if (premier) b.Partir(new Rect(X0 + L * .55, Y0 - 4, L * .36, 26), 13); b.Viser(new Rect(X0, Y0, L, y), 26); b.Raideur = 230; b.Frein = 22; if (!premier) nappe.Fini = delegate { toile.Children.Remove(v); fond = n; toile.Children.Insert(0, n); };
        }
        void Tenir() { reste.Stop(); if (essai || a.EnCours) return; reste.Interval = TimeSpan.FromMilliseconds(a.Connecte ? 6500 : 15000); reste.Start(); }
        void Quitter()
        {
            if (ferme) return; ferme = true; reste.Stop(); Annonces.Arreter(); if (ouverte == this) ouverte = null; IsHitTestVisible = false; dedans.BeginAnimation(OpacityProperty, Ui.Anim(dedans.Opacity, 0, 110)); if (Nappe.Possible && fond != null) { nappe.Allumer(3); nappe.Tete = fond; var b = nappe.Liberer(fond); b.Viser(new Rect(X0 + L * .55, Y0 - 6, L * .36, 24), 12); b.Raideur = 300; b.Frein = 32; } var o = Ui.Anim(1, 0, 150); o.BeginTime = TimeSpan.FromMilliseconds(150); toile.BeginAnimation(OpacityProperty, o);
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(330) }; t.Tick += delegate { t.Stop(); nappe.Eteindre(); Close(); }; t.Start();
        }
        // Les etats, cote a cote, sur le fond d'ecran.
        public static BitmapSource Apercu()
        {
            var g = new Canvas { Width = 5 * 284, Height = 330, Background = Dessin.B("#20304A") }; System.Windows.Documents.TextElement.SetFontFamily(g, Police.Texte); int i = 0; foreach (var x in new[] { new Bt.Appareil { Nom = "Aurora Buds", Genre = "ecouteurs", Connecte = true, Pile = 80 }, new Bt.Appareil { Nom = "Aurora Buds", Genre = "ecouteurs", Connecte = true, Pile = 80 }, new Bt.Appareil { Nom = "Aurora Buds", Genre = "ecouteurs", EnCours = true }, new Bt.Appareil { Nom = "Orbit Max", Genre = "casque" }, new Bt.Appareil { Nom = "Orbit Max", Genre = "casque", Connecte = true, Pile = 62 } }) { var c = new CarteEcouteurs(x, true); if (i == 0) c.piles = new[] { 78, 76, 14 }; c.Refaire(); c.Content = null; c.toile.Width = 284; c.toile.Height = 330; Canvas.SetLeft(c.toile, i++ * 284); g.Children.Add(c.toile); }
            return Dessin.Rendu(g, (int)g.Width, (int)g.Height);
        }
    }
}
