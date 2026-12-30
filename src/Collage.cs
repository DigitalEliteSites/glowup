// GlowUp, coller un texte dans la fenetre de devant, puis rendre a l'utilisateur ce qu'il avait copie. C# 5.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Interop;

namespace GlowUp
{
    static class Collage
    {
        static IntPtr Poignee { get { return Barre.Moi == null ? IntPtr.Zero : new WindowInteropHelper(Barre.Moi).Handle; } }
        public static async Task<bool> Coller(string t, IntPtr? fen = null)
        {
            if (!Clavier.Permis) return false;
            for (int i = 0; i < 25 && new[] { 0x10, 0x11, 0x12, 0x5B, 0x5C }.Any(k => (W32.GetAsyncKeyState(k) & 0x8000) != 0); i++) await Task.Delay(40); // une touche encore enfoncee changerait le raccourci
            var h = fen ?? Poignee; var avant = await Task.Run(delegate { return Tampon.Prendre(h); }); if (!Tampon.Mettre(h, t)) return false; await Task.Delay(40); Clavier.Envoyer("^", 0x56); await Task.Delay(650); await Task.Run(delegate { Tampon.Rendre(h, avant); }); return true;
        }
    }

    // Le presse-papiers, pris en entier (texte, image, fichiers, mise en forme) puis rendu. Ce que GlowUp y passe n'entre pas dans l'historique de Windows.
    static class Tampon
    {
        [DllImport("user32.dll", SetLastError = true)] static extern bool OpenClipboard(IntPtr h); [DllImport("user32.dll")] static extern bool CloseClipboard(); [DllImport("user32.dll")] static extern bool EmptyClipboard(); [DllImport("user32.dll")] static extern uint EnumClipboardFormats(uint f); [DllImport("user32.dll")] static extern IntPtr GetClipboardData(uint f); [DllImport("user32.dll")] static extern IntPtr SetClipboardData(uint f, IntPtr m); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterClipboardFormat(string n);
        [DllImport("kernel32.dll")] static extern IntPtr GlobalAlloc(uint f, UIntPtr n); [DllImport("kernel32.dll")] static extern IntPtr GlobalLock(IntPtr m); [DllImport("kernel32.dll")] static extern bool GlobalUnlock(IntPtr m); [DllImport("kernel32.dll")] static extern UIntPtr GlobalSize(IntPtr m); [DllImport("kernel32.dll")] static extern IntPtr GlobalFree(IntPtr m);
        static bool Entrer(IntPtr h) { for (int i = 0; i < 25; i++) { if (OpenClipboard(h)) return true; Thread.Sleep(20); } return false; }
        static bool Poser(uint f, byte[] o) { var m = GlobalAlloc(2, new UIntPtr((uint)Math.Max(1, o.Length))); if (m == IntPtr.Zero) return false; var p = GlobalLock(m); Marshal.Copy(o, 0, p, o.Length); GlobalUnlock(m); if (SetClipboardData(f, m) != IntPtr.Zero) return true; GlobalFree(m); return false; }
        static void Discretement() { Poser(RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing"), new byte[4]); Poser(RegisterClipboardFormat("CanIncludeInClipboardHistory"), new byte[4]); Poser(RegisterClipboardFormat("CanUploadToCloudClipboard"), new byte[4]); }

        public static List<KeyValuePair<uint, byte[]>> Prendre(IntPtr h)
        {
            var l = new List<KeyValuePair<uint, byte[]>>(); if (!Entrer(h)) return null; try
            {
                long total = 0; for (uint f = EnumClipboardFormats(0); f != 0; f = EnumClipboardFormats(f))
                {
                    if (f == 2 || f == 3 || f == 9 || f == 14 || f >= 0x80 && f <= 0x8E || f >= 0x300 && f <= 0x3FF) continue; // des dessins de Windows, pas des octets : l'image existe aussi en version simple
                    var m = GetClipboardData(f); if (m == IntPtr.Zero) continue; long n = (long)GlobalSize(m).ToUInt64(); if (n <= 0 || total + n > 96L << 20) continue; var p = GlobalLock(m); if (p == IntPtr.Zero) continue; var o = new byte[n]; Marshal.Copy(p, o, 0, o.Length); GlobalUnlock(m); total += n; l.Add(new KeyValuePair<uint, byte[]>(f, o));
                }
            }
            finally { CloseClipboard(); } return l;
        }
        public static bool Mettre(IntPtr h, string t) { if (!Entrer(h)) return false; try { EmptyClipboard(); bool ok = Poser(13, Encoding.Unicode.GetBytes(Regex.Replace(t, "\r?\n", "\r\n") + "\0")); Discretement(); return ok; } finally { CloseClipboard(); } }
        public static void Rendre(IntPtr h, List<KeyValuePair<uint, byte[]>> l) { if (l == null || !Entrer(h)) return; try { EmptyClipboard(); foreach (var x in l) Poser(x.Key, x.Value); if (l.Count > 0) Discretement(); } finally { CloseClipboard(); } }
    }
}
