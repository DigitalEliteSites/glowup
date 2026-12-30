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
        double v; public Action<double> Change, Pose; readonly Goutte goutte = new Goutte(5); readonly bool visible; double dernier;
        public Glissiere(double l, bool visible = false)
        {
            Width = l; Height = 24; Background = Brushes.Transparent; Children.Add(piste); Children.Add(plein); Children.Add(bouton); Children.Add(goutte); this.visible = visible; if (visible) bouton.Opacity = 1;
            MouseEnter += delegate { bouton.BeginAnimation(OpacityProperty, Ui.Anim(bouton.Opacity, 1, 120)); }; MouseLeave += delegate { if (!IsMouseCaptured && !visible) bouton.BeginAnimation(OpacityProperty, Ui.Anim(bouton.Opacity, 0, 220)); };
            MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { BeginAnimation(CourseProperty, null); CaptureMouse(); Suivre(e); goutte.Tenir(true); bouton.BeginAnimation(OpacityProperty, Ui.Anim(bouton.Opacity, 0, 90)); e.Handled = true; }; MouseMove += delegate(object o, MouseEventArgs e) { if (IsMouseCaptured) Suivre(e); };
            MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { if (!IsMouseCaptured) return; ReleaseMouseCapture(); goutte.Tenir(false); bouton.BeginAnimation(OpacityProperty, Ui.Anim(0, IsMouseOver || visible ? 1 : 0, 200)); e.Handled = true; if (Pose != null) Pose(v); };
        }
        static readonly DependencyProperty CourseProperty = DependencyProperty.Register("Course", typeof(double), typeof(Glissiere), new PropertyMetadata(0.0, (d, a) => { var g = (Glissiere)d; if (g.course == null) return; g.Valeur = (double)a.NewValue; g.course(g.v); })); Action<double> course;
        // Le bouton va tout seul jusqu'a une valeur, en glissant.
        public void Glisser(double but, Action<double> suite) { course = null; BeginAnimation(CourseProperty, null); SetValue(CourseProperty, v); course = suite; var a = new DoubleAnimation(but, TimeSpan.FromMilliseconds(320)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut } }; a.Completed += delegate { if (course == null) return; course = null; Valeur = but; suite(but); }; BeginAnimation(CourseProperty, a); }
        public void Tenue() { goutte.Opacity = 1; goutte.Etirer(0); bouton.Opacity = 0; } // pour les apercus
        void Suivre(MouseEventArgs e) { double x = e.GetPosition(this).X; if (IsMouseCaptured && Math.Abs(x - dernier) > 2) goutte.Etirer((x - dernier) / 60); dernier = x; course = null; Valeur = x / Width; if (Change != null) Change(v); }
        public void Rouler(int d) { Valeur = v + (d > 0 ? .05 : -.05); if (Change != null) Change(v); }
        public double Valeur { get { return v; } set { v = Math.Max(0, Math.Min(1, value)); plein.Width = Math.Max(5, v * Width); bouton.Margin = new Thickness(v * (Width - 24), 0, 0, 0); goutte.Suivre(12 + v * (Width - 24)); } }
    }

    class Commande { public string Cle, Nom, Signe, Genre = "outils"; public Action Agir; public Func<bool> Actif; public bool Reste; }

    partial class Centre : Vitre
    {
        const double U = 64, E = 12, P = U + E, Largeur = 4 * U + 3 * E; const int M = 22;
        static Centre ouvert; public static bool Visible { get { return ouvert != null; } } static DateTime clos; public static Action<bool> Etat;
        readonly Canvas toile = new Canvas(); readonly List<Plaque> plaques = new List<Plaque>(); readonly DispatcherTimer rythme = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        readonly Glissiere lum = new Glissiere(196), son = new Glissiere(168);
        Zone zone; Nappe nappe; Plaque saisie; Point depart; bool tire; bool ferme, edition, apercu; Interrupteur wifi, bt; readonly Sym hp = new Sym("son0", 17, Brushes.White), jouer = new Sym("lecture", 21, Brushes.White);
        readonly TextBlock titre = Mot(Tr._("Aucune lecture"), 12.5, FontWeights.SemiBold), artiste = Mot("", 11.5, FontWeights.Normal);
        readonly Border pochette = new Border { Width = 42, Height = 42, CornerRadius = new CornerRadius(9), Background = Dessin.B("#26FFFFFF") }; readonly StackPanel transport = new StackPanel { Orientation = Orientation.Horizontal, Opacity = .45 }; string morceau;

        public static readonly Commande[] Toutes = {
            new Commande { Cle = "apparence", Nom = Tr._("Apparence"), Signe = "apparence", Genre = "affichage", Reste = true, Agir = delegate { Materiel.Sombre = !Materiel.Sombre; }, Actif = delegate { return Materiel.Sombre; } },
            new Commande { Cle = "calcul", Nom = Tr._("Calculatrice"), Signe = "calcul", Agir = delegate { Ouvrir("calculator:"); } },
            new Commande { Cle = "minuteur", Nom = Tr._("Minuteur"), Signe = "minuteur", Agir = Encoche.Chronometrer },
            new Commande { Cle = "capture", Nom = Tr._("Capture d’écran"), Signe = "capture", Agir = Photographe.Lancer },
            new Commande { Cle = "nocturne", Nom = Tr._("Éclairage nocturne"), Signe = "nocturne", Genre = "affichage", Reste = true, Agir = delegate { Nuit.Regler(!Nuit.Active); }, Actif = delegate { return Nuit.Active; } },
            new Commande { Cle = "verrou", Nom = Tr._("Verrouiller"), Signe = "cadenas", Genre = "systeme", Agir = delegate { Barre.Verrouiller(); } },
            new Commande { Cle = "launchpad", Nom = Tr._("Launchpad"), Signe = "grille", Agir = Launchpad.Basculer },
            new Commande { Cle = "bureau", Nom = Tr._("Bureau"), Signe = "bureau", Genre = "systeme", Agir = delegate { W32.ToucheWin(0x44); } },
            new Commande { Cle = "reglages", Nom = Tr._("Réglages"), Signe = "reglages", Genre = "systeme", Agir = delegate { Preferences.Ouvrir(null); } },
            new Commande { Cle = "recherche", Nom = Tr._("Recherche"), Signe = "loupe", Agir = Spotlight.Basculer },
            new Commande { Cle = "expose", Nom = "Mission Control", Signe = "fenetres", Genre = "systeme", Agir = Expose.Basculer },
            new Commande { Cle = "silence", Nom = Tr._("Silence"), Signe = "muet", Genre = "son", Reste = true, Agir = delegate { Materiel.Muet = !Materiel.Muet; }, Actif = delegate { return Materiel.Muet; } },
            new Commande { Cle = "emojis", Nom = Tr._("Emojis"), Signe = "visage", Agir = Emojis.Basculer },
            new Commande { Cle = "presse", Nom = Tr._("Presse-papiers"), Signe = "presse", Agir = Spotlight.Presse_ },
            new Commande { Cle = "zoom", Nom = Tr._("Loupe d’écran"), Signe = "agrandir", Genre = "affichage", Reste = false, Agir = Loupe_.Basculer, Actif = delegate { return Loupe_.Active; } },
            new Commande { Cle = "camera", Nom = Tr._("Caméra"), Signe = "camera", Agir = delegate { Ouvrir("microsoft.windows.camera:"); } },
            new Commande { Cle = "horloge", Nom = Tr._("Horloge"), Signe = "horloge", Agir = Agenda.Basculer },
            new Commande { Cle = "avion", Nom = Tr._("Mode avion"), Signe = "avion", Genre = "reseau", Reste = true, Agir = delegate { Voler(); }, Actif = delegate { return Avion.Actif; } },
            new Commande { Cle = "economie", Nom = Tr._("Économie d’énergie"), Signe = "batterie", Genre = "systeme", Agir = delegate { Preferences.Ouvrir("batterie"); } },
            new Commande { Cle = "widgets", Nom = "Widgets", Signe = "widgets", Genre = "affichage", Agir = GalerieWidgets.Basculer },
            new Commande { Cle = "ile", Nom = "Dynamic Island", Signe = "ile", Genre = "affichage", Reste = true, Agir = Encoche.Alterner, Actif = delegate { return Encoche.Choisie; } },
            new Commande { Cle = "fonds", Nom = Tr._("Fonds d’écran"), Signe = "photo", Genre = "affichage", Agir = Galerie.Basculer },
            new Commande { Cle = "dossiers", Nom = Tr._("Dossiers"), Signe = "dossier", Agir = delegate { Ouvrir("explorer.exe"); } },
            new Commande { Cle = "corbeille", Nom = Tr._("Corbeille"), Signe = "poubelle", Agir = delegate { Ouvrir("shell:RecycleBinFolder"); } },
            new Commande { Cle = "activite", Nom = Tr._("Moniteur d’activité"), Signe = "puce", Genre = "systeme", Agir = Activite.Basculer } };
        const string Habituelles = "apparence,launchpad,calcul,minuteur,capture,verrou";
        public static List<Commande> Choisies { get { return Ordre.Select(k => Toutes.FirstOrDefault(x => x.Cle == k)).Where(x => x != null).ToList(); } }

        public static void Basculer()
        {
            if (ouvert != null) { ouvert.Quitter(null); return; } if ((DateTime.Now - clos).TotalMilliseconds < 300) return;
            ouvert = Neuf(); Ui.Devant(ouvert); if (Etat != null) Etat(true);
        }

        // Ouvert depuis Reglages, directement en mode modification.
        public static void Modifier() { if (ouvert == null) { ouvert = Neuf(); Ui.Devant(ouvert); if (Etat != null) Etat(true); } ouvert.Editer(true); }
        public static void Origine_() { Reglages.Ecrire("centretailles", ""); Garder(Origine(Habituelles).Split(',').ToList()); if (ouvert != null) ouvert.Construire(false); }
        void Quitter(Action apres)
        {
            if (ferme) return; ferme = true; clos = DateTime.Now; rythme.Stop(); if (Etat != null) Etat(false);
            var f = Ui.Anim(1, 0, 140); f.Completed += delegate { Close(); if (apres != null) apres(); }; toile.BeginAnimation(OpacityProperty, f);
        }

        static TextBlock Mot(string t, double taille, FontWeight p) { return new TextBlock { Text = t, FontSize = taille, FontWeight = p, TextTrimming = TextTrimming.CharacterEllipsis }; }
        static void Ouvrir(string f) { try { Process.Start(new ProcessStartInfo(f) { UseShellExecute = true }); } catch (Exception e) { Journal.Noter("ouvrir " + f, e); } }

        public static Centre Vide() { return new Centre(); } static Centre Neuf() { var c = Avance.Prendre(() => new Centre()); c.Garnir(false); return c; }
        Centre() { Ui.Preparer(this, true); Title = "GlowUp - centre de contrôle"; FontFamily = Police.Texte; } public Centre(bool ap) : this() { Garnir(ap); }
        void Garnir(bool ap)
        {
            apercu = ap;
            Width = Largeur + M + 12; Height = SystemParameters.PrimaryScreenHeight - 28; Left = SystemParameters.PrimaryScreenWidth - Width; Top = 28;
            zone = ap ? Verre.Papier((int)Left, (int)Top, (int)Width, (int)Height, 7) : Verre.Ecran((int)Left, (int)Top, (int)Width, (int)Height, 7);
            nappe = new Nappe(this, toile, zone, delegate { if (panneau == null) return plaques; var l = plaques.ToList(); l.Add(panneau); return l; }); Content = toile; Construire(!ap);
            son.Valeur = Math.Max(0, Materiel.Volume); Haut(); son.Change = delegate(double v) { Materiel.Volume = v; Haut(); };
            lum.Change = Materiel.Luminosite;
            Closing += delegate { ferme = true; rythme.Stop(); nappe.Eteindre(); Oublier(); if (galerie != null) galerie.Close(); }; Deactivated += delegate { Dispatcher.BeginInvoke(new Action(delegate { if (!IsActive && (galerie == null || !galerie.IsActive)) Quitter(null); }), DispatcherPriority.Input); }; Closed += delegate { if (ouvert == this) ouvert = null; };
            KeyDown += delegate(object o, KeyEventArgs k) { if (k.Key == Key.Escape) { if (edition) Editer(false); else if (detail != null) Retour(); else Quitter(null); } };
            if (ap) return;
            Task.Run(delegate { return Materiel.LireLuminosite(); }).ContinueWith(t => Dispatcher.BeginInvoke(new Action(delegate { if (!t.IsFaulted && t.Result >= 0) lum.Valeur = t.Result; else lum.IsEnabled = false; })));
            rythme.Tick += delegate { Actualiser(); }; rythme.Start(); Actualiser();
            // Rester appuye sur une tuile passe en mode modification, comme sur l'iPhone, et la tuile suit aussitot la souris.
            var long_ = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(520) }; var la = new Point(); toile.PreviewMouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { if (edition || detail != null || lum.IsMouseOver || son.IsMouseOver) return; la = e.GetPosition(toile); long_.Start(); saisie = Nappe.Possible ? Sous(la) : null; if (saisie != null) { depart = la; tire = false; nappe.Prendre(saisie); } }; toile.PreviewMouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { long_.Stop(); bool t = tire; Poser(); if (t) e.Handled = true; }; toile.LostMouseCapture += delegate(object o, MouseEventArgs e) { if (e.OriginalSource == toile) Poser(); };
            // Tirer une tuile : elle s'etire comme une goutte et revient. Ce n'est plus un clic.
            toile.PreviewMouseMove += delegate(object o, MouseEventArgs e) { var q = e.GetPosition(toile); if (long_.IsEnabled && (q - la).Length > 5) long_.Stop(); if (saisie == null) return; if (!tire && (q - depart).Length > 6) { tire = true; saisie.Laisser(); toile.CaptureMouse(); } if (tire) nappe.Tirer(q - depart); }; Closing += delegate { long_.Stop(); };
            long_.Tick += delegate { long_.Stop(); if (edition || ferme || Mouse.LeftButton != MouseButtonState.Pressed) return; Poser(); Editer(true); foreach (var k in tuiles) { var r = new Rect(k.Value.Margin.Left, k.Value.Margin.Top, k.Value.Width, k.Value.Height); if (r.Contains(la)) { Prendre(k.Key, k.Value, k.Value.Children.OfType<Border>().Last(b => b.Cursor == Cursors.SizeAll), la); break; } } };
        }

        Plaque Sous(Point q) { return plaques.LastOrDefault(p => new Rect(p.Margin.Left, p.Margin.Top, p.Width, p.Height).Contains(q)); }
        void Poser() { if (saisie == null) return; saisie = null; bool t = tire; tire = false; nappe.Lacher(); if (t) toile.ReleaseMouseCapture(); }
        void Editer(bool oui) { if (detail != null) Oublier(); edition = oui; Construire(false); if (oui) Garnison(); else if (galerie != null) galerie.Partir(); }

        Plaque Poser(int col, double y, int nc, double h, double r)
        {
            var p = new Plaque(M + col * P, y, nc * U + (nc - 1) * E, h, r); p.Cuire(zone, Left, Top, .16); Canvas.SetLeft(p, 0); Canvas.SetTop(p, 0); toile.Children.Add(p); plaques.Add(p); return p;
        }

        // --- disposition : chaque tuile a une cle et une taille en cases ; la liste se range d'elle-meme sur quatre colonnes, dans l'ordre choisi ---
        class Tuile { public string Cle, Nom, Signe, Genre; public int L, H; }
        static Tuile T(string cle, int l, int h, string nom, string signe, string genre) { return new Tuile { Cle = cle, L = l, H = h, Nom = nom, Signe = signe, Genre = genre }; }
        static readonly Tuile[] Tuiles = new[] { T("wifi", 2, 1, "Wi-Fi", "wifi", "reseau"), T("bluetooth", 2, 1, "Bluetooth", "bluetooth", "reseau"), T("partage", 2, 1, Tr._("Partage"), "partage", "reseau"), T("musique", 2, 2, Tr._("Musique"), "note", "son"), T("fenetres", 1, 1, Tr._("Toutes les fenêtres"), "fenetres", "systeme"), T("projeter", 1, 1, Tr._("Recopie de l’écran"), "projeter", "affichage"),
            T("focus", 2, 1, Tr._("Concentration"), "lune", "systeme"), T("ecran", 4, 1, Tr._("Écran"), "soleil", "affichage"), T("son", 4, 1, Tr._("Son"), "son", "son") }.Concat(Toutes.Select(c => T(c.Cle, 1, 1, c.Nom, c.Signe, c.Genre))).ToArray();
        static Tuile De(string cle)
        {
            var t = Tuiles.FirstOrDefault(x => x.Cle == cle); if (t == null) return null; int[] f; if (essai != null && essai.Item1 == cle) f = essai.Item2; else { string v = (exemple ?? Reglages.Texte("centretailles", "")).Split(',').FirstOrDefault(x => x.StartsWith(cle + ":")); if (v == null) return t; int l, h; var c = v.Substring(cle.Length + 1).Split('x'); if (c.Length != 2 || !int.TryParse(c[0], out l) || !int.TryParse(c[1], out h)) return t; f = Formes(t).FirstOrDefault(x => x[0] == l && x[1] == h); if (f == null) return t; }
            return T(t.Cle, f[0], f[1], t.Nom, t.Signe, t.Genre);
        }
        // Les tailles que peut prendre une commande, de la plus petite a la plus grande. « essai » : la taille en cours pendant qu'on tire le coin.
        static string exemple; static Tuple<string, int[]> essai; static int[][] Formes(Tuile t) { if (t.Cle == "musique") return new[] { new[] { 2, 1 }, new[] { 2, 2 }, new[] { 4, 2 } }; if (t.Cle == "ecran" || t.Cle == "son") return new[] { new[] { 2, 1 }, new[] { 4, 1 } }; return new[] { new[] { 1, 1 }, new[] { 2, 1 } }; }
        static void Tailler(string cle, int[] f) { var l = Reglages.Texte("centretailles", "").Split(',').Where(x => x.Length > 0 && !x.StartsWith(cle + ":")).ToList(); l.Add(cle + ":" + f[0] + "x" + f[1]); Reglages.Ecrire("centretailles", string.Join(",", l)); }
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
            nappe.Eteindre(); saisie = null; tire = false; foreach (var x in new FrameworkElement[] { lum, son, hp, titre, artiste, pochette, transport, jouer }) { x.BeginAnimation(OpacityProperty, null); var g = x.Parent as Panel; if (g != null) g.Children.Remove(x); var d = x.Parent as Border; if (d != null) d.Child = null; }
            var avant = animer || apercu ? new List<Plaque>() : relais ?? plaques.ToList(); relais = null; for (int i = toile.Children.Count - 1; i >= 0; i--) { var a = toile.Children[i] as Plaque; if (a == null || !avant.Contains(a)) toile.Children.RemoveAt(i); } plaques.Clear(); tuiles.Clear(); transport.Children.Clear(); wifi = bt = null; pris = null; var ordre = Ordre; int rangs; var ou = Ranger(ordre, out rangs); if (!apercu) Bt.Suivre();
            foreach (var k in ordre)
            {
                var t = De(k); var p = Poser(ou[k][0], Y0 + ou[k][1] * P, t.L, t.H * U + (t.H - 1) * E, t.H == 2 ? 30 : t.L == 4 ? 22 : k == "ecran" || k == "son" ? 24 : 32); tuiles[k] = p; Garnir(k, p, t); if (edition) Deplacable(k, p);
            }
            double y = Y0 + rangs * P; if (edition) y += Vides(ou, rangs);
            if (edition)
            {
                Bouton(Tr._("Disposition d’origine"), M, y, 146, 28, Origine_); Bouton(Tr._("Terminé"), M + Largeur - 78, y, 78, 28, delegate { Editer(false); }); y += 28;
            }
            else { Bouton(Tr._("Modifier les commandes"), M + (Largeur - 156) / 2, y, 156, 28, delegate { Editer(true); }); y += 28; }
            double tient = (Height - 6) / (y + 4); toile.RenderTransform = tient < 1 ? new ScaleTransform(tient, tient, M + Largeur, 0) : null; // une tres longue liste se resserre au lieu de sortir de l'ecran
            if (animer) for (int i = 0; i < plaques.Count; i++) plaques[i].Entrer((int)(plaques[i].Margin.Top / P) * 16); else if (avant.Count > 0) Relayer(avant);
        }
        // Des tuiles refaites sur place : leur verre neuf met un instant a arriver a la carte graphique, et serait noir pendant ce temps. L'ancien reste dessous jusque-la.
        List<Plaque> relais;
        void Relayer(List<Plaque> avant)
        {
            var garde = new List<Plaque>(); var neuves = plaques.ToList(); var seules = new List<Plaque>();
            foreach (var p in neuves) { var v = avant.FirstOrDefault(a => Math.Abs(a.Margin.Left + Canvas.GetLeft(a) - p.Margin.Left) < 1.5 && Math.Abs(a.Margin.Top + Canvas.GetTop(a) - p.Margin.Top) < 1.5 && Math.Abs(a.Width - p.Width) < 1 && Math.Abs(a.Height - p.Height) < 1); p.Verre_(.01); if (v == null) { seules.Add(p); continue; } avant.Remove(v); garde.Add(v); v.Depouiller(); Panel.SetZIndex(v, 0); }
            foreach (var a in avant) toile.Children.Remove(a); relais = garde; var t = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(170) };
            t.Tick += delegate { t.Stop(); foreach (var p in neuves) if (seules.Contains(p)) p.Paraitre(); else p.Verre_(1); foreach (var v in garde) toile.Children.Remove(v); if (relais == garde) relais = null; }; t.Start();
        }
        void Bouton(string texte, double x, double y, double l, double h, Action a) { var b = new Plaque(x, y, l, h, h / 2); b.Cuire(zone, Left, Top, .16); toile.Children.Add(b); plaques.Add(b); var t = Mot(texte, 11.5, FontWeights.Medium); t.TextAlignment = TextAlignment.Center; t.Width = l; b.Poser(t, 0, h / 2 - 7); b.Clic = a; }

        // Le contenu d'une tuile depend de sa taille : ronde, large, carree ou grande.
        void Garnir(string cle, Plaque p, Tuile t)
        {
            bool un = t.L == 1; var c = Toutes.FirstOrDefault(x => x.Cle == cle); if (c != null) { Petit(c, p, un); return; } switch (cle)
            {
                case "wifi": wifi = new Interrupteur(p, "wifi", "Wi-Fi", "WiFi", un); wifi.Detail = delegate { Detailler("wifi"); }; if (detailWifi != null) wifi.Montrer(etatWifi, detailWifi); break;
                case "bluetooth": bt = new Interrupteur(p, "bluetooth", "Bluetooth", "Bluetooth", un); bt.Detail = delegate { Detailler("bluetooth"); }; if (detailBt != null) bt.Montrer(etatBt, detailBt); break;
                case "partage": var part = new Interrupteur(p, "partage", Tr._("Partage"), null, un); part.Montrer(true, Tr._("À proximité")); part.Detail = delegate { Quitter(delegate { Preferences.Ouvrir("iphone"); }); }; break;
                case "fenetres": Simple(p, un, "fenetres", Tr._("Toutes les fenêtres"), delegate { Quitter(Expose.Basculer); }); break;
                case "projeter": Simple(p, un, "projeter", Tr._("Recopie de l’écran"), delegate { Quitter(Recopie.Choisir); }); break;
                case "focus": var fo = new Interrupteur(p, "lune", Tr._("Concentration"), null, un); Action dire = delegate { bool c2 = !apercu && Calme.Actif; fo.Montrer(c2, !c2 ? Tr._("Désactivé") : Calme.Jusque > DateTime.Now ? Tr._("Jusqu’à ") + Calme.Jusque.ToString("t", Tr.C) : Tr._("Activé")); }; dire(); fo.Agir = delegate { Calme.Regler(!Calme.Actif); dire(); }; fo.Detail = delegate { Detailler("focus"); }; break;
                case "musique":
                    bool plat = t.H == 1, grand = t.L == 4; double cote = plat ? 40 : grand ? 112 : 42, lt = plat ? 42 : grand ? 138 : 112; pochette.Width = pochette.Height = cote; pochette.CornerRadius = new CornerRadius(plat ? 8 : grand ? 14 : 9); p.Poser(pochette, plat ? 12 : 14, plat ? 12 : 14); if (pochette.Child != null || morceau == null) pochette.Child = new Sym("note", cote * .48, Dessin.B("#66FFFFFF")); titre.Width = artiste.Width = lt; format = plat ? 0 : grand ? 2 : 1; Titrer(); p.Poser(titre, 0, 0); p.Poser(artiste, 0, 0); Titrer();
                    foreach (var n in plat ? new[] { "jouer" } : new[] { "recul", "jouer", "avance" }) { string q = n; var b = new Border { Width = plat ? 34 : 40, Height = 32, Background = Brushes.Transparent, Child = n == "jouer" ? jouer : new Sym(n, 22, Brushes.White) }; b.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; }; b.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Piloter(q); }; Ui.Grossir(b, (FrameworkElement)b.Child, 1.18); transport.Children.Add(b); }
                    p.Poser(transport, plat ? 102 : grand ? 148 : 10, plat ? 16 : grand ? 92 : 100); p.Clic = delegate { Detailler("musique"); }; break;
                case "ecran": bool e2 = t.L == 2; lum.Width = e2 ? 108 : 196; lum.Valeur = lum.Valeur; p.Poser(Mot(Tr._("Écran"), 12.5, FontWeights.SemiBold), 16, 11); if (!e2) { p.Poser(new Sym("soleilbas", 17, Brushes.White), 14, 34); p.Poser(new Sym("soleil", 19, Brushes.White), 249, 33); } p.Poser(lum, e2 ? 16 : 42, 30.5); p.MouseWheel += delegate(object o, MouseWheelEventArgs e) { if (!edition) lum.Rouler(e.Delta); }; p.Clic = delegate { Detailler("ecran"); }; break;
                case "son":
                    bool s2 = t.L == 2; son.Width = s2 ? 84 : 168; son.Valeur = son.Valeur; p.Poser(Mot(Tr._("Son"), 12.5, FontWeights.SemiBold), 16, 11); p.Poser(hp, 11, 34); p.Poser(son, 38, 30.5); if (!s2) p.Poser(new Sym("son", 20, Brushes.White), 214, 32.5); p.MouseWheel += delegate(object o, MouseWheelEventArgs e) { if (!edition) son.Rouler(e.Delta); }; p.Clic = delegate { Detailler("son"); }; if (s2) break;
                    var so = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Background = Dessin.B("#33FFFFFF"), Child = new Sym("sortie", 16, Brushes.White), ToolTip = Tr._("Sortie audio") }; so.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; }; so.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Detailler("son"); }; Ui.Reagir(so, 1.1); p.Poser(so, 243, 28); break;
            }
        }
        int format = 1; void Titrer() { bool rien = morceau == null; if (rien) titre.Text = format == 0 ? Tr._("Musique") : Tr._("Aucune lecture"); titre.TextWrapping = TextWrapping.NoWrap; titre.Margin = format == 0 ? new Thickness(60, rien ? 24 : 16, 0, 0) : format == 2 ? new Thickness(140, rien ? 40 : 30, 0, 0) : new Thickness(14, rien ? 72 : 64, 0, 0); artiste.Margin = format == 0 ? new Thickness(60, 33, 0, 0) : format == 2 ? new Thickness(140, 48, 0, 0) : new Thickness(14, 80, 0, 0); }
        async void Piloter(string quoi) { try { if (quoi == "jouer") jouer.Nom = jouer.Nom == "pause" ? "lecture" : "pause"; await Musique.Agir(quoi); await Task.Delay(280); await Chanson(); } catch (Exception x) { Journal.Noter("musique", x); } }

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
            m.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; bool b = appui; m.ReleaseMouseCapture(); if (b) Choisir(cle, false); }; Coin(cle, p);
        }
        void Prendre(string cle, Plaque p, UIElement v, Point ou) { pris = p; prisCle = cle; prise = ou; parti = false; projet = Ordre; v.CaptureMouse(); }
        void Tirer(Point q)
        {
            double dx = q.X - prise.X, dy = q.Y - prise.Y; if (!parti) { if (dx * dx + dy * dy < 25) return; parti = true; Panel.SetZIndex(pris, 50); pris.Soulever(true); if (Nappe.Possible) nappe.Accompagner(pris); } pris.BeginAnimation(Canvas.LeftProperty, null); pris.BeginAnimation(Canvas.TopProperty, null); Canvas.SetLeft(pris, dx); Canvas.SetTop(pris, dy);
            // La place visee : parmi toutes les positions possibles dans la liste, celle qui met la tuile au plus pres de la souris.
            double cx = pris.Margin.Left + dx, cy = pris.Margin.Top + dy, mieux = double.MaxValue; var sans = projet.Where(k => k != prisCle).ToList(); int ici = projet.IndexOf(prisCle), r; List<string> choix = null; Dictionary<string, int[]> places = null;
            for (int i = 0; i <= sans.Count; i++) { var l = new List<string>(sans); l.Insert(i, prisCle); var ou = Ranger(l, out r); double x = M + ou[prisCle][0] * P - cx, y = Y0 + ou[prisCle][1] * P - cy, d = x * x + y * y + Math.Abs(i - ici) * .5; if (d < mieux) { mieux = d; choix = l; places = ou; } }
            if (choix.SequenceEqual(projet)) return; projet = choix; foreach (var k in projet) if (k != prisCle) Glisser(tuiles[k], places[k]);
        }
        static void Glisser(Plaque p, int[] ou) { p.BeginAnimation(Canvas.LeftProperty, Ui.Anim(Canvas.GetLeft(p), M + ou[0] * P - p.Margin.Left, 240)); p.BeginAnimation(Canvas.TopProperty, Ui.Anim(Canvas.GetTop(p), Y0 + ou[1] * P - p.Margin.Top, 240)); }
        void Lacher()
        {
            if (pris == null) return; var p = pris; pris = null; Mouse.Capture(null); if (!parti) return; nappe.Calmer(); int r; Garder(projet); p.Soulever(false); Glisser(p, Ranger(projet, out r)[prisCle]);
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) }; t.Tick += delegate { t.Stop(); if (!ferme && edition && pris == null) Construire(false); }; t.Start(); // le verre est retaille a sa nouvelle place
        }

        void Badge(Plaque p, string signe, string couleur, double x, double y) { p.Poser(new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(9), Background = Dessin.B(couleur), Child = new Sym(signe, 13, Brushes.White), IsHitTestVisible = false }, x, y); }
        static void Choisir(string cle, bool oui) { var l = Ordre; if (oui) { if (!l.Contains(cle)) l.Add(cle); } else l.Remove(cle); Garder(l); if (ouvert != null) { ouvert.Construire(false); if (ouvert.galerie != null) ouvert.galerie.Remplir(); } }

        void Petit(Commande c, Plaque p, bool un)
        {
            Action peindre = null; Sym s = null; Border rond = null; double d = un ? U : 36; string bleu = un ? "#1C1C22" : "#0A7BFF";
            s = new Sym(c.Signe, un ? 25 : 21, Brushes.White); rond = new Border { Width = d, Height = d, CornerRadius = new CornerRadius(d / 2), Child = s, IsHitTestVisible = false }; p.Poser(rond, un ? 0 : 13, un ? 0 : 14); p.ToolTip = un ? c.Nom : null; if (!un) p.Poser(Nommer(c.Nom), 56, 0);
            peindre = delegate { bool a = c.Actif != null && c.Actif(); rond.Background = a ? (un ? Dessin.B("#EBFFFFFF") : Brushes.White) : un ? Brushes.Transparent : Dessin.B("#33FFFFFF"); s.Couleur = a ? Dessin.B(bleu) : Brushes.White; }; peindre();
            p.Clic = delegate { if (c.Reste) { c.Agir(); peindre(); } else Quitter(c.Agir); };
        }
        // Un nom a cote de sa pastille, sur deux lignes au plus, au milieu de la tuile.
        static FrameworkElement Nommer(string nom) { var t = Mot(nom, 12, FontWeights.SemiBold); foreach (var m in nom.Split(' ')) { var x = Mot(m, 12, FontWeights.SemiBold); x.FontFamily = Police.Texte; x.Measure(new Size(999, 99)); if (x.DesiredSize.Width > 77) t.FontSize = Math.Min(t.FontSize, Math.Max(9.5, Math.Floor(12 * 77 / x.DesiredSize.Width * 4) / 4)); } t.TextWrapping = TextWrapping.Wrap; t.MaxHeight = 32; t.LineHeight = 15; t.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; t.VerticalAlignment = VerticalAlignment.Center; return new Grid { Width = 78, Height = U, Children = { t }, IsHitTestVisible = false }; }
        void Simple(Plaque p, bool un, string signe, string nom, Action a) { if (un) p.Poser(new Border { Width = U, Height = U, Child = new Sym(signe, 27, Brushes.White), IsHitTestVisible = false }, 0, 0); else { p.Poser(new Border { Width = 36, Height = 36, CornerRadius = new CornerRadius(18), Background = Dessin.B("#33FFFFFF"), Child = new Sym(signe, 21, Brushes.White), IsHitTestVisible = false }, 13, 14); p.Poser(Nommer(nom), 56, 0); } p.ToolTip = un ? nom : null; p.Clic = a; }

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
            if (ferme) return; titre.Text = m == null ? Tr._("Aucune lecture") : m.Titre; artiste.Text = m == null ? "" : m.Artiste;
            transport.Opacity = m == null ? .45 : 1; transport.IsHitTestVisible = m != null; jouer.Nom = m != null && m.Joue ? "pause" : "lecture";
            bool autre = cle != morceau; if (autre) { morceau = cle; Titrer(); pochette.Background = m != null && m.Image != null ? (Brush)new ImageBrush(m.Image) { Stretch = Stretch.UniformToFill } : Dessin.B("#26FFFFFF"); pochette.Child = m != null && m.Image != null ? null : new Sym("note", pochette.Width * .48, Dessin.B("#66FFFFFF")); } if (detail == "musique") Suivre(m, autre);
        }

        // Pastille ronde + titre + etat : la pastille allume ou eteint, le reste ouvre le detail.
        class Interrupteur
        {
            readonly Border rond; readonly Sym s; readonly TextBlock t, d; readonly bool un; bool? etat; public Action Detail, Agir;
            public Interrupteur(Plaque p, string signe, string nom, string genre, bool un)
            {
                this.un = un; double c = un ? U : 36; s = new Sym(signe, un ? 27 : 21, Brushes.White); rond = new Border { Width = c, Height = c, CornerRadius = new CornerRadius(c / 2), Child = s }; p.Poser(rond, un ? 0 : 13, un ? 0 : 14);
                t = Mot(nom, 12.5, FontWeights.SemiBold); d = Mot("", 11.5, FontWeights.Normal); t.Width = d.Width = 78; if (nom.Length > 11) { t.FontSize = 10.8; t.Width = 84; } if (!un) { p.Poser(t, 56, 16); p.Poser(d, 56, 32.5); } Peindre(genre == null);
                p.Clic = delegate { if (Detail != null) Detail(); };
                p.MouseRightButtonUp += delegate(object o, MouseButtonEventArgs e) { if (Detail != null && p.Clic != null) { e.Handled = true; Detail(); } };
                if (genre == null) { rond.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { if (Agir != null) e.Handled = true; }; rond.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { if (Agir == null) return; e.Handled = true; Agir(); }; if (!un) Ui.Grossir(rond, rond, 1.1); return; } if (un) { rond.IsHitTestVisible = false; p.Clic = delegate { Basculer(genre); }; return; } if (!un) Ui.Grossir(rond, rond, 1.1); rond.ToolTip = Tr._("Activer ou désactiver");
                rond.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; };
                rond.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e)
                {
                    e.Handled = true; Basculer(genre);
                };
            }
            public async void Basculer(string genre)
            {
                    if (etat == null) return; bool v = !etat.Value; Peindre(v); d.Text = v ? Tr._("Activation…") : Tr._("Désactivation…");
                    bool ok = false; try { ok = await Ondes.Regler(genre, v); } catch (Exception x) { Journal.Noter("radio", x); } if (ok) Montrer(v, v ? Tr._("Activé") : Tr._("Désactivé")); else Montrer(etat, Tr._("Refusé par Windows"));
            }
            void Peindre(bool a) { rond.Background = a ? Brushes.White : un ? Brushes.Transparent : Dessin.B("#33FFFFFF"); s.Couleur = a ? Dessin.B("#0A7BFF") : Brushes.White; }
            public void Montrer(bool? a, string detail) { etat = a; Peindre(a == true); d.Text = detail; if (un) rond.ToolTip = t.Text + "\n" + detail; }
        }

        public static void Chauffer() { if (ouvert != null) return; var c = new Centre(true); Chauffe.Monter(c, c.toile, c.Width, c.Height); }
        public static BitmapSource Apercu(string fond, string mode)
        {
            if (mode == "tailles") { exemple = "wifi:1x1,musique:4x2,son:2x1,ecran:2x1,launchpad:2x1,projeter:2x1,focus:1x1"; mode = "edition"; } else if (mode == "tailles2") { exemple = "musique:2x1,wifi:1x1,bluetooth:1x1,son:2x1,ecran:2x1,launchpad:2x1"; mode = ""; } var c = new Centre(true); if (mode == "edition") { c.edition = true; c.Construire(false); } c.lum.Valeur = .48; c.son.Valeur = .5; c.wifi.Montrer(true, "Wi-Fi"); c.bt.Montrer(true, Tr._("Activé")); c.etatWifi = c.etatBt = true; c.detailWifi = "Maison"; if (mode != "" && mode != "edition") { if (mode == "bluetooth") Bt.Exemple(); c.Detailler(mode); if (mode == "musique") { c.gTitre.Text = "Aurora"; c.gArtiste.Text = "Nova"; c.gMorceau = new Morceau { Duree = 214000, Position = 73000 }; c.gLu = DateTime.UtcNow; c.Avancer(); } } c.Content = null; c.toile.Margin = new Thickness(c.Left, 28, 0, 0);
            var g = Spotlight.Fenetre(); System.Windows.Documents.TextElement.SetFontFamily(g, Police.Texte); System.Windows.Documents.TextElement.SetFontSize(g, 13); g.Children.Add(c.toile); return Dessin.Rendu(g, 1366, 768);
        }
    }
}
