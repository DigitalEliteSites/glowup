// GlowUp, les petits dessins des pages de Reglages : la force du Wi-Fi, le centre de controle en miniature, le trackpad et la souris. C# 5 / WPF.
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GlowUp
{
    // La force d'un reseau : les arcs recus sont pleins, les autres pales.
    class Portee : FrameworkElement
    {
        readonly int n; public Portee(int barres, double t) { n = barres; Width = Height = t; VerticalAlignment = VerticalAlignment.Center; IsHitTestVisible = false; }
        protected override void OnRender(DrawingContext d) { d.PushTransform(new ScaleTransform(Width / 24, Height / 24)); Sym.Tracer(d, "wifi", i => n >= 3 - i ? Ton.Encre : Ton.Pale); d.Pop(); }
    }

    // Le bout de la barre des menus et le centre de controle, en gris, au coin d'une carte.
    class Maquette : FrameworkElement
    {
        public Maquette() { Width = 192; Height = 80; IsHitTestVisible = false; }
        protected override void OnRender(DrawingContext d)
        {
            const double e = .651; Brush g = Ton.Nuit ? Dessin.B("#454548") : Dessin.B("#DFDFE1"), c = Ton.Carte; Func<double, double, double, double, Rect> r = (x, y, l, h) => new Rect((x - 815) * e, (y - 497) * e, l * e, h * e); Action<double, double, double, double, double, Brush> t = (x, y, l, h, a, b) => d.DrawRoundedRectangle(b, null, r(x, y, l, h), a * e, a * e);
            d.PushClip(Geometry.Parse("M 0,0 H 180 A 12,12 0 0 1 192,12 V 80 H 0 Z")); var k = ((SolidColorBrush)g).Color; var f = new LinearGradientBrush(Color.FromArgb(0, k.R, k.G, k.B), k, 0); d.DrawRectangle(f, null, r(815, 497, 90, 15)); d.DrawRectangle(g, null, r(904, 497, 206, 15)); for (int i = 0; i < 7; i++) t(954 + 15 * i, 500.5, 8, 8, 4, c); t(1060, 501.5, 43, 6, 3, c);
            foreach (double y in new[] { 517.0, 580 }) { t(983, y, 59, 28, 14, g); t(988, y + 5, 18, 18, 9, c); t(1011, y + 8, 14, 3.4, 1.7, c); t(1011, y + 15.5, 24, 3.4, 1.7, c); } t(983, 549, 28, 28, 14, g); t(1014, 549, 28, 28, 14, g); t(1047, 517, 59, 59, 12, g); t(1052, 523, 21, 21, 5, c); t(1078, 526, 14, 3.4, 1.7, c); t(1078, 533, 22, 3.4, 1.7, c); t(1078, 540, 18, 3.4, 1.7, c); t(1047, 580, 28, 28, 14, g); t(1078, 580, 28, 28, 14, g); t(983, 612, 123, 22, 9, g); d.Pop();
        }
    }

    // Ce que fait la main (a gauche) et ce que l'ecran repond (a droite). -1 : la souris ; 0 : un doigt ; 1 : deux doigts ; 2 : trois doigts.
    class Geste : FrameworkElement
    {
        readonly int n; readonly bool ecran; public Geste(int quoi, bool droite) { n = quoi; ecran = droite; Width = 234; Height = 146; IsHitTestVisible = false; }
        static void Formes(DrawingContext d, double x, double y, double t, double pas)
        {
            d.DrawEllipse(new LinearGradientBrush(Dessin.C("#8E7BF2"), Dessin.C("#5B4BD6"), 90), null, new Point(x - pas, y), t / 2, t / 2); d.DrawRoundedRectangle(new LinearGradientBrush(Dessin.C("#74D2FF"), Dessin.C("#2FA6F2"), 90), null, new Rect(x - t / 2, y - t / 2, t, t), t * .14, t * .14); double s = t * .52; var g = Geometry.Parse(string.Format(System.Globalization.CultureInfo.InvariantCulture, "M {0},{1} L {2},{3} L {4},{3} Z", x + pas, y - s, x + pas + s * 1.08, y + s * .92, x + pas - s * 1.08)); var b = new LinearGradientBrush(Dessin.C("#FF8A5C"), Dessin.C("#F2452E"), 90); d.DrawGeometry(b, new Pen(b, t * .12) { LineJoin = PenLineJoin.Round }, g);
        }
        static void Fenetre(DrawingContext d, Rect r) { d.DrawRoundedRectangle(Dessin.B("#22000000"), null, new Rect(r.X - 1, r.Y, r.Width + 2, r.Height + 2), 6, 6); d.DrawRoundedRectangle(Brushes.White, null, r, 5, 5); for (int i = 0; i < 3; i++) d.DrawEllipse(Dessin.B(new[] { "#FF5F57", "#FEBC2E", "#28C840" }[i]), null, new Point(r.X + 7 + 6 * i, r.Y + 6), 1.7, 1.7); }
        static void Lignes(DrawingContext d, double x, double y, double l, int combien) { for (int i = 0; i < combien; i++) d.DrawRoundedRectangle(Dessin.B("#26000000"), null, new Rect(x, y + 5.5 * i, i == combien - 1 ? l * .62 : l, 2.4), 1.2, 1.2); }
        protected override void OnRender(DrawingContext d)
        {
            if (!ecran)
            {
                d.DrawRoundedRectangle(Ton.Carte, null, new Rect(0, 0, Width, Height), 12, 12); var p = new Pen(Ton.Nuit ? Dessin.B("#8A8A8E") : Dessin.B("#A6A6AB"), 2); var doigt = Dessin.B("#0A7AFF"); if (n < 0) { d.DrawRoundedRectangle(null, p, new Rect(93, 27, 48, 92), 23, 23); d.DrawRoundedRectangle(doigt, null, new Rect(114.5, 41, 5, 13), 2.5, 2.5); return; }
                d.DrawRoundedRectangle(null, p, new Rect(66, 36, 102, 76), 9, 9); for (int i = 0; i <= n; i++) d.DrawEllipse(doigt, null, new Point(117 + (i - n / 2.0) * 15, n == 0 ? 62 : 74 - (i == 1 ? 5 : 0)), 4.6, 4.6); return;
            }
            d.PushClip(new RectangleGeometry(new Rect(0, 0, Width, Height), 12, 12)); d.DrawRectangle(new LinearGradientBrush(Dessin.C("#6FB6EE"), Dessin.C("#3E8AD0"), 90), null, new Rect(0, 0, Width, Height)); d.DrawRectangle(Dessin.B("#40FFFFFF"), null, new Rect(0, 0, Width, 7));
            if (n == 2) { Fenetre(d, new Rect(18, 20, 92, 58)); Formes(d, 64, 54, 17, 27); Fenetre(d, new Rect(124, 16, 92, 58)); Lignes(d, 132, 31, 74, 6); Fenetre(d, new Rect(72, 86, 90, 38)); Lignes(d, 80, 100, 72, 3); }
            else { var f = new Rect(32, 13, 170, 109); Fenetre(d, f); d.PushClip(new RectangleGeometry(f, 5, 5)); if (n == 0) { Lignes(d, 46, 28, 88, 2); Lignes(d, 46, 45, 64, 3); Lignes(d, 124, 45, 64, 3); Formes(d, 117, 82, 26, 41); Lignes(d, 46, 106, 142, 2); } else Formes(d, 117, 70, 50, 78); d.Pop(); }
            string[] c = { "#2FA6F2", "#F7821B", "#E0383E", "#F2F2F4", "#34C759", "#FFC726", "#0A7AFF", "#953D96", "#5B5B60", "#62BA46" }; d.DrawRoundedRectangle(Dessin.B("#66FFFFFF"), null, new Rect(48, 127, 138, 15), 4.5, 4.5); for (int i = 0; i < c.Length; i++) d.DrawRoundedRectangle(Dessin.B(c[i]), null, new Rect(51.5 + 13.3 * i, 129.4, 10.2, 10.2), 2.6, 2.6);
            double x = n == 2 ? 117 : 128, y = n == 2 ? 80 : 92; d.DrawGeometry(Brushes.Black, new Pen(Brushes.White, 1) { LineJoin = PenLineJoin.Round }, Geometry.Parse(string.Format(System.Globalization.CultureInfo.InvariantCulture, "M {0},{1} l 0,11 l 2.6,-2.4 l 1.8,4 l 2,-0.9 l -1.8,-3.8 l 3.4,-0.2 Z", x, y))); d.Pop();
        }
    }

    static partial class Pages
    {
        static FrameworkElement Demonstration(int n) { var s = new Grid { Margin = new Thickness(0, 0, 0, 12) }; s.Children.Add(new Geste(n, false) { HorizontalAlignment = HorizontalAlignment.Left }); s.Children.Add(new Geste(n, true) { HorizontalAlignment = HorizontalAlignment.Right }); return s; }
    }
}
