using System.Collections.Generic;
using System.Linq;

namespace Kickdrive.EnLigne
{
    public enum TypeEvenement { Tir, Arret, But, Demo }

    public struct Evenement
    {
        public int Action;
        public int Cote;
        public TypeEvenement Type;
        public override string ToString() => $"{Action}:{Cote}:{Type}";
    }

    public sealed class ResultatMatch
    {
        public int ButsA, ButsB;
        public List<Evenement> Evenements = new List<Evenement>();
        /// <summary>0 = A gagne, 1 = B gagne. Pas de nul : prolongation au but en or.</summary>
        public int Vainqueur => ButsA > ButsB ? 0 : 1;
        /// <summary>Empreinte du match : deux machines qui ont joué le même match ont la même.</summary>
        public long Empreinte()
        {
            long h = 17;
            unchecked { foreach (var e in Evenements) h = h * 31 + e.Action * 7 + e.Cote * 3 + (int)e.Type; h = h * 31 + ButsA * 101 + ButsB; }
            return h;
        }
    }

    public interface IMoteurMatch
    {
        ResultatMatch Jouer(EquipePubliee a, EquipePubliee b, long graine, IReadOnlyList<EntreeJournal> journal);
    }

    /// <summary>
    /// Moteur de remplacement pour le prototype, en attendant le port de js/moteur/ en C# (étape U1, Kickdrive.Coeur).
    /// Entiers seulement : résultat identique sur tous les PC et sur le serveur.
    /// Pour brancher le vrai moteur : une autre classe qui implémente IMoteurMatch.
    /// </summary>
    public sealed class MoteurSimplifie : IMoteurMatch
    {
        public const int Actions = 60, ActionsProlongation = 20;

        public ResultatMatch Jouer(EquipePubliee a, EquipePubliee b, long graine, IReadOnlyList<EntreeJournal> journal)
        {
            var h = new Hasard(graine);
            var tac = new[] { new Tactique(), new Tactique() };
            var eq = new[] { a, b };
            var parAction = (journal ?? new List<EntreeJournal>())
                .Where(x => x != null && (x.Cote == 0 || x.Cote == 1))
                .GroupBy(x => x.Action).ToDictionary(g => g.Key, g => g.ToList());
            var r = new ResultatMatch();
            int total = Actions;
            for (int i = 0; i < total; i++)
            {
                if (parAction.TryGetValue(i, out var cs))
                    foreach (var c in cs) tac[c.Cote].Appliquer(Consigne.Nettoyer(c.Consigne));

                JouerAction(i, h, eq, tac, r);

                if (i == total - 1 && r.ButsA == r.ButsB && total < Actions + 5 * ActionsProlongation) total += ActionsProlongation;   // prolongation
                if (total > Actions && r.ButsA != r.ButsB) break;                         // but en or
            }
            if (r.ButsA == r.ButsB) { if (h.Entier(2) == 0) r.ButsA++; else r.ButsB++; }   // tirs au but (rare)
            return r;
        }

        static void JouerAction(int i, Hasard h, EquipePubliee[] eq, Tactique[] tac, ResultatMatch r)
        {
            // possession : la meilleure équipe et le pressing l'emportent plus souvent
            int fa = Force(eq[0], tac[0]) + tac[0].Pressing * 15, fb = Force(eq[1], tac[1]) + tac[1].Pressing * 15;
            int att = h.Entier(fa + fb) < fa ? 0 : 1, def = 1 - att;

            // démolition : le défenseur peut casser l'action (plus souvent avec démos fortes)
            if (h.Chance(20 + tac[def].Demos * 25)) { r.Evenements.Add(new Evenement { Action = i, Cote = def, Type = TypeEvenement.Demo }); return; }

            // tir : tempo et boost poussent à tirer, style long tire plus mais moins bien
            int chanceTir = 220 + tac[att].Tempo * 60 + tac[att].Boost * 30 + (tac[att].Style == StyleJeu.Long ? 80 : 0);
            if (!h.Chance(chanceTir)) return;
            r.Evenements.Add(new Evenement { Action = i, Cote = att, Type = TypeEvenement.Tir });

            int ecart = Attaque(eq[att], tac[att]) - Defense(eq[def], tac[def]);
            int chanceBut = Borne(300 + ecart * 6 - (tac[att].Style == StyleJeu.Long ? 60 : 0), 80, 700);
            if (h.Chance(chanceBut))
            {
                if (att == 0) r.ButsA++; else r.ButsB++;
                r.Evenements.Add(new Evenement { Action = i, Cote = att, Type = TypeEvenement.But });
            }
            else r.Evenements.Add(new Evenement { Action = i, Cote = def, Type = TypeEvenement.Arret });

        }

        static int Force(EquipePubliee e, Tactique t) => e.Note * 10 + e.Chimie * 15 + (t.Tempo - 1) * 10;
        static int Attaque(EquipePubliee e, Tactique t) => Moyenne(e, Poste.Attaquant, 3) + (t.Style == StyleJeu.Solo ? 4 : t.Style == StyleJeu.Passes ? 2 : 0) + e.Chimie;
        static int Defense(EquipePubliee e, Tactique t) => Moyenne(e, Poste.Defenseur, 3) + (2 - t.Tempo) * 2 + e.Chimie;

        /// <summary>Moyenne des notes, le poste favori comptant poids fois.</summary>
        static int Moyenne(EquipePubliee e, Poste p, int poids)
        {
            int s = 0, n = 0;
            foreach (var j in e.Joueurs) { int w = j.Poste == p ? poids : 1; s += j.Note * w; n += w; }
            return n == 0 ? 0 : s / n;
        }

        static int Borne(int v, int min, int max) => v < min ? min : v > max ? max : v;
    }
}
