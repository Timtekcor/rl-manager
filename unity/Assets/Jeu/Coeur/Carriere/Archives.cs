using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /* =====================================================================================================================
       P21 · Archives des saisons (#427) : un résumé compact de chaque saison (quelques centaines d'octets), écrit au début de
       newSeason. Les noms sont copiés (clubs renommés, joueurs retraités). Une sauvegarde d'avant P21 reconstruit ce qu'elle peut
       depuis S.Hist (parcours du club), S.Troph (titres du manager), le palmarès du circuit P14 et le journal du mercato P13.
       Les noms d'épreuves sont en français (comme S.Hist) : l'écran les traduit avec Langue.Coeur.
       ===================================================================================================================== */

    /// <summary>Une ligne d'archive : nom (joueur, club ou épreuve), club, valeur (points, note, place, buts selon la liste).</summary>
    public sealed class ArchiveNom { public string Nom, Club; public double V; }

    /// <summary>Un Major ou le Mondial d'une saison archivée.</summary>
    public sealed class ArchiveEpreuve { public string Cle, Nom, Vainqueur, Finaliste, Ville; public int Public; }

    public sealed class ArchiveTransfert { public string Joueur, De, Vers; public double Fee; }

    /// <summary>Le parcours du club du joueur dans une saison archivée.</summary>
    public sealed class ArchiveParcours
    {
        public string Club, NomClub, Region, Manager;
        /// <summary>Rang dans le classement du circuit de la région (0 : inconnu), points du circuit, séries gagnées et perdues.</summary>
        public int Rang, Pts, V, D;
        /// <summary>Objectif du propriétaire (texte français, traduit par Langue.Coeur) et s'il est atteint (null : inconnu).</summary>
        public string Objectif;
        public bool? ObjectifAtteint;
        /// <summary>Résultats des tournois : nom de l'épreuve (V = place finale).</summary>
        public List<ArchiveNom> Resultats = new List<ArchiveNom>();
        /// <summary>Meilleur buteur du club (V = buts).</summary>
        public ArchiveNom Buteur;
        public bool MeilleurManager;
    }

    /// <summary>Une saison archivée.</summary>
    public sealed class ArchiveSaison
    {
        public int S, Annee;
        /// <summary>Reconstruite depuis une sauvegarde d'avant P21 : seulement ce qui y était (parcours, palmarès).</summary>
        public bool Reconstruite;
        public string Champion, ChampionNom;
        public List<ArchiveEpreuve> Epreuves = new List<ArchiveEpreuve>();
        public ArchiveNom Mvp, Revelation, Manager;
        /// <summary>Meilleurs joueurs du classement mondial (5 au plus, V = note du classement).</summary>
        public List<ArchiveNom> Meilleurs = new List<ArchiveNom>();
        /// <summary>Classement final du circuit de la région du joueur (8 premiers et le club du joueur, V = points).</summary>
        public List<ArchiveNom> Classement = new List<ArchiveNom>();
        public List<ArchiveTransfert> Transferts = new List<ArchiveTransfert>();
        public ArchiveParcours Parcours;
        /// <summary>Records établis ou battus pendant la saison (clés de RECORDS).</summary>
        public List<string> Records = new List<string>();
        public List<string> Intronises = new List<string>(), Retraites = new List<string>();

        /* ---------- sauvegarde ---------- */
        static JsonObjet Nom(ArchiveNom n) { if (n == null) return null; var o = new JsonObjet(); JL.T(o, "n", n.Nom); JL.T(o, "c", n.Club); if (n.V != 0) o["v"] = JL.N(n.V); return o; }
        static ArchiveNom LireNom(JsonObjet o) => o == null ? null : new ArchiveNom { Nom = JL.Txt(o, "n"), Club = JL.Txt(o, "c"), V = JL.Nb(o, "v") };
        static JsonTableau Noms(List<ArchiveNom> l) { var t = new JsonTableau(); foreach (var x in l) t.Add(Nom(x)); return t; }
        static List<ArchiveNom> LireNoms(JsonObjet o, string k) => JL.Tab(o, k).Select(LireNom).ToList();
        static void Put(JsonObjet o, string k, JsonObjet v) { if (v != null) o[k] = v; }

        public static JsonObjet EnJson(ArchiveSaison a)
        {
            var o = new JsonObjet();
            o["s"] = JL.N(a.S); o["an"] = JL.N(a.Annee); if (a.Reconstruite) o["rec"] = JsonNoeud.De(true);
            JL.T(o, "ch", a.Champion); JL.T(o, "chn", a.ChampionNom);
            var ep = new JsonTableau();
            foreach (var e in a.Epreuves)
            {
                var x = new JsonObjet(); JL.T(x, "k", e.Cle); JL.T(x, "n", e.Nom); JL.T(x, "w", e.Vainqueur); JL.T(x, "f", e.Finaliste); JL.T(x, "vi", e.Ville); if (e.Public > 0) x["p"] = JL.N(e.Public);
                ep.Add(x);
            }
            o["ep"] = ep;
            Put(o, "mvp", Nom(a.Mvp)); Put(o, "rev", Nom(a.Revelation)); Put(o, "man", Nom(a.Manager));
            o["top"] = Noms(a.Meilleurs); o["cl"] = Noms(a.Classement);
            var tr = new JsonTableau();
            foreach (var t in a.Transferts) { var x = new JsonObjet(); JL.T(x, "j", t.Joueur); JL.T(x, "d", t.De); JL.T(x, "v", t.Vers); x["f"] = JL.N(t.Fee); tr.Add(x); }
            o["tr"] = tr;
            if (a.Parcours != null)
            {
                var p = a.Parcours; var x = new JsonObjet();
                JL.T(x, "c", p.Club); JL.T(x, "nc", p.NomClub); JL.T(x, "reg", p.Region); JL.T(x, "m", p.Manager); JL.T(x, "obj", p.Objectif);
                x["r"] = JL.N(p.Rang); x["pts"] = JL.N(p.Pts); x["v"] = JL.N(p.V); x["d"] = JL.N(p.D);
                if (p.ObjectifAtteint.HasValue) x["ok"] = JsonNoeud.De(p.ObjectifAtteint.Value);
                x["res"] = Noms(p.Resultats); Put(x, "but", Nom(p.Buteur)); if (p.MeilleurManager) x["mm"] = JsonNoeud.De(true);
                o["par"] = x;
            }
            o["recs"] = JL.Textes(a.Records); o["hof"] = JL.Textes(a.Intronises); o["ret"] = JL.Textes(a.Retraites);
            return o;
        }

        public static ArchiveSaison DepuisJson(JsonObjet o)
        {
            var a = new ArchiveSaison { S = JL.Ent(o, "s"), Annee = JL.Ent(o, "an"), Reconstruite = JL.Vrai(o, "rec"), Champion = JL.Txt(o, "ch"), ChampionNom = JL.Txt(o, "chn") };
            foreach (var x in JL.Tab(o, "ep"))
                a.Epreuves.Add(new ArchiveEpreuve { Cle = JL.Txt(x, "k"), Nom = JL.Txt(x, "n"), Vainqueur = JL.Txt(x, "w"), Finaliste = JL.Txt(x, "f"), Ville = JL.Txt(x, "vi"), Public = JL.Ent(x, "p") });
            a.Mvp = LireNom(JL.Obj(o, "mvp")); a.Revelation = LireNom(JL.Obj(o, "rev")); a.Manager = LireNom(JL.Obj(o, "man"));
            a.Meilleurs = LireNoms(o, "top"); a.Classement = LireNoms(o, "cl");
            foreach (var x in JL.Tab(o, "tr")) a.Transferts.Add(new ArchiveTransfert { Joueur = JL.Txt(x, "j"), De = JL.Txt(x, "d"), Vers = JL.Txt(x, "v"), Fee = JL.Nb(x, "f") });
            if (JL.Obj(o, "par") is JsonObjet p)
                a.Parcours = new ArchiveParcours
                {
                    Club = JL.Txt(p, "c"), NomClub = JL.Txt(p, "nc"), Region = JL.Txt(p, "reg"), Manager = JL.Txt(p, "m"), Objectif = JL.Txt(p, "obj"),
                    Rang = JL.Ent(p, "r"), Pts = JL.Ent(p, "pts"), V = JL.Ent(p, "v"), D = JL.Ent(p, "d"),
                    ObjectifAtteint = p.A("ok") && p.Get("ok") is JsonBool b ? (bool?)b.V : null,
                    Resultats = LireNoms(p, "res"), Buteur = LireNom(JL.Obj(p, "but")), MeilleurManager = JL.Vrai(p, "mm"),
                };
            a.Records = JL.ListeTextes(o, "recs"); a.Intronises = JL.ListeTextes(o, "hof"); a.Retraites = JL.ListeTextes(o, "ret");
            return a;
        }
    }

    public sealed partial class Carriere
    {
        public const int ARCHIVE_MEILLEURS = 5, ARCHIVE_CLASSEMENT = 8, ARCHIVE_TRANSFERTS = 3;

        /// <summary>Archives, la saison la plus récente en tête.</summary>
        public IReadOnlyList<ArchiveSaison> Archives() => Legendes().Archives;

        /// <summary>Archive d'une saison (null si elle n'existe pas).</summary>
        public ArchiveSaison Archive(int saison) => Legendes().Archives.FirstOrDefault(a => a.S == saison);

        static ArchiveNom DeClasse(JoueurClasse j) => j == null ? null : new ArchiveNom { Nom = j.Nom, Club = j.NomEquipe, V = j.Score };

        /// <summary>Ce que le palmarès du circuit dit d'une saison (champion, Majors, Mondial, trophées, meilleurs joueurs).</summary>
        static void DepuisPalmares(ArchiveSaison a, TropheesSaison t)
        {
            if (t == null) return;
            a.Champion = t.Champion; a.ChampionNom = t.ChampionNom;
            foreach (var e in t.Epreuves)
                a.Epreuves.Add(new ArchiveEpreuve { Cle = e.Cle, Nom = e.Nom, Vainqueur = e.VainqueurNom, Finaliste = e.FinalisteNom, Ville = e.Ville != null ? NomVille(e.Ville) : null, Public = e.Public });
            a.Mvp = DeClasse(t.Mvp); a.Revelation = DeClasse(t.Revelation);
            if (t.Manager != null) a.Manager = new ArchiveNom { Nom = t.Manager.Nom, Club = t.Manager.NomEquipe };
            a.Meilleurs = t.Top10.Take(ARCHIVE_MEILLEURS).Select(DeClasse).ToList();
        }

        /// <summary>Archive la saison qui finit (appelée par LegendesFinSaison, avant la remise à zéro des points).</summary>
        void ArchiverSaison()
        {
            var L = Legendes(); var u = U();
            var a = new ArchiveSaison { S = S.Season, Annee = S.Year };
            var pal = S.Circuit?.Palmares.FirstOrDefault(p => p.Saison == S.Season);
            DepuisPalmares(a, pal);
            if (pal == null)
            {
                // ancien format (pas de trophées) : le vainqueur du Mondial, s'il a été joué, vient des épreuves du circuit
                var m = S.Circuit?.Epreuves.FirstOrDefault(x => x.Cle == "mondial");
                if (m != null) { a.Champion = m.Vainqueur; a.ChampionNom = m.VainqueurNom; }
            }
            var cl = ClassementCircuit(u.Region);
            foreach (var x in cl) if (x.Rang <= ARCHIVE_CLASSEMENT || x.EstJoueur) a.Classement.Add(new ArchiveNom { Nom = x.Nom, Club = x.Court, V = x.PtsCircuit });
            if (S.Merc != null)
                a.Transferts = S.Merc.Journal.Where(l => l.S == S.Season && l.Fee > 0 && l.Type != "prolong").OrderByDescending(l => l.Fee).ThenBy(l => l.Pid, StringComparer.Ordinal)
                    .Take(ARCHIVE_TRANSFERTS).Select(l => new ArchiveTransfert { Joueur = l.Joueur, De = Team(l.De)?.Name, Vers = Team(l.Vers)?.Name, Fee = l.Fee }).ToList();
            var moi = cl.FirstOrDefault(x => x.EstJoueur);
            var but = u.Roster.Select(Pl).Where(p => p?.Ss != null && p.Ss.G > 0).OrderByDescending(p => p.Ss.G).ThenBy(p => p.Id, StringComparer.Ordinal).FirstOrDefault();
            a.Parcours = new ArchiveParcours
            {
                Club = u.Id, NomClub = u.Name, Region = u.Region, Manager = S.Man, Rang = moi?.Rang ?? 0, Pts = (int)u.Pts.Ss, V = L.SaisonV, D = L.SaisonD,
                Objectif = S.Board?.Obj?.Text, ObjectifAtteint = S.Board?.Obj != null && S.Sb != null ? (bool?)ObjAtteint(S.Board.Obj, S.Sb) : null,
                Resultats = S.Hist.Where(h => h.S == S.Season).Reverse().Select(h => new ArchiveNom { Nom = h.Name, V = h.Place }).ToList(),
                Buteur = but == null ? null : new ArchiveNom { Nom = but.Nom, Club = u.Name, V = but.Ss.G },
                MeilleurManager = pal?.Manager != null && pal.Manager.EstJoueur,
            };
            // records de la saison : ceux que le club, un de ses joueurs ou le manager ont battus (un record d'une saison passée tombé) ;
            // la première saison suivie installe les records sans en battre aucun, et les records des autres clubs n'y sont pas
            a.Records = L.Records.Valeurs().Where(r => r.S == S.Season && r.Battu > 0 && RecordDuClub(r)).Select(r => r.Cle).Distinct().OrderBy(k => k, StringComparer.Ordinal).ToList();
            L.Archives.RemoveAll(x => x.S == a.S);
            L.Archives.Insert(0, a);
            if (L.Archives.Count > ARCHIVES_MAX) L.Archives.RemoveRange(ARCHIVES_MAX, L.Archives.Count - ARCHIVES_MAX);
        }

        /// <summary>Sauvegarde d'avant P21 : archives des saisons passées (parcours depuis S.Hist, palmarès du circuit) et records
        /// qui s'en déduisent (titres du manager, trophées de MVP, titres mondiaux, transfert record du journal). Sans annonce.</summary>
        void Reconstruire(EtatLegendes L)
        {
            for (int s = S.Season - 1; s >= 1 && L.Archives.Count < ARCHIVES_MAX; s--)
            {
                var pal = S.Circuit?.Palmares.FirstOrDefault(p => p.Saison == s);
                var res = S.Hist.Where(h => h.S == s).Reverse().ToList();
                if (pal == null && res.Count == 0) continue;
                var a = new ArchiveSaison { S = s, Annee = S.Year - (S.Season - s), Reconstruite = true };
                DepuisPalmares(a, pal);
                var u = U();
                a.Parcours = new ArchiveParcours
                {
                    Club = u?.Id, NomClub = u?.Name, Region = u?.Region, Manager = S.Man,
                    Resultats = res.Select(h => new ArchiveNom { Nom = h.Name, V = h.Place }).ToList(), MeilleurManager = pal?.Manager != null && pal.Manager.EstJoueur,
                };
                if (S.Merc != null)
                    a.Transferts = S.Merc.Journal.Where(l => l.S == s && l.Fee > 0 && l.Type != "prolong").OrderByDescending(l => l.Fee).ThenBy(l => l.Pid, StringComparer.Ordinal)
                        .Take(ARCHIVE_TRANSFERTS).Select(l => new ArchiveTransfert { Joueur = l.Joueur, De = Team(l.De)?.Name, Vers = Team(l.Vers)?.Name, Fee = l.Fee }).ToList();
                L.Archives.Add(a);
            }
            if (S.User == null || U() == null) return;
            RecordsDuPalmares(false);
            if (S.Merc != null)
            {
                var best = S.Merc.Journal.Where(l => l.Fee > 0 && l.Type != "prolong").OrderByDescending(l => l.Fee).ThenBy(l => l.S).FirstOrDefault();
                if (best != null) Proposer("w.transfert", best.Fee, best.Pid, best.Joueur, best.Vers, false, null, Team(best.De)?.Name);
            }
            RecordsDuMoment(false);
        }
    }
}
