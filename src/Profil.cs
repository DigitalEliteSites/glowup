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
using System.Windows.Shapes;
using Microsoft.Win32;

namespace GlowUp
{
    static class Profil
    {
        public static string Nom { get { return Reglages.Texte("prenom", ""); } }
        public static Article Ligne { get { return Article.De(Nom == "" ? Tr._("Ton nom…") : Tr._("Ton nom : ") + Nom + "…", Demander); } }
        static void Demander()
        {
            Saisie.Ouvrir(Tr._("Ton nom"), new[] { new Saisie.Champ { Nom = Tr._("À l’ouverture et sur l’écran verrouillé"), Valeur = Nom } }, delegate(string[] v) { string n = Regex.Replace(v[0], @"[\p{C}\s]+", " ").Trim(); if (n.Length > 24) return Tr._("24 lettres au plus"); Reglages.Ecrire("prenom", n); Barre.Assortir(); return null; });
        }
        public static IEnumerable<Article> Menu()
        {
            yield return Ligne; yield return Article.Bascule(Tr._("Nom et photo sur l’écran verrouillé"), "verrounom", Barre.Assortir); bool mis = Nom != "" && Reglages.Texte("nomwindows", "") == Nom; if (Nom != "" || mis) yield return Article.Choix(Tr._("Aussi sur la page du code de Windows…"), mis, delegate { PageDuCode(!mis); });
        }

        // --- la page du code : c'est le « nom complet » du compte Windows. Seul un administrateur le change : Windows demande le code lui-meme, GlowUp ne le voit jamais. Le dossier et le compte gardent leur nom. ---
        static readonly Regex sur = new Regex(@"^[\p{L}\p{Nd}][\p{L}\p{Nd} .'_-]{0,23}$");
        static string Complet() { using (var r = new ManagementObjectSearcher("SELECT FullName FROM Win32_UserAccount WHERE LocalAccount=TRUE AND SID='" + WindowsIdentity.GetCurrent().User.Value + "'")) foreach (ManagementObject o in r.Get()) using (o) return o["FullName"] as string ?? ""; return null; }
        static void PageDuCode(bool mettre)
        {
            string n = mettre ? Nom : Reglages.Texte("nomavant", ""); if (n != "" && !sur.IsMatch(n)) { MessageBox.Show(Tr._("Pour la page du code, Windows n’accepte que des lettres, des chiffres et des espaces."), "GlowUp"); return; }
            var mere = new Window { WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = false, Width = 1, Height = 1, Left = SystemParameters.PrimaryScreenWidth / 2, Top = SystemParameters.PrimaryScreenHeight / 2, Title = "GlowUp - accord" }; Ui.Devant(mere); IntPtr h = new WindowInteropHelper(mere).Handle; // la demande de Windows sort devant, pas dans la barre des taches
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string avant = Complet(); if (avant == null) return; if (mettre && Reglages.Texte("nomavant", null) == null) Reglages.Ecrire("nomavant", avant);
                    var i = new ProcessStartInfo(System.IO.Path.Combine(Environment.SystemDirectory, "net.exe"), "user \"" + Environment.UserName + "\" /fullname:\"" + n + "\"") { UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden, ErrorDialog = true, ErrorDialogParentHandle = h }; using (var p = Process.Start(i)) if (p != null) p.WaitForExit(60000);
                    if (Complet() == n) Reglages.Ecrire("nomwindows", mettre ? n : "");
                }
                catch (System.ComponentModel.Win32Exception e) { if (e.NativeErrorCode != 1223) Journal.Noter("profil", e.Message); } catch (Exception e) { Journal.Noter("profil", e); } finally { mere.Dispatcher.BeginInvoke(new Action(mere.Close)); }
            });
        }

        // --- l'image de l'ecran verrouille ---
        public static string Signature { get { return Reglages.Lire("verrounom") ? Nom : ""; } }
        // La photo du compte Windows, s'il en a une ; sinon l'initiale.
        public static string Photo { get { try { using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\AccountPicture\Users\" + WindowsIdentity.GetCurrent().User.Value)) { string f = k == null ? null : k.GetValue("Image448") as string; return f != null && File.Exists(f) ? f : null; } } catch (Exception) { return null; } } }
        public static Task<string> Image(string fond)
        {
            var t = new TaskCompletionSource<string>(); if (Signature == "") { t.SetResult(fond); return t.Task; } var e = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
            var f = new Thread(delegate() { try { string d = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "perso"); Directory.CreateDirectory(d); d = System.IO.Path.Combine(d, "verrou.png"); Dessin.Png(Dessin.Rendu(Dessiner(fond, Signature, Photo, e.Width, e.Height), e.Width, e.Height), d); t.SetResult(d); } catch (Exception x) { Journal.Noter("verrou", x); t.TrySetResult(fond); } }) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "verrou" }; f.SetApartmentState(ApartmentState.STA); f.Start(); return t.Task;
        }
        // L'heure est dessinee par Windows en haut, au centre : ici, seulement le bas.
        public static FrameworkElement Dessiner(string fond, string nom, string photo, int l, int h)
        {
            double k = h / 768.0; var g = new Grid { Width = l, Height = h, Background = Brushes.Black }; var i = new Image { Source = Dessin.Decoder(fond, l), Stretch = Stretch.UniformToFill }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); g.Children.Add(i); g.Children.Add(new Rectangle { Height = 330 * k, VerticalAlignment = VerticalAlignment.Bottom, Fill = new LinearGradientBrush(Dessin.C("#00000000"), Dessin.C("#73000000"), 90) });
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
