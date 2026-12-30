// GlowUp, l'iPhone dans l'encoche et l'ilot : la carte d'une photo qui arrive, son anneau de progression, et le panneau « iPhone » (code a viser, fichiers a envoyer).
// Le transport est dans Pont.cs ; ici on ne fait que montrer. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Path = System.Windows.Shapes.Path;

namespace GlowUp
{
    // Deux notes douces, calculees sur place : aucun fichier son.
    static class Carillon
    {
        static readonly Dictionary<string, System.Media.SoundPlayer> prets = new Dictionary<string, System.Media.SoundPlayer>();
        // Chaque note : frequence, depart (s), force. Le timbre : la note, son octave et un peu de quinte, qui s'eteignent a des vitesses differentes.
        // L'accord d'ouverture : une nappe qui s'ouvre de bas en haut, legerement desaccordee entre la gauche et la droite, dans une petite salle.
        static byte[] Ouverture()
        {
            const int F = 44100; const double T = 3.6; int n = (int)(T * F); var v = new[] { new double[n], new double[n] }; var notes = new[] { new[] { 146.83, 0, .5 }, new[] { 220, .03, .46 }, new[] { 293.66, .07, .42 }, new[] { 369.99, .12, .34 }, new[] { 440, .18, .3 }, new[] { 659.26, .27, .2 }, new[] { 880, .38, .11 } };
            for (int c = 0; c < 2; c++) { double ecart = c == 0 ? .9988 : 1.0012; foreach (var x in notes) for (int i = (int)(x[1] * F); i < n; i++) { double t = i / (double)F - x[1], w = 2 * Math.PI * x[0] * ecart * t, a = (1 - Math.Exp(-t * 22)) * x[2]; v[c][i] += a * (Math.Sin(w) * Math.Exp(-t * 1.25) + .34 * Math.Sin(2 * w) * Math.Exp(-t * 2.3) + .15 * Math.Sin(3 * w) * Math.Exp(-t * 3.6) + .06 * Math.Sin(4 * w) * Math.Exp(-t * 6)); } foreach (var r in new[] { new[] { 1557 + c * 23, .3 }, new[] { 2203 + c * 31, .24 }, new[] { 3011 + c * 17, .18 } }) { int d = (int)r[0]; for (int i = d; i < n; i++) v[c][i] += v[c][i - d] * r[1]; } }
            double max = 0; for (int c = 0; c < 2; c++) for (int i = 0; i < n; i++) { v[c][i] *= Math.Min(1, (n - i) / (.9 * F)); max = Math.Max(max, Math.Abs(v[c][i])); } var m = new MemoryStream(); var o = new BinaryWriter(m); o.Write(0x46464952); o.Write(36 + n * 4); o.Write(0x45564157); o.Write(0x20746D66); o.Write(16); o.Write((short)1); o.Write((short)2); o.Write(F); o.Write(F * 4); o.Write((short)4); o.Write((short)16); o.Write(0x61746164); o.Write(n * 4); for (int i = 0; i < n; i++) for (int c = 0; c < 2; c++) o.Write((short)(v[c][i] / max * 17500)); return m.ToArray();
        }
        public static void Ecrire(string f, string quoi) { File.WriteAllBytes(f, quoi == "bonjour" ? Ouverture() : Composer(Notes(quoi), .75)); }
        static double[][] Notes(string quoi) { return quoi == "ecoute" ? new[] { new[] { 880.0, 0, .09 }, new[] { 1318.51, .075, .11 } } : quoi == "arrivee" ? new[] { new[] { 783.99, 0, .2 }, new[] { 1174.66, .085, .2 } } : new[] { new[] { 1174.66, 0, .14 }, new[] { 1567.98, .07, .14 } }; }
        static byte[] Composer(double[][] notes, double duree)
        {
            const int F = 44100; int n = (int)(duree * F); var v = new double[n]; foreach (var x in notes) for (int i = (int)(x[1] * F); i < n; i++) { double t = i / (double)F - x[1], a = Math.Min(1, t / .004) * x[2]; v[i] += a * (Math.Sin(2 * Math.PI * x[0] * t) * Math.Exp(-t * 6.5) + .32 * Math.Sin(4 * Math.PI * x[0] * t) * Math.Exp(-t * 11) + .1 * Math.Sin(6.02 * Math.PI * x[0] * t) * Math.Exp(-t * 19)); }
            var m = new MemoryStream(); var w = new BinaryWriter(m); w.Write(0x46464952); w.Write(36 + n * 2); w.Write(0x45564157); w.Write(0x20746D66); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(F); w.Write(F * 2); w.Write((short)2); w.Write((short)16); w.Write(0x61746164); w.Write(n * 2); for (int i = 0; i < n; i++) w.Write((short)(32000 * Math.Max(-1, Math.Min(1, v[i] * Math.Min(1, (n - i) / 900.0))))); return m.ToArray();
        }
        public static void Jouer(string quoi)
        {
            Task.Run(delegate { try { System.Media.SoundPlayer s; lock (prets) if (!prets.TryGetValue(quoi, out s)) { s = new System.Media.SoundPlayer(new MemoryStream(quoi == "bonjour" ? Ouverture() : Composer(Notes(quoi), .75))); if (quoi != "bonjour") prets[quoi] = s; } if (quoi == "bonjour") s.PlaySync(); else s.Play(); } catch (Exception e) { Journal.Noter("son", e.Message); } });
        }
    }

    partial class Encoche
    {
        Arrivee venue; readonly List<Arrivee> venues = new List<Arrivee>(); DispatcherTimer tenue; bool attendue, voirCode, frappe; DispatcherTimer lasse; Path jaugeTr; TextBlock suite; string montre; // venue : l'envoi en cours ou le dernier ; venues : ceux du meme lot, deja la
        bool Transfere { get { return venue != null && !venue.Finie && !venue.Ratee; } }
        static double Part(Arrivee a) { double p = a.Taille > 0 ? Math.Min(1, (double)a.Recu / a.Taille) : a.Finie ? 1 : .04; return a.Total > 1 ? (a.Rang - 1 + p) / a.Total : p; }
        static string Poids(long n) { return n < 1000000 ? Math.Max(1, n / 1000) + Tr._(" Ko") : (n / 1e6).ToString(n < 10000000 ? "0.0" : "0", Tr.C) + Tr._(" Mo"); }
        static string De(Arrivee a) { return a.De == "Android" ? Tr._("De ton téléphone") : Tr._("De ton ") + (a.De ?? "iPhone"); }

        void Ponter(bool oui)
        {
            Action<Arrivee> bouge = a => Dispatcher.BeginInvoke(new Action(delegate { if (!ferme) try { Venir(a); } catch (Exception e) { Journal.Noter("iphone", e); } })); Action change = delegate { Dispatcher.BeginInvoke(new Action(PontChange)); }; Action<Depot> parti = d => Dispatcher.BeginInvoke(new Action(delegate { if (ferme) return; if (!ouverte) Annoncer("telephone", d.Nom, Tr._("Pris par l’iPhone"), "#30D158", false); PontChange(); }));
            Pont.Bouge += bouge; Pont.Change += change; Pont.Parti += parti; Closing += delegate { Pont.Bouge -= bouge; Pont.Change -= change; Pont.Parti -= parti; if (tenue != null) tenue.Stop(); };
        }
        bool relie = Pont.Relie; DispatcherTimer redire;
        void PontChange()
        {
            if (ferme) return; bool r = Pont.Relie, avant = frappe; var q = Telephones.Attente; frappe = q != null; if (frappe && !avant)
            {
                // Un telephone demande a entrer : l'ilot s'ouvre et reste ouvert jusqu'a la reponse.
                voirCode = false; if (Reglages.Lire("iphoneson")) Carillon.Jouer("arrivee"); if (lasse == null) { lasse = new DispatcherTimer { Interval = TimeSpan.FromSeconds(121) }; lasse.Tick += delegate { lasse.Stop(); PontChange(); }; } lasse.Stop(); lasse.Start(); if (!ouverte) Ouvrir("iphone"); else if (onglet != "iphone") Aller("iphone");
            }
            else if (avant && !frappe) { if (lasse != null) lasse.Stop(); sursis = DateTime.Now.AddSeconds(4); if (ouverte && !IsMouseOver) depart.Start(); }
            if (r && !relie) { voirCode = false; if (!ouverte) Annoncer("telephone", Pont.Qui ?? "iPhone", Tr._("Relié"), "#30D158", false); } relie = r; if (semees) Marquer(); if (!ouverte || onglet != "iphone" || redire != null) return;
            redire = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) }; redire.Tick += delegate { redire.Stop(); redire = null; if (ouverte && !ferme && onglet == "iphone") { Remplir(); Ajuster(220); } }; redire.Start();
        }

        // ---------- quelque chose arrive ----------
        void Venir(Arrivee a)
        {
            bool neuf = a != venue; if (neuf) { if (a.Lot == null || venues.Count == 0 || venues[0].Lot != a.Lot) venues.Clear(); else if (Transfere && a.Rang < venue.Rang && !a.Finie) return; } venue = a; bool fini = a.Finie || a.Ratee; if (a.Finie && !venues.Contains(a) && (a.Chemin == null || !venues.Any(x => string.Equals(x.Chemin, a.Chemin, StringComparison.OrdinalIgnoreCase)))) { venues.Add(a); if (a.Chemin != null && !Pont.Classee(a.Chemin) && !recueil.Contains(a)) recueil.Add(a); }
            bool dernier = fini && a.Rang >= a.Total; if (dernier && a.Finie && Reglages.Lire("iphoneson")) Carillon.Jouer("arrivee"); if (neuf) prete = false; if (dernier && a.Texte == null && Reglages.Lire("iphonecopie")) Appreter(); if (dernier && Reglages.Lire("iphoneranger", false)) Telecharger(null);
            if (cede) { attendue = true; return; } if (ouverte && onglet != "arrivee" && IsMouseOver) { if (semees) Marquer(); return; } // on ne prend pas la place de ce que la souris est en train de faire
            string etat = (a.Finie ? "f" : a.Ratee ? "r" : "c") + (venues.Count > 1 ? "+" : ""); if (ouverte && onglet == "arrivee")
            {
                if (!fini && montre != null && montre[0] == 'c' || (!dernier && montre != null && montre[0] == 'c')) { Progresser(); if (fini) Tenir(9000); return; } montre = etat; Remplir(); Ajuster(220); Tenir(dernier ? Garder_ : 9000); return;
            }
            // Un envoi long : la carte s'est repliee, l'anneau continue dans la capsule ; elle se rouvre a la fin.
            if (!fini && !neuf) { if (jaugeTr != null) Progresser(); else if (annonce == null && !niveau) { Abreger(); Reposer(300); } return; } if (fini && !dernier) return; if (!fini && a.Rang > 1 && venues.Count > 0) return;
            montre = etat; Ouvrir("arrivee"); Tenir(dernier ? Garder_ : 5000);
        }
        // « Telecharger » : les photos partent dans Images, les videos dans Videos. Tant qu'on n'a pas touche le bouton, elles restent dans Telechargements : rien ne se perd.
        readonly List<Arrivee> recueil = new List<Arrivee>(); int Garder_ { get { return recueil.Count > 0 ? 15000 : 7000; } }
        List<Arrivee> Arrivees { get { recueil.RemoveAll(x => x.Rangee || x.Chemin == null || !File.Exists(x.Chemin)); return recueil.ToList(); } }
        void Telecharger(Action fini)
        {
            var l = Arrivees; if (l.Count == 0) return; Task.Run(delegate { var r = new List<string>(); foreach (var x in l) try { x.Chemin = Pont.Classer(x.Chemin); x.Nom = System.IO.Path.GetFileName(x.Chemin); x.Rangee = true; } catch (Exception e) { r.Add(e.Message); Journal.Noter("iphone", e.Message); } return r.Count; }).ContinueWith(t => Dispatcher.BeginInvoke(new Action(delegate
            {
                if (ferme) return; recueil.RemoveAll(x => x.Rangee); if (prete && venues.Any(l.Contains)) Appreter(); if (fini != null) fini(); if (ouverte && onglet == "arrivee") { Remplir(); Tenir(5000); }
            })));
        }
        static string Ou(IEnumerable<string> f) { var l = f.ToArray(); bool i = l.Any(Arrivee.EstImage), v = l.Any(Arrivee.EstFilm); return i && v ? Tr._("Dans Images et Vidéos") : v ? Tr._("Dans Vidéos") : Tr._("Dans Images"); }
        // Ce qui vient d'arriver est aussitot dans le presse-papiers : il n'y a plus qu'a coller. Le lot entier, pas seulement le dernier.
        bool prete;
        void Appreter() { var f = venues.Where(x => x.Chemin != null && File.Exists(x.Chemin)).Select(x => x.Chemin).ToArray(); if (f.Length == 0) return; try { Emporter(f); prete = true; } catch (Exception e) { Journal.Noter("iphone", e.Message); } }
        void Tenir(int ms) { if (tenue == null) { tenue = new DispatcherTimer(); tenue.Tick += delegate { if (ouverte && Carte && (IsMouseOver || tire || MenuVerre.Ouvert != null)) return; tenue.Stop(); if (ouverte && Carte) Fermer(); }; } tenue.Stop(); tenue.Interval = TimeSpan.FromMilliseconds(ms); tenue.Start(); }
        void Progresser()
        {
            if (jaugeTr != null) { if (ouverte) Arc(jaugeTr, 14, 14, 40, 3.6, Part(venue)); else Arc(jaugeTr, 0, 0, 15, 2.4, Part(venue)); } if (suite != null) suite.Text = Avancement();
        }
        string Avancement() { var a = venue; return a.Total > 1 ? a.Rang + Tr._(" sur ") + a.Total + " · " + Tr.Pour((int)Math.Round(100 * Part(a))) : a.Taille > 0 ? Poids(a.Recu) + Tr._(" sur ") + Poids(a.Taille) : Poids(a.Recu); }
        // Dans la capsule fermee : le telephone a gauche, l'anneau a droite.
        void Capsuler()
        {
            bref.Children.Add(new Sym("telephone", 14, Dessin.B("#FFFFFF")) { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(ile ? 9 : 12, 0, 0, 0) }); var c = new Canvas { Width = 15, Height = 15, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, ile ? 9 : 12, 0) }; jaugeTr = Anneau(c, 0, 0, 15, 2.4, "#0A84FF"); bref.Children.Add(c); suite = null; Progresser();
        }

        // La carte : 336 x 104. Vignette a gauche (elle se laisse glisser ailleurs), nom et provenance, puis ce qu'on peut en faire.
        void Reception(Canvas c)
        {
            var a = venue; if (a == null) return; jaugeTr = null; suite = null; var faits = venues.Where(x => x.Chemin != null && File.Exists(x.Chemin)).Select(x => x.Chemin).ToArray(); bool fini = a.Finie || a.Ratee, pret = a.Finie && a.Rang >= a.Total || a.Ratee && a.Rang >= a.Total; int n = Math.Max(faits.Length, pret ? 0 : a.Total);
            var place = Poser(c, new Grid { Width = 68, Height = 68, Background = Brushes.Transparent }, 18, 18); string nom = a.Nom ?? ""; string signe = a.Texte != null ? (a.Lien ? "lien" : "texte") : Arrivee.EstImage(nom) ? "photo" : Arrivee.EstFilm(nom) ? "camera" : "dossier";
            if (pret && faits.Length > 1) foreach (int i in new[] { 2, 1 }) if (faits.Length > i) { var d = new Border { Width = 56, Height = 56, CornerRadius = new CornerRadius(11), Background = Dessin.B(i == 2 ? "#3A3A40" : "#55555C"), RenderTransformOrigin = new Point(.5, .5), RenderTransform = new RotateTransform(i == 2 ? 11 : -9) }; place.Children.Add(d); Decouvrir(d, faits[faits.Length - 1 - i], false); }
            var carre = new Border { CornerRadius = new CornerRadius(14), Background = a.Texte != null ? new LinearGradientBrush(Dessin.C("#4FA8FF"), Dessin.C("#1456E0"), 90) : Dessin.B("#2A2A2E") }; place.Children.Add(carre); if (pret && faits.Length > 1) { carre.Width = carre.Height = 57; carre.CornerRadius = new CornerRadius(11.5); carre.BorderBrush = Brushes.Black; carre.BorderThickness = new Thickness(1.5); } string titre, dit;
            if (!pret) { var v = new Canvas { Width = 68, Height = 68 }; jaugeTr = Anneau(v, 14, 14, 40, 3.6, "#0A84FF"); Poser(v, new Sym(signe, 18, Brushes.White), 25, 25); carre.Child = v; titre = n > 1 ? Lot(n, new[] { nom }) : nom; dit = Avancement(); }
            else if (a.Texte != null) { carre.Child = new Sym(signe, 32, Brushes.White); titre = a.Texte.Trim().Split('\n')[0].Trim(); dit = a.Ratee ? Tr._("Le presse-papiers est occupé, réessaie") : a.De == "Android" ? Tr._("Copié depuis ton téléphone") : Tr._("Copié depuis ton ") + (a.De ?? "iPhone"); }
            else if (faits.Length == 0) { carre.Child = new Sym("croix", 26, Dessin.B("#FF6961")); titre = Tr._("Envoi interrompu"); dit = Tr._("Recommence depuis l’iPhone."); }
            else { string f = faits.Last(); carre.Child = new Sym(signe, 26, Dessin.B("#8EFFFFFF")); titre = faits.Length > 1 ? Lot(faits.Length, faits) : System.IO.Path.GetFileName(f); dit = venues.Any(x => x.Rangee) ? Ou(faits) : prete ? Tr._("Prêt à coller : Ctrl V") : De(a) + " · " + Poids(venues.Sum(x => x.Taille)); Decouvrir(carre, f, true); Glissable(place, faits); place.Cursor = Cursors.Hand; place.ToolTip = Tr._("Clic : coup d’œil. Glisse-la où tu veux."); place.MouseLeftButtonUp += delegate { if (!tire) { Fermer(); CoupOeil.Ouvrir(f); } }; }
            var t = Poser(c, Mot(titre, 13.5, FontWeights.SemiBold, "#FFFFFF", 190), 100, 18); suite = Poser(c, Mot(dit, 11.5, FontWeights.Normal, "#99FFFFFF", 214), 100, 37); if (t.Text.Length > 26) t.ToolTip = titre; if (!pret) Progresser(); else if ((prete || venues.Any(x => x.Rangee)) && a.Texte == null && faits.Length > 0) suite.Foreground = Dessin.B("#30D158");
            var x0 = Pastille("croix", 11, false); x0.Width = 22; x0.ToolTip = Tr._("Fermer"); x0.MouseLeftButtonUp += delegate { Fermer(); }; Poser(c, x0, LO - 36, 15); if (!pret) { Poser(c, Mot(De(a), 11.5, FontWeights.Normal, "#66FFFFFF", 214), 100, 62); return; }
            var rang = Poser(c, new StackPanel { Orientation = Orientation.Horizontal }, 100, 61); Action<string, Action> bouton = delegate(string m, Action g) { var b = Puce(m, 0); b.Height = 26; b.CornerRadius = new CornerRadius(13); b.MouseLeftButtonUp += delegate { try { g(); } catch (Exception e) { Journal.Noter("iphone", e); } }; b.Margin = new Thickness(0, 0, 6, 0); rang.Children.Add(b); };
            if (a.Texte != null) { if (a.Lien) bouton(Tr._("Ouvrir le lien"), delegate { Fermer(); Barre.Ouvrir(a.Texte.Trim()); }); else if (a.Finie) Poser(c, Mot(Tr._("Ctrl V pour coller"), 11.5, FontWeights.Medium, "#66FFFFFF", 214), 100, 66); return; } if (faits.Length == 0) return;
            bool aRanger = Arrivees.Any(venues.Contains); if (aRanger) { var tb = Bleu(Tr._("Télécharger")); tb.Height = 26; tb.CornerRadius = new CornerRadius(13); tb.Margin = new Thickness(0, 0, 6, 0); tb.ToolTip = Ou(faits); tb.MouseLeftButtonUp += delegate { tb.IsHitTestVisible = false; tb.Opacity = .5; Telecharger(null); }; rang.Children.Add(tb); }
            bouton(aRanger ? Tr._("Ouvrir") : Tr._("Afficher"), delegate { Fermer(); if (aRanger) Montrer(faits); else Barre.Ouvrir("explorer.exe", "/select,\"" + faits.Last() + "\""); }); if (!aRanger || !prete) bouton(Tr._("Copier"), delegate { Emporter(faits); suite.Text = Tr._("Copié, prêt à coller"); suite.Foreground = Dessin.B("#30D158"); Tenir(1800); }); if (!aRanger || prete) bouton(Tr._("Étagère"), delegate { foreach (var f in faits) if (!etagere.Contains(f)) etagere.Add(f); Aller("etagere"); });
        }
        static string Lot(int n, string[] f) { return n + (f.All(Arrivee.EstImage) ? Tr._(" photos") : f.All(Arrivee.EstFilm) ? Tr._(" vidéos") : Tr._(" fichiers")); }
        // La vraie image remplace le signe en fondu, avec un petit rebond.
        void Decouvrir(Border b, string f, bool devant)
        {
            if (essai) return; Task.Run(delegate { var i = Applis.Miniature(f, 160); bool aveugle = false; if (System.IO.Path.GetExtension(f).ToLowerInvariant().StartsWith(".hei")) try { using (var s = File.OpenRead(f)) { var d = BitmapDecoder.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0].PixelWidth; } } catch (Exception) { aveugle = devant; } return Tuple.Create(i, aveugle); }).ContinueWith(t => Dispatcher.BeginInvoke(new Action(delegate
            {
                if (t.IsFaulted) { Journal.Noter("iphone", t.Exception.InnerException.Message); return; } if (t.Result.Item2) { if (suite != null && ouverte && onglet == "arrivee") { suite.Text = Tr._("Format HEIC : choisis « Le plus compatible »"); suite.ToolTip = Tr._("Sur l’iPhone : Réglages ▸ Appareil photo ▸ Formats ▸ Le plus compatible. Ou passe par la page « Mon PC », qui convertit toute seule."); } return; } var i = t.Result.Item1 as BitmapSource; if (i == null) return; bool plein = Arrivee.EstImage(f) || Arrivee.EstFilm(f); var r = new Border { CornerRadius = b.BorderThickness.Left > 0 ? new CornerRadius(10) : b.CornerRadius, Background = new ImageBrush(i) { Stretch = plein ? Stretch.UniformToFill : Stretch.Uniform }, RenderTransformOrigin = new Point(.5, .5) }; RenderOptions.SetBitmapScalingMode(r, BitmapScalingMode.HighQuality); var z = new ScaleTransform(1, 1); r.RenderTransform = z; b.Child = r;
                r.BeginAnimation(OpacityProperty, Ui.Anim(0, 1, 220)); if (!devant) return; var a = new DoubleAnimation(.72, 1, TimeSpan.FromMilliseconds(420)) { EasingFunction = new BackEase { Amplitude = .5, EasingMode = EasingMode.EaseOut } }; z.BeginAnimation(ScaleTransform.ScaleXProperty, a); z.BeginAnimation(ScaleTransform.ScaleYProperty, a);
            })));
        }
        void Glissable(FrameworkElement s, string[] f)
        {
            Point p = new Point(-1, -1); s.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { p = e.GetPosition(s); }; s.MouseMove += delegate(object o, MouseEventArgs e) { if (e.LeftButton != MouseButtonState.Pressed || tire || p.X < 0 || (e.GetPosition(s) - p).Length < 6) return; tire = true; try { var l = new StringCollection(); l.AddRange(f.Where(File.Exists).ToArray()); if (l.Count == 0) return; var d = new DataObject(); d.SetFileDropList(l); DragDrop.DoDragDrop(s, d, DragDropEffects.Copy | DragDropEffects.Link); } finally { Dispatcher.BeginInvoke(new Action(delegate { tire = false; })); p = new Point(-1, -1); Tenir(1200); } };
        }
        // Un programme recu ne se lance jamais d'ici : on montre ou il est.
        static readonly string[] actifs = { ".exe", ".msi", ".bat", ".cmd", ".com", ".scr", ".ps1", ".vbs", ".vbe", ".js", ".jse", ".wsf", ".hta", ".reg", ".lnk", ".url", ".jar", ".cpl", ".msc", ".msix", ".appx", ".iso", ".img", ".vhd", ".vhdx", ".library-ms", ".search-ms", ".settingcontent-ms" };
        static void Montrer(string[] f) { if (f.Length == 1 && !actifs.Contains(System.IO.Path.GetExtension(f[0]).ToLowerInvariant())) Barre.Ouvrir(f[0]); else Barre.Ouvrir("explorer.exe", "/select,\"" + f.Last() + "\""); }
        static void Emporter(string[] f) { var l = new StringCollection(); l.AddRange(f); for (int i = 0; ; i++) try { Clipboard.SetFileDropList(l); return; } catch (ExternalException) { if (i > 5) throw; System.Threading.Thread.Sleep(20); } }

        // ---------- le panneau « iPhone » ----------
        bool Code { get { return Pont.Etat == Pont.Etats.Ouvert && !frappe && (voirCode || !Pont.Relie); } }
        double HauteurTel { get { return (Code ? 156 : frappe ? 124 : 148) + (ile ? 0 : 20); } }
        void Telephone(Canvas c)
        {
            var e = Pont.Etat; if (e == Pont.Etats.Ouvert) { if (frappe) Frapper(c); else if (Code) Viser(c); else Partager(c); return; }
            var t = Poser(c, new Border { Width = 62, Height = 62, CornerRadius = new CornerRadius(15), Background = new LinearGradientBrush(Dessin.C("#4FA8FF"), Dessin.C("#1456E0"), 90), Child = new Sym("telephone", 38, Brushes.White) }, 18, 22); string titre, dit, faire = null, bas = null; Action agir = null;
            if (e == Pont.Etats.Pare_feu) { titre = Tr._("Relie ton iPhone"); dit = Tr._("Envoie une photo, elle arrive ici. Copie d’un côté, colle de l’autre. Tout passe par ton Wi-Fi, rien par Internet."); faire = demandePF ? Tr._("Windows te demande…") : Tr._("Autoriser…"); bas = Tr._("Windows demandera ton code"); agir = Demander; }
            else if (e == Pont.Etats.Autre_reseau) { titre = Tr._("Nouveau Wi-Fi"); dit = Tr._("Sur un Wi-Fi que GlowUp ne connaît pas, la porte reste fermée. Ouvre-la seulement chez toi ou chez quelqu’un de confiance."); faire = Tr._("Ouvrir sur ce Wi-Fi"); agir = Pont.Accepter; }
            else if (e == Pont.Etats.Sans_reseau) { titre = Tr._("Pas de Wi-Fi"); dit = Tr._("Connecte le PC au même Wi-Fi que ton iPhone, et tout revient tout seul."); faire = Tr._("Réseaux Wi-Fi…"); agir = delegate { Fermer(); Preferences.Ouvrir("wifi"); }; }
            else if (e == Pont.Etats.Eteint) { titre = Tr._("Réception éteinte"); dit = Tr._("Ton iPhone ne peut rien envoyer à ce PC pour l’instant."); faire = Tr._("Allumer"); agir = delegate { Reglages.Ecrire("iphone", true); Pont.Lancer(); }; }
            else if (e == Pont.Etats.Panne) { titre = Tr._("La porte ne s’ouvre pas"); dit = Tr._("Un autre programme occupe la place, ou Windows refuse."); faire = Tr._("Réessayer"); agir = Pont.Lancer; } else { titre = "iPhone"; dit = Tr._("Un instant…"); }
            Poser(c, Mot(titre, 14.5, FontWeights.SemiBold, "#FFFFFF", 0), 96, 18); var d = Mot(dit, 11.5, FontWeights.Normal, "#A6FFFFFF", LO - 96 - 20); d.TextWrapping = TextWrapping.Wrap; d.LineHeight = 15.5; Poser(c, d, 96, 39); if (faire == null) return;
            var b = Bleu(faire); b.MouseLeftButtonUp += delegate { agir(); }; var rang = Poser(c, new StackPanel { Orientation = Orientation.Horizontal }, 96, 104); rang.Children.Add(b); if (bas != null) { var m = Mot(bas, 11, FontWeights.Normal, "#80FFFFFF", 0); m.Margin = new Thickness(10, 0, 0, 0); m.VerticalAlignment = VerticalAlignment.Center; rang.Children.Add(m); }
        }
        static Border Bleu(string t) { var b = Puce(t, 0); b.Height = 28; b.CornerRadius = new CornerRadius(14); b.Background = Dessin.B("#0A84FF"); ((TextBlock)b.Child).FontSize = 12; ((TextBlock)b.Child).FontWeight = FontWeights.SemiBold; b.MouseEnter += delegate { b.Background = Dessin.B("#3B9CFF"); }; b.MouseLeave += delegate { b.Background = Dessin.B("#0A84FF"); }; return b; }
        bool demandePF;
        void Demander()
        {
            if (demandePF) return; demandePF = true; tire = true; Remplir(); W32.SetForegroundWindow(h); Pont.Autoriser(h, delegate(bool ok) { Dispatcher.BeginInvoke(new Action(delegate { demandePF = tire = false; if (ferme) return; if (!ouverte) Ouvrir("iphone"); else Remplir(); if (!ok) Annoncer("telephone", "iPhone", Tr._("Pas autorisé"), "#FF9F0A", false); })); });
        }
        // « Un iPhone veut se relier », avec le nombre que le telephone affiche aussi : on sait que c'est bien le sien.
        Toque feinte; void Frapper(Canvas c)
        {
            var q = feinte ?? Telephones.Attente; if (q == null) return; string nom = q.Genre == "Android" ? Tr._("Un téléphone") : Tr._("Un ") + q.Genre;
            Poser(c, new Border { Width = 82, Height = 82, CornerRadius = new CornerRadius(20), Background = new LinearGradientBrush(Dessin.C("#4FA8FF"), Dessin.C("#1456E0"), 90), Child = new TextBlock { Text = q.Nombre.ToString(), FontSize = 38, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White, FontFamily = Ui.Texte, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } }, 18, 20);
            Poser(c, Mot(q.Pour == null ? nom + Tr._(" veut se relier") : nom + Tr._(" veut revenir"), 14.5, FontWeights.SemiBold, "#FFFFFF", 0), 116, 18); var d = Mot(Tr._("Dis oui seulement si le même nombre est écrit sur ton téléphone."), 11.5, FontWeights.Normal, "#A6FFFFFF", LO - 116 - 20); d.TextWrapping = TextWrapping.Wrap; d.LineHeight = 15.5; Poser(c, d, 116, 39);
            var oui = Bleu(Tr._("Oui, c’est le mien")); oui.Margin = new Thickness(0, 0, 6, 0); oui.MouseLeftButtonUp += delegate { Telephones.Trancher(true); }; var non = Puce(Tr._("Refuser"), 0); non.Height = 28; non.CornerRadius = new CornerRadius(14); non.MouseLeftButtonUp += delegate { Telephones.Trancher(false); }; var rang = Poser(c, new StackPanel { Orientation = Orientation.Horizontal }, 116, 82); rang.Children.Add(oui); rang.Children.Add(non);
        }
        void Viser(Canvas c)
        {
            Poser(c, new CodeQr(Pont.Racine, 126), 16, 15); double l = LO - 160 - 18; Poser(c, Mot(Pont.Relie ? Tr._("Relier un téléphone") : Tr._("Vise ce code"), 14.5, FontWeights.SemiBold, "#FFFFFF", 0), 160, 18); var d = Mot(Tr._("Vise ce code avec l’appareil photo de l’iPhone et touche le lien. Tu diras oui ici."), 11.5, FontWeights.Normal, "#A6FFFFFF", l); d.TextWrapping = TextWrapping.Wrap; d.LineHeight = 15.5; Poser(c, d, 160, 39); if (!Pont.Relie) { Poser(c, new Rouet(13), 160, 118); Poser(c, Mot(Tr._("J’attends ton iPhone…"), 11.5, FontWeights.Medium, "#99FFFFFF", 0), 180, 116); return; }
            var ok = Bleu(Tr._("Terminé")); ok.MouseLeftButtonUp += delegate { voirCode = false; Remplir(); Ajuster(220); }; Poser(c, ok, 160, 111);
        }
        void Partager(Canvas c)
        {
            double w = LO - 36; var l = essai ? new List<Depot>() : Pont.Depots; Poser(c, Mot(Pont.Qui ?? "iPhone", 13.5, FontWeights.SemiBold, "#FFFFFF", 0), 18, 14); var g = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; g.Children.Add(new Ellipse { Width = 7, Height = 7, Fill = Dessin.B("#30D158"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 6, 0) }); g.Children.Add(Mot(Passage(), 11.5, FontWeights.Medium, "#99FFFFFF", 0)); Poser(c, new Grid { Width = 220, Children = { g } }, 18 + w - 220, 15);
            Poser(c, new Rectangle { Width = w, Height = 68, RadiusX = 14, RadiusY = 14, Stroke = Dessin.B("#40FFFFFF"), StrokeThickness = 1.4, StrokeDashArray = new DoubleCollection(new double[] { 4, 4 }), Fill = Dessin.B("#0DFFFFFF") }, 18, 38);
            if (l.Count == 0) { var s = new StackPanel { Width = w, IsHitTestVisible = false }; s.Children.Add(new Sym("envoyer", 22, Dessin.B("#B0FFFFFF"))); var a = Mot(Tr._("Dépose ici un fichier pour ton iPhone"), 12, FontWeights.SemiBold, "#E6FFFFFF", 0); a.TextAlignment = TextAlignment.Center; a.Margin = new Thickness(0, 4, 0, 0); s.Children.Add(a); Poser(c, s, 18, 48); }
            else { var p = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var x in l) p.Children.Add(Offre(x)); Poser(c, new ScrollViewer { Content = p, Width = w - 12, Height = 64, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled }, 24, 40); }
            var bas = Poser(c, new StackPanel { Orientation = Orientation.Horizontal }, 18, 114); Action<string, string, Action> bouton = delegate(string m, string aide, Action f) { var b = Puce(m, 0); b.Height = 24; b.ToolTip = aide; b.MouseLeftButtonUp += delegate { f(); }; b.Margin = new Thickness(0, 0, 6, 0); bas.Children.Add(b); }; var recus = Arrivees; if (recus.Count > 0) { var tb = Bleu(Tr._("Télécharger") + " (" + recus.Count + ")"); tb.Height = 24; tb.CornerRadius = new CornerRadius(12); tb.Margin = new Thickness(0, 0, 6, 0); tb.ToolTip = Lot(recus.Count, recus.Select(q => q.Chemin).ToArray()) + " · " + Ou(recus.Select(q => q.Chemin)); tb.MouseLeftButtonUp += delegate { tb.IsHitTestVisible = false; tb.Opacity = .5; Telecharger(Remplir); }; bas.Children.Add(tb); } bouton(recus.Count > 0 ? Tr._("Choisir…") : Tr._("Choisir un fichier…"), null, Choisir); if (recus.Count == 0) bouton(Tr._("Voir le code"), Tr._("Pour relier un autre téléphone, ou rouvrir la page sur celui-ci."), delegate { voirCode = true; Remplir(); Ajuster(220); }); if (l.Count > 0) bouton(Tr._("Vider"), null, delegate { Pont.Retirer(null); });
        }
        static string Passage() { if (Pont.Vu == DateTime.MinValue) return Tr._("Relié"); var d = DateTime.Now - Pont.Vu; return d.TotalSeconds < 45 ? Tr._("Page ouverte") : d.TotalMinutes < 60 ? Tr._("Vu il y a ") + Math.Max(1, (int)d.TotalMinutes) + Tr._(" min") : Tr._("Vu à ") + Pont.Vu.ToString("HH:mm"); }
        FrameworkElement Offre(Depot d)
        {
            var im = new Image { Width = 36, Height = 36, Stretch = Stretch.Uniform }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); var g = new Grid { Width = 40, Height = 36, HorizontalAlignment = HorizontalAlignment.Center }; g.Children.Add(im); if (d.Pris) g.Children.Add(new Border { Width = 15, Height = 15, CornerRadius = new CornerRadius(7.5), Background = Dessin.B("#30D158"), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Child = new Sym("fait", 10, Brushes.White) });
            var s = new StackPanel { Width = 74, Margin = new Thickness(0, 5, 0, 0), Background = Brushes.Transparent, ToolTip = d.Nom + "\n" + (d.Pris ? Tr._("Pris par l’iPhone") : Tr._("Attend l’iPhone")) + "\n" + Tr._("Clic : retirer") }; s.Children.Add(g); s.Children.Add(new TextBlock { Text = d.Nom, FontSize = 10.5, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(4, 3, 4, 0) }); Ui.Grossir(s, g, 1.08); s.MouseLeftButtonUp += delegate { Pont.Retirer(d.Id); };
            Task.Run(delegate { return Applis.Miniature(d.Chemin, 80); }).ContinueWith(t => Dispatcher.BeginInvoke(new Action(delegate { if (!t.IsFaulted) im.Source = t.Result; }))); return s;
        }
        void Choisir()
        {
            var o = new Microsoft.Win32.OpenFileDialog { Multiselect = true, Title = Tr._("Envoyer à l’iPhone") }; tire = true; try { if (o.ShowDialog(this) == true) Pont.Deposer(o.FileNames); } finally { tire = false; sursis = DateTime.Now.AddSeconds(3); depart.Start(); }
        }
        static bool Joignable { get { return Pont.Relie && Pont.Etat == Pont.Etats.Ouvert; } }
        public void Envoyer(IEnumerable<string> f) { if (!ouverte) Ouvrir("iphone"); Expedier(f); } // depuis le clic droit d'un fichier
        void Expedier(IEnumerable<string> f) { if (Pont.Deposer(f) == 0) return; if (Pont.Etat == Pont.Etats.Ouvert || Pont.Relie) voirCode = false; if (ouverte && onglet != "iphone") Aller("iphone"); }

        // Dans  ▸ Reglages de GlowUp ▸ iPhone.
        public static IEnumerable<Article> MenuTelephone()
        {
            yield return Article.De(Tr._("Ouvrir dans l’îlot…"), delegate { if (Moi != null) Moi.Ouvrir("iphone"); }); yield return Article.Sep; yield return Article.Bascule(Tr._("Recevoir de l’iPhone"), "iphone", delegate { Pont.Lancer(); if (Moi != null) Moi.Abreger(); }); yield return Article.Bascule(Tr._("Son à l’arrivée"), "iphoneson", null); yield return Article.Bascule(Tr._("Photo reçue, prête à coller"), "iphonecopie", null); yield return Article.Sep;
            yield return Article.De(Tr._("Dossier des arrivées"), delegate { Barre.Ouvrir(Pont.Telechargements); }); var l = Telephones.Tous; if (l.Count == 0) yield break; yield return Article.Sep; yield return Article.Entete(Tr._("Téléphones reliés")); foreach (var a in l) { var x = a; yield return Article.Sous(x.Genre + (x.Vu == DateTime.MinValue ? "" : " · " + (x.Vu.Date == DateTime.Today ? Tr._("vu à ") + x.Vu.ToString("HH:mm") : Tr._("vu le ") + x.Vu.ToString("d MMM", Tr.C))), () => new[] { Article.Info(Tr._("Sa clé ne marche que sur lui")), Article.De(Tr._("Oublier ce téléphone"), delegate { Telephones.Oublier(x); }) }); } if (l.Count > 1) yield return Article.De(Tr._("Tout oublier"), delegate { Telephones.Oublier(null); });
        }

        // Pour les apercus : des envois inventes.
        static void DemontrerPont(Action<bool, Action<Encoche>> ajoute)
        {
            Reglages.Provisoire("iphone", "1");
            Pont.Feindre(Pont.Etats.Pare_feu, false); ajoute(false, delegate(Encoche e) { e.Ouvrir("iphone"); }); Pont.Feindre(Pont.Etats.Ouvert, false); ajoute(true, delegate(Encoche e) { e.Ouvrir("iphone"); }); Pont.Feindre(Pont.Etats.Ouvert, true); ajoute(false, delegate(Encoche e) { e.Ouvrir("iphone"); }); ajoute(true, delegate(Encoche e) { e.voirCode = true; e.Ouvrir("iphone"); }); ajoute(true, delegate(Encoche e) { e.frappe = true; e.feinte = new Toque { Nombre = 47, Genre = "iPhone" }; e.Ouvrir("iphone"); }); Pont.Feindre(Pont.Etats.Autre_reseau, true); ajoute(false, delegate(Encoche e) { e.Ouvrir("iphone"); });
            ajoute(true, delegate(Encoche e) { e.venue = new Arrivee { Nom = "IMG_2041.jpg", De = "iPhone", Taille = 3400000, Recu = 2100000 }; e.Ouvrir("arrivee"); }); ajoute(false, delegate(Encoche e) { e.venue = new Arrivee { Texte = "https://github.com/DigitalEliteSites/glowup", De = "iPhone", Finie = true }; e.Ouvrir("arrivee"); }); ajoute(true, delegate(Encoche e) { e.venue = new Arrivee { Texte = "12 rue des Lilas, 2e étage", De = "iPhone", Finie = true }; e.Ouvrir("arrivee"); });
            string f = Dessin.CheminFond; ajoute(false, delegate(Encoche e) { e.venue = new Arrivee { Nom = "Coucher de soleil.png", Chemin = f, De = "iPhone", Finie = true, Taille = 2400000 }; e.venues.Add(e.venue); e.recueil.Add(e.venue); e.Ouvrir("arrivee"); }); ajoute(true, delegate(Encoche e) { e.venue = new Arrivee { Ratee = true, Nom = "x.jpg", De = "iPhone" }; e.Ouvrir("arrivee"); }); ajoute(false, delegate(Encoche e) { e.venue = new Arrivee { Nom = "Film.mov", De = "iPhone", Taille = 100, Recu = 64 }; e.Abreger(); }); 
        }
    }
}
