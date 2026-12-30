// GlowUp, l'elan : Windows retient les fonctions utiles du dernier lancement et les prepare d'avance sur un autre fil. Le premier clic sur un panneau ne les attend plus. C# 5.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace GlowUp
{
    // Une fois GlowUp en place et les mains au repos, chaque grand panneau est monte une fois hors de l'ecran, puis jete : ses lettres, ses icones et ses dessins sont alors prets, le premier clic s'ouvre comme les suivants.
    static class Chauffe
    {
        [StructLayout(LayoutKind.Sequential)] struct LASTINPUTINFO { public uint cbSize, dwTime; } [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUTINFO i);
        public static int Repos { get { var i = new LASTINPUTINFO { cbSize = 8 }; return GetLastInputInfo(ref i) ? unchecked(Environment.TickCount - (int)i.dwTime) : 0; } }
        public static void Lancer()
        {
            ThreadPool.QueueUserWorkItem(delegate { try { var v = Materiel.Volume; } catch (Exception e) { Journal.Noter("elan", e.Message); } }); // le son de Windows met un moment a repondre la premiere fois
            var reste = new Queue<Action>(new Action[] { delegate { Centre.Chauffer(); }, Spotlight.Chauffer, Launchpad.Chauffer, Preferences.Chauffer }); int calme = 2200; var t = new DispatcherTimer(DispatcherPriority.ApplicationIdle) { Interval = TimeSpan.FromSeconds(6) };
            t.Tick += delegate
            {
                t.Interval = TimeSpan.FromMilliseconds(900); if (Accueil.EnCours || Repos < calme || Launchpad.Ouvert || Preferences.Ouverte) return; if (reste.Count == 0) { t.Stop(); Avance.Garder(MenuVerre.Vide); Avance.Garder(Centre.Vide); Avance.Garder(Spotlight.Vide); Avance.Garder(Pile.Vide); Avance.Garder(Galerie.Vide); ThreadPool.QueueUserWorkItem(delegate { GC.Collect(); }); return; }
                try { reste.Dequeue()(); } catch (Exception e) { Journal.Noter("elan", e); }
            }; t.Start();
        }
        public static void Monter(Window w, FrameworkElement e, double l, double h) { w.Content = null; System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(w); try { Dessin.Rendu(e, (int)Math.Max(1, l), (int)Math.Max(1, h)); } finally { w.Close(); } }
    }

    // Une fenetre transparente demande 80 ms a Windows avant de montrer quoi que ce soit. GlowUp en garde une d'avance de chaque sorte, vide et cachee : on la remplit, elle est la. La suivante se prepare quand on ne touche plus a rien.
    static class Avance
    {
        static readonly Dictionary<Type, Window> pretes = new Dictionary<Type, Window>(); static readonly Dictionary<Type, Func<Window>> sortes = new Dictionary<Type, Func<Window>>(); static DispatcherTimer t;
        // Les sortes de fenetres a garder pretes. Avant cela (images d'essai), chacune est creee quand on la demande.
        public static void Garder<T>(Func<T> f) where T : Window { sortes[typeof(T)] = () => f(); if (t == null) { t = new DispatcherTimer(DispatcherPriority.ApplicationIdle) { Interval = TimeSpan.FromMilliseconds(700) }; t.Tick += delegate { Preparer(); }; } t.Start(); }
        static void Preparer()
        {
            if (Chauffe.Repos < 500) return; foreach (var s in sortes) if (!pretes.ContainsKey(s.Key)) { try { var w = s.Value(); new System.Windows.Interop.WindowInteropHelper(w).EnsureHandle(); pretes[s.Key] = w; } catch (Exception e) { Journal.Noter("avance", e); t.Stop(); } return; } t.Stop();
        }
        public static T Prendre<T>(Func<T> neuve) where T : Window { Window w; if (!pretes.TryGetValue(typeof(T), out w)) return neuve(); pretes.Remove(typeof(T)); t.Start(); return (T)w; }
    }

    static class Lancee
    {
        const string Nom = "elan.prof"; static string Dossier { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "perso"); } } static Timer fin;
        static bool Bon { get { var f = new FileInfo(Path.Combine(Dossier, Nom)); return f.Exists && f.Length > 0 && f.LastWriteTimeUtc > File.GetLastWriteTimeUtc(System.Reflection.Assembly.GetExecutingAssembly().Location); } }
        static bool bon;
        public static void Prendre() { try { bon = Bon; Directory.CreateDirectory(Dossier); ProfileOptimization.SetProfileRoot(Dossier); ProfileOptimization.StartProfile(Nom); } catch (Exception e) { Journal.Noter("elan", e.Message); } }
        // Rien n'est encore retenu pour cette version : on note ce qui a servi pendant les cinq premieres minutes, une seule fois.
        public static void Graver() { if (!bon) fin = new Timer(delegate { try { ProfileOptimization.StartProfile(null); fin.Dispose(); } catch (Exception e) { Journal.Noter("elan", e.Message); } }, null, 300000, Timeout.Infinite); }
    }
}
