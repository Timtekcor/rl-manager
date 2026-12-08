using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Moteur
{
    /// <summary>
    /// Moteur de match, portage de js/moteur/joueurs.js et match.js. Zone « majeur » : aucune règle ne change pendant le portage,
    /// une différence avec la référence (unity/Tests/Reference) est un bug.
    /// Le moteur ne lit jamais la partie en cours : celui qui l'utilise le branche (Pl, JoueurHumain, ApresSerie, EstImport, BonusVehicule).
    /// </summary>
    public sealed partial class MoteurMatch
    {
        public readonly Hasard H;

        /// <summary>MOTEUR.pl : le joueur d'identifiant id (la carrière branche ses joueurs).</summary>
        public Func<string, Joueur> Pl;
        /// <summary>MOTEUR.joueur : direction humaine de l'équipe (carrière), null pour l'ordinateur.</summary>
        public Func<Equipe, Direction> JoueurHumain;
        /// <summary>MOTEUR.apresSerie : effets d'une série sur la partie.</summary>
        public Action<Equipe, Equipe, bool> ApresSerie;
        /// <summary>Point d'observation : appelé à la fin de PostGame pour chaque manche jouée (tests d'équilibrage, SaisonBornesTests).
        /// Ne doit rien changer à la partie ni tirer de hasard ; null par défaut.</summary>
        public Action<Manche, ContexteMatch> ApresManche;
        /// <summary>isImport (carriere/donnees.js) ; null = aucun importé.</summary>
        public Func<Joueur, Equipe, bool> EstImport;
        /// <summary>IMPORTS_MAX ; 3 quand la carrière ne le donne pas.</summary>
        public int ImportsMax = 3;
        /// <summary>vehBonus(p, k) (carriere/economie.js) ; null = aucun bonus.</summary>
        public Func<Joueur, int, double> BonusVehicule;

        public MoteurMatch(Hasard h) { H = h; }

        /// <summary>jr(t, id) : seul accès du moteur aux joueurs.</summary>
        public Joueur Jr(Equipe t, string id) => t.Joueurs != null ? t.Joueurs[id] : Pl(id);

        /// <summary>dirige(t) : direction humaine de l'équipe, sinon null.</summary>
        public Direction Dirige(Equipe t) => t.Manager ?? JoueurHumain?.Invoke(t);

        static double Chem(Joueur p, string autre) => p.Chem.TryGetValue(autre, out var v) ? v : 15;

        /// <summary>ovr(p, role) : note du joueur dans un rôle (son rôle par défaut).</summary>
        public static int Ovr(Joueur p, string role = null)
        {
            var rw = Roles.Poids[role ?? p.Role];
            double s = 0, w = 0;
            for (int k = 0; k < Attr.Nombre; k++) { double ww = Attr.Poids[k] + rw[k]; s += p.A[k] * ww; w += ww; }
            return (int)RoundJs(Clamp(s / w * 5.2 - 2, 1, 99));
        }

        /// <summary>fixStarters(t) : titulaires complétés et remis en règle (au plus ImportsMax importés pour une équipe dirigée).</summary>
        public void FixStarters(Equipe t)
        {
            t.Starters = t.Starters.Where(id => t.Roster.Contains(id)).ToList();
            var J = Dirige(t);
            bool Imp(string id) => EstImport != null && EstImport(Jr(t, id), t);
            int max = ImportsMax;
            double ParNoteDesc(string a, string b) => Ovr(Jr(t, b)) - Ovr(Jr(t, a));
            if (J != null)
            {
                int n = t.Starters.Count(Imp);
                if (n > max)
                {
                    var sorts = TriJs.Trier(t.Starters.Where(Imp).ToList(), (a, b) => Ovr(Jr(t, a)) - Ovr(Jr(t, b)));
                    foreach (var id in sorts)
                    {
                        if (n <= max) break;
                        var loc = TriJs.Trier(t.Roster.Where(x => !t.Starters.Contains(x) && !Imp(x)).ToList(), ParNoteDesc).FirstOrDefault();
                        if (loc == null) break;
                        t.Starters[t.Starters.IndexOf(id)] = loc; n--;
                    }
                }
            }
            if (J == null || t.Starters.Count < 3)
            {
                var rest = TriJs.Trier(t.Roster.Where(id => !t.Starters.Contains(id)).ToList(), ParNoteDesc);
                if (J == null) t.Starters = TriJs.Trier(t.Roster.ToList(), ParNoteDesc).Take(3).ToList();
                else
                    while (t.Starters.Count < 3 && rest.Count > 0)
                    {
                        int n = t.Starters.Count(Imp), i = n >= max ? rest.FindIndex(id => !Imp(id)) : 0;
                        if (i < 0) i = 0;
                        t.Starters.Add(rest[i]); rest.RemoveAt(i);
                    }
            }
        }

        /// <summary>teamOvr(t) : note moyenne des titulaires dans leur rôle.</summary>
        public int TeamOvr(Equipe t) => (int)RoundJs(Avg(t.Starters.Select(id => (double)Ovr(Jr(t, id), t.RoleDe(id)))));

        string RoleJoue(Equipe t, string id) => t.RoleDe(id) ?? Jr(t, id).Role;

        /// <summary>trioSyn(t) : synergie du trio de titulaires.</summary>
        public int TrioSyn(Equipe t)
        {
            var ids = t.Starters;
            if (ids.Count < 3) return 0;
            var pr = new[] { (0, 1), (0, 2), (1, 2) }.Select(ij => Chem(Jr(t, ids[ij.Item1]), ids[ij.Item2]));
            var roles = ids.Select(id => RoleJoue(t, id)).ToList();
            int d = roles.Distinct().Count();
            double s = Avg(pr) * .75 + (d == 3 ? 12 : d == 2 ? 4 : -10) + Avg(ids.Select(id => Jr(t, id).A[Attr.Com])) * 1.1;
            if (!roles.Contains("AN") && !roles.Contains("PO")) s -= 7;
            return (int)RoundJs(Clamp(s, 0, 100));
        }
    }
}
