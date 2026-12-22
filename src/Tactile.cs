// Gestes tactiles sur la video, et luminosite de l'ecran.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace ReSkin36
{
    // Luminosite materielle (DDC/CI). Lente (~50 ms) et absente des ecrans virtuels : tout se fait hors du fil de l'interface.
    static class Ecran
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct PHYSIQUE { public IntPtr h; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string nom; }
        [DllImport("dxva2")] static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr m, out uint n);
        [DllImport("dxva2")] static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr m, uint n, [Out] PHYSIQUE[] a);
        [DllImport("dxva2")] static extern bool GetMonitorBrightness(IntPtr h, out uint min, out uint val, out uint max);
        [DllImport("dxva2")] static extern bool SetMonitorBrightness(IntPtr h, uint v);
        [DllImport("dxva2")] static extern bool DestroyPhysicalMonitors(uint n, PHYSIQUE[] a);

        class Info { public bool Ok; public double Valeur; }
        static readonly Dictionary<IntPtr, Info> connus = new Dictionary<IntPtr, Info>();
        static readonly object verrou = new object(); // acces a l'ecran, un seul a la fois
        static double voulu; static int enCours;

        static void Avec(IntPtr m, Action<IntPtr> a)
        {
            lock (verrou)
            {
                uint n; if (!GetNumberOfPhysicalMonitorsFromHMONITOR(m, out n) || n == 0) return;
                var p = new PHYSIQUE[n]; if (!GetPhysicalMonitorsFromHMONITOR(m, n, p)) return;
                try { a(p[0].h); } finally { DestroyPhysicalMonitors(n, p); }
            }
        }
        public static void Sonder(IntPtr m)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                var i = new Info();
                Avec(m, delegate(IntPtr h) { uint a, v, b; if (GetMonitorBrightness(h, out a, out v, out b) && b > a) { i.Ok = true; i.Valeur = (v - a) / (double)(b - a); } });
                lock (connus) connus[m] = i;
            });
        }
        // Luminosite 0..1, ou -1 si l'ecran ne la donne pas.
        public static double Lire(IntPtr m) { Info i; lock (connus) return connus.TryGetValue(m, out i) && i.Ok ? i.Valeur : -1; }
        public static void Regler(IntPtr m, double v)
        {
            lock (connus) { Info i; if (connus.TryGetValue(m, out i)) i.Valeur = v; }
            voulu = v; if (Interlocked.Exchange(ref enCours, 1) == 1) return; // seule la derniere valeur compte
            ThreadPool.QueueUserWorkItem(delegate
            {
                double fait;
                do { fait = voulu; Avec(m, delegate(IntPtr h) { uint a, x, b; if (GetMonitorBrightness(h, out a, out x, out b)) SetMonitorBrightness(h, (uint)Math.Round(a + fait * (b - a))); }); } while (fait != voulu);
                Interlocked.Exchange(ref enCours, 0);
            });
        }
    }

    // Petit panneau au centre : montre l'effet du geste en cours.
    public class Indicateur : Calque
    {
        readonly TextBlock icone = new TextBlock { FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 26, HorizontalAlignment = HorizontalAlignment.Center };
        readonly TextBlock texte = new TextBlock { FontSize = 18, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 6, 0, 0) };
        readonly TextBlock detail = new TextBlock { FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center, Foreground = new SolidColorBrush(Color.FromRgb(200, 200, 205)) };
        readonly Grid jauge = new Grid { Height = 4, Width = 180, Margin = new Thickness(0, 10, 0, 0) }; readonly Border plein = new Border { HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(2) };
        readonly DispatcherTimer fin = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
        public const double L = 260, Ht = 130;
        public Indicateur(Fenetre f) : base(f)
        {
            jauge.Children.Add(new Border { Background = new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)), CornerRadius = new CornerRadius(2) }); jauge.Children.Add(plein);
            var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; p.Children.Add(icone); p.Children.Add(texte); p.Children.Add(detail); p.Children.Add(jauge);
            Racine.Children.Add(new Border { Background = B(170), CornerRadius = new CornerRadius(16), Padding = new Thickness(14, 8, 14, 10), Child = p });
            fin.Tick += delegate { fin.Stop(); Montrer(false); };
        }
        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            Win.SetWindowLongPtr(H, -20, (IntPtr)(Win.GetWindowLongPtr(H, -20).ToInt64() | 0x20)); // TRANSPARENT : ne prend jamais le doigt ni la souris
        }
        public string Texte { get { return texte.Text; } }
        public void Dire(int glyphe, string t, string d, double niveau, bool rester)
        {
            icone.Text = ((char)glyphe).ToString(); texte.Text = t; detail.Text = d ?? ""; detail.Visibility = d == null ? Visibility.Collapsed : Visibility.Visible;
            jauge.Visibility = niveau < 0 ? Visibility.Collapsed : Visibility.Visible;
            if (niveau >= 0) { plein.Width = 180 * Math.Min(1, niveau); plein.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(F.R.Accent)); }
            Montrer(true); Racine.IsHitTestVisible = false; fin.Stop(); if (!rester) fin.Start();
        }
        public void Finir() { if (Montre) { fin.Stop(); fin.Start(); } }
    }

    // Reconnaissance des gestes a partir des messages WM_POINTER de la surface video.
    public class Gestes
    {
        [DllImport("user32")] static extern bool GetPointerType(uint id, out int type);
        enum Mode { Attente, Avance, Volume, Lumiere, Rapide, Pince, Ignore }
        class Doigt { public Point Debut, Ici; }

        readonly Fenetre f; readonly Dictionary<uint, Doigt> doigts = new Dictionary<uint, Doigt>();
        Mode mode; int maxDoigts; DateTime debut, dernierTap = DateTime.MinValue; Point posTap; double depart, ecart0; bool rempli, pauseParTap;
        readonly DispatcherTimer appui = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(550) };

        public Gestes(Fenetre fen) { f = fen; appui.Tick += delegate { appui.Stop(); if (mode == Mode.Attente && doigts.Count == 1 && f.EnLecture) { mode = Mode.Rapide; f.VitesseTemporaire(true); f.Bulle(0xEB9D, "Lecture 2×", null, -1, true); } }; }
        public bool EnCours { get { return doigts.Count > 0; } }

        // Renvoie vrai si le message est un toucher, donc traite ici (Windows ne le transforme alors pas en clic).
        public bool Message(int m, IntPtr w, IntPtr l)
        {
            if (m != 0x246 && m != 0x245 && m != 0x247 && m != 0x24C) return false; // DOWN, UPDATE, UP, CAPTURECHANGED
            uint id = (uint)(w.ToInt64() & 0xFFFF); int type;
            if (m == 0x24C) { if (!doigts.ContainsKey(id)) return false; Annuler(); return true; }
            if (!f.R.Gestes || !GetPointerType(id, out type) || type != 2) return false;
            int v = unchecked((int)l.ToInt64()); var p = new Point((short)(v & 0xFFFF), (short)((v >> 16) & 0xFFFF));
            f.Touche();
            if (m == 0x246) Poser(id, p); else if (doigts.ContainsKey(id)) { doigts[id].Ici = p; if (m == 0x245) Bouger(); else Lever(id); }
            return true;
        }

        void Poser(uint id, Point p)
        {
            if (doigts.Count == 0) { mode = Mode.Attente; maxDoigts = 0; debut = DateTime.UtcNow; appui.Stop(); appui.Start(); f.PreparerLuminosite(); }
            doigts[id] = new Doigt { Debut = p, Ici = p }; maxDoigts = Math.Max(maxDoigts, doigts.Count);
            if (doigts.Count == 2)
            {
                appui.Stop();
                if (mode == Mode.Attente) ecart0 = Ecart(); else { Terminer(); mode = Mode.Ignore; } // 2e doigt pendant un glissement
            }
        }
        double Ecart() { var d = doigts.Values.ToArray(); return d.Length < 2 ? 0 : (d[0].Ici - d[1].Ici).Length; }

        void Bouger()
        {
            double k = f.Echelle, seuil = 14 * k; Rect z = f.ZoneVideo;
            if (doigts.Count == 2)
            {
                if (mode == Mode.Attente && Math.Abs(Ecart() - ecart0) > 50 * k) { mode = Mode.Pince; rempli = Ecart() > ecart0; f.Remplir(rempli); }
                return;
            }
            if (doigts.Count != 1 || maxDoigts > 1) return;
            var d = doigts.Values.First(); Vector v = d.Ici - d.Debut;
            if (mode == Mode.Attente)
            {
                if (v.Length < seuil) return;
                appui.Stop();
                if (Math.Abs(v.X) > Math.Abs(v.Y)) { mode = f.Duree > 0 ? Mode.Avance : Mode.Ignore; depart = f.Position; }
                else if (d.Debut.X > z.X + z.Width / 2) { mode = Mode.Volume; depart = f.R.Volume; }
                else { mode = Mode.Lumiere; depart = f.LuminositeActuelle(); }
                d.Debut = d.Ici; v = new Vector(); // on part de zero, sans a-coup
            }
            if (mode == Mode.Avance) f.GesteAvance(depart, v.X / z.Width, false);
            else if (mode == Mode.Volume) f.GesteVolume(depart - v.Y / z.Height * 125);
            else if (mode == Mode.Lumiere) f.GesteLuminosite(depart - v.Y / z.Height * 1.2);
        }

        void Terminer()
        {
            appui.Stop();
            if (mode == Mode.Avance) { var d = doigts.Values.First(); f.GesteAvance(depart, (d.Ici.X - d.Debut.X) / f.ZoneVideo.Width, true); }
            if (mode == Mode.Volume) f.R.Enregistrer();
            if (mode == Mode.Rapide) f.VitesseTemporaire(false);
            f.FinBulle();
        }
        void Annuler() { if (doigts.Count > 0) Terminer(); doigts.Clear(); mode = Mode.Ignore; }

        void Lever(uint id)
        {
            var d = doigts[id];
            if (mode == Mode.Attente && (d.Ici - d.Debut).Length > 30 * f.Echelle) mode = Mode.Ignore;
            if (doigts.Count > 1) { doigts.Remove(id); return; }
            bool tap = mode == Mode.Attente && (DateTime.UtcNow - debut).TotalMilliseconds < 500;
            Terminer(); doigts.Clear();
            if (!tap) return;
            Rect z = f.ZoneVideo; bool droite = d.Ici.X > z.X + z.Width / 2;
            if (maxDoigts == 2) { f.PisteSuivante(!droite); return; }
            if (maxDoigts > 2) return; // gestes a 3 doigts et plus : reserves par Windows 11
            if ((DateTime.UtcNow - dernierTap).TotalMilliseconds < 400 && (d.Ici - posTap).Length < 60 * f.Echelle) { dernierTap = DateTime.MinValue; if (pauseParTap) f.LecturePause(); pauseParTap = false; f.BasculerPlein(); }
            else { dernierTap = DateTime.UtcNow; posTap = d.Ici; pauseParTap = f.TapSimple(Math.Abs(d.Ici.X - z.X - z.Width / 2) < z.Width / 6); }
        }
    }
}
