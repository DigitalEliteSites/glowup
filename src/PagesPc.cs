// GlowUp, les pages de Reglages qui parlent au PC lui-meme : Wi-Fi, reseau, moniteurs, souris, applications, stockage… sans jamais passer par les fenetres de Windows. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

namespace GlowUp
{
    static partial class Pages
    {
        static Rang Menu(string nom, string aide, string[] noms, int ici, Action<int> change) { return Tu(R(nom, aide, delegate { return Liste(ici >= 0 && ici < noms.Length ? noms[ici] : "–", delegate { return noms.Select((x, n) => Article.Choix(x, n == ici, delegate { change(n); })); }); })); }

        // --- Wi-Fi ---
        static bool suitWifi; static FrameworkElement Cadenas(SansFil.Reseau r) { return new Sym("cadenas", 13, r.Protege ? Ton.Encre : Brushes.Transparent); }
        static FrameworkElement Cochee() { var g = new Grid(); g.Children.Add(new Sym("fait", 14, Ton.Encre)); return g; }
        // Un reseau de la liste : une coche s'il sert, un cadenas, sa force, et « … ». Le bouton ne vient qu'au passage de la souris.
        static Rang Voisin(SansFil.Reseau r)
        {
            bool va = Antenne.EnCours == r.Nom; Border relier = null; Action choisir = delegate { Antenne.Choisir(r); }; var x = new Rang { Nom = r.Nom, Aide = va ? Tr._("Connexion…") : null, Creux = !r.Ici, Dessin = r.Ici ? (Func<FrameworkElement>)Cochee : null, Clic = r.Ici || va ? null : choisir };
            var m = new List<Article>(); if (!r.Ici) m.Add(Article.De(Tr._("Se connecter"), choisir)); else m.Add(Article.De(Tr._("Détails…"), Feuille("details"))); if (r.Connu) m.Add(Article.De(Tr._("Oublier ce réseau…"), delegate { Oublier(r.Profil); }));
            x.Droite = delegate { relier = Pilule(Tr._("Se connecter"), false, choisir); relier.Visibility = Visibility.Hidden; return Cote_(relier, Cadenas(r), new Portee(Antenne.Barres(r.Signal), 17), Points(m.ToArray())); }; x.Passe = delegate(bool v) { if (relier != null) relier.Visibility = v && x.Clic != null ? Visibility.Visible : Visibility.Hidden; }; return x;
        }
        static IEnumerable<Bloc> Wifi()
        {
            if (!suitWifi) { suitWifi = true; Antenne.Suivre(delegate { if (Preferences.Est("wifi")) { lu = false; Preferences.Revoir(); } }); }
            var l = Antenne.Vus; var r = wifi == true ? l.FirstOrDefault(x => x.Ici) : null; yield return Cites(B(null, Tete("wifi", Tr._("Active le Wi-Fi, puis choisis un réseau pour relier ton PC à Internet sans fil."), Bascule_(delegate { return wifi == true; }, delegate(bool v) { Basculer("WiFi", v); if (v) Preferences.Apres(2500, delegate { Antenne.Relire(true); }); })), Avion.Actif ? Texte(Tr._("Le mode avion est activé.")) : null,
                r == null ? null : new Rang { Nom = r.Nom, Aide = Tr._("Connecté"), Point = "#34C759", Droite = delegate { return Cote_(Cadenas(r), new Portee(Antenne.Barres(r.Signal), 17), Pilule(Tr._("Détails…"), false, Feuille("details"))); } }), null, "Wi-Fi|internet reseau sans fil mot de passe");
            if (wifi != true) yield break; var su = l.Where(x => x.Ici || x.Connu).OrderByDescending(x => x.Ici).ToList(); var autres = l.Except(su).ToList(); if (su.Count > 0) yield return B(su.Count > 1 ? Tr._("Réseaux connus") : Tr._("Réseau connu"), su.Select(Voisin).ToArray());
            yield return Pied(Cites(B(Tr._("Autres réseaux"), autres.Count > 0 ? autres.Take(20).Select(Voisin).ToArray() : new[] { Texte(l.Count == 0 ? Tr._("Recherche…") : Tr._("Aucun autre réseau à portée.")) }), Feuille("connus"), Tr._("Réseaux connus") + "|oublier mot de passe avance"), Tr._("Avancé…"), Feuille("connus"));
        }
        // Les images d'essai : des reseaux, des photos et des adresses inventes, jamais les vrais.
        static List<string> connusFaux;
        public static void Essayer(string cle)
        {
            essai = true; if (cle == "bluetooth") { Bt.Exemple(); choisi = Bt.Liste[0]; choisi.Vrai = "TWS-500"; } wifi = bt = true; reseau = "Maison"; ether = false; Antenne.Vus = new List<SansFil.Reseau> { new SansFil.Reseau { Nom = "Maison", Profil = "Maison", Signal = 88, Accord = 7, Protege = true, Ici = true }, new SansFil.Reseau { Nom = "Bureau", Profil = "Bureau", Signal = 52, Accord = 7, Protege = true }, new SansFil.Reseau { Nom = "Café du coin", Signal = 40, Accord = 1 }, new SansFil.Reseau { Nom = "Voisin 5G", Signal = 28, Accord = 7, Protege = true } }; connusFaux = new List<string> { "Maison", "Bureau", "Bibliothèque" }; photos = new List<Tuple<string, ImageSource>>();
            donne = new Partage.Etat_ { Possible = true, Actif = cle == "donner", Nom = "Mon PC", Mot = "exemple-8", Relies = 1 }; if (cle == "maj") MisesAJour.Lire(); if (cle == "applis" || cle == "stockage") installees = Compter(); if (cle == "imprimantes") { imprimantes = Imprimantes.Liste(); imprimante = Imprimantes.Defaut(); scanners = Scanners(); } if (cle == "son") { canaux = Sourdine.Canaux(); sorties = Sorties.Liste(false); entrees = Sorties.Liste(true); volume = Materiel.Volume; } if (cle == "ecran") clarte = .6; if (cle == "stockage") foreach (var x in Lieux()) poids[x.Item1] = Peser(x.Item2);
            if (cle == "infos" || cle == "profil" || cle == "maj") Ficher(Tuple.Create(APropos.Modele, APropos.Fiche())); if (cle == "batterie") Releve.Lire(); if (cle == "notifications" || cle == "micro" || cle == "camera" || cle == "son") Applis.Lire(Dispatcher.CurrentDispatcher);
        }
        static void Oublier(string x) { Alerte.Demander(string.Format(Tr._("Oublier « {0} » ?"), x), Tr._("Il faudra redonner son mot de passe pour s’y relier."), "wifi", Tr._("Oublier"), true, delegate { SansFil.Oublier(x); Antenne.Relire(false); Preferences.Revoir(); }); }
        static IEnumerable<Bloc> Connus()
        {
            var l = connusFaux ?? SansFil.Connus(); var ici = Antenne.Vus.Where(r => r.Ici).Select(r => r.Profil).ToList(); if (l.Count == 0) { yield return B(null, Texte(Tr._("Aucun réseau en mémoire."))); yield break; }
            yield return Note(B(null, l.Select(x => new Rang { Nom = x, Creux = !ici.Contains(x), Dessin = ici.Contains(x) ? (Func<FrameworkElement>)Cochee : null, Droite = delegate { return Points(Article.De(Tr._("Oublier ce réseau…"), delegate { Oublier(x); })); } }).ToArray()), Tr._("Ton PC s’y relie tout seul. Les mots de passe restent dans Windows : GlowUp ne les lit pas."));
        }
        // L'adresse, le masque, le routeur et les serveurs de noms de la liaison sans fil.
        static string[] Adresses()
        {
            if (essai) return new[] { "192.168.1.24", "255.255.255.0", "192.168.1.1", "192.168.1.1" }; foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) { if (n.NetworkInterfaceType != NetworkInterfaceType.Wireless80211 || n.OperationalStatus != OperationalStatus.Up) continue; var p = n.GetIPProperties(); var a = p.UnicastAddresses.FirstOrDefault(x => x.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork); var g = p.GatewayAddresses.FirstOrDefault(x => x.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork); if (a == null || g == null) continue; return new[] { a.Address.ToString(), a.IPv4Mask.ToString(), g.Address.ToString(), string.Join("\n", p.DnsAddresses.Where(x => x.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork).Take(3)) }; } return new[] { "–", "–", "–", "–" };
        }
        static IEnumerable<Bloc> Details()
        {
            var r = Antenne.Vus.FirstOrDefault(x => x.Ici); if (r == null) { yield return B(null, Texte(Tr._("Non connecté"))); yield break; } var a = Adresses(); yield return B(null, new Rang { Nom = r.Nom, Aide = Tr._("Connecté"), Point = "#34C759", Droite = delegate { return Pilule(Tr._("Oublier ce réseau…"), false, delegate { Oublier(r.Profil); }); } }); yield return B("TCP/IP", Info(Tr._("Adresse IP"), a[0]), Info(Tr._("Masque de sous-réseau"), a[1]), Info(Tr._("Routeur"), a[2]), Info(Tr._("Serveurs DNS"), a[3]));
        }

        // --- le reseau ---
        static bool? ether; static bool reseauLit; static string reseauVu;
        // Une prise reseau, si le PC en a une : reliee ou non. Les cartes virtuelles ne comptent pas.
        static bool? Cable() { bool? r = null; foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) { if (n.NetworkInterfaceType != NetworkInterfaceType.Ethernet || System.Text.RegularExpressions.Regex.IsMatch(n.Description, "virtual|hyper-v|vpn|tap-|bluetooth|loopback|wan miniport|tunnel", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) continue; r = r == true || n.OperationalStatus == OperationalStatus.Up; } return r; }
        static async void VivreReseau() { VivreOndes(true); VivrePartage(); if (reseauLit) return; reseauLit = true; try { ether = await Task.Run(delegate { return Cable(); }); string s = ether + "|" + PareFeu; if (s != reseauVu) { reseauVu = s; Preferences.Revoir(); } } catch (NetworkInformationException e) { Journal.Noter("reseau", e.Message); } finally { reseauLit = false; } }
        static bool PareFeu { get { try { using (var b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)) foreach (var p in new[] { "StandardProfile", "PublicProfile" }) using (var k = b.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\" + p)) if (k != null && Convert.ToString(k.GetValue("EnableFirewall", 1)) == "0") return false; } catch (Exception e) { Journal.Noter("parefeu", e.Message); } return true; } }
        static Rang LePare() { bool p = PareFeu; var r = Aller("parefeu", p ? Tr._("Activé") : Tr._("Désactivé")); r.Point = p ? "#34C759" : "#FF3B30"; return r.Avec("firewall securite"); }
        static IEnumerable<Bloc> LeReseau()
        {
            bool la = wifi == true && !string.IsNullOrEmpty(reseau); var w = Aller("wifi", la ? Tr._("Connecté") : wifi == false ? Tr._("Désactivé") : Tr._("Non connecté")); w.Point = la ? "#34C759" : wifi == false ? "#8E8E93" : "#FF3B30"; yield return B(null, w.Avec("internet")); if (ether != null) yield return B(null, new Rang { Nom = "Ethernet", Aide = ether == true ? Tr._("Connecté") : Tr._("Non connecté"), Point = ether == true ? "#34C759" : "#FF3B30", Signe = "ethernet", Couleur = "#34C759" }.Avec("cable prise")); yield return B(null, LePare());
            bool d = donne != null && donne.Actif; var p = Aller("donner", d ? Tr._("Activé") : Tr._("Désactivé")); p.Point = d ? "#34C759" : "#8E8E93"; yield return B(Tr._("Autres services"), p.Avec("hotspot point acces"), new Rang { Nom = Tr._("Mode avion"), Aide = Tr._("Coupe le Wi-Fi et le Bluetooth. Le désactiver remet ce qui était allumé."), Signe = "avion", Couleur = "#FF9500", Droite = Bascule_(delegate { return Avion.Actif; }, async delegate(bool v) { try { if (v != Avion.Actif) await Avion.Basculer(); lu = false; VivreOndes(true); Preferences.Revoir(); } catch (Exception e) { Journal.Noter("avion", e); } }) }.Avec("ondes"));
        }
        static IEnumerable<Bloc> Parefeu()
        {
            bool p = PareFeu; yield return Note(B(null, Tete("parefeu", Tr._("Il empêche les connexions non autorisées d’entrer dans ton PC."), delegate { return Mot(p ? Tr._("Activé") : Tr._("Désactivé"), true); })), Tr._("C’est celui de Windows. GlowUp le regarde sans y toucher : seul un compte administrateur peut le changer."));
        }
        static Partage.Etat_ donne; static string donneVu; static bool donneLit;
        static async void VivrePartage() { if (donneLit) return; donneLit = true; try { var e = await Task.Run(delegate { return Partage.Lire(); }); string s = e.Possible + "|" + e.Actif + "|" + e.Nom + "|" + e.Relies; donne = e; if (s != donneVu) { donneVu = s; Preferences.Revoir(); } } finally { donneLit = false; } }
        static IEnumerable<Bloc> Donner()
        {
            var e = donne; if (e == null) { yield return B(null, Texte(Tr._("Un instant…"))); yield break; } if (!e.Possible) { yield return B(null, Texte(Tr._("Il faut d’abord que ce PC soit relié à Internet."))); yield break; }
            yield return B(null, Tete("donner", e.Actif ? (e.Relies == 0 ? Tr._("Personne n’est relié pour l’instant.") : e.Relies == 1 ? Tr._("Un appareil relié") : e.Relies + Tr._(" appareils reliés")) : Tr._("Ton téléphone ou ta tablette passe par l’Internet de ce PC."), Bascule_(delegate { return e.Actif; }, async delegate(bool v) { if (!await Partage.Regler(v)) Alerte.Dire(Tr._("Le partage ne démarre pas"), Tr._("Vérifie que le Wi-Fi est allumé et que ton Internet marche, puis réessaie.")); donneVu = null; VivrePartage(); })));
            yield return Note(B(null, Info(Tr._("Nom du réseau"), e.Nom), R(Tr._("Mot de passe"), null, delegate { return Mot(e.Mot, true); }), Bouton(Tr._("Nom et mot de passe"), null, Tr._("Modifier…"), delegate { Saisie.Ouvrir(Tr._("Partage de connexion"), new[] { new Saisie.Champ { Nom = Tr._("Nom du réseau"), Valeur = e.Nom }, new Saisie.Champ { Nom = Tr._("Mot de passe (8 caractères au moins)"), Valeur = e.Mot } }, delegate(string[] v) { if (v[0] == "" || v[0].Length > 32) return Tr._("Ce nom ne convient pas."); if (v[1].Length < 8 || v[1].Length > 63) return Tr._("8 caractères au moins."); Rebaptiser(v[0], v[1]); return null; }); })), Tr._("Sur l’autre appareil, choisis ce réseau dans ses réglages Wi-Fi."));
        }
        static async void Rebaptiser(string n, string m) { await Partage.Nommer(n, m); donneVu = null; VivrePartage(); }

        // --- l'energie ---
        static readonly int[] minutes = { 1, 2, 3, 5, 10, 15, 20, 30, 60, 120, 0 }; static string Delai(int m) { return m == 0 ? Tr._("Jamais") : m < 60 ? m + Tr._(" min") : m / 60 + " h"; }
        static string Apres_(int m) { return m == 0 ? Tr._("Jamais") : Tr._("Après ") + Delai(m); }
        static Rang Veiller(string nom, string aide, string quoi, bool secteur)
        {
            int v = Energie.Lire(quoi, secteur); if (v < 0) return null; int m = v == 0 ? 0 : Math.Max(1, v / 60); var l = minutes.Contains(m) ? minutes : minutes.Take(10).Concat(new[] { m }).OrderBy(x => x).Concat(new[] { 0 }).ToArray(); return Menu(nom, aide, l.Select(Apres_).ToArray(), Array.IndexOf(l, m), delegate(int i) { Energie.Regler(quoi, secteur, l[i] * 60); });
        }
        static Rang Capot(string nom, bool secteur) { int v = Energie.Lire("capot", secteur); return v < 0 ? null : Menu(nom, null, new[] { Tr._("Ne rien faire"), Tr._("Mettre en veille"), Tr._("Veille prolongée"), Tr._("Éteindre") }, v, delegate(int i) { Energie.Regler("capot", secteur, i); }); }
        static IEnumerable<Bloc> Economies()
        {
            yield return B(Tr._("Sur batterie"), Veiller(Tr._("Suspendre l’activité"), null, "veille", false), Capot(Tr._("Quand on ferme le capot"), false)); yield return B(Tr._("Sur adaptateur secteur"), Veiller(Tr._("Suspendre l’activité"), null, "veille", true), Capot(Tr._("Quand on ferme le capot"), true));
        }

        // --- les moniteurs ---
        static double clarte = -1; static async void VivreEcran() { double v = await Task.Run(delegate { return Materiel.LireLuminosite(); }); if (Math.Abs(v - clarte) < .01) return; clarte = v; if (Mouse.LeftButton != MouseButtonState.Pressed) Preferences.Revoir(); }
        static FrameworkElement Banniere_()
        {
            var g = new Grid { Height = 132, Margin = new Thickness(-20, -4, -20, 14), Background = Ton.Carte }; g.Children.Add(new Rectangle { Height = 1, Fill = Ton.Filet, VerticalAlignment = VerticalAlignment.Bottom }); var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; s.Children.Add(new Viewbox { Width = 128, Height = 79, Child = APropos.Portable(), Stretch = Stretch.Uniform }); s.Children.Add(new TextBlock { Text = Tr._("Écran intégré"), FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = Ton.Encre, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 0) }); g.Children.Add(s); return g;
        }
        // Un bout de page a cette taille : plus le texte est gros, moins il en tient.
        static FrameworkElement Echantillon(double k)
        {
            var c = new Canvas { Background = Brushes.White, ClipToBounds = true }; for (int i = 0; i < 3; i++) { var e = new Ellipse { Width = 6 * k, Height = 6 * k, Fill = Dessin.B(new[] { "#FF5F57", "#FEBC2E", "#28C840" }[i]) }; Canvas.SetLeft(e, 5 + 9 * k * i); Canvas.SetTop(e, 5); c.Children.Add(e); } var t = new TextBlock { Text = Tr._("Le vent se lève sur la baie. Les bateaux rentrent un par un, et les lampes du quai s’allument doucement. On entend la mer."), FontSize = 6.4 * k, LineHeight = 8.4 * k, TextWrapping = TextWrapping.Wrap, Width = 68, Foreground = Dessin.B("#D9000000") }; Canvas.SetLeft(t, 6); Canvas.SetTop(t, 7 + 8 * k); c.Children.Add(t); return Cadre(76, 54, 7, c);
        }
        static IEnumerable<Bloc> Moniteurs()
        {
            int a; var t = Affichage.Tailles(out a); var d = Affichage.Definitions(); string ici = Affichage.Actuelle; yield return Nu(Banniere_);
            if (t.Length > 1) { var o = t.Reverse().ToArray(); var noms = o.Select((x, i) => i == 0 ? Tr._("Texte plus grand") : i == o.Length - 1 ? Tr._("Plus d’espace") : Tr.Pour(x)).ToArray(); double pas = Math.Max(10, (440 - 86 * o.Length) / (double)o.Length); yield return B(null, new Rang { Nom = Tr._("Taille du texte et des apps"), Mots = "echelle grand petit plus d espace", Muet = true, Dessous = delegate { var v = Vignettes(noms, delegate(int i) { return Echantillon(.8 + (o[i] - 100) / 100.0 * 1.6); }, Array.IndexOf(o, a), 7, pas, delegate(int i) { int n = o[i]; if (!Affichage.Agrandir(n)) return; Alerte.Garder(Tr._("Garder cette taille ?"), Tr._("GlowUp se rouvrira pour s’y adapter."), Tr._("Garder"), Tr._("Revenir"), 15, Relance.Faire, delegate { Affichage.Agrandir(a); Preferences.Revoir(); }); }); v.HorizontalAlignment = HorizontalAlignment.Center; v.Margin = new Thickness(-pas, 14, 0, 12); return v; } }); }
            yield return Pied(Cites(B(null, clarte < 0 ? null : R(Tr._("Luminosité"), null, delegate { return Cote_(new Sym("soleilbas", 15, Ton.Gris), new Curseur(200, clarte, null) { Change = delegate(double v) { clarte = v; Materiel.Luminosite(v); } }, new Sym("soleil", 17, Ton.Gris)); }).Avec("eclairage"), d.Count > 1 ? Menu(Tr._("Définition"), null, d.ToArray(), d.IndexOf(ici), delegate(int i) { Definir(d[i], ici); }).Avec("resolution pixels") : null, Affichage.Branches() < 2 ? null : Menu(Tr._("Avec l’autre écran"), null, Recopie.Noms, Array.IndexOf(Recopie.Cles, Affichage.Projection()), delegate(int i) { Recopie.Mettre(Recopie.Cles[i]); }).Avec("recopie tele hdmi etendre")), Feuille("nuit"), Tr._("Éclairage nocturne") + "|night shift bleu jaune chaud"), Tr._("Éclairage nocturne…"), Feuille("nuit"));
        }
        static IEnumerable<Bloc> Nocturne()
        {
            string h = Nuit.Horaire; double lever, coucher; Nuit.Soleil(DateTime.Today, out lever, out coucher); var cles = new[] { "", "soleil", "20-7", "21-7", "22-7", "23-7" }; Func<string, string> dire = k => { var t = k.Split('-'); return string.Format(Tr._("De {0} à {1}"), Nuit.Dire(double.Parse(t[0])), Nuit.Dire(double.Parse(t[1]))); };
            yield return Note(B(null, Menu(Tr._("Programmation"), null, new[] { Tr._("Désactivée"), Tr._("Du coucher au lever du soleil") }.Concat(cles.Skip(2).Select(dire)).ToArray(), Array.IndexOf(cles, h), delegate(int i) { Nuit.Programmer(cles[i]); }), Oui(Tr._("Activer maintenant"), null, delegate { return Nuit.Active; }, delegate(bool v) { Nuit.Regler(v); }), Glisse(Tr._("Température des couleurs"), Tr._("Moins chaude"), Tr._("Plus chaude"), delegate { return Nuit.Chaleur; }, delegate(double v) { Nuit.Chauffer(v, false); }, delegate(double v) { Nuit.Chauffer(v, true); })), Tr._("Des couleurs plus chaudes le soir, plus douces pour les yeux.") + (h == "soleil" ? " " + Tr._("Aujourd’hui : ") + string.Format(Tr._("De {0} à {1}"), Nuit.Dire(coucher), Nuit.Dire(lever)).ToLower(Tr.C) + "." : ""));
        }
        static void Definir(string d, string avant)
        {
            if (d == avant) return; if (!Affichage.Definir(d, true)) { Alerte.Dire(Tr._("L’écran refuse cette définition"), null); return; } if (!Affichage.Definir(d, false)) return; Alerte.Garder(Tr._("Garder cette définition ?"), Tr._("GlowUp se rouvrira pour s’y adapter."), Tr._("Garder"), Tr._("Revenir"), 15, Relance.Faire, delegate { Affichage.Definir(avant, false); Preferences.Revoir(); });
        }

        // --- souris, clavier, trackpad ---
        static Rang Vitesse(string nom, string lent, string vite, Func<int> lire, Action<int> change, int min, int max) { return Glisse(nom, lent, vite, delegate { return (lire() - min) / (double)(max - min); }, delegate(double v) { change((int)Math.Round(min + v * (max - min))); }, null); }
        static IEnumerable<Bloc> Souris()
        {
            yield return Nu(delegate { return Demonstration(-1); }); yield return Pied(Cites(B(null, Vitesse(Tr._("Vitesse de déplacement"), Tr._("Lente"), Tr._("Rapide"), delegate { return Pointeur.Vitesse; }, delegate(int v) { Pointeur.Vitesse = v; }, 1, 20).Avec("pointeur curseur"), Vitesse(Tr._("Vitesse de défilement"), Tr._("Lente"), Tr._("Rapide"), delegate { return Pointeur.Molette; }, delegate(int v) { Pointeur.Molette = v; }, 1, 20).Avec("molette"), Menu(Tr._("Clic secondaire"), null, new[] { Tr._("Cliquer du côté droit"), Tr._("Cliquer du côté gauche") }, Pointeur.Gaucher ? 1 : 0, delegate(int i) { Pointeur.Gaucher = i == 1; }).Avec("gaucher bouton principal")), Feuille("elan"), Tr._("Accélération du pointeur")), Tr._("Avancé…"), Feuille("elan"));
        }
        static IEnumerable<Bloc> Elan_() { yield return B(null, Oui(Tr._("Accélération du pointeur"), Tr._("Un geste rapide va plus loin."), delegate { return Pointeur.Elan; }, delegate(bool v) { Pointeur.Elan = v; }).Dit()); }
        static IEnumerable<Bloc> Saisie_()
        {
            var l = System.Windows.Forms.InputLanguage.InstalledInputLanguages.Cast<System.Windows.Forms.InputLanguage>().ToList(); var b = B(Tr._("Entrée de texte"), l.Select(x => Info(l.Count == 1 ? Tr._("Méthode de saisie") : Majuscule(x.Culture.NativeName), x.LayoutName)).Concat(new[] { Bouton(Tr._("Emoji et symboles"), null, Tr._("Afficher"), Emojis.Basculer) }).ToArray()); yield return l.Count > 1 ? Note(b, Tr._("⊞ Espace passe d’un clavier à l’autre.")) : b;
        }
        static Rang Touche(string nom, string aide, int c) { return Oui(nom, aide, delegate { return Pointeur.Case(c); }, delegate(bool v) { Pointeur.Case(c, v); }).Dit(); }
        static Rang[] Tactile(int n)
        {
            if (!Pointeur.Tactile_) return new Rang[0]; if (n == 1) return new[] { Touche(Tr._("Défilement à deux doigts"), null, Pointeur.Defiler), Touche(Tr._("Défilement naturel"), Tr._("Le contenu suit le mouvement des doigts"), Pointeur.Naturel), Touche(Tr._("Zoom avant ou arrière"), Tr._("Pince ou écarte deux doigts"), Pointeur.Pincer) };
            bool d = Pointeur.Case(Pointeur.DeuxDoigts), c = Pointeur.Case(Pointeur.Coin); return new[] { Vitesse(Tr._("Vitesse de déplacement"), Tr._("Lente"), Tr._("Rapide"), delegate { return Pointeur.Allure; }, delegate(int v) { Pointeur.Allure = v; }, 1, 20).Avec("pointeur"), Menu(Tr._("Clic secondaire"), null, new[] { Tr._("Désactivé"), Tr._("Cliquer avec deux doigts"), Tr._("Cliquer dans le coin inférieur droit"), Tr._("Deux doigts ou coin droit") }, (d ? 1 : 0) + (c ? 2 : 0), delegate(int i) { Pointeur.Case(Pointeur.DeuxDoigts, (i & 1) != 0); Pointeur.Case(Pointeur.Coin, (i & 2) != 0); }).Avec("clic droit"), Touche(Tr._("Toucher pour cliquer"), Tr._("Touche avec un doigt"), Pointeur.Toucher), Touche(Tr._("Toucher deux fois pour faire glisser"), null, Pointeur.Glisser) };
        }

        // --- l'accessibilite ---
        static IEnumerable<Bloc> Acces() { yield return B(Tr._("Vision"), Aller("zoom").Avec("loupe agrandir"), Aller("affichage").Avec("taille pointeur curseur gros texte"), Aller("mouvement").Avec("animations reduire")); var s = Aller("souris"); s.Nom = Tr._("Contrôle du pointeur"); yield return B(Tr._("Motricité"), Aller("touches").Avec("remanentes maj"), s); }
        static IEnumerable<Bloc> LeZoom() { yield return Note(B(null, Oui(Tr._("Zoom"), null, delegate { return Loupe_.Active; }, delegate(bool v) { if (v != Loupe_.Active) Loupe_.Basculer(); }).Avec("loupe agrandir")), Tr._("Agrandit ce qui est autour du pointeur. La petite barre en haut de l’écran l’arrête.")); }
        static IEnumerable<Bloc> LAffichage() { yield return B(Tr._("Pointeur"), Glisse(Tr._("Taille du pointeur"), Tr._("Normale"), Tr._("Grande"), delegate { return (Pointeur.Taille - 1) / 7.0; }, null, delegate(double v) { Pointeur.Taille = 1 + (int)Math.Round(v * 7); }, new[] { 0, 1 / 7.0, 2 / 7.0, 3 / 7.0, 4 / 7.0, 5 / 7.0, 6 / 7.0, 1 }).Avec("souris curseur gros")); yield return Pied(B(Tr._("Texte"), Info(Tr._("Taille du texte et des apps"), Taille_())), Tr._("Réglages Moniteurs…"), delegate { Preferences.Vers("ecran"); }); }
        static string Taille_() { int a; Affichage.Tailles(out a); return Tr.Pour(a); }
        static IEnumerable<Bloc> LeMouvement() { yield return B(null, Oui(Tr._("Réduire les animations"), Tr._("Les fenêtres de Windows s’ouvrent et se ferment sans effet."), delegate { return !Pointeur.Animations; }, delegate(bool v) { Pointeur.Animations = !v; }).Dit()); }
        static IEnumerable<Bloc> LesTouches() { yield return B(null, Oui(Tr._("Proposer les touches rémanentes"), Tr._("Windows pose la question après cinq appuis sur Maj."), delegate { return Pointeur.CinqMaj; }, delegate(bool v) { Pointeur.CinqMaj = v; }).Dit()); yield return Pied(B(null, Info(Tr._("Vitesse de répétition et pause"), Tr._("Dans Clavier"))), Tr._("Réglages Clavier…"), delegate { Preferences.Vers("clavier"); }); }
        static string Majuscule(string t) { return t.Length == 0 ? t : char.ToUpper(t[0], Tr.C) + t.Substring(1); }

        // --- informations, mises a jour ---
        static IEnumerable<Bloc> Informations()
        {
            var f = fiche; yield return Cites(Nu(delegate { var s = new StackPanel { Margin = new Thickness(0, 8, 0, 18) }; s.Children.Add(APropos.Portable()); s.Children.Add(new TextBlock { Text = machine ?? Tr._("Ce PC"), FontSize = 19, FontWeight = FontWeights.Bold, FontFamily = Police.Titre, Foreground = Ton.Encre, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 10, 0, 0) }); var voir = Pilule(Tr._("Afficher sur l’écran"), false, APropos.Montrer); voir.HorizontalAlignment = HorizontalAlignment.Center; voir.Margin = new Thickness(0, 12, 0, 0); s.Children.Add(voir); return s; }), APropos.Montrer, Tr._("Afficher sur l’écran") + "|a propos fiche image pc infos");
            yield return B(null, Info(Tr._("Puce"), f == null ? "…" : f[0, 1]).Avec("processeur"), Info(Tr._("Graphismes"), f == null ? "…" : f[1, 1]), Info(Tr._("Mémoire"), f == null ? "…" : f[2, 1]).Avec("ram")); yield return B("Windows", Info(APropos.Systeme[0], Tr._("Version ") + APropos.Systeme[1])); yield return Pied(B(Tr._("Moniteurs"), Info(Tr._("Écran intégré"), Affichage.Actuelle)), Tr._("Réglages Moniteurs…"), delegate { Preferences.Vers("ecran"); });
            var d = new DriveInfo(System.IO.Path.GetPathRoot(Environment.SystemDirectory)); yield return Pied(B(Tr._("Stockage"), Info(Tr._("Disque ") + d.Name.TrimEnd('\\'), string.Format(Tr._("{0} disponibles sur {1}"), Gros(d.TotalFreeSpace), Gros(d.TotalSize)))), Tr._("Réglages Stockage…"), delegate { Preferences.Vers("stockage"); });
        }
        static bool majLit; static DateTime majVue; static void VivreMises() { if (majLit || (DateTime.Now - majVue).TotalSeconds < 20) return; majLit = true; Task.Run(delegate { MisesAJour.Lire(); }).ContinueWith(t => Barre.Moi.Dispatcher.BeginInvoke(new Action(delegate { majLit = false; majVue = DateTime.Now; if (Preferences.Est("maj")) Preferences.Revoir(); }))); }
        static string Jour(DateTime d) { return d.Year < 2005 ? "–" : d.Date == DateTime.Today ? Tr._("Aujourd’hui, ") + d.ToString("t", Tr.C) : d.Date == DateTime.Today.AddDays(-1) ? Tr._("Hier, ") + d.ToString("t", Tr.C) : d.ToString("d MMMM yyyy", Tr.C); }
        static IEnumerable<Bloc> LesMises()
        {
            if (!MisesAJour.Lu) { yield return B(null, Texte(Tr._("Un instant…"))); yield break; } bool r = MisesAJour.Relancer_; yield return B(null, Info(Tr._("Mises à jour automatiques"), Tr._("Activé"))); yield return Pied(B(null, new Rang { Nom = APropos.Systeme[0] + " " + APropos.Systeme[1], Aide = r ? Tr._("Une mise à jour est prête : elle se pose au redémarrage.") : Tr._("Aucune mise à jour en attente"), Signe = r ? "relancer" : "fait", Couleur = r ? "#FF9500" : "#34C759", Droite = r ? (Func<FrameworkElement>)delegate { return Pilule(Tr._("Redémarrer…"), true, delegate { Barre.Confirmer(Tr._("Redémarrer l’ordinateur maintenant ?"), "/r /t 0"); }); } : null }, Info(Tr._("Dernière recherche"), Jour(MisesAJour.Vue)), Info(Tr._("Dernière installation"), Jour(MisesAJour.Posee))),
                Tr._("Rechercher des mises à jour"), delegate { Task.Run(delegate { return MisesAJour.Chercher(); }).ContinueWith(t => Alerte.Dire(t.Result ? Tr._("Windows cherche en arrière-plan") : Tr._("La recherche n’a pas pu partir"), t.Result ? Tr._("S’il trouve quelque chose, il le télécharge et te prévient.") : null)); });
        }

        // --- stockage ---
        static readonly Dictionary<string, long> poids = new Dictionary<string, long>(); static bool pese; static DateTime pesee;
        static void VivreStockage()
        {
            if (pese || (DateTime.Now - pesee).TotalMinutes < 5) return; pese = true; var d = Lieux().ToList(); Task.Run(delegate { foreach (var x in d) { long n = Peser(x.Item2); lock (poids) poids[x.Item1] = n; Barre.Moi.Dispatcher.BeginInvoke(new Action(delegate { if (Preferences.Est("stockage")) Preferences.Revoir(); })); } pesee = DateTime.Now; pese = false; });
        }
        static IEnumerable<Tuple<string, string, string, string>> Lieux()
        {
            Func<Environment.SpecialFolder, string> f = Environment.GetFolderPath; yield return Tuple.Create(Tr._("Téléchargements"), Pont.DossierWindows, "dossier", "#0A7AFF"); yield return Tuple.Create(Tr._("Vidéos"), f(Environment.SpecialFolder.MyVideos), "lecture", "#FF2D55"); yield return Tuple.Create(Tr._("Images"), f(Environment.SpecialFolder.MyPictures), "photo", "#FF9500"); yield return Tuple.Create(Tr._("Documents"), f(Environment.SpecialFolder.MyDocuments), "texte", "#5856D6"); yield return Tuple.Create(Tr._("Musique"), f(Environment.SpecialFolder.MyMusic), "note", "#FF3B30"); yield return Tuple.Create(Tr._("Bureau"), f(Environment.SpecialFolder.DesktopDirectory), "bureau", "#32ADE6");
        }
        // Sans suivre les raccourcis de dossiers : rien n'est compte deux fois.
        static long Peser(string racine)
        {
            long n = 0; var p = new Stack<string>(); if (Directory.Exists(racine)) p.Push(racine); while (p.Count > 0) { try { var i = new DirectoryInfo(p.Pop()); foreach (var x in i.EnumerateFileSystemInfos()) { if ((x.Attributes & FileAttributes.ReparsePoint) != 0 && !((int)x.Attributes >= 0x400000)) { if (x is DirectoryInfo) continue; } var f = x as FileInfo; if (f != null) { if (((int)x.Attributes & 0x400000) == 0) n += f.Length; } else p.Push(x.FullName); } } catch (UnauthorizedAccessException) { } catch (IOException) { } } return n;
        }
        static string Gros(double o) { return o >= 1e12 ? (o / 1e12).ToString("0.0", Tr.C) + Tr._(" To") : o >= 1e9 ? (o / 1e9).ToString(o >= 1e10 ? "0" : "0.0", Tr.C) + Tr._(" Go") : Math.Round(o / 1e6) + Tr._(" Mo"); }
        [StructLayout(LayoutKind.Sequential, Pack = 8)] struct RESTES { public int Taille; public long Octets, Nombre; } [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHQueryRecycleBin(string r, ref RESTES i);
        static string Dit_(DriveInfo d) { return string.Format(Tr._("{0} utilisés sur {1}"), Gros(d.TotalSize - d.TotalFreeSpace), Gros(d.TotalSize)); }
        // Une barre en morceaux de couleur, et ce que chaque couleur veut dire.
        static FrameworkElement Etageres(DriveInfo d, List<Tuple<string, string, double>> l)
        {
            var s = new StackPanel { Margin = new Thickness(10, 0, 10, 12) }; var g = new Grid { Height = 20, Width = 460, Clip = new RectangleGeometry(new Rect(0, 0, 460, 20), 5, 5) }; g.Children.Add(new Rectangle { Fill = Ton.Piste }); var b = new StackPanel { Orientation = Orientation.Horizontal }; g.Children.Add(b); var w = new WrapPanel { Margin = new Thickness(0, 7, 0, 0) }; foreach (var x in l) { double n = 460 * x.Item3 / d.TotalSize; if (n < 1.5) continue; b.Children.Add(new Rectangle { Width = Math.Max(1, n - 1), Fill = Dessin.B(x.Item2), Margin = new Thickness(0, 0, 1, 0) }); var m = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 14, 3) }; m.Children.Add(new Ellipse { Width = 8, Height = 8, Fill = Dessin.B(x.Item2), Margin = new Thickness(0, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center }); m.Children.Add(new TextBlock { Text = x.Item1, FontSize = 11, Foreground = Ton.Gris }); w.Children.Add(m); } s.Children.Add(g); s.Children.Add(w); return s;
        }
        static IEnumerable<Bloc> Stockage()
        {
            string sys = System.IO.Path.GetPathRoot(Environment.SystemDirectory); double ap = installees == null ? 0 : installees.Sum(x => x.Poids); foreach (var x in DriveInfo.GetDrives().Where(k => k.DriveType == DriveType.Fixed && k.IsReady).OrderBy(k => k.Name != sys)) { var d = x; double pris = d.TotalSize - d.TotalFreeSpace; var l = new List<Tuple<string, string, double>>(); if (d.Name == sys) { l.Add(Tuple.Create(Tr._("Applications"), "#FF3B30", ap)); lock (poids) foreach (var o in Lieux()) { long n; if (poids.TryGetValue(o.Item1, out n) && o.Item2.StartsWith(sys, StringComparison.OrdinalIgnoreCase)) l.Add(Tuple.Create(o.Item1, o.Item4 == "#FF3B30" ? "#AF52DE" : o.Item4, (double)n)); } l = l.OrderByDescending(o => o.Item3).ToList(); l.Add(Tuple.Create(Tr._("Système et autres"), "#8E8E93", Math.Max(0, pris - l.Sum(o => o.Item3)))); } else l.Add(Tuple.Create(Tr._("Utilisé"), "#0A7AFF", pris)); yield return B(null, new Rang { Nom = Tr._("Disque ") + d.Name.TrimEnd('\\') + (string.IsNullOrEmpty(d.VolumeLabel) ? "" : " – " + d.VolumeLabel), Droite = delegate { return Mot(Dit_(d), true); }, Dessous = delegate { return Etageres(d, l); } }.Avec("place libre")); }
            var c = new RESTES(); c.Taille = Marshal.SizeOf(typeof(RESTES)); bool ok = SHQueryRecycleBin(null, ref c) == 0; var a = Aller("applis"); a.Droite = delegate { return Mot(installees == null ? "…" : Gros(ap), true); }; yield return B(null, new[] { a.Avec("desinstaller programme enlever") }.Concat(Lieux().Select(x => { long n; bool vu; lock (poids) vu = poids.TryGetValue(x.Item1, out n); return new Rang { Nom = x.Item1, Signe = x.Item3, Couleur = x.Item4, Droite = delegate { return Cote_(Mot(vu ? Gros(n) : "…", true), Pilule(Tr._("Ouvrir"), false, delegate { Barre.Ouvrir(x.Item2); })); } }; })).Concat(new[] { new Rang { Nom = Tr._("Corbeille"), Signe = "poubelle", Couleur = "#8E8E93", Droite = delegate { var m = Mot(!ok ? "–" : c.Nombre == 0 ? Tr._("Vide") : Gros(c.Octets), true); return ok && c.Nombre > 0 ? Cote_(m, Pilule(Tr._("Vider…"), false, Poubelle.Vider)) : m; } } }).ToArray());
        }

        // --- les applications installees ---
        class Installee { public string Nom, Retrait, Image, Version; public double Poids; public bool Systeme; public ImageSource Vue; } static List<Installee> installees; static bool compte; static DateTime comptees; static string cherchee = "";
        static void VivreApplis() { if (compte || installees != null && (DateTime.Now - comptees).TotalSeconds < 60) return; compte = true; Task.Run(delegate { return Compter(); }).ContinueWith(t => Barre.Moi.Dispatcher.BeginInvoke(new Action(delegate { compte = false; comptees = DateTime.Now; if (t.IsFaulted) { Journal.Noter("applis", t.Exception.InnerException); return; } bool autre = installees == null || installees.Count != t.Result.Count; installees = t.Result; if (autre && Preferences.Est("applis")) Preferences.Revoir(); }))); }
        static List<Installee> Compter()
        {
            var r = new List<Installee>(); foreach (var o in new[] { Tuple.Create(RegistryHive.LocalMachine, RegistryView.Registry64), Tuple.Create(RegistryHive.LocalMachine, RegistryView.Registry32), Tuple.Create(RegistryHive.CurrentUser, RegistryView.Default) })
                using (var b = RegistryKey.OpenBaseKey(o.Item1, o.Item2)) using (var k = b.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall"))
                {
                    if (k == null) continue; foreach (var n in k.GetSubKeyNames()) using (var s = k.OpenSubKey(n))
                        {
                            if (s == null) continue; string nom = s.GetValue("DisplayName") as string, u = s.GetValue("UninstallString") as string; if (string.IsNullOrWhiteSpace(nom) || string.IsNullOrWhiteSpace(u) || Convert.ToString(s.GetValue("SystemComponent")) == "1" || s.GetValue("ParentKeyName") != null || r.Any(x => x.Nom == nom)) continue; if (n.StartsWith("{") && Convert.ToString(s.GetValue("WindowsInstaller")) == "1") u = "msiexec.exe /x " + n; object p = s.GetValue("EstimatedSize"); string im = (s.GetValue("DisplayIcon") as string ?? "").Trim('"'); int v = im.LastIndexOf(','); if (v > 2) im = im.Substring(0, v).Trim('"'); r.Add(new Installee { Nom = nom.Trim(), Retrait = u, Version = s.GetValue("DisplayVersion") as string, Poids = p is int ? (int)p * 1024.0 : 0, Image = im });
                        }
                }
            foreach (var a in r) try { if (a.Image.Length > 3 && File.Exists(a.Image)) a.Vue = Processus.Image(a.Image); } catch (Exception) { } return r.OrderBy(x => x.Nom, StringComparer.CurrentCultureIgnoreCase).ToList();
        }
        static IEnumerable<Bloc> LesApplis()
        {
            if (installees == null) { yield return B(null, Texte(Tr._("Un instant…"))); yield break; }
            yield return Note(B(installees.Count + Tr._(" applications"), installees.Select(x => new Rang { Nom = x.Nom, Aide = x.Poids > 0 ? Gros(x.Poids) : null, Signe = x.Vue == null ? "grille" : null, Couleur = "#8E8E93", Image = x.Vue, Droite = delegate { return Pilule(Tr._("Désinstaller…"), false, delegate { Alerte.Demander(string.Format(Tr._("Désinstaller « {0} » ?"), x.Nom), Tr._("Son programme de retrait va s’ouvrir."), "poubelle", Tr._("Désinstaller"), true, delegate { Retirer(x); }); }); } }).ToArray()), Tr._("Désinstaller ouvre le programme de retrait de l’application, celui de son éditeur. Tes documents ne sont pas touchés."));
        }
        static void Retirer(Installee x)
        {
            string f = x.Retrait.Trim(), a = ""; if (f.StartsWith("\"")) { int i = f.IndexOf('"', 1); if (i > 0) { a = f.Substring(i + 1).Trim(); f = f.Substring(1, i - 1); } } else { int i = f.IndexOf(".exe", StringComparison.OrdinalIgnoreCase); if (i > 0) { a = f.Substring(i + 4).Trim(); f = f.Substring(0, i + 4); } }
            try { Process.Start(new ProcessStartInfo(f, a) { UseShellExecute = true }); installees = null; } catch (System.ComponentModel.Win32Exception e) { if (e.NativeErrorCode != 1223) Alerte.Dire(Tr._("Le programme de retrait ne s’ouvre pas"), e.Message); }
        }

        // --- ce qui s'ouvre tout seul ---
        class Depart { public string Nom, Cle, Ou, Chemin; public bool Oui, Pc; }
        static readonly string Approuve = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";
        static List<Depart> Departs()
        {
            var r = new List<Depart>(); Action<RegistryKey, string, string, bool> lire = (b, chemin, ou, pc) => { using (b) using (var k = b.OpenSubKey(chemin)) { if (k == null) return; foreach (var n in k.GetValueNames()) { string c = Convert.ToString(k.GetValue(n)); if (n == "" || c == "") continue; r.Add(new Depart { Cle = n, Ou = ou, Pc = pc, Nom = Clair(n, c), Chemin = Fichier(c), Oui = Permis(b, ou, n) }); } } };
            lire(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Run", "Run", false); lire(RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64), @"Software\Microsoft\Windows\CurrentVersion\Run", "Run", true); lire(RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64), @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", "Run32", true);
            string d = Environment.GetFolderPath(Environment.SpecialFolder.Startup); if (Directory.Exists(d)) foreach (var f in Directory.GetFiles(d)) if (!f.EndsWith("desktop.ini", StringComparison.OrdinalIgnoreCase)) r.Add(new Depart { Cle = System.IO.Path.GetFileName(f), Ou = "StartupFolder", Nom = System.IO.Path.GetFileNameWithoutExtension(f), Chemin = f, Oui = Permis(Registry.CurrentUser, "StartupFolder", System.IO.Path.GetFileName(f)) }); r.RemoveAll(x => x.Chemin != null && x.Chemin.EndsWith("GlowUp.exe", StringComparison.OrdinalIgnoreCase)); return r.OrderByDescending(x => x.Oui).ThenBy(x => x.Nom, StringComparer.CurrentCultureIgnoreCase).ToList();
        }
        static bool Permis(RegistryKey b, string ou, string n) { using (var k = b.OpenSubKey(Approuve + ou)) { var v = k == null ? null : k.GetValue(n) as byte[]; return v == null || v.Length == 0 || (v[0] & 1) == 0; } }
        static string Fichier(string c) { c = Environment.ExpandEnvironmentVariables(c.Trim()); if (c.StartsWith("\"")) { int i = c.IndexOf('"', 1); return i > 0 ? c.Substring(1, i - 1) : c.Trim('"'); } int j = c.IndexOf(".exe", StringComparison.OrdinalIgnoreCase); return j > 0 ? c.Substring(0, j + 4) : c; }
        static string Clair(string n, string c) { try { string f = Fichier(c); if (File.Exists(f)) { string d = FileVersionInfo.GetVersionInfo(f).FileDescription; if (!string.IsNullOrWhiteSpace(d) && d.Length < 44) return d.Trim(); } } catch (Exception) { } return System.Text.RegularExpressions.Regex.Replace(n, "_[0-9A-Fa-f]{12,}$", ""); }
        static IEnumerable<Bloc> AuDepart()
        {
            var l = Departs(); if (l.Count == 0) { yield return B(null, Texte(Tr._("Rien ne s’ouvre tout seul."))); yield break; } Func<Depart, Rang> r = x => { ImageSource v = null; try { if (x.Chemin != null && File.Exists(x.Chemin)) v = Processus.Image(x.Chemin); } catch (Exception) { } return new Rang { Nom = x.Nom, Image = v, Signe = v == null ? "grille" : null, Couleur = "#8E8E93" }; };
            var mien = l.Where(x => !x.Pc).ToList(); if (mien.Count > 0) yield return Sous(B(Tr._("Ouvrir avec la session"), mien.Select(x => { var k = r(x); k.Droite = Bascule_(delegate { return x.Oui; }, delegate(bool v) { Permettre(x, v); }); return k; }).ToArray()), Tr._("Ces éléments s’ouvrent automatiquement quand tu ouvres ta session."));
            var pc = l.Where(x => x.Pc).ToList(); if (pc.Count > 0) yield return Sous(B(Tr._("Pour tous les comptes"), pc.Select(x => { var k = r(x); k.Droite = delegate { return Mot(x.Oui ? Tr._("Activé") : Tr._("Désactivé"), true); }; return k; }).ToArray()), Tr._("Installés pour tout le PC : seul un compte administrateur peut les désactiver."));
        }
        // La meme marque que celle posee par Windows quand on coupe une application au demarrage : elle reste installee, et se rallume ici.
        static void Permettre(Depart x, bool oui) { try { using (var k = Registry.CurrentUser.CreateSubKey(Approuve + x.Ou)) { var v = new byte[12]; v[0] = (byte)(oui ? 2 : 3); if (!oui) BitConverter.GetBytes(DateTime.UtcNow.ToFileTimeUtc()).CopyTo(v, 4); k.SetValue(x.Cle, v, RegistryValueKind.Binary); } x.Oui = oui; } catch (Exception e) { Journal.Noter("demarrage", e.Message); } }

        // --- imprimantes, heure ---
        static List<string> imprimantes, scanners; static string imprimante; static bool imprime; static void VivreImprimantes() { if (imprime) return; imprime = true; Task.Run(delegate { return Tuple.Create(Imprimantes.Liste(), Imprimantes.Defaut(), scanners ?? Scanners()); }).ContinueWith(t => Barre.Moi.Dispatcher.BeginInvoke(new Action(delegate { imprime = false; if (t.IsFaulted) return; bool autre = imprimantes == null || !imprimantes.SequenceEqual(t.Result.Item1) || imprimante != t.Result.Item2; imprimantes = t.Result.Item1; imprimante = t.Result.Item2; scanners = t.Result.Item3; if (autre && Preferences.Est("imprimantes")) Preferences.Revoir(); }))); }
        // Les scanners branches, tels que Windows les connait.
        static List<string> Scanners() { var r = new List<string>(); try { var t = Type.GetTypeFromProgID("WIA.DeviceManager"); if (t == null) return r; dynamic m = Activator.CreateInstance(t); foreach (dynamic d in m.DeviceInfos) if ((int)d.Type == 1) { object k = "Name"; r.Add((string)d.Properties[ref k].Value); } } catch (Exception e) { Journal.Noter("scanners", e.Message); } return r; }
        static IEnumerable<Bloc> LesImprimantes()
        {
            if (imprimantes == null) { yield return B(null, Texte(Tr._("Un instant…"))); yield break; } if (imprimantes.Count > 0) yield return B(null, Menu(Tr._("Imprimante par défaut"), null, imprimantes.ToArray(), imprimantes.IndexOf(imprimante), delegate(int i) { Imprimantes.Choisir(imprimantes[i]); VivreImprimantes(); }));
            yield return Note(B(Tr._("Imprimantes"), imprimantes.Count == 0 ? new[] { Texte(Tr._("Aucune imprimante.")) } : imprimantes.Select(x => new Rang { Nom = x, Aide = x == imprimante ? Tr._("Par défaut") : null, Signe = "imprimante", Couleur = "#8E8E93" }).ToArray()), Tr._("Une imprimante branchée en USB s’ajoute toute seule. Une imprimante Wi-Fi s’ajoute avec l’application de sa marque.")); if (scanners != null && scanners.Count > 0) yield return B("Scanners", scanners.Select(x => new Rang { Nom = x, Signe = "imprimante", Couleur = "#8E8E93" }).ToArray());
        }
        // Le serveur qui met le PC a l'heure, ou rien si l'horloge est reglee a la main.
        static string Horloger { get { try { using (var b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)) using (var k = b.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\W32Time\Parameters")) return k == null || Convert.ToString(k.GetValue("Type")) == "NoSync" ? null : Convert.ToString(k.GetValue("NtpServer")).Split(',')[0]; } catch (Exception) { return null; } } }
        static IEnumerable<Bloc> LHeure()
        {
            var ici = TimeZoneInfo.Local; string h = Horloger; yield return B(null, Info(Tr._("Régler la date et l’heure automatiquement"), h == null ? Tr._("Désactivé") : Tr._("Activé")), h == null ? null : Info(Tr._("Source"), h), Info(Tr._("Date et heure"), Majuscule(DateTime.Now.ToString("d MMMM yyyy", Tr.C)) + Tr._(" à ") + DateTime.Now.ToString("t", Tr.C)));
            yield return B(null, R(Tr._("Fuseau horaire"), null, delegate { return Liste(Court(ici), delegate { return TimeZoneInfo.GetSystemTimeZones().GroupBy(z => z.BaseUtcOffset).Select(g => Article.Sous((g.Key < TimeSpan.Zero ? "UTC −" : "UTC +") + g.Key.ToString(@"hh\:mm"), delegate { return g.Select(z => Article.Choix(Court(z), z.Id == ici.Id, delegate { Decaler(z.Id); })); })); }); }));
        }
        static string Court(TimeZoneInfo z) { string n = z.DisplayName; int i = n.IndexOf(')'); n = i > 0 ? n.Substring(i + 1).Trim() : n; return n.Length > 40 ? n.Substring(0, 39) + "…" : n; }
        static void Decaler(string id) { try { using (var p = Process.Start(new ProcessStartInfo("tzutil.exe", "/s \"" + id + "\"") { UseShellExecute = false, CreateNoWindow = true })) p.WaitForExit(3000); TimeZoneInfo.ClearCachedData(); Barre.Heure(); } catch (Exception e) { Journal.Noter("heure", e.Message); } }

        // --- ta photo : une image a toi, gardee dans GlowUp ---
        static List<Tuple<string, ImageSource>> photos; static bool photosLit; static void VivrePhotos()
        {
            if (photosLit || photos != null) return; photosLit = true; Task.Run(delegate { var r = new List<Tuple<string, ImageSource>>(); try { var d = new DirectoryInfo(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)); var f = d.EnumerateFiles().Concat(d.EnumerateDirectories().Where(x => (x.Attributes & FileAttributes.Hidden) == 0).SelectMany(x => { try { return x.EnumerateFiles().Take(400).ToList(); } catch (UnauthorizedAccessException) { return new List<FileInfo>(); } })).Where(x => new[] { ".jpg", ".jpeg", ".png" }.Contains(x.Extension.ToLowerInvariant()) && x.Length < 3e7).OrderByDescending(x => x.LastWriteTime).Take(27); foreach (var x in f) try { r.Add(Tuple.Create(x.FullName, (ImageSource)Dessin.Redressee(x.FullName, 128))); } catch (Exception) { } } catch (IOException) { } catch (UnauthorizedAccessException) { } return r; }).ContinueWith(t => Barre.Moi.Dispatcher.BeginInvoke(new Action(delegate { photosLit = false; if (t.IsFaulted) return; photos = t.Result; if (Preferences.Est("photo")) Preferences.Revoir(); })));
        }
        static IEnumerable<Bloc> LaPhoto()
        {
            yield return Nu(delegate { var p = Preferences.Portrait(98); p.HorizontalAlignment = HorizontalAlignment.Center; p.Margin = new Thickness(0, 6, 0, 18); return p; }); if (Profil.PhotoChoisie) yield return B(null, Bouton(Tr._("Celle de ton compte Windows"), null, Tr._("La reprendre"), delegate { Profil.Prendre(null); }));
            if (photos == null) yield return B(Tr._("Tes images"), Texte(Tr._("Un instant…"))); else yield return Note(B(Tr._("Tes images"), photos.Count == 0 ? Texte(Tr._("Mets une photo dans ton dossier Images : elle apparaîtra ici.")) : new Rang { Dessous = delegate { var w = new WrapPanel { Margin = new Thickness(6, 8, 0, 8) }; foreach (var x in photos) { string f = x.Item1; var b = new Border { Width = 66, Height = 66, CornerRadius = new CornerRadius(33), Margin = new Thickness(4), Background = new ImageBrush(x.Item2) { Stretch = Stretch.UniformToFill } }; Ui.Grossir(b, b, 1.06); b.MouseLeftButtonUp += delegate { Profil.Prendre(f); }; w.Children.Add(b); } return w; } }), Tr._("Les dernières de ton dossier Images. La photo choisie est copiée dans GlowUp et ne sort pas du PC."));
        }

        // --- qui s'est servi du micro, et de la camera ---
        static IEnumerable<Bloc> Capteur(string quoi)
        {
            bool m = quoi == "microphone"; var l = Capteurs.Histoire(quoi).Take(16).ToList(); var b = B(null, l.Count == 0 ? new[] { Texte(m ? Tr._("Aucune app ne s’est servie du micro.") : Tr._("Aucune app ne s’est servie de la caméra.")) } : l.Select(x => { var v = Vue(x.Item1); return new Rang { Nom = x.Item1, Image = v, Signe = v == null ? "grille" : null, Couleur = "#8E8E93", Droite = delegate { return Mot(x.Item2 == DateTime.MaxValue ? Tr._("En ce moment") : Jour(x.Item2), true); } }; }).ToArray()); yield return m ? Note(b, Tr._("Pour couper le micro à toutes les apps d’un coup, appuie sur la touche micro du clavier.")) : b;
        }

        // --- le volume de chaque application ---
        static List<Sourdine.Canal> canaux; static string canauxVus; static bool canauxLit;
        static async void VivreCanaux() { if (canauxLit) return; canauxLit = true; try { var l = await Task.Run(delegate { return Sourdine.Canaux(); }); string s = string.Join("|", l.Select(c => c.Nom)); canaux = l; if (s != canauxVus) { canauxVus = s; Preferences.Revoir(); } } catch (Exception e) { Journal.Noter("volume", e.Message); } finally { canauxLit = false; } }
        static IEnumerable<Bloc> Melange()
        {
            if (canaux == null || canaux.Count == 0) yield break; yield return B(Tr._("Volume des applications"), canaux.Take(10).Select(c => { var v = Vue(c.Nom); return new Rang { Nom = c.Nom, Image = v, Signe = v == null ? "hp" : null, Couleur = "#8E8E93", Droite = delegate { return new Curseur(190, c.Volume, null) { Change = delegate(double k) { c.Volume = k; Sourdine.Doser(c, k); } }; } }; }).ToArray());
        }

        // --- l'historique du presse-papiers ---
        static bool Copies { get { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Clipboard")) return k != null && Convert.ToString(k.GetValue("EnableClipboardHistory")) == "1"; } set { using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Clipboard")) k.SetValue("EnableClipboardHistory", value ? 1 : 0, RegistryValueKind.DWord); } }
    }
}
