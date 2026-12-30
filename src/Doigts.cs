// GlowUp, les gestes du pave tactile comme sur un Mac : trois doigts vers le haut, toutes les fenetres suivent la main ; vers le bas, celles de l'app ; sur le cote, le bureau voisin ;
// quatre doigts pinces, le Launchpad ; ecartes, le bureau. Windows garde ses gestes a quatre doigts et rend ceux a trois doigts (un reglage de Windows, note puis remis). C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;

namespace GlowUp
{
    static partial class W32
    {
        [StructLayout(LayoutKind.Sequential)] public struct ECOUTE { public ushort page, usage; public uint f; public IntPtr h; }
        [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterRawInputDevices(ECOUTE[] e, uint n, uint t);
        [DllImport("user32.dll")] public static extern uint GetRawInputData(IntPtr h, uint c, IntPtr b, ref uint t, uint entete);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint GetRawInputDeviceInfo(IntPtr h, uint c, IntPtr p, ref uint t);
        [DllImport("hid.dll")] public static extern int HidP_GetUsageValue(int type, ushort page, ushort lien, ushort usage, out uint v, IntPtr pre, IntPtr r, uint n);
        [DllImport("hid.dll")] public static extern int HidP_GetUsages(int type, ushort page, ushort lien, [Out] ushort[] l, ref uint n, IntPtr pre, IntPtr r, uint t);
        [DllImport("hid.dll")] public static extern int HidP_GetSpecificValueCaps(int type, ushort page, ushort lien, ushort usage, [Out] byte[] caps, ref ushort n, IntPtr pre);
        [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")] public static extern bool LirePave(uint a, uint t, [In, Out] byte[] b, uint f);
        [DllImport("wtsapi32.dll", EntryPoint = "WTSQuerySessionInformationW")] public static extern bool WTSQuerySessionInformation(IntPtr s, int id, int c, out IntPtr b, out uint n);
        [DllImport("wtsapi32.dll")] public static extern void WTSFreeMemory(IntPtr p);
    }

    struct Contact { public int Id; public double X, Y; } // en millimetres

    // Ce que la main veut dire. Aucune dependance a l'ecran : l'autotest lui donne des doigts inventes.
    class Main
    {
        enum Etat { Rien, Attente, Suivi, Cote, Fini }
        public const double Seuil = 3, Course = 23; // il faut 3 mm pour choisir un sens ; 23 mm pour tout ouvrir (une vraie main fait 15 a 25 mm)
        public Action Pose; public Action<bool> Leve; bool trois, passif; double t0, dernier;
        public Func<bool> Peut; public Action<bool> Debut; public Action<double> Suite; public Action<bool> Fin; public Action<string> Coup;
        Etat etat; bool haut; double avance, vitesse, vu; readonly Dictionary<int, Contact> pose = new Dictionary<int, Contact>();
        void Poser(List<Contact> l) { pose.Clear(); foreach (var c in l) pose[c.Id] = c; }
        public bool Occupe { get { return etat != Etat.Rien; } }
        // Trois doigts viennent de quitter le pave : etait-ce un simple toucher ?
        void Lever() { trois = false; if (Leve != null) Leve((passif || etat == Etat.Attente) && dernier - t0 < 600); }
        public void Repos() { if (trois) Lever(); if (etat == Etat.Suivi) Lacher(); etat = Etat.Rien; }
        void Lacher() { etat = Etat.Fini; Fin(vitesse > 110 || (avance > Course * .36 && vitesse > -60)); }
        // Deplacement moyen des doigts deja la au debut.
        bool Mesurer(List<Contact> l, out double dx, out double dy) { dx = dy = 0; int n = 0; foreach (var c in l) { Contact p; if (!pose.TryGetValue(c.Id, out p)) continue; dx += c.X - p.X; dy += c.Y - p.Y; n++; } if (n == 0) return false; dx /= n; dy /= n; return true; }
        static double Ouverture(IEnumerable<Contact> l) { double x = l.Average(c => c.X), y = l.Average(c => c.Y); return l.Average(c => Math.Sqrt((c.X - x) * (c.X - x) + (c.Y - y) * (c.Y - y))); }
        public void Trame(List<Contact> l, double ms)
        {
            int n = l.Count; if (n >= 3) { dernier = ms; if (!trois) { trois = true; t0 = ms; passif = !Peut(); if (Pose != null) Pose(); } } else if (trois) Lever(); if (n == 0) { Repos(); return; } if (etat == Etat.Fini) return; double dx, dy;
            if (etat == Etat.Rien) { if (n < 3) return; if (!Peut()) { etat = Etat.Fini; return; } Poser(l); etat = Etat.Attente; return; }
            if (etat == Etat.Attente)
            {
                if (n < 3) { etat = Etat.Rien; return; } if (n != pose.Count || l.Any(c => !pose.ContainsKey(c.Id))) { Poser(l); return; } Mesurer(l, out dx, out dy); double d = Math.Sqrt(dx * dx + dy * dy);
                if (n == 3) { if (d < Seuil) return; if (Math.Abs(dy) >= Math.Abs(dx)) { haut = dy < 0; etat = Etat.Suivi; avance = 0; vitesse = 0; vu = ms; Debut(haut); } else etat = Etat.Cote; return; }
                double r = Ouverture(l) / Math.Max(1, Ouverture(pose.Values)); if (d > 16) etat = Etat.Fini; else if (r < .76) { etat = Etat.Fini; Coup("pince"); } else if (r > 1.32) { etat = Etat.Fini; Coup("ecarte"); } return;
            }
            if (n < 3 || !Mesurer(l, out dx, out dy)) { if (etat == Etat.Suivi) Lacher(); etat = Etat.Fini; return; }
            if (etat == Etat.Cote) { if (Math.Abs(dx) > 13) { etat = Etat.Fini; Coup(dx < 0 ? "gauche" : "droite"); } return; }
            double a = (haut ? -dy : dy) - Seuil, t = Math.Max(1, ms - vu); vitesse += ((a - avance) / t * 1000 - vitesse) * Math.Min(1, t / 40); avance = a; vu = ms; Suite(Math.Max(0, Math.Min(1, a / Course)));
        }

        // Six gestes joues avec des doigts inventes : ce que GlowUp en comprend.
        public static bool Essayer(Action<string, bool> dit)
        {
            bool tout = true; Action<string, string, Func<double, int, Contact>, int, int> joue = delegate(string nom, string attendu, Func<double, int, Contact> ou, int doigts, int duree)
            {
                var s = new List<string>(); double p = 0; var m = new Main { Peut = () => true, Debut = h => s.Add(h ? "haut" : "bas"), Suite = x => p = x, Fin = ok => s.Add(ok ? "ouvre" : "revient"), Coup = s.Add }; for (int t = 0; t <= duree; t += 8) { int n = Math.Min(doigts, 1 + t / 16); m.Trame(Enumerable.Range(0, n).Select(i => ou(Math.Max(0, (t - 60.0) / Math.Max(1, duree - 60)), i)).ToList(), t); } m.Trame(new List<Contact>(), duree + 8);
                bool bon = string.Join(" ", s) == attendu; tout &= bon; dit("geste, " + nom + (bon ? "" : " -> " + string.Join(" ", s)), bon);
            };
            Func<int, double> col = i => 30 + 18 * i; joue("trois doigts vers le haut", "haut ouvre", (k, i) => new Contact { Id = i, X = col(i), Y = 45 - 30 * k }, 3, 260); joue("petit mouvement lent : on revient", "haut revient", (k, i) => new Contact { Id = i, X = col(i), Y = 45 - 9 * k }, 3, 900); joue("vers le bas", "bas ouvre", (k, i) => new Contact { Id = i, X = col(i), Y = 10 + 30 * k }, 3, 260);
            joue("vers la gauche", "gauche", (k, i) => new Contact { Id = i, X = col(i) + 30 - 30 * k, Y = 30 + 3 * k }, 3, 260); joue("quatre doigts pinces", "pince", (k, i) => new Contact { Id = i, X = 50 + (i - 1.5) * 20 * (1 - .5 * k), Y = 30 + (i % 2) * 8 * (1 - .5 * k) }, 4, 300); joue("quatre doigts ecartes", "ecarte", (k, i) => new Contact { Id = i, X = 50 + (i - 1.5) * 10 * (1 + k), Y = 30 + (i % 2) * 5 * (1 + k) }, 4, 300);
            joue("quatre doigts qui glissent : a Windows", "", (k, i) => new Contact { Id = i, X = 20 + 15 * i, Y = 45 - 30 * k }, 4, 260); joue("deux doigts qui font defiler", "", (k, i) => new Contact { Id = i, X = col(i), Y = 45 - 30 * k }, 2, 260); joue("doigts poses sans bouger", "", (k, i) => new Contact { Id = i, X = col(i) + k, Y = 30 }, 3, 500); return tout;
        }
    }

    static class Doigts
    {
        const string Cle = @"Software\Microsoft\Windows\CurrentVersion\PrecisionTouchPad", Valeur = "ThreeFingerSlideEnabled";
        static Thread fil; static Dispatcher boucle, ui; static readonly object verrou = new object();

        // Un pave de precision qui suit au moins trois doigts.
        public static readonly int Max = Compter();
        static int Compter() { var b = new byte[44]; b[0] = 1; if (W32.LirePave(0xAE, 44, b, 0) && (b[12] & 1) != 0) return BitConverter.ToInt32(b, 4); return 0; }
        public static bool Voulu { get { return Max >= 3 && Reglages.Lire("gestes", false); } }

        // ---------- le reglage de Windows ----------
        static int? Lu() { using (var k = Registry.CurrentUser.OpenSubKey(Cle)) { var v = k == null ? null : k.GetValue(Valeur); return v is int ? (int?)v : null; } }
        // L'Explorateur lit ce reglage a l'ouverture de session : d'ici la, il repond encore aux trois doigts et GlowUp se tait.
        static readonly string session = Session();
        static string Session() { IntPtr b; uint n; if (!W32.WTSQuerySessionInformation(IntPtr.Zero, -1, 24, out b, out n)) return "?"; try { return n >= 208 ? Marshal.ReadInt64(b, 200).ToString(CultureInfo.InvariantCulture) : "?"; } finally { W32.WTSFreeMemory(b); } }
        public static bool Actifs { get { return Lu() == 0 && Reglages.Texte("gestessession", "") != session; } }
        static void Prendre()
        {
            var v = Lu(); if (v == 0) return; Reglages.Ecrire("gestesavant", v == null ? "-" : v.Value.ToString(CultureInfo.InvariantCulture)); Reglages.Ecrire("gestessession", session); using (var k = Registry.CurrentUser.CreateSubKey(Cle)) k.SetValue(Valeur, 0, RegistryValueKind.DWord);
        }
        // Toucher a trois doigts ouvre la recherche de Windows : coupe avec les gestes, remis avec eux.
        const string Tape = "ThreeFingerTapEnabled";
        static void Taire() { if (Reglages.Texte("gestestape", "") != "") return; using (var k = Registry.CurrentUser.CreateSubKey(Cle)) { Reglages.Ecrire("gestestape", Convert.ToString(k.GetValue(Tape, "-"), CultureInfo.InvariantCulture)); k.SetValue(Tape, 0, RegistryValueKind.DWord); } }
        static void Reparler() { string a = Reglages.Texte("gestestape", ""); if (a == "") return; int v; using (var k = Registry.CurrentUser.CreateSubKey(Cle)) if (int.TryParse(a, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) k.SetValue(Tape, v, RegistryValueKind.DWord); else k.DeleteValue(Tape, false); Reglages.Ecrire("gestestape", ""); }
        public static void Rendre()
        {
            Reparler();             string a = Reglages.Texte("gestesavant", ""); if (a == "") return; int v; using (var k = Registry.CurrentUser.CreateSubKey(Cle)) if (a == "-") k.DeleteValue(Valeur, false); else if (int.TryParse(a, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) k.SetValue(Valeur, v, RegistryValueKind.DWord); Reglages.Ecrire("gestesavant", ""); Reglages.Ecrire("gestessession", "");
        }
        public static void Basculer() { bool oui = !Reglages.Lire("gestes", false); Reglages.Ecrire("gestes", oui); if (oui) { Prendre(); Taire(); } else Rendre(); Regler(ui ?? Dispatcher.CurrentDispatcher); }

        public static IEnumerable<Article> Menu()
        {
            bool oui = Reglages.Lire("gestes", false); yield return Article.Choix(Tr._("Gestes à trois et quatre doigts"), oui, Basculer); if (oui && !Actifs) yield return Article.Info(Tr._("Actifs à ta prochaine ouverture de session")); yield return Article.Sep;
            foreach (var t in new[] { Tr._("3 doigts vers le haut : toutes les fenêtres"), Tr._("3 doigts vers le bas : fenêtres de l’app"), Tr._("3 doigts sur le côté : bureau ou app d’à côté"), Tr._("4 doigts pincés : Launchpad"), Tr._("4 doigts écartés : bureau") }) yield return Article.Info(t);
            yield return Article.Sep; yield return Article.De(Tr._("Réglages du pavé tactile…"), delegate { Preferences.Ouvrir("pave"); });
        }

        // ---------- demarrer, arreter ----------
        public static void Regler(Dispatcher d)
        {
            ui = d; if (Max >= 3 && Reglages.Lire("gestes", false) && Reglages.Texte("gestesavant", "") != "" && Lu() != 0) { Reglages.Ecrire("gestes", false); Reglages.Ecrire("gestesavant", ""); Reglages.Ecrire("gestessession", ""); } // remis a la main dans les Reglages de Windows : on n'insiste pas
            if (Voulu && Lu() != 0) Prendre(); if (Voulu) Taire(); if (Voulu) Demarrer(delegate { return Actifs; }); else Arreter();
        }
        static void Demarrer(Func<bool> peut)
        {
            lock (verrou) { if (fil != null) return; fil = new Thread(delegate() { try { Ecouter(peut); } catch (Exception e) { Journal.Noter("gestes", e); } }) { IsBackground = true, Name = "gestes" }; fil.SetApartmentState(ApartmentState.STA); fil.Start(); }
        }
        public static void Arreter() { lock (verrou) { if (fil == null) return; fil = null; var b = boucle; if (b != null) b.BeginInvokeShutdown(DispatcherPriority.Send); } }

        static void Ecouter(Func<bool> peut)
        {
            boucle = Dispatcher.CurrentDispatcher; var m = Lier(peut);
            using (var s = new HwndSource(new HwndSourceParameters("GlowUp - gestes") { WindowStyle = 0, ParentWindow = new IntPtr(-3), Width = 0, Height = 0 }))
            {
                var pave = new Pave(m); s.AddHook(pave.Recevoir); if (!W32.RegisterRawInputDevices(new[] { new W32.ECOUTE { page = 0x0D, usage = 5, f = 0x100, h = s.Handle } }, 1, (uint)Marshal.SizeOf(typeof(W32.ECOUTE)))) { Journal.Noter("gestes", "ecoute refusee, " + Marshal.GetLastWin32Error()); return; }
                Dispatcher.Run(); W32.RegisterRawInputDevices(new[] { new W32.ECOUTE { page = 0x0D, usage = 5, f = 1 } }, 1, (uint)Marshal.SizeOf(typeof(W32.ECOUTE)));
            }
        }

        static void Faire(string c)
        {
            if (c == "pince") { if (!Launchpad.Ouvert) Launchpad.Basculer(); return; } if (c == "ecarte") { if (Launchpad.Ouvert) Launchpad.Basculer(); else if (Expose.Ouvert) Expose.Basculer(); else W32.ToucheWin(0x44); return; }
            if (Expose.Ouvert || Launchpad.Ouvert) return; bool apres = c == "gauche"; if (Bureaux() > 1) { Clavier.Envoyer("#^", (byte)(apres ? 0x27 : 0x25)); return; }
            var l = LeDock.Fenetres().Where(h => !W32.IsIconic(h)).ToList(); if (l.Count < 2) return; W32.keybd_event(0xE8, 0, 0, UIntPtr.Zero); W32.keybd_event(0xE8, 0, 2, UIntPtr.Zero); W32.SetForegroundWindow(apres ? l[l.Count - 1] : l[1]); // un seul bureau : on passe d'une fenetre a l'autre
        }
        static int Bureaux() { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\VirtualDesktops")) { var b = k == null ? null : k.GetValue("VirtualDesktopIDs") as byte[]; return b == null ? 1 : Math.Max(1, b.Length / 16); } }

        // GlowUp.exe --toucher : trois doigts inventes se posent, puis la recherche de Windows s'ouvre comme s'il les avait vus. Elle ne doit pas paraitre.
        public static void Taper()
        {
            new Thread(delegate()
            {
                var m = Lier(() => true); var l = Enumerable.Range(0, 3).Select(i => new Contact { Id = i, X = 30 + 18 * i, Y = 30 }).ToList(); for (int t = 0; t < 90; t += 10) { m.Trame(l, t); Thread.Sleep(10); } m.Trame(new List<Contact>(), 90); Thread.Sleep(15); W32.ToucheWin(0x53);
            }) { IsBackground = true }.Start();
        }

        // GlowUp.exe --doigts : une main inventee joue le geste (trois doigts vers le haut, une pause, puis vers le bas), pour voir et pour les essais.
        public static void Jouer()
        {
            var t = new Thread(delegate()
            {
                var m = Lier(() => true); var h = Stopwatch.StartNew(); Action<double, double, int, bool> geste = delegate(double de, double a, int ms, bool tenir) { double t0 = h.Elapsed.TotalMilliseconds, k = 0; while (k < 1) { k = Math.Min(1, (h.Elapsed.TotalMilliseconds - t0) / ms); double y = de + (a - de) * k * k * (3 - 2 * k); m.Trame(Enumerable.Range(0, 3).Select(i => new Contact { Id = i, X = 30 + 18 * i, Y = y }).ToList(), h.Elapsed.TotalMilliseconds); Thread.Sleep(8); } if (!tenir) m.Trame(new List<Contact>(), h.Elapsed.TotalMilliseconds); };
                geste(45, 27, 500, true); Thread.Sleep(350); geste(27, 8, 350, false); Thread.Sleep(1200); geste(10, 44, 600, false);
            }) { IsBackground = true }; t.Start();
        }
        static Main Lier(Func<bool> peut) { return new Main { Pose = () => ui.BeginInvoke(DispatcherPriority.Send, new Action(Garde.Armer)), Leve = o => ui.BeginInvoke(DispatcherPriority.Send, new Action(delegate { Garde.Lever(o); })), Peut = peut, Debut = h => ui.BeginInvoke(new Action(delegate { Expose.Suivre(h); })), Suite = Expose.Avancer, Fin = ok => ui.BeginInvoke(new Action(delegate { Expose.Lacher(ok); })), Coup = c => ui.BeginInvoke(new Action(delegate { Faire(c); })) }; }

        // GlowUp.exe --doigts-voir fichier secondes : ce que dit le pave, sans rien declencher.
        public static void Voir(string f, int secondes)
        {
            var o = new List<string> { "doigts au plus : " + Max + ", session " + session + ", reglage de Windows : " + (Lu() == null ? "absent" : Lu().ToString()) }; int n = 0, max = 0; using (var s = new HwndSource(new HwndSourceParameters("GlowUp - gestes") { WindowStyle = 0, ParentWindow = new IntPtr(-3) }))
            {
                var pave = new Pave(null) { Vu = delegate(List<Contact> l) { n++; max = Math.Max(max, l.Count); if (o.Count < 400) o.Add(string.Join("  ", l.Select(c => c.Id + ":" + c.X.ToString("0.0", CultureInfo.InvariantCulture) + "," + c.Y.ToString("0.0", CultureInfo.InvariantCulture)))); } }; s.AddHook(pave.Recevoir); W32.RegisterRawInputDevices(new[] { new W32.ECOUTE { page = 0x0D, usage = 5, f = 0x100, h = s.Handle } }, 1, (uint)Marshal.SizeOf(typeof(W32.ECOUTE)));
                var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(secondes) }; t.Tick += delegate { Dispatcher.CurrentDispatcher.BeginInvokeShutdown(DispatcherPriority.Send); }; t.Start(); Dispatcher.Run(); o.Insert(1, n + " trames, " + max + " doigts a la fois ; " + pave.Fiche); File.WriteAllLines(f, o);
            }
        }
    }

    // Trois doigts poses, et Windows ouvre sa recherche. Le reglage qui coupe ce toucher n'est relu qu'a l'ouverture de session : GlowUp la voile et la referme avant qu'elle se voie.
    // Rien ne tourne entre deux touchers ; la recherche ouverte autrement (touche Windows, barre des taches) n'est jamais genee.
    static class Garde
    {
        static readonly W32.WinEventProc rappel = Evenement; static IntPtr crochet, w, avant, barre; static DispatcherTimer fin; static int tours, patience;
        [DllImport("user32.dll")] static extern bool GetLayeredWindowAttributes(IntPtr h, out uint cle, out byte op, out uint f);
        static bool Est(IntPtr h) { if (W32.Classe(h) != "Windows.UI.Core.CoreWindow") return false; uint p; W32.GetWindowThreadProcessId(h, out p); return (W32.CheminProcessus(p) ?? "").EndsWith("\\SearchHost.exe", StringComparison.OrdinalIgnoreCase); }
        static IntPtr Trouver() { IntPtr h = IntPtr.Zero; for (int i = 0; i < 200 && (h = W32.FindWindowEx(IntPtr.Zero, h, "Windows.UI.Core.CoreWindow", null)) != IntPtr.Zero; i++) if (Est(h)) return h; return IntPtr.Zero; }
        public static bool EstVoilee(IntPtr h) { uint k, f; byte op; return (W32.GetWindowLong(h, -20) & 0x80020) == 0x80020 && GetLayeredWindowAttributes(h, out k, out op, out f) && op == 0; }
        public static void Voiler(IntPtr h, bool o)
        {
            if (!W32.IsWindow(h)) return; int ex = W32.GetWindowLong(h, -20); if (o) { W32.SetWindowLong(h, -20, ex | 0x80020); W32.SetLayeredWindowAttributes(h, 0, 0, 2); return; }
            uint k, f; byte op; if ((ex & 0x80000) == 0 || !GetLayeredWindowAttributes(h, out k, out op, out f) || op != 0) return; W32.SetLayeredWindowAttributes(h, 0, 255, 2); W32.SetWindowLong(h, -20, ex & ~0x80020);
        }
        // La barre des taches de Windows monte avec la recherche : voilee aussi, mais seulement si elle etait deja rangee.
        public static bool Rangee(IntPtr h) { W32.RECT r; return W32.GetWindowRect(h, out r) && r.T >= System.Windows.Forms.Screen.PrimaryScreen.Bounds.Bottom - 4; }
        static void Attendre(int ms) { fin.Stop(); fin.Interval = TimeSpan.FromMilliseconds(ms); fin.Start(); }
        public static void Armer()
        {
            try
            {
                if (crochet == IntPtr.Zero) { if (!W32.IsWindow(w)) w = Trouver(); if (w != IntPtr.Zero && !W32.Voilee(w)) return; avant = W32.GetForegroundWindow(); crochet = W32.SetWinEventHook(0x8018, 0x8018, IntPtr.Zero, rappel, 0, 0, 0); if (crochet == IntPtr.Zero) return; Voiler(w, true); barre = Taches.Couverte ? IntPtr.Zero : W32.FindWindow("Shell_TrayWnd", null); if (barre != IntPtr.Zero && Rangee(barre)) Voiler(barre, true); else barre = IntPtr.Zero; if (fin == null) { fin = new DispatcherTimer(DispatcherPriority.Send); fin.Tick += delegate { Finir(); }; } } // deja ouverte : on s'en sert, on n'y touche pas
                tours = patience = 0; Attendre(3000);
            }
            catch (Exception e) { Journal.Noter("garde", e); }
        }
        public static void Lever(bool toucher) { if (crochet != IntPtr.Zero) Attendre(toucher ? 900 : 1); }
        static void Evenement(IntPtr k, uint e, IntPtr h, int o, int c, uint t, uint ms) { if (o != 0 || c != 0 || crochet == IntPtr.Zero) return; try { if (h != w) { if (!Est(h)) return; w = h; Voiler(w, true); } Refermer(); Attendre(30); } catch (Exception x) { Journal.Noter("garde", x); } }
        // Elle se referme toute seule quand la fenetre d'avant reprend la main ; sinon, Echap.
        static void Refermer() { if (W32.GetForegroundWindow() != w) return; W32.keybd_event(0xE8, 0, 0, UIntPtr.Zero); W32.keybd_event(0xE8, 0, 2, UIntPtr.Zero); if (tours < 8 && W32.IsWindow(avant) && avant != w) W32.SetForegroundWindow(avant); else { W32.keybd_event(0x1B, 0, 0, UIntPtr.Zero); W32.keybd_event(0x1B, 0, 2, UIntPtr.Zero); } }
        static void Finir()
        {
            fin.Stop(); if (W32.IsWindow(w) && !W32.Voilee(w) && ++tours < 60) { Refermer(); Attendre(30); return; } if (barre != IntPtr.Zero && !Rangee(barre) && ++patience < 70) { Attendre(40); return; }
            W32.UnhookWinEvent(crochet); crochet = IntPtr.Zero; Voiler(w, false); Voiler(barre, false); barre = IntPtr.Zero;
        }
        public static void Rendre() { Voiler(Trouver(), false); Voiler(W32.FindWindow("Shell_TrayWnd", null), false); } // si GlowUp a ete coupe net : « --taches »
    }

    // Lit les rapports bruts du pave. Certains envoient tous les doigts d'un coup, d'autres un doigt par rapport : on rassemble.
    class Pave
    {
        class Modele { public IntPtr Pre; public ushort[] Liens; public double Mx, My; }
        readonly Dictionary<IntPtr, Modele> modeles = new Dictionary<IntPtr, Modele>(); readonly Main main; readonly IntPtr tampon = Marshal.AllocHGlobal(4096); readonly Stopwatch heure = Stopwatch.StartNew(); readonly List<Contact> doigts = new List<Contact>(); readonly ushort[] boutons = new ushort[16]; int attendus, venus; public Action<List<Contact>> Vu; public string Fiche = "aucun rapport";
        public Pave(Main m) { main = m; }

        Modele Connaitre(IntPtr h)
        {
            Modele m; if (modeles.TryGetValue(h, out m)) return m; uint t = 0; W32.GetRawInputDeviceInfo(h, 0x20000005, IntPtr.Zero, ref t); if (t == 0) return modeles[h] = null; var pre = Marshal.AllocHGlobal((int)t); W32.GetRawInputDeviceInfo(h, 0x20000005, pre, ref t);
            var cx = new byte[72 * 16]; ushort nx = 16; if (W32.HidP_GetSpecificValueCaps(0, 1, 0, 0x30, cx, ref nx, pre) != 0x110000 || nx == 0) return modeles[h] = null; var cy = new byte[72 * 16]; ushort ny = 16; W32.HidP_GetSpecificValueCaps(0, 1, 0, 0x31, cy, ref ny, pre);
            m = new Modele { Pre = pre, Liens = Enumerable.Range(0, nx).Select(i => BitConverter.ToUInt16(cx, 72 * i + 6)).Distinct().ToArray(), Mx = Pas(cx, 105), My = Pas(cy, 60) }; Fiche = m.Liens.Length + " doigt(s) par rapport, " + (m.Mx * BitConverter.ToInt32(cx, 44)).ToString("0") + " x " + (m.My * BitConverter.ToInt32(cy, 44)).ToString("0") + " mm"; return modeles[h] = m;
        }
        // Millimetres par unite, d'apres la taille annoncee par le pave (pouces ou centimetres) ; sinon une taille courante.
        static double Pas(byte[] c, double defaut)
        {
            int e = BitConverter.ToInt32(c, 32), lim = BitConverter.ToInt32(c, 44); uint u = BitConverter.ToUInt32(c, 36); if (e > 7) e = (e & 15) - 16; double mm = BitConverter.ToInt32(c, 52) * Math.Pow(10, e) * ((u & 15) == 3 ? 25.4 : 10); return (mm < 20 || mm > 300 ? defaut : mm) / Math.Max(1, lim);
        }

        public IntPtr Recevoir(IntPtr f, int msg, IntPtr w, IntPtr l, ref bool fait)
        {
            if (msg != 0xFF) return IntPtr.Zero; uint t = 4096, e = (uint)(8 + 2 * IntPtr.Size); uint n = W32.GetRawInputData(l, 0x10000003, tampon, ref t, e); if (n == 0 || n == uint.MaxValue || Marshal.ReadInt32(tampon) != 2) return IntPtr.Zero;
            var m = Connaitre(Marshal.ReadIntPtr(tampon, 8)); if (m == null) return IntPtr.Zero; int taille = Marshal.ReadInt32(tampon, (int)e), nb = Marshal.ReadInt32(tampon, (int)e + 4); for (int i = 0; i < nb && taille > 0; i++) Rapport(m, IntPtr.Add(tampon, (int)e + 8 + i * taille), (uint)taille); return IntPtr.Zero;
        }
        void Rapport(Modele m, IntPtr r, uint taille)
        {
            uint n; if (W32.HidP_GetUsageValue(0, 0x0D, 0, 0x54, out n, m.Pre, r, taille) != 0x110000) return; if (n > 0) { attendus = (int)n; venus = 0; doigts.Clear(); } if (attendus == 0) return;
            if (attendus < 3 && Vu == null) { attendus = 0; if (main.Occupe) { if (n <= 1) main.Repos(); else { doigts.Clear(); doigts.Add(new Contact { Id = -1 }); main.Trame(doigts, heure.Elapsed.TotalMilliseconds); } } return; } // un ou deux doigts : Windows s'en occupe, on se rendort
            foreach (var k in m.Liens)
            {
                if (venus >= attendus) break; venus++; uint nb = 16, id, x, y; if (W32.HidP_GetUsages(0, 0x0D, k, boutons, ref nb, m.Pre, r, taille) != 0x110000) continue; bool pose = false, sur = false; for (int i = 0; i < nb; i++) { if (boutons[i] == 0x42) pose = true; else if (boutons[i] == 0x47) sur = true; } if (!pose || !sur) continue; // 0x47 : un doigt, pas la paume
                if (W32.HidP_GetUsageValue(0, 0x0D, k, 0x51, out id, m.Pre, r, taille) != 0x110000 || W32.HidP_GetUsageValue(0, 1, k, 0x30, out x, m.Pre, r, taille) != 0x110000 || W32.HidP_GetUsageValue(0, 1, k, 0x31, out y, m.Pre, r, taille) != 0x110000) continue; doigts.Add(new Contact { Id = (int)id, X = x * m.Mx, Y = y * m.My });
            }
            if (venus < attendus) return; attendus = 0; if (Vu != null) Vu(doigts); else main.Trame(doigts, heure.Elapsed.TotalMilliseconds);
        }
    }
}
