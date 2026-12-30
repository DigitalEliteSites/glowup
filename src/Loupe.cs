// GlowUp, la loupe : donne l'image de l'ecran sans certaines fenetres, pour que le verre montre ce qu'il y a derriere lui. C# 5.
// Elle tourne dans un petit programme a part (GlowUp.exe --verre) : la loupe de Windows peut planter, et GlowUp ne doit jamais tomber avec elle.
// Elle ne connait que deux choses : le rectangle demande et l'image rendue, dans une memoire partagee. Rien n'est ecrit ni garde.
using System;
using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Threading;

namespace GlowUp
{
    static class Loupe
    {
        // La memoire partagee : [0] ordre, [1..4] rectangle, [5] nombre de fenetres a ignorer, [6] reponse, puis les fenetres (64 bits), puis l'image.
        public const int Fenetres = 64, MaxFenetres = 48, Pixels = 1024, Relever = 1, Finir = 2, Pareille = 1, Changee = 2, Refusee = 3;

        [StructLayout(LayoutKind.Sequential)] struct Cadre { public int G, H, D, B; }
        [StructLayout(LayoutKind.Sequential)] struct Tete { public uint L, H; public Guid F; public uint Pas, Debut; public UIntPtr N; }
        [StructLayout(LayoutKind.Sequential)] struct Message { public IntPtr H; public uint M; public IntPtr W, L; public uint T; public int X, Y; public uint P; }
        delegate bool Recu(IntPtr h, IntPtr source, Tete ts, IntPtr but, Tete tb, Cadre a, Cadre b, IntPtr c);
        [DllImport("Magnification.dll")] static extern bool MagInitialize();
        [DllImport("Magnification.dll")] static extern bool MagSetWindowSource(IntPtr h, Cadre r);
        [DllImport("Magnification.dll")] static extern bool MagSetWindowFilterList(IntPtr h, uint mode, int n, IntPtr[] l);
        [DllImport("Magnification.dll")] static extern bool MagSetImageScalingCallback(IntPtr h, Recu r);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateWindowEx(int ex, string c, string n, int s, int x, int y, int l, int h, IntPtr p, IntPtr m, IntPtr i, IntPtr d);
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, int cle, byte a, int f);
        [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool PeekMessage(out Message m, IntPtr h, uint a, uint b, uint r);
        [DllImport("user32.dll")] static extern IntPtr DispatchMessage(ref Message m);
        [DllImport("kernel32.dll")] static extern uint SetErrorMode(uint m);
        [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)] static extern int memcmp(IntPtr a, IntPtr b, UIntPtr n);
        [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)] static extern IntPtr memcpy(IntPtr a, IntPtr b, UIntPtr n);

        static IntPtr mem, hote, loupe; static int l, h, reponse; static bool neuve; static Recu rappel;
        class Parent : WaitHandle { public Parent(IntPtr p) { SafeWaitHandle = new Microsoft.Win32.SafeHandles.SafeWaitHandle(p, false); } }

        public static int Servir(string nom, int pid)
        {
            SetErrorMode(0x8003); using (var p = Process.GetProcessById(pid)) using (var m = MemoryMappedFile.OpenExisting(nom)) using (var v = m.CreateViewAccessor()) using (var demande = EventWaitHandle.OpenExisting(nom + "-d")) using (var rendue = EventWaitHandle.OpenExisting(nom + "-r"))
            {
                mem = v.SafeMemoryMappedViewHandle.DangerousGetHandle(); if (!MagInitialize()) return 2; hote = CreateWindowEx(0x08080080, "Static", "GlowUp - loupe", unchecked((int)0x80000000), 0, 0, 0, 0, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); if (hote == IntPtr.Zero) return 3; SetLayeredWindowAttributes(hote, 0, 255, 2); rappel = Recevoir;
                var qui = new WaitHandle[] { demande, new Parent(p.Handle) }; IntPtr[] avant = null; rendue.Set(); int vide = 0; while (true)
                {
                    int k = WaitHandle.WaitAny(qui, 400); Message t; while (PeekMessage(out t, IntPtr.Zero, 0, 0, 1)) DispatchMessage(ref t);
                    if (k == 1) return 0; if (k == WaitHandle.WaitTimeout) { if (++vide > 300) return 0; continue; } vide = 0; if (Marshal.ReadInt32(mem) == Finir) return 0; // deux minutes sans demande : elle s'en va d'elle-meme
                    int x = Marshal.ReadInt32(mem, 4), y = Marshal.ReadInt32(mem, 8), nl = Marshal.ReadInt32(mem, 12), nh = Marshal.ReadInt32(mem, 16), n = Math.Min(MaxFenetres, Marshal.ReadInt32(mem, 20)); var f = new IntPtr[n]; for (int i = 0; i < n; i++) f[i] = new IntPtr(Marshal.ReadInt64(mem, Fenetres + i * 8));
                    // Une loupe neuve pour chaque taille : en changer la taille fait planter celle de Windows.
                    if (loupe == IntPtr.Zero || nl != l || nh != h) { if (loupe != IntPtr.Zero) DestroyWindow(loupe); l = nl; h = nh; loupe = CreateWindowEx(0, "Magnifier", "GlowUp - loupe", 0x40000000, 0, 0, l, h, hote, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); if (loupe == IntPtr.Zero || !MagSetImageScalingCallback(loupe, rappel)) return 4; avant = null; neuve = true; }
                    if (avant == null || !Pareils(avant, f)) { MagSetWindowFilterList(loupe, 0, n, f); avant = f; } reponse = Refusee; MagSetWindowSource(loupe, new Cadre { G = x, H = y, D = x + l, B = y + h }); Marshal.WriteInt32(mem, 24, reponse); rendue.Set();
                }
            }
        }
        static bool Pareils(IntPtr[] a, IntPtr[] b) { if (a.Length != b.Length) return false; for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false; return true; }
        static bool Recevoir(IntPtr w, IntPtr src, Tete ts, IntPtr but, Tete tb, Cadre a, Cadre b, IntPtr c)
        {
            if (src == IntPtr.Zero || ts.L != l || ts.H != h || ts.N.ToUInt64() < (ulong)ts.Pas * ts.H) return true; int n = l * 4; var d = mem + Pixels;
            if (ts.Pas == n) { var t = new UIntPtr((uint)(n * h)); if (!neuve && memcmp(src, d, t) == 0) { reponse = Pareille; return true; } memcpy(d, src, t); } else for (int j = 0; j < h; j++) memcpy(d + j * n, src + (int)(j * ts.Pas), new UIntPtr((uint)n)); neuve = false; reponse = Changee; return true;
        }
    }

    // Le cote GlowUp : lance la loupe quand une plaque s'ouvre, lui demande une image, s'en passe si elle ne repond plus.
    class Aide : IDisposable
    {
        readonly string nom = "Local\\GlowUp-verre-" + Guid.NewGuid().ToString("N"); readonly MemoryMappedFile m; readonly MemoryMappedViewAccessor v; readonly EventWaitHandle demande, rendue; readonly Process p; readonly Stopwatch age = Stopwatch.StartNew(); public readonly IntPtr Mem; public readonly long Place; bool prete;
        public Aide(int l, int h)
        {
            Place = Loupe.Pixels + (long)l * h * 4; m = MemoryMappedFile.CreateNew(nom, Place); v = m.CreateViewAccessor(); Mem = v.SafeMemoryMappedViewHandle.DangerousGetHandle(); demande = new EventWaitHandle(false, EventResetMode.AutoReset, nom + "-d"); rendue = new EventWaitHandle(false, EventResetMode.AutoReset, nom + "-r");
            p = Process.Start(new ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location, "--verre " + nom + " " + Process.GetCurrentProcess().Id) { UseShellExecute = false, CreateNoWindow = true });
        }
        public bool Partie { get { return p.HasExited; } } public bool Sage { get { return p.HasExited && p.ExitCode == 0; } } // partie d'elle-meme, faute de travail : ce n'est pas une panne
        public bool Prete { get { if (!prete) { prete = rendue.WaitOne(0); if (!prete && age.ElapsedMilliseconds > 15000) throw new TimeoutException("la loupe ne demarre pas"); } return prete; } }
        public int Demander(int x, int y, int l, int h, IntPtr[] f)
        {
            int n = Math.Min(Loupe.MaxFenetres, f.Length); Marshal.WriteInt32(Mem, Loupe.Relever); Marshal.WriteInt32(Mem, 4, x); Marshal.WriteInt32(Mem, 8, y); Marshal.WriteInt32(Mem, 12, l); Marshal.WriteInt32(Mem, 16, h); Marshal.WriteInt32(Mem, 20, n); for (int i = 0; i < n; i++) Marshal.WriteInt64(Mem, Loupe.Fenetres + i * 8, f[i].ToInt64());
            demande.Set(); for (int i = 0; i < 40; i++) { if (rendue.WaitOne(50)) return Marshal.ReadInt32(Mem, 24); if (p.HasExited) break; } throw new TimeoutException("la loupe ne repond plus");
        }
        public void Dispose() { try { if (!p.HasExited) { Marshal.WriteInt32(Mem, Loupe.Finir); demande.Set(); if (!p.WaitForExit(400)) p.Kill(); } } catch (Exception) { } p.Dispose(); demande.Dispose(); rendue.Dispose(); v.Dispose(); m.Dispose(); }
    }
}
