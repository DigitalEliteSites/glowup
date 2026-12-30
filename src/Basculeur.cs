// GlowUp, Alt + Tab comme sur un Mac : une rangee d'applications (et non de fenetres), on relache pour y aller. C# 5 / WPF.
// Un tapotement passe tout de suite a l'appli precedente. Panneau ouvert : Tab et les fleches choisissent, bas/haut change de fenetre, Q quitte, H masque, Echap renonce, la souris marche aussi.
// Alt + la touche au-dessus de Tab passe d'une fenetre a l'autre de la meme application. Impr ecran ouvre la capture de GlowUp (Capture.cs). Le crochet clavier ne regarde que ces touches-la, ne garde rien et laisse passer tout le reste.
// Devant une fenetre lancee en administrateur, Windows ne montre pas les touches a GlowUp : son propre Alt + Tab prend le relais.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace GlowUp
{
    class Groupe { public string Cle, Nom; public ImageSource Icone; public List<IntPtr> Fenetres = new List<IntPtr>(); }

    static class Basculeur
    {
        static Thread fil; static Dispatcher boucle, ui; static IntPtr crochet; static readonly W32.CrochetProc rappel = Touche; static volatile bool actif, tab, photo, voix;
        public static void Regler(Dispatcher d) { ui = d; tab = Reglages.Lire("alttab"); photo = Photographe.Voulu; voix = IA.Prete; if (tab || photo || voix) Demarrer(); else Arreter(); }
        static void Demarrer()
        {
            if (fil != null) return; var pret = new ManualResetEvent(false);
            fil = new Thread(delegate()
            {
                boucle = Dispatcher.CurrentDispatcher; Accrocher(); pret.Set(); // Windows retire sans prevenir un crochet qui a tarde une fois a repondre : on le repose de temps en temps
                var t = new DispatcherTimer { Interval = TimeSpan.FromMinutes(4) }; t.Tick += delegate { if (!actif) { Decrocher(); Accrocher(); } }; t.Start(); Dispatcher.Run(); t.Stop(); Decrocher();
            }) { IsBackground = true, Name = "basculeur", Priority = ThreadPriority.Highest }; fil.SetApartmentState(ApartmentState.STA); fil.Start(); pret.WaitOne(1000);
        }
        static void Accrocher() { crochet = W32.SetWindowsHookEx(13, rappel, W32.GetModuleHandle(null), 0); }
        static void Decrocher() { if (crochet != IntPtr.Zero) W32.UnhookWindowsHookEx(crochet); crochet = IntPtr.Zero; }
        public static void Arreter() { if (fil == null) return; boucle.BeginInvokeShutdown(DispatcherPriority.Send); fil.Join(600); fil = null; actif = false; }

        static bool Bas(int k) { return (W32.GetAsyncKeyState(k) & 0x8000) != 0; }
        static void Dire(string quoi) { ui.BeginInvoke(DispatcherPriority.Send, new Action(delegate { try { PanneauBascule.Recevoir(quoi); } catch (Exception e) { Journal.Noter("basculeur", e); Finir(); PanneauBascule.Oublier(); } })); }
        public static void Finir() { actif = false; }

        static IntPtr Touche(int n, IntPtr w, IntPtr l)
        {
            if (n >= 0)
            {
                int m = w.ToInt32(), k = Marshal.ReadInt32(l); bool bas = m == 0x100 || m == 0x104;
                if (voix && !actif) Doubler(k, bas, l);
                if (!actif)
                {
                    if (k == 0x2C && photo && (Marshal.ReadInt32(l, 8) & 0x20) == 0 && !Bas(0x5B) && !Bas(0x5C)) { if (bas) ui.BeginInvoke(new Action(Photographe.Lancer)); return new IntPtr(1); } // Impr ecran ; avec Alt ou Windows, c'est toujours celle de Windows
                    if (tab && bas && (k == 9 || Marshal.ReadInt32(l, 4) == 0x29) && (Marshal.ReadInt32(l, 8) & 0x20) != 0 && !Bas(0x11) && !Bas(0x5B) && !Bas(0x5C)) { if (k != 9) { Dire("fenetre"); return new IntPtr(1); } actif = true; Dire(Bas(0x10) ? "ouvrir-" : "ouvrir+"); return new IntPtr(1); }
                }
                else if (k == 0x12 || k == 0xA4 || k == 0xA5) { if (!bas) { actif = false; Dire("valider"); } }
                else if (k != 0x10 && k != 0xA0 && k != 0xA1 && k != 0xE8)
                {
                    if (bas) { string q = k == 9 ? (Bas(0x10) ? "-" : "+") : k == 0x27 ? "+" : k == 0x25 ? "-" : k == 0x28 ? "bas" : k == 0x26 ? "haut" : k == 0x1B ? "renoncer" : k == 0x0D || k == 0x20 ? "valider" : k == 0x51 ? "quitter" : k == 0x48 ? "masquer" : null; if (k == 0x1B || k == 0x0D || k == 0x20) actif = false; if (q != null) Dire(q); return new IntPtr(1); } // une touche qui remonte passe toujours : elle a pu etre enfoncee avant
                }
            }
            return W32.CallNextHookEx(crochet, n, w, l);
        }
        // Deux petits coups sur Ctrl, sans rien toucher d'autre entre les deux : ton IA (IA.cs), si tu en branches une. Alt Gr passe par un faux Ctrl, qu'on ecarte.
        static int pas, quand, toucheVue;
        static void Doubler(int k, bool bas, IntPtr l)
        {
            int t = Marshal.ReadInt32(l, 12); bool ctrl = (k == 0xA2 || k == 0xA3 || k == 0x11) && Marshal.ReadInt32(l, 4) != 0x21D; if (!ctrl) { if (k != 0xE8) pas = 0; return; } if (bas && (pas == 1 || pas == 3)) { return; } // elle se repete tant qu'on la tient
            if (bas) { pas = pas == 2 && k == toucheVue && t - quand < 320 ? 3 : 1; toucheVue = k; quand = t; } else if (pas == 1) { pas = t - quand < 260 ? 2 : 0; quand = t; } else if (pas == 3) { bool oui = t - quand < 260 && !Bas(1) && !Bas(2) && !Bas(0x10) && !Bas(0x12); pas = 0; if (oui) ui.BeginInvoke(new Action(IA.Appeler)); }
        }
        // Une touche sans nom est tapee pendant qu'Alt est enfonce : l'appli en cours n'ouvre pas son menu quand Alt remonte, et Windows accepte le changement de fenetre.
        public static void Couvrir() { W32.keybd_event(0xE8, 0, 0, UIntPtr.Zero); W32.keybd_event(0xE8, 0, 2, UIntPtr.Zero); }
        public static bool AltBas { get { return Bas(0x12); } }
    }

    class PanneauBascule : Vitre
    {
        const int M = Verre.Marge; static List<Groupe> groupes; static int sel; static int[] vue; static PanneauBascule moi; static DispatcherTimer attente, garde; static bool fini = true;

        public static void Recevoir(string q)
        {
            if (q == "fenetre") { Tourner(); return; }
            if (q.StartsWith("ouvrir"))
            {
                Oublier(); Basculeur.Couvrir(); groupes = LeDock.Groupes(); if (groupes.Count == 0) { Basculeur.Finir(); return; } fini = false; vue = new int[groupes.Count]; var ici = W32.GetForegroundWindow(); bool dedans = groupes[0].Fenetres.Contains(ici); // rien devant (le bureau) : la premiere appli est deja la bonne
                if (groupes.Count == 1) { sel = 0; if (dedans && groupes[0].Fenetres.Count > 1) vue[0] = 1; } else sel = q == "ouvrir-" ? groupes.Count - 1 : dedans ? 1 : 0;
                attente = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(110) }; attente.Tick += delegate { attente.Stop(); if (fini) return; try { moi = new PanneauBascule(false); moi.Show(); } catch (Exception e) { Journal.Noter("basculeur", e); } }; attente.Start();
                garde = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) }; garde.Tick += delegate { if (!Basculeur.AltBas) Recevoir("valider"); }; garde.Start(); return; // Alt relache hors de portee du crochet (ecran verrouille) : on ne reste pas ouvert
            }
            if (fini) return; int n = groupes.Count;
            if (q == "+" || q == "-") { sel = (sel + (q == "+" ? 1 : n - 1)) % n; Peindre(); }
            else if (q == "bas" || q == "haut") { int k = groupes[sel].Fenetres.Count; vue[sel] = (vue[sel] + (q == "bas" ? 1 : k - 1)) % k; Peindre(); }
            else if (q == "renoncer") { Basculeur.Finir(); Oublier(); }
            else if (q == "valider") { var h = groupes[sel].Fenetres[vue[sel]]; Basculeur.Finir(); Oublier(); Venir(h); }
            else if (q == "masquer") { foreach (var h in groupes[sel].Fenetres) W32.ShowWindowAsync(h, 6); }
            else if (q == "quitter")
            {
                foreach (var h in groupes[sel].Fenetres) W32.PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); if (n == 1) { Basculeur.Finir(); Oublier(); return; } var v = vue.ToList(); v.RemoveAt(sel); vue = v.ToArray(); groupes.RemoveAt(sel); sel = Math.Min(sel, groupes.Count - 1); if (moi != null) moi.Construire();
            }
        }
        public static void Oublier() { fini = true; if (attente != null) attente.Stop(); if (garde != null) garde.Stop(); if (moi != null) { var m = moi; moi = null; m.Close(); } }
        static void Venir(IntPtr h) { if (!W32.IsWindow(h)) return; if (W32.GetForegroundWindow() != h) Basculeur.Couvrir(); LeDock.Montrer(h); }
        static void Tourner() { var g = LeDock.Groupes().FirstOrDefault(x => x.Fenetres.Contains(W32.GetForegroundWindow())); Basculeur.Couvrir(); if (g != null && g.Fenetres.Count > 1) Venir(g.Fenetres.Last()); }

        // --- le panneau ---
        readonly Canvas toile = new Canvas(); readonly List<Border> cases = new List<Border>(); readonly TextBlock nom = new TextBlock { FontSize = 13, FontWeight = FontWeights.Medium, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }, detail = new TextBlock { FontSize = 11.5, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Foreground = Dessin.B("#A6FFFFFF") }; double pas, l0, h0; readonly bool apercu; Point pointeur = new Point(double.NaN, 0);

        PanneauBascule(bool ap)
        {
            apercu = ap; Ui.Preparer(this, true); Title = "GlowUp - applications"; ShowActivated = false; FontFamily = Police.Texte; Content = toile; TextElement.SetFontFamily(toile, Police.Texte); TextElement.SetForeground(toile, Brushes.White);
            SourceInitialized += delegate { var h = new WindowInteropHelper(this).Handle; W32.SetWindowLong(h, -20, W32.GetWindowLong(h, -20) | 0x08000080); HwndSource.FromHwnd(h).AddHook(delegate(IntPtr a, int m, IntPtr w, IntPtr l, ref bool f) { if (m == 0x21) { f = true; return new IntPtr(3); } return IntPtr.Zero; }); }; Construire();
        }
        void Construire()
        {
            double le = SystemParameters.PrimaryScreenWidth, he = SystemParameters.PrimaryScreenHeight; int n = groupes.Count; pas = Math.Floor(Math.Min(100, (le - 120) / n)); l0 = Math.Max(n * pas + 28, 190); h0 = pas + 28 + 40; Width = l0 + 2 * M; Height = h0 + 2 * M; Left = Math.Round((le - Width) / 2); Top = Math.Round((he - Height) / 2);
            toile.Children.Clear(); cases.Clear(); var z = apercu ? Verre.Papier((int)Left, (int)Top, (int)Width, (int)Height, 20) : Verre.Ecran((int)Left, (int)Top, (int)Width, (int)Height, 20); var f = Verre.Plaque(Verre.Cuire(z, Left + M, Top + M, l0, h0, 30, .46, .45)); f.HorizontalAlignment = HorizontalAlignment.Left; f.VerticalAlignment = VerticalAlignment.Top; var fond = new Grid(); fond.Children.Add(f); Canvas.SetLeft(fond, M); Canvas.SetTop(fond, M); toile.Children.Add(fond);
            double x = M + (l0 - n * pas) / 2; for (int i = 0; i < n; i++)
            {
                int k = i; var g = groupes[i]; double t = Math.Round(pas * .76); var c = new Grid(); if (g.Icone != null) c.Children.Add(new Image { Source = g.Icone, Width = t, Height = t }); else c.Children.Add(new Sym("fenetres", t * .6, Brushes.White)); var b = new Border { Width = pas, Height = pas, CornerRadius = new CornerRadius(pas * .24), Child = c, Background = Brushes.Transparent }; RenderOptions.SetBitmapScalingMode(b, BitmapScalingMode.HighQuality);
                if (g.Fenetres.All(W32.IsIconic)) c.Children[0].Opacity = .55; b.MouseMove += delegate(object o, MouseEventArgs e) { var p = e.GetPosition(this); if (double.IsNaN(pointeur.X)) { pointeur = p; return; } if (p == pointeur) return; pointeur = p; if (sel != k) { sel = k; Peindre(); } }; b.MouseLeftButtonUp += delegate { sel = k; Recevoir("valider"); };
                Canvas.SetLeft(b, x + i * pas); Canvas.SetTop(b, M + 14); toile.Children.Add(b); cases.Add(b);
            }
            foreach (var t in new[] { nom, detail }) toile.Children.Add(t); Colorer();
        }
        static void Peindre() { if (moi != null) moi.Colorer(); }
        void Colorer()
        {
            for (int i = 0; i < cases.Count; i++) cases[i].Background = i == sel ? Dessin.B("#3AFFFFFF") : Brushes.Transparent; var g = groupes[sel]; nom.Text = g.Nom; var h = g.Fenetres[vue[sel]]; detail.Text = g.Fenetres.Count > 1 ? (vue[sel] + 1) + " / " + g.Fenetres.Count + "  ·  " + W32.Titre(h) : "";
            double cx = M + (l0 - groupes.Count * pas) / 2 + (sel + .5) * pas; foreach (var t in new[] { nom, detail }) { t.MaxWidth = Math.Min(l0 - 28, 420); t.Measure(new Size(1000, 40)); double w = t.DesiredSize.Width; Canvas.SetLeft(t, Math.Round(Math.Max(M + 14, Math.Min(M + l0 - 14 - w, cx - w / 2)))); } Canvas.SetTop(nom, M + 14 + pas + (g.Fenetres.Count > 1 ? 7 : 14)); Canvas.SetTop(detail, M + 14 + pas + 26);
        }
        public static BitmapSource Apercu(int n)
        {
            groupes = Applis.Liste.Where(a => a.Icone != null).Take(n).Select(a => new Groupe { Nom = a.Nom, Icone = a.Icone, Fenetres = { IntPtr.Zero } }).ToList(); if (n > 2) { groupes[2].Fenetres.Add(IntPtr.Zero); groupes[2].Fenetres.Add(IntPtr.Zero); } vue = new int[n]; sel = Math.Min(2, n - 1); var p = new PanneauBascule(true); p.Content = null; p.toile.Margin = new Thickness(p.Left, p.Top, 0, 0); var g = Spotlight.Fenetre(); g.Children.Add(p.toile); return Dessin.Rendu(g, 1366, 768);
        }
    }
}
