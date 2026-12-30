// GlowUp, le volume de chaque application, pour les Reglages. Le volume de l'ordinateur, lui, est dans Audio.cs. C# 5.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace GlowUp
{
    // Les peripheriques audio de Windows. Un seul type pour tout GlowUp : Windows rend toujours le meme objet, et deux types differents se le disputeraient.
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerateur { }

    static partial class Sourdine
    {
        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown), ComImport]
        interface IEnumerateur { int a(); [PreserveSig] int GetDefaultAudioEndpoint(int flux, int role, out IPeripherique p); }
        [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown), ComImport]
        interface IPeripherique { [PreserveSig] int Activate(ref Guid i, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
        [Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown), ComImport]
        interface IGestion { int a(); int b(); [PreserveSig] int GetSessionEnumerator(out IListe l); }
        [Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown), ComImport]
        interface IListe { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetSession(int i, [MarshalAs(UnmanagedType.IUnknown)] out object s); }
        [Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown), ComImport]
        interface ISeance { [PreserveSig] int GetState(out int e); int b(); int c(); int d(); int e(); int f(); int g(); int h(); int i(); [PreserveSig] int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string s); [PreserveSig] int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string s); [PreserveSig] int GetProcessId(out uint p); [PreserveSig] int IsSystemSoundsSession(); }
        [Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown), ComImport]
        interface ISon { [PreserveSig] int SetMasterVolume(float v, IntPtr ctx); [PreserveSig] int GetMasterVolume(out float v); }

        static IEnumerable<object> Seances()
        {
            IPeripherique p; object o; IListe l; int n; var g = typeof(IGestion).GUID; if (((IEnumerateur)new Enumerateur()).GetDefaultAudioEndpoint(0, 1, out p) != 0 || p.Activate(ref g, 23, IntPtr.Zero, out o) != 0 || ((IGestion)o).GetSessionEnumerator(out l) != 0 || l.GetCount(out n) != 0) yield break;
            for (int i = 0; i < n; i++) { object s; if (l.GetSession(i, out s) == 0 && s != null) yield return s; }
        }
        // --- le volume de chaque application, pour les Reglages : une application qui a plusieurs sons ne compte qu'une fois ---
        public class Canal { public string Nom, Chemin; public double Volume; public bool Joue; internal readonly List<object> Sons = new List<object>(); }
        public static List<Canal> Canaux()
        {
            var r = new List<Canal>(); foreach (var o in Seances())
            {
                var s = o as ISeance; var son = o as ISon; int etat; uint p; float v; if (s == null || son == null || s.GetState(out etat) != 0 || etat == 2 || son.GetMasterVolume(out v) != 0) continue; bool sys = s.IsSystemSoundsSession() == 0; string nom = null, f = null; if (sys) nom = Tr._("Sons de Windows"); else if (s.GetProcessId(out p) != 0 && p == 0) continue; else { nom = Processus.Nommer(p, out f); if (nom == null || nom == "audiodg") continue; }
                var c = r.FirstOrDefault(x => x.Nom == nom); if (c == null) { c = new Canal { Nom = nom, Chemin = f, Volume = v }; r.Add(c); } c.Joue |= etat == 1; if (etat == 1) c.Volume = v; c.Sons.Add(o);
            }
            return r.OrderByDescending(x => x.Joue).ThenBy(x => x.Nom, StringComparer.CurrentCultureIgnoreCase).ToList();
        }
        public static void Doser(Canal c, double v) { Task.Run(delegate { foreach (var o in c.Sons) try { ((ISon)o).SetMasterVolume((float)Math.Max(0, Math.Min(1, v)), IntPtr.Zero); } catch (Exception e) { Journal.Noter("volume", e.Message); } }); }
    }
}
