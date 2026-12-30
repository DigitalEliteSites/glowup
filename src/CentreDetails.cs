// GlowUp, centre de controle : une tuile se deplie en panneau (lecteur, son, Bluetooth, Wi-Fi, ecran), les tuiles changent de taille par leur coin, et la galerie range toutes les commandes. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace GlowUp
{
    partial class Centre
    {
        // --- deplier une tuile : son verre grandit et avale les autres, puis le contenu arrive ---
        Plaque panneau; string detail; Canvas fiche; double hauteur; Action oubli, finir; bool rentre;
        void Detailler(string cle)
        {
            if (rentre) { nappe.Eteindre(); if (rentre) finir(); } if (detail != null || edition || ferme || !tuiles.ContainsKey(cle)) return; detail = cle; var s = tuiles[cle]; Poser(); nappe.Eteindre(); fiche = new Canvas { Width = Largeur, Background = Brushes.Transparent }; hauteur = Composer(cle);
            panneau = new Plaque(M, Y0, Largeur, hauteur, 26); panneau.Cuire(zone, Left, Top, .16); Panel.SetZIndex(panneau, 20); toile.Children.Add(panneau); panneau.Poser(fiche, 0, 0); if (apercu) { foreach (var p in plaques) p.Visibility = Visibility.Hidden; return; }
            Naitre(fiche, 130, 240, 12); foreach (var p in plaques) { p.IsHitTestVisible = false; p.BeginAnimation(OpacityProperty, Ui.Anim(1, 0, 130)); } Action cacher = delegate { if (detail != null) foreach (var p in plaques) p.Visibility = Visibility.Hidden; };
            if (!Nappe.Possible) { panneau.Entrer(0); Plus(200, cacher); return; }
            var r = Cadre(panneau); nappe.Allumer(7); nappe.Tete = panneau; var b = nappe.Liberer(panneau); b.Partir(Cadre(s), s.Rayon); b.Viser(r, 26); b.Raideur = 250; b.Frein = 25;
            foreach (var p in plaques) { var x = nappe.Liberer(p); if (p == s) { x.Morte = true; continue; } var q = Cadre(p); double cx = q.X + q.Width / 2, cy = q.Y + q.Height / 2; double pw = q.Width * .3, ph = Math.Min(12, q.Height * .2); x.Viser(cx + (M + Largeur / 2 - cx) * .3, Math.Max(r.Top + 44, Math.Min(cy, r.Bottom - 48)), pw, ph, ph); }
            nappe.Fini = cacher;
        }
        // Elle se replie : le grand verre redevient la tuile, et les autres reapparaissent comme des gouttes.
        void Retour()
        {
            if (detail == null || panneau == null || ferme || rentre) return; rentre = true; var s = tuiles.ContainsKey(detail) ? tuiles[detail] : plaques[0]; string d = detail; if (oubli != null) { oubli(); oubli = null; } nappe.Eteindre(); var pa = panneau; var fi = fiche; fi.IsHitTestVisible = false; fi.BeginAnimation(OpacityProperty, Ui.Anim(fi.Opacity, 0, 110)); Action fin = delegate { toile.Children.Remove(pa); if (panneau == pa) { panneau = null; detail = null; fiche = null; rentre = false; } }; finir = fin;
            Plus(480, delegate { if (detail == null || rentre) foreach (var p in plaques) p.IsHitTestVisible = true; }); /* pas avant : un double-clic sur « Retour » tomberait sur la tuile du dessous et couperait le Wi-Fi */
            foreach (var p in plaques) { p.Visibility = Visibility.Visible; var o = Ui.Anim(0, 1, 200); o.BeginTime = TimeSpan.FromMilliseconds(110); p.Opacity = 0; p.BeginAnimation(OpacityProperty, o); } if (!Nappe.Possible) { pa.BeginAnimation(OpacityProperty, Ui.Anim(1, 0, 180)); Plus(200, fin); return; }
            nappe.Allumer(7); nappe.Tete = pa; var b = nappe.Liberer(pa); b.Partir(Cadre(pa), 26); b.Viser(Cadre(s), s.Rayon); b.Raideur = 270; b.Frein = 26; foreach (var p in plaques) { var x = nappe.Liberer(p); if (p == s) { x.Morte = true; continue; } var q = Cadre(p); x.Partir(q.X + q.Width / 2, q.Y + q.Height / 2, q.Width * .2, q.Height * .2, 12); x.Viser(q, p.Rayon); x.Raideur = 230; x.Frein = 20; x.Retard = .05 + Math.Abs(q.Y + q.Height / 2 - s.Margin.Top - s.Height / 2) / 4200; }
            nappe.Fini = fin;
        }
        void Oublier() { if (oubli != null) { oubli(); oubli = null; } if (panneau != null) toile.Children.Remove(panneau); panneau = null; detail = null; fiche = null; rentre = false; }
        static Rect Cadre(Plaque p) { return new Rect(p.Margin.Left, p.Margin.Top, p.Width, p.Height); }
        void Plus(int ms, Action a) { var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) }; t.Tick += delegate { t.Stop(); if (!ferme) a(); }; t.Start(); }
        // Flou puis net, comme chez Apple.
        public static void Naitre(UIElement e, int retard, int ms, double flou)
        {
            e.Opacity = 0; var o = Ui.Anim(0, 1, ms); o.BeginTime = TimeSpan.FromMilliseconds(retard); e.BeginAnimation(OpacityProperty, o); var f = new BlurEffect { Radius = flou, RenderingBias = RenderingBias.Performance }; e.Effect = f; var r = Ui.Anim(flou, 0, ms + 60); r.BeginTime = o.BeginTime; r.Completed += delegate { if (e.Effect == f) e.Effect = null; }; f.BeginAnimation(BlurEffect.RadiusProperty, r);
        }
        // Le contenu change sans que le panneau bouge (un appareil vient de se connecter, une autre sortie est choisie).
        void Rafraichir() { if (detail == null || panneau == null || ferme) return; string d = detail; var vieux = fiche; if (oubli != null) { oubli(); oubli = null; } fiche = new Canvas { Width = Largeur, Background = Brushes.Transparent }; double h = Composer(d); if (Math.Abs(h - hauteur) < 1) { panneau.Children.Remove(vieux); panneau.Poser(fiche, 0, 0); return; } hauteur = h; nappe.Eteindre(); toile.Children.Remove(panneau); vieux = fiche; panneau = new Plaque(M, Y0, Largeur, h, 26); panneau.Cuire(zone, Left, Top, .16); Panel.SetZIndex(panneau, 20); toile.Children.Add(panneau); panneau.Poser(fiche, 0, 0); }

        double Composer(string cle)
        {
            switch (cle) { case "wifi": return FicheWifi(); case "bluetooth": return FicheBluetooth(); case "son": return FicheSon(); case "ecran": return FicheEcran(); case "focus": return FicheCalme(); default: return FicheMusique(); }
        }
        T Mettre<T>(T e, double x, double y) where T : UIElement { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); fiche.Children.Add(e); return e; }
        Bascule Entete(string nom, bool? etat, Action<bool> change)
        {
            var b = new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Background = Dessin.B("#29FFFFFF"), Child = new Sym("retour", 13, Brushes.White), ToolTip = Tr._("Retour") }; Ui.Reagir(b, 1.1); b.MouseLeftButtonUp += delegate { Retour(); }; Mettre(b, 12, 11); Mettre(Mot(nom, 14, FontWeights.SemiBold), 47, 14.5); if (etat == null) return null; var i = new Bascule(etat.Value); i.Change = change; Mettre(i, Largeur - 50, 13); return i;
        }
        void Trait(double y) { Mettre(new Border { Width = Largeur - 32, Height = 1, Background = Dessin.B("#26FFFFFF") }, 16, y); }
        void Sous(string t, double y) { var m = Mot(t, 11, FontWeights.SemiBold); m.Opacity = .62; Mettre(m, 17, y); }
        // Une ligne : pastille ronde, bleue si elle sert ; nom ; etat ; un clic.
        Border Rangee(double y, string signe, string nom, string sous, bool actif, string droite, Action clic)
        {
            var g = new Canvas { Width = Largeur - 16, Height = 42 }; Action<UIElement, double, double> m = delegate(UIElement e, double x, double v) { Canvas.SetLeft(e, x); Canvas.SetTop(e, v); g.Children.Add(e); }; m(new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(15), Background = Dessin.B(actif ? "#0A84FF" : "#2EFFFFFF"), Child = new Sym(signe, 17, Brushes.White) }, 8, 6);
            var n = Mot(nom, 12.5, FontWeights.Medium); n.Width = droite == null ? 218 : 168; m(n, 48, string.IsNullOrEmpty(sous) ? 12.5 : 5); if (!string.IsNullOrEmpty(sous)) { var s = Mot(sous, 11, FontWeights.Normal); s.Opacity = .68; s.Width = n.Width; m(s, 48, 21.5); } if (droite != null) { var t = Mot(droite, 11.5, FontWeights.Medium); t.Width = 50; t.TextAlignment = TextAlignment.Right; t.Opacity = .75; m(t, 214, 13.5); }
            var b = new Border { Width = Largeur - 16, Height = 42, CornerRadius = new CornerRadius(13), Background = Brushes.Transparent, Child = g }; if (clic != null) { b.MouseEnter += delegate { b.Background = Dessin.B("#1FFFFFFF"); }; b.MouseLeave += delegate { b.Background = Brushes.Transparent; }; b.MouseLeftButtonDown += delegate { b.Background = Dessin.B("#38FFFFFF"); }; b.MouseLeftButtonUp += delegate { b.Background = Dessin.B("#1FFFFFFF"); clic(); }; } return Mettre(b, 8, y);
        }
        double Pied(double y, string texte, Action clic) { Trait(y); var t = Mot(texte, 12.5, FontWeights.Medium); t.Margin = new Thickness(9, 0, 0, 0); t.VerticalAlignment = VerticalAlignment.Center; var b = new Border { Width = Largeur - 16, Height = 32, CornerRadius = new CornerRadius(11), Background = Brushes.Transparent, Child = t }; b.MouseEnter += delegate { b.Background = Dessin.B("#1FFFFFFF"); }; b.MouseLeave += delegate { b.Background = Brushes.Transparent; }; b.MouseLeftButtonUp += delegate { Quitter(clic); }; Mettre(b, 8, y + 6); return y + 44; }
        static Action Page(string cle) { return delegate { Preferences.Ouvrir(cle); }; }

        double FicheWifi()
        {
            bool on = etatWifi == true; Entete("Wi-Fi", on, async v => { try { if (await Ondes.Regler("WiFi", v)) { etatWifi = v; await Task.Delay(v ? 1600 : 300); } } catch (Exception x) { Journal.Noter("radio", x); } if (detail == "wifi" && !ferme) { Actualiser(); Rafraichir(); } }); double y = 48; Trait(y); y += 6;
            Rangee(y, "wifi", on ? detailWifi ?? "Wi-Fi" : Tr._("Wi-Fi désactivé"), on ? Tr._("Connecté") : null, on, null, null); y += 44; y = Voisinage(y, on); return Pied(y, Tr._("Réglages Wi-Fi…"), Page("wifi"));
        }
        double FicheBluetooth()
        {
            bool on = etatBt == true; Entete("Bluetooth", on, async v => { try { if (await Ondes.Regler("Bluetooth", v)) { etatBt = v; await Task.Delay(400); } } catch (Exception x) { Journal.Noter("radio", x); } if (detail == "bluetooth" && !ferme) { Actualiser(); Rafraichir(); } }); double y = 48; Trait(y); y += 6;
            var l = Bt.Liste.Where(a => a.Son || a.Connecte).Take(7).ToList(); if (!on || l.Count == 0) { var m = Mot(on ? Tr._("Aucun appareil pour l’instant.") : Tr._("Bluetooth désactivé"), 12, FontWeights.Normal); m.Opacity = .7; Mettre(m, 17, y + 8); y += 36; }
            else foreach (var a in l) { var q = a; Rangee(y, a.Signe, a.Nom, a.EnCours ? (a.Connecte ? Tr._("Déconnexion…") : Tr._("Connexion…")) : a.Souci ?? (a.Connecte ? Tr._("Connecté") : Tr._("Non connecté")), a.Connecte, a.Connecte && a.Pile >= 0 ? Tr.Pour(a.Pile) : null, !a.Son ? (Action)null : async delegate { try { await Bt.Basculer(q); } catch (Exception x) { Journal.Noter("bluetooth", x); } }); y += 44; }
            Action change = delegate { Dispatcher.BeginInvoke(new Action(delegate { if (detail == "bluetooth" && !ferme && IsLoaded) Rafraichir(); })); }; if (!apercu) { Bt.Change += change; oubli = delegate { Bt.Change -= change; }; } return Pied(y + 4, Tr._("Réglages Bluetooth…"), Page("bluetooth"));
        }
        double FicheSon()
        {
            Entete(Tr._("Son"), null, null); double y = 48; var s = new Glissiere(206, true) { Valeur = Math.Max(0, Materiel.Volume) }; var h = Mettre(new Sym(s.Valeur <= .001 ? "muet" : "son0", 17, Brushes.White), 12, y + 3.5); s.Change = v => { Materiel.Volume = v; son.Valeur = v; Haut(); h.Nom = v <= .001 ? "muet" : "son0"; }; Mettre(s, 40, y); Mettre(new Sym("son", 20, Brushes.White), 254, y + 2); y += 36; Trait(y); y += 8; Sous(Tr._("Sortie"), y); y += 19;
            var l = apercu ? new List<Branche> { new Branche { Nom = "Aurora Buds", Genre = "ecouteurs", Ici = true }, new Branche { Nom = Tr._("Haut-parleurs"), Genre = "enceinte" } } : Sorties.Liste(false); foreach (var x in l.Take(6)) { var q = x; Rangee(y, x.Genre == "bureau" ? "ecran" : x.Genre, x.Nom, null, x.Ici, null, delegate { if (Sorties.Choisir(q.Id)) { Rafraichir(); son.Valeur = Math.Max(0, Materiel.Volume); Haut(); } }); y += 44; }
            return Pied(y + 4, Tr._("Réglages Son…"), Page("son"));
        }
        double FicheEcran()
        {
            Entete(Tr._("Écran"), null, null); double y = 48; var s = new Glissiere(206, true) { Valeur = lum.Valeur, IsEnabled = lum.IsEnabled }; s.Change = v => { Materiel.Luminosite(v); lum.Valeur = v; }; Mettre(new Sym("soleilbas", 17, Brushes.White), 14, y + 3.5); Mettre(s, 40, y); Mettre(new Sym("soleil", 19, Brushes.White), 254, y + 2.5); y += 38; Trait(y); y += 12; int i = 0;
            foreach (var c in new[] { Tuple.Create("apparence", Tr._("Mode sombre"), Materiel.Sombre), Tuple.Create("nocturne", Tr._("Éclairage nocturne"), !apercu && Nuit.Active), Tuple.Create("projeter", Tr._("Recopie de l’écran"), false) })
            {
                var q = c; var b = new Border { Width = 46, Height = 46, CornerRadius = new CornerRadius(23), Background = q.Item3 ? Brushes.White : (Brush)Dessin.B("#2EFFFFFF"), Child = new Sym(q.Item1, 23, q.Item3 ? (Brush)Dessin.B("#1C1C22") : Brushes.White) }; Ui.Grossir(b, b, 1.08); double x = 24 + i++ * 88; Mettre(b, x + 11, y); var t = Mot(q.Item2, 11, FontWeights.Medium); t.Width = 84; t.TextAlignment = TextAlignment.Center; t.TextWrapping = TextWrapping.Wrap; t.MaxHeight = 30; Mettre(t, x - 8, y + 52);
                b.MouseLeftButtonUp += delegate { if (q.Item1 == "apparence") { Materiel.Sombre = !Materiel.Sombre; Rafraichir(); } else if (q.Item1 == "nocturne") { Nuit.Regler(!Nuit.Active); Rafraichir(); } else Quitter(Recopie.Choisir); };
            } return Pied(y + 92, Tr._("Réglages Écran…"), Page("ecran"));
        }

        // --- le grand lecteur : la pochette, l'avancee qu'on peut tirer, le volume et la sortie ---
        TextBlock gTitre, gArtiste, gEcoule, gReste; Border gPochette, gFond; Glissiere gPiste, gVolume; Sym gJouer; Morceau gMorceau; DateTime gLu; DispatcherTimer gTic; const double Cote = 188;
        double FicheMusique()
        {
            const double H = 420; gFond = Mettre(new Border { Width = Largeur, Height = H, CornerRadius = new CornerRadius(26), Opacity = .5, IsHitTestVisible = false }, 0, 0); var b0 = new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Background = Dessin.B("#29FFFFFF"), Child = new Sym("retour", 13, Brushes.White), ToolTip = Tr._("Retour") }; Ui.Reagir(b0, 1.1); b0.MouseLeftButtonUp += delegate { Retour(); }; Mettre(b0, 12, 12);
            gPochette = Mettre(new Border { Width = Cote, Height = Cote, CornerRadius = new CornerRadius(15), Background = Dessin.B("#26FFFFFF"), Child = new Sym("note", 74, Dessin.B("#59FFFFFF")), Effect = new DropShadowEffect { BlurRadius = 24, ShadowDepth = 6, Direction = 270, Opacity = .4 }, RenderTransformOrigin = new Point(.5, .5), RenderTransform = new ScaleTransform(1, 1) }, (Largeur - Cote) / 2, 24);
            gTitre = Mot(titre.Text, 15, FontWeights.SemiBold); gArtiste = Mot(artiste.Text, 13, FontWeights.Normal); gTitre.Width = gArtiste.Width = Largeur - 44; gTitre.TextAlignment = gArtiste.TextAlignment = TextAlignment.Center; gArtiste.Opacity = .72; Mettre(gTitre, 22, 226); Mettre(gArtiste, 22, 247);
            gPiste = Mettre(new Glissiere(Largeur - 44), 22, 270); gEcoule = Mot("", 10.5, FontWeights.Medium); gReste = Mot("", 10.5, FontWeights.Medium); gEcoule.Opacity = gReste.Opacity = .65; gReste.Width = 60; gReste.TextAlignment = TextAlignment.Right; Mettre(gEcoule, 22, 292); Mettre(gReste, Largeur - 82, 292); gPiste.Change = v => { if (gMorceau != null && gMorceau.Duree > 0) { gEcoule.Text = Duree(v * gMorceau.Duree); gReste.Text = "-" + Duree((1 - v) * gMorceau.Duree); } }; gPiste.Pose = async v => { var m = gMorceau; if (m == null || m.Duree <= 0) return; m.Position = v * m.Duree; gLu = DateTime.UtcNow; await Musique.Aller(m.Position); };
            double x = Largeur / 2 - 28 - 74; foreach (var n in new[] { "recul", "jouer", "avance" }) { string q = n; var s = new Sym(n == "jouer" ? "lecture" : n, n == "jouer" ? 40 : 31, Brushes.White); if (n == "jouer") gJouer = s; var b = new Border { Width = 56, Height = 46, Background = Brushes.Transparent, Child = s }; Ui.Grossir(b, s, 1.16); b.MouseLeftButtonUp += delegate { if (q == "jouer") gJouer.Nom = gJouer.Nom == "pauselarge" ? "lecture" : "pauselarge"; Piloter(q); }; Mettre(b, x, 312); x += 74; }
            gVolume = new Glissiere(170) { Valeur = Math.Max(0, Materiel.Volume) }; gVolume.Change = v => { Materiel.Volume = v; son.Valeur = v; Haut(); }; Mettre(new Sym("son0", 16, Brushes.White), 17, 374); Mettre(gVolume, 42, 370); Mettre(new Sym("son", 18, Brushes.White), 218, 373); var so = new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(15), Background = Dessin.B("#29FFFFFF"), Child = new Sym("sortie", 17, Brushes.White), ToolTip = Tr._("Sortie audio") }; Ui.Reagir(so, 1.1); so.MouseLeftButtonUp += delegate { Changer("son"); }; Mettre(so, 248, 367);
            gMorceau = null; gTic = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) }; gTic.Tick += delegate { Avancer(); }; oubli = delegate { gTic.Stop(); }; if (!apercu) { gTic.Start(); morceau = null; Relire(); } return H;
        }
        async void Relire() { try { await Chanson(); } catch (Exception e) { Journal.Noter("musique", e); } }
        void Changer(string cle) { if (detail == null) return; detail = cle; Rafraichir(); Naitre(fiche, 0, 220, 10); }
        static string Duree(double ms) { var t = TimeSpan.FromMilliseconds(Math.Max(0, ms)); return t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : t.ToString(@"m\:ss"); }
        void Avancer()
        {
            var m = gMorceau; if (m == null || m.Duree <= 0) { gEcoule.Text = gReste.Text = ""; gPiste.IsEnabled = false; gPiste.Opacity = .4; return; } if (gPiste.IsMouseCaptured) return; double p = Math.Min(m.Duree, m.Position + (m.Joue ? (DateTime.UtcNow - gLu).TotalMilliseconds : 0)); gPiste.IsEnabled = true; gPiste.Opacity = 1; gPiste.Valeur = p / m.Duree; gEcoule.Text = Duree(p); gReste.Text = "-" + Duree(m.Duree - p);
        }
        // Un morceau change : la pochette se floute, la nouvelle arrive nette, et le fond prend ses couleurs.
        async void Suivre(Morceau m, bool autre)
        {
            var avant = gMorceau; gMorceau = m; gLu = DateTime.UtcNow; gTitre.Text = m == null ? Tr._("Aucune lecture") : m.Titre; gArtiste.Text = m == null ? "" : m.Artiste; gJouer.Nom = m != null && m.Joue ? "pauselarge" : "lecture"; if (!gVolume.IsMouseCaptured) gVolume.Valeur = Math.Max(0, Materiel.Volume); Avancer(); double z = m != null && m.Joue ? 1 : .9; var t = (ScaleTransform)gPochette.RenderTransform; if (Math.Abs(t.ScaleX - z) > .01) { var a = new DoubleAnimation(z, TimeSpan.FromMilliseconds(420)) { EasingFunction = new Elan { Rebond = .35 } }; t.BeginAnimation(ScaleTransform.ScaleXProperty, a); t.BeginAnimation(ScaleTransform.ScaleYProperty, a); }
            if (!autre) return; BitmapSource i = null; if (m != null) { try { var g = await Musique.Lire(true, 480); if (g != null && g.Titre == m.Titre) i = g.Image; } catch (Exception e) { Journal.Noter("musique", e.Message); } } if (detail != "musique" || ferme) return; Illustrer(i);
        }
        void Illustrer(BitmapSource i)
        {
            gPochette.Background = i == null ? (Brush)Dessin.B("#26FFFFFF") : new ImageBrush(i) { Stretch = Stretch.UniformToFill }; gPochette.Child = i == null ? new Sym("note", 74, Dessin.B("#59FFFFFF")) : null; if (!apercu) { gPochette.BeginAnimation(OpacityProperty, Ui.Anim(.2, 1, 260)); } if (i == null) { gFond.Background = null; return; }
            // Le fond : la meme image reduite a quelques points puis agrandie, donc floue sans rien calculer a chaque image.
            var p = new TransformedBitmap(i, new ScaleTransform(7.0 / i.PixelWidth, 9.0 / i.PixelHeight)); p.Freeze(); var b = new ImageBrush(p) { Stretch = Stretch.Fill }; RenderOptions.SetBitmapScalingMode(gFond, BitmapScalingMode.HighQuality); gFond.Background = b;
        }

        // --- agrandir une tuile par son coin ---
        double Vides(Dictionary<string, int[]> ou, int rangs)
        {
            var pris = new bool[rangs + 1, 4]; foreach (var k in ou) { var t = De(k.Key); for (int b = 0; b < t.H; b++) for (int a = 0; a < t.L; a++) pris[k.Value[1] + b, k.Value[0] + a] = true; } bool plus = Y0 + (rangs + 1) * P + 40 < Height; for (int y = 0; y < (plus ? rangs + 1 : rangs); y++) for (int x = 0; x < 4; x++) if (!pris[y, x]) { var e = new Ellipse { Width = U - 4, Height = U - 4, Fill = Dessin.B("#12FFFFFF"), Stroke = Dessin.B("#33FFFFFF"), StrokeThickness = 1.2, IsHitTestVisible = false }; Canvas.SetLeft(e, M + x * P + 2); Canvas.SetTop(e, Y0 + y * P + 2); toile.Children.Insert(0, e); } return plus ? P : 0;
        }
        void Coin(string cle, Plaque p)
        {
            var formes = Formes(De(cle)); double r = Math.Min(p.Rayon, 32) + 1, cx = p.Width - p.Rayon, cy = p.Height - p.Rayon, a0 = .30, a1 = Math.PI / 2 - .30; var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(new Point(cx + r * Math.Cos(a0), cy + r * Math.Sin(a0)), false, false); c.ArcTo(new Point(cx + r * Math.Cos(a1), cy + r * Math.Sin(a1)), new Size(r, r), 0, false, SweepDirection.Clockwise, true, false); } g.Freeze();
            var arc = new Canvas { Width = 1, Height = 1, IsHitTestVisible = false }; arc.Children.Add(new Path { Data = g, Stroke = Brushes.White, StrokeThickness = 4.2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Effect = new DropShadowEffect { BlurRadius = 4, ShadowDepth = 0, Opacity = .35 } }); p.Poser(arc, 0, 0);
            var z = new Border { Width = 28, Height = 28, Background = Brushes.Transparent, Cursor = Cursors.SizeNWSE, ToolTip = Tr._("Tire pour changer la taille") }; p.Poser(z, cx + r * .707 - 15, cy + r * .707 - 15); var depuis = new Point(); int[] forme = null; Boite b = null; bool bouge = false; int L0 = De(cle).L, H0 = De(cle).H;
            Func<int[], Size> taille = f => new Size(f[0] * P - E, f[1] * P - E); Action fin = delegate
            {
                if (forme == null) return; var f = forme; forme = null; essai = null; if (!bouge) { int i = Array.FindIndex(formes, x => x[0] == L0 && x[1] == H0); f = formes[(i + 1) % formes.Length]; } Tailler(cle, f); int n; var ou = Ranger(Ordre, out n)[cle]; var s = taille(f); if (b != null) { b.Viser(new Rect(M + ou[0] * P, Y0 + ou[1] * P, s.Width, s.Height), f[1] == 2 ? 30 : f[0] == 4 ? 22 : 32); nappe.Tenir = false; b = null; } Plus(bouge ? 210 : 60, delegate { if (edition && pris == null) Construire(false); });
            };
            z.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; if (formes.Length < 2) return; depuis = e.GetPosition(toile); forme = new[] { L0, H0 }; bouge = false; z.CaptureMouse(); }; z.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; fin(); z.ReleaseMouseCapture(); }; z.LostMouseCapture += delegate { fin(); };
            z.MouseMove += delegate(object o, MouseEventArgs e)
            {
                if (forme == null || !z.IsMouseCaptured) return; var q = e.GetPosition(toile); var d = q - depuis; if (!bouge) { if (d.Length < 5) return; bouge = true; Panel.SetZIndex(p, 40); foreach (var x in p.Children.OfType<UIElement>().Skip(3)) if (x != z) x.BeginAnimation(OpacityProperty, Ui.Anim(1, .22, 140)); if (Nappe.Possible) { nappe.Allumer(7); nappe.Tenir = true; b = nappe.Liberer(p); b.Raideur = 640; b.Frein = 42; } }
                double lo = taille(formes[0]).Width, la = taille(formes[formes.Length - 1]).Width, ho = formes.Min(f => taille(f).Height), ha = formes.Max(f => taille(f).Height), w = Math.Max(lo - 8, Math.Min(la + 10, p.Width + d.X)), h = Math.Max(ho - 6, Math.Min(ha + 10, p.Height + d.Y)); if (b != null) b.Viser(new Rect(p.Margin.Left, p.Margin.Top, w, h), Math.Min(32, Math.Min(w, h) / 2));
                var mieux = formes.OrderBy(f => { var s = taille(f); return Math.Abs(s.Width - w) + Math.Abs(s.Height - h); }).First(); if (mieux[0] == forme[0] && mieux[1] == forme[1]) return; forme = mieux; essai = Tuple.Create(cle, mieux); int n; var ou = Ranger(Ordre, out n); foreach (var k in ou) if (k.Key != cle && tuiles.ContainsKey(k.Key)) Glisser(tuiles[k.Key], k.Value);
            };
        }

        // --- la galerie, a cote du centre de controle ---
        GalerieCentre galerie; void Garnison() { if (galerie != null || apercu) return; galerie = new GalerieCentre(this, Left - GalerieCentre.L + 4, Top); galerie.Closed += delegate { galerie = null; }; galerie.Show(); }
        internal bool Affichee(string cle) { return tuiles.ContainsKey(cle); }
        // Une commande tiree depuis la galerie : elle arrive sous la souris et se range la ou on la lache.
        internal void Attraper(string cle)
        {
            if (!edition || ferme) return; if (!tuiles.ContainsKey(cle)) Choisir(cle, true); if (!tuiles.ContainsKey(cle)) return; var p = tuiles[cle]; Prendre(cle, p, p.Children.OfType<Border>().Last(b => b.Cursor == Cursors.SizeAll), new Point(p.Margin.Left + p.Width / 2, p.Margin.Top + p.Height / 2)); Tirer(Mouse.GetPosition(toile));
        }
        internal static IEnumerable<string[]> Catalogue(string genre, string mot) { return Tuiles.Where(t => (genre == "tout" || t.Genre == genre) && (string.IsNullOrEmpty(mot) || Applis.Norm(t.Nom).Contains(Applis.Norm(mot)))).Select(t => new[] { t.Cle, t.Nom, t.Signe }); }
        internal static void Mettre(string cle, bool oui) { Choisir(cle, oui); }
    }

    // Toutes les commandes, rangees par famille : un clic l'ajoute, ou on la fait glisser jusqu'a sa place.
    class GalerieCentre : Vitre
    {
        public const double L = 520, H = 470; const double B = 22; readonly Centre centre; readonly Canvas toile = new Canvas(); readonly Canvas grille = new Canvas(); readonly StackPanel familles = new StackPanel(); readonly TextBox champ = Ui.Champ(12.5); readonly Zone zone; string genre = "tout"; bool ferme; readonly Defileur vue;
        public GalerieCentre(Centre c, double x, double y)
        {
            centre = c; Ui.Preparer(this, true); Title = "GlowUp - commandes"; ShowActivated = false; Width = L; Height = H; Left = x; Top = y; zone = Verre.Ecran((int)x, (int)y, (int)L, (int)H, 7); Content = toile;
            var p = new Plaque(B, 12, L - 2 * B, H - 34, 24); p.Cuire(zone, x, y, .30); toile.Children.Add(p); p.Poser(new Border { Width = p.Width - 2, Height = p.Height - 2, CornerRadius = new CornerRadius(23), Background = Dessin.B("#70141418"), IsHitTestVisible = false }, 1, 1); var t = new TextBlock { Text = Tr._("Commandes"), FontSize = 15, FontWeight = FontWeights.SemiBold }; p.Poser(t, 20, 17); var sous = new TextBlock { Text = Tr._("Clique pour ajouter, ou fais glisser jusqu’à sa place."), FontSize = 11, Opacity = .7 }; p.Poser(sous, 20, 38);
            var cherche = new Border { Width = 150, Height = 28, CornerRadius = new CornerRadius(14), Background = Dessin.B("#26FFFFFF") }; var g = new Grid(); g.Children.Add(new Sym("loupe", 14, Dessin.B("#B3FFFFFF")) { HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(9, 0, 0, 0) }); var aide = new TextBlock { Text = Tr._("Rechercher"), Opacity = .5, FontSize = 12.5, Margin = new Thickness(30, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false }; g.Children.Add(aide); champ.Margin = new Thickness(29, 0, 8, 0); champ.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(champ); cherche.Child = g; p.Poser(cherche, L - 2 * B - 168, 18); champ.TextChanged += delegate { aide.Visibility = champ.Text.Length > 0 ? Visibility.Hidden : Visibility.Visible; Remplir(); };
            familles.Width = 132; p.Poser(familles, 12, 66); foreach (var f in new[] { new[] { "tout", Tr._("Toutes"), "grille" }, new[] { "reseau", Tr._("Connexions"), "wifi" }, new[] { "son", Tr._("Son et musique"), "note" }, new[] { "affichage", Tr._("Affichage"), "soleil" }, new[] { "outils", Tr._("Outils"), "calcul" }, new[] { "systeme", Tr._("Système"), "reglages" } }) { var q = f; var d = new StackPanel { Orientation = Orientation.Horizontal }; d.Children.Add(new Sym(q[2], 16, Brushes.White) { Margin = new Thickness(9, 0, 8, 0) }); d.Children.Add(new TextBlock { Text = q[1], FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center }); var b = new Border { Height = 30, CornerRadius = new CornerRadius(9), Child = d, Tag = q[0], Background = Brushes.Transparent, Margin = new Thickness(0, 0, 0, 2) }; b.MouseLeftButtonUp += delegate { genre = q[0]; Remplir(); vue.Poser(0); }; familles.Children.Add(b); }
            grille.Width = 312; vue = new Defileur(grille, 0) { Width = 318, Height = H - 34 - 74 }; p.Poser(vue, 152, 66); Remplir(); toile.Opacity = 0; toile.RenderTransform = new TranslateTransform(26, 0); Loaded += delegate { toile.BeginAnimation(OpacityProperty, Ui.Anim(0, 1, 200)); ((TranslateTransform)toile.RenderTransform).BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(26, 0, TimeSpan.FromMilliseconds(420)) { EasingFunction = new Elan { Rebond = .25 } }); };
            Deactivated += delegate { Dispatcher.BeginInvoke(new Action(delegate { if (!ferme && !centre.IsActive && !IsActive) centre.Close(); }), DispatcherPriority.Input); }; KeyDown += delegate(object o, KeyEventArgs k) { if (k.Key == Key.Escape) { if (champ.Text.Length > 0) champ.Text = ""; else centre.Activate(); } }; Closing += delegate { ferme = true; };
        }
        public void Partir() { if (ferme) return; ferme = true; var a = Ui.Anim(1, 0, 140); a.Completed += delegate { Close(); }; toile.BeginAnimation(OpacityProperty, a); }
        public void Remplir()
        {
            foreach (Border b in familles.Children) b.Background = (string)b.Tag == genre ? Dessin.B("#33FFFFFF") : Brushes.Transparent; grille.Children.Clear(); int i = 0; foreach (var c in Centre.Catalogue(champ.Text.Length > 0 ? "tout" : genre, champ.Text))
            {
                var q = c; bool la = centre.Affichee(q[0]); var pile = new Canvas { Width = 74, Height = 84 }; var rond = new Border { Width = 50, Height = 50, CornerRadius = new CornerRadius(25), Background = Dessin.B(la ? "#14FFFFFF" : "#2EFFFFFF"), Child = new Sym(q[2], 23, Dessin.B(la ? "#80FFFFFF" : "#FFFFFFFF")) }; Canvas.SetLeft(rond, 12); Canvas.SetTop(rond, 4); pile.Children.Add(rond);
                var pastille = new Border { Width = 17, Height = 17, CornerRadius = new CornerRadius(8.5), Background = Dessin.B(la ? "#8E8E98" : "#34C759"), Child = new Sym(la ? "moins" : "plus", 12, Brushes.White), IsHitTestVisible = false }; Canvas.SetLeft(pastille, 9); Canvas.SetTop(pastille, 1); pile.Children.Add(pastille);
                var t = new TextBlock { Text = q[1], FontSize = 10.5, Width = 74, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, MaxHeight = 28, LineHeight = 13, LineStackingStrategy = LineStackingStrategy.BlockLineHeight, TextTrimming = TextTrimming.CharacterEllipsis, Opacity = la ? .6 : .95 }; Canvas.SetTop(t, 57); pile.Children.Add(t);
                var f = new Border { Background = Brushes.Transparent, Child = pile, ToolTip = la ? Tr._("Retirer") : Tr._("Ajouter") }; Ui.Grossir(f, rond, 1.1); Canvas.SetLeft(f, 2 + i % 4 * 77); Canvas.SetTop(f, i / 4 * 90); grille.Children.Add(f); i++; Point? d = null; f.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { d = e.GetPosition(this); }; f.MouseLeave += delegate { if (Mouse.LeftButton != MouseButtonState.Pressed) d = null; };
                f.MouseMove += delegate(object o, MouseEventArgs e) { if (d == null || la || e.LeftButton != MouseButtonState.Pressed || (e.GetPosition(this) - d.Value).Length < 6) return; d = null; centre.Attraper(q[0]); }; f.MouseLeftButtonUp += delegate { if (d == null) return; d = null; Centre.Mettre(q[0], !la); };
            }
            grille.Height = Math.Max(10, (i + 3) / 4 * 90);
        }
    }
}
