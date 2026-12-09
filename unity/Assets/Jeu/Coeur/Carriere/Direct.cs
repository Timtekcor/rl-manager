using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Moteur;

namespace Kickdrive.Coeur.Carriere
{
    /// <summary>La série du joueur regardée en direct (objet M de js/ecrans/match.js) : manche par manche, pas à pas,
    /// avec les mêmes appels au moteur que la version navigateur (startLiveGame, endLiveGame, simRestSeries, finishSeries).
    /// Votre équipe est toujours le côté 0.</summary>
    public sealed partial class SerieDirecte
    {
        readonly Carriere C;
        public readonly Rencontre M;
        public readonly Equipe U, O;
        public readonly int Bo;
        public int Wa, Wb;
        public readonly List<int[]> Games = new List<int[]>();
        public readonly List<MancheJouee> Manches = new List<MancheJouee>();
        /// <summary>Manche en cours (null avant le coup d'envoi et entre deux manches), ses événements, et la dernière manche finie.</summary>
        public Manche G, Last;
        public List<Evenement> Feed = new List<Evenement>();
        ContexteMatch ctx;
        public bool Terminee { get; private set; }

        public SerieDirecte(Carriere c)
        {
            C = c; var S = c.S;
            M = c.UserMatch();
            U = c.U(); O = c.Team(M.A == S.User ? M.B : M.A);
            Bo = Carriere.BoFor(S.Event.Br, S.Event.Br.Rounds.Count - 1);
        }

        public int Need => (Bo + 1) / 2;
        public bool Finie => Wa >= Need || Wb >= Need;

        /// <summary>startLiveGame : une manche neuve, prête à jouer pas à pas.</summary>
        public Manche Commencer()
        {
            var S = C.S;
            ctx = new ContexteMatch { Lan = S.Event.Lan, N = S.Event.N ?? 3 };
            G = C.M.NouvelleManche(U, O, ctx);
            Feed = new List<Evenement>();
            Brancher();
            return G;
        }

        /// <summary>Le pas suivant de la manche en cours (null quand elle est finie).</summary>
        public Evenement Pas()
        {
            if (G == null) return null;
            Bord?.Ignorer();
            var ev = G.Step();
            if (ev != null) { Feed.Add(ev); Noter(ev); }
            return ev;
        }

        /// <summary>endLiveGame (et « Finir la manche ») : on joue ce qui reste, puis notes, fatigue et réglage de l'ordinateur.</summary>
        public Manche FinirManche()
        {
            var g = G; if (g == null) return null;
            if (Bord != null) { Bord.Ignorer(); Bord.PeutMoment = null; }
            while (!g.Done) Pas();
            C.M.PostGame(g, ctx);
            C.M.AiAdjust(O, g.Sc[1] < g.Sc[0]);
            Games.Add((int[])g.Sc.Clone());
            if (g.Sc[0] > g.Sc[1]) Wa++; else Wb++;
            Manches.Add(new MancheJouee { G = g, Evs = Feed });
            Clore(g);
            Last = g; G = null; Bord = null;
            return g;
        }

        /// <summary>simRestSeries : les manches qui restent, sans les regarder.</summary>
        public void SimulerFin()
        {
            MomentsActifs = false;
            if (G != null) FinirManche();
            while (!Finie) { Commencer(); FinirManche(); }
        }

        /// <summary>finishSeries : moral, gain du match, résultat dans le tableau, puis la suite du tournoi.</summary>
        public SerieJouee Terminer()
        {
            if (Terminee) return null;
            Terminee = true;
            var S = C.S; bool won = Wa > Wb; bool uA = M.A == S.User;
            C.M.SeriesAfter(U, O, won);
            C.GainSerie(won, Wa, O);
            M.Wa = uA ? Wa : Wb; M.Wb = uA ? Wb : Wa;
            M.Games = Games.Select(s => uA ? (int[])s.Clone() : new[] { s[1], s[0] }).ToList();
            M.W = won ? S.User : O.Id;
            var r = new SerieJouee
            {
                Adv = O, Event = S.Event.Name, Bo = Bo, Wa = Wa, Wb = Wb,
                Tac = new Tactique { Style = U.Tac.Style, Kick = U.Tac.Kick, Tempo = U.Tac.Tempo, Press = U.Tac.Press, Boost = U.Tac.Boost, Demo = U.Tac.Demo },
            };
            r.Manches.AddRange(Manches);
            r.Decisions.AddRange(Decisions);
            C.ProgressEvent();
            C.PresseVerifier();
            return r;
        }
    }
}
