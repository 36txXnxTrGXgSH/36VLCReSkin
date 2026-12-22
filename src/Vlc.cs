// Moteur de lecture : enveloppe de libVLC 3 (celui du VLC installe sur le PC).
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace ReSkin36
{
    public class Piste { public int Id; public string Nom; }

    public enum Etat { Rien = 0, Ouverture = 1, Tampon = 2, Lecture = 3, Pause = 4, Arret = 5, Fin = 6, Erreur = 7 }

    static class Lib
    {
        const string D = "libvlc.dll";
        const CallingConvention C = CallingConvention.Cdecl;
        [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] public static extern IntPtr LoadLibraryEx(string f, IntPtr h, uint flags);
        [DllImport(D, CallingConvention = C)] public static extern IntPtr libvlc_new(int n, [MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.LPStr)] string[] a);
        [DllImport(D, CallingConvention = C)] public static extern IntPtr libvlc_get_version();
        [DllImport(D, CallingConvention = C)] public static extern IntPtr libvlc_media_new_path(IntPtr i, byte[] p);
        [DllImport(D, CallingConvention = C)] public static extern IntPtr libvlc_media_new_location(IntPtr i, byte[] p);
        [DllImport(D, CallingConvention = C)] public static extern void libvlc_media_release(IntPtr m);
        [DllImport(D, CallingConvention = C)] public static extern IntPtr libvlc_media_player_new(IntPtr i);
        [DllImport(D, CallingConvention = C)] public static extern void libvlc_media_player_set_media(IntPtr p, IntPtr m);
        [DllImport(D, CallingConvention = C)] public static extern void libvlc_media_player_set_hwnd(IntPtr p, IntPtr h);
        [DllImport(D, CallingConvention = C)] public static extern int libvlc_media_player_play(IntPtr p);
        [DllImport(D, CallingConvention = C)] public static extern void libvlc_media_player_set_pause(IntPtr p, int v);
        [DllImport(D, CallingConvention = C)] public static extern void libvlc_media_player_stop(IntPtr p);
        [DllImport(D, CallingConvention = C)] public static extern int libvlc_media_player_get_state(IntPtr p);
        [DllImport(D, CallingConvention = C)] public static extern long libvlc_media_player_get_time(IntPtr p);
        [DllImport(D, CallingConvention = C)] public static extern void libvlc_media_player_set_time(IntPtr p, long t);
        [DllImport(D, CallingConvention = C)] public static extern long libvlc_media_player_get_length(IntPtr p);
        [DllImport(D, CallingConvention = C)] public static extern int libvlc_media_player_set_rate(IntPtr p, float r);
        [DllImport(D, CallingConvention = C)] public static extern void libvlc_media_player_next_frame(IntPtr p);
        [DllImport(D, CallingConvention = C)] public static extern uint libvlc_media_player_has_vout(IntPtr p);
        [DllImport(D, CallingConvention = C)] public static extern void libvlc_media_player_next_chapter(IntPtr p);
        [DllImport(D, CallingConvention = C)] public static extern void libvlc_media_player_previous_chapter(IntPtr p);
        [DllImport(D, CallingConvention = C)] public static extern int libvlc_media_player_get_chapter_count(IntPtr p);
        [DllImport(D, CallingConvention = C)] public static extern int libvlc_media_player_add_slave(IntPtr p, int type, byte[] uri, [MarshalAs(UnmanagedType.I1)] bool choisir);
        [DllImport(D, CallingConvention = C)] public static extern int libvlc_audio_set_volume(IntPtr p, int v);
        [DllImport(D, CallingConvention = C)] public static extern void libvlc_audio_set_mute(IntPtr p, int v);
        [DllImport(D, CallingConvention = C)] public static extern IntPtr libvlc_audio_get_track_description(IntPtr p);
        [DllImport(D, CallingConvention = C)] public static extern int libvlc_audio_get_track(IntPtr p);
        [DllImport(D, CallingConvention = C)] public static extern int libvlc_audio_set_track(IntPtr p, int id);
        [DllImport(D, CallingConvention = C)] public static extern int libvlc_audio_set_delay(IntPtr p, long us);
        [DllImport(D, CallingConvention = C)] public static extern IntPtr libvlc_video_get_spu_description(IntPtr p);
        [DllImport(D, CallingConvention = C)] public static extern int libvlc_video_get_spu(IntPtr p);
        [DllImport(D, CallingConvention = C)] public static extern int libvlc_video_set_spu(IntPtr p, int id);
        [DllImport(D, CallingConvention = C)] public static extern int libvlc_video_set_spu_delay(IntPtr p, long us);
        [DllImport(D, CallingConvention = C)] public static extern void libvlc_track_description_list_release(IntPtr l);
        [DllImport(D, CallingConvention = C)] public static extern void libvlc_video_set_aspect_ratio(IntPtr p, byte[] r);
        [DllImport(D, CallingConvention = C)] public static extern void libvlc_video_set_crop_geometry(IntPtr p, byte[] r);
        [DllImport(D, CallingConvention = C)] public static extern int libvlc_video_take_snapshot(IntPtr p, uint n, byte[] f, uint l, uint h);
        [DllImport(D, CallingConvention = C)] public static extern void libvlc_video_set_adjust_int(IntPtr p, uint o, int v);
        [DllImport(D, CallingConvention = C)] public static extern void libvlc_video_set_adjust_float(IntPtr p, uint o, float v);
        [DllImport(D, CallingConvention = C)] public static extern int libvlc_video_get_size(IntPtr p, uint n, out uint l, out uint h);
        [DllImport(D, CallingConvention = C)] public static extern void libvlc_video_set_mouse_input(IntPtr p, uint v);
        [DllImport(D, CallingConvention = C)] public static extern void libvlc_video_set_key_input(IntPtr p, uint v);
        [DllImport(D, CallingConvention = C)] public static extern uint libvlc_audio_equalizer_get_preset_count();
        [DllImport(D, CallingConvention = C)] public static extern IntPtr libvlc_audio_equalizer_get_preset_name(uint i);
        [DllImport(D, CallingConvention = C)] public static extern IntPtr libvlc_audio_equalizer_new();
        [DllImport(D, CallingConvention = C)] public static extern IntPtr libvlc_audio_equalizer_new_from_preset(uint i);
        [DllImport(D, CallingConvention = C)] public static extern void libvlc_audio_equalizer_release(IntPtr e);
        [DllImport(D, CallingConvention = C)] public static extern int libvlc_audio_equalizer_set_preamp(IntPtr e, float v);
        [DllImport(D, CallingConvention = C)] public static extern float libvlc_audio_equalizer_get_preamp(IntPtr e);
        [DllImport(D, CallingConvention = C)] public static extern int libvlc_audio_equalizer_set_amp_at_index(IntPtr e, float v, uint b);
        [DllImport(D, CallingConvention = C)] public static extern float libvlc_audio_equalizer_get_amp_at_index(IntPtr e, uint b);
        [DllImport(D, CallingConvention = C)] public static extern int libvlc_media_player_set_equalizer(IntPtr p, IntPtr e);

        public static byte[] U(string s) { return s == null ? null : Encoding.UTF8.GetBytes(s + "\0"); }
        public static string S(IntPtr p)
        {
            if (p == IntPtr.Zero) return "";
            int n = 0; while (Marshal.ReadByte(p, n) != 0) n++;
            byte[] b = new byte[n]; Marshal.Copy(p, b, 0, n);
            return Encoding.UTF8.GetString(b);
        }
    }

    // Toutes les commandes passent par un fil separe : arreter une video depuis le fil
    // de l'interface peut bloquer, car VLC detruit alors une fenetre enfant de la notre.
    public class Moteur
    {
        IntPtr vlc, mp;
        readonly BlockingCollection<Action> file = new BlockingCollection<Action>();
        int enAttente;
        public string Version = "", Dossier = "";

        public bool Occupe { get { return Thread.VolatileRead(ref enAttente) > 0; } }

        // Cherche un VLC 3 en 64 bits, ou qu'il soit installe. « garde » : dossier choisi a la main une fois precedente.
        // Ni le PATH ni le dossier courant ne sont consultes : on pourrait y avoir depose une fausse DLL.
        public static string TrouverVlc(string garde, out string raison)
        {
            raison = null;
            var essais = new List<string> { garde, Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "vlc") };
            foreach (string r in new[] { @"HKEY_LOCAL_MACHINE\SOFTWARE", @"HKEY_CURRENT_USER\SOFTWARE", @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node" })
            {
                essais.Add(Registre(r + @"\VideoLAN\VLC", "InstallDir")); // ecrit par l'installateur, quel que soit le dossier choisi
                essais.Add(DossierDe(Registre(r + @"\Microsoft\Windows\CurrentVersion\App Paths\vlc.exe", "")));
                foreach (string c in new[] { @"Applications\vlc.exe", "VLC.mkv", "VLC.mp4" }) essais.Add(DossierDe(Registre(r + @"\Classes\" + c + @"\shell\Open\command", "")));
            }
            essais.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"VideoLAN\VLC"));
            foreach (string d in essais)
            {
                string r; if (string.IsNullOrEmpty(d)) continue;
                if (Convient(d, out r)) { raison = null; return d; }
                if (r != null && raison == null) raison = r;
            }
            return null;
        }
        static string Registre(string cle, string nom) { try { return Microsoft.Win32.Registry.GetValue(cle, nom, null) as string; } catch (Exception) { return null; } }
        // « "C:\...\vlc.exe" --started-from-file "%1" » ou chemin simple -> dossier
        static string DossierDe(string commande)
        {
            if (string.IsNullOrEmpty(commande)) return null;
            int f = commande.IndexOf(".exe", StringComparison.OrdinalIgnoreCase); if (f < 0) return null;
            try { return Path.GetDirectoryName(commande.Substring(0, f + 4).TrimStart('"', ' ')); } catch (Exception) { return null; }
        }
        // raison reste nulle si le dossier ne contient pas VLC du tout.
        public static bool Convient(string d, out string raison)
        {
            raison = null;
            try
            {
                if (!Path.IsPathRooted(d)) return false;
                string f = Path.Combine(d, "libvlc.dll"); if (!File.Exists(f) || !File.Exists(Path.Combine(d, "libvlccore.dll"))) return false;
                using (var s = new BinaryReader(new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.Read)))
                {
                    s.BaseStream.Position = 0x3C; s.BaseStream.Position = s.ReadInt32() + 4;
                    if (s.ReadUInt16() != 0x8664) { raison = "Le VLC trouvé dans " + d + " est en 32 bits. Il faut la version 64 bits."; return false; }
                }
                int v = System.Diagnostics.FileVersionInfo.GetVersionInfo(f).FileMajorPart;
                if (v != 3) { raison = "Le VLC trouvé dans " + d + " est en version " + v + ". Il faut VLC 3."; return false; }
                return true;
            }
            catch (Exception) { return false; }
        }

        // Le moteur met un moment a s'initialiser : on le lance des l'ouverture du programme, pendant que la fenetre se construit.
        static System.Threading.Tasks.Task<KeyValuePair<string, IntPtr>> avance;
        public static void Prechauffer()
        {
            avance = System.Threading.Tasks.Task.Run(delegate
            {
                string r, d = TrouverVlc(Reglages.Charger().DossierVlc, out r);
                return new KeyValuePair<string, IntPtr>(d, d == null ? IntPtr.Zero : Creer(d));
            });
        }
        static IntPtr Creer(string d)
        {
            foreach (string n in new[] { "libvlccore.dll", "libvlc.dll" })
                if (Lib.LoadLibraryEx(Path.Combine(d, n), IntPtr.Zero, 8) == IntPtr.Zero) // chemin complet : jamais une autre DLL du meme nom
                    throw new Exception("Impossible de charger " + n + " depuis " + d);
            string[] a = { "--quiet", "--intf=dummy", "--no-video-title-show", "--no-snapshot-preview", "--no-osd", "--no-stats", "--no-lua", "--no-metadata-network-access" };
            return Lib.libvlc_new(a.Length, a);
        }

        public void Demarrer(IntPtr hwnd, string d)
        {
            Dossier = d;
            try { if (avance != null && avance.Result.Key == d) vlc = avance.Result.Value; } catch (AggregateException) { } // l'erreur ressortira ci-dessous
            avance = null; if (vlc == IntPtr.Zero) vlc = Creer(d);
            if (vlc == IntPtr.Zero) throw new Exception("Le moteur VLC n'a pas démarré.");
            Version = Lib.S(Lib.libvlc_get_version());
            mp = Lib.libvlc_media_player_new(vlc);
            Lib.libvlc_media_player_set_hwnd(mp, hwnd);
            Lib.libvlc_video_set_mouse_input(mp, 0);
            Lib.libvlc_video_set_key_input(mp, 0);
            var t = new Thread(Boucle); t.IsBackground = true; t.Start();
        }

        void Boucle()
        {
            foreach (Action x in file.GetConsumingEnumerable())
            {
                try { x(); } catch (Exception) { }
                Interlocked.Decrement(ref enAttente);
            }
        }
        public void Faire(Action x) { Interlocked.Increment(ref enAttente); file.Add(x); }

        public void Ouvrir(string chemin)
        {
            Faire(delegate
            {
                Lib.libvlc_media_player_stop(mp);
                IntPtr m = chemin.Contains("://") ? Lib.libvlc_media_new_location(vlc, Lib.U(chemin)) : Lib.libvlc_media_new_path(vlc, Lib.U(chemin));
                if (m == IntPtr.Zero) return;
                Lib.libvlc_media_player_set_media(mp, m);
                Lib.libvlc_media_release(m);
                Lib.libvlc_media_player_play(mp);
            });
        }
        public void Pause(bool v) { Faire(delegate { Lib.libvlc_media_player_set_pause(mp, v ? 1 : 0); }); }
        public void Arreter() { Faire(delegate { Lib.libvlc_media_player_stop(mp); }); }
        public void Aller(long ms) { Faire(delegate { Lib.libvlc_media_player_set_time(mp, ms); }); }
        public void Volume(int v) { Faire(delegate { Lib.libvlc_audio_set_volume(mp, v); }); }
        public void Muet(bool v) { Faire(delegate { Lib.libvlc_audio_set_mute(mp, v ? 1 : 0); }); }
        public void Vitesse(double v) { Faire(delegate { Lib.libvlc_media_player_set_rate(mp, (float)v); }); }
        public void ImageSuivante() { Faire(delegate { Lib.libvlc_media_player_next_frame(mp); }); }
        public void Chapitre(int sens) { Faire(delegate { if (sens > 0) Lib.libvlc_media_player_next_chapter(mp); else Lib.libvlc_media_player_previous_chapter(mp); }); }
        public void PisteAudio(int id) { Faire(delegate { Lib.libvlc_audio_set_track(mp, id); }); }
        public void PisteSousTitres(int id) { Faire(delegate { Lib.libvlc_video_set_spu(mp, id); }); }
        public void AjouterSousTitres(string f) { Faire(delegate { Lib.libvlc_media_player_add_slave(mp, 0, Lib.U(new Uri(f).AbsoluteUri), true); }); }
        public void DecalageAudio(double s) { Faire(delegate { Lib.libvlc_audio_set_delay(mp, (long)(s * 1e6)); }); }
        public void DecalageSousTitres(double s) { Faire(delegate { Lib.libvlc_video_set_spu_delay(mp, (long)(s * 1e6)); }); }
        public void Format(string r) { Faire(delegate { Lib.libvlc_video_set_aspect_ratio(mp, Lib.U(r)); }); }
        public void Recadrer(string r) { Faire(delegate { Lib.libvlc_video_set_crop_geometry(mp, Lib.U(r)); }); }
        public void Capture(string f) { Faire(delegate { Lib.libvlc_video_take_snapshot(mp, 0, Lib.U(f), 0, 0); }); }
        public void Image(bool actif, double contraste, double lumiere, double saturation)
        {
            Faire(delegate
            {
                Lib.libvlc_video_set_adjust_int(mp, 0, actif ? 1 : 0);
                Lib.libvlc_video_set_adjust_float(mp, 1, (float)contraste);
                Lib.libvlc_video_set_adjust_float(mp, 2, (float)lumiere);
                Lib.libvlc_video_set_adjust_float(mp, 4, (float)saturation);
            });
        }

        // Lectures : a n'appeler que si !Occupe.
        public Etat Etat { get { return mp == IntPtr.Zero ? Etat.Rien : (Etat)Lib.libvlc_media_player_get_state(mp); } }
        public long Temps { get { return Math.Max(0, Lib.libvlc_media_player_get_time(mp)); } }
        public long Duree { get { return Math.Max(0, Lib.libvlc_media_player_get_length(mp)); } }
        public bool AImage { get { return Lib.libvlc_media_player_has_vout(mp) > 0; } }
        public int NbChapitres { get { return Lib.libvlc_media_player_get_chapter_count(mp); } }
        public int PisteAudioActuelle { get { return Lib.libvlc_audio_get_track(mp); } }
        public int PisteSousTitresActuelle { get { return Lib.libvlc_video_get_spu(mp); } }
        public bool Taille(out uint l, out uint h) { return Lib.libvlc_video_get_size(mp, 0, out l, out h) == 0 && l > 0 && h > 0; }
        public List<Piste> PistesAudio() { return Pistes(Lib.libvlc_audio_get_track_description(mp)); }
        public List<Piste> PistesSousTitres() { return Pistes(Lib.libvlc_video_get_spu_description(mp)); }
        static List<Piste> Pistes(IntPtr tete)
        {
            // struct { int id; char *nom; struct *suivant; }
            var l = new List<Piste>();
            for (IntPtr p = tete; p != IntPtr.Zero; p = Marshal.ReadIntPtr(p, 16))
            {
                int id = Marshal.ReadInt32(p);
                l.Add(new Piste { Id = id, Nom = id < 0 ? "Désactiver" : Lib.S(Marshal.ReadIntPtr(p, 8)) });
            }
            if (tete != IntPtr.Zero) Lib.libvlc_track_description_list_release(tete);
            return l;
        }

        // Egaliseur : 10 bandes + preampli.
        public List<string> Prereglages()
        {
            var l = new List<string>();
            uint n = Lib.libvlc_audio_equalizer_get_preset_count();
            for (uint i = 0; i < n; i++) l.Add(Lib.S(Lib.libvlc_audio_equalizer_get_preset_name(i)));
            return l;
        }
        public double[] LirePrereglage(int i)
        {
            IntPtr e = Lib.libvlc_audio_equalizer_new_from_preset((uint)i);
            var v = new double[11];
            v[0] = Lib.libvlc_audio_equalizer_get_preamp(e);
            for (uint b = 0; b < 10; b++) v[b + 1] = Lib.libvlc_audio_equalizer_get_amp_at_index(e, b);
            Lib.libvlc_audio_equalizer_release(e);
            return v;
        }
        public void Egaliseur(double[] v)
        {
            double[] c = v == null ? null : (double[])v.Clone();
            Faire(delegate
            {
                if (c == null) { Lib.libvlc_media_player_set_equalizer(mp, IntPtr.Zero); return; }
                IntPtr e = Lib.libvlc_audio_equalizer_new();
                Lib.libvlc_audio_equalizer_set_preamp(e, (float)c[0]);
                for (uint b = 0; b < 10; b++) Lib.libvlc_audio_equalizer_set_amp_at_index(e, (float)c[b + 1], b);
                Lib.libvlc_media_player_set_equalizer(mp, e);
                Lib.libvlc_audio_equalizer_release(e);
            });
        }
    }
}
