using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace Kickdrive.Spectacle
{
    /// <summary>
    /// Journal de mesure (-mesure, captures) : ce que le jeu a fait pendant chaque image, pour expliquer une image longue.
    /// Les morceaux coûteux connus (construction d'un écran, du stade, de l'arène, du public, des cartons de l'entrée, chargement
    /// d'un visage…) s'inscrivent avec <see cref="Section"/> ; l'écran de mesure lit le détail à la fin de chaque image
    /// (<see cref="Prendre"/>) et écrit les 5 images les plus longues avec leur phase. Éteint hors mesure : rien n'est noté ni alloué.
    /// </summary>
    public static class Mesure
    {
        public static bool Actif;
        /// <summary>Phase en cours (« avant-match », « clic Regarder », « entrée plan 0 »…), écrite avec chaque image.</summary>
        public static string Phase = "";
        static readonly Dictionary<string, double> sections = new Dictionary<string, double>();
        static readonly List<string> ordre = new List<string>();

        public struct Bloc : IDisposable
        {
            readonly string nom; readonly long t0;
            public Bloc(string nom) { this.nom = nom; t0 = Stopwatch.GetTimestamp(); }
            public void Dispose()
            {
                if (nom == null) return;
                Noter(nom, (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency);
            }
        }

        /// <summary>using (Mesure.Section("stade.activer")) { … } : durée ajoutée à l'image en cours (rien hors mesure).</summary>
        public static Bloc Section(string nom) => Actif ? new Bloc(nom) : default;

        public static void Noter(string nom, double ms)
        {
            if (!Actif) return;
            if (sections.TryGetValue(nom, out var v)) sections[nom] = v + ms; else { sections[nom] = ms; ordre.Add(nom); }
        }

        /// <summary>Sections notées depuis le dernier appel (« nom 12.3 ms, … »), puis remise à zéro ; total : leur somme en ms.</summary>
        public static string Prendre(out double total)
        {
            total = 0;
            if (ordre.Count == 0) return "";
            var sb = new StringBuilder();
            foreach (var n in ordre)
            {
                double ms = sections[n]; total += ms;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(n).Append(' ').Append(ms.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append(" ms");
            }
            sections.Clear(); ordre.Clear();
            return sb.ToString();
        }
    }
}
