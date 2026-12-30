// GlowUp, la suite du centre de controle : reseaux Wi-Fi, concentration, mode avion, recopie de l'ecran et zoom. Tout se fait ici, sans fenetre de Windows. C# 5 / WPF.
using System;
using System.Collections.Generic;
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
    partial class Centre
    {
        // Les reseaux autour, sous celui qui sert : un clic s'y relie.
        double Voisinage(double y, bool on)
        {
            var l = apercu ? new List<SansFil.Reseau> { new SansFil.Reseau { Nom = "Livebox-7A20", Profil = "x", Signal = 80, Protege = true }, new SansFil.Reseau { Nom = "Café de la gare", Signal = 55 }, new SansFil.Reseau { Nom = "iPhone d’Awa", Signal = 40, Protege = true } } : Antenne.Vus.Where(r => !r.Ici).Take(5).ToList();
            if (on) { Trait(y + 4); y += 12; Sous(Tr._("Autres réseaux"), y); y += 19; foreach (var r in l) { var q = r; bool va = Antenne.EnCours == r.Nom; Rangee(y, "wifi", r.Nom, va ? Tr._("Connexion…") : r.Connu ? Tr._("Connu") : r.Protege ? Tr._("Avec mot de passe") : Tr._("Ouvert"), false, null, va ? (Action)null : delegate { if (SansFil.SansMot(q) && (q.Connu || q.Protege)) Antenne.Choisir(q); else Quitter(delegate { Antenne.Choisir(q); }); }); y += 44; } if (l.Count == 0) { var m = Mot(Tr._("Recherche…"), 12, FontWeights.Normal); m.Opacity = .7; Mettre(m, 17, y + 6); y += 32; } }
            if (!apercu) { Action change = delegate { Dispatcher.BeginInvoke(new Action(delegate { if (detail == "wifi" && !ferme && IsLoaded) Rafraichir(); })); }; Antenne.Suivre(change); oubli = delegate { Antenne.Lacher(change); }; if (on) Antenne.Relire(true); } return y + 4;
        }

        // « Concentration » : le vrai silence de Windows, avec une duree.
        double FicheCalme()
        {
            bool oui = !apercu && Calme.Actif; Entete(Tr._("Concentration"), null, null); double y = 48; Trait(y); y += 8; Action<string, string, double> ligne = (nom, sous, h) => { bool ici = oui && (h == 0 ? Calme.Jusque == DateTime.MinValue : Math.Abs((Calme.Jusque - Voulu(h)).TotalMinutes) < 1); Rangee(y, "lune", nom, sous, ici, null, delegate { if (ici) Calme.Regler(false); else Calme.Regler(true, h == 0 ? 0 : (Voulu(h) - DateTime.Now).TotalHours); choisi = h; Rafraichir(); }); y += 44; };
            ligne(Tr._("Ne pas déranger"), Tr._("Jusqu’à ce que tu l’enlèves"), 0); ligne(Tr._("Pendant une heure"), null, 1); ligne(Tr._("Jusqu’à ce soir"), Tr._("20 h"), 20); ligne(Tr._("Jusqu’à demain matin"), Tr._("8 h"), 32); return Pied(y + 4, Tr._("Réglages Notifications…"), Page("notifications"));
        }
        static double choisi; static DateTime Voulu(double h) { var j = DateTime.Today; if (h == 1) return choisi == 1 && Calme.Jusque > DateTime.Now ? Calme.Jusque : DateTime.Now.AddHours(1); var d = h == 20 ? j.AddHours(20) : j.AddHours(32); return d <= DateTime.Now ? d.AddDays(1) : d; }

        // Le mode avion coupe tout ce qui emet ; l'enlever remet ce qui etait allume.
        static async void Voler() { try { await Avion.Basculer(); if (ouvert != null) ouvert.Construire(false); } catch (Exception e) { Journal.Noter("avion", e); } }
    }

    // Un deuxieme ecran : comment s'en servir. Sans cable, il n'y a rien a choisir : on le dit.
    static class Recopie
    {
        public static readonly string[] Cles = { "seul", "copie", "etendu", "autre" }; public static string[] Noms { get { return new[] { Tr._("Cet écran seulement"), Tr._("La même image sur les deux"), Tr._("L’autre écran prolonge celui-ci"), Tr._("L’autre écran seulement") }; } }
        public static void Choisir()
        {
            if (Affichage.Branches() < 2) { Alerte.Dire(Tr._("Aucun autre écran branché"), Tr._("Branche une télé ou un écran avec un câble HDMI : tu choisiras ici entre la même image et un bureau plus grand.")); return; }
            MenuVerre.Ouvrir(SystemParameters.PrimaryScreenWidth - 300, 34, Menu(), false, null);
        }
        public static IEnumerable<Article> Menu() { string a = Affichage.Projection(); yield return Article.Entete(Tr._("Recopie de l’écran")); for (int i = 0; i < 4; i++) { string c = Cles[i]; yield return Article.Choix(Noms[i], c == a, delegate { Mettre(c); }); } }
        // Si la nouvelle image ne va pas, l'ancienne revient toute seule.
        public static void Mettre(string c) { string avant = Affichage.Projection(); if (c == avant || !Affichage.Projeter(c)) return; Alerte.Garder(Tr._("Garder cet affichage ?"), "", Tr._("Garder"), Tr._("Revenir"), 15, null, delegate { Affichage.Projeter(avant); }); }
    }

    // La loupe de tout l'ecran, comme Ctrl + molette sur le Mac : l'image suit la souris.
    static class Loupe_
    {
        [DllImport("Magnification.dll")] static extern bool MagInitialize(); [DllImport("Magnification.dll")] static extern bool MagUninitialize(); [DllImport("Magnification.dll")] static extern bool MagSetFullscreenTransform(float n, int x, int y);
        static bool pret; static double taille = 1, but = 1; static double cx, cy; static DispatcherTimer t; static Window pastille; static TextBlock mot;
        public static bool Active { get { return but > 1; } }
        public static void Basculer() { if (Active) Mettre(1); else Mettre(1.75); }
        public static void Mettre(double v)
        {
            if (!pret && !(pret = MagInitialize())) { Journal.Noter("loupe", "refusee"); return; } but = Math.Max(1, Math.Min(6, v)); if (but < 1.05) but = 1; W32.POINT p; if (W32.GetCursorPos(out p) && taille == 1) { cx = p.X; cy = p.Y; } if (t == null) { t = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(15) }; t.Tick += delegate { Suivre(); }; } t.Start(); Pastiller();
        }
        static void Suivre()
        {
            taille += (but - taille) * .22; if (Math.Abs(but - taille) < .004) taille = but; W32.POINT p; if (W32.GetCursorPos(out p)) { cx = p.X; cy = p.Y; } double l = SystemParameters.PrimaryScreenWidth * W32.Echelle, h = SystemParameters.PrimaryScreenHeight * W32.Echelle, x = cx - cx / taille, y = cy - cy / taille; // le point sous la souris reste sous la souris
            x = Math.Max(0, Math.Min(l - l / taille, x)); y = Math.Max(0, Math.Min(h - h / taille, y)); if (!MagSetFullscreenTransform((float)taille, (int)x, (int)y)) { Journal.Noter("loupe", "sans effet"); but = taille = 1; } if (taille <= 1) { MagSetFullscreenTransform(1, 0, 0); t.Stop(); MagUninitialize(); pret = false; Pastiller(); }
        }
        // La petite barre pour grossir, reduire et sortir.
        static void Pastiller()
        {
            if (but <= 1) { if (pastille != null) { pastille.Close(); pastille = null; } return; } if (pastille == null)
            {
                pastille = new Window(); Ui.Preparer(pastille, true); pastille.Title = "GlowUp - loupe"; pastille.ShowActivated = false; var s = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; Action<string, Action> b = (n, a) => { var z = new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(15), Background = Dessin.B("#26FFFFFF"), Child = new Sym(n, 15, Brushes.White), Margin = new Thickness(3, 0, 3, 0) }; Ui.Reagir(z, 1.08); z.MouseLeftButtonUp += delegate { a(); }; s.Children.Add(z); };
                b("moins", delegate { Mettre(but - .5); }); mot = new TextBlock { Width = 52, TextAlignment = TextAlignment.Center, FontSize = 12.5, FontWeight = FontWeights.Medium, VerticalAlignment = VerticalAlignment.Center }; s.Children.Add(mot); b("plus", delegate { Mettre(but + .5); }); b("croix", delegate { Mettre(1); }); const double l = 178, h = 42; pastille.Width = l + 32; pastille.Height = h + 32; pastille.Left = Math.Round((SystemParameters.PrimaryScreenWidth - l) / 2) - 16; pastille.Top = 34 - 8; var g = new Grid { Margin = new Thickness(16) }; g.Children.Add(new Border { CornerRadius = new CornerRadius(21), Background = Dessin.B("#E61C1C20"), BorderBrush = Dessin.B("#40FFFFFF"), BorderThickness = new Thickness(1) }); g.Children.Add(s); pastille.Content = g; pastille.Show();
            }
            mot.Text = Tr.Pour((int)Math.Round(but * 100));
        }
    }
}
