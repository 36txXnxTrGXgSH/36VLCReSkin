// Reglages, enregistres dans reglages.json a cote de l'exe.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace ReSkin36
{
    public class DefBouton
    {
        public string Id, Nom, Glyphe; public bool A, B, Groupe;
        public DefBouton(string id, string nom, int g, bool a, bool b, bool groupe) { Id = id; Nom = nom; Glyphe = g == 0 ? null : ((char)g).ToString(); A = a; B = b; Groupe = groupe; }
        // Les 12 premiers sont ceux de VLC, les suivants sont en option.
        public static readonly DefBouton[] Tous = {
            new DefBouton("lecture", "Lecture / pause", 0xE768, true, true, false),
            new DefBouton("precedent", "Précédent", 0xE892, true, true, true),
            new DefBouton("stop", "Stop", 0xE71A, true, true, false),
            new DefBouton("suivant", "Suivant", 0xE893, true, true, false),
            new DefBouton("plein", "Plein écran", 0xE740, true, true, true),
            new DefBouton("etendus", "Réglages étendus", 0xE9E9, true, false, false),
            new DefBouton("liste", "Liste de lecture", 0xE8FD, true, false, true),
            new DefBouton("boucle", "Répétition", 0xE8EE, true, false, false),
            new DefBouton("aleatoire", "Aléatoire", 0xE8B1, true, false, false),
            new DefBouton("chap-", "Chapitre précédent", 0, true, true, true),
            new DefBouton("chap+", "Chapitre suivant", 0, true, true, false),
            new DefBouton("volume", "Volume", 0xE767, true, true, false),
            new DefBouton("ouvrir", "Ouvrir un fichier", 0xE8E5, false, false, true),
            new DefBouton("recul", "Reculer de 10 s", 0xEB9E, false, false, true),
            new DefBouton("avance", "Avancer de 10 s", 0xEB9D, false, false, false),
            new DefBouton("image", "Image par image", 0xE76C, false, false, false),
            new DefBouton("audio", "Piste audio", 0xE8D6, false, false, true),
            new DefBouton("soustitres", "Sous-titres", 0xED1E, false, false, false),
            new DefBouton("vitesse", "Vitesse", 0xEC4A, false, false, false),
            new DefBouton("capture", "Capture d'image", 0xE722, false, false, false),
            new DefBouton("dessus", "Toujours au premier plan", 0xE718, false, false, false),
            new DefBouton("parametres", "Paramètres", 0xE713, false, false, false)
        };
        public static DefBouton Trouver(string id) { return Tous.FirstOrDefault(b => b.Id == id); }
    }

    public class Reglages
    {
        public List<string> Ordre { get; set; }
        public List<string> BoutonsA { get; set; }
        public List<string> BoutonsB { get; set; }
        public string Accent { get; set; }
        public double OpaciteB { get; set; }
        public double BarreX { get; set; }
        public double BarreY { get; set; }
        public int Volume { get; set; }
        public bool ClicPause { get; set; }
        public bool Masquer { get; set; }
        public double Delai { get; set; }
        public int Boucle { get; set; }
        public bool FormatsProposes { get; set; }
        public bool Gestes { get; set; }
        public string DossierVlc { get; set; }
        public bool Aleatoire { get; set; }
        public double Largeur { get; set; }
        public double Hauteur { get; set; }

        public Reglages()
        {
            Accent = "#E24B4A"; OpaciteB = 0.62; BarreX = 0.5; BarreY = 0.94; Volume = 100;
            ClicPause = true; Masquer = true; Gestes = true; Delai = 2.5; Largeur = 1000; Hauteur = 563;
        }
        // A cote de l'exe (portable) ; si le dossier est protege, dans %APPDATA%.
        static string dossier;
        public static string Dossier
        {
            get
            {
                if (dossier != null) return dossier;
                string d = AppDomain.CurrentDomain.BaseDirectory;
                try { using (new FileStream(Path.Combine(d, Path.GetRandomFileName()), FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)) { } }
                catch (Exception) { d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "36VLCReSkin"); try { Directory.CreateDirectory(d); } catch (Exception) { } }
                return dossier = d;
            }
        }
        static string Fichier { get { return Path.Combine(Dossier, "reglages.json"); } }
        public void BoutonsParDefaut()
        {
            Ordre = DefBouton.Tous.Select(b => b.Id).ToList();
            BoutonsA = DefBouton.Tous.Where(b => b.A).Select(b => b.Id).ToList();
            BoutonsB = DefBouton.Tous.Where(b => b.B).Select(b => b.Id).ToList();
        }
        static double Borne(double v, double a, double b, double d) { return double.IsNaN(v) ? d : Math.Max(a, Math.Min(b, v)); }
        public static Reglages Charger()
        {
            Reglages r = null;
            try { if (File.Exists(Fichier)) r = new JavaScriptSerializer().Deserialize<Reglages>(File.ReadAllText(Fichier)); } catch (Exception) { }
            if (r == null) r = new Reglages();
            if (r.Ordre == null || r.BoutonsA == null || r.BoutonsB == null) r.BoutonsParDefaut();
            r.Ordre = r.Ordre.Where(i => DefBouton.Trouver(i) != null).Distinct().ToList();
            foreach (var b in DefBouton.Tous) if (!r.Ordre.Contains(b.Id)) r.Ordre.Add(b.Id);
            try { System.Windows.Media.ColorConverter.ConvertFromString(r.Accent); } catch (Exception) { r.Accent = "#E24B4A"; }
            if (r.Accent == null) r.Accent = "#E24B4A";
            r.OpaciteB = Borne(r.OpaciteB, 0.2, 1, 0.62); r.BarreX = Borne(r.BarreX, 0, 1, 0.5); r.BarreY = Borne(r.BarreY, 0, 1, 0.94);
            r.Volume = Math.Max(0, Math.Min(125, r.Volume)); r.Delai = Borne(r.Delai, 1, 10, 2.5);
            r.Largeur = Borne(r.Largeur, 420, 8000, 1000); r.Hauteur = Borne(r.Hauteur, 240, 5000, 563); r.Boucle = Math.Max(0, Math.Min(2, r.Boucle));
            return r;
        }
        public void Enregistrer()
        {
            try { File.WriteAllText(Fichier, new JavaScriptSerializer().Serialize(this)); } catch (Exception) { }
        }
    }
}
