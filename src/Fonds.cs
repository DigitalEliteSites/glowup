// GlowUp, fonds d'ecran : les vagues animees de GlowUp ou les photos de la galerie, avec une version par moment de la journee. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using WF = System.Windows.Forms;

namespace GlowUp
{
    // Des images qui se suivent (« Tahoe - clair », « Tahoe - sombre ») forment une famille.
    class Famille
    {
        public string Nom; public readonly Dictionary<string, string> Images = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        static readonly string[][] Ordre = { new[] { "nuit", "sombre", "soir" }, new[] { "aube", "clair", "jour" }, new[] { "jour", "clair", "aube" }, new[] { "soir", "sombre", "nuit" } };
        public string Du(int moment) { foreach (var v in Ordre[moment]) if (Images.ContainsKey(v)) return Images[v]; return Images.Values.First(); }
        public string Pour(string variante) { string f; return variante != "auto" && Images.TryGetValue(variante, out f) ? f : Du(Fonds.Moment); }
    }

    static class Fonds
    {
        static readonly string Base = AppDomain.CurrentDomain.BaseDirectory, Prets = System.IO.Path.Combine(Base, "fonds"); static readonly string[] Ambiances = { "nuit", "aube", "jour", "soir" }, Variantes = { "aube", "jour", "clair", "soir", "nuit", "sombre" }, Anglaises = { "dawn", "day", "light", "evening", "night", "dark" };
        static string cle, chemin, externe;
        public static int Moment { get { int h = DateTime.Now.Hour; return h < 6 || h >= 21 ? 0 : h < 9 ? 1 : h < 17 ? 2 : 3; } }
        public static string Choix { get { return Reglages.Texte("fond", "vagues:auto"); } }
        public static bool Vagues { get { return externe == null && Choix.StartsWith("vagues"); } }
        public static string Ambiance { get { var c = Choix; string a = c.StartsWith("vagues:") ? c.Substring(7) : "auto"; return Array.IndexOf(Ambiances, a) >= 0 ? a : Ambiances[Moment]; } }

        public static string Dossier
        {
            get { var d = Reglages.Texte("galerie", ""); if (d.Length > 0) return d; return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), Tr._("Fonds d'écran GlowUp")); }
        }
        static bool Image(string f) { var e = System.IO.Path.GetExtension(f).ToLowerInvariant(); return e == ".jpg" || e == ".jpeg" || e == ".png" || e == ".bmp"; }
        public static List<Famille> Familles()
        {
            var r = new List<Famille>(); if (!Directory.Exists(Dossier)) return r;
            foreach (var f in Directory.GetFiles(Dossier).Where(x => Image(x) && VagueDe(x) == null).OrderByDescending(x => File.GetCreationTime(x))) // les derniers arrives devant
            {
                string n = System.IO.Path.GetFileNameWithoutExtension(f), v = ""; int i = n.LastIndexOf(" - "); if (i > 0) { string w = n.Substring(i + 3).ToLowerInvariant(); int a = Array.IndexOf(Anglaises, w); if (a >= 0) w = Variantes[a]; if (Variantes.Contains(w)) { v = w; n = n.Substring(0, i); } }
                var k = r.FirstOrDefault(x => x.Nom == n); if (k == null) { k = new Famille { Nom = n }; r.Add(k); } k.Images[v] = f;
            }
            return r;
        }
        // Les vagues de GlowUp sont aussi rangees en images dans le dossier des fonds : choisies depuis Windows, elles redeviennent les vagues animees.
        const string NomVagues = "Vagues GlowUp"; public static string VagueDe(string f) { string n = System.IO.Path.GetFileNameWithoutExtension(f); if (!n.StartsWith(NomVagues, StringComparison.OrdinalIgnoreCase)) return null; string v = n.Substring(NomVagues.Length).Trim(' ', '-').ToLowerInvariant(); return Array.IndexOf(Ambiances, v) >= 0 ? v : "auto"; }
        public static string Vague { get { return System.IO.Path.Combine(Base, "fond-" + Ambiances[Moment] + ".png"); } }
        // Ce qui est vraiment a l'ecran, pour cocher la bonne carte : une photo du dossier posee depuis Windows compte aussi.
        public static string Actuel { get { if (externe == null) return Choix; foreach (var f in Familles()) foreach (var i in f.Images) if (string.Equals(i.Value, externe, StringComparison.OrdinalIgnoreCase)) return "photo:" + f.Nom + "|" + (i.Key.Length > 0 ? i.Key : "auto"); return ""; } }
        public static IEnumerable<string> VariantesDe(Famille f) { return Variantes.Where(f.Images.ContainsKey); }

        // L'image du moment, deja mise a la taille de l'ecran : le fond, le verre du Dock et l'ecran verrouille lisent la meme.
        public static string Chemin
        {
            get
            {
                string k = Choix + "|" + Moment + "|" + externe; if (k == cle && chemin != null) return chemin; string r = null, c = Choix;
                try
                {
                    if (externe != null) r = Preparer(externe);
                    else if (Dessin_ != null) r = Toile.Preparer(Prets, Dessin_, WF.Screen.PrimaryScreen.Bounds.Width, WF.Screen.PrimaryScreen.Bounds.Height, Moment);
                    else if (c.StartsWith("photo:")) { var p = c.Substring(6).Split('|'); if (File.Exists(p[0])) r = Preparer(p[0]); else { var f = Familles().FirstOrDefault(x => x.Nom == p[0]); if (f != null) r = Preparer(f.Pour(p.Length > 1 ? p[1] : "auto")); } }
                }
                catch (Exception e) { Journal.Noter("fonds", e); }
                chemin = r ?? System.IO.Path.Combine(Base, "fond-" + Ambiance + ".png"); cle = k; return chemin;
            }
        }
        // Un fond de l'atelier (Toile.cs) : « dessin:soie:lilas:4 ». Il se calcule a cote, puis se pose d'un coup.
        static string Dessin_ { get { string c = Choix; return c.StartsWith("dessin:") && Toile.Valide(c.Substring(7)) ? c.Substring(7) : null; } }
        public static void Dessiner(string cle, Action fini)
        {
            var e = WF.Screen.PrimaryScreen.Bounds; int m = Moment; var ici = System.Windows.Threading.Dispatcher.CurrentDispatcher;
            Task.Run(delegate { Toile.Preparer(Prets, cle, e.Width, e.Height, m); }).ContinueWith(t => ici.BeginInvoke(new Action(delegate { if (t.IsFaulted) { Journal.Noter("toile", t.Exception); return; } Choisir("dessin:" + cle); if (fini != null) fini(); })));
            if (Toile.SuitLHeure(cle)) Task.Run(delegate { for (int i = 0; i < 4; i++) if (i != m) Toile.Preparer(Prets, cle, e.Width, e.Height, i); }); // les autres heures sont pretes d'avance
        }
        public static void Surprendre() { Dessiner(Toile.Hasard(), null); }
        static string Preparer(string f)
        {
            var e = WF.Screen.PrimaryScreen.Bounds; string nom; using (var h = System.Security.Cryptography.SHA1.Create()) nom = BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(f + "|" + File.GetLastWriteTimeUtc(f).Ticks + "|" + e.Width + "x" + e.Height)), 0, 8).Replace("-", ""); string d = System.IO.Path.Combine(Prets, nom + ".png"); if (File.Exists(d)) return d;
            Directory.CreateDirectory(Prets); BitmapFrame t = BitmapFrame.Create(new Uri(f), BitmapCreateOptions.DelayCreation, BitmapCacheOption.None); double z = Math.Max((double)e.Width / t.PixelWidth, (double)e.Height / t.PixelHeight); var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = (int)Math.Ceiling(t.PixelWidth * Math.Min(1, z * 1.6)); b.UriSource = new Uri(f); b.EndInit();
            var v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality); double l = t.PixelWidth * z, ht = t.PixelHeight * z; using (var c = v.RenderOpen()) c.DrawImage(b, new Rect((e.Width - l) / 2, (e.Height - ht) / 2, l, ht)); var r = new RenderTargetBitmap(e.Width, e.Height, 96, 96, PixelFormats.Pbgra32); r.Render(v); Dessin.Png(r, d); return d;
        }

        // Pose l'image du moment comme fond Windows. « force » : choix de l'utilisateur ; sinon, un fond qu'il a mis lui-meme ailleurs est respecte.
        public static bool Poser(bool force)
        {
            var s = new StringBuilder(260); W32.SystemParametersInfo(0x73, 260, s, 0); string actuel = s.ToString(); bool notre = actuel.Length > 0 && actuel.StartsWith(System.IO.Path.Combine(Base, "fond"), StringComparison.OrdinalIgnoreCase);
            if (force) externe = null; else if (!notre && actuel.Length > 0 && File.Exists(actuel) && VagueDe(actuel) != null) { externe = null; Reglages.Ecrire("fond", "vagues:" + VagueDe(actuel)); } else if (!notre) { bool neuf = externe != actuel; externe = actuel.Length > 0 && File.Exists(actuel) ? actuel : null; return neuf; } else if (externe != null) externe = null;
            var v = Chemin; if (!File.Exists(v) || string.Equals(v, actuel, StringComparison.OrdinalIgnoreCase)) return force; W32.SystemParametersInfo(20, 0, new StringBuilder(v), 3); return true;
        }
        public static void Choisir(string c) { Reglages.Ecrire("fond", c); Poser(true); if (Barre.Applique != null) Barre.Applique(); }
    }

    // La galerie : meme esprit que « Fond d'ecran » dans les Reglages du Mac.
    class Galerie : Vitre
    {
        static volatile Galerie ouverte; const double L = 772, H = 560, M = Verre.Marge; readonly StackPanel pile = new StackPanel { Margin = new Thickness(24, 0, 14, 20) }; readonly Grid tout = new Grid(); readonly StackPanel choix = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }; bool dialogue, ferme, essai; ScrollViewer defile;
        public static void Basculer() { if (ouverte != null) { ouverte.Partir(); return; } ouverte = Avance.Prendre(() => new Galerie()); ouverte.Garnir(false); Ui.Devant(ouverte); }
        public static Galerie Vide() { return new Galerie(); } Galerie() { Ui.Preparer(this, true); Title = "GlowUp - fonds d’écran"; FontFamily = Police.Texte; } Galerie(bool ap) : this() { Garnir(ap); }
        void Garnir(bool ap)
        {
            essai = ap; Width = L + 2 * M; Height = H + 2 * M; Left = Math.Round((SystemParameters.PrimaryScreenWidth - L) / 2) - M; Top = Math.Round((SystemParameters.PrimaryScreenHeight - H) / 2) + 4 - M; double gx = Left + M, gy = Top + M;
            TextElement.SetFontFamily(tout, Police.Texte); TextElement.SetForeground(tout, Brushes.White); TextElement.SetFontSize(tout, 13); TextOptions.SetTextFormattingMode(tout, TextFormattingMode.Display); tout.Width = L; tout.Height = H; tout.Margin = new Thickness(M); tout.HorizontalAlignment = HorizontalAlignment.Left; tout.VerticalAlignment = VerticalAlignment.Top;
            var z = ap ? Verre.Papier((int)gx, (int)gy, (int)L, (int)H, 26) : Verre.Ecran((int)gx, (int)gy, (int)L, (int)H, 26); tout.Children.Add(Verre.Plaque(Verre.Cuire(z, gx, gy, L, H, 24, .62, .5)));
            tout.Children.Add(new TextBlock { Text = Tr._("Fond d’écran"), FontSize = 19, FontWeight = FontWeights.SemiBold, Margin = new Thickness(24, 18, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top }); var f = Rond("croix", Partir); f.Margin = new Thickness(0, 18, 20, 0); tout.Children.Add(f);
            var dos = Bouton(Tr._("Ouvrir le dossier"), delegate { Directory.CreateDirectory(Fonds.Dossier); Barre.Ouvrir(Fonds.Dossier); Close(); }); dos.Margin = new Thickness(0, 18, 56, 0); var aj = Bouton(Tr._("Ajouter une photo…"), Ajouter); aj.Margin = new Thickness(0, 18, 190, 0); tout.Children.Add(dos); tout.Children.Add(aj);
            defile = new ScrollViewer { Content = pile, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled }; tout.Children.Add(defile); choix.VerticalAlignment = VerticalAlignment.Bottom; choix.Margin = new Thickness(0, 0, 0, 14); choix.Height = 28; tout.Children.Add(choix); Content = tout; Remplir(); if (!ap) Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(delegate { regarde = true; if (!ferme && Recu() != null) Remplir(); }));
            Deactivated += delegate { if (!dialogue && !ferme) Partir(); }; Closing += delegate { ferme = true; if (ouverte == this) ouverte = null; Oublier(); }; KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Escape) Partir(); }; if (!ap) tout.BeginAnimation(OpacityProperty, Ui.Anim(0, 1, 160));
        }
        void Partir() { if (ferme) return; ferme = true; if (ouverte == this) ouverte = null; var a = Ui.Anim(1, 0, 120); a.Completed += delegate { Close(); }; tout.BeginAnimation(OpacityProperty, a); }
        void Ajouter()
        {
            dialogue = true; try { if (Importer(this)) Remplir(); } finally { dialogue = false; Activate(); }
        }
        // Une photo choisie sur le PC est copiee dans le dossier des fonds, puis posee.
        public static bool Importer(Window w)
        {
            try { var d = new Microsoft.Win32.OpenFileDialog { Filter = Tr._("Images|*.jpg;*.jpeg;*.png;*.bmp"), Title = Tr._("Choisir une photo") }; if (d.ShowDialog(w) != true) return false; Directory.CreateDirectory(Fonds.Dossier); string c = System.IO.Path.Combine(Fonds.Dossier, System.IO.Path.GetFileName(d.FileName)); if (!File.Exists(c)) File.Copy(d.FileName, c); Fonds.Choisir("photo:" + System.IO.Path.GetFileNameWithoutExtension(c) + "|auto"); return true; }
            catch (Exception e) { Journal.Noter("galerie", e); return false; }
        }
        static Border Rond(string s, Action a) { var b = new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Background = Dessin.B("#26FFFFFF"), Child = new Sym(s, 14, Brushes.White), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top }; Ui.Reagir(b, 1.1); b.MouseLeftButtonUp += delegate { a(); }; return b; }
        static Border Bouton(string t, Action a) { var b = new Border { Height = 26, CornerRadius = new CornerRadius(13), Background = Dessin.B("#26FFFFFF"), Padding = new Thickness(12, 0, 12, 0), Child = new TextBlock { Text = t, FontSize = 12, VerticalAlignment = VerticalAlignment.Center }, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top }; b.MouseLeftButtonUp += delegate { a(); }; b.MouseEnter += delegate { b.Background = Dessin.B("#42FFFFFF"); }; b.MouseLeave += delegate { b.Background = Dessin.B("#26FFFFFF"); }; return b; }

        void Remplir()
        {
            pile.Children.Clear(); choix.Children.Clear(); defile.Margin = new Thickness(0, 58, 6, 2); string c = Fonds.Actuel; pile.Children.Add(Titre(Tr._("Vagues de GlowUp"))); var g = new WrapPanel(); pile.Children.Add(g); string b = AppDomain.CurrentDomain.BaseDirectory;
            g.Children.Add(Carte(Tr._("Automatique"), System.IO.Path.Combine(b, "fond-jour.png"), System.IO.Path.Combine(b, "fond-nuit.png"), c == "vagues:auto", "vagues:auto")); foreach (var a in new[] { "aube", "jour", "soir", "nuit" }) g.Children.Add(Carte(Tr._(char.ToUpper(a[0]) + a.Substring(1)), System.IO.Path.Combine(b, "fond-" + a + ".png"), null, c == "vagues:" + a, "vagues:" + a));
            pile.Children.Add(Rangee(Titre(Tr._("Dessinés par GlowUp")), Bouton(Tr._("Surprends-moi"), delegate { Tirer(Toile.Hasard()); }))); g = new WrapPanel(); pile.Children.Add(g); string vu = c.StartsWith("dessin:") ? c.Substring(7) : null, recu = regarde ? Recu() : null; var t = Toile.Choisis.Select(x => x[0]).ToList(); if (recu != null && !t.Contains(recu)) t.Insert(0, recu); if (vu != null && !t.Contains(vu)) t.Insert(0, vu);
            foreach (var x in t) g.Children.Add(Carte(Toile.Nom(x), "dessin:" + x + "#2", Toile.SuitLHeure(x) ? "dessin:" + x + "#0" : null, x == vu, "dessin:" + x)); if (vu != null) { string v0 = vu; var co = Bouton(Tr._("Copier le code de ce fond"), delegate { try { Clipboard.SetText("glowup:" + v0); } catch (System.Runtime.InteropServices.ExternalException) { } }); co.HorizontalAlignment = HorizontalAlignment.Center; choix.Children.Add(co); defile.Margin = new Thickness(0, 58, 6, 54); }
            var l = Fonds.Familles(); if (l.Count == 0) { pile.Children.Add(Photos_()); pile.Children.Add(new TextBlock { Text = Tr._("Ajoute tes photos : deux images nommées « Lac - jour » et « Lac - nuit » changent toutes seules avec l’heure."), Opacity = .6, TextWrapping = TextWrapping.Wrap, FontSize = 12 }); return; }
            pile.Children.Add(Photos_()); g = new WrapPanel(); pile.Children.Add(g);
            foreach (var x in l)
            {
                var f = x; string p = "photo:" + f.Nom + "|"; bool s = c.StartsWith(p); g.Children.Add(Carte(f.Nom, f.Du(2), f.Images.Count > 1 ? f.Du(0) : null, s, p + "auto")); if (!s || f.Images.Count < 2) continue;
                foreach (var v in new[] { "auto" }.Concat(Fonds.VariantesDe(f))) { string q = v; bool k = c == p + q; var o = Bouton(q == "auto" ? Tr._("Automatique") : char.ToUpper(q[0]) + q.Substring(1), delegate { Fonds.Choisir(p + q); Remplir(); }); o.HorizontalAlignment = HorizontalAlignment.Left; o.Margin = new Thickness(3, 0, 3, 0); if (k) { o.Child = new TextBlock { Text = ((TextBlock)o.Child).Text, FontSize = 12, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center }; o.BorderBrush = Dessin.B("#0A84FF"); o.BorderThickness = new Thickness(2); o.Padding = new Thickness(10, 0, 10, 0); } choix.Children.Add(o); defile.Margin = new Thickness(0, 58, 6, 54); }
            }
        }
        // Un code copie (« glowup:soie:lilas:48213 », envoye par un ami) devient une carte.
        bool regarde; // apres l'ouverture : le presse-papiers d'une autre application peut mettre un moment a repondre
        string Recu() { if (essai) return null; try { string t = Clipboard.ContainsText() ? Clipboard.GetText().Trim() : ""; return t.Length < 60 && t.StartsWith("glowup:") && Toile.Valide(t.Substring(7)) ? t.Substring(7) : null; } catch (System.Runtime.InteropServices.ExternalException) { return null; } }
        void Tirer(string cle) { if (ouverte != this) return; Fonds.Dessiner(cle, delegate { if (ouverte == this) Remplir(); }); }
        static Grid Rangee(params FrameworkElement[] l) { var g = new Grid { Margin = new Thickness(0, 0, 10, 0) }; foreach (var x in l) { x.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(x); } return g; }
        Grid Photos_() { return Rangee(Titre(Tr._("Photos")), Bouton(Tr._("D’autres fonds…"), delegate { Barre.Ouvrir(!Tr.Francais ? "https://github.com/DigitalEliteSites/glowup/blob/main/docs/wallpapers.md" : "https://github.com/DigitalEliteSites/glowup/blob/main/docs/wallpapers.fr.md"); Close(); })); }
        static TextBlock Titre(string t) { return new TextBlock { Text = t, FontWeight = FontWeights.SemiBold, FontSize = 13.5, Margin = new Thickness(2, 8, 0, 8) }; }
        FrameworkElement Carte(string nom, string f, string f2, bool choisi, string cle)
        {
            const double l = 134, h = 84; var g = new Grid { Width = l, Height = h, Clip = new RectangleGeometry(new Rect(0, 0, l, h), 11, 11), Background = Dessin.B("#22FFFFFF") }; g.Children.Add(Charger(f)); if (f2 != null) { var d = Charger(f2); d.Clip = Geometry.Parse("M 76,0 L 134,0 L 134,84 L 58,84 Z"); g.Children.Add(d); g.Children.Add(new Line { X1 = 76, Y1 = 0, X2 = 58, Y2 = h, Stroke = Dessin.B("#B0FFFFFF"), StrokeThickness = 1.4 }); }
            var b = new Border { BorderThickness = new Thickness(2.5), BorderBrush = choisi ? Dessin.B("#0A84FF") : Brushes.Transparent, CornerRadius = new CornerRadius(14), Padding = new Thickness(2), Child = g }; var s = new StackPanel { Width = 144, Margin = new Thickness(0, 0, 0, 10), Background = Brushes.Transparent }; s.Children.Add(b); s.Children.Add(new TextBlock { Text = nom, FontSize = 12, TextAlignment = TextAlignment.Center, Margin = new Thickness(2, 4, 2, 0), TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = choisi ? FontWeights.SemiBold : FontWeights.Normal });
            s.MouseEnter += delegate { if (!choisi) b.BorderBrush = Dessin.B("#55FFFFFF"); }; s.MouseLeave += delegate { if (!choisi) b.BorderBrush = Brushes.Transparent; }; s.MouseLeftButtonUp += delegate { if (cle.StartsWith("dessin:")) { Tirer(cle.Substring(7)); return; } Fonds.Choisir(cle); Remplir(); }; return s;
        }
        static readonly System.Collections.Concurrent.ConcurrentDictionary<string, BitmapSource> vignettes = new System.Collections.Concurrent.ConcurrentDictionary<string, BitmapSource>();
        static BitmapSource Vignette(string f) { return vignettes.GetOrAdd(f, delegate(string k) { int d = k.IndexOf('#'); return Toile.Peindre(k.Substring(7, d - 7), 268, 168, k[d + 1] - '0'); }); }
        // Deux peintres, moins presses que l'affichage : lancees toutes ensemble, les images figeaient l'ouverture un tiers de seconde.
        static readonly Dictionary<string, BitmapSource> pretes = new Dictionary<string, BitmapSource>(); static readonly Queue<Action> aFaire = new Queue<Action>(); static int peintres;
        static void Peindre(Action a)
        {
            lock (aFaire) { aFaire.Enqueue(a); if (peintres == 2) return; peintres++; }
            new Thread(delegate() { while (true) { Action x; lock (aFaire) { if (aFaire.Count == 0) { peintres--; return; } x = aFaire.Dequeue(); } try { x(); } catch (Exception e) { Journal.Noter("galerie", e.Message); } } }) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "galerie" }.Start();
        }
        public static void Oublier() { var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(60) }; t.Tick += delegate { t.Stop(); if (ouverte == null) lock (pretes) pretes.Clear(); }; t.Start(); } // rendues si on ne revient pas
        Image Charger(string f) { return Vue(f, 134, 84, essai, delegate { return ferme; }); }
        public static Image Vue(string f, double large, double haut, bool essai, Func<bool> mort)
        {
            var i = new Image { Stretch = Stretch.UniformToFill, Width = large, Height = haut, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; Func<BitmapSource> lire = delegate { if (f.StartsWith("dessin:")) return Vignette(f); var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = 268; b.UriSource = new Uri(f); b.EndInit(); b.Freeze(); return b; };
            if (essai) { if (f.StartsWith("dessin:") || File.Exists(f)) i.Source = lire(); return i; } BitmapSource la; lock (pretes) pretes.TryGetValue(f, out la); if (la != null) { i.Source = la; return i; }
            var ici = Dispatcher.CurrentDispatcher; Peindre(delegate { if (mort()) return; BitmapSource b; lock (pretes) pretes.TryGetValue(f, out b); if (b == null) { if (!f.StartsWith("dessin:") && !File.Exists(f)) return; b = lire(); lock (pretes) pretes[f] = b; } ici.BeginInvoke(DispatcherPriority.Background, new Action(delegate { i.Source = b; })); }); return i;
        }
        public static BitmapSource Apercu() { var g = new Galerie(true); g.Content = null; g.tout.Margin = new Thickness(g.Left + M, g.Top + M, 0, 0); var f = Spotlight.Fenetre(); TextElement.SetFontFamily(f, Police.Texte); f.Children.Add(g.tout); return Dessin.Rendu(f, 1366, 768); }
    }
}
