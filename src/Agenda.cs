// GlowUp, le volet de l'heure : la date, un calendrier qu'on feuillette et les notifications en attente. Rien n'est garde ni envoye. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace GlowUp
{
    class Agenda : Vitre
    {
        const double L = 316; const int M = Verre.Marge; static Agenda ouvert; static DateTime clos; public static Action<bool> Etat; static List<Avis> derniers = new List<Avis>();
        readonly Grid corps = new Grid(); readonly bool essai; bool ferme; DateTime mois = Premier(DateTime.Today); Grid jours; TextBlock nomMois; StackPanel pile; Defileur rouleau; List<Avis> avis; double hautListe; DispatcherTimer tic; TextBlock compte;

        public static async void Basculer()
        {
            if (ouvert != null) { ouvert.Quitter(null); return; } if ((DateTime.Now - clos).TotalMilliseconds < 300) return; clos = DateTime.Now; // un second clic pendant la lecture n'ouvre pas deux volets
            var t = Task.Run(() => Notifs.Tous()); await Task.WhenAny(t, Task.Delay(260)); if (ouvert != null) return; if (t.IsCompleted && !t.IsFaulted) derniers = t.Result; ouvert = new Agenda(false, derniers); Ui.Devant(ouvert); if (Etat != null) Etat(true);
            if (!t.IsCompleted) { try { var l = await t; derniers = l; if (ouvert != null && !ouvert.ferme && Marque(l) != Marque(ouvert.avis)) ouvert.Refaire(l); } catch (Exception e) { Journal.Noter("agenda", e.GetType().Name); } }
        }
        static string Marque(List<Avis> l) { return string.Join(",", l.Select(a => a.Id)); }
        static DateTime Premier(DateTime j) { return new DateTime(j.Year, j.Month, 1); }

        Agenda(bool ap, List<Avis> l)
        {
            essai = ap; avis = l; Ui.Preparer(this, true); Title = "GlowUp - agenda"; FontFamily = Police.Texte; TextOptions.SetTextFormattingMode(corps, TextFormattingMode.Display); Content = corps; Top = 34 - M; Left = SystemParameters.PrimaryScreenWidth - L - 10 - M; Width = L + 2 * M; Bati(); if (ap) return;
            Deactivated += delegate { Quitter(null); }; Closing += delegate { ferme = true; if (tic != null) tic.Stop(); if (rouleau != null) rouleau.Arreter(); }; Closed += delegate { if (ouvert == this) ouvert = null; }; KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Escape) Quitter(null); else if (e.Key == Key.Left) Tourner(-1); else if (e.Key == Key.Right) Tourner(1); };
            var g = new TranslateTransform(); corps.RenderTransform = g; g.BeginAnimation(TranslateTransform.XProperty, Ui.Anim(34, 0, 260)); corps.BeginAnimation(OpacityProperty, Ui.Anim(0, 1, 160));
        }
        void Quitter(Action apres) { if (ferme) return; ferme = true; clos = DateTime.Now; if (Etat != null) Etat(false); if (ouvert == this) ouvert = null; var a = Ui.Anim(1, 0, 130); a.Completed += delegate { Close(); if (apres != null) try { apres(); } catch (Exception e) { Journal.Noter("agenda", e); } }; corps.BeginAnimation(OpacityProperty, a); }
        // La liste a change : le volet reprend sa hauteur. Il s'efface du verre avant de le refaire, sinon il s'y verrait lui-meme.
        void Refaire(List<Avis> l) { avis = l; if (tic != null) tic.Stop(); Verre.Effacer(this); Bati(); Verre.Rendre(this); }

        static TextBlock T(string t, double c, FontWeight f, double o) { return new TextBlock { Text = t, FontSize = c, FontWeight = f, Opacity = o, TextTrimming = TextTrimming.CharacterEllipsis }; }
        void Bati()
        {
            corps.Children.Clear(); pile = new StackPanel { Margin = new Thickness(16, 14, 16, 14), Width = L - 32 }; System.Windows.Documents.TextElement.SetFontFamily(pile, Police.Texte); TextOptions.SetTextFormattingMode(pile, TextOptions.GetTextFormattingMode(this)); var j = DateTime.Today; string js = j.ToString("dddd", Tr.C); var a = T(char.ToUpper(js[0]) + js.Substring(1), 13, FontWeights.SemiBold, 1); a.Foreground = Dessin.B("#FF6961"); pile.Children.Add(a); var b = T(j.ToString(Tr.Francais ? "d MMMM yyyy" : "MMMM d, yyyy", Tr.C), 23, FontWeights.SemiBold, 1); b.FontFamily = Police.Titre; b.Margin = new Thickness(0, 0, 0, 12); pile.Children.Add(b); Calendrier(); if (compterIci) Minuteur();
            var tete = new DockPanel { Margin = new Thickness(2, 16, 0, 8), LastChildFill = true }; if (avis.Count > 0) { var v = Rond("croix", 11, 22); v.ToolTip = Tr._("Tout effacer"); v.MouseLeftButtonUp += delegate { Notifs.Vider(); derniers = new List<Avis>(); Refaire(derniers); }; DockPanel.SetDock(v, Dock.Right); tete.Children.Add(v); } tete.Children.Add(T(Tr._("Notifications"), 14, FontWeights.SemiBold, 1)); pile.Children.Add(tete);
            var s = new StackPanel(); if (avis.Count == 0) { var n = T(Notifs.Permis ? Tr._("Rien de nouveau") : Tr._("GlowUp n’a pas le droit de lire les notifications."), 12.5, FontWeights.Normal, .6); n.TextWrapping = TextWrapping.Wrap; n.Margin = new Thickness(2, 0, 0, 4); s.Children.Add(n); } else foreach (var x in avis) s.Children.Add(Carte(x));
            System.Windows.Documents.TextElement.SetFontFamily(s, Police.Texte); TextOptions.SetTextFormattingMode(s, TextOptions.GetTextFormattingMode(this)); s.Measure(new Size(L - 32, 4000)); pile.Measure(new Size(L, 4000)); double reste = SystemParameters.PrimaryScreenHeight - 34 - 14 - pile.DesiredSize.Height - 34; hautListe = Math.Max(60, Math.Min(reste, s.DesiredSize.Height)); if (s.DesiredSize.Height > hautListe + 1) { rouleau = new Defileur(s, -8) { Height = hautListe }; pile.Children.Add(rouleau); } else pile.Children.Add(s);
            var bas = T(Tr._("Réglages Notifications…"), 11.5, FontWeights.Medium, .6); bas.HorizontalAlignment = HorizontalAlignment.Left; bas.Margin = new Thickness(2, 10, 0, 0); bas.MouseEnter += delegate { bas.Opacity = 1; }; bas.MouseLeave += delegate { bas.Opacity = .6; }; bas.MouseLeftButtonUp += delegate { Quitter(delegate { Preferences.Ouvrir("notifications"); }); }; pile.Children.Add(bas);
            pile.Measure(new Size(L, 4000)); double h = Math.Ceiling(pile.DesiredSize.Height), x0 = Left + M; Height = h + 2 * M; corps.Margin = new Thickness(M); var z = essai ? Verre.Papier((int)x0, 34, (int)L, (int)h, 16) : Verre.Ecran((int)x0, 34, (int)L, (int)h, 16); corps.Children.Add(Verre.Plaque(Verre.Cuire(z, x0, 34, L, h, 24, .56, .4))); corps.Children.Add(pile);
        }
        Border Rond(string signe, double t, double c) { var b = new Border { Width = c, Height = c, CornerRadius = new CornerRadius(c / 2), Background = Dessin.B("#24FFFFFF"), Child = new Sym(signe, t, Brushes.White) }; Ui.Reagir(b, 1.08); return b; }

        // --- le calendrier : fleches, molette ou touches gauche et droite ---
        void Calendrier()
        {
            var c = new StackPanel { Margin = new Thickness(10, 9, 10, 10) }; var h = new DockPanel { LastChildFill = true, Margin = new Thickness(6, 0, 0, 7) }; var d = Rond("suite", 11, 22); d.MouseLeftButtonUp += delegate { Tourner(1); }; var g = Rond("retour", 11, 22); g.Margin = new Thickness(0, 0, 6, 0); g.MouseLeftButtonUp += delegate { Tourner(-1); }; DockPanel.SetDock(d, Dock.Right); DockPanel.SetDock(g, Dock.Right); h.Children.Add(d); h.Children.Add(g); nomMois = T("", 13, FontWeights.SemiBold, 1); nomMois.VerticalAlignment = VerticalAlignment.Center; nomMois.Background = Brushes.Transparent; nomMois.ToolTip = Tr._("Revenir à aujourd’hui"); nomMois.MouseLeftButtonUp += delegate { mois = Premier(DateTime.Today); Remplir(); }; h.Children.Add(nomMois); c.Children.Add(h);
            jours = new Grid(); for (int i = 0; i < 7; i++) jours.ColumnDefinitions.Add(new ColumnDefinition()); for (int i = 0; i < 7; i++) jours.RowDefinitions.Add(new RowDefinition { Height = new GridLength(i == 0 ? 20 : 27) }); c.Children.Add(jours); var b = new Border { CornerRadius = new CornerRadius(16), Background = Dessin.B("#1AFFFFFF"), Child = c }; b.MouseWheel += delegate(object o, MouseWheelEventArgs e) { e.Handled = true; Tourner(e.Delta > 0 ? -1 : 1); }; pile.Children.Add(b); Remplir();
        }
        void Tourner(int n) { mois = mois.AddMonths(n); Remplir(); jours.BeginAnimation(OpacityProperty, Ui.Anim(.2, 1, 180)); }
        void Remplir()
        {
            string n = mois.ToString("MMMM yyyy", Tr.C); nomMois.Text = char.ToUpper(n[0]) + n.Substring(1); jours.Children.Clear(); int d0 = (int)Tr.C.DateTimeFormat.FirstDayOfWeek; for (int i = 0; i < 7; i++) { var t = T(Tr.C.DateTimeFormat.GetAbbreviatedDayName((DayOfWeek)((i + d0) % 7)).Substring(0, 1).ToUpper(Tr.C), 10.5, FontWeights.SemiBold, .5); t.HorizontalAlignment = HorizontalAlignment.Center; Grid.SetColumn(t, i); jours.Children.Add(t); }
            int vide = ((int)mois.DayOfWeek - d0 + 7) % 7; var j = mois.AddDays(-vide); for (int k = 0; k < 42; k++, j = j.AddDays(1))
            {
                bool ici = j.Month == mois.Month, auj = j == DateTime.Today, fin = j.DayOfWeek == DayOfWeek.Saturday || j.DayOfWeek == DayOfWeek.Sunday; var c = new Grid { Width = 25, Height = 25 }; if (auj) c.Children.Add(new Ellipse { Fill = Dessin.B("#FF453A") }); var t = T(j.Day.ToString(), 12, auj ? FontWeights.SemiBold : FontWeights.Normal, auj ? 1 : !ici ? .24 : fin ? .6 : .95); t.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center; c.Children.Add(t); Grid.SetColumn(c, k % 7); Grid.SetRow(c, 1 + k / 7); jours.Children.Add(c);
            }
        }

        // --- une notification : un clic ouvre l'application, la croix la range ---
        Border Carte(Avis a)
        {
            var d = new DockPanel { LastChildFill = true }; var i = a.Image != null ? (FrameworkElement)new Image { Source = a.Image, Width = 30, Height = 30 } : new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(8), Background = Dessin.B("#3A3A44"), Child = new Sym("cloche", 17, Brushes.White) }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); i.VerticalAlignment = VerticalAlignment.Top; i.Margin = new Thickness(0, 1, 10, 0); DockPanel.SetDock(i, Dock.Left); d.Children.Add(i);
            var s = new StackPanel(); var h = new DockPanel(); var q = T(Quand(a.Quand), 11, FontWeights.Normal, .55); q.Margin = new Thickness(8, 1, 0, 0); DockPanel.SetDock(q, Dock.Right); h.Children.Add(q); h.Children.Add(T(a.Titre, 12.5, FontWeights.SemiBold, 1)); s.Children.Add(h); if (!string.IsNullOrEmpty(a.Texte)) { var t = T(a.Texte, 12, FontWeights.Normal, .75); t.TextWrapping = TextWrapping.Wrap; t.MaxHeight = 32; t.LineHeight = 16; t.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; s.Children.Add(t); } d.Children.Add(s);
            var g = new Grid(); g.Children.Add(d); var x = Rond("croix", 9, 18); x.Background = Dessin.B("#55555E"); x.HorizontalAlignment = HorizontalAlignment.Left; x.VerticalAlignment = VerticalAlignment.Top; x.Margin = new Thickness(-14, -13, 0, 0); x.Visibility = Visibility.Hidden; g.Children.Add(x); var b = new Border { CornerRadius = new CornerRadius(14), Background = Dessin.B("#1AFFFFFF"), Padding = new Thickness(10, 9, 11, 9), Margin = new Thickness(0, 0, 0, 7), Child = g };
            b.MouseEnter += delegate { b.Background = Dessin.B("#2BFFFFFF"); x.Visibility = Visibility.Visible; }; b.MouseLeave += delegate { b.Background = Dessin.B("#1AFFFFFF"); x.Visibility = Visibility.Hidden; }; b.MouseLeftButtonUp += delegate { Quitter(delegate { Notifs.Ouvrir(a); }); };
            x.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Notifs.Jeter(a.Id); derniers = avis.Where(k => k != a).ToList(); Refaire(derniers); }; return b;
        }
        static string Quand(DateTime m) { var d = DateTime.Now - m; if (d.TotalMinutes < 1) return Tr._("à l’instant"); if (d.TotalMinutes < 60) return (int)d.TotalMinutes + Tr._(" min"); if (m.Date == DateTime.Today) return m.ToString("t", Tr.C); if (m.Date == DateTime.Today.AddDays(-1)) return Tr._("hier"); return m.ToString("d MMM", Tr.C); }

        // --- un minuteur ici, seulement quand la Dynamic Island et l'encoche sont eteintes (sinon il est a cote d'elles) ---
        static DateTime fin; static DispatcherTimer sonne; static bool compterIci { get { return Encoche.Moi == null || fin > DateTime.Now; } }
        public static void Minuter() { if (ouvert == null) Basculer(); }
        public static void Compter(double minutes) { if (sonne != null) sonne.Stop(); if (minutes <= 0) { fin = DateTime.MinValue; return; } fin = DateTime.Now.AddMinutes(minutes); sonne = new DispatcherTimer { Interval = TimeSpan.FromMinutes(minutes) }; sonne.Tick += delegate { sonne.Stop(); fin = DateTime.MinValue; Carillon.Jouer("arrivee"); Alerte.Dire(Tr._("Minuteur terminé"), null); }; sonne.Start(); }
        void Minuteur()
        {
            var d = new DockPanel { Margin = new Thickness(12, 9, 10, 9), LastChildFill = true }; d.Children.Add(new Sym("minuteur", 19, Dessin.B("#FF9F0A")) { Margin = new Thickness(0, 0, 9, 0) }); if (fin > DateTime.Now)
            {
                var x = Rond("croix", 10, 22); x.MouseLeftButtonUp += delegate { Compter(0); Refaire(avis); }; DockPanel.SetDock(x, Dock.Right); d.Children.Add(x); compte = T("", 14, FontWeights.SemiBold, 1); compte.VerticalAlignment = VerticalAlignment.Center; d.Children.Add(compte); Action dire = delegate { var r = fin - DateTime.Now; compte.Text = r.TotalSeconds <= 0 ? "0:00" : r.TotalHours >= 1 ? r.ToString(@"h\:mm\:ss") : r.ToString(@"m\:ss"); }; dire(); tic = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) }; tic.Tick += delegate { dire(); }; if (!essai) tic.Start();
            }
            else { var s = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; foreach (int n in new[] { 5, 10, 25, 45 }) { int k = n; var b = new Border { Height = 24, CornerRadius = new CornerRadius(12), Padding = new Thickness(9, 0, 9, 0), Margin = new Thickness(5, 0, 0, 0), Background = Dessin.B("#24FFFFFF"), Child = new TextBlock { Text = n + Tr._(" min"), FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center } }; Ui.Reagir(b, 1.05); b.MouseLeftButtonUp += delegate { Compter(k); Refaire(avis); }; s.Children.Add(b); } d.Children.Add(s); }
            pile.Children.Add(new Border { CornerRadius = new CornerRadius(14), Background = Dessin.B("#1AFFFFFF"), Child = d, Margin = new Thickness(0, 9, 0, 0) });
        }

        public static FrameworkElement Apercu(bool vide)
        {
            var l = vide ? new List<Avis>() : new List<Avis> { new Avis { Titre = "Awa", Texte = Tr._("On se retrouve à 18 h devant la gare ?"), Quand = DateTime.Now.AddMinutes(-4) }, new Avis { Titre = Tr._("Mises à jour"), Texte = Tr._("Ton PC est à jour."), Quand = DateTime.Now.AddHours(-3) }, new Avis { Titre = "Messages", Texte = Tr._("Nouvelle notification"), Quand = DateTime.Now.AddDays(-1) } };
            var a = new Agenda(true, l); a.Content = null; a.corps.Margin = new Thickness(a.Left + M, 34, 0, 0); a.corps.HorizontalAlignment = HorizontalAlignment.Left; a.corps.VerticalAlignment = VerticalAlignment.Top; return a.corps;
        }
    }
}
