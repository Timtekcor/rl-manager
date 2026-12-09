using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Carriere;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>Un moment clé à mettre en scène : genre (signature, titre, promotion, licenciement, record), textes et sujet (joueur ou club).</summary>
    public sealed class Moment
    {
        public string Genre, Titre, Sous, Detail, Pid, Club;
        /// <summary>Le chiffre du moment, en grand (valeur d'un record), et les chiffres qui le racontent (note, âge, réputation…).</summary>
        public string Valeur;
        public List<(string v, string n)> Chiffres = new List<(string v, string n)>();
    }

    /// <summary>
    /// P26 (#432) : mises en scène courtes des moments clés de la carrière (signature d'un joueur, titre, promotion du manager, licenciement,
    /// record du club), sur le modèle de la cérémonie des trophées (Ceremonie.cs : même fond, même révélation en cascade). Une fenêtre
    /// plein écran par-dessus l'écran du moment : A / Entrée continue, B / Échap ferme. Rien ne change dans le jeu : elle ne fait que montrer
    /// ce que le cœur vient d'écrire. Les moments sont repérés en comparant l'état de la partie d'un écran à l'autre (Observer).
    /// </summary>
    public static class MiseEnScene
    {
        static readonly Queue<Moment> file = new Queue<Moment>();
        /// <summary>Moment à l'écran (null sinon) : pour l'autopilote et les captures.</summary>
        public static Moment Courant;
        /// <summary>Faux pendant l'autopilote et les captures (sauf -ecran moment) : rien ne s'ouvre tout seul par-dessus un écran visité.</summary>
        public static bool Auto = true;

        public static readonly string[] GENRES = { "signature", "titre", "promotion", "licenciement", "record" };

        /// <summary>Montre le moment tout de suite, ou après celui qui est à l'écran.</summary>
        public static void Montrer(Moment m)
        {
            if (m == null) return;
            file.Enqueue(m);
            if (Courant == null || !Fenetre.Ouverte) Suivant();
        }

        /// <summary>Moment suivant de la file, ou fermeture.</summary>
        public static void Suivant()
        {
            Courant = null;
            if (file.Count == 0) { Fenetre.Fermer(); return; }
            Construire(Courant = file.Dequeue());
        }

        static void Construire(Moment m)
        {
            var C = Jeu.I.C;
            var box = Fenetre.Ouvrir(null, "mes-box", "mes-" + m.Genre);
            box.parent.AddToClassList("mes-voile");
            box.Add(new FondCeremonie());
            var carte = El(box, "col", "cer-carte", "mes-carte");
            L(carte, T("u.mes." + m.Genre).ToUpperInvariant(), "cer-cat", "mes-cat");
            var v = El(carte, "cer-visage", "mes-visage");
            if (m.Genre == "titre" || m.Genre == "record") v.AddToClassList("cer-or");
            if (m.Pid != null) v.Add(Medaillon.AvecClub(Medaillon.Joueur(m.Pid, 168), m.Club, 168));
            else v.Add(Medaillon.Club(m.Club, 160, m.Titre));
            L(carte, m.Titre ?? "", "cer-nom", "mes-nom");
            if (!string.IsNullOrEmpty(m.Valeur)) L(carte, m.Valeur, "mes-valeur");
            if (!string.IsNullOrEmpty(m.Sous)) L(carte, m.Sous, "cer-sous", "mes-sous");
            if (m.Chiffres.Count > 0) { var st = El(carte, "ligne", "cer-stats"); foreach (var (cv, cn) in m.Chiffres) Ceremonie.Stat(st, cv, cn); }
            if (!string.IsNullOrEmpty(m.Detail)) L(carte, m.Detail, "mes-detail");
            var bas = El(carte, "ligne", "mes-bas");
            var go = B(bas, (file.Count > 0 ? T("u.mes.suivant") : T("u.mes.continuer")) + "  →", Suivant, "go", "cer-go");
            NavManette.FocusDiffere(go, 60);
            Ceremonie.Animer(carte);
            Kickdrive.Spectacle.Sons.Ui(m.Genre == "licenciement" ? "sombre" : m.Genre == "promotion" ? "montee" : "recompense");
        }

        /* ---------- repérage des moments (comparaison d'un écran à l'autre) ---------- */
        sealed class Etat
        {
            public Carriere C; public string Club; public HashSet<string> Effectif; public int Troph, Palier, Records; public bool Chomage;
        }
        static Etat avant;

        /// <summary>Oublie l'état vu (nouvelle partie, chargement) : le prochain écran sert de point de départ, sans mise en scène.</summary>
        public static void Oublier() { avant = null; file.Clear(); Courant = null; }

        static Etat Lire(Carriere C)
        {
            var S = C.S;
            var e = new Etat { C = C, Club = S.User, Chomage = S.Chomage != null, Troph = S.Troph.Count, Effectif = new HashSet<string>() };
            if (S.User != null) foreach (var p in S.Players.Valeurs()) if (p.Team == S.User) e.Effectif.Add(p.Id);
            e.Palier = S.Mgr != null ? Palier(S.Mgr.Rep) : -1; // -1 : carrière du manager pas encore créée (pas de fausse promotion à sa création)
            if (S.Leg != null) foreach (var r in S.Leg.Records.Valeurs()) if (r.Battu > 0 && C.RecordDuClub(r)) e.Records += r.Battu;
            return e;
        }

        static int Palier(double rep) { int i = 0; while (i < Carriere.PALIERS_REP.Length && rep >= Carriere.PALIERS_REP[i]) i++; return i; }

        /// <summary>Après chaque écran affiché : ce qui a changé depuis l'écran d'avant devient un moment mis en scène.</summary>
        public static void Observer(Carriere C)
        {
            if (C?.S == null) { avant = null; return; }
            var now = Lire(C); var a = avant; avant = now;
            if (a == null || a.C != C || !Auto) return;
            foreach (var m in Reperer(C, a, now)) file.Enqueue(m);
            if (file.Count > 0 && !Fenetre.Ouverte) Suivant();
        }

        static IEnumerable<Moment> Reperer(Carriere C, Etat a, Etat b)
        {
            var S = C.S;
            // licenciement : le club vient de renvoyer le manager (raison null = licencié ; fin de contrat et départ ne sont pas mis en scène)
            if (!a.Chomage && b.Chomage && S.Chomage.Raison == null)
            {
                var club = C.Team(S.Chomage.From);
                yield return Licenciement(C, S.Chomage.From, club?.Name);
                yield break;
            }
            // nouveau poste (ou premier poste après le chômage) : une promotion du manager
            if (b.Club != null && a.Club != b.Club && !b.Chomage && (a.Club != null || a.Chomage))
            {
                var club = C.Team(b.Club);
                var mp = new Moment { Genre = "promotion", Club = b.Club, Titre = club?.Name, Sous = T("u.mes.poste.d", ("c", club?.Name ?? "—")) };
                Reputation(C, mp); if (club != null) mp.Chiffres.Add((C.M.TeamOvr(club).ToString(), T("u.mes.k.niveau")));
                yield return mp;
                yield break;
            }
            if (b.Chomage || b.Club == null) yield break;
            if (a.Palier >= 0 && b.Palier > a.Palier)
                yield return Palier(C, Tr(Carriere.NiveauRepCle(S.Mgr.Rep)));
            if (b.Troph > a.Troph && S.Troph.Count > 0)
            {
                var t = S.Troph[S.Troph.Count - 1]; int i = t.LastIndexOf(" · ", StringComparison.Ordinal);
                yield return Titre(C, Regie.Epreuve(i > 0 ? t.Substring(0, i) : t));
            }
            // signature : un joueur de plus dans l'effectif du même club (2 au plus d'un coup ; pas au premier poste ni après un changement de club)
            int n = 0;
            if (a.Club == b.Club) foreach (var pid in b.Effectif)
            {
                if (a.Effectif.Contains(pid)) continue;
                // signé au mercato : l'affiche officielle (MercatoUi.Affiche) a déjà fait la mise en scène
                if (S.Merc != null && S.Merc.Annonces.Any(x => x.Pid == pid && x.Club == S.User && x.S == S.Season)) continue;
                var p = C.Pl(pid); if (p == null || n++ >= 2) continue;
                yield return Signature(C, p);
            }
            if (b.Records > a.Records && S.Leg != null)
            {
                var r = S.Leg.Records.Valeurs().Where(x => x.Battu > 0 && C.RecordDuClub(x)).OrderByDescending(x => x.S).ThenByDescending(x => x.W).FirstOrDefault();
                if (r != null) yield return Record(C, r, b.Club);
            }
        }

        /* ---------- matière des moments : un chiffre, un visage ou un blason, un sous-titre lisible ---------- */

        static Moment Signature(Carriere C, Kickdrive.Coeur.Moteur.Joueur p)
        {
            var S = C.S; var m = new Moment { Genre = "signature", Pid = p?.Id, Club = S.User, Titre = p?.Nom, Sous = T("u.mes.signature.d", ("c", C.U()?.Name ?? "")) };
            if (p == null) return m;
            m.Chiffres.Add((Kickdrive.Coeur.Moteur.MoteurMatch.Ovr(p).ToString(), T("u.mes.k.note")));
            m.Chiffres.Add((Regie.Role(p.Role), T("u.mes.k.role")));
            m.Chiffres.Add((p.Age.ToString(), T("u.cer.age")));
            if (p.Ss != null && p.Ss.Gp > 0) m.Chiffres.Add((Ceremonie.ParManche(p.Ss.G, p.Ss.Gp), T("u.cer.butsm")));
            return m;
        }

        static Moment Titre(Carriere C, string epreuve)
        {
            var S = C.S; var m = new Moment { Genre = "titre", Club = S.User, Titre = epreuve, Sous = T("u.mes.titre.d", ("c", C.U()?.Name ?? "")) };
            m.Chiffres.Add((S.Troph.Count.ToString(), T("u.mes.k.titres")));
            m.Chiffres.Add((S.Hist.Count(x => x.S == S.Season && x.Place == 1).ToString(), T("u.mes.k.saison")));
            if (C.U() is Kickdrive.Coeur.Moteur.Equipe u) m.Chiffres.Add((u.Pts.Ss.ToString(), T("u.mes.k.points")));
            return m;
        }

        static void Reputation(Carriere C, Moment m)
        {
            double rep = C.ReputationManager();
            m.Chiffres.Add((Math.Round(rep).ToString(), T("u.mes.k.rep")));
        }

        static Moment Palier(Carriere C, string titre)
        {
            var m = new Moment { Genre = "promotion", Club = C.S.User, Titre = titre, Sous = T("u.mes.palier.d") };
            Reputation(C, m);
            int i = Palier(C.ReputationManager());
            if (i < Carriere.PALIERS_REP.Length) m.Detail = T("u.mes.palier.prochain", ("n", Carriere.PALIERS_REP[i]), ("t", Tr("mgr.rep." + (i + 2))));
            return m;
        }

        static Moment Licenciement(Carriere C, string club, string nom)
        {
            var m = new Moment { Genre = "licenciement", Club = club, Titre = nom, Sous = T("u.mes.licenciement.d", ("c", nom ?? "—")) };
            Reputation(C, m);
            return m;
        }

        static Moment Record(Carriere C, RecordLegende r, string club)
        {
            var m = new Moment
            {
                Genre = "record", Club = r.Club ?? club, Pid = r.Pid != null && C.Pl(r.Pid) != null ? r.Pid : null, Titre = Carriere.NomRecord(r.Cle),
                Valeur = Carriere.ValeurRecord(r), Sous = r.NomClub != null && r.NomClub != r.Nom ? (r.Nom ?? "") + " · " + r.NomClub : r.Nom ?? "",
            };
            string gp = Carriere.MancheRecord(r);
            string avant = r.PrecNom != null ? T("u.mes.record.avant.v", ("j", r.PrecNom), ("v", Langue.Tx("leg.u." + r.Unite, ("v", r.Unite == "eur" ? Carriere.Eur(r.Prec) : LotC.Dec(r.Prec))))) : null;
            m.Detail = string.Join(" · ", new[] { gp, avant }.Where(x => !string.IsNullOrEmpty(x)));
            return m;
        }

        static string Tr(string cle) => Kickdrive.Coeur.Commun.Langue.Existe(cle) ? T(cle) : cle;

        /// <summary>Exemple de chaque genre (captures -ecran moment -onglet genre, autopilote), avec un joueur et le club du joueur.</summary>
        public static Moment Exemple(Carriere C, string genre)
        {
            var S = C.S; var u = C.U(); var p = S.Players.Valeurs().FirstOrDefault(x => x.Team == S.User);
            switch (genre)
            {
                case "signature": return Signature(C, p);
                case "titre": return Titre(C, Regie.Epreuve("Major de printemps"));
                case "promotion": return Palier(C, Tr("mgr.rep.4"));
                case "licenciement": return Licenciement(C, S.User, u?.Name);
                default:
                    var r = S.Leg?.Records.Valeurs().Where(x => x.Pid != null).OrderByDescending(x => x.S).FirstOrDefault()
                        ?? new RecordLegende { Cle = "j.buts_saison", Unite = "buts", Pid = p?.Id, Nom = p?.Nom, Club = S.User, NomClub = u?.Name, Val = 12, Gp = 9 };
                    return Record(C, r, S.User);
            }
        }
    }
}
