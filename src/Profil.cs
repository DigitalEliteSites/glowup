// GlowUp, le nom : celui que l'utilisateur a choisi, sous « bonjour » et sur l'ecran verrouille. Rien n'est pris dans Windows sans qu'il l'ait ecrit lui-meme.
// L'ecran verrouille appartient a Windows (heure, page du code) : GlowUp n'en choisit que l'image, avec la photo et le nom en bas comme sur un Mac. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Security.Principal;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace GlowUp
{
    static class Profil
    {
        public static string Nom { get { return Reglages.Texte("prenom", ""); } }
        public static Article Ligne { get { return Article.De(Nom == "" ? Tr._("Ton nom…") : Tr._("Ton nom : ") + Nom + "…", Demander); } }
        public static void Demander()
        {
            Saisie.Ouvrir(Tr._("Ton nom"), new[] { new Saisie.Champ { Nom = Tr._("À l’ouverture et sur l’écran verrouillé"), Valeur = Nom } }, delegate(string[] v) { string n = Regex.Replace(v[0], @"[\p{C}\s]+", " ").Trim(); if (n.Length > 24) return Tr._("24 lettres au plus"); Reglages.Ecrire("prenom", n); Barre.Assortir(); Preferences.Rhabiller(); return null; });
        }
        public static bool SurLeCode { get { return Nom != "" && Reglages.Texte("nomwindows", "") == Nom; } }
        public static IEnumerable<Article> Menu()
        {
            yield return Ligne; yield return Article.Bascule(Tr._("Nom et photo sur l’écran verrouillé"), "verrounom", Barre.Assortir); bool mis = SurLeCode; if (Nom != "" || mis) yield return Article.Choix(Tr._("Aussi sur la page du code de Windows…"), mis, delegate { PageDuCode(!mis); });
        }

        // --- la page du code : c'est le « nom complet » du compte Windows. Seul un administrateur le change : Windows demande le code lui-meme, GlowUp ne le voit jamais. Le dossier et le compte gardent leur nom. ---
        static readonly Regex sur = new Regex(@"^[\p{L}\p{Nd}][\p{L}\p{Nd} .'_-]{0,23}$");
        static string Complet() { using (var r = new ManagementObjectSearcher("SELECT FullName FROM Win32_UserAccount WHERE LocalAccount=TRUE AND SID='" + WindowsIdentity.GetCurrent().User.Value + "'")) foreach (ManagementObject o in r.Get()) using (o) return o["FullName"] as string ?? ""; return null; }
        public static void PageDuCode(bool mettre)
        {
            string n = mettre ? Nom : Reglages.Texte("nomavant", ""); if (n != "" && !sur.IsMatch(n)) { Alerte.Dire(Tr._("Ce nom ne convient pas"), Tr._("Pour la page du code, Windows n’accepte que des lettres, des chiffres et des espaces.")); return; }
            var mere = new Window { WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = false, Width = 1, Height = 1, Left = SystemParameters.PrimaryScreenWidth / 2, Top = SystemParameters.PrimaryScreenHeight / 2, Title = "GlowUp - accord" }; Ui.Devant(mere); IntPtr h = new WindowInteropHelper(mere).Handle; // la demande de Windows sort devant, pas dans la barre des taches
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string avant = Complet(); if (avant == null) return; if (mettre && Reglages.Texte("nomavant", null) == null) Reglages.Ecrire("nomavant", avant);
                    var i = new ProcessStartInfo(System.IO.Path.Combine(Environment.SystemDirectory, "net.exe"), "user \"" + Environment.UserName + "\" /fullname:\"" + n + "\"") { UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden, ErrorDialog = true, ErrorDialogParentHandle = h }; using (var p = Process.Start(i)) if (p != null) p.WaitForExit(60000);
                    if (Complet() == n) Reglages.Ecrire("nomwindows", mettre ? n : ""); mere.Dispatcher.BeginInvoke(new Action(Preferences.Revoir));
                }
                catch (System.ComponentModel.Win32Exception e) { if (e.NativeErrorCode != 1223) Journal.Noter("profil", e.Message); } catch (Exception e) { Journal.Noter("profil", e); } finally { mere.Dispatcher.BeginInvoke(new Action(mere.Close)); }
            });
        }

        // --- l'image de l'ecran verrouille ---
        public static string Signature { get { return Reglages.Lire("verrounom") ? Nom : ""; } }
        // La photo du compte Windows, s'il en a une ; sinon l'initiale.
        public static string PhotoChoisie_ { get { string f = Reglages.Texte("photo", ""); if (f == "") return null; f = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "perso", f); return File.Exists(f) ? f : null; } } public static bool PhotoChoisie { get { return PhotoChoisie_ != null; } }
        // Une image a lui : une petite copie carree dans GlowUp. null : celle du compte Windows revient. Un nom neuf a chaque fois, l'ancien fichier peut etre encore tenu.
        public static async void Prendre(string f)
        {
            try
            {
                string vieux = PhotoChoisie_; if (f == null) Reglages.Ecrire("photo", ""); else
                {
                    string n = "photo-" + DateTime.Now.ToString("yyMMddHHmmss") + ".png"; await Task.Run(delegate { string d = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "perso"); Directory.CreateDirectory(d); var b = Dessin.Redressee(f, 640); int c = Math.Min(b.PixelWidth, b.PixelHeight); var r = new CroppedBitmap(b, new Int32Rect((b.PixelWidth - c) / 2, (b.PixelHeight - c) / 3, c, c)); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var s = File.Create(System.IO.Path.Combine(d, n))) e.Save(s); }); Reglages.Ecrire("photo", n);
                }
                if (vieux != null) try { File.Delete(vieux); } catch (IOException) { } Barre.Assortir(); Preferences.Rhabiller();
            }
            catch (Exception e) { Journal.Noter("photo", e.Message); }
        }
        public static string Photo { get { if (PhotoChoisie) return PhotoChoisie_; try { using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\AccountPicture\Users\" + WindowsIdentity.GetCurrent().User.Value)) { string f = k == null ? null : k.GetValue("Image448") as string; return f != null && File.Exists(f) ? f : null; } } catch (Exception) { return null; } } }
        public static Task<string> Image(string fond, string etat)
        {
            var t = new TaskCompletionSource<string>(); if (Signature == "" && etat == "") { t.SetResult(fond); return t.Task; } var e = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
            var f = new Thread(delegate() { try { string d = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "perso"); Directory.CreateDirectory(d); string d2 = System.IO.Path.Combine(d, "verrou-2.png"); d = System.IO.Path.Combine(d, "verrou.png"); var im = Dessin.Rendu(Dessiner(fond, Signature, Photo, etat, e.Width, e.Height), e.Width, e.Height); try { Dessin.Png(im, d); } catch (IOException) { Dessin.Png(im, d2); d = d2; } /* Windows tient encore l'ancienne image */ t.SetResult(d); } catch (Exception x) { Journal.Noter("verrou", x); t.TrySetResult(null); } }) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "verrou" }; f.SetApartmentState(ApartmentState.STA); f.Start(); return t.Task;
        }
        // En haut a droite, comme sur un Mac : la charge, la pile et le Wi-Fi. « 82|0|1 » : pour cent, sur secteur, relie. L'image est figee : la barre la refait quand la charge bouge et au moment de verrouiller.
        static string pose; public static string Etat(bool juste)
        {
            if (!Reglages.Lire("verrouetat")) return pose = ""; var w = System.Windows.Forms.SystemInformation.PowerStatus; int n = (w.BatteryChargeStatus & System.Windows.Forms.BatteryChargeStatus.NoSystemBattery) != 0 ? -1 : Math.Max(0, Math.Min(100, (int)Math.Round(w.BatteryLifePercent * 100))); string s = w.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Online ? "1" : "0", r = Reseau.Present ? "1" : "0";
            if (!juste && !string.IsNullOrEmpty(pose)) { var v = pose.Split('|'); if (v[1] == s && v[2] == r && Math.Abs(int.Parse(v[0]) - n) < 5) return pose; } return pose = n + "|" + s + "|" + r;
        }
        static FrameworkElement Haut(string etat, double k)
        {
            var v = etat.Split('|'); int n = int.Parse(v[0]); var p = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Height = 20 * k, Margin = new Thickness(0, 10 * k, 18 * k, 0) };
            if (n >= 0) { var t = Mot(Tr.Pour(n), 13 * k, FontWeights.SemiBold, 1); t.Margin = new Thickness(0, 0, 6 * k, 0); p.Children.Add(t); var q = new Grid(); q.Children.Add(Encoche.Pile(n, v[1] == "1")); if (v[1] == "1") q.Children.Add(new Sym("eclair", 10, Brushes.White) { Margin = new Thickness(6, 0, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center }); p.Children.Add(new Viewbox { Height = 13 * k, Child = q }); }
            p.Children.Add(new Sym("wifi", 18 * k, Brushes.White) { Opacity = v[2] == "1" ? 1 : .35, Margin = new Thickness(13 * k, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }); return p;
        }
        // L'heure est dessinee par Windows en haut, au centre : ici, le coin et le bas.
        public static FrameworkElement Dessiner(string fond, string nom, string photo, string etat, int l, int h)
        {
            double k = h / 768.0; var g = new Grid { Width = l, Height = h, Background = Brushes.Black }; var i = new Image { Source = Dessin.Decoder(fond, l), Stretch = Stretch.UniformToFill }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); g.Children.Add(i); if (etat != "") { g.Children.Add(new Rectangle { Height = 120 * k, VerticalAlignment = VerticalAlignment.Top, Fill = new LinearGradientBrush(Dessin.C("#4D000000"), Dessin.C("#00000000"), 90) }); g.Children.Add(Haut(etat, k)); } if (nom == "") return g; g.Children.Add(new Rectangle { Height = 330 * k, VerticalAlignment = VerticalAlignment.Bottom, Fill = new LinearGradientBrush(Dessin.C("#00000000"), Dessin.C("#73000000"), 90) });
            var p = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 62 * k) }; Brush b = new LinearGradientBrush(Dessin.C("#A9B4C8"), Dessin.C("#6B778F"), 90); if (photo != null) b = new ImageBrush(Dessin.Decoder(photo, (int)(140 * k))) { Stretch = Stretch.UniformToFill }; RenderOptions.SetBitmapScalingMode(b, BitmapScalingMode.HighQuality);
            var r = new Grid { Width = 68 * k, Height = 68 * k }; r.Children.Add(new Ellipse { Fill = b }); if (photo == null) r.Children.Add(Mot(nom.Substring(0, 1).ToUpper(), 30 * k, FontWeights.Medium, 1)); r.Children.Add(new Ellipse { Stroke = Dessin.B("#40FFFFFF"), StrokeThickness = k }); p.Children.Add(r);
            var n = Mot(nom, 18 * k, FontWeights.SemiBold, 1); n.Margin = new Thickness(0, 11 * k, 0, 0); p.Children.Add(n); var a = Mot(Tr._("Appuie sur une touche pour ouvrir"), 12.5 * k, FontWeights.Normal, .74); a.Margin = new Thickness(0, 5 * k, 0, 0); p.Children.Add(a); g.Children.Add(p); return g;
        }
        static TextBlock Mot(string t, double c, FontWeight f, double o) { return new TextBlock { Text = t, FontSize = c, FontWeight = f, FontFamily = Police.Titre, Foreground = Brushes.White, Opacity = o, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; }

        // « Anecdotes et astuces » de Windows par-dessus l'image : coupees tant que GlowUp assortit l'ecran verrouille, remises comme avant ensuite.
        const string Contenu = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager"; static readonly string[] astuces = { "RotatingLockScreenOverlayEnabled", "SubscribedContent-338387Enabled" };
        public static void Astuces(bool rendre)
        {
            using (var k = Registry.CurrentUser.OpenSubKey(Contenu, true))
            {
                if (k == null) return; string s = Reglages.Texte("astuces", ""); if (!rendre) { if (s != "") return; Reglages.Ecrire("astuces", string.Join(",", Array.ConvertAll(astuces, n => Convert.ToString(k.GetValue(n, "-"))))); foreach (var n in astuces) k.SetValue(n, 0, RegistryValueKind.DWord); return; }
                if (s == "") return; var v = s.Split(','); for (int i = 0; i < astuces.Length && i < v.Length; i++) { int x; if (int.TryParse(v[i], out x)) k.SetValue(astuces[i], x, RegistryValueKind.DWord); else k.DeleteValue(astuces[i], false); } Reglages.Ecrire("astuces", "");
            }
        }
    }
}
