// GlowUp, revenir apres l'avoir quitte : un raccourci dans le menu Demarrer (avec Ctrl Alt G), et une petite carte « Ramener » au moment ou l'on quitte. C# 5 / WPF.
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace GlowUp
{
    static class Lien
    {
        [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ILien
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder f, int n, IntPtr d, uint g); void GetIDList(out IntPtr p); void SetIDList(IntPtr p);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder t, int n); void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string t);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder t, int n); void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string t);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder t, int n); void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string t);
            void GetHotkey(out short k); void SetHotkey(short k); void GetShowCmd(out int c); void SetShowCmd(int c);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder t, int n, out int i); void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string t, int i);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string t, uint r); void Resolve(IntPtr h, uint g); void SetPath([MarshalAs(UnmanagedType.LPWStr)] string t);
        }
        [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class Objet { }
        const short Touches = 0x0647; // Ctrl + Alt + G
        static string Ici { get { return AppDomain.CurrentDomain.BaseDirectory; } }
        public static string Exe { get { return Path.Combine(Ici, "GlowUp.exe"); } }
        static string Icone { get { return Path.Combine(Ici, "glowup.ico"); } }
        static string Fichier { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "GlowUp.lnk"); } }
        public static bool Pose { get { return File.Exists(Fichier); } }

        // Au demarrage : pose une seule fois. Si l'utilisateur l'a efface lui-meme, il n'est pas remis.
        public static void Verifier() { try { if (Reglages.Lire("menudemarrer") && Reglages.Texte("lien", "") != "1|" + Exe) Poser(); } catch (Exception e) { Journal.Noter("lien", e); } }
        public static void Regler() { try { if (Reglages.Lire("menudemarrer")) Poser(); else Retirer(); } catch (Exception e) { Journal.Noter("lien", e); } }
        static void Poser()
        {
            Dessiner(Icone); var o = new Objet(); try
            {
                var l = (ILien)o; l.SetPath(Exe); l.SetWorkingDirectory(Ici.TrimEnd('\\')); l.SetIconLocation(Icone, 0); l.SetDescription(Tr._("Ramène GlowUp : la barre, le Dock et le reste.")); l.SetHotkey(Touches);
                ((System.Runtime.InteropServices.ComTypes.IPersistFile)o).Save(Fichier, true);
            }
            finally { Marshal.ReleaseComObject(o); }
            Reglages.Ecrire("lien", "1|" + Exe);
        }
        public static void Retirer() { if (Reglages.Texte("lien", "") == "") return; if (File.Exists(Fichier)) File.Delete(Fichier); Reglages.Ecrire("lien", ""); }

        // L'icone : la marque de GlowUp, blanche, sur un carre arrondi aux couleurs des vagues.
        public static DrawingVisual Carre(int t)
        {
            var v = new DrawingVisual(); double m = t < 40 ? 0 : t * .06, c = t - 2 * m; using (var d = v.RenderOpen())
            {
                var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) }; g.GradientStops.Add(new GradientStop(Dessin.C("#5B8CFF"), 0)); g.GradientStops.Add(new GradientStop(Dessin.C("#8B5CF6"), .55)); g.GradientStops.Add(new GradientStop(Dessin.C("#F472B6"), 1));
                d.DrawRoundedRectangle(g, null, new Rect(m, m, c, c), c * .235, c * .235); double k = c * .62 / 24; d.PushTransform(new TranslateTransform(t / 2.0 - 12 * k, t / 2.0 - 12 * k)); d.PushTransform(new ScaleTransform(k, k)); d.DrawGeometry(Brushes.White, null, Barre.Marque());
            }
            return v;
        }
        public static BitmapSource Image(int t) { var r = new RenderTargetBitmap(t, t, 96, 96, PixelFormats.Pbgra32); r.Render(Carre(t)); r.Freeze(); return r; }
        public static void Dessiner(string f)
        {
            int[] tailles = { 16, 20, 24, 32, 40, 48, 64, 256 }; var blocs = Array.ConvertAll(tailles, t => { var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(Image(t))); var m = new MemoryStream(); e.Save(m); return m.ToArray(); }); int pos = 6 + 16 * tailles.Length;
            using (var w = new BinaryWriter(File.Create(f)))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)tailles.Length); for (int i = 0; i < tailles.Length; i++) { w.Write((byte)tailles[i]); w.Write((byte)tailles[i]); w.Write((short)0); w.Write((short)1); w.Write((short)32); w.Write(blocs[i].Length); w.Write(pos); pos += blocs[i].Length; }
                foreach (var b in blocs) w.Write(b);
            }
        }
    }

    // La carte qui reste quelques secondes apres « Quitter GlowUp ». C'est un petit programme a part : GlowUp, lui, est deja parti.
    class Adieu : Vitre
    {
        const double L = 372, H = 92; const int M = Verre.Marge; readonly Grid tout = new Grid { Width = L, Height = H, Margin = new Thickness(M), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        readonly DispatcherTimer fin = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) }; bool part;

        public static void Lancer() { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Lien.Exe, "--aurevoir") { UseShellExecute = false }); } catch (Exception e) { Journal.Noter("adieu", e); } }
        public static int Servir()
        {
            using (var m = new Mutex(false, "Local\\GlowUpUnique")) { try { if (!m.WaitOne(8000)) return 0; } catch (AbandonedMutexException) { } m.ReleaseMutex(); } Thread.Sleep(450); // GlowUp a fini de rendre la barre de Windows
            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose }; var a = new Adieu(true); app.MainWindow = a; return app.Run(a);
        }
        Adieu(bool vrai)
        {
            Ui.Preparer(this, true); Title = "GlowUp"; ShowActivated = false; Width = L + 2 * M; Height = H + 2 * M; var z = SystemParameters.WorkArea; double x = Math.Round(z.Right - L - 14), y = Math.Round(z.Bottom - H - 14); Left = x - M; Top = y - M;
            TextElement.SetFontFamily(tout, Police.Texte); TextElement.SetForeground(tout, Brushes.White); TextOptions.SetTextFormattingMode(tout, TextFormattingMode.Display); Content = tout;
            tout.Children.Add(Verre.Plaque(Verre.Cuire(vrai ? Verre.Ecran((int)x, (int)y, (int)L, (int)H, 24) : Verre.Papier((int)x, (int)y, (int)L, (int)H, 24), x, y, L, H, 24, .6, .45)));
            tout.Children.Add(new Image { Source = Lien.Image(48), Width = 48, Height = 48, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(16, 0, 0, 0) });
            var t = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left, Width = 190, Margin = new Thickness(76, 0, 0, 0) }; t.Children.Add(new TextBlock { Text = Tr._("GlowUp est fermé"), FontSize = 13.5, FontWeight = FontWeights.SemiBold });
            t.Children.Add(new TextBlock { Text = !vrai || Lien.Pose ? Tr._("Plus tard : touches Ctrl Alt G,\nou tape GlowUp dans Démarrer.") : Tr._("Un clic et il revient."), FontSize = 11.5, Opacity = .78, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) }); tout.Children.Add(t);
            var b = new Border { Background = Dessin.B("#0A7BFF"), CornerRadius = new CornerRadius(15), Height = 30, Width = 82, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 15, 0), Cursor = Cursors.Hand, Child = new TextBlock { Text = Tr._("Ramener"), FontSize = 12.5, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
            Ui.Reagir(b, 1.05); b.MouseLeftButtonUp += delegate { if (part) return; part = true; try { System.Diagnostics.Process.Start(Lien.Exe); } catch (Exception e) { Journal.Noter("adieu", e); } Close(); }; tout.Children.Add(b);
            if (!vrai) return; tout.Opacity = 0; Loaded += delegate { tout.BeginAnimation(OpacityProperty, Ui.Anim(0, 1, 220)); fin.Start(); }; MouseEnter += delegate { fin.Stop(); }; MouseLeave += delegate { if (!part) fin.Start(); };
            fin.Tick += delegate { fin.Stop(); if (part) return; if (Revenu()) { Close(); return; } part = true; var a = Ui.Anim(1, 0, 300); a.Completed += delegate { Close(); }; tout.BeginAnimation(OpacityProperty, a); };
            var garde = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) }; garde.Tick += delegate { if (Revenu()) { garde.Stop(); Close(); } }; Loaded += delegate { garde.Start(); }; // revenu par le menu Demarrer ou le clavier : la carte n'a plus rien a dire
        }
        static bool Revenu() { Mutex m; if (!Mutex.TryOpenExisting("Local\\GlowUpUnique", out m)) return false; m.Dispose(); return true; }
        public static BitmapSource Apercu() { var a = new Adieu(false); a.Content = null; a.tout.Margin = new Thickness(a.Left + M, a.Top + M, 0, 0); var g = Spotlight.Fenetre(); TextElement.SetFontFamily(g, Police.Texte); g.Children.Add(a.tout); return Dessin.Rendu(g, 1366, 768); }
    }
}
