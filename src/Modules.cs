// GlowUp, contenu de chaque widget : meteo, calendrier, horloges, musique, photos, listes, notes... C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using WF = System.Windows.Forms;

namespace GlowUp
{
    static partial class W32
    {
        [DllImport("kernel32.dll")] public static extern bool GetSystemTimes(out long repos, out long noyau, out long utilisateur);
        [DllImport("icu.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)] public static extern int ucal_getWindowsTimeZoneID(string id, int l, StringBuilder r, int c, out int etat);
    }

    // Recherche d'une ville : seul le nom tape part chez Open-Meteo (service libre, sans compte).
    static class Villes
    {
        public static Dictionary<string, object> Telecharger(string u) { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; using (var w = new WebClient { Encoding = Encoding.UTF8 }) return (Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(w.DownloadString(u)); }
        public static void Demander(string titre, string valeur, Action<Dictionary<string, object>> suite)
        {
            Saisie.Demander(titre, valeur, delegate(string nom)
            {
                var d = Dispatcher.CurrentDispatcher; Task.Run(() => Telecharger("https://geocoding-api.open-meteo.com/v1/search?count=1&language=" + Tr.C.TwoLetterISOLanguageName + "&name=" + Uri.EscapeDataString(nom))).ContinueWith(t => d.BeginInvoke(new Action(delegate
                {
                    object r; if (t.IsFaulted || !t.Result.TryGetValue("results", out r) || ((object[])r).Length == 0) { Alerte.Dire(t.IsFaulted ? Tr._("Pas de connexion.") : Tr._("Ville introuvable : ") + nom, null); return; }
                    try { suite((Dictionary<string, object>)((object[])r)[0]); } catch (Exception e) { Journal.Noter("ville", e); }
                })));
            });
        }
        // « Asia/Tokyo » -> « Tokyo Standard Time »
        public static string Fuseau(string iana) { var b = new StringBuilder(128); int e, n = W32.ucal_getWindowsTimeZoneID(iana, -1, b, 128, out e); return e <= 0 && n > 0 ? b.ToString(0, n) : "UTC"; }
    }

    // Symbole de meteo en plusieurs couleurs, comme sur le Mac.
    class Astre : FrameworkElement
    {
        readonly string nom; public Astre(string n, double t) { nom = n; Width = Height = t; IsHitTestVisible = false; }
        protected override void OnRender(DrawingContext d)
        {
            Brush j = Dessin.B("#FFD426"), b = Brushes.White, p = Dessin.B("#7CD0FF"), l = Dessin.B("#FFF1B8"); d.PushTransform(new ScaleTransform(Width / 24, Height / 24));
            Sym.Tracer(d, nom, i => nom == "soleil" ? j : nom == "lune" ? l : nom == "eclaircie" ? (i < 2 ? j : b) : nom == "eclaircienuit" ? (i < 1 ? l : b) : nom == "pluie" ? (i < 1 ? b : p) : nom == "orage" ? (i < 1 ? b : j) : b); d.Pop();
        }
    }

    // ---------- Meteo ----------
    class WMeteo : Module
    {
        class Releve { public Dictionary<string, object> R; public DateTime Lu; public bool EnCours; }
        static readonly Dictionary<string, Releve> releves = new Dictionary<string, Releve>(); Dictionary<string, object> vu; public static bool Direct;
        string Ville { get { return F.Option.Length > 0 ? F.Option : Reglages.Texte("ville", Tr.Francais ? "Paris;48.8534;2.3488" : "London;51.5085;-0.1257"); } }
        protected override string Accent { get { return "#3A8DDE"; } }
        public override Action Clic { get { return delegate { Releve l; if (releves.TryGetValue(Ville, out l)) l.Lu = DateTime.MinValue; Battre(true); }; } }
        public override IEnumerable<Article> Options()
        {
            yield return Article.De(Tr._("Changer de ville…"), delegate
            {
                Villes.Demander(Tr._("Ville pour la météo"), Ville.Split(';')[0], delegate(Dictionary<string, object> v)
                {
                    string o = v["name"] + ";" + Convert.ToDouble(v["latitude"]).ToString("0.####", CultureInfo.InvariantCulture) + ";" + Convert.ToDouble(v["longitude"]).ToString("0.####", CultureInfo.InvariantCulture); if (Reglages.Texte("ville", "").Length == 0) Reglages.Ecrire("ville", o); vu = null; Changer(o);
                });
            });
        }
        static string Adresse(string ville) { var v = ville.Split(';'); return "https://api.open-meteo.com/v1/forecast?latitude=" + v[1] + "&longitude=" + v[2] + "&current=temperature_2m,weather_code,is_day&hourly=temperature_2m,weather_code,is_day&daily=weather_code,temperature_2m_max,temperature_2m_min&timezone=auto&forecast_days=7" + (RegionInfo.CurrentRegion.IsMetric ? "" : "&temperature_unit=fahrenheit"); }
        public override void Battre(bool minute)
        {
            string v = Ville; Releve l; if (!releves.TryGetValue(v, out l)) releves[v] = l = new Releve(); if (l.R != vu && l.R != null) { vu = l.R; Refaire(); }
            if (Direct) { if (l.R == null) l.R = Villes.Telecharger(Adresse(v)); if (vu != l.R) { vu = l.R; Refaire(); } return; }
            Charger(v, l, Vue.Dispatcher, delegate { if (!Ferme) Battre(false); });
        }
        static void Charger(string v, Releve l, System.Windows.Threading.Dispatcher d, Action fini)
        {
            if (l.EnCours || (DateTime.Now - l.Lu).TotalMinutes < 30) return; l.EnCours = true;
            Task.Run(() => Villes.Telecharger(Adresse(v))).ContinueWith(t => d.BeginInvoke(new Action(delegate { l.EnCours = false; l.Lu = t.IsFaulted ? DateTime.Now.AddMinutes(-27) : DateTime.Now; if (t.IsFaulted) return; l.R = t.Result; fini(); })));
        }
        // Pour l'encoche : ville, temperature, signe, ciel, maximum, minimum. Le meme releve que le widget : une seule demande par demi-heure.
        public static string Defaut { get { return Reglages.Texte("ville", Tr.Francais ? "Paris;48.8534;2.3488" : "London;51.5085;-0.1257"); } }
        public static string[] Resume(System.Windows.Threading.Dispatcher d, Action pret)
        {
            string v = Defaut; Releve l; if (!releves.TryGetValue(v, out l)) releves[v] = l = new Releve(); if (d == null) { if (l.R == null) l.R = Villes.Telecharger(Adresse(v)); } else Charger(v, l, d, pret); var r = new string[6]; r[0] = v.Split(';')[0]; if (l.R == null) return r;
            var a = (Dictionary<string, object>)l.R["current"]; var j = (Dictionary<string, object>)l.R["daily"]; var c = Ciel(Convert.ToInt32(a["weather_code"]), Convert.ToInt32(a["is_day"]) == 1); r[1] = Deg(a["temperature_2m"]); r[2] = c[0]; r[3] = c[1]; r[4] = Deg(((object[])j["temperature_2m_max"])[0]); r[5] = Deg(((object[])j["temperature_2m_min"])[0]); return r;
        }
        public static void ChangerVille()
        {
            Villes.Demander(Tr._("Ville pour la météo"), Defaut.Split(';')[0], delegate(Dictionary<string, object> v) { Reglages.Ecrire("ville", v["name"] + ";" + Convert.ToDouble(v["latitude"]).ToString("0.####", CultureInfo.InvariantCulture) + ";" + Convert.ToDouble(v["longitude"]).ToString("0.####", CultureInfo.InvariantCulture)); Encoche.Appliquer(); });
        }
        static string Deg(object o) { return Math.Round(Convert.ToDouble(o)).ToString("0") + "°"; }
        public static string[] Ciel(int k, bool jour)
        {
            if (k == 0) return new[] { jour ? "soleil" : "lune", jour ? Tr._("Ensoleillé") : Tr._("Ciel dégagé") }; if (k <= 2) return new[] { jour ? "eclaircie" : "eclaircienuit", k == 1 ? Tr._("Peu nuageux") : Tr._("Éclaircies") }; if (k == 3) return new[] { "nuage", Tr._("Couvert") }; if (k <= 48) return new[] { "brume", Tr._("Brouillard") };
            if (k <= 57) return new[] { "pluie", Tr._("Bruine") }; if (k <= 67) return new[] { "pluie", Tr._("Pluie") }; if (k <= 77) return new[] { "neige", Tr._("Neige") }; if (k <= 82) return new[] { "pluie", Tr._("Averses") }; if (k <= 86) return new[] { "neige", Tr._("Averses de neige") }; return new[] { "orage", Tr._("Orage") };
        }
        // La couleur du ciel, de jour comme de nuit.
        protected override string[] Palette()
        {
            string s = "soleil"; bool j = true; if (vu != null) { var a = (Dictionary<string, object>)vu["current"]; j = Convert.ToInt32(a["is_day"]) == 1; s = Ciel(Convert.ToInt32(a["weather_code"]), j)[0]; }
            string h, b; if (s == "lune") { h = "#0A1233"; b = "#2C3870"; } else if (s == "eclaircienuit" || !j) { h = "#151D33"; b = "#3A4663"; } else if (s == "soleil") { h = "#1F6FCB"; b = "#62A6E8"; } else if (s == "eclaircie") { h = "#2F74BF"; b = "#739FCB"; } else if (s == "neige") { h = "#5F7894"; b = "#8CA2B8"; } else if (s == "orage") { h = "#2B3042"; b = "#545C73"; } else if (s == "pluie") { h = "#3F5067"; b = "#697C93"; } else { h = "#566A80"; b = "#8494A5"; }
            return new[] { h, b, "#FFFFFF", "#FFFFFF" };
        }
        FrameworkElement Signe(string n, double t) { return T.Genre == "couleur" || T.Genre == "sombre" ? (FrameworkElement)new Astre(n, t) : new Sym(n, t, T.Accent); }
        protected override void Dessiner()
        {
            Poser(Mot(Ville.Split(';')[0], 13, FontWeights.SemiBold, 1, Petit ? 122 : 240, TextAlignment.Left), 18, 14); if (vu == null) { Poser(Mot(Tr._("Chargement…"), 12, FontWeights.Normal, .6), 18, 40); return; }
            var a = (Dictionary<string, object>)vu["current"]; var hr = (Dictionary<string, object>)vu["hourly"]; var d = (Dictionary<string, object>)vu["daily"]; var ciel = Ciel(Convert.ToInt32(a["weather_code"]), Convert.ToInt32(a["is_day"]) == 1); object[] max = (object[])d["temperature_2m_max"], min = (object[])d["temperature_2m_min"];
            var g = Mot(Deg(a["temperature_2m"]), Petit ? 46 : 41, FontWeights.Light, 1); g.FontFamily = Police.Titre; Poser(g, 16, Petit ? 28 : 26);
            if (Petit) { Poser(Signe(ciel[0], 23), 17, 91); Poser(Mot(ciel[1], 12, FontWeights.SemiBold, 1, 96, TextAlignment.Left), 46, 94); Poser(Mot(Tr._("Max ") + Deg(max[0]) + Tr._("  Min ") + Deg(min[0]), 12, FontWeights.SemiBold, .85), 18, 121); return; }
            Poser(Signe(ciel[0], 25), 278, 13); Poser(Mot(ciel[1], 12, FontWeights.SemiBold, 1, 150, TextAlignment.Right), 154, 41); Poser(Mot(Tr._("Max ") + Deg(max[0]) + Tr._("  Min ") + Deg(min[0]), 12, FontWeights.SemiBold, .9, 150, TextAlignment.Right), 154, 56);
            var h = (object[])hr["time"]; string ici = ((string)a["time"]).Substring(0, 13); int o = Math.Max(0, Array.FindIndex(h, x => ((string)x).StartsWith(ici)));
            for (int i = 0; i < 6; i++)
            {
                int k = o + 1 + i; if (k >= h.Length) break; double x = 12 + i * 50.4; Poser(Mot(Tr.Heure(int.Parse(((string)h[k]).Substring(11, 2))), 11, FontWeights.Medium, .8, 46, TextAlignment.Center), x, 82);
                Poser(Signe(Ciel(Convert.ToInt32(((object[])hr["weather_code"])[k]), Convert.ToInt32(((object[])hr["is_day"])[k]) == 1)[0], 22), x + 12, 98); Poser(Mot(Deg(((object[])hr["temperature_2m"])[k]), 12, FontWeights.SemiBold, 1, 48, TextAlignment.Center), x, 124);
            }
            if (!Grand) return; Poser(new Border { Width = 286, Height = 1, Background = T.Trait }, 18, 154); double bas = min.Min(x => Convert.ToDouble(x)), haut = max.Max(x => Convert.ToDouble(x)); var jours = (object[])d["time"];
            for (int i = 0; i < Math.Min(5, jours.Length); i++)
            {
                double y = 163 + i * 30, n = Convert.ToDouble(min[i]), m = Convert.ToDouble(max[i]), e = Math.Max(1, haut - bas); var j = DateTime.Parse((string)jours[i], CultureInfo.InvariantCulture); string nom = i == 0 ? Tr._("Aujourd’hui") : Tr.C.TextInfo.ToTitleCase(j.ToString("dddd", Tr.C));
                Poser(Mot(nom, 12.5, FontWeights.SemiBold, 1, 88, TextAlignment.Left), 18, y + 3); Poser(Signe(Ciel(Convert.ToInt32(((object[])d["weather_code"])[i]), true)[0], 21), 108, y); Poser(Mot(Deg(min[i]), 12.5, FontWeights.SemiBold, .65, 32, TextAlignment.Right), 138, y + 3); Poser(Mot(Deg(max[i]), 12.5, FontWeights.SemiBold, 1, 32, TextAlignment.Right), 274, y + 3);
                Poser(new Border { Width = 88, Height = 5, CornerRadius = new CornerRadius(2.5), Background = T.Trait }, 182, y + 9); Poser(new Border { Width = Math.Max(6, 88 * (m - n) / e), Height = 5, CornerRadius = new CornerRadius(2.5), Background = T.Genre == "couleur" || T.Genre == "sombre" ? (Brush)Chaud : T.Accent }, 182 + 88 * (n - bas) / e, y + 9);
            }
        }
        static readonly Brush Chaud = Fige(new LinearGradientBrush(Dessin.C("#7CD0FF"), Dessin.C("#FFC53D"), 0)); static Brush Fige(Brush b) { b.Freeze(); return b; }
    }

    // ---------- Calendrier et date ----------
    class WCalendrier : Module
    {
        DateTime vu; int mois; protected override string Accent { get { return "#FF3B30"; } } public override Action Clic { get { return delegate { Agenda.Basculer(); }; } }
        public override void Battre(bool minute) { if (vu != DateTime.Today) Repasser(); }
        // La molette montre les autres mois ; le mois en cours revient quand la souris s'en va.
        public override bool Defile { get { return true; } } public override void Tourner(int s) { mois = Math.Max(-1200, Math.Min(1200, mois + s)); Repasser(); } public override void Quitte() { if (mois != 0) Glisse(mois > 0 ? -1 : 1, delegate { mois = 0; Repasser(); }); }
        protected override void Dessiner()
        {
            vu = DateTime.Today; var a = mois == 0 ? vu : new DateTime(vu.Year, vu.Month, 1).AddMonths(mois); var f = Tr.C; if (Petit) { var t = Mot(a.ToString(a.Year == vu.Year ? "MMMM" : "MMMM yyyy", f).ToUpper(f), 10.5, FontWeights.SemiBold, 1); t.Foreground = T.Accent; Poser(t, 17, 16); Grille(a, 12.5, 33, 18.6); return; }
            var j = Mot(mois == 0 ? a.ToString("dddd", f).ToUpper(f) : a.Year.ToString(), 11.5, FontWeights.SemiBold, 1); j.Foreground = T.Accent; Poser(j, 20, 18); var n = Mot(mois == 0 ? a.Day.ToString() : f.TextInfo.ToTitleCase(a.ToString("MMM", f).TrimEnd('.')), mois == 0 ? 62 : 44, FontWeights.Light, 1); n.FontFamily = Police.Titre; Poser(n, 17, mois == 0 ? 28 : 39);
            Poser(Mot(f.TextInfo.ToTitleCase(a.ToString("MMMM yyyy", f)), 12.5, FontWeights.SemiBold, .9), 20, 105); Poser(Mot(mois != 0 ? DateTime.DaysInMonth(a.Year, a.Month) + " " + Tr._("jours") : Tr._("Semaine ") + f.Calendar.GetWeekOfYear(a, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday), 11.5, FontWeights.Medium, .55), 20, 123); Grille(a, 172, 19, 19);
        }
        void Grille(DateTime a, double x0, double y0, double px)
        {
            for (int i = 0; i < 7; i++) Case(Tr.Lettre(i), x0 + i * px, y0, i > 4 ? .45 : .7, false, px); var d = new DateTime(a.Year, a.Month, 1); int k = ((int)d.DayOfWeek + 6) % 7, n = DateTime.DaysInMonth(a.Year, a.Month); double pas = (k + n) > 35 ? (Petit ? 15.6 : 17) : (Petit ? 18 : 20);
            for (int j = 1; j <= n; j++, k++) Case(j.ToString(), x0 + k % 7 * px, y0 + (k / 7 + 1) * pas, k % 7 > 4 ? .5 : 1, mois == 0 && j == a.Day, px);
        }
        void Case(string t, double x, double y, double o, bool ici, double l) { if (ici) Poser(new Ellipse { Width = 17, Height = 17, Fill = T.Accent }, x + (l - 17) / 2, y - 1.7); var b = Mot(t, 10.5, FontWeights.SemiBold, ici ? 1 : o, l, TextAlignment.Center); if (ici) b.Foreground = T.Sur; Poser(b, x, y); }
    }
    class WJour : Module
    {
        DateTime vu; protected override string Accent { get { return "#FF3B30"; } } public override Action Clic { get { return delegate { Agenda.Basculer(); }; } }
        public override void Battre(bool minute) { if (vu != DateTime.Today) Repasser(); }
        protected override void Dessiner()
        {
            var a = vu = DateTime.Today; var f = Tr.C; var j = Mot(a.ToString("dddd", f).ToUpper(f), 13, FontWeights.SemiBold, 1, 155, TextAlignment.Center); j.Foreground = T.Accent; Poser(j, 0, 20); var n = Mot(a.Day.ToString(), 72, FontWeights.Normal, 1, 155, TextAlignment.Center); n.FontFamily = Police.Titre; Poser(n, 0, 31); Poser(Mot(f.TextInfo.ToTitleCase(a.ToString("MMMM", f)), 13, FontWeights.Medium, .6, 155, TextAlignment.Center), 0, 119);
        }
    }

    // ---------- Horloges ----------
    class WHorloges : Module
    {
        static string Defaut { get { return "Paris;Romance Standard Time|" + (Tr.Francais ? "Londres" : "London") + ";GMT Standard Time|New York;Eastern Standard Time|Tokyo;Tokyo Standard Time"; } } protected override string Accent { get { return "#FF9F0A"; } }
        int vue; protected virtual int Vues { get { return Petit ? 4 : 1; } } public override int Pages { get { return Vues; } } public override double Position { get { return vue; } } public override void Tourner(int s) { vue = Tour(vue + s, 4); Repasser(); }
        protected string[][] Lieux()
        {
            var a = Defaut.Split('|'); var b = (F.Option.Length > 0 ? F.Option : Reglages.Texte("horloges", Defaut)).Split('|'); var r = new string[4][];
            for (int i = 0; i < 4; i++) { r[i] = (i < b.Length ? b[i] : a[i]).Split(';'); try { TimeZoneInfo.FindSystemTimeZoneById(r[i][1]); } catch (Exception e) { Journal.Noter("horloges", e.Message); r[i] = a[i].Split(';'); } } return r;
        }
        public override Action Clic { get { return delegate { Agenda.Basculer(); }; } }
        public override void Battre(bool minute) { if (minute) Repasser(); }
        public override IEnumerable<Article> Options()
        {
            var l = Lieux(); for (int i = 0; i < (Petit ? 1 : 4); i++)
            {
                int n = Petit ? vue : i; yield return Article.De(Tr._("Remplacer ") + l[n][0] + "…", delegate { Villes.Demander(Tr._("Ville pour l’horloge"), l[n][0], delegate(Dictionary<string, object> v) { var x = Lieux(); x[n] = new[] { ((string)v["name"]).Replace(";", " ").Replace("|", " "), Villes.Fuseau((string)v["timezone"]) }; Changer(string.Join("|", x.Select(y => y[0] + ";" + y[1]))); }); });
            }
        }
        protected override void Dessiner()
        {
            var l = Lieux(); var ici = DateTime.Now; for (int i = Petit ? vue : 0; i < (Petit ? vue + 1 : 4); i++)
            {
                var t = TimeZoneInfo.ConvertTime(ici, TimeZoneInfo.FindSystemTimeZoneById(l[i][1])); int d = (t.Date - ici.Date).Days, k = (int)Math.Round((t - ici).TotalHours); string jour = d == 0 ? Tr._("Aujourd’hui") : d > 0 ? Tr._("Demain") : Tr._("Hier"), ecart = (k >= 0 ? "+" : "−") + Math.Abs(k) + " H";
                if (Petit) { Cadran(77.5, 61, 45, t); Poser(Mot(l[i][0], 13, FontWeights.SemiBold, 1, 135, TextAlignment.Center), 10, 111); Poser(Mot(jour + ", " + ecart, 11, FontWeights.Medium, .6, 135, TextAlignment.Center), 10, 128); continue; }
                double cx = 48 + i * 75.4; Cadran(cx, 56, 33, t); Poser(Mot(l[i][0], 11.5, FontWeights.SemiBold, 1, 74, TextAlignment.Center), cx - 37, 97); Poser(Mot(jour, 10.5, FontWeights.Medium, .62, 74, TextAlignment.Center), cx - 37, 112); Poser(Mot(ecart, 10.5, FontWeights.Medium, .62, 74, TextAlignment.Center), cx - 37, 125);
            }
        }
        // Cadran blanc le jour, noir la nuit, comme sur l'iPhone.
        void Cadran(double x, double y, double r, DateTime t)
        {
            bool peint = T.Genre == "couleur" || T.Genre == "sombre", jour = t.Hour >= 6 && t.Hour < 18; Brush fond = !peint ? T.Trait : Dessin.B(jour ? "#FFFFFF" : "#101012"), encre = !peint ? T.Encre : jour ? Dessin.B("#1C1C1E") : Brushes.White; double s = r / 33;
            Poser(new Ellipse { Width = 2 * r, Height = 2 * r, Fill = fond, Stroke = peint ? T.Trait : null, StrokeThickness = 1 }, x - r, y - r); for (int n = 1; n <= 12; n++) { double a = n * Math.PI / 6; var c = Mot(n.ToString(), 8.4 * s, FontWeights.SemiBold, .95, 16 * s, TextAlignment.Center); c.Foreground = encre; Poser(c, x + Math.Sin(a) * 26.5 * s - 8 * s, y - Math.Cos(a) * 26.5 * s - 5.4 * s); }
            Aiguille(x, y, 13.5 * s, 2.7 * s, (t.Hour % 12 + t.Minute / 60.0) * 30, encre); Aiguille(x, y, 21.5 * s, 1.9 * s, t.Minute * 6, encre); double p = 5 * s; Poser(new Ellipse { Width = p, Height = p, Fill = peint ? T.Accent : encre }, x - p / 2, y - p / 2);
        }
        void Aiguille(double x, double y, double l, double e, double a, Brush b) { C.Children.Add(new Line { X1 = x, Y1 = y + 3, X2 = x, Y2 = y - l, Stroke = b, StrokeThickness = e, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, RenderTransform = new RotateTransform(a, x, y) }); }
    }

    // ---------- Musique, batterie, et la pile qui montre l'une ou l'autre ----------
    class WMusique : Module
    {
        readonly string genre; string etat; bool enCours, secteur; Morceau m; string[] teinte; int niveau = 82, reste = -1, force; public WMusique(string g) { genre = g; }
        bool Chanson { get { return genre == "musique" || (genre == "pile" && (force == 1 || (force == 0 && m != null))); } }
        protected override string Accent { get { return "#34C759"; } }
        protected override string[] Palette() { return !Chanson ? null : teinte ?? new[] { "#E63A5E", "#8B2A74", "#FFFFFF", "#FFFFFF" }; }
        public override Action Clic { get { return Chanson ? (Action)null : delegate { Preferences.Ouvrir("batterie"); }; } }
        public override int Pages { get { return genre == "pile" ? 2 : 1; } } public override double Position { get { return Chanson ? 0 : 1; } } public override void Tourner(int sens) { force = Chanson ? 2 : 1; Refaire(); }
        public override async void Battre(bool minute)
        {
            if (enCours || Ferme) return; enCours = true; try
            {
                if (genre != "batterie" && !Essai)
                {
                    var n = await Musique.Lire(false); if (Ferme) return; string e = n == null ? "" : n.Titre + "|" + n.Artiste + "|" + n.Joue; if (e != etat)
                    {
                        bool autre = n == null || m == null || n.Titre != m.Titre; etat = e; if (n != null) n = await Musique.Lire(true) ?? n; if (Ferme) return; if (autre && genre == "pile") force = 0; m = n; teinte = m != null && m.Image != null ? Dominante(m.Image) : null; Refaire();
                    }
                }
                var p = WF.SystemInformation.PowerStatus; bool s = p.PowerLineStatus == WF.PowerLineStatus.Online; int v = Math.Min(100, (int)Math.Round(p.BatteryLifePercent * 100)), r = p.BatteryLifeRemaining; if (v != niveau || s != secteur || r / 300 != reste / 300) { niveau = v; secteur = s; reste = r; if (!Chanson) Repasser(); }
            }
            catch (Exception x) { Journal.Noter("widget " + genre, x); } finally { enCours = false; }
        }
        // Degrade tire de la pochette, assez fonce pour du texte blanc.
        static string[] Dominante(BitmapSource i)
        {
            var s = new FormatConvertedBitmap(new TransformedBitmap(i, new ScaleTransform(12.0 / i.PixelWidth, 12.0 / i.PixelHeight)), PixelFormats.Bgr32, null, 0); int w = s.PixelWidth, h = s.PixelHeight; var p = new byte[w * h * 4]; s.CopyPixels(p, w * 4, 0); double r = 0, g = 0, b = 0, t = 0;
            for (int k = 0; k < p.Length; k += 4) { double vif = 12 + Math.Max(p[k], Math.Max(p[k + 1], p[k + 2])) - Math.Min(p[k], Math.Min(p[k + 1], p[k + 2])); b += p[k] * vif; g += p[k + 1] * vif; r += p[k + 2] * vif; t += vif; }
            var c = Color.FromRgb((byte)(r / t), (byte)(g / t), (byte)(b / t)); double lum = (.3 * c.R + .59 * c.G + .11 * c.B) / 255; if (lum > .42) c = Theme.Meler(Colors.Black, c, .42 / lum); return new[] { c.ToString(), Theme.Meler(c, Colors.Black, .45).ToString(), "#FFFFFF", "#FFFFFF" };
        }
        protected override void Dessiner() { if (Chanson) Chant(); else Batterie(); }
        void Batterie()
        {
            const double X = 18, Y = 18, D = 62; Anneau(X, Y, D, 6.5, niveau / 100.0, niveau <= 20 && !secteur ? Propre("#FF453A") : T.Accent); Poser(new Sym("portable", 27, T.Encre), X + D / 2 - 13.5, Y + D / 2 - 13); if (secteur) Poser(new Sym("eclair", 15, T.Encre), X + D / 2 - 7.5, Y - 5.5);
            double x = Petit ? 0 : 84; var t = Mot(Tr.Pour(niveau), 28, FontWeights.Normal, 1); t.FontFamily = Police.Titre; Poser(t, 17 + x, 91 - (Petit ? 0 : 66)); Poser(Mot(secteur ? (niveau >= 99 ? Tr._("Chargée") : Tr._("En charge")) : reste > 0 ? Tr._("Reste ") + reste / 3600 + " h " + (reste / 60 % 60).ToString("00") : Tr._("Sur batterie"), 11.5, FontWeights.Medium, .65), 18 + x, 125 - (Petit ? 0 : 66));
            if (!Petit) { Poser(Mot(Tr._("Batterie"), 12.5, FontWeights.SemiBold, .9), 18, 100); Jauge(18, 126, 286, 9, niveau / 100.0, niveau <= 20 && !secteur ? Propre("#FF453A") : T.Accent); }
        }
        void Chant()
        {
            double d = Petit ? 58 : 123, x = Petit ? 16 : 156, l = Petit ? 124 : 150; bool image = m != null && m.Image != null; Poser(new Border { Width = d, Height = d, CornerRadius = new CornerRadius(Petit ? 10 : 14), Background = image ? Image(m.Image) : T.Trait, Child = image ? null : new Sym("note", d * .45, T.Encre) }, 16, 16); Poser(new Sym("note", 18, T.Encre), L - 34, 16);
            Poser(Mot(m != null ? m.Titre : Essai ? Tr._("Titre du morceau") : Tr._("Rien en lecture"), Petit ? 12.5 : 14, FontWeights.SemiBold, 1, l - (Petit ? 0 : 0), TextAlignment.Left), x, Petit ? 82 : 46); Poser(Mot(m != null ? m.Artiste : Essai ? Tr._("Artiste") : "", Petit ? 11.5 : 12.5, FontWeights.Medium, .7, l, TextAlignment.Left), x, Petit ? 98 : 65);
            double pas = Petit ? 43 : 50, cx = Petit ? 14 : 152; foreach (var q in new[] { "recul", m != null && m.Joue ? "pause" : "lecture", "avance" }) { string k = q; Poser(Touche(new Sym(q, Petit ? 19 : 24, T.Encre), Petit ? 40 : 46, Petit ? 28 : 38, 10, async delegate { try { await Musique.Agir(k); await Task.Delay(250); Battre(false); } catch (Exception e) { Journal.Noter("musique", e); } }), cx, Petit ? 117 : 99); cx += pas; }
        }
    }

    // ---------- Photos ----------
    class WPhoto : Module
    {
        string[] liste = { }; bool lu, enListe; int enCours; string attendu; readonly Pellicule film = new Pellicule(); readonly Dictionary<int, BitmapSource> images = new Dictionary<int, BitmapSource>(); readonly Dictionary<int, Brush> peintes = new Dictionary<int, Brush>(); protected override string[] Palette() { return new[] { "#48484C", "#2A2A2D", "#FFFFFF", "#FFFFFF" }; }
        static readonly string[] Types = { ".jpg", ".jpeg", ".png", ".bmp" };
        public WPhoto() { film.Page = Page; film.Avance = p => Avance(p); film.Pose = Preparer; }
        public override int Pages { get { return liste.Length; } } public override double Position { get { return film.R.X; } }
        public override Action Clic { get { return delegate { if (liste.Length > 1) film.Sauter(1); }; } } public override bool Rouler(int delta) { if (liste.Length > 1) film.Rouler(delta); return true; }
        static string[] Lister(string o)
        {
            if (o.Length == 0) o = Directory.Exists(Fonds.Dossier) ? Fonds.Dossier : AppDomain.CurrentDomain.BaseDirectory; try { return File.Exists(o) ? new[] { o } : Directory.Exists(o) ? Directory.GetFiles(o).Where(f => Types.Contains(System.IO.Path.GetExtension(f).ToLowerInvariant())).OrderBy(f => f).ToArray() : new string[0]; } catch (Exception e) { Journal.Noter("photos", e.Message); return new string[0]; }
        }
        // Le dossier est relu toutes les cinq minutes, sans faire attendre l'ecran ; la photo affichee ne change pas pour autant.
        void Relire()
        {
            string o = F.Option; if (WMeteo.Direct) { Recevoir(Lister(o)); return; } if (enListe) return; enListe = true; var d = Vue.Dispatcher; Task.Run(() => Lister(o)).ContinueWith(t => d.BeginInvoke(new Action(delegate { enListe = false; if (!Ferme) { if (o == F.Option) Recevoir(t.Result); else Relire(); } })));
        }
        void Recevoir(string[] l)
        {
            bool premier = !lu; lu = true; if (!premier && l.SequenceEqual(liste)) return; string vue = attendu ?? (liste.Length > 0 ? liste[Tour(film.But, liste.Length)] : null); attendu = null; liste = l; images.Clear(); peintes.Clear(); int n = vue == null ? -1 : Array.IndexOf(liste, vue); film.R.Poser(n >= 0 ? n : liste.Length == 0 ? 0 : (DateTime.Now.DayOfYear * 7 + (int)F.X) % liste.Length); Repasser(); Preparer();
        }
        // Une autre photo toutes les demi-heures.
        public override void Battre(bool minute) { if (!lu) Relire(); else if (minute) { if (DateTime.Now.Minute % 30 == 0 && liste.Length > 1 && !Vue.IsMouseOver) film.Sauter(1); if (DateTime.Now.Minute % 5 == 0) Relire(); } }
        Brush Page(int p)
        {
            if (liste.Length == 0) return null; int n = Tour(p, liste.Length); Brush b; if (peintes.TryGetValue(n, out b)) return b; BitmapSource i; if (images.TryGetValue(n, out i)) { b = i == null ? T.Trait : Image(i); b.Freeze(); peintes[n] = b; return b; } Charger(n); return WMeteo.Direct ? Page(p) : null;
        }
        // Les voisines sont pretes d'avance : la photo suivante est deja la quand on fait defiler. Les plus loin sont oubliees.
        void Preparer()
        {
            if (liste.Length == 0 || Ferme) return; int ici = film.But; var garde = new HashSet<int>(); for (int k = -2; k <= 2; k++) garde.Add(Tour(ici + k, liste.Length)); foreach (var k in images.Keys.Where(k => !garde.Contains(k)).ToList()) { images.Remove(k); peintes.Remove(k); } if (Essai) return; foreach (int k in new[] { 0, 1, -1 }) { int n = Tour(ici + k, liste.Length); if (!images.ContainsKey(n)) Charger(n); }
        }
        readonly HashSet<int> demandes = new HashSet<int>();
        void Charger(int n)
        {
            if (WMeteo.Direct) { images[n] = Ouvrir(liste[n], L, H); return; } if (enCours > 1 || !demandes.Add(n)) return; enCours++; var l = liste; string f = l[n]; double w = L, h = H; bool premiere = images.Count == 0; var d = Vue.Dispatcher;
            Task.Run(() => Ouvrir(f, w, h)).ContinueWith(t => d.BeginInvoke(new Action(delegate { enCours--; demandes.Remove(n); if (Ferme) return; if (l != liste || w != L || h != H) { film.InvalidateVisual(); return; } if (t.IsFaulted) Journal.Noter("photo", t.Exception.InnerException.Message); images[n] = t.IsFaulted ? null : t.Result; film.InvalidateVisual(); if (premiere) film.BeginAnimation(UIElement.OpacityProperty, Ui.Anim(.25, 1, 350)); if (!film.R.Marche) Preparer(); })));
        }
        // Lue juste a la taille du widget : legere en memoire, et nette. Les photos de telephone portent leur sens dans leurs informations : on les redresse.
        static BitmapSource Ouvrir(string f, double l, double h)
        {
            int angle = 0; double pw = 0, ph = 0; using (var s = File.OpenRead(f)) try { var t = BitmapFrame.Create(s, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None); pw = t.PixelWidth; ph = t.PixelHeight; var m = t.Metadata as BitmapMetadata; object o = m == null ? null : m.GetQuery("/app1/ifd/{ushort=274}"); if (o is ushort) angle = (ushort)o == 6 ? 90 : (ushort)o == 3 ? 180 : (ushort)o == 8 ? 270 : 0; } catch (Exception e) { System.Diagnostics.Debug.WriteLine(e.Message); }
            bool couche = angle % 180 != 0; double lw = couche ? h : l, lh = couche ? l : h; int large = pw > 0 && ph > 0 ? (int)Math.Ceiling(Math.Min(pw, 1.06 * Math.Max(lw, lh * pw / ph))) : (int)(Math.Max(l, h) * 1.6);
            var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = large; b.UriSource = new Uri(f); b.EndInit(); b.Freeze(); if (angle == 0) return b; var r = new TransformedBitmap(b, new RotateTransform(angle)); r.Freeze(); return r;
        }
        double la, ha;
        protected override void Dessiner()
        {
            if (la != L || ha != H) { la = L; ha = H; images.Clear(); } peintes.Clear(); film.Width = L; film.Height = H; if (film.Parent != null) ((Panel)film.Parent).Children.Remove(film); if (liste.Length == 0) { Poser(new Sym("photo", 34, T.Encre), L / 2 - 17, H / 2 - 28); Poser(Mot(lu ? Tr._("Clic droit pour choisir") : "", 11.5, FontWeights.Medium, .7, L, TextAlignment.Center), 0, H / 2 + 14); return; } Poser(film, 0, 0); film.InvalidateVisual();
        }
        void Prendre(string o) { lu = false; liste = new string[0]; images.Clear(); Changer(o); }
        public override IEnumerable<Article> Options()
        {
            yield return Article.De(Tr._("Photo suivante"), delegate { film.Sauter(1); });
            yield return Article.De(Tr._("Choisir une photo…"), delegate { var d = new Microsoft.Win32.OpenFileDialog { Filter = Tr._("Images|*.jpg;*.jpeg;*.png;*.bmp"), Title = Tr._("Choisir une photo") }; if (d.ShowDialog() == true) Prendre(d.FileName); });
            yield return Article.De(Tr._("Choisir un dossier de photos…"), delegate { using (var d = new WF.FolderBrowserDialog { Description = Tr._("Dossier dont les photos défilent"), ShowNewFolderButton = false, SelectedPath = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures) }) if (d.ShowDialog() == WF.DialogResult.OK) Prendre(d.SelectedPath); });
        }
    }

    // ---------- Liste a cocher ----------
    // Option : le titre, puis une ligne par chose ; « x » devant une ligne cochee, « - » sinon.
    class WRappels : Module
    {
        List<string> Lignes { get { return F.Option.Length > 0 ? F.Option.Split('\n').Skip(1).ToList() : Essai ? new List<string> { "x" + Tr._("Appeler maman"), "-" + Tr._("Faire les courses"), "-" + Tr._("Payer internet"), "-" + Tr._("Réviser une heure") } : new List<string>(); } } string Titre { get { return F.Option.Length > 0 ? F.Option.Split('\n')[0] : Tr._("À faire"); } }
        void Garder(string t, IEnumerable<string> l) { Changer(string.Join("\n", new[] { t }.Concat(l))); }
        int feuille; int Places { get { return Grand ? 9 : Petit ? 4 : 5; } } public override int Pages { get { return Math.Max(1, (Lignes.Count + Places - 1) / Places); } } public override double Position { get { return Tour(feuille, Pages); } } public override void Tourner(int s) { feuille = Tour(feuille + s, Pages); Repasser(); }
        public override Action Clic { get { return Ecrire; } }
        void Ecrire()
        {
            var avant = Lignes; Saisie.Ouvrir(Tr._("Liste à cocher"), new[] { new Saisie.Champ { Nom = Tr._("Titre"), Valeur = Titre }, new Saisie.Champ { Nom = Tr._("Une ligne par chose à faire"), Valeur = string.Join("\r\n", avant.Select(x => x.Substring(1))), Long = true } },
                delegate(string[] v) { Garder(v[0].Length > 0 ? v[0] : Tr._("À faire"), v[1].Split('\n').Select(x => x.Trim()).Where(x => x.Length > 0).Select(x => (avant.Contains("x" + x) ? "x" : "-") + x)); return null; });
        }
        public override IEnumerable<Article> Options() { yield return Article.De(Tr._("Modifier la liste…"), Ecrire); if (Lignes.Any(x => x[0] == 'x')) yield return Article.De(Tr._("Effacer les lignes cochées"), delegate { Garder(Titre, Lignes.Where(x => x[0] != 'x')); }); }
        protected override void Dessiner()
        {
            var l = Lignes; int reste = l.Count(x => x[0] != 'x'); bool cote = !Petit && !Grand; var t = Mot(Titre, 13.5, FontWeights.Bold, 1, cote ? 96 : L - 70, TextAlignment.Left); t.Foreground = T.Accent; Poser(t, 17, cote ? 112 : 17); var n = Mot(reste.ToString(), cote ? 34 : 20, FontWeights.SemiBold, 1, 44, cote ? TextAlignment.Left : TextAlignment.Right); n.FontFamily = Police.Titre; Poser(n, cote ? 17 : L - 61, cote ? 14 : 12);
            double x0 = cote ? 118 : 13, y = cote ? 15 : 44, large = L - x0 - 12; int places = Places, debut = Tour(feuille, Pages) * places; if (l.Count == 0) { var v = Mot(Tr._("Clique pour écrire ta liste"), 12, FontWeights.Medium, .55, large - 6, TextAlignment.Left); v.TextWrapping = TextWrapping.Wrap; Poser(v, x0 + 4, y + 4); return; }
            for (int i = debut; i < Math.Min(debut + places, l.Count); i++)
            {
                int k = i; bool fait = l[i][0] == 'x'; var g = new Grid { Width = large, Height = 24 }; g.Children.Add(new Border { Width = 15, Height = 15, CornerRadius = new CornerRadius(8), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(4, 0, 0, 0), BorderThickness = new Thickness(1.5), BorderBrush = fait ? T.Accent : T.Trait, Background = fait ? T.Accent : Brushes.Transparent, Child = fait ? new Sym("fait", 11, T.Sur) : null });
                var m = Mot(l[i].Substring(1), 12, FontWeights.Medium, fait ? .45 : 1); m.Margin = new Thickness(25, 0, 4, 0); m.VerticalAlignment = VerticalAlignment.Center; if (fait) m.TextDecorations = TextDecorations.Strikethrough; g.Children.Add(m); Poser(Touche(g, large, 24, 8, delegate { var z = Lignes; z[k] = (z[k][0] == 'x' ? "-" : "x") + z[k].Substring(1); Garder(Titre, z); }), x0, y + (i - debut) * (Grand ? 29 : 25));
            }
            if (l.Count > debut + places && Grand) Poser(Mot("+ " + (l.Count - debut - places), 11.5, FontWeights.Medium, .55), 20, y + places * 29 - 4);
        }
    }

    // ---------- Note ----------
    class WNote : Module
    {
        protected override string[] Palette() { return new[] { "#FFE98F", "#FFD863", "#3B2F08", "#8A6100" }; } protected override string Accent { get { return "#FFD60A"; } } public override Action Clic { get { return Ecrire; } }
        void Ecrire() { Saisie.Ouvrir(Tr._("Note"), new[] { new Saisie.Champ { Valeur = F.Option.Replace("\n", "\r\n"), Long = true } }, delegate(string[] v) { Changer(v[0].Replace("\r", "").Trim()); return null; }); }
        public override IEnumerable<Article> Options() { yield return Article.De(Tr._("Écrire…"), Ecrire); if (F.Option.Length > 0) yield return Article.De(Tr._("Copier le texte"), delegate { try { Clipboard.SetText(F.Option.Replace("\n", "\r\n")); } catch (COMException e) { Journal.Noter("note", e.Message); } }); }
        protected override void Dessiner()
        {
            string t = F.Option.Length > 0 ? F.Option : Essai ? Tr._("Idées\nUne note toujours sous les yeux, sur le bureau.") : Tr._("Note\nClique ici pour écrire."); int i = t.IndexOf('\n'); var p = Mot(i < 0 ? t : t.Substring(0, i), 13.5, FontWeights.Bold, 1, L - 34, TextAlignment.Left); double y = 16; if (i < 0) { p.FontWeight = FontWeights.Medium; p.TextWrapping = TextWrapping.Wrap; p.MaxHeight = H - 30; Poser(p, 17, y); return; } Poser(p, 17, y);
            var r = Mot(t.Substring(i + 1), 12.5, FontWeights.Medium, .85, L - 34, TextAlignment.Left); r.TextWrapping = TextWrapping.Wrap; r.LineHeight = 16.5; r.Height = Math.Floor((H - 36 - 14) / 16.5) * 16.5; Poser(r, 17, y + 21);
        }
    }

    // ---------- Compte a rebours ----------
    class WCompte : Module
    {
        DateTime vu; protected override string[] Palette() { return new[] { "#D42F63", "#E0692C", "#FFFFFF", "#FFFFFF" }; } protected override string Accent { get { return "#FF6482"; } } public override Action Clic { get { return Changer; } }
        DateTime Jour { get { DateTime d; var p = F.Option.Split('|'); return p.Length == 2 && DateTime.TryParseExact(p[1], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d : new DateTime(DateTime.Today.Year + 1, 1, 1); } } string Titre { get { return F.Option.Length > 0 ? F.Option.Split('|')[0] : Tr._("Nouvel An"); } }
        void Changer()
        {
            Saisie.Ouvrir(Tr._("Compte à rebours"), new[] { new Saisie.Champ { Nom = Tr._("Qu’est-ce que tu attends ?"), Valeur = Titre }, new Saisie.Champ { Nom = Tr._("Date, par exemple ") + new DateTime(DateTime.Today.Year + 1, 7, 14).ToString("d", Tr.C), Valeur = Jour.ToString("d", Tr.C) } },
                delegate(string[] v) { DateTime d; if (!DateTime.TryParse(v[1], Tr.C, DateTimeStyles.None, out d)) return Tr._("Je ne comprends pas cette date."); Changer(v[0].Replace("|", " ") + "|" + d.ToString("yyyy-MM-dd")); return null; });
        }
        public override IEnumerable<Article> Options() { yield return Article.De(Tr._("Changer le titre et la date…"), Changer); } public override void Battre(bool minute) { if (vu != DateTime.Today) Repasser(); }
        protected override void Dessiner()
        {
            vu = DateTime.Today; int n = (Jour - vu).Days; Poser(Mot(Titre, 13.5, FontWeights.SemiBold, 1, L - 36, TextAlignment.Left), 18, 16); var g = Mot(Math.Abs(n).ToString(), n > 999 ? 46 : 58, FontWeights.SemiBold, 1); g.FontFamily = Police.Titre; Poser(g, 16, n > 999 ? 46 : 38); string u = n == 0 ? Tr._("C’est aujourd’hui !") : n < 0 ? Tr._("jours passés") : n == 1 ? Tr._("jour") : Tr._("jours"); Poser(Mot(u, 12.5, FontWeights.SemiBold, .95), 18, 105);
            string d = Tr.C.TextInfo.ToTitleCase(Jour.ToString("ddd", Tr.C).TrimEnd('.')) + " " + Jour.ToString(Tr.Francais ? "d MMMM yyyy" : "MMM d, yyyy", Tr.C); Poser(Mot(Petit ? Jour.ToString(Tr.Francais ? "d MMM yyyy" : "MMM d, yyyy", Tr.C) : d, 11.5, FontWeights.Medium, .75), 18, 123); if (Petit) return;
            // Une pastille par jour des quatre semaines qui precedent la date.
            const int J = 28; for (int i = 0; i < J; i++) { bool passe = i < J - Math.Max(0, Math.Min(J, n)); Poser(new Ellipse { Width = 13, Height = 13, Fill = passe ? T.Accent : T.Trait }, 170 + i % 7 * 19.5, 48 + i / 7 * 21.5); }
        }
    }

    // ---------- Mon PC ----------
    class WSysteme : Module
    {
        [StructLayout(LayoutKind.Sequential)] class Memoire { public uint Taille = 64, Charge; public ulong Total, Libre, a, b, c, d, e; } [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In, Out] Memoire m);
        long repos, total; int cpu, mem, disque; double memGo, memTotal, libre; string vu; protected override string Accent { get { return "#0A84FF"; } } public override Action Clic { get { return delegate { Activite.Basculer(); }; } }
        public override void Battre(bool minute)
        {
            long r, n, u; if (W32.GetSystemTimes(out r, out n, out u)) { long t = n + u; if (total > 0 && t > total) cpu = (int)Math.Round(100.0 * (1 - (double)(r - repos) / (t - total))); repos = r; total = t; } var m = new Memoire(); if (GlobalMemoryStatusEx(m)) { mem = (int)m.Charge; memTotal = m.Total / 1073741824.0; memGo = memTotal - m.Libre / 1073741824.0; }
            if (minute || disque == 0) try { var d = new DriveInfo(System.IO.Path.GetPathRoot(Environment.SystemDirectory)); libre = d.AvailableFreeSpace / 1073741824.0; disque = (int)Math.Round(100 * (1 - (double)d.AvailableFreeSpace / d.TotalSize)); } catch (IOException e) { Journal.Noter("disque", e.Message); } if (Essai) cpu = 18; string s = cpu + "|" + mem + "|" + disque; if (s != vu) { vu = s; Repasser(); }
        }
        Brush Etat(string c, int v) { return v >= 90 ? Propre("#FF453A") : Propre(c); }
        protected override void Dessiner()
        {
            string[] nom = { Tr._("Processeur"), Tr._("Mémoire"), Tr._("Disque") }, c = { "#0A84FF", "#30D158", "#FF9F0A" }; int[] v = { cpu, mem, disque }; if (Petit) { for (int i = 0; i < 3; i++) { double y = 19 + i * 42; Poser(Mot(nom[i], 12, FontWeights.SemiBold, .9), 17, y); Poser(Mot(Tr.Pour(v[i]), 12, FontWeights.SemiBold, .6, 60, TextAlignment.Right), 78, y); Jauge(17, y + 20, 121, 7, v[i] / 100.0, Etat(c[i], v[i])); } return; }
            string[] detail = { Tr._("utilisé"), memGo.ToString("0.0", Tr.C) + Tr._(" sur ") + memTotal.ToString("0") + Tr._(" Go"), libre.ToString("0") + Tr._(" Go libres") }; for (int i = 0; i < 3; i++) { double x = 60 + i * 101; Anneau(x - 34, 16, 68, 8, v[i] / 100.0, Etat(c[i], v[i])); var p = Mot(Tr.Pour(v[i]), 15.5, FontWeights.SemiBold, 1, 68, TextAlignment.Center); p.FontFamily = Police.Titre; Poser(p, x - 34, 40); Poser(Mot(nom[i], 12, FontWeights.SemiBold, 1, 100, TextAlignment.Center), x - 50, 97); Poser(Mot(detail[i], 11, FontWeights.Medium, .6, 100, TextAlignment.Center), x - 50, 114); }
        }
    }

    // ---------- Raccourcis ----------
    class WRaccourcis : Module
    {
        static readonly Dictionary<string, string> Teinte = new Dictionary<string, string> { { "apparence", "#5E5CE6" }, { "calcul", "#FF9F0A" }, { "minuteur", "#FF453A" }, { "capture", "#30B0C7" }, { "nocturne", "#E0792B" }, { "verrou", "#64748B" }, { "launchpad", "#0A84FF" }, { "bureau", "#28B463" }, { "reglages", "#7D7D85" } }; int Places { get { return Petit ? 4 : 8; } }
        List<string> Cles { get { return (F.Option.Length > 0 ? F.Option : "launchpad,capture,apparence,verrou,calcul,minuteur,bureau,reglages").Split(',').Where(k => Centre.Toutes.Any(c => c.Cle == k)).ToList(); } }
        public override IEnumerable<Article> Options() { yield return Article.Sous(Tr._("Choisir les boutons"), delegate { return Centre.Toutes.Select(c => { var l = Cles; bool la = l.Take(Places).Contains(c.Cle); return Article.Choix(c.Nom, la, delegate { l = l.Take(Places).ToList(); if (la) { if (l.Count > 1) l.Remove(c.Cle); } else { if (l.Count == Places) l.RemoveAt(Places - 1); l.Add(c.Cle); } Changer(string.Join(",", l)); }); }); }); }
        protected override void Dessiner()
        {
            var l = Cles.Take(Places).Select(k => Centre.Toutes.First(c => c.Cle == k)).ToList(); int col = Petit ? 2 : 4; double w = Petit ? 60 : 68, h = 60, e = Petit ? 9 : 7, x0 = (L - col * w - (col - 1) * e) / 2, y0 = (H - 2 * h - 9) / 2;
            for (int i = 0; i < l.Count; i++)
            {
                var c = l[i]; string t; Teinte.TryGetValue(c.Cle, out t); bool peint = T.Genre == "couleur" || T.Genre == "sombre"; var encre = peint ? Brushes.White : T.Encre; var g = new Grid(); g.Children.Add(new Border { CornerRadius = new CornerRadius(15), Background = peint ? Dessin.B(t ?? "#0A84FF") : T.Trait }); var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; p.Children.Add(new Sym(c.Signe, Petit ? 27 : 23, encre)); if (!Petit) { var n = Mot(c.Cle == "capture" ? Tr._("Capture") : c.Nom, 9.5, FontWeights.SemiBold, .95, w - 6, TextAlignment.Center); n.Foreground = encre; n.Margin = new Thickness(0, 5, 0, 0); p.Children.Add(n); } g.Children.Add(p); Poser(Touche(g, w, h, 15, c.Agir), x0 + i % col * (w + e), y0 + i / col * (h + 9));
            }
        }
    }

    // Petite fiche en verre au centre de l'ecran, pour ecrire (les widgets eux-memes ne prennent pas le clavier).
    class Saisie : Vitre
    {
        public class Champ { public string Nom, Valeur; public bool Long, Secret; } bool ferme;
        public static void Demander(string titre, string valeur, Action<string> suite) { Ouvrir(titre, new[] { new Champ { Valeur = valeur } }, delegate(string[] v) { if (v[0].Length < 2) return Tr._("Deux lettres au moins."); suite(v[0]); return null; }); }
        // « suite » rend null si tout va bien, sinon la phrase a montrer.
        public static void Ouvrir(string titre, Champ[] champs, Func<string[], string> suite, string faux = null) { Ui.Devant(new Saisie(titre, champs, suite, faux)); }
        Saisie(string titre, Champ[] champs, Func<string[], string> suite, string faux)
        {
            const int M = Verre.Marge; bool grand = champs.Any(c => c.Long); double l = grand ? 400 : 340; Ui.Preparer(this, true); Title = "GlowUp - saisie"; FontFamily = Police.Texte; var p = new StackPanel { Margin = new Thickness(20, 16, 20, 16), Width = l - 40 }; p.Children.Add(new TextBlock { Text = titre, FontWeight = FontWeights.SemiBold, FontSize = 14 }); var boites = new List<TextBox>(); Control premier = null;
            foreach (var c in champs)
            {
                if (c.Nom != null) p.Children.Add(new TextBlock { Text = c.Nom, FontSize = 12, Opacity = .7, Margin = new Thickness(2, 11, 0, -4) }); var b = Ui.Champ(14); b.Text = c.Valeur ?? ""; if (c.Long) { b.AcceptsReturn = true; b.TextWrapping = TextWrapping.Wrap; b.VerticalContentAlignment = VerticalAlignment.Top; b.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden; b.FontSize = 13; } boites.Add(b);
                if (c.Secret)
                {
                    // Un mot de passe : des points, et un oeil pour le relire.
                    var mdp = new PasswordBox { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Brushes.White, CaretBrush = Brushes.White, FontSize = 14, VerticalContentAlignment = VerticalAlignment.Center, Password = b.Text }; b.Visibility = Visibility.Collapsed; mdp.PasswordChanged += delegate { if (mdp.Visibility == Visibility.Visible) b.Text = mdp.Password; };
                    var oeil = new Border { Width = 26, Height = 26, Background = Brushes.Transparent, Opacity = .6, Child = new Sym("oeil", 17, Brushes.White), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, -4, 0), ToolTip = Tr._("Voir le mot de passe") }; mdp.Margin = b.Margin = new Thickness(0, 0, 26, 0); oeil.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; bool voir = b.Visibility != Visibility.Visible; if (!voir) mdp.Password = b.Text; mdp.Visibility = voir ? Visibility.Collapsed : Visibility.Visible; b.Visibility = voir ? Visibility.Visible : Visibility.Collapsed; oeil.Opacity = voir ? 1 : .6; if (voir) { b.Focus(); b.CaretIndex = b.Text.Length; } else mdp.Focus(); };
                    var s = new Grid(); s.Children.Add(mdp); s.Children.Add(b); s.Children.Add(oeil); if (premier == null) premier = mdp; p.Children.Add(new Border { Child = s, Height = 32, Margin = new Thickness(0, 10, 0, 0), Padding = new Thickness(10, 0, 10, 0), CornerRadius = new CornerRadius(10), Background = Dessin.B("#26FFFFFF") }); continue;
                }
                p.Children.Add(new Border { Child = b, Height = c.Long ? 168 : 32, Margin = new Thickness(0, 10, 0, 0), Padding = c.Long ? new Thickness(10, 8, 10, 8) : new Thickness(10, 0, 10, 0), CornerRadius = new CornerRadius(10), Background = Dessin.B("#26FFFFFF") });
            }
            var bas = new DockPanel { Margin = new Thickness(0, 14, 0, 0), LastChildFill = true }; var alerte = new TextBlock { FontSize = 12, Foreground = Dessin.B("#FFB4AE"), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Text = faux ?? "" }; var ok = GalerieWidgets.Pilule(Tr._("OK"), true); var non = GalerieWidgets.Pilule(Tr._("Annuler"), false); ok.Margin = new Thickness(8, 0, 0, 0); DockPanel.SetDock(ok, Dock.Right); DockPanel.SetDock(non, Dock.Right); bas.Children.Add(ok); bas.Children.Add(non); bas.Children.Add(alerte); p.Children.Add(bas);
            p.Measure(new Size(l, 900)); double h = Math.Ceiling(p.DesiredSize.Height), x = Math.Round((SystemParameters.PrimaryScreenWidth - l) / 2), y = Math.Round((SystemParameters.PrimaryScreenHeight - h) * .36); Left = x - M; Top = y - M; Width = l + 2 * M; Height = h + 2 * M;
            var g = new Grid { Margin = new Thickness(M) }; g.Children.Add(Verre.Plaque(Verre.Cuire(Verre.Ecran((int)x, (int)y, (int)l, (int)h, 14), x, y, l, h, 22, .55, .42))); g.Children.Add(p); Content = g; g.BeginAnimation(OpacityProperty, Ui.Anim(0, 1, 120));
            Action fin = delegate { if (!ferme) { ferme = true; Close(); } }; Action<bool> valider = delegate(bool force) { if (ferme) return; string r = suite(boites.Select(b => b.Text.Trim()).ToArray()); if (r == null || force) fin(); else alerte.Text = r; };
            // Cliquer ailleurs ne perd rien : ce qui est ecrit dans une note ou une liste est garde.
            Closing += delegate { ferme = true; }; Deactivated += delegate { if (grand) valider(true); else fin(); }; Loaded += delegate { if (premier != null) { premier.Focus(); return; } boites[0].Focus(); if (champs[0].Long) boites[0].CaretIndex = boites[0].Text.Length; else boites[0].SelectAll(); }; ok.MouseLeftButtonUp += delegate { valider(false); }; non.MouseLeftButtonUp += delegate { fin(); };
            PreviewKeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Escape) { e.Handled = true; fin(); } else if (e.Key == Key.Enter && ((Keyboard.Modifiers & ModifierKeys.Control) != 0 || !boites.Any(b => b.AcceptsReturn && b.IsKeyboardFocusWithin))) { e.Handled = true; valider(false); } };
        }
    }
}
