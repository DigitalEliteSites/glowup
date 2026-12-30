// GlowUp, Bluetooth : la liste des appareils jumeles, leur etat en direct, connecter et deconnecter sans ouvrir les reglages. C# 5 / WinRT.
// Le son passe par la commande que Windows envoie lui-meme a un casque (KSPROPSETID_BtAudio). Rien ne sort du PC.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;

namespace GlowUp
{
    static partial class Bt
    {
        public class Appareil
        {
            public string Nom, Vrai, Genre, Id; public ulong Adresse; public Guid Boite; public bool Connecte, EnCours, Fil; public int Pile = -1; public DateTime Vu = DateTime.MinValue; public string Souci;
            public bool Son { get { return Genre == "casque" || Genre == "ecouteurs" || Genre == "enceinte"; } }
            public bool Saisie { get { return Genre == "souris" || Genre == "clavier" || Genre == "manette"; } }
            public string Signe { get { return Genre == "ordinateur" ? "portable" : Genre == "autre" ? "bluetooth" : Genre; } }
        }
        class Trace { public string Id, Nom; public Guid Boite; public ulong Adresse; public bool Connecte, Classique; public string[] Sortes = { }; public uint Classe; public int Aspect; }

        // --- la liste, tenue a jour par Windows : aucune lecture repetee ---
        static readonly string[] Champs = { "System.Devices.Aep.DeviceAddress", "System.Devices.Aep.IsConnected", "System.Devices.Aep.ContainerId", "System.Devices.Aep.Category", "System.Devices.Aep.Bluetooth.Cod.Major", "System.Devices.Aep.Bluetooth.Cod.Minor", "System.Devices.Aep.Bluetooth.Le.Appearance", "System.Devices.Aep.ProtocolId" };
        static readonly Dictionary<string, Trace> traces = new Dictionary<string, Trace>(); static readonly List<DeviceWatcher> guets = new List<DeviceWatcher>(); static int lus; static volatile bool pret; static readonly Dictionary<Guid, Appareil> connus = new Dictionary<Guid, Appareil>();
        public static event Action Change; public static event Action<Appareil> Bascule; // Bascule : un appareil vient de se connecter ou de partir
        public static bool Pret { get { return pret; } }

        public static void Suivre()
        {
            if (guets.Count > 0) return; foreach (var q in new[] { BluetoothDevice.GetDeviceSelectorFromPairingState(true), BluetoothLEDevice.GetDeviceSelectorFromPairingState(true) }) try
            {
                var guet = DeviceInformation.CreateWatcher(q, Champs, DeviceInformationKind.AssociationEndpoint); guets.Add(guet);
                guet.Added += (o, d) => { if (d.Pairing.IsPaired) Noter(d.Id, d.Name, d.Properties); }; guet.Updated += (o, d) => Noter(d.Id, null, d.Properties); guet.Removed += (o, d) => { lock (traces) traces.Remove(d.Id); Refaire(); };
                guet.EnumerationCompleted += (o, d) => { if (Interlocked.Increment(ref lus) >= 2) { pret = true; Refaire(); } }; guet.Start();
            }
            catch (Exception e) { Journal.Noter("bluetooth", e); }
        }
        static T Lire<T>(IReadOnlyDictionary<string, object> p, string k, T defaut) { object o; return p.TryGetValue(k, out o) && o is T ? (T)o : defaut; }
        static void Noter(string id, string nom, IReadOnlyDictionary<string, object> p)
        {
            try
            {
                lock (traces)
                {
                    Trace t; if (!traces.TryGetValue(id, out t)) { if (nom == null) return; traces[id] = t = new Trace { Id = id }; } if (!string.IsNullOrEmpty(nom)) t.Nom = nom.Trim();
                    t.Connecte = Lire(p, "System.Devices.Aep.IsConnected", t.Connecte); t.Boite = Lire(p, "System.Devices.Aep.ContainerId", t.Boite); t.Sortes = Lire(p, "System.Devices.Aep.Category", t.Sortes); t.Classe = (uint)Lire(p, "System.Devices.Aep.Bluetooth.Cod.Major", (ushort)(t.Classe >> 8)) << 8 | Lire(p, "System.Devices.Aep.Bluetooth.Cod.Minor", (ushort)(t.Classe & 0xFF)); t.Aspect = Lire(p, "System.Devices.Aep.Bluetooth.Le.Appearance", (ushort)t.Aspect);
                    var g = Lire(p, "System.Devices.Aep.ProtocolId", Guid.Empty); if (g != Guid.Empty) t.Classique = g == new Guid("e0cbf06c-cd8b-4647-bb8a-263b43f0f974"); string a = Lire(p, "System.Devices.Aep.DeviceAddress", ""); if (a.Length > 0) ulong.TryParse(a.Replace(":", ""), System.Globalization.NumberStyles.HexNumber, null, out t.Adresse);
                }
                if (pret) Refaire();
            }
            catch (Exception e) { Journal.Noter("bluetooth", e); }
        }
        static readonly System.Text.RegularExpressions.Regex boutons = new System.Text.RegularExpressions.Regex("airpods|buds|tws|earbud|earphone|couteur|pods", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        static string GenreDe(string nom, string[] s, uint classe, int aspect)
        {
            string t = string.Join(" ", s); uint maj = classe >> 8, min = classe & 0xFF; int fam = aspect >> 6;
            if (t.Contains("Headphone") || t.Contains("Headset")) return boutons.IsMatch(nom ?? "") ? "ecouteurs" : "casque"; if (t.Contains("Speaker")) return "enceinte"; if (maj == 4) return min == 5 || min == 7 || min == 10 ? "enceinte" : boutons.IsMatch(nom ?? "") ? "ecouteurs" : "casque";
            if (t.Contains("Mouse") || aspect == 0x3C2) return "souris"; if (t.Contains("Keyboard") || aspect == 0x3C1) return "clavier"; if (t.Contains("Gamepad") || t.Contains("Game") || aspect == 0x3C4 || aspect == 0x3C3) return "manette";
            if (maj == 7 || fam == 3 || t.Contains("Wearable")) return "montre"; if (maj == 2 || fam == 1 || t.Contains("Phone")) return "telephone"; if (maj == 1 || fam == 2 || t.Contains("Computer")) return "ordinateur"; if (maj == 5) return (min & 0x20) != 0 ? "souris" : (min & 0x10) != 0 ? "clavier" : "manette"; return "autre";
        }
        // Un meme appareil parle souvent deux langues (classique et basse energie) : une seule ligne pour les deux.
        static void Refaire()
        {
            var bouge = new List<Appareil>(); lock (traces)
            {
                var vus = new HashSet<Guid>(); foreach (var g in traces.Values.Where(t => !string.IsNullOrEmpty(t.Nom)).GroupBy(t => t.Boite == Guid.Empty ? new Guid((int)(t.Adresse & 0xFFFFFFFF), (short)(t.Adresse >> 32), 1, new byte[8]) : t.Boite))
                {
                    var c = g.FirstOrDefault(t => t.Classique) ?? g.First(); Appareil a; bool neuf = !connus.TryGetValue(g.Key, out a); if (neuf) connus[g.Key] = a = new Appareil { Boite = g.Key }; vus.Add(g.Key); bool avant = a.Connecte;
                    a.Vrai = c.Nom; a.Id = c.Id; a.Adresse = c.Adresse; a.Nom = Surnom(a) ?? c.Nom; a.Connecte = g.Any(t => t.Connecte); a.Genre = GenreDe(c.Nom, g.SelectMany(t => t.Sortes ?? new string[0]).ToArray(), c.Classe, g.Max(t => t.Aspect)); if (a.Connecte) a.Souci = null; if (!neuf && avant != a.Connecte) bouge.Add(a);
                }
                foreach (var k in connus.Keys.Where(k => !vus.Contains(k)).ToList()) connus.Remove(k);
            }
            foreach (var a in bouge) { var x = a; Task.Run(async delegate { if (x.Connecte) await Piles(); if (Bascule != null) Bascule(x); Prevenir(); }); } Prevenir();
        }
        static void Prevenir() { if (Change != null) Change(); }

        // --- le nom qu'on leur donne ---
        // Garde dans les reglages, par appareil. L'appareil et Windows n'en savent rien : son vrai nom revient quand on veut.
        const char Entre = '|', Puis = '>'; static string Repere(Appareil a) { return a.Fil ? "usb" + a.Id : a.Adresse.ToString("X12"); }
        // Essai, dans un dossier a part : les noms donnes, gardes, puis rendus.
        public static void EssayerNoms(string f)
        {
            var a = new Appareil { Nom = "TWS-500", Vrai = "TWS-500", Adresse = 0x112233445566, Id = "a" }; var b = new Appareil { Nom = "Souris", Vrai = "Souris", Adresse = 0x112233445577, Id = "b" }; var l = new List<string>(); Action<string, bool> v = (t, ok) => l.Add((ok ? "ok    " : "RATE  ") + t);
            Nommer(a, "  Mes   écouteurs "); v("nom donne", a.Nom == "Mes écouteurs" && Surnom(a) == "Mes écouteurs" && a.Vrai == "TWS-500"); Nommer(b, "Souris > du | bureau = 1"); v("signes speciaux : " + Surnom(b), Surnom(b) != null && Surnom(b) == b.Nom && Surnom(a) == "Mes écouteurs"); Nommer(a, new string('x', 90)); v("trop long : " + a.Nom.Length, a.Nom.Length == 40 && Surnom(a) == a.Nom); Nommer(a, "TWS-500"); v("nom d'origine", Surnom(a) == null && a.Nom == "TWS-500"); Nommer(b, ""); v("vide", Surnom(b) == null && b.Nom == "Souris"); Nommer(a, "Salon"); l.Add("reste : " + Reglages.Texte("appareilsnoms", "")); System.IO.File.WriteAllLines(f, l);
        }
        static IEnumerable<string[]> Surnoms { get { return Reglages.Texte("appareilsnoms", "").Split(Entre).Select(x => x.Split(new[] { Puis }, 2)).Where(x => x.Length == 2 && x[1] != ""); } }
        public static string Surnom(Appareil a) { string r = Repere(a); var x = Surnoms.FirstOrDefault(y => y[0] == r); return x == null ? null : x[1]; }
        // Vide, ou son vrai nom : on n'en garde rien.
        public static void Nommer(Appareil a, string nom)
        {
            nom = System.Text.RegularExpressions.Regex.Replace((nom ?? "").Replace(Entre, ' ').Replace(Puis, ' '), @"\s+", " ").Trim(); if (nom.Length > 40) nom = nom.Substring(0, 40).Trim(); string r = Repere(a), vrai = a.Vrai ?? a.Nom; var l = Surnoms.Where(x => x[0] != r).ToList(); if (nom != "" && nom != vrai) l.Add(new[] { r, nom }); else nom = vrai; Reglages.Ecrire("appareilsnoms", string.Join(Entre.ToString(), l.Select(x => x[0] + Puis + x[1]))); a.Vrai = vrai; a.Nom = nom; Prevenir();
        }

        // Les connectes d'abord, puis ce qui se connecte d'un clic (casques, enceintes), les plus recents devant.
        static List<Appareil> exemple; // appareils inventes, pour les images de demonstration
        public static void Exemple() { exemple = new List<Appareil> { new Appareil { Nom = "Aurora Buds", Genre = "ecouteurs", Connecte = true, Pile = 80 }, new Appareil { Nom = "Nova Speaker", Genre = "enceinte" }, new Appareil { Nom = "Orbit Max", Genre = "casque", EnCours = true }, new Appareil { Nom = "Pebble Mouse", Genre = "souris", Connecte = true, Pile = 62 } }; pret = true; }
        public static List<Appareil> Liste { get { if (exemple != null) return exemple; lock (traces) return connus.Values.OrderByDescending(a => a.EnCours || a.Connecte).ThenByDescending(a => a.Son).ThenByDescending(a => a.Vu).ThenBy(a => a.Nom).ToList(); } }
        // Ceux qu'il est utile de montrer : un telephone ou un ordinateur absent ne se connecte pas depuis le PC.
        public static List<Appareil> Utiles { get { return Liste.Where(a => a.Connecte).Concat(Fils).OrderBy(a => a.Son ? 0 : a.Saisie ? 1 : 2).ToList(); } } // ceux du moment, souris branchee par un fil comprise

        // Charge des appareils (quand ils la donnent) et date du dernier usage.
        public static async Task Piles()
        {
            try
            {
                foreach (var i in await Task.Run(() => Classiques())) lock (traces) foreach (var a in connus.Values) if (a.Adresse == i.Adresse) a.Vu = Date(i.Usage); const string k = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2";
                foreach (var a in Liste.Where(x => x.Connecte)) { int n = -1; foreach (var d in await DeviceInformation.FindAllAsync("System.Devices.ContainerId:=\"{" + a.Boite + "}\"", new[] { k }, DeviceInformationKind.Device).Fin()) { object v; if (d.Properties.TryGetValue(k, out v) && v is byte && (byte)v <= 100) n = (byte)v; } a.Pile = n; }
            }
            catch (Exception e) { Journal.Noter("bluetooth", e.Message); }
        }

        // --- connecter, deconnecter ---
        public static async Task<bool> Basculer(Appareil a)
        {
            if (a.EnCours) return a.Connecte; bool veut = !a.Connecte; a.EnCours = true; a.Souci = null; Prevenir(); if (veut) CarteEcouteurs.Montrer(a); bool ok = false;
            try { ok = await Task.Run(delegate { return Commander(a, veut); }); } catch (Exception e) { Journal.Noter("bluetooth", e); }
            a.EnCours = false; if (ok) a.Connecte = veut; else a.Souci = veut ? Tr._("Introuvable") : Tr._("Toujours connecté"); Prevenir(); if (veut) CarteEcouteurs.Revoir(a); return ok;
        }
        static bool Commander(Appareil a, bool oui)
        {
            var i = new INFO { taille = Marshal.SizeOf(typeof(INFO)), Adresse = a.Adresse }; if (BluetoothGetDeviceInfo(IntPtr.Zero, ref i) != 0) return false; bool envoye = Audio(a.Boite, oui);
            if (!oui && !envoye) { Couper(a.Adresse); envoye = true; }
            for (int essai = 0; essai < 2; essai++)
            {
                for (int t = 0; t < (oui ? 22 : 12); t++) { Thread.Sleep(350); if (Joint(a.Adresse) == oui) { if (!oui) { Thread.Sleep(700); if (Joint(a.Adresse)) continue; } return true; } }
                // Second essai : pour un casque dont Windows a oublie la sortie audio, on eteint puis on rallume son service ; pour couper, on ferme la liaison.
                if (essai == 0) { if (!oui) Couper(a.Adresse); else if (a.Son && !envoye) foreach (var s in new[] { "0000110B", "0000111E" }) { var g = new Guid(s + "-0000-1000-8000-00805F9B34FB"); BluetoothSetServiceState(IntPtr.Zero, ref i, ref g, 0); BluetoothSetServiceState(IntPtr.Zero, ref i, ref g, 1); } else return false; }
            }
            return Joint(a.Adresse) == oui;
        }
        static bool Joint(ulong adresse) { var i = new INFO { taille = Marshal.SizeOf(typeof(INFO)), Adresse = adresse }; return BluetoothGetDeviceInfo(IntPtr.Zero, ref i) == 0 && i.Connecte != 0; }

        // La commande « connecte-toi » / « deconnecte-toi » de Windows, envoyee a chaque sortie ou micro de l'appareil.
        static bool Audio(Guid boite, bool oui)
        {
            int n = 0; var e = (IEnum)new Enumerateur(); ICollection l; if (e.EnumAudioEndpoints(2, 0xF, out l) != 0) return false; uint nb; l.GetCount(out nb); var faits = new HashSet<string>();
            for (uint k = 0; k < nb; k++) try
                {
                    IAppareil p; IMagasin m; if (l.Item(k, out p) != 0 || p.OpenPropertyStore(0, out m) != 0) continue; var c = new CLE { g = new Guid("8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c"), n = 2 }; VAR v; if (m.GetValue(ref c, out v) != 0) continue; bool lui = v.vt == 72 && v.p != IntPtr.Zero && (Guid)Marshal.PtrToStructure(v.p, typeof(Guid)) == boite; PropVariantClear(ref v); if (!lui) continue;
                    object o; var g = typeof(ITopologie).GUID; if (p.Activate(ref g, 23, IntPtr.Zero, out o) != 0) continue; IPrise prise; string id; if (((ITopologie)o).GetConnector(0, out prise) != 0 || prise.GetDeviceIdConnectedTo(out id) != 0 || id == null || !faits.Add(id)) continue;
                    IAppareil q; if (e.GetDevice(id, out q) != 0) continue; g = typeof(IKsControl).GUID; if (q.Activate(ref g, 23, IntPtr.Zero, out o) != 0) continue; var x = new KS { g = new Guid("7fa06c40-b8f6-4c7e-8556-e8c33a12e54d"), id = oui ? 0 : 1, drapeaux = 1 }; int lus; if (((IKsControl)o).KsProperty(ref x, 24, IntPtr.Zero, 0, out lus) == 0) n++;
                }
                catch (COMException x) { Journal.Noter("bluetooth", x.Message); }
            return n > 0;
        }
        static void Couper(ulong adresse)
        {
            var p = new RADIO { taille = 4 }; IntPtr radio, f = BluetoothFindFirstRadio(ref p, out radio); if (f == IntPtr.Zero) return; BluetoothFindRadioClose(f); int lus; try { DeviceIoControl(radio, 0x41000C, ref adresse, 8, IntPtr.Zero, 0, out lus, IntPtr.Zero); } finally { W32.CloseHandle(radio); }
        }

        // --- chercher et jumeler un nouvel appareil ---
        public class Voisin { public string Nom, Genre, Souci; public bool EnCours; public DeviceInformation D; public string Signe { get { return Genre == "ordinateur" ? "portable" : Genre == "autre" ? "bluetooth" : Genre; } } }
        static readonly List<DeviceWatcher> chasse = new List<DeviceWatcher>(); static readonly Dictionary<string, Voisin> voisins = new Dictionary<string, Voisin>(); public static bool Cherche { get { return chasse.Count > 0; } }
        public static List<Voisin> Voisins { get { lock (voisins) return voisins.Values.OrderByDescending(v => v.EnCours).ThenByDescending(v => v.Genre == "casque" || v.Genre == "ecouteurs" || v.Genre == "enceinte").ThenBy(v => v.Genre == "autre").ThenBy(v => v.Nom).ToList(); } }
        public static void Chercher(bool oui)
        {
            if (oui == Cherche) return; if (!oui) { foreach (var w in chasse) try { w.Stop(); } catch (Exception) { } chasse.Clear(); Prevenir(); return; } lock (voisins) voisins.Clear();
            foreach (var q in new[] { BluetoothDevice.GetDeviceSelectorFromPairingState(false), BluetoothLEDevice.GetDeviceSelectorFromPairingState(false) }) try
                {
                    var w = DeviceInformation.CreateWatcher(q, Champs, DeviceInformationKind.AssociationEndpoint);
                    w.Added += (o, d) => { try { if (string.IsNullOrWhiteSpace(d.Name) || d.Pairing.IsPaired || !d.Pairing.CanPair) return; var p = d.Properties; lock (voisins) if (!voisins.Values.Any(v => v.Nom == d.Name)) voisins[d.Id] = new Voisin { D = d, Nom = d.Name.Trim(), Genre = GenreDe(d.Name, Lire(p, "System.Devices.Aep.Category", new string[0]) ?? new string[0], (uint)Lire(p, "System.Devices.Aep.Bluetooth.Cod.Major", (ushort)0) << 8 | Lire(p, "System.Devices.Aep.Bluetooth.Cod.Minor", (ushort)0), Lire(p, "System.Devices.Aep.Bluetooth.Le.Appearance", (ushort)0)) }; Prevenir(); } catch (Exception e) { Journal.Noter("bluetooth", e.Message); } };
                    w.Removed += (o, d) => { lock (voisins) voisins.Remove(d.Id); Prevenir(); }; w.Updated += (o, d) => { }; w.EnumerationCompleted += (o, d) => { }; w.Start(); chasse.Add(w);
                }
                catch (Exception e) { Journal.Noter("bluetooth", e); }
            Prevenir();
        }
        // « accord » recoit le code a comparer (ou null) et dit si on continue.
        public static async Task<bool> Jumeler(Voisin v, Func<string, bool> accord)
        {
            if (v.EnCours) return false; v.EnCours = true; v.Souci = null; Prevenir(); bool ok = false; try
            {
                var c = v.D.Pairing.Custom; Windows.Foundation.TypedEventHandler<DeviceInformationCustomPairing, DevicePairingRequestedEventArgs> f = (o, e) => { if (e.PairingKind == DevicePairingKinds.ConfirmOnly) e.Accept(); else if (e.PairingKind == DevicePairingKinds.ConfirmPinMatch) { var att = e.GetDeferral(); try { if (accord(e.Pin)) e.Accept(); } finally { att.Complete(); } } };
                c.PairingRequested += f; try { var r = await c.PairAsync(DevicePairingKinds.ConfirmOnly | DevicePairingKinds.ConfirmPinMatch).Fin(); ok = r.Status == DevicePairingResultStatus.Paired || r.Status == DevicePairingResultStatus.AlreadyPaired; if (!ok) Journal.Noter("jumelage", r.Status); } finally { c.PairingRequested -= f; }
            }
            catch (Exception e) { Journal.Noter("jumelage", e); }
            v.EnCours = false; if (!ok) v.Souci = Tr._("Refusé"); else lock (voisins) voisins.Remove(v.D.Id); Prevenir(); return ok;
        }

        // GlowUp.exe --bluetooth fichier [connecter|deconnecter nom] : la liste, ou une commande, pour verifier.
        public static void Diagnostiquer(string f, string ordre, string nom)
        {
            var t = System.Diagnostics.Stopwatch.StartNew(); var l = new StringBuilder(); Bascule += a => { lock (l) l.AppendLine(t.ElapsedMilliseconds + " ms bascule : " + a.Nom + " -> " + a.Connecte); }; Suivre(); while (!pret && t.ElapsedMilliseconds < 8000) Thread.Sleep(20); long lu = t.ElapsedMilliseconds; Piles().Wait(); lock (l) l.AppendLine("liste en " + lu + " ms, charges en " + (t.ElapsedMilliseconds - lu) + " ms");
            foreach (var a in Liste) lock (l) l.AppendLine((a.Connecte ? "* " : "  ") + a.Genre.PadRight(11) + a.Nom + (a.Pile >= 0 ? "  " + a.Pile + " %" : "") + "  vu " + (a.Vu == DateTime.MinValue ? "-" : a.Vu.ToString("dd/MM/yyyy")));
            if (ordre == "chercher") { Chercher(true); Thread.Sleep(9000); l.AppendLine("voisins : " + Voisins.Count + " dont casques, enceintes : " + Voisins.Count(v => v.Genre == "casque" || v.Genre == "ecouteurs" || v.Genre == "enceinte")); Chercher(false); }
            else if (ordre != null) { var a = Liste.FirstOrDefault(x => x.Nom == nom); long d = t.ElapsedMilliseconds; bool ok = a != null && (a.Connecte == (ordre == "connecter") || Basculer(a).Result); Thread.Sleep(600); lock (l) l.AppendLine(ordre + " " + nom + " : " + (a == null ? "inconnu" : ok ? "fait" : "echec " + a.Souci) + " en " + (t.ElapsedMilliseconds - d) + " ms"); }
            lock (l) File.WriteAllText(f, l.ToString(), Encoding.UTF8);
        }

        // --- Windows ---
        static DateTime Date(HEURE h) { try { return h.a < 1601 ? DateTime.MinValue : new DateTime(h.a, h.m, h.j, h.h, h.mi, h.s, DateTimeKind.Utc).ToLocalTime(); } catch (ArgumentException) { return DateTime.MinValue; } }
        static List<INFO> Classiques()
        {
            var r = new List<INFO>(); var c = new CRITERES { taille = Marshal.SizeOf(typeof(CRITERES)), authentifies = 1, connus = 1, connectes = 1 }; var i = new INFO { taille = Marshal.SizeOf(typeof(INFO)) }; IntPtr f = BluetoothFindFirstDevice(ref c, ref i); if (f == IntPtr.Zero) return r; do r.Add(i); while (BluetoothFindNextDevice(f, ref i)); BluetoothFindDeviceClose(f); return r;
        }
        [StructLayout(LayoutKind.Sequential)] struct HEURE { public ushort a, m, js, j, h, mi, s, ms; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct INFO { public int taille; public ulong Adresse; public uint Classe; public int Connecte, Connu, Authentifie; public HEURE Apercu, Usage; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)] public string Nom; }
        [StructLayout(LayoutKind.Sequential)] struct CRITERES { public int taille, authentifies, connus, inconnus, connectes, chercher; public byte duree; public IntPtr radio; }
        [StructLayout(LayoutKind.Sequential)] struct RADIO { public int taille; }
        [DllImport("bthprops.cpl", CharSet = CharSet.Unicode)] static extern IntPtr BluetoothFindFirstDevice(ref CRITERES c, ref INFO i); [DllImport("bthprops.cpl", CharSet = CharSet.Unicode)] static extern bool BluetoothFindNextDevice(IntPtr f, ref INFO i); [DllImport("bthprops.cpl")] static extern bool BluetoothFindDeviceClose(IntPtr f);
        [DllImport("bthprops.cpl", CharSet = CharSet.Unicode)] static extern int BluetoothGetDeviceInfo(IntPtr radio, ref INFO i); [DllImport("bthprops.cpl", CharSet = CharSet.Unicode)] static extern int BluetoothSetServiceState(IntPtr radio, ref INFO i, ref Guid service, int etat);
        [DllImport("bthprops.cpl")] static extern IntPtr BluetoothFindFirstRadio(ref RADIO p, out IntPtr radio); [DllImport("bthprops.cpl")] static extern bool BluetoothFindRadioClose(IntPtr f); [DllImport("kernel32.dll")] static extern bool DeviceIoControl(IntPtr h, uint code, ref ulong adresse, int n, IntPtr s, int ns, out int lus, IntPtr o);
        [DllImport("ole32.dll")] static extern int PropVariantClear(ref VAR v);
        [StructLayout(LayoutKind.Sequential, Pack = 4)] struct CLE { public Guid g; public uint n; } [StructLayout(LayoutKind.Explicit, Size = 24)] struct VAR { [FieldOffset(0)] public ushort vt; [FieldOffset(8)] public IntPtr p; } [StructLayout(LayoutKind.Sequential)] struct KS { public Guid g; public int id, drapeaux; }
        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IEnum { [PreserveSig] int EnumAudioEndpoints(int flux, int etats, out ICollection l); [PreserveSig] int GetDefaultAudioEndpoint(int flux, int role, out IAppareil p); [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IAppareil p); }
        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ICollection { [PreserveSig] int GetCount(out uint n); [PreserveSig] int Item(uint i, out IAppareil p); }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IAppareil { [PreserveSig] int Activate(ref Guid i, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); [PreserveSig] int OpenPropertyStore(int mode, out IMagasin m); }
        [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMagasin { [PreserveSig] int GetCount(out uint n); [PreserveSig] int GetAt(uint i, out CLE k); [PreserveSig] int GetValue(ref CLE k, out VAR v); }
        [ComImport, Guid("2A07407E-6497-4A18-9787-32F79BD0D98F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ITopologie { [PreserveSig] int GetConnectorCount(out uint n); [PreserveSig] int GetConnector(uint i, out IPrise p); }
        [ComImport, Guid("9C2C4058-23F5-41DE-877A-DF3AF236A09E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IPrise { int a(); int b(); int c(); int d(); int e(); int f(); int g(); [PreserveSig] int GetDeviceIdConnectedTo([MarshalAs(UnmanagedType.LPWStr)] out string id); }
        [ComImport, Guid("28F54685-06FD-11D2-B27A-00A0C9223196"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IKsControl { [PreserveSig] int KsProperty(ref KS p, int n, IntPtr d, int nd, out int lus); }
    }
}
