// GlowUp, la carte des ecouteurs : quand ils se relient a l'ordinateur, une petite plaque de verre sort sous la barre, en haut a droite. Ils y tournent en 3D avec leur boitier, leur batterie dessous.
// Les formes sont sculptees ici, par le calcul (aucune image, aucun modele repris) : une surface tiree d'une fonction de distance, une seule fois, puis gardee. C# 5 / WPF.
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
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using Windows.Devices.Bluetooth.Advertisement;

namespace GlowUp
{
    // Des formes rondes, fondues les unes dans les autres. « f » : distance signee (negative dedans).
    static class Sculpture
    {
        static double Ovale(double x, double y, double z, double cx, double cy, double cz, double a, double b, double c) { x -= cx; y -= cy; z -= cz; double k0 = Math.Sqrt(x * x / a / a + y * y / b / b + z * z / c / c), k1 = Math.Sqrt(x * x / a / a / a / a + y * y / b / b / b / b + z * z / c / c / c / c); return k1 < 1e-9 ? -Math.Min(a, Math.Min(b, c)) : k0 * (k0 - 1) / k1; }
        static double Tige(double x, double y, double z, double ax, double ay, double az, double bx, double by, double bz, double r) { double px = x - ax, py = y - ay, pz = z - az, dx = bx - ax, dy = by - ay, dz = bz - az, t = Math.Max(0, Math.Min(1, (px * dx + py * dy + pz * dz) / (dx * dx + dy * dy + dz * dz))); px -= t * dx; py -= t * dy; pz -= t * dz; return Math.Sqrt(px * px + py * py + pz * pz) - r; }
        static double Pave(double x, double y, double z, double a, double b, double c, double r) { double u = Math.Abs(x) - a + r, v = Math.Abs(y) - b + r, w = Math.Abs(z) - c + r, m = Math.Max(u, 0), n = Math.Max(v, 0), o = Math.Max(w, 0); return Math.Sqrt(m * m + n * n + o * o) + Math.Min(0, Math.Max(u, Math.Max(v, w))) - r; }
        static double Unir(double a, double b, double k) { double h = Math.Max(k - Math.Abs(a - b), 0) / k; return Math.Min(a, b) - h * h * h * k / 6; }

        // La surface : un point par case traversee, un carre par arete coupee.
        static MeshGeometry3D Tirer(Func<double, double, double, double> f, double r, int n, double ox = 0, double oy = 0, double oz = 0)
        {
            double pas = 2 * r / n; int m = n + 1; var v = new double[m * m * m]; for (int k = 0, i = 0; k < m; k++) for (int j = 0; j < m; j++) for (int l = 0; l < m; l++, i++) v[i] = f(l * pas - r + ox, j * pas - r + oy, k * pas - r + oz); var rang = new int[n * n * n]; var g = new MeshGeometry3D(); Func<int, int, int, int> co = (x, y, z) => x + m * (y + m * z), ca = (x, y, z) => x + n * (y + n * z);
            for (int z = 0; z < n; z++) for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                    {
                        rang[ca(x, y, z)] = -1; if (Math.Abs(v[co(x, y, z)]) > 3.2 * pas) continue; /* loin de la surface */ double sx = 0, sy = 0, sz = 0; int nb = 0; for (int e = 0; e < 12; e++)
                        {
                            int axe = e >> 2, a = e & 1, b = e >> 1 & 1; int x0 = x + (axe == 0 ? 0 : a), y0 = y + (axe == 1 ? 0 : axe == 0 ? a : b), z0 = z + (axe == 2 ? 0 : b), x1 = x0 + (axe == 0 ? 1 : 0), y1 = y0 + (axe == 1 ? 1 : 0), z1 = z0 + (axe == 2 ? 1 : 0); double p = v[co(x0, y0, z0)], q = v[co(x1, y1, z1)]; if (p < 0 == q < 0) continue; double t = p / (p - q); sx += x0 + t * (x1 - x0); sy += y0 + t * (y1 - y0); sz += z0 + t * (z1 - z0); nb++;
                        }
                        if (nb == 0) continue; double px = sx / nb * pas - r + ox, py = sy / nb * pas - r + oy, pz = sz / nb * pas - r + oz; const double h = .012; var no = new Vector3D(f(px + h, py, pz) - f(px - h, py, pz), f(px, py + h, pz) - f(px, py - h, pz), f(px, py, pz + h) - f(px, py, pz - h)); no.Normalize(); double d = f(px, py, pz); rang[ca(x, y, z)] = g.Positions.Count; g.Positions.Add(new Point3D(px - d * no.X, py - d * no.Y, pz - d * no.Z)); g.Normals.Add(no);
                    }
            Action<int, int, int, int, bool> carre = (a, b, c, d, sens) => { if (a < 0 || b < 0 || c < 0 || d < 0) return; foreach (var i in sens ? new[] { a, b, c, a, c, d } : new[] { a, c, b, a, d, c }) g.TriangleIndices.Add(i); };
            for (int z = 1; z < n; z++) for (int y = 1; y < n; y++) for (int x = 1; x < n; x++)
                    {
                        bool o = v[co(x, y, z)] < 0; if (o != v[co(x + 1, y, z)] < 0) carre(rang[ca(x, y - 1, z - 1)], rang[ca(x, y, z - 1)], rang[ca(x, y, z)], rang[ca(x, y - 1, z)], o); if (o != v[co(x, y + 1, z)] < 0) carre(rang[ca(x - 1, y, z - 1)], rang[ca(x - 1, y, z)], rang[ca(x, y, z)], rang[ca(x, y, z - 1)], o); if (o != v[co(x, y, z + 1)] < 0) carre(rang[ca(x - 1, y - 1, z)], rang[ca(x, y - 1, z)], rang[ca(x, y, z)], rang[ca(x - 1, y, z)], o);
                    }
            g.Freeze(); return g;
        }
        // Le trait qui separe le couvercle du boitier.
        static MeshGeometry3D Ruban(double a, double c, double r, double y, double e)
        {
            var g = new MeshGeometry3D(); const int N = 96; for (int i = 0; i <= N; i++) { double t = 2 * Math.PI * i / N, co = Math.Cos(t), si = Math.Sin(t), x = Math.Sign(co) * (a - r) + r * co, z = Math.Sign(si) * (c - r) + r * si; foreach (var h in new[] { y - e, y + e }) { g.Positions.Add(new Point3D(x, h, z)); g.Normals.Add(new Vector3D(co, 0, si)); } if (i < N) { int b = 2 * i; foreach (var k in new[] { b, b + 1, b + 3, b, b + 3, b + 2 }) g.TriangleIndices.Add(k); } } g.Freeze(); return g;
        }
        static Material Matiere(string c, double brillance) { var m = new MaterialGroup(); m.Children.Add(new DiffuseMaterial(Dessin.B(c))); if (brillance > 0) m.Children.Add(new SpecularMaterial(new SolidColorBrush(Color.FromArgb((byte)(255 * brillance), 255, 255, 255)), 38)); m.Freeze(); return m; }
        static GeometryModel3D Piece(MeshGeometry3D g, string c, double brillance) { var m = Matiere(c, brillance); var x = new GeometryModel3D(g, m) { BackMaterial = m }; x.Freeze(); return x; }

        static Model3DGroup bouton, etui, arceau; // faits une fois, hors de l'ecran
        static Model3DGroup Groupe(params Model3D[] l) { var g = new Model3DGroup(); foreach (var x in l) g.Children.Add(x); g.Freeze(); return g; }
        static Model3D[] Oreillette(int s)
        {
            const double dx = .60; Func<Func<double, double, double, double>, Func<double, double, double, double>> pose = f => (x, y, z) => f(s * x - dx, y, z);
            return new Model3D[] { Piece(Tirer(pose((x, y, z) => Unir(Ovale(x, y, z, 0, .52, .02, .40, .40, .37), Tige(x, y, z, .06, .50, -.10, .13, -.74, -.10, .148), .30)), .98, 54, s * .62), "#F3F3F6", .55), Piece(Tirer(pose((x, y, z) => Ovale(x, y, z, -.28, .53, .20, .19, .24, .24)), .29, 18, s * (dx - .28), .53, .20), "#CFCFD6", .1), Piece(Tirer(pose((x, y, z) => Ovale(x, y, z, .335, .60, -.10, .070, .155, .075)), .19, 18, s * (dx + .335), .60, -.10), "#26262B", .5), Piece(Tirer(pose((x, y, z) => Ovale(x, y, z, .135, -.845, -.10, .118, .052, .118)), .15, 16, s * (dx + .135), -.845, -.10), "#A9A9B2", .5) };
        }
        public static void Preparer(string genre) { lock (typeof(Sculpture)) { if (genre == "casque") { if (arceau == null) Casque(); } else if (etui == null) Boutons(); } }
        static void Casque() { arceau = Groupe(Piece(Tirer((x, y, z) => { double q = Math.Sqrt(x * x + (y + .02) * (y + .02)) - .80; return Math.Max(Math.Sqrt(q * q + z * z * .55) - .066, -y - .05); }, 1.15, 62), "#E4E4EA", .5), Piece(Tirer((x, y, z) => Pave(Math.Abs(x) - .82, y + .20, z, .15, .44, .36, .15), 1.15, 62), "#F3F3F6", .55), Piece(Tirer((x, y, z) => Pave(Math.Abs(x) - .63, y + .20, z, .10, .38, .31, .10), 1.15, 62), "#3A3A41", .15)); }
        static void Boutons() { var d = System.Threading.Tasks.Task.Run(delegate { return Oreillette(1); }); var g = Oreillette(-1); bouton = Groupe(d.Result.Concat(g).ToArray()); etui = Groupe(Piece(Tirer((x, y, z) => Pave(x, y, z, .90, .70, .36, .36), 1.15, 58), "#F3F3F6", .6), Piece(Ruban(.903, .363, .363, .26, .011), "#9A9AA4", 0), Piece(Tirer((x, y, z) => Ovale(x, y, z, 0, -.02, .355, .040, .040, .030), .055, 12, 0, -.02, .355), "#30D158", 0)); }

        // Un objet pose dans la scene, qui tourne sur lui-meme.
        static Model3D Poser(Model3D m, double x, double taille, double angle, bool bouge, double tour)
        {
            var g = new Model3DGroup(); g.Children.Add(m); var a = new AxisAngleRotation3D(new Vector3D(0, 1, 0), angle); if (bouge) a.BeginAnimation(AxisAngleRotation3D.AngleProperty, new DoubleAnimation(angle - 150, angle, TimeSpan.FromMilliseconds(1100)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }); if (bouge) { var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1060) }; t.Tick += delegate { t.Stop(); a.BeginAnimation(AxisAngleRotation3D.AngleProperty, new DoubleAnimation(a.Angle, a.Angle + 360, TimeSpan.FromSeconds(tour)) { RepeatBehavior = RepeatBehavior.Forever }); }; t.Start(); }
            var tr = new Transform3DGroup(); tr.Children.Add(new ScaleTransform3D(taille, taille, taille)); tr.Children.Add(new RotateTransform3D(a)); tr.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1, 0, 0), 9))); tr.Children.Add(new TranslateTransform3D(x, 0, 0)); g.Transform = tr; return g;
        }
        public static Viewport3D Scene(string genre, double l, double h, bool bouge)
        {
            Preparer(genre); var s = new Model3DGroup(); s.Children.Add(new AmbientLight(Dessin.C("#7E7E82"))); s.Children.Add(new DirectionalLight(Dessin.C("#9C9C9E"), new Vector3D(-.45, -.8, -1))); s.Children.Add(new DirectionalLight(Dessin.C("#30343C"), new Vector3D(1, .3, -.4)));
            if (genre == "casque") s.Children.Add(Poser(arceau, 0, 1.12, -28, bouge, 9)); else { s.Children.Add(Poser(bouton, -1.16, .98, -18, bouge, 8)); s.Children.Add(Poser(etui, 1.16, .92, 24, bouge, 10)); }
            var v = new Viewport3D { Width = l, Height = h, IsHitTestVisible = false, Camera = new PerspectiveCamera(new Point3D(0, 0, 10), new Vector3D(0, 0, -1), new Vector3D(0, 1, 0), 2 * Math.Atan(1.18 * l / h / 10) * 180 / Math.PI) }; v.Children.Add(new ModelVisual3D { Content = s }); return v;
        }
    }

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

    // Les vraies images, quand elles sont la : « perso\\ecouteurs-embouts.png » et « ecouteurs-sans.png » (864 x 392, fond transparent, la paire a gauche et le boitier a droite). Sans elles, la sculpture les remplace.
    static class Portrait
    {
        static readonly string[] noms = { "embouts", "sans" }; static readonly BitmapSource[] lus = new BitmapSource[2]; static string Chemin(int n) { return System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "perso", "ecouteurs-" + noms[n] + ".png"); }
        public static bool Possible { get { return System.IO.File.Exists(Chemin(0)) && System.IO.File.Exists(Chemin(1)); } }
        public static int Choix { get { return Reglages.Texte("ecouteursimage", "embouts") == "sans" ? 1 : 0; } set { Reglages.Ecrire("ecouteursimage", noms[value]); } }
        public static bool Vaut(string genre) { return genre == "ecouteurs" && Possible; }
        public static BitmapSource Lire(int n) { lock (noms) return lus[n] ?? (lus[n] = (BitmapSource)Dessin.Decoder(Chemin(n), 432)); }
        static Image Morceau(BitmapSource b, double l, double h, bool gauche) { int w = b.PixelWidth, c = w * 112 / 216; var i = new Image { Source = new CroppedBitmap(b, gauche ? new Int32Rect(0, 0, c, b.PixelHeight) : new Int32Rect(c, 0, w - c, b.PixelHeight)), Width = gauche ? l * c / w : l * (w - c) / w, Height = h, Stretch = Stretch.Fill }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); return i; }
        // Le boitier arrive, puis les ecouteurs en sortent.
        public static FrameworkElement Scene(double l, double h, bool bouge)
        {
            var b = Lire(Choix); var c = new Canvas { Width = l, Height = h, IsHitTestVisible = false }; var paire = Morceau(b, l, h, true); var boite = Morceau(b, l, h, false); Canvas.SetLeft(boite, paire.Width); c.Children.Add(paire); c.Children.Add(boite); if (!bouge) return c;
            var z = new ScaleTransform(1, 1); boite.RenderTransformOrigin = new Point(.5, .5); boite.RenderTransform = z; var g = new DoubleAnimation(.86, 1, TimeSpan.FromMilliseconds(620)) { EasingFunction = new Elan { Rebond = .45 } }; z.BeginAnimation(ScaleTransform.ScaleXProperty, g); z.BeginAnimation(ScaleTransform.ScaleYProperty, g);
            var t = new TranslateTransform(); var d = TimeSpan.FromMilliseconds(300); paire.RenderTransform = t; paire.Opacity = 0; var o = Ui.Anim(0, 1, 260); o.BeginTime = d; paire.BeginAnimation(UIElement.OpacityProperty, o); t.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(34, 0, TimeSpan.FromMilliseconds(700)) { BeginTime = d, FillBehavior = FillBehavior.HoldEnd, EasingFunction = new Elan { Rebond = .4 } }); return c;
        }
        public static FrameworkElement Vignette(int n) { var i = new Image { Source = Lire(n), Width = 122, Height = 122 * 98 / 216.0, Stretch = Stretch.Fill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); return i; }
    }

    class CarteEcouteurs : Vitre
    {
        const double L = 232, X0 = 26, Y0 = 22; static CarteEcouteurs ouverte; readonly Canvas toile = new Canvas(); readonly Zone zone; readonly Nappe nappe; readonly DispatcherTimer reste = new DispatcherTimer(); readonly bool essai; Plaque fond; Canvas dedans; Bt.Appareil a; int[] piles; string cle; double haut; bool ferme; FrameworkElement scene; IntPtr h;
        public static bool Voulue(Bt.Appareil a) { return a != null && !a.Fil && (a.Genre == "ecouteurs" || a.Genre == "casque") && Reglages.Lire("carteecouteurs") && !Centre.Visible; }
        public static bool Active(Bt.Appareil a) { return ouverte != null && ouverte.a == a; }
        public static async void Montrer(Bt.Appareil a, bool force = false)
        {
            if (!force && !Voulue(a)) return; try { string g = a.Genre; await Task.Run(delegate { if (Portrait.Vaut(g)) Portrait.Lire(Portrait.Choix); else Sculpture.Preparer(g); }); if (ouverte == null) { ouverte = new CarteEcouteurs(a, false); ouverte.Show(); } else if (ouverte.a != a) { if (ouverte.a.Genre != g) ouverte.scene = null; ouverte.a = a; ouverte.piles = null; ouverte.cle = null; } var c = ouverte; c.Refaire(); if (a.Connecte && a.Genre == "ecouteurs") Annonces.Guetter(delegate(int[] p) { if (c.ferme || c.a != a) return; if (c.piles != null) for (int i = 0; i < 3; i++) if (p[i] < 0) p[i] = c.piles[i]; c.piles = p; c.Refaire(); }); } catch (Exception e) { Journal.Noter("ecouteurs", e); }
        }
        public static void Revoir(Bt.Appareil a) { if (Active(a)) ouverte.Refaire(); }
        public static void Ranger(Bt.Appareil a) { if (Active(a)) ouverte.Quitter(); }
        // Une autre image choisie : la carte ouverte la prend tout de suite.
        public static void Changer() { var c = ouverte; if (c == null || c.ferme) return; c.scene = null; c.cle = null; c.Refaire(); }
        // Le bouton « Voir la carte » des Reglages : les siens, ou un exemple s'il n'en a pas.
        public static void Essayer() { var l = Bt.Liste.Where(x => x.Genre == "ecouteurs" || x.Genre == "casque").ToList(); Montrer(l.OrderByDescending(x => (x.Connecte ? 2 : 0) + (x.Genre == "ecouteurs" ? 1 : 0)).FirstOrDefault() ?? new Bt.Appareil { Nom = Tr._("Tes écouteurs"), Genre = "ecouteurs", Connecte = true, Pile = 80 }, true); }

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
            if (scene == null) scene = Portrait.Vaut(a.Genre) ? Portrait.Scene(L - 16, 98, !essai) : Sculpture.Scene(a.Genre, L - 16, 98, !essai); else ((Canvas)scene.Parent).Children.Remove(scene); mettre(scene, 8, 14); var n = Mot(a.Nom, 14.5, FontWeights.SemiBold, "#FFFFFF"); n.Width = L - 32; mettre(n, 16, 117); var s = Mot(etat, 12, FontWeights.Normal, "#A6FFFFFF"); s.Width = L - 32; mettre(s, 16, 136.5); double yb = 164;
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
            var g = new Canvas { Width = 4 * 284, Height = 330, Background = Dessin.B("#20304A") }; System.Windows.Documents.TextElement.SetFontFamily(g, Police.Texte); int i = 0; foreach (var x in new[] { new Bt.Appareil { Nom = "Aurora Buds", Genre = "ecouteurs", Connecte = true, Pile = 80 }, new Bt.Appareil { Nom = "Aurora Buds", Genre = "ecouteurs", Connecte = true, Pile = 80 }, new Bt.Appareil { Nom = "Aurora Buds", Genre = "ecouteurs", EnCours = true }, new Bt.Appareil { Nom = "Orbit Max", Genre = "casque" } }) { var c = new CarteEcouteurs(x, true); if (i == 0) c.piles = new[] { 78, 76, 14 }; c.Refaire(); c.Content = null; c.toile.Width = 284; c.toile.Height = 330; Canvas.SetLeft(c.toile, i++ * 284); g.Children.Add(c.toile); }
            return Dessin.Rendu(g, (int)g.Width, (int)g.Height);
        }
    }
}
