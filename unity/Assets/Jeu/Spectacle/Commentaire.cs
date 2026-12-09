using System;
using System.Collections.Generic;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;

namespace Kickdrive.Spectacle
{
    /// <summary>Commentaire façon caster (castLines de js/spectacle/commentaire.js) : pour chaque événement du moteur, une ou deux
    /// répliques du commentateur (C) et parfois une remarque du consultant (A). Les répliques sont dans les fichiers de langue
    /// (clés u.cast.*, variantes séparées par « | »). Le tirage des variantes utilise son propre hasard, jamais celui du moteur.</summary>
    public sealed class Commentaire
    {
        public struct Replique { public bool Consultant; public string Txt; }

        readonly Random R = new Random();
        readonly int[] sh = new int[2];
        int quiet; bool min1, s30;
        readonly Dictionary<string, int> gp = new Dictionary<string, int>();

        /// <summary>Remet l'état à zéro pour une nouvelle manche.</summary>
        public void Nouvelle() { sh[0] = sh[1] = 0; quiet = 0; min1 = s30 = false; gp.Clear(); }

        /// <summary>Tirage des variantes sans répétition rapprochée (P16) ; le duo de casters peut donner le sien pour partager la mémoire.</summary>
        public Tirage Tir = new Tirage(Environment.TickCount);

        string Pk(string cle, params (string, object)[] v) => Tir.Pk(cle, v);

        static string N(EnJeu x) => x?.P?.Nom ?? "";

        public List<Replique> Lignes(Manche g, Evenement ev)
        {
            var o = new List<Replique>();
            void C(string t) => o.Add(new Replique { Txt = t });
            void A(string t) => o.Add(new Replique { Consultant = true, Txt = t });
            string T(int i) => g.S[i].T.Name ?? "";
            string Ts(int i) => g.S[i].T.Short ?? T(i);
            int s = ev.Side < 0 ? 0 : ev.Side, op = 1 - s;
            var sc = ev.Sc ?? g.Sc;
            double left = 300 - ev.TEnd; string sub = ev.Sub ?? "", scT = $"{sc[0]}–{sc[1]}";

            if (ev.Chg != null)
                foreach (var f in ev.Chg) C(Pk("u.cast.chg", ("t", Ts(f.Side)), ("T", T(f.Side)), ("i", N(f.In)), ("o", N(f.Out))));

            switch (ev.Kind)
            {
                case "kick":
                {
                    string k = N(ev.Act), opp = N(ev.Opp);
                    string cle = sub == "speedflip" ? "u.cast.kick.speedflip" : sub == "fake" ? "u.cast.kick.fake" : "u.cast.kick";
                    C(Pk(cle, ("k", k), ("o", opp), ("t", Ts(op))));
                    if (ev.Far) C(Pk("u.cast.kick.far", ("t", Ts(op))));
                    if (ev.Ot) C(Pk("u.cast.kick.ot"));
                    quiet++;
                    break;
                }
                case "prog":
                {
                    string f = N(ev.From), r = N(ev.Act); quiet++;
                    string cle = "u.cast.prog." + sub;
                    if (sub == "" || !Langue.Existe(cle)) cle = "u.cast.prog";
                    C(Pk(cle, ("f", f), ("r", r), ("s", Ts(s)), ("t", Ts(op))));
                    if (ev.Z == 2) C(Pk("u.cast.prog.z2", ("s", Ts(s)), ("t", Ts(op))));
                    if (ev.Steal != null) A(Pk("u.cast.prog.steal", ("j", N(ev.Steal)), ("t", Ts(op))));
                    break;
                }
                case "lost":
                {
                    string c = N(ev.Act), f = N(ev.From); quiet++;
                    string cle = sub == "fifty" ? "u.cast.lost.fifty" : sub == "intercept" ? "u.cast.lost.intercept" : "u.cast.lost";
                    C(Pk(cle, ("c", c), ("f", f), ("s", Ts(s))));
                    if (ev.Ctr) C(Pk("u.cast.lost.ctr", ("s", Ts(s)), ("t", Ts(op))));
                    break;
                }
                case "demo":
                {
                    quiet = 0;
                    C(Pk("u.cast.demo", ("a", N(ev.Act)), ("c", N(ev.Target))));
                    if (R.NextDouble() < .5) A(Pk("u.cast.demo.an", ("t", Ts(ev.Target != null && g.S[0].Pl.Contains(ev.Target) ? 0 : 1))));
                    break;
                }
                case "miss":
                    C(Pk("u.cast.miss", ("a", N(ev.Act)), ("c", N(ev.Target)))); quiet++;
                    break;
                case "save":
                {
                    quiet = 0; string h = N(ev.Shooter), k = N(ev.Keeper); sh[s]++; sh[op] = 0;
                    string cle = sub == "miss" ? "u.cast.save.miss" : ev.Contre ? "u.cast.save.contre" : sub == "bigsave" ? "u.cast.save.bigsave" : sub == "airsave" ? "u.cast.save.airsave" : "u.cast.save";
                    C(Pk(cle, ("h", h), ("k", k), ("K", k.ToUpperInvariant()), ("t", Ts(op))));
                    if (ev.Long && sub != "miss") C(Pk("u.cast.save.long", ("h", h)));
                    if (ev.Reb) C(Pk("u.cast.save.reb"));
                    if (sh[s] >= 3) A(Pk("u.cast.save.pression", ("s", Ts(s)), ("n", sh[s]), ("t", Ts(op))));
                    break;
                }
                case "goal":
                {
                    quiet = 0; sh[0] = sh[1] = 0; string n = N(ev.Act);
                    gp.TryGetValue(n, out int nb); gp[n] = ++nb;
                    string cle = "u.cast.goal." + sub;
                    if (sub == "" || !Langue.Existe(cle)) cle = "u.cast.goal";
                    C(Pk("u.cast.but", ("x", Pk(cle, ("n", n), ("N", n.ToUpperInvariant())))));
                    if (ev.WasOT) C(Pk("u.cast.goal.or", ("T", T(s)), ("sc", scT)));
                    else if (ev.Buzzer) C(Pk("u.cast.goal.buzzer", ("n", n)));
                    else if (sc[s] == sc[op]) C(Pk("u.cast.goal.egal", ("sc", scT)));
                    else if (sc[s] == sc[op] + 1 && left < 60) C(Pk("u.cast.goal.reprend", ("T", T(s)), ("n", Math.Max(1, (int)Math.Round(left)))));
                    else if (sc[s] - sc[op] >= 3) C(Pk("u.cast.goal.lourd", ("sc", scT), ("T", T(op))));
                    if (nb == 3) C(Pk("u.cast.goal.triple", ("n", n)));
                    string why = ev.Assist != null ? Pk("u.cast.why.assist", ("j", N(ev.Assist)))
                        : ev.Ctr ? Pk("u.cast.why.ctr", ("t", Ts(op)))
                        : sub == "open" ? Pk("u.cast.why.open", ("t", Ts(op)))
                        : ev.Xg > .45 ? Pk("u.cast.why.xgh")
                        : ev.Xg > 0 && ev.Xg < .18 ? Pk("u.cast.why.xgl") : null;
                    if (why != null && R.NextDouble() < .8) A(why);
                    break;
                }
            }

            if (ev.Kind != "goal" && ev.Kind != "save" && quiet >= 8 && R.NextDouble() < .5)
            {
                quiet = 0;
                int p0 = (int)Math.Round(g.Pt[0] / Math.Max(1, g.Pt[0] + g.Pt[1]) * 100);
                string x = g.Shots[1] > g.Shots[0] ? Langue.Tx("u.cast.calme.cadre", ("t", Ts(1))) : Langue.Tx("u.cast.calme.usage", ("t", Ts(0)));
                A(Pk("u.cast.calme", ("a", Ts(0)), ("p", p0), ("x", x), ("s0", g.Shots[0]), ("s1", g.Shots[1]),
                    ("u", g.Shots[0] >= g.Shots[1] ? Ts(0) : Ts(1)), ("r", Ts(R.Next(2)))));
            }
            if (!g.Ot && !min1 && left <= 60 && left > 30) { min1 = true; C(Pk("u.cast.min1", ("sc", scT))); }
            if (!g.Ot && !s30 && left <= 30 && left > 0)
            {
                s30 = true;
                C(sc[0] == sc[1] ? Pk("u.cast.s30.egal") : Pk("u.cast.s30", ("T", T(sc[0] > sc[1] ? 1 : 0))));
            }
            if (ev.Ot && ev.Kind != "kick") C(Pk("u.cast.ot"));
            return o;
        }
    }
}
