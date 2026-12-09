using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /// <summary>Une série récente de l'adversaire (tableau du tournoi en cours ou du précédent).</summary>
    public sealed class SerieRecente { public string Contre, ContreNom, Epreuve; public bool Gagne; public int Wa, Wb; }

    /// <summary>Un réglage de tactique conseillé : clé (tempo, press, boost, style, demo), valeur conseillée, valeur actuelle, raison (clé de texte).</summary>
    public sealed class ChangementTactique { public string K, V, Avant, Raison; }

    /// <summary>
    /// Rapport d'avant-match sur l'adversaire (P17). Ce que l'analyste a vu, avec une fiabilité (0 à 100) qui dépend de la connaissance
    /// des joueurs adverses (S.Know), du niveau de l'analyste et de la salle d'analyse. Plus elle est basse, plus les attributs estimés
    /// sont bruités et plus le style de jeu peut être mal lu : le rapport peut se tromper, et il le dit.
    /// </summary>
    public sealed class RapportAdverse
    {
        public Equipe Adv;
        public int Fiabilite, NiveauAnalyste, Marge;
        public string Analyste;
        /// <summary>Style d'attaque lu (pass, solo, mix, aer, long) et intensité lue (agressif, patient, bloc, equilibre).</summary>
        public string Style, Intensite;
        /// <summary>Vrai si l'analyste a bien lu le style et l'intensité (pour les tests ; l'écran ne le montre pas).</summary>
        public bool StyleJuste, IntensiteJuste;
        /// <summary>Joueur dangereux : identifiant, note estimée, son point fort estimé (clé d'attribut).</summary>
        public string Dangereux, DangerAtout;
        public int DangerNote;
        /// <summary>Moyenne estimée des titulaires sur 6 attributs (aer, def, rot, bst, tir, pas), les 2 plus faibles et le plus fort.</summary>
        public Dictionary<string, double> Estimes = new Dictionary<string, double>();
        public List<string> Faibles = new List<string>();
        public string Fort;
        public List<SerieRecente> Recents = new List<SerieRecente>();
        public List<ChangementTactique> Reco = new List<ChangementTactique>();
        public int V => Recents.Count(r => r.Gagne);
    }

    public sealed partial class Carriere
    {
        public static readonly string[] RAP_ATTR = { "aer", "def", "rot", "bst", "tir", "pas" };
        static readonly string[] RAP_STYLES = { "pass", "solo", "mix", "aer", "long" }, RAP_INT = { "agressif", "patient", "bloc", "equilibre" };

        /// <summary>Intensité réelle d'une tactique : pression ou tempo hauts = agressif ; pression basse = bloc (jeu de contre) ; tempo lent = patient.</summary>
        public static string Intensite(Tactique t) => t.Press == 2 || t.Tempo == 2 ? "agressif" : t.Press == 0 ? "bloc" : t.Tempo == 0 ? "patient" : "equilibre";

        /// <summary>Fiabilité du rapport : connaissance moyenne des titulaires adverses, niveau de l'analyste (4 sans analyste), salle d'analyse.</summary>
        public int FiabiliteRapport(Equipe o)
        {
            var ps = o.Starters.Where(id => Pl(id) != null).ToList();
            double k = ps.Count > 0 ? ps.Average(id => Know(id)) : 0;
            return (int)RoundJs(Clamp(8 + k * .5 + (SkillOf("analyst") - 4) * 2.5 + InstNiv("ana") * 4, 5, 97));
        }

        /// <summary>Graine du rapport : même rapport toute la semaine, sans toucher au hasard principal.</summary>
        long GraineRapport(string id)
        {
            ulong h = 1469598103934665603UL;
            foreach (char ch in id ?? "") { h ^= ch; h *= 1099511628211UL; }
            long s = (S.Seed ?? 1) * 31 + S.Season * 1009 + S.Week * 53 + (long)(h % 1000003);
            return 1 + Math.Abs(s % 2147483645);
        }

        /// <summary>Le rapport sur un adversaire (lecture seule : rien n'est changé dans la partie, le hasard principal n'est pas touché).</summary>
        public RapportAdverse Rapport(Equipe o)
        {
            var r = new RapportAdverse { Adv = o, Fiabilite = FiabiliteRapport(o), NiveauAnalyste = SkillOf("analyst"), Analyste = StaffOf("analyst")?.Name };
            var h = new Hasard(GraineRapport(o.Id));
            double err = (100 - r.Fiabilite) / 100.0;
            double sd = err * 4.5; r.Marge = (int)Math.Ceiling(sd * 1.5);
            double Est(double v) => Clamp(v + h.Gauss() * sd, 1, 20);

            // style et intensité : mal lus avec une probabilité qui grandit quand la fiabilité baisse
            string vraiS = o.Tac.Style ?? "mix", vraiI = Intensite(o.Tac);
            r.Style = h.Rnd() < err * .6 ? h.Pick(RAP_STYLES.Where(x => x != vraiS).ToList()) : vraiS;
            r.Intensite = h.Rnd() < err * .6 ? h.Pick(RAP_INT.Where(x => x != vraiI).ToList()) : vraiI;
            r.StyleJuste = r.Style == vraiS; r.IntensiteJuste = r.Intensite == vraiI;

            // attributs estimés des titulaires
            var ps = o.Starters.Select(id => Pl(id)).Where(p => p != null).ToList();
            var est = new Dictionary<string, double[]>();
            foreach (var p in ps) { var a = new double[Attr.Nombre]; for (int k = 0; k < Attr.Nombre; k++) a[k] = Est(p.A[k]); est[p.Id] = a; }
            foreach (var c in RAP_ATTR) { int i = Attr.Indice(c); r.Estimes[c] = ps.Count > 0 ? ps.Average(p => est[p.Id][i]) : 10; }
            var ord = RAP_ATTR.OrderBy(c => r.Estimes[c]).ToList();
            r.Faibles = ord.Take(2).ToList(); r.Fort = ord[ord.Count - 1];

            // joueur dangereux : menace estimée (frappe, aérien, dribble, vitesse, mécaniques) et buts de la saison (publics)
            string[] menace = { "tir", "aer", "dri", "vit", "fla" }; double[] mp = { .3, .25, .2, .15, .1 };
            double best = -1;
            foreach (var p in ps)
            {
                var a = est[p.Id]; double s = 0;
                for (int k = 0; k < menace.Length; k++) s += a[Attr.Indice(menace[k])] * mp[k];
                if (p.Ss != null && p.Ss.Gp > 0) s += Math.Min(3, (double)p.Ss.G / p.Ss.Gp * 2);
                if (s > best) { best = s; r.Dangereux = p.Id; r.DangerAtout = menace.OrderByDescending(m => a[Attr.Indice(m)]).First(); r.DangerNote = (int)RoundJs(Clamp(a.Select((v, k) => v * Attr.Poids[k]).Sum() / Attr.Poids.Sum() * 5.2 - 2, 1, 99)); }
            }

            // tendances : ses dernières séries (tournoi en cours, puis le précédent), les plus récentes d'abord
            foreach (var (br, nom) in new[] { (S.Event?.Br, S.Event?.Name), (S.LastEvent?.Br, S.LastEvent?.Name) })
            {
                if (br == null) continue;
                for (int i = br.Rounds.Count - 1; i >= 0 && r.Recents.Count < 5; i--)
                    foreach (var m in br.Rounds[i])
                    {
                        if (m.W == null || (m.A != o.Id && m.B != o.Id) || r.Recents.Count >= 5) continue;
                        bool a = m.A == o.Id; var c = Team(a ? m.B : m.A);
                        r.Recents.Add(new SerieRecente { Contre = c?.Id, ContreNom = c?.Name, Epreuve = nom, Gagne = m.W == o.Id, Wa = a ? m.Wa : m.Wb, Wb = a ? m.Wb : m.Wa });
                    }
            }

            // recommandation : d'après ce que l'analyste a vu (un rapport faux peut donc mal conseiller)
            var u = U(); var tac = u?.Tac ?? new Tactique();
            var vus = new HashSet<string>();
            void Conseil(string k, string v, string raison)
            {
                if (!vus.Add(k)) return;
                string av = ValeurTactique(tac, k);
                if (av != v) r.Reco.Add(new ChangementTactique { K = k, V = v, Avant = av, Raison = raison });
            }
            string f = r.Faibles.Count > 0 ? r.Faibles[0] : "def";
            if (f == "def" || f == "rot") Conseil("tempo", "2", "def");
            else if (f == "bst") Conseil("boost", "2", "bst");
            else if (f == "aer") Conseil("style", "aer", "aer");
            else Conseil("press", "2", "pas");
            // contre une équipe agressive, ne pas lui offrir de contres (le moteur en donne quand l'équipe qui perd le ballon presse haut)
            if (r.Intensite == "agressif") Conseil("press", "1", "agressif");
            else if (r.Intensite == "bloc") Conseil("style", "pass", "bloc");
            else if (r.Intensite == "patient") Conseil("press", "2", "patient");
            return r;
        }

        /// <summary>Valeur d'un réglage de tactique en texte (comme l'écran Tactique).</summary>
        public static string ValeurTactique(Tactique t, string k) =>
            k == "tempo" ? t.Tempo.ToString() : k == "press" ? t.Press.ToString() : k == "boost" ? t.Boost.ToString() : k == "demo" ? t.Demo.ToString() : k == "style" ? t.Style : t.Kick;

        /// <summary>Applique les réglages conseillés à la tactique du club (un clic sur « Appliquer »).</summary>
        public void AppliquerReco(RapportAdverse r)
        {
            var t = U()?.Tac; if (t == null || r == null) return;
            foreach (var c in r.Reco)
                switch (c.K)
                {
                    case "tempo": t.Tempo = int.Parse(c.V); break;
                    case "press": t.Press = int.Parse(c.V); break;
                    case "boost": t.Boost = int.Parse(c.V); break;
                    case "demo": t.Demo = int.Parse(c.V); break;
                    case "style": t.Style = c.V; break;
                }
        }
    }
}
