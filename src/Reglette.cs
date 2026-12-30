// GlowUp, la reglette du minuteur : une graduation orange que l'on fait glisser pour choisir les minutes, comme le bouton d'un vieux poste de radio. C# 5 / WPF.
// Glisser, tourner la molette, ou cliquer sur un nombre. Elle se pose toujours sur une minute entiere.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace GlowUp
{
    class Reglette : FrameworkElement
    {
        const double Pas = 8; public const int Max = 180; public const double Haute = 44; readonly double l; double x0, v0, elan, avant; int montre0; bool tire, bouge; int vu; public Action<int> Change = delegate { };
        static readonly Brush vif = Dessin.B("#FF9F0A"), clair = Dessin.B("#FFC267"), terne = Dessin.B("#66FF9F0A"); readonly Dictionary<int, FormattedText> nombres = new Dictionary<int, FormattedText>();
        public static readonly DependencyProperty PlaceProperty = DependencyProperty.Register("Place", typeof(double), typeof(Reglette), new FrameworkPropertyMetadata(5.0, FrameworkPropertyMetadataOptions.AffectsRender, delegate(DependencyObject o, DependencyPropertyChangedEventArgs e) { var r = (Reglette)o; int m = r.Minutes; if (m == r.vu) return; r.vu = m; r.Change(m); }));
        double Place { get { return (double)GetValue(PlaceProperty); } } public int Minutes { get { return (int)Borner(Math.Round(Place)); } } static double Borner(double v) { return Math.Max(1, Math.Min(Max, v)); }

        public Reglette(double largeur, int minutes)
        {
            l = largeur; Width = l; Height = Haute; Cursor = Cursors.SizeWE; vu = (int)Borner(minutes); SetValue(PlaceProperty, (double)vu); var g = new LinearGradientBrush(new GradientStopCollection { new GradientStop(Colors.Transparent, 0), new GradientStop(Colors.Black, .24), new GradientStop(Colors.Black, .76), new GradientStop(Colors.Transparent, 1) }, new Point(0, 0), new Point(l, 0)) { MappingMode = BrushMappingMode.Absolute }; g.Freeze(); OpacityMask = g; ClipToBounds = true;
        }
        void Aller(double v, int ms) { v = Borner(Math.Round(v)); var a = Ui.Anim(Place, v, ms); BeginAnimation(PlaceProperty, a); }
        void Poser(double v) { BeginAnimation(PlaceProperty, null); SetValue(PlaceProperty, v); }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { e.Handled = true; Poser(Place); tire = CaptureMouse(); bouge = false; x0 = avant = e.GetPosition(this).X; v0 = Place; elan = 0; montre0 = Environment.TickCount; }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!tire) return; double x = e.GetPosition(this).X; if (!bouge && Math.Abs(x - x0) < 3) return; bouge = true; int t = Environment.TickCount; double s = Math.Max(1, t - montre0); elan = elan * .5 + .5 * (avant - x) / s; avant = x; montre0 = t; Poser(Borner(v0 + (x0 - x) / Pas));
        }
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { e.Handled = true; if (!tire) return; tire = false; ReleaseMouseCapture(); if (!bouge) Aller(Place + (x0 - l / 2) / Pas, 320); else Aller(Place + (Environment.TickCount - montre0 > 90 ? 0 : elan * 190 / Pas), 380); }
        protected override void OnLostMouseCapture(MouseEventArgs e) { if (tire) { tire = false; Aller(Place, 200); } }
        protected override void OnMouseWheel(MouseWheelEventArgs e) { e.Handled = true; Aller(vu + (e.Delta > 0 ? 1 : -1), 130); }

        protected override void OnRender(DrawingContext d)
        {
            d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, l, Haute)); double p = Place; int m0 = Math.Max(0, (int)(p - l / 2 / Pas) - 2), m1 = Math.Min(Max, (int)(p + l / 2 / Pas) + 3); for (int m = m0; m <= m1; m++)
            {
                double x = l / 2 + (m - p) * Pas; bool cinq = m % 5 == 0, ici = m == vu; double h = ici ? 21 : cinq ? 18 : 14; d.DrawRoundedRectangle(ici ? clair : m < p ? vif : terne, null, new Rect(x - 1, 35 - h, 2, h), 1, 1);
                if (cinq && m > 0) { FormattedText t; int k = ici ? -m : m; if (!nombres.TryGetValue(k, out t)) { t = Tuile.Texte(m.ToString(), 10, FontWeights.SemiBold, ici ? clair : vif, Police.Texte); nombres[k] = t; } d.DrawText(t, new Point(x, 0)); }
            }
            var f = new StreamGeometry(); using (var c = f.Open()) { c.BeginFigure(new Point(l / 2, 37.5), true, true); c.LineTo(new Point(l / 2 + 4.5, 43.5), true, false); c.LineTo(new Point(l / 2 - 4.5, 43.5), true, false); } f.Freeze(); d.DrawGeometry(vif, null, f);
        }
    }
}
