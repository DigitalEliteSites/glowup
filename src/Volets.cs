// GlowUp, encoche ouverte : le volet de droite (calendrier, meteo, minuteur, Mon PC, raccourcis) et le Bluetooth, sans passer par les Reglages. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Path = System.Windows.Shapes.Path;

namespace GlowUp
{
    // La petite roue qui tourne pendant une connexion.
    class Rouet : FrameworkElement
    {
        public Rouet(double t)
        {
            Width = Height = t; IsHitTestVisible = false; VerticalAlignment = VerticalAlignment.Center; HorizontalAlignment = HorizontalAlignment.Center; var r = new RotateTransform(0, t / 2, t / 2); RenderTransform = r;
            var a = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever, Duration = TimeSpan.FromMilliseconds(960) }; for (int i = 0; i < 8; i++) a.KeyFrames.Add(new DiscreteDoubleKeyFrame(i * 45, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(i * 120)))); Timeline.SetDesiredFrameRate(a, 12); r.BeginAnimation(RotateTransform.AngleProperty, a);
        }
        protected override void OnRender(DrawingContext d)
        {
            double t = Width / 2; for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4; var p = new Pen(new SolidColorBrush(Color.FromArgb((byte)(40 + 26 * i), 255, 255, 255)), t * .22) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }; d.DrawLine(p, new Point(t + Math.Sin(a) * t * .5, t - Math.Cos(a) * t * .5), new Point(t + Math.Sin(a) * t * .9, t - Math.Cos(a) * t * .9)); }
        }
    }

    partial class Encoche
    {
        // ---------- volet de droite : 146 x 110 ----------
        void Calendrier(Canvas v)
        {
            var f = Tr.C; var j = DateTime.Now; var t = new StackPanel { Orientation = Orientation.Horizontal }; t.Children.Add(Mot(f.TextInfo.ToTitleCase(j.ToString("MMMM", f)), 13, FontWeights.SemiBold, "#FFFFFF", 0)); var an = Mot(j.ToString("yyyy"), 13, FontWeights.Normal, "#80FFFFFF", 0); an.Margin = new Thickness(6, 0, 0, 0); t.Children.Add(an); Poser(v, t, 0, 0);
            for (int k = -2; k <= 2; k++)
            {
                var d = j.AddDays(k); double x = 12 + (k + 2) * 30; var l = Mot(d.ToString("ddd", f).Substring(0, 1).ToUpper(), 9.5, FontWeights.SemiBold, k == 0 ? "#FF453A" : "#80FFFFFF", 26); l.TextAlignment = TextAlignment.Center; Poser(v, l, x - 13, 23); if (k == 0) Poser(v, new Ellipse { Width = 24, Height = 24, Fill = Dessin.B("#FF453A") }, x - 12, 36.5);
                var n = Mot(d.Day.ToString(), 12.5, k == 0 ? FontWeights.SemiBold : FontWeights.Normal, k == 0 ? "#FFFFFF" : k > 0 ? "#E0FFFFFF" : "#80FFFFFF", 26); n.TextAlignment = TextAlignment.Center; Poser(v, n, x - 13, 40.5);
            }
            if (Minuteur) { Poser(v, new Sym("minuteur", 16, Dessin.B("#FF9F0A")), 0, 88); compte = Poser(v, new Compteur(16, FontWeights.SemiBold, Dessin.B("#FF9F0A"), Police.Texte, Duree(finMinuteur - DateTime.Now)), 22, 85); var s = Puce(Tr._("Arrêter"), 56); s.MouseLeftButtonUp += delegate { Partir(0); }; Poser(v, s, 89, 84); }
            else { Poser(v, new Sym("minuteur", 15, Dessin.B("#99FFFFFF")), 0, 88.5); double x = 21; foreach (int m in new[] { 5, 15, 25 }) { int n = m; var b = Puce(m + "′", 38); b.ToolTip = m + Tr._(" min"); b.MouseLeftButtonUp += delegate { Partir(n); }; Poser(v, b, x, 84); x += 43; } }
        }
        

        void Meteo(Canvas v)
        {
            var r = WMeteo.Resume(essai ? null : Dispatcher, delegate { if (ouverte && onglet == "accueil") Remplir(); }); Poser(v, Mot(r[0], 12.5, FontWeights.SemiBold, "#FFFFFF", 112), 0, 0); if (r[1] == null) { Poser(v, Mot(Tr._("Chargement…"), 11.5, FontWeights.Normal, "#8EFFFFFF", 0), 0, 24); return; }
            Poser(v, new Astre(r[2], 28), 116, -3); var g = Mot(r[1], 38, FontWeights.Light, "#FFFFFF", 0); g.FontFamily = Police.Titre; Poser(v, g, -2, 15); var c = Mot(r[3], 11.5, FontWeights.SemiBold, "#E6FFFFFF", 146); Poser(v, c, 0, 67); Poser(v, Mot(Tr._("Max ") + r[4] + Tr._("  Min ") + r[5], 11.5, FontWeights.Medium, "#99FFFFFF", 146), 0, 84);
        }

        // Un vrai minuteur : on choisit une duree, l'anneau se vide.
        void Sablier(Canvas v)
        {
            if (!Minuteur)
            {
                var lu = Mot(Derniere + ":00", 24, FontWeights.Normal, "#FF9F0A", 76); lu.FontFamily = Police.Titre; lu.TextAlignment = TextAlignment.Right; Poser(v, lu, 70, 71); var regle = new Reglette(146, Derniere) { Change = delegate(int m) { lu.Text = m + ":00"; } }; Poser(v, regle, 0, 14); Poser(v, Depart(regle, 72, 27, 11.5), 0, 73); return;
            }
            const double D = 78, E = 6; var anneau = Anneau(v, 34, 0, D, E, "#FF9F0A"); compte = new Compteur(17, FontWeights.SemiBold, Brushes.White, Police.Texte, Duree(finMinuteur - DateTime.Now)) { HorizontalAlignment = HorizontalAlignment.Center }; Poser(v, new Grid { Width = D, Children = { compte } }, 34, 28); Action tourner = delegate { Arc(anneau, 34, 0, D, E, dureeMinuteur <= 0 ? 1 : (finMinuteur - DateTime.Now).TotalSeconds / dureeMinuteur); }; rafraichir = tourner; tourner();
            var s = Puce(Tr._("Arrêter"), 70); s.Height = 22; s.MouseLeftButtonUp += delegate { Partir(0); }; Poser(v, s, 0, 86); var p = Puce(Tr._("+ 1 min"), 70); p.Height = 22; p.MouseLeftButtonUp += delegate { finMinuteur = finMinuteur.AddMinutes(1); dureeMinuteur = Math.Max(dureeMinuteur, (finMinuteur - DateTime.Now).TotalSeconds); Remplir(); }; Poser(v, p, 76, 86);
        }
        static Path Anneau(Canvas v, double x, double y, double d, double e, string couleur)
        {
            Poser(v, new Ellipse { Width = d, Height = d, Stroke = Dessin.B("#2EFFFFFF"), StrokeThickness = e }, x, y); var p = new Path { Stroke = Dessin.B(couleur), StrokeThickness = e, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, IsHitTestVisible = false }; v.Children.Add(p); return p;
        }
        static void Arc(Path p, double x, double y, double d, double e, double part)
        {
            if (part <= .002) { p.Data = null; return; } double a = Math.Min(.9999, part) * 2 * Math.PI, r = (d - e) / 2, cx = x + d / 2, cy = y + d / 2; var g = new StreamGeometry(); using (var s = g.Open()) { s.BeginFigure(new Point(cx, cy - r), false, false); s.ArcTo(new Point(cx + r * Math.Sin(a), cy - r * Math.Cos(a)), new Size(r, r), 0, a > Math.PI, SweepDirection.Clockwise, true, true); } g.Freeze(); p.Data = g;
        }

        void Systeme(Canvas v)
        {
            Poser(v, new Sym("portable", 16, Dessin.B("#B3FFFFFF")), 0, 0); Poser(v, Mot(Tr._("Mon PC"), 13, FontWeights.SemiBold, "#FFFFFF", 0), 22, 0); string[] nom = { Tr._("Processeur"), Tr._("Mémoire"), Tr._("Disque") }, couleur = { "#0A84FF", "#30D158", "#FF9F0A" }; var jauge = new Border[3]; var part = new TextBlock[3]; double disque = 0;
            try { var d = new DriveInfo(System.IO.Path.GetPathRoot(Environment.SystemDirectory)); disque = 1 - (double)d.AvailableFreeSpace / d.TotalSize; } catch (IOException e) { Journal.Noter("disque", e.Message); }
            for (int i = 0; i < 3; i++) { double y = 25 + i * 29; Poser(v, Mot(nom[i], 11, FontWeights.Medium, "#CCFFFFFF", 0), 0, y); part[i] = Poser(v, Mot("", 11, FontWeights.SemiBold, "#99FFFFFF", 60), 86, y); part[i].TextAlignment = TextAlignment.Right; Poser(v, new Border { Width = 146, Height = 5, CornerRadius = new CornerRadius(2.5), Background = Dessin.B("#2EFFFFFF") }, 0, y + 17); jauge[i] = Poser(v, new Border { Width = 5, Height = 5, CornerRadius = new CornerRadius(2.5), Background = Dessin.B(couleur[i]) }, 0, y + 17); }
            Action mesurer = delegate { double[] p = { essai ? .18 : Materiel.Processeur(), Materiel.Memoire(), disque }; for (int i = 0; i < 3; i++) { part[i].Text = Tr.Pour((int)Math.Round(p[i] * 100)); jauge[i].Width = Math.Max(5, 146 * p[i]); jauge[i].Background = Dessin.B(p[i] >= .9 ? "#FF453A" : couleur[i]); } }; rafraichir = mesurer; mesurer();
        }

        // Les six premieres commandes du Centre de controle : les memes choix aux deux endroits.
        void Raccourcis(Canvas v)
        {
            int i = 0; foreach (var x in Centre.Choisies.Take(6))
            {
                var k = x; bool actif = k.Actif != null && k.Actif(); var b = new Border { Width = 42, Height = 42, CornerRadius = new CornerRadius(21), Background = Dessin.B(actif ? "#F2FFFFFF" : "#26FFFFFF"), Child = new Sym(k.Signe, 20, actif ? Brushes.Black : Brushes.White), ToolTip = k.Nom }; Ui.Grossir(b, (FrameworkElement)b.Child, 1.14); b.MouseEnter += delegate { if (!actif) b.Background = Dessin.B("#40FFFFFF"); }; b.MouseLeave += delegate { if (!actif) b.Background = Dessin.B("#26FFFFFF"); };
                b.MouseLeftButtonUp += delegate { try { k.Agir(); } catch (Exception e) { Journal.Noter("encoche", e); } if (k.Reste) Remplir(); else Fermer(); }; Poser(v, b, i % 3 * 51, 4 + i / 3 * 54); i++;
            }
        }

        // ---------- Bluetooth ----------
        static bool? onde; // null : ce PC n'a pas de Bluetooth (ou on ne le sait pas encore)
        static bool AvecBt { get { return onde != null; } } bool Rangee { get { return ligne && (ile ? Bt.Utiles.Count > 0 : AvecBt); } } // l'ilot n'ouvre cette rangee que s'il y a quelque chose a y mettre
        StackPanel rang; DateTime finRecherche; DispatcherTimer attente; Demande demande;
        class Demande { public string Code; public bool Oui; public readonly ManualResetEventSlim Fini = new ManualResetEventSlim(); }

        void Lancer() { if (essai) return; Bt.Brancher(false); Actualiser(); }
        async void Actualiser()
        {
            if (essai) return; try { bool? avant = onde; onde = (await Ondes.Lire())["Bluetooth"]; if (ferme) return; if (onde == true) { if (ligne || onglet == "bluetooth") Bt.Suivre(); await Bt.Piles(); } if (!ouverte || ferme) return; if (avant != onde) { Remplir(); Ajuster(240); } else AppareilsChanges(); } catch (Exception e) { Journal.Noter("bluetooth", e.Message); }
        }
        // Plusieurs changements d'affilee ne redessinent qu'une fois.
        void AppareilsChanges()
        {
            if (!ouverte || ferme || attente != null) return; attente = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) }; attente.Tick += delegate { attente.Stop(); attente = null; if (!ouverte || ferme) return; if (onglet == "bluetooth" || (ile && onglet == "accueil" && Rangee != (rang != null))) { Remplir(); Ajuster(200); } else { RemplirRang(); if (semees) Marquer(); } Oublier(); }; attente.Start();
        }
        // « Introuvable » s'affiche quelques secondes, puis l'appareil redevient cliquable comme avant.
        bool oubli; void Oublier() { if (oubli || !Bt.Liste.Any(a => a.Souci != null)) return; oubli = true; var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) }; t.Tick += delegate { t.Stop(); oubli = false; foreach (var a in Bt.Liste) if (!a.EnCours) a.Souci = null; AppareilsChanges(); }; t.Start(); }
        void AppareilBascule(Bt.Appareil a) { if (ferme || (!a.Son && !a.Saisie)) return; if (a.Connecte && CarteEcouteurs.Voulue(a)) { CarteEcouteurs.Montrer(a); return; } if (!a.Connecte) CarteEcouteurs.Ranger(a); Annoncer(a.Signe, a.Nom, a.Fil ? (a.Connecte ? Tr._("Branchée") : Tr._("Débranchée")) : a.Connecte ? (a.Pile >= 0 ? Tr.Pour(a.Pile) : Tr._("Connecté")) : Tr._("Déconnecté"), a.Connecte ? "#30D158" : "#B3FFFFFF", false); }
        async void Allumer(bool oui) { try { if (await Ondes.Regler("Bluetooth", oui)) onde = oui; } catch (Exception e) { Journal.Noter("bluetooth", e.Message); } if (ouverte) { Remplir(); Ajuster(240); } Actualiser(); }
        // La reponse s'affiche dans l'encoche, meme refermee ; une connexion reussie, elle, s'annonce toute seule.
        static async void Basculer(Bt.Appareil a)
        {
            try { var t = Bt.Basculer(a); Dire(a, "#B3FFFFFF"); if (!await t) Dire(a, "#FF6961"); } catch (Exception e) { Journal.Noter("bluetooth", e); }
        }
        static void Dire(Bt.Appareil a, string couleur) { if (CarteEcouteurs.Active(a) || a.EnCours && !a.Connecte && CarteEcouteurs.Voulue(a)) return; var m = Moi; if (m != null && !m.ouverte && !m.ferme) m.Annoncer(a.Signe, a.Nom, Etat(a), couleur, false); }
        // La meme liste depuis le Centre de controle.
        public static IEnumerable<Article> MenuBluetooth()
        {
            yield return Article.Entete("Bluetooth"); var l = Montres; if (l.Count == 0) yield return Article.Info(Bt.Pret ? Tr._("Aucun appareil pour l’instant.") : Tr._("Lecture des appareils…"));
            foreach (var x in l.Take(12)) { var a = x; string t = a.Nom.Replace('\t', ' ') + (a.Connecte && a.Pile >= 0 ? "\t" + Tr.Pour(a.Pile) : ""); if (a.Son) yield return Article.Choix(t, a.Connecte, delegate { Basculer(a); }); else { var i = Article.Info(t); i.Coche = a.Connecte; yield return i; } }
            yield return Article.Sep; if (Moi != null) yield return Article.De(Tr._("Ajouter un appareil…"), delegate { if (Moi != null) { Moi.Chercher(true); Moi.Ouvrir("bluetooth"); } }); yield return Article.De(Tr._("Réglages Bluetooth…"), delegate { Preferences.Ouvrir("bluetooth"); });
        }
        public static void Chercher() { if (Moi == null) { Preferences.Ouvrir("bluetooth"); return; } Moi.Chercher(true); Moi.Ouvrir("bluetooth"); }
        public static void Reponter() { Pont.Lancer(); if (Moi != null) Moi.Abreger(); }
        void Chercher(bool oui) { finRecherche = DateTime.Now.AddSeconds(60); Bt.Chercher(oui); onglet = "bluetooth"; defile = 0; if (!ouverte) return; Remplir(); Ajuster(240); }

        // Sous la musique : ce qui est connecte, et rien d'autre. Un clic deconnecte ; le rond bleu ouvre la liste de tous les appareils.
        void RemplirRang()
        {
            if (rang == null) return; rang.Children.Clear(); if (ile) { Atteler(); return; } bool on = onde == true; var b = new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Background = Dessin.B(on ? "#0A84FF" : "#2EFFFFFF"), Child = new Sym("bluetooth", 14, Brushes.White), Margin = new Thickness(0, 0, 6, 0), ToolTip = Tr._("Tous les appareils Bluetooth") }; Ui.Grossir(b, (FrameworkElement)b.Child, 1.12); b.MouseLeftButtonUp += delegate { Aller("bluetooth"); }; rang.Children.Add(b);
            Action<string, Action> puce = delegate(string t, Action a) { var p = Puce(t, 0); p.Height = 26; p.CornerRadius = new CornerRadius(13); p.MouseLeftButtonUp += delegate { a(); }; rang.Children.Add(p); }; if (!on) { puce(Tr._("Activer le Bluetooth"), delegate { Allumer(true); }); if (Bt.Fils.Count > 0) rang.Children.Add(Etiquette(Bt.Fils[0], 106)); return; }
            var l = Bt.Utiles; if (l.Count == 0) { puce(Tr._("Connecter un appareil…"), delegate { Aller("bluetooth"); }); return; } if (l.Count == 1) { rang.Children.Add(Etiquette(l[0], 200)); return; } double k = ile ? .8 : 1; bool a0 = l[0].Connecte && l[0].Pile >= 0, a1 = l[1].Connecte && l[1].Pile >= 0; rang.Children.Add(Etiquette(l[0], k * (a0 == a1 ? 121 : a0 ? 136 : 106))); rang.Children.Add(Etiquette(l[1], k * (a0 == a1 ? 121 : a1 ? 136 : 106)));
        }
        // Dans l'ilot : un appareil au milieu ; un deuxieme vient a sa droite seulement s'il existe ; au-dela, un petit « +1 ».
        void Atteler()
        {
            var u = Bt.Utiles; if (u.Count == 0) return; if (u.Count == 1) { var e = Etiquette(u[0], double.NaN); e.MinWidth = 112; e.MaxWidth = 243; e.Margin = new Thickness(0); rang.Children.Add(e); return; }
            double T = 237.0 - (u.Count > 2 ? 34 : 0); var g = Etiquette(u[0], double.NaN); var d = Etiquette(u[1], double.NaN); g.Margin = d.Margin = new Thickness(0); g.Measure(new Size(999, 26)); d.Measure(new Size(999, 26)); double a0 = g.DesiredSize.Width + 1, a1 = d.DesiredSize.Width + 1, trop = T - a0 - a1; // chacun la place de son nom
            if (trop >= 0) a0 += Math.Floor(trop / 2); else a0 = a0 < T / 2 ? a0 : a1 < T / 2 ? T - a1 : Math.Floor(T / 2); a0 = Math.Floor(a0); g.Width = a0; d.Width = T - a0; g.Margin = new Thickness(0, 0, 6, 0); rang.Children.Add(g); rang.Children.Add(d); if (u.Count == 2) return; d.Margin = new Thickness(0, 0, 6, 0); var p = Puce("+" + (u.Count - 2), 28); p.Height = 26; p.CornerRadius = new CornerRadius(13); p.ToolTip = string.Join("\n", u.Skip(2).Select(a => a.Nom)); p.MouseLeftButtonUp += delegate { Aller("bluetooth"); }; rang.Children.Add(p);
        }
        static string Etat(Bt.Appareil a) { return a.Fil ? Tr._("Branchée") : a.EnCours ? (a.Connecte ? Tr._("Déconnexion…") : Tr._("Connexion…")) : a.Souci != null ? a.Souci : a.Connecte ? Tr._("Connecté") + (a.Pile >= 0 ? " · " + Tr.Pour(a.Pile) : "") : Tr._("Non connecté"); }
        Border Etiquette(Bt.Appareil a, double w)
        {
            string repos = a.Connecte ? "#4D0A84FF" : "#1FFFFFFF", vif = a.Connecte ? "#730A84FF" : "#38FFFFFF"; var d = new DockPanel { LastChildFill = true }; FrameworkElement s = a.EnCours ? (FrameworkElement)new Rouet(13) : new Sym(a.Signe, 15, Dessin.B(a.Connecte ? "#FFFFFF" : "#B3FFFFFF")); s.Margin = new Thickness(8, 0, 5, 0); DockPanel.SetDock(s, Dock.Left); d.Children.Add(s);
            if (a.Connecte && !a.EnCours) { FrameworkElement q = a.Pile >= 0 || a.Fil ? (FrameworkElement)new TextBlock { Text = a.Fil ? "USB" : Tr.Pour(a.Pile), FontSize = 10, Foreground = Dessin.B("#CCFFFFFF"), VerticalAlignment = VerticalAlignment.Center } : new Ellipse { Width = 6, Height = 6, Fill = Dessin.B("#30D158"), VerticalAlignment = VerticalAlignment.Center }; q.Margin = new Thickness(4, 0, 9, 0); DockPanel.SetDock(q, Dock.Right); d.Children.Add(q); }
            d.Children.Add(new TextBlock { Text = a.Souci ?? a.Nom, FontSize = 11, FontWeight = FontWeights.Medium, Foreground = Dessin.B(a.Souci != null ? "#FF6961" : a.Connecte ? "#FFFFFF" : "#D9FFFFFF"), TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, a.Connecte && !a.EnCours ? 0 : 8, 0) });
            var b = new Border { Width = w, Height = 26, CornerRadius = new CornerRadius(13), Background = Dessin.B(repos), Child = d, Margin = new Thickness(0, 0, 6, 0), ToolTip = a.Nom + "\n" + Etat(a) + (a.Son ? "\n" + (a.Connecte ? Tr._("Clic : déconnecter") : Tr._("Clic : connecter")) : "") }; if (!a.Son) return b; b.MouseEnter += delegate { b.Background = Dessin.B(vif); }; b.MouseLeave += delegate { b.Background = Dessin.B(repos); }; b.MouseLeftButtonUp += delegate { Basculer(a); }; return b;
        }

        // L'onglet : interrupteur, tous les appareils, et l'ajout d'un nouveau.
        static List<Bt.Appareil> Montres { get { return Bt.Liste.Where(a => a.Connecte || a.EnCours || a.Son || a.Saisie).Concat(Bt.Fils).ToList(); } }
        int Rangs { get { if (demande != null) return 2; int n = onde != true ? 0 : Bt.Cherche ? Bt.Voisins.Count : Montres.Count; return Math.Max(1, Math.Min(3, (n + 1) / 2)); } }
        double HauteurBt { get { return 58 + Rangs * 46 + 32; } }
        void Appareils(Canvas c)
        {
            double w = LO - 36, bas = 58 + Rangs * 46 + 1; bool on = onde == true; if (!essai && on) Bt.Suivre(); Poser(c, Mot(Bt.Cherche ? Tr._("À proximité") : "Bluetooth", 13.5, FontWeights.SemiBold, "#FFFFFF", 0), 18, 33); if (Bt.Cherche) Poser(c, new Rouet(14), 104, 35); else { var i = Bascule(on); i.MouseLeftButtonUp += delegate { Allumer(onde != true); }; Poser(c, i, 18 + w - 36, 32); }
            if (demande != null)
            {
                var q = demande; var a = Mot(Tr._("Le même code s’affiche sur l’appareil ?"), 12, FontWeights.Medium, "#CCFFFFFF", w); a.TextAlignment = TextAlignment.Center; Poser(c, a, 18, 62); var k = Mot(q.Code, 26, FontWeights.SemiBold, "#FFFFFF", w); k.TextAlignment = TextAlignment.Center; Poser(c, k, 18, 80);
                Action<bool> dire = delegate(bool o) { q.Oui = o; demande = null; q.Fini.Set(); Remplir(); Ajuster(200); }; var non = Puce(Tr._("Non"), 80); non.MouseLeftButtonUp += delegate { dire(false); }; Poser(c, non, LO / 2 - 86, 121); var oui = Puce(Tr._("Oui"), 80); oui.MouseLeftButtonUp += delegate { dire(true); }; Poser(c, oui, LO / 2 + 6, 121); return;
            }
            var g = new WrapPanel { Width = w + 8 }; if (!on) g.Children.Add(Vide(Tr._("Le Bluetooth est désactivé."), w));
            else if (Bt.Cherche) { foreach (var x in Bt.Voisins) { var v = x; g.Children.Add(Case(v.Signe, v.Nom, v.EnCours ? Tr._("Jumelage…") : v.Souci ?? Tr._("Clic pour jumeler"), false, v.EnCours, v.Souci != null, delegate { Jumeler(v); })); } if (g.Children.Count == 0) g.Children.Add(Vide(Tr._("Mets ton appareil en mode jumelage : il apparaîtra ici."), w)); }
            else { foreach (var x in Montres) { var a = x; g.Children.Add(Case(a.Signe, a.Nom, Etat(a), a.Connecte, a.EnCours, a.Souci != null, a.Son ? delegate { Basculer(a); } : (Action)null)); } if (g.Children.Count == 0) g.Children.Add(Vide(Bt.Pret ? Tr._("Aucun appareil pour l’instant.") : Tr._("Lecture des appareils…"), w)); }
            var d = Poser(c, new ScrollViewer { Content = g, Width = w + 8, Height = Rangs * 46, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, PanningMode = PanningMode.VerticalOnly }, 18, 60); d.ScrollToVerticalOffset(defile); d.ScrollChanged += delegate { defile = d.VerticalOffset; };
            if (g.Children.Count > 6) Poser(c, new Rectangle { Width = w + 4, Height = 18, Fill = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Colors.Black, 90), IsHitTestVisible = false }, 16, 60 + Rangs * 46 - 18); if (!on) return; // la liste continue dessous
            var p = Puce(Bt.Cherche ? Tr._("Terminé") : Tr._("Ajouter un appareil…"), 0); p.Height = 22; p.MouseLeftButtonUp += delegate { Chercher(!Bt.Cherche); }; Poser(c, p, 18, bas); var r = Mot(Tr._("Réglages Bluetooth…"), 11, FontWeights.Medium, "#8EFFFFFF", 0); r.Background = Brushes.Transparent; r.MouseEnter += delegate { r.Foreground = Brushes.White; }; r.MouseLeave += delegate { r.Foreground = Dessin.B("#8EFFFFFF"); }; r.MouseLeftButtonUp += delegate { Fermer(); Preferences.Ouvrir("bluetooth"); }; r.Width = 140; r.TextAlignment = TextAlignment.Right; Poser(c, r, 18 + w - 140, bas + 4);
        }
        double defile; // la liste garde sa place quand elle se met a jour
        static TextBlock Vide(string t, double w) { var m = Mot(t, 12, FontWeights.Normal, "#99FFFFFF", w); m.TextAlignment = TextAlignment.Center; m.Margin = new Thickness(0, 13, 0, 0); return m; }
        static Border Bascule(bool oui) { return new Border { Width = 36, Height = 21, CornerRadius = new CornerRadius(10.5), Background = Dessin.B(oui ? "#30D158" : "#40FFFFFF"), Child = new Ellipse { Width = 17, Height = 17, Fill = Brushes.White, Margin = new Thickness(2, 0, 2, 0), HorizontalAlignment = oui ? HorizontalAlignment.Right : HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center } }; }
        static Border Case(string signe, string nom, string etat, bool actif, bool encours, bool souci, Action clic)
        {
            var g = new Grid(); g.Children.Add(new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Margin = new Thickness(6, 0, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Background = Dessin.B(actif ? "#0A84FF" : "#2EFFFFFF"), Child = encours ? (UIElement)new Rouet(15) : new Sym(signe, 16, Brushes.White) });
            var t = new StackPanel { Margin = new Thickness(42, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center }; t.Children.Add(Mot(nom, 12, FontWeights.SemiBold, "#FFFFFF", 0)); t.Children.Add(Mot(etat, 10.5, FontWeights.Normal, souci ? "#FF6961" : "#99FFFFFF", 0)); g.Children.Add(t);
            var b = new Border { Width = 178, Height = 40, CornerRadius = new CornerRadius(12), Background = Dessin.B("#17FFFFFF"), Child = g, Margin = new Thickness(0, 0, 8, 6) }; var titre = (TextBlock)t.Children[0]; titre.Measure(new Size(double.PositiveInfinity, 40)); if (titre.DesiredSize.Width > 128) b.ToolTip = nom; if (clic == null) return b; b.MouseEnter += delegate { b.Background = Dessin.B("#2EFFFFFF"); }; b.MouseLeave += delegate { b.Background = Dessin.B("#17FFFFFF"); }; b.MouseLeftButtonUp += delegate { clic(); }; return b;
        }
        async void Jumeler(Bt.Voisin v)
        {
            try
            {
                finRecherche = DateTime.Now.AddSeconds(90); bool ok = await Bt.Jumeler(v, delegate(string code) { var q = new Demande { Code = code }; Dispatcher.BeginInvoke(new Action(delegate { demande = q; Ouvrir("bluetooth"); })); q.Fini.Wait(30000); Dispatcher.BeginInvoke(new Action(delegate { if (demande == q) { demande = null; AppareilsChanges(); } })); return q.Oui; });
                if (ok && !ferme) { Bt.Chercher(false); Annoncer(v.Signe, v.Nom, Tr._("Ajouté"), "#30D158", false); }
            }
            catch (Exception e) { Journal.Noter("jumelage", e); }
        }
    }
}
