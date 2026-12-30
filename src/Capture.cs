// GlowUp, captures d'ecran comme sur un Mac : on trace une zone, on clique une fenetre (rendue avec ses coins ronds et son ombre) ou on prend tout l'ecran ;
// l'image est enregistree, copiee, et une vignette se pose en bas a droite : clic pour la voir, glisser pour la deposer dans une appli, vers la droite pour la ranger. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using GD = System.Drawing;
using GI = System.Drawing.Imaging;

namespace GlowUp
{
    static partial class W32
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct OPERATION { public IntPtr h; public uint quoi; public string de, vers; public ushort drapeaux; public bool annule; public IntPtr noms; public string titre; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHFileOperation(ref OPERATION o);
        public static void Dupliquer(IntPtr h, IEnumerable<string> f, string d) { var o = new OPERATION { h = h, quoi = 2, de = string.Join("\0", f) + "\0\0", vers = d + "\0\0", drapeaux = 0x40 | 0x8 }; SHFileOperation(ref o); } // « x - Copie », annulable avec Ctrl Z
        public static bool Jeter(string f) { var o = new OPERATION { quoi = 3, de = f + "\0\0", drapeaux = 0x40 | 0x10 | 0x4 }; return SHFileOperation(ref o) == 0; } // vers la Corbeille, jamais pour de bon
    }

    static class Photographe
    {
        public static bool Voulu { get { return Reglages.Lire("capture") && W32.Echelle <= 1.001; } } // ecran agrandi par Windows : son outil d'origine prend de vrais pixels, il garde la main
        public static void Lancer() { if (W32.Echelle > 1.001) { Barre.Ouvrir("ms-screenclip:"); return; } if (Viseur.Ouvert != null) { Viseur.Ouvert.Quitter(); return; } Vignette.Ranger(true); var v = new Viseur(null); Ui.Devant(v); }

        public static BitmapSource Ecran()
        {
            int l = (int)SystemParameters.PrimaryScreenWidth, h = (int)SystemParameters.PrimaryScreenHeight; using (var b = new GD.Bitmap(l, h, GI.PixelFormat.Format32bppRgb))
            {
                using (var g = GD.Graphics.FromImage(b)) g.CopyFromScreen(0, 0, 0, 0, new GD.Size(l, h)); var d = b.LockBits(new GD.Rectangle(0, 0, l, h), GI.ImageLockMode.ReadOnly, GI.PixelFormat.Format32bppRgb);
                try { var s = BitmapSource.Create(l, h, 96, 96, PixelFormats.Bgr32, null, d.Scan0, d.Stride * h, d.Stride); s.Freeze(); return s; } finally { b.UnlockBits(d); }
            }
        }
        public static string Dossier { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Screenshots"); } }

        public static void Garder(BitmapSource i)
        {
            string f = Path.Combine(Dossier, Tr._("Capture d’écran ") + DateTime.Now.ToString("yyyy-MM-dd") + Tr._(" à ") + DateTime.Now.ToString("HH.mm.ss") + ".png"); var ecrit = Task.Run(delegate { Directory.CreateDirectory(Dossier); Dessin.Png(i, f); return f; });
            Vignette.Montrer(i, ecrit); Copier(i); ecrit.ContinueWith(t => Journal.Noter("capture", t.Exception), TaskContinuationOptions.OnlyOnFaulted);
        }
        // Copiee sous deux formes : l'image simple, comprise partout, et le PNG, qui garde les coins ronds et l'ombre.
        public static void Copier(BitmapSource i)
        {
            Task.Run(delegate { var m = new MemoryStream(); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(i)); e.Save(m); return m; }).ContinueWith(t => Application.Current.Dispatcher.BeginInvoke(new Action(delegate
            {
                if (t.IsFaulted) return; var d = new DataObject(); d.SetImage(i.Format == PixelFormats.Bgr32 ? i : Aplatir(i)); d.SetData("PNG", t.Result, false); int n = 0; var r = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(80) }; Action essai = delegate { try { Clipboard.SetDataObject(d, true); r.Stop(); } catch (COMException e) { if (++n > 6) { r.Stop(); Journal.Noter("copie", e.Message); } else r.Start(); } }; r.Tick += delegate { essai(); }; essai(); // une autre appli peut tenir le presse-papiers un court instant
            })));
        }
        static BitmapSource Aplatir(BitmapSource i) { var v = new DrawingVisual(); var r = new Rect(0, 0, i.PixelWidth, i.PixelHeight); using (var d = v.RenderOpen()) { d.DrawRectangle(Brushes.White, null, r); d.DrawImage(i, r); } var t = new RenderTargetBitmap(i.PixelWidth, i.PixelHeight, 96, 96, PixelFormats.Pbgra32); t.Render(v); var f = new FormatConvertedBitmap(t, PixelFormats.Bgr32, null, 0); f.Freeze(); return f; }

        // Une fenetre seule : coins ronds, ombre douce, fond transparent.
        public static BitmapSource Detourer(BitmapSource i, bool ronde)
        {
            const int B = 44; int l = i.PixelWidth, h = i.PixelHeight; var g = new Grid { Width = l + 2 * B, Height = h + 2 * B }; double r = ronde ? 8 : 0;
            g.Children.Add(new Border { Margin = new Thickness(B), CornerRadius = new CornerRadius(r), Background = Brushes.Black, Effect = new DropShadowEffect { BlurRadius = 42, ShadowDepth = 12, Direction = 270, Opacity = .5 } });
            g.Children.Add(new Border { Margin = new Thickness(B), CornerRadius = new CornerRadius(r), Background = new ImageBrush(i) { Stretch = Stretch.Fill } }); var t = Dessin.Rendu(g, l + 2 * B, h + 2 * B); t.Freeze(); return t;
        }
    }

    // L'ecran est photographie avant l'ouverture : les menus et les videos restent comme ils etaient.
    class Viseur : Vitre
    {
        class Cible { public IntPtr H; public Rect Ou; public bool Pleine; }
        public static Viseur Ouvert; const int Zone = 0, Fenetre = 1;
        readonly BitmapSource photo; readonly List<Cible> fenetres = new List<Cible>(); readonly Grid racine = new Grid(); readonly System.Windows.Shapes.Path voile = new System.Windows.Shapes.Path { Fill = Dessin.B("#59000000"), IsHitTestVisible = false }, cadre = new System.Windows.Shapes.Path { Stroke = Brushes.White, StrokeThickness = 1, IsHitTestVisible = false, SnapsToDevicePixels = true };
        readonly Border mesure = new Border { CornerRadius = new CornerRadius(6), Background = Dessin.B("#CC1C1C1E"), Padding = new Thickness(7, 2, 7, 3), IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Visibility = Visibility.Collapsed }; readonly TextBlock chiffres = new TextBlock { FontSize = 11.5 };
        readonly double L = SystemParameters.PrimaryScreenWidth, H = SystemParameters.PrimaryScreenHeight; readonly IntPtr avant; Border outils; readonly Border[] modes = new Border[2]; int mode; bool tire, porte, ferme; Point a, b, pris; Cible vise;

        public Viseur(BitmapSource exemple)
        {
            Ouvert = this; avant = W32.GetForegroundWindow(); Ui.Preparer(this, false); Title = "GlowUp - capture"; Left = Top = 0; Width = L; Height = H; Background = Brushes.Black; FontFamily = Police.Texte; Cursor = Cursors.Cross; TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            var z = exemple == null ? Verre.Ecran((int)(L / 2 - 240), (int)H - 148, 480, 110, 18) : Verre.Papier((int)(L / 2 - 240), (int)H - 148, 480, 110, 18); photo = exemple ?? Photographe.Ecran();
            if (exemple == null) foreach (var h in LeDock.Fenetres()) if (!W32.IsIconic(h)) { var r = W32.Cadre(h); if (r.R > r.L && r.B > r.T) fenetres.Add(new Cible { H = h, Ou = new Rect(r.L, r.T, r.R - r.L, r.B - r.T), Pleine = W32.IsZoomed(h) }); }
            racine.Children.Add(new Image { Source = photo, Stretch = Stretch.None, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top }); racine.Children.Add(voile); racine.Children.Add(cadre); mesure.Child = chiffres; racine.Children.Add(mesure); Outiller(z); Content = racine; TextElement.SetForeground(racine, Brushes.White); TextElement.SetFontFamily(racine, Police.Texte); Changer(Zone);
            MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { a = b = Borner(e.GetPosition(racine)); if (mode == Zone) { tire = true; CaptureMouse(); Opaque(false); } }; MouseMove += delegate(object o, MouseEventArgs e) { Bouger(Borner(e.GetPosition(racine))); }; MouseLeftButtonUp += Lacher; MouseRightButtonUp += delegate { Quitter(); };
            PreviewKeyDown += delegate(object o, KeyEventArgs e) { e.Handled = true; if (e.Key == Key.Escape) Quitter(); else if (e.Key == Key.Enter) Tout(); else if (e.Key == Key.Space && tire) { if (!porte) { porte = true; pris = Borner(Mouse.GetPosition(racine)); } } else if (e.Key == Key.Space && !e.IsRepeat) Changer(1 - mode); else if (e.Key == Key.Snapshot) Quitter(); else e.Handled = false; }; PreviewKeyUp += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Space) porte = false; };
            Deactivated += delegate { Quitter(); }; Closing += delegate { ferme = true; }; Closed += delegate { if (Ouvert == this) Ouvert = null; var v = Vers; Vers = null; if (v != null) v(null); };
        }
        Point Borner(Point p) { return new Point(Math.Max(0, Math.Min(L, Math.Round(p.X))), Math.Max(0, Math.Min(H, Math.Round(p.Y)))); }
        void Opaque(bool oui) { outils.IsHitTestVisible = oui; outils.BeginAnimation(OpacityProperty, Ui.Anim(outils.Opacity, oui ? 1 : 0, 120)); }

        // --- la barre d'outils, en bas ---
        void Outiller(Zone z)
        {
            var p = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; p.Children.Add(Outil("croix", Tr._("Annuler"), "Échap", Quitter)); p.Children.Add(Trait()); modes[Zone] = Outil("capture", Tr._("Zone"), Tr._("Trace un rectangle"), delegate { Changer(Zone); }); modes[Fenetre] = Outil("fenetres", Tr._("Fenêtre"), Tr._("Espace"), delegate { Changer(Fenetre); }); p.Children.Add(modes[Zone]); p.Children.Add(modes[Fenetre]); p.Children.Add(Outil("t-plein", Tr._("Tout l’écran"), Tr._("Entrée"), Tout));
            const double l = 356, h = 66; double x = Math.Round((L - l) / 2), y = H - 126; var g = new Grid { Width = l, Height = h }; var f = Verre.Plaque(Verre.Cuire(z, x, y, l, h, 22, .5, .45)); g.Children.Add(f); g.Children.Add(p); outils = new Border { Child = g, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(x, y, 0, 0), Cursor = Cursors.Arrow, Background = Brushes.Transparent }; outils.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; }; outils.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; }; racine.Children.Add(outils);
        }
        static UIElement Trait() { return new Border { Width = 1, Height = 34, Background = Dessin.B("#30FFFFFF"), Margin = new Thickness(5, 0, 5, 0) }; }
        static Border Outil(string signe, string nom, string aide, Action f)
        {
            var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; s.Children.Add(new Sym(signe, 20, Brushes.White)); s.Children.Add(new TextBlock { Text = nom, FontSize = 11, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 4, 0, 0) }); var b = new Border { Width = 78, Height = 52, CornerRadius = new CornerRadius(14), Background = Brushes.Transparent, Child = s, ToolTip = aide };
            b.MouseEnter += delegate { if (b.Tag == null) b.Background = Dessin.B("#1FFFFFFF"); }; b.MouseLeave += delegate { if (b.Tag == null) b.Background = Brushes.Transparent; }; b.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; f(); }; return b;
        }
        void Changer(int m) { mode = m; vise = null; for (int i = 0; i < 2; i++) { modes[i].Tag = i == m ? "oui" : null; modes[i].Background = i == m ? Dessin.B("#3DFFFFFF") : Brushes.Transparent; } Cursor = m == Zone ? Cursors.Cross : Cursors.Hand; if (IsLoaded) Bouger(Borner(Mouse.GetPosition(racine))); else Voiler(Rect.Empty); }

        // --- viser ---
        void Voiler(Rect r) { Geometry tout = new RectangleGeometry(new Rect(0, 0, L, H)); if (mode == Fenetre) { voile.Fill = Dessin.B("#590A84FF"); voile.Data = r.IsEmpty ? null : Visible(vise); cadre.Data = null; return; } voile.Fill = Dessin.B("#59000000"); if (r.IsEmpty) { voile.Data = null; cadre.Data = null; return; } voile.Data = new CombinedGeometry(GeometryCombineMode.Exclude, tout, new RectangleGeometry(r)); cadre.Data = new RectangleGeometry(new Rect(r.X - .5, r.Y - .5, r.Width + 1, r.Height + 1)); }
        Geometry Visible(Cible c) { double r = c.Pleine ? 0 : 8; Geometry g = new RectangleGeometry(c.Ou, r, r); foreach (var x in fenetres) { if (x == c) break; if (x.Ou.IntersectsWith(c.Ou)) g = new CombinedGeometry(GeometryCombineMode.Exclude, g, new RectangleGeometry(x.Ou, 8, 8)); } return g; }
        void Bouger(Point p)
        {
            if (mode == Fenetre) { var c = outils.IsMouseOver ? null : fenetres.FirstOrDefault(x => x.Ou.Contains(p)); mesure.Visibility = Visibility.Collapsed; if (c == vise) return; vise = c; Voiler(c == null ? Rect.Empty : c.Ou); return; }
            if (tire) { if (porte) { double dx = p.X - pris.X, dy = p.Y - pris.Y; a = Borner(new Point(a.X + dx, a.Y + dy)); b = Borner(new Point(b.X + dx, b.Y + dy)); pris = p; } else b = p; Voiler(new Rect(a, b)); }
            bool cache = !tire && outils.IsMouseOver; mesure.Visibility = cache ? Visibility.Collapsed : Visibility.Visible; if (cache) return; chiffres.Text = tire ? Math.Abs(b.X - a.X) + " × " + Math.Abs(b.Y - a.Y) : p.X + ", " + p.Y; mesure.Measure(new Size(300, 60)); double l = mesure.DesiredSize.Width, h = mesure.DesiredSize.Height; mesure.Margin = new Thickness(p.X + 14 + l > L ? p.X - 10 - l : p.X + 14, p.Y + 14 + h > H ? p.Y - 10 - h : p.Y + 14, 0, 0);
        }
        void Lacher(object o, MouseButtonEventArgs e)
        {
            if (mode == Fenetre) { Bouger(Borner(e.GetPosition(racine))); if (vise != null) Prendre(vise); return; } if (!tire) return; tire = porte = false; ReleaseMouseCapture(); var r = new Rect(a, b); if (r.Width < 5 || r.Height < 5) { Voiler(Rect.Empty); Opaque(true); return; } Finir(Couper(r)); // un simple clic n'est pas une zone
        }
        BitmapSource Couper(Rect r) { r.Intersect(new Rect(0, 0, photo.PixelWidth, photo.PixelHeight)); var c = new CroppedBitmap(photo, new Int32Rect((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height)); var k = new CachedBitmap(c, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); k.Freeze(); return k; }
        void Prendre(Cible c)
        {
            var ecran = new Rect(0, 0, L, H); bool couverte = fenetres.TakeWhile(x => x != c).Any(x => x.Ou.IntersectsWith(c.Ou)); BitmapSource i = null;
            if (couverte || !ecran.Contains(c.Ou) && !c.Pleine) try { var d = W32.Cadre(c.H); i = Genie.Photographier(c.H, d); } catch (Exception e) { Journal.Noter("capture", e); } if (i == null) { var o = c.Ou; if (!c.Pleine) o.Inflate(-1, -1); i = Couper(o); } Finir(c.Pleine ? i : Photographe.Detourer(i, true)); // cachee par une autre : Windows la redessine entiere
        }
        void Tout() { Finir(photo); }
        public Action<BitmapSource> Vers; // la photo est pour quelqu'un d'autre : elle ne va ni sur le disque ni dans le presse-papiers
        void Finir(BitmapSource i) { var v = Vers; Vers = null; Quitter(); if (v != null) v(i); else Photographe.Garder(i); }
        public void Quitter() { if (ferme) return; ferme = true; Close(); if (avant != IntPtr.Zero && W32.IsWindow(avant)) W32.SetForegroundWindow(avant); }

        public static BitmapSource Apercu(bool fenetre)
        {
            var v = new Viseur((BitmapSource)Dessin.ImageFond(1366)); v.Content = null; if (fenetre) { v.fenetres.Add(new Cible { Ou = new Rect(240, 120, 700, 420) }); v.fenetres.Add(new Cible { Ou = new Rect(90, 80, 600, 400) }); v.Changer(Fenetre); v.vise = v.fenetres[1]; v.Voiler(v.vise.Ou); } else { v.a = new Point(300, 160); v.tire = true; v.Bouger(new Point(820, 470)); } Ouvert = null; return Dessin.Rendu(v.racine, 1366, 768);
        }
    }

    // L'image suit la souris pendant qu'on la glisse ; elle ne recoit rien, ce qui est dessous si.
    class Fantome : Vitre
    {
        public Fantome(ImageSource i) { Ui.Preparer(this, true); Title = "GlowUp - image"; ShowActivated = false; double k = Math.Min(1, 130 / i.Width); Width = Math.Round(i.Width * k); Height = Math.Round(i.Height * k); Opacity = .85; IsHitTestVisible = false; Content = new Border { CornerRadius = new CornerRadius(7), Background = new ImageBrush(i) { Stretch = Stretch.Uniform }, BorderBrush = Dessin.B("#B3FFFFFF"), BorderThickness = new Thickness(1.5) }; SourceInitialized += delegate { var h = new WindowInteropHelper(this).Handle; W32.SetWindowLong(h, -20, W32.GetWindowLong(h, -20) | 0x080000A0); }; }
        public void Suivre() { W32.POINT p; if (W32.GetCursorPos(out p)) { Left = p.X + 12; Top = p.Y + 10; } }
    }

    // La vignette, en bas a droite : elle attend cinq secondes, plus si la souris est dessus.
    class Vignette : Vitre
    {
        static Vignette ouverte; const int M = 22; readonly Task<string> fichier; readonly BitmapSource image; readonly TranslateTransform glisse = new TranslateTransform(); readonly DispatcherTimer repos = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) }; readonly Grid carte = new Grid(); readonly List<Border> boutons = new List<Border>(); Point depart; bool appui, ferme, menu;
        public static void Montrer(BitmapSource i, Task<string> f) { Ranger(true); ouverte = new Vignette(i, f, false); ouverte.Show(); ouverte.Entrer(); }
        public static void Ranger(bool vite) { if (ouverte != null) ouverte.Partir(vite); }

        Vignette(BitmapSource i, Task<string> f, bool apercu)
        {
            image = i; fichier = f; Ui.Preparer(this, true); Title = "GlowUp - vignette"; ShowActivated = false; FontFamily = Police.Texte; double k = Math.Min(1, Math.Min(196.0 / i.PixelWidth, 132.0 / i.PixelHeight)), l = Math.Max(92, Math.Round(i.PixelWidth * k)), h = Math.Max(64, Math.Round(i.PixelHeight * k)); Width = l + 2 * M; Height = h + 2 * M; Left = SystemParameters.PrimaryScreenWidth - Width; Top = SystemParameters.PrimaryScreenHeight - Height;
            carte.Width = l; carte.Height = h; carte.RenderTransform = glisse; carte.Children.Add(new Border { CornerRadius = new CornerRadius(10), Background = Dessin.B("#F02A2A30"), Effect = new DropShadowEffect { BlurRadius = 20, ShadowDepth = 4, Direction = 270, Opacity = .5 } }); var petite = Reduire(i, k); carte.Children.Add(new Border { CornerRadius = new CornerRadius(10), Background = new ImageBrush(petite) { Stretch = Stretch.Uniform } }); carte.Children.Add(new Border { CornerRadius = new CornerRadius(10), BorderBrush = Dessin.B("#7AFFFFFF"), BorderThickness = new Thickness(1.5) });
            Rond("croix", Tr._("Fermer"), HorizontalAlignment.Left, VerticalAlignment.Top, delegate { Partir(false); }); Rond("poubelle", Tr._("Placer dans la corbeille"), HorizontalAlignment.Left, VerticalAlignment.Bottom, Jeter); Rond("dossier", Tr._("Afficher dans le dossier"), HorizontalAlignment.Right, VerticalAlignment.Bottom, delegate { Avec(x => Process.Start("explorer.exe", "/select,\"" + x + "\"")); Partir(false); }); Content = carte; if (apercu) { foreach (var b in boutons) b.Opacity = 1; return; }
            SourceInitialized += delegate { var w = new WindowInteropHelper(this).Handle; W32.SetWindowLong(w, -20, W32.GetWindowLong(w, -20) | 0x08000080); HwndSource.FromHwnd(w).AddHook(delegate(IntPtr x, int m, IntPtr p, IntPtr q, ref bool fait) { if (m == 0x21) { fait = true; return new IntPtr(3); } return IntPtr.Zero; }); };
            repos.Tick += delegate { if (!carte.IsMouseOver && !menu) Partir(false); }; carte.MouseEnter += delegate { repos.Stop(); foreach (var b in boutons) b.BeginAnimation(OpacityProperty, Ui.Anim(b.Opacity, 1, 120)); }; carte.MouseLeave += delegate { appui = false; if (menu) return; Attendre(2); foreach (var b in boutons) b.BeginAnimation(OpacityProperty, Ui.Anim(b.Opacity, 0, 160)); };
            carte.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { depart = e.GetPosition(this); appui = true; }; carte.MouseMove += delegate(object o, MouseEventArgs e) { if (!appui || e.LeftButton != MouseButtonState.Pressed) return; var d = e.GetPosition(this) - depart; if (d.Length < 7) return; appui = false; if (d.X > 0 && Math.Abs(d.Y) < d.X) Partir(false); else Deposer(); }; carte.MouseLeftButtonUp += delegate { if (!appui) return; appui = false; Avec(CoupOeil.Ouvrir); Partir(false); };
            carte.MouseRightButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Menu(PointToScreen(e.GetPosition(this))); }; Closed += delegate { repos.Stop(); if (ouverte == this) ouverte = null; };
        }
        static BitmapSource Reduire(BitmapSource i, double k) { if (k >= 1) return i; var t = new TransformedBitmap(new FormatConvertedBitmap(i, PixelFormats.Pbgra32, null, 0), new ScaleTransform(k, k)); var c = new CachedBitmap(t, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); c.Freeze(); return c; }
        void Rond(string signe, string aide, HorizontalAlignment x, VerticalAlignment y, Action f)
        {
            var b = new Border { Width = 24, Height = 24, CornerRadius = new CornerRadius(12), Background = Dessin.B("#E62C2C32"), BorderBrush = Dessin.B("#59FFFFFF"), BorderThickness = new Thickness(1), Child = new Sym(signe, 13, Brushes.White), HorizontalAlignment = x, VerticalAlignment = y, Margin = new Thickness(6), Opacity = 0, ToolTip = aide }; Ui.Grossir(b, b, 1.12); b.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; }; b.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; f(); }; boutons.Add(b); carte.Children.Add(b);
        }
        void Attendre(double s) { repos.Stop(); repos.Interval = TimeSpan.FromSeconds(s); repos.Start(); }
        void Entrer() { var a = Ui.Anim(Width, 0, 380); a.EasingFunction = new BackEase { Amplitude = .22, EasingMode = EasingMode.EaseOut }; glisse.BeginAnimation(TranslateTransform.XProperty, a); repos.Start(); }
        void Partir(bool vite) { if (ferme) return; ferme = true; repos.Stop(); if (ouverte == this) ouverte = null; if (vite) { Close(); return; } var a = new DoubleAnimation(glisse.X, Width, TimeSpan.FromMilliseconds(240)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } }; a.Completed += delegate { Close(); }; glisse.BeginAnimation(TranslateTransform.XProperty, a); }
        async void Avec(Action<string> f) { try { f(await fichier); } catch (Exception e) { Journal.Noter("vignette", e); } } // le fichier s'ecrit en arriere-plan : on l'attend s'il le faut
        void Jeter() { Avec(delegate(string f) { W32.Jeter(f); }); Partir(false); }
        async void Deposer()
        {
            string f; try { f = await fichier; } catch (Exception) { return; } if (Mouse.LeftButton != MouseButtonState.Pressed) return; menu = true; carte.Opacity = .35; var suit = new Fantome(((ImageBrush)((Border)carte.Children[1]).Background).ImageSource); GiveFeedbackEventHandler va = delegate { suit.Suivre(); }; carte.GiveFeedback += va; suit.Suivre(); suit.Show(); try { var d = new DataObject(); d.SetFileDropList(new System.Collections.Specialized.StringCollection { f }); var r = DragDrop.DoDragDrop(carte, d, DragDropEffects.Copy); if (r != DragDropEffects.None) { Partir(true); return; } } finally { carte.GiveFeedback -= va; suit.Close(); menu = false; carte.Opacity = 1; } Attendre(3);
        }
        void Menu(Point p)
        {
            menu = true; MenuVerre.Ouvrir(p.X, p.Y, new[] { Article.De(Tr._("Ouvrir"), delegate { Avec(x => Barre.Ouvrir(x)); }), Article.De(Tr._("Modifier avec Paint"), delegate { Avec(x => Barre.Ouvrir("mspaint.exe", "\"" + x + "\"")); }), Article.De(Tr._("Copier"), delegate { Photographe.Copier(image); }), Article.De(Tr._("Afficher dans le dossier"), delegate { Avec(x => Process.Start("explorer.exe", "/select,\"" + x + "\"")); }), Article.Sep, Article.De(Tr._("Placer dans la corbeille"), Jeter) }, true, delegate { menu = false; if (!ferme) Attendre(2); });
        }
        public static BitmapSource Apercu()
        {
            var v = new Vignette((BitmapSource)Dessin.ImageFond(1366), null, true); v.Content = null; v.carte.HorizontalAlignment = HorizontalAlignment.Left; v.carte.VerticalAlignment = VerticalAlignment.Top; v.carte.Margin = new Thickness(v.Left + M, v.Top + M, 0, 0); var g = Spotlight.Fenetre(); g.Children.Add(v.carte); return Dessin.Rendu(g, 1366, 768);
        }
    }
}
