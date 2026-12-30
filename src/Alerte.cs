// GlowUp, ses propres fenetres de question, son eclairage nocturne et le choix d'un reseau : rien ne renvoie vers les fenetres de Windows. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace GlowUp
{
    // Une alerte comme sur le Mac : une phrase, une explication, un ou deux boutons. Entree valide, Echap annule.
    class Alerte : Vitre
    {
        static Alerte ouverte; bool ferme; readonly Action si, non; DispatcherTimer compte; readonly Grid tout;
        public static void Dire(string titre, string texte) { Sur(delegate { new Alerte(titre, texte, "info", Tr._("OK"), null, false, null, null, 0).Venir(); }); }
        public static void Demander(string titre, string texte, string signe, string oui, bool rouge, Action si) { Sur(delegate { new Alerte(titre, texte, signe, oui, Tr._("Annuler"), rouge, si, null, 0).Venir(); }); }
        // Un rappel : il se pose devant sans prendre le clavier, et attend qu'on le voie.
        public static void Rappeler(string titre, string texte, string plustard, Action encore) { Sur(delegate { var a = new Alerte(titre, texte, "cloche", Tr._("OK"), plustard, false, null, encore, 0) { ShowActivated = false, Topmost = true }; if (ouverte != null) ouverte.Finir(false); ouverte = a; a.Show(); }); }
        // Sans reponse au bout du temps donne, c'est « non » : un ecran illisible revient tout seul.
        public static void Garder(string titre, string texte, string oui, string non, int secondes, Action si, Action sinon) { Sur(delegate { new Alerte(titre, texte, "portable", oui, non, false, si, sinon, secondes).Venir(); }); }
        static void Sur(Action a) { var d = Application.Current == null ? Dispatcher.CurrentDispatcher : Application.Current.Dispatcher; if (d.CheckAccess()) a(); else d.BeginInvoke(a); }
        public static bool Ouverte { get { return ouverte != null; } }
        void Venir() { if (ouverte != null) ouverte.Finir(false); ouverte = this; Ui.Devant(this); }

        Alerte(string titre, string texte, string signe, string oui, string annuler, bool rouge, Action a, Action b, int secondes)
        {
            si = a; non = b; const int M = Verre.Marge; const double l = 288; Ui.Preparer(this, true); Title = "GlowUp - question"; FontFamily = Police.Texte; var p = new StackPanel { Margin = new Thickness(18, 18, 18, 16), Width = l - 36 };
            p.Children.Add(new Border { Width = 46, Height = 46, CornerRadius = new CornerRadius(12), Background = new LinearGradientBrush(Dessin.C(rouge ? "#FF6A5F" : "#5AA9FF"), Dessin.C(rouge ? "#E0281C" : "#0A6CF0"), 90), Child = new Sym(signe ?? "info", 27, Brushes.White), HorizontalAlignment = HorizontalAlignment.Left });
            p.Children.Add(new TextBlock { Text = titre, FontSize = 14, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 13, 0, 0) }); var t = new TextBlock { FontSize = 12.5, LineHeight = 17, Opacity = .82, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) }; if (!string.IsNullOrEmpty(texte)) { t.Text = texte; p.Children.Add(t); }
            var g = new Grid { Margin = new Thickness(0, 17, 0, 0), Height = 32 }; Border bNon = null; if (annuler != null) { g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(9) }); bNon = Bouton(annuler, null, delegate { Finir(false); }); g.Children.Add(bNon); } g.ColumnDefinitions.Add(new ColumnDefinition()); var bOui = Bouton(oui, rouge ? Dessin.B("#E5352B") : Ton.Accent, delegate { Finir(true); }); Grid.SetColumn(bOui, annuler != null ? 2 : 0); g.Children.Add(bOui); p.Children.Add(g);
            if (secondes > 0) { int reste = secondes; Action dire = delegate { t.Text = texte + " " + string.Format(Tr._("Retour automatique dans {0} s."), reste); }; dire(); compte = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; compte.Tick += delegate { if (--reste <= 0) Finir(false); else dire(); }; compte.Start(); }
            System.Windows.Documents.TextElement.SetFontFamily(p, FontFamily); TextOptions.SetTextFormattingMode(p, TextOptions.GetTextFormattingMode(this)); p.Measure(new Size(l, 900)); double h = Math.Ceiling(p.DesiredSize.Height) + (secondes > 0 ? 4 : 0), x = Math.Round((SystemParameters.PrimaryScreenWidth - l) / 2), y = Math.Round((SystemParameters.PrimaryScreenHeight - h) * .34); Left = x - M; Top = y - M; Width = l + 2 * M; Height = h + 2 * M;
            tout = new Grid { Margin = new Thickness(M), RenderTransformOrigin = new Point(.5, .5) }; TextOptions.SetTextFormattingMode(tout, TextFormattingMode.Display); tout.Children.Add(Verre.Plaque(Verre.Cuire(MenuVerre.Essai ? Verre.Papier((int)x, (int)y, (int)l, (int)h, 16) : Verre.Ecran((int)x, (int)y, (int)l, (int)h, 16), x, y, l, h, 26, .6, .42))); tout.Children.Add(p); Content = tout; if (MenuVerre.Essai) return;
            var z = new ScaleTransform(1, 1); tout.RenderTransform = z; var an = Ui.Anim(.9, 1, 220); z.BeginAnimation(ScaleTransform.ScaleXProperty, an); z.BeginAnimation(ScaleTransform.ScaleYProperty, an); tout.BeginAnimation(OpacityProperty, Ui.Anim(0, 1, 130));
            PreviewKeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Escape) Finir(annuler == null); else if (e.Key == Key.Enter) Finir(true); else return; e.Handled = true; }; Closing += delegate { ferme = true; if (compte != null) compte.Stop(); if (ouverte == this) ouverte = null; };
        }
        static Border Bouton(string t, Brush fond, Action a)
        {
            var b = new Border { Height = 32, CornerRadius = new CornerRadius(16), Background = fond ?? Dessin.B("#2EFFFFFF"), Child = new TextBlock { Text = t, FontSize = 13, FontWeight = FontWeights.Medium, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(8, 0, 8, 0) } };
            b.MouseEnter += delegate { b.Opacity = .88; }; b.MouseLeave += delegate { b.Opacity = 1; }; b.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; a(); }; return b;
        }
        void Finir(bool oui) { if (ferme) return; ferme = true; if (ouverte == this) ouverte = null; Close(); var f = oui ? si : non; if (f != null) try { f(); } catch (Exception e) { Journal.Noter("question", e); } }
        public static FrameworkElement Apercu() { MenuVerre.Essai = true; var b = new Alerte(Tr._("Éteindre l’ordinateur maintenant ?"), Tr._("Pense à enregistrer ton travail."), "marche", Tr._("Éteindre"), Tr._("Annuler"), true, null, null, 0); var t = b.tout; b.Content = null; t.Margin = new Thickness(b.Left + Verre.Marge, b.Top + Verre.Marge, 0, 0); t.HorizontalAlignment = HorizontalAlignment.Left; t.VerticalAlignment = VerticalAlignment.Top; return t; }
    }

    // GlowUp se ferme et revient : il se place d'apres l'ecran a son ouverture.
    static class Relance
    {
        public static void Faire() { try { Process.Start(new ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location, "--relancer " + Process.GetCurrentProcess().Id) { UseShellExecute = false }); Barre.Moi.Close(); } catch (Exception e) { Journal.Noter("relance", e); } }
        public static void Attendre(string p) { try { using (var x = Process.GetProcessById(int.Parse(p))) x.WaitForExit(9000); } catch (ArgumentException) { } catch (InvalidOperationException) { } }
    }

    // Eclairage nocturne : le bleu de l'ecran baisse, a l'heure choisie ou au coucher du soleil. Tout est calcule sur le PC.
    static class Nuit
    {
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h); [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr d); [DllImport("gdi32.dll")] static extern bool GetDeviceGammaRamp(IntPtr d, ushort[] r); [DllImport("gdi32.dll")] static extern bool SetDeviceGammaRamp(IntPtr d, ushort[] r);
        static ushort[] origine; static double fait; static DispatcherTimer guet, pas; static readonly string F = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "perso", "nuit.bin");
        public static event Action Change;
        public static bool Active { get { return Reglages.Lire("nuit", false); } }
        public static double Chaleur { get { double v; return double.TryParse(Reglages.Texte("nuitchaleur", "0.5"), NumberStyles.Any, CultureInfo.InvariantCulture, out v) ? Math.Max(0, Math.Min(1, v)) : .5; } }
        public static string Horaire { get { return Reglages.Texte("nuithoraire", ""); } } // "" : a la main ; « soleil » ; « 22-7 »

        public static void Lancer()
        {
            guet = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) }; guet.Tick += delegate { try { Suivre(); if (fait > 0 && pas == null) Poser(fait); } catch (Exception e) { Journal.Noter("nuit", e.Message); } }; guet.Start();
            if (!Active && File.Exists(F)) Rendre(); Suivre(); if (Active && fait == 0) Aller(Chaleur, 900);
        }
        // Quand l'horaire change d'avis, il l'emporte ; entre deux, ce que l'utilisateur a choisi a la main reste.
        static void Suivre() { string h = Horaire; if (h == "") return; bool v = Prevu(DateTime.Now); string d = v ? "1" : "0"; if (Reglages.Texte("nuitprevu", "") == d) return; Reglages.Ecrire("nuitprevu", d); if (v != Active) Regler(v); }
        public static void Programmer(string h) { Reglages.Ecrire("nuithoraire", h); Reglages.Ecrire("nuitprevu", ""); if (h != "") Suivre(); }
        public static void Regler(bool oui) { Reglages.Ecrire("nuit", oui); Aller(oui ? Chaleur : 0, 700); var f = Change; if (f != null) f(); }
        public static void Chauffer(double v, bool garder) { if (garder) Reglages.Ecrire("nuitchaleur", v.ToString("0.00", CultureInfo.InvariantCulture)); if (Active) { if (pas != null) { pas.Stop(); pas = null; } Poser(Math.Max(.02, v)); } }

        // Le lever et le coucher a la ville de la meteo ; sans ville, de 19 h a 7 h.
        public static void Soleil(DateTime jour, out double lever, out double coucher)
        {
            lever = 7; coucher = 19; var v = Reglages.Texte("ville", "").Split(';'); double la, lo; if (v.Length < 3 || !double.TryParse(v[1], NumberStyles.Any, CultureInfo.InvariantCulture, out la) || !double.TryParse(v[2], NumberStyles.Any, CultureInfo.InvariantCulture, out lo)) return;
            double r = Math.PI / 180, b = 2 * Math.PI * (jour.DayOfYear - 81) / 364.0, d = 23.45 * r * Math.Sin(b), eq = 9.87 * Math.Sin(2 * b) - 7.53 * Math.Cos(b) - 1.5 * Math.Sin(b), c = (Math.Sin(-.833 * r) - Math.Sin(la * r) * Math.Sin(d)) / (Math.Cos(la * r) * Math.Cos(d)); if (c <= -1 || c >= 1) return;
            double midi = 12 - lo / 15 - eq / 60 + TimeZoneInfo.Local.GetUtcOffset(jour).TotalHours, a = Math.Acos(c) / r / 15; lever = Heure(midi - a); coucher = Heure(midi + a);
        }
        static double Heure(double h) { return (h % 24 + 24) % 24; }
        public static bool Prevu(DateTime m) { double de, a; if (Horaire == "soleil") Soleil(m.Date, out a, out de); else { var t = Horaire.Split('-'); if (t.Length != 2 || !double.TryParse(t[0], out de) || !double.TryParse(t[1], out a)) return false; } double h = m.TimeOfDay.TotalHours; return de < a ? h >= de && h < a : h >= de || h < a; }
        public static string Dire(double h) { int m = (int)Math.Round(h * 60); return Tr.Francais ? m / 60 % 24 + " h " + (m % 60).ToString("00") : DateTime.Today.AddMinutes(m).ToString("t", Tr.C); }

        static void Aller(double v, int ms)
        {
            if (pas != null) pas.Stop(); double de = fait; int n = Math.Max(1, ms / 40), i = 0; pas = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) }; pas.Tick += delegate { i++; if (i >= n) { pas.Stop(); pas = null; } if (!Poser(de + (v - de) * i / n) && pas != null) { pas.Stop(); pas = null; } }; pas.Start();
        }
        // Rouge, vert et bleu d'une lumiere plus chaude. Windows refuse une image trop loin de l'originale : la limite est a 3 400 kelvins.
        static double[] Couleur(double v) { double k = (6500 - v * 3100) / 100; return new[] { 1, Math.Min(1, (99.47 * Math.Log(k) - 161.12) / 254.1), Math.Min(1, (138.52 * Math.Log(k - 10) - 305.04) / 250.5) }; }
        static bool Poser(double v)
        {
            if (origine == null) origine = Lire_(); if (origine == null) return false; if (v <= .001) { Rendre(); return true; } var c = Couleur(v); var r = new ushort[768]; for (int i = 0; i < 768; i++) r[i] = (ushort)Math.Round(origine[i] * c[i / 256]);
            var d = GetDC(IntPtr.Zero); bool ok = SetDeviceGammaRamp(d, r); ReleaseDC(IntPtr.Zero, d); if (ok) fait = v; else Journal.Noter("nuit", "l'ecran refuse"); return ok;
        }
        // Les couleurs d'origine de l'ecran, gardees a part : meme apres un arret brutal, GlowUp sait les remettre.
        static ushort[] Lire_()
        {
            var r = new ushort[768]; try { if (File.Exists(F)) { var b = File.ReadAllBytes(F); if (b.Length == 1536) { Buffer.BlockCopy(b, 0, r, 0, 1536); return r; } } } catch (IOException) { }
            var d = GetDC(IntPtr.Zero); bool ok = GetDeviceGammaRamp(d, r); ReleaseDC(IntPtr.Zero, d); if (!ok || r[255] < 30000 || r[511] < 30000 || r[767] < 30000) return null; try { Directory.CreateDirectory(Path.GetDirectoryName(F)); var o = new byte[1536]; Buffer.BlockCopy(r, 0, o, 0, 1536); File.WriteAllBytes(F, o); } catch (IOException) { } return r;
        }
        public static void Rendre() { try { if (!File.Exists(F)) return; var r = Lire_(); if (r == null) return; var d = GetDC(IntPtr.Zero); bool ok = SetDeviceGammaRamp(d, r); ReleaseDC(IntPtr.Zero, d); if (ok) { File.Delete(F); origine = null; } fait = 0; } catch (Exception e) { Journal.Noter("nuit", e.Message); } }
    }

    // Choisir un reseau Wi-Fi depuis la barre, le centre de controle ou les Reglages : le meme chemin partout.
    static class Antenne
    {
        public static List<SansFil.Reseau> Vus = new List<SansFil.Reseau>(); public static string EnCours, Souci; static bool lit; static DateTime cherche;
        static event Action change; public static void Suivre(Action a) { change -= a; change += a; } public static void Lacher(Action a) { change -= a; }
        static void Dire() { var f = change; if (f != null) f(); }
        // Relit la liste sans retenir la fenetre ; « chercher » demande aussi a la carte d'ecouter autour d'elle.
        public static async void Relire(bool chercher)
        {
            if (lit) return; lit = true; try { if (chercher && (DateTime.Now - cherche).TotalSeconds > 8) { cherche = DateTime.Now; await Task.Run(delegate { SansFil.Chercher(); }); } var l = await Task.Run(delegate { return SansFil.Liste(); }); bool autre = Marque(l) != Marque(Vus); Vus = l; if (autre) Dire(); } catch (Exception e) { Journal.Noter("wifi", e.Message); } finally { lit = false; }
        }
        static string Marque(List<SansFil.Reseau> l) { return string.Join("|", l.Select(r => r.Nom + r.Ici + r.Connu + Barres(r.Signal))); }
        public static int Barres(int s) { return s >= 65 ? 3 : s >= 35 ? 2 : 1; }

        public static void Choisir(SansFil.Reseau r, string faux = null)
        {
            if (r.Ici || EnCours != null) return; if (SansFil.Entreprise(r)) { Alerte.Dire(r.Nom, Tr._("Ce réseau demande un identifiant et un certificat de l’entreprise ou de l’école. Il faut l’ajouter avec eux.")); return; }
            if (SansFil.SansMot(r)) { if (!r.Connu && !r.Protege) Alerte.Demander(string.Format(Tr._("Rejoindre « {0} » ?"), r.Nom), Tr._("Ce réseau n’a pas de mot de passe : ce que tu y fais peut être vu par d’autres."), "wifi", Tr._("Rejoindre"), false, delegate { Aller(r, null); }); else Aller(r, null); return; }
            Saisie.Ouvrir(string.Format(Tr._("Mot de passe de « {0} »"), r.Nom), new[] { new Saisie.Champ { Secret = true, Valeur = "" } }, delegate(string[] v) { if (v[0].Length < (r.Accord == 1 ? 5 : 8)) return Tr._("Trop court."); Aller(r, v[0]); return null; }, faux);
        }
        static async void Aller(SansFil.Reseau r, string mot)
        {
            EnCours = r.Nom; Souci = null; Dire(); string s; try { s = await SansFil.Rejoindre(r, mot); } catch (Exception e) { Journal.Noter("wifi", e.Message); s = Tr._("Ce réseau ne répond pas."); } EnCours = null; lit = false; Relire(false); Dire(); if (s == null) return;
            if (mot != null) Choisir(r, s); else Alerte.Dire(r.Nom, s);
        }
        public static async void Allumer(bool oui) { try { await Ondes.Regler("WiFi", oui); await Task.Delay(oui ? 1800 : 300); Relire(oui); Dire(); } catch (Exception e) { Journal.Noter("ondes", e); } }

        // Le menu de l'icone Wi-Fi, comme dans la barre du Mac.
        public static IEnumerable<Article> Menu()
        {
            var l = SansFil.Liste(); Vus = l; Relire(true); bool allume = l.Count > 0 || SansFil.Allume; yield return Article.Choix("Wi-Fi", allume, delegate { Allumer(!allume); }); yield return Article.Sep;
            if (!allume) yield return Article.Info(Tr._("Le Wi-Fi est éteint.")); else
            {
                var c = l.Where(r => r.Ici || r.Connu).Take(5).ToList(); if (c.Count > 0) { yield return Article.Entete(Tr._("Réseaux connus")); foreach (var r in c) yield return Ligne(r); } var a = l.Except(c).Take(12).ToList(); if (a.Count > 0) yield return Article.Sous(Tr._("Autres réseaux"), delegate { return a.Select(Ligne); }); if (l.Count == 0) yield return Article.Info(Tr._("Aucun réseau en vue"));
            }
            if (EnCours != null) yield return Article.Info(Tr._("Connexion à ") + EnCours + "…"); yield return Article.Sep; yield return Article.De(Tr._("Réglages Wi-Fi…"), delegate { Preferences.Ouvrir("wifi"); });
        }
        static Article Ligne(SansFil.Reseau r) { return Article.Choix(r.Nom + (r.Protege ? "" : "\t" + Tr._("ouvert")), r.Ici, r.Ici ? (Action)delegate { Preferences.Ouvrir("wifi"); } : delegate { Choisir(r); }); }
    }
}
