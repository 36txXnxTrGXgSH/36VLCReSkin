// Declare 36VLCReSkin aupres de Windows comme lecteur video.
// Windows reserve a l'utilisateur le choix final d'un format deja attribue (cle UserChoice protegee) :
// on ne la touche pas, on ouvre la page officielle des Parametres.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace ReSkin36
{
    public static class Associations
    {
        const string Prog = "36VLCReSkin.video", Classes = @"Software\Classes\", Appli = Classes + @"Applications\36VLCReSkin.exe", Cle = @"Software\36VLCReSkin";
        const string Choix = @"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\";
        public static readonly string[] Formats = ".mkv .mp4 .avi .mov .wmv .webm .m4v .mpg .mpeg .ts .m2ts .mts .vob .ogv .flv .3gp .divx .asf .rmvb".Split(' ');

        [DllImport("shell32")] static extern void SHChangeNotify(int e, uint f, IntPtr a, IntPtr b);
        [DllImport("shlwapi", CharSet = CharSet.Unicode)] static extern int AssocQueryString(uint f, int quoi, string ext, string extra, StringBuilder s, ref uint n);

        static string Exe { get { return System.Reflection.Assembly.GetExecutingAssembly().Location; } }
        static string Commande { get { return "\"" + Exe + "\" \"%1\""; } }
        static void Ecrire(string cle, string nom, string valeur) { using (var k = Registry.CurrentUser.CreateSubKey(cle)) k.SetValue(nom, valeur); }
        static string Lire(string cle, string nom) { using (var k = Registry.CurrentUser.OpenSubKey(cle)) return k == null ? null : k.GetValue(nom) as string; }
        static void Effacer(string cle, string nom) { using (var k = Registry.CurrentUser.OpenSubKey(cle, true)) if (k != null) k.DeleteValue(nom, false); }

        public static bool Declare { get { return Lire(Classes + Prog + @"\shell\open\command", "") != null; } }

        public static void Declarer()
        {
            foreach (string c in new[] { Classes + Prog, Appli })
            {
                Ecrire(c + @"\shell\open\command", "", Commande);
                Ecrire(c + @"\shell\open", "MultiSelectModel", "Player"); // sinon l'Explorateur refuse d'ouvrir plus de 15 videos
                Ecrire(c + @"\DefaultIcon", "", "\"" + Exe + "\",0");
            }
            Ecrire(Classes + Prog, "", "Vidéo");
            Ecrire(Classes + Prog + @"\Application", "ApplicationName", "36VLCReSkin");
            Ecrire(Classes + Prog + @"\Application", "ApplicationIcon", "\"" + Exe + "\",0");
            Ecrire(Appli, "FriendlyAppName", "36VLCReSkin");
            string cap = Cle + @"\Capabilities";
            Ecrire(cap, "ApplicationName", "36VLCReSkin"); Ecrire(cap, "ApplicationDescription", "Lecteur vidéo léger"); Ecrire(cap, "ApplicationIcon", "\"" + Exe + "\",0");
            foreach (string x in Formats)
            {
                Ecrire(cap + @"\FileAssociations", x, Prog); Ecrire(Appli + @"\SupportedTypes", x, ""); Ecrire(Classes + x + @"\OpenWithProgids", Prog, "");
                // Aucun choix enregistre : la valeur par defaut classique suffit. On garde l'ancienne. (.ts est aussi le TypeScript : on n'y touche pas.)
                if (x == ".ts" || Lire(Choix + x + @"\UserChoice", "ProgId") != null) continue;
                string avant = Lire(Classes + x, "");
                if (avant != Prog) { Ecrire(Cle + @"\Avant", x, avant ?? ""); Ecrire(Classes + x, "", Prog); }
            }
            Ecrire(@"Software\RegisteredApplications", "36VLCReSkin", cap);
            SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        }

        public static void Retirer()
        {
            foreach (string x in Formats)
            {
                Effacer(Classes + x + @"\OpenWithProgids", Prog);
                if (Lire(Classes + x, "") != Prog) continue;
                string avant = Lire(Cle + @"\Avant", x);
                if (string.IsNullOrEmpty(avant)) Effacer(Classes + x, ""); else Ecrire(Classes + x, "", avant);
            }
            Effacer(@"Software\RegisteredApplications", "36VLCReSkin");
            foreach (string c in new[] { Classes + Prog, Appli, Cle }) Registry.CurrentUser.DeleteSubKeyTree(c, false);
            SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        }

        // Si le dossier de 36VLCReSkin a ete deplace, remettre le bon chemin.
        public static void Actualiser() { try { if (Declare && (Lire(Classes + Prog + @"\shell\open\command", "") != Commande || Lire(Classes + Prog + @"\shell\open", "MultiSelectModel") == null)) Declarer(); } catch (Exception) { } }

        static string Demander(int quoi, string x) { uint n = 512; var s = new StringBuilder(512); return AssocQueryString(0, quoi, x, null, s, ref n) == 0 ? s.ToString() : ""; }
        public static bool EstPourNous(string x)
        {
            string p = Demander(20, x); // ASSOCSTR_PROGID
            return p == Prog || string.Equals(Demander(2, x), Exe, StringComparison.OrdinalIgnoreCase) || p.Equals(@"Applications\36VLCReSkin.exe", StringComparison.OrdinalIgnoreCase);
        }
        public static string Actuel(string x) { string s = Demander(4, x); return s == "" ? "aucune application" : s; }

        public static void OuvrirReglagesWindows()
        {
            string u = "ms-settings:defaultapps" + (Declare ? "?registeredAppUser=36VLCReSkin" : "");
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(u) { UseShellExecute = true });
        }
    }

    public class FormatsParDefaut : Dialogue
    {
        readonly WrapPanel grille = new WrapPanel(); readonly TextBlock bilan = T(""), aide = T("", 13, true);
        readonly Button principal = new Button { IsDefault = true }, retirer = new Button { Content = "Retirer 36VLCReSkin", Margin = new Thickness(0, 0, 8, 0) };
        public FormatsParDefaut(Fenetre f, bool premiere) : base(f, "Ouvrir les vidéos avec 36VLCReSkin", 540)
        {
            bilan.FontSize = 15; bilan.FontWeight = FontWeights.SemiBold; Pile.Children.Add(bilan);
            aide.Margin = new Thickness(0, 8, 0, 12); Pile.Children.Add(aide); Pile.Children.Add(grille);
            if (premiere) { var n = T("Tu retrouveras cette fenêtre dans Outils > Paramètres.", 12, true); n.Margin = new Thickness(0, 10, 0, 0); Pile.Children.Add(n); }
            var bas = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
            var fermer = new Button { Content = premiere ? "Plus tard" : "Fermer", Margin = new Thickness(0, 0, 8, 0) }; fermer.Click += delegate { Close(); };
            principal.Click += delegate { Essayer(delegate { Associations.Declarer(); Associations.OuvrirReglagesWindows(); }); };
            retirer.Click += delegate { Essayer(Associations.Retirer); };
            bas.Children.Add(retirer); bas.Children.Add(fermer); bas.Children.Add(principal); Pile.Children.Add(bas);
            Activated += delegate { Afficher(); }; Afficher(); // au retour des Parametres de Windows, l'etat se met a jour
        }
        void Essayer(Action a) { try { a(); } catch (Exception x) { aide.Text = "Windows a refusé : " + x.Message; return; } Afficher(); }
        void Afficher()
        {
            grille.Children.Clear(); int oui = 0; bool declare = Associations.Declare;
            foreach (string x in Associations.Formats)
            {
                bool n = declare && Associations.EstPourNous(x); if (n) oui++;
                var t = T(x.Substring(1).ToUpperInvariant(), 12); t.HorizontalAlignment = HorizontalAlignment.Center;
                var b = new Border { Child = t, Width = 62, Padding = new Thickness(0, 5, 0, 5), Margin = new Thickness(0, 0, 8, 8), CornerRadius = new CornerRadius(6), ToolTip = n ? "S'ouvre avec 36VLCReSkin" : "S'ouvre avec " + Associations.Actuel(x), Background = new SolidColorBrush(Color.FromRgb(51, 51, 54)) };
                if (n) b.SetResourceReference(Border.BackgroundProperty, "Accent");
                grille.Children.Add(b);
            }
            int total = Associations.Formats.Length;
            bilan.Text = oui == total ? "Tous les formats s'ouvrent avec 36VLCReSkin" : oui + " format" + (oui > 1 ? "s" : "") + " sur " + total + " " + (oui > 1 ? "s'ouvrent" : "s'ouvre") + " avec 36VLCReSkin";
            aide.Text = declare
                ? "Dans la page Windows, clique sur chaque format (.mkv, .mp4…), choisis 36VLCReSkin, puis valide. Windows demande cette confirmation pour chaque format : aucune application ne peut la donner à ta place."
                : "36VLCReSkin va s'ajouter à la liste des lecteurs de Windows, puis ouvrir la page où tu choisis les formats.";
            principal.Content = declare ? "Ouvrir la page Windows" : "Ajouter 36VLCReSkin";
            retirer.Visibility = declare ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
