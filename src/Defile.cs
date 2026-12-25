// GlowUp, defilement des widgets : un ressort, des pages qui suivent les doigts, et des points qui ne se montrent que sous la souris. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace GlowUp
{
    // Rejoint son but en douceur, sans jamais rebondir, et repart de la vitesse qu'il avait. Ne coute rien a l'arret.
    class Ressort
    {
        public double X, But; public Action Bouge = delegate { }, Fin = delegate { }; double v, w = 15; bool marche; TimeSpan avant;
        public bool Marche { get { return marche; } }
        public void Vers(double but, double raideur) { But = but; w = raideur; if (marche) return; marche = true; avant = TimeSpan.Zero; CompositionTarget.Rendering += Image; }
        public void Poser(double x) { Arreter(); X = But = x; Bouge(); }
        public void Arreter() { if (marche) { marche = false; CompositionTarget.Rendering -= Image; } v = 0; }
        void Image(object o, EventArgs e)
        {
            var t = ((RenderingEventArgs)e).RenderingTime; if (t == avant) return; double d = avant == TimeSpan.Zero ? .016 : Math.Min(.04, (t - avant).TotalSeconds); avant = t;
            double x = X - But, c = v + w * x, k = Math.Exp(-w * d); X = But + (x + c * d) * k; v = (v - w * c * d) * k; bool fini = Math.Abs(X - But) < .002 && Math.Abs(v) < .03; if (fini) { Arreter(); X = But; } Bouge(); if (fini) Fin();
        }
    }

    // Les points : celui de la page en cours est blanc. Au-dela de sept pages, la file glisse sous le point du milieu et s'amincit aux deux bouts.
    class Points : FrameworkElement
    {
        const double Pas = 9.5; readonly bool debout; int n; public Points(bool vertical) { debout = vertical; IsHitTestVisible = false; Opacity = 0; }
        public static readonly DependencyProperty PosProperty = DependencyProperty.Register("Pos", typeof(double), typeof(Points), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
        public double Pos { get { return (double)GetValue(PosProperty); } set { SetValue(PosProperty, value); } }
        public int N { get { return n; } set { if (n == value) return; n = value; double l = Math.Min(7, n) * Pas + 5; Width = debout ? 12 : l; Height = debout ? l : 12; InvalidateVisual(); } }
        public void Montrer(bool oui) { double v = oui && n > 1 ? 1 : 0; BeginAnimation(OpacityProperty, Ui.Anim(Opacity, v, oui ? 160 : 130)); }
        static readonly Brush fond = Fige(Color.FromArgb(82, 0, 0, 0)); static Brush Fige(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
        protected override void OnRender(DrawingContext d)
        {
            if (n < 2) return; double l = Math.Min(7, n) * Pas + 5; d.DrawRoundedRectangle(fond, null, debout ? new Rect(0, 0, 12, l) : new Rect(0, 0, l, 12), 6, 6); double p = Pos;
            if (n <= 7) { for (int i = 0; i < n; i++) { double e = Math.Abs(((p - i) % n + n) % n); Un(d, 2.5 + Pas * (i + .5), 2.5, Math.Max(0, 1 - Math.Min(e, n - e))); } return; }
            double q = Math.Floor(p); for (int k = -4; k <= 4; k++) { double e = q + k - p, a = Math.Abs(e); if (a < 3.6) Un(d, l / 2 + e * Pas, a < 1.5 ? 2.5 : a < 2.5 ? 2.5 - (a - 1.5) * .7 : Math.Max(0, 1.8 - (a - 2.5) * 1.3), Math.Max(0, 1 - a)); }
        }
        void Un(DrawingContext d, double x, double r, double vif) { d.DrawEllipse(Fige(Color.FromArgb((byte)(105 + 150 * vif), 255, 255, 255)), null, debout ? new Point(6, x) : new Point(x, 6), r, r); }
    }

    // Une pellicule d'images : elle suit les doigts sur le pave tactile, avance d'une image par cran de molette, et se cale toute seule.
    class Pellicule : FrameworkElement
    {
        const double Ecart = 8; public readonly Ressort R = new Ressort { }; public Func<int, Brush> Page; public Action<double> Avance = delegate { }; public Action Pose = delegate { }; double depart; DateTime dernier = DateTime.MinValue; bool doigts; int sens;
        readonly DispatcherTimer cale = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(130) };
        public Pellicule() { R.Bouge = delegate { InvalidateVisual(); Avance(R.X); }; R.Fin = delegate { Pose(); }; cale.Tick += delegate { cale.Stop(); doigts = false; double e = R.But - depart; R.Vers(Math.Abs(e) < .12 ? depart : sens > 0 ? Math.Ceiling(R.But - .3) : Math.Floor(R.But + .3), 13); }; }
        public int Ici { get { return (int)Math.Round(R.X); } } public int But { get { return (int)Math.Round(R.But); } }
        public void Sauter(int de) { cale.Stop(); doigts = false; R.Vers(Math.Round(R.But) + de, 13); }
        public void Rouler(int delta)
        {
            var m = DateTime.Now; bool suite = (m - dernier).TotalMilliseconds < 260; dernier = m; if (!suite) doigts = false; if (Math.Abs(delta) < 120 && !doigts) { doigts = true; depart = Math.Round(R.But); } if (!doigts) { Sauter(delta > 0 ? -1 : 1); return; }
            sens = delta > 0 ? -1 : 1; R.Vers(R.But - delta / 340.0, 32); cale.Stop(); cale.Start();
        }
        protected override Size MeasureOverride(Size s) { return new Size(Width, Height); }
        protected override void OnRender(DrawingContext d)
        {
            double l = Width, h = Height, x = R.X; int a = (int)Math.Floor(x); double f = x - a; var r = new Rect(0, 0, l, h); d.DrawRectangle(Brushes.Transparent, null, r); if (f < .001) { var b = Page(a); if (b != null) d.DrawRoundedRectangle(b, null, r, Cadre.Rayon, Cadre.Rayon); return; }
            d.PushClip(new RectangleGeometry(r, Cadre.Rayon, Cadre.Rayon)); for (int i = 0; i < 2; i++) { var b = Page(a + i); if (b != null) d.DrawRectangle(b, null, new Rect(0, (i - f) * (h + Ecart), l, h)); } d.Pop();
        }
    }
}
