// GlowUp, rubriques de la recherche : Applications, Fichiers, Actions et Presse-papiers listent tout sur place, on n'a plus qu'a cliquer.
// Taper trie dans la rubrique ouverte. Sert aux deux formes de la recherche (Dynamic Island et milieu de l'ecran). Rien ne sort du PC. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Presse = Windows.ApplicationModel.DataTransfer;

namespace GlowUp
{
    // ---------- Fichiers recents : ce que Windows a note comme ouvert, et ce qui vient d'arriver dans les dossiers habituels ----------
    class Recent { public string Chemin, Nom, Cle, Dossier; public DateTime Date; }

    static class Recents
    {
        [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IRaccourci { [PreserveSig] int GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder f, int n, IntPtr d, uint g); }
        [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class Raccourci { }

        public static volatile List<Recent> Liste; public static Action Changement; static DateTime lu = DateTime.MinValue; static int enCours;
        static readonly HashSet<string> ecartes = new HashSet<string> { ".lnk", ".url", ".tmp", ".ini", ".part", ".crdownload", ".download", ".dat", ".log" };

        public static void Lire(Dispatcher d)
        {
            if ((DateTime.Now - lu).TotalSeconds < 20 || Interlocked.Exchange(ref enCours, 1) == 1) return;
            var t = new Thread(delegate() { try { Liste = Chercher(); lu = DateTime.Now; } catch (Exception e) { Journal.Noter("recents", e); if (Liste == null) Liste = new List<Recent>(); } finally { enCours = 0; } d.BeginInvoke(new Action(delegate { if (Changement != null) Changement(); })); }) { IsBackground = true };
            t.SetApartmentState(ApartmentState.STA); t.Start();
        }

        public static List<Recent> Chercher()
        {
            var pret = new HashSet<char>(); foreach (var x in DriveInfo.GetDrives()) try { if ((x.DriveType == DriveType.Fixed || x.DriveType == DriveType.Removable) && x.IsReady) pret.Add(char.ToUpperInvariant(x.Name[0])); } catch (IOException e) { Debug.WriteLine(e); }
            var ou = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase); Action<string, DateTime> garder = (f, t) => { DateTime a; if (!ou.TryGetValue(f, out a) || a < t) ou[f] = t; };
            string seul = Environment.GetEnvironmentVariable("GLOWUP_RECENTS"); // pour les demonstrations : n'affiche que ce dossier
            if (string.IsNullOrEmpty(seul)) foreach (var i in Fichiers(Environment.GetFolderPath(Environment.SpecialFolder.Recent), "*.lnk", 160)) { string c = Cible(i.FullName); if (c != null) garder(c, i.LastWriteTime); }
            string images = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            foreach (var d in string.IsNullOrEmpty(seul) ? new[] { Pont.DossierWindows, Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), images, Path.Combine(images, "Screenshots") } : new[] { seul }) foreach (var i in Fichiers(d, "*", 30)) garder(i.FullName, i.LastWriteTime > i.CreationTime ? i.LastWriteTime : i.CreationTime);
            var r = new List<Recent>(); foreach (var x in ou.OrderByDescending(x => x.Value))
            {
                string f = x.Key; if (f.Length < 4 || f[1] != ':' || !pret.Contains(char.ToUpperInvariant(f[0])) || ecartes.Contains(Path.GetExtension(f).ToLowerInvariant()) || !File.Exists(f)) continue;
                if ((File.GetAttributes(f) & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue; string n = Path.GetFileName(f); r.Add(new Recent { Chemin = f, Nom = n, Cle = Applis.Norm(n), Dossier = Path.GetFileName(Path.GetDirectoryName(f)), Date = x.Value }); if (r.Count == 60) break;
            }
            return r;
        }
        static IEnumerable<FileInfo> Fichiers(string d, string m, int n)
        {
            try { return Directory.Exists(d) ? new DirectoryInfo(d).GetFiles(m).OrderByDescending(x => x.LastWriteTime).Take(n).ToList() : new List<FileInfo>(); } catch (UnauthorizedAccessException) { return new List<FileInfo>(); } catch (IOException) { return new List<FileInfo>(); }
        }
        public static string Mesurer() { var t = Stopwatch.StartNew(); string r = ""; foreach (var i in Fichiers(Environment.GetFolderPath(Environment.SpecialFolder.Recent), "*.lnk", 160)) { long a = t.ElapsedMilliseconds; string c = Cible(i.FullName); long b = t.ElapsedMilliseconds - a; if (b > 40) r += b + " ms " + (c == null ? "rien" : c.Substring(0, 2)) + "\r\n"; } r += "raccourcis " + t.ElapsedMilliseconds + " ms\r\n"; t.Restart(); int n = Chercher().Count; return r + n + " fichiers en tout, " + t.ElapsedMilliseconds + " ms"; }
        static string Cible(string lien)
        {
            var o = new Raccourci(); try { ((System.Runtime.InteropServices.ComTypes.IPersistFile)o).Load(lien, 0); var s = new StringBuilder(520); return ((IRaccourci)o).GetPath(s, s.Capacity, IntPtr.Zero, 0) == 0 && s.Length > 3 ? s.ToString() : null; } catch (COMException) { return null; } catch (IOException) { return null; } finally { Marshal.ReleaseComObject(o); }
        }
    }

    // Petit interrupteur : vert quand c'est allume, comme dans les reglages d'un Mac.
    class Levier : Border
    {
        readonly Border bouton = new Border { Width = 17, Height = 17, CornerRadius = new CornerRadius(8.5), Background = Brushes.White, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(2, 0, 0, 0) }; readonly TranslateTransform glisse = new TranslateTransform(); readonly ScaleTransform z = new ScaleTransform(1, 1); bool? etat; bool pose; public Func<bool?> Lire;
        public Levier(Func<bool?> f) { Lire = f; Width = 36; Height = 21; CornerRadius = new CornerRadius(10.5); HorizontalAlignment = HorizontalAlignment.Right; VerticalAlignment = VerticalAlignment.Center; Child = bouton; var g = new TransformGroup(); g.Children.Add(z); g.Children.Add(glisse); bouton.RenderTransform = g; bouton.RenderTransformOrigin = new Point(.5, .5); Relire(); }
        // Le bouton devient une goutte de verre le temps de changer de cote.
        static DoubleAnimationUsingKeyFrames Bosse(double milieu) { var a = new DoubleAnimationUsingKeyFrames(); var e = new CubicEase { EasingMode = EasingMode.EaseOut }; a.KeyFrames.Add(new EasingDoubleKeyFrame(milieu, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(120)), e)); a.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(380)), e)); return a; }
        public void Relire()
        {
            bool? v = null; try { v = Lire(); } catch (Exception e) { Debug.WriteLine(e); } if (pose && v == etat) return; bool anime = pose; etat = v; pose = true; bool a = v == true; Opacity = v == null ? .4 : 1; Background = Dessin.B(a ? "#34C759" : "#3DFFFFFF");
            if (anime) { glisse.BeginAnimation(TranslateTransform.XProperty, Ui.Anim(glisse.X, a ? 15 : 0, 220)); z.BeginAnimation(ScaleTransform.ScaleXProperty, Bosse(1.55)); z.BeginAnimation(ScaleTransform.ScaleYProperty, Bosse(1.32)); bouton.BeginAnimation(OpacityProperty, Bosse(.6)); } else glisse.X = a ? 15 : 0;
        }
    }

    partial class Spotlight
    {
        class Copie { public Presse.ClipboardHistoryItem Element; public string Texte, Genre, Signe; public ImageSource Vue; public DateTime Date; }

        const int Apps = 0, Fich = 1, Acts = 2, Copies = 3; const double Voir = 370; // hauteur visible d'une rubrique
        static readonly string[] NomsRub = { "Applications", "Fichiers", "Actions", "Presse-papiers" }, SignesRub = { "grille", "dossier", "actions", "presse" };
        int rub = -1, cols = 1; bool neuf; IntPtr avant; readonly StackPanel jetons = new StackPanel { Orientation = Orientation.Horizontal, Height = 26, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top };
        readonly ScrollViewer rouleau = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalAlignment = VerticalAlignment.Top, Focusable = false };
        readonly List<Border> cases = new List<Border>(); readonly List<double> hauts = new List<double>(); readonly List<Levier> leviers = new List<Levier>(); readonly Dictionary<Appli, Image> images = new Dictionary<Appli, Image>(); readonly List<KeyValuePair<string, Border>> attendues = new List<KeyValuePair<string, Border>>();
        static readonly Dictionary<string, ImageSource> vignettes = new Dictionary<string, ImageSource>(); static Dictionary<string, bool?> ondes = new Dictionary<string, bool?>(); List<Copie> copies; bool sansCopies;

        void Rubriquer()
        {
            for (int n = 0; n < 4; n++) { int k = n; Jeton(SignesRub[n], Tr._(NomsRub[n]), k); } PeindreJetons(); rouleau.Content = liste; rouleau.PreviewMouseWheel += delegate(object o, MouseWheelEventArgs e) { e.Handled = true; Couler((coule ? cible : rouleau.VerticalOffset) - Math.Sign(e.Delta) * Math.Max(60, Math.Min(240, Math.Abs(e.Delta) * .85))); };
            Action maj = delegate { foreach (var x in images) if (x.Key.Icone != null) x.Value.Source = Petite(x.Key); Reduire(); }, rec = delegate { if (rub == Fich && !ferme) Chercher(); }; Applis.Changement += maj; Recents.Changement += rec; Closed += delegate { Applis.Changement -= maj; Recents.Changement -= rec; CompositionTarget.Rendering -= Glisser; };
            avant = W32.GetForegroundWindow(); uint pid; W32.GetWindowThreadProcessId(avant, out pid); if (pid == (uint)Process.GetCurrentProcess().Id) avant = LeDock.Fenetres().FirstOrDefault(); Reduire(); if (Application.Current != null && !Application.Current.Dispatcher.HasShutdownStarted) Recents.Lire(Dispatcher);
        }

        // Les icones de la grille sont mises a leur taille exacte a l'avance, hors de l'interface : le defilement n'a plus rien a calculer.
        class Reduite { public ImageSource De, Vue; }
        static readonly Dictionary<Appli, Reduite> reduites = new Dictionary<Appli, Reduite>(); static int reduit;
        static ImageSource Petite(Appli a) { Reduite r; lock (reduites) return reduites.TryGetValue(a, out r) && r.De == a.Icone ? r.Vue : a.Icone; }
        void Reduire()
        {
            if (Interlocked.Exchange(ref reduit, 1) == 1) return;
            Task.Run(delegate
            {
                try
                {
                    foreach (var a in Applis.Liste) { var i = a.Icone as BitmapSource; Reduite r; if (i == null) continue; lock (reduites) if (reduites.TryGetValue(a, out r) && r.De == i) continue; r = new Reduite { De = i, Vue = Tailler(i, 46) }; lock (reduites) reduites[a] = r; }
                    var l = new HashSet<Appli>(Applis.Liste); lock (reduites) foreach (var a in reduites.Keys.Where(x => !l.Contains(x)).ToList()) reduites.Remove(a);
                }
                catch (Exception e) { Journal.Noter("reduire", e); } finally { reduit = 0; }
            });
        }
        static ImageSource Tailler(ImageSource s, int t)
        {
            var b = s as BitmapSource; if (b == null) return s; int g = Math.Max(b.PixelWidth, b.PixelHeight); if (g <= t) return s; var p = new FormatConvertedBitmap(b, PixelFormats.Pbgra32, null, 0);
            double l = Math.Max(1, Math.Round(b.PixelWidth * (double)t / g)), h = Math.Max(1, Math.Round(b.PixelHeight * (double)t / g)); int w = (int)l, ht = (int)h; var r = new TransformedBitmap(p, new ScaleTransform(l / b.PixelWidth, h / b.PixelHeight)); w = r.PixelWidth; ht = r.PixelHeight;
            var px = new byte[w * ht * 4]; r.CopyPixels(px, w * 4, 0); var f = BitmapSource.Create(w, ht, 96, 96, PixelFormats.Pbgra32, null, px, w * 4); f.Freeze(); return f;
        }

        // --- choisir une rubrique ---
        void Jeton(string signe, string t, int k)
        {
            var s = new Sym(signe, 14, Brushes.White); var m = new TextBlock { Text = t, FontSize = 12, FontWeight = FontWeights.Medium, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(5, 0, 0, 1) }; var p = new StackPanel { Orientation = Orientation.Horizontal }; p.Children.Add(s); p.Children.Add(m);
            var b = new Border { Height = 26, CornerRadius = new CornerRadius(13), Padding = new Thickness(9, 0, 11, 0), Margin = new Thickness(3.5, 0, 3.5, 0), Child = p, ToolTip = "Ctrl + " + (k + 1) }; b.MouseEnter += delegate { if (rub != k) b.Background = Dessin.B("#40FFFFFF"); }; b.MouseLeave += delegate { PeindreJetons(); }; b.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Choisir(k); }; jetons.Children.Add(b);
        }
        void PeindreJetons()
        {
            for (int n = 0; n < jetons.Children.Count; n++) { var b = (Border)jetons.Children[n]; var p = (StackPanel)b.Child; bool c = n == rub; var e = c ? Dessin.B("#1C1C1E") : Brushes.White; b.Background = Dessin.B(c ? "#F2FFFFFF" : "#26FFFFFF"); ((Sym)p.Children[0]).Couleur = e; ((TextBlock)p.Children[1]).Foreground = e; }
        }
        // Droit au presse-papiers, comme Windows V.
        public static void Presse_() { if (ouvert == null) Basculer(); Action a = delegate { if (ouvert != null && ouvert.rub != Copies) ouvert.Choisir(Copies); }; if (ouvert != null) a(); else Preferences.Apres(340, a); }
        void Choisir(int k)
        {
            rub = rub == k ? -1 : k; sel = 0; neuf = true; PeindreJetons(); Indiquer(); fichiers = new List<Resultat>(); if (rub == Fich) Recents.Lire(Dispatcher); if (rub == Acts) LireOndes(); if (rub == Copies) LireCopies(); Chercher(); champ.Focus();
        }
        void Indiquer()
        {
            indice.Text = rub == Apps ? Tr._("Rechercher une application") : rub == Fich ? Tr._("Rechercher un fichier") : rub == Acts ? Tr._("Que veux-tu faire ?") : rub == Copies ? Tr._("Rechercher dans tes copies") : Reglages.Texte("recherche", Tr._("Rechercher")); if (loupe != null) loupe.Nom = rub < 0 ? "loupe" : SignesRub[rub];
        }
        Sym loupe;

        // Ce que la rubrique contient, trie par ce qui est tape.
        List<Resultat> Contenu(string q)
        {
            if (rub == Apps) return (q.Length == 0 ? Applis.Liste.Where(a => !a.Double) : Applis.Liste.Where(a => !a.Double).Select(a => new { a, n = Applis.Note(a, q) }).Where(x => x.n > 0).OrderByDescending(x => x.n).Select(x => x.a)).Select(DeAppli).ToList();
            if (rub == Fich) { var l = Recents.Liste ?? new List<Recent>(); return (q.Length == 0 ? l : l.Where(x => Contient(x.Cle, q))).Select(x => { var r = DeFichier(x.Chemin, x.Dossier); r.Partie = q.Length > 0 ? null : Jour(x.Date); return r; }).ToList(); }
            if (rub == Acts) { if (q.Length == 0) return Actions().ToList(); return Comprendre(q).Concat(Proposer(q)).Concat(Actions().Select(x => { x.Note = Noter(x, q); return x; }).Where(x => x.Note > 0).OrderByDescending(x => x.Note)).Select(x => { x.Partie = null; return x; }).ToList(); }
            if (sansCopies) return new List<Resultat> { new Resultat { Titre = Tr._("Activer l’historique du presse-papiers"), Detail = Tr._("Windows gardera tes 25 dernières copies, sur ce PC"), Signe = "presse", Couleur = "#0A84FF", Genre = "Presse-papiers", Reste = true, Agir = Activer } };
            return (copies ?? new List<Copie>()).Where(c => q.Length == 0 || Contient(Applis.Norm(c.Texte), q)).Select(DeCopie).ToList();
        }
        static bool Contient(string cle, string q) { return q.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).All(m => cle.Contains(m)); }
        static string Jour(DateTime d) { int n = (DateTime.Today - d.Date).Days; return n <= 0 ? Tr._("Aujourd’hui") : n == 1 ? Tr._("Hier") : n <= 7 ? Tr._("7 derniers jours") : Tr._("Plus ancien"); }
        static Resultat DeAppli(Appli a) { return new Resultat { Titre = a.Nom, Detail = Tr._("Application"), Icone = a.Icone, Glyphe = "\uECAA", Genre = "Applications", Appli = a, Agir = delegate { Applis.Lancer(a); } }; }
        static Resultat DeFichier(string f, string dossier) { return new Resultat { Titre = Path.GetFileName(f), Detail = dossier, Chemin = f, Glyphe = "\uE7C3", Genre = "Fichiers", Agir = delegate { Ouvrir(f); } }; }
        static void Reveler(string f) { Process.Start("explorer.exe", "/select,\"" + f + "\""); }

        // --- actions ---
        static Resultat Faire(string partie, string titre, string signe, string couleur, string mots, Action a) { return new Resultat { Partie = partie, Titre = titre, Detail = Tr._("Action"), Signe = signe, Couleur = couleur, Mots = mots, Agir = a, Verbe = Tr._("Lancer") }; }
        static Resultat Regler(string titre, string signe, string couleur, string mots, Func<bool?> etat, Action a) { var r = Faire(Tr._("Réglages rapides"), titre, signe, couleur, mots, a); r.Etat = etat; r.Reste = true; r.Verbe = Tr._("Activer ou désactiver"); return r; }
        static Resultat Dossier(string t, string signe, string chemin) { return new Resultat { Partie = Tr._("Dossiers et réglages"), Titre = t, Detail = Tr._("Dossier"), Signe = signe, Couleur = "#3E8FE8", Agir = delegate { Process.Start("explorer.exe", chemin); } }; }
        static bool? Onde(string k) { bool? v; return ondes.TryGetValue(k, out v) ? v : null; }

        static IEnumerable<Resultat> Actions()
        {
            string b = "#0A84FF", o = "#F08A24", r = "#E5484D", g = "#6E6E78", m = "#7B61E8", p = "#E93D82", s;
            yield return Regler("Wi-Fi", "wifi", b, "wifi internet reseau network", delegate { return Onde("WiFi"); }, delegate { Emettre("WiFi"); });
            yield return Regler("Bluetooth", "bluetooth", b, "blutooth ecouteurs casque headphones", delegate { return Onde("Bluetooth"); }, delegate { Emettre("Bluetooth"); });
            yield return Regler(Tr._("Mode sombre"), "apparence", g, "dark theme noir nuit clair apparence", delegate { return Materiel.Sombre; }, delegate { Materiel.Sombre = !Materiel.Sombre; });
            yield return Regler(Tr._("Couper le son"), "muet", p, "mute muet silence volume sound", delegate { return Materiel.Muet; }, delegate { Materiel.Muet = !Materiel.Muet; });
            s = Tr._("Musique"); foreach (var x in new[] { new[] { Tr._("Lecture ou pause"), "lecture", "joue", "play musique music stop" }, new[] { Tr._("Morceau suivant"), "avance", "avance", "next musique music chanson" }, new[] { Tr._("Morceau précédent"), "recul", "recul", "previous musique music chanson" } }) { string quoi = x[2]; var a = Faire(s, x[0], x[1], p, x[3], delegate { Commander(quoi); }); a.Reste = true; yield return a; }
            s = Tr._("Minuteur"); foreach (int n in new[] { 5, 10, 25 }) { int k = n; yield return Faire(s, Tr._("Minuteur de ") + n + Tr._(" min"), "minuteur", o, "timer compte rebours chrono", delegate { Encoche.Minuter(k); }); }
            s = Tr._("Écran"); yield return Faire(s, Tr._("Capture d’écran"), "capture", m, "screenshot photo copie", Photographe.Lancer); yield return Faire(s, Tr._("Toutes les fenêtres"), "fenetres", m, "mission control expose windows", Expose.Basculer); yield return Faire(s, Tr._("Afficher le bureau"), "bureau", m, "desktop", delegate { W32.ToucheWin(0x44); });
            yield return Faire(s, "Launchpad", "grille", m, "applications apps", Launchpad.Basculer); yield return Faire(s, Tr._("Centre de contrôle"), "centre", m, "control center luminosite volume", Centre.Basculer); yield return Faire(s, Tr._("Changer le fond d’écran"), "photo", m, "wallpaper image", Galerie.Basculer); yield return Faire(s, Tr._("Un fond d’écran surprise"), "photo", m, "random wallpaper hasard surprends", Fonds.Surprendre); yield return Faire(s, Tr._("Modifier les widgets"), "horloge", m, "widget", GalerieWidgets.Basculer); yield return Faire(s, Encoche.Choisie ? Tr._("Passer à l’encoche") : Tr._("Passer à la Dynamic Island"), "portable", m, "notch dynamic island ilot", Encoche.Alterner);
            s = Tr._("Ordinateur"); yield return Faire(s, Tr._("Verrouiller l’écran"), "cadenas", g, "lock", delegate { Barre.Verrouiller(); }); yield return Faire(s, Tr._("Suspendre l’activité"), "lune", g, "veille sleep dormir", delegate { System.Windows.Forms.Application.SetSuspendState(System.Windows.Forms.PowerState.Suspend, false, false); });
            yield return Faire(s, Tr._("Redémarrer…"), "relancer", r, "restart reboot", delegate { Barre.Confirmer(Tr._("Redémarrer l’ordinateur maintenant ?"), "/r /t 0"); }); yield return Faire(s, Tr._("Éteindre…"), "marche", r, "shutdown arreter fermer", delegate { Barre.Confirmer(Tr._("Éteindre l’ordinateur maintenant ?"), "/s /t 0"); }); yield return Faire(s, Tr._("Vider la corbeille…"), "poubelle", r, "empty trash poubelle supprimer", Poubelle.Vider);
            yield return Dossier(Tr._("Téléchargements"), "dossier", "\"" + Pont.DossierWindows + "\""); yield return Dossier(Tr._("Documents"), "dossier", "\"" + Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) + "\""); yield return Dossier(Tr._("Images"), "photo", "\"" + Environment.GetFolderPath(Environment.SpecialFolder.MyPictures) + "\""); yield return Dossier(Tr._("Corbeille"), "poubelle", "shell:RecycleBinFolder");
            s = Tr._("Dossiers et réglages"); yield return Faire(s, Tr._("Réglages"), "reglages", g, "parametres settings windows", delegate { Preferences.Ouvrir(null); }); yield return Faire(s, Tr._("À propos de ce PC"), "puce", g, "about systeme memoire disque", APropos.Montrer); yield return Faire(s, "Liquid Glass", "apparence", g, "verre transparence teinte glass flou", ReglageVerre.Montrer);
        }
        static double Noter(Resultat x, string q) { double n = Applis.Note(new Appli { Cle = Applis.Norm(x.Titre) }, q); return n > 0 ? n : x.Mots != null && x.Mots.Split(' ').Any(m => m.StartsWith(q)) ? 50 : 0; }
        static async void Commander(string quoi) { try { await Musique.Agir(quoi); } catch (Exception e) { Journal.Noter("musique", e); } }

        // « minuteur 12 », « volume 40 », « luminosite 60 » : le nombre tape devient l'action.
        static IEnumerable<Resultat> Comprendre(string q)
        {
            var m = Regex.Match(q, @"^(minuteur|minuterie|timer|volume|son|sound|luminosite|brightness)\s+(?:de\s+|a\s+|to\s+)?(\d{1,3})\s*(?:%|min\w*)?$"); if (!m.Success) yield break; int n = int.Parse(m.Groups[2].Value); string k = m.Groups[1].Value; Resultat r;
            if (k.StartsWith("minut") || k == "timer") { n = Math.Max(1, n); r = Faire(null, Tr._("Minuteur de ") + n + Tr._(" min"), "minuteur", "#F08A24", null, delegate { Encoche.Minuter(n); }); }
            else if (k == "volume" || k.StartsWith("so")) { n = Math.Min(100, n); r = Faire(null, Tr._("Volume à ") + Tr.Pour(n), "son", "#E93D82", null, delegate { Materiel.Volume = n / 100.0; }); r.Reste = true; }
            else { n = Math.Max(5, Math.Min(100, n)); r = Faire(null, Tr._("Luminosité à ") + Tr.Pour(n), "soleil", "#F08A24", null, delegate { Materiel.Luminosite(n / 100.0); }); r.Reste = true; }
            r.Note = 180; yield return r;
        }
        // « volume » ou « luminosite » sans nombre : quelques valeurs toutes pretes.
        static IEnumerable<Resultat> Proposer(string q)
        {
            if (q.Length < 3 || !Regex.IsMatch(q, "^(vol(u(m(e)?)?)?|lum(i(n(o(s(i(t(e)?)?)?)?)?)?)?|bri(g(h(t(n(e(s(s)?)?)?)?)?)?)?)$")) yield break; foreach (int n in new[] { 25, 50, 75, 100 }) foreach (var r in Comprendre((q[0] == 'v' ? "volume " : "luminosite ") + n)) { r.Note = 60 - n / 50.0; yield return r; }
        }

        async void LireOndes() { try { ondes = await Ondes.Lire(); } catch (Exception e) { Journal.Noter("radio", e); } Relire(); }
        static async void Emettre(string k)
        {
            var v = Onde(k); if (v == null) return; ondes[k] = !v; if (ouvert != null) ouvert.Relire(); bool ok = false; try { ok = await Ondes.Regler(k, !v.Value); } catch (Exception e) { Journal.Noter("radio", e); } if (!ok) ondes[k] = v; if (ouvert != null) ouvert.Relire();
        }
        void Relire() { if (!ferme) foreach (var l in leviers) l.Relire(); }

        // --- presse-papiers : l'historique que Windows tient deja (Windows + V) ---
        async void LireCopies()
        {
            try
            {
                sansCopies = !Presse.Clipboard.IsHistoryEnabled(); if (sansCopies) return; var h = await Presse.Clipboard.GetHistoryItemsAsync().Fin(); if (h.Status != Presse.ClipboardHistoryItemsResultStatus.Success) { sansCopies = h.Status == Presse.ClipboardHistoryItemsResultStatus.ClipboardHistoryDisabled; return; }
                var l = new List<Copie>(); foreach (var i in h.Items) { Copie c = null; try { c = await DeElement(i); } catch (Exception e) { Debug.WriteLine(e); } if (c != null) l.Add(c); } copies = l;
            }
            catch (Exception e) { Journal.Noter("presse-papiers", e); }
            finally { if (copies == null) copies = new List<Copie>(); if (rub == Copies && !ferme) Chercher(); }
        }
        static async Task<Copie> DeElement(Presse.ClipboardHistoryItem i)
        {
            var v = i.Content; var c = new Copie { Element = i, Date = i.Timestamp.LocalDateTime };
            if (v.Contains(Presse.StandardDataFormats.StorageItems)) { var f = await v.GetStorageItemsAsync().Fin(); c.Texte = f.Count == 0 ? "" : f[0].Name + (f.Count > 1 ? Tr._(" et ") + (f.Count - 1) + Tr._(" de plus") : ""); c.Genre = f.Count > 1 ? Tr._("Fichiers") : Tr._("Fichier"); c.Signe = "dossier"; }
            else if (v.Contains(Presse.StandardDataFormats.Bitmap)) { using (var s = await (await v.GetBitmapAsync().Fin()).OpenReadAsync().Fin()) { var b = await Attente.Image(s, 0); c.Vue = Tailler(b, 40); c.Texte = Tr._("Image"); c.Genre = b.PixelWidth + " × " + b.PixelHeight; } c.Signe = "photo"; }
            else if (v.Contains(Presse.StandardDataFormats.Text)) { string t = await v.GetTextAsync().Fin(); c.Texte = Regex.Replace((t ?? "").Length > 400 ? t.Substring(0, 400) : t ?? "", @"\s+", " ").Trim(); bool lien = Regex.IsMatch(c.Texte, @"^(https?://|www\.)\S+$"); c.Genre = lien ? Tr._("Lien") : Tr._("Texte"); c.Signe = lien ? "lien" : "texte"; }
            else return null; return c.Texte.Length == 0 ? null : c;
        }
        Resultat DeCopie(Copie c)
        {
            var t = DateTime.Now - c.Date; string quand = t.TotalMinutes < 1 ? Tr._("à l’instant") : t.TotalMinutes < 60 ? string.Format(Tr._("il y a {0} min"), (int)t.TotalMinutes) : c.Date.Date == DateTime.Today ? c.Date.ToString("t", Tr.C) : c.Date.ToString("d MMM", Tr.C);
            return new Resultat { Titre = c.Texte, Detail = c.Genre + " · " + quand, Icone = c.Vue, Signe = c.Signe, Couleur = c.Signe == "lien" ? "#0A84FF" : c.Signe == "dossier" ? "#3E8FE8" : "#F08A24", Genre = "Presse-papiers", Verbe = Tr._("Coller"), Agir = delegate { Coller(c); } };
        }
        // Le clic est la permission : rien n'est active sans lui. C'est le meme reglage que « Historique du Presse-papiers » dans Windows.
        void Activer()
        {
            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Clipboard")) k.SetValue("EnableClipboardHistory", 1, RegistryValueKind.DWord); sansCopies = false; copies = null; var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) }; t.Tick += delegate { t.Stop(); if (!ferme) LireCopies(); }; t.Start(); Chercher();
        }
        // La copie revient dans le presse-papiers, puis Ctrl + V est tape dans l'appli ou l'on etait (sauf l'Explorateur et le bureau : elle y attend, prete a coller).
        void Coller(Copie c)
        {
            if (c.Element == null || Presse.Clipboard.SetHistoryItemAsContent(c.Element) != Presse.SetHistoryItemAsContentStatus.Success) return; var h = avant; if (h == IntPtr.Zero || !W32.IsWindow(h)) return; string k = W32.Classe(h); if (k == "CabinetWClass" || k == "Progman" || k == "WorkerW" || k == "Shell_TrayWnd") return;
            W32.SetForegroundWindow(h); var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(140) }; t.Tick += delegate { t.Stop(); if (W32.GetForegroundWindow() != h) return; W32.keybd_event(0x11, 0, 0, UIntPtr.Zero); W32.keybd_event(0x56, 0, 0, UIntPtr.Zero); W32.keybd_event(0x56, 0, 2, UIntPtr.Zero); W32.keybd_event(0x11, 0, 2, UIntPtr.Zero); }; t.Start();
        }

        // --- dessin : une grille pour les applications, des lignes pour le reste. Rend la hauteur totale ---
        double Emplir(double large)
        {
            liste.Children.Clear(); cases.Clear(); hauts.Clear(); leviers.Clear(); images.Clear(); attendues.Clear(); cols = 1; sel = Math.Min(sel, Math.Max(0, affiches.Count - 1)); double y = 0;
            if (affiches.Count == 0)
            {
                if (rub < 0) return 0; bool lit = rub == Fich && Recents.Liste == null || rub == Copies && copies == null; string dit = lit ? Tr._("Un instant…") : rub == Copies && champ.Text.Length == 0 ? Tr._("Rien n’a encore été copié") : Tr._("Aucun résultat"); liste.Children.Add(new Border { Height = 74, Child = new TextBlock { Text = dit, FontSize = 13, Opacity = .6, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } }); return 74;
            }
            if (rub == Apps)
            {
                cols = ile ? 5 : 7; double l = Math.Floor(large / cols); var w = new WrapPanel { Width = l * cols, HorizontalAlignment = HorizontalAlignment.Center }; int moi = ++tournee, tot = Math.Min(affiches.Count, cols * 6); var la = affiches; Action<int, int> mettre = (de, a) => { for (int n = de; n < a; n++) { var b = Case(la[n], l); w.Children.Add(b); Brancher(b, la[n], n / cols * 88.0); } }; mettre(0, tot); liste.Children.Add(w);
                if (tot < la.Count) Dispatcher.BeginInvoke(new Action(delegate { if (moi == tournee && !ferme) mettre(tot, la.Count); }), DispatcherPriority.Background); // ce qu'on voit d'abord, la suite juste apres return (affiches.Count + cols - 1) / cols * 88 + 2;
            }
            double rang = ile ? Rang : Ligne; string partie = null;
            foreach (var r in affiches)
            {
                if (r.Partie != null && r.Partie != partie) { partie = r.Partie; double e = y == 0 ? 22 : 30; liste.Children.Add(new TextBlock { Text = partie, FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = Dessin.B("#8CFFFFFF"), Height = e, Padding = new Thickness(12, e - 19, 0, 0) }); y += e; }
                var b = Rangee(r, rang); liste.Children.Add(b); Brancher(b, r, y); y += rang;
            }
            if (attendues.Count > 0) Vignetter(); return y;
        }
        void Brancher(Border b, Resultat r, double y)
        {
            int i = cases.Count; cases.Add(b); hauts.Add(y); b.Background = Brushes.Transparent;
            b.MouseMove += delegate(object o, MouseEventArgs e) { var p = e.GetPosition(this); if (p == pointeur) return; pointeur = p; if (i != sel) { sel = i; Viser(false); } }; b.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; sel = i; if (r.Chemin != null && Keyboard.Modifiers == ModifierKeys.Control) Quitter(delegate { Reveler(r.Chemin); }); else Agir(r); };
        }
        Point pointeur; // un defilement sous une souris immobile ne change pas la ligne choisie au clavier

        Border Case(Resultat r, double l)
        {
            var im = new Image { Width = 46, Height = 46, Source = Petite(r.Appli) }; images[r.Appli] = im; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); var t = new TextBlock { Text = r.Titre, FontSize = 11.5, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(4, 6, 4, 0) };
            var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; p.Children.Add(im); p.Children.Add(t); var b = new Border { Width = l - 4, Height = 84, Margin = new Thickness(2), CornerRadius = new CornerRadius(17), Child = p }; if (r.Titre.Length > 13) b.ToolTip = r.Titre; return b;
        }
        Border Rangee(Resultat r, double rang)
        {
            double t = ile ? 30 : 28; var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(t + 12) }); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var ic = new Border { Width = t, Height = t, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center }; ImageSource vu = r.Icone; if (vu == null && r.Chemin != null) lock (vignettes) vignettes.TryGetValue(r.Chemin, out vu);
            if (vu != null) ic.Child = new Image { Source = vu, Stretch = Stretch.Uniform }; else if (r.Signe != null) { ic.CornerRadius = new CornerRadius(8); ic.Background = Dessin.B(r.Couleur ?? "#2EFFFFFF"); ic.Child = new Sym(r.Signe, 17, Brushes.White); } else { ic.CornerRadius = new CornerRadius(8); ic.Background = Dessin.B("#2EFFFFFF"); ic.Child = Ui.Glyphe(r.Glyphe, 15); if (r.Chemin != null) attendues.Add(new KeyValuePair<string, Border>(r.Chemin, ic)); }
            g.Children.Add(ic); var a = new TextBlock { Text = r.Titre, FontSize = 14, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center }; string d = r.Genre == "Fichiers" ? Tr._("Dossier « ") + r.Detail + Tr._(" »") : r.Detail;
            if (ile) { a.FontWeight = FontWeights.Medium; var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 1) }; p.Children.Add(a); if (rub != Acts) p.Children.Add(new TextBlock { Text = d, FontSize = 12, Foreground = Dessin.B("#A6FFFFFF"), TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 1, 0, 0) }); Grid.SetColumn(p, 1); g.Children.Add(p); }
            else { Grid.SetColumn(a, 1); g.Children.Add(a); if (rub != Acts) { var x = new TextBlock { Text = r.Genre == "Fichiers" ? r.Detail : d, FontSize = 12, Opacity = .6, MaxWidth = 170, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }; Grid.SetColumn(x, 2); g.Children.Add(x); } }
            var b = new Border { Child = g, Height = rang, CornerRadius = new CornerRadius(ile ? 17 : 13), Padding = new Thickness(12, 0, 12, 0) }; RenderOptions.SetBitmapScalingMode(b, BitmapScalingMode.HighQuality);
            if (r.Etat != null) { var l = new Levier(r.Etat) { Margin = new Thickness(10, 0, 0, 0) }; leviers.Add(l); Grid.SetColumn(l, 3); g.Children.Add(l); }
            else if (r.Chemin != null)
            {
                var v = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Background = Dessin.B("#30FFFFFF"), Child = new Sym("dossier", 15, Brushes.White), Margin = new Thickness(8, 0, 0, 0), ToolTip = Tr._("Afficher dans le dossier"), Visibility = Visibility.Hidden }; Ui.Reagir(v, 1.08); v.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; Quitter(delegate { Reveler(r.Chemin); }); }; Grid.SetColumn(v, 3); g.Children.Add(v); b.Tag = v;
            }
            return b;
        }

        // Les miniatures arrivent apres l'affichage, du haut vers le bas, par petits groupes.
        int tournee;
        void Vignetter()
        {
            int moi = ++tournee; var l = attendues.ToList();
            Task.Run(delegate
            {
                var lot = new List<KeyValuePair<string, Border>>(); var t = Stopwatch.StartNew(); int n = 0;
                foreach (var x in l)
                {
                    if (moi != tournee || ferme) return; ImageSource i = null; try { i = Applis.IconeSure(x.Key, 64, 800, ApartmentState.MTA, true); if (i != null) i = Tailler(i, 30); } catch (Exception e) { Debug.WriteLine(e); } n++; if (i == null) continue;
                    lock (vignettes) { if (vignettes.Count > 400) vignettes.Clear(); vignettes[x.Key] = i; } lot.Add(x); if (t.ElapsedMilliseconds < 90 && n < l.Count) continue; t.Restart(); Rendre(lot, moi); lot = new List<KeyValuePair<string, Border>>();
                }
                if (lot.Count > 0) Rendre(lot, moi);
            });
        }
        void Rendre(List<KeyValuePair<string, Border>> lot, int moi)
        {
            Dispatcher.BeginInvoke(new Action(delegate { if (moi != tournee || ferme) return; foreach (var x in lot) { ImageSource i; lock (vignettes) if (!vignettes.TryGetValue(x.Key, out i)) continue; x.Value.Background = null; x.Value.Child = new Image { Source = i, Stretch = Stretch.Uniform }; } if (affiches.Count > sel && lot.Any(x => x.Key == affiches[sel].Chemin)) Viser(false); }), DispatcherPriority.Background);
        }

        // La ligne choisie s'eclaire et reste en vue ; la capsule de l'ile montre son icone et la suite de son nom.
        void Viser(bool defiler)
        {
            for (int i = 0; i < cases.Count; i++) { bool c = i == sel; cases[i].Background = c ? Dessin.B(ile ? "#33FFFFFF" : "#40FFFFFF") : Brushes.Transparent; var v = cases[i].Tag as Border; if (v != null) v.Visibility = c ? Visibility.Visible : Visibility.Hidden; }
            if (defiler && sel < cases.Count) { double y = hauts[sel], h = rub == Apps ? 88 : cases[sel].Height, o = coule ? cible : rouleau.VerticalOffset; if (sel < cols) y = 0; if (y < o) Couler(y); else if (hauts[sel] + h > o + rouleau.Height) Couler(hauts[sel] + h - rouleau.Height); } if (ile) Annoter();
        }
        double cible, ici; bool coule; TimeSpan image;
        void Couler(double y) { cible = Math.Max(0, Math.Min(Math.Max(0, total - rouleau.Height), Math.Round(y))); if (coule) return; coule = true; ici = rouleau.VerticalOffset; image = TimeSpan.Zero; CompositionTarget.Rendering += Glisser; }
        void Glisser(object o, EventArgs e)
        {
            var t = ((RenderingEventArgs)e).RenderingTime; if (t == image) return; double dt = image == TimeSpan.Zero ? 16 : Math.Min(60, (t - image).TotalMilliseconds); image = t; ici += (cible - ici) * (1 - Math.Exp(-dt / 60)); if (Math.Abs(cible - ici) < .7 || ferme) { ici = cible; coule = false; CompositionTarget.Rendering -= Glisser; } rouleau.ScrollToVerticalOffset(Math.Round(ici));
        }
        double total;
        void Remonter() { if (coule) { coule = false; CompositionTarget.Rendering -= Glisser; } rouleau.ScrollToVerticalOffset(0); }
        // Une rubrique qui s'ouvre : son contenu descend d'un rien en apparaissant.
        void Poindre() { neuf = false; var t = new TranslateTransform(); liste.RenderTransform = t; t.BeginAnimation(TranslateTransform.YProperty, Ui.Anim(-9, 0, 220)); liste.BeginAnimation(OpacityProperty, Ui.Anim(0, 1, 150)); }

        bool Clavier(KeyEventArgs e)
        {
            var k = e.Key; bool ctrl = Keyboard.Modifiers == ModifierKeys.Control; int n = affiches.Count;
            if (ctrl && k >= Key.D1 && k <= Key.D4) Choisir(k - Key.D1); else if (ctrl && k >= Key.NumPad1 && k <= Key.NumPad4) Choisir(k - Key.NumPad1);
            else if (rub >= 0 && champ.Text.Length == 0 && (k == Key.Escape || k == Key.Back)) Choisir(rub);
            else if (n == 0) return false;
            else if (cols > 1 && k == Key.Right) Aller(Math.Min(n - 1, sel + 1)); else if (cols > 1 && k == Key.Left) Aller(Math.Max(0, sel - 1)); else if (cols > 1 && k == Key.Down) { if (sel / cols < (n - 1) / cols) Aller(Math.Min(n - 1, sel + cols)); } else if (cols > 1 && k == Key.Up) { if (sel >= cols) Aller(sel - cols); }
            else if (rub >= 0 && k == Key.Down) Aller(Math.Min(n - 1, sel + 1)); else if (rub >= 0 && k == Key.Up) Aller(Math.Max(0, sel - 1));
            else if (k == Key.PageDown) Aller(Math.Min(n - 1, sel + cols * (cols > 1 ? 4 : 7))); else if (k == Key.PageUp) Aller(Math.Max(0, sel - cols * (cols > 1 ? 4 : 7)));
            else if (ctrl && k == Key.Enter && affiches[sel].Chemin != null) { var f = affiches[sel].Chemin; Quitter(delegate { Reveler(f); }); }
            else return false; return true;
        }
        void Aller(int i) { if (i != sel) { sel = i; Viser(true); } }

        // Apercus : fichiers et copies inventes, jamais les vrais.
        void Exemples()
        {
            var t = DateTime.Now; Func<string, string, double, Recent> f = (n, d, j) => new Recent { Chemin = @"C:\Exemple\" + n, Nom = n, Cle = Applis.Norm(n), Dossier = d, Date = t.AddDays(-j) }; if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GLOWUP_RECENTS"))) Recents.Liste = new List<Recent> { f("Plage au coucher du soleil.jpg", "Images", 0), f("Budget des vacances.xlsx", "Documents", 0), f("Recette de tarte.pdf", "Téléchargements", 1), f("Chanson.mp3", "Musique", 1), f("Notes de cours.docx", "Documents", 4), f("Affiche.png", "Bureau", 5), f("Plan du jardin.pdf", "Documents", 20) }; else Recents.Liste = Recents.Chercher();
            copies = new List<Copie> { new Copie { Texte = "Rendez-vous samedi à 15 h devant la gare", Genre = Tr._("Texte"), Signe = "texte", Date = t.AddSeconds(-20) }, new Copie { Texte = "https://github.com/DigitalEliteSites/glowup", Genre = Tr._("Lien"), Signe = "lien", Date = t.AddMinutes(-12) }, new Copie { Texte = Tr._("Image"), Genre = "1366 × 768", Signe = "photo", Vue = Tailler(Dessin.ImageFond(1366), 40), Date = t.AddMinutes(-31) } }; ondes = new Dictionary<string, bool?> { { "WiFi", true }, { "Bluetooth", false } };
        }
    }
}
