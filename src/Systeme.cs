// GlowUp, liens avec Windows : radios, musique en cours, nom du reseau, ecran verrouille, pages PDF. C# 5 / WinRT.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using Windows.Data.Pdf;
using Windows.Devices.Radios;
using Windows.Foundation;
using Windows.Media.Control;
using Windows.Storage;
using Windows.Storage.Streams;
using Windows.System.UserProfile;

namespace GlowUp
{
    static class Attente
    {
        public static Task<T> Fin<T>(this IAsyncOperation<T> op)
        {
            var t = new TaskCompletionSource<T>(); op.Completed = (o, s) => { try { t.TrySetResult(o.GetResults()); } catch (Exception e) { t.TrySetException(e); } }; return t.Task;
        }
        public static Task Fin(this IAsyncAction op)
        {
            var t = new TaskCompletionSource<bool>(); op.Completed = (o, s) => { try { o.GetResults(); t.TrySetResult(true); } catch (Exception e) { t.TrySetException(e); } }; return t.Task;
        }
        public static async Task<BitmapSource> Image(IRandomAccessStream f, int largeur)
        {
            var o = await Octets(f); var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; if (largeur > 0) b.DecodePixelWidth = largeur; b.StreamSource = new MemoryStream(o); b.EndInit(); b.Freeze(); return b;
        }
        public static async Task<byte[]> Octets(IRandomAccessStream f) { f.Seek(0); var l = new DataReader(f); await Charger(l, (uint)f.Size); var o = new byte[f.Size]; l.ReadBytes(o); return o; }
        static Task<uint> Charger(DataReader l, uint n)
        {
            var t = new TaskCompletionSource<uint>(); var op = l.LoadAsync(n); op.Completed = (o, s) => { try { t.TrySetResult(o.GetResults()); } catch (Exception e) { t.TrySetException(e); } }; return t.Task;
        }
    }

    // Wi-Fi et Bluetooth : etat reel, et vrai interrupteur.
    static class Ondes
    {
        public static async Task<Dictionary<string, bool?>> Lire()
        {
            var r = new Dictionary<string, bool?> { { "WiFi", null }, { "Bluetooth", null } };
            foreach (var x in await Radio.GetRadiosAsync().Fin()) if (r.ContainsKey(x.Kind.ToString())) r[x.Kind.ToString()] = x.State == RadioState.On;
            return r;
        }
        public static async Task<bool> Regler(string genre, bool allume)
        {
            if (await Radio.RequestAccessAsync().Fin() != RadioAccessStatus.Allowed) return false;
            foreach (var x in await Radio.GetRadiosAsync().Fin()) if (x.Kind.ToString() == genre) return await x.SetStateAsync(allume ? RadioState.On : RadioState.Off).Fin() == RadioAccessStatus.Allowed;
            return false;
        }
        // Nom du reseau connecte, lu dans Windows (aucune requete ne sort du PC).
        public static string Reseau()
        {
            try
            {
                dynamic g = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("DCB00C01-570F-4A9B-8D69-199FDBA5723B")));
                foreach (dynamic n in g.GetNetworks(1)) return (string)n.GetName();
            }
            catch (COMException) { }
            return null;
        }
    }

    class Morceau { public string Titre, Artiste, Source; public bool Joue; public BitmapSource Image; public double Duree, Position; }

    static class Musique
    {
        static GlobalSystemMediaTransportControlsSessionManager g;
        static async Task<GlobalSystemMediaTransportControlsSession> Session()
        {
            if (g == null) g = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync().Fin();
            return g.GetCurrentSession();
        }
        // Une appli de musique qui vient de se fermer laisse un instant une adresse morte : c'est « rien en lecture », pas une erreur.
        static bool Partie(Exception e) { uint c = (uint)e.HResult; return c == 0x800706BA || c == 0x800706BE || c == 0x80010108 || c == 0x80010012 || c == 0x80070015; }
        // Windows previent quand le morceau, la lecture ou l'application change : rien n'est relu en boucle.
        static Action prevenir; static bool branche; static GlobalSystemMediaTransportControlsSession suivie;
        static readonly Windows.Foundation.TypedEventHandler<GlobalSystemMediaTransportControlsSession, MediaPropertiesChangedEventArgs> surTitre = (o, e) => Dire(); static readonly Windows.Foundation.TypedEventHandler<GlobalSystemMediaTransportControlsSession, PlaybackInfoChangedEventArgs> surLecture = (o, e) => Dire(); static readonly Windows.Foundation.TypedEventHandler<GlobalSystemMediaTransportControlsSession, TimelinePropertiesChangedEventArgs> surTemps = (o, e) => Temps();
        // Certaines applications annoncent leur position plusieurs fois par seconde : une lecture toutes les deux secondes suffit, la derniere n'est jamais perdue.
        static readonly System.Threading.Timer tard = new System.Threading.Timer(delegate { attendu = 0; Dire(); }); static int attendu;
        static void Temps() { if (System.Threading.Interlocked.Exchange(ref attendu, 1) == 0) tard.Change(2000, System.Threading.Timeout.Infinite); }
        static void Dire() { var f = prevenir; if (f != null) f(); }
        public static async void Suivre(Action a)
        {
            prevenir = a; if (a == null) return; try { await Session(); if (!branche) { branche = true; g.CurrentSessionChanged += (o, e) => Brancher(); } Brancher(); } catch (Exception e) { Journal.Noter("musique", e.Message); }
        }
        static void Brancher()
        {
            try
            {
                var s = g.GetCurrentSession(); if (suivie != null) try { suivie.MediaPropertiesChanged -= surTitre; suivie.PlaybackInfoChanged -= surLecture; suivie.TimelinePropertiesChanged -= surTemps; } catch (Exception) { } // l'application est deja partie
                suivie = s; if (s != null) { s.MediaPropertiesChanged += surTitre; s.PlaybackInfoChanged += surLecture; s.TimelinePropertiesChanged += surTemps; } Dire();
            }
            catch (Exception e) { if (!Partie(e)) Journal.Noter("musique", e.Message); }
        }
        public static async Task<Morceau> Lire(bool image, int cote = 160) { try { return await Demander(image, cote); } catch (Exception e) { if (!Partie(e)) throw; return null; } }
        static async Task<Morceau> Demander(bool image, int cote)
        {
            var s = await Session(); if (s == null) return null; var p = await s.TryGetMediaPropertiesAsync().Fin(); if (p == null) return null;
            var m = new Morceau { Titre = p.Title, Artiste = string.IsNullOrEmpty(p.Artist) ? p.AlbumTitle : p.Artist, Source = s.SourceAppUserModelId, Joue = s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing };
            if (string.IsNullOrEmpty(m.Titre)) return null;
            var t = s.GetTimelineProperties(); if (t != null) { m.Duree = (t.EndTime - t.StartTime).TotalMilliseconds; m.Position = (t.Position - t.StartTime).TotalMilliseconds + (m.Joue && t.LastUpdatedTime.Year > 2000 ? Math.Max(0, (DateTimeOffset.Now - t.LastUpdatedTime).TotalMilliseconds) : 0); }
            if (image && p.Thumbnail != null) try { using (var f = await p.Thumbnail.OpenReadAsync().Fin()) m.Image = await Attente.Image(f, cote); } catch (Exception e) { System.Diagnostics.Debug.WriteLine(e); }
            return m;
        }
        public static async Task Agir(string quoi)
        {
            try { await Commander(quoi); } catch (Exception e) { if (!Partie(e)) throw; }
        }
        // Aller a un endroit du morceau, en millisecondes. Certaines applications refusent : rien ne se passe.
        public static async Task<bool> Aller(double ms) { try { var s = await Session(); if (s == null) return false; var t = s.GetTimelineProperties(); return await s.TryChangePlaybackPositionAsync((t.StartTime + TimeSpan.FromMilliseconds(ms)).Ticks).Fin(); } catch (Exception e) { if (!Partie(e)) Journal.Noter("musique", e.Message); return false; } }
        static async Task Commander(string quoi)
        {
            var s = await Session(); if (s == null) return;
            if (quoi == "avance") await s.TrySkipNextAsync().Fin(); else if (quoi == "recul") await s.TrySkipPreviousAsync().Fin(); else await s.TryTogglePlayPauseAsync().Fin();
        }
    }

    static class Verrou
    {
        public static string Actuel() { var u = LockScreen.OriginalImageFile; return u == null ? null : u.LocalPath; }
        public static async Task Poser(string f) { await LockScreen.SetImageFileAsync(await StorageFile.GetFileFromPathAsync(f).Fin()).Fin(); }
    }

    static class Pdf
    {
        public static async Task<Tuple<int, List<BitmapSource>>> Pages(string f, int max, int largeur)
        {
            var d = await PdfDocument.LoadFromFileAsync(await StorageFile.GetFileFromPathAsync(f).Fin()).Fin(); var r = new List<BitmapSource>();
            for (uint i = 0; i < d.PageCount && i < max; i++)
                using (var p = d.GetPage(i)) using (var m = new InMemoryRandomAccessStream()) { await p.RenderToStreamAsync(m, new PdfPageRenderOptions { DestinationWidth = (uint)largeur }).Fin(); r.Add(await Attente.Image(m, 0)); }
            return Tuple.Create((int)d.PageCount, r);
        }
    }
}
