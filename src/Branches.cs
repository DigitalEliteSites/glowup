// GlowUp, appareils branches : une souris reliee par un fil ou par une petite cle USB n'est pas en Bluetooth, mais elle compte aussi.
// Windows donne la liste des souris et previent quand quelque chose se branche : aucune lecture repetee. Le pave tactile n'en fait pas partie. C# 5.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace GlowUp
{
    static partial class Bt
    {
        [StructLayout(LayoutKind.Sequential)] struct ENTREE { public IntPtr Poignee; public uint Sorte; }
        [DllImport("user32.dll", SetLastError = true)] static extern uint GetRawInputDeviceList([Out] ENTREE[] l, ref uint n, uint taille);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern uint GetRawInputDeviceInfo(IntPtr h, uint quoi, StringBuilder s, ref uint n);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern SafeFileHandle CreateFile(string nom, uint acces, uint partage, IntPtr s, uint mode, uint attributs, IntPtr m);
        [DllImport("hid.dll")] static extern bool HidD_GetProductString(SafeFileHandle h, byte[] b, int taille);

        static readonly object verrou = new object(); static List<Appareil> fils = new List<Appareil>();
        public static List<Appareil> Fils { get { return exemple != null ? new List<Appareil>() : fils; } }

        // Relit la liste des souris branchees ; « dire » : annonce celle qui arrive ou qui part.
        public static void Brancher(bool dire)
        {
            Task.Run(delegate
            {
                try
                {
                    var bouge = new List<Appareil>(); lock (verrou)
                    {
                        var vues = Branchees(Chemins(), Produit); var suite = new List<Appareil>(); foreach (var v in vues) { v.Vrai = v.Nom; v.Nom = Surnom(v) ?? v.Nom; var a = fils.FirstOrDefault(x => x.Id == v.Id); if (a == null) { a = v; bouge.Add(a); } suite.Add(a); }
                        foreach (var a in fils.Where(x => !suite.Contains(x))) { a.Connecte = false; bouge.Add(a); } if (bouge.Count == 0) return; fils = suite;
                    }
                    if (dire && Bascule != null) foreach (var a in bouge) Bascule(a); Prevenir();
                }
                catch (Exception e) { Journal.Noter("souris", e); }
            });
        }
        static List<string> Chemins()
        {
            var r = new List<string>(); uint n = 0, t = (uint)Marshal.SizeOf(typeof(ENTREE)); GetRawInputDeviceList(null, ref n, t); if (n == 0) return r; var l = new ENTREE[n + 4]; n = (uint)l.Length; uint lus = GetRawInputDeviceList(l, ref n, t); if (lus == uint.MaxValue) return r;
            for (int i = 0; i < lus; i++) { if (l[i].Sorte != 0) continue; uint k = 512; var s = new StringBuilder(512); uint c = GetRawInputDeviceInfo(l[i].Poignee, 0x20000007, s, ref k); if (c != uint.MaxValue && s.Length > 0) r.Add(s.ToString()); } return r;
        }
        static string Produit(string chemin)
        {
            using (var h = CreateFile(chemin, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero)) { var b = new byte[254]; return h.IsInvalid || !HidD_GetProductString(h, b, b.Length) ? "" : Encoding.Unicode.GetString(b).Split('\0')[0].Trim(); }
        }

        // Un chemin USB porte « VID_xxxx&PID_xxxx » juste apres HID# ; le pave tactile et les souris Bluetooth, non. Un meme appareil a souvent plusieurs entrees : une seule ligne.
        static readonly Regex usb = new Regex(@"^\\\\\?\\HID#VID_([0-9A-F]{4})&PID_([0-9A-F]{4})", RegexOptions.IgnoreCase), pas = new Regex("keyboard|clavier|touch ?pad|trackpoint|tablet|digiti|virtual|gamepad|controller", RegexOptions.IgnoreCase), vide = new Regex(@"^(usb|hid|2\.?4 ?g(hz)?|wireless|wired|optical|gaming|receiver|nano|dongle|compliant|device|mouse|composite|\W|_|\d)*$", RegexOptions.IgnoreCase), queue = new Regex("( (usb|wireless|wired|optical|gaming|mouse|receiver))+$", RegexOptions.IgnoreCase);
        public static List<Appareil> Branchees(IEnumerable<string> chemins, Func<string, string> produit)
        {
            var r = new List<Appareil>(); foreach (var c in chemins)
            {
                var m = usb.Match(c); if (!m.Success) continue; string id = (m.Groups[1].Value + m.Groups[2].Value).ToUpperInvariant(); if (id == "046DC231" || id == "046DC232" || r.Any(a => a.Id == id)) continue; // les deux souris fictives de Logitech
                string n = Regex.Replace(produit(c) ?? "", @"\s+", " ").Trim(); if (pas.IsMatch(n)) continue; r.Add(new Appareil { Id = id, Genre = "souris", Nom = n.Length < 2 || vide.IsMatch(n) ? Tr._("Souris") : queue.Replace(n, ""), Connecte = true, Fil = true });
            }
            return r;
        }
        // Pour l'autotest : des chemins comme Windows les donne, sans rien brancher.
        public static string Verifier()
        {
            var c = new Dictionary<string, string> { { @"\\?\HID#ELAN0709&Col01#5&1&0&0000#{x}", "" }, { @"\\?\HID#{00001812-0000-1000-8000-00805f9b34fb}_Dev_VID&02046d_PID&b031&Col01#9&1#{x}", "MX" }, { @"\\?\HID#VID_046D&PID_C52B&MI_01&Col01#8&1#{x}", "USB Receiver" }, { @"\\?\HID#VID_046D&PID_C52B&MI_02#8&2#{x}", "USB Receiver" }, { @"\\?\HID#VID_046D&PID_C092&MI_00#8&3#{x}", "G102 LIGHTSYNC Gaming Mouse" }, { @"\\?\HID#VID_258A&PID_002A&MI_01&Col05#8&4#{x}", "Gaming Keyboard" }, { @"\\?\HID#VID_046D&PID_C231#8&5#{x}", "" } };
            return string.Join(", ", Branchees(c.Keys, k => c[k]).Select(a => a.Nom));
        }
        public static int Presentes { get { return Branchees(Chemins(), Produit).Count; } }
    }
}
