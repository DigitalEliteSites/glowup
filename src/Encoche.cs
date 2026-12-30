// GlowUp, encoche : la decoupe noire en haut de l'ecran, comme sur un MacBook Pro. Au repos elle ne fait que porter la camera et ses voyants ;
// elle s'etire pour la musique, la charge ou un minuteur, et s'ouvre quand la souris s'y pose. C# 5 / WPF.
// Ce fichier : la forme, le mouvement, la musique et l'etagere. Partie droite et Bluetooth : Volets.cs. Dynamic Island (MacBook Pro 2026) : Ilot.cs.
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using WF = System.Windows.Forms;

namespace GlowUp
{
    // Le contour noir. Encoche : coins du haut evases, coins du bas arrondis. Ilot : detache du bord (T) et arrondi partout (K). Passer de l'un a l'autre est un simple mouvement.
    class Decoupe : FrameworkElement
    {
        static DependencyProperty P(string n, double d) { return DependencyProperty.Register(n, typeof(double), typeof(Decoupe), new FrameworkPropertyMetadata(d, FrameworkPropertyMetadataOptions.AffectsRender)); }
        public static readonly DependencyProperty LProperty = P("L", 142), HProperty = P("H", 25), RProperty = P("R", 8), EProperty = P("E", 3.5), TProperty = P("T", 0), KProperty = P("K", 0), XProperty = P("X", 0), GProperty = P("G", 5);
        public double X { get { return (double)GetValue(XProperty); } set { SetValue(XProperty, value); } } public double G { get { return (double)GetValue(GProperty); } set { SetValue(GProperty, value); } } // decalage sous la souris ; ecart entre l'ilot et sa bulle
        public List<Col> Cols;
        public double L { get { return (double)GetValue(LProperty); } set { SetValue(LProperty, value); } }
        public double H { get { return (double)GetValue(HProperty); } set { SetValue(HProperty, value); } }
        public double R { get { return (double)GetValue(RProperty); } set { SetValue(RProperty, value); } }
        public double E { get { return (double)GetValue(EProperty); } set { SetValue(EProperty, value); } }
        public double T { get { return (double)GetValue(TProperty); } set { SetValue(TProperty, value); } }
        public double K { get { return (double)GetValue(KProperty); } set { SetValue(KProperty, value); } }
        static readonly Brush noir = Brushes.Black, prise = Dessin.B("#01000000"); public Brush Fond; public Pen Bord;
        protected override void OnRender(DrawingContext d)
        {
            if (K > E) { Capsule(d); return; } double c = ActualWidth / 2 + X, g = c - L / 2, r = c + L / 2, k = .55; var s = new StreamGeometry();
            using (var x = s.Open())
            {
                x.BeginFigure(new Point(g - E, 0), true, true); x.BezierTo(new Point(g - E * (1 - k), 0), new Point(g, E * (1 - k)), new Point(g, E), true, true); x.LineTo(new Point(g, H - R), true, true);
                x.BezierTo(new Point(g, H - R * (1 - k)), new Point(g + R * (1 - k), H), new Point(g + R, H), true, true); x.LineTo(new Point(r - R, H), true, true); x.BezierTo(new Point(r - R * (1 - k), H), new Point(r, H - R * (1 - k)), new Point(r, H - R), true, true);
                x.LineTo(new Point(r, E), true, true); x.BezierTo(new Point(r, E * (1 - k)), new Point(r + E * (1 - k), 0), new Point(r + E, 0), true, true);
            }
            s.Freeze(); if (H > 60) for (int i = 5; i >= 1; i--) d.DrawGeometry(null, new Pen(Dessin.B("#12000000"), i * 5) { LineJoin = PenLineJoin.Round }, s); d.DrawGeometry(noir, null, s);
        }
        // L'ilot : une capsule qui flotte sous le bord. Grande ouverte, ses coins ont la courbure continue d'Apple. La bande invisible au-dessus rend le clic tout en haut de l'ecran.
        void Capsule(DrawingContext d)
        {
            double l = Math.Max(2, L), h = Math.Max(2, H), x = ActualWidth / 2 - l / 2 + X, m = Math.Min(l, h) / 2; d.DrawRectangle(prise, null, new Rect(x, 0, l, T + 2)); var s = Contour(x, T, l, h, Math.Min(K, m), Math.Min(R, m));
            double o = Math.Min(1, (h - 30) / 40); if (o > 0) { d.PushTransform(new TranslateTransform(0, 3)); var n = new SolidColorBrush(Color.FromArgb((byte)(9 * o), 0, 0, 0)); for (int i = 9; i >= 1; i--) d.DrawGeometry(null, new Pen(n, i * 2.6) { LineJoin = PenLineJoin.Round }, s); d.Pop(); } if (Cols != null) foreach (var q in Cols) q.Dessiner(d, Fond ?? noir); d.DrawGeometry(Fond ?? noir, Bord, s);
        }
        static StreamGeometry Contour(double x, double y, double l, double h, double k, double r)
        {
            Func<double, double[]> coin = q => { double a = Math.Max(0, Math.Min(1, (h / 2 - q) / 14)); return new[] { q * (1 + .2 * a), .448 - .12 * a }; }; double[] n = coin(k), z = coin(r); double kn = n[0], pn = kn * n[1], kz = z[0], pz = kz * z[1], w = x + l, b = y + h; var s = new StreamGeometry();
            using (var t = s.Open())
            {
                t.BeginFigure(new Point(x + kn, y), true, true); t.LineTo(new Point(w - kn, y), true, true); t.BezierTo(new Point(w - pn, y), new Point(w, y + pn), new Point(w, y + kn), true, true); t.LineTo(new Point(w, b - kz), true, true); t.BezierTo(new Point(w, b - pz), new Point(w - pz, b), new Point(w - kz, b), true, true);
                t.LineTo(new Point(x + kz, b), true, true); t.BezierTo(new Point(x + pz, b), new Point(x, b - pz), new Point(x, b - kz), true, true); t.LineTo(new Point(x, y + kn), true, true); t.BezierTo(new Point(x, y + pn), new Point(x + pn, y), new Point(x + kn, y), true, true);
            }
            s.Freeze(); return s;
        }
    }

    // Un voyant : un point lumineux avec son halo. Vert pour la camera, orange pour le micro.
    class Voyant : FrameworkElement
    {
        readonly Color c; readonly ScaleTransform z = new ScaleTransform(.3, .3, 9, 9); bool oui; public double Haut = .5;
        public Voyant(string couleur) { c = Dessin.C(couleur); Width = Height = 18; Opacity = 0; IsHitTestVisible = false; HorizontalAlignment = HorizontalAlignment.Center; VerticalAlignment = VerticalAlignment.Top; RenderTransform = z; }
        protected override void OnRender(DrawingContext d)
        {
            var halo = new RadialGradientBrush(Color.FromArgb(120, c.R, c.G, c.B), Color.FromArgb(0, c.R, c.G, c.B)); d.DrawEllipse(halo, null, new Point(9, 9), 8.5, 8.5); d.DrawEllipse(new SolidColorBrush(c), null, new Point(9, 9), 2.9, 2.9); d.DrawEllipse(Dessin.B("#66FFFFFF"), null, new Point(8.2, 8.1), 1, .8);
        }
        // « ecart » : distance entre le point et l'objectif.
        public void Montrer(bool o, double ecart, bool anime)
        {
            Margin = new Thickness(2 * ecart, Haut, 0, 0); if (!anime) { Opacity = o ? 1 : 0; z.ScaleX = z.ScaleY = 1; return; } if (o == oui) return; oui = o; BeginAnimation(OpacityProperty, Ui.Anim(Opacity, o ? 1 : 0, 220));
            var a = Ui.Anim(z.ScaleX, o ? 1 : .3, o ? 420 : 200); if (o) a.EasingFunction = new BackEase { Amplitude = .8, EasingMode = EasingMode.EaseOut }; z.BeginAnimation(ScaleTransform.ScaleXProperty, a); z.BeginAnimation(ScaleTransform.ScaleYProperty, a);
        }
    }

    partial class Encoche : Vitre
    {
        public static Encoche Moi;
        double L0, H0 = 25, T0, Z; string droite; bool ligne, ile; // largeur, hauteur et distance au bord au repos, echelle de l'encoche ouverte, volet de droite, rangee Bluetooth
        readonly Grid racine = new Grid(); readonly Decoupe forme = new Decoupe(); readonly Grid bref = new Grid(), ouvert = new Grid { Opacity = 0, Visibility = Visibility.Collapsed }; readonly Ellipse objectif; readonly Voyant vert = new Voyant("#30D158"), orange = new Voyant("#FF9F0A");
        readonly DispatcherTimer survol = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(190) }, depart = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(420) }, pouls = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }, ondes = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(200) }, bientot = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(140) };
        bool ouverte, ferme, secteur, tire, essai; string onglet = "accueil", cle; Morceau morceau; DateTime finMinuteur = DateTime.MinValue, annonceFin = DateTime.MinValue, clos = DateTime.MinValue; double dureeMinuteur; int tours; readonly List<string> etagere = new List<string>(); IntPtr h; UIElement annonce; readonly Rectangle[] barres = new Rectangle[4]; readonly Random al = new Random();
        Compteur compte; TextBlock ecoule, reste; Border avancee; double dureeMs, positionMs, piste; DateTime luA; Action rafraichir; // rafraichir : ce que le volet de droite met a jour chaque seconde

        public Encoche() : this(false) { }
        Encoche(bool apercu)
        {
            essai = apercu; if (!essai) Moi = this; Title = "GlowUp - encoche"; Ui.Preparer(this, true); ShowActivated = false; FontFamily = Police.Texte; Top = 0; Relire(); Tailler(); Content = racine; AllowDrop = true; secteur = Secteur; Fixer(L0, H0);
            TextElement.SetFontFamily(racine, Police.Texte); TextElement.SetForeground(racine, Brushes.White); TextElement.SetFontSize(racine, 12.5); TextOptions.SetTextFormattingMode(racine, TextFormattingMode.Display); racine.Children.Add(forme);
            objectif = new Ellipse { Width = 7, Height = 7, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 6, 0, 0), Stroke = Dessin.B("#1D1D24"), StrokeThickness = 1, Fill = new RadialGradientBrush(Dessin.C("#26304E"), Dessin.C("#08080C")) { GradientOrigin = new Point(.35, .3) }, IsHitTestVisible = false };
            racine.Children.Add(bref); racine.Children.Add(ouvert); racine.Children.Add(objectif); racine.Children.Add(orange); racine.Children.Add(vert); Amenager(); if (essai) return;
            SourceInitialized += delegate { h = new WindowInteropHelper(this).Handle; W32.SetWindowLong(h, -20, W32.GetWindowLong(h, -20) | 0x08000080); HwndSource.FromHwnd(h).AddHook(Messages); };
            MouseEnter += delegate { depart.Stop(); sursis = DateTime.MinValue; if (ile) { if (!ouverte) { Gonfler(true); if (!cede && Reglages.Lire("ilotsurvol", false)) survol.Start(); } return; } if (!ouverte && (DateTime.Now - clos).TotalMilliseconds < 320) Ouvrir(null); else if (!ouverte) { Gonfler(true); survol.Start(); } }; MouseLeave += delegate { survol.Stop(); if (ouverte) depart.Start(); else if (!appuye) Gonfler(false); }; Sentir();
            MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { if (!ouverte) { survol.Stop(); Appuyer(e); e.Handled = true; } }; MouseWheel += Rouler; survol.Tick += delegate { survol.Stop(); if (IsMouseOver && MenuVerre.Ouvert == null && !(ile && (niveau || cede))) { if (!bulle.IsMouseOver) Ouvrir(null); } };
            MouseRightButtonUp += delegate(object o, MouseButtonEventArgs e) { survol.Stop(); var p = e.GetPosition(this); Choisir(Left + p.X, Top + p.Y); e.Handled = true; };
            depart.Tick += delegate { if (tire || MenuVerre.Ouvert != null || DateTime.Now < sursis || onglet == "iphone" && frappe || onglet == "avis" && avis != null && avis.Appel) return; depart.Stop(); if (!IsMouseOver) Fermer(); };
            DragEnter += delegate(object o, DragEventArgs e) { if (!e.Data.GetDataPresent(DataFormats.FileDrop) || tire) return; depart.Stop(); if (!ouverte || (onglet != "etagere" && onglet != "iphone")) Ouvrir("etagere"); }; DragOver += delegate(object o, DragEventArgs e) { e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) && !tire ? DragDropEffects.Link : DragDropEffects.None; e.Handled = true; }; DragLeave += delegate { if (ouverte) depart.Start(); };
            Drop += delegate(object o, DragEventArgs e) { var f = e.Data.GetData(DataFormats.FileDrop) as string[]; if (f == null || tire) return; if (ouverte && onglet == "iphone") { Expedier(f); Remplir(); Ajuster(220); depart.Start(); return; } foreach (var x in f) if (!etagere.Contains(x)) etagere.Add(x); Remplir(); depart.Start(); };
            ondes.Tick += delegate { if (ile) { if (vague != null && (ouverte || !Barre.Cachee)) vague.Battre(); return; } if (Barre.Cachee || ouverte) return; foreach (var b in barres) if (b != null) ((ScaleTransform)b.RenderTransform).ScaleY = .3 + al.NextDouble() * .7; }; pouls.Tick += delegate { Battre(); }; pouls.Start(); bientot.Tick += delegate { bientot.Stop(); Ecouter(); };
            Action musique = delegate { Dispatcher.BeginInvoke(new Action(delegate { if (!ferme) { bientot.Stop(); bientot.Start(); } })); }, capteurs = delegate { Dispatcher.BeginInvoke(new Action(delegate { Voyants(true); })); }; Musique.Suivre(musique); Capteurs.Change += capteurs; Guet.Lancer(); Voyants(false);
            Action change = delegate { Dispatcher.BeginInvoke(new Action(AppareilsChanges)); }; Action<Bt.Appareil> bascule = a => Dispatcher.BeginInvoke(new Action(delegate { AppareilBascule(a); })); Bt.Change += change; Bt.Bascule += bascule; Lancer(); Ponter(true); if (!essai) Avertir();
            // Un premier remplissage a blanc, quand l'ordinateur est tranquille : la premiere ouverture est ainsi aussi vive que les suivantes.
            Dispatcher.BeginInvoke(new Action(delegate { if (ouverte || ferme || annonce != null || Minuteur) return; Remplir(); ouvert.Children.Clear(); rafraichir = null; rang = null; ecoule = reste = null; Abreger(); }), DispatcherPriority.ApplicationIdle);
            Closing += delegate { ferme = true; Musique.Suivre(null); Capteurs.Change -= capteurs; Bt.Change -= change; Bt.Bascule -= bascule; foreach (var t in new[] { survol, depart, pouls, ondes, bientot }) t.Stop(); if (Moi == this) Moi = null; };
        }
        static bool Secteur { get { return WF.SystemInformation.PowerStatus.PowerLineStatus == WF.PowerLineStatus.Online; } }
        static int Charge { get { return (int)Math.Round(WF.SystemInformation.PowerStatus.BatteryLifePercent * 100); } }
        public IntPtr Poignee { get { return h; } }
        DispatcherTimer prise; // quelque chose vient d'etre branche ou debranche : on regarde une fois que Windows a fini
        IntPtr Messages(IntPtr k, int m, IntPtr w, IntPtr l, ref bool fait) { if (m == 0x219 && w.ToInt64() == 7) { if (prise == null) { prise = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) }; prise.Tick += delegate { prise.Stop(); if (!ferme) Bt.Brancher(true); }; } prise.Stop(); prise.Start(); } if (m == 0x20E) { Balayer((short)(w.ToInt64() >> 16)); fait = true; return IntPtr.Zero; } if (m == 0x21) { fait = true; return new IntPtr(3); } return IntPtr.Zero; }

        // --- reglages : taille, volet de droite, rangee Bluetooth ---
        void Relire()
        {
            ile = Choisie; survol.Interval = TimeSpan.FromMilliseconds(ile ? 330 : 190); if (ile) { Etalonner(); return; } H0 = 25; T0 = 0; string t = Reglages.Texte("encochetaille", "moyenne"); L0 = t == "petite" ? 118 : t == "grande" ? 168 : 142; Z = t == "petite" ? .88 : t == "grande" ? 1.16 : 1; droite = Reglages.Texte("encochedroite", "calendrier"); ligne = Reglages.Lire("encochebt");
        }
        public static void Appliquer()
        {
            var e = Moi; if (e == null) return; bool avant = e.ile; e.Relire(); if (avant != e.ile) { e.Muer(); return; } if (e.ile) e.Percer(false); if (e.ligne) e.Lancer(); e.Tailler(); if (e.ouverte) { e.Remplir(); e.Ajuster(320); } else { e.Abreger(); e.Reposer(300); } Barre.Encocher();
        }
        static Article Regle(string texte, string cle, string valeur, string defaut) { return Article.Choix(texte, Reglages.Texte(cle, defaut) == valeur, delegate { Reglages.Ecrire(cle, valeur); Appliquer(); }); }
        public static IEnumerable<Article> Options()
        {
            yield return Article.Entete(Tr._("Style")); yield return Regle(Tr._("Encoche"), "encocheforme", "encoche", "encoche"); yield return Regle("Dynamic Island", "encocheforme", "ilot", "encoche"); yield return Article.Sep; if (Choisie) { foreach (var a in OptionsIle()) yield return a; yield break; }
            yield return Article.Entete(Tr._("Partie droite")); foreach (var v in new[] { "calendrier", "meteo", "minuteur", "systeme", "raccourcis" }) yield return Regle(NomVolet(v), "encochedroite", v, "calendrier"); yield return Regle(Tr._("Rien"), "encochedroite", "rien", "calendrier");
            if (Reglages.Texte("encochedroite", "calendrier") == "meteo") yield return Article.De(Tr._("Changer de ville…"), WMeteo.ChangerVille); yield return Article.Sep;
            yield return Article.Entete(Tr._("Taille")); yield return Regle(Tr._("Petite"), "encochetaille", "petite", "moyenne"); yield return Regle(Tr._("Moyenne"), "encochetaille", "moyenne", "moyenne"); yield return Regle(Tr._("Grande"), "encochetaille", "grande", "moyenne"); yield return Article.Sep;
            yield return Article.Bascule(Tr._("Bluetooth sous la musique"), "encochebt", Appliquer); yield return Article.Bascule(Tr._("Garder en plein écran"), "encocheplein", Appliquer);
        }
        static string NomVolet(string v) { return v == "meteo" ? Tr._("Météo") : v == "minuteur" ? Tr._("Minuteur") : v == "systeme" ? Tr._("Mon PC") : v == "raccourcis" ? Tr._("Raccourcis") : Tr._("Calendrier"); }
        void Choisir(double x, double y) { MenuVerre.Ouvrir(x, y, Options(), false, delegate { if (ouverte) depart.Start(); }); }

        // --- taille et mouvement ---
        bool Volet { get { return droite != "rien"; } }
        double LO { get { return Carte ? 336 : onglet == "iphone" ? 380 : onglet == "bluetooth" ? 400 : onglet == "etagere" ? 420 : ile ? 275 : Volet ? 480 : 314; } }
        double HB { get { return onglet == "avis" ? avisHaut + (ile ? 0 : 22) : onglet == "arrivee" ? (ile ? 104 : 126) : onglet == "iphone" ? HauteurTel : onglet == "bluetooth" ? HauteurBt - (ile ? 17 : 0) : onglet == "etagere" ? (ile ? 159 : 152) : ile ? HauteurIle : Volet || Rangee ? 154 : 124; } }
        double HO { get { return HB + (niveau ? 24 : 0); } }
        // La fenetre garde toujours la taille de l'encoche ouverte : la changer en route faisait sauter l'encoche de cote le temps d'une image.
        // Ce qui est transparent autour laisse passer la souris.
        // Elle peut grandir (changement de style ou de taille), jamais retrecir en route.
        void Tailler() { double zf = ile ? Math.Max(.95, Z) : Z, l = Math.Round(240 * zf + 35) * 2, ht = Math.Round(250 * zf + 34); if (Width >= l && Height >= ht) return; Width = l; Height = ht; Left = Math.Round((SystemParameters.PrimaryScreenWidth - l) / 2); }
        double Largeur { get { return niveau ? (ile ? 2 * Math.Round(165 * Z) : L0 + 184) : annonce != null ? dite : Corps; } }
        double dite; // largeur d'une annonce : dans l'ilot, un nom long l'elargit au lieu d'etre coupe
        bool Sobre { get { return !essai && Barre.Cachee; } } // en plein ecran il ne reste que l'encoche : ni pochette ni ondes par-dessus un film
        public void Reprendre() { if (ouverte || ferme || niveau || cede || annonce != null) return; Abreger(); Reposer(260); }
        bool Musical { get { return morceau != null && morceau.Joue && !Sobre; } }
        double Corps { get { return Transfere ? L0 + 66 : Musical ? L0 + (ile ? 48 : 66) : L0; } }
        public double Place { get { return Corps; } } // ce que les menus de la barre doivent contourner
        bool Minuteur { get { return finMinuteur != DateTime.MinValue; } }
        void Forme(double l, double ht, double r, double e, int ms, bool ressort)
        {
            double k = 0; if (ile) { r = k = Rayon; e = 0; } IEasingFunction f = ressort ? (IEasingFunction)new BackEase { Amplitude = ile && l < forme.L ? Retour : .28, EasingMode = EasingMode.EaseOut } : new CubicEase { EasingMode = EasingMode.EaseOut }; var d = TimeSpan.FromMilliseconds(ms);
            forme.BeginAnimation(Decoupe.LProperty, new DoubleAnimation(l, d) { EasingFunction = f }); forme.BeginAnimation(Decoupe.HProperty, new DoubleAnimation(ht, d) { EasingFunction = f }); forme.BeginAnimation(Decoupe.RProperty, new DoubleAnimation(r, d)); forme.BeginAnimation(Decoupe.EProperty, new DoubleAnimation(e, d)); forme.BeginAnimation(Decoupe.KProperty, new DoubleAnimation(k, d)); forme.BeginAnimation(Decoupe.TProperty, new DoubleAnimation(T0, d)); if (bullee) Couler(ms + 80);
        }
        void Reposer(int ms) { if (ile) Forme(Largeur, Haut, 0, 0, ms + 100, true); else Forme(Largeur, H0, 8, 3.5, ms, false); }
        void Ajuster(int ms) { if (ile) { Cadrer(ms); Suivre(ms); } Forme(LO * Z, HO * Z, 24, 8, ms, false); }

        public void Ouvrir(string o)
        {
            if (ferme) return; if (cede) Relacher(); bool raccord = ile && !ouverte && Raccord; if (o == null && onglet == "avis") onglet = "accueil"; if (o != null) onglet = o; else if (ile) onglet = "accueil"; else if (!ouverte && (DateTime.Now - clos).TotalSeconds > 60) onglet = "accueil"; bool deja = ouverte; ouverte = true; if (ile) forme.Bord = lisereF; if (!deja) { gonfle = false; Pencher(0, 180); } Remplir(); if (deja) { Ajuster(260); if (!IsMouseOver) Veiller(); return; } Actualiser(); bref.BeginAnimation(OpacityProperty, Ui.Anim(bref.Opacity, 0, 90)); Forme(LO * Z, HO * Z, 24, 8, 380, true); Buller(); if (ile) { Creuser(); Rogner(true, 380); if (!Carte) Semer(true); }
            Veiller(); ouvert.Visibility = Visibility.Visible; if (raccord && onglet == "accueil") { Deplier(); return; } if (ouvert.Opacity > .1) ouvert.BeginAnimation(OpacityProperty, Ui.Anim(ouvert.Opacity, 1, 200)); else if (essai) Voir(ouvert, 1); else Nettoyer(ouvert, 110, 230, 12); var t = new ScaleTransform(.94, .94); ouvert.RenderTransformOrigin = new Point(.5, 0); ouvert.RenderTransform = t; var z = Ui.Anim(.94, 1, 320); z.BeginTime = TimeSpan.FromMilliseconds(60); t.BeginAnimation(ScaleTransform.ScaleXProperty, z); t.BeginAnimation(ScaleTransform.ScaleYProperty, z);
        }
        // Ouverte sans que la souris y soit (menu, ordre) : elle laisse le temps d'y aller, puis se referme d'elle-meme.
        DispatcherTimer garde; // une seule : celle d'une ouverture passee refermait la suivante trop tot
        void Veiller()
        {
            depart.Stop(); if (garde != null) garde.Stop(); if (Carte) return; var g = garde = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(IsMouseOver ? 700 : 3500) }; g.Tick += delegate { g.Stop(); if (ouverte && !IsMouseOver && !tire && !Carte) depart.Start(); }; g.Start();
        }
        public void Fermer()
        {
            if (!ouverte) return; ouverte = false; if (garde != null) garde.Stop(); forme.Bord = null; bool raccord = ile && onglet == "accueil" && Raccord && mPochette != null; clos = DateTime.Now; rafraichir = null; ecoule = reste = null; rang = null; if (raccord) Replier(); else ouvert.BeginAnimation(OpacityProperty, Ui.Anim(ouvert.Opacity, 0, 110)); Reposer(300); if (ile) { Rogner(false, 400); Semer(false); } Abreger();
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ile ? 400 : 320) }; t.Tick += delegate { t.Stop(); if (ouverte || ferme) return; ouvert.Visibility = Visibility.Collapsed; ouvert.Children.Clear(); mPochette = null; if (!ile) droite = Reglages.Texte("encochedroite", "calendrier"); if (raccord) Voir(bref, 1); }; t.Start(); if (raccord) { Voir(bref, 0); return; } var a = Ui.Anim(0, 1, 160); a.BeginTime = TimeSpan.FromMilliseconds(180); bref.BeginAnimation(OpacityProperty, a);
        }
        DateTime sursis; // un panneau plus petit laisse la souris dehors : on a le temps d'y revenir
        void Aller(string o) { if (onglet == o) return; onglet = o; sursis = DateTime.Now.AddSeconds(3); Remplir(); Ajuster(240); if (ile && !semees && ouverte && o != "arrivee") Semer(true); if (o != "arrivee" && !IsMouseOver) depart.Start(); ouvert.BeginAnimation(OpacityProperty, Ui.Anim(.25, 1, 220)); }

        // --- chaque seconde ; la musique, elle, previent quand elle change ---
        void Battre()
        {
            tours++; try
            {
                if (suspendu > 0) finMinuteur = DateTime.Now.AddSeconds(suspendu); if (bullee && Minuteur) Compter();
                if (secteur != Secteur) { secteur = Secteur; Annoncer(null, secteur ? Tr._("En charge") : Tr._("Sur batterie"), Tr.Pour(Charge), secteur ? "#30D158" : "#FFFFFF", secteur); }
                if (annonce != null && DateTime.Now > annonceFin) { annonce = null; if (!ouverte && !niveau && !cede) { Abreger(); Reposer(300); } }
                if (Minuteur) { var r = finMinuteur - DateTime.Now; if (r.TotalSeconds <= 0) { finMinuteur = DateTime.MinValue; System.Media.SystemSounds.Exclamation.Play(); Annoncer("minuteur", Tr._("Minuteur"), Tr._("Terminé"), "#FF9F0A", false); if (ouverte) { Remplir(); if (ile) Ajuster(240); } } else if (compte != null) compte.Text = Duree(r.Add(TimeSpan.FromSeconds(.9))); }
                if (ecoule != null && morceau != null && dureeMs > 0) Avancer(); if (ouverte && rafraichir != null) rafraichir(); if (Bt.Cherche && DateTime.Now > finRecherche) Bt.Chercher(false);
                if (tours % 15 == 0 && !(Barre.Cachee && !ouverte)) Ecouter();
            }
            catch (Exception e) { Journal.Noter("encoche", e); }
        }
        async void Ecouter()
        {
            try
            {
                var m = await Musique.Lire(false); if (ferme) return; string c = m == null ? null : m.Titre + "|" + m.Artiste + "|" + m.Joue; if (m != null) { dureeMs = m.Duree; positionMs = m.Position; luA = DateTime.Now; }
                if (c == cle) return; cle = c; if (m != null) m = await Musique.Lire(true) ?? m; if (ferme) return; bool etait = Musical; morceau = m; if (ouverte) { if (onglet == "accueil") Remplir(); } else if (annonce == null && !niveau && !cede) { Abreger(); if (!ile && Musical && !etait) Eclore(bref, 110, 180); Reposer(320); }
            }
            catch (Exception e) { Journal.Noter("encoche", e); }
        }

        // Vert : la camera filme. Orange : le micro ecoute. Windows previent a la seconde meme ; le nom de l'application s'affiche un instant.
        string vuCamera, vuMicro; readonly Dictionary<string, DateTime> dits = new Dictionary<string, DateTime>();
        void Voyants(bool annoncer)
        {
            if (ferme) return; string c = Capteurs.Camera, m = Capteurs.Micro; vert.Montrer(c != null, Ecart(0), true); orange.Montrer(m != null, Ecart(c != null ? 1 : 0), true); bool nc = c != null && c != vuCamera, nm = m != null && m != vuMicro; vuCamera = c; vuMicro = m; if (!annoncer || (!nc && !nm) || !nc && m.StartsWith("GlowUp")) return; // son propre micro : on vient de l'appeler, le point orange suffit
            string qui = nc ? c : m, k = (nc ? "c" : "m") + qui; DateTime d; if (dits.TryGetValue(k, out d) && (DateTime.Now - d).TotalSeconds < 60) return; dits[k] = DateTime.Now; Annoncer(nc ? "camera" : "micro", char.ToUpper(qui[0]) + qui.Substring(1), nc ? Tr._("Caméra") : Tr._("Micro"), nc ? "#30D158" : "#FF9F0A", false);
        }

        public void Annoncer(string signe, string gauche, string droit, string couleur, bool charge)
        {
            var g = new Grid(); var a = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(12, 0, 0, 1) }; if (signe != null) a.Children.Add(new Sym(signe, 14, Dessin.B(couleur == "#FFFFFF" ? "#FFFFFF" : couleur)) { Margin = new Thickness(0, 0, 6, 0) });
            var nom = new TextBlock { Text = gauche, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, FontFamily = Police.Texte, FontSize = TextElement.GetFontSize(racine), TextTrimming = TextTrimming.CharacterEllipsis }; double pris = signe != null ? 32 : 12; dite = L0 + 190; if (ile) { TextOptions.SetTextFormattingMode(nom, TextOptions.GetTextFormattingMode(racine)); /* mesure comme a l'ecran */ nom.Measure(new Size(double.PositiveInfinity, 40)); dite = Math.Min(L0 + 290, Math.Max(dite, 2 * Math.Ceiling(pris + nom.DesiredSize.Width + 10))); } nom.MaxWidth = dite / 2 - (ile ? pris + 8 : pris + 20); a.Children.Add(nom); var d = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 12, 1) };
            d.Children.Add(new TextBlock { Text = droit, Foreground = Dessin.B(couleur), FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center }); if (charge) d.Children.Add(new Sym("eclair", 12, Dessin.B(couleur)) { Margin = new Thickness(3, 0, 0, 0) });
            g.Children.Add(a); g.Children.Add(d); annonce = g; annonceFin = DateTime.Now.AddSeconds(3.2); if (!ouverte && !niveau && !cede) { Abreger(); Forme(Largeur, H0, 9, 4, 420, true); }
        }

        // --- volume et luminosite (Niveaux.cs) : le signe a gauche de la camera, la jauge a droite. Encoche ouverte : une ligne en bas. ---
        bool niveau; double nv; readonly SigneNiveau nSigne = new SigneNiveau(16, Brushes.Black); Jauge nJauge; string nNom = "hp"; bool nEteint; DispatcherTimer nFin;
        public void Niveau(string signe, double v, bool eteint)
        {
            if (ferme) return; bool neuf = !niveau; niveau = true; nNom = signe; nv = eteint ? 0 : v; nEteint = eteint; nSigne.Montrer(signe, v, eteint); if (essai) { Abreger(); return; }
            if (nFin == null) { nFin = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) }; nFin.Tick += delegate { nFin.Stop(); niveau = false; if (ferme) return; if (ouverte) { Remplir(); Ajuster(240); } else { Abreger(); Reposer(300); } }; } nFin.Stop(); nFin.Start();
            if (!neuf) { if (nJauge != null) nJauge.Aller(nv, true); return; } if (ouverte) { Remplir(); Ajuster(240); } else { Abreger(); Forme(Largeur, ile ? Haut : H0 + 1, 9, 4, ile ? 420 : 320, true); }
        }
        void Graduer(Panel ou, double l) { var p = nSigne.Parent as Panel; if (p != null) p.Children.Remove(nSigne); nJauge = new Jauge(l, 5, ile); nJauge.Aller(nv, false); ou.Children.Add(nSigne); ou.Children.Add(nJauge); }

        // --- encoche fermee : une aile de chaque cote de la camera ---
        void Abreger()
        {
            bref.Children.Clear(); ondes.Stop(); compte = null; jaugeTr = null; Buller(); if (ile) { Resumer(); return; } bref.Height = H0; bref.VerticalAlignment = VerticalAlignment.Top; bref.Width = Largeur; bref.HorizontalAlignment = HorizontalAlignment.Center; bref.IsHitTestVisible = false; if (niveau) { Graduer(bref, 64); nSigne.HorizontalAlignment = HorizontalAlignment.Left; nSigne.Margin = new Thickness(14, 0, 0, 0); nJauge.HorizontalAlignment = HorizontalAlignment.Right; nJauge.Margin = new Thickness(0, 0, 15, 0); bref.BeginAnimation(OpacityProperty, Ui.Anim(0, 1, 200)); return; } if (annonce != null) { bref.Children.Add(annonce); bref.BeginAnimation(OpacityProperty, Ui.Anim(0, 1, 260)); return; } if (Transfere) { Capsuler(); return; }
            if (morceau == null || !morceau.Joue || Sobre) return; var p = Pochette(17, 4.5); p.HorizontalAlignment = HorizontalAlignment.Left; p.VerticalAlignment = VerticalAlignment.Center; p.Margin = new Thickness(10, 0, 0, 1); bref.Children.Add(p); var s = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 11, 1), Height = 15 };
            for (int i = 0; i < 4; i++) { barres[i] = new Rectangle { Width = 2.4, Height = 14, RenderTransformOrigin = new Point(.5, .5), RenderTransform = new ScaleTransform(1, i == 1 ? .9 : i == 2 ? .55 : .4), RadiusX = 1.2, RadiusY = 1.2, Margin = new Thickness(0, 0, 1.8, 0), VerticalAlignment = VerticalAlignment.Center, Fill = Dessin.B("#30D158") }; s.Children.Add(barres[i]); } bref.Children.Add(s); if (!essai) ondes.Start();
        }
        Border Pochette(double t, double r)
        {
            var b = new Border { Width = t, Height = t, CornerRadius = new CornerRadius(r) }; if (morceau != null && morceau.Image != null) b.Background = new ImageBrush(morceau.Image) { Stretch = Stretch.UniformToFill }; else { b.Background = new LinearGradientBrush(Dessin.C("#FF5E7A"), Dessin.C("#B4359C"), 60); b.Child = new Sym("note", t * .5, Brushes.White); } return b;
        }
        static string Duree(TimeSpan t) { if (t < TimeSpan.Zero) t = TimeSpan.Zero; return t.TotalHours >= 1 ? (int)t.TotalHours + ":" + t.Minutes.ToString("00") + ":" + t.Seconds.ToString("00") : (int)t.TotalMinutes + ":" + t.Seconds.ToString("00"); }

        // --- encoche ouverte ---
        void Remplir()
        {
            ouvert.Children.Clear(); ouvert.Clip = null; compte = null; if (ile) ondes.Stop(); mPochette = null; ecoule = reste = null; avancee = null; rafraichir = null; rang = null; ouvert.Width = LO * Z; ouvert.Height = HO * Z; ouvert.HorizontalAlignment = HorizontalAlignment.Center; ouvert.VerticalAlignment = VerticalAlignment.Top; var c = new Canvas { Width = LO, Height = HO }; if (Z != 1) { c.LayoutTransform = new ScaleTransform(Z, Z); TextOptions.SetTextFormattingMode(c, TextFormattingMode.Ideal); } ouvert.Children.Add(c); if (ile)
            {
                if (semees) Marquer(); if (onglet == "minuteur") Rebours(c); else if (onglet == "etagere") Etagere(Poser(c, new Canvas { Width = LO, Height = HO }, 0, 8)); else if (onglet == "bluetooth") Appareils(Poser(c, new Canvas { Width = LO, Height = HO }, 0, -17)); else if (onglet == "iphone") Telephone(c); else if (onglet == "arrivee") Reception(c); else if (onglet == "avis") Notifier(c); else if (morceau == null) Aujourdhui(c); else Lecteur(c); if (niveau) Jauger(c); return;
            }
            double x = 14; foreach (var o in new[] { "accueil", "etagere", "iphone", "bluetooth" }) { string n = o; if (n == "bluetooth" && !AvecBt || n == "iphone" && !Pont.Actif) continue; var b = Pastille(n == "accueil" ? "maison" : n == "etagere" ? "plateau" : n == "iphone" ? "telephone" : "bluetooth", n == "bluetooth" ? 13 : 14, onglet == n); b.ToolTip = n == "accueil" ? Tr._("Accueil") : n == "etagere" ? Tr._("Étagère") : n == "iphone" ? "iPhone" : "Bluetooth"; b.MouseLeftButtonUp += delegate { Aller(n); }; Poser(c, b, x, 5); x += 31; }
            if (etagere.Count > 0) Poser(c, new Border { Background = Dessin.B("#0A84FF"), CornerRadius = new CornerRadius(7), MinWidth = 14, Height = 14, Child = new TextBlock { Text = etagere.Count.ToString(), FontSize = 9.5, FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Center, Margin = new Thickness(3, 0, 3, 0) }, IsHitTestVisible = false }, 66, 1);
            var bat = new StackPanel { Orientation = Orientation.Horizontal, Width = 104, FlowDirection = FlowDirection.RightToLeft }; bat.Children.Add(Pile(Charge, Secteur)); bat.Children.Add(new TextBlock { Text = Tr.Pour(Charge), FontSize = 11.5, FontWeight = FontWeights.Medium, Padding = new Thickness(0, 0, 6, 0), FlowDirection = FlowDirection.LeftToRight, VerticalAlignment = VerticalAlignment.Center });
            var plus = Pastille("options", 13, false); plus.Width = 24; plus.ToolTip = Tr._("Régler l’encoche"); plus.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { var q = plus.PointToScreen(new Point(0, plus.ActualHeight + 4)); Choisir(q.X, q.Y); e.Handled = true; }; plus.Margin = new Thickness(6, 0, 0, 0); bat.Children.Add(plus); Poser(c, bat, LO - 120, 5);
            if (onglet == "etagere") Etagere(c); else if (onglet == "bluetooth") Appareils(c); else if (onglet == "iphone") Telephone(Poser(c, new Canvas { Width = LO, Height = HO }, 0, 20)); else if (onglet == "arrivee") Reception(Poser(c, new Canvas { Width = LO, Height = HO }, 0, 22)); else if (onglet == "avis") Notifier(Poser(c, new Canvas { Width = LO, Height = HO }, 0, 22)); else Accueil(c);
            if (niveau) Jauger(c);
        }
        void Jauger(Canvas c) { Graduer(c, LO - 66); nSigne.Margin = nJauge.Margin = new Thickness(0); Canvas.SetLeft(nSigne, 20); Canvas.SetTop(nSigne, HB - 1); Canvas.SetLeft(nJauge, 46); Canvas.SetTop(nJauge, HB + 4.5); }
        static Border Pastille(string signe, double t, bool actif) { var b = new Border { Width = 28, Height = 20, CornerRadius = new CornerRadius(10), Background = actif ? Dessin.B("#2EFFFFFF") : Brushes.Transparent, Child = new Sym(signe, t, actif ? Brushes.White : Dessin.B("#99FFFFFF")) }; Ui.Reagir(b, 1.08); return b; }
        internal static FrameworkElement Pile(int n, bool charge)
        {
            var g = new Grid { Width = 25, Height = 12, VerticalAlignment = VerticalAlignment.Center, FlowDirection = FlowDirection.LeftToRight }; g.Children.Add(new Border { Width = 22, HorizontalAlignment = HorizontalAlignment.Left, BorderBrush = Dessin.B("#80FFFFFF"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(3.6), Padding = new Thickness(1), Child = new Border { Width = Math.Max(2, 18 * n / 100.0), HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(1.8), Background = Dessin.B(charge ? "#30D158" : n <= 20 ? "#FF453A" : "#FFFFFF") } });
            g.Children.Add(new Border { Width = 1.8, Height = 4.2, CornerRadius = new CornerRadius(0, 1.4, 1.4, 0), Background = Dessin.B("#80FFFFFF"), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center }); return g;
        }
        static T Poser<T>(Canvas c, T e, double x, double y) where T : UIElement { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); c.Children.Add(e); return e; }
        static TextBlock Mot(string t, double s, FontWeight p, string couleur, double l) { var b = new TextBlock { Text = t, FontSize = s, FontWeight = p, Foreground = Dessin.B(couleur), TextTrimming = TextTrimming.CharacterEllipsis }; if (l > 0) b.Width = l; return b; }

        void Accueil(Canvas c)
        {
            double y = Volet && !Rangee ? 14 : 0; const double T = 102, W = 188; piste = W; var po = Pochette(72, 12); Poser(c, po, 18, 34 + y); if (morceau != null && morceau.Source != null) { po.Cursor = Cursors.Hand; Ui.Grossir(po, po, 1.05); po.MouseLeftButtonUp += delegate { Barre.Ouvrir("explorer.exe", "shell:AppsFolder\\" + morceau.Source); }; }
            if (morceau == null) { Poser(c, Mot(Tr._("Rien en lecture"), 13.5, FontWeights.SemiBold, "#FFFFFF", 0), T, 42 + y); var i = Mot(Tr._("Lance un morceau ou une vidéo : les commandes s’affichent ici."), 11, FontWeights.Normal, "#8EFFFFFF", W); i.TextWrapping = TextWrapping.Wrap; Poser(c, i, T, 62 + y); }
            else
            {
                bool mots = Chante; Poser(c, Mot(morceau.Titre, 13.5, FontWeights.SemiBold, "#FFFFFF", W), T, (mots ? 26 : 33) + y); Poser(c, Mot(morceau.Artiste, mots ? 11.5 : 12, FontWeights.Normal, "#99FFFFFF", W), T, (mots ? 42 : 51) + y); if (mots) Chanter(c, T, 55 + y, W, 12);
                if (dureeMs > 0) { Poser(c, new Border { Width = W, Height = 4, CornerRadius = new CornerRadius(2), Background = Dessin.B("#33FFFFFF") }, T, 73 + y); avancee = Poser(c, new Border { Width = 0, Height = 4, CornerRadius = new CornerRadius(2), Background = Dessin.B("#E6FFFFFF") }, T, 73 + y); ecoule = Poser(c, Mot("", 9.5, FontWeights.Medium, "#80FFFFFF", 40), T, 80 + y); reste = Poser(c, Mot("", 9.5, FontWeights.Medium, "#80FFFFFF", 40), T + W - 40, 80 + y); reste.TextAlignment = TextAlignment.Right; Avancer(); }
                double x = T + 38; foreach (var q in new[] { "recul", morceau.Joue ? "pause" : "lecture", "avance" }) { string k = q; bool m = q == "pause" || q == "lecture"; var b = new Border { Width = 36, Height = 28, CornerRadius = new CornerRadius(10), Background = Brushes.Transparent, Child = new Sym(q, m ? 22 : 18, Brushes.White) }; b.MouseEnter += delegate { b.Background = Dessin.B("#1FFFFFFF"); }; b.MouseLeave += delegate { b.Background = Brushes.Transparent; }; Ui.Grossir(b, (FrameworkElement)b.Child, 1.15); b.MouseLeftButtonUp += async delegate { try { if (m) ((Sym)b.Child).Nom = morceau.Joue ? "lecture" : "pause"; await Musique.Agir(k); await Task.Delay(260); Ecouter(); } catch (Exception e) { Journal.Noter("encoche", e); } }; Poser(c, b, x, 82 + y); x += 38; }
            }
            if (Rangee) { rang = Poser(c, new StackPanel { Orientation = Orientation.Horizontal, Height = 26 }, 16, 119); RemplirRang(); } if (!Volet) return;
            Poser(c, new Rectangle { Width = 1, Height = 106, Fill = Dessin.B("#22FFFFFF") }, 306, 36); var v = Poser(c, new Canvas { Width = 146, Height = 110 }, 321, 35); if (droite == "meteo") Meteo(v); else if (droite == "minuteur") Sablier(v); else if (droite == "systeme") Systeme(v); else if (droite == "raccourcis") Raccourcis(v); else Calendrier(v);
        }
        static Border Puce(string t, double l) { var b = new Border { Height = 24, CornerRadius = new CornerRadius(12), Background = Dessin.B("#24FFFFFF"), Child = new TextBlock { Text = t, FontSize = 11, FontWeight = FontWeights.Medium, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(l > 0 ? 0 : 12, 0, l > 0 ? 0 : 12, 0) } }; if (l > 0) b.Width = l; b.MouseEnter += delegate { b.Background = Dessin.B("#3DFFFFFF"); }; b.MouseLeave += delegate { b.Background = Dessin.B("#24FFFFFF"); }; return b; }
        void Avancer() { double p = positionMs + (morceau.Joue ? (DateTime.Now - luA).TotalMilliseconds : 0); p = Math.Max(0, Math.Min(dureeMs, p)); avancee.Width = Math.Max(4, piste * p / dureeMs); ecoule.Text = Duree(TimeSpan.FromMilliseconds(p)); reste.Text = "−" + Duree(TimeSpan.FromMilliseconds(dureeMs - p)); }

        // L'etagere : on y depose des fichiers le temps de changer de fenetre, puis on les fait glisser ailleurs. Rien n'est copie ni deplace.
        void Etagere(Canvas c)
        {
            double w = LO - 36; if (ile) Poser(c, Mot(Tr._("Étagère"), 13.5, FontWeights.SemiBold, "#FFFFFF", 0), 18, 8); etagere.RemoveAll(f => !File.Exists(f) && !Directory.Exists(f)); Poser(c, new Rectangle { Width = w, Height = 104, RadiusX = 14, RadiusY = 14, Stroke = Dessin.B("#40FFFFFF"), StrokeThickness = 1.4, StrokeDashArray = new DoubleCollection(new double[] { 4, 4 }), Fill = Dessin.B("#0DFFFFFF") }, 18, 34);
            if (etagere.Count == 0) { var s = new StackPanel { Width = w }; s.Children.Add(new Sym("plateau", 28, Dessin.B("#B0FFFFFF"))); var a = Mot(Tr._("Dépose des fichiers ici"), 13, FontWeights.SemiBold, "#FFFFFF", 0); a.TextAlignment = TextAlignment.Center; a.Margin = new Thickness(0, 5, 0, 2); s.Children.Add(a); var b = Mot(Tr._("Ils t’attendent, puis tu les fais glisser où tu veux."), 11, FontWeights.Normal, "#8EFFFFFF", 0); b.TextAlignment = TextAlignment.Center; s.Children.Add(b); Poser(c, s, 18, 50); return; }
            var l = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 0, 8, 0) }; foreach (var x in etagere) { string f = x; l.Children.Add(Vignette(f)); } Poser(c, new ScrollViewer { Content = l, Width = w - 12, Height = 100, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, PanningMode = PanningMode.HorizontalOnly }, 24, 36);
            var v = Puce(Tr._("Vider"), 48); v.Height = 20; v.MouseLeftButtonUp += delegate { etagere.Clear(); Remplir(); }; double vx = ile ? LO - 66 : 81 + (AvecBt ? 31 : 0) + (Pont.Actif ? 31 : 0); Poser(c, v, vx, ile ? 7 : 5); if (!Joignable) return; var i = Puce(Tr._("Vers l’iPhone"), 88); i.Height = 20; i.MouseLeftButtonUp += delegate { Expedier(etagere.ToList()); }; Poser(c, i, ile ? vx - 94 : vx + 54, ile ? 7 : 5);
        }
        FrameworkElement Vignette(string f)
        {
            var im = new Image { Width = 50, Height = 50, Stretch = Stretch.Uniform }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); var s = new StackPanel { Width = 80, Margin = new Thickness(0, 10, 0, 0), Background = Brushes.Transparent }; s.Children.Add(im); s.Children.Add(new TextBlock { Text = System.IO.Path.GetFileName(f), FontSize = 11, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(4, 5, 4, 0) });
            Task.Run(delegate { return Applis.Miniature(f, 112); }).ContinueWith(t => Dispatcher.BeginInvoke(new Action(delegate { if (!t.IsFaulted) im.Source = t.Result; }))); Point p = new Point(); s.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { p = e.GetPosition(s); if (e.ClickCount == 2) Barre.Ouvrir(f); };
            s.MouseMove += delegate(object o, MouseEventArgs e) { if (e.LeftButton != MouseButtonState.Pressed || tire || (e.GetPosition(s) - p).Length < 6) return; tire = true; try { var l = new StringCollection(); l.Add(f); var d = new DataObject(); d.SetFileDropList(l); if (DragDrop.DoDragDrop(s, d, DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link) != DragDropEffects.None) etagere.Remove(f); } finally { tire = false; Remplir(); depart.Start(); } };
            s.MouseRightButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; var q = e.GetPosition(this); MenuVerre.Ouvrir(Left + q.X, Top + q.Y, new[] { Article.De(Tr._("Ouvrir"), delegate { Barre.Ouvrir(f); }), Article.De(Tr._("Afficher dans l’Explorateur"), delegate { Barre.Ouvrir("explorer.exe", "/select,\"" + f + "\""); }), Article.De(Tr._("Envoyer à l’iPhone"), delegate { Expedier(new[] { f }); }), Article.Sep, Article.De(Tr._("Retirer de l’étagère"), delegate { etagere.Remove(f); if (ouverte) Remplir(); }) }, false, null); }; return s;
        }

        // Tous les etats sur une image, sans rien ouvrir a l'ecran (appareils et morceau inventes) : GlowUp.exe --apercu-encoche fichier.png [ilot]
        public static void Demontrer(string f, bool ilot)
        {
            Reglages.Provisoire("encocheforme", ilot ? "ilot" : "encoche");
            Bt.Exemple(); onde = true; Reglages.Provisoire("ville", "Paris;48.8534;2.3488"); int W = 1366, H = ilot ? 2480 : 2420; var g = new Canvas { Width = W, Height = H, Background = Dessin.B("#5A6FC8") }; double yg = 0, yd = 0;
            Action<bool, Action<Encoche>> ajoute = delegate(bool adroite, Action<Encoche> a)
            {
                var e = new Encoche(true); a(e); e.Content = null; bool o = e.ouverte; e.Fixer(o ? e.LO * e.Z : e.Largeur, o ? e.HO * e.Z : e.Haut); if (o && !e.ile) { e.forme.R = 24; e.forme.E = 8; } if (e.fleche != null) e.fleche.Visibility = Visibility.Collapsed; e.ouvert.BeginAnimation(OpacityProperty, null); e.ouvert.Opacity = o ? 1 : 0; e.ouvert.RenderTransform = Transform.Identity; e.bref.BeginAnimation(OpacityProperty, null); e.bref.Opacity = o ? 0 : 1;
                e.racine.Width = 640; double hh = e.T0 + (o ? e.HO * e.Z : e.Haut); e.racine.Height = hh + (o || e.niveau ? 34 : 9); TextElement.SetFontFamily(e.racine, Police.Texte); Canvas.SetLeft(e.racine, adroite ? 704 : 22); Canvas.SetTop(e.racine, adroite ? yd : yg); g.Children.Add(e.racine); if (o && e.ile) { hh += e.Calibre + Jour; e.racine.Height = hh + 34; } double pas = o || (e.ile && e.niveau) ? hh + 16 : 38; if (adroite) yd += pas; else yg += pas;
            };
            var m = new Morceau { Titre = "Aurora", Artiste = "GlowUp", Joue = true, Duree = 214000, Position = 83000 }; Action<Encoche> joue = e => { e.morceau = m; e.dureeMs = m.Duree; e.positionMs = m.Position; e.luA = DateTime.Now; };
            if (ilot) { DemontrerIle(ajoute, joue); Dessin.Png(Dessin.Rendu(g, W, H), f); return; }
            ajoute(false, delegate(Encoche e) { e.vert.Montrer(true, 15, false); }); ajoute(false, delegate(Encoche e) { e.orange.Montrer(true, 15, false); joue(e); e.Abreger(); }); ajoute(false, delegate(Encoche e) { e.Annoncer(null, Tr._("En charge"), Tr.Pour(86), "#30D158", true); }); ajoute(false, delegate(Encoche e) { e.Annoncer("camera", "Zoom", Tr._("Caméra"), "#30D158", false); e.vert.Montrer(true, 15, false); e.orange.Montrer(true, 26, false); });
            ajoute(true, delegate(Encoche e) { e.Annoncer("ecouteurs", "Aurora Buds", Tr.Pour(80), "#30D158", false); }); ajoute(true, delegate(Encoche e) { e.dureeMinuteur = 600; e.finMinuteur = DateTime.Now.AddMinutes(4.7); e.Abreger(); }); ajoute(false, delegate(Encoche e) { joue(e); e.dureeMinuteur = 900; e.finMinuteur = DateTime.Now.AddMinutes(12.2); e.Abreger(); }); ajoute(true, delegate(Encoche e) { e.L0 = 118; }); ajoute(false, delegate(Encoche e) { e.L0 = 118; e.Niveau("hp", .62, false); }); ajoute(false, delegate(Encoche e) { e.L0 = 118; e.Niveau("hp", .25, true); }); ajoute(true, delegate(Encoche e) { e.Niveau("soleil", .8, false); }); ajoute(true, delegate(Encoche e) { e.Niveau("ecouteurs", .4, false); }); ajoute(true, delegate(Encoche e) { e.L0 = 168; });
            foreach (var v in new[] { "calendrier", "meteo", "minuteur", "rien" }) { string d = v; ajoute(false, delegate(Encoche e) { joue(e); e.droite = d; e.Ouvrir("accueil"); }); }
            ajoute(true, delegate(Encoche e) { joue(e); e.droite = "systeme"; e.Ouvrir("accueil"); }); ajoute(true, delegate(Encoche e) { e.droite = "raccourcis"; e.Ouvrir("accueil"); }); ajoute(true, delegate(Encoche e) { e.droite = "minuteur"; joue(e); e.dureeMinuteur = 900; e.finMinuteur = DateTime.Now.AddMinutes(12); e.Ouvrir("accueil"); }); ajoute(true, delegate(Encoche e) { e.Ouvrir("bluetooth"); }); ajoute(false, delegate(Encoche e) { e.niveau = true; e.nv = .55; e.nSigne.Montrer("hp", .55, false); joue(e); e.droite = "rien"; e.Ouvrir("accueil"); }); ajoute(false, delegate(Encoche e) { e.Ouvrir("etagere"); }); DemontrerPont(ajoute); DemontrerAvis(ajoute);
            Dessin.Png(Dessin.Rendu(g, W, H), f);
        }
    }
}
