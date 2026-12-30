// GlowUp, le verre liquide du centre de controle : pendant un geste, toutes les plaques sont dessinees dans une seule surface (nappe.hlsl) et se fondent quand elles se touchent.
// Au repos elle n'existe pas : chaque plaque reprend son propre verre, au meme endroit et avec le meme aspect. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;

namespace GlowUp
{
    class EffetNappe : ShaderEffect
    {
        static readonly PixelShader ps = Charger(); static PixelShader Charger() { var p = new PixelShader(); p.SetStreamSource(new System.IO.MemoryStream(Convert.FromBase64String(Nuanceur.Nappe))); p.Freeze(); return p; }
        public static readonly DependencyProperty ImageProperty = RegisterPixelShaderSamplerProperty("Image", typeof(EffetNappe), 0, SamplingMode.Bilinear); public static readonly DependencyProperty[] C = Enumerable.Range(0, 18).Select(i => DependencyProperty.Register("C" + i, typeof(Point4D), typeof(EffetNappe), new UIPropertyMetadata(new Point4D(), PixelShaderConstantCallback(i)))).ToArray();
        public EffetNappe() { PixelShader = ps; UpdateShaderValue(ImageProperty); foreach (var p in C) UpdateShaderValue(p); }
        public void Allumer(bool oui) { PixelShader = oui ? ps : null; } // comme EffetVerre : sinon elle ne serait jamais liberee
        public void Mettre(int i, double x, double y, double z, double w) { var v = new Point4D(x, y, z, w); if (!v.Equals(GetValue(C[i]))) SetValue(C[i], v); }
    }

    // Une plaque dans la nappe : milieu, demi-tailles et arrondi, chacun au bout d'un ressort. « Libre » : elle va ou on l'envoie ; sinon elle est la ou se trouve sa plaque.
    class Boite
    {
        public Plaque P; public bool Libre, Morte; public readonly double[] X = new double[5], V = new double[5], But = new double[5]; public double Teinte, Biseau, Raideur = 300, Frein = 27, Retard;
        public void Viser(double cx, double cy, double hx, double hy, double r) { But[0] = cx; But[1] = cy; But[2] = hx; But[3] = hy; But[4] = r; }
        public void Partir(double cx, double cy, double hx, double hy, double r) { X[0] = cx; X[1] = cy; X[2] = hx; X[3] = hy; X[4] = r; Array.Clear(V, 0, 5); }
        public void Viser(Rect r, double a) { Viser(r.X + r.Width / 2, r.Y + r.Height / 2, r.Width / 2, r.Height / 2, a); } public void Partir(Rect r, double a) { Partir(r.X + r.Width / 2, r.Y + r.Height / 2, r.Width / 2, r.Height / 2, a); }
        public bool Pas(double d)
        {
            if (Retard > 0) { Retard -= d; return true; } bool bouge = false; for (int n = 0; n < 2; n++) for (int i = 0; i < 5; i++) { V[i] += (Raideur * (But[i] - X[i]) - Frein * V[i]) * d / 2; X[i] += V[i] * d / 2; } for (int i = 0; i < 5; i++) bouge |= Math.Abs(But[i] - X[i]) > .2 || Math.Abs(V[i]) > 4; if (!bouge) for (int i = 0; i < 5; i++) { X[i] = But[i]; V[i] = 0; } return bouge;
        }
    }

    class Nappe
    {
        const double Calme = 2.2; readonly Canvas toile; readonly Func<IList<Plaque>> plaques; readonly Zone zone; readonly double ox, oy; readonly int l, h; readonly Window f; Image image; EffetNappe e; object suivi; readonly List<Boite> boites = new List<Boite>(); double fusion = Calme, visee; TimeSpan avant;
        Plaque tenue; public Plaque Tete; /* le panneau qui s'ouvre ou se ferme : toujours dessine */ Vector tire, ou, vite; bool lache; public Action Fini; public bool Tenir; double grand = 1; public bool Allumee { get { return image != null; } }
        public static bool Possible { get { return Direct.Possible && Reglages.Lire("centreliquide"); } }

        public Nappe(Window f, Canvas toile, Zone zone, Func<IList<Plaque>> plaques) { this.f = f; this.toile = toile; this.zone = zone; this.plaques = plaques; ox = f.Left; oy = f.Top; l = (int)f.Width; h = (int)f.Height; }

        public void Allumer(double colle)
        {
            visee = colle; if (image != null) return; image = new Image { Stretch = Stretch.None, IsHitTestVisible = false }; e = new EffetNappe(); suivi = Direct.Rejoindre(zone, ox, oy, l, h, p => { e.Mettre(0, l, h, p.W, p.Z); e.Mettre(1, p.X, p.Y, 1, 1); }, image); e.SetValue(EffetNappe.ImageProperty, Effect.ImplicitInput); image.Effect = e; toile.Children.Insert(0, image); Direct.Vivre(suivi, new WindowInteropHelper(f).Handle);
            fusion = Calme; avant = TimeSpan.Zero; CompositionTarget.Rendering += Battre; Dessiner();
        }
        public void Eteindre()
        {
            if (image == null) return; CompositionTarget.Rendering -= Battre; foreach (var b in boites) if (b.P != null) b.P.Nue(false); boites.Clear(); Tenir = Suit = false; toile.Children.Remove(image); Direct.Quitter(suivi); suivi = null; image.Effect = null; image.Source = null; e.Allumer(false); image = null; e = null; tenue = Tete = null; tire = ou = vite = new Vector(); var a = Fini; Fini = null; if (a != null) a();
        }

        // --- tirer une plaque : elle s'etire, colle a ses voisines, et revient toute seule ---
        public void Prendre(Plaque p) { if (tenue != null && tenue != p) Replacer(); tenue = p; lache = false; Panel.SetZIndex(p, 10); Allumer(6.5); }
        public void Tirer(Vector d) { double n = d.Length; tire = n < .5 ? new Vector() : d / n * (46 * (1 - 1 / (n * .6 / 46 + 1))); }
        public void Lacher() { tire = new Vector(); lache = true; visee = Calme; }
        // En mode modification la plaque suit la souris elle-meme : la nappe ne fait que regarder.
        public bool Suit; Point deja; Vector elan;
        public void Accompagner(Plaque p) { tenue = p; Suit = true; lache = false; deja = Milieu(p); elan = new Vector(); Allumer(7); }

        // Une plaque qui va librement a sa nouvelle forme (ouvrir un detail, agrandir une commande).
        public Boite Liberer(Plaque p) { var b = boites.FirstOrDefault(x => x.P == p); if (b == null) { b = new Boite { P = p }; Lire(b); boites.Add(b); p.Nue(true); } b.Libre = true; return b; }
        public void Rendre(Plaque p) { var b = boites.FirstOrDefault(x => x.P == p); if (b != null) b.Libre = false; }
        public void Calmer() { visee = Calme; lache = true; }

        static Point Milieu(Plaque p) { return new Point(p.Margin.Left + Lu(Canvas.GetLeft(p)) + p.Width / 2, p.Margin.Top + Lu(Canvas.GetTop(p)) + p.Height / 2); } static double Lu(double v) { return double.IsNaN(v) ? 0 : v; }
        void Lire(Boite b) { var p = b.P; var m = Milieu(p); double z = p.Grandeur; b.Partir(m.X, m.Y, p.Width / 2 * z, p.Height / 2 * z, Math.Min(p.Rayon, Math.Min(p.Width, p.Height) / 2) * z); b.Biseau = Lentille.Biseau(p.Width, p.Height); b.Teinte = p.Teinte; }
        static double Ecart(Boite a, Boite b) { double x = Math.Max(0, Math.Abs(a.X[0] - b.X[0]) - a.X[2] - b.X[2]), y = Math.Max(0, Math.Abs(a.X[1] - b.X[1]) - a.X[3] - b.X[3]); return x * x + y * y; }
        void Replacer() { foreach (var p in plaques()) { Panel.SetZIndex(p, 0); p.BeginAnimation(Canvas.LeftProperty, null); p.BeginAnimation(Canvas.TopProperty, null); Canvas.SetLeft(p, 0); Canvas.SetTop(p, 0); } }

        void Battre(object o, EventArgs a)
        {
            var t = ((System.Windows.Media.RenderingEventArgs)a).RenderingTime; if (t == avant) return; double d = avant == TimeSpan.Zero ? .016 : Math.Min(.034, (t - avant).TotalSeconds); avant = t; bool bouge = false; fusion += (visee - fusion) * (1 - Math.Exp(-(visee > fusion ? 16 : 9) * d));
            if (tenue != null && !Suit && !lache && Mouse.LeftButton != MouseButtonState.Pressed) Lacher(); // le bouton a ete lache ailleurs
            if (tenue != null && !Suit) { for (int n = 0; n < 2; n++) { vite += ((lache ? 330 : 520) * (tire - ou) - (lache ? 15.5 : 30) * vite) * d / 2; ou += vite * d / 2; } bouge = !lache || ou.Length > .25 || vite.Length > 5 || Math.Abs(tenue.Grandeur - grand) > .0004; grand = tenue.Grandeur; Pousser(); }
            else if (tenue != null) { var m = Milieu(tenue); var v = (m - deja) / Math.Max(.004, d); deja = m; elan += (v - elan) * .3; bouge = true; if (lache && elan.Length < 3) { tenue = null; Suit = false; } }
            foreach (var b in boites) if (b.Libre) bouge |= b.Pas(d); bouge |= Tenir; if (!bouge && tenue == null) { lache = true; visee = Calme; }
            if (!bouge && lache && Math.Abs(fusion - Calme) < .15) { if (tenue != null) Replacer(); Eteindre(); return; } Dessiner();
        }
        // Le contenu suit sa plaque ; les voisines, poussees, s'ecartent d'un rien.
        void Pousser()
        {
            var c = new Point(tenue.Margin.Left + tenue.Width / 2, tenue.Margin.Top + tenue.Height / 2); foreach (var p in plaques()) { Vector v; if (p == tenue) v = ou * .74; else { var m = new Point(p.Margin.Left + p.Width / 2, p.Margin.Top + p.Height / 2); double x = Math.Max(0, Math.Abs(m.X - c.X) - (p.Width + tenue.Width) / 2), y = Math.Max(0, Math.Abs(m.Y - c.Y) - (p.Height + tenue.Height) / 2), g = Math.Sqrt(x * x + y * y); var s = m - c; s.Normalize(); v = g > 90 ? new Vector() : ou * (.13 * Math.Exp(-g / 34) * Math.Max(0, .35 + .65 * (s * ou) / Math.Max(1, ou.Length))); } p.BeginAnimation(Canvas.LeftProperty, null); p.BeginAnimation(Canvas.TopProperty, null); Canvas.SetLeft(p, v.X); Canvas.SetTop(p, v.Y); }
        }
        void Dessiner()
        {
            // Huit places : ce qui bouge d'abord, puis les plus proches. Les autres gardent leur verre a elles.
            var tout = plaques(); boites.RemoveAll(b => b.P != null && !b.Libre && !tout.Contains(b.P)); foreach (var p in tout) if (p.Visibility == Visibility.Visible && !boites.Any(b => b.P == p)) boites.Add(new Boite { P = p }); foreach (var b in boites) if (b.Libre) b.Biseau = Lentille.Biseau(2 * b.X[2], 2 * b.X[3]); else Lire(b);
            Boite chef = boites.FirstOrDefault(b => b.P == tenue && tenue != null) ?? boites.FirstOrDefault(b => b.P == Tete && Tete != null) ?? boites.FirstOrDefault(b => b.Libre); if (chef != null && tenue != null && chef.P == tenue && !chef.Libre) { var v = Suit ? elan * .014 : ou * .3; double x = Math.Min(18, Math.Abs(v.X)), y = Math.Min(18, Math.Abs(v.Y)); chef.X[2] += x - y * .16; chef.X[3] += y - x * .16; chef.X[4] = Math.Min(chef.X[4] + 2, Math.Min(chef.X[2], chef.X[3])); }
            var huit = boites.Where(b => !b.Morte).OrderBy(b => b == chef ? 0 : b.Libre ? 1 : 2).ThenBy(b => chef == null ? 0 : Ecart(b, chef)).Take(8).ToList(); foreach (var b in boites) if (b.P != null) b.P.Nue(b.Morte || huit.Contains(b));
            var n = new double[7, 8]; for (int i = 0; i < 8; i++) { var b = i < huit.Count ? huit[i] : null; if (b == null || b.X[2] < .5 || b.X[3] < .5) { n[0, i] = n[1, i] = -4000; n[2, i] = n[3, i] = n[4, i] = n[5, i] = 1; continue; } double r = Math.Max(1, Math.Min(b.X[4], Math.Min(b.X[2], b.X[3]))); n[0, i] = b.X[0]; n[1, i] = b.X[1]; n[2, i] = b.X[2]; n[3, i] = b.X[3]; n[4, i] = r; n[5, i] = Math.Max(2, Math.Min(b.Biseau, Math.Min(b.X[2], b.X[3]))); n[6, i] = b.Teinte; }
            for (int k = 0; k < 7; k++) { e.Mettre(4 + 2 * k, n[k, 0], n[k, 1], n[k, 2], n[k, 3]); e.Mettre(5 + 2 * k, n[k, 4], n[k, 5], n[k, 6], n[k, 7]); }
            e.Mettre(2, Lentille.Vivacite, Lentille.Seuil(.16) / 255, fusion, .30); var g = chef == null || chef.P == null ? new Point4D() : chef.P.Lueur; e.Mettre(3, chef == null || chef.P == null ? 0 : g.X - Verre.Marge + chef.P.Margin.Left + Lu(Canvas.GetLeft(chef.P)), chef == null || chef.P == null ? 0 : g.Y - Verre.Marge + chef.P.Margin.Top + Lu(Canvas.GetTop(chef.P)), g.Z, g.W);
        }
    }
}
