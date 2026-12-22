// Calques translucides poses au-dessus de la video.
// Ce sont de vraies fenetres : rien ne peut etre dessine directement par-dessus la surface de VLC.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace ReSkin36
{
    static class Win
    {
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential)] public struct MONITORINFO { public int Taille; public RECT Ecran, Travail; public uint F; }
        [StructLayout(LayoutKind.Sequential)] public struct PLACEMENT { public int Taille, Drapeaux, Montrer; public POINT Min, Max; public RECT Normal; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct WNDCLASS { public uint style; public IntPtr proc; public int a, b; public IntPtr inst, icone, curseur, fond; public string menu, nom; }
        [DllImport("user32")] public static extern bool GetCursorPos(out POINT p);
        [DllImport("user32")] public static extern IntPtr WindowFromPoint(POINT p);
        [DllImport("user32")] public static extern IntPtr GetAncestor(IntPtr h, uint f);
        [DllImport("user32")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32")] public static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int l, int t, uint f);
        [DllImport("user32", EntryPoint = "GetWindowLongPtrW")] public static extern IntPtr GetWindowLongPtr(IntPtr h, int i);
        [DllImport("user32", EntryPoint = "SetWindowLongPtrW")] public static extern IntPtr SetWindowLongPtr(IntPtr h, int i, IntPtr v);
        [DllImport("user32")] public static extern bool ReleaseCapture();
        [DllImport("user32")] public static extern bool ShowWindow(IntPtr h, int c);
        [DllImport("kernel32", CharSet = CharSet.Unicode, EntryPoint = "SetDllDirectoryW")] public static extern bool SetDllDirectory(string d);
        [DllImport("user32", EntryPoint = "SendMessageW")] public static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
        [DllImport("user32")] public static extern IntPtr MonitorFromWindow(IntPtr h, uint f);
        [DllImport("user32", EntryPoint = "GetMonitorInfoW")] public static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO i);
        [DllImport("user32")] public static extern bool GetWindowPlacement(IntPtr h, ref PLACEMENT p);
        [DllImport("user32")] public static extern bool SetWindowPlacement(IntPtr h, ref PLACEMENT p);
        [DllImport("user32")] public static extern IntPtr SetCursor(IntPtr c);
        [DllImport("user32")] public static extern uint GetDoubleClickTime();
        [DllImport("user32", CharSet = CharSet.Unicode, EntryPoint = "RegisterClassW")] public static extern ushort RegisterClass(ref WNDCLASS c);
        [DllImport("user32", CharSet = CharSet.Unicode, EntryPoint = "CreateWindowExW")] public static extern IntPtr CreateWindowEx(uint ex, string c, string n, uint s, int x, int y, int l, int h, IntPtr p, IntPtr m, IntPtr i, IntPtr z);
        [DllImport("user32")] public static extern bool DestroyWindow(IntPtr h);
        [DllImport("user32", CharSet = CharSet.Unicode, EntryPoint = "LoadCursorW")] public static extern IntPtr LoadCursor(IntPtr i, IntPtr n);
        [DllImport("gdi32")] public static extern IntPtr GetStockObject(int i);
        [DllImport("kernel32", CharSet = CharSet.Unicode, EntryPoint = "GetModuleHandleW")] public static extern IntPtr GetModuleHandle(string n);
        [DllImport("kernel32", CharSet = CharSet.Unicode, EntryPoint = "GetModuleHandleW")] public static extern IntPtr Module(string n);
        [DllImport("kernel32")] public static extern IntPtr GetProcAddress(IntPtr m, [MarshalAs(UnmanagedType.LPStr)] string n);
        [DllImport("kernel32")] public static extern uint SetThreadExecutionState(uint f);
        [DllImport("dwmapi")] public static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int t);

        public static MONITORINFO Moniteur(IntPtr h)
        {
            var i = new MONITORINFO(); i.Taille = Marshal.SizeOf(typeof(MONITORINFO));
            GetMonitorInfo(MonitorFromWindow(h, 2), ref i); return i;
        }
    }

    // Surface noire dans laquelle VLC dessine.
    public class Surface : HwndHost
    {
        static bool classe;
        public IntPtr Hwnd;
        protected override HandleRef BuildWindowCore(HandleRef parent)
        {
            if (!classe)
            {
                var c = new Win.WNDCLASS();
                c.style = 8; // CS_DBLCLKS
                c.proc = Win.GetProcAddress(Win.Module("user32.dll"), "DefWindowProcW");
                c.inst = Win.GetModuleHandle(null); c.curseur = Win.LoadCursor(IntPtr.Zero, (IntPtr)32512);
                c.fond = Win.GetStockObject(4); c.nom = "ReSkin36Surface";
                Win.RegisterClass(ref c); classe = true;
            }
            Hwnd = Win.CreateWindowEx(0, "ReSkin36Surface", "", 0x42000000, 0, 0, 10, 10, parent.Handle, IntPtr.Zero, Win.GetModuleHandle(null), IntPtr.Zero);
            return new HandleRef(this, Hwnd);
        }
        protected override void DestroyWindowCore(HandleRef h) { Win.DestroyWindow(h.Handle); }
    }

    public class Calque : Window
    {
        protected readonly Fenetre F;
        public IntPtr H;
        public bool Montre;
        public readonly Grid Racine = new Grid();
        public Calque(Fenetre f)
        {
            F = f; Owner = f;
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
            ShowInTaskbar = false; ShowActivated = false; ResizeMode = ResizeMode.NoResize; Focusable = false;
            Foreground = Brushes.White; FontFamily = new FontFamily("Segoe UI"); FontSize = 13;
            Title = "36VLCReSkin"; UseLayoutRounding = true; AllowDrop = true;
            Racine.Opacity = 0; Racine.IsHitTestVisible = false; Content = Racine;
            Left = -5000; Top = -5000; Width = 100; Height = 100;
            Drop += delegate(object s, DragEventArgs e) { F.Deposer(e); };
            PreviewStylusDown += delegate { F.Touche(); }; PreviewStylusMove += delegate { F.Touche(); };
            MouseWheel += delegate(object s, MouseWheelEventArgs e) { if (!e.Handled) Defiler(e.Delta); };
            MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e) { if (!e.Handled) { e.Handled = true; F.MenuContextuel(); } };
        }
        protected virtual void Defiler(int d) { F.Molette(d); }
        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            H = new WindowInteropHelper(this).Handle;
            long ex = Win.GetWindowLongPtr(H, -20).ToInt64();
            Win.SetWindowLongPtr(H, -20, (IntPtr)(ex | 0x08000000 | 0x80)); // NOACTIVATE | TOOLWINDOW : le clavier reste a la fenetre principale
            HwndSource.FromHwnd(H).AddHook(Messages);
        }
        IntPtr Messages(IntPtr h, int m, IntPtr w, IntPtr l, ref bool traite)
        {
            if (m == 0x84 && F.AuBord(l)) { traite = true; return (IntPtr)(-1); }      // bords : laisser redimensionner
            if (m == 0x21) { if (!F.IsActive) F.Activate(); traite = true; return (IntPtr)3; }
            return IntPtr.Zero;
        }
        Win.RECT voulu;
        public void Placer(int x, int y, int l, int h)
        {
            l = Math.Max(1, l); h = Math.Max(1, h); voulu = new Win.RECT { L = x, T = y, R = x + l, B = y + h };
            if (H != IntPtr.Zero) Win.SetWindowPos(H, IntPtr.Zero, x, y, l, h, 0x14);
        }
        // En changeant d'ecran, Windows redimensionne chaque calque apres coup selon l'echelle : a detecter pour recaler.
        public bool Decale { get { Win.RECT r; Win.GetWindowRect(H, out r); return r.L != voulu.L || r.T != voulu.T || r.R != voulu.R || r.B != voulu.B; } }
        public virtual void Montrer(bool v)
        {
            if (v == Montre) return;
            Montre = v; Racine.IsHitTestVisible = v;
            if (v) Win.ShowWindow(H, 8); // SW_SHOWNA
            var a = new DoubleAnimation(v ? 1 : 0, TimeSpan.FromMilliseconds(v ? 120 : 220));
            // Une fenetre transparente, meme vide, oblige Windows a recomposer la video : on la retire une fois fondue.
            if (!v) a.Completed += delegate { if (!Montre) Win.ShowWindow(H, 0); };
            Racine.BeginAnimation(OpacityProperty, a);
        }
        protected static Brush B(byte a) { var b = new SolidColorBrush(Color.FromArgb(a, 0, 0, 0)); b.Freeze(); return b; }
        protected static Brush Degrade(byte haut, byte bas)
        {
            var b = new LinearGradientBrush(Color.FromArgb(haut, 0, 0, 0), Color.FromArgb(bas, 0, 0, 0), 90); b.Freeze(); return b;
        }
    }

    // Ligne cliquable : progression et volume.
    public class Ligne : FrameworkElement
    {
        double valeur; bool survol; public bool Glisse;
        public Brush Couleur = Brushes.White;
        public double Epaisseur = 3;
        public Action<double, bool> Change;   // valeur, termine
        public Action<double, bool> Survol;   // valeur, dessus
        static readonly Brush fond = new SolidColorBrush(Color.FromArgb(90, 255, 255, 255));
        static readonly Brush zone = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
        public Ligne() { Height = 18; Cursor = Cursors.Hand; }
        public double Valeur { get { return valeur; } set { double v = Math.Max(0, Math.Min(1, value)); if (ActualWidth >= 1 && Math.Abs(v - valeur) * ActualWidth < 0.3 && v != 0) return; valeur = v; InvalidateVisual(); } }
        double Lire(MouseEventArgs e) { return ActualWidth < 1 ? 0 : Math.Max(0, Math.Min(1, e.GetPosition(this).X / ActualWidth)); }
        protected override void OnRender(DrawingContext d)
        {
            double l = ActualWidth, y = ActualHeight / 2, e = survol || Glisse ? Epaisseur + 2 : Epaisseur, x = l * valeur;
            d.DrawRectangle(zone, null, new Rect(0, 0, l, ActualHeight));
            d.DrawRoundedRectangle(fond, null, new Rect(0, y - e / 2, l, e), e / 2, e / 2);
            if (x > 0) d.DrawRoundedRectangle(Couleur, null, new Rect(0, y - e / 2, x, e), e / 2, e / 2);
            double r = survol || Glisse ? 7 : 5.5;
            d.DrawEllipse(Couleur, null, new Point(Math.Max(r, Math.Min(l - r, x)), y), r, r);
        }
        protected override void OnMouseEnter(MouseEventArgs e) { survol = true; InvalidateVisual(); }
        protected override void OnMouseLeave(MouseEventArgs e) { survol = false; InvalidateVisual(); if (Survol != null) Survol(0, false); }
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { e.Handled = true; Glisse = true; CaptureMouse(); valeur = Lire(e); InvalidateVisual(); if (Change != null) Change(valeur, false); }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            double v = Lire(e);
            if (Survol != null) Survol(v, true);
            if (Glisse) { valeur = v; InvalidateVisual(); if (Change != null) Change(v, false); }
        }
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { if (!Glisse) return; e.Handled = true; Glisse = false; ReleaseMouseCapture(); if (Change != null) Change(valeur, true); if (e.StylusDevice != null) { survol = false; InvalidateVisual(); if (Survol != null) Survol(0, false); } } // doigt leve : plus de bulle
        protected override void OnLostMouseCapture(MouseEventArgs e) { Glisse = false; InvalidateVisual(); }
    }

    // Titre, boutons de fenetre et menu (touche Alt).
    public class Haut : Calque
    {
        public const double HTitre = 36;
        public readonly TextBlock Titre = new TextBlock();
        readonly Border fondTitre; readonly Viewbox zoneMenu;
        readonly Button max;
        public readonly Menu Menu = new Menu();
        public Haut(Fenetre f) : base(f)
        {
            var pile = new StackPanel(); Racine.Children.Add(pile);
            var g = new DockPanel { Height = HTitre, LastChildFill = true };
            var bts = new StackPanel { Orientation = Orientation.Horizontal }; DockPanel.SetDock(bts, Dock.Right);
            bts.Children.Add(Bouton(0xE921, "Réduire", delegate { F.WindowState = WindowState.Minimized; }));
            max = Bouton(0xE922, "Agrandir", delegate { F.Agrandir(); }); bts.Children.Add(max);
            bts.Children.Add(Bouton(0xE8BB, "Fermer", delegate { F.Close(); }));
            g.Children.Add(bts);
            // Menu (Alt) a droite, avant les boutons : il prend la place du titre, et retrecit si la fenetre est etroite.
            zoneMenu = new Viewbox { Child = Menu, StretchDirection = StretchDirection.DownOnly, Margin = new Thickness(0, 0, 8, 0), Visibility = Visibility.Collapsed };
            DockPanel.SetDock(zoneMenu, Dock.Right); g.Children.Add(zoneMenu);
            Titre.VerticalAlignment = VerticalAlignment.Center; Titre.Margin = new Thickness(14, 0, 14, 0); Titre.TextTrimming = TextTrimming.CharacterEllipsis;
            g.Children.Add(Titre);
            fondTitre = new Border { Background = Degrade(170, 70), Child = g };
            fondTitre.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ClickCount == 2) F.Agrandir(); else F.Saisir();
            };
            pile.Children.Add(fondTitre);
            Menu.Background = Brushes.Transparent; Menu.Foreground = Brushes.White;
            foreach (string n in Menus.Noms)
            {
                string nom = n; var m = new MenuItem { Header = nom, Focusable = false };
                m.Items.Add(new MenuItem());
                m.SubmenuOpened += delegate(object s, RoutedEventArgs e) { if (e.OriginalSource == m) { m.Items.Clear(); Menus.Remplir(F, nom, m); } };
                Menu.Items.Add(m);
            }
        }
        Button Bouton(int g, string nom, RoutedEventHandler clic)
        {
            var b = new Button { Style = (Style)Application.Current.FindResource("BoutonTitre"), Content = ((char)g).ToString(), ToolTip = nom }; b.Click += clic; return b;
        }
        public bool MenuVisible { get { return zoneMenu.Visibility == Visibility.Visible; } set { zoneMenu.Visibility = value ? Visibility.Visible : Visibility.Collapsed; } }
        public double Hauteur { get { return HTitre; } }
        public void Coins(bool arrondi, bool agrandie)
        {
            fondTitre.CornerRadius = arrondi ? new CornerRadius(8, 8, 0, 0) : new CornerRadius(0);
            max.Content = ((char)(agrandie ? 0xE923 : 0xE922)).ToString(); max.ToolTip = agrandie ? "Restaurer" : "Agrandir";
        }
    }

    // Barre de controle : A (fondue, en fenetre) ou B (flottante, agrandie / plein ecran).
    public class Barre : Calque
    {
        public const double Hauteur = 104;
        public bool Flottante;
        public readonly Ligne Progression = new Ligne(), Son = new Ligne { Width = 76 };
        readonly Border corps = new Border();
        readonly TextBlock bulle = new TextBlock(), temps = new TextBlock(), duree = new TextBlock();
        readonly Border fondBulle;
        readonly StackPanel gauche = new StackPanel { Orientation = Orientation.Horizontal }, droite = new StackPanel { Orientation = Orientation.Horizontal };
        readonly DockPanel rangee = new DockPanel { LastChildFill = false, Height = 36 }, ligneHaut = new DockPanel { Height = 18 };
        readonly Dictionary<string, Button> boutons = new Dictionary<string, Button>();
        Win.POINT debutSouris; bool deplace; double debutX, debutY;

        public Barre(Fenetre f) : base(f)
        {
            Racine.RowDefinitions.Add(new RowDefinition { Height = new GridLength(26) });
            Racine.RowDefinitions.Add(new RowDefinition());
            fondBulle = new Border { Background = B(200), CornerRadius = new CornerRadius(4), Padding = new Thickness(6, 1, 6, 2), Child = bulle, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Visibility = Visibility.Hidden, IsHitTestVisible = false };
            Racine.Children.Add(corps); Racine.Children.Add(fondBulle);
            Grid.SetRow(corps, 1);
            temps.VerticalAlignment = duree.VerticalAlignment = VerticalAlignment.Center;
            var pile = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom }; corps.Child = pile;
            pile.Children.Add(ligneHaut); pile.Children.Add(rangee);
            DockPanel.SetDock(droite, Dock.Right); rangee.Children.Add(droite); rangee.Children.Add(gauche);
            Progression.Change = delegate(double v, bool fin) { F.Chercher(v, fin); };
            Progression.Survol = delegate(double v, bool dessus)
            {
                fondBulle.Visibility = dessus && F.Duree > 0 ? Visibility.Visible : Visibility.Hidden;
                if (!dessus) return;
                bulle.Text = Fenetre.Heure((long)(v * F.Duree), F.Duree);
                fondBulle.Measure(new Size(200, 40));
                double x = Progression.TranslatePoint(new Point(v * Progression.ActualWidth, 0), Racine).X - fondBulle.DesiredSize.Width / 2;
                fondBulle.Margin = new Thickness(Math.Max(2, Math.Min(ActualWidth - fondBulle.DesiredSize.Width - 2, x)), 0, 0, 0);
            };
            Son.Change = delegate(double v, bool fin) { F.ChangerVolume((int)Math.Round(v * 125), false); };
            corps.MouseLeftButtonDown += Prendre; corps.MouseMove += Bouger;
            corps.MouseLeftButtonUp += delegate { if (deplace) { deplace = false; corps.ReleaseMouseCapture(); F.R.Enregistrer(); } };
            corps.LostMouseCapture += delegate { deplace = false; };
        }

        // Sur la barre : avance / recul, sauf au-dessus du volume.
        protected override void Defiler(int d) { if (droite.IsMouseOver) F.Molette(d); else F.MoletteTemps(d); }

        // Au doigt, le curseur de Windows ne suit pas toujours : on prend la position du doigt.
        Win.POINT Pointeur(MouseEventArgs e)
        {
            Win.POINT p; Win.GetCursorPos(out p);
            if (e.StylusDevice != null) { var q = corps.PointToScreen(e.GetPosition(corps)); p.X = (int)q.X; p.Y = (int)q.Y; }
            return p;
        }
        void Prendre(object s, MouseButtonEventArgs e)
        {
            if (!Flottante) return;
            debutSouris = Pointeur(e); debutX = F.R.BarreX; debutY = F.R.BarreY; deplace = true; corps.CaptureMouse();
        }
        void Bouger(object s, MouseEventArgs e)
        {
            if (!deplace) return;
            Win.POINT p = Pointeur(e);
            F.DeplacerBarre(debutX, debutY, p.X - debutSouris.X, p.Y - debutSouris.Y);
        }

        public void Construire(bool flottante)
        {
            Flottante = flottante;
            var r = F.R; var actifs = flottante ? r.BoutonsB : r.BoutonsA;
            Brush accent = new SolidColorBrush((Color)ColorConverter.ConvertFromString(r.Accent));
            Progression.Couleur = accent; Progression.InvalidateVisual();
            boutons.Clear(); gauche.Children.Clear(); droite.Children.Clear(); ligneHaut.Children.Clear();
            corps.Cursor = flottante ? Cursors.SizeAll : Cursors.Arrow;
            if (flottante)
            {
                corps.Background = B((byte)(r.OpaciteB * 255)); corps.CornerRadius = new CornerRadius(14); corps.Padding = new Thickness(14, 0, 14, 7);
                temps.Margin = new Thickness(4, 0, 12, 0); duree.Margin = new Thickness(12, 0, 4, 0);
                DockPanel.SetDock(temps, Dock.Left); DockPanel.SetDock(duree, Dock.Right);
                ligneHaut.Children.Add(temps); ligneHaut.Children.Add(duree);
            }
            else
            {
                corps.Background = Degrade(20, 190); corps.CornerRadius = new CornerRadius(0, 0, 8, 8); corps.Padding = new Thickness(10, 0, 10, 6);
                temps.Margin = new Thickness(10, 0, 4, 0);
            }
            ligneHaut.Children.Add(Progression);
            foreach (string id in r.Ordre)
            {
                if (!actifs.Contains(id) || id == "volume") continue;
                var d = DefBouton.Trouver(id);
                var b = Creer(d);
                if (d.Groupe && gauche.Children.Count > 0) b.Margin = new Thickness(10, 0, 0, 0);
                gauche.Children.Add(b);
            }
            if (actifs.Contains("volume")) { droite.Children.Add(Creer(DefBouton.Trouver("volume"))); droite.Children.Add(Son); Son.Margin = new Thickness(2, 0, 6, 0); }
            if (!flottante) droite.Children.Add(temps);
            F.RafraichirIcones();
        }

        Button Creer(DefBouton d)
        {
            var b = new Button { Style = (Style)Application.Current.FindResource("BoutonBarre"), ToolTip = d.Nom };
            if (d.Glyphe != null) b.Content = d.Glyphe;
            else
            {
                bool av = d.Id == "chap+";
                b.Content = new Path { Fill = Brushes.White, Width = 14, Height = 12, Data = Geometry.Parse(av ? "M0,0 L8,6 L0,12 Z M11,0 H13 V12 H11 Z" : "M13,0 L5,6 L13,12 Z M0,0 H2 V12 H0 Z") };
            }
            System.Windows.Automation.AutomationProperties.SetName(b, d.Nom);
            string id = d.Id; b.Click += delegate { F.Commande(id, b); };
            boutons[id] = b; return b;
        }

        public void Icone(string id, int glyphe, bool actif, string bulleAide)
        {
            Button b; if (!boutons.TryGetValue(id, out b)) return;
            if (glyphe != 0) b.Content = ((char)glyphe).ToString();
            b.Foreground = actif ? Progression.Couleur : Brushes.White;
            if (bulleAide != null) b.ToolTip = bulleAide;
        }
        public void Temps(long t, long d)
        {
            string a = Fenetre.Heure(t, d), b = Fenetre.Heure(d, d);
            if (Flottante) { temps.Text = a; duree.Text = b; } else temps.Text = a + " / " + b;
            if (!Progression.Glisse) Progression.Valeur = d > 0 ? (double)t / d : 0;
        }
        // Largeur utile de la barre flottante ; reduit la rangee si la place manque.
        public double Ajuster(double dispo)
        {
            rangee.LayoutTransform = Transform.Identity;
            var inf = new Size(double.PositiveInfinity, double.PositiveInfinity);
            rangee.InvalidateMeasure(); gauche.InvalidateMeasure(); droite.InvalidateMeasure(); gauche.Measure(inf); droite.Measure(inf);
            double besoin = gauche.DesiredSize.Width + droite.DesiredSize.Width + 16, marge = corps.Padding.Left + corps.Padding.Right;
            double l = Flottante ? Math.Min(dispo - 32, Math.Max(760, besoin + marge + 40)) : dispo;
            double k = Math.Min(1, (l - marge) / besoin);
            if (k > 0 && k < 1) rangee.LayoutTransform = new ScaleTransform(k, k);
            return l;
        }
    }

    // Liste de lecture repliable, a droite.
    public class PanneauListe : Calque
    {
        readonly ListBox liste = new ListBox { Background = Brushes.Transparent, BorderThickness = new Thickness(0) };
        readonly TextBlock vide = new TextBlock { Text = "Glisse des fichiers ici", Foreground = new SolidColorBrush(Color.FromRgb(180, 180, 185)), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        public PanneauListe(Fenetre f) : base(f)
        {
            var g = new DockPanel();
            var tete = new DockPanel { Margin = new Thickness(8, 4, 4, 4) }; DockPanel.SetDock(tete, Dock.Top);
            var x = Petit("\uE8BB", "Fermer la liste", 10); x.Click += delegate { F.BasculerListe(); }; DockPanel.SetDock(x, Dock.Right);
            var v = Petit("\uE74D", "Vider la liste", 14); v.Click += delegate { F.ViderListe(); }; DockPanel.SetDock(v, Dock.Right);
            var p = Petit("\uE710", "Ajouter des fichiers", 14); p.Click += delegate { F.OuvrirFichiers(true); }; DockPanel.SetDock(p, Dock.Right);
            tete.Children.Add(x); tete.Children.Add(v); tete.Children.Add(p);
            tete.Children.Add(new TextBlock { Text = "Liste de lecture", FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
            g.Children.Add(tete);
            var zone = new Grid(); zone.Children.Add(vide); zone.Children.Add(liste); g.Children.Add(zone);
            ScrollViewer.SetHorizontalScrollBarVisibility(liste, ScrollBarVisibility.Disabled);
            liste.MouseWheel += delegate(object s, MouseWheelEventArgs e) { e.Handled = true; };
            Racine.Children.Add(new Border { Background = B(200), CornerRadius = new CornerRadius(12), Padding = new Thickness(4), Child = g });
        }
        static Button Petit(string g, string nom, double t) { return new Button { Style = (Style)Application.Current.FindResource("BoutonBarre"), Width = 28, Height = 28, FontSize = t, Content = g, ToolTip = nom }; }
        public void Remplir()
        {
            liste.Items.Clear(); vide.Visibility = F.Liste.Count == 0 ? Visibility.Visible : Visibility.Hidden;
            Brush accent = new SolidColorBrush((Color)ColorConverter.ConvertFromString(F.R.Accent));
            for (int i = 0; i < F.Liste.Count; i++)
            {
                int n = i; var d = new DockPanel { Background = B(1), ToolTip = Fenetre.NomDe(F.Liste[i]) };
                var x = Petit("\uE8BB", "Retirer", 9); x.Click += delegate { F.Retirer(n); }; DockPanel.SetDock(x, Dock.Right); d.Children.Add(x);
                d.Children.Add(new TextBlock { Text = Fenetre.NomDe(F.Liste[i]), TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, Foreground = i == F.Index ? accent : Brushes.White });
                d.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { if (e.ClickCount == 2) { e.Handled = true; F.Jouer(n); } };
                liste.Items.Add(d);
            }
        }
    }
}
