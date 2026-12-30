// GlowUp, le ressort des animations : ce qui s'ouvre depasse un peu, puis se pose. C# 5 / WPF.
using System;
using System.Windows;
using System.Windows.Media.Animation;

namespace GlowUp
{
    // Un ressort : depart vif, un leger depassement, puis il se pose. « Rebond » : 0 aucun, 1 beaucoup.
    class Elan : EasingFunctionBase
    {
        public double Rebond; protected override Freezable CreateInstanceCore() { return new Elan(); } protected override void CloneCore(Freezable s) { Rebond = ((Elan)s).Rebond; base.CloneCore(s); } protected override void CloneCurrentValueCore(Freezable s) { Rebond = ((Elan)s).Rebond; base.CloneCurrentValueCore(s); } protected override void GetAsFrozenCore(Freezable s) { Rebond = ((Elan)s).Rebond; base.GetAsFrozenCore(s); } protected override void GetCurrentValueAsFrozenCore(Freezable s) { Rebond = ((Elan)s).Rebond; base.GetCurrentValueAsFrozenCore(s); }
        public Elan() { EasingMode = EasingMode.EaseIn; } double F(double t) { double a = 7.5 - 2 * Rebond, w = 2.5 + 6 * Rebond; return 1 - Math.Exp(-a * t) * (Math.Cos(w * t) + a / w * Math.Sin(w * t)); }
        protected override double EaseInCore(double t) { return F(t) + (1 - F(1)) * t; }
    }
}
