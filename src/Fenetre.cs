// Fenetre principale : lecture, modes d'affichage, clavier et souris.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;

namespace ReSkin36
{
    public class Fenetre : Window
    {
        public readonly Reglages R = Reglages.Charger();
        public readonly Moteur M = new Moteur();
        public readonly List<string> Liste = new List<string>();
        public int Index = -1;
        public long Duree; long temps;
        public bool PleinEcran; public double VitesseActuelle = 1; public string FormatActuel, CadreActuel;
        public double DecalAudio, DecalSous; public double[] Egal; public double Contraste = 1, Lumiere = 1, Saturation = 1;
        IntPtr h; HwndSource source;
        readonly Surface surface = new Surface(); readonly Grid racine = new Grid(); readonly StackPanel accueil = new StackPanel(); readonly TextBlock texteAccueil = new TextBlock();
        Haut haut; Barre barre; PanneauListe panneau; Indicateur indicateur; Gestes gestes; bool listeVisible, pret, fermeture, arretFini;
        Etat etat = Etat.Rien; bool muet; bool lance, tailleAjustee, erreurVue; DateTime debutLecture;
        Win.PLACEMENT avantPlein; Win.POINT souris; DateTime activite = DateTime.MinValue, messageFin = DateTime.MinValue, dernierSaut, figeJusqua; string message;
        Win.RECT dernierRect; double derniereEch;
        bool curseurCache, altSeul; ContextMenu menuOuvert;
        readonly DispatcherTimer minuterie = new DispatcherTimer(), clic = new DispatcherTimer(), attente = new DispatcherTimer();
        int lotDebut, lotJoue = -1; DateTime lotDernier = DateTime.MinValue, lotArrive, lotLance;
        Point clicDebut; bool enfonce, pauseParClic; readonly Random hasard = new Random(); readonly List<int> dejaLus = new List<int>(); DateTime eveil;
        readonly WindowChrome cadre = new WindowChrome { CaptionHeight = 0, ResizeBorderThickness = new Thickness(6), GlassFrameThickness = new Thickness(0, 0, 0, 1), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false };

        public Fenetre(IEnumerable<string> fichiers)
        {
            Title = "36VLCReSkin"; Background = Brushes.Black; Width = R.Largeur; Height = R.Hauteur; MinWidth = 420; MinHeight = 240;
            WindowStartupLocation = WindowStartupLocation.CenterScreen; AllowDrop = true; UseLayoutRounding = true;
            FontFamily = new FontFamily("Segoe UI"); FontSize = 13; Foreground = Brushes.White;
            try { Icon = System.Windows.Media.Imaging.BitmapFrame.Create(System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("icone.ico")); } catch (Exception) { }
            WindowChrome.SetWindowChrome(this, cadre);
            racine.Background = Brushes.Black;
            texteAccueil.Text = "Glisse une vidéo ici"; texteAccueil.FontSize = 18; texteAccueil.HorizontalAlignment = HorizontalAlignment.Center; texteAccueil.TextWrapping = TextWrapping.Wrap; texteAccueil.TextAlignment = TextAlignment.Center;
            var ouvrir = new Button { Content = "Ouvrir un fichier", HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 14, 0, 0), Focusable = false };
            ouvrir.Click += delegate { OuvrirFichiers(false); };
            accueil.Children.Add(texteAccueil); accueil.Children.Add(ouvrir); accueil.VerticalAlignment = VerticalAlignment.Center; accueil.Margin = new Thickness(30, 0, 30, 0);
            racine.Children.Add(accueil); racine.Children.Add(surface); Content = racine;
            surface.MessageHook += MessagesSurface;
            Drop += delegate(object s, DragEventArgs e) { Deposer(e); };
            racine.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { if (e.ClickCount == 2) BasculerPlein(); else if (!Pilule) Saisir(); };
            racine.MouseRightButtonUp += delegate { MenuContextuel(); };
            PreviewKeyDown += Touche; PreviewKeyUp += ToucheLevee;
            LocationChanged += delegate { Placer(); }; SizeChanged += delegate { Placer(); };
            StateChanged += delegate { if (!pret || WindowState == WindowState.Minimized) return; ChangerMode(); };
            Deactivated += delegate { altSeul = false; if (menuOuvert != null) menuOuvert.IsOpen = false; if (haut != null) foreach (MenuItem m in haut.Menu.Items) m.IsSubmenuOpen = false; };
            Closing += Fermer;
            ContentRendered += delegate { if (!pret) Initialiser(fichiers); };
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            h = new WindowInteropHelper(this).Handle; source = HwndSource.FromHwnd(h); source.AddHook(MessagesFenetre);
            int rond = 2, sombre = 1; Win.DwmSetWindowAttribute(h, 33, ref rond, 4); Win.DwmSetWindowAttribute(h, 20, ref sombre, 4);
        }

        void Initialiser(IEnumerable<string> fichiers)
        {
            string raison, dossier = Moteur.TrouverVlc(R.DossierVlc, out raison);
            if (dossier == null)
            {
                var d = new ChoixVlc(this, raison); d.ShowDialog(); dossier = R.DossierVlc = d.Dossier;
                if (dossier == null) { fermeture = arretFini = true; Close(); return; }
                R.Enregistrer();
            }
            try { M.Demarrer(surface.Hwnd, dossier); }
            catch (Exception x) { MessageBox.Show(this, x.Message, "36VLCReSkin", MessageBoxButton.OK, MessageBoxImage.Error); fermeture = arretFini = true; Close(); return; }
            surface.Visibility = Visibility.Hidden;
            haut = new Haut(this); barre = new Barre(this); panneau = new PanneauListe(this); indicateur = new Indicateur(this); gestes = new Gestes(this);
            indicateur.Show(); haut.Show(); panneau.Show(); barre.Show();
            pret = true; panneau.Remplir(); ChangerMode();
            minuterie.Interval = TimeSpan.FromMilliseconds(100); minuterie.Tick += delegate { Tic(); }; minuterie.Start();
            clic.Interval = TimeSpan.FromMilliseconds(Math.Min(220, Win.GetDoubleClickTime())); clic.Tick += delegate { clic.Stop(); if (R.ClicPause && Index >= 0) { pauseParClic = true; LecturePause(); } };
            activite = DateTime.UtcNow; Activate(); Focus();
            attente.Interval = TimeSpan.FromMilliseconds(250); attente.Tick += delegate { LireLot(); };
            Recevoir(fichiers.Concat(Instance.Prendre())); if (attente.IsEnabled) LireLot();
            Instance.Recu += Relever; Relever();
            Associations.Actualiser();
            if (!R.FormatsProposes) // une seule fois, sans bloquer la video en cours
            {
                R.FormatsProposes = true; R.Enregistrer();
                if (!Associations.EstPourNous(".mkv") || !Associations.EstPourNous(".mp4")) Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(delegate { if (!fermeture) new FormatsParDefaut(this, true).Show(); }));
            }
        }

        // ---------- Modes et placement ----------
        public bool Pilule { get { return PleinEcran || WindowState == WindowState.Maximized; } }
        double Ech { get { return source == null || source.CompositionTarget == null ? 1 : source.CompositionTarget.TransformToDevice.M11; } }

        void ChangerMode()
        {
            if (!pret) return;
            // Une fenetre agrandie deborde de l'ecran de quelques pixels : on compense.
            racine.Margin = new Thickness(0);
            if (WindowState == WindowState.Maximized && !PleinEcran)
            {
                Win.RECT f; Win.GetWindowRect(h, out f); var t = Win.Moniteur(h).Travail; double k = Ech;
                racine.Margin = new Thickness(Math.Max(0, t.L - f.L) / k, Math.Max(0, t.T - f.T) / k, Math.Max(0, f.R - t.R) / k, Math.Max(0, f.B - t.B) / k);
            }
            haut.Coins(!Pilule, WindowState == WindowState.Maximized);
            barre.Construire(Pilule); barre.Temps(temps, Duree);
            Placer(); Reveiller(); if (rempli) Remplir(true, false);
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(Placer));
        }

        bool Zone(out Win.RECT z)
        {
            z = new Win.RECT(); if (!pret || WindowState == WindowState.Minimized) return false;
            Win.GetWindowRect(h, out z);
            if (PleinEcran) z = Win.Moniteur(h).Ecran;
            else if (WindowState == WindowState.Maximized) z = Win.Moniteur(h).Travail;
            return true;
        }

        void Placer()
        {
            Win.RECT z; if (!Zone(out z)) return;
            double k = Ech; int l = z.R - z.L, t = z.B - z.T;
            haut.Placer(z.L, z.T, l, (int)Math.Ceiling(haut.Hauteur * k));
            double lb = barre.Ajuster(l / k) * k, hb = Barre.Hauteur * k;
            if (barre.Flottante) barre.Placer(z.L + (int)(R.BarreX * (l - lb)), z.T + (int)(R.BarreY * (t - hb)), (int)lb, (int)hb);
            else barre.Placer(z.L, z.B - (int)hb, l, (int)hb);
            int lp = (int)Math.Min(330 * k, l - 20 * k), hp = (int)(t - (Haut.HTitre + Barre.Hauteur + 4) * k);
            int li = (int)(Indicateur.L * k), hi = (int)(Indicateur.Ht * k); indicateur.Placer(z.L + (l - li) / 2, z.T + (t - hi) / 2, li, hi);
            panneau.Placer(z.R - lp - (int)(10 * k), z.T + (int)((Haut.HTitre + 6) * k), lp, Math.Max((int)(80 * k), hp));
        }

        public void DeplacerBarre(double x0, double y0, int dx, int dy)
        {
            Win.RECT z, b; if (!Zone(out z)) return; Win.GetWindowRect(barre.H, out b);
            double lx = z.R - z.L - (b.R - b.L), ly = z.B - z.T - (b.B - b.T);
            if (lx > 0) R.BarreX = Math.Max(0, Math.Min(1, x0 + dx / lx));
            if (ly > 0) R.BarreY = Math.Max(0, Math.Min(1, y0 + dy / ly));
            Placer();
        }
        public void ReplacerBarre() { R.BarreX = 0.5; R.BarreY = 0.94; Placer(); R.Enregistrer(); Reveiller(); }

        public bool AuBord(IntPtr l)
        {
            if (Pilule) return false;
            int v = unchecked((int)l.ToInt64()), x = (short)(v & 0xFFFF), y = (short)((v >> 16) & 0xFFFF), m = (int)(6 * Ech);
            Win.RECT r; Win.GetWindowRect(h, out r);
            return x < r.L + m || x >= r.R - m || y < r.T + m || y >= r.B - m;
        }
        public void Saisir() { if (PleinEcran) return; Win.ReleaseCapture(); Win.SendMessage(h, 0xA1, (IntPtr)2, IntPtr.Zero); }
        public void Agrandir() { if (PleinEcran) { BasculerPlein(); return; } WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized; }

        public void BasculerPlein()
        {
            clic.Stop();
            if (!PleinEcran)
            {
                avantPlein = new Win.PLACEMENT(); avantPlein.Taille = Marshal.SizeOf(typeof(Win.PLACEMENT)); Win.GetWindowPlacement(h, ref avantPlein);
                var e = Win.Moniteur(h).Ecran;
                PleinEcran = true; WindowStyle = WindowStyle.None; WindowState = WindowState.Normal;
                cadre.ResizeBorderThickness = new Thickness(0); cadre.GlassFrameThickness = new Thickness(0);
                int droit = 1, sans = -2; Win.DwmSetWindowAttribute(h, 33, ref droit, 4); Win.DwmSetWindowAttribute(h, 34, ref sans, 4); // coins droits, pas de lisere
                Win.SetWindowPos(h, IntPtr.Zero, e.L, e.T, e.R - e.L, e.B - e.T, 0x24);
            }
            else
            {
                PleinEcran = false; WindowStyle = WindowStyle.SingleBorderWindow;
                cadre.ResizeBorderThickness = new Thickness(6); cadre.GlassFrameThickness = new Thickness(0, 0, 0, 1);
                int rond = 2, normal = -1; Win.DwmSetWindowAttribute(h, 33, ref rond, 4); Win.DwmSetWindowAttribute(h, 34, ref normal, 4);
                Win.SetWindowPlacement(h, ref avantPlein);
            }
            ChangerMode();
        }

        // ---------- Boucle : 10 fois par seconde ----------
        void Tic()
        {
            if (fermeture) return;
            var n = DateTime.UtcNow;
            if (!M.Occupe)
            {
                Etat e = M.Etat;
                if (lance && e == Etat.Lecture) { lance = false; Appliquer(); }
                if (e != etat) { etat = e; RafraichirIcones(); if (e == Etat.Pause) Reveiller(); }
                if (e == Etat.Fin)
                {
                    // Fini sans duree ni image : VLC n'a rien su lire. Ne pas boucler dessus.
                    bool rate = Duree == 0 && temps == 0 && !tailleAjustee; string nom = Index >= 0 ? NomDe(Liste[Index]) : "";
                    if (rate && (R.Boucle == 2 || Liste.Count == 1)) Stop(); else Suivant(true);
                    if (rate) { Dire("Impossible de lire « " + nom + " »"); texteAccueil.Text = message; }
                    return;
                }
                if (e == Etat.Erreur && !erreurVue) { erreurVue = true; texteAccueil.Text = "Impossible de lire « " + NomDe(Index >= 0 ? Liste[Index] : "") + " »"; Reveiller(); }
                bool actif = e == Etat.Lecture || e == Etat.Pause || e == Etat.Tampon || e == Etat.Ouverture;
                bool image = actif && (M.AImage || (n - debutLecture).TotalSeconds < 1.5);
                if (image != (surface.Visibility == Visibility.Visible)) { surface.Visibility = image ? Visibility.Visible : Visibility.Hidden; if (!image && actif) texteAccueil.Text = "♪  " + NomDe(Liste[Index]); }
                if (e == Etat.Lecture || e == Etat.Pause)
                {
                    Duree = M.Duree; if (n > figeJusqua) temps = M.Temps;
                    uint l, t; if (!tailleAjustee && M.Taille(out l, out t)) { tailleAjustee = true; AjusterTaille(l, t); }
                }
                if (barre.Montre) barre.Temps(temps, Duree);
            }
            if (etat == Etat.Lecture && (n - eveil).TotalSeconds > 25) { eveil = n; Win.SetThreadExecutionState(3); } // garder l'ecran allume

            if (Topmost) PremierPlan();
            Win.RECT rf; Win.GetWindowRect(h, out rf);
            if (WindowState != WindowState.Minimized && (rf.L != dernierRect.L || rf.T != dernierRect.T || rf.R != dernierRect.R || rf.B != dernierRect.B || Ech != derniereEch || haut.Decale || barre.Decale || panneau.Decale || indicateur.Decale))
            { dernierRect = rf; derniereEch = Ech; Placer(); }

            // Affichage des barres
            Win.POINT p; Win.GetCursorPos(out p);
            IntPtr sous = Win.GetAncestor(Win.WindowFromPoint(p), 2);
            bool dessus = sous == h || sous == barre.H || sous == haut.H || sous == panneau.H;
            if ((p.X != souris.X || p.Y != souris.Y)) { souris = p; if (dessus) activite = n; if ((n - toucher).TotalSeconds > 1) tactile = false; }
            // Apres un toucher, WPF croit la souris toujours posee la ou etait le doigt : on ne s'y fie pas.
            bool surBarre = !tactile && (barre.Montre && barre.Racine.IsMouseOver) || !tactile && (haut.Montre && haut.Racine.IsMouseOver);
            bool menu = MenuOuvert;
            bool montrer = !R.Masquer || etat != Etat.Lecture || surface.Visibility != Visibility.Visible || surBarre || menu || haut.MenuVisible || barre.Progression.Glisse || barre.Son.Glisse
                || (n - activite).TotalSeconds < R.Delai;
            bool msg = n < messageFin;
            string titre = msg ? message : (Index >= 0 && Index < Liste.Count ? NomDe(Liste[Index]) : "36VLCReSkin"); if (haut.Titre.Text != titre) haut.Titre.Text = titre;
            haut.Montrer(PleinEcran ? haut.MenuVisible || msg : montrer || msg);
            if (montrer && !barre.Montre) barre.Temps(temps, Duree);
            barre.Montrer(montrer);
            panneau.Montrer(listeVisible && (montrer || !tactile && panneau.Racine.IsMouseOver));
            bool cacher = !montrer && dessus && IsActive && !panneau.Montre;
            if (cacher != curseurCache) { curseurCache = cacher; if (cacher) Win.SetCursor(IntPtr.Zero); }
            // Rien a montrer et souris ailleurs, ou fenetre reduite : on se reveille moins souvent.
            int rythme = WindowState == WindowState.Minimized || !montrer && !dessus ? 250 : 100;
            if (minuterie.Interval.TotalMilliseconds != rythme) minuterie.Interval = TimeSpan.FromMilliseconds(rythme);
        }
        // Windows retire parfois l'etat « premier plan » quand une autre application prend la main : on le reapplique.
        void PremierPlan()
        {
            foreach (IntPtr x in new[] { h, indicateur.H, haut.H, panneau.H, barre.H })
                if (((Win.GetWindowLongPtr(x, -20).ToInt64() & 8) != 0) != Topmost) Win.SetWindowPos(x, (IntPtr)(Topmost ? -1 : -2), 0, 0, 0, 0, 0x13);
        }
        bool MenuOuvert { get { return (menuOuvert != null && menuOuvert.IsOpen) || haut.Menu.Items.Cast<MenuItem>().Any(m => m.IsSubmenuOpen); } }
        void Reveiller() { activite = DateTime.UtcNow; }
        public void Dire(string s) { message = s; messageFin = DateTime.UtcNow.AddSeconds(1.8); }

        void AjusterTaille(uint l, uint t)
        {
            if (Pilule) return;
            var z = Win.Moniteur(h).Travail; double k = Ech, lm = (z.R - z.L) / k, hm = (z.B - z.T) / k;
            double nl = Width, nh = nl * t / l;
            if (nh > hm * 0.9) { nh = hm * 0.9; nl = nh * l / t; }
            nl = Math.Max(MinWidth, Math.Min(lm, nl)); nh = Math.Max(MinHeight, nh);
            Left = Math.Max(z.L / k, Math.Min(z.R / k - nl, Left + (Width - nl) / 2)); Top = Math.Max(z.T / k, Math.Min(z.B / k - nh, Top + (Height - nh) / 2));
            Width = nl; Height = nh;
        }

        // Reglages que VLC oublie a chaque nouveau media.
        void Appliquer()
        {
            M.Volume(R.Volume); M.Muet(muet); if (VitesseActuelle != 1) M.Vitesse(VitesseActuelle);
            M.DecalageAudio(DecalAudio); M.DecalageSousTitres(DecalSous); if (Egal != null) M.Egaliseur(Egal);
            if (FormatActuel != null) M.Format(FormatActuel); if (CadreActuel != null) M.Recadrer(CadreActuel);
            ReglerImage();
        }
        public void ReglerImage() { bool a = Contraste != 1 || Lumiere != 1 || Saturation != 1; M.Image(a, Contraste, Lumiere, Saturation); }

        // ---------- Liste et lecture ----------
        public static string NomDe(string f)
        {
            if (f.Contains("://")) return f;
            try { return System.IO.Path.GetFileNameWithoutExtension(f); } catch (Exception) { return f; }
        }
        public static string Heure(long ms, long total)
        {
            var t = TimeSpan.FromMilliseconds(ms);
            return total >= 3600000 ? string.Format("{0}:{1:00}:{2:00}", (int)t.TotalHours, t.Minutes, t.Seconds) : string.Format("{0:00}:{1:00}", t.Minutes, t.Seconds);
        }
        static readonly HashSet<string> medias = new HashSet<string>((".mkv .mp4 .avi .mov .wmv .webm .m4v .mpg .mpeg .ts .m2ts .mts .vob .ogv .flv .3gp .divx .asf .rmvb .iso " +
            ".mp3 .flac .wav .ogg .opus .m4a .aac .wma .ac3 .dts .mka .aiff .ape").Split(' '), StringComparer.OrdinalIgnoreCase);
        static readonly HashSet<string> sousTitres = new HashSet<string>(".srt .ass .ssa .sub .vtt .idx .sup".Split(' '), StringComparer.OrdinalIgnoreCase);

        // Flux courants seulement : VLC connait aussi des adresses qui filment l'ecran ou la webcam (screen://, dshow://).
        static readonly string[] protocoles = { "http", "https", "rtsp", "rtmp", "rtmps", "rtp", "udp", "mms", "mmsh", "ftp", "ftps", "sftp" };
        public static bool AdresseValide(string a) { int i = a.IndexOf("://", StringComparison.Ordinal); return i > 0 && protocoles.Contains(a.Substring(0, i).ToLowerInvariant()); }
        [DllImport("shlwapi", CharSet = CharSet.Unicode)] static extern int StrCmpLogicalW(string a, string b); // E2 avant E10, comme l'Explorateur
        // ---- Videos ouvertes depuis Windows : elles arrivent une par une, dans le desordre, de plusieurs programmes.
        void Relever()
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                if (fermeture) return; var l = Instance.Prendre(); if (l.Count == 0) return;
                if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal; Activate(); Recevoir(l);
            }));
        }
        void Recevoir(IEnumerable<string> entrees)
        {
            var n = DateTime.UtcNow; bool ajoute = false;
            foreach (string e in entrees)
            {
                if (e.Contains("://") || Directory.Exists(e) || sousTitres.Contains(System.IO.Path.GetExtension(e)))
                {
                    // VLC charge seul les sous-titres qui portent le nom de la video.
                    if (sousTitres.Contains(System.IO.Path.GetExtension(e)) && (Index < 0 || ajoute || attente.IsEnabled)) continue;
                    Ajouter(new[] { e }, true); continue;
                }
                if (!File.Exists(e)) { Dire("Fichier introuvable"); continue; }
                if ((n - lotDernier).TotalSeconds > 1.5) { lotDebut = Liste.Count; lotJoue = -1; lotArrive = n; }
                lotDernier = n; ajoute = true;
                int i = lotDebut; while (i < Liste.Count && StrCmpLogicalW(Liste[i], e) <= 0) i++;
                Liste.Insert(i, e); if (Index >= i) Index++; if (lotJoue >= i) lotJoue++;
                for (int k = 0; k < dejaLus.Count; k++) if (dejaLus[k] >= i) dejaLus[k]++;
            }
            if (!ajoute) return;
            // On laisse arriver les suivantes un court instant, sans faire attendre plus d'une seconde.
            if (!attente.IsEnabled || (n - lotArrive).TotalMilliseconds < 750) { attente.Stop(); attente.Start(); }
        }
        void LireLot()
        {
            attente.Stop(); if (fermeture || lotDebut >= Liste.Count) return;
            // Une video placee avant celle qui vient de demarrer est arrivee en retard : c'est elle la premiere.
            bool retard = lotJoue > lotDebut && Index == lotJoue && (DateTime.UtcNow - lotLance).TotalSeconds < 3;
            if (lotJoue < 0 || retard) { lotJoue = lotDebut; lotLance = DateTime.UtcNow; Jouer(lotDebut); } else panneau.Remplir();
            int nb = Liste.Count - lotDebut; if (nb > 1) Dire(nb + " vidéos dans la liste de lecture");
        }
        void FinirLot() { attente.Stop(); lotDernier = DateTime.MinValue; }
        public void Ajouter(IEnumerable<string> entrees, bool jouer)
        {
            FinirLot(); int debut = Liste.Count;
            foreach (string f in entrees)
            {
                try
                {
                    if (f.Contains("://")) { if (AdresseValide(f)) Liste.Add(f); else Dire("Adresse non prise en charge"); }
                    else if (Directory.Exists(f)) Liste.AddRange(Directory.GetFiles(f).Where(x => medias.Contains(System.IO.Path.GetExtension(x))).OrderBy(x => x, Comparer<string>.Create(StrCmpLogicalW)));
                    else if (sousTitres.Contains(System.IO.Path.GetExtension(f)) && Index >= 0) { M.AjouterSousTitres(System.IO.Path.GetFullPath(f)); Dire("Sous-titres ajoutés"); }
                    else if (File.Exists(f)) Liste.Add(System.IO.Path.GetFullPath(f));
                }
                catch (Exception x) { Dire(x.Message); }
            }
            if (Liste.Count > debut && jouer) Jouer(debut); else panneau.Remplir();
        }
        public void Deposer(DragEventArgs e)
        {
            var f = e.Data.GetData(DataFormats.FileDrop) as string[]; if (f == null) return;
            e.Handled = true; Ajouter(f, !(listeVisible && panneau.Racine.IsMouseOver && Index >= 0));
        }
        public void Jouer(int i)
        {
            if (i < 0 || i >= Liste.Count) return;
            Index = i; lance = true; tailleAjustee = erreurVue = false; temps = Duree = 0; debutLecture = DateTime.UtcNow;
            if (!dejaLus.Contains(i)) dejaLus.Add(i);
            Title = NomDe(Liste[i]) + " - 36VLCReSkin"; surface.Visibility = Visibility.Visible;
            M.Ouvrir(Liste[i]); panneau.Remplir(); Reveiller();
        }
        public void LecturePause()
        {
            if (Index < 0) { if (Liste.Count > 0) Jouer(0); else OuvrirFichiers(false); return; }
            if (etat == Etat.Lecture) M.Pause(true); else if (etat == Etat.Pause) M.Pause(false); else Jouer(Index);
        }
        public void Stop() { M.Arreter(); temps = Duree = 0; texteAccueil.Text = "Glisse une vidéo ici"; }
        void Suivant(bool auto)
        {
            if (Liste.Count == 0) return;
            if (auto && R.Boucle == 2) { Jouer(Index); return; }
            int n = Index + 1;
            if (R.Aleatoire)
            {
                var reste = Enumerable.Range(0, Liste.Count).Where(i => !dejaLus.Contains(i)).ToList();
                if (reste.Count == 0 && (R.Boucle == 1 || !auto)) { dejaLus.Clear(); reste = Enumerable.Range(0, Liste.Count).Where(i => i != Index || Liste.Count == 1).ToList(); }
                n = reste.Count == 0 ? Liste.Count : reste[hasard.Next(reste.Count)];
            }
            else if (n >= Liste.Count && R.Boucle == 1) n = 0;
            if (n < Liste.Count) Jouer(n);
            else if (auto) { Stop(); if (PleinEcran) BasculerPlein(); }
        }
        void Precedent() { if (temps > 5000 || Index <= 0) Aller(0); else Jouer(Index - 1); }
        public void Retirer(int i)
        {
            FinirLot(); Liste.RemoveAt(i); dejaLus.Clear();
            if (i == Index) { Stop(); Index = -1; Title = "36VLCReSkin"; } else if (i < Index) Index--;
            panneau.Remplir();
        }
        public void ViderListe() { FinirLot(); Stop(); Liste.Clear(); dejaLus.Clear(); Index = -1; Title = "36VLCReSkin"; panneau.Remplir(); }
        public void BasculerListe() { listeVisible = !listeVisible; RafraichirIcones(); Reveiller(); }

        void Aller(long ms)
        {
            if (Duree <= 0) return;
            temps = Math.Max(0, Math.Min(Duree - 500, ms)); figeJusqua = DateTime.UtcNow.AddMilliseconds(500); M.Aller(temps); Reveiller(); barre.Temps(temps, Duree);
        }
        public void Sauter(int s) { Aller(temps + s * 1000); }
        public void Chercher(double v, bool fin)
        {
            if (Duree <= 0) return;
            if (fin || (DateTime.UtcNow - dernierSaut).TotalMilliseconds > 180) { dernierSaut = DateTime.UtcNow; Aller((long)(v * Duree)); }
        }
        public void ChangerVolume(int v, bool dire)
        {
            R.Volume = Math.Max(0, Math.Min(125, v)); if (muet) { muet = false; M.Muet(false); }
            M.Volume(R.Volume); RafraichirIcones(); if (dire) { Dire("Volume " + R.Volume + " %"); Reveiller(); }
        }
        // Molette : volume sur la video, avance / recul sur la barre. Les pavés tactiles envoient des fractions de cran : on cumule.
        int cumulVolume, cumulTemps;
        static int Crans(ref int cumul, int d) { if (cumul != 0 && (cumul > 0) != (d > 0)) cumul = 0; cumul += d; int n = cumul / 120; cumul -= n * 120; return n; }
        public void Molette(int d) { int n = Crans(ref cumulVolume, d); if (n != 0 && pret) ChangerVolume(R.Volume + 5 * n, true); }
        public void MoletteTemps(int d) { int n = Crans(ref cumulTemps, d); if (n != 0) Sauter(10 * n); }
        // WPF ignore la molette au-dessus de la surface de VLC : on la prend a la source.
        bool MoletteBrute(int m, IntPtr w) { if (m != 0x20A) return false; Molette((short)((w.ToInt64() >> 16) & 0xFFFF)); return true; }
        IntPtr MessagesFenetre(IntPtr hw, int m, IntPtr w, IntPtr l, ref bool traite) { if (MoletteBrute(m, w)) traite = true; return IntPtr.Zero; }
        public void ChangerVitesse(double v) { VitesseActuelle = Math.Max(0.25, Math.Min(4, Math.Round(v, 2))); M.Vitesse(VitesseActuelle); Dire("Vitesse " + VitesseActuelle.ToString("0.##") + "×"); }

        public void RafraichirIcones()
        {
            if (barre == null) return;
            bool j = etat == Etat.Lecture;
            barre.Icone("lecture", j ? 0xE769 : 0xE768, false, j ? "Pause (Espace)" : "Lecture (Espace)");
            barre.Icone("plein", PleinEcran ? 0xE73F : 0xE740, false, PleinEcran ? "Quitter le plein écran (Échap)" : "Plein écran (F)");
            barre.Icone("boucle", R.Boucle == 2 ? 0xE8ED : 0xE8EE, R.Boucle > 0, new[] { "Répétition : non", "Répétition : toute la liste", "Répétition : ce fichier" }[R.Boucle]);
            barre.Icone("aleatoire", 0, R.Aleatoire, null); barre.Icone("liste", 0, listeVisible, null); barre.Icone("dessus", 0, Topmost, null);
            barre.Icone("volume", muet || R.Volume == 0 ? 0xE74F : R.Volume < 40 ? 0xE993 : R.Volume < 80 ? 0xE994 : 0xE995, false, muet ? "Rétablir le son (M)" : "Couper le son (M), volume " + R.Volume + " %");
            if (!barre.Son.Glisse) barre.Son.Valeur = R.Volume / 125.0;
        }

        // ---------- Commandes ----------
        public void Commande(string id, FrameworkElement b)
        {
            switch (id)
            {
                case "lecture": LecturePause(); break;
                case "precedent": Precedent(); break;
                case "stop": Stop(); break;
                case "suivant": Suivant(false); break;
                case "plein": BasculerPlein(); break;
                case "etendus": new ReglagesEtendus(this).Show(); break;
                case "liste": BasculerListe(); break;
                case "boucle": R.Boucle = (R.Boucle + 1) % 3; RafraichirIcones(); Dire(new[] { "Répétition désactivée", "Répéter la liste", "Répéter ce fichier" }[R.Boucle]); break;
                case "aleatoire": R.Aleatoire = !R.Aleatoire; dejaLus.Clear(); if (Index >= 0) dejaLus.Add(Index); RafraichirIcones(); Dire(R.Aleatoire ? "Lecture aléatoire" : "Lecture dans l'ordre"); break;
                case "chap-": case "chap+": if (!M.Occupe && M.NbChapitres > 1) M.Chapitre(id == "chap+" ? 1 : -1); else Dire("Cette vidéo n'a pas de chapitres"); break;
                case "volume": case "muet": muet = !muet; M.Muet(muet); RafraichirIcones(); Dire(muet ? "Son coupé" : "Son rétabli"); break;
                case "ouvrir": OuvrirFichiers(false); break;
                case "recul": Sauter(-10); break;
                case "avance": Sauter(10); break;
                case "image": M.ImageSuivante(); break;
                case "audio": MenuDe(b, Menus.PistesAudio); break;
                case "soustitres": MenuDe(b, Menus.PistesSous); break;
                case "vitesse": MenuDe(b, Menus.Vitesses); break;
                case "capture":
                    if (surface.Visibility != Visibility.Visible) break;
                    string f = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "36VLCReSkin-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png");
                    M.Capture(f); Dire("Capture enregistrée dans Images"); break;
                case "dessus": Topmost = !Topmost; PremierPlan(); RafraichirIcones(); Dire(Topmost ? "Toujours au premier plan" : "Premier plan désactivé"); break;
                case "formats": new FormatsParDefaut(this, false).ShowDialog(); break;
                case "parametres": new Parametres(this).ShowDialog(); break;
            }
        }
        void MenuDe(FrameworkElement b, Action<Fenetre, ItemsControl> remplir)
        {
            var m = new ContextMenu { PlacementTarget = b, Placement = System.Windows.Controls.Primitives.PlacementMode.Top }; remplir(this, m); Ouvrir(m);
        }
        public void MenuContextuel()
        {
            var m = new ContextMenu();
            foreach (string n in Menus.Noms) { var i = new MenuItem { Header = n }; Menus.Remplir(this, n, i); m.Items.Add(i); }
            m.PlacementTarget = racine; m.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint; Ouvrir(m);
        }
        void Ouvrir(ContextMenu m) { if (menuOuvert != null) menuOuvert.IsOpen = false; menuOuvert = m; m.IsOpen = true; }
        public void AppliquerReglages() { barre.Construire(Pilule); barre.Temps(temps, Duree); panneau.Remplir(); Placer(); RafraichirIcones(); Reveiller(); R.Enregistrer(); }

        public void OuvrirFichiers(bool ajouter)
        {
            var d = new Microsoft.Win32.OpenFileDialog { Multiselect = true, Title = ajouter ? "Ajouter à la liste" : "Ouvrir", Filter = "Vidéos et musiques|" + string.Join(";", medias.Select(x => "*" + x)) + "|Tous les fichiers|*.*" };
            if (d.ShowDialog(this) == true) Ajouter(d.FileNames, !ajouter || Index < 0);
        }
        public void OuvrirDossier()
        {
            using (var d = new System.Windows.Forms.FolderBrowserDialog { Description = "Dossier à lire" })
                if (d.ShowDialog(new Poignee(h)) == System.Windows.Forms.DialogResult.OK) Ajouter(new[] { d.SelectedPath }, true);
        }
        class Poignee : System.Windows.Forms.IWin32Window { readonly IntPtr x; public Poignee(IntPtr p) { x = p; } public IntPtr Handle { get { return x; } } }
        public void OuvrirAdresse()
        {
            string u = Dialogue.Demander(this, "Ouvrir une adresse", "Adresse du flux ou de la vidéo"); if (u == null) return;
            u = u.Trim(); if (AdresseValide(u)) Ajouter(new[] { u }, true); else if (u != "") Dire("Adresse non prise en charge");
        }
        public void OuvrirSousTitres()
        {
            var d = new Microsoft.Win32.OpenFileDialog { Title = "Ajouter des sous-titres", Filter = "Sous-titres|" + string.Join(";", sousTitres.Select(x => "*" + x)) + "|Tous les fichiers|*.*" };
            if (d.ShowDialog(this) == true) { M.AjouterSousTitres(d.FileName); Dire("Sous-titres ajoutés"); }
        }

        // ---------- Clavier ----------
        void MenuAlt(bool v) { haut.MenuVisible = v; if (!v) foreach (MenuItem m in haut.Menu.Items) m.IsSubmenuOpen = false; Placer(); Reveiller(); }
        void Touche(object s, KeyEventArgs e)
        {
            if (!pret) return;
            Key k = e.Key == Key.System ? e.SystemKey : e.Key;
            if (k == Key.LeftAlt) { if (!e.IsRepeat) altSeul = Keyboard.Modifiers == ModifierKeys.Alt; e.Handled = true; return; }
            altSeul = false;
            bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
            if ((Keyboard.Modifiers & ModifierKeys.Alt) != 0) return;
            e.Handled = true;
            if (ctrl)
                switch (k)
                {
                    case Key.O: OuvrirFichiers(false); return;
                    case Key.F: OuvrirDossier(); return;
                    case Key.N: OuvrirAdresse(); return;
                    case Key.L: BasculerListe(); return;
                    case Key.E: Commande("etendus", null); return;
                    case Key.P: Commande("parametres", null); return;
                    case Key.T: Commande("dessus", null); return;
                    case Key.Q: Close(); return;
                    case Key.Up: ChangerVolume(R.Volume + 5, true); return;
                    case Key.Down: ChangerVolume(R.Volume - 5, true); return;
                    case Key.Left: Sauter(-60); return;
                    case Key.Right: Sauter(60); return;
                    default: e.Handled = false; return;
                }
            switch (k)
            {
                case Key.Space: case Key.MediaPlayPause: if (!e.IsRepeat) LecturePause(); break;
                case Key.S: case Key.MediaStop: Stop(); break;
                case Key.N: case Key.MediaNextTrack: Suivant(false); break;
                case Key.P: case Key.MediaPreviousTrack: Precedent(); break;
                case Key.F: case Key.F11: if (!e.IsRepeat) BasculerPlein(); break;
                case Key.Escape: if (haut.MenuVisible) MenuAlt(false); else if (PleinEcran) BasculerPlein(); break;
                case Key.M: Commande("muet", null); break;
                case Key.L: Commande("boucle", null); break;
                case Key.R: Commande("aleatoire", null); break;
                case Key.E: Commande("image", null); break;
                case Key.V: Alterner(false); break;
                case Key.B: Alterner(true); break;
                case Key.PageUp: Commande("chap-", null); break;
                case Key.PageDown: Commande("chap+", null); break;
                case Key.Left: Sauter(-10); break;
                case Key.Right: Sauter(10); break;
                case Key.Up: ChangerVolume(R.Volume + 5, true); break;
                case Key.Down: ChangerVolume(R.Volume - 5, true); break;
                case Key.Add: case Key.OemPlus: ChangerVitesse(VitesseActuelle + 0.1); break;
                case Key.Subtract: case Key.OemMinus: ChangerVitesse(VitesseActuelle - 0.1); break;
                default: e.Handled = false; break;
            }
        }
        void ToucheLevee(object s, KeyEventArgs e)
        {
            Key k = e.Key == Key.System ? e.SystemKey : e.Key;
            if (k != Key.LeftAlt || !pret) return;
            e.Handled = true; if (altSeul) MenuAlt(!haut.MenuVisible); altSeul = false;
        }
        void Alterner(bool audio) { Alterner(audio, Dire); }
        void Alterner(bool audio, Action<string> dire)
        {
            if (M.Occupe) return;
            var l = audio ? M.PistesAudio() : M.PistesSousTitres(); if (audio) l.RemoveAll(x => x.Id < 0); if (l.Count == 0) { dire(audio ? "Aucune piste audio" : "Aucun sous-titre"); return; }
            int a = audio ? M.PisteAudioActuelle : M.PisteSousTitresActuelle, i = l.FindIndex(x => x.Id == a); var p = l[(i + 1) % l.Count];
            if (audio) M.PisteAudio(p.Id); else M.PisteSousTitres(p.Id);
            dire((audio ? "Audio : " : "Sous-titres : ") + p.Nom);
        }

        // ---------- Gestes tactiles (voir Tactile.cs) ----------
        DateTime toucher = DateTime.MinValue, dernierGeste; bool tactile, rempli; IntPtr moniteurGeste;
        public double Echelle { get { return Ech; } }
        public long Position { get { return temps; } }
        public bool EnLecture { get { return etat == Etat.Lecture; } }
        public Rect ZoneVideo { get { Win.RECT z; return Zone(out z) ? new Rect(z.L, z.T, Math.Max(1, z.R - z.L), Math.Max(1, z.B - z.T)) : new Rect(0, 0, 1, 1); } }
        public void Touche() { tactile = true; toucher = DateTime.UtcNow; if (!IsActive) Activate(); if (barre.Montre) Reveiller(); }
        public void Bulle(int g, string t, string d, double niveau, bool rester) { indicateur.Dire(g, t, d, niveau, rester); }
        public void FinBulle() { indicateur.Finir(); }
        // Au centre : lecture / pause (renvoie vrai). Sur les cotes : affiche ou masque la barre.
        public bool TapSimple(bool centre)
        {
            if (menuOuvert != null && menuOuvert.IsOpen) { menuOuvert.IsOpen = false; return false; }
            if (haut.MenuVisible) { MenuAlt(false); return false; }
            if (centre && R.ClicPause && (etat == Etat.Lecture || etat == Etat.Pause)) { bool p = etat == Etat.Lecture; LecturePause(); Bulle(p ? 0xE769 : 0xE768, p ? "Pause" : "Lecture", null, -1, false); Reveiller(); return true; }
            if (barre.Montre && etat == Etat.Lecture) activite = DateTime.MinValue; else Reveiller();
            return false;
        }
        // Toute la largeur = 2 minutes (moins si la video est courte).
        public void GesteAvance(double depart, double part, bool fin)
        {
            double t = Math.Max(0, Math.Min(Duree - 500, depart + part * Math.Min(120000, Duree))); long e = (long)(t - depart);
            Bulle(e >= 0 ? 0xEB9D : 0xEB9E, Heure((long)t, Duree), (e < 0 ? "−" : "+") + Heure(Math.Abs(e), 0), t / Duree, true);
            if (fin || (DateTime.UtcNow - dernierGeste).TotalMilliseconds > 250) { dernierGeste = DateTime.UtcNow; Aller((long)t); }
        }
        public void GesteVolume(double v)
        {
            int n = (int)Math.Max(0, Math.Min(125, v)); if (n != R.Volume || muet) ChangerVolume(n, false);
            Bulle(n == 0 ? 0xE74F : 0xE995, "Volume " + n + " %", null, n / 125.0, true);
        }
        public void PreparerLuminosite() { moniteurGeste = Win.MonitorFromWindow(h, 2); Ecran.Sonder(moniteurGeste); }
        // Ecran reglable : 0..1. Sinon, luminosite de l'image : 0,2..1,6 ramene a 0..1.
        bool lumiereEcran;
        public double LuminositeActuelle() { double v = Ecran.Lire(moniteurGeste); lumiereEcran = v >= 0; return lumiereEcran ? v : (Lumiere - 0.2) / 1.4; }
        public void GesteLuminosite(double v)
        {
            v = Math.Max(0, Math.Min(1, v));
            if (lumiereEcran) Ecran.Regler(moniteurGeste, v);
            else { Lumiere = Math.Round(0.2 + v * 1.4, 2); if (Math.Abs(Lumiere - 1) < 0.03) Lumiere = 1; ReglerImage(); }
            Bulle(0xE706, "Luminosité " + Math.Round(lumiereEcran ? v * 100 : Lumiere * 100) + " %", lumiereEcran ? "de l'écran" : "de l'image", v, true);
        }
        public void VitesseTemporaire(bool v) { M.Vitesse(v ? 2 : VitesseActuelle); }
        public void PisteSuivante(bool audio) { Alterner(audio, s => Bulle(audio ? 0xE8D6 : 0xED1E, s, null, -1, false)); }
        public void Recadrer(string r) { rempli = false; CadreActuel = r; M.Recadrer(r); }
        public void Remplir(bool v) { Remplir(v, true); }
        void Remplir(bool v, bool dire)
        {
            rempli = v; var z = ZoneVideo; CadreActuel = v ? (int)z.Width + ":" + (int)z.Height : null; M.Recadrer(CadreActuel);
            if (dire) Bulle(v ? 0xE740 : 0xE73F, v ? "Image agrandie" : "Image entière", null, -1, false);
        }

        // ---------- Souris sur la video ----------
        IntPtr MessagesSurface(IntPtr hw, int m, IntPtr w, IntPtr l, ref bool traite)
        {
            if (MoletteBrute(m, w)) { traite = true; return IntPtr.Zero; }
            if (gestes != null && gestes.Message(m, w, l)) { traite = true; return IntPtr.Zero; }
            switch (m)
            {
                case 0x84: if (AuBord(l)) { traite = true; return (IntPtr)(-1); } break;
                case 0x20: if (curseurCache) { Win.SetCursor(IntPtr.Zero); traite = true; return (IntPtr)1; } break;
                case 0x201:
                    if (menuOuvert != null && menuOuvert.IsOpen) { menuOuvert.IsOpen = false; break; }
                    if (haut.MenuVisible) { MenuAlt(false); break; }
                    if (!IsActive) Activate();
                    Focus(); enfonce = true; pauseParClic = false; clicDebut = Pos(l); break;
                case 0x200:
                    if (enfonce && (w.ToInt64() & 1) != 0 && !PleinEcran && (Pos(l) - clicDebut).Length > 5) { enfonce = false; Saisir(); } break;
                case 0x202: if (enfonce) { enfonce = false; clic.Stop(); clic.Start(); } break;
                case 0x203: enfonce = false; if (pauseParClic) { pauseParClic = false; LecturePause(); } BasculerPlein(); break; // double-clic lent : annule la pause du premier clic
                case 0x205: MenuContextuel(); break;
            }
            return IntPtr.Zero;
        }
        static Point Pos(IntPtr l) { int v = unchecked((int)l.ToInt64()); return new Point((short)(v & 0xFFFF), (short)((v >> 16) & 0xFFFF)); }

        void Fermer(object s, System.ComponentModel.CancelEventArgs e)
        {
            if (arretFini) return;
            e.Cancel = true; if (fermeture) return; fermeture = true; Instance.Fermer();
            if (pret && !Pilule) { R.Largeur = Width; R.Hauteur = Height; }
            R.Enregistrer(); minuterie.Stop(); clic.Stop(); foreach (Window w in OwnedWindows.Cast<Window>().ToList()) w.Hide(); Hide();
            Action fin = delegate { if (arretFini) return; arretFini = true; Application.Current.Shutdown(); };
            M.Arreter(); M.Faire(delegate { Dispatcher.BeginInvoke(fin); });
            var secours = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) }; secours.Tick += delegate { Environment.Exit(0); }; secours.Start();
        }
    }
}
