// GlowUp, l'ouverture de session comme sur un Mac : ecran noir, « bonjour » s'ecrit avec un accord, une fine barre si Windows n'a pas fini, puis le Dock monte.
// L'accueil vit sur son propre fil : le reste de GlowUp se prepare dessous sans le faire saccader. C# 5 / WPF.
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

namespace GlowUp
{
    static partial class W32
    {
        [DllImport("user32.dll")] static extern IntPtr OpenInputDesktop(uint f, bool herite, uint acces);
        [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr h);
        // Pendant « Bienvenue », l'ecran appartient a Windows et cette demande est refusee.
        public static bool BureauAffiche() { var d = OpenInputDesktop(0, false, 1); if (d == IntPtr.Zero) return false; CloseDesktop(d); return true; }
    }

    class Accueil : Vitre
    {
        // « bonjour » en francais, « hello » ailleurs.
        static readonly string Mot = !Tr.Francais ? "M 14,196 C 46,176 82,112 86,66 C 88,38 70,34 63,62 C 56,98 54,150 50,200 C 56,164 74,134 93,134 C 112,135 103,166 102,182 C 101,204 120,203 138,186 "
            + "C 160,172 188,160 186,145 C 184,130 162,130 153,152 C 144,180 158,202 180,200 C 198,198 212,188 224,172 "
            + "C 252,140 272,98 272,66 C 272,38 254,36 248,66 C 241,102 234,150 240,180 C 244,206 266,204 284,180 "
            + "C 308,146 330,98 330,66 C 330,38 312,36 306,66 C 299,102 292,150 298,180 C 302,206 324,204 340,186 "
            + "C 350,158 366,134 384,134 C 364,132 348,152 349,174 C 351,204 386,206 398,180 C 407,156 400,136 384,134 C 392,152 414,150 434,136" : "M 14,196 C 46,176 82,112 86,66 C 88,38 70,34 63,62 C 55,98 52,146 54,176 C 56,206 90,208 101,180 C 110,154 100,132 82,138 "
            + "C 92,154 116,152 136,142 C 146,136 156,133 164,134 C 142,130 124,150 125,173 C 127,204 162,206 174,180 C 183,156 176,136 162,134 C 170,152 192,150 212,136 "
            + "C 210,156 206,178 203,199 C 208,166 226,134 243,134 C 260,135 250,168 250,183 C 250,204 268,202 284,182 C 292,170 298,152 303,136 "
            + "C 300,168 297,200 292,228 C 286,266 256,276 252,254 C 249,234 290,214 322,186 C 328,158 342,136 360,134 C 340,132 324,152 325,174 C 327,204 362,206 374,180 C 383,156 376,136 360,134 "
            + "C 368,152 392,150 412,136 C 406,158 396,197 414,200 C 432,202 450,168 456,136 C 451,160 444,198 460,200 C 476,201 490,170 499,134 "
            + "C 500,148 516,150 530,142 C 523,162 515,198 533,200 C 548,201 564,186 576,168";

        // De 18 heures a 5 heures, en francais : « bonsoir », de la meme main (le b, l'o, l'n et l'r sont ceux de « bonjour »).
        static readonly string Bonsoir = "M 14,196 C 46,176 82,112 86,66 C 88,38 70,34 63,62 C 55,98 52,146 54,176 C 56,206 90,208 101,180 C 110,154 100,132 82,138 "
            + "C 92,154 116,152 136,142 C 146,136 156,133 164,134 C 142,130 124,150 125,173 C 127,204 162,206 174,180 C 183,156 176,136 162,134 C 170,152 192,150 212,136 "
            + "C 210,156 206,178 203,199 C 208,166 226,134 243,134 C 260,135 250,168 250,183 C 250,204 268,202 284,182 C 299,167 314,148 321,128 "
            + "C 322,150 348,160 346,180 C 344,200 318,203 299,195 C 322,205 358,204 376,186 C 382,158 396,136 414,134 C 394,132 378,152 379,174 C 381,204 416,206 428,180 C 437,156 430,136 414,134 "
            + "C 422,152 446,150 466,136 C 461,160 454,198 470,200 C 486,201 500,170 509,134 "
            + "C 510,148 526,150 540,142 C 533,162 525,198 543,200 C 558,201 574,186 586,168";
        static bool EstSoir { get { int n = DateTime.Now.Hour; return Tr.Francais && (n >= 18 || n < 5); } }

        const int Ecriture = 2100, Debut = 420, Limite = 30000;
        readonly Grid racine = new Grid(); readonly System.Windows.Shapes.Path trait; readonly Ellipse point; readonly TextBlock prenom; readonly double tirets; readonly Border jauge, plein; readonly Image fond = new Image { Stretch = Stretch.UniformToFill, Opacity = 0 }; readonly ScaleTransform recul = new ScaleTransform(1.045, 1.045);
        static volatile bool enCours, pret; bool ferme, ecrit; readonly bool session; IntPtr h; DispatcherTimer garde; DateTime ne;
        public static bool EnCours { get { return enCours; } } // le Dock attend la fin du mot pour monter

        // session : GlowUp vient d'etre lance par Windows et se prepare encore ; sinon, on revoit seulement l'animation.
        public static void Lancer(bool session)
        {
            if (enCours) return; enCours = true; pret = !session; var f = new Thread(delegate()
            {
                try { new Accueil(session, EstSoir).Show(); Dispatcher.Run(); } catch (Exception e) { Journal.Noter("accueil", e); } finally { enCours = false; }
            }) { IsBackground = true, Name = "accueil" }; f.SetApartmentState(ApartmentState.STA); f.Start();
        }
        public static void Pret() { pret = true; }
        // Une fenetre de GlowUp vient de naitre : elle passe derriere le mot dans la meme foulee.
        static IntPtr devant; public static void Dessus() { if (enCours && devant != IntPtr.Zero) W32.SetWindowPos(devant, new IntPtr(-1), 0, 0, 0, 0, 0x4013); }

        Accueil(bool s, bool soir)
        {
            session = s; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true; ShowActivated = !s; Left = 0; Top = 0; Width = SystemParameters.PrimaryScreenWidth; Height = SystemParameters.PrimaryScreenHeight; Background = Brushes.Black; AllowsTransparency = true; Cursor = Cursors.None; Title = "GlowUp - accueil";
            string vague = Fonds.Vague; fond.Source = File.Exists(vague) ? Dessin.Decoder(vague, (int)Width) : null; fond.RenderTransformOrigin = new Point(.5, .5); fond.RenderTransform = recul; RenderOptions.SetBitmapScalingMode(fond, BitmapScalingMode.LowQuality); racine.Children.Add(fond); racine.Children.Add(new Rectangle { Fill = Dessin.B("#59070A20") });
            var g = PathGeometry.CreateFromGeometry(Geometry.Parse(soir ? Bonsoir : Mot)); const double ep = 11; tirets = Longueur(g) / ep + 1; trait = new System.Windows.Shapes.Path { Data = g, Stroke = Brushes.White, StrokeThickness = ep, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeDashCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, StrokeDashArray = new DoubleCollection(new[] { tirets, tirets + 4 }), StrokeDashOffset = tirets, Opacity = 0 };
            point = new Ellipse { Width = 14, Height = 14, Fill = Brushes.White, Opacity = 0, Visibility = Tr.Francais ? Visibility.Visible : Visibility.Collapsed }; var mot = new Canvas { Width = soir ? 600 : Tr.Francais ? 590 : 448, Height = 290 }; mot.Children.Add(trait); mot.Children.Add(point); Canvas.SetLeft(point, soir ? 462 : 303); Canvas.SetTop(point, 92);
            prenom = new TextBlock { Text = Profil.Nom, Visibility = Profil.Nom == "" ? Visibility.Collapsed : Visibility.Visible, Foreground = Brushes.White, FontSize = 25, FontWeight = FontWeights.Light, FontFamily = Police.Titre, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 14, 0, 0), Opacity = 0 };
            plein = new Border { Height = 5, Width = 0, CornerRadius = new CornerRadius(2.5), Background = Brushes.White, HorizontalAlignment = HorizontalAlignment.Left }; jauge = new Border { Width = 190, Height = 5, CornerRadius = new CornerRadius(2.5), Background = Dessin.B("#40FFFFFF"), Child = plein, Margin = new Thickness(0, 34, 0, 0), Opacity = 0 };
            var pile = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center }; pile.Children.Add(mot); pile.Children.Add(prenom); pile.Children.Add(jauge); racine.Children.Add(pile); Content = racine;
            MouseDown += delegate { if (pret) Sortir(); }; KeyDown += delegate { if (pret) Sortir(); }; SourceInitialized += delegate { devant = h = new WindowInteropHelper(this).Handle; W32.SetWindowLong(h, -20, W32.GetWindowLong(h, -20) | 0x80); }; Closed += delegate { enCours = false; devant = IntPtr.Zero; if (garde != null) garde.Stop(); Dispatcher.BeginInvokeShutdown(DispatcherPriority.Background); }; Loaded += delegate { Veiller(); };
        }

        // Rien ne joue sous l'ecran « Bienvenue ». Ensuite on reste devant, meme quand la barre des taches de Windows arrive ; et jamais plus de trente secondes.
        void Veiller()
        {
            ne = DateTime.Now; bool joue = false; var secours = new Timer(delegate { if (enCours) W32.ShowWindow(h, 0); }, null, Limite + 8000, Timeout.Infinite); Closed += delegate { secours.Dispose(); };
            garde = new DispatcherTimer(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(60) }; garde.Tick += delegate
            {
                double ms = (DateTime.Now - ne).TotalMilliseconds; if (!joue) { if (!W32.BureauAffiche() && ms < Limite) return; joue = true; ne = DateTime.Now; garde.Interval = TimeSpan.FromMilliseconds(session ? 60 : 180); Jouer(); return; }
                if (session && !ferme) W32.SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x13); if (ms > Limite) { Sortir(); return; } if (!ecrit || ferme) return; if (!pret) { if (jauge.Opacity == 0) Patienter(); return; }
                if (jauge.Opacity > 0) { double l = plein.ActualWidth; plein.BeginAnimation(WidthProperty, Anim(l, 190, 0, 260, null)); garde.Stop(); var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(380) }; t.Tick += delegate { t.Stop(); Sortir(); }; t.Start(); return; } Sortir();
            }; garde.Start();
        }
        void Patienter() { jauge.BeginAnimation(OpacityProperty, Anim(0, 1, 0, 300, null)); plein.BeginAnimation(WidthProperty, Anim(0, 168, 100, 12000, new PowerEase { Power = 3, EasingMode = EasingMode.EaseOut })); }

        static double Longueur(PathGeometry g)
        {
            double t = 0;
            foreach (var f in g.GetFlattenedPathGeometry(.2, ToleranceType.Absolute).Figures)
            {
                var p = f.StartPoint;
                foreach (var s in f.Segments)
                {
                    var pl = s as PolyLineSegment; var l = s as LineSegment;
                    if (pl != null) foreach (var q in pl.Points) { t += (q - p).Length; p = q; }
                    if (l != null) { t += (l.Point - p).Length; p = l.Point; }
                }
            }
            return t;
        }

        static DoubleAnimation Anim(double a, double b, int debut, int duree, IEasingFunction e) { return new DoubleAnimation(a, b, TimeSpan.FromMilliseconds(duree)) { BeginTime = TimeSpan.FromMilliseconds(debut), EasingFunction = e }; }

        void Jouer()
        {
            if (Reglages.Lire("accueilson")) Carillon.Jouer("bonjour"); fond.BeginAnimation(OpacityProperty, Anim(0, 1, 0, 900, new SineEase { EasingMode = EasingMode.EaseInOut })); var z = Anim(1.045, 1, 0, 4200, new CubicEase { EasingMode = EasingMode.EaseOut }); recul.BeginAnimation(ScaleTransform.ScaleXProperty, z); recul.BeginAnimation(ScaleTransform.ScaleYProperty, z);
            trait.BeginAnimation(OpacityProperty, Anim(0, 1, Debut, 60, null)); trait.BeginAnimation(Shape.StrokeDashOffsetProperty, Anim(tirets, 0, Debut, Ecriture, new SineEase { EasingMode = EasingMode.EaseInOut })); point.BeginAnimation(OpacityProperty, Anim(0, 1, Debut + Ecriture, 180, null)); prenom.BeginAnimation(OpacityProperty, Anim(0, .92, Debut + Ecriture, 500, null));
            var t = new DispatcherTimer(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(Debut + Ecriture + 1050) }; t.Tick += delegate { t.Stop(); ecrit = true; }; t.Start();
        }
        void Sortir()
        {
            if (ferme) return; ferme = true; enCours = false; if (garde != null) garde.Stop(); var a = Anim(1, 0, 0, 600, new CubicEase { EasingMode = EasingMode.EaseInOut }); a.Completed += delegate { Close(); }; BeginAnimation(OpacityProperty, a);
        }

        public static BitmapSource Apercu(int w, int h, bool attente, bool soir) { var a = new Accueil(false, soir); a.trait.StrokeDashOffset = 0; a.trait.Opacity = a.point.Opacity = a.fond.Opacity = 1; a.prenom.Opacity = .92; if (attente) { a.jauge.Opacity = 1; a.plein.Width = 110; } a.Content = null; return Dessin.Rendu(a.racine, w, h); }
    }

    // GlowUp part avec la session, avant les autres : une tache planifiee de l'utilisateur (sans droits d'administrateur). L'entree « Run » reste en secours et commande : la couper dans les Reglages de Windows coupe aussi la tache.
    static class Demarrage
    {
        const string Tache = "GlowUp", Run = @"Software\Microsoft\Windows\CurrentVersion\Run", Permis = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        static bool Inscrit { get { using (var k = Registry.CurrentUser.OpenSubKey(Run)) return k != null && k.GetValue("GlowUp") != null; } }
        static bool Coupe { get { using (var k = Registry.CurrentUser.OpenSubKey(Permis)) { var b = k == null ? null : k.GetValue("GlowUp") as byte[]; return b != null && b.Length > 0 && (b[0] & 1) != 0; } } }
        public static bool Voulu { get { return Inscrit && !Coupe && Reglages.Lire("premier"); } }
        static dynamic Dossier() { dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service")); s.Connect(); return s.GetFolder("\\"); }
        static string Exe { get { return System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "GlowUp.exe"); } }
        public static void Regler()
        {
            ThreadPool.QueueUserWorkItem(delegate { try { if (Voulu) Poser(); else if (Reglages.Texte("tache", "") != "") Retirer(); } catch (Exception e) { Journal.Noter("demarrage", e); } });
        }
        static void Poser()
        {
            if (Reglages.Texte("tache", "") == "2|" + Exe) try { var deja = Dossier().GetTask(Tache); return; } catch (FileNotFoundException) { } string sid = WindowsIdentity.GetCurrent().User.Value; Func<string, string> x = System.Security.SecurityElement.Escape;
            string t = "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\"><RegistrationInfo><Description>" + x(Tr._("Ouvre GlowUp dès l’ouverture de session.")) + "</Description></RegistrationInfo><Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + sid + "</UserId></LogonTrigger></Triggers><Principals><Principal id=\"Author\"><UserId>" + sid + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>LeastPrivilege</RunLevel></Principal></Principals>"
                + "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><AllowHardTerminate>false</AllowHardTerminate><ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>4</Priority></Settings><Actions Context=\"Author\"><Exec><Command>" + x(Exe) + "</Command><Arguments>--session</Arguments><WorkingDirectory>" + x(System.IO.Path.GetDirectoryName(Exe)) + "</WorkingDirectory></Exec></Actions></Task>";
            Dossier().RegisterTask(Tache, t, 6, null, null, 3, null); Reglages.Ecrire("tache", "2|" + Exe);
        }
        public static void Retirer() { if (Reglages.Texte("tache", "") == "") return; try { Dossier().DeleteTask(Tache, 0); } catch (FileNotFoundException) { } Reglages.Ecrire("tache", ""); }

        // Lance avec la session, GlowUp peut arriver avant l'Explorateur : on attend la barre des taches et le bureau, une minute au plus.
        public static void AttendreBureau()
        {
            var t = System.Diagnostics.Stopwatch.StartNew(); int lent; int.TryParse(Environment.GetEnvironmentVariable("GLOWUP_ATTENTE"), out lent); while (t.ElapsedMilliseconds < 60000) { if (t.ElapsedMilliseconds >= lent && W32.FindWindow("Shell_TrayWnd", null) != IntPtr.Zero && Icones()) { Thread.Sleep(250); return; } Thread.Sleep(60); }
        }
        static bool Icones() { var p = W32.FindWindow("Progman", null); if (p == IntPtr.Zero) return false; if (W32.FindWindowEx(p, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) return true; bool vu = false; W32.EnumWindows(delegate(IntPtr h, IntPtr l) { if (W32.Classe(h) == "WorkerW" && W32.FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) { vu = true; return false; } return true; }, IntPtr.Zero); return vu; }

        public static System.Collections.Generic.IEnumerable<Article> Menu()
        {
            foreach (var x in Profil.Menu()) yield return x; yield return Article.Sep; yield return Article.Bascule(Tr._("Démarrer avant les autres apps"), "premier", Regler); yield return Article.Bascule(Tr._("Son de bienvenue"), "accueilson", null); yield return Article.Bascule(Tr._("GlowUp dans le menu Démarrer") + "\tCtrl Alt G", "menudemarrer", Lien.Regler); yield return Article.Sep; yield return Article.De(Tr._("Revoir l’accueil"), delegate { Accueil.Lancer(false); });
        }
    }
}
