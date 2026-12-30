// GlowUp, la page Batterie de Reglages : le niveau heure par heure, le temps d'activite et l'etat de sante, lus dans le rapport que Windows tient deja. C# 5 / WPF.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Xml;
using System.Xml.Linq;
using WF = System.Windows.Forms;

namespace GlowUp
{
    // Le rapport de batterie de Windows, resume : 96 quarts d'heure, 24 heures, 10 jours.
    class Releve
    {
        public double[] Niveau = Enumerable.Repeat(-1.0, 96).ToArray(), Heures = new double[24], Usee = new double[10], Actif = new double[10]; public bool[] Branchee = new bool[96]; public DateTime Debut, Jour, Charge, Lu; public double Sante = -1, Plein = -1; // Debut : la premiere heure ; Charge : la derniere fois au secteur, et son niveau
        public static volatile Releve Dernier;
        static string A(XElement e, string n) { var a = e.Attribute(n); if (a != null) return a.Value; var f = e.Elements().FirstOrDefault(x => x.Name.LocalName == n); return f == null ? "" : f.Value; }
        static double D(XElement e, string n) { double v; return double.TryParse(A(e, n), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : 0; }
        static DateTime T(XElement e, string n) { DateTime v; return DateTime.TryParse(A(e, n), CultureInfo.InvariantCulture, DateTimeStyles.None, out v) ? v : DateTime.MinValue; }
        static double H(XElement e, string n) { try { return XmlConvert.ToTimeSpan(A(e, n)).TotalHours; } catch (FormatException) { return 0; } }
        // Windows ecrit son rapport dans un fichier : il est lu puis efface aussitot.
        public static void Lire()
        {
            string f = Path.Combine(Path.GetTempPath(), "glowup-pile-" + Process.GetCurrentProcess().Id + ".xml"); try
            {
                var i = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "powercfg.exe"), "/batteryreport /xml /duration 10 /output \"" + f + "\"") { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden }; using (var p = Process.Start(i)) if (!p.WaitForExit(20000)) { p.Kill(); return; } if (File.Exists(f)) Dernier = Resumer(XDocument.Load(f), DateTime.Now);
            }
            catch (Exception e) { Journal.Noter("releve", e.Message); } finally { try { if (File.Exists(f)) File.Delete(f); } catch (IOException) { } }
        }
        public static Releve Resumer(XDocument x, DateTime fin)
        {
            var r = new Releve { Lu = fin, Debut = fin.Date.AddHours(fin.Hour - 23), Jour = fin.Date.AddDays(-9) }; var pile = x.Descendants().Where(e => e.Name.LocalName == "Battery").FirstOrDefault(e => D(e, "DesignCapacity") > 0); double plein = pile == null ? 0 : D(pile, "FullChargeCapacity"); if (plein > 0) r.Sante = Math.Min(1, plein / D(pile, "DesignCapacity"));
            var l = x.Descendants().Where(e => e.Name.LocalName == "UsageEntry").Select(e => new { Quand = T(e, "LocalTimestamp"), Prise = A(e, "Ac") == "1", Genre = A(e, "EntryType"), Niveau = D(e, "FullChargeCapacity") > 0 ? Math.Min(1, D(e, "ChargeCapacity") / D(e, "FullChargeCapacity")) : -1 }).Where(e => e.Quand > DateTime.MinValue && e.Quand <= fin.AddMinutes(1)).OrderBy(e => e.Quand).ToList();
            for (int i = 0; i < l.Count; i++)
            {
                var a = l[i]; bool dernier = i == l.Count - 1; var b = dernier ? fin : l[i + 1].Quand; double n1 = a.Niveau, n2 = dernier ? a.Niveau : l[i + 1].Niveau; if (a.Prise && a.Genre != "ReportGenerated") { r.Charge = b; r.Plein = n2; } if (b <= r.Debut || a.Genre == "ReportGenerated") continue;
                for (int k = 0; k < 96; k++) { var q = r.Debut.AddMinutes(15 * k + 7.5); if (q < a.Quand || q >= b || q > fin) continue; r.Niveau[k] = n1 + (n2 - n1) * (q - a.Quand).TotalSeconds / Math.Max(1, (b - a.Quand).TotalSeconds); r.Branchee[k] = a.Prise; }
                if (a.Genre == "Active") for (int k = 0; k < 24; k++) { var d = r.Debut.AddHours(k); double m = (Math.Min(b.Ticks, d.AddHours(1).Ticks) - Math.Max(a.Quand.Ticks, d.Ticks)) / (double)TimeSpan.TicksPerMinute; if (m > 0) r.Heures[k] = Math.Min(60, r.Heures[k] + m); }
            }
            foreach (var e in x.Descendants().Where(e => e.Name.LocalName == "HistoryEntry")) { var d = T(e, "LocalStartDate"); var g = T(e, "LocalEndDate"); int k = (int)Math.Round((d.Date - r.Jour).TotalDays); if (k < 0 || k > 9 || (g - d).TotalDays > 1.6) continue; r.Actif[k] += H(e, "ActiveAcTime") + H(e, "ActiveDcTime"); double c = D(e, "FullChargeCapacity"); if (c > 0) r.Usee[k] += D(e, "ActiveDcEnergy") / c; } return r;
        }
    }

    // Des barres fines sur une grille, l'echelle a droite et les heures (ou les jours) dessous.
    class Histogramme : FrameworkElement
    {
        public double[] Valeurs; public double Haut = 1, Plein = .7; public string[] Echelle; public Func<int, Brush> Teinte; public Func<int, bool> Ombre; public List<Tuple<double, string, string>> Reperes = new List<Tuple<double, string, string>>(); // un repere : ou (de 0 a 1), le mot, et la date dessous
        const double H = 92, Marge = 40; public Histogramme() { Width = 460; Height = H + 36; IsHitTestVisible = false; }
        static FormattedText Ecrit(string t) { return new FormattedText(t, Tr.C, FlowDirection.LeftToRight, new Typeface(Police.Texte, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), 10.5, Ton.Gris, null, TextFormattingMode.Display); }
        protected override void OnRender(DrawingContext d)
        {
            double l = Width - Marge, pas = l / Valeurs.Length; if (Ombre != null) for (int i = 0; i < Valeurs.Length; i++) if (Ombre(i)) d.DrawRectangle(Dessin.B("#2634C759"), null, new Rect(i * pas, 0, pas + .3, H)); for (int i = 0; i <= 4; i++) d.DrawRectangle(Ton.Filet, null, new Rect(0, Math.Round(H * i / 4) - (i == 4 ? 1 : 0), l + 6, 1));
            for (int i = 0; i < Echelle.Length; i++) { var t = Ecrit(Echelle[i]); d.DrawText(t, new Point(l + 10, Math.Round((H - 12) * i / (Echelle.Length - 1)) - 1)); } foreach (var r in Reperes) { double x = Math.Round(r.Item1 * l); d.DrawRectangle(Ton.Filet, null, new Rect(x, 0, 1, H + (r.Item3 == null ? 18 : 33))); d.DrawText(Ecrit(r.Item2), new Point(x + 4, H + 4)); if (r.Item3 != null) d.DrawText(Ecrit(r.Item3), new Point(x + 4, H + 19)); }
            for (int i = 0; i < Valeurs.Length; i++) { if (Valeurs[i] <= 0) continue; double h = Math.Max(2, H * Math.Min(1, Valeurs[i] / Haut)), b = pas * Plein; d.DrawRoundedRectangle(Teinte(i), null, new Rect(i * pas + (pas - b) / 2, H - h, b, h), Math.Min(2.5, b / 4), Math.Min(2.5, b / 4)); }
        }
    }

    static partial class Pages
    {
        static bool suitPile, dixJours; static string pileVue;
        static WF.PowerStatus Courant { get { return WF.SystemInformation.PowerStatus; } }
        static bool SansPile { get { return (Courant.BatteryChargeStatus & WF.BatteryChargeStatus.NoSystemBattery) != 0; } }
        static string EtatPile()
        {
            if (SansPile) return Tr._("Aucune batterie"); var p = Courant; int n = Math.Max(0, Math.Min(100, (int)Math.Round(p.BatteryLifePercent * 100))); bool s = p.PowerLineStatus == WF.PowerLineStatus.Online; return s && n >= 100 ? Tr._("Chargée") : Tr.Pour(n) + (!s ? "" : (p.BatteryChargeStatus & WF.BatteryChargeStatus.Charging) != 0 ? " – " + Tr._("En charge") : " – " + Tr._("Sur secteur"));
        }
        static async void VivrePile()
        {
            string e = EtatPile(); if (e != pileVue) { pileVue = e; Preferences.Revoir(); } if (suitPile || SansPile || Releve.Dernier != null && (DateTime.Now - Releve.Dernier.Lu).TotalMinutes < 10) return; suitPile = true; try { await Task.Run((Action)Releve.Lire); if (Preferences.Est("batterie")) Preferences.Revoir(); } finally { Preferences.Apres(60000, delegate { suitPile = false; }); }
        }
        static IEnumerable<Bloc> Batterie()
        {
            if (SansPile) { yield return Pied(B(null, Texte(Tr._("Ce PC n’a pas de batterie."))), Tr._("Options…"), Feuille("energie")); yield break; } int[] v = { 0, 10, 20, 30, 40, 50, 100 }; int eco = Energie.Lire("eco", false); if (eco >= 0 && !v.Contains(eco)) v = v.Concat(new[] { eco }).OrderBy(x => x).ToArray();
            yield return Cites(B(null, eco < 0 ? null : Menu(Tr._("Mode économie d’énergie"), Tr._("Baisse la lumière et ralentit ce qui tourne en arrière-plan."), v.Select(x => x == 0 ? Tr._("Jamais") : x == 100 ? Tr._("Toujours sur batterie") : Tr._("Sous ") + Tr.Pour(x)).ToArray(), Array.IndexOf(v, eco), delegate(int i) { Energie.Regler("eco", false, v[i]); }).Avec("autonomie")), Feuille("energie"), Tr._("Suspendre l’activité") + "|veille capot dormir", Tr._("Quand on ferme le capot") + "|veille");
            var r = Releve.Dernier; yield return B(null, R(Tr._("État de santé de la batterie"), null, delegate { var i = new Border { Background = Brushes.Transparent, Child = new Sym("info", 17, Ton.Gris) }; i.MouseLeftButtonUp += delegate { Feuille("sante")(); }; return Cote_(Mot(r == null ? "…" : EtatDeSante(r), true), i); }).Avec("usure capacite maximale"));
            yield return B(null, new Rang { Nom = Tr._("Niveau de la batterie"), Mots = "graphique autonomie temps activite 24 heures 10 jours", Muet = true, Dessous = delegate { return Courbes(r); } }); yield return Pied(B(null, new Rang { Nom = Tr._("Ce qui consomme le plus"), Aide = Tr._("Les apps ouvertes, et de quoi les quitter."), Signe = "pile", Couleur = "#34C759", Clic = Activite.Basculer }.Avec("moniteur d activite processeur memoire")), Tr._("Options…"), Feuille("energie"));
        }
        static string EtatDeSante(Releve r) { return r.Sante < 0 ? "–" : r.Sante >= .7 ? Tr._("Normal") : Tr._("Capacité réduite"); }
        static IEnumerable<Bloc> Sante()
        {
            var r = Releve.Dernier; yield return B(null, new Rang { Nom = Tr._("État de la batterie"), Aide = Tr._("Une batterie s’use avec les années, c’est normal : elle tient un peu moins longtemps."), Droite = delegate { return Mot(r == null ? "…" : EtatDeSante(r), true); }, Haut = true }, new Rang { Nom = Tr._("Capacité maximale"), Aide = Tr._("Ce que la batterie peut garder aujourd’hui, comparé à quand elle était neuve."), Droite = delegate { return Mot(r == null || r.Sante < 0 ? "–" : Tr.Pour((int)Math.Round(r.Sante * 100)), true); }, Haut = true });
        }
        static TextBlock Legende(string t, double haut) { var m = Mot(t, false); m.HorizontalAlignment = HorizontalAlignment.Left; m.FontWeight = FontWeights.SemiBold; m.Margin = new Thickness(0, haut, 0, 5); return m; }
        static FrameworkElement Courbes(Releve r)
        {
            var s = new StackPanel { Margin = new Thickness(10, 10, 10, 6) }; s.Children.Add(new Onglets(new[] { Tr._("Dernières 24 heures"), Tr._("10 derniers jours") }, dixJours ? 1 : 0, 460, delegate(int n) { dixJours = n == 1; Preferences.Revoir(); })); if (r == null) { var a = Mot(Tr._("Un instant…"), true); a.HorizontalAlignment = HorizontalAlignment.Center; a.Margin = new Thickness(0, 60, 0, 66); s.Children.Add(a); return s; }
            Brush vert = Dessin.B("#34C759"), rouge = Dessin.B("#FF3B30"), bleu = Dessin.B("#0A7AFF"); if (!dixJours)
            {
                bool plein = r.Plein >= .995; if (r.Charge > DateTime.MinValue) { var c = Mot(plein ? Tr._("Dernière charge complète") : Tr._("Dernière charge à ") + Tr.Pour((int)Math.Round(r.Plein * 100)), false); c.HorizontalAlignment = HorizontalAlignment.Left; c.Margin = new Thickness(0, 10, 0, 0); s.Children.Add(c); s.Children.Add(new TextBlock { Text = (DateTime.Now - r.Charge).TotalMinutes < 12 && Courant.PowerLineStatus == WF.PowerLineStatus.Online ? Tr._("En ce moment, sur secteur") : Jour(r.Charge), FontSize = 11, Foreground = Ton.Gris }); }
                Action<Histogramme> heures = h => { for (int i = 0; i < 24; i++) { var q = r.Debut.AddHours(i); if (q.Hour % 3 == 0) h.Reperes.Add(Tuple.Create(i / 24.0, q.ToString(Tr.Francais ? "HH" : "h tt", Tr.C).Replace(" AM", " A").Replace(" PM", " P"), q.Hour == 0 ? q.ToString("d MMM", Tr.C) : null)); } };
                s.Children.Add(Legende(Tr._("Niveau de la batterie"), 12)); var n = new Histogramme { Valeurs = r.Niveau, Echelle = new[] { Tr.Pour(100), Tr.Pour(50), Tr.Pour(0) }, Plein = .72, Teinte = i => r.Niveau[i] <= .2 && !r.Branchee[i] ? rouge : vert, Ombre = i => r.Branchee[i] && r.Niveau[i] >= 0 }; heures(n); s.Children.Add(n);
                s.Children.Add(Legende(Tr._("Temps d’activité"), 8)); var t = new Histogramme { Valeurs = r.Heures, Haut = 60, Echelle = new[] { "60 min", "30 min", "0 min" }, Plein = .72, Teinte = i => bleu }; heures(t); s.Children.Add(t); return s;
            }
            Action<Histogramme> jours = h => { for (int i = 0; i < 10; i++) { var q = r.Jour.AddDays(i); h.Reperes.Add(Tuple.Create(i / 10.0, q.ToString("ddd", Tr.C).TrimEnd('.').Substring(0, 1).ToUpper(Tr.C) + " " + q.Day, i == 0 || q.Day == 1 ? q.ToString("MMMM", Tr.C) : null)); } };
            s.Children.Add(Legende(Tr._("Utilisation de la batterie"), 12)); double u = Math.Max(1, Math.Ceiling(r.Usee.Max() * 2) / 2); var b = new Histogramme { Valeurs = r.Usee, Haut = u, Echelle = new[] { Tr.Pour((int)(u * 100)), Tr.Pour((int)(u * 50)), Tr.Pour(0) }, Plein = .62, Teinte = i => vert }; jours(b); s.Children.Add(b);
            s.Children.Add(Legende(Tr._("Temps d’activité"), 8)); double m = Math.Max(4, Math.Ceiling(r.Actif.Max() / 4) * 4); var k = new Histogramme { Valeurs = r.Actif, Haut = m, Echelle = new[] { m + " h", m / 2 + " h", "0 h" }, Plein = .62, Teinte = i => bleu }; jours(k); s.Children.Add(k); return s;
        }
    }
}
