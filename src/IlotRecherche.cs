// GlowUp, recherche dans la Dynamic Island : la capsule noire grandit, on tape dedans, et les resultats se posent juste dessous sur une plaque de verre sombre,
// comme Spotlight sur le MacBook Pro 2026. Ce qui cherche (applications, calculs, fichiers, Web) est dans Extras.cs. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace GlowUp
{
    partial class Spotlight
    {
        public const double CL = 456, CH = 80; const double Rang = 50, Vues = 6.4; // capsule, hauteur d'un resultat, resultats visibles : le dernier depasse a moitie, on voit qu'il y a une suite
        bool ile; double bord, haut; string verreIle; Decoupe gelule; Grid dedans, plaque; Border suite; TextBlock suiteTexte; Grid signe;

        void Jaillir(bool apercu)
        {
            var m = Encoche.Moi; bord = m == null ? 3 : m.Bord; haut = bord + CH + 10; Width = CL + 2 * M; Height = 540; Left = Math.Round((SystemParameters.PrimaryScreenWidth - Width) / 2); Top = 0; Content = toile;
            zone = apercu ? Verre.Papier((int)Left, 0, (int)Width, (int)Height, 22) : Verre.Ecran((int)Left, 0, (int)Width, (int)Height, 22);
            var bas = new LinearGradientBrush(Color.FromArgb(0, 255, 255, 255), Color.FromArgb(46, 255, 255, 255), 90); gelule = new Decoupe { Width = Width, Height = haut + 30, L = CL, H = CH, R = CH / 2, K = CH / 2, E = 0, T = bord, Bord = new Pen(bas, 1), Fond = new LinearGradientBrush(new GradientStopCollection { new GradientStop(Colors.Black, .45), new GradientStop(Dessin.C("#F2131317"), 1) }, 90) }; toile.Children.Add(gelule);

            // la ligne de saisie : le texte, la suite proposee, l'icone de ce qui va s'ouvrir
            dedans = new Grid { Width = CL - 60, Height = CH }; Canvas.SetLeft(dedans, M + 32); Canvas.SetTop(dedans, bord); dedans.ColumnDefinitions.Add(new ColumnDefinition()); dedans.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) }); champ.FontSize = indice.FontSize = 19; Indiquer(); indice.TextTrimming = TextTrimming.CharacterEllipsis; dedans.Children.Add(indice); dedans.Children.Add(champ);
            suiteTexte = new TextBlock { FontSize = 19, Foreground = Dessin.B("#D9FFFFFF"), TextTrimming = TextTrimming.CharacterEllipsis }; suite = new Border { Background = Dessin.B("#30FFFFFF"), CornerRadius = new CornerRadius(6), Padding = new Thickness(1, 1, 6, 0), Child = suiteTexte, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false, Visibility = Visibility.Collapsed }; dedans.Children.Add(suite);
            signe = new Grid { Width = 28, Height = 28, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center }; signe.Children.Add(new Sym("loupe", 21, Dessin.B("#8CFFFFFF"))); Grid.SetColumn(signe, 1); dedans.Children.Add(signe); toile.Children.Add(dedans);

            plaque = new Grid { Width = CL }; Canvas.SetLeft(plaque, M); Canvas.SetTop(plaque, haut); jetons.Margin = new Thickness(0, 12, 0, 0);
            liste.Margin = new Thickness(10, 0, 10, 0); rouleau.Margin = new Thickness(0, 46, 0, 0); plaque.Children.Add(new Grid()); plaque.Children.Add(jetons); plaque.Children.Add(rouleau); toile.Children.Add(plaque); Garnir(); if (apercu) return;

            var depuis = m == null ? new Size(40, 22) : m.Allure; if (m != null) m.Ceder(); double l0 = depuis.Width, h0 = depuis.Height; Action<DependencyProperty, double, double> va = (p, a, b) => gelule.BeginAnimation(p, new DoubleAnimation(a, b, TimeSpan.FromMilliseconds(400)) { EasingFunction = new BackEase { Amplitude = .25, EasingMode = EasingMode.EaseOut } }); va(Decoupe.LProperty, l0, CL); va(Decoupe.HProperty, h0, CH);
            int r = l0 > CL - 30 ? 0 : 140; /* deja etiree par l'ilot ouvert : rien a attendre */ Encoche.Eclore(dedans, r, 160); Encoche.Eclore(plaque, r + 50, 170); var t = new TranslateTransform(); plaque.RenderTransform = t; var y = Ui.Anim(-14, 0, 330); y.BeginTime = TimeSpan.FromMilliseconds(r + 30); t.BeginAnimation(TranslateTransform.YProperty, y);
        }

        // La capsule se referme : l'ilot reprend sa forme exacte dessous, puis la fenetre disparait et il retrecit.
        void Rentrer(Action apres)
        {
            if (ouvert == this) ouvert = null; var m = Encoche.Moi; if (m != null) m.Rentrer(CL, CH); plaque.BeginAnimation(OpacityProperty, Ui.Anim(plaque.Opacity, 0, 60)); dedans.BeginAnimation(OpacityProperty, Ui.Anim(dedans.Opacity, 0, 50));
            var t = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(65) }; t.Tick += delegate { t.Stop(); try { Close(); } finally { if (m != null) m.Relacher(); } if (apres != null) apres(); }; t.Start();
        }

        void Garnir()
        {
            total = Emplir(CL - 20); double max = rub >= 0 ? Voir : Vues * Rang, vu = Math.Min(max, total), h = total == 0 ? 50 : 46 + vu + (total > max ? 0 : 10); rouleau.Height = vu; plaque.Height = h; string cle = h.ToString(); Viser(true); if (neuf) Poindre(); if (cle == verreIle) return; verreIle = cle;
            var fond = Verre.Plaque(Verre.Cuire(zone, Left + M, haut, CL, h, 25, .52, .4)); plaque.Children.RemoveAt(0); plaque.Children.Insert(0, fond); rouleau.Clip = new RectangleGeometry(new Rect(0, -40, CL, vu + 40 + (total > max ? 0 : 10)), 25, 25);
        }

        // La capsule montre l'icone de ce qui va s'ouvrir, et la suite de son nom apres ce qui est tape.
        void Annoter()
        {
            var r = affiches.Count > 0 && champ.Text.Length > 0 ? affiches[Math.Min(sel, affiches.Count - 1)] : null; ImageSource vu = r == null ? null : r.Icone; if (r != null && vu == null && r.Chemin != null) lock (vignettes) vignettes.TryGetValue(r.Chemin, out vu);
            signe.Children.Clear(); signe.Children.Add(r == null ? new Sym(rub < 0 ? "loupe" : SignesRub[rub], 21, Dessin.B("#8CFFFFFF")) : vu != null ? (UIElement)new Image { Source = vu, Width = 28, Height = 28 } : r.Signe != null ? (UIElement)new Border { CornerRadius = new CornerRadius(8), Background = Dessin.B(r.Couleur ?? "#2EFFFFFF"), Child = new Sym(r.Signe, 16, Brushes.White) } : Ui.Glyphe(r.Glyphe, 19)); if (r == null) { suite.Visibility = Visibility.Collapsed; return; }
            string t = champ.Text, v = r.Verbe ?? Tr._("Ouvrir"), s = " — " + v; if (r.Genre != "Web") { if (Suit(r.Titre, t)) s = r.Titre.Substring(t.Length) + s; else if (r.Titre.StartsWith("=")) s = " " + r.Titre + s; else s = " — " + r.Titre; } champ.UpdateLayout(); var q = champ.GetRectFromCharacterIndex(t.Length); double x = q.IsEmpty || double.IsInfinity(q.X) ? 0 : q.X; suiteTexte.Text = s; suiteTexte.MaxWidth = Math.Max(10, CL - 60 - 40 - x - 14); suite.Margin = new Thickness(x + 1, 0, 0, 0); suite.Visibility = x > 0 && x < CL - 190 ? Visibility.Visible : Visibility.Collapsed;
        }
        static bool Suit(string titre, string debut) { return titre.Length >= debut.Length && string.Compare(titre.Substring(0, debut.Length), debut, Tr.C, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) == 0; }
        void Completer() { if (affiches.Count == 0) return; var r = affiches[sel]; if (r.Genre == "Web" || rub == Copies || !Suit(r.Titre, champ.Text)) return; champ.Text = r.Titre; champ.CaretIndex = champ.Text.Length; }
    }
}
