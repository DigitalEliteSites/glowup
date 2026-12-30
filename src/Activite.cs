// GlowUp, le moniteur d'activite : ce qui tourne, ce que ca prend, et de quoi quitter une application bloquee. Rien n'est arrete sans un clic et une question. C# 5 / WPF.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace GlowUp
{
    // Le nom et l'image d'un programme en marche.
    static class Processus
    {
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool h, uint p); [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        static readonly ConcurrentDictionary<string, string> noms = new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase); static readonly ConcurrentDictionary<string, ImageSource> images = new ConcurrentDictionary<string, ImageSource>(StringComparer.OrdinalIgnoreCase);
        public static string Chemin(uint p) { var h = OpenProcess(0x1000, false, p); if (h == IntPtr.Zero) return null; try { var s = new StringBuilder(1024); int n = 1024; return W32.QueryFullProcessImageName(h, 0, s, ref n) ? s.ToString() : null; } finally { CloseHandle(h); } }
        public static string Nommer(uint p, out string f)
        {
            f = Chemin(p); if (f == null) return null; string n; if (noms.TryGetValue(f, out n)) return n; try { n = FileVersionInfo.GetVersionInfo(f).FileDescription; } catch (System.IO.IOException) { } if (string.IsNullOrWhiteSpace(n) || n.Length > 44) n = System.IO.Path.GetFileNameWithoutExtension(f); return noms[f] = n.Trim();
        }
        // Sur un fil a part : l'icone de l'application si elle est dans le menu Demarrer, sinon celle du fichier.
        public static ImageSource Image(string f)
        {
            ImageSource i; if (f == null) return null; if (images.TryGetValue(f, out i)) return i; var a = Applis.Liste.FirstOrDefault(x => string.Equals(x.Chemin, f, StringComparison.OrdinalIgnoreCase)); i = a != null ? a.Icone : null; if (i == null) try { i = Applis.IconeSure(f, 64, 900, System.Threading.ApartmentState.MTA); } catch (Exception) { } if (i != null && i.CanFreeze && !i.IsFrozen) i.Freeze(); images[f] = i; return i;
        }
    }

    static class Poubelle { public static void Vider() { Alerte.Demander(Tr._("Vider la corbeille ?"), Tr._("Ce qu’elle contient sera effacé pour de bon."), "poubelle", Tr._("Vider"), true, delegate { Task.Run(delegate { W32.SHEmptyRecycleBin(IntPtr.Zero, null, 7); }).ContinueWith(t => Barre.Moi.Dispatcher.BeginInvoke(new Action(Preferences.Revoir))); }); } }

    class Activite : Vitre
    {
        class Groupe { public string Nom, Chemin; public double Cpu; public long Memoire; public bool Fenetre, Bloque; public List<int> Pids = new List<int>(); public ImageSource Image; }
        const double L = 470, H = 500; const int M = Verre.Marge; static Activite ouverte; readonly Grid corps = new Grid { Width = L, Height = H, Margin = new Thickness(M) }; readonly StackPanel liste = new StackPanel { Margin = new Thickness(10, 0, 10, 8) }; readonly DispatcherTimer rythme = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
        readonly TextBlock resume = T("", 12, .7), choisi = T("", 12.5, 1); Border quitter, forcer; Defileur rouleau; bool tout, lit, ferme; string sel; List<Groupe> vus = new List<Groupe>(); Dictionary<int, TimeSpan> avant = new Dictionary<int, TimeSpan>(); DateTime quand; readonly List<Border> onglets = new List<Border>();

        public static void Basculer() { if (ouverte != null) { ouverte.Close(); return; } ouverte = new Activite(false); ouverte.Closed += delegate { ouverte = null; }; Ui.Devant(ouverte); }
        static TextBlock T(string t, double c, double o) { return new TextBlock { Text = t, FontSize = c, Opacity = o, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center }; }
        Activite(bool essai)
        {
            Ui.Preparer(this, true); Topmost = false; ShowInTaskbar = true; Title = Tr._("Moniteur d’activité"); FontFamily = Police.Texte; Width = L + 2 * M; Height = H + 2 * M; double x = Math.Round((SystemParameters.PrimaryScreenWidth - L) / 2), y = Math.Round((SystemParameters.PrimaryScreenHeight - H) * .42); Left = x - M; Top = y - M; corps.HorizontalAlignment = HorizontalAlignment.Left; corps.VerticalAlignment = VerticalAlignment.Top; TextOptions.SetTextFormattingMode(corps, TextFormattingMode.Display);
            corps.Children.Add(Verre.Plaque(Verre.Cuire(essai ? Verre.Papier((int)x, (int)y, (int)L, (int)H, 26) : Verre.Ecran((int)x, (int)y, (int)L, (int)H, 26), x, y, L, H, 18, .7, .3))); corps.RowDefinitions.Add(new RowDefinition { Height = new GridLength(86) }); corps.RowDefinitions.Add(new RowDefinition()); corps.RowDefinitions.Add(new RowDefinition { Height = new GridLength(54) }); Grid.SetRowSpan(corps.Children[0], 3); Content = corps;
            var haut = new Canvas { Background = Brushes.Transparent }; corps.Children.Add(haut); for (int i = 0; i < 3; i++) { var e = new Ellipse { Width = 12, Height = 12, Fill = Dessin.B(i == 0 ? "#FF5F57" : i == 1 ? "#FEBC2E" : "#5C5C61") }; Canvas.SetLeft(e, 15 + 20 * i); Canvas.SetTop(e, 15); haut.Children.Add(e); if (i == 0) e.MouseLeftButtonUp += delegate { Close(); }; else if (i == 1) e.MouseLeftButtonUp += delegate { WindowState = WindowState.Minimized; }; }
            var t = T(Tr._("Moniteur d’activité"), 14, 1); t.FontWeight = FontWeights.SemiBold; Canvas.SetLeft(t, 86); Canvas.SetTop(t, 12); haut.Children.Add(t); Canvas.SetLeft(resume, 18); Canvas.SetTop(resume, 51); haut.Children.Add(resume);
            var s = new StackPanel { Orientation = Orientation.Horizontal }; for (int i = 0; i < 2; i++) { bool to = i == 1; var b = Bouton(i == 0 ? Tr._("Applications") : Tr._("Tout"), null); b.MouseLeftButtonUp += delegate { tout = to; Peindre(); Montrer(); }; onglets.Add(b); s.Children.Add(b); } Canvas.SetRight(s, 16); Canvas.SetTop(s, 45); haut.Children.Add(s); Peindre();
            rouleau = new Defileur(liste, 2); Grid.SetRow(rouleau, 1); corps.Children.Add(rouleau); var bas = new DockPanel { Margin = new Thickness(18, 0, 16, 0), LastChildFill = true }; Grid.SetRow(bas, 2); forcer = Bouton(Tr._("Forcer à quitter…"), delegate { Arreter(true); }); quitter = Bouton(Tr._("Quitter"), delegate { Arreter(false); }); DockPanel.SetDock(forcer, Dock.Right); DockPanel.SetDock(quitter, Dock.Right); bas.Children.Add(forcer); bas.Children.Add(quitter); bas.Children.Add(choisi); corps.Children.Add(bas); Choisir(null); if (essai) return;
            haut.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { if (e.OriginalSource is Canvas) try { DragMove(); } catch (InvalidOperationException) { } }; PreviewKeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Escape) Close(); else if (e.Key == Key.Delete && sel != null) Arreter(false); }; rythme.Tick += delegate { rythme.Interval = TimeSpan.FromSeconds(2); if (WindowState != WindowState.Minimized) Relire(); }; Closing += delegate { ferme = true; rythme.Stop(); rouleau.Arreter(); }; corps.BeginAnimation(OpacityProperty, Ui.Anim(0, 1, 140)); Relire(); rythme.Start(); Preferences.Apres(700, Relire);
        }
        Border Bouton(string t, Action a) { var b = new Border { Height = 26, CornerRadius = new CornerRadius(13), Padding = new Thickness(13, 0, 13, 0), Margin = new Thickness(7, 0, 0, 0), Background = Dessin.B("#26FFFFFF"), VerticalAlignment = VerticalAlignment.Center, Child = new TextBlock { Text = t, FontSize = 12, FontWeight = FontWeights.Medium, VerticalAlignment = VerticalAlignment.Center } }; if (a != null) { Ui.Reagir(b, 1.03); b.MouseLeftButtonUp += delegate { a(); }; } return b; }
        void Peindre() { for (int i = 0; i < 2; i++) onglets[i].Background = (i == 1) == tout ? Ton.Accent : Dessin.B("#26FFFFFF"); }

        async void Relire()
        {
            if (lit || ferme) return; lit = true; try { var l = await Task.Run(delegate { return Lire(); }); if (ferme) return; vus = l; Montrer(); } catch (Exception e) { Journal.Noter("activite", e); } finally { lit = false; }
        }
        List<Groupe> Lire()
        {
            var r = new Dictionary<string, Groupe>(); var neuf = new Dictionary<int, TimeSpan>(); double ms = (DateTime.UtcNow - quand).TotalMilliseconds; bool juste = quand != DateTime.MinValue; quand = DateTime.UtcNow; int session = Process.GetCurrentProcess().SessionId; var fen = new HashSet<int>(); foreach (var h in LeDock.Fenetres()) { uint q; W32.GetWindowThreadProcessId(h, out q); fen.Add((int)q); }
            foreach (var p in Process.GetProcesses()) using (p) try
                    {
                        if (p.Id < 5) continue; string f, n = Processus.Nommer((uint)p.Id, out f); bool mien = n != null && p.SessionId == session; if (n == null) { n = p.ProcessName; } if (!mien) n = Tr._("Windows et services"); Groupe g; if (!r.TryGetValue(n, out g)) r[n] = g = new Groupe { Nom = n, Chemin = mien ? f : null }; g.Memoire += p.PrivateMemorySize64; if (mien) g.Pids.Add(p.Id); if (fen.Contains(p.Id)) { g.Fenetre = true; if (!p.Responding) g.Bloque = true; }
                        try { var t = p.TotalProcessorTime; neuf[p.Id] = t; TimeSpan a; if (juste && ms > 200 && avant.TryGetValue(p.Id, out a)) g.Cpu += (t - a).TotalMilliseconds / ms / Environment.ProcessorCount * 100; } catch (Win32Exception) { }
                    }
                    catch (InvalidOperationException) { } catch (Win32Exception) { }
            avant = neuf; foreach (var g in r.Values) if (g.Chemin != null) g.Image = Processus.Image(g.Chemin); return r.Values.OrderByDescending(g => Math.Round(g.Cpu)).ThenByDescending(g => g.Memoire).ToList();
        }
        static string Taille(long o) { double m = o / 1048576.0; return m >= 1000 ? (m / 1024).ToString("0.0", Tr.C) + Tr._(" Go") : Math.Round(m) + Tr._(" Mo"); }
        void Montrer()
        {
            resume.Text = Tr._("Processeur ") + Tr.Pour((int)Math.Round(Math.Min(100, vus.Sum(g => g.Cpu)))) + "   ·   " + Tr._("Mémoire ") + Tr.Pour((int)Math.Round(Materiel.Memoire() * 100)); double place = rouleau.Place; liste.Children.Clear(); foreach (var g in vus.Where(g => tout || g.Fenetre)) liste.Children.Add(Ligne(g)); if (!vus.Any(g => g.Nom == sel)) Choisir(null); rouleau.Poser(place);
        }
        Border Ligne(Groupe g)
        {
            var d = new DockPanel { LastChildFill = true }; var i = g.Image != null ? (FrameworkElement)new Image { Source = g.Image, Width = 22, Height = 22 } : new Border { Width = 22, Height = 22, Child = new Sym("puce", 16, Brushes.White) }; i.Margin = new Thickness(0, 0, 10, 0); DockPanel.SetDock(i, Dock.Left); d.Children.Add(i); var m = T(Taille(g.Memoire), 12, .75); m.Width = 66; m.TextAlignment = TextAlignment.Right; DockPanel.SetDock(m, Dock.Right); d.Children.Add(m); var c = T(g.Cpu < .05 ? "–" : g.Cpu.ToString("0.0", Tr.C) + (Tr.Francais ? " %" : "%"), 12, g.Cpu > 20 ? 1 : .75); if (g.Cpu > 20) c.Foreground = Dessin.B("#FF9F0A"); c.Width = 58; c.TextAlignment = TextAlignment.Right; DockPanel.SetDock(c, Dock.Right); d.Children.Add(c);
            var n = T(g.Nom, 13, 1); if (g.Bloque) { n.Text += "  " + Tr._("(ne répond pas)"); n.Foreground = Dessin.B("#FF6961"); } d.Children.Add(n); var b = new Border { Height = 32, CornerRadius = new CornerRadius(8), Padding = new Thickness(9, 0, 10, 0), Child = d, Background = g.Nom == sel ? Ton.Accent : Brushes.Transparent }; b.MouseEnter += delegate { if (g.Nom != sel) b.Background = Dessin.B("#1AFFFFFF"); }; b.MouseLeave += delegate { if (g.Nom != sel) b.Background = Brushes.Transparent; }; b.MouseLeftButtonDown += delegate { Choisir(g); Montrer(); }; return b;
        }
        // GlowUp, l'Explorateur et les programmes de Windows ne s'arretent pas d'ici : le PC en a besoin.
        static bool Intouchable(Groupe g) { string f = g.Chemin == null ? "" : System.IO.Path.GetFileName(g.Chemin).ToLowerInvariant(); return g.Pids.Count == 0 || g.Pids.Contains(Process.GetCurrentProcess().Id) || f == "explorer.exe" || !g.Fenetre && g.Chemin != null && g.Chemin.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows), StringComparison.OrdinalIgnoreCase); }
        void Choisir(Groupe g)
        {
            sel = g == null ? null : g.Nom; bool peut = g != null && !Intouchable(g); choisi.Text = g == null ? Tr._("Choisis une application.") : peut ? g.Nom : Tr._("Windows en a besoin."); choisi.Opacity = g == null || !peut ? .6 : 1; quitter.IsHitTestVisible = forcer.IsHitTestVisible = peut; forcer.Opacity = peut ? 1 : .35; quitter.Opacity = peut && g.Fenetre ? 1 : .35; if (peut && !g.Fenetre) quitter.IsHitTestVisible = false;
        }
        void Arreter(bool force)
        {
            var g = vus.FirstOrDefault(x => x.Nom == sel); if (g == null || Intouchable(g)) return; var p = g.Pids.ToList(); if (!force) { foreach (var h in LeDock.Fenetres()) { uint q; W32.GetWindowThreadProcessId(h, out q); if (p.Contains((int)q)) W32.PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); } Preferences.Apres(900, Relire); return; }
            Alerte.Demander(string.Format(Tr._("Forcer « {0} » à quitter ?"), g.Nom), Tr._("Ce qui n’est pas enregistré dedans sera perdu."), "croix", Tr._("Forcer à quitter"), true, delegate { foreach (int k in p) try { using (var x = Process.GetProcessById(k)) x.Kill(); } catch (ArgumentException) { } catch (InvalidOperationException) { } catch (Win32Exception e) { Journal.Noter("activite", e.Message); } if (!ferme) Preferences.Apres(600, Relire); });
        }
        public static FrameworkElement Apercu()
        {
            var a = new Activite(true); a.vus = new List<Groupe> { new Groupe { Nom = "Edge", Cpu = 23.4, Memoire = 1240L << 20, Fenetre = true, Pids = { 9 } }, new Groupe { Nom = "Photos", Cpu = 6.1, Memoire = 890L << 20, Fenetre = true, Pids = { 9 } }, new Groupe { Nom = "Studio", Cpu = 1.2, Memoire = 310L << 20, Fenetre = true, Bloque = true, Pids = { 9 } }, new Groupe { Nom = "GlowUp", Cpu = .4, Memoire = 200L << 20, Fenetre = true, Pids = { 9 } } }; a.Choisir(a.vus[1]); a.Montrer(); a.resume.Text = Tr._("Processeur ") + Tr.Pour(31) + "   ·   " + Tr._("Mémoire ") + Tr.Pour(58); a.Content = null; a.corps.Margin = new Thickness(a.Left + M, a.Top + M, 0, 0); return a.corps;
        }
    }
}
