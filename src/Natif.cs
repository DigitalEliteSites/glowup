// GlowUp, les reglages du PC sans passer par les Parametres de Windows : reseaux Wi-Fi, mode avion, partage de connexion, ne pas deranger, veille, ecran, souris, clavier, pave tactile, imprimantes.
// Rien ici ne demande le code d'un administrateur, et chaque reglage est celui de Windows lui-meme : il reste en place meme sans GlowUp. C# 5.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Windows.Networking.Connectivity;
using Windows.Networking.NetworkOperators;

namespace GlowUp
{
    // Les reseaux Wi-Fi autour du PC : les voir, s'y relier, oublier ceux qu'on ne veut plus. Le mot de passe va droit a Windows, qui le garde chiffre ; GlowUp ne l'ecrit nulle part.
    static class SansFil
    {
        public class Reseau { public string Nom, Profil; public byte[] Id; public int Signal, Accord, Chiffre; public bool Protege, Ici; public bool Connu { get { return !string.IsNullOrEmpty(Profil); } } }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct VU { [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Profil; public int N; [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)] public byte[] Nom; public int Genre, Bornes, Possible, Raison, Ondes; [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)] public int[] Phy; public int Plus, Signal, Protege, Accord, Chiffre; public uint Drapeaux, Reserve; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct DEMANDE { public int Mode; [MarshalAs(UnmanagedType.LPWStr)] public string Profil; public IntPtr Nom, Bornes; public int Genre, Drapeaux; }
        [DllImport("wlanapi.dll")] static extern int WlanOpenHandle(uint v, IntPtr r, out uint n, out IntPtr h);
        [DllImport("wlanapi.dll")] static extern int WlanEnumInterfaces(IntPtr h, IntPtr r, out IntPtr l);
        [DllImport("wlanapi.dll")] static extern int WlanScan(IntPtr h, ref Guid g, IntPtr nom, IntPtr ie, IntPtr r);
        [DllImport("wlanapi.dll")] static extern int WlanGetAvailableNetworkList(IntPtr h, ref Guid g, uint f, IntPtr r, out IntPtr l);
        [DllImport("wlanapi.dll")] static extern int WlanGetProfileList(IntPtr h, ref Guid g, IntPtr r, out IntPtr l);
        [DllImport("wlanapi.dll", CharSet = CharSet.Unicode)] static extern int WlanSetProfile(IntPtr h, ref Guid g, uint f, string xml, IntPtr droits, bool remplace, IntPtr r, out uint raison);
        [DllImport("wlanapi.dll", CharSet = CharSet.Unicode)] static extern int WlanDeleteProfile(IntPtr h, ref Guid g, string nom, IntPtr r);
        [DllImport("wlanapi.dll")] static extern int WlanConnect(IntPtr h, ref Guid g, ref DEMANDE d, IntPtr r);
        [DllImport("wlanapi.dll")] static extern int WlanQueryInterface(IntPtr h, ref Guid g, int quoi, IntPtr r, out int n, out IntPtr d, IntPtr t);
        [DllImport("wlanapi.dll")] static extern void WlanFreeMemory(IntPtr p);

        static IntPtr h; static Guid carte; static readonly object verrou = new object();
        static bool Pret { get { lock (verrou) { uint v; IntPtr l; if (h == IntPtr.Zero && WlanOpenHandle(2, IntPtr.Zero, out v, out h) != 0) { h = IntPtr.Zero; return false; } if (WlanEnumInterfaces(h, IntPtr.Zero, out l) != 0) return false; bool a = Marshal.ReadInt32(l) > 0; if (a) carte = (Guid)Marshal.PtrToStructure(l + 8, typeof(Guid)); WlanFreeMemory(l); return a; } } }
        // La carte emet-elle ? (l'interrupteur de Windows et celui du clavier)
        public static bool Allume { get { try { int n; IntPtr d; if (!Pret || WlanQueryInterface(h, ref carte, 4, IntPtr.Zero, out n, out d, IntPtr.Zero) != 0) return false; bool a = false; int c = Marshal.ReadInt32(d); for (int i = 0; i < c && i < 64; i++) a |= Marshal.ReadInt32(d + 8 + i * 12) == 1 && Marshal.ReadInt32(d + 12 + i * 12) == 1; WlanFreeMemory(d); return a; } catch (DllNotFoundException) { return false; } } }
        public static void Chercher() { try { if (Pret) WlanScan(h, ref carte, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); } catch (DllNotFoundException) { } }

        // Le reseau en cours d'abord, puis les connus, puis les plus forts. Le meme nom capte sur plusieurs bornes ne compte qu'une fois.
        public static List<Reseau> Liste()
        {
            var r = new List<Reseau>(); try { if (!Pret) return r; } catch (DllNotFoundException) { return r; } IntPtr l; if (WlanGetAvailableNetworkList(h, ref carte, 0, IntPtr.Zero, out l) != 0) return r; int n = Marshal.ReadInt32(l), t = Marshal.SizeOf(typeof(VU));
            for (int i = 0; i < n; i++)
            {
                var x = (VU)Marshal.PtrToStructure(l + 8 + i * t, typeof(VU)); if (x.N < 1 || x.N > 32) continue; var id = x.Nom.Take(x.N).ToArray(); string nom = Encoding.UTF8.GetString(id).Trim('\0', ' '); if (nom == "") continue; bool ici = (x.Drapeaux & 1) != 0;
                var a = r.FirstOrDefault(y => y.Id.SequenceEqual(id)); if (a == null) { a = new Reseau { Nom = nom, Id = id }; r.Add(a); } a.Signal = Math.Max(a.Signal, x.Signal); a.Ici |= ici; if (!string.IsNullOrEmpty(x.Profil)) a.Profil = x.Profil; if (x.Accord >= a.Accord) { a.Accord = x.Accord; a.Chiffre = x.Chiffre; a.Protege = x.Protege != 0; }
            }
            WlanFreeMemory(l); return r.OrderByDescending(x => x.Ici).ThenByDescending(x => x.Connu).ThenByDescending(x => x.Signal).ToList();
        }
        public static List<string> Connus()
        {
            var r = new List<string>(); try { if (!Pret) return r; } catch (DllNotFoundException) { return r; } IntPtr l; if (WlanGetProfileList(h, ref carte, IntPtr.Zero, out l) != 0) return r; int n = Marshal.ReadInt32(l); for (int i = 0; i < n; i++) r.Add(Marshal.PtrToStringUni(l + 8 + i * 516)); WlanFreeMemory(l); return r;
        }
        public static bool Oublier(string profil) { return Pret && WlanDeleteProfile(h, ref carte, profil, IntPtr.Zero) == 0; }

        // Un reseau d'entreprise demande un identifiant et un certificat : ce n'est pas un simple mot de passe.
        public static bool Entreprise(Reseau r) { return r.Protege && !r.Connu && (r.Accord == 3 || r.Accord == 6 || r.Accord == 8 || r.Accord == 11); }
        public static bool SansMot(Reseau r) { return r.Connu || !r.Protege || r.Accord == 10; }
        public static string Fiche(string nom, byte[] id, int accord, int chiffre, string mot, bool seul)
        {
            string a = accord == 9 ? "WPA3SAE" : accord == 10 ? "OWE" : accord == 4 ? "WPAPSK" : accord == 7 ? "WPA2PSK" : "open", c = accord == 1 && mot == null ? "none" : accord == 1 ? "WEP" : chiffre == 2 ? "TKIP" : "AES";
            return "<?xml version=\"1.0\"?><WLANProfile xmlns=\"http://www.microsoft.com/networking/WLAN/profile/v1\"><name>" + SecurityElement.Escape(nom) + "</name><SSIDConfig><SSID><hex>" + BitConverter.ToString(id).Replace("-", "") + "</hex></SSID></SSIDConfig><connectionType>ESS</connectionType><connectionMode>" + (seul ? "auto" : "manual") + "</connectionMode><MSM><security><authEncryption><authentication>" + a + "</authentication><encryption>" + c + "</encryption><useOneX>false</useOneX></authEncryption>"
                + (mot == null ? "" : "<sharedKey><keyType>" + (accord == 1 ? "networkKey" : "passPhrase") + "</keyType><protected>false</protected><keyMaterial>" + SecurityElement.Escape(mot) + "</keyMaterial></sharedKey>") + "</security></MSM></WLANProfile>";
        }
        // Pour tous les comptes si Windows le permet, sinon pour celui-ci.
        public static int Garder(string xml) { uint raison; if (!Pret) return 1; int e = WlanSetProfile(h, ref carte, 0, xml, IntPtr.Zero, true, IntPtr.Zero, out raison); return e == 5 ? WlanSetProfile(h, ref carte, 2, xml, IntPtr.Zero, true, IntPtr.Zero, out raison) : e; }
        static int Demander(string profil) { var d = new DEMANDE { Profil = profil, Genre = 3 }; return WlanConnect(h, ref carte, ref d, IntPtr.Zero); }
        // L'etat de la carte : 1 reliee, 4 libre, le reste est en cours ; et le profil dont elle s'occupe.
        static int Etat(out string profil) { int n; IntPtr d; profil = null; if (WlanQueryInterface(h, ref carte, 7, IntPtr.Zero, out n, out d, IntPtr.Zero) != 0) return 4; int e = Marshal.ReadInt32(d); profil = Marshal.PtrToStringUni(d + 8); WlanFreeMemory(d); return e; }

        // Rend null si c'est fait, sinon la phrase a montrer. Un mot de passe refuse n'est pas garde, et l'ancien reseau est repris.
        public static Task<string> Rejoindre(Reseau r, string mot)
        {
            return Task.Run(delegate
            {
                if (!Pret) return Tr._("Le Wi-Fi est éteint."); string avant, p = r.Profil; if (Etat(out avant) != 1) avant = null; bool neuf = !r.Connu; if (neuf) { p = r.Nom; if (Garder(Fiche(p, r.Id, r.Accord, r.Chiffre, mot, true)) != 0) return Tr._("Ce mot de passe n’est pas valable pour ce réseau."); }
                if (Demander(p) != 0) { if (neuf) Oublier(p); return Tr._("Ce réseau ne répond pas."); } string q; int libre = 0; for (int i = 0; i < 60; i++)
                {
                    Thread.Sleep(300); int e = Etat(out q); if (e == 1 && q == p) return null; if (e == 4 && i > 6) { if (++libre > 5) break; } else libre = 0;
                }
                if (neuf) Oublier(p); if (avant != null && avant != p) Demander(avant); return neuf && mot != null ? Tr._("Mot de passe refusé.") : Tr._("Ce réseau ne répond pas.");
            });
        }
    }

    // Mode avion : tout ce qui emet s'eteint, et ce qui etait allume revient ensuite.
    static class Avion
    {
        public static bool Actif { get { return Reglages.Texte("avion", "") != ""; } }
        static bool enCours; // les ondes s'eteignent une a une : en voir encore une allumee ne veut pas dire que c'est fini
        public static async Task Basculer()
        {
            if (enCours) return; enCours = true; try { await Changer(); } finally { enCours = false; }
        }
        static async Task Changer()
        {
            if (Actif) { var l = Reglages.Texte("avion", "").Split(','); Reglages.Ecrire("avion", ""); foreach (var g in l) if (g == "WiFi" || g == "Bluetooth") await Ondes.Regler(g, true); return; }
            var e = await Ondes.Lire(); var a = e.Where(x => x.Value == true).Select(x => x.Key).ToList(); if (a.Count == 0) return; Reglages.Ecrire("avion", string.Join(",", a)); foreach (var g in a) await Ondes.Regler(g, false);
        }
        // Une onde rallumee ailleurs : le mode avion est fini.
        public static void Verifier(Dictionary<string, bool?> e) { if (!enCours && Actif && e.Values.Any(v => v == true)) Reglages.Ecrire("avion", ""); }
    }

    // Donner son Internet a un telephone ou a une tablette.
    static class Partage
    {
        static NetworkOperatorTetheringManager Gestion() { var p = NetworkInformation.GetInternetConnectionProfile(); return p == null || NetworkOperatorTetheringManager.GetTetheringCapabilityFromConnectionProfile(p) != TetheringCapability.Enabled ? null : NetworkOperatorTetheringManager.CreateFromConnectionProfile(p); }
        public class Etat_ { public bool Possible, Actif; public string Nom, Mot; public uint Relies; }
        public static Etat_ Lire() { try { var g = Gestion(); if (g == null) return new Etat_(); var c = g.GetCurrentAccessPointConfiguration(); return new Etat_ { Possible = true, Actif = g.TetheringOperationalState == TetheringOperationalState.On, Nom = c.Ssid, Mot = c.Passphrase, Relies = g.ClientCount }; } catch (Exception e) { Journal.Noter("partage", e.Message); return new Etat_(); } }
        public static async Task<bool> Regler(bool oui) { try { var g = Gestion(); if (g == null) return false; var r = oui ? await g.StartTetheringAsync().Fin() : await g.StopTetheringAsync().Fin(); return r.Status == TetheringOperationStatus.Success; } catch (Exception e) { Journal.Noter("partage", e.Message); return false; } }
        public static async Task<bool> Nommer(string nom, string mot) { try { var g = Gestion(); if (g == null) return false; var c = g.GetCurrentAccessPointConfiguration(); c.Ssid = nom; c.Passphrase = mot; await g.ConfigureAccessPointAsync(c).Fin(); return true; } catch (Exception e) { Journal.Noter("partage", e.Message); return false; } }
    }

    // « Ne pas deranger » : le vrai, celui de Windows. Aucune banniere, aucun son ; tout attend dans le centre de notifications.
    static class Calme
    {
        [ComImport, Guid("6bff4732-81ec-4ffb-ae67-b6c1bc29631f"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IHeures { [PreserveSig] int Lire([MarshalAs(UnmanagedType.LPWStr)] out string s); [PreserveSig] int Ecrire([MarshalAs(UnmanagedType.LPWStr)] string s); }
        const string P = "Microsoft.QuietHoursProfile.", Tout = P + "Unrestricted", Priorite = P + "PriorityOnly", Alarmes = P + "AlarmsOnly";
        static IHeures Ouvrir() { var t = Type.GetTypeFromCLSID(new Guid("f53321fa-34f8-4b7f-b9a3-361877cb94cf")); return (IHeures)Activator.CreateInstance(t); }
        public static bool Actif { get { try { string s; return Ouvrir().Lire(out s) == 0 && s != null && s != Tout; } catch (Exception) { return false; } } }
        static Timer fin; public static DateTime Jusque = DateTime.MinValue;
        // « heures » : 0, jusqu'a ce qu'on l'enleve.
        public static bool Regler(bool oui, double heures = 0)
        {
            try { if (fin != null) fin.Dispose(); fin = null; Jusque = DateTime.MinValue; int e = Ouvrir().Ecrire(oui ? Priorite : Tout); if (oui && heures > 0) { Jusque = DateTime.Now.AddHours(heures); fin = new Timer(delegate { Regler(false); }, null, (long)(heures * 3600000), Timeout.Infinite); } return e == 0; } catch (Exception e) { Journal.Noter("calme", e.Message); return false; }
        }
    }

    // Veille, ecran, capot, economie : les durees du mode d'alimentation en cours, en secondes ; 0 = jamais.
    static class Energie
    {
        [DllImport("powrprof.dll")] static extern int PowerGetActiveScheme(IntPtr r, out IntPtr g); [DllImport("powrprof.dll")] static extern int PowerSetActiveScheme(IntPtr r, ref Guid g); [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr p);
        [DllImport("powrprof.dll")] static extern int PowerReadACValueIndex(IntPtr r, ref Guid s, ref Guid groupe, ref Guid quoi, out uint v); [DllImport("powrprof.dll")] static extern int PowerReadDCValueIndex(IntPtr r, ref Guid s, ref Guid groupe, ref Guid quoi, out uint v);
        [DllImport("powrprof.dll")] static extern int PowerWriteACValueIndex(IntPtr r, ref Guid s, ref Guid groupe, ref Guid quoi, uint v); [DllImport("powrprof.dll")] static extern int PowerWriteDCValueIndex(IntPtr r, ref Guid s, ref Guid groupe, ref Guid quoi, uint v);
        static readonly Dictionary<string, Guid[]> ou = new Dictionary<string, Guid[]> { { "ecran", G("7516b95f-f776-4464-8c53-06167f40cc99", "3c0bc021-c8a8-4e07-a973-6b14cbcb2b7e") }, { "veille", G("238c9fa8-0aad-41ed-83f4-97be242c8f20", "29f6c1db-86da-48c5-9fdb-f2b67b1f44da") }, { "capot", G("4f971e89-eebd-4455-a8de-9e59040e7347", "5ca83367-6e45-459f-a27b-476b1d01c936") }, { "eco", G("de830923-a562-41af-a086-e3a2c6bad2da", "e69653ca-cf7f-4f05-aa73-cb833fa90ad4") } };
        static Guid[] G(string a, string b) { return new[] { new Guid(a), new Guid(b) }; }
        static Guid Mode() { IntPtr p; if (PowerGetActiveScheme(IntPtr.Zero, out p) != 0) return Guid.Empty; var g = (Guid)Marshal.PtrToStructure(p, typeof(Guid)); LocalFree(p); return g; }
        public static int Lire(string quoi, bool secteur) { var m = Mode(); var g = ou[quoi]; uint v; return (secteur ? PowerReadACValueIndex(IntPtr.Zero, ref m, ref g[0], ref g[1], out v) : PowerReadDCValueIndex(IntPtr.Zero, ref m, ref g[0], ref g[1], out v)) == 0 ? (int)v : -1; }
        public static void Regler(string quoi, bool secteur, int v) { var m = Mode(); var g = ou[quoi]; int e = secteur ? PowerWriteACValueIndex(IntPtr.Zero, ref m, ref g[0], ref g[1], (uint)v) : PowerWriteDCValueIndex(IntPtr.Zero, ref m, ref g[0], ref g[1], (uint)v); if (e == 0) e = PowerSetActiveScheme(IntPtr.Zero, ref m); if (e != 0) Journal.Noter("energie", quoi + " " + e); }
    }

    // L'ecran : sa definition, la taille de ce qu'il montre, et un deuxieme ecran s'il y en a un.
    static class Affichage
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct MODE { [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Nom; public short a, b, Taille, Extra; public int Champs, X, Y, Sens, Fixe; public short c, d, e, f, g; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Forme; public short Log; public int Bits, L, H, Drapeaux, Hz, i, j, k, l, m, n, o, p; }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplaySettings(string d, int i, ref MODE m); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int ChangeDisplaySettings(ref MODE m, uint f);
        [DllImport("user32.dll")] static extern int GetDisplayConfigBufferSizes(uint f, out int p, out int m); [DllImport("user32.dll")] static extern int QueryDisplayConfig(uint f, ref int p, byte[] pa, ref int m, byte[] mo, IntPtr t); [DllImport("user32.dll")] static extern int SetDisplayConfig(uint np, IntPtr p, uint nm, IntPtr m, uint f);
        [DllImport("user32.dll")] static extern int DisplayConfigGetDeviceInfo(int[] h); [DllImport("user32.dll")] static extern int DisplayConfigSetDeviceInfo(int[] h);
        static MODE Vide() { var m = new MODE(); m.Taille = (short)Marshal.SizeOf(typeof(MODE)); return m; }
        public static string Actuelle { get { var m = Vide(); return EnumDisplaySettings(null, -1, ref m) ? m.L + " × " + m.H : ""; } }
        // Les definitions que l'ecran accepte, de la plus fine a la plus grosse ; les tout petits formats, illisibles, sont laisses de cote.
        public static List<string> Definitions() { var r = new List<int[]>(); var m = Vide(); for (int i = 0; EnumDisplaySettings(null, i, ref m); i++) { int l = m.L, h = m.H; if (l >= 1024 && h >= 600 && !r.Any(x => x[0] == l && x[1] == h)) r.Add(new[] { l, h }); } return r.OrderByDescending(x => x[0] * x[1]).Select(x => x[0] + " × " + x[1]).ToList(); }
        // « essai » : Windows verifie seulement que l'ecran accepterait.
        public static bool Definir(string d, bool essai) { var t = d.Split('×').Select(x => int.Parse(x.Trim())).ToArray(); var bon = Vide(); var m = Vide(); bool vu = false; for (int i = 0; EnumDisplaySettings(null, i, ref m); i++) if (m.L == t[0] && m.H == t[1] && (!vu || m.Bits >= bon.Bits && m.Hz > bon.Hz && m.Fixe == 0)) { bon = m; vu = true; } return vu && ChangeDisplaySettings(ref bon, essai ? 2u : 1u) == 0; }

        static readonly int[] tailles = { 100, 125, 150, 175, 200, 225, 250, 300, 350 };
        static byte[] Chemins(uint f, out int n) { int m; GetDisplayConfigBufferSizes(f, out n, out m); var p = new byte[n * 72]; var q = new byte[m * 64]; if (QueryDisplayConfig(f, ref n, p, ref m, q, IntPtr.Zero) != 0) n = 0; return p; }
        static int[] Echelle() { int n; var p = Chemins(2, out n); if (n == 0) return null; var q = new int[8]; q[0] = -3; q[1] = 32; for (int i = 0; i < 3; i++) q[2 + i] = BitConverter.ToInt32(p, 4 * i); return DisplayConfigGetDeviceInfo(q) == 0 ? q : null; }
        // Les tailles possibles et celle qui sert : Windows les compte a partir de celle qu'il conseille.
        public static int[] Tailles(out int actuelle) { var q = Echelle(); if (q == null) { actuelle = 100; return new[] { 100 }; } int c = -q[5]; actuelle = tailles[Math.Max(0, Math.Min(tailles.Length - 1, c + q[6]))]; return tailles.Skip(0).Take(Math.Min(tailles.Length, c + q[7] + 1)).ToArray(); }
        public static bool Agrandir(int taille) { var q = Echelle(); int i = Array.IndexOf(tailles, taille); if (q == null || i < 0) return false; return DisplayConfigSetDeviceInfo(new[] { -4, 24, q[2], q[3], q[4], i + q[5] }) == 0; }

        // Combien d'ecrans sont branches ; et comment les utiliser : « seul », « copie », « etendu », « autre ».
        public static int Branches() { int n; var p = Chemins(1, out n); var l = new HashSet<string>(); for (int i = 0; i < n; i++) if (BitConverter.ToInt32(p, i * 72 + 60) != 0) l.Add(BitConverter.ToInt64(p, i * 72 + 20) + "/" + BitConverter.ToInt32(p, i * 72 + 28)); return l.Count; }
        public static bool Projeter(string quoi) { int e = SetDisplayConfig(0, IntPtr.Zero, 0, IntPtr.Zero, 0x80u | (quoi == "seul" ? 1u : quoi == "copie" ? 2u : quoi == "etendu" ? 4u : 8u)); if (e != 0) Journal.Noter("ecran", quoi + " " + e); return e == 0; }
        public static string Projection() { int n; var p = Chemins(2, out n); if (n < 2) return "seul"; return BitConverter.ToInt32(p, 8) == BitConverter.ToInt32(p, 72 + 8) ? "copie" : "etendu"; }
    }

    // La souris, le clavier et le pave tactile.
    static class Pointeur
    {
        [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")] static extern bool Lire_(uint a, uint b, ref int c, uint d); [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")] static extern bool Ecrire_(uint a, uint b, IntPtr c, uint d); [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")] static extern bool Bloc(uint a, uint b, int[] c, uint d); [DllImport("user32.dll")] static extern int GetSystemMetrics(int n);
        static int L(uint a) { int v = 0; return Lire_(a, 0, ref v, 0) ? v : -1; }
        public static int Vitesse { get { return L(0x70); } set { Ecrire_(0x71, 0, new IntPtr(Math.Max(1, Math.Min(20, value))), 3); } } // de 1 a 20
        public static int Molette { get { return L(0x68); } set { Ecrire_(0x69, (uint)Math.Max(1, Math.Min(20, value)), IntPtr.Zero, 3); } } // lignes par cran
        public static bool Gaucher { get { return GetSystemMetrics(23) != 0; } set { Ecrire_(0x21, value ? 1u : 0u, IntPtr.Zero, 3); } }
        public static bool Elan { get { var m = new int[3]; return Bloc(3, 0, m, 0) && m[2] != 0; } set { Bloc(4, 0, value ? new[] { 6, 10, 1 } : new[] { 0, 0, 0 }, 3); } }
        public static int Repetition { get { return L(0x0A); } set { Ecrire_(0x0B, (uint)Math.Max(0, Math.Min(31, value)), IntPtr.Zero, 3); } } // de 0 a 31
        public static int Attente_ { get { return L(0x16); } set { Ecrire_(0x17, (uint)Math.Max(0, Math.Min(3, value)), IntPtr.Zero, 3); } } // de 0 a 3
        // Taille du pointeur, de 1 a 8 : la meme que dans Windows, gardee par lui.
        public static int Taille
        {
            get { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors")) { object v = k == null ? null : k.GetValue("CursorBaseSize"); return v is int ? Math.Max(1, Math.Min(8, (int)v / 16 - 1)) : 1; } }
            set { int n = Math.Max(1, Math.Min(8, value)); using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Accessibility")) k.SetValue("CursorSize", n, Microsoft.Win32.RegistryValueKind.DWord); Ecrire_(0x2029, 0, new IntPtr(16 + 16 * n), 1); }
        }
        public static bool Animations { get { return L(0x1042) != 0; } set { Ecrire_(0x1043, 0, new IntPtr(value ? 1 : 0), 3); } }
        // Cinq fois Maj ouvre une question de Windows : on peut la couper.
        public static bool CinqMaj { get { var t = new[] { 8, 0 }; return Bloc(0x3A, 8, t, 0) && (t[1] & 4) != 0; } set { var t = new[] { 8, 0 }; if (!Bloc(0x3A, 8, t, 0)) return; t[1] = value ? t[1] | 4 : t[1] & ~4; Bloc(0x3B, 8, t, 3); } }
        // Le pave tactile : onze nombres, dont deux de simples cases a cocher. Absent des vieux Windows : null.
        static int[] Tactile() { var t = new int[11]; t[0] = 1; return Bloc(0xAE, 44, t, 0) && (t[3] & 1) != 0 ? t : null; }
        public static bool Tactile_ { get { try { return Tactile() != null; } catch (Exception) { return false; } } }
        public const int Souris = 1, Toucher = 4, Glisser = 8, DeuxDoigts = 16, Coin = 32, Defiler = 128, Pincer = 256, Naturel = 512;
        public static bool Case(int c) { var t = Tactile(); return t != null && (t[4] & c) != 0; }
        public static void Case(int c, bool oui) { var t = Tactile(); if (t == null) return; t[4] = oui ? t[4] | c : t[4] & ~c; if (!Bloc(0xAF, 44, t, 3)) Journal.Noter("pave", "refuse"); }
        public static int Allure { get { var t = Tactile(); return t == null ? 10 : t[6]; } set { var t = Tactile(); if (t == null) return; t[6] = Math.Max(1, Math.Min(20, value)); Bloc(0xAF, 44, t, 3); } } // de 1 a 20
    }

    static class Imprimantes
    {
        [DllImport("winspool.drv", CharSet = CharSet.Unicode)] static extern bool SetDefaultPrinter(string n);
        public static List<string> Liste() { try { return System.Drawing.Printing.PrinterSettings.InstalledPrinters.Cast<string>().OrderBy(x => x).ToList(); } catch (Exception) { return new List<string>(); } }
        public static string Defaut() { try { var p = new System.Drawing.Printing.PrinterSettings(); return p.IsValid ? p.PrinterName : ""; } catch (Exception) { return ""; } }
        public static bool Choisir(string n) { return SetDefaultPrinter(n); }
    }

    // Les mises a jour de Windows : ou il en est, et lui demander de regarder. Il installe lui-meme.
    static class MisesAJour
    {
        public static DateTime Posee, Vue; public static bool Relancer_, Lu;
        public static void Lire()
        {
            try { dynamic a = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.AutoUpdate")); object p = a.Results.LastInstallationSuccessDate, v = a.Results.LastSearchSuccessDate; Posee = Local(p); Vue = Local(v); dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.SystemInfo")); Relancer_ = s.RebootRequired; Lu = true; } catch (Exception e) { Journal.Noter("mises a jour", e.Message); }
        }
        static DateTime Local(object o) { return o is DateTime ? DateTime.SpecifyKind((DateTime)o, DateTimeKind.Utc).ToLocalTime() : DateTime.MinValue; }
        public static bool Chercher() { try { dynamic a = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.AutoUpdate")); a.DetectNow(); return true; } catch (Exception e) { Journal.Noter("mises a jour", e.Message); return false; } }
    }
}
