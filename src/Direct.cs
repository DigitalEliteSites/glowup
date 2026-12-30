// GlowUp, Liquid Glass en direct : la carte graphique dessine le verre, et l'image de ce qu'il y a derriere est relue tant que ca bouge. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace GlowUp
{
    // Une plaque dessinee par la carte graphique (verre.hlsl). Se courber, briller, suivre : des nombres a changer, rien a recalculer.
    class EffetVerre : ShaderEffect
    {
        static readonly PixelShader ps = Charger(); static PixelShader Charger() { var p = new PixelShader(); p.SetStreamSource(new System.IO.MemoryStream(Convert.FromBase64String(Nuanceur.Verre))); p.Freeze(); return p; }
        static DependencyProperty P(string n, Type t, object v, int c) { return DependencyProperty.Register(n, t, typeof(EffetVerre), new UIPropertyMetadata(v, PixelShaderConstantCallback(c))); }
        public static readonly DependencyProperty ImageProperty = RegisterPixelShaderSamplerProperty("Image", typeof(EffetVerre), 0, SamplingMode.Bilinear),
            TailleProperty = P("Taille", typeof(Point4D), new Point4D(), 0), FormeProperty = P("Forme", typeof(Point4D), new Point4D(), 1), LieuProperty = P("Lieu", typeof(Point4D), new Point4D(), 2), ReglageProperty = P("Reglage", typeof(Point4D), new Point4D(), 3), ForceProperty = P("Force", typeof(double), 1.0, 4), TourProperty = P("Tour", typeof(double), 0.0, 5), TeinteProperty = P("Teinte", typeof(double), 0.0, 6), DoigtProperty = P("Doigt", typeof(Point4D), new Point4D(), 7),
            LueurProperty = DependencyProperty.Register("Lueur", typeof(double), typeof(EffetVerre), new PropertyMetadata(0.0, Eclairer)), EtendueProperty = DependencyProperty.Register("Etendue", typeof(double), typeof(EffetVerre), new PropertyMetadata(40.0, Eclairer));
        public Point Doigt; static void Eclairer(DependencyObject d, DependencyPropertyChangedEventArgs a) { var e = (EffetVerre)d; e.SetValue(DoigtProperty, new Point4D(e.Doigt.X, e.Doigt.Y, (double)e.GetValue(LueurProperty), (double)e.GetValue(EtendueProperty))); }
        // Le programme est commun a toutes les plaques, et WPF y accroche chaque effet : sans l'en detacher, aucune plaque fermee ne serait jamais liberee.
        public void Allumer(bool oui) { PixelShader = oui ? ps : null; }
        public EffetVerre() { PixelShader = ps; foreach (var p in new[] { ImageProperty, TailleProperty, FormeProperty, LieuProperty, ReglageProperty, ForceProperty, TourProperty, TeinteProperty, DoigtProperty }) UpdateShaderValue(p); }
    }

    // Un seul fil pour tout GlowUp. Rien n'a bouge derriere : il ne fait rien et regarde de moins en moins souvent.
    // Aucune plaque ouverte : il s'arrete. L'image ne sert qu'a dessiner le verre, elle n'est ni gardee ni ecrite.
    static class Direct
    {
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();

        class Vitre { public Scene S; public double X, Y, L, H, Voile, Teinte, Vise, Place; public EffetVerre E; public Window Fenetre; public volatile bool Vue; public double Dec; public volatile int DecA; public WriteableBitmap Image; public int Li, Hi, Hf, Ls; public byte[] Px; public bool Neuve, Glisse, Mobile; public Action<Point4D> Libre; }
        // Px : le morceau d'ecran de la plaque, et dessous le meme en flou et reduit. A chaque plaque juste ce qu'il lui faut, a l'echelle 1 : avec une grande image commune,
        // WPF la redimensionnait par le processeur pour chaque plaque. Toutes celles d'une meme zone viennent de la meme capture.
        class Scene { public Zone Z; public volatile Vitre[] Vitres = new Vitre[0]; public Dispatcher Ui; public IntPtr H; public int X0, Y0, Ox, Oy, Dx, Dy, Calme, Refus, Ne = Environment.TickCount; public byte[] Brut, Suite; public bool Force; public volatile bool EnRoute; }

        static readonly ConditionalWeakTable<BitmapSource, Vitre> table = new ConditionalWeakTable<BitmapSource, Vitre>(); static readonly List<Scene> scenes = new List<Scene>(); static readonly object cle = new object(); static readonly uint moi = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
        static Dispatcher fil; static DispatcherTimer tic; static volatile bool mort; static int mortA, peine = 120000; static Aide aide; static int repos, pannes, panneA; static Scene derniere;
        public static uint Numero; public static double Attente; public static int Images, Relevees; public static string Etat { get { return (mort ? "arrete" : "en marche") + ", pannes " + pannes + ", loupe " + (aide == null ? "fermee" : aide.Partie ? "partie" : "ouverte") + ", scenes " + scenes.Count; } } // pour les mesures

        // Ecran agrandi par Windows, ou carte graphique trop ancienne : le verre reste une photo prise a l'ouverture (Lentille.cs).
        // Arrete par des pannes a repetition : on retente deux minutes plus tard, puis quatre, puis huit… une heure au plus.
        static bool Mort { get { if (mort && unchecked(Environment.TickCount - mortA) > peine) { peine = Math.Min(3600000, peine * 2); pannes = 0; mort = false; } return mort; } }
        static bool? carte; public static bool Possible { get { if (carte == null) { carte = RenderCapability.Tier >> 16 >= 2 && RenderCapability.IsPixelShaderVersionSupported(3, 0); PixelShader.InvalidPixelShaderEncountered += delegate { carte = false; }; } return carte == true && !Mort && Application.Current != null && Reglages.Lire("verrevif") && W32.Echelle <= 1.001; } }

        // --- cote fenetre ---
        public static BitmapSource Preparer(Zone z, double x, double y, double l, double h, double r, double voile, double ombre)
        {
            lock (z) return PreparerSeul(z, x, y, l, h, r, voile, ombre); // le fil du verre y range peut-etre une nouvelle image
        }
        static BitmapSource PreparerSeul(Zone z, double x, double y, double l, double h, double r, double voile, double ombre)
        {
            const int M = Verre.Marge; var s = z.Scene as Scene; if (s == null) z.Scene = s = new Scene { Z = z, X0 = z.X, Y0 = z.Y, Ui = Dispatcher.CurrentDispatcher };
            var v = new Vitre { S = s, X = x, Y = y, L = l, H = h, Voile = voile, Vue = true }; v.Teinte = v.Vise = Lentille.Teinter(z, x, y, l, h, voile); int L = (int)Math.Ceiling(l) + 2 * M, H = (int)Math.Ceiling(h) + 2 * M; var e = v.E = new EffetVerre(); v.Li = L; v.Hi = H; v.Ls = L * 4; v.Hf = H / 2 + 3; v.Px = new byte[v.Ls * (H + v.Hf)]; Point4D lieu; Remplir(v, z.Net ?? z.Px, true, out lieu); v.Image = new WriteableBitmap(L, H + v.Hf, 96, 96, PixelFormats.Bgr32, null);
            e.SetValue(EffetVerre.ImageProperty, Effect.ImplicitInput); e.SetValue(EffetVerre.LieuProperty, lieu); Verser(v); e.SetValue(EffetVerre.TailleProperty, new Point4D(L, H, l, h)); e.SetValue(EffetVerre.FormeProperty, new Point4D(Math.Min(r, Math.Min(l, h) / 2), Lentille.Biseau(l, h), ombre, M)); Regler(v); e.SetValue(EffetVerre.TeinteProperty, v.Teinte); table.Add(v.Image, v); return v.Image;
        }
        // Une surface dont la forme est dessinee ailleurs (Goutte.cs) : on ne lui donne que l'image de ce qu'il y a derriere. « lieu » recoit le decalage du flou, sa reduction et la hauteur totale.
        public static object Etendre(Zone z, double x, double y, int l, int h, Action<Point4D> lieu, Image i)
        {
            const int M = Verre.Marge; var s = new Scene { Z = z, X0 = z.X, Y0 = z.Y, Ui = Dispatcher.CurrentDispatcher }; z.Scene = s; var v = new Vitre { S = s, X = x + M, Y = y + M, L = l - 2 * M, H = h - 2 * M, Vue = true, Li = l, Hi = h, Ls = l * 4, Hf = h / 2 + 3, Libre = lieu }; v.Px = new byte[v.Ls * (h + v.Hf)]; Point4D p; Remplir(v, z.Net ?? z.Px, true, out p); v.Image = new WriteableBitmap(l, h + v.Hf, 96, 96, PixelFormats.Bgr32, null); Verser(v); i.Source = v.Image; i.Width = l; i.Height = h + v.Hf; lieu(p); return v;
        }
        // La meme chose, dans la scene des plaques deja ouvertes : une seule capture pour tout le monde.
        public static object Rejoindre(Zone z, double x, double y, int l, int h, Action<Point4D> lieu, Image i)
        {
            const int M = Verre.Marge; lock (z)
            {
                var s = z.Scene as Scene; if (s == null) z.Scene = s = new Scene { Z = z, X0 = z.X, Y0 = z.Y, Ui = Dispatcher.CurrentDispatcher }; var v = new Vitre { S = s, X = x + M, Y = y + M, L = l - 2 * M, H = h - 2 * M, Vue = true, Li = l, Hi = h, Ls = l * 4, Hf = h / 2 + 3, Libre = lieu }; v.Px = new byte[v.Ls * (h + v.Hf)]; Point4D p; Remplir(v, z.Net ?? z.Px, true, out p); v.Image = new WriteableBitmap(l, h + v.Hf, 96, 96, PixelFormats.Bgr32, null); Verser(v); i.Source = v.Image; i.Width = l; i.Height = h + v.Hf; lieu(p); return v;
            }
        }
        public static void Vivre(object o, IntPtr h) { Suivre((Vitre)o, h); }
        // Une surface qui se promene dans sa fenetre : elle montre aussitot ce qu'il y a sous sa nouvelle place, puis le fil du verre recentre sa capture sur elle.
        public static void Bouger(object o, double x, double y)
        {
            var v = (Vitre)o; x += Verre.Marge; y += Verre.Marge; v.Mobile = true; if (v.X == x && v.Y == y) return; v.X = x; v.Y = y; var z = v.S.Z; Point4D p; lock (z) { Remplir(v, z.Net ?? z.Px, true, out p); Verser(v); } v.Libre(p); if (v.S.Calme > 3 && v.S.H != IntPtr.Zero && fil != null) Faire(delegate { v.S.Calme = 0; Presser(); });
        }
        // La meme, plus grande ou plus petite. En attendant la capture suivante, ce qui depasse de l'ancienne repete son bord.
        public static object Retailler(object o, double x, double y, int l, int h, Image i)
        {
            var v = (Vitre)o; var z = v.S.Z; bool vif = v.S.H != IntPtr.Zero; Zone n = z; if (vif) lock (z) { n = new Zone { X = (int)Math.Round(x), Y = (int)Math.Round(y), L = l, H = h, Px = new byte[l * h * 4], Vive = true }; Decouper(z.Net ?? z.Px, z.L, z.H, n.X - z.X, n.Y - z.Y, n.Px, l, 0, h); }
            if (vif) Verre.Flouter(n, z.Flou); var r = (Vitre)Etendre(n, x, y, l, h, v.Libre, i); r.Mobile = true; if (vif) { r.S.Ne = Environment.TickCount - 1000; Suivre(r, v.S.H); } v.Vue = false; Lacher(v); return r;
        }
        public static void Quitter(object o) { ((Vitre)o).Vue = false; Lacher((Vitre)o); }
        static void Regler(Vitre v) { v.E.SetValue(EffetVerre.ReglageProperty, new Point4D(Lentille.Vivacite, Lentille.Seuil(v.Voile) / 255, v.Place, 0)); }
        // Une plaque qui change de largeur sans changer d'image (le Dock sous la souris).
        public static void Tailler(Image i, double place, double l) { Vitre v; if (!table.TryGetValue((BitmapSource)i.Source, out v)) return; v.Place = place; v.E.SetValue(EffetVerre.TailleProperty, new Point4D(v.Li, v.Hi, l, v.H)); Regler(v); }
        // Une plaque qui se deplace dans sa fenetre (le Dock qui monte ou descend) : le verre montre ce qu'il traverse, il ne l'emporte pas avec lui.
        public static void Glisser(Image i, double dy)
        {
            Vitre v; if (!table.TryGetValue((BitmapSource)i.Source, out v) || Math.Round(v.Dec) == Math.Round(dy)) return; v.Dec = dy; v.DecA = Environment.TickCount | 1; var z = v.S.Z; Point4D lieu; lock (z) { Remplir(v, z.Net ?? z.Px, true, out lieu); Verser(v); } v.E.SetValue(EffetVerre.LieuProperty, lieu);
        }
        // Le verre s'eclaire de l'interieur, a partir du doigt. Renvoie faux si la plaque n'est pas dessinee par la carte graphique.
        public static bool Toucher(Image i, Point p, double force, bool lache)
        {
            var e = i == null ? null : i.Effect as EffetVerre; if (e == null) return false; if (lache && (double)e.GetValue(EffetVerre.LueurProperty) == 0 && force == 0 && !e.HasAnimatedProperties) return true; if (!lache) { e.Doigt = new Point(p.X + Verre.Marge, p.Y + Verre.Marge); e.BeginAnimation(EffetVerre.EtendueProperty, new DoubleAnimation(34, 150, TimeSpan.FromMilliseconds(520)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }); }
            e.BeginAnimation(EffetVerre.LueurProperty, new DoubleAnimation(lache ? 0 : force, TimeSpan.FromMilliseconds(lache ? 460 : 110)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }); return true;
        }
        static void Verser(Vitre v) { v.Image.WritePixels(new Int32Rect(0, 0, v.Li, v.Hi + v.Hf), v.Px, v.Ls, 0); }
        // Decoupe le morceau d'image de la plaque. Renvoie vrai s'il a change depuis la derniere fois.
        static bool Remplir(Vitre v, byte[] net, bool tout, out Point4D lieu)
        {
            var s = v.S; var z = s.Z; int k = z.S, x = (int)Math.Round(v.X + s.Dx) - z.X - Verre.Marge, y = (int)Math.Round(v.Y + v.Dec + s.Dy) - z.Y - Verre.Marge, xf = (int)Math.Floor((double)x / k), yf = (int)Math.Floor((double)y / k); lieu = new Point4D(x - xf * k, y - yf * k, k, v.Hi + v.Hf);
            if (!tout && x >= 0 && y >= 0 && x + v.Li <= z.L && y + v.Hi <= z.H && !Visible(net, (y * z.L + x) * 4, z.L * 4, v.Px, 0, v.Ls, v.Ls, v.Hi)) return false;
            bool a = Decouper(net, z.L, z.H, x, y, v.Px, v.Li, 0, v.Hi), b = Decouper(z.Px, z.Lp, z.Hp, xf, yf, v.Px, v.Li, v.Hi, v.Hf); return a | b;
        }
        [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)] static extern int memcmp(IntPtr a, IntPtr b, IntPtr n);
        // Hors de l'image, on repete son bord.
        static bool Decouper(byte[] s, int l, int h, int x, int y, byte[] d, int ld, int j0, int hd)
        {
            bool change = false; int g = Math.Max(0, Math.Min(ld - 1, -x)), n = Math.Max(1, Math.Min(ld, l - x) - g), xs = Math.Max(0, Math.Min(l - 1, x + g)); n = Math.Min(n, l - xs); var hs = GCHandle.Alloc(s, GCHandleType.Pinned); var hd2 = GCHandle.Alloc(d, GCHandleType.Pinned); try
            {
                IntPtr ps = hs.AddrOfPinnedObject(), pd = hd2.AddrOfPinnedObject(); for (int j = 0; j < hd; j++)
                {
                    int o = (Math.Max(0, Math.Min(h - 1, y + j)) * l + xs) * 4, q = ((j0 + j) * ld + g) * 4; if (memcmp(ps + o, pd + q, (IntPtr)(n * 4)) == 0) continue; change = true; Buffer.BlockCopy(s, o, d, q, n * 4);
                    for (int i = 0; i < g; i++) Buffer.BlockCopy(s, o, d, ((j0 + j) * ld + i) * 4, 4); for (int i = g + n; i < ld; i++) Buffer.BlockCopy(s, o + (n - 1) * 4, d, ((j0 + j) * ld + i) * 4, 4);
                }
            } finally { hs.Free(); hd2.Free(); } return change;
        }
        // La reserve de flou, sous la plaque : invisible, elle ne doit pas prendre de place.
        public static int Dessous(BitmapSource b) { Vitre v; return table.TryGetValue(b, out v) ? v.Hf : 0; }
        public static void Brancher(Image i)
        {
            Vitre v; if (i.Source == null || !table.TryGetValue(i.Source as BitmapSource, out v)) return; i.Effect = v.E; Action eteindre = delegate { i.Effect = null; v.E.Allumer(false); Lacher(v); }; EventHandler clos = delegate { eteindre(); }; bool ne = false;
            i.Loaded += delegate
            {
                var w = Window.GetWindow(i); if (w == null) return; if (i.Effect == null) { v.E.Allumer(true); i.Effect = v.E; } v.Vue = i.IsVisible; if (v.Fenetre != w) { v.Fenetre = w; w.Closed += clos; } Suivre(v, new WindowInteropHelper(w).Handle); if (ne) return; ne = true;
                // Le verre ne s'allume pas en fondu : il se courbe pendant qu'un reflet fait le tour du bord (« materialize »).
                if (unchecked(Environment.TickCount - v.S.Ne) >= 400) return; int ips = v.S.Vitres.Length > 6 ? 24 : 60; var f = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(420)) { EasingFunction = new BackEase { Amplitude = .5, EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.Stop }; var t = new DoubleAnimation(-2.2, 0, TimeSpan.FromMilliseconds(620)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.Stop }; Timeline.SetDesiredFrameRate(f, ips); Timeline.SetDesiredFrameRate(t, ips); v.E.BeginAnimation(EffetVerre.ForceProperty, f); v.E.BeginAnimation(EffetVerre.TourProperty, t);
            };
            i.Unloaded += delegate { if (v.Fenetre != null) { v.Fenetre.Closed -= clos; v.Fenetre = null; } eteindre(); }; i.IsVisibleChanged += delegate { v.Vue = i.IsVisible; if (v.Vue && ne && fil != null) Faire(delegate { v.S.Brut = null; v.S.Force = true; v.S.Calme = 0; Presser(); }); };
        }
        static void Suivre(Vitre v, IntPtr h)
        {
            var s = v.S; s.Vitres = s.Vitres.Where(x => x != v).Concat(new[] { v }).ToArray(); if (s.H != h) { s.H = h; W32.RECT r; if (W32.GetWindowRect(h, out r)) { s.Ox = r.L; s.Oy = r.T; } } Faire(delegate { if (!scenes.Contains(s)) scenes.Add(s); s.Calme = 0; repos = 0; Presser(); });
        }
        static void Lacher(Vitre v) { var s = v.S; s.Vitres = s.Vitres.Where(x => x != v).ToArray(); if (fil != null) Faire(delegate { scenes.RemoveAll(x => x.Vitres.Length == 0); }); }
        // La transparence vient de changer : tout le verre ouvert se retaille.
        public static void Reteinter() { if (fil == null) return; Faire(delegate { foreach (var s in scenes) { s.Brut = null; s.Force = true; s.Calme = 0; } Presser(); }); }
        static void Faire(Action a) { try { Fil().BeginInvoke(new Action(delegate { try { a(); } catch (Exception e) { Mourir(e); } })); } catch (Exception e) { Mourir(e); } }
        static Dispatcher Fil()
        {
            lock (cle)
            {
                if (fil != null) return fil; var pret = new ManualResetEvent(false); var t = new Thread(delegate() { tic = new DispatcherTimer(DispatcherPriority.Normal); tic.Tick += Battre; Numero = GetCurrentThreadId(); fil = Dispatcher.CurrentDispatcher; pret.Set(); Dispatcher.Run(); }) { IsBackground = true, Name = "verre" }; t.SetApartmentState(ApartmentState.STA); t.Start(); pret.WaitOne(3000); return fil;
            }
        }

        // --- cote verre ---
        static void Presser() { tic.Stop(); tic.Interval = TimeSpan.FromMilliseconds(1); tic.Start(); }
        static void Battre(object o, EventArgs e)
        {
            tic.Stop(); int attente = 250; try
            {
                foreach (var s in scenes) attente = Math.Min(attente, IsWindowVisible(s.H) ? Tour(s) : 100);
                if (scenes.Count == 0 && ++repos > 200) { Eteindre(); return; } // cinquante secondes sans verre
            }
            catch (Exception x) { Mourir(x); return; }
            tic.Interval = TimeSpan.FromMilliseconds(attente); tic.Start();
        }
        static int Tour(Scene s)
        {
            var l = s.Vitres.Where(v => v.Vue).ToArray(); if (l.Length == 0) return 100; int age = unchecked(Environment.TickCount - s.Ne); if (age < 440) return 440 - age; if (s.EnRoute) return 6; if (l.Any(v => v.DecA != 0 && unchecked(Environment.TickCount - v.DecA) < 90)) return 30; // l'ouverture et la glissade d'abord, elles ont besoin de toute la machine
            if (aide == null) { aide = new Aide((int)SystemParameters.PrimaryScreenWidth, (int)SystemParameters.PrimaryScreenHeight); derniere = null; }
            var ch = System.Diagnostics.Stopwatch.StartNew(); double attendu = Attente; bool change = Relever(s), bouge = false; if (change) s.Calme = 0; else s.Calme++;
            Point4D[] lieux = null; if (change) lock (s.Z) { lieux = new Point4D[l.Length]; for (int i = 0; i < l.Length; i++) { var v = l[i]; v.Neuve = Remplir(v, s.Brut, s.Force, out lieux[i]) || s.Force; if (v.Neuve && v.Libre == null) v.Vise = Lentille.Teinter(s.Z, v.X + s.Dx, v.Y + s.Dy, v.L, v.H, v.Voile); } s.Force = false; }
            // La teinte glisse vers sa nouvelle valeur au rythme des images : une animation de WPF par plaque redessinerait tout soixante fois par seconde.
            foreach (var v in l) { double e = v.Vise - v.Teinte; bool g = Math.Abs(e) > .004; if (g) v.Teinte = Math.Abs(e) < .02 ? v.Vise : v.Teinte + e * .3; if (!change) v.Neuve = false; v.Glisse = g; bouge |= g || v.Neuve; }
            if (bouge) { s.EnRoute = true; Images++; s.Ui.BeginInvoke(DispatcherPriority.Render, new Action(delegate { try { Peindre(l, lieux); } finally { s.EnRoute = false; } })); }
            if (!change) return bouge ? 22 : s.Refus > 8 ? 500 : s.Calme < 10 ? 22 : s.Calme < 40 ? 60 : 120;
            return Math.Max(l.Length > 8 ? 18 : 8, (int)(2 * (ch.Elapsed.TotalMilliseconds - (Attente - attendu)))); // jamais plus d'un tiers du temps a travailler
        }
        static void Peindre(Vitre[] l, Point4D[] lieux)
        {
            for (int i = 0; i < l.Length; i++) { var v = l[i]; if (v.Libre != null) { if (v.Neuve && v.Vue) { if (v.Mobile) { var z = v.S.Z; lock (z) Remplir(v, z.Net ?? z.Px, true, out lieux[i]); } Verser(v); v.Libre(lieux[i]); } continue; } if (v.Neuve) { Verser(v); v.E.SetValue(EffetVerre.LieuProperty, lieux[i]); Regler(v); } if (v.Glisse) v.E.SetValue(EffetVerre.TeinteProperty, v.Teinte); }
        }

        // L'image de l'ecran sans notre fenetre ni celles de GlowUp posees au-dessus : voir Loupe.cs. Renvoie vrai si elle a change.
        static bool Relever(Scene s)
        {
            if (aide.Partie) { if (aide.Sage) Eteindre(); else Panne("la loupe s'est arretee"); return false; } if (!aide.Prete) return false; var z = s.Z; W32.RECT r; if (!W32.GetWindowRect(s.H, out r)) return false;
            if (s.Vitres.Length == 1 && s.Vitres[0].Mobile) { var m = s.Vitres[0]; s.X0 = (int)Math.Round(m.X) - Verre.Marge; s.Y0 = (int)Math.Round(m.Y) - Verre.Marge; }
            int le = (int)SystemParameters.PrimaryScreenWidth, he = (int)SystemParameters.PrimaryScreenHeight, x0 = s.X0 + r.L - s.Ox, y0 = s.Y0 + r.T - s.Oy, x = Math.Max(0, Math.Min(le - z.L, x0)), y = Math.Max(0, Math.Min(he - z.H, y0)); if (z.L > le || z.H > he) return false;
            var d = new List<IntPtr> { s.H }; var w = s.H; for (int i = 0; i < 600 && (w = W32.GetWindow(w, 3)) != IntPtr.Zero; i++) { uint p; W32.GetWindowThreadProcessId(w, out p); if (p == moi && IsWindowVisible(w)) d.Add(w); }
            if (Loupe.Pixels + (long)z.L * z.H * 4 > aide.Place) { Eteindre(); return false; } // l'ecran a change de taille : une autre loupe, a la bonne mesure
            int rep; var ch = System.Diagnostics.Stopwatch.StartNew(); try { rep = aide.Demander(x, y, z.L, z.H, d.ToArray()); } catch (TimeoutException e) { if (aide.Sage) Eteindre(); else Panne(e.Message); return false; } Attente += ch.Elapsed.TotalMilliseconds; Relevees++; if (rep == Loupe.Refusee) { s.Refus++; return false; } s.Refus = 0; // ecran verrouille, bureau securise : on garde la derniere image et on redemande de loin en loin
            if (rep == Loupe.Pareille && derniere == s && s.Brut != null && z.X == x && z.Y == y) return false; int n = z.L * z.H * 4; derniere = s; bool place = z.X == x && z.Y == y; if (s.Suite == null) s.Suite = new byte[n]; Marshal.Copy(aide.Mem + Loupe.Pixels, s.Suite, 0, n); if (place && s.Brut != null && !Visible(s.Brut, 0, z.L * 4, s.Suite, 0, z.L * 4, z.L * 4, z.H)) return false; var t = s.Brut; s.Brut = s.Suite; s.Suite = t; lock (z) { z.X = x; z.Y = y; s.Dx = x0 - s.X0; s.Dy = y0 - s.Y0; z.S = 1; z.Px = s.Brut; Verre.Flouter(z, z.Flou); return true; }
        }
        // Un fond d'ecran qui ondule change de presque rien d'une image a l'autre : tant que l'ecart avec l'image montree ne se voit pas, on n'y touche pas.
        static bool Visible(byte[] a, int oa, int la, byte[] b, int ob, int lb, int ligne, int h)
        {
            for (int j = 0; j < h; j += 2) for (int i = oa + j * la, k = ob + j * lb, f = i + ligne; i < f; i += 4, k += 4) { int e = a[i + 1] - b[k + 1]; if (e > 4 || e < -4) return true; e = a[i + 2] - b[k + 2]; if (e > 4 || e < -4) return true; e = a[i] - b[k]; if (e > 6 || e < -6) return true; } return false;
        }
        static void Eteindre() { repos = 0; derniere = null; if (aide != null) { aide.Dispose(); aide = null; } }
        // La loupe est tombee : on en relance une, deux fois au plus par demi-heure. Ensuite le verre garde sa derniere image.
        static void Panne(string quoi) { Eteindre(); int t = Environment.TickCount; if (pannes > 0 && unchecked(t - panneA) > 1800000) pannes = 0; panneA = t; if (++pannes > 2) throw new InvalidOperationException(quoi); }
        static void Mourir(Exception e) { if (mort) return; mortA = Environment.TickCount; mort = true; Journal.Noter("verre", e); scenes.Clear(); try { Eteindre(); } catch (Exception) { } }
    }
}
