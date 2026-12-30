// GlowUp, les telephones relies. Chacun recoit sa propre cle apres un oui donne sur le PC, et cette cle ne marche que depuis ses cartes Wi-Fi : une adresse volee ou photographiee ne sert a rien. C# 5.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;

namespace GlowUp
{
    class Appareil { public string Cle, Genre = "iPhone"; public List<string> Cartes = new List<string>(); public DateTime Vu; public bool Raccourci; }
    // Un telephone qui demande a entrer : le meme nombre s'affiche des deux cotes. Dit reste vide tant que personne n'a repondu.
    class Toque { public string Id, Genre, Carte, Cle; public int Nombre, Quand = Environment.TickCount; public Appareil Pour; public bool? Dit; }

    static class Telephones
    {
        const string Clef = "iphoneappareils"; const int Patience = 120000, Memoire = 12;
        static readonly object verrou = new object(); static List<Appareil> liste; static Toque demande;

        static List<Appareil> L // toujours sous le verrou
        {
            get
            {
                if (liste != null) return liste; liste = new List<Appareil>(); foreach (var x in Reglages.Texte(Clef, "").Split('|')) { var p = x.Split('~'); long t; if (p.Length < 5 || p[0].Length != 26 || !long.TryParse(p[3], out t)) continue; liste.Add(new Appareil { Cle = p[0], Genre = p[1], Cartes = p[2].Split(',').Where(c => c.Length > 0).ToList(), Vu = new DateTime(t), Raccourci = p[4] == "1" }); }
                // Avant, une seule cle servait a tous : le telephone deja relie garde la sienne, et sa carte est retenue a son prochain passage.
                string avant = Reglages.Texte("iphonecode", ""); if (avant.Length == 26) { if (liste.Count == 0 && Reglages.Lire("iphonevu", false)) { liste.Add(new Appareil { Cle = avant }); Garder(); } Reglages.Ecrire("iphonecode", ""); } return liste;
            }
        }
        public static bool Essai; // essais : rien n'est ecrit dans les reglages
        static void Garder() { Action<string, string> ecrire = Essai ? new Action<string, string>(Reglages.Provisoire) : Reglages.Ecrire; ecrire(Clef, string.Join("|", liste.Select(a => a.Cle + "~" + a.Genre + "~" + string.Join(",", a.Cartes) + "~" + a.Vu.Ticks + "~" + (a.Raccourci ? "1" : "0")))); }

        public static List<Appareil> Tous { get { lock (verrou) return L.OrderByDescending(a => a.Vu).ToList(); } }
        public static bool Un { get { lock (verrou) return L.Count > 0; } }
        public static Appareil Trouver(string cle) { Appareil r = null; lock (verrou) foreach (var a in L) if (Pont.Pareil(a.Cle, cle)) r = a; return r; }
        public static Appareil Par(string carte) { lock (verrou) return carte.StartsWith("ip") ? null : L.Where(a => a.Cartes.Contains(carte)).OrderByDescending(a => a.Vu).FirstOrDefault(); }
        public static bool Encore(Appareil a) { lock (verrou) return L.Contains(a); }
        public static bool Connue(string carte) { lock (verrou) return L.Any(a => a.Cartes.Contains(carte)); }
        public static bool Admis(Appareil a, string carte) { lock (verrou) { if (a.Cartes.Count == 0) { a.Cartes.Add(carte); Garder(); return true; } return a.Cartes.Contains(carte); } }
        // Rend vrai quand il y a du neuf a montrer. L'heure n'est ecrite sur le disque que toutes les dix minutes.
        public static bool Passer(Appareil a, string genre, bool raccourci)
        {
            lock (verrou) { bool neuf = raccourci && !a.Raccourci || genre != null && genre != a.Genre, vieux = (DateTime.Now - a.Vu).TotalMinutes > 10; if (genre != null) a.Genre = genre; a.Raccourci |= raccourci; if (neuf || vieux) { a.Vu = DateTime.Now; Garder(); } return neuf; }
        }
        public static void Oublier(Appareil a) { lock (verrou) { if (a == null) L.Clear(); else L.Remove(a); Garder(); } Pont.Reveiller(); }

        // ---------- demander a entrer ----------
        static bool Vive { get { return demande != null && !demande.Dit.HasValue && Environment.TickCount - demande.Quand < Patience; } }
        public static Toque Attente { get { lock (verrou) return Vive ? demande : null; } }
        // Une seule demande a la fois : un deuxieme telephone attend son tour.
        public static Toque Demander(string genre, string carte, Appareil pour)
        {
            Toque d; lock (verrou) { if (Vive) return demande.Carte == carte && demande.Pour == pour ? demande : null; if (demande != null && demande.Dit == false && demande.Carte == carte && Environment.TickCount - demande.Quand < 20000) return null; d = demande = new Toque { Id = Pont.Tirer(), Genre = genre, Carte = carte, Pour = pour, Nombre = 10 + Pont.Hasard(90) }; } Pont.Reveiller(); return d;
        }
        // Le telephone attend la reponse ; rend null si la demande n'existe plus.
        public static Toque Suivre(string id, string carte, int ms)
        {
            lock (verrou) { var d = demande; if (d == null || id == null || d.Carte != carte || !Pont.Pareil(d.Id, id)) return null; int fin = Environment.TickCount + ms; while (!d.Dit.HasValue && d == demande && Vive) { int r = fin - Environment.TickCount; if (r <= 0) break; Monitor.Wait(verrou, r); } return d.Dit.HasValue || d == demande && Vive ? d : null; }
        }
        public static void Trancher(bool oui)
        {
            lock (verrou)
            {
                if (!Vive) return; var d = demande; if (oui) { var a = d.Pour != null && L.Contains(d.Pour) ? d.Pour : null; if (a == null) { L.Add(a = new Appareil { Cle = Pont.Tirer(), Genre = d.Genre }); while (L.Count > Memoire) L.Remove(L.OrderBy(x => x.Vu).First()); } a.Vu = DateTime.Now; a.Cartes.Remove(d.Carte); a.Cartes.Add(d.Carte); while (a.Cartes.Count > 6) a.Cartes.RemoveAt(0); d.Cle = a.Cle; Garder(); }
                d.Dit = oui; d.Quand = Environment.TickCount; Monitor.PulseAll(verrou);
            }
            Pont.Reveiller();
        }

        // ---------- la carte Wi-Fi d'un visiteur ----------
        [DllImport("iphlpapi.dll")] static extern int SendARP(uint ou, uint de, byte[] mac, ref int n);
        static readonly Dictionary<string, KeyValuePair<string, int>> cartes = new Dictionary<string, KeyValuePair<string, int>>();
        public static string Carte(IPAddress a)
        {
            string ip = a.ToString(); if (IPAddress.IsLoopback(a)) return "ici"; KeyValuePair<string, int> k; bool vu; lock (cartes) vu = cartes.TryGetValue(ip, out k); if (vu && Environment.TickCount - k.Value < 20000) return k.Key;
            // Il vient de nous parler : Windows connait deja sa carte. Lui reposer la question par le Wi-Fi peut prendre des secondes quand l'iPhone somnole, ou echouer, et il fallait alors redire oui sur le PC.
            uint ou = BitConverter.ToUInt32(a.GetAddressBytes(), 0); string r = Voisin(ou); var m = new byte[8]; int n = 6; if (r == null && SendARP(ou, 0, m, ref n) == 0 && n == 6) r = BitConverter.ToString(m, 0, 6).Replace("-", ""); if (r == null && vu && !k.Key.StartsWith("ip") && Environment.TickCount - k.Value < 300000) return k.Key;
            r = r ?? "ip" + ip; lock (cartes) { if (cartes.Count > 100) cartes.Clear(); cartes[ip] = new KeyValuePair<string, int>(r, Environment.TickCount); } return r;
        }
        [DllImport("iphlpapi.dll")] static extern int GetIpNetTable(IntPtr t, ref int n, bool trie);
        static string Voisin(uint ou)
        {
            int n = 0; GetIpNetTable(IntPtr.Zero, ref n, false); if (n <= 0) return null; n += 480; var t = Marshal.AllocHGlobal(n); try
            {
                if (GetIpNetTable(t, ref n, false) != 0) return null; int c = Marshal.ReadInt32(t); for (int i = 0; i < c; i++) { var l = IntPtr.Add(t, 4 + i * 24); if (unchecked((uint)Marshal.ReadInt32(l, 16)) != ou || Marshal.ReadInt32(l, 4) != 6 || Marshal.ReadInt32(l, 20) == 2) continue; var m = new byte[6]; Marshal.Copy(IntPtr.Add(l, 8), m, 0, 6); if (m.All(x => x == 0)) continue; return BitConverter.ToString(m).Replace("-", ""); } return null;
            }
            finally { Marshal.FreeHGlobal(t); }
        }
    }
}
