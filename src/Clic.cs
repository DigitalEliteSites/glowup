// GlowUp, le clic droit dans l'Explorateur et sur les fichiers du bureau : un menu en verre comme celui du Finder. C# 5 / WPF.
// Les actions sont celles de l'Explorateur lui-meme (ses raccourcis clavier) : annuler, corbeille et confirmations marchent comme d'habitude. Au moindre doute, le menu de Windows s'ouvre.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Accessibility;
using Path = System.IO.Path;

namespace GlowUp
{
    static class MenuFichier
    {
        [DllImport("oleacc.dll")] static extern int AccessibleObjectFromPoint(W32.POINT p, out IAccessible a, [MarshalAs(UnmanagedType.Struct)] out object c);
        const int Element = 34, Liste = 33;

        // Le clic est-il dans une liste de fichiers ? Tout le reste (volet, barre d'adresse, autres programmes) garde son menu.
        public static bool Concerne(IntPtr h, IntPtr racine, string classe) { return classe == "CabinetWClass" && W32.Classe(h) == "DirectUIHWND" && W32.Classe(W32.GetParent(h)) == "SHELLDLL_DefView"; }

        public static void Ouvrir(W32.POINT p, IntPtr fen)
        {
            bool ok = false; try { ok = Montrer(p, fen); } catch (COMException) { } catch (Microsoft.CSharp.RuntimeBinder.RuntimeBinderException) { } catch (InvalidCastException) { } catch (Exception e) { Journal.Noter("clic", e); } if (!ok) Natif(p);
        }
        static void Natif(W32.POINT p) { System.Windows.Forms.Cursor.Position = new System.Drawing.Point(p.X, p.Y); Fenetres.MenuWindows(); }

        static bool Montrer(W32.POINT p, IntPtr fen)
        {
            IAccessible a; object c; if (AccessibleObjectFromPoint(p, out a, out c) != 0 || a == null) return false; int role = Convert.ToInt32(a.get_accRole(c)); // une cellule ou un texte appartient a sa ligne
            for (int i = 0; i < 4 && role != Element && role != Liste; i++) { if (role != 41 && role != 42 && role != 40 && role != 29 && role != 28) return false; a = a.accParent as IAccessible; c = 0; if (a == null) return false; role = Convert.ToInt32(a.get_accRole(c)); } if (role != Element && role != Liste) return false;
            if (W32.GetForegroundWindow() != fen) { W32.keybd_event(0xE8, 0, 0, UIntPtr.Zero); W32.keybd_event(0xE8, 0, 2, UIntPtr.Zero); W32.SetForegroundWindow(fen); }
            dynamic v = CoupOeil.Vue(fen); if (v == null) return false; dynamic doc = v.Document; string dossier = null; try { dossier = doc.Folder.Self.Path; } catch (Exception) { } if (dossier != null && !Directory.Exists(dossier)) dossier = null; List<Article> l;
            if (role == Liste) { if (dossier == null) return false; try { a.accSelect(1, 0); } catch (Exception) { } l = Fond(fen, doc, dossier); }
            else
            {
                if ((Convert.ToInt32(a.get_accState(c)) & 2) == 0) a.accSelect(3, c); var f = new List<string>(); for (int i = 0; i < 14; i++) { f.Clear(); foreach (dynamic x in doc.SelectedItems()) f.Add((string)x.Path); if (f.Count > 0) break; System.Threading.Thread.Sleep(15); }
                if (f.Count == 0 || f.Any(x => !File.Exists(x) && !Directory.Exists(x))) return false; l = Fichiers(fen, f, dossier);
            }
            l.Add(Article.Sep); l.Add(Article.De(Tr._("Autres options de Windows…"), delegate { Natif(p); }).Avec("options")); MenuVerre.Ouvrir(p.X, p.Y, l, false, null); return true;
        }

        public static System.Windows.Media.Imaging.BitmapSource Apercu()
        {
            string d = Path.GetTempPath(), f = Path.Combine(d, "Photo.jpg"); File.WriteAllBytes(f, new byte[1]); try
            {
                var c = Spotlight.Fenetre(); System.Windows.Documents.TextElement.SetFontFamily(c, Police.Texte); Action<double, double, List<Article>> pose = (x, y, l) => { var h = MenuVerre.Apercu(x, y, l); System.Windows.Documents.TextElement.SetForeground(h, System.Windows.Media.Brushes.White); c.Children.Add(h); };
                MenuVerre.Essai = true; var un = Fichiers(IntPtr.Zero, new List<string> { f }, d); un.Add(Article.Sep); un.Add(Article.De(Tr._("Autres options de Windows…"), null).Avec("options")); pose(330, 170, un); var vide = Fond(IntPtr.Zero, null, d); vide.Add(Article.Sep); vide.Add(Article.De(Tr._("Autres options de Windows…"), null).Avec("options")); pose(720, 170, vide); return Dessin.Rendu(c, 1366, 768);
            }
            finally { File.Delete(f); }
        }

        static List<Article> Fichiers(IntPtr fen, List<string> f, string dossier)
        {
            string un = f.Count == 1 ? f[0] : null; bool range = un != null && Directory.Exists(un), docs = f.All(File.Exists); string ext = un == null ? "" : Path.GetExtension(un).ToLowerInvariant(); var l = new List<Article> { Touche(fen, Tr._("Ouvrir") + "\t↩", "", 0x0D, "ouvrir") };
            if (un != null && !range && Array.IndexOf(new[] { "", ".exe", ".lnk", ".url", ".bat", ".cmd", ".msi", ".com", ".scr" }, ext) < 0) l.Add(Article.Sous(Tr._("Ouvrir avec"), delegate { return Applications(un, ext); }).Avec("grille")); l.Add(Article.Sep);
            l.Add(Touche(fen, Tr._("Placer dans la corbeille") + "\t⌦", "", 0x2E, "poubelle")); l.Add(Article.Sep);
            l.Add(Touche(fen, Tr._("Lire les informations") + "\tAlt ↩", "!", 0x0D, "info")); if (un != null) l.Add(Touche(fen, Tr._("Renommer") + "\tF2", "", 0x71, "crayon")); l.Add(Article.De(un == null ? Tr._("Compresser ") + f.Count + Tr._(" éléments") : Tr._("Compresser « ") + Court(Path.GetFileName(un)) + Tr._(" »"), delegate { Compresser(f); }).Avec("boite")); if (dossier != null) l.Add(Article.De(Tr._("Dupliquer"), delegate { Task.Run(delegate { Dupliquer(fen, f, dossier); }); }).Avec("double"));
            if (un != null && !range) l.Add(Article.De(Tr._("Coup d’œil") + "\t" + Tr._("Espace"), delegate { CoupOeil.Ouvrir(un); }).Avec("oeil")); l.Add(Article.Sep);
            l.Add(Touche(fen, Tr._("Copier\tCtrl C"), "^", 0x43, "presse")); l.Add(Touche(fen, Tr._("Couper\tCtrl X"), "^", 0x58, "ciseaux")); l.Add(Article.De(Tr._("Copier le chemin"), delegate { try { Clipboard.SetText(string.Join("\r\n", f)); } catch (ExternalException) { } }).Avec("lien"));
            if (docs && (Pont.Relie && Encoche.Moi != null || MenuVerre.Essai)) { l.Add(Article.Sep); l.Add(Article.De(Tr._("Envoyer à l’iPhone"), delegate { Encoche.Moi.Envoyer(f); }).Avec("telephone")); } return l;
        }

        static List<Article> Fond(IntPtr fen, dynamic doc, string dossier)
        {
            var l = new List<Article> { Touche(fen, Tr._("Nouveau dossier") + "\tCtrl ⇧ N", "^+", 0x4E, "dossier") }; bool coller = false; try { coller = Clipboard.ContainsFileDropList(); } catch (ExternalException) { } if (coller) l.Add(Touche(fen, Tr._("Coller l’élément") + "\tCtrl V", "^", 0x56, "presse")); l.Add(Article.Sep);
            int mode = 0, taille = 0; try { mode = (int)doc.CurrentViewMode; taille = (int)doc.IconSize; } catch (Exception) { } Func<string, int, int, Article> vue = (n, m, t) => Article.Choix(n, mode == m && (t == 0 || taille == t), delegate { doc.CurrentViewMode = m; if (t > 0) doc.IconSize = t; });
            l.Add(Article.Sous(Tr._("Présentation"), delegate { return new[] { vue(Tr._("Grandes icônes"), 1, 96), vue(Tr._("Icônes"), 1, 48), vue(Tr._("Liste"), 3, 0), vue(Tr._("Détails"), 4, 0) }; }).Avec("grille")); string tri = ""; try { tri = (string)doc.SortColumns; } catch (Exception) { }
            Func<string, string, string, Article> par = (n, q, sens) => Article.Choix(n, tri.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0, delegate { doc.SortColumns = "prop:" + sens + q + ";"; }); l.Add(Article.Sous(Tr._("Trier par"), delegate { return new[] { par(Tr._("Nom"), "System.ItemNameDisplay", ""), par(Tr._("Date"), "System.DateModified", "-"), par(Tr._("Type"), "System.ItemTypeText", ""), par(Tr._("Taille"), "System.Size", "-") }; }).Avec("actions"));
            l.Add(Touche(fen, Tr._("Tout sélectionner\tCtrl A"), "^", 0x41, "fenetres")); l.Add(Article.Sep); l.Add(Touche(fen, Tr._("Lire les informations") + "\tAlt ↩", "!", 0x0D, "info"));
            l.Add(Article.De(Tr._("Ouvrir le Terminal ici"), delegate { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("wt.exe", "-d \"" + dossier.TrimEnd('\\') + "\"") { UseShellExecute = true }); } catch (System.ComponentModel.Win32Exception) { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("powershell.exe") { WorkingDirectory = dossier, UseShellExecute = true }); } }).Avec("invite")); return l;
        }
        static string Court(string n) { return n.Length > 26 ? n.Substring(0, 14) + "…" + n.Substring(n.Length - 10) : n; }

        // --- le raccourci part seulement quand la liste de fichiers a vraiment le clavier ---
        static Article Touche(IntPtr fen, string t, string mods, byte vk, string signe)
        {
            return Article.De(t, delegate
            {
                W32.SetForegroundWindow(fen); int n = 0; var m = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(15) }; m.Tick += delegate { if (CoupOeil.ListeActive(fen)) { m.Stop(); Clavier.Envoyer(mods, vk); } else if (++n > 40) { m.Stop(); Journal.Noter("clic", "liste sans clavier"); } }; m.Start();
            }).Avec(signe);
        }

        // --- compresser, dupliquer ---
        static string Libre(string d, string n, string ext) { string c = Path.Combine(d, n + ext); for (int i = 2; File.Exists(c) || Directory.Exists(c); i++) c = Path.Combine(d, n + " " + i + ext); return c; }
        public static void Compresser(List<string> f)
        {
            Task.Run(delegate
            {
                string cible = null; try
                {
                    string d = Path.GetDirectoryName(f[0]); cible = Libre(d, f.Count > 1 ? Tr._("Archive") : Directory.Exists(f[0]) ? Path.GetFileName(f[0]) : Path.GetFileNameWithoutExtension(f[0]), ".zip"); using (var z = ZipFile.Open(cible, ZipArchiveMode.Create)) foreach (var x in f) Ajouter(z, x, Path.GetFileName(x));
                }
                catch (Exception e) { Journal.Noter("compresser", e); if (cible != null) try { File.Delete(cible); } catch (IOException) { } Fenetres.Dire(delegate { MessageBox.Show(Tr._("Impossible de compresser : un fichier est ouvert ailleurs, ou le dossier est protégé."), "GlowUp"); }); }
            });
        }
        static void Ajouter(ZipArchive z, string x, string nom)
        {
            if (File.Exists(x)) { z.CreateEntryFromFile(x, nom, CompressionLevel.Optimal); return; } if ((File.GetAttributes(x) & FileAttributes.ReparsePoint) != 0) return; var dedans = Directory.GetFileSystemEntries(x); if (dedans.Length == 0) z.CreateEntry(nom + "/"); foreach (var y in dedans) Ajouter(z, y, nom + "/" + Path.GetFileName(y));
        }
        static void Dupliquer(IntPtr fen, List<string> f, string d) { try { W32.Dupliquer(fen, f, d); } catch (Exception e) { Journal.Noter("dupliquer", e); } }

        // --- « Ouvrir avec » : les applications que Windows propose pour ce genre de fichier ---
        [ComImport, Guid("973810AE-9599-4B88-9E4D-6EE98C9552DA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IEnumeration { [PreserveSig] int Next(uint n, [MarshalAs(UnmanagedType.Interface)] out IApplication a, out uint lu); }
        [ComImport, Guid("F04061AC-1659-4A3F-A954-775AA57FC083"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IApplication { [PreserveSig] int GetName([MarshalAs(UnmanagedType.LPWStr)] out string n); [PreserveSig] int GetUIName([MarshalAs(UnmanagedType.LPWStr)] out string n); [PreserveSig] int GetIconLocation([MarshalAs(UnmanagedType.LPWStr)] out string f, out int i); [PreserveSig] int IsRecommended(); [PreserveSig] int MakeDefault([MarshalAs(UnmanagedType.LPWStr)] string d); [PreserveSig] int Invoke([MarshalAs(UnmanagedType.Interface)] object donnees); }
        [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IElement { [PreserveSig] int BindToHandler(IntPtr b, ref Guid h, ref Guid i, [MarshalAs(UnmanagedType.Interface)] out object o); }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHAssocEnumHandlers(string ext, int filtre, out IEnumeration e);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHCreateItemFromParsingName(string f, IntPtr b, ref Guid i, [MarshalAs(UnmanagedType.Interface)] out IElement e);
        static IEnumerable<Article> Applications(string f, string ext)
        {
            var l = new List<Article>(); IEnumeration e; if (SHAssocEnumHandlers(ext, 1, out e) == 0 && e != null)
            {
                IApplication a; uint n; while (l.Count < 12 && e.Next(1, out a, out n) == 0 && n == 1) { string nom; if (a.GetUIName(out nom) != 0 || string.IsNullOrEmpty(nom) || l.Any(x => x.Texte == nom)) continue; var k = a; l.Add(Article.De(nom, delegate { Lancer(k, f); })); }
            }
            if (l.Count > 0) l.Add(Article.Sep); l.Add(Article.De(Tr._("Autre…"), delegate { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("rundll32.exe", "shell32.dll,OpenAs_RunDLL " + f) { UseShellExecute = false }); })); return l;
        }
        static void Lancer(IApplication a, string f)
        {
            var i = typeof(IElement).GUID; IElement e; if (SHCreateItemFromParsingName(f, IntPtr.Zero, ref i, out e) != 0) return; var h = new Guid("B8C0BD9F-ED24-455C-83E6-D5390C4FE8C4"); var d = new Guid("0000010E-0000-0000-C000-000000000046"); object o; if (e.BindToHandler(IntPtr.Zero, ref h, ref d, out o) == 0) a.Invoke(o);
        }
    }
}
