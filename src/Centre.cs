// GlowUp, centre de controle : plaques de verre separees, comme sur le Mac. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace GlowUp
{
    // Curseur fin a la maniere du Mac : piste blanche, bouton ovale qui apparait au survol.
    class Glissiere : Grid
    {
        readonly Border piste = new Border { Height = 5, CornerRadius = new CornerRadius(2.5), Background = Dessin.B("#3DFFFFFF"), VerticalAlignment = VerticalAlignment.Center };
        readonly Border plein = new Border { Height = 5, CornerRadius = new CornerRadius(2.5), Background = Brushes.White, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
        readonly Border bouton = new Border { Width = 24, Height = 16, CornerRadius = new CornerRadius(8), Background = Brushes.White, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Opacity = 0 };
        double v; public Action<double> Change; readonly Goutte goutte = new Goutte(5); readonly bool visible; double dernier;
        public Glissiere(double l, bool visible = false)
        {
            Width = l; Height = 24; Background = Brushes.Transparent; Children.Add(piste); Children.Add(plein); Children.Add(bouton); Children.Add(goutte); this.visible = visible; if (visible) bouton.Opacity = 1;
            MouseEnter += delegate { bouton.BeginAnimation(OpacityProperty, Ui.Anim(bouton.Opacity, 1, 120)); }; MouseLeave += delegate { if (!IsMouseCaptured && !visible) bouton.BeginAnimation(OpacityProperty, Ui.Anim(bouton.Opacity, 0, 220)); };
            MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { BeginAnimation(CourseProperty, null); CaptureMouse(); Suivre(e); goutte.Tenir(true); bouton.BeginAnimation(OpacityProperty, Ui.Anim(bouton.Opacity, 0, 90)); e.Handled = true; }; MouseMove += delegate(object o, MouseEventArgs e) { if (IsMouseCaptured) Suivre(e); };
            MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { if (!IsMouseCaptured) return; ReleaseMouseCapture(); goutte.Tenir(false); bouton.BeginAnimation(OpacityProperty, Ui.Anim(0, IsMouseOver || visible ? 1 : 0, 200)); e.Handled = true; };
        }
        static readonly DependencyProperty CourseProperty = DependencyProperty.Register("Course", typeof(double), typeof(Glissiere), new PropertyMetadata(0.0, (d, a) => { var g = (Glissiere)d; if (g.course == null) return; g.Valeur = (double)a.NewValue; g.course(g.v); })); Action<double> course;
        // Le bouton va tout seul jusqu'a une valeur, en glissant.
        public void Glisser(double but, Action<double> suite) { course = null; BeginAnimation(CourseProperty, null); SetValue(CourseProperty, v); course = suite; var a = new DoubleAnimation(but, TimeSpan.FromMilliseconds(320)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut } }; a.Completed += delegate { if (course == null) return; course = null; Valeur = but; suite(but); }; BeginAnimation(CourseProperty, a); }
        public void Tenue() { goutte.Opacity = 1; goutte.Etirer(0); bouton.Opacity = 0; } // pour les apercus
        void Suivre(MouseEventArgs e) { double x = e.GetPosition(this).X; if (IsMouseCaptured && Math.Abs(x - dernier) > 2) goutte.Etirer((x - dernier) / 60); dernier = x; course = null; Valeur = x / Width; if (Change != null) Change(v); }
        public void Rouler(int d) { Valeur = v + (d > 0 ? .05 : -.05); if (Change != null) Change(v); }
        public double Valeur { get { return v; } set { v = Math.Max(0, Math.Min(1, value)); plein.Width = Math.Max(5, v * Width); bouton.Margin = new Thickness(v * (Width - 24), 0, 0, 0); goutte.Suivre(12 + v * (Width - 24)); } }
    }

    class Commande { public string Cle, Nom, Signe; public Action Agir; public Func<bool> Actif; public bool Reste; }

    class Centre : Window
    {
        const double U = 64, E = 12, P = U + E, Largeur = 4 * U + 3 * E; const int M = 22;
        static Centre ouvert; static DateTime clos; public static Action<bool> Etat;
        readonly Canvas toile = new Canvas(); readonly List<Plaque> plaques = new List<Plaque>(); readonly DispatcherTimer rythme = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        readonly Glissiere lum = new Glissiere(196), son = new Glissiere(168);
        Zone zone; bool ferme, edition, apercu; Interrupteur wifi, bt; readonly Sym hp = new Sym("son0", 17, Brushes.White), jouer = new Sym("lecture", 21, Brushes.White);
        readonly TextBlock titre = Mot(Tr._("Aucune lecture"), 12.5, FontWeights.SemiBold), artiste = Mot("", 11.5, FontWeights.Normal);
        readonly Border pochette = new Border { Width = 42, Height = 42, CornerRadius = new CornerRadius(9), Background = Dessin.B("#26FFFFFF") }; readonly StackPanel transport = new StackPanel { Orientation = Orientation.Horizontal, Opacity = .45 }; string morceau;

        public static readonly Commande[] Toutes = {
            new Commande { Cle = "apparence", Nom = Tr._("Apparence"), Signe = "apparence", Reste = true, Agir = delegate { Materiel.Sombre = !Materiel.Sombre; }, Actif = delegate { return Materiel.Sombre; } },
            new Commande { Cle = "calcul", Nom = Tr._("Calculatrice"), Signe = "calcul", Agir = delegate { Ouvrir("calculator:"); } },
            new Commande { Cle = "minuteur", Nom = Tr._("Minuteur"), Signe = "minuteur", Agir = delegate { Ouvrir("ms-clock:timer"); } },
            new Commande { Cle = "capture", Nom = Tr._("Capture d’écran"), Signe = "capture", Agir = Photographe.Lancer },
            new Commande { Cle = "nocturne", Nom = Tr._("Éclairage nocturne"), Signe = "nocturne", Agir = delegate { Ouvrir("ms-settings:nightlight"); } },
            new Commande { Cle = "verrou", Nom = Tr._("Verrouiller"), Signe = "cadenas", Agir = delegate { W32.LockWorkStation(); } },
            new Commande { Cle = "launchpad", Nom = Tr._("Launchpad"), Signe = "grille", Agir = Launchpad.Basculer },
            new Commande { Cle = "bureau", Nom = Tr._("Bureau"), Signe = "bureau", Agir = delegate { W32.ToucheWin(0x44); } },
            new Commande { Cle = "reglages", Nom = Tr._("Réglages"), Signe = "reglages", Agir = delegate { Ouvrir("ms-settings:"); } } };
        const string Habituelles = "apparence,launchpad,calcul,minuteur,capture,verrou";
        public static List<Commande> Choisies { get { return Ordre.Select(k => Toutes.FirstOrDefault(x => x.Cle == k)).Where(x => x != null).ToList(); } }

        public static void Basculer()
        {
            if (ouvert != null) { ouvert.Quitter(null); return; } if ((DateTime.Now - clos).TotalMilliseconds < 300) return;
            ouvert = new Centre(false); Ui.Devant(ouvert); if (Etat != null) Etat(true);
        }

        void Quitter(Action apres)
        {
            if (ferme) return; ferme = true; clos = DateTime.Now; rythme.Stop(); if (Etat != null) Etat(false);
            var f = Ui.Anim(1, 0, 140); f.Completed += delegate { Close(); if (apres != null) apres(); }; toile.BeginAnimation(OpacityProperty, f);
        }

        static TextBlock Mot(string t, double taille, FontWeight p) { return new TextBlock { Text = t, FontSize = taille, FontWeight = p, TextTrimming = TextTrimming.CharacterEllipsis }; }
        static void Ouvrir(string f) { try { Process.Start(new ProcessStartInfo(f) { UseShellExecute = true }); } catch (Exception e) { Journal.Noter("ouvrir " + f, e); } }

        public Centre(bool ap)
        {
            apercu = ap; Ui.Preparer(this, true); Title = "GlowUp - centre de contrôle"; FontFamily = Police.Texte;
            Width = Largeur + M + 12; Height = SystemParameters.PrimaryScreenHeight - 28; Left = SystemParameters.PrimaryScreenWidth - Width; Top = 28;
            zone = ap ? Verre.Papier((int)Left, (int)Top, (int)Width, (int)Height, 7) : Verre.Ecran((int)Left, (int)Top, (int)Width, (int)Height, 7);
            Content = toile; Construire(!ap);
            son.Valeur = Math.Max(0, Materiel.Volume); Haut(); son.Change = delegate(double v) { Materiel.Volume = v; Haut(); };
            lum.Change = Materiel.Luminosite;
            Closing += delegate { ferme = true; rythme.Stop(); }; Deactivated += delegate { Quitter(null); }; Closed += delegate { if (ouvert == this) ouvert = null; };
            KeyDown += delegate(object o, KeyEventArgs k) { if (k.Key == Key.Escape) { if (edition) { edition = false; Construire(false); } else Quitter(null); } };
            if (ap) return;
            Task.Run(delegate { return Materiel.LireLuminosite(); }).ContinueWith(t => Dispatcher.BeginInvoke(new Action(delegate { if (!t.IsFaulted && t.Result >= 0) lum.Valeur = t.Result; else lum.IsEnabled = false; })));
            rythme.Tick += delegate { Actualiser(); }; rythme.Start(); Actualiser();
            // Rester appuye sur une tuile passe en mode modification, comme sur l'iPhone, et la tuile suit aussitot la souris.
            var long_ = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(520) }; var la = new Point(); toile.PreviewMouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { if (edition || lum.IsMouseOver || son.IsMouseOver) return; la = e.GetPosition(toile); long_.Start(); }; toile.PreviewMouseLeftButtonUp += delegate { long_.Stop(); }; toile.PreviewMouseMove += delegate(object o, MouseEventArgs e) { if (long_.IsEnabled && (e.GetPosition(toile) - la).Length > 5) long_.Stop(); }; Closing += delegate { long_.Stop(); };
            long_.Tick += delegate { long_.Stop(); if (edition || ferme || Mouse.LeftButton != MouseButtonState.Pressed) return; edition = true; Construire(false); foreach (var k in tuiles) { var r = new Rect(k.Value.Margin.Left, k.Value.Margin.Top, k.Value.Width, k.Value.Height); if (r.Contains(la)) { Prendre(k.Key, k.Value, k.Value.Children.OfType<Border>().Last(b => b.Cursor == Cursors.SizeAll), la); break; } } };
        }

        Plaque Poser(int col, double y, int nc, double h, double r)
        {
            var p = new Plaque(M + col * P, y, nc * U + (nc - 1) * E, h, r); p.Cuire(zone, Left, Top, .16); Canvas.SetLeft(p, 0); Canvas.SetTop(p, 0); toile.Children.Add(p); plaques.Add(p); return p;
        }

        // --- disposition : chaque tuile a une cle et une taille en cases ; la liste se range d'elle-meme sur quatre colonnes, dans l'ordre choisi ---
        class Tuile { public string Cle, Nom, Signe; public int L, H; }
        static Tuile T(string cle, int l, int h, string nom, string signe) { return new Tuile { Cle = cle, L = l, H = h, Nom = nom, Signe = signe }; }
        static readonly Tuile[] Tuiles = new[] { T("wifi", 2, 1, "Wi-Fi", "wifi"), T("bluetooth", 2, 1, "Bluetooth", "bluetooth"), T("partage", 2, 1, Tr._("Partage"), "partage"), T("musique", 2, 2, Tr._("Musique"), "note"), T("fenetres", 1, 1, Tr._("Toutes les fenêtres"), "fenetres"), T("projeter", 1, 1, Tr._("Recopie de l’écran"), "projeter"),
            T("focus", 2, 1, Tr._("Concentration"), "lune"), T("ecran", 4, 1, Tr._("Écran"), "soleil"), T("son", 4, 1, Tr._("Son"), "son") }.Concat(Toutes.Select(c => T(c.Cle, 1, 1, c.Nom, c.Signe))).ToArray();
        static Tuile De(string cle) { return Tuiles.FirstOrDefault(t => t.Cle == cle); }
        static string Origine(string commandes) { var c = commandes.Split(','); return "wifi,musique,bluetooth,partage,fenetres,projeter," + string.Join(",", c.Take(2)) + ",focus,ecran,son," + string.Join(",", c.Skip(2)); }
        static List<string> Ordre { get { return Reglages.Texte("centre", Origine(Reglages.Texte("commandes", Habituelles))).Split(',').Where(k => De(k) != null).Distinct().ToList(); } }
        static void Garder(List<string> l) { Reglages.Ecrire("centre", string.Join(",", l)); }
        // Chaque tuile prend la premiere place libre ou elle tient, de gauche a droite puis de haut en bas.
        static Dictionary<string, int[]> Ranger(List<string> l, out int rangs)
        {
            var pris = new bool[40, 4]; var ou = new Dictionary<string, int[]>(); rangs = 0; foreach (var k in l)
            {
                var t = De(k); bool fait = false; for (int y = 0; y < 38 && !fait; y++) for (int x = 0; x + t.L <= 4 && !fait; x++)
                {
                    bool libre = true; for (int b = 0; b < t.H; b++) for (int a = 0; a < t.L; a++) libre &= !pris[y + b, x + a]; if (!libre) continue; for (int b = 0; b < t.H; b++) for (int a = 0; a < t.L; a++) pris[y + b, x + a] = true; ou[k] = new[] { x, y }; rangs = Math.Max(rangs, y + t.H); fait = true;
                }
            } return ou;
        }

        const double Y0 = 12; readonly Dictionary<string, Plaque> tuiles = new Dictionary<string, Plaque>(); bool? etatWifi, etatBt; string detailWifi, detailBt;
        void Construire(bool animer)
        {
            foreach (var x in new FrameworkElement[] { lum, son, hp, titre, artiste, pochette, transport, jouer }) { var g = x.Parent as Panel; if (g != null) g.Children.Remove(x); var d = x.Parent as Border; if (d != null) d.Child = null; }
            toile.Children.Clear(); plaques.Clear(); tuiles.Clear(); transport.Children.Clear(); wifi = bt = null; pris = null; var ordre = Ordre; int rangs; var ou = Ranger(ordre, out rangs); if (!apercu) Bt.Suivre();
            foreach (var k in ordre)
            {
                var t = De(k); var p = Poser(ou[k][0], Y0 + ou[k][1] * P, t.L, t.H * U + (t.H - 1) * E, t.L == 4 ? 22 : t.H == 2 ? 30 : 32); tuiles[k] = p; Garnir(k, p); if (edition) Deplacable(k, p);
            }
            double y = Y0 + rangs * P;
            if (edition)
            {
                var reste = Tuiles.Where(x => !ordre.Contains(x.Cle)).ToList(); var fond = Poser(0, y, 4, 53 + ((reste.Count + 3) / 4) * 60, 22); var mot = Mot(Tr._("Fais glisser une tuile pour la changer de place"), 11, FontWeights.Normal); mot.Opacity = .75; fond.Poser(mot, 16, 28); fond.Poser(Mot(reste.Count == 0 ? Tr._("Toutes les commandes sont affichées") : Tr._("Ajouter une commande"), 12, FontWeights.SemiBold), 16, 11);
                for (int i = 0; i < reste.Count; i++) { var x = reste[i]; var b = new Border { Width = 46, Height = 46, CornerRadius = new CornerRadius(23), Background = Dessin.B("#2EFFFFFF"), Child = new Sym(x.Signe, 21, Brushes.White), ToolTip = x.Nom }; Ui.Reagir(b, 1.08); fond.Poser(b, 13 + i % 4 * 70, 52 + i / 4 * 60); Badge(fond, "plus", "#34C759", 13 + i % 4 * 70 - 4, 52 + i / 4 * 60 - 4); b.MouseLeftButtonUp += delegate { Choisir(x.Cle, true); }; }
                y += fond.Height + 9; Bouton(Tr._("Disposition d’origine"), M, y, 146, 24, delegate { Garder(Origine(Habituelles).Split(',').ToList()); Construire(false); }); Bouton(Tr._("Terminé"), M + Largeur - 74, y, 74, 24, delegate { edition = false; Construire(false); }); y += 24;
            }
            else { Bouton(Tr._("Modifier les commandes"), M + (Largeur - 156) / 2, y, 156, 28, delegate { edition = true; Construire(false); }); y += 28; }
            double tient = (Height - 6) / (y + 4); toile.RenderTransform = tient < 1 ? new ScaleTransform(tient, tient, M + Largeur, 0) : null; // une tres longue liste se resserre au lieu de sortir de l'ecran
            if (animer) for (int i = 0; i < plaques.Count; i++) plaques[i].Entrer((int)(plaques[i].Margin.Top / P) * 16);
        }
        void Bouton(string texte, double x, double y, double l, double h, Action a) { var b = new Plaque(x, y, l, h, h / 2); b.Cuire(zone, Left, Top, .16); toile.Children.Add(b); plaques.Add(b); var t = Mot(texte, 11.5, FontWeights.Medium); t.TextAlignment = TextAlignment.Center; t.Width = l; b.Poser(t, 0, h / 2 - 7); b.Clic = a; }

        void Garnir(string cle, Plaque p)
        {
            var c = Toutes.FirstOrDefault(x => x.Cle == cle); if (c != null) { Petit(c, p); return; } switch (cle)
            {
                case "wifi": wifi = new Interrupteur(p, "wifi", "Wi-Fi", "WiFi"); wifi.Detail = delegate { Quitter(delegate { Ouvrir("ms-availablenetworks:"); }); }; if (detailWifi != null) wifi.Montrer(etatWifi, detailWifi); break;
                case "bluetooth": bt = new Interrupteur(p, "bluetooth", "Bluetooth", "Bluetooth"); bt.Detail = delegate { double bx = Left + p.Margin.Left, by = Top + p.Margin.Top + U + 6; Quitter(delegate { MenuVerre.Ouvrir(bx, by, Encoche.MenuBluetooth(), false, null); }); }; if (detailBt != null) bt.Montrer(etatBt, detailBt); break;
                case "partage": var part = new Interrupteur(p, "partage", Tr._("Partage"), null); part.Montrer(true, Tr._("À proximité")); part.Detail = delegate { Quitter(delegate { Ouvrir("ms-settings:crossdevice"); }); }; break;
                case "fenetres": Rond(p, "fenetres", Tr._("Toutes les fenêtres"), delegate { Quitter(delegate { W32.ToucheWin(0x09); }); }); break;
                case "projeter": Rond(p, "projeter", Tr._("Recopie de l’écran"), delegate { Quitter(delegate { W32.ToucheWin(0x4B); }); }); break;
                case "focus": Bulle(p, "lune", false); p.Poser(Mot(Tr._("Concentration"), 11, FontWeights.SemiBold), 53, 25); p.Clic = delegate { Quitter(delegate { Ouvrir("ms-settings:focus"); }); }; break;
                case "musique":
                    p.Poser(pochette, 14, 14); pochette.Child = pochette.Child ?? (morceau == null ? new Sym("note", 20, Dessin.B("#66FFFFFF")) : null); titre.Width = artiste.Width = 112; p.Poser(titre, 14, morceau == null ? 72 : 64); p.Poser(artiste, 14, 80);
                    foreach (var n in new[] { "recul", "jouer", "avance" }) { string q = n; var b = new Border { Width = 40, Height = 32, Background = Brushes.Transparent, Child = n == "jouer" ? jouer : new Sym(n, 22, Brushes.White) }; b.MouseLeftButtonUp += async delegate(object o, MouseButtonEventArgs e) { e.Handled = true; try { await Musique.Agir(q); await Task.Delay(250); await Chanson(); } catch (Exception x) { Journal.Noter("musique", x); } }; Ui.Grossir(b, (FrameworkElement)b.Child, 1.18); transport.Children.Add(b); }
                    p.Poser(transport, 10, 100); break;
                case "ecran": p.Poser(Mot(Tr._("Écran"), 12.5, FontWeights.SemiBold), 16, 11); p.Poser(new Sym("soleilbas", 17, Brushes.White), 14, 34); p.Poser(lum, 42, 30.5); p.Poser(new Sym("soleil", 19, Brushes.White), 249, 33); p.MouseWheel += delegate(object o, MouseWheelEventArgs e) { if (!edition) lum.Rouler(e.Delta); }; break;
                case "son":
                    p.Poser(Mot(Tr._("Son"), 12.5, FontWeights.SemiBold), 16, 11); p.Poser(hp, 11, 34); p.Poser(son, 38, 30.5); p.Poser(new Sym("son", 20, Brushes.White), 214, 32.5); p.MouseWheel += delegate(object o, MouseWheelEventArgs e) { if (!edition) son.Rouler(e.Delta); };
                    var so = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Background = Dessin.B("#33FFFFFF"), Child = new Sym("sortie", 16, Brushes.White), ToolTip = Tr._("Sortie audio") }; so.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Quitter(delegate { Ouvrir("ms-settings:apps-volume"); }); }; Ui.Reagir(so, 1.1); p.Poser(so, 243, 28); break;
            }
        }

        // --- deplacer une tuile : elle suit la souris, les autres s'ecartent, et l'ordre est garde quand on la lache ---
        Plaque pris; string prisCle; Point prise; bool parti; List<string> projet;
        void Deplacable(string cle, Plaque p)
        {
            p.Clic = null; p.ToolTip = null; var v = new Border { Width = p.Width, Height = p.Height, CornerRadius = new CornerRadius(p.Rayon), Background = Brushes.Transparent, Cursor = Cursors.SizeAll, ToolTip = De(cle).Nom }; p.Poser(v, 0, 0);
            v.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Prendre(cle, p, v, e.GetPosition(toile)); }; v.MouseMove += delegate(object o, MouseEventArgs e) { if (pris == p) Tirer(e.GetPosition(toile)); }; v.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Lacher(); }; v.LostMouseCapture += delegate { Lacher(); };
            var m = new Border { Width = 24, Height = 24, Background = Brushes.Transparent, Cursor = Cursors.Arrow, ToolTip = Tr._("Retirer"), Child = new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(9), Background = Dessin.B("#8E8E98"), Child = new Sym("moins", 13, Brushes.White) } }; Ui.Grossir(m, m, 1.12); p.Poser(m, -6, -6);
            // Un clic sur le moins retire la tuile ; un geste parti de la la deplace, comme sur le reste de la tuile.
            bool appui = false; var depuis = new Point();
            m.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; appui = true; depuis = e.GetPosition(toile); m.CaptureMouse(); }; m.LostMouseCapture += delegate { appui = false; };
            m.MouseMove += delegate(object o, MouseEventArgs e) { if (!appui) return; var q = e.GetPosition(toile); if ((q - depuis).LengthSquared < 25) return; Prendre(cle, p, v, depuis); Tirer(q); };
            m.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; bool b = appui; m.ReleaseMouseCapture(); if (b) Choisir(cle, false); };
        }
        void Prendre(string cle, Plaque p, UIElement v, Point ou) { pris = p; prisCle = cle; prise = ou; parti = false; projet = Ordre; v.CaptureMouse(); }
        void Tirer(Point q)
        {
            double dx = q.X - prise.X, dy = q.Y - prise.Y; if (!parti) { if (dx * dx + dy * dy < 25) return; parti = true; Panel.SetZIndex(pris, 50); pris.Soulever(true); } pris.BeginAnimation(Canvas.LeftProperty, null); pris.BeginAnimation(Canvas.TopProperty, null); Canvas.SetLeft(pris, dx); Canvas.SetTop(pris, dy);
            // La place visee : parmi toutes les positions possibles dans la liste, celle qui met la tuile au plus pres de la souris.
            double cx = pris.Margin.Left + dx, cy = pris.Margin.Top + dy, mieux = double.MaxValue; var sans = projet.Where(k => k != prisCle).ToList(); int ici = projet.IndexOf(prisCle), r; List<string> choix = null; Dictionary<string, int[]> places = null;
            for (int i = 0; i <= sans.Count; i++) { var l = new List<string>(sans); l.Insert(i, prisCle); var ou = Ranger(l, out r); double x = M + ou[prisCle][0] * P - cx, y = Y0 + ou[prisCle][1] * P - cy, d = x * x + y * y + Math.Abs(i - ici) * .5; if (d < mieux) { mieux = d; choix = l; places = ou; } }
            if (choix.SequenceEqual(projet)) return; projet = choix; foreach (var k in projet) if (k != prisCle) Glisser(tuiles[k], places[k]);
        }
        static void Glisser(Plaque p, int[] ou) { p.BeginAnimation(Canvas.LeftProperty, Ui.Anim(Canvas.GetLeft(p), M + ou[0] * P - p.Margin.Left, 240)); p.BeginAnimation(Canvas.TopProperty, Ui.Anim(Canvas.GetTop(p), Y0 + ou[1] * P - p.Margin.Top, 240)); }
        void Lacher()
        {
            if (pris == null) return; var p = pris; pris = null; Mouse.Capture(null); if (!parti) return; int r; Garder(projet); p.Soulever(false); Glisser(p, Ranger(projet, out r)[prisCle]);
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) }; t.Tick += delegate { t.Stop(); if (!ferme && edition && pris == null) Construire(false); }; t.Start(); // le verre est retaille a sa nouvelle place
        }

        void Badge(Plaque p, string signe, string couleur, double x, double y) { p.Poser(new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(9), Background = Dessin.B(couleur), Child = new Sym(signe, 13, Brushes.White), IsHitTestVisible = false }, x, y); }
        static void Choisir(string cle, bool oui) { var l = Ordre; if (oui) { if (!l.Contains(cle)) l.Add(cle); } else l.Remove(cle); Garder(l); if (ouvert != null) ouvert.Construire(false); }

        void Petit(Commande c, Plaque p)
        {
            Action peindre = null; Sym s = null; Border rond = null;
            s = new Sym(c.Signe, 25, Brushes.White); rond = new Border { Width = U, Height = U, CornerRadius = new CornerRadius(32), Child = s, IsHitTestVisible = false }; p.Poser(rond, 0, 0); p.ToolTip = c.Nom;
            peindre = delegate { bool a = c.Actif != null && c.Actif(); rond.Background = a ? Dessin.B("#EBFFFFFF") : Brushes.Transparent; s.Couleur = a ? Dessin.B("#1C1C22") : Brushes.White; }; peindre();
            p.Clic = delegate { if (c.Reste) { c.Agir(); peindre(); } else Quitter(c.Agir); };
        }
        void Rond(Plaque p, string signe, string aide, Action a) { p.Poser(new Border { Width = U, Height = U, Child = new Sym(signe, 27, Brushes.White), IsHitTestVisible = false }, 0, 0); p.ToolTip = aide; p.Clic = a; }
        static void Bulle(Plaque p, string signe, bool allume) { p.Poser(new Border { Width = 36, Height = 36, CornerRadius = new CornerRadius(18), Background = allume ? Brushes.White : Dessin.B("#33FFFFFF"), Child = new Sym(signe, 21, allume ? Dessin.B("#0A7BFF") : Brushes.White) }, 13, 14); }

        void Haut() { hp.Nom = son.Valeur <= .001 ? "muet" : "son0"; }

        async void Actualiser()
        {
            try
            {
                var e = await Ondes.Lire(); string n = await Task.Run(delegate { return Ondes.Reseau(); }); if (ferme) return;
                etatWifi = e["WiFi"]; detailWifi = etatWifi == true ? n ?? Tr._("Non connecté") : etatWifi == false ? Tr._("Désactivé") : Tr._("Absent"); if (wifi != null) wifi.Montrer(etatWifi, detailWifi); var relie = Bt.Liste.FirstOrDefault(a => a.Connecte && a.Son) ?? Bt.Liste.FirstOrDefault(a => a.Connecte && a.Saisie); etatBt = e["Bluetooth"]; detailBt = etatBt == true ? (relie != null ? relie.Nom : Tr._("Activé")) : etatBt == false ? Tr._("Désactivé") : Tr._("Absent"); if (bt != null) bt.Montrer(etatBt, detailBt);
                if (!son.IsMouseCaptured) { son.Valeur = Math.Max(0, Materiel.Volume); Haut(); }
                await Chanson();
            }
            catch (Exception x) { Journal.Noter("centre", x); rythme.Stop(); }
        }

        async Task Chanson()
        {
            var m = await Musique.Lire(false); string cle = m == null ? null : m.Titre + "|" + m.Artiste;
            if (m != null && cle != morceau) { var i = await Musique.Lire(true); if (i != null) m = i; }
            if (ferme) return; titre.Text = m == null ? Tr._("Aucune lecture") : m.Titre; artiste.Text = m == null ? "" : m.Artiste; titre.Margin = new Thickness(14, m == null ? 72 : 64, 0, 0);
            transport.Opacity = m == null ? .45 : 1; transport.IsHitTestVisible = m != null; jouer.Nom = m != null && m.Joue ? "pause" : "lecture";
            if (cle != morceau) { morceau = cle; pochette.Background = m != null && m.Image != null ? (Brush)new ImageBrush(m.Image) { Stretch = Stretch.UniformToFill } : Dessin.B("#26FFFFFF"); pochette.Child = m != null && m.Image != null ? null : new Sym("note", 20, Dessin.B("#66FFFFFF")); }
        }

        // Pastille ronde + titre + etat : la pastille allume ou eteint, le reste ouvre le detail.
        class Interrupteur
        {
            readonly Border rond; readonly Sym s; readonly TextBlock t, d; bool? etat; public Action Detail;
            public Interrupteur(Plaque p, string signe, string nom, string genre)
            {
                s = new Sym(signe, 21, Brushes.White); rond = new Border { Width = 36, Height = 36, CornerRadius = new CornerRadius(18), Child = s }; p.Poser(rond, 13, 14);
                t = Mot(nom, 12.5, FontWeights.SemiBold); d = Mot("", 11.5, FontWeights.Normal); t.Width = d.Width = 78; p.Poser(t, 56, 16); p.Poser(d, 56, 32.5); Peindre(genre == null);
                p.Clic = delegate { if (Detail != null) Detail(); };
                if (genre == null) return; Ui.Grossir(rond, rond, 1.1); rond.ToolTip = Tr._("Activer ou désactiver");
                rond.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; };
                rond.MouseLeftButtonUp += async delegate(object o, MouseButtonEventArgs e)
                {
                    e.Handled = true; if (etat == null) return; bool v = !etat.Value; Peindre(v); d.Text = v ? Tr._("Activation…") : Tr._("Désactivation…");
                    bool ok = false; try { ok = await Ondes.Regler(genre, v); } catch (Exception x) { Journal.Noter("radio", x); } if (ok) Montrer(v, v ? Tr._("Activé") : Tr._("Désactivé")); else Montrer(etat, Tr._("Refusé par Windows"));
                };
            }
            void Peindre(bool a) { rond.Background = a ? Brushes.White : Dessin.B("#33FFFFFF"); s.Couleur = a ? Dessin.B("#0A7BFF") : Brushes.White; }
            public void Montrer(bool? a, string detail) { etat = a; Peindre(a == true); d.Text = detail; }
        }

        public static BitmapSource Apercu(string fond, bool edition)
        {
            var c = new Centre(true); if (edition) { c.edition = true; c.Construire(false); } c.lum.Valeur = .48; c.son.Valeur = .5; c.wifi.Montrer(true, "Wi-Fi"); c.bt.Montrer(true, Tr._("Activé")); c.Content = null; c.toile.Margin = new Thickness(c.Left, 28, 0, 0);
            var g = Spotlight.Fenetre(); System.Windows.Documents.TextElement.SetFontFamily(g, Police.Texte); System.Windows.Documents.TextElement.SetFontSize(g, 13); g.Children.Add(c.toile); return Dessin.Rendu(g, 1366, 768);
        }
    }
}
