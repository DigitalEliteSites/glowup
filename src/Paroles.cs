// Les paroles des chansons, une ligne a la fois, au rythme du morceau. Eteintes au depart : allumees, elles envoient le titre et l'artiste a lrclib.net, un service libre et sans compte.
// Rien n'est ecrit sur le disque, rien n'est demande tant que le lecteur n'est pas ouvert, et jamais pour une video du navigateur.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace GlowUp
{
    static class Paroles
    {
        public class Vers { public double T; public string Mot; }
        static readonly Dictionary<string, List<Vers>> connues = new Dictionary<string, List<Vers>>(); static readonly HashSet<string> demandees = new HashSet<string>();
        public static bool Voulues { get { return Reglages.Lire("paroles", false); } }
        static readonly string[] Navigateurs = { "chrome", "edge", "firefox", "opera", "brave", "vivaldi", "308046b0af4a39cb" };
        static bool Video(string source) { string s = (source ?? "").ToLowerInvariant(); return Navigateurs.Any(s.Contains); }

        // Les vers du morceau s'ils sont deja la ; sinon ils sont demandes une seule fois, et « pret » est appele a leur arrivee.
        public static List<Vers> De(Morceau m, double duree, Action pret)
        {
            if (!Voulues || m == null || string.IsNullOrEmpty(m.Artiste) || Video(m.Source) || duree < 40000 || duree > 900000) return null;
            string k = m.Titre + "|" + m.Artiste; List<Vers> l; lock (connues) { if (connues.TryGetValue(k, out l)) return l; if (!demandees.Add(k)) return null; if (connues.Count > 40) { connues.Clear(); demandees.Clear(); demandees.Add(k); } }
            string titre = m.Titre, artiste = m.Artiste; double s = duree / 1000;
            Task.Run(delegate { return Trouver(titre, artiste, s); }).ContinueWith(t => { if (t.IsFaulted) { Journal.Noter("paroles", t.Exception.GetBaseException().Message); lock (connues) demandees.Remove(k); return; } lock (connues) connues[k] = t.Result; if (t.Result != null && pret != null) pret(); });
            return null;
        }
        static string Net_(string t) { t = Regex.Replace(t, @"\s*[\(\[][^\)\]]*(feat|ft\.|with|avec|remaster|live|version|edit|mix|video|audio|clip)[^\)\]]*[\)\]]", "", RegexOptions.IgnoreCase); return Regex.Replace(t, @"\s+-\s+.*(remaster|version|edit|mix|live|mono|stereo).*$", "", RegexOptions.IgnoreCase).Trim(); }
        static string Lire(string u) { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; using (var w = new WebClient { Encoding = Encoding.UTF8 }) { w.Headers[HttpRequestHeader.UserAgent] = "lyrics-client/1.0"; return w.DownloadString(u); } }
        static List<Vers> Trouver(string titre, string artiste, double s)
        {
            string seul = Regex.Split(artiste, @"\s*(?:,|;| & | feat\.? | ft\.? )\s*", RegexOptions.IgnoreCase)[0], u = "track_name=" + Uri.EscapeDataString(Net_(titre)) + "&artist_name=" + Uri.EscapeDataString(seul); var js = new JavaScriptSerializer { MaxJsonLength = 8000000 };
            var l = js.DeserializeObject(Lire("https://lrclib.net/api/search?" + u)) as object[]; if (l == null) return null; Dictionary<string, object> bon = null; double ecart = 5;
            foreach (var o in l.OfType<Dictionary<string, object>>()) { object v, d; if (!o.TryGetValue("syncedLyrics", out v) || string.IsNullOrEmpty(v as string) || !o.TryGetValue("duration", out d) || d == null) continue; double e = Math.Abs(Convert.ToDouble(d, CultureInfo.InvariantCulture) - s); if (e < ecart) { ecart = e; bon = o; } }
            return bon == null ? null : Decouper((string)bon["syncedLyrics"]);
        }
        // « [01:23.45] un vers » ; un vers peut porter plusieurs temps, et une ligne vide est un silence.
        public static List<Vers> Decouper(string t)
        {
            var l = new List<Vers>(); foreach (var x in t.Split('\n')) { var m = Regex.Match(x, @"^\s*((?:\[\d+:\d+(?:[\.:]\d+)?\]\s*)+)(.*)$"); if (!m.Success) continue; string mot = Regex.Replace(m.Groups[2].Value, @"<\d+:\d+(?:\.\d+)?>", "").Trim(); foreach (Match q in Regex.Matches(m.Groups[1].Value, @"\[(\d+):(\d+)(?:[\.:](\d+))?\]")) l.Add(new Vers { Mot = mot, T = (int.Parse(q.Groups[1].Value) * 60 + int.Parse(q.Groups[2].Value) + (q.Groups[3].Success ? double.Parse("0." + q.Groups[3].Value, CultureInfo.InvariantCulture) : 0)) * 1000 }); }
            return l.Count < 3 ? null : l.OrderBy(v => v.T).ToList();
        }
        public static int Ici(List<Vers> l, double ms) { int a = 0, b = l.Count; while (a < b) { int c = (a + b) / 2; if (l[c].T <= ms) a = c + 1; else b = c; } return a - 1; }
    }

    partial class Encoche
    {
        List<Paroles.Vers> vers; public static List<Paroles.Vers> VersEssai;
        double Instant { get { double p = positionMs + (morceau != null && morceau.Joue ? (DateTime.Now - luA).TotalMilliseconds : 0); return Math.Max(0, Math.Min(dureeMs, p)); } }
        bool Chante { get { vers = essai ? VersEssai : dureeMs <= 0 ? null : Paroles.De(morceau, dureeMs, delegate { Dispatcher.BeginInvoke(new Action(delegate { if (!ferme && ouverte && onglet == "accueil") Remplir(); })); }); return vers != null; } }

        // La ligne chantee, sous l'artiste : l'ancienne monte et s'efface, la nouvelle arrive, de floue a nette. Une ligne trop longue avance au rythme du chant.
        void Chanter(Canvas d, double x, double y, double l, double taille)
        {
            var l_ = vers; const double M = 8; var c = Poser(d, new Canvas { Width = l + 2 * M, Height = 20, ClipToBounds = true, IsHitTestVisible = false, OpacityMask = new LinearGradientBrush(new GradientStopCollection { new GradientStop(Colors.Transparent, 0), new GradientStop(Colors.Black, M), new GradientStop(Colors.Black, l + M), new GradientStop(Colors.Transparent, l + 2 * M) }.Etaler(l + 2 * M), new Point(0, 0), new Point(l + 2 * M, 0)) { MappingMode = BrushMappingMode.Absolute } }, x - M, y);
            int vu = -2; UIElement ligne = null; var encre = Teinte(); Action<bool> dire = null; dire = vite =>
            {
                double p = Instant + 180; int n = Paroles.Ici(l_, p); if (n == vu) return; vu = n; string mot = n < 0 ? "" : l_[n].Mot; double fin = n + 1 < l_.Count ? l_[n + 1].T : dureeMs, t = Math.Max(600, fin - Math.Max(p, n < 0 ? 0 : l_[n].T)); if (mot == "") mot = t > 2500 ? "♪" : ""; var vieux = ligne; ligne = null;
                if (vieux != null) { if (vite) c.Children.Remove(vieux); else { var o = Ui.Anim(vieux.Opacity, 0, 170); o.Completed += delegate { c.Children.Remove(vieux); }; vieux.BeginAnimation(OpacityProperty, o); var m = new TranslateTransform(); vieux.RenderTransform = m; m.BeginAnimation(TranslateTransform.YProperty, Ui.Anim(0, -9, 190)); } }
                if (mot == "") return; var b = new TextBlock { Text = mot, FontSize = taille, FontWeight = FontWeights.SemiBold, Foreground = encre }; b.Measure(new Size(double.PositiveInfinity, 20)); double w = b.DesiredSize.Width; var h = new Canvas { Width = l, Height = 20 }; var g = Poser(h, b, 0, 1); c.Children.Add(h); Canvas.SetLeft(h, M); ligne = h; if (vite) return;
                var bas = new TranslateTransform(); h.RenderTransform = bas; bas.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(9, 0, TimeSpan.FromMilliseconds(420)) { EasingFunction = new Elan { Rebond = .25 } }); Nettoyer(h, 60, 220, 5);
                if (w > l) { var z = new TranslateTransform(); b.RenderTransform = z; double dur = Math.Min(t * .72, (w - l) * 34 + 600); var a = new DoubleAnimation(0, l - w, TimeSpan.FromMilliseconds(dur)) { BeginTime = TimeSpan.FromMilliseconds(Math.Min(700, t * .16)), EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } }; Timeline.SetDesiredFrameRate(a, 40); z.BeginAnimation(TranslateTransform.XProperty, a); }
            };
            dire(true); if (essai) return; var tic = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) }; tic.Tick += delegate { if (!c.IsVisible || !c.IsLoaded) tic.Stop(); else dire(false); }; c.IsVisibleChanged += delegate { if (c.IsVisible) { vu = -2; dire(true); tic.Start(); } else tic.Stop(); }; c.Loaded += delegate { tic.Start(); };
        }
    }

    static class Arrets
    {
        // Des arrets donnes en pixels, rendus en parts de la largeur.
        public static GradientStopCollection Etaler(this GradientStopCollection g, double l) { foreach (var s in g) s.Offset /= l; return g; }
    }
}
