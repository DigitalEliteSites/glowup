// GlowUp, le contenu de la fenetre Reglages : une page par sujet, rangees et nommees comme dans « Reglages Systeme » de macOS. Ici, de quoi ecrire une page, la liste des pages et celles de GlowUp ; celles qui parlent au PC sont dans PagesPc.cs. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using WF = System.Windows.Forms;

namespace GlowUp
{
    static partial class Pages
    {
        // --- de quoi ecrire une page ---
        static Bloc B(string titre, params Rang[] r) { return new Bloc { Titre = titre, Rangs = r.Where(x => x != null).ToList() }; }
        static Bloc Note(Bloc b, string n) { b.Note = n; return b; }
        static Bloc Sous(Bloc b, string n) { b.Sous = n; return b; }
        static Bloc Nu(Func<FrameworkElement> f) { return new Bloc { Nu = f }; }
        // Les boutons gris poses sous une carte, a droite.
        static Bloc Pied(Bloc b, string mot, Action a, string mot2 = null, Action a2 = null) { b.Pied = delegate { return mot2 == null ? new FrameworkElement[] { Pilule(mot, false, a) } : new FrameworkElement[] { Pilule(mot, false, a), Pilule(mot2, false, a2) }; }; return b; }
        // Ce qui vit dans une feuille se trouve quand meme par la recherche : « nom|autres mots », et ce qu'il faut ouvrir.
        static Bloc Cites(Bloc b, Action ouvre, params string[] noms) { b.Cites.AddRange(noms.Select(x => { int i = x.IndexOf('|'); return new Rang { Nom = i < 0 ? x : x.Substring(0, i), Mots = i < 0 ? "" : x.Substring(i + 1), Muet = true, Clic = ouvre }; })); return b; }
        static Action Feuille(string cle) { return delegate { var q = Pli(cle); if (q != null) Preferences.Feuille(q.Item1, q.Item2); }; }
        static Rang R(string nom, string aide, Func<FrameworkElement> droite) { return new Rang { Nom = nom, Aide = aide, Droite = droite }; }
        static Rang Tu(Rang r) { r.Discret = true; return r; }
        static Func<FrameworkElement> Bascule_(Func<bool> lire, Action<bool> change) { return delegate { var b = new Bascule(lire()); b.Change = change; return b; }; }
        static Rang Oui(string nom, string aide, Func<bool> lire, Action<bool> change) { return Tu(R(nom, aide, Bascule_(lire, change))); }
        static Rang Oui(string nom, string aide, string cle, bool defaut, Action apres, bool revoir = false) { return Oui(nom, aide, delegate { return Reglages.Lire(cle, defaut); }, delegate(bool v) { Reglages.Ecrire(cle, v); if (apres != null) apres(); if (revoir) Preferences.Revoir(); }); }
        static TextBlock Mot(string t, bool gris) { return new TextBlock { Text = t, FontSize = 13, Foreground = gris ? Ton.Gris : Ton.Encre, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 290 }; }
        static Rang Info(string nom, string valeur, string aide = null) { return R(nom, aide, delegate { return Mot(valeur ?? "", true); }); }
        static Rang Texte(string t) { return new Rang { Aide = t }; }
        static Rang Vers(string nom, string aide, string cle) { return new Rang { Nom = nom, Aide = aide, Vers = cle }; }
        // Le grand rang du haut : l'icone de la page, son nom, une phrase, et souvent son interrupteur.
        static Rang Tete(string cle, string aide, Func<FrameworkElement> droite) { var p = De(cle); return new Rang { Nom = p.Nom, Aide = aide, Tete = true, Signe = p.Signe, Couleur = p.Couleur, Dessin = p.Icone, Droite = droite }; }
        // Un bouton gris au bout d'une carte, seul sur sa ligne.
        static FrameworkElement Points(params Article[] a)
        {
            var b = new Border { Width = 26, Height = 22, CornerRadius = new CornerRadius(11), Background = Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Child = new Border { Width = 17, Height = 17, CornerRadius = new CornerRadius(8.5), BorderBrush = Ton.Gris, BorderThickness = new Thickness(1.2), Child = new Sym("options", 12, Ton.Gris) } }; b.MouseEnter += delegate { b.Background = Ton.Survol; }; b.MouseLeave += delegate { b.Background = Brushes.Transparent; }; b.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; var q = b.PointToScreen(new Point(b.ActualWidth, b.ActualHeight + 3)); MenuVerre.Ouvrir(q.X - 190, q.Y, a, false, null); }; return b;
        }
        static Rang Fin(string mot, Action a) { return new Rang { Nom = mot, Muet = true, Dessous = delegate { var b = Pilule(mot, false, a); b.Margin = new Thickness(10, 7, 10, 7); return b; } }; }
        static FrameworkElement Cote_(params FrameworkElement[] l) { var s = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center }; foreach (var e in l) { if (s.Children.Count > 0) e.Margin = new Thickness(10, 0, 0, 0); s.Children.Add(e); } return s; }
        public static Border Pilule(string t, bool plein, Action a)
        {
            var b = new Border { Height = 24, CornerRadius = new CornerRadius(6), Background = plein ? Ton.Accent : Ton.Bouton, Padding = new Thickness(11, 0, 11, 0), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Child = new TextBlock { Text = t, FontSize = 13, Foreground = plein ? Brushes.White : Ton.Encre, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center } };
            var n = b.Background; b.MouseEnter += delegate { if (plein) b.Opacity = .9; else b.Background = Ton.Appui; }; b.MouseLeave += delegate { b.Opacity = 1; b.Background = n; }; b.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; b.Opacity = .7; }; b.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; b.Opacity = 1; if (a != null) a(); }; return b;
        }
        static Rang Bouton(string nom, string aide, string texte, Action a) { return Tu(R(nom, aide, delegate { return Pilule(texte, false, a); })); }
        // Une liste deroulante : la valeur, et les deux petites fleches.
        static Article Suivi(Article a) { if (a.Agir != null) { var f = a.Agir; a.Agir = delegate { f(); Preferences.Revoir(); }; } if (a.Enfants != null) { var e = a.Enfants; a.Enfants = delegate { return e().Select(Suivi); }; } return a; }
        static void Derouler(FrameworkElement b, Func<IEnumerable<Article>> l) { var a = l().Select(Suivi).ToList(); var q = b.PointToScreen(new Point(b.ActualWidth, b.ActualHeight + 3)); double g = 0; foreach (var x in a) if (x.Texte != null) g = Math.Max(g, Encre(x.Texte) + 64); MenuVerre.Ouvrir(q.X - Math.Max(190, g), q.Y, a, false, null); }
        static FrameworkElement Liste(string valeur, Func<IEnumerable<Article>> l)
        {
            var s = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center }; var m = Mot(valeur, false); m.MaxWidth = 250; s.Children.Add(m); var fl = new System.Windows.Shapes.Path { Data = Geometry.Parse("M 0,3.1 L 3.1,0 L 6.2,3.1 M 0,7 L 3.1,10.1 L 6.2,7"), Stroke = Ton.Encre, StrokeThickness = 1.5, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            s.Children.Add(new Border { Width = 19, Height = 19, CornerRadius = new CornerRadius(9.5), Background = Ton.Bouton, Child = fl, Margin = new Thickness(9, 0, 0, 0) }); var b = new Border { Height = 24, CornerRadius = new CornerRadius(12), Padding = new Thickness(11, 0, 0, 0), Background = Brushes.Transparent, Child = s, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center }; b.MouseEnter += delegate { b.Background = Ton.Survol; }; b.MouseLeave += delegate { b.Background = Brushes.Transparent; };
            b.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Derouler(b, l); }; return b;
        }
        static double Encre(string t) { var m = new TextBlock { Text = t, FontSize = 13, FontFamily = Police.Texte }; m.Measure(new Size(800, 60)); return m.DesiredSize.Width; }
        static FrameworkElement Deroulant(string cle, string defaut, string[] valeurs, string[] noms, Action apres) { string v = Reglages.Texte(cle, defaut); int i = Array.IndexOf(valeurs, v); return Liste(noms[i < 0 ? Math.Max(0, Array.IndexOf(valeurs, defaut)) : i], delegate { return valeurs.Select((x, n) => Article.Choix(noms[n], x == v, delegate { Reglages.Ecrire(cle, x); if (apres != null) apres(); })); }); }
        static Rang Choix(string nom, string aide, string cle, string defaut, string[] valeurs, string[] noms, Action apres) { return Tu(R(nom, aide, delegate { return Deroulant(cle, defaut, valeurs, noms, apres); })); }
        // Un curseur avec ses mots aux bouts (« Non|Petite » : deux mots a gauche). L'effet est immediat ; « fini » ne vient qu'une fois la souris posee.
        static FrameworkElement Tirette(double large, string gauche, string droite, double valeur, Action<double> change, Action<double> fini, double[] crans)
        {
            var s = new StackPanel { Width = large, Margin = new Thickness(0, 1, 0, 0) }; var c = new Curseur(large, valeur, crans); s.Children.Add(c); if (gauche != null) { var g = new Grid(); var a = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var m in gauche.Split('|')) a.Children.Add(new TextBlock { Text = m, FontSize = 11, Foreground = Ton.Gris, Margin = new Thickness(a.Children.Count == 0 ? 0 : 9, 0, 0, 0) }); g.Children.Add(a); g.Children.Add(new TextBlock { Text = droite, FontSize = 11, Foreground = Ton.Gris, HorizontalAlignment = HorizontalAlignment.Right }); s.Children.Add(g); }
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(260) }; double v = 0; t.Tick += delegate { t.Stop(); if (fini != null) fini(v); }; c.Change = delegate(double x) { v = x; if (change != null) change(x); t.Stop(); t.Start(); }; return s;
        }
        static Rang Glisse(string nom, string gauche, string droite, Func<double> lire, Action<double> change, Action<double> fini, double[] crans = null) { return R(nom, null, delegate { return Tirette(236, gauche, droite, lire(), change, fini, crans); }); }
        // Deux curseurs cote a cote, comme la taille du Dock et son agrandissement.
        static Rang Duo(string noms, string un, Func<FrameworkElement> a, string deux, Func<FrameworkElement> b)
        {
            return new Rang { Nom = un, Mots = noms, Muet = true, Dessous = delegate { var g = new Grid { Margin = new Thickness(10, 9, 10, 8) }; for (int i = 0; i < 2; i++) { var s = new StackPanel { Width = 216, HorizontalAlignment = i == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right }; var m = Mot(i == 0 ? un : deux, false); m.HorizontalAlignment = HorizontalAlignment.Left; s.Children.Add(m); s.Children.Add(i == 0 ? a() : b()); g.Children.Add(s); } return g; } };
        }
        static bool essai; // les images d'essai se dessinent d'un trait, sans fil de fond
        // Des vignettes a choisir, le nom dessous et un cadre de la couleur d'accent autour de celle qui sert.
        static FrameworkElement Vignettes(string[] noms, Func<int, FrameworkElement> dessin, int choisi, double rayon, double ecart, Action<int> change)
        {
            var s = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; for (int i = 0; i < noms.Length; i++)
            {
                int n = i; bool ici = i == choisi; var p = new StackPanel { Margin = new Thickness(ecart, 0, 0, 0), Background = Brushes.Transparent }; p.Children.Add(new Border { BorderThickness = new Thickness(2.5), BorderBrush = ici ? Ton.Accent : Brushes.Transparent, CornerRadius = new CornerRadius(rayon + 4), Padding = new Thickness(1.5), Child = dessin(i), HorizontalAlignment = HorizontalAlignment.Center }); p.Children.Add(new TextBlock { Text = noms[i], FontSize = 11.5, Foreground = ici ? Ton.Encre : Ton.Gris, FontWeight = ici ? FontWeights.SemiBold : FontWeights.Normal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) });
                p.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; if (!ici) change(n); }; s.Children.Add(p);
            }
            return s;
        }
        static Border Cadre(double l, double h, double r, UIElement e) { var g = new Grid { Width = l, Height = h, Clip = new RectangleGeometry(new Rect(0, 0, l, h), r, r) }; g.Children.Add(e); return new Border { Child = g, HorizontalAlignment = HorizontalAlignment.Center }; }
        static ImageSource fondPetit; static string fondCle; static ImageSource Fond { get { string c = Dessin.CheminFond; if (c != fondCle) try { fondPetit = Dessin.FondReduit(540); fondCle = c; } catch (Exception e) { Journal.Noter("reglages", e.Message); } return fondPetit; } }

        // --- la liste des pages, dans l'ordre de la barre laterale ---
        static List<Page> toutes; public static List<Page> Toutes { get { return toutes ?? (toutes = Faire()); } }
        public static Page De(string cle) { return Toutes.FirstOrDefault(p => p.Cle == cle); }
        static Page P(int groupe, string cle, string nom, string signe, string couleur, Func<IEnumerable<Bloc>> b, string resume = null) { return new Page { Groupe = groupe, Cle = cle, Nom = nom, Signe = signe, Couleur = couleur, Blocs = b, Resume = resume }; }
        static Page Fille(string mere, string cle, string nom, string signe, string couleur, Func<IEnumerable<Bloc>> b, Action vivre = null, string resume = null) { return new Page { Cle = cle, Nom = nom, Mere = mere, Signe = signe, Couleur = couleur, Blocs = b, Vivre = vivre, Resume = resume }; }
        static List<Page> Faire()
        {
            const string gris = "#8E8E93", bleu = "#0A7AFF", noir = "#1C1C1E", vert = "#34C759", violet = "#5856D6"; var l = new List<Page> {
                P(0, "profil", Tr._("Compte GlowUp"), "personne", gris, Compte),
                P(1, "wifi", "Wi-Fi", "wifi", bleu, Wifi), P(1, "bluetooth", "Bluetooth", "bluetooth", bleu, Bluetooth), P(1, "reseau", Tr._("Réseau"), "globe", bleu, LeReseau), P(1, "batterie", Tr._("Batterie"), "batterie", vert, Batterie),
                P(2, "general", Tr._("Général"), "reglages", gris, General, Tr._("Gère la configuration de ton PC : mises à jour, stockage, langue, partage et ouverture de session.")), P(2, "acces", Tr._("Accessibilité"), "acces", bleu, Acces, Tr._("Adapte ton PC à ta vue et à tes gestes.")), P(2, "apparence", Tr._("Apparence"), "apparence", noir, Apparence_), P(2, "ia", Tr._("IA"), "ia", noir, UneIA),
                P(2, "barre", Tr._("Barre des menus"), "centre", gris, Menus), P(2, "dock", Tr._("Bureau et Dock"), "dock", noir, BureauEtDock), P(2, "fond", Tr._("Fond d’écran"), "fleur", "#32ADE6", Papier), P(2, "ecran", Tr._("Moniteurs"), "soleil", bleu, Moniteurs), P(2, "spotlight", "Spotlight", "loupe", bleu, Recherche, Tr._("Spotlight t’aide à trouver vite tes apps, tes fichiers, tes copies et des actions. Tout est cherché sur ton PC.")),
                P(3, "notifications", Tr._("Notifications"), "cloche", "#FF3B30", Notifications, Tr._("Choisis quand et comment les notifications s’affichent, et quelles apps peuvent en envoyer.")), P(3, "son", Tr._("Son"), "hp", "#FF2D55", Son), P(3, "focus", Tr._("Concentration"), "lune", violet, Concentration),
                P(4, "verrou", Tr._("Écran verrouillé"), "cadenas", noir, Verrouille), P(4, "prive", Tr._("Confidentialité et sécurité"), "main", bleu, Prive),
                P(5, "clavier", Tr._("Clavier"), "clavier", gris, Clavier_), P(5, "souris", Tr._("Souris"), "souris", gris, Souris), P(5, "pave", Tr._("Trackpad"), "pave", gris, Pave), P(5, "imprimantes", Tr._("Imprimantes et scanners"), "imprimante", gris, LesImprimantes),
                Fille("profil", "perso", Tr._("Informations personnelles"), "carte", gris, Personnel), Fille("profil", "photo", Tr._("Photo"), "photo", "#FF9500", LaPhoto, VivrePhotos),
                Fille("reseau", "parefeu", Tr._("Pare-feu"), "bouclier", "#FF9500", Parefeu),
                Fille("general", "infos", Tr._("Informations"), "portable", gris, Informations, VivreFiche), Fille("general", "maj", Tr._("Mise à jour de logiciels"), "reglages", gris, LesMises, VivreMises), Fille("general", "stockage", Tr._("Stockage"), "disque", gris, Stockage, VivreStockage), Fille("stockage", "applis", Tr._("Applications"), "grille", bleu, LesApplis, VivreApplis),
                Fille("general", "iphone", Tr._("Partage avec l’iPhone"), "telephone", vert, Telephone, null, Tr._("Envoie une photo, un lien ou un texte de ton iPhone vers ton PC, par le Wi-Fi de la maison. Rien ne passe par Internet.")), Fille("general", "heure", Tr._("Date et heure"), "calendrier", bleu, LHeure), Fille("general", "langue", Tr._("Langue et région"), "globe", bleu, Langue_), Fille("general", "ouverture", Tr._("Ouverture"), "liste", gris, AuDepart, null, Tr._("Ce qui s’ouvre tout seul quand tu allumes le PC. Moins il y en a, plus il démarre vite.")), Fille("general", "donner", Tr._("Partage de connexion"), "lien", vert, Donner, VivrePartage), Fille("general", "glowup", "GlowUp", "ile", noir, LAppli),
                Fille("barre", "ile", Encoche.Choisie ? "Dynamic Island" : Tr._("Encoche"), "ile", noir, Ile), Fille("barre", "centre", Tr._("Centre de contrôle"), "centre", gris, Controle), Fille("dock", "widgets", "Widgets", "widgets", "#FF9500", LesWidgets), Fille("focus", "npd", Tr._("Ne pas déranger"), "lune", violet, NePasDeranger, VivreCalme),
                Fille("prive", "micro", Tr._("Micro"), "micro", "#FF9500", delegate { return Capteur("microphone"); }, null, Tr._("Les apps qui se sont servies du micro, et quand.")), Fille("prive", "camera", Tr._("Caméra"), "camera", vert, delegate { return Capteur("webcam"); }, null, Tr._("Les apps qui se sont servies de la caméra, et quand.")), Fille("prive", "internet", Tr._("Ce qui part sur Internet"), "globe", bleu, LInternet, null, Tr._("Ce qui sort de ton PC, et ce qui n’en sort jamais.")),
                Fille("acces", "zoom", Tr._("Zoom"), "loupe", noir, LeZoom), Fille("acces", "affichage", Tr._("Affichage"), "portable", bleu, LAffichage), Fille("acces", "mouvement", Tr._("Mouvements"), "mouvement", vert, LeMouvement), Fille("acces", "touches", Tr._("Clavier"), "clavier", gris, LesTouches) };
            var tri = l.Where(p => p.Groupe == 2).Skip(4).ToList(); int ou = l.IndexOf(tri[0]); l.RemoveRange(ou, tri.Count); l.InsertRange(ou, tri.OrderBy(p => p.Nom, StringComparer.Create(Tr.C, true))); // par ordre alphabetique, dans la langue affichee
            De(l, "ia").Icone = delegate { return new Etincelle(20); }; De(l, "glowup").Icone = delegate { return new Image { Source = Lien.Image(64), Stretch = Stretch.Uniform }; }; De(l, "general").Grande = true; De(l, "batterie").Etat = EtatPile;
            De(l, "profil").Vivre = VivreFiche; De(l, "wifi").Vivre = delegate { VivreOndes(true); Antenne.Relire(true); }; De(l, "bluetooth").Vivre = delegate { VivreOndes(false); }; De(l, "reseau").Vivre = VivreReseau; De(l, "son").Vivre = delegate { VivreSon(); VivreCanaux(); }; De(l, "batterie").Vivre = VivrePile; De(l, "ecran").Vivre = VivreEcran; De(l, "focus").Vivre = VivreCalme; De(l, "imprimantes").Vivre = VivreImprimantes; return l;
        }
        static Page De(List<Page> l, string cle) { return l.First(p => p.Cle == cle); }
        public static void Renommer() { if (toutes != null) De("ile").Nom = Encoche.Choisie ? "Dynamic Island" : Tr._("Encoche"); }
        static Rang Aller(string cle, string aide = null) { var p = De(cle); return new Rang { Nom = p.Nom, Aide = aide, Signe = p.Signe, Couleur = p.Couleur, Dessin = p.Icone, Vers = cle }; }

        // --- les feuilles : ce que les boutons « … » ouvrent par-dessus une page ---
        public static Tuple<string, Func<IEnumerable<Bloc>>> Pli(string cle)
        {
            string t = null; Func<IEnumerable<Bloc>> b = null; switch (cle)
            {
                case "horloge": t = Tr._("Options d’horloge"); b = OptionsHorloge; break; case "pile": t = Tr._("Options de batterie"); b = OptionsPile; break; case "connus": t = Tr._("Réseaux connus"); b = Connus; break; case "details": t = "Wi-Fi"; b = Details; break; case "appareil": { var a = choisi ?? Bt.Liste.FirstOrDefault(); if (a == null) return null; t = a.Nom; b = LAppareil; break; }
                case "sante": t = Tr._("État de santé de la batterie"); b = Sante; break; case "energie": t = Tr._("Options"); b = Economies; break; case "coins": t = Tr._("Coins actifs"); b = Coins; break; case "nuit": t = Tr._("Éclairage nocturne"); b = Nocturne; break; case "raccourcis": t = Tr._("Raccourcis clavier"); b = Raccourcis; break; case "elan": t = Tr._("Options avancées"); b = Elan_; break;
                case "avis": { var a = Notifs.Applications.FirstOrDefault(); if (a == null) return null; t = a[2]; b = delegate { return AvisDe(a[1]); }; break; }
            }
            return b == null ? null : Tuple.Create(t, b);
        }

        // --- le compte ---
        static string machine; static string[,] fiche; static bool ficheLit;
        // Le modele et la puce : Windows met un moment a les dire. Le nom du PC et le nom de session n'apparaissent nulle part.
        static void VivreFiche() { if (ficheLit || fiche != null) return; ficheLit = true; Task.Run(delegate { return Tuple.Create(APropos.Modele, APropos.Fiche()); }).ContinueWith(t => Barre.Moi.Dispatcher.BeginInvoke(new Action(delegate { ficheLit = false; if (t.IsFaulted) { Journal.Noter("fiche", t.Exception.InnerException); return; } Ficher(t.Result); if (Preferences.Est("profil") || Preferences.Est("infos")) Preferences.Revoir(); }))); }
        static void Ficher(Tuple<string, string[,]> t) { machine = t.Item1 == Environment.MachineName ? Tr._("Ce PC") : t.Item1; fiche = t.Item2; }
        static IEnumerable<Bloc> Compte()
        {
            yield return Nu(delegate { var s = new StackPanel { Margin = new Thickness(0, 6, 0, 22) }; var p = Preferences.Portrait(98); p.HorizontalAlignment = HorizontalAlignment.Center; s.Children.Add(p); s.Children.Add(new TextBlock { Text = Profil.Nom == "" ? Tr._("Ton nom") : Profil.Nom, FontSize = 19, FontWeight = FontWeights.Bold, FontFamily = Police.Titre, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 9, 0, 0), Foreground = Ton.Encre }); return s; });
            yield return B(null, Aller("perso").Avec("prenom nom compte"), Aller("photo").Avec("image portrait"));
            var l = new List<Rang> { new Rang { Nom = machine ?? Tr._("Ce PC"), Aide = Tr._("Ce PC"), Dessin = Portatif, Vers = "infos" } }; l.AddRange(Telephones.Tous.Select(a => new Rang { Nom = a.Genre, Aide = VuLe(a), Signe = "telephone", Couleur = "#34C759", Vers = "iphone" })); yield return B(Tr._("Appareils"), l.ToArray());
        }
        static string VuLe(Appareil a) { return a.Vu == DateTime.MinValue ? null : a.Vu.Date == DateTime.Today ? Tr._("vu à ") + a.Vu.ToString("HH:mm") : Tr._("vu le ") + a.Vu.ToString("d MMM", Tr.C); }
        static FrameworkElement Portatif() { return new Viewbox { Width = 44, Height = 27, Child = APropos.Portable(), Stretch = Stretch.Uniform }; }
        static IEnumerable<Bloc> Personnel()
        {
            yield return Note(B(null, R(Tr._("Nom"), null, delegate { return Cote_(Mot(Profil.Nom == "" ? "–" : Profil.Nom, true), Pilule(Tr._("Modifier…"), false, Profil.Demander)); }).Avec("prenom"), Oui(Tr._("Nom et photo sur l’écran verrouillé"), null, "verrounom", true, Barre.Assortir)), Tr._("Ton nom reste sur ce PC. Il n’est envoyé nulle part."));
        }

        // --- les ondes ---
        static bool? wifi, bt; static string reseau; static bool lu, lit;
        static async void VivreOndes(bool duWifi)
        {
            if (lit) return; lit = true; try { var e = await Ondes.Lire(); Avion.Verifier(e); string n = await Task.Run(delegate { return Ondes.Reseau(); }); bool change = !lu || e["WiFi"] != wifi || e["Bluetooth"] != bt || n != reseau; wifi = e["WiFi"]; bt = e["Bluetooth"]; reseau = n; lu = true; if (!duWifi) { Bt.Suivre(); string s = string.Join("|", Bt.Liste.Select(a => a.Nom + a.Connecte + a.EnCours + a.Pile + a.Souci)); if (s != appareils) { appareils = s; change = true; } } if (change && Preferences.Est(duWifi ? "wifi" : "bluetooth")) Preferences.Revoir(); } finally { lit = false; }
        }
        static string appareils;
        static async void Basculer(string genre, bool oui) { try { await Ondes.Regler(genre, oui); await Task.Delay(700); lu = false; VivreOndes(genre == "WiFi"); } catch (Exception e) { Journal.Noter("ondes", e); } }
        static IEnumerable<Bloc> Bluetooth()
        {
            var l = Bt.Liste; yield return Cites(B(null, Tete("bluetooth", Tr._("Relie des écouteurs, une enceinte, une souris ou un clavier sans fil."), Bascule_(delegate { return bt == true; }, delegate(bool v) { Basculer("Bluetooth", v); })), Avion.Actif ? Texte(Tr._("Le mode avion est activé.")) : null), null, "Bluetooth|sans fil");
            if (bt != false) yield return Pied(Cites(B(Tr._("Mes appareils"), l.Count == 0 ? new[] { Texte(Tr._("Aucun appareil pour l’instant.")) } : l.Take(14).Select(Appareil_).ToArray()), Encoche.Chercher, Tr._("Ajouter un appareil…") + "|jumeler appairer"), Tr._("Ajouter un appareil…"), Encoche.Chercher);
            yield return B(Tr._("Écouteurs"), Oui(Tr._("Afficher leur carte quand ils se relient"), Tr._("Leur nom et leur batterie, sous la barre des menus."), "carteecouteurs", true, null).Avec("airpods casque tws"), Apparence_("ecouteurs", Tr._("Image des écouteurs"), Tr._("Avec embouts"), Tr._("Sans embouts")).Avec("airpods pro photo carte"), Apparence_("casque", Tr._("Image du casque"), Tr._("Noir"), Tr._("Blanc")).Avec("airpods max photo carte couleur"), R(Tr._("Voir la carte"), null, delegate { return Cote_(Pilule(Tr._("Écouteurs"), false, delegate { CarteEcouteurs.Essayer("ecouteurs"); }), Pilule(Tr._("Casque"), false, delegate { CarteEcouteurs.Essayer("casque"); })); }));
        }
        static Rang Apparence_(string genre, string nom, string un, string deux) { return new Rang { Nom = nom, Haut = true, Droite = delegate { return Vignettes(new[] { un, deux }, delegate(int n) { var g = new Grid { Background = Dessin.B(genre == "casque" ? "#77778A" : "#3C3C42") }; g.Children.Add(Portrait.Vignette(genre, n)); return Cadre(118, 60, 8, g); }, Portrait.Choix(genre), 8, 12, delegate(int n) { Portrait.Choisir(genre, n); Preferences.Revoir(); }); } }; }
        static Rang Appareil_(Bt.Appareil a)
        {
            string etat = a.Souci ?? (a.EnCours ? Tr._("Connexion…") : a.Connecte ? Tr._("Connecté") + (a.Pile >= 0 ? " – " + Tr.Pour(a.Pile) : "") : Tr._("Non connecté"));
            Action voir = delegate { choisi = a; Feuille("appareil")(); }; return new Rang { Nom = a.Nom, Aide = etat, Signe = a.Signe, Couleur = a.Connecte ? "#0A7AFF" : "#8E8E93", Droite = !a.Son ? (Func<FrameworkElement>)delegate { return Rond_(voir); } : delegate { return Cote_(Pilule(a.Connecte ? Tr._("Se déconnecter") : Tr._("Se connecter"), false, async delegate { try { var t = Bt.Basculer(a); Preferences.Revoir(); await t; Preferences.Revoir(); } catch (Exception e) { Journal.Noter("bluetooth", e); } }), Rond_(voir)); } }.Avec("renommer changer nom");
        }
        // Le petit « i » au bout d'un appareil : sa fiche, et son nom qu'on peut changer.
        static Bt.Appareil choisi; static FrameworkElement Rond_(Action a) { var b = new Border { Width = 24, Height = 24, Background = Brushes.Transparent, ToolTip = Tr._("Nom et détails"), VerticalAlignment = VerticalAlignment.Center, Child = new Sym("info", 17, Ton.Gris) }; b.MouseEnter += delegate { ((Sym)b.Child).Opacity = .7; }; b.MouseLeave += delegate { ((Sym)b.Child).Opacity = 1; }; b.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; }; b.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; a(); }; return b; }
        static IEnumerable<Bloc> LAppareil()
        {
            var a = choisi ?? Bt.Liste.FirstOrDefault(); if (a == null) { yield return B(null, Texte(Tr._("Aucun appareil pour l’instant."))); yield break; } bool change = a.Vrai != null && a.Vrai != a.Nom;
            yield return Note(B(null, R(Tr._("Nom"), null, delegate { return Cote_(Mot(a.Nom, true), Pilule(Tr._("Renommer…"), false, delegate { Saisie.Ouvrir(Tr._("Nom de l’appareil"), new[] { new Saisie.Champ { Valeur = a.Nom } }, delegate(string[] v) { if (v[0] == "") return Tr._("Écris un nom."); Bt.Nommer(a, v[0]); Feuille("appareil")(); Preferences.Revoir(); return null; }); })); }), !change ? null : R(Tr._("Nom d’origine"), null, delegate { return Cote_(Mot(a.Vrai, true), Pilule(Tr._("Rétablir"), false, delegate { Bt.Nommer(a, null); Feuille("appareil")(); Preferences.Revoir(); })); }), Info(Tr._("État"), a.Connecte ? Tr._("Connecté") : Tr._("Non connecté")), a.Pile < 0 || !a.Connecte ? null : Info(Tr._("Batterie"), Tr.Pour(a.Pile))), Tr._("Ce nom s’affiche partout dans GlowUp : la barre des menus, l’îlot, le centre de contrôle et la carte des écouteurs."));
        }

        // --- l'iPhone ---
        static IEnumerable<Bloc> Telephone()
        {
            yield return Pied(Cites(B(null, Oui(Tr._("Recevoir de l’iPhone"), null, "iphone", true, Encoche.Reponter).Avec("telephone photo partage"), Oui(Tr._("Photo reçue, prête à coller"), Tr._("Elle est déjà copiée : Ctrl V suffit."), "iphonecopie", true, null), Oui(Tr._("Ranger tout seul"), Tr._("Photos dans Images, vidéos dans Vidéos, sans toucher « Télécharger »."), "iphoneranger", false, null)), null, Tr._("Relier un téléphone…") + "|code qr", Tr._("Dossier des arrivées")), Tr._("Dossier des arrivées"), delegate { Barre.Ouvrir(Pont.Telechargements); }, Tr._("Relier un téléphone…"), delegate { if (Encoche.Moi != null) Encoche.Moi.Ouvrir("iphone"); });
            var l = Telephones.Tous; if (l.Count > 0) yield return Note(B(Tr._("Téléphones reliés"), l.Select(a => new Rang { Nom = a.Genre, Aide = VuLe(a), Signe = "telephone", Couleur = "#34C759", Droite = delegate { return Pilule(Tr._("Oublier"), false, delegate { Telephones.Oublier(a); Preferences.Revoir(); }); } }).ToArray()), Tr._("Chaque téléphone a sa propre clé, qui ne marche que sur lui. L’oublier la supprime."));
        }

        // --- general ---
        static IEnumerable<Bloc> General()
        {
            yield return B(null, Aller("infos").Avec("a propos de ce pc modele puce memoire version"), Aller("maj").Avec("update windows"), Aller("stockage").Avec("disque place corbeille applications desinstaller")); yield return B(null, Aller("iphone").Avec("telephone photo partage airdrop"));
            yield return B(null, Aller("heure").Avec("fuseau"), Aller("langue").Avec("francais anglais format"), Aller("ouverture").Avec("demarrage automatique"), Aller("donner").Avec("hotspot point acces")); yield return B(null, Aller("glowup").Avec("quitter menu demarrer accueil"));
        }
        static IEnumerable<Bloc> Langue_()
        {
            var c = System.Globalization.CultureInfo.CurrentCulture; var d = c.DateTimeFormat; string region; try { region = new System.Globalization.RegionInfo(c.Name).DisplayName; } catch (ArgumentException) { region = c.DisplayName; }
            yield return Note(B(null, Choix(Tr._("Langue de GlowUp"), null, "langue", "", new[] { "", "fr", "en" }, new[] { Tr._("Celle de Windows"), "Français", "English" }, null).Avec("francais anglais language")), Tr._("La langue change à la prochaine ouverture de GlowUp."));
            yield return B(null, Info(Tr._("Région"), region), Info(Tr._("Premier jour de la semaine"), Majuscule(d.GetDayName(d.FirstDayOfWeek))), Info(Tr._("Format de la date"), DateTime.Today.ToString("d", c)), Info(Tr._("Format de l’heure"), DateTime.Now.ToString("t", c)), Info(Tr._("Format des nombres"), 1234567.89.ToString("N", c)));
        }
        static IEnumerable<Bloc> LAppli()
        {
            yield return B(null, Oui(Tr._("Démarrer avant les autres apps"), Tr._("Le bureau est prêt tout de suite quand tu ouvres ta session."), "premier", true, Demarrage.Regler), Oui(Tr._("Afficher dans le menu Démarrer"), "Ctrl Alt G", "menudemarrer", true, Lien.Regler)); yield return B(null, Bouton(Tr._("Écran d’accueil"), null, Tr._("Revoir"), delegate { Accueil.Lancer(false); }), Bouton(Tr._("Dock d’origine"), Tr._("Remet les icônes du début."), Tr._("Rétablir…"), LeDock.Reprendre));
            yield return Pied(Cites(B(null, Texte(Tr._("Quitter GlowUp te rend Windows comme avant. Un bouton le ramène."))), null, Tr._("Quitter GlowUp…") + "|fermer arreter windows"), Tr._("Quitter GlowUp…"), delegate { Adieu.Lancer(); Barre.Moi.Close(); });
        }

        // --- la barre des menus ---
        static IEnumerable<Bloc> Menus()
        {
            Action r = Barre.Repeupler; string[] n = { "0", "5", "10", "15", "20", "30", "50" };
            yield return B(null, Choix(Tr._("Masquer/afficher automatiquement la barre des menus"), null, "barre-cache", "plein", new[] { "toujours", "plein" }, new[] { Tr._("Toujours"), Tr._("En plein écran uniquement") }, Barre.Cacher).Avec("cacher disparaitre"), Oui(Tr._("Afficher l’arrière-plan de la barre des menus"), null, "barre-fond", true, r).Avec("fond ombre transparent"), Choix(Tr._("Documents récents"), null, "barre-recents", "10", n, n.Select(x => x == "0" ? Tr._("Aucun") : x).ToArray(), null).Avec("elements recents"));
            yield return Cites(B(Tr._("Commandes de la barre des menus"), new Rang { Nom = Tr._("Ajouter des commandes…"), Muet = true, Dessous = Vitrine }), Centre.Modifier, Tr._("Ajouter des commandes…") + "|tuiles boutons centre de controle");
            yield return Cites(Cites(B(null, new Rang { Nom = Tr._("Horloge"), Signe = "horloge", Couleur = "#8E8E93", Creux = true, Droite = delegate { return Pilule(Tr._("Options d’horloge…"), false, Feuille("horloge")); } }.Avec("heure date"),
                Commande("loupe", "#0A7AFF", "Spotlight", "barre-loupe", true, r, null), Commande("wifi", "#0A7AFF", "Wi-Fi", "barre-wifi", true, r, null), Commande("bluetooth", "#0A7AFF", "Bluetooth", "barre-bt", false, r, null), Commande("batterie", "#34C759", Tr._("Batterie"), "barre-pile", true, r, delegate { return Pilule(Tr._("Options de batterie…"), false, Feuille("pile")); }),
                Commande("lune", "#5856D6", Tr._("Concentration"), "barre-lune", true, r, delegate { return Deroulant("barre-lunemode", "actif", new[] { "actif", "toujours" }, new[] { Tr._("Afficher si actif"), Tr._("Toujours afficher") }, r); }).Avec("ne pas deranger focus"), Commande("projeter", "#0A7AFF", Tr._("Recopie de l’écran"), "barre-recopie", false, r, null).Avec("tele hdmi"), Commande("hp", "#FF2D55", Tr._("Son"), "barre-son", false, r, null).Avec("volume"), Commande("note", "#FF3B30", Tr._("À l’écoute"), "barre-musique", false, r, null).Avec("musique morceau")),
                Feuille("horloge"), Tr._("Afficher le jour de la semaine"), Tr._("Afficher la date"), Tr._("Afficher l’heure avec les secondes")), Feuille("pile"), Tr._("Afficher le pourcentage") + "|batterie");
            yield return Pied(Note(B(null, Oui(Tr._("Menus de l’application"), Tr._("Fichier, Édition, Présentation… à côté du nom de l’app."), "barre-menus", true, r), Aller("ile").Avec("encoche notch dynamic island"), Aller("centre")), Tr._("Un point vert s’allume quand la caméra sert, un point orange quand le micro sert.")), Tr._("Rétablir le centre de contrôle…"), delegate { Alerte.Demander(Tr._("Rétablir le centre de contrôle ?"), Tr._("Ses commandes reprennent leur place du début."), "centre", Tr._("Rétablir"), false, Centre.Origine_); });
        }
        static Rang Commande(string signe, string couleur, string nom, string cle, bool defaut, Action apres, Func<FrameworkElement> droite) { return new Rang { Nom = nom, Signe = signe, Couleur = couleur, Coche = delegate { return Reglages.Lire(cle, defaut); }, Cocher = delegate(bool v) { Reglages.Ecrire(cle, v); apres(); }, Droite = droite }; }
        // La carte du haut : ce que sont les commandes, le bouton, et un petit dessin du centre de controle.
        static FrameworkElement Vitrine()
        {
            var g = new Grid { Height = 80 }; g.Children.Add(new Maquette { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top }); g.Children.Add(new TextBlock { Text = Tr._("Les commandes s’affichent dans le centre de contrôle et dans la barre des menus."), FontSize = 11, LineHeight = 14, Foreground = Ton.Gris, TextWrapping = TextWrapping.Wrap, Width = 268, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(10, 10, 0, 0) });
            var b = Pilule(Tr._("Ajouter des commandes…"), false, Centre.Modifier); b.HorizontalAlignment = HorizontalAlignment.Left; b.VerticalAlignment = VerticalAlignment.Bottom; b.Margin = new Thickness(10, 0, 0, 10); g.Children.Add(b); return g;
        }
        static IEnumerable<Bloc> OptionsHorloge() { yield return B(Tr._("Date"), Oui(Tr._("Afficher la date"), null, "barre-date", true, Barre.Heure), Oui(Tr._("Afficher le jour de la semaine"), null, "barre-jour", true, Barre.Heure)); yield return B(Tr._("Heure"), Oui(Tr._("Afficher l’heure avec les secondes"), null, "barre-secondes", false, Barre.Heure)); }
        static IEnumerable<Bloc> OptionsPile() { yield return B(null, Oui(Tr._("Afficher le pourcentage"), null, "barre-pourcent", true, Barre.Repeupler)); }

        // --- bureau et Dock ---
        static Rang VerreDuDock(string nom) { return Oui(nom, Tr._("Activé, le Dock est en verre. Désactivé, il devient plein."), delegate { return LeDock.EnVerre; }, delegate(bool v) { LeDock.Vitre(v); Preferences.Revoir(); }).Avec("liquid glass verre dock transparent plein enlever"); }
        static void Ecrire(string cle, double v) { Reglages.Ecrire(cle, ((int)Math.Round(v * 100)).ToString()); }
        static IEnumerable<Bloc> BureauEtDock()
        {
            yield return Cites(B("Dock", Duo("dock icones grandes petites", Tr._("Taille"), delegate { return Tirette(216, Tr._("Petite"), Tr._("Grande"), LeDock.Taille, delegate(double v) { LeDock.Taille = v; }, delegate(double v) { Ecrire("docktaille", v); LeDock.Recaler(); }, null); }, Tr._("Agrandissement"), delegate { return Tirette(216, (Tr.Francais ? "Non" : "Off") + "|" + Tr._("Petit"), Tr._("Grand"), Reglages.Lire("loupe") ? Math.Max(.05, LeDock.Loupe) : 0, delegate(double v) { bool oui = v > .04; if (oui != Reglages.Lire("loupe")) Reglages.Ecrire("loupe", oui); if (oui) LeDock.Loupe = v; }, delegate(double v) { if (v > .04) Ecrire("dockloupe", v); }, null); })), null, Tr._("Agrandissement") + "|loupe dock grossir");
            yield return B(null, VerreDuDock("Liquid Glass"), Choix(Tr._("Animation des fenêtres réduites"), null, "genieeffet", "genie", new[] { "genie", "echelle" }, new[] { Tr._("Effet génie"), Tr._("Effet d’échelle") }, null).Avec("reduire genie"));
            yield return B(null, Oui(Tr._("Masquer/afficher automatiquement le Dock"), null, delegate { return Reglages.Texte("dockfixe", "0") != "1"; }, delegate(bool v) { LeDock.Fixer(!v); }).Avec("cacher disparait"), Oui(Tr._("Animation à l’ouverture des applications"), null, "dockrebond", true, null).Avec("rebond"), Oui(Tr._("Afficher les indicateurs d’ouverture d’applications"), null, "dockpoints", true, LeDock.Pointer).Avec("point"));
            yield return B(Tr._("Bureau"), R(Tr._("Afficher les éléments"), null, delegate { var c = new Case(MenuBureau.Icones) { Change = delegate { MenuBureau.Basculer(); } }; var m = Mot(Tr._("Sur le bureau"), false); m.MouseLeftButtonUp += delegate { c.Basculer(); }; var s = Cote_(c, m); m.Margin = new Thickness(7, 0, 0, 0); return s; }).Avec("icones fichiers bureau cacher"), Aller("widgets").Avec("horloge meteo"), Oui(Tr._("Menus de GlowUp au clic droit"), Tr._("Sur le bureau et sur les fichiers. Maj + clic droit donne celui de Windows."), "clicbureau", true, Fenetres.Regler).Avec("menu contextuel"));
            yield return B(Tr._("Fenêtres"), Oui(Tr._("Boutons rouge, jaune et vert"), Tr._("En haut à droite des fenêtres, à la place de ceux de Windows."), "pastilles", true, Fenetres.Regler).Avec("pastilles fermer reduire"), Oui(Tr._("Continuer la musique quand on ferme la fenêtre"), Tr._("Spotify, Apple Music, Deezer… : « Quitter », dans le Dock, l’arrête."), "musiquefond", true, null).Avec("spotify fermer fond son rouge"));
            yield return Pied(Cites(Sous(B("Mission Control", Oui(Tr._("Grouper les fenêtres par application avec Alt Tab"), null, "alttab", true, delegate { Basculeur.Regler(Barre.Moi.Dispatcher); })), Tr._("Mission Control montre toutes tes fenêtres ouvertes, côte à côte.")), Feuille("coins"), Tr._("Coins actifs") + "|coin souris"), Tr._("Raccourcis…"), Feuille("raccourcis"), Tr._("Coins actifs…"), Feuille("coins"));
        }
        static readonly string[] actions = { "rien", "fenetres", "launchpad", "bureau", "centre", "recherche", "veille", "verrou" };
        static string NomAction(string a) { return a == "fenetres" ? Tr._("Toutes les fenêtres") : a == "launchpad" ? "Launchpad" : a == "bureau" ? Tr._("Bureau") : a == "centre" ? Tr._("Centre de contrôle") : a == "recherche" ? "Spotlight" : a == "veille" ? Tr._("Éteindre l’écran") : a == "verrou" ? Tr._("Verrouiller l’écran") : "–"; }
        static IEnumerable<Bloc> Coins()
        {
            bool oui = Reglages.Lire("coins"); yield return Note(B(null, oui ? new Rang { Dessous = delegate {
                var g = new Grid { Height = 168, Margin = new Thickness(6, 12, 6, 12) }; var e = Cadre(160, 90, 8, new Rectangle { Fill = Fond == null ? Ton.Piste : (Brush)new ImageBrush(Fond) { Stretch = Stretch.UniformToFill } }); e.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(e);
                foreach (string c in new[] { "hg", "hd", "bg", "bd" }) { string cle = "coin-" + c, v = Barre.Coin(c); var f = Liste(NomAction(v), delegate { return actions.Select(x => Article.Choix(NomAction(x), x == v, delegate { Reglages.Ecrire(cle, x); })); }); f.HorizontalAlignment = c[1] == 'g' ? HorizontalAlignment.Left : HorizontalAlignment.Right; f.VerticalAlignment = c[0] == 'h' ? VerticalAlignment.Top : VerticalAlignment.Bottom; g.Children.Add(f); } return g; } } : null, Oui(Tr._("Coins actifs"), null, "coins", true, null, true)), Tr._("Amène la souris dans un coin et restes-y un court instant."));
        }

        // --- le centre de controle ---
        static IEnumerable<Bloc> Controle()
        {
            yield return Pied(B(null, Oui(Tr._("Boutons liquides"), Tr._("Tire un bouton : il s’étire et fusionne avec ses voisins, puis reprend sa place."), "centreliquide", true, null).Avec("goutte liquid glass"), Choix(Tr._("Affichage du volume et de la luminosité"), Tr._("Où le niveau s’affiche quand tu appuies sur les touches."), "niveaux", "encoche", new[] { "encoche", "coin", "windows" }, new[] { Encoche.Choisie ? "Dynamic Island" : Tr._("Encoche"), Tr._("Coin de l’écran"), "Windows" }, Niveaux.Regler).Avec("touches son")), Tr._("Modifier les commandes…"), Centre.Modifier);
        }

        // --- la Dynamic Island, ou l'encoche ---
        // Le fond d'ecran, en petit, derriere un dessin noir : trop sombre, il est eclairci, sinon l'encoche ne se verrait pas.
        static Grid Decor() { var g = new Grid(); var f = Fond as BitmapSource; g.Children.Add(new Rectangle { Fill = Fond == null ? Ton.Piste : (Brush)new ImageBrush(Fond) { Stretch = Stretch.UniformToFill } }); if (f != null) g.Children.Add(new Rectangle { Fill = Brushes.White, Opacity = Math.Max(0, .46 - Lueur(f)) }); return g; }
        static double Lueur(BitmapSource f) { var p = new FormatConvertedBitmap(new TransformedBitmap(f, new ScaleTransform(16.0 / f.PixelWidth, 9.0 / f.PixelHeight)), PixelFormats.Gray8, null, 0); int l = p.PixelWidth; var o = new byte[l * p.PixelHeight]; p.CopyPixels(o, l, 0); return o.Average(x => (double)x) / 255; }
        static FrameworkElement Silhouette(bool ile)
        {
            var g = Decor(); g.Children.Add(new Border { Height = 9, Background = Dessin.B("#52000000"), VerticalAlignment = VerticalAlignment.Top }); g.Children.Add(new Border { Width = ile ? 34 : 36, Height = ile ? 7.5 : 9, CornerRadius = ile ? new CornerRadius(3.8) : new CornerRadius(0, 0, 3.5, 3.5), Background = Brushes.Black, VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, ile ? 2.5 : 0, 0, 0) }); return Cadre(118, 62, 8, g);
        }
        static IEnumerable<Bloc> Ile()
        {
            bool i = Encoche.Choisie; Action a = Encoche.Appliquer; string[] t = { "petite", "moyenne", "grande" }, tn = { Tr._("Petite"), Tr._("Moyenne"), Tr._("Grande") };
            yield return B(null, Oui(Tr._("Afficher en haut de l’écran"), null, delegate { return Reglages.Lire("encoche"); }, delegate(bool v) { Barre.Moi.Regler("encoche", v); }), new Rang { Nom = Tr._("Forme"), Haut = true, Droite = delegate { return Vignettes(new[] { Tr._("Encoche"), "Dynamic Island" }, delegate(int n) { return Silhouette(n == 1); }, i ? 1 : 0, 8, 14, delegate(int n) { Reglages.Ecrire("encocheforme", n == 1 ? "ilot" : "encoche"); a(); Renommer(); Preferences.Revoir(); }); } }.Avec("notch capsule"), Choix(Tr._("Taille"), null, i ? "ilottaille" : "encochetaille", "moyenne", t, tn, a));
            yield return B(Tr._("Au passage de la souris"), Oui(Tr._("Réagir à la souris"), Tr._("Elle gonfle un peu quand la souris arrive."), "ilotvie", true, null), Oui(Tr._("Glisser pour changer de morceau"), Tr._("Tire-la vers la gauche ou la droite : morceau suivant ou précédent, sans rien ouvrir."), "ilotglisse", true, null).Avec("musique suivant precedent"), i ? Oui(Tr._("Ouvrir au survol"), Tr._("Sinon, un clic l’ouvre."), "ilotsurvol", false, a) : null, i ? Oui(Tr._("Aspirer le pointeur"), Tr._("Il disparaît quand il passe dessous."), "ilottrou", true, a) : null);
            yield return B(Tr._("Contenu"), Oui(i ? Tr._("Appareils connectés") : Tr._("Bluetooth sous la musique"), null, i ? "ilotbt" : "encochebt", true, a), i ? null : Choix(Tr._("Partie droite"), Tr._("À côté de la musique, quand elle est ouverte."), "encochedroite", "calendrier", new[] { "calendrier", "meteo", "minuteur", "systeme", "raccourcis", "rien" }, new[] { Tr._("Calendrier"), Tr._("Météo"), Tr._("Minuteur"), Tr._("Mon PC"), Tr._("Raccourcis"), Tr._("Rien") }, a), Oui(Tr._("Paroles des chansons"), Tr._("Elles défilent avec la musique. Le titre et l’artiste partent à lrclib.net pour les recevoir."), "paroles", false, Encoche.Appliquer).Dit(), Oui(Tr._("Temps du minuteur au survol"), Tr._("À côté de la musique, juste l’anneau ; les chiffres sortent quand la souris passe dessus."), "minuteurtemps", true, a), Oui(Tr._("Garder en plein écran"), Tr._("Elle reste en haut pendant une vidéo ou un jeu."), "encocheplein", true, a));
        }

        // --- IA : la place est prete, chacun y met la sienne (IA.cs) ---
        static IEnumerable<Bloc> UneIA()
        {
            const string code = "https://github.com/DigitalEliteSites/glowup/blob/main/src/IA.cs"; yield return Cites(B(null, Tete("ia", Tr._("Une place pour ton intelligence artificielle à toi. GlowUp est livré sans IA : rien ne t’écoute et rien n’est envoyé."), null)), null, "assistant intelligence artificielle vocal agent");
            yield return B(Tr._("Le mot du créateur"), new Rang { Nom = Tr._("La mienne est personnelle"), Aide = Tr._("J’ai fabriqué mon propre agent : on l’appelle par son nom, il répond à voix haute, ouvre les apps, écrit et cherche. Il marche avec mes clés, alors il reste chez moi."), Signe = "cadenas", Couleur = "#8E8E93" }.Dit(), new Rang { Nom = Tr._("Tu peux faire la tienne"), Aide = Tr._("Le code est libre. Choisis le nom, la voix et le service que tu veux, et branche-la ici."), Signe = "crayon", Couleur = "#34C759" }.Dit());
            yield return Pied(Note(B(Tr._("Comment faire"), new Rang { Nom = Tr._("1. Ouvre le fichier src/IA.cs"), Aide = Tr._("C’est l’endroit prévu : deux petites fonctions à remplir.") }.Dit(), new Rang { Nom = Tr._("2. Écris ce que fait ton IA"), Aide = Tr._("Quand on l’appelle, et quand on lui pose une question depuis Spotlight. Puis mets « Prete » à vrai.") }.Dit(), new Rang { Nom = Tr._("3. Double-clique sur install.cmd"), Aide = Tr._("Son icône arrive dans la barre des menus. Deux petits coups sur Ctrl l’appellent aussi.") }.Dit()), Tr._("Garde ta clé pour toi : ne l’écris jamais dans le code que tu partages.")), Tr._("Voir le fichier sur GitHub…"), delegate { Barre.Ouvrir(code); });
        }

        // --- Spotlight, fond d'ecran, widgets ---
        static IEnumerable<Bloc> Recherche()
        {
            yield return B(null, R(Tr._("Raccourci clavier"), null, delegate { return Cote_(Mot(Tr._("Alt Espace"), true), Pilule(Tr._("Ouvrir"), false, Spotlight.Basculer)); })); yield return Note(B(null, Oui(Tr._("Historique du presse-papiers"), Tr._("Tes 25 dernières copies, à retrouver dans Spotlight."), delegate { return Copies; }, delegate(bool v) { Copies = v; }).Avec("copier coller copies").Dit(), Bouton(Tr._("Tes copies"), null, Tr._("Afficher"), Spotlight.Presse_)), Tr._("L’historique reste sur ton PC et s’efface quand il s’éteint."));
        }
        static string NomDuFond(string c) { if (c.StartsWith("vagues")) return Tr._("Vagues de GlowUp"); if (c.StartsWith("dessin:")) return Toile.Nom(c.Substring(7)); if (!c.StartsWith("photo:")) return Tr._("Image personnelle"); string n = c.Substring(6).Split('|')[0]; return n.IndexOf('\\') < 0 ? n : System.IO.Path.GetFileNameWithoutExtension(n); }
        static IEnumerable<Bloc> Papier()
        {
            string c = Fonds.Actuel; var l = Fonds.Familles(); var f = l.FirstOrDefault(x => c.StartsWith("photo:" + x.Nom + "|")); var r = new List<Rang> { f != null && f.Images.Count > 1 ? R(NomDuFond(c), null, delegate { string p = "photo:" + f.Nom + "|"; var v = new[] { "auto" }.Concat(Fonds.VariantesDe(f)).ToArray(); return Liste(Variante(c.Substring(p.Length)), delegate { return v.Select(x => Article.Choix(Variante(x), c == p + x, delegate { Fonds.Choisir(p + x); })); }); }) : new Rang { Nom = NomDuFond(c) } };
            if (Fonds.Vagues) r.Add(Oui(Tr._("Fond animé"), Tr._("Les vagues bougent doucement. Elles s’arrêtent derrière une fenêtre en grand."), "anime", true, delegate { if (Barre.Applique != null) Barre.Applique(); })); r.Add(Assorti(Tr._("Sur l’écran verrouillé aussi")));
            yield return Cites(Nu(delegate
            {
                var g = new Grid { Margin = new Thickness(0, 2, 0, 0) }; var e = Cadre(172, 108, 10, new Rectangle { Fill = Fond == null ? Ton.Piste : (Brush)new ImageBrush(Fond) { Stretch = Stretch.UniformToFill } }); e.HorizontalAlignment = HorizontalAlignment.Left; e.VerticalAlignment = VerticalAlignment.Top; g.Children.Add(e); var d = new StackPanel { Margin = new Thickness(184, 0, 0, 0) }; d.Children.Add(Preferences.Boite(r)); g.Children.Add(d);
                var b = Cote_(Pilule(Tr._("Me surprendre"), false, delegate { Fonds.Surprendre(); Preferences.Apres(2600, Preferences.Revoir); }), Pilule(Tr._("Ouvrir le dossier…"), false, delegate { Directory.CreateDirectory(Fonds.Dossier); Barre.Ouvrir(Fonds.Dossier); })); d.Children.Add(b); return g;
            }), null, Tr._("Fond animé") + "|vagues", Tr._("Sur l’écran verrouillé aussi") + "|assorti", Tr._("Me surprendre") + "|hasard", Tr._("Ouvrir le dossier…") + "|wallpaper image photo");
            yield return new Bloc { Nu = delegate { return new Rectangle { Height = 1, Fill = Ton.Filet, Margin = new Thickness(-20, 14, -20, 0) }; } }; string b0 = AppDomain.CurrentDomain.BaseDirectory;
            yield return Bande(Tr._("Vagues de GlowUp"), 5, new[] { "auto", "jour", "soir", "nuit" }.Select(a => Carreau(a == "auto" ? Tr._("Automatique") : Tr._(char.ToUpper(a[0]) + a.Substring(1)), System.IO.Path.Combine(b0, "fond-" + (a == "auto" ? "jour" : a) + ".png"), a == "auto" ? System.IO.Path.Combine(b0, "fond-nuit.png") : null, c == "vagues:" + a, delegate { Fonds.Choisir("vagues:" + a); Preferences.Revoir(); })));
            string vu = c.StartsWith("dessin:") ? c.Substring(7) : null; var t = Toile.Choisis.Select(x => x[0]).ToList(); if (vu != null) { t.Remove(vu); t.Insert(0, vu); } yield return Bande(Tr._("Dessinés par GlowUp"), t.Count, t.Take(4).Select(x => Carreau(Toile.Nom(x), "dessin:" + x + "#2", Toile.SuitLHeure(x) ? "dessin:" + x + "#0" : null, x == vu, delegate { Fonds.Dessiner(x, Preferences.Revoir); })));
            if (f != null) { l.Remove(f); l.Insert(0, f); } yield return Bande(Tr._("Tes photos"), l.Count, new[] { Ajout() }.Concat(l.Take(3).Select(x => Carreau(x.Nom, x.Du(2), x.Images.Count > 1 ? x.Du(0) : null, x == f, delegate { Fonds.Choisir("photo:" + x.Nom + "|auto"); Preferences.Revoir(); }))));
        }
        static string Variante(string v) { return v == "auto" ? Tr._("Automatique") : Tr._(char.ToUpper(v[0]) + v.Substring(1)); }
        static Rang Assorti(string nom) { return Oui(nom, Tr._("La même image quand le PC est verrouillé."), delegate { return Reglages.Lire("verrou"); }, delegate(bool v) { Reglages.Ecrire("verrou", v); if (!v) Profil.Astuces(true); Barre.Assortir(); }); }
        // Une rangee de fonds : le titre, « Tout afficher » et quatre images.
        static Bloc Bande(string titre, int n, IEnumerable<FrameworkElement> l)
        {
            return new Bloc { Titre = titre, ADroite = delegate { var m = new TextBlock { Text = Tr._("Tout afficher") + (n > 0 ? " (" + n + ")" : ""), FontSize = 11.5, Foreground = Ton.Gris, VerticalAlignment = VerticalAlignment.Center, Background = Brushes.Transparent }; m.MouseEnter += delegate { m.Foreground = Ton.Encre; }; m.MouseLeave += delegate { m.Foreground = Ton.Gris; }; m.MouseLeftButtonUp += delegate { Galerie.Basculer(); }; return m; }, Nu = delegate { var s = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(-4, 0, 0, 2) }; foreach (var x in l) s.Children.Add(x); return s; } };
        }
        static FrameworkElement Carreau(string nom, string f, string f2, bool ici, Action a)
        {
            const double l = 109, h = 68; var g = new Grid { Background = Ton.Piste }; g.Children.Add(Galerie.Vue(f, l, h, essai, delegate { return false; })); if (f2 != null) { var d = Galerie.Vue(f2, l, h, essai, delegate { return false; }); d.Clip = Geometry.Parse("M 62,0 L 109,0 L 109,68 L 47,68 Z"); g.Children.Add(d); }
            var s = new StackPanel { Width = 122, Background = Brushes.Transparent }; s.Children.Add(new Border { BorderThickness = new Thickness(2.5), BorderBrush = ici ? Ton.Accent : Brushes.Transparent, CornerRadius = new CornerRadius(12), Padding = new Thickness(1.5), Child = Cadre(l, h, 8, g), HorizontalAlignment = HorizontalAlignment.Center }); s.Children.Add(new TextBlock { Text = nom, FontSize = 11.5, Foreground = Ton.Encre, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(5, 3, 5, 0) }); s.MouseLeftButtonUp += delegate { if (!ici) a(); }; return s;
        }
        static FrameworkElement Ajout()
        {
            var g = new Grid { Background = Ton.Carte }; var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; p.Children.Add(new Sym("photo", 24, Ton.Gris)); p.Children.Add(new TextBlock { Text = Tr._("Ajouter…"), FontSize = 11, Foreground = Ton.Gris, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 3, 0, 0) }); g.Children.Add(p); var s = new StackPanel { Width = 122, Background = Brushes.Transparent }; var b = Cadre(109, 68, 8, g); b.Margin = new Thickness(0, 4, 0, 0); s.Children.Add(b);
            s.MouseEnter += delegate { g.Background = Ton.Bouton; }; s.MouseLeave += delegate { g.Background = Ton.Carte; }; s.MouseLeftButtonUp += delegate { if (Galerie.Importer(Window.GetWindow(s))) Preferences.Revoir(); }; return s;
        }
        static IEnumerable<Bloc> LesWidgets()
        {
            Action a = delegate { if (Barre.Applique != null) Barre.Applique(); }; bool oui = Reglages.Lire("widgets"); yield return Pied(Cites(B(null, Oui(Tr._("Afficher les widgets sur le bureau"), null, "widgets", true, a, true), oui ? Style(false) : null), null, Tr._("Modifier les widgets…") + "|ajouter enlever", Tr._("Ranger les widgets") + "|aligner colonnes"), Tr._("Ranger les widgets"), Widgets.Ranger, Tr._("Modifier les widgets…"), GalerieWidgets.Basculer); if (!oui) yield break;
            yield return B(Tr._("Au passage de la souris"), Oui(Tr._("Lumière blanche"), Tr._("Un reflet blanc suit la souris sur le widget."), "wreflet", true, null).Avec("reflet blanc truc sort touche"), Oui(Tr._("Grossir légèrement"), Tr._("Le widget se soulève un peu."), "wgrossir", true, null));
        }

        // --- notifications, son, concentration ---
        static ImageSource Vue(string nom) { string n = Applis.Norm(nom); var l = Applis.Liste; if (l == null || n == "") return null; var a = l.FirstOrDefault(x => Applis.Norm(x.Nom) == n) ?? l.FirstOrDefault(x => Applis.Norm(x.Nom).StartsWith(n)); return a == null ? null : Applis.Nette(a); }
        static IEnumerable<Bloc> Notifications()
        {
            bool oui = Reglages.Lire("avis"); yield return Sous(B(Tr._("Centre de notifications"), Choix(Tr._("Afficher les aperçus"), Tr._("Le nom et le message. Sinon, juste l’app."), "avistexte", "1", new[] { "1", "0" }, new[] { Tr._("Toujours"), Tr._("Jamais") }, null).Avec("nom message"), new Rang { Nom = Tr._("Afficher les notifications :") }, Retrait_(Oui(Encoche.Choisie ? Tr._("dans la Dynamic Island") : Tr._("dans l’encoche"), null, "avis", true, Notifs.Lancer, true)), Retrait_(Oui(Tr._("en bas à droite, par Windows"), null, delegate { return Banniere.Gardee; }, delegate(bool v) { Reglages.Ecrire("avisbanniere", v); Banniere.Regler(); }))), Tr._("Le centre de notifications s’ouvre et se ferme en cliquant sur l’heure, dans la barre des menus."));
            if (!Notifs.Permis && !essai) yield return B(null, Bouton(Tr._("Windows ne laisse pas GlowUp lire les notifications"), null, Tr._("Autoriser…"), delegate { Barre.Ouvrir("ms-settings:privacy-notifications"); })); var l = Notifs.Applications.OrderBy(x => x[2], StringComparer.CurrentCultureIgnoreCase).ToList(); if (l.Count == 0) yield break;
            yield return B(Tr._("Notifications des applications"), l.Select(x => { string id = x[1]; var v = Vue(x[2]); return new Rang { Nom = x[2], Aide = x[0] == "0" ? Tr._("Désactivées") : !oui && !Banniere.Gardee ? Tr._("Centre de notifications") : Notifs.EstDiscret(x[2]) ? Tr._("Bannières, sans aperçu") : Tr._("Bannières"), Image = v, Signe = v == null ? "cloche" : null, Couleur = "#8E8E93", Clic = delegate { Preferences.Feuille(x[2], delegate { return AvisDe(id); }); } }; }).ToArray());
        }
        static Rang Retrait_(Rang r) { r.Creux = true; return r; }
        static IEnumerable<Bloc> AvisDe(string id)
        {
            var x = Notifs.Applications.FirstOrDefault(a => a[1] == id); if (x == null) yield break; bool oui = x[0] != "0"; yield return Note(B(null, Oui(Tr._("Autoriser les notifications"), null, delegate { return oui; }, delegate(bool v) { if (v != oui) Notifs.Basculer(id); Preferences.Revoir(); }), oui ? Oui(Tr._("Afficher les aperçus"), null, delegate { return !Notifs.EstDiscret(x[2]); }, delegate(bool v) { if (v == Notifs.EstDiscret(x[2])) Notifs.Taire(x[2]); Preferences.Revoir(); }) : null), Tr._("Sans aperçu, ni le nom ni le message ne s’affichent : juste l’app."));
        }
        static double volume = -1; static bool muet; static string prises; static List<Branche> sorties, entrees; static bool cherche;
        static async void VivreSon()
        {
            if (cherche) return; cherche = true; try { var s = await Task.Run(delegate { return Sorties.Liste(false); }); var e = await Task.Run(delegate { return Sorties.Liste(true); }); double v = Materiel.Volume; bool m = Materiel.Muet; string p = string.Join("|", s.Concat(e).Select(x => x.Id + x.Ici)); if (p == prises && Math.Abs(v - volume) < .005 && m == muet) return; sorties = s; entrees = e; prises = p; volume = v; muet = m; if (Mouse.LeftButton != MouseButtonState.Pressed) Preferences.Revoir(); } finally { cherche = false; }
        }
        static bool versMicro; static string TypeDe(Branche p) { return p.Genre == "micro" ? Tr._("Micro") : p.Genre == "casque" ? Tr._("Casque") : p.Genre == "ecouteurs" ? Tr._("Écouteurs") : p.Genre == "bureau" ? Tr._("Écran") : Tr._("Haut-parleurs"); }
        // Le tableau des sorties ou des micros : celui qui sert est grise.
        static FrameworkElement Prises()
        {
            var s = new StackPanel(); var o = new Onglets(new[] { Tr._("Sortie"), Tr._("Entrée") }, versMicro ? 1 : 0, 460, delegate(int n) { versMicro = n == 1; Preferences.Revoir(); }) { Margin = new Thickness(0, 10, 0, 8) }; s.Children.Add(o); Func<string, string, FrameworkElement, Border> ligne = (a, b, x) => { var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) }); return new Border { Child = g, Height = 28 }; };
            Action<string, string, bool, bool, Action> mets = (a, b, tete, ici, clic) => { var l = ligne(a, b, null); l.Height = tete ? 24 : 28; var g = (Grid)l.Child; for (int i = 0; i < 2; i++) { var m = Mot(i == 0 ? a : b, tete); m.HorizontalAlignment = HorizontalAlignment.Left; m.Margin = new Thickness(10, 0, 0, 0); if (tete) m.FontSize = 11.5; Grid.SetColumn(m, i); g.Children.Add(m); } if (ici) l.Background = Ton.Appui; else if (!tete && s.Children.Count % 2 == 0) l.Background = Ton.Survol; else l.Background = Brushes.Transparent; if (tete) { l.BorderBrush = Ton.Filet; l.BorderThickness = new Thickness(0, 0, 0, 1); } if (clic != null) l.MouseLeftButtonUp += delegate { clic(); }; s.Children.Add(l); };
            mets(Tr._("Nom"), Tr._("Type"), true, false, null); var v = versMicro ? entrees : sorties; if (v != null) foreach (var p in v) { var q = p; mets(p.Nom, TypeDe(p), false, p.Ici, p.Ici ? (Action)null : delegate { Sorties.Choisir(q.Id); prises = null; Preferences.Apres(250, VivreSon); }); } if (v == null || v.Count == 0) mets(Tr._("Aucun appareil trouvé"), "", false, false, null); s.Children.Add(new Border { Height = 8 }); return s;
        }
        static IEnumerable<Bloc> Son()
        {
            yield return B(Tr._("Effets sonores"), Oui(Tr._("Émettre un son à l’ouverture de session"), null, "accueilson", true, null).Avec("bienvenue accueil demarrage"), Oui(Tr._("Émettre un son à l’arrivée d’une photo de l’iPhone"), null, "iphoneson", true, null));
            yield return B(Tr._("Sortie et entrée"), new Rang { Nom = Tr._("Sortie"), Mots = "enceinte casque micro entree", Muet = true, Dessous = Prises }); yield return B(null, new Rang { Nom = Tr._("Volume de sortie"), Haut = true, Droite = delegate {
                var s = new StackPanel(); s.Children.Add(Cote_(new Sym("son0", 15, Ton.Gris), new Curseur(210, Math.Max(0, volume), null) { Change = delegate(double v) { volume = v; Materiel.Volume = v; } }, new Sym("hp", 17, Ton.Gris))); var c = new Case(muet) { Change = delegate(bool v) { muet = v; Materiel.Muet = v; } }; var m = Mot(Tr._("Muet"), false); m.MouseLeftButtonUp += delegate { c.Basculer(); }; var d = Cote_(c, m); m.Margin = new Thickness(7, 0, 0, 0); d.Margin = new Thickness(0, 5, 0, 0); s.Children.Add(d); return s; } }.Avec("couper le son silence muet"));
            foreach (var x in Melange()) yield return x;
        }
        static bool? calmeVu; static void VivreCalme() { bool a = Calme.Actif; if (calmeVu != a) { calmeVu = a; Preferences.Revoir(); } }
        static string Jusqua { get { return !Calme.Actif ? null : Calme.Jusque > DateTime.Now ? Tr._("Jusqu’à ") + Calme.Jusque.ToString("t", Tr.C) : Tr._("Activé"); } }
        static IEnumerable<Bloc> Concentration()
        {
            var r = Aller("npd"); string e = Jusqua; if (e != null) r.Droite = delegate { return Mot(e, true); }; yield return B(null, r.Avec("concentration focus silence")); yield return B(null, new Rang { Nom = Tr._("Dans la barre des menus"), Aide = Tr._("La lune s’allume quand un mode de concentration est actif."), Droite = delegate { return Deroulant("barre-lunemode", "actif", new[] { "actif", "toujours" }, new[] { Tr._("Afficher si actif"), Tr._("Toujours afficher") }, Barre.Repeupler); } });
        }
        static IEnumerable<Bloc> NePasDeranger()
        {
            bool a = Calme.Actif; Action<bool, double> f = delegate(bool oui, double h) { Calme.Regler(oui, h); calmeVu = null; VivreCalme(); }; yield return Note(B(null, Tete("npd", Tr._("Aucune bannière et aucun son : tout t’attend dans le centre de notifications."), Bascule_(delegate { return a; }, delegate(bool v) { f(v, 0); })), !a ? null : R(Tr._("Durée"), null, delegate { return Liste(Calme.Jusque > DateTime.Now ? Jusqua : Tr._("Jusqu’à ce que tu l’enlèves"), delegate { return new[] { Article.De(Tr._("Jusqu’à ce que tu l’enlèves"), delegate { f(true, 0); }), Article.De(Tr._("Pendant une heure"), delegate { f(true, 1); }), Article.De(Tr._("Pendant quatre heures"), delegate { f(true, 4); }) }; }); })), Tr._("Les alarmes et les appels prioritaires passent quand même."));
        }

        // --- ecran verrouille, confidentialite, clavier, trackpad ---
        static IEnumerable<Bloc> Verrouille()
        {
            yield return B(null, Veiller(Tr._("Éteindre l’écran sur batterie en cas d’inactivité"), null, "ecran", false), Veiller(Tr._("Éteindre l’écran sur adaptateur secteur en cas d’inactivité"), null, "ecran", true));
            yield return Pied(Cites(B(null, Assorti(Tr._("Utiliser le fond d’écran du bureau")), Oui(Tr._("Afficher ton nom et ta photo"), null, "verrounom", true, Barre.Assortir), Oui(Tr._("Afficher la batterie et le Wi-Fi"), null, "verrouetat", true, Barre.Assortir), Profil.Nom == "" ? null : Oui(Tr._("Afficher ton nom sur la page du code"), Tr._("Windows te demandera le code d’un administrateur."), delegate { return Profil.SurLeCode; }, delegate(bool v) { Profil.PageDuCode(v); }).Dit()), null, Tr._("Verrouiller l’écran")), Tr._("Verrouiller l’écran"), delegate { Barre.Verrouiller(); });
        }
        static IEnumerable<Bloc> Prive()
        {
            var i = Aller("internet"); i.Aide = Tr._("Ce qui part sur Internet, et ce qui n’en part jamais."); yield return Sous(B(Tr._("Confidentialité"), Aller("micro", Capteurs.Micro).Avec("microphone"), Aller("camera", Capteurs.Camera).Avec("webcam"), i.Avec("internet envoyer")), Tr._("Choisis ce que les apps peuvent utiliser."));
            yield return B(Tr._("Sécurité"), LePare());
        }
        static IEnumerable<Bloc> LInternet()
        {
            yield return Note(B("GlowUp", R(Tr._("Météo"), Tr._("La position de la ville choisie, jamais la tienne."), delegate { return Mot(Reglages.Lire("widgets") ? Tr._("Activé") : Tr._("Désactivé"), true); }), Oui(Tr._("Paroles des chansons"), Tr._("Le titre et l’artiste du morceau, à lrclib.net, pour recevoir les paroles. Jamais pour une vidéo du navigateur."), "paroles", false, Encoche.Appliquer).Avec("lyrics musique").Dit()), Tr._("Le reste ne part nulle part : tes notifications, tes photos, tes fichiers et tes messages."));
        }
        static IEnumerable<Bloc> Clavier_()
        {
            yield return Cites(B(null, Duo("repetition touches", Tr._("Vitesse de répétition"), delegate { return Tirette(216, Tr._("Lente"), Tr._("Rapide"), Pointeur.Repetition / 31.0, delegate(double v) { Pointeur.Repetition = (int)Math.Round(v * 31); }, null, null); }, Tr._("Pause avant répétition"), delegate { return Tirette(216, Tr._("Longue"), Tr._("Courte"), 1 - Pointeur.Attente_ / 3.0, delegate(double v) { Pointeur.Attente_ = (int)Math.Round((1 - v) * 3); }, null, new[] { 0, 1 / 3.0, 2 / 3.0, 1 }); })), null, Tr._("Pause avant répétition") + "|attente touches");
            yield return Cites(B(null, Oui(Tr._("Aperçu des captures d’écran"), Tr._("La capture reste un instant dans le coin, prête à glisser."), "capture", true, delegate { Basculeur.Regler(Barre.Moi.Dispatcher); }).Avec("screenshot vignette").Dit(), Fin(Tr._("Raccourcis clavier…"), Feuille("raccourcis"))), Feuille("raccourcis"), RaccourcisListe().Select(x => x[0]).ToArray()); foreach (var x in Saisie_()) yield return x;
        }
        static string[][] RaccourcisListe() { return new[] { new[] { "Spotlight", Tr._("Alt Espace") }, new[] { "Launchpad", "Ctrl Alt L" }, new[] { "Mission Control", "Ctrl Alt ↑" }, new[] { Tr._("Coup d’œil sur un fichier"), Tr._("Espace") }, new[] { Tr._("Ouvrir GlowUp"), "Ctrl Alt G" }, new[] { Tr._("Changer d’application"), "Alt Tab" }, new[] { Tr._("Verrouiller l’écran"), "⊞ L" } }; }
        static IEnumerable<Bloc> Raccourcis() { yield return B(null, RaccourcisListe().Select(x => Info(x[0], x[1])).ToArray()); }

        static int geste; static IEnumerable<Bloc> Pave()
        {
            bool trois = Doigts.Max >= 3; string[] noms = trois ? new[] { Tr._("Pointer et cliquer"), Tr._("Défilement et zoom"), Tr._("Autres gestes") } : new[] { Tr._("Pointer et cliquer"), Tr._("Défilement et zoom") }; int n = Math.Min(geste, noms.Length - 1); yield return Nu(delegate { return Demonstration(n); }); yield return Nu(delegate { return new Onglets(noms, n, 0, delegate(int i) { geste = i; Preferences.Revoir(); }) { Margin = new Thickness(0, 2, 0, 12) }; });
            var b = B(null, n == 2 ? LesGestes() : Tactile(n)); if (n == 2 && Reglages.Lire("gestes", false) && !Doigts.Actifs) b.Note = Tr._("Les gestes seront actifs à ta prochaine ouverture de session."); if (b.Rangs.Count == 0) b.Rangs.Add(Texte(Tr._("Ce trackpad se règle avec le logiciel de sa marque."))); for (int i = 0; i < noms.Length; i++) if (i != n) { int k = i; b.Cites.AddRange((i == 2 ? LesGestes() : Tactile(i)).Select(x => new Rang { Nom = x.Nom, Aide = x.Aide, Mots = x.Mots, Muet = true, Clic = delegate { geste = k; Preferences.Revoir(); } })); } yield return b;
        }
        static Rang[] LesGestes()
        {
            Func<string, string, Rang> g = (nom, quoi) => new Rang { Nom = nom, Aide = quoi }; return new[] { Oui(Tr._("Gestes à trois et quatre doigts"), null, delegate { return Reglages.Lire("gestes", false); }, delegate { Doigts.Basculer(); Preferences.Revoir(); }).Avec("doigts trackpad"), g("Mission Control", Tr._("Balaie vers le haut avec trois doigts")), g("App Exposé", Tr._("Balaie vers le bas avec trois doigts")), g(Tr._("Balayer entre les apps en plein écran"), Tr._("Balaie vers la gauche ou la droite avec trois doigts")), g("Launchpad", Tr._("Pince avec quatre doigts")), g(Tr._("Afficher le bureau"), Tr._("Écarte quatre doigts")) };
        }
    }
}
