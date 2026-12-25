# Traduit verre.hlsl pour la carte graphique (compilateur fourni avec Windows) et l'ecrit dans Nuanceur.cs.
$d = Split-Path -Parent $MyInvocation.MyCommand.Path
Add-Type -TypeDefinition @'
using System; using System.Runtime.InteropServices; using System.Text;
public static class Hlsl {
    [Guid("8BA5FB08-5195-40e2-AC58-0D989C3A0102"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IBlob { [PreserveSig] IntPtr Debut(); [PreserveSig] UIntPtr Taille(); }
    [DllImport("d3dcompiler_47.dll")] static extern int D3DCompile(byte[] s, UIntPtr n, string nom, IntPtr m, IntPtr i, string entree, string cible, uint f1, uint f2, out IBlob code, out IBlob err);
    static byte[] Lire(IBlob b) { var r = new byte[(int)b.Taille().ToUInt32()]; Marshal.Copy(b.Debut(), r, 0, r.Length); return r; }
    public static byte[] Compiler(string t) { var s = Encoding.ASCII.GetBytes(t); IBlob c, e; int h = D3DCompile(s, new UIntPtr((uint)s.Length), "verre", IntPtr.Zero, IntPtr.Zero, "main", "ps_3_0", 1u << 15, 0, out c, out e); if (h < 0) throw new Exception(Encoding.ASCII.GetString(Lire(e))); return Lire(c); }
}
'@
$o = [Hlsl]::Compiler([IO.File]::ReadAllText("$d\verre.hlsl", [Text.Encoding]::ASCII))
$t = "// Fait par compiler-verre.ps1 a partir de verre.hlsl : ne pas modifier a la main.`r`nnamespace GlowUp { static class Nuanceur { public const string Verre = `"" + [Convert]::ToBase64String($o) + "`"; } }`r`n"
[IO.File]::WriteAllText("$d\Nuanceur.cs", $t, (New-Object Text.UTF8Encoding $false)); "verre : $($o.Length) octets"
