// GlowUp, toutes les fenetres : elles s'ecartent pour tenir ensemble a l'ecran, comme Mission Control. Les images sont celles de Windows, en direct. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace GlowUp
{
    static partial class W32
    {
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct VIGNETTE { public uint f; public RECT a, de; public byte alpha; public int visible, client; }
        [DllImport("dwmapi.dll")] public static extern int DwmRegisterThumbnail(IntPtr dest, IntPtr src, out IntPtr t);
        [DllImport("dwmapi.dll")] public static extern int DwmUnregisterThumbnail(IntPtr t);
        [DllImport("dwmapi.dll")] public static extern int DwmUpdateThumbnailProperties(IntPtr t, ref VIGNETTE p);
    }

    class Expose : Vitre
    {
        class Vue { public IntPtr H, T, P; public Calque C; public Pastilles Dessin; public Rect De, A; public string Nom; public Border Anneau; public FrameworkElement Mot; }
        static Expose ouvert; static DateTime clos; public static bool Ouvert { get { return ouvert != null; } }
        public static bool Visibles() { return LeDock.Fenetres().Any(h => { if (W32.IsIconic(h)) return false; var c = W32.Cadre(h); return c.R - c.L > 60 && c.B - c.T > 40; }); } // une fenetre couvre-t-elle le bureau ?
        public static void Basculer() { if (ouvert != null) { ouvert.Fermer(null); return; } if ((DateTime.Now - clos).TotalMilliseconds < 350) return; Ouvrir(false, false); }
        static void Ouvrir(bool app, bool main)
        {
            double le = SystemParameters.PrimaryScreenWidth, he = SystemParameters.PrimaryScreenHeight;
            string qui = app ? Programme(W32.GetForegroundWindow()) : null; var l = LeDock.Fenetres().Where(h => !W32.IsIconic(h) && (qui == null || Programme(h) == qui)).Select(h => { var c = W32.Cadre(h); return new Vue { H = h, Nom = W32.Titre(h), De = new Rect(c.L, c.T, Math.Max(1, c.R - c.L), Math.Max(1, c.B - c.T)) }; }).Where(v => v.De.Width > 60 && v.De.Height > 40 && v.De.IntersectsWith(new Rect(0, 0, le, he))).ToList();
            ouvert = new Expose(l) { mene = main, suivi = main, vers = true }; Ui.Devant(ouvert); Barre.Dessus(); if (LeDock.Moi != null) LeDock.Moi.Montrer();
        }

        static string Programme(IntPtr h) { uint pid; W32.GetWindowThreadProcessId(h, out pid); return W32.CheminProcessus(pid) ?? ""; }

        // ---------- mene par les doigts (Doigts.cs) ----------
        static double avance; bool mene, suivi, vers; public static void Avancer(double p) { System.Threading.Volatile.Write(ref avance, p); } // depuis le fil du pave ; lu a chaque image
        public static void Suivre(bool haut)
        {
            Avancer(0); if (ouvert == null) { Ouvrir(!haut, true); return; } if (haut || ouvert.ferme || ouvert.suivi) return; ouvert.Survoler(null); ouvert.suivi = true; ouvert.vers = false; ouvert.voile.BeginAnimation(OpacityProperty, null); ouvert.voile.Opacity = ouvert.etat; CompositionTarget.Rendering -= ouvert.Image; CompositionTarget.Rendering += ouvert.Image;
        }
        public static void Lacher(bool ok)
        {
            var e = ouvert; if (e == null || !e.suivi) return; e.suivi = false; if (e.ferme) return; if (ok == e.vers) { e.voile.BeginAnimation(OpacityProperty, Ui.Anim(e.etat, 1, 200)); e.Aller(1); } else e.Fermer(null);
        }

        readonly List<Vue> vues; readonly Canvas plan = new Canvas(); readonly Rectangle voile = new Rectangle { Fill = Dessin.B("#66080A18"), Opacity = 0 }; IntPtr h; readonly IntPtr avant = W32.GetForegroundWindow(); DateTime t0; bool ferme, fini; double depart, arrivee, etat; Vue sel, choisie; const int Duree = 300; double duree = Duree;

        Expose(List<Vue> l)
        {
            vues = l; Ui.Preparer(this, false); Title = "GlowUp - toutes les fenêtres"; Left = 0; Top = 0; Width = SystemParameters.PrimaryScreenWidth; Height = SystemParameters.PrimaryScreenHeight; var g = new Grid(); TextElement.SetFontFamily(g, Police.Texte); TextOptions.SetTextFormattingMode(g, TextFormattingMode.Display);
            g.Children.Add(new Image { Source = Dessin.ImageFond((int)Width), Stretch = Stretch.UniformToFill }); g.Children.Add(voile); g.Children.Add(plan); Content = g; Disposer(vues, Width, Height); foreach (var v in vues) Habiller(v); if (vues.Count == 0) { var m = Pastille(Tr._("Aucune fenêtre ouverte")); m.Measure(new Size(500, 60)); Canvas.SetLeft(m, (Width - m.DesiredSize.Width) / 2); Canvas.SetTop(m, Height / 2 - 20); plan.Children.Add(m); }
            SourceInitialized += delegate { h = new WindowInteropHelper(this).Handle; int un = 1; W32.DwmSetWindowAttribute(h, 3, ref un, 4); W32.DwmSetWindowAttribute(h, 33, ref un, 4); for (int i = vues.Count - 1; i >= 0; i--) { W32.DwmRegisterThumbnail(h, vues[i].H, out vues[i].T); Coller(vues[i]); } Placer(0); var sans = vues.Where(v => v.C == null).ToList(); if (sans.Count > 0) Fenetres.Etudier(sans.Select(v => v.H).ToList(), delegate { if (fini || ouvert != this) return; foreach (var v in sans) Coller(v); Placer(etat); }); };
            Loaded += delegate { if (mene) { if (suivi) { CompositionTarget.Rendering -= Image; CompositionTarget.Rendering += Image; } return; } Aller(1); voile.BeginAnimation(OpacityProperty, Ui.Anim(0, 1, Duree)); }; MouseMove += delegate(object o, MouseEventArgs e) { Survoler(Sous(e.GetPosition(plan))); };
            MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { Fermer(Sous(e.GetPosition(plan))); }; KeyDown += Touche; Deactivated += delegate { if (!ferme) Fermer(null); }; Closed += delegate { CompositionTarget.Rendering -= Image; foreach (var v in vues) { if (v.T != IntPtr.Zero) W32.DwmUnregisterThumbnail(v.T); if (v.P != IntPtr.Zero) W32.DwmUnregisterThumbnail(v.P); if (v.C != null) v.C.Dispose(); } if (ouvert == this) ouvert = null; clos = DateTime.Now; };
        }
        // Les pastilles par-dessus l'image de leur fenetre : elles rapetissent avec elle.
        void Coller(Vue v)
        {
            if (v.C == null) { v.Dessin = Pastilles.De(v.H); if (v.Dessin == null) return; using (v.Dessin.Image) v.C = new Calque(v.Dessin.Image); } if (v.P != IntPtr.Zero) W32.DwmUnregisterThumbnail(v.P); if (W32.DwmRegisterThumbnail(h, v.C.Handle, out v.P) != 0) v.P = IntPtr.Zero;
        }
        static Border Pastille(string t) { return new Border { CornerRadius = new CornerRadius(8), Background = Dessin.B("#E6282833"), BorderBrush = Dessin.B("#33FFFFFF"), BorderThickness = new Thickness(1), Padding = new Thickness(11, 4, 11, 5), Child = new TextBlock { Text = t, FontSize = 13, Foreground = Brushes.White, MaxWidth = 420, TextTrimming = TextTrimming.CharacterEllipsis } }; }
        void Habiller(Vue v)
        {
            v.Anneau = new Border { Width = v.A.Width + 10, Height = v.A.Height + 10, CornerRadius = new CornerRadius(12), BorderBrush = Dessin.B("#3E8BFF"), BorderThickness = new Thickness(4), Visibility = Visibility.Hidden }; Canvas.SetLeft(v.Anneau, v.A.X - 5); Canvas.SetTop(v.Anneau, v.A.Y - 5); plan.Children.Add(v.Anneau);
            v.Mot = Pastille(v.Nom); v.Mot.Visibility = Visibility.Hidden; v.Mot.Measure(new Size(460, 60)); Canvas.SetLeft(v.Mot, Math.Max(8, Math.Min(Width - v.Mot.DesiredSize.Width - 8, v.A.X + (v.A.Width - v.Mot.DesiredSize.Width) / 2))); Canvas.SetTop(v.Mot, v.A.Bottom + 10); plan.Children.Add(v.Mot);
        }

        // Rangees de meme echelle : on essaie 1, 2, 3... rangees et on garde celle ou les fenetres sont les plus grandes.
        static void Disposer(List<Vue> l, double le, double he)
        {
            if (l.Count == 0) return; double gx = 26, gy = 44, x0 = 40, y0 = 56, w = le - 80, ht = he - y0 - 118, mieux = 0; List<List<Vue>> choix = null; var tri = l.OrderBy(v => v.De.Y + v.De.Height / 2).ToList();
            for (int r = 1; r <= Math.Min(5, l.Count); r++) { var rangs = Enumerable.Range(0, r).Select(i => tri.Skip(i * l.Count / r).Take((i + 1) * l.Count / r - i * l.Count / r).OrderBy(v => v.De.X + v.De.Width / 2).ToList()).ToList(); double s = Math.Min(.96, Math.Min((ht - gy * (r - 1)) / rangs.Sum(q => q.Max(v => v.De.Height)), rangs.Min(q => (w - gx * (q.Count - 1)) / q.Sum(v => v.De.Width)))); if (s > mieux * 1.04) { mieux = s; choix = rangs; } }
            double haut = choix.Sum(q => q.Max(v => v.De.Height)) * mieux + gy * (choix.Count - 1), y = y0 + (ht - haut) / 2; foreach (var q in choix) { double hr = q.Max(v => v.De.Height) * mieux, x = x0 + (w - q.Sum(v => v.De.Width) * mieux - gx * (q.Count - 1)) / 2; foreach (var v in q) { v.A = new Rect(x, y + (hr - v.De.Height * mieux) / 2, v.De.Width * mieux, v.De.Height * mieux); x += v.A.Width + gx; } y += hr + gy; }
        }

        void Aller(double vers) { depart = etat; arrivee = vers; duree = Math.Max(150, Duree * Math.Abs(vers - etat)); t0 = DateTime.Now; CompositionTarget.Rendering -= Image; CompositionTarget.Rendering += Image; }
        void Image(object o, EventArgs a)
        {
            if (suivi) { double c = System.Threading.Volatile.Read(ref avance); if (!vers) c = 1 - c; if (Math.Abs(c - etat) < .001) return; Placer(etat + (c - etat) * .6); voile.Opacity = etat; return; }
            double t = Math.Min(1, (DateTime.Now - t0).TotalMilliseconds / duree), k = 1 - Math.Pow(1 - t, 3); Placer(depart + (arrivee - depart) * k); if (t < 1) return; CompositionTarget.Rendering -= Image; if (arrivee == 0 && !fini) { fini = true; Close(); }
        }
        void Placer(double k)
        {
            etat = k; foreach (var v in vues) { if (v.T == IntPtr.Zero) continue; double x = v.De.X + (v.A.X - v.De.X) * k, y = v.De.Y + (v.A.Y - v.De.Y) * k, l = v.De.Width + (v.A.Width - v.De.Width) * k, ht = v.De.Height + (v.A.Height - v.De.Height) * k; var p = new W32.VIGNETTE { f = 13, alpha = 255, visible = 1, a = new W32.RECT { L = (int)Math.Round(x), T = (int)Math.Round(y), R = (int)Math.Round(x + l), B = (int)Math.Round(y + ht) } }; W32.DwmUpdateThumbnailProperties(v.T, ref p); if (v.P == IntPtr.Zero) continue; double s = l / v.De.Width, g = p.a.R - (v.Dessin.Large + v.Dessin.Bord) * s, t = p.a.T + v.Dessin.Bord * s; p.a = new W32.RECT { L = (int)Math.Round(g), T = (int)Math.Round(t), R = (int)Math.Round(g + v.Dessin.Large * s), B = (int)Math.Round(t + v.Dessin.Haut * s) }; W32.DwmUpdateThumbnailProperties(v.P, ref p); }
        }
        Vue Sous(Point p) { return vues.FirstOrDefault(v => { var r = v.A; r.Inflate(6, 6); return r.Contains(p); }); }
        void Survoler(Vue v) { if (v == sel || ferme) return; if (sel != null) sel.Anneau.Visibility = sel.Mot.Visibility = Visibility.Hidden; sel = v; if (v != null) v.Anneau.Visibility = v.Mot.Visibility = Visibility.Visible; }
        void Touche(object o, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) Fermer(null); else if (e.Key == Key.Enter || e.Key == Key.Space) Fermer(sel); else if (vues.Count > 0 && (e.Key == Key.Left || e.Key == Key.Right || e.Key == Key.Up || e.Key == Key.Down))
            {
                if (sel == null) Survoler(vues[0]); else { var c = sel.A; Func<Vue, Vector> d = v => new Vector(v.A.X + v.A.Width / 2 - c.X - c.Width / 2, v.A.Y + v.A.Height / 2 - c.Y - c.Height / 2); var s = vues.Where(v => v != sel && (e.Key == Key.Left ? d(v).X < -10 : e.Key == Key.Right ? d(v).X > 10 : e.Key == Key.Up ? d(v).Y < -10 : d(v).Y > 10)).OrderBy(v => e.Key == Key.Left || e.Key == Key.Right ? Math.Abs(d(v).X) + 3 * Math.Abs(d(v).Y) : Math.Abs(d(v).Y) + 3 * Math.Abs(d(v).X)).FirstOrDefault(); if (s != null) Survoler(s); }
            }
            else return; e.Handled = true;
        }
        void Fermer(Vue v)
        {
            if (ferme) return; Survoler(null); ferme = true; choisie = v; if (v != null) { if (v.T != IntPtr.Zero) W32.DwmUnregisterThumbnail(v.T); W32.DwmRegisterThumbnail(h, v.H, out v.T); Coller(v); W32.SetForegroundWindow(v.H); } else if (IsActive && W32.IsWindow(avant)) W32.SetForegroundWindow(avant); Aller(0); voile.BeginAnimation(OpacityProperty, Ui.Anim(voile.Opacity, 0, (int)duree));
        }

        // L'apercu montre des fenetres inventees, jamais celles qui sont ouvertes.
        static FrameworkElement Fausse(string nom, double l, double h, string fond, UIElement dedans)
        {
            var d = new DockPanel { Width = l, Height = h, Background = Dessin.B(fond) }; var t = new Grid { Height = 32, Background = Dessin.B("#F3F3F3") }; DockPanel.SetDock(t, Dock.Top); t.Children.Add(new TextBlock { Text = nom, FontSize = 12, Foreground = Dessin.B("#1B1B1D"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 0, 0) });
            var p = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) }; foreach (var c in new[] { "#FEBC2E", "#28C840", "#FF5F57" }) p.Children.Add(new Ellipse { Width = 12, Height = 12, Margin = new Thickness(8, 0, 0, 0), Fill = Dessin.B(c), Stroke = Dessin.B("#26000000"), StrokeThickness = 1 }); t.Children.Add(p); d.Children.Add(t); d.Children.Add(dedans);
            return new Border { Width = l, Height = h, CornerRadius = new CornerRadius(8), Background = new VisualBrush(d) { Stretch = Stretch.None } };
        }
        static UIElement Lignes(string titre, params string[] l)
        {
            var p = new StackPanel { Margin = new Thickness(30, 22, 24, 0) }; p.Children.Add(new TextBlock { Text = titre, FontSize = 24, FontWeight = FontWeights.SemiBold, Foreground = Dessin.B("#1B1B1D"), Margin = new Thickness(0, 0, 0, 14) }); foreach (var x in l) { var g = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 13) }; g.Children.Add(new Ellipse { Width = 8, Height = 8, Fill = Dessin.B("#0A84FF"), Margin = new Thickness(2, 1, 12, 0) }); g.Children.Add(new TextBlock { Text = x, FontSize = 15, Foreground = Dessin.B("#1B1B1D") }); p.Children.Add(g); } return p;
        }
        public static System.Windows.Media.Imaging.BitmapSource Apercu()
        {
            bool f = Tr.Francais; string ici = AppDomain.CurrentDomain.BaseDirectory; var im = new System.Windows.Media.Imaging.BitmapImage(new Uri(System.IO.Path.Combine(ici, "fond-soir.png"))); var ij = new System.Windows.Media.Imaging.BitmapImage(new Uri(System.IO.Path.Combine(ici, "fond-jour.png")));
            var noms = f ? new[] { "Bienvenue", "Vagues", "Liste de courses", "Jour" } : new[] { "Welcome", "Waves", "Shopping List", "Day" }; var de = new[] { new Rect(90, 110, 640, 400), new Rect(560, 190, 700, 440), new Rect(80, 400, 380, 300), new Rect(850, 60, 430, 280) };
            var dedans = new[] { Lignes(f ? "Toujours ton Windows" : "Still your Windows", f ? new[] { "Rien n’est supprimé, rien n’est remplacé.", "Seule l’apparence change.", "Pas de compte, pas de publicité.", "Un double-clic pour revenir en arrière." } : new[] { "Nothing is deleted, nothing is replaced.", "Only the look changes.", "No account, no ads.", "One double-click to undo." }), new Image { Source = im, Stretch = Stretch.UniformToFill }, Lignes(f ? "Liste de courses" : "Shopping list", f ? new[] { "Café", "Oranges", "Cahier", "Ampoules" } : new[] { "Coffee", "Oranges", "Notebook", "Light bulbs" }), new Image { Source = ij, Stretch = Stretch.UniformToFill } };
            var l = new List<Vue>(); for (int i = 0; i < de.Length; i++) l.Add(new Vue { De = de[i], Nom = noms[i] }); var e = new Expose(l); e.Content = null; var g = new Grid(); g.Children.Add(new Image { Source = Dessin.ImageFond(1366), Stretch = Stretch.UniformToFill }); g.Children.Add(new Rectangle { Fill = Dessin.B("#66080A18") });
            for (int i = 0; i < l.Count; i++) { var v = l[i]; var r = new Viewbox { Width = v.A.Width, Height = v.A.Height, Stretch = Stretch.Fill, Child = Fausse(noms[i], de[i].Width, de[i].Height, i == 2 ? "#FFF4CC" : "#FFFFFF", dedans[i]) }; Canvas.SetLeft(r, v.A.X); Canvas.SetTop(r, v.A.Y); e.plan.Children.Add(r); } e.Survoler(l[1]); ((Grid)e.plan.Parent).Children.Remove(e.plan); g.Children.Add(e.plan); return Dessin.Rendu(g, 1366, 768);
        }
    }

    // « A propos de ce PC » : le modele, la puce, la memoire. Aucun numero de serie n'est lu.
    class APropos : Vitre
    {
        static APropos ouvert; public static void Montrer() { if (ouvert == null) { ouvert = new APropos(); ouvert.Closed += delegate { ouvert = null; }; } Ui.Devant(ouvert); }
        readonly TextBlock nom = new TextBlock { FontSize = 21, FontWeight = FontWeights.SemiBold, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(14, 16, 14, 1) }, genre = new TextBlock { FontSize = 11.5, Opacity = .55, TextAlignment = TextAlignment.Center }; readonly Grid table = new Grid { Margin = new Thickness(18, 18, 14, 18) }; Grid corps;
        static string Lire(string classe, string champ) { try { using (var s = new System.Management.ManagementObjectSearcher("SELECT " + champ + " FROM " + classe)) foreach (System.Management.ManagementObject o in s.Get()) { var v = o[champ]; if (v != null) return v.ToString().Trim(); } } catch (System.Management.ManagementException) { } return ""; }
        public static string Modele { get { if (modele == null) modele = Lire("Win32_ComputerSystem", "Model"); string m = modele.Replace(" Notebook PC", "").Replace(" Laptop PC", ""); return m.Length == 0 ? Environment.MachineName : m; } }
        // Le nom de Windows et sa version : « Windows 11 Pro », « 25H2 ».
        static string[] systeme; public static string[] Systeme { get { if (systeme == null) using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion")) { string n = (string)k.GetValue("ProductName", "Windows"); int num; if (int.TryParse((string)k.GetValue("CurrentBuildNumber", "0"), out num) && num >= 22000) n = n.Replace("Windows 10", "Windows 11"); systeme = new[] { n, (string)k.GetValue("DisplayVersion", "") }; } return systeme; } }
        public static string[,] Fiche()
        {
            string puce = Lire("Win32_Processor", "Name").Replace("(R)", "").Replace("(TM)", "").Split('@')[0].Replace("CPU", "").Trim(); while (puce.Contains("  ")) puce = puce.Replace("  ", " "); double go; double.TryParse(Lire("Win32_ComputerSystem", "TotalPhysicalMemory"), out go); var d = new System.IO.DriveInfo("C"); string gr = Lire("Win32_VideoController", "Name").Replace("(R)", "");
            return new[,] { { Tr._("Puce"), puce }, { Tr._("Graphismes"), gr }, { Tr._("Mémoire"), Math.Round(go / 1073741824) + Tr._(" Go") }, { Tr._("Disque C:"), Math.Round(d.TotalFreeSpace / 1073741824.0) + Tr._(" Go libres sur ") + Math.Round(d.TotalSize / 1073741824.0) }, { Tr._("Système"), string.Join(" ", Systeme).Trim() } };
        }
        APropos()
        {
            const int M = Verre.Marge; const double L = 290, H = 398; Ui.Preparer(this, true); Topmost = false; Title = "GlowUp - à propos"; Width = L + 2 * M; Height = H + 2 * M; double x = Math.Round((SystemParameters.PrimaryScreenWidth - L) / 2), y = Math.Round((SystemParameters.PrimaryScreenHeight - H) / 2 - 20); Left = x - M; Top = y - M;
            corps = new Grid { Width = L, Height = H, Margin = new Thickness(M), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top }; TextElement.SetFontFamily(corps, Police.Texte); TextOptions.SetTextFormattingMode(corps, TextFormattingMode.Display); corps.Children.Add(Verre.Plaque(Verre.Cuire(Verre.Ecran((int)x, (int)y, (int)L, (int)H, 26), x, y, L, H, 14, .62, .3)));
            var feu = new Canvas { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top }; for (int i = 0; i < 3; i++) { var e = new Ellipse { Width = 12, Height = 12, Fill = Dessin.B(i == 0 ? "#FF5F57" : "#5C5C61") }; Canvas.SetLeft(e, 14 + 20 * i); Canvas.SetTop(e, 14); feu.Children.Add(e); if (i == 0) { e.Cursor = Cursors.Hand; e.MouseLeftButtonUp += delegate { Close(); }; } }
            var p = new StackPanel { Margin = new Thickness(0, 46, 0, 0) }; p.Children.Add(Portable()); p.Children.Add(nom); p.Children.Add(genre); table.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(82) }); table.ColumnDefinitions.Add(new ColumnDefinition()); p.Children.Add(table);
            var b = new Border { CornerRadius = new CornerRadius(7), Background = Dessin.B("#33FFFFFF"), Height = 25, Width = 118, HorizontalAlignment = HorizontalAlignment.Center, Child = new TextBlock { Text = Tr._("Plus d’infos…"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } }; b.MouseLeftButtonUp += delegate { Close(); Preferences.Ouvrir("infos"); }; p.Children.Add(b); corps.Children.Add(p); corps.Children.Add(feu); Content = corps;
            nom.Text = genre.Text = " "; if (fiche != null) { Nommer(); Remplir(fiche); } System.Threading.Tasks.Task.Run(delegate { if (modele == null) { modele = Lire("Win32_ComputerSystem", "Model"); Dispatcher.BeginInvoke(new Action(Nommer)); } return Fiche(); }).ContinueWith(t => Dispatcher.BeginInvoke(new Action(delegate { if (t.IsFaulted) Journal.Noter("à propos", t.Exception); else { fiche = t.Result; Remplir(fiche); } })));
            KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Escape) Close(); }; corps.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { if (e.OriginalSource is Ellipse) return; try { DragMove(); } catch (InvalidOperationException) { } };
        }
        static string modele; static string[,] fiche; // montree tout de suite, puis relue : seule la place libre change
        void Nommer() { string m = modele ?? ""; nom.Text = m.Replace(" Notebook PC", "").Replace(" Laptop PC", ""); if (nom.Text.Length == 0) nom.Text = Environment.MachineName; genre.Text = m.Contains("Notebook") || m.Contains("Laptop") ? Tr._("Ordinateur portable") : ""; }
        void Remplir(string[,] f)
        {
            table.Children.Clear(); table.RowDefinitions.Clear(); for (int i = 0; i < f.GetLength(0); i++) { table.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); var a = new TextBlock { Text = f[i, 0], FontSize = 11.5, FontWeight = FontWeights.SemiBold, TextAlignment = TextAlignment.Right, Margin = new Thickness(0, 0, 8, 7) }; var b = new TextBlock { Text = f[i, 1], FontSize = 11.5, Opacity = .72, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 7) }; Grid.SetRow(a, i); Grid.SetRow(b, i); Grid.SetColumn(b, 1); table.Children.Add(a); table.Children.Add(b); }
        }
        public static FrameworkElement Portable()
        {
            var c = new Canvas { Width = 176, Height = 108, HorizontalAlignment = HorizontalAlignment.Center }; var e = new Border { Width = 146, Height = 96, CornerRadius = new CornerRadius(8, 8, 0, 0), Background = Dessin.B("#0A0A0C"), BorderBrush = Dessin.B("#6E7078"), BorderThickness = new Thickness(1), Padding = new Thickness(4, 4, 4, 6), Child = new Border { CornerRadius = new CornerRadius(4, 4, 0, 0), Background = new ImageBrush(Dessin.FondReduit(320)) { Stretch = Stretch.UniformToFill } } }; Canvas.SetLeft(e, 15); c.Children.Add(e);
            var n = new Path { Data = Geometry.Parse("M 78,4 H 98 V 6 A 2,2 0 0 1 96,8 H 80 A 2,2 0 0 1 78,6 Z"), Fill = Dessin.B("#0A0A0C") }; c.Children.Add(n); c.Children.Add(new Path { Data = Geometry.Parse("M 2,96 H 174 V 98.6 A 6,5 0 0 1 168,103 H 8 A 6,5 0 0 1 2,98.6 Z"), Fill = new LinearGradientBrush(Dessin.C("#D5D7DC"), Dessin.C("#8E9098"), 90) }); c.Children.Add(new Path { Data = Geometry.Parse("M 74,96 H 102 A 3,3 0 0 1 99,99 H 77 A 3,3 0 0 1 74,96 Z"), Fill = Dessin.B("#9A9CA4") }); return c;
        }
        public static System.Windows.Media.Imaging.BitmapSource Apercu() { modele = Lire("Win32_ComputerSystem", "Model"); fiche = Fiche(); var a = new APropos(); a.Content = null; var g = new Grid { Width = a.Width, Height = a.Height }; TextElement.SetForeground(g, Brushes.White); g.Children.Add(new Rectangle { Fill = Dessin.B("#3E4C8C") }); g.Children.Add(a.corps); return Dessin.Rendu(g, (int)a.Width, (int)a.Height); }
    }
}
