using System.Collections.Generic;
using Kickdrive.Coeur.Commun;
using UnityEngine;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Portraits réalistes générés par IA (Resources/Visages/001 à NNN) : des personnes qui n'existent pas
    /// (FLUX.1 schnell, Apache 2.0, voir Resources/Visages/CREDITS.md). Comme js/commun/visages.js :
    /// chaque joueur ou membre du staff garde un visage libre, mémorisé dans la sauvegarde (S.vis) ;
    /// jamais deux pareils en même temps ; plus de visage libre : médaillon à initiales.
    /// </summary>
    public static class Visages
    {
        /// <summary>Nombre d'images dans Resources/Visages (NVIS de la version navigateur).</summary>
        public const int N = 120;

        static readonly Dictionary<int, Texture2D> cache = new Dictionary<int, Texture2D>();

        /// <summary>hsh de la version navigateur (FNV-1a 32 bits), pour retrouver les mêmes visages.</summary>
        internal static uint Hsh(string s)
        {
            uint h = 2166136261;
            foreach (char c in s) { h ^= c; h *= 16777619; }
            return h;
        }

        /// <summary>Numéro du visage (1 à N) de ce joueur ou membre du staff, 0 = aucun.</summary>
        public static int De(string id)
        {
            var S = Jeu.I?.C?.S;
            if (S == null || string.IsNullOrEmpty(id)) return 0;
            // une légende partie à la retraite garde sa photo tant qu'elle n'a pas été rendue à un nouveau joueur
            if (S.Autres.Get("vis") is JsonObjet V0 && V0.Get(id) is JsonNombre garde) return garde.Entier;
            if (!Vivant(S, id)) return 0;
            if (!(S.Autres.Get("vis") is JsonObjet V)) { V = new JsonObjet(); S.Autres["vis"] = V; }
            var pris = Pris(V);
            if (pris.Count >= N)
            {
                foreach (var k in new List<string>(V.Cles)) if (!Vivant(S, k)) V.Retirer(k);
                pris = Pris(V);
            }
            long h = Hsh("v" + id);
            for (int i = 0; i < N; i++)
            {
                int n = (int)((h + i) % N) + 1;
                if (!pris.Contains(n)) { V[id] = JsonNoeud.De(n); return n; }
            }
            return 0;
        }

        /// <summary>Peut recevoir une photo : joueur, membre du staff, ou jeune de votre académie (même système de portrait partout).</summary>
        static bool Vivant(Kickdrive.Coeur.Carriere.Partie S, string id)
        {
            if (S.Players.Contient(id) || S.Staff.Contient(id)) return true;
            var C = Jeu.I?.C;
            return C != null && C.S == S && S.User != null && C.EstJeuneAcademie(id);
        }

        static HashSet<int> Pris(JsonObjet V)
        {
            var s = new HashSet<int>();
            foreach (var k in V.Cles) if (V.Get(k) is JsonNombre n) s.Add(n.Entier);
            return s;
        }

        /// <summary>Image du visage n (null si absente).</summary>
        public static Texture2D Image(int n)
        {
            if (n <= 0) return null;
            if (!cache.TryGetValue(n, out var t)) { using (Kickdrive.Spectacle.Mesure.Section("visage.chargement")) cache[n] = t = Resources.Load<Texture2D>("Visages/" + n.ToString("000")); }
            return t;
        }
    }
}
