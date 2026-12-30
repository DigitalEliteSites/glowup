// GlowUp, les sorties et les micros du PC : la liste, et celui qui sert. Tout reste sur le PC. C# 5.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace GlowUp
{
    class Branche { public string Id, Nom, Genre; public bool Ici; }

    static class Sorties
    {
        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown), ComImport]
        interface IEnumerateur { [PreserveSig] int EnumAudioEndpoints(int flux, int etat, out ICollection_ c); [PreserveSig] int GetDefaultAudioEndpoint(int flux, int role, out IPeripherique p); }
        [Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown), ComImport]
        interface ICollection_ { [PreserveSig] int GetCount(out int n); [PreserveSig] int Item(int i, out IPeripherique p); }
        [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown), ComImport]
        interface IPeripherique { int Activate(); [PreserveSig] int OpenPropertyStore(int acces, out IFiche f); [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id); }
        [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown), ComImport]
        interface IFiche { int a(); int b(); [PreserveSig] int GetValue(ref CLE k, out VALEUR v); }
        [StructLayout(LayoutKind.Sequential, Pack = 4)] struct CLE { public Guid Id; public int N; }
        [StructLayout(LayoutKind.Sequential)] struct VALEUR { public ushort Vt, a, b, c; public IntPtr V, W; }
        // Le reglage que Windows utilise lui-meme pour changer de sortie.
        [Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown), ComImport]
        interface IPolitique { int a(); int b(); int c(); int d(); int e(); int f(); int g(); int h(); int i(); int j(); [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role); }
        [ComImport, Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")] class Politique { }
        [DllImport("ole32.dll")] static extern int PropVariantClear(ref VALEUR v);

        static readonly Guid nom = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), forme = new Guid("1DA5D803-D492-4EDD-8C23-E0C0FFEE7F0E");
        static string Texte(IFiche f, Guid g, int n) { VALEUR v; var k = new CLE { Id = g, N = n }; if (f.GetValue(ref k, out v) != 0) return ""; try { return v.Vt == 31 ? Marshal.PtrToStringUni(v.V) ?? "" : ""; } finally { PropVariantClear(ref v); } }
        // « entree » : les micros ; sinon les sorties. Celui qui sert est devant.
        public static List<Branche> Liste(bool entree)
        {
            var l = new List<Branche>(); try
            {
                var e = (IEnumerateur)new Enumerateur(); int flux = entree ? 1 : 0; ICollection_ c; IPeripherique p; string ici = ""; if (e.GetDefaultAudioEndpoint(flux, 1, out p) == 0) p.GetId(out ici); if (e.EnumAudioEndpoints(flux, 1, out c) != 0) return l; int n; c.GetCount(out n);
                for (int i = 0; i < n; i++)
                {
                    IFiche f; string id; if (c.Item(i, out p) != 0 || p.GetId(out id) != 0 || p.OpenPropertyStore(0, out f) != 0) continue; string sorte = Texte(f, nom, 2), tout = Texte(f, nom, 14); VALEUR v; var k = new CLE { Id = forme, N = 0 }; int fo = f.GetValue(ref k, out v) == 0 && v.Vt == 19 ? (int)(v.V.ToInt64() & 0xFF) : 0; int a = tout.LastIndexOf('('); string chez = a > 0 ? tout.Substring(a + 1).TrimEnd(')') : "";
                    bool casque = fo == 3 || fo == 5; l.Add(new Branche { Id = id, Nom = casque && chez.Length > 0 ? chez.Replace("Hands-Free", "").Replace("Stereo", "").Trim() : sorte.Length > 0 ? sorte : tout, Genre = entree ? "micro" : casque ? (System.Text.RegularExpressions.Regex.IsMatch(tout, "airpods|buds|tws|pods|couteur", System.Text.RegularExpressions.RegexOptions.IgnoreCase) ? "ecouteurs" : "casque") : fo == 9 ? "bureau" : "enceinte", Ici = id == ici });
                }
            }
            catch (COMException x) { Journal.Noter("sorties", x.Message); }
            return l.OrderByDescending(x => x.Ici).ToList();
        }
        public static bool Choisir(string id)
        {
            try { var p = (IPolitique)new Politique(); int r = p.SetDefaultEndpoint(id, 0); p.SetDefaultEndpoint(id, 1); p.SetDefaultEndpoint(id, 2); return r == 0; } catch (Exception e) { Journal.Noter("sorties", e.Message); return false; }
        }
    }
}
