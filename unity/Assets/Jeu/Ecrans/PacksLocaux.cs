using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using UnityEngine;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Packs de monde sur l'ordinateur du joueur (P24, #430) : dossier Packs à côté des sauvegardes (persistentDataPath, ou le dossier de
    /// l'autopilote), sous-dossiers Import (fichiers déposés par le joueur, pas encore vérifiés) et Exports (copies à partager).
    /// Rien n'est envoyé en ligne : le partage passe par un fichier, le Workshop attend l'avis juridique (docs/JURIDIQUE.md).
    /// </summary>
    public static class PacksLocaux
    {
        public sealed class Fichier
        {
            public string Chemin, Nom;
            public PackMonde Pack;
            public List<ErreurPack> Erreurs = new List<ErreurPack>();
            public bool Valide => Pack != null && Erreurs.Count == 0;
        }

        public static string Dossier => Path.Combine(Jeu.DossierSauvegarde, "Packs");
        /// <summary>
        /// Chemin à afficher : séparateurs du système (pas de mélange / et \), et seulement les trois derniers dossiers précédés de « … »
        /// (pas le nom de l'utilisateur ni le chemin complet). Ex. « …\Kickdrive Manager\Packs ».
        /// </summary>
        public static string Court(string chemin, int garder = 2)
        {
            if (string.IsNullOrEmpty(chemin)) return "";
            char sep = Path.DirectorySeparatorChar;
            var parts = chemin.Replace('\\', '/').Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length <= garder) return string.Join(sep.ToString(), parts);
            return "…" + sep + string.Join(sep.ToString(), parts, parts.Length - garder, garder);
        }

        public static string DossierImport => Path.Combine(Dossier, "Import");
        public static string DossierExports => Path.Combine(Dossier, "Exports");

        static void Creer() { Directory.CreateDirectory(Dossier); Directory.CreateDirectory(DossierImport); Directory.CreateDirectory(DossierExports); }

        /// <summary>Les packs (.json) d'un dossier, lus et validés ; un fichier illisible est listé avec son erreur.</summary>
        public static List<Fichier> Lister(string dossier)
        {
            var r = new List<Fichier>();
            try
            {
                Creer();
                foreach (var f in Directory.GetFiles(dossier, "*.json").OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                    r.Add(Lire(f));
            }
            catch (Exception e) { Debug.LogWarning("Packs illisibles : " + e.Message); }
            return r;
        }

        public static List<Fichier> Packs() => Lister(Dossier);
        public static List<Fichier> AImporter() => Lister(DossierImport);

        public static Fichier Lire(string chemin)
        {
            var x = new Fichier { Chemin = chemin, Nom = Path.GetFileName(chemin) };
            try { x.Pack = PackMonde.Lire(File.ReadAllText(chemin), out x.Erreurs); }
            catch (Exception e) { x.Erreurs = new List<ErreurPack> { new ErreurPack { Cle = "pack.err.json", V = new (string, object)[] { ("d", e.Message) } } }; }
            return x;
        }

        /// <summary>Enregistre le pack dans Packs/&lt;id&gt;.json (via un fichier temporaire). Rend le chemin, ou null.</summary>
        public static string Enregistrer(PackMonde p) => Ecrire(p, Path.Combine(Dossier, p.Id + ".json"));

        /// <summary>Copie à partager : Packs/Exports/&lt;id&gt;-v&lt;version&gt;.json.</summary>
        public static string Exporter(PackMonde p) => Ecrire(p, Path.Combine(DossierExports, p.Id + "-v" + p.Version + ".json"));

        static string Ecrire(PackMonde p, string chemin)
        {
            try
            {
                Creer();
                string tmp = chemin + ".tmp";
                File.WriteAllText(tmp, p.Ecrire());
                if (File.Exists(chemin)) File.Delete(chemin);
                File.Move(tmp, chemin);
                return chemin;
            }
            catch (Exception e) { Debug.LogWarning("Pack non écrit : " + e.Message); return null; }
        }

        /// <summary>Importe un pack déposé dans Import : seulement s'il est valide ; il rejoint alors Packs (le fichier d'origine reste).</summary>
        public static string Importer(Fichier f) => f.Valide ? Enregistrer(f.Pack) : null;

        public static void OuvrirDossier(string dossier)
        {
            Creer();
            Application.OpenURL("file:///" + dossier.Replace('\\', '/'));
        }
    }
}
