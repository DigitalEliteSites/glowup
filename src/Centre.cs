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
        double v; public Action<double> Change;
        public Glissiere(double l)
        {
            Width = l; Height = 24; Background = Brushes.Transparent; Children.Add(piste); Children.Add(plein); Children.Add(bouton);
            MouseEnter += delegate { bouton.BeginAnimation(OpacityProperty, Ui.Anim(bouton.Opacity, 1, 120)); }; MouseLeave += delegate { if (!IsMouseCaptured) bouton.BeginAnimation(OpacityProperty, Ui.Anim(bouton.Opacity, 0, 220)); };
            MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { CaptureMouse(); Suivre(e); e.Handled = true; }; MouseMove += delegate(object o, MouseEventArgs e) { if (IsMouseCaptured) Suivre(e); };
            MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { ReleaseMouseCapture(); if (!IsMouseOver) bouton.BeginAnimation(OpacityProperty, Ui.Anim(1, 0, 220)); e.Handled = true; };
        }
        void Suivre(MouseEventArgs e) { Valeur = e.GetPosition(this).X / Width; if (Change != null) Change(v); }
        public void Rouler(int d) { Valeur = v + (d > 0 ? .05 : -.05); if (Change != null) Change(v); }
        public double Valeur { get { return v; } set { v = Math.Max(0, Math.Min(1, value)); plein.Width = Math.Max(5, v * Width); bouton.Margin = new Thickness(v * (Width - 24), 0, 0, 0); } }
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
            new Commande { Cle = "capture", Nom = Tr._("Capture d’écran"), Signe = "capture", Agir = delegate { Ouvrir("ms-screenclip:"); } },
            new Commande { Cle = "nocturne", Nom = Tr._("Éclairage nocturne"), Signe = "nocturne", Agir = delegate { Ouvrir("ms-settings:nightlight"); } },
            new Commande { Cle = "verrou", Nom = Tr._("Verrouiller"), Signe = "cadenas", Agir = delegate { W32.LockWorkStation(); } },
            new Commande { Cle = "launchpad", Nom = Tr._("Launchpad"), Signe = "grille", Agir = Launchpad.Basculer },
            new Commande { Cle = "bureau", Nom = Tr._("Bureau"), Signe = "bureau", Agir = delegate { W32.ToucheWin(0x44); } },
            new Commande { Cle = "reglages", Nom = Tr._("Réglages"), Signe = "reglages", Agir = delegate { Ouvrir("ms-settings:"); } } };
        static List<Commande> Choisies { get { var c = Reglages.Texte("commandes", "apparence,launchpad,calcul,minuteur,capture,verrou").Split(','); return c.Select(k => Toutes.FirstOrDefault(x => x.Cle == k)).Where(x => x != null).ToList(); } }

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
        }

        Plaque Poser(int col, double y, int nc, double h, double r)
        {
            var p = new Plaque(M + col * P, y, nc * U + (nc - 1) * E, h, r); p.Cuire(zone, Left, Top, .16); Canvas.SetLeft(p, 0); Canvas.SetTop(p, 0); toile.Children.Add(p); plaques.Add(p); return p;
        }

        void Construire(bool animer)
        {
            foreach (var x in new FrameworkElement[] { lum, son, hp, titre, artiste, pochette, transport, jouer }) { var g = x.Parent as Panel; if (g != null) g.Children.Remove(x); var d = x.Parent as Border; if (d != null) d.Child = null; }
            toile.Children.Clear(); plaques.Clear(); transport.Children.Clear(); const double y0 = 12;
            wifi = new Interrupteur(Poser(0, y0, 2, U, 32), "wifi", "Wi-Fi", "WiFi"); wifi.Detail = delegate { Quitter(delegate { Ouvrir("ms-availablenetworks:"); }); };
            bt = new Interrupteur(Poser(0, y0 + P, 2, U, 32), "bluetooth", "Bluetooth", "Bluetooth"); bt.Detail = delegate { Quitter(delegate { Ouvrir("ms-settings:bluetooth"); }); };
            var part = new Interrupteur(Poser(0, y0 + 2 * P, 2, U, 32), "partage", Tr._("Partage"), null); part.Montrer(true, Tr._("À proximité")); part.Detail = delegate { Quitter(delegate { Ouvrir("ms-settings:crossdevice"); }); };

            var m = Poser(2, y0, 2, 2 * U + E, 30); m.Poser(pochette, 14, 14); pochette.Child = pochette.Child ?? new Sym("note", 20, Dessin.B("#66FFFFFF")); titre.Width = artiste.Width = 112; m.Poser(titre, 14, 64); m.Poser(artiste, 14, 80);
            foreach (var n in new[] { "recul", "jouer", "avance" }) { string q = n; var b = new Border { Width = 40, Height = 32, Background = Brushes.Transparent, Child = n == "jouer" ? jouer : new Sym(n, 22, Brushes.White) }; b.MouseLeftButtonUp += async delegate(object o, MouseButtonEventArgs e) { e.Handled = true; try { await Musique.Agir(q); await Task.Delay(250); await Chanson(); } catch (Exception x) { Journal.Noter("musique", x); } }; Ui.Grossir(b, (FrameworkElement)b.Child, 1.18); transport.Children.Add(b); }
            m.Poser(transport, 10, 100);

            Rond(Poser(2, y0 + 2 * P, 1, U, 32), "fenetres", Tr._("Toutes les fenêtres"), delegate { Quitter(delegate { W32.ToucheWin(0x09); }); });
            Rond(Poser(3, y0 + 2 * P, 1, U, 32), "projeter", Tr._("Recopie de l’écran"), delegate { Quitter(delegate { W32.ToucheWin(0x4B); }); });
            var c = Choisies; for (int i = 0; i < 2 && i < c.Count; i++) Petit(c[i], Poser(i, y0 + 3 * P, 1, U, 32));
            var foc = Poser(2, y0 + 3 * P, 2, U, 32); Bulle(foc, "lune", false); foc.Poser(Mot(Tr._("Concentration"), 11, FontWeights.SemiBold), 53, 25); foc.Clic = delegate { Quitter(delegate { Ouvrir("ms-settings:focus"); }); };

            var pl = Poser(0, y0 + 4 * P, 4, U, 22); pl.Poser(Mot(Tr._("Écran"), 12.5, FontWeights.SemiBold), 16, 11); pl.Poser(new Sym("soleilbas", 17, Brushes.White), 14, 34); pl.Poser(lum, 42, 30.5); pl.Poser(new Sym("soleil", 19, Brushes.White), 249, 33); pl.MouseWheel += delegate(object o, MouseWheelEventArgs e) { lum.Rouler(e.Delta); };
            var ps = Poser(0, y0 + 5 * P, 4, U, 22); ps.Poser(Mot(Tr._("Son"), 12.5, FontWeights.SemiBold), 16, 11); ps.Poser(hp, 11, 34); ps.Poser(son, 38, 30.5); ps.Poser(new Sym("son", 20, Brushes.White), 214, 32.5); ps.MouseWheel += delegate(object o, MouseWheelEventArgs e) { son.Rouler(e.Delta); };
            var so = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Background = Dessin.B("#33FFFFFF"), Child = new Sym("sortie", 16, Brushes.White), ToolTip = Tr._("Sortie audio") }; so.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Quitter(delegate { Ouvrir("ms-settings:apps-volume"); }); }; Ui.Reagir(so, 1.1); ps.Poser(so, 243, 28);

            double y = y0 + 6 * P; int k = 0; for (int i = 2; i < c.Count; i++, k++) Petit(c[i], Poser(k % 4, y + k / 4 * P, 1, U, 32)); if (k > 0) y += ((k + 3) / 4) * P;
            if (edition)
            {
                var reste = Toutes.Where(x => !c.Contains(x)).ToList(); var fond = Poser(0, y, 4, 34 + ((reste.Count + 3) / 4) * 62 + (reste.Count == 0 ? 6 : 0), 22); fond.Poser(Mot(reste.Count == 0 ? Tr._("Toutes les commandes sont affichées") : Tr._("Ajouter une commande"), 12, FontWeights.SemiBold), 16, 11);
                for (int i = 0; i < reste.Count; i++) { var x = reste[i]; var b = new Border { Width = 46, Height = 46, CornerRadius = new CornerRadius(23), Background = Dessin.B("#2EFFFFFF"), Child = new Sym(x.Signe, 21, Brushes.White), ToolTip = x.Nom }; Ui.Reagir(b, 1.08); fond.Poser(b, 13 + i % 4 * 70, 36 + i / 4 * 60); Badge(fond, "plus", "#34C759", 13 + i % 4 * 70 - 4, 36 + i / 4 * 60 - 4); b.MouseLeftButtonUp += delegate { Choisir(x.Cle, true); }; }
                y += 7;
            }
            double lb = edition ? 74 : 156; var mod = new Plaque(edition ? M + Largeur - lb - 9 : M + (Largeur - lb) / 2, y, lb, edition ? 24 : 28, edition ? 12 : 14); mod.Cuire(zone, Left, Top, .16); toile.Children.Add(mod); plaques.Add(mod); var tm = Mot(edition ? Tr._("Terminé") : Tr._("Modifier les commandes"), 11.5, FontWeights.Medium); tm.TextAlignment = TextAlignment.Center; tm.Width = lb; mod.Poser(tm, 0, edition ? 5 : 7);
            mod.Clic = delegate { edition = !edition; Construire(false); };
            if (animer) for (int i = 0; i < plaques.Count; i++) plaques[i].Entrer((int)(plaques[i].Margin.Top / P) * 16);
        }

        void Badge(Plaque p, string signe, string couleur, double x, double y) { p.Poser(new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(9), Background = Dessin.B(couleur), Child = new Sym(signe, 13, Brushes.White), IsHitTestVisible = false }, x, y); }
        static void Choisir(string cle, bool oui) { var l = Choisies.Select(x => x.Cle).ToList(); if (oui) { if (!l.Contains(cle)) l.Add(cle); } else l.Remove(cle); Reglages.Ecrire("commandes", string.Join(",", l)); if (ouvert != null) ouvert.Construire(false); }

        void Petit(Commande c, Plaque p)
        {
            Action peindre = null; Sym s = null; Border rond = null;
            s = new Sym(c.Signe, 25, Brushes.White); rond = new Border { Width = U, Height = U, CornerRadius = new CornerRadius(32), Child = s, IsHitTestVisible = false }; p.Poser(rond, 0, 0); p.ToolTip = c.Nom;
            peindre = delegate { bool a = c.Actif != null && c.Actif(); rond.Background = a ? Dessin.B("#EBFFFFFF") : Brushes.Transparent; s.Couleur = a ? Dessin.B("#1C1C22") : Brushes.White; }; peindre();
            if (edition) { Badge(p, "moins", "#8E8E98", -3, -3); p.Clic = delegate { Choisir(c.Cle, false); }; }
            else p.Clic = delegate { if (c.Reste) { c.Agir(); peindre(); } else Quitter(c.Agir); };
        }
        void Rond(Plaque p, string signe, string aide, Action a) { p.Poser(new Border { Width = U, Height = U, Child = new Sym(signe, 27, Brushes.White), IsHitTestVisible = false }, 0, 0); p.ToolTip = aide; p.Clic = a; }
        static void Bulle(Plaque p, string signe, bool allume) { p.Poser(new Border { Width = 36, Height = 36, CornerRadius = new CornerRadius(18), Background = allume ? Brushes.White : Dessin.B("#33FFFFFF"), Child = new Sym(signe, 21, allume ? Dessin.B("#0A7BFF") : Brushes.White) }, 13, 14); }

        void Haut() { hp.Nom = son.Valeur <= .001 ? "muet" : "son0"; }

        async void Actualiser()
        {
            try
            {
                var e = await Ondes.Lire(); string n = await Task.Run(delegate { return Ondes.Reseau(); }); if (ferme) return;
                wifi.Montrer(e["WiFi"], e["WiFi"] == true ? n ?? Tr._("Non connecté") : e["WiFi"] == false ? Tr._("Désactivé") : Tr._("Absent")); bt.Montrer(e["Bluetooth"], e["Bluetooth"] == true ? Tr._("Activé") : e["Bluetooth"] == false ? Tr._("Désactivé") : Tr._("Absent"));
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
