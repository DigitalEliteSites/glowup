// GlowUp, barre de menus : transparente, avec les menus de l'application active, comme sur le Mac. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using WF = System.Windows.Forms;

namespace GlowUp
{
    static class Clavier
    {
        // Pendant un essai : rien ne se tape ailleurs que dans la fenetre d'essai.
        public static Func<bool> Garde; public static bool Permis { get { return Garde == null || Garde(); } }
        // Envoie un raccourci a la fenetre active : « ^ » Ctrl, « + » Maj, « ! » Alt, « # » Windows.
        public static void Envoyer(string mods, byte vk)
        {
            if (!Permis) return; var m = new List<byte>(); if (mods.Contains("!")) m.Add(0x12); if (mods.Contains("#")) m.Add(0x5B); if (mods.Contains("^")) m.Add(0x11); if (mods.Contains("+")) m.Add(0x10);
            foreach (var k in m) W32.keybd_event(k, 0, 0, UIntPtr.Zero); W32.keybd_event(vk, 0, 0, UIntPtr.Zero); W32.keybd_event(vk, 0, 2, UIntPtr.Zero); m.Reverse(); foreach (var k in m) W32.keybd_event(k, 0, 2, UIntPtr.Zero);
        }
    }

    class Barre : Vitre
    {
        public const int Hauteur = 28;
        // La marque de GlowUp : un soleil sur la vague. Un trace SVG pose dans « perso\marque.txt » (grille de 24) la remplace.
        const string Trace = "M 2.6,11.2 A 9.5,9.5 0 0 1 21.4,11.2 C 18,13.6 15,12.6 12,11 C 9,9.4 6,8.8 2.6,11.2 Z M 2.7,14 C 6,11.6 9,12.2 12,13.8 C 15,15.4 18,16.2 21.3,14 A 9.5,9.5 0 0 1 2.7,14 Z";
        public static Geometry Marque() { try { var f = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "perso", "marque.txt"); if (System.IO.File.Exists(f)) return Geometry.Parse(System.IO.File.ReadAllText(f).Trim()); } catch (Exception e) { Journal.Noter("marque", e); } return Geometry.Parse(Trace); }
        public static Barre Moi; public static Action<IntPtr, string> Premier;

        readonly Grid racine = new Grid(); readonly StackPanel gauche = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(10, 0, 0, 0) };
        readonly TextBlock nomApp = new TextBlock { FontWeight = FontWeights.SemiBold, Text = Tr._("Bureau"), MaxWidth = 170, TextTrimming = TextTrimming.CharacterEllipsis }, horloge = new TextBlock(), pile = new TextBlock();
        readonly Sym reseau = new Sym("wifi", 17, Brushes.White), eclair = new Sym("eclair", 11, Brushes.White); readonly Border niveau = new Border { CornerRadius = new CornerRadius(2), HorizontalAlignment = HorizontalAlignment.Left };
        readonly Dictionary<string, string> noms = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); readonly Dictionary<Border, Func<IEnumerable<Article>>> menus = new Dictionary<Border, Func<IEnumerable<Article>>>();
        readonly W32.WinEventProc rappel; readonly uint moi = (uint)Process.GetCurrentProcess().Id; readonly int msgBarre = W32.RegisterWindowMessage("GlowUpBarre"), msgExplorateur = W32.RegisterWindowMessage("TaskbarCreated");
        IntPtr hwnd, cible, ilot, ecoute, etranger; Encoche encoche; bool immerge; static volatile bool devoile; Brush voile = new LinearGradientBrush(Dessin.C("#42000000"), Dessin.C("#08000000"), 90); DateTime haut = DateTime.MaxValue; Border bCapteur; readonly Sym capteur = new Sym("camera", 13, Brushes.White); string quiCam, quiMic; double passe = -1; string classe = "Progman"; bool close, inscrite, cachee, arme; DateTime entree; Border actif, bCentre, bHeure; int minute = -1;

        public Barre()
        {
            Moi = this; Title = "GlowUp"; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Topmost = true; AllowsTransparency = true; Background = Brushes.Transparent;
            Left = 0; Top = 0; Width = SystemParameters.PrimaryScreenWidth; Height = Hauteur;
            racine.Background = voile;
            TextOptions.SetTextFormattingMode(racine, TextFormattingMode.Display); TextElement.SetFontFamily(racine, Police.Texte); TextElement.SetFontSize(racine, 13); TextElement.SetForeground(racine, Brushes.White);
            Construire(); Content = racine; rappel = Evenement;
            SourceInitialized += delegate { Installer(); }; Nuit.Lancer(); Guet.Lancer(); Action capte = delegate { Dispatcher.BeginInvoke(new Action(delegate { if (!close) Surveiller(); })); }; Capteurs.Change += capte; Action lien = delegate { Dispatcher.BeginInvoke(new Action(delegate { if (!close) reseau.Opacity = Reseau.Present ? 1 : .35; })); }; Reseau.Change += lien; lien(); Spotlight.Commande = Executer; Centre.Etat = delegate(bool o) { Eclairer(bCentre, o); }; Agenda.Etat = delegate(bool o) { Eclairer(bHeure, o); };
            var c = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) }; c.Tick += delegate { Coins(); }; c.Start();
            var d = new DispatcherTimer { Interval = TimeSpan.FromSeconds(Applis.Commencer(Dispatcher) ? 45 : 4) }; d.Tick += delegate { d.Stop(); Applis.Rafraichir(Dispatcher); }; d.Start();
            Closed += delegate { Nuit.Rendre(); Niveaux.Arreter(); Basculeur.Arreter(); Taches.Rendre(); Immersion.Finir(); Fenetres.Arreter(); if (encoche != null) encoche.Close(); if (etranger != IntPtr.Zero && W32.IsWindow(etranger)) Effacer(etranger, false); W32.UnregisterHotKey(hwnd, 5); W32.UnregisterHotKey(hwnd, 6); if (LeDock.Moi != null) LeDock.Moi.Close(); Widgets.Fermer(); Desinscrire(); W32.UnregisterHotKey(hwnd, 1); W32.UnregisterHotKey(hwnd, 2); };
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) }; t.Tick += delegate { Actualiser(); }; t.Start(); Actualiser();
            Closing += delegate { close = true; Capteurs.Change -= capte; Reseau.Change -= lien; CoupOeil.Retirer(); t.Stop(); c.Stop(); d.Stop(); W32.UnhookWinEvent(ecoute); };
        }

        // --- construction ---
        void Construire()
        {
            Haut(new Viewbox { Width = 17, Height = 17, Margin = new Thickness(0, 0, 0, 1), Child = new Canvas { Width = 24, Height = 24, Children = { new System.Windows.Shapes.Path { Data = Marque(), Fill = Brushes.White } } } }, MenuMarque);
            Haut(nomApp, MenuAppli); Haut(new TextBlock { Text = Tr._("Fichier") }, MenuFichier); Haut(new TextBlock { Text = Tr._("Édition") }, MenuEdition); Haut(new TextBlock { Text = Tr._("Présentation") }, MenuPresentation);
            Haut(new TextBlock { Text = Tr._("Aller") }, MenuAller); Haut(new TextBlock { Text = Tr._("Fenêtre") }, MenuFenetre); Haut(new TextBlock { Text = Tr._("Aide") }, MenuAide); racine.Children.Add(gauche);

            var droite = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 8, 0) };
            var bat = new StackPanel { Orientation = Orientation.Horizontal }; pile.Margin = new Thickness(0, 0, 6, 0); pile.FontSize = 12; pile.VerticalAlignment = VerticalAlignment.Center; bat.Children.Add(pile); bat.Children.Add(Batterie());
            bCapteur = Bouton(new Border { Width = 26, Height = 17, CornerRadius = new CornerRadius(8.5), Child = capteur }, null, MenuCapteur); bCapteur.Visibility = Visibility.Collapsed; droite.Children.Add(bCapteur);
            bMusique = Bouton(new Sym("note", 16, Brushes.White), null, MenuMusique); droite.Children.Add(bMusique); bRecopie = Bouton(new Sym("projeter", 16, Brushes.White), null, MenuRecopie); droite.Children.Add(bRecopie); bLune = Bouton(new Sym("lune", 15, Brushes.White), null, MenuLune); droite.Children.Add(bLune); bBt = Bouton(new Sym("bluetooth", 16, Brushes.White), null, MenuBluetooth); droite.Children.Add(bBt); bSon = Bouton(hautParleur, null, MenuSon); bSon.MouseWheel += delegate(object o, MouseWheelEventArgs e) { Materiel.Volume = Math.Max(0, Math.Min(1, Materiel.Volume + (e.Delta > 0 ? .05 : -.05))); if (e.Delta > 0) Materiel.Muet = false; Sonner(); }; droite.Children.Add(bSon);
            bPile = Bouton(bat, null, MenuBatterie); droite.Children.Add(bPile); bReseau = Bouton(reseau, null, Antenne.Menu); droite.Children.Add(bReseau); bLoupe = Bouton(new Sym("loupe", 16, Brushes.White), Spotlight.Basculer, null); droite.Children.Add(bLoupe); if (IA.Prete) { var b = Bouton(new Etincelle(16), IA.Appeler, null); b.ToolTip = IA.Nom; droite.Children.Add(b); }
            bCentre = Bouton(new Sym("centre", 17, Brushes.White), Centre.Basculer, null); droite.Children.Add(bCentre); droite.Children.Add(bHeure = Bouton(horloge, Agenda.Basculer, null)); racine.Children.Add(droite); Peupler();
            // Coins superieurs arrondis, comme l'ecran d'un MacBook.
            const int r = 11; racine.Children.Add(new System.Windows.Shapes.Path { Data = Geometry.Parse("M 0,0 H " + r + " A " + r + "," + r + " 0 0 0 0," + r + " Z"), Fill = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top });
            racine.Children.Add(new System.Windows.Shapes.Path { Data = Geometry.Parse("M " + r + ",0 H 0 A " + r + "," + r + " 0 0 1 " + r + "," + r + " Z"), Fill = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top });
        }

        // --- les icones de droite, choisies dans Reglages ---
        Border bPile, bReseau, bLoupe, bBt, bSon, bMusique, bLune, bRecopie; readonly Sym hautParleur = new Sym("hp", 17, Brushes.White); DispatcherTimer tic;
        public static void Repeupler() { if (Moi == null || Moi.close) return; Moi.Peupler(); Moi.passe = -1; Moi.Contraster(); Moi.Contourner(); }
        void Peupler()
        {
            Action<UIElement, string, bool> v = (b, c, d) => b.Visibility = Reglages.Lire(c, d) ? Visibility.Visible : Visibility.Collapsed; v(bPile, "barre-pile", true); v(pile, "barre-pourcent", true); v(bReseau, "barre-wifi", true); v(bLoupe, "barre-loupe", true); v(bBt, "barre-bt", false); v(bSon, "barre-son", false); v(bMusique, "barre-musique", false); v(bRecopie, "barre-recopie", false); Luner(); for (int i = 2; i < gauche.Children.Count; i++) v(gauche.Children[i], "barre-menus", true); Sonner(); Rythmer();
        }
        // La lune de la concentration : seulement quand elle sert, ou toujours, au choix.
        void Luner() { bool a = Notifs.Calme; bLune.Visibility = Reglages.Lire("barre-lune") && (a || Reglages.Texte("barre-lunemode", "actif") == "toujours") ? Visibility.Visible : Visibility.Collapsed; bLune.Child.Opacity = a ? 1 : .5; }
        IEnumerable<Article> MenuLune()
        {
            bool a = Calme.Actif; yield return Article.Entete(Tr._("Concentration")); yield return Article.Choix(Tr._("Ne pas déranger"), a, delegate { Calme.Regler(!a); Luner(); }); if (!a) { yield return L(Tr._("Pendant une heure"), delegate { Calme.Regler(true, 1); Luner(); }); yield return L(Tr._("Pendant quatre heures"), delegate { Calme.Regler(true, 4); Luner(); }); }
            yield return Article.Sep; yield return L(Tr._("Réglages Concentration…"), delegate { Preferences.Ouvrir("focus"); });
        }
        IEnumerable<Article> MenuRecopie() { if (Affichage.Branches() < 2) { yield return Article.Entete(Tr._("Recopie de l’écran")); yield return Article.Info(Tr._("Aucun autre écran branché")); } else foreach (var a in Recopie.Menu()) yield return a; yield return Article.Sep; yield return L(Tr._("Réglages Moniteurs…"), delegate { Preferences.Ouvrir("ecran"); }); }
        // Les derniers documents ouverts ou arrives, dans le menu de la marque. Le nombre se choisit dans Reglages.
        static int Combien { get { int n; return int.TryParse(Reglages.Texte("barre-recents", "10"), out n) ? n : 10; } }
        IEnumerable<Article> MenuRecents() { var l = Recents.Liste; if (l == null) { yield return Article.Info(Tr._("Un instant…")); yield break; } yield return Article.Entete(Tr._("Documents")); if (l.Count == 0) yield return Article.Info(Tr._("Aucun document")); foreach (var x in l.Take(Combien)) { string f = x.Chemin; yield return L(x.Nom.Length > 44 ? x.Nom.Substring(0, 30) + "…" + x.Nom.Substring(x.Nom.Length - 12) : x.Nom, delegate { Ouvrir(f); }); } }
        void Sonner() { if (bSon.Visibility != Visibility.Visible) return; double v = Materiel.Volume; hautParleur.Nom = Materiel.Muet || v <= .001 ? "muet" : v < .34 ? "son0" : "hp"; }
        public static void Heure() { if (Moi != null) { Moi.Rythmer(); Moi.passe = -1; } }
        void Rythmer()
        {
            bool s = Reglages.Lire("barre-secondes", false); if (s && tic == null) { tic = new DispatcherTimer(DispatcherPriority.Background); tic.Tick += delegate { tic.Interval = TimeSpan.FromMilliseconds(1015 - DateTime.Now.Millisecond); horloge.Text = Dater(DateTime.Now); }; } if (tic != null) { if (s) { tic.Interval = TimeSpan.FromMilliseconds(1015 - DateTime.Now.Millisecond); tic.Start(); } else tic.Stop(); } horloge.Text = Dater(DateTime.Now);
        }
        static string Dater(DateTime m) { return Tr.Horloge(m, Reglages.Lire("barre-jour"), Reglages.Lire("barre-date"), Reglages.Lire("barre-secondes", false)); }
        IEnumerable<Article> MenuSon()
        {
            yield return Article.Entete(Tr._("Volume : ") + Tr.Pour((int)Math.Round(Math.Max(0, Materiel.Volume) * 100))); yield return Article.Choix(Tr._("Couper le son"), Materiel.Muet, delegate { Materiel.Muet = !Materiel.Muet; Sonner(); }); yield return Article.Sep; yield return Article.Entete(Tr._("Sortie")); foreach (var p in Sorties.Liste(false)) { var x = p; yield return Article.Choix(x.Nom, x.Ici, delegate { Sorties.Choisir(x.Id); }); }
            yield return Article.Sep; yield return Article.Info(Tr._("Molette sur l’icône : plus fort, moins fort")); yield return L(Tr._("Réglages Son…"), delegate { Preferences.Ouvrir("son"); });
        }
        IEnumerable<Article> MenuBluetooth()
        {
            Bt.Suivre(); yield return Article.Entete("Bluetooth"); var l = Bt.Liste.Where(a => a.Son || a.Connecte).Take(8).ToList(); if (l.Count == 0) yield return Article.Info(Tr._("Aucun appareil")); foreach (var a in l) { var x = a; string t = x.Nom + (x.Connecte && x.Pile >= 0 ? "\t" + Tr.Pour(x.Pile) : ""); yield return x.Son ? Article.Choix(t, x.Connecte, async delegate { try { await Bt.Basculer(x); } catch (Exception e) { Journal.Noter("bluetooth", e); } }) : Article.Choix(t, true, null); }
            yield return Article.Sep; yield return L(Tr._("Réglages Bluetooth…"), delegate { Preferences.Ouvrir("bluetooth"); });
        }
        IEnumerable<Article> MenuMusique()
        {
            yield return L(Tr._("Lecture / pause"), delegate { Musique.Agir("jouer"); }); yield return L(Tr._("Morceau suivant"), delegate { Musique.Agir("avance"); }); yield return L(Tr._("Morceau précédent"), delegate { Musique.Agir("recul"); }); if (encoche != null) { yield return Article.Sep; yield return L(Tr._("Ouvrir le lecteur…"), delegate { if (encoche != null) encoche.Ouvrir(null); }); }
        }

        UIElement Batterie()
        {
            var g = new Grid { Width = 27, Height = 13, VerticalAlignment = VerticalAlignment.Center }; var corps = new Border { Width = 24, HorizontalAlignment = HorizontalAlignment.Left, BorderBrush = Dessin.B("#80FFFFFF"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(1) };
            corps.Child = niveau; g.Children.Add(corps); g.Children.Add(new Border { Width = 1.8, Height = 4.4, CornerRadius = new CornerRadius(0, 1.4, 1.4, 0), Background = Dessin.B("#80FFFFFF"), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center });
            eclair.HorizontalAlignment = HorizontalAlignment.Left; eclair.Margin = new Thickness(6.5, 0, 0, 0); g.Children.Add(eclair); return g;
        }

        void Eclairer(Border b, bool oui) { b.Background = oui ? Dessin.B("#3DFFFFFF") : Brushes.Transparent; b.Tag = oui; }
        Border Pastille(FrameworkElement e, double cote) { e.VerticalAlignment = VerticalAlignment.Center; return new Border { Child = e, Background = Brushes.Transparent, CornerRadius = new CornerRadius(11), Padding = new Thickness(cote, 0, cote, 0), Margin = new Thickness(0, 3, 0, 3) }; }

        void Haut(FrameworkElement e, Func<IEnumerable<Article>> m)
        {
            var b = Pastille(e, 9.5); menus[b] = m; gauche.Children.Add(b); b.MouseLeftButtonDown += delegate { if (actif == b) FermerMenu(); else Derouler(b); };
            b.MouseEnter += delegate { if (actif != null && actif != b && MenuVerre.Ouvert != null) Derouler(b); }; Survoler(b);
        }
        Border Bouton(FrameworkElement e, Action a, Func<IEnumerable<Article>> m)
        {
            var b = Pastille(e, 8); if (m != null) { menus[b] = m; b.MouseLeftButtonDown += delegate { if (actif == b) FermerMenu(); else Derouler(b); }; } else b.MouseLeftButtonUp += delegate { a(); };
            Survoler(b); Ui.Grossir(b, e, e is TextBlock ? 1.04 : 1.12); return b;
        }
        void Survoler(Border b) { b.MouseEnter += delegate { if (!true.Equals(b.Tag)) b.Background = Dessin.B("#2BFFFFFF"); }; b.MouseLeave += delegate { if (!true.Equals(b.Tag)) b.Background = Brushes.Transparent; }; }
        DateTime clos; Border dernier;
        void Derouler(Border b)
        {
            if (dernier == b && (DateTime.Now - clos).TotalMilliseconds < 250) return; // le meme clic vient de fermer ce menu
            var x = b.TranslatePoint(new Point(0, 0), this).X; var l = menus[b](); if (actif != null) Eclairer(actif, false); actif = b; Eclairer(b, true);
            MenuVerre.Ouvrir(x, Hauteur + 3, l, false, delegate { if (actif == b) { Eclairer(b, false); actif = null; dernier = b; clos = DateTime.Now; } });
        }
        void FermerMenu() { if (MenuVerre.Ouvert != null) MenuVerre.Ouvert.Quitter(null); }

        // --- contenu des menus ---
        static Article L(string t, Action a) { return Article.De(t, a); }
        Article Touche(string t, string mods, byte vk) { return L(t, delegate { VersCible(delegate { Clavier.Envoyer(mods, vk); }); }); }
        void VersCible(Action a) { if (EstBureau(cible)) return; W32.SetForegroundWindow(cible); var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(70) }; t.Tick += delegate { t.Stop(); a(); }; t.Start(); }
        bool Bureau { get { return EstBureau(cible); } }

        IEnumerable<Article> MenuMarque()
        {
            yield return L(Tr._("À propos de ce PC"), APropos.Montrer); yield return Article.Sep;
            yield return L(Tr._("Réglages Système…"), delegate { Preferences.Ouvrir(null); }); yield return L(Tr._("Store…"), delegate { Ouvrir("ms-windows-store:"); }); yield return Article.Sep; if (Combien > 0) { Recents.Lire(Dispatcher); yield return Article.Sous(Tr._("Éléments récents"), MenuRecents); yield return Article.Sep; }
            yield return L(Tr._("Forcer à quitter…\tCtrl ⇧ Échap"), Activite.Basculer); yield return Article.Sep;
            yield return L(Tr._("Suspendre l’activité"), delegate { WF.Application.SetSuspendState(WF.PowerState.Suspend, false, false); }); yield return L(Tr._("Redémarrer…"), delegate { Confirmer(Tr._("Redémarrer l’ordinateur maintenant ?"), "/r /t 0"); }); yield return L(Tr._("Éteindre…"), delegate { Confirmer(Tr._("Éteindre l’ordinateur maintenant ?"), "/s /t 0"); }); yield return Article.Sep;
            yield return L(Tr._("Verrouiller l’écran\t⊞ L"), delegate { Barre.Verrouiller(); }); yield return Article.Sep;
            yield return L(Tr._("Quitter GlowUp"), delegate { Adieu.Lancer(); Close(); });
        }
        IEnumerable<Article> MenuCapteur()
        {
            if (quiCam != null) { yield return Article.Entete(Tr._("Caméra")); yield return Article.Info(quiCam); } if (quiMic != null) { yield return Article.Entete(Tr._("Micro")); yield return Article.Info(quiMic); }
            yield return Article.Sep; yield return L(Tr._("Réglages de confidentialité…"), delegate { Preferences.Ouvrir("prive"); });
        }
        public static Action Applique; void Appliquer() { if (Applique != null) Applique(); }

        IEnumerable<Article> MenuAppli()
        {
            string n = nomApp.Text; if (Bureau) { yield return L(Tr._("Fonds d’écran…"), Galerie.Basculer); yield return L(Tr._("Affichage…"), delegate { Preferences.Ouvrir("ecran"); }); yield break; }
            yield return L(Tr._("Masquer ") + n, delegate { Genie.Reduire(cible); }); yield return Touche(Tr._("Masquer les autres\t⊞ Début"), "#", 0x24); yield return Article.Sep;
            yield return L(Tr._("Quitter ") + n + "\tAlt F4", delegate { W32.PostMessage(cible, 0x10, IntPtr.Zero, IntPtr.Zero); });
        }
        IEnumerable<Article> MenuFichier()
        {
            if (Bureau) { yield return L(Tr._("Nouvelle fenêtre\t⊞ E"), delegate { Ouvrir("explorer.exe"); }); yield break; }
            yield return Touche(Tr._("Nouvelle fenêtre\tCtrl N"), "^", 0x4E); yield return Touche(Tr._("Nouvel onglet\tCtrl T"), "^", 0x54); yield return Touche(Tr._("Ouvrir…\tCtrl O"), "^", 0x4F); yield return Article.Sep;
            yield return Touche(Tr._("Fermer l’onglet\tCtrl W"), "^", 0x57); yield return Touche(Tr._("Enregistrer\tCtrl S"), "^", 0x53); yield return Touche(Tr._("Enregistrer sous…\tCtrl ⇧ S"), "^+", 0x53); yield return Article.Sep; yield return Touche(Tr._("Imprimer…\tCtrl P"), "^", 0x50);
        }
        IEnumerable<Article> MenuEdition()
        {
            yield return Touche(Tr._("Annuler\tCtrl Z"), "^", 0x5A); yield return Touche(Tr._("Rétablir\tCtrl Y"), "^", 0x59); yield return Article.Sep; yield return Touche(Tr._("Couper\tCtrl X"), "^", 0x58); yield return Touche(Tr._("Copier\tCtrl C"), "^", 0x43); yield return Touche(Tr._("Coller\tCtrl V"), "^", 0x56); yield return Touche(Tr._("Tout sélectionner\tCtrl A"), "^", 0x41); yield return Article.Sep;
            yield return Touche(Tr._("Rechercher…\tCtrl F"), "^", 0x46); yield return L(Tr._("Emoji et symboles"), delegate { VersCible(Emojis.Basculer); });
        }
        IEnumerable<Article> MenuPresentation()
        {
            yield return Touche(Tr._("Taille réelle\tCtrl 0"), "^", 0x30); yield return Touche(Tr._("Zoom avant\tCtrl +"), "^", 0x6B); yield return Touche(Tr._("Zoom arrière\tCtrl −"), "^", 0x6D); yield return Article.Sep; if (!Bureau) { var h = cible; yield return L(Immersion.Contient(h) ? Tr._("Quitter le plein écran") : Tr._("Plein écran"), delegate { Immersion.Basculer(h); }); yield return Article.Sep; }
            yield return L(Tr._("Launchpad\tCtrl Alt L"), Launchpad.Basculer); yield return L(Tr._("Afficher le bureau\t⊞ D"), delegate { W32.ToucheWin(0x44); });
        }
        IEnumerable<Article> MenuAller()
        {
            yield return L(Tr._("Départ"), delegate { Dossier(Environment.SpecialFolder.UserProfile, ""); }); yield return L(Tr._("Bureau"), delegate { Dossier(Environment.SpecialFolder.Desktop, ""); }); yield return L(Tr._("Documents"), delegate { Dossier(Environment.SpecialFolder.MyDocuments, ""); }); yield return L(Tr._("Téléchargements"), delegate { Ouvrir(Pont.DossierWindows); }); yield return L(Tr._("Images"), delegate { Dossier(Environment.SpecialFolder.MyPictures, ""); }); yield return Article.Sep;
            yield return L(Tr._("Ordinateur"), delegate { Ouvrir("explorer.exe", "shell:MyComputerFolder"); }); yield return L(Tr._("Réseau"), delegate { Ouvrir("explorer.exe", "shell:NetworkPlacesFolder"); }); yield return L(Tr._("Applications"), Launchpad.Basculer); yield return L(Tr._("Corbeille"), delegate { Ouvrir("explorer.exe", "shell:RecycleBinFolder"); });
        }
        IEnumerable<Article> MenuFenetre()
        {
            if (!Bureau)
            {
                yield return L(Tr._("Réduire"), delegate { Genie.Reduire(cible); }); yield return L(Tr._("Zoom"), delegate { W32.ShowWindow(cible, W32.IsZoomed(cible) ? 9 : 3); }); yield return Article.Sep;
                var c = cible; yield return Article.Sous(Tr._("Déplacer et redimensionner"), delegate { return new[] { Tuile(Tr._("Gauche"), c, "gauche"), Tuile(Tr._("Droite"), c, "droite"), Tuile(Tr._("Haut"), c, "haut"), Tuile(Tr._("Bas"), c, "bas"), Article.Sep, Tuile(Tr._("Remplir"), c, "remplir"), Tuile(Tr._("Centrer"), c, "centrer"), Article.Sep, Tuile(Tr._("Deux fenêtres"), c, "duo"), Tuile(Tr._("Quatre fenêtres"), c, "quatre") }; });
                yield return L(Immersion.Contient(c) ? Tr._("Quitter le plein écran") : Tr._("Plein écran"), delegate { Immersion.Basculer(c); }); yield return Article.Sep;
            }
            yield return L(Tr._("Toutes les fenêtres\tCtrl Alt ↑"), Expose.Basculer); var f = LeDock.Fenetres(); if (f.Count > 0) yield return Article.Sep;
            foreach (var x in f.Take(12)) { var h = x; yield return Article.Choix(W32.Titre(h), h == cible, delegate { LeDock.Montrer(h); }); }
        }
        static Article Tuile(string t, IntPtr h, string ou) { return Article.De(t, delegate { Tuiles.Placer(h, ou); }); }
        IEnumerable<Article> MenuAide()
        {
            yield return L(Tr._("Rechercher partout\tAlt Espace"), Spotlight.Basculer); yield return L(Tr._("Launchpad\tCtrl Alt L"), Launchpad.Basculer); yield return L(Tr._("Centre de contrôle"), Centre.Basculer); yield return Article.Sep; yield return Article.Entete(Tr._("À savoir"));
            yield return Article.Info(Encoche.Choisie ? Tr._("Clic sur l’îlot : musique, recherche, minuteur…") : Tr._("Souris sur l’encoche : musique, minuteur, étagère")); yield return Article.Info(Tr._("Souris sur la pastille verte : disposer les fenêtres")); yield return Article.Info(Tr._("Espace sur un fichier : Coup d’œil")); yield return Article.Info(Tr._("Coin bas gauche : Launchpad")); yield return Article.Info(Tr._("Coin bas droit : toutes les fenêtres")); yield return Article.Info(Tr._("Bas de l’écran : le Dock")); yield return Article.Info(Tr._("Clic droit sur une icône du Dock : options")); yield return Article.Info(Tr._("Maj + clic droit sur le bureau : menu de Windows")); yield return Article.Info(Tr._("Touche Windows : barre des tâches d’origine"));
        }
        IEnumerable<Article> MenuBatterie()
        {
            var p = WF.SystemInformation.PowerStatus; bool s = p.PowerLineStatus == WF.PowerLineStatus.Online; yield return Article.Entete(Tr._("Batterie : ") + Tr.Pour((int)Math.Round(p.BatteryLifePercent * 100))); yield return Article.Info(Tr._("Source : ") + (s ? Tr._("adaptateur secteur") : Tr._("batterie")));
            if (!s && p.BatteryLifeRemaining > 0) yield return Article.Info(Tr._("Reste environ ") + p.BatteryLifeRemaining / 3600 + " h " + (p.BatteryLifeRemaining / 60 % 60).ToString("00")); yield return Article.Sep; yield return L(Tr._("Réglages Batterie…"), delegate { Preferences.Ouvrir("batterie"); });
        }

        // Allumer ou eteindre une partie de GlowUp.
        public void Regler(string cle, bool oui)
        {
            if (cle == "dockfixe") { LeDock.Fixer(oui); return; } if (!new[] { "widgets", "anime", "coins", "pastilles", "avis", "encoche" }.Contains(cle)) return; Reglages.Ecrire(cle, oui); if (cle == "widgets" || cle == "anime") Appliquer(); else if (cle == "pastilles") Fenetres.Regler(); else if (cle == "avis") Notifs.Lancer(); else if (cle == "encoche") PoserEncoche();
        }

        // --- actions ---
        public static bool Ouvrir(string f) { return Ouvrir(f, ""); }
        public static bool Ouvrir(string f, string a) { try { Process.Start(new ProcessStartInfo(f, a) { UseShellExecute = true }); return true; } catch (Exception e) { Alerte.Dire(Tr._("Impossible d’ouvrir : ") + f, e.Message); return false; } }
        static void Dossier(Environment.SpecialFolder d, string sous) { Ouvrir(System.IO.Path.Combine(Environment.GetFolderPath(d), sous)); }
        public static void Confirmer(string q, string args) { bool r = args.StartsWith("/r"); Alerte.Demander(q, Tr._("Pense à enregistrer ton travail."), r ? "relancer" : "marche", r ? Tr._("Redémarrer") : Tr._("Éteindre"), !r, delegate { Process.Start(new ProcessStartInfo("shutdown.exe", args) { UseShellExecute = false, CreateNoWindow = true }); }); }
        public void Executer(string c)
        {
            if (c == "launchpad") Launchpad.Basculer(); else if (c == "liquid") ReglageVerre.Montrer(); else if (c == "ranger") Widgets.Ranger(); else if (c == "widgets") GalerieWidgets.Basculer(); else if (c == "recherche") Spotlight.Basculer(); else if (c == "centre") Centre.Basculer(); else if (c == "pile") { if (LeDock.Moi != null) LeDock.Moi.OuvrirPile(); } else if (c == "menu") Derouler((Border)gauche.Children[0]); else if (c == "fenetres") Expose.Basculer(); else if (c == "galerie") Galerie.Basculer(); else if (c == "surprise") Fonds.Surprendre(); else if (c == "encoche") { if (encoche != null) encoche.Ouvrir(null); } else if (c == "iphone") { if (encoche != null) encoche.Ouvrir("iphone"); } else if (c == "doigts") Doigts.Jouer(); else if (c == "toucher") Doigts.Taper(); else if (c == "ilot") Encoche.Alterner(); else if (c == "capture") Photographe.Lancer(); else if (c == "bureau") MenuBureau.Ouvrir(560, 300); else if (c == "apropos") APropos.Montrer(); else if (c == "genie") Genie.Essayer(cible, false); else if (c == "ia") IA.Appeler(); else if (c == "reglages") Preferences.Ouvrir(null); else if (c == "panne") throw new InvalidOperationException("panne volontaire (test)");
        }

        // Les quatre coins : une action chacun, choisie dans Reglages. Il faut y rester un court instant, sans bouton appuye.
        public static string Coin(string c) { return Reglages.Texte("coin-" + c, c == "bg" ? "launchpad" : c == "bd" ? "fenetres" : "rien"); }
        void Coins()
        {
            W32.POINT p; if (!W32.GetCursorPos(out p)) return; Reverifier(); if (immerge || Discrete) Devoiler(p); if ((cachee && !immerge && !Discrete) || !Reglages.Lire("coins")) return; var e = WF.Screen.PrimaryScreen.Bounds; bool g = p.X <= 1, d = p.X >= e.Width - 2 && p.X < e.Width, h = p.Y <= 1 && !immerge, b = p.Y >= e.Height - 2;
            if (!(g || d) || !(h || b)) { arme = true; entree = DateTime.MaxValue; return; } if (!arme || (W32.GetAsyncKeyState(1) & 0x8000) != 0) return; if (entree == DateTime.MaxValue) { entree = DateTime.Now; return; } if ((DateTime.Now - entree).TotalMilliseconds < 280) return;
            arme = false; string a = Coin((h ? "h" : "b") + (g ? "g" : "d")); if (a == "launchpad") Launchpad.Basculer(); else if (a == "fenetres") Expose.Basculer(); else if (a == "bureau") W32.ToucheWin(0x44); else if (a == "centre") Centre.Basculer(); else if (a == "recherche") Spotlight.Basculer(); else if (a == "veille") W32.PostMessage(hwnd, 0x112, new IntPtr(0xF170), new IntPtr(2)); else if (a == "verrou") Barre.Verrouiller();
        }

        // Ecran verrouille assorti au fond du moment ; l'image d'origine est notee a l'installation et rendue par la restauration.
        static string verrouPose; static bool verrouille, parant;
        public static void Assortir() { Parer(verrouille); }
        // « Verrouiller » : l'image du moment d'abord, une demi-seconde au plus.
        public static async void Verrouiller() { try { await Task.WhenAny(Parer(true), Task.Delay(500)); } catch (Exception e) { Journal.Noter("verrou", e.Message); } W32.LockWorkStation(); }
        static void Veilles() // Windows verrouille, s'endort ou se reveille : la charge affichee redevient juste
        {
            Action<bool> dire = delegate(bool v) { var p = Application.Current; if (p != null) p.Dispatcher.BeginInvoke(new Action(delegate { verrouille = v; Parer(true); })); };
            Microsoft.Win32.SystemEvents.SessionSwitch += delegate(object o, Microsoft.Win32.SessionSwitchEventArgs e) { if (e.Reason == Microsoft.Win32.SessionSwitchReason.SessionLock) dire(true); else if (e.Reason == Microsoft.Win32.SessionSwitchReason.SessionUnlock) dire(false); };
            Microsoft.Win32.SystemEvents.PowerModeChanged += delegate(object o, Microsoft.Win32.PowerModeChangedEventArgs e) { if (e.Mode != Microsoft.Win32.PowerModes.StatusChange) dire(verrouille); };
        }
        static async Task Parer(bool juste)
        {
            if (parant) return; string cle = Dessin.CheminFond + "|" + Profil.Signature + "|" + (Profil.Signature == "" ? "" : Profil.Photo) + "|" + Profil.Etat(juste); if (!Reglages.Lire("verrou") || verrouPose == cle || !File.Exists(Dessin.CheminFond) || !File.Exists(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "sauvegarde-origine", "verrou-origine.txt"))) return;
            verrouPose = cle; parant = true; try { Profil.Astuces(false); string f = await Profil.Image(Dessin.CheminFond, Profil.Etat(false)); if (f == null) verrouPose = null; else await Verrou.Poser(f); } catch (Exception e) { Journal.Noter("verrou", e); } finally { parant = false; }
        }

        // --- etat affiche ---
        void Actualiser()
        {
            var m = DateTime.Now; if (m.Minute != minute) { minute = m.Minute; horloge.Text = Dater(m); Aube.Suivre(); if (hwnd != IntPtr.Zero) { if (Fonds.Poser(false)) Appliquer(); Assortir(); FondAnime.Appliquer(Reglages.Lire("anime") && Fonds.Vagues); Niveaux.Relever(); } }
            var p = WF.SystemInformation.PowerStatus; double n = Math.Max(0, Math.Min(1, p.BatteryLifePercent)); bool secteur = p.PowerLineStatus == WF.PowerLineStatus.Online; pile.Text = Tr.Pour((int)Math.Round(n * 100)); niveau.Width = Math.Max(2, 20 * n);
            niveau.Background = !secteur && n <= .2 ? Dessin.B("#FF453A") : Dessin.B(secteur ? "#34C759" : "#FFFFFF"); eclair.Visibility = secteur ? Visibility.Visible : Visibility.Collapsed; Sonner(); Luner();
            if (hwnd != IntPtr.Zero) { if (encoche != null || !W32.IsWindow(ilot)) ChercherIlot(); Contourner(); }
        }

        public static bool EstBureau(IntPtr h) { if (h == IntPtr.Zero) return true; var c = W32.Classe(h); return c == "Progman" || c == "WorkerW"; }
        void Evenement(IntPtr k, uint e, IntPtr h, int o, int c, uint t, uint ms) { if (close) return; try { PremierPlan(h); } catch (Exception x) { Journal.Noter("premier plan", x); } }
        void PremierPlan(IntPtr h)
        {
            if (h == IntPtr.Zero) return; uint pid; W32.GetWindowThreadProcessId(h, out pid); if (pid == moi && h != Preferences.Poignee) return; string cl = W32.Classe(h); IntPtr q = porteur = Porteur(h, cl); bool im = Immerge0(q), pe = !im && PleinEcran(q, W32.Classe(q)); if (!im && (!discret || pe)) devoile = false; immerge = im; entiere = pe; Immersion.Suivre(q); Masquer(im || discret && !pe ? !devoile : pe); if (Premier != null) Premier(h, cl);
            if (cl == "Shell_TrayWnd") RendreBureau(h); if (cl == "Shell_TrayWnd" || cl == "Windows.UI.Core.CoreWindow" || cl == "XamlExplorerHostIslandWindow" || cl == "TaskListThumbnailWnd" || h == ilot) return; cible = h; classe = cl; nomApp.Text = Nom(h, pid, cl); Contourner();
        }
        // La fenetre qui compte pour le plein ecran : la premiere grande, de haut en bas. Une boite de dialogue, une petite fenetre, le menu
        // Demarrer ou une notification posee devant une application en plein ecran ne fait donc pas revenir la barre sur ses boutons.
        IntPtr Porteur(IntPtr h, string cl)
        {
            if (Immerge0(h) || PleinEcran(h, cl)) return h; var z = WF.Screen.PrimaryScreen.WorkingArea; bool bureau = cl == "Progman" || cl == "WorkerW";
            // Une application rendue par le Dock couvre parfois l'ecran alors que Windows tient encore le bureau pour actif : c'est ce qui est devant qui compte.
            foreach (var w in LeDock.Fenetres()) { if (W32.IsIconic(w)) continue; if (bureau && !Devant(w, h)) return h; if (Immersion.Contient(w) || W32.IsZoomed(w) || PleinEcran(w, W32.Classe(w))) return w; var c = W32.Cadre(w); if ((double)(c.R - c.L) * (c.B - c.T) > .75 * z.Width * z.Height) return w; } return h;
        }
        static bool Immerge0(IntPtr h) { return Immersion.Contient(h) && !W32.IsIconic(h); }
        static bool Devant(IntPtr w, IntPtr h) { for (int i = 0; i < 2000 && w != IntPtr.Zero; i++) { w = W32.GetWindow(w, 2); if (w == h) return true; } return false; }
        IntPtr porteur; bool seul; int tour;
        // Une application peut passer en plein ecran toute seule (F11, une video), ou se fermer pendant qu'un menu de GlowUp est ouvert : aucun signal, donc on regarde.
        void Reverifier()
        {
            IntPtr f = W32.GetForegroundWindow(); if (immerge && !Immerge0(porteur)) { immerge = devoile = false; Masquer(discret); PremierPlan(f); return; } if (f == IntPtr.Zero || immerge) return;
            string cl = W32.Classe(f); bool p = PleinEcran(f, cl); if (p == seul && ++tour % 3 != 0) return; uint pid; W32.GetWindowThreadProcessId(f, out pid); if (pid == moi) return;
            if (p == seul) { var q = Porteur(f, cl); if ((Immerge0(q) || PleinEcran(q, W32.Classe(q))) == (cachee && !Discrete)) return; } seul = p; PremierPlan(f);
        }
        // La derniere fenetre vient de se fermer : Windows donne alors le clavier a sa barre des taches, qui sort et reste. On le rend au bureau.
        // Rien n'est fait si la fenetre d'avant existe encore (Demarrer, Win+T, Win+B) ou si la souris est sur la barre des taches.
        void RendreBureau(IntPtr taches)
        {
            int n = 0; var t = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(4) };
            EventHandler essai = delegate
            {
                W32.RECT r; W32.POINT p; if (close || ++n > 60 || EstBureau(cible) || W32.GetForegroundWindow() != taches || !W32.GetWindowRect(taches, out r) || !W32.GetCursorPos(out p) || p.Y >= r.T) { t.Stop(); return; }
                if (W32.IsWindow(cible) && W32.IsWindowVisible(cible) && !W32.IsIconic(cible)) return; t.Stop();
                W32.keybd_event(0xE8, 0, 0, UIntPtr.Zero); W32.keybd_event(0xE8, 0, 2, UIntPtr.Zero); W32.SetForegroundWindow(W32.FindWindow("Progman", null));
            };
            t.Tick += essai; t.Start(); essai(null, null);
        }
        string Nom(IntPtr h, uint pid, string cl)
        {
            if (EstBureau(h)) return Tr._("Bureau"); if (h == Preferences.Poignee) return Tr._("Réglages"); if (cl == "CabinetWClass") return Tr._("Explorateur"); string titre = W32.Titre(h), f = W32.CheminProcessus(pid), n; if (f == null || cl == "ApplicationFrameWindow") return titre.Length > 0 ? titre : Tr._("Application"); if (noms.TryGetValue(f, out n)) return n;
            try { n = FileVersionInfo.GetVersionInfo(f).FileDescription; } catch { n = null; } if (string.IsNullOrWhiteSpace(n)) n = System.IO.Path.GetFileNameWithoutExtension(f); return noms[f] = n.Trim();
        }
        public static bool PleinEcran(IntPtr h, string cl)
        {
            if (cl == "Progman" || cl == "WorkerW" || cl == "Shell_TrayWnd" || cl == "Windows.UI.Core.CoreWindow" || cl == "XamlExplorerHostIslandWindow") return false; W32.RECT r; if (!W32.GetWindowRect(h, out r)) return false; var e = WF.Screen.PrimaryScreen.Bounds;
            return r.L <= 0 && r.T <= 0 && r.R >= e.Width && r.B >= e.Height && (W32.GetWindowLong(h, -16) & 0x00C00000) != 0x00C00000;
        }
        public static bool Cachee { get { return Moi != null && Moi.cachee && !Moi.Discrete; } }
        // « Masquer/afficher automatiquement : Toujours ». La barre ne reserve plus sa place : les fenetres montent jusqu'en haut, et elle descend par-dessus quand la souris touche le bord.
        bool discret = Reglages.Texte("barre-cache", "plein") == "toujours", entiere; bool Discrete { get { return discret && !immerge && !entiere; } }
        public static void Cacher() { if (Moi == null || Moi.close) return; bool d = Reglages.Texte("barre-cache", "plein") == "toujours"; if (d == Moi.discret) return; Moi.discret = d; devoile = false; if (d) Moi.Desinscrire(); else Moi.Inscrire(); Moi.Masquer(d); Moi.PremierPlan(W32.GetForegroundWindow()); Dessus(); }
        public static bool Immerge { get { return Moi != null && Moi.immerge; } }
        public static bool Devoilee { get { return devoile; } } // descendue par-dessus une fenetre en plein ecran
        // Le texte est blanc : sous un fond clair, le voile s'assombrit juste ce qu'il faut pour qu'il se lise.
        public void Contraster()
        {
            var z = Verre.Papier(0, 0, (int)SystemParameters.PrimaryScreenWidth, Hauteur, 3); var t = new List<double>(); const int pas = 24;
            for (int x = 0; x + pas <= z.L; x += pas) { if (Math.Abs(x + pas / 2 - z.L / 2) < 100) continue; double s = 0; for (int j = 0; j < z.H; j++) for (int i = x; i < x + pas; i++) { int k = (j * z.L + i) * 4; s += z.Px[k] * .11 + z.Px[k + 1] * .59 + z.Px[k + 2] * .3; } t.Add(s / (pas * z.H * 255)); }
            t.Sort(); double c = t.Count == 0 ? 0 : t[(int)(t.Count * .85)], a = Math.Max(.13, Math.Min(.5, 1 - .46 / Math.Max(.01, c))); Func<double, Color> n = v => Color.FromArgb((byte)(v * 255), 0, 0, 0);
            var b = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) }; b.GradientStops.Add(new GradientStop(n(a + .12), 0)); b.GradientStops.Add(new GradientStop(n(a), .68)); b.GradientStops.Add(new GradientStop(n(a * .22), 1)); b.Freeze(); bool la = racine.Background == voile; voile = Reglages.Lire("barre-fond") ? (Brush)b : Dessin.B("#01000000"); if (la) racine.Background = voile;
        }
        void Masquer(bool oui) { racine.Background = immerge || Immersion.Derriere || discret && !EstBureau(cible) ? Dessin.B("#F71E1E26") : voile; if (oui == cachee) return; cachee = oui; W32.ShowWindow(hwnd, oui ? 0 : 8); if (encoche != null) encoche.Reprendre(); Encocher(); Dessus(); }
        // Sur un MacBook l'encoche est dans l'ecran : elle reste donc a sa place quand tout le reste s'efface, sauf si on a choisi le contraire.
        bool Montree { get { return encoche != null && (!cachee || Discrete || Reglages.Lire("encocheplein")); } }
        public static bool EncocheVisible { get { return Moi != null && Moi.Montree; } }
        public static void Encocher() { if (Moi == null || Moi.encoche == null) return; W32.ShowWindow(Moi.encoche.Poignee, Moi.Montree ? 8 : 0); Moi.Contourner(); }
        public static void Couronner() { if (Moi != null && Moi.Montree) W32.SetWindowPos(Moi.encoche.Poignee, new IntPtr(-1), 0, 0, 0, 0, 0x13); Accueil.Dessus(); }
        // Remet la barre et l'encoche au premier rang.
        public static void Dessus() { if (Moi == null) return; if (!Moi.cachee) W32.SetWindowPos(Moi.hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x13); Couronner(); }
        public static void Revoir() { if (Moi != null && !Moi.close) { devoile = false; Moi.PremierPlan(W32.GetForegroundWindow()); } }
        // Plein ecran : la barre descend quand la souris reste en haut, et repart avec elle.
        void Devoiler(W32.POINT p)
        {
            // En haut a droite se trouvent les trois pastilles : viser le rouge ne fait pas descendre la barre dessus.
            bool feux = Reglages.Lire("pastilles") && p.X >= SystemParameters.PrimaryScreenWidth - 150; if (!devoile) { if (p.Y > 1 || feux || (encoche != null && encoche.IsMouseOver)) { haut = DateTime.MaxValue; return; } if (haut == DateTime.MaxValue) haut = DateTime.Now; if ((DateTime.Now - haut).TotalMilliseconds < 200) return; devoile = true; Masquer(false); Fenetres.Reveiller(); return; }
            if (p.Y > Hauteur + (feux ? 56 : 12) && MenuVerre.Ouvert == null && !true.Equals(bCentre.Tag) && !true.Equals(bHeure.Tag) && !(encoche != null && encoche.IsMouseOver)) { devoile = false; haut = DateTime.MaxValue; Masquer(true); Fenetres.Reveiller(); }
        }

        // --- encoche ---
        void PoserEncoche()
        {
            bool veut = Reglages.Lire("encoche"); if (veut == (encoche != null)) return; if (veut) { encoche = new Encoche(); encoche.Show(); Accueil.Dessus(); ilot = encoche.Poignee; } else { encoche.Close(); encoche = null; ilot = IntPtr.Zero; if (etranger != IntPtr.Zero && W32.IsWindow(etranger)) Effacer(etranger, false); etranger = IntPtr.Zero; } ChercherIlot(); Dessus(); Contourner();
        }
        // Un menu qui tomberait sous l'encoche passe de l'autre cote, comme sur le Mac.
        void Contourner()
        {
            double place = encoche == null ? 0 : encoche.Place, l = SystemParameters.PrimaryScreenWidth, g = (l - place) / 2 - 8, cote = encoche == null ? 0 : encoche.Cote, d = (l + place) / 2 + cote + 8, x = 10; bool saut = place == 0; double cle = (place + cote * 7) * 10000; foreach (Border b in gauche.Children) { if (b.Visibility != Visibility.Visible) continue; b.Measure(new Size(double.PositiveInfinity, Hauteur)); cle += b.DesiredSize.Width - b.Margin.Left; } if (Math.Abs(cle - passe) < .5) return; passe = cle;
            foreach (Border b in gauche.Children) { if (b.Visibility != Visibility.Visible) continue; double w = b.DesiredSize.Width - b.Margin.Left, m = 0; if (!saut && x + w > g) { saut = true; m = Math.Max(0, d - x); } b.Margin = new Thickness(m, 3, 0, 3); x += m + w; }
        }
        // Pastille verte ou orange dans la barre tant qu'une application se sert de la camera ou du micro.
        void Surveiller()
        {
            quiCam = Capteurs.Camera; quiMic = Capteurs.Micro; bool vu = quiCam != null || quiMic != null; bCapteur.Visibility = vu ? Visibility.Visible : Visibility.Collapsed; if (!vu) return; capteur.Nom = quiCam != null ? "camera" : "micro"; ((Border)bCapteur.Child).Background = Dessin.B(quiCam != null ? "#30D158" : "#FF9F0A"); bCapteur.ToolTip = (quiCam != null ? Tr._("Caméra : ") + quiCam : "") + (quiCam != null && quiMic != null ? "\n" : "") + (quiMic != null ? Tr._("Micro : ") + quiMic : "");
        }

        // --- integration a Windows ---
        void Installer()
        {
            hwnd = new WindowInteropHelper(this).Handle; W32.SetWindowLong(hwnd, -20, W32.GetWindowLong(hwnd, -20) | 0x80 | 0x08000000); HwndSource.FromHwnd(hwnd).AddHook(Messages); if (Reglages.Lire("encoche")) PoserEncoche(); else ChercherIlot(); Inscrire(); W32.RegisterHotKey(hwnd, 5, 0x4003, 0x26); Veilles(); Fenetres.Demarrer(Dispatcher); Surveiller(); Niveaux.Regler(); Basculeur.Regler(Dispatcher); Pont.Lancer(); Doigts.Regler(Dispatcher); Demarrage.Regler();
            W32.RegisterHotKey(hwnd, 1, 0x4001, 0x20); W32.RegisterHotKey(hwnd, 2, 0x4003, 0x4C); ecoute = W32.SetWinEventHook(3, 3, IntPtr.Zero, rappel, 0, 0, 0); if (discret) Masquer(true); PremierPlan(W32.GetForegroundWindow()); Dispatcher.BeginInvoke(new Action(delegate { if (cachee && !close) W32.ShowWindow(hwnd, 0); }), DispatcherPriority.Loaded); CoupOeil.Installer(hwnd);
        }
        W32.APPBARDATA Donnees() { var d = new W32.APPBARDATA { hWnd = hwnd, uCallbackMessage = msgBarre, uEdge = 1 }; d.cbSize = Marshal.SizeOf(d); return d; }
        void Inscrire() { if (discret) return; var d = Donnees(); W32.SHAppBarMessage(0, ref d); inscrite = true; Placer(); }
        void Desinscrire() { if (!inscrite) return; inscrite = false; var d = Donnees(); W32.SHAppBarMessage(1, ref d); }
        void Placer()
        {
            var src = HwndSource.FromHwnd(hwnd); if (close || !inscrite || src == null || src.CompositionTarget == null) return; double z = src.CompositionTarget.TransformToDevice.M11; int h = (int)Math.Round(Hauteur * z);
            var d = Donnees(); d.rc.R = WF.Screen.PrimaryScreen.Bounds.Width; d.rc.B = h; W32.SHAppBarMessage(2, ref d); d.rc.B = d.rc.T + h; W32.SHAppBarMessage(3, ref d); W32.SetWindowPos(hwnd, IntPtr.Zero, d.rc.L, d.rc.T, d.rc.R - d.rc.L, h, 0x14);
        }
        // L'ecran a change de taille pour de bon (une tele branchee, une autre definition) : GlowUp se rouvre a la bonne taille. Un jeu qui la change le temps d'une partie, ou une question posee par GlowUp, le fait attendre.
        readonly System.Drawing.Size nee = WF.Screen.PrimaryScreen.Bounds.Size; DispatcherTimer mesure;
        void Suivre_()
        {
            if (mesure == null) { mesure = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) }; mesure.Tick += delegate { if (close || WF.Screen.PrimaryScreen.Bounds.Size == nee) { mesure.Stop(); return; } var h = W32.GetForegroundWindow(); uint p; W32.GetWindowThreadProcessId(h, out p); if (h == IntPtr.Zero || p == (uint)System.Diagnostics.Process.GetCurrentProcess().Id || PleinEcran(h, W32.Classe(h))) return; mesure.Stop(); Relance.Faire(); }; } mesure.Stop(); mesure.Start();
        }
        // Une autre « ile » (Windhawk) est posee au meme endroit : cachee tant que notre encoche est la, rendue quand GlowUp se ferme. Sans encoche, elle reste au-dessus de la barre.
        // une autre « île » se remontre toute seule au moindre changement : on lui donne une forme vide, elle ne dessine plus rien et ne reçoit plus la souris
        static void Effacer(IntPtr h, bool oui)
        {
            W32.RECT r; if (oui) { if (W32.GetWindowRgnBox(h, out r) != 1) W32.SetWindowRgn(h, W32.CreateRectRgn(0, 0, 0, 0), true); if (W32.IsWindowVisible(h)) W32.ShowWindowAsync(h, 0); }
            else { W32.SetWindowRgn(h, IntPtr.Zero, true); W32.ShowWindowAsync(h, 8); }
        }

        void ChercherIlot()
        {
            int milieu = WF.Screen.PrimaryScreen.Bounds.Width / 2; IntPtr trouve = IntPtr.Zero;
            W32.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (h == hwnd || (encoche != null && h == encoche.Poignee) || (encoche == null && !W32.IsWindowVisible(h)) || (W32.GetWindowLong(h, -20) & 8) == 0 || W32.Classe(h).IndexOf("Island", StringComparison.OrdinalIgnoreCase) < 0) return true;
                W32.RECT r; W32.GetWindowRect(h, out r); if (r.T > 20 || r.R - r.L < 40 || Math.Abs((r.L + r.R) / 2 - milieu) > 60) return true; trouve = h; return false;
            }, IntPtr.Zero);
            if (encoche != null) { ilot = encoche.Poignee; if (trouve != IntPtr.Zero) { etranger = trouve; Effacer(trouve, true); } } else ilot = trouve; if (ilot != IntPtr.Zero) W32.SetWindowPos(hwnd, ilot, 0, 0, 0, 0, 0x13);
        }
        IntPtr Messages(IntPtr h, int m, IntPtr w, IntPtr l, ref bool fait)
        {
            if (close) return IntPtr.Zero;
            if (m == 0x46 && ilot != IntPtr.Zero && W32.IsWindow(ilot)) { var p = (W32.WINDOWPOS)Marshal.PtrToStructure(l, typeof(W32.WINDOWPOS)); if ((p.flags & 4) == 0) { p.hwndInsertAfter = ilot; Marshal.StructureToPtr(p, l, false); } }
            else if (m == 0x21) { fait = true; return new IntPtr(3); } // un clic sur la barre n'enleve pas le premier plan a l'application
            else if (m == 0x312) { int n = w.ToInt32(); Dispatcher.BeginInvoke(new Action(delegate { if (n == 3) CoupOeil.Basculer(); else if (n == 4) CoupOeil.Fermer(); else Executer(n == 1 ? "recherche" : n == 5 ? "fenetres" : "launchpad"); })); fait = true; }
            else if (m == msgBarre && w.ToInt32() == 1) Placer();
            else if (m == msgExplorateur) { Taches.Couvrir(); ChercherIlot(); Inscrire(); Appliquer(); }
            else if (m == 0x7E) Dispatcher.BeginInvoke(new Action(delegate { Placer(); Appliquer(); Suivre_(); }));
            return IntPtr.Zero;
        }

        public BitmapSource Apercu(int w)
        { Contraster();
            Content = null; nomApp.Text = Tr._("Explorateur"); var g = new Grid(); var f = Dessin.ImageFond(w); if (f != null) g.Children.Add(new Image { Source = f, Stretch = Stretch.None, VerticalAlignment = VerticalAlignment.Top }); racine.Height = Hauteur; racine.VerticalAlignment = VerticalAlignment.Top; g.Children.Add(racine); return Dessin.Rendu(g, w, 90);
        }
    }
}
