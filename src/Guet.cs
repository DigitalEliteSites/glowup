// GlowUp, guet : Windows previent lui-meme quand le mode sombre, la camera ou le micro change. Rien n'est relu en boucle. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace GlowUp
{
    // Camera et micro : Windows note dans le registre quelle application s'en sert en ce moment (heure de fin a zero). Lecture seule.
    static class Capteurs
    {
        public static string Racine = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\";
        public static volatile string Camera, Micro; // nom de l'application, null si personne
        public static event Action Change;
        static volatile bool nous; static readonly object un = new object(); // notre propre micro : Windows ne le note pas toujours, alors on le dit nous-memes, a l'instant ou il s'ouvre et se ferme
        public static void Soi(bool oui) { if (nous == oui) return; nous = oui; try { Relire(); } catch (Exception e) { Journal.Noter("guet", e); } }
        public static void Relire() { lock (un) Relire_(); }
        static void Relire_()
        {
            string c = Qui("webcam"), m = Qui("microphone") ?? (nous ? "GlowUp" : null); if (c == Camera && m == Micro) return; Camera = c; Micro = m; var f = Change; if (f != null) f();
        }
        // Qui s'en est servi, et quand ; DateTime.MaxValue : en ce moment.
        public static List<Tuple<string, DateTime>> Histoire(string quoi)
        {
            var r = new List<Tuple<string, DateTime>>(); foreach (var chemin in new[] { Racine + quoi, Racine + quoi + @"\NonPackaged" }) using (var k = Registry.CurrentUser.OpenSubKey(chemin))
                {
                    if (k == null) continue; foreach (var n in k.GetSubKeyNames()) using (var s = k.OpenSubKey(n))
                        {
                            object v = s == null ? null : s.GetValue("LastUsedTimeStop"); if (!(v is long)) continue; string f = n.Replace('#', '\\'), nom = null; if (f.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) { try { if (System.IO.File.Exists(f)) nom = System.Diagnostics.FileVersionInfo.GetVersionInfo(f).FileDescription; } catch (Exception) { } if (string.IsNullOrWhiteSpace(nom)) nom = System.IO.Path.GetFileNameWithoutExtension(f); } else { var a = Applis.Liste.FirstOrDefault(x => x.Id != null && x.Id.StartsWith(n + "!", StringComparison.OrdinalIgnoreCase)); nom = a != null ? a.Nom : n.Split('_')[0].Split('.').Last(); }
                            r.Add(Tuple.Create(nom.Trim(), (long)v == 0 ? DateTime.MaxValue : DateTime.FromFileTime((long)v)));
                        }
                }
            return r.GroupBy(x => x.Item1).Select(g => g.OrderByDescending(x => x.Item2).First()).OrderByDescending(x => x.Item2).ToList();
        }
        static string Qui(string quoi)
        {
            foreach (var chemin in new[] { Racine + quoi, Racine + quoi + @"\NonPackaged" })
                using (var k = Registry.CurrentUser.OpenSubKey(chemin))
                {
                    if (k == null) continue;
                    foreach (var n in k.GetSubKeyNames()) using (var s = k.OpenSubKey(n))
                        {
                            object v = s == null ? null : s.GetValue("LastUsedTimeStop"); if (!(v is long) || (long)v != 0) continue;
                            string f = n.Split('#').Last(); if (f.Equals("GlowUp.exe", StringComparison.OrdinalIgnoreCase)) continue; return f.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? System.IO.Path.GetFileNameWithoutExtension(f) : f.Split('_')[0].Split('.').Last();
                        }
                }
            return null;
        }
    }

    // Reseau : l'etat est long a lire (70 ms). Il est donc lu a part, une fois au depart puis quand Windows annonce un changement.
    static class Reseau
    {
        public static volatile bool Present = true; public static event Action Change; static Timer bientot;
        public static void Suivre()
        {
            bientot = new Timer(delegate { try { bool p = NetworkInterface.GetIsNetworkAvailable(); if (p == Present) return; Present = p; var f = Change; if (f != null) f(); } catch (NetworkInformationException e) { Journal.Noter("reseau", e.Message); } }, null, 0, Timeout.Infinite);
            NetworkChange.NetworkAvailabilityChanged += delegate { bientot.Change(300, Timeout.Infinite); }; NetworkChange.NetworkAddressChanged += delegate { bientot.Change(600, Timeout.Infinite); };
        }
    }

    static class Guet
    {
        [DllImport("advapi32.dll")] static extern int RegNotifyChangeKeyValue(SafeRegistryHandle k, bool sous, int quoi, SafeWaitHandle e, bool asynchrone);
        static int lance;
        public static void Lancer()
        {
            if (Interlocked.Exchange(ref lance, 1) == 1) return; Capteurs.Relire(); Reseau.Suivre();
            new Thread(Veiller) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "guet" }.Start();
        }
        static void Veiller()
        {
            try
            {
                var noms = new[] { Materiel.Cle, Capteurs.Racine + "webcam", Capteurs.Racine + "microphone" };
                var cles = new RegistryKey[noms.Length]; var ev = noms.Select(n => new AutoResetEvent(false)).ToArray();
                for (int i = 0; i < cles.Length; i++) Armer(noms[i], ref cles[i], ev[i]);
                while (true)
                {
                    // Une cle absente (camera jamais servie) ou effacee est cherchee de nouveau toutes les 30 secondes.
                    int i = WaitHandle.WaitAny(ev, cles.All(c => c != null) ? Timeout.Infinite : 30000); if (i == WaitHandle.WaitTimeout) { for (int k = 0; k < cles.Length; k++) if (cles[k] == null && Armer(noms[k], ref cles[k], ev[k])) ev[k].Set(); continue; }
                    Armer(noms[i], ref cles[i], ev[i]); // re-arme avant de lire : un changement pendant la lecture n'est pas perdu
                    try { if (i > 0) Capteurs.Relire(); else { Thread.Sleep(80); var a = Application.Current; if (a != null) a.Dispatcher.BeginInvoke(new Action(Habits.Observer)); } } catch (Exception e) { Journal.Noter("guet", e); }
                }
            }
            catch (Exception e) { Journal.Noter("guet", e); }
        }
        static bool Armer(string nom, ref RegistryKey k, AutoResetEvent e)
        {
            for (int essai = 0; essai < 2; essai++) { if (k == null) k = Registry.CurrentUser.OpenSubKey(nom); if (k == null) return false; if (RegNotifyChangeKeyValue(k.Handle, true, 5, e.SafeWaitHandle, true) == 0) return true; k.Dispose(); k = null; } return false;
        }
    }
}
