// Menus, parametres et reglages etendus.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ReSkin36
{
    static class Menus
    {
        public static readonly string[] Noms = { "Média", "Lecture", "Audio", "Vidéo", "Sous-titres", "Outils", "Vue", "Aide" };
        static MenuItem I(ItemsControl m, string nom, string touche, Action a)
        {
            var i = new MenuItem { Header = nom, InputGestureText = touche ?? "" }; if (a != null) i.Click += delegate(object s, RoutedEventArgs e) { if (e.OriginalSource == i) a(); }; m.Items.Add(i); return i;
        }
        static void Sep(ItemsControl m) { m.Items.Add(new Separator()); }
        static void Choix(ItemsControl m, string nom, bool actif, Action a) { I(m, nom, null, a).IsChecked = actif; }

        public static void Vitesses(Fenetre f, ItemsControl m)
        {
            foreach (double v in new[] { 0.25, 0.5, 0.75, 1, 1.25, 1.5, 1.75, 2 }) { double x = v; Choix(m, x == 1 ? "Normale" : x.ToString("0.##") + "×", Math.Abs(f.VitesseActuelle - x) < 0.01, delegate { f.ChangerVitesse(x); }); }
        }
        static void Pistes(Fenetre f, ItemsControl m, bool audio)
        {
            var l = f.M.Occupe ? new List<Piste>() : audio ? f.M.PistesAudio() : f.M.PistesSousTitres();
            int a = l.Count == 0 ? 0 : audio ? f.M.PisteAudioActuelle : f.M.PisteSousTitresActuelle;
            foreach (var p in l) { int id = p.Id; Choix(m, p.Nom, id == a, delegate { if (audio) f.M.PisteAudio(id); else f.M.PisteSousTitres(id); }); }
            if (l.Count == 0) I(m, audio ? "Aucune piste audio" : "Aucun sous-titre", null, null).IsEnabled = false;
        }
        public static void PistesAudio(Fenetre f, ItemsControl m) { Pistes(f, m, true); }
        public static void PistesSous(Fenetre f, ItemsControl m) { Pistes(f, m, false); Sep(m); I(m, "Ajouter un fichier…", null, f.OuvrirSousTitres); }

        public static void Remplir(Fenetre f, string nom, ItemsControl m)
        {
            Func<string, Action> c = id => delegate { f.Commande(id, null); };
            MenuItem s;
            switch (nom)
            {
                case "Média":
                    I(m, "Ouvrir des fichiers…", "Ctrl+O", delegate { f.OuvrirFichiers(false); }); I(m, "Ouvrir un dossier…", "Ctrl+F", f.OuvrirDossier); I(m, "Ouvrir une adresse…", "Ctrl+N", f.OuvrirAdresse);
                    Sep(m); I(m, "Quitter", "Ctrl+Q", f.Close); break;
                case "Lecture":
                    I(m, "Lecture / pause", "Espace", c("lecture")); I(m, "Stop", "S", c("stop")); I(m, "Précédent", "P", c("precedent")); I(m, "Suivant", "N", c("suivant")); Sep(m);
                    I(m, "Reculer de 10 s", "←", c("recul")); I(m, "Avancer de 10 s", "→", c("avance")); I(m, "Image suivante", "E", c("image")); Sep(m);
                    I(m, "Chapitre précédent", "Page préc.", c("chap-")); I(m, "Chapitre suivant", "Page suiv.", c("chap+")); Sep(m);
                    s = I(m, "Vitesse", null, null); Vitesses(f, s);
                    s = I(m, "Répétition", null, null); var noms = new[] { "Aucune", "Toute la liste", "Ce fichier" };
                    for (int i = 0; i < 3; i++) { int n = i; Choix(s, noms[i], f.R.Boucle == i, delegate { f.R.Boucle = n; f.RafraichirIcones(); }); }
                    Choix(m, "Aléatoire", f.R.Aleatoire, c("aleatoire")); break;
                case "Audio":
                    s = I(m, "Piste audio", "B", null); PistesAudio(f, s); Sep(m);
                    I(m, "Augmenter le volume", "↑", delegate { f.ChangerVolume(f.R.Volume + 5, true); }); I(m, "Baisser le volume", "↓", delegate { f.ChangerVolume(f.R.Volume - 5, true); }); I(m, "Couper ou rétablir le son", "M", c("muet")); break;
                case "Vidéo":
                    I(m, f.PleinEcran ? "Quitter le plein écran" : "Plein écran", "F", f.BasculerPlein); Choix(m, "Toujours au premier plan", f.Topmost, c("dessus")); Sep(m);
                    s = I(m, "Format d'image", null, null);
                    foreach (string r in new[] { null, "16:9", "4:3", "21:9", "16:10", "1:1" }) { string x = r; Choix(s, x ?? "Automatique", f.FormatActuel == x, delegate { f.FormatActuel = x; f.M.Format(x); }); }
                    s = I(m, "Recadrage", null, null);
                    foreach (string r in new[] { null, "16:9", "4:3", "21:9", "2.35:1", "1.85:1" }) { string x = r == null ? null : r.Replace("2.35:1", "235:100").Replace("1.85:1", "185:100"); Choix(s, r ?? "Aucun", f.CadreActuel == x, delegate { f.Recadrer(x); }); }
                    Sep(m); I(m, "Capturer l'image", null, c("capture")); break;
                case "Sous-titres": I(m, "Ajouter un fichier…", null, f.OuvrirSousTitres); s = I(m, "Piste de sous-titres", "V", null); Pistes(f, s, false); break;
                case "Outils": I(m, "Réglages étendus…", "Ctrl+E", c("etendus")); I(m, "Paramètres…", "Ctrl+P", c("parametres")); Sep(m); I(m, "Formats par défaut…", null, c("formats")); break;
                case "Vue":
                    I(m, "Liste de lecture", "Ctrl+L", f.BasculerListe); Choix(m, "Masquer la barre automatiquement", f.R.Masquer, delegate { f.R.Masquer = !f.R.Masquer; f.R.Enregistrer(); });
                    I(m, "Replacer la barre flottante", null, f.ReplacerBarre); break;
                case "Aide":
                    I(m, "Raccourcis clavier", null, delegate { Dialogue.Info(f, "Raccourcis clavier", "Alt : afficher ou masquer le menu\nEspace : lecture / pause\nF, F11 ou double-clic : plein écran\nÉchap : quitter le plein écran\n← → : 10 s     Ctrl+← → : 1 min\n↑ ↓ ou molette sur la vidéo : volume     M : muet\nMolette sur la barre du bas : avancer, reculer\n+ − : vitesse     E : image par image\nN P : suivant, précédent     S : stop\nV : sous-titres     B : piste audio\nL : répétition     R : aléatoire\nCtrl+L : liste     Ctrl+T : premier plan\nCtrl+E : réglages étendus     Ctrl+P : paramètres"); });
                    I(m, "Gestes tactiles", null, delegate { Dialogue.Info(f, "Gestes tactiles", "Glisser à droite ou à gauche : avancer, reculer\nGlisser en hauteur, côté droit : volume\nGlisser en hauteur, côté gauche : luminosité\nToucher au centre : lecture / pause\nToucher sur un côté : afficher ou masquer la barre\nToucher 2 fois : plein écran\nMaintenir : lecture 2×, tant que le doigt est posé\nToucher à 2 doigts, côté droit : sous-titres suivants\nToucher à 2 doigts, côté gauche : piste audio suivante\nÉcarter 2 doigts : remplir l'écran\nPincer : revoir l'image entière"); });
                    I(m, "À propos", null, delegate { Dialogue.Info(f, "À propos", "36VLCReSkin 1.1\nInterface légère pour le moteur de VLC.\nProjet indépendant, sans lien avec VideoLAN.\n\nMoteur : VLC " + f.M.Version + "\n" + f.M.Dossier); }); break;
            }
        }
    }

    public class Dialogue : Window
    {
        protected readonly StackPanel Pile = new StackPanel { Margin = new Thickness(22, 18, 22, 20) };
        public Dialogue(Fenetre f, string titre, double largeur)
        {
            Owner = f; Title = titre; Width = largeur; SizeToContent = SizeToContent.Height; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = f.Topmost;
            WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = (Brush)Application.Current.FindResource("Fond"); Foreground = Brushes.White; FontFamily = new FontFamily("Segoe UI"); FontSize = 13;
            Icon = f.Icon; Content = Pile; UseLayoutRounding = true;
            PreviewKeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Escape) Close(); };
            SourceInitialized += delegate { int v = 1; Win.DwmSetWindowAttribute(new System.Windows.Interop.WindowInteropHelper(this).Handle, 20, ref v, 4); };
        }
        protected static TextBlock T(string t, double taille = 13, bool gris = false)
        {
            var b = new TextBlock { Text = t, FontSize = taille, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }; if (gris) b.Foreground = new SolidColorBrush(Color.FromRgb(170, 170, 176)); return b;
        }
        protected static TextBlock Titre(string t) { var b = T(t, 15); b.FontWeight = FontWeights.SemiBold; b.Margin = new Thickness(0, 14, 0, 8); return b; }
        // Rangee « nom — curseur — valeur ». Double-clic : valeur d'origine.
        protected static Ligne Curseur(Panel p, string nom, double min, double max, double val, double defaut, Func<double, string> texte, Action<double> change)
        {
            var d = new DockPanel { Margin = new Thickness(0, 3, 0, 3), Background = Brushes.Transparent }; var n = T(nom); n.Width = 150; d.Children.Add(n);
            var v = T(texte(val), 13, true); v.Width = 64; v.TextAlignment = TextAlignment.Right; DockPanel.SetDock(v, Dock.Right); d.Children.Add(v);
            var l = new Ligne { Couleur = (Brush)Application.Current.FindResource("Accent"), Valeur = (val - min) / (max - min) }; d.Children.Add(l); p.Children.Add(d);
            l.Change = delegate(double x, bool fin) { double y = min + x * (max - min); v.Text = texte(y); change(y); };
            n.ToolTip = "Double-clic : valeur d'origine"; n.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { if (e.ClickCount == 2) { l.Valeur = (defaut - min) / (max - min); v.Text = texte(defaut); change(defaut); } };
            l.Tag = v; return l;
        }
        public static void Info(Fenetre f, string titre, string texte)
        {
            var d = new Dialogue(f, titre, 440); var t = T(texte); t.LineHeight = 23; d.Pile.Children.Add(t); d.ShowDialog();
        }
        public static string Demander(Fenetre f, string titre, string invite)
        {
            var d = new Dialogue(f, titre, 520); string r = null; d.Pile.Children.Add(T(invite));
            var t = new TextBox { Margin = new Thickness(0, 8, 0, 14), Padding = new Thickness(6), Background = new SolidColorBrush(Color.FromRgb(42, 42, 45)), Foreground = Brushes.White, CaretBrush = Brushes.White, BorderBrush = Brushes.Gray }; d.Pile.Children.Add(t);
            var b = new Button { Content = "Ouvrir", IsDefault = true, HorizontalAlignment = HorizontalAlignment.Right }; b.Click += delegate { r = t.Text; d.Close(); }; d.Pile.Children.Add(b);
            d.Loaded += delegate { t.Focus(); }; d.ShowDialog(); return r;
        }
    }

    // Choix des boutons et de l'apparence. Chaque changement s'applique aussitot.
    public class Parametres : Dialogue
    {
        readonly Fenetre f; readonly StackPanel lignes = new StackPanel();
        public Parametres(Fenetre fen) : base(fen, "Paramètres", 560)
        {
            f = fen; Construire();
        }
        void Construire()
        {
            Pile.Children.Clear();
            var t = Titre("Boutons de la barre"); t.Margin = new Thickness(0, 0, 0, 8); Pile.Children.Add(t);
            var tete = Rangee(T("Bouton", 12, true), Centre("Fenêtré"), Centre("Plein écran"), Centre("Ordre")); tete.Margin = new Thickness(0, 0, 18, 2); Pile.Children.Add(tete);
            lignes.Children.Clear(); if (lignes.Parent != null) ((ScrollViewer)lignes.Parent).Content = null;
            Pile.Children.Add(new ScrollViewer { Content = lignes, Height = 330, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }); Lignes();
            Pile.Children.Add(Titre("Apparence"));
            var c = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) }; var n = T("Couleur d'accent"); n.Width = 150; c.Children.Add(n);
            foreach (string k in new[] { "#E24B4A", "#EF9F27", "#378ADD", "#5DCAA5", "#7F77DD", "#FFFFFF" })
            {
                string x = k; var b = new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Margin = new Thickness(0, 0, 8, 0), Cursor = Cursors.Hand, Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(k)), BorderThickness = new Thickness(3), BorderBrush = f.R.Accent == k ? Brushes.Gray : Brushes.Transparent };
                b.MouseLeftButtonUp += delegate { f.R.Accent = x; Programme.Accent(x); f.AppliquerReglages(); Construire(); }; c.Children.Add(b);
            }
            Pile.Children.Add(c);
            Curseur(Pile, "Opacité de la barre flottante", 0.2, 1, f.R.OpaciteB, 0.62, v => Math.Round(v * 100) + " %", v => { f.R.OpaciteB = v; f.AppliquerReglages(); });
            Pile.Children.Add(Titre("Comportement"));
            Pile.Children.Add(Case("Masquer la barre automatiquement pendant la lecture", f.R.Masquer, v => f.R.Masquer = v));
            Curseur(Pile, "Délai avant masquage", 1, 10, f.R.Delai, 2.5, v => v.ToString("0.0") + " s", v => { f.R.Delai = v; f.R.Enregistrer(); });
            Pile.Children.Add(Case("Un clic ou un toucher au centre met en pause", f.R.ClicPause, v => f.R.ClicPause = v));
            Pile.Children.Add(Case("Gestes tactiles sur la vidéo", f.R.Gestes, v => f.R.Gestes = v));
            Pile.Children.Add(Titre("Windows"));
            var fd = new Button { Content = "Ouvrir les vidéos avec 36VLCReSkin par défaut…", HorizontalAlignment = HorizontalAlignment.Left }; fd.Click += delegate { new FormatsParDefaut(f, false) { Owner = this }.ShowDialog(); }; Pile.Children.Add(fd);
            var p = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
            var o = new Button { Content = "Boutons d'origine", Margin = new Thickness(0, 0, 8, 0) }; o.Click += delegate { f.R.BoutonsParDefaut(); f.AppliquerReglages(); Lignes(); }; p.Children.Add(o);
            var q = new Button { Content = "Replacer la barre", Margin = new Thickness(0, 0, 8, 0) }; q.Click += delegate { f.ReplacerBarre(); }; p.Children.Add(q);
            var z = new Button { Content = "Fermer", IsDefault = true }; z.Click += delegate { Close(); }; p.Children.Add(z); Pile.Children.Add(p);
        }
        CheckBox Case(string nom, bool v, Action<bool> a)
        {
            var c = new CheckBox { Content = nom, IsChecked = v, Margin = new Thickness(0, 4, 0, 4) }; RoutedEventHandler h = delegate { a(c.IsChecked == true); f.R.Enregistrer(); }; c.Checked += h; c.Unchecked += h; return c;
        }
        static TextBlock Centre(string t) { var b = T(t, 12, true); b.TextAlignment = TextAlignment.Center; return b; }
        static Grid Rangee(params UIElement[] e)
        {
            var g = new Grid(); foreach (double l in new[] { 0.0, 90, 90, 80 }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = l == 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(l) });
            for (int i = 0; i < e.Length; i++) { Grid.SetColumn(e[i], i); g.Children.Add(e[i]); } return g;
        }
        void Lignes()
        {
            lignes.Children.Clear();
            for (int i = 0; i < f.R.Ordre.Count; i++)
            {
                int n = i; string id = f.R.Ordre[i]; var d = DefBouton.Trouver(id);
                UIElement fl;
                if (id == "volume") fl = Centre("à droite");
                else { var s = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }; s.Children.Add(Fleche("\uE70E", "Monter", n, -1)); s.Children.Add(Fleche("\uE70D", "Descendre", n, 1)); fl = s; }
                var g = Rangee(T(d.Nom), Coche(f.R.BoutonsA, id, d.Nom + ", fenêtré"), Coche(f.R.BoutonsB, id, d.Nom + ", plein écran"), fl); g.Margin = new Thickness(0, 0, 8, 0); g.Height = 30; lignes.Children.Add(g);
            }
        }
        Button Fleche(string g, string nom, int i, int sens)
        {
            var b = new Button { Style = (Style)Application.Current.FindResource("BoutonBarre"), Width = 26, Height = 26, FontSize = 11, Content = g, ToolTip = nom };
            b.Click += delegate { int j = i + sens; if (j < 0 || j >= f.R.Ordre.Count) return; string t = f.R.Ordre[i]; f.R.Ordre[i] = f.R.Ordre[j]; f.R.Ordre[j] = t; f.AppliquerReglages(); Lignes(); }; return b;
        }
        CheckBox Coche(List<string> l, string id, string nom)
        {
            var c = new CheckBox { IsChecked = l.Contains(id), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; System.Windows.Automation.AutomationProperties.SetName(c, nom);
            RoutedEventHandler h = delegate { l.Remove(id); if (c.IsChecked == true) l.Add(id); f.AppliquerReglages(); }; c.Checked += h; c.Unchecked += h; return c;
        }
    }

    // VLC absent ou inutilisable : le designer a la main ou aller le chercher.
    public class ChoixVlc : Dialogue
    {
        public string Dossier;
        public ChoixVlc(Fenetre f, string raison) : base(f, "VLC est nécessaire", 500)
        {
            var t = T(raison ?? "36VLCReSkin utilise le moteur de VLC, mais ne l'a pas trouvé sur ce PC.", 15); Pile.Children.Add(t);
            var a = T("Si VLC est déjà là, par exemple en version portable, indique son fichier vlc.exe : ce choix sera retenu. Sinon, installe VLC 3 en 64 bits, puis relance 36VLCReSkin.", 13, true); a.Margin = new Thickness(0, 10, 0, 16); Pile.Children.Add(a);
            var p = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var q = new Button { Content = "Quitter", Margin = new Thickness(0, 0, 8, 0) }; q.Click += delegate { Close(); }; p.Children.Add(q);
            var w = new Button { Content = "Site de VLC", Margin = new Thickness(0, 0, 8, 0) }; w.Click += delegate { try { System.Diagnostics.Process.Start("https://www.videolan.org/vlc/"); } catch (Exception) { } }; p.Children.Add(w);
            var c = new Button { Content = "Choisir vlc.exe…", IsDefault = true }; p.Children.Add(c); Pile.Children.Add(p);
            c.Click += delegate
            {
                var d = new Microsoft.Win32.OpenFileDialog { Title = "Où est vlc.exe ?", Filter = "VLC|vlc.exe;libvlc.dll" }; if (d.ShowDialog(this) != true) return;
                string dos = System.IO.Path.GetDirectoryName(d.FileName), r;
                if (Moteur.Convient(dos, out r)) { Dossier = dos; Close(); } else t.Text = r ?? "Ce dossier ne contient pas un VLC complet (libvlc.dll manque).";
            };
        }
    }

    public class ReglagesEtendus : Dialogue
    {
        static ReglagesEtendus ouvert;
        public ReglagesEtendus(Fenetre f) : base(f, "Réglages étendus", 520)
        {
            if (ouvert != null) ouvert.Close(); ouvert = this; Closed += delegate { if (ouvert == this) ouvert = null; };
            var t = Titre("Égaliseur"); t.Margin = new Thickness(0, 0, 0, 6); Pile.Children.Add(t);
            var bandes = new List<Ligne>(); var v = f.Egal ?? new double[11];
            var actif = new CheckBox { Content = "Activer", IsChecked = f.Egal != null, Margin = new Thickness(0, 0, 0, 6) };
            var pre = new Button { Content = "Préréglages…", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 8) };
            Pile.Children.Add(actif); Pile.Children.Add(pre);
            Action envoyer = delegate { f.Egal = actif.IsChecked == true ? v : null; f.M.Egaliseur(f.Egal); };
            RoutedEventHandler h = delegate { envoyer(); }; actif.Checked += h; actif.Unchecked += h;
            string[] noms = { "Préampli", "60 Hz", "170 Hz", "310 Hz", "600 Hz", "1 kHz", "3 kHz", "6 kHz", "12 kHz", "14 kHz", "16 kHz" };
            Func<double, string> db = x => x.ToString("+0.0;-0.0;0") + " dB";
            for (int i = 0; i < 11; i++) { int n = i; bandes.Add(Curseur(Pile, noms[i], -20, 20, v[i], 0, db, x => { v[n] = x; if (actif.IsChecked != true) actif.IsChecked = true; else envoyer(); })); }
            pre.Click += delegate
            {
                var m = new ContextMenu { PlacementTarget = pre, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom }; var l = f.M.Prereglages();
                for (int i = 0; i < l.Count; i++)
                {
                    int n = i; var it = new MenuItem { Header = l[i] };
                    it.Click += delegate { v = f.M.LirePrereglage(n); for (int b = 0; b < 11; b++) { bandes[b].Valeur = (v[b] + 20) / 40; ((TextBlock)bandes[b].Tag).Text = db(v[b]); } if (actif.IsChecked != true) actif.IsChecked = true; else envoyer(); }; m.Items.Add(it);
                }
                m.IsOpen = true;
            };
            Pile.Children.Add(Titre("Image"));
            Func<double, string> pc = x => Math.Round(x * 100) + " %";
            Curseur(Pile, "Luminosité", 0, 2, f.Lumiere, 1, pc, x => { f.Lumiere = x; f.ReglerImage(); });
            Curseur(Pile, "Contraste", 0, 2, f.Contraste, 1, pc, x => { f.Contraste = x; f.ReglerImage(); });
            Curseur(Pile, "Saturation", 0, 2, f.Saturation, 1, pc, x => { f.Saturation = x; f.ReglerImage(); });
            Pile.Children.Add(Titre("Synchronisation"));
            Func<double, string> sec = x => x.ToString("+0.0;-0.0;0") + " s";
            Curseur(Pile, "Décalage audio", -5, 5, f.DecalAudio, 0, sec, x => { f.DecalAudio = Math.Round(x, 1); f.M.DecalageAudio(f.DecalAudio); });
            Curseur(Pile, "Décalage sous-titres", -5, 5, f.DecalSous, 0, sec, x => { f.DecalSous = Math.Round(x, 1); f.M.DecalageSousTitres(f.DecalSous); });
            var r = T("Double-clic sur un nom pour revenir à la valeur d'origine.", 12, true); r.Margin = new Thickness(0, 10, 0, 0); Pile.Children.Add(r);
        }
    }

    public static class Programme
    {
        public static void Accent(string c) { Application.Current.Resources["Accent"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(c)); }
        [STAThread]
        public static void Main(string[] args)
        {
            Win.SetDllDirectory(""); // le dossier courant est celui de la video ouverte : ne jamais y chercher de DLL
            if (args.Length == 1 && args[0] == "--declarer") { Associations.Declarer(); return; }
            if (args.Length == 1 && args[0] == "--retirer") { Associations.Retirer(); return; }
            if (Instance.Transmettre(args)) return;
            Lancer(args);
        }
        // A part : un programme qui ne fait que transmettre sa video n'a pas a charger toute l'interface.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static void Lancer(string[] args)
        {
            Moteur.Prechauffer();
            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            app.DispatcherUnhandledException += delegate(object s, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
            {
                try
                {
                    string j = System.IO.Path.Combine(Reglages.Dossier, "erreurs.log"); var i = new System.IO.FileInfo(j);
                    if (!i.Exists || i.Length < 200000) System.IO.File.AppendAllText(j, DateTime.Now + "\r\n" + e.Exception + "\r\n\r\n"); // 200 Ko au plus
                }
                catch (Exception) { }
                e.Handled = true;
            };
            using (var x = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("styles.xaml"))
                app.Resources.MergedDictionaries.Add((ResourceDictionary)System.Windows.Markup.XamlReader.Load(x));
            var f = new Fenetre(args); Accent(f.R.Accent); app.Run(f);
        }
    }
}
