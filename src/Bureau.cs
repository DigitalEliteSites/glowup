// GlowUp, bureau : fond d'ecran qui ondule. C# 5 / WPF.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using WF = System.Windows.Forms;

namespace GlowUp
{
    static partial class W32
    {
        [DllImport("user32.dll")] public static extern bool ShowWindowAsync(IntPtr h, int c);
        [DllImport("user32.dll")] public static extern int SetWindowRgn(IntPtr h, IntPtr r, bool dessiner);
        [DllImport("user32.dll")] public static extern int GetWindowRgnBox(IntPtr h, out RECT r);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateRectRgn(int g, int h, int d, int b);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
        [DllImport("user32.dll")] public static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint t, out IntPtr r);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] public static extern IntPtr SetWindowLongPtr(IntPtr h, int i, IntPtr v);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr CreateWindowEx(int ex, string c, string t, int st, int x, int y, int l, int h, IntPtr p, IntPtr m, IntPtr i, IntPtr d);
        [DllImport("user32.dll")] public static extern bool DestroyWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool SetLayeredWindowAttributes(IntPtr h, uint c, byte a, uint f);
    }

    // Le fond : le ciel et les quatre vagues sont peints une fois, puis glissent lentement (20 images/s, carte graphique).
    // Il vit sur son propre fil et se met en pause des qu'il n'est plus visible, ou sur batterie.
    class FondAnime
    {
        static FondAnime actuel; Dispatcher fil; HwndSource source; readonly List<AnimationClock> horloges = new List<AnimationClock>(); DispatcherTimer garde; bool pause; readonly string ambiance; IntPtr hote, porteur;
        FondAnime(string a) { ambiance = a; }

        public static void Appliquer(bool oui)
        {
            string a = Dessin.Ambiance; if (actuel != null && oui && actuel.ambiance == a && W32.IsWindow(actuel.hote)) return; var avant = actuel; actuel = null;
            if (oui) { var f = new FondAnime(a); actuel = f; var pret = new ManualResetEvent(false); var t = new Thread(delegate() { f.Vivre(pret); }) { IsBackground = true, Name = "fond", Priority = ThreadPriority.BelowNormal }; t.SetApartmentState(ApartmentState.STA); t.Start(); }
            if (avant != null && avant.fil != null) avant.fil.BeginInvoke(new Action(avant.Finir));
        }
        public static void Arreter() { var a = actuel; actuel = null; if (a != null && a.fil != null) try { a.fil.Invoke(new Action(a.Finir), TimeSpan.FromSeconds(1)); } catch (Exception e) { Journal.Noter("fond", e); } }
        void Finir() { if (garde != null) garde.Stop(); if (source != null) source.Dispose(); if (porteur != IntPtr.Zero) W32.DestroyWindow(porteur); fil.BeginInvokeShutdown(DispatcherPriority.Background); }

        static BitmapSource Peindre(DrawingVisual v, bool opaque) { var r = new RenderTargetBitmap(opaque ? 1366 : 1490, opaque ? 768 : 560, 96, 96, PixelFormats.Pbgra32); if (!opaque) { var c = new ContainerVisual { Transform = new TranslateTransform(60, -230) }; c.Children.Add(v); r.Render(c); } else r.Render(v); return Dessin.Grain(r, opaque); }

        void Vivre(ManualResetEvent pret)
        {
            fil = Dispatcher.CurrentDispatcher; try
            {
                IntPtr sous; hote = Hote(out sous); if (hote == IntPtr.Zero) { Journal.Noter("fond", "bureau introuvable"); return; }
                int l = WF.Screen.PrimaryScreen.Bounds.Width, h = WF.Screen.PrimaryScreen.Bounds.Height; var toile = new Canvas { Width = 1366, Height = 768, ClipToBounds = true }; var c = Dessin.Couches(ambiance);
                toile.Children.Add(new Image { Source = Peindre(c[0], true) }); if (ambiance == "nuit") Etoiles(toile); double[,] m = { { 34, 7, 23 }, { -42, 8, 19 }, { 46, 9, 27 }, { -38, 7, 21 } };
                for (int i = 1; i < c.Count; i++)
                {
                    var im = new Image { Source = Peindre(c[i], false) }; Canvas.SetLeft(im, -60); Canvas.SetTop(im, 230); var t = new TranslateTransform(); im.RenderTransform = t; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.Linear); toile.Children.Add(im);
                    Balancer(t, TranslateTransform.XProperty, m[i - 1, 0], m[i - 1, 2]); Balancer(t, TranslateTransform.YProperty, m[i - 1, 1], m[i - 1, 2] * .62);
                }
                var vue = new Viewbox { Child = toile, Stretch = Stretch.UniformToFill, Width = l, Height = h };
                // WPF refuse l'attribut « couches » : c'est une fenetre simple qui le porte, et le dessin se fait dedans.
                porteur = W32.CreateWindowEx(sous != IntPtr.Zero ? 0x08080020 : 0x08000020, "Static", "GlowUp - fond", 0x46000000, 0, 0, l, h, hote, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); if (porteur == IntPtr.Zero) { Journal.Noter("fond", "porteur refuse"); return; }
                if (sous != IntPtr.Zero) { W32.SetLayeredWindowAttributes(porteur, 0, 255, 2); W32.SetWindowPos(porteur, sous, 0, 0, 0, 0, 0x13); }
                var p = new HwndSourceParameters("GlowUp - dessin") { ParentWindow = porteur, WindowStyle = 0x50000000 | 0x04000000, ExtendedWindowStyle = 0x08000020, PositionX = 0, PositionY = 0, Width = l, Height = h };
                source = new HwndSource(p) { RootVisual = vue }; source.CompositionTarget.BackgroundColor = Colors.Black; W32.ShowWindow(porteur, 8);
                garde = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1) }; garde.Tick += delegate { Garder(); }; garde.Start(); Dispatcher.Run();
            }
            catch (Exception e) { Journal.Noter("fond", e); }
        }

        // Windows 11 recent : les icones et le fond sont composes dans « Progman » ; notre fenetre se glisse juste sous les icones (« sous »).
        // Windows plus ancien : elle se place dans la fenetre « WorkerW » reservee au fond.
        static IntPtr Hote(out IntPtr sous)
        {
            IntPtr p = W32.FindWindow("Progman", null), r; sous = IntPtr.Zero; W32.SendMessageTimeout(p, 0x052C, new IntPtr(0xD), new IntPtr(1), 0, 1000, out r); if ((W32.GetWindowLong(p, -20) & 0x200000) != 0) { sous = W32.FindWindowEx(p, IntPtr.Zero, "SHELLDLL_DefView", null); if (sous != IntPtr.Zero) return p; }
            var w = W32.FindWindowEx(p, IntPtr.Zero, "WorkerW", null); if (w != IntPtr.Zero) return w; IntPtr trouve = IntPtr.Zero; W32.EnumWindows(delegate(IntPtr h, IntPtr l) { if (W32.FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) trouve = W32.FindWindowEx(IntPtr.Zero, h, "WorkerW", null); return true; }, IntPtr.Zero); return trouve;
        }

        void Balancer(Animatable t, DependencyProperty q, double amplitude, double duree)
        {
            var a = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever, Duration = TimeSpan.FromSeconds(duree * 2) }; var e = new SineEase { EasingMode = EasingMode.EaseInOut };
            a.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromPercent(0))); a.KeyFrames.Add(new EasingDoubleKeyFrame(amplitude, KeyTime.FromPercent(.25), e)); a.KeyFrames.Add(new EasingDoubleKeyFrame(-amplitude, KeyTime.FromPercent(.75), e)); a.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromPercent(1), e));
            Timeline.SetDesiredFrameRate(a, 20); var k = a.CreateClock(); horloges.Add(k); t.ApplyAnimationClock(q, k);
        }
        void Etoiles(Canvas c)
        {
            var al = new Random(5); for (int i = 0; i < 14; i++)
            {
                double t = 1.4 + al.NextDouble() * 1.4; var e = new Ellipse { Width = t, Height = t, Fill = Brushes.White, Opacity = 0 }; Canvas.SetLeft(e, al.NextDouble() * 1366); Canvas.SetTop(e, 40 + al.NextDouble() * 330); c.Children.Add(e);
                var a = new DoubleAnimation(0, .95, TimeSpan.FromSeconds(1.6 + al.NextDouble() * 2.4)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, BeginTime = TimeSpan.FromSeconds(al.NextDouble() * 4) }; Timeline.SetDesiredFrameRate(a, 12); var k = a.CreateClock(); horloges.Add(k); e.ApplyAnimationClock(UIElement.OpacityProperty, k);
            }
        }

        void Garder()
        {
            if (!W32.IsWindow(hote)) { garde.Stop(); return; } bool cache = WF.SystemInformation.PowerStatus.PowerLineStatus != WF.PowerLineStatus.Online || W32.GetForegroundWindow() == IntPtr.Zero;
            if (!cache) W32.EnumWindows(delegate(IntPtr h, IntPtr l) { if (!W32.IsWindowVisible(h) || W32.IsIconic(h) || W32.Voilee(h)) return true; if (W32.IsZoomed(h) || Barre.PleinEcran(h, W32.Classe(h))) { uint pid; W32.GetWindowThreadProcessId(h, out pid); if (pid != moi && W32.Classe(h).IndexOf("Island") < 0 && (W32.GetWindowLong(h, -20) & 0x20) == 0) { cache = true; return false; } } return true; }, IntPtr.Zero);
            if (cache == pause) return; pause = cache; foreach (var k in horloges) if (pause) k.Controller.Pause(); else k.Controller.Resume();
        }
        static readonly uint moi = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
    }
}
