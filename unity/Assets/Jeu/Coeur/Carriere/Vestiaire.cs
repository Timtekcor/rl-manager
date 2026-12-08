using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /* =====================================================================================================================
       P11 · Personnalités et discussions (#417). Règles chiffrées : docs/GDD.md § 19.
       - Le caractère de chaque joueur (tous les clubs) se DÉDUIT de son id et de champs fixés à sa création (ambition, loyauté,
         tilt, traits) plus l'âge, la communication et le professionnalisme : rien n'est tiré au hasard ni sauvegardé, une vieille
         sauvegarde a donc le même caractère que la nouvelle.
       - Ce que le joueur retient (confiance envers le manager, rancune, gratitude, promesses, demande de départ, souvenirs) est
         dans S.Vest (clé « vest » de la sauvegarde), seulement pour le club du joueur humain.
       - Hasard : un générateur dérivé (Vestiaire.Graine, semaine, joueur, sujet), jamais H : les tirages du monde ne bougent pas.
       ===================================================================================================================== */

    /// <summary>Caractère d'un joueur (1 à 20 par facette), à montrer en mots : Archetype (clé p11.arch.*), Tags (p11.tag.*), Facettes.</summary>
    public sealed class Caractere
    {
        public int Ambition, Ego, Loyaute, SangFroid, Pro, Leadership;
        /// <summary>Clé courte : texte p11.arch.&lt;clé&gt;, description p11.arch.&lt;clé&gt;.d.</summary>
        public string Archetype;
        /// <summary>Au plus 3 clés courtes : texte p11.tag.&lt;clé&gt;, bulle p11.tag.&lt;clé&gt;.d.</summary>
        public List<string> Tags = new List<string>();
    }

    /// <summary>Le caractère, calculé sans état (sert aussi à l'ordinateur, au mercato P13 et à la presse P12).</summary>
    public static class Personnalites
    {
        public const string LEADER_VOCAL = "Leader vocal", TILT = "Sujet au tilt", GRANDS_MATCHS = "Joueur de grands matchs", BOSSEUR = "Bourreau de travail", CREATIF = "Créatif imprévisible";
        public static readonly string[] FACETTES = { "amb", "ego", "loy", "sf", "pro", "lead" };

        /// <summary>Empreinte FNV-1a 32 bits (stable d'une plateforme à l'autre, contrairement à string.GetHashCode).</summary>
        public static uint Empreinte(string t)
        {
            uint x = 2166136261;
            foreach (char ch in t ?? "") { x ^= ch; x = unchecked(x * 16777619); }
            return x;
        }

        static int I(double v) => (int)Clamp(RoundJs(v), 1, 20);

        public static Caractere De(Joueur p)
        {
            bool T(string t) => p.Traits != null && p.Traits.Contains(t);
            uint h1 = Empreinte(p.Id + "#ego"), h2 = Empreinte(p.Id + "#lead");
            var c = new Caractere
            {
                Ambition = I(p.Amb),
                Loyaute = I(p.Loy),
                SangFroid = I(21 - p.Tilt + (T(GRANDS_MATCHS) ? 2 : 0) - (T(TILT) ? 2 : 0)),
                Pro = I(p.A[Attr.Pro]),
                Ego = I(4 + h1 % 11 + (p.Amb - 11) * .3 + (T(CREATIF) ? 3 : 0) + (T(GRANDS_MATCHS) ? 2 : 0) + (T(LEADER_VOCAL) ? 1 : 0) - (T(BOSSEUR) ? 2 : 0)),
                Leadership = I(3 + h2 % 9 + (T(LEADER_VOCAL) ? 7 : 0) + Math.Max(0, p.Age - 19) * .6 + (p.A[Attr.Com] - 10) * .25),
            };
            c.Archetype = Archetype(c);
            void Tag(bool si, string k) { if (si && c.Tags.Count < 3 && k != c.Archetype) c.Tags.Add(k); }
            Tag(c.Leadership >= 14, "leader"); Tag(c.Ego >= 15, "ego"); Tag(c.Ambition >= 15, "ambitieux"); Tag(c.Loyaute >= 15, "fidele");
            Tag(c.SangFroid >= 15, "calme"); Tag(c.SangFroid <= 5, "nerveux"); Tag(c.Pro >= 15, "pro"); Tag(c.Loyaute <= 5, "volage"); Tag(c.Ego <= 5, "modeste");
            return c;
        }

        /// <summary>Le premier portrait qui colle, dans cet ordre (GDD § 19).</summary>
        static string Archetype(Caractere c)
        {
            if (c.Ego >= 15 && c.Pro <= 9) return "star_capricieuse";
            if (c.Leadership >= 14 && c.SangFroid >= 12) return "leader_calme";
            if (c.Leadership >= 14) return "leader_volcanique";
            if (c.Ego >= 15 && c.Ambition >= 14) return "gagneur";
            if (c.Loyaute >= 16 && c.Ego <= 10) return "fidele";
            if (c.Loyaute <= 6 && c.Ambition >= 13) return "mercenaire";
            if (c.SangFroid <= 5) return "tete_brulee";
            if (c.Pro >= 15) return "pro";
            if (c.Ambition >= 16) return "ambitieux";
            if (c.Ego <= 6 && c.Leadership <= 8) return "discret";
            if (c.SangFroid >= 15) return "imperturbable";
            return "equilibre";
        }

        /// <summary>Niveau en mots d'une facette : clé p11.niv.1 (très bas) à p11.niv.5 (très haut).</summary>
        public static string NiveauCle(int v) => "p11.niv." + (v >= 16 ? 5 : v >= 13 ? 4 : v >= 9 ? 3 : v >= 6 ? 2 : 1);

        /// <summary>Les 6 facettes en mots, pour la fiche : (clé du nom p11.f.*, clé du niveau p11.niv.*).</summary>
        public static List<(string nom, string niveau)> Facettes(Caractere c)
        {
            int[] v = { c.Ambition, c.Ego, c.Loyaute, c.SangFroid, c.Pro, c.Leadership };
            var l = new List<(string, string)>();
            for (int i = 0; i < FACETTES.Length; i++) l.Add(("p11.f." + FACETTES[i], NiveauCle(v[i])));
            return l;
        }

        /// <summary>Humeur en mots d'après le moral : clé p11.hum.1 (furieux) à p11.hum.5 (ravi).</summary>
        public static string HumeurCle(double mor) => "p11.hum." + (mor >= 80 ? 5 : mor >= 62 ? 4 : mor >= 45 ? 3 : mor >= 30 ? 2 : 1);

        /// <summary>Forme récente en mots : clé p11.forme.pos (≥ 0,25), neu, neg (≤ −0,25).</summary>
        public static string FormeCle(double f) => "p11.forme." + (f >= .25 ? "pos" : f <= -.25 ? "neg" : "neu");

        /// <summary>Relation avec le manager en mots d'après la confiance : clé p11.rel.1 (en froid) à p11.rel.5 (confiance totale).</summary>
        public static string RelationCle(double conf) => "p11.rel." + (conf >= 80 ? 5 : conf >= 60 ? 4 : conf >= 40 ? 3 : conf >= 20 ? 2 : 1);
    }

    /// <summary>Ce dont le joueur se souvient : un sujet (p11.souv.&lt;sujet&gt;), quand, et le ton (pos, neu, neg).</summary>
    public sealed class Souvenir { public int S, W; public string Sujet, Ton; }

    /// <summary>Relation d'un joueur du club avec le manager.</summary>
    public sealed class Relation
    {
        /// <summary>Confiance envers le manager, 0 à 100.</summary>
        public double Conf;
        /// <summary>Rancune et gratitude, 0 à 5 (baissent d'un point toutes les 5 semaines).</summary>
        public int Rancune, Gratitude;
        /// <summary>Semaine absolue de la dernière convocation (-99 : jamais).</summary>
        public int DerDisc = -99;
        /// <summary>Semaines de suite hors des titulaires.</summary>
        public int Banc;
        /// <summary>Saison où il a demandé à partir ou où le manager lui a ouvert la porte (lu par le mercato P13) ; null sinon.</summary>
        public int? Depart;
        /// <summary>8 derniers souvenirs, le plus récent en tête.</summary>
        public List<Souvenir> Souv = new List<Souvenir>();
    }

    /// <summary>Promesse de temps de jeu : Type titulaire (3 semaines sur 4) ou rotation (3 sur 6) ; Etat cours, tenue, rompue, annulee.</summary>
    public sealed class Promesse
    {
        public string Pid, Type, Etat = "cours";
        public int Debut, Duree, Seuil, Vues, Tenues;
    }

    /// <summary>État du vestiaire (S.Vest).</summary>
    public sealed class Vestiaire
    {
        public long Graine;
        public Ordre<Relation> Rel = new Ordre<Relation>();
        public List<Promesse> Prom = new List<Promesse>();
        /// <summary>Semaine absolue du dernier événement de vestiaire.</summary>
        public int DerEv = -99;
        /// <summary>Semaines absolues des derniers événements (60 au plus), pour la fréquence.</summary>
        public List<int> Evs = new List<int>();
        /// <summary>Dernière semaine absolue de chaque événement d'équipe (leader, clash, contagion, vie).</summary>
        public Ordre<int> DerType = new Ordre<int>();
    }

    /// <summary>Un sujet de discussion proposé à l'écran : Ok, sinon Pourquoi (clé p11.indispo.*).</summary>
    public sealed class SujetDispo { public string Sujet, Pourquoi; public bool Ok; }

    /// <summary>
    /// Réponse d'un joueur (convocation ou réponse à un message). L'écran affiche Langue.Tx(Cle) (la phrase du joueur, dans la langue
    /// choisie), le ton (pos/neu/neg), et les effets DMor/DConf en mots (p11.eff.*). Ok faux : rien n'a eu lieu, Cle dit pourquoi.
    /// </summary>
    public sealed class Reponse
    {
        public bool Ok;
        public string Pid, Sujet, Ton, Cle;
        /// <summary>0 très bien, 1 bien, 2 neutre, 3 mal, 4 très mal.</summary>
        public int Niveau;
        public double DMor, DConf;
        /// <summary>Promesse créée (titulaire/rotation) ou null.</summary>
        public Promesse Promesse;
        /// <summary>Le joueur est désormais sur le départ (Relation.Depart).</summary>
        public bool Depart;
        /// <summary>Remarque en plus (p11.note.*) ou null : sujet répété, etc.</summary>
        public string Note;
    }

    public sealed partial class Carriere
    {
        /// <summary>Sujets de convocation (texte p11.sujet.*), puis les réponses aux messages (temps, salaire, départ).</summary>
        public static readonly string[] SUJETS = { "feliciter", "encourager", "recadrer", "titulaire", "rotation", "role", "rassurer", "ouvrir" };
        public static readonly string[] SUJETS_MESSAGE = { "refuser_temps", "augmenter", "refuser_salaire" };
        public const int DISC_PAUSE = 2, EV_PAUSE = 2, EV_FORCE = 4, MSG_DELAI = 2;
        public const double EV_CHANCE = .45;

        /// <summary>Semaine absolue (21 semaines par saison).</summary>
        public int SemAbs => (S.Season - 1) * CAL.Length + S.Week;

        public Vestiaire Vest()
        {
            if (S.Vest == null) S.Vest = new Vestiaire { Graine = (S.Seed ?? H.Graine) % 2147483646 + 1 };
            return S.Vest;
        }

        static double ConfBase(Joueur p) => Clamp(50 + (p.Loy - 10) * 1.5, 30, 70);

        /// <summary>Relation du joueur avec le manager (créée à la première demande).</summary>
        public Relation Rel(string pid)
        {
            var v = Vest(); var r = v.Rel.Ou(pid);
            if (r == null) { var p = Pl(pid); r = new Relation { Conf = p != null ? ConfBase(p) : 50 }; v.Rel[pid] = r; }
            return r;
        }

        public Caractere CaractereDe(string pid) { var p = Pl(pid); return p != null ? Personnalites.De(p) : null; }

        /// <summary>Promesse en cours envers ce joueur, ou null.</summary>
        public Promesse PromesseDe(string pid) => S.Vest?.Prom.FirstOrDefault(x => x.Pid == pid && x.Etat == "cours");

        /// <summary>Le joueur veut partir ou on lui a ouvert la porte cette saison ou la précédente (pour le mercato P13).</summary>
        public bool VeutPartir(string pid) { var r = S.Vest?.Rel.Ou(pid); return r?.Depart != null && r.Depart >= S.Season - 1; }

        Hasard Des(params object[] sels)
        {
            uint x = Personnalites.Empreinte(Vest().Graine + "|" + string.Join("|", sels));
            return new Hasard(x % 2147483646 + 1);
        }

        /// <summary>Forme récente de -1 à 1 : 5 dernières séries du club (60 %) et apport du joueur par rapport à ses coéquipiers (40 %).</summary>
        public double FormeRecente(string pid)
        {
            var p = Pl(pid); if (p == null) return 0;
            double eq = 0;
            if (S.Form != null && S.Form.Count > 0) { var l = S.Form.Take(5).ToList(); eq = (l.Count(x => x == "V") - l.Count(x => x == "D")) / (double)l.Count; }
            double Apport(Joueur q) => q.Ss != null && q.Ss.Gp >= 3 ? (q.Ss.G + q.Ss.As + q.Ss.Sv * .5 + q.Ss.Mvp * 2) / (double)q.Ss.Gp : -1;
            double jo = 0, a = Apport(p);
            var u = U();
            if (a >= 0 && u != null)
            {
                var autres = u.Roster.Select(Pl).Where(q => q != null).Select(Apport).Where(x => x >= 0).ToList();
                double moy = autres.Count > 0 ? autres.Average() : a;
                jo = Clamp((a - moy) / Math.Max(moy, .5), -1, 1);
            }
            return Clamp(eq * .6 + jo * .4, -1, 1);
        }

        void Souvenir(Relation r, string sujet, string ton)
        {
            r.Souv.Insert(0, new Souvenir { S = S.Season, W = S.Week, Sujet = sujet, Ton = ton });
            if (r.Souv.Count > 8) r.Souv.RemoveRange(8, r.Souv.Count - 8);
        }

        int Depuis(Souvenir s) => SemAbs - ((s.S - 1) * CAL.Length + s.W);
        int Recents(Relation r, string sujet, int semaines) => r.Souv.Count(s => s.Sujet == sujet && Depuis(s) < semaines);

        /// <summary>Les sujets de convocation pour ce joueur, avec ce qui les bloque.</summary>
        public List<SujetDispo> Sujets(string pid)
        {
            var p = Pl(pid); var l = new List<SujetDispo>();
            string bloque = p == null || p.Team != S.User || S.User == null ? "p11.indispo.club" : S.Fired ? "p11.indispo.club"
                : SemAbs - Rel(pid).DerDisc < DISC_PAUSE ? "p11.indispo.recent" : null;
            foreach (var s in SUJETS)
            {
                string pq = bloque ?? ((s == "titulaire" || s == "rotation") && PromesseDe(pid) != null ? "p11.indispo.promesse" : null);
                l.Add(new SujetDispo { Sujet = s, Ok = pq == null, Pourquoi = pq });
            }
            return l;
        }

        /// <summary>Convoque un joueur du club sur un sujet de SUJETS. Une convocation par joueur toutes les 2 semaines.</summary>
        public Reponse Convoquer(string pid, string sujet)
        {
            var d = Sujets(pid).FirstOrDefault(x => x.Sujet == sujet);
            if (d == null) return new Reponse { Ok = false, Pid = pid, Sujet = sujet, Cle = "p11.indispo.sujet" };
            if (!d.Ok) return new Reponse { Ok = false, Pid = pid, Sujet = sujet, Cle = d.Pourquoi };
            return Discuter(pid, sujet);
        }

        /// <summary>Les réponses possibles à un message de vestiaire (clés de sujet, texte p11.sujet.*) ; vide si ce n'en est pas un.</summary>
        public static string[] ChoixMessage(Message m)
        {
            if (m?.Act == null || m.Act.Type != "vest" || m.Act.Done == true) return new string[0];
            switch (m.Act.From)
            {
                case "temps": return new[] { "titulaire", "rotation", "refuser_temps" };
                case "salaire": return new[] { "augmenter", "refuser_salaire" };
                case "depart": return new[] { "rassurer", "ouvrir" };
                default: return new string[0];
            }
        }

        /// <summary>Répond à un message de vestiaire (choix parmi ChoixMessage) : le message est traité, le joueur réagit.</summary>
        public Reponse RepondreVestiaire(string msgId, string choix)
        {
            var m = S.Inbox.FirstOrDefault(x => x.Id == msgId);
            if (m == null || !ChoixMessage(m).Contains(choix)) return new Reponse { Ok = false, Sujet = choix, Cle = "p11.indispo.sujet" };
            var p = Pl(m.Act.Pid);
            if (p != null && p.Team == S.User && (choix == "titulaire" || choix == "rotation") && PromesseDe(p.Id) != null)
                return new Reponse { Ok = false, Pid = p.Id, Sujet = choix, Cle = "p11.indispo.promesse" };
            m.Act.Done = true; m.Read = true;
            if (p == null || p.Team != S.User) return new Reponse { Ok = false, Pid = m.Act.Pid, Sujet = choix, Cle = "p11.indispo.club" };
            if (choix == "augmenter" && p.Ct != null) p.Ct.Sal = Math.Max(p.Ct.Sal, m.Act.Sal);
            return Discuter(p.Id, choix);
        }

        /// <summary>Score de la réaction (positif = bien pris), selon le sujet, le caractère et le contexte. Règles : GDD § 19.</summary>
        double Score(Joueur p, Caractere c, Relation r, string sujet, Hasard h, out int repet)
        {
            var u = U(); bool tit = u.Starters.Contains(p.Id); double forme = FormeRecente(p.Id), mor = p.Mor;
            repet = Recents(r, sujet, 4);
            double R = (r.Conf - 50) * .2 + r.Gratitude * 2 - r.Rancune * 3, N = (h.Rnd() - .5) * 12;
            bool veut = r.Depart != null || (c.Ambition >= 14 && u.Rep < 45) || mor < 35 || r.Conf < 30;
            switch (sujet)
            {
                case "feliciter": return 8 + forme * 14 + (c.Ego - 10) * .8 - (c.Pro >= 14 && forme < -.2 ? 10 : 0) - repet * 12 + R + N;
                case "recadrer": return -4 - forme * 10 + (c.Pro - 10) * 1.6 + (c.SangFroid - 10) * .8 - (c.Ego - 10) * 2 - (mor < 35 ? 6 : 0) - repet * 10 + R + N;
                case "encourager": return 4 + (55 - mor) * .35 + (10 - c.SangFroid) * .4 - (c.Ego >= 15 && mor > 60 ? 4 : 0) - repet * 8 + R + N;
                case "titulaire": return (tit ? 6 + (c.Ambition - 10) * .4 : 10 + (c.Ambition - 10)) + R + N;
                case "rotation": return 4 - (c.Ambition - 10) * .9 - (c.Ego - 10) * .6 + (tit ? -8 : 4) + R + N;
                case "role":
                    string donne = u.RoleDe(p.Id) ?? p.Role;
                    return (donne == p.Role ? 10 : (c.Pro - 10) - (c.Ego - 10) * 1.2) - repet * 8 + R + N;
                case "rassurer": return 4 + (c.Loyaute - 10) * 1.2 - (u.Rep < 50 ? (c.Ambition - 10) * .5 : 0) - (r.Depart != null ? 6 : 0) + R + N;
                case "ouvrir": return (veut ? 10 + (c.Ambition - 10) * .6 : -6 - (c.Loyaute - 10) * 1.5) + R * .5 + N;
                case "refuser_temps": return -8 + (c.Pro - 10) + (c.Loyaute - 10) * .6 - (c.Ambition - 10) * .8 - (c.Ego - 10) * .6 + R + N;
                case "augmenter": return 18 + R * .5 + N;
                case "refuser_salaire": return -6 + (c.Loyaute - 10) - (c.Ambition - 10) * .6 - (c.Ego - 10) * .5 + R + N;
                default: return 0;
            }
        }

        /// <summary>Effets (moral, confiance) pour les niveaux très bien, bien, neutre, mal, très mal.</summary>
        static readonly Dictionary<string, (double m, double c)[]> EFFETS = new Dictionary<string, (double, double)[]>
        {
            ["feliciter"] = new[] { (9.0, 6.0), (6, 4), (2, 1), (-1, -3), (-3, -6) },
            ["recadrer"] = new[] { (3.0, 5.0), (1, 3), (-3, -1), (-8, -8), (-12, -14) },
            ["encourager"] = new[] { (10.0, 5.0), (7, 3), (2, 1), (-2, -3), (-4, -6) },
            ["titulaire"] = new[] { (10.0, 6.0), (7, 4), (3, 2), (0, -1), (-2, -3) },
            ["rotation"] = new[] { (6.0, 4.0), (4, 3), (1, 0), (-5, -4), (-9, -8) },
            ["role"] = new[] { (6.0, 4.0), (4, 3), (1, 1), (-4, -4), (-8, -7) },
            ["rassurer"] = new[] { (7.0, 6.0), (5, 4), (1, 0), (-4, -4), (-8, -8) },
            ["ouvrir"] = new[] { (6.0, 3.0), (4, 2), (0, -2), (-8, -10), (-12, -15) },
            ["refuser_temps"] = new[] { (2.0, 4.0), (0, 2), (-3, -2), (-7, -7), (-11, -12) },
            ["augmenter"] = new[] { (9.0, 8.0), (7, 6), (4, 3), (2, 0), (0, -2) },
            ["refuser_salaire"] = new[] { (1.0, 3.0), (-1, 1), (-4, -3), (-8, -8), (-12, -12) },
        };

        static int NiveauDe(double s) => s >= 22 ? 0 : s >= 8 ? 1 : s >= -8 ? 2 : s >= -22 ? 3 : 4;
        static string TonDe(int n) => n <= 1 ? "pos" : n == 2 ? "neu" : "neg";

        Reponse Discuter(string pid, string sujet)
        {
            var p = Pl(pid); var c = Personnalites.De(p); var r = Rel(pid);
            var h = Des("disc", SemAbs, pid, sujet);
            double s = Score(p, c, r, sujet, h, out int repet);
            int n = NiveauDe(s); string ton = TonDe(n);
            var (dm, dc) = EFFETS[sujet][n];
            var rep = new Reponse { Ok = true, Pid = pid, Sujet = sujet, Niveau = n, Ton = ton, Cle = $"p11.rep.{sujet}.{ton}.{1 + (int)Math.Floor(h.Rnd() * 3)}" };
            if (repet > 0 && (sujet == "feliciter" || sujet == "recadrer" || sujet == "encourager" || sujet == "role")) rep.Note = "p11.note.repet";
            if (n == 0) r.Gratitude = Math.Min(5, r.Gratitude + 1);
            if ((sujet == "recadrer" || sujet == "refuser_temps" || sujet == "refuser_salaire") && n >= 3) r.Rancune = Math.Min(5, r.Rancune + (n == 4 ? 2 : 1));
            if (sujet == "titulaire" || sujet == "rotation")
            {
                rep.Promesse = new Promesse { Pid = pid, Type = sujet, Debut = SemAbs, Duree = sujet == "titulaire" ? 4 : 6, Seuil = 3 };
                Vest().Prom.Add(rep.Promesse);
            }
            if (sujet == "rassurer" && ton == "pos") r.Depart = null;
            if (sujet == "ouvrir" && ton != "neg") r.Depart = S.Season;
            if (sujet == "refuser_temps" && n == 4 && c.Ambition >= 14) r.Depart = S.Season;
            if (sujet == "refuser_salaire" && n == 4 && c.Loyaute < 10) r.Depart = S.Season;
            rep.Depart = r.Depart != null;
            p.Mor = Clamp(p.Mor + dm, 5, 100); r.Conf = Clamp(r.Conf + dc, 0, 100);
            rep.DMor = dm; rep.DConf = dc;
            r.DerDisc = SemAbs; Souvenir(r, sujet, ton);
            return rep;
        }

        /* ---------- la semaine du vestiaire (appelée à la fin de Weekly) ---------- */

        string Txt(string cle, params (string k, object v)[] vals) => Langue.TxFr(cle, vals);

        /// <summary>Message de vestiaire : titre et texte en français (modèles coeur.p11.*, traduits à l'affichage), variante tirée.</summary>
        Message Annonce(string type, Hasard h, int variantes, ActionMessage act, params (string k, object v)[] vals)
        {
            int i = 1 + (int)Math.Floor(h.Rnd() * variantes);
            var m = NewsAdd(Txt($"coeur.p11.{type}.t", vals), Txt($"coeur.p11.{type}.{i}", vals), act);
            var v = Vest(); v.DerEv = SemAbs; v.Evs.Add(SemAbs); if (v.Evs.Count > 60) v.Evs.RemoveAt(0);
            return m;
        }

        void VestiaireSemaine()
        {
            if (S.User == null || S.Fired) return;
            var u = U(); if (u == null) return;
            var v = Vest(); int w = SemAbs;
            var ps = u.Roster.Select(Pl).Where(p => p != null).ToList();
            foreach (var p in ps) { var r = Rel(p.Id); r.Banc = u.Starters.Contains(p.Id) ? 0 : r.Banc + 1; }
            var C = ps.ToDictionary(p => p.Id, Personnalites.De);

            // messages restés sans réponse : le joueur se sent ignoré
            foreach (var m in S.Inbox)
            {
                if (m.Act == null || m.Act.Type != "vest" || m.Act.Done == true) continue;
                if (w - ((m.S - 1) * CAL.Length + m.W) < MSG_DELAI) continue;
                m.Act.Done = true;
                var p = Pl(m.Act.Pid); if (p == null || p.Team != S.User) continue;
                var r = Rel(p.Id); r.Conf = Clamp(r.Conf - 6, 0, 100); r.Rancune = Math.Min(5, r.Rancune + 1); p.Mor = Clamp(p.Mor - 4, 5, 100);
                Souvenir(r, "ignore", "neg");
            }

            // promesses
            foreach (var pr in v.Prom.Where(x => x.Etat == "cours").ToList())
            {
                var p = Pl(pr.Pid);
                if (p == null || p.Team != S.User) { pr.Etat = "annulee"; continue; }
                pr.Vues++; if (u.Starters.Contains(p.Id)) pr.Tenues++;
                var r = Rel(p.Id); var c = C[p.Id]; var h = Des("prom", w, p.Id);
                if (pr.Vues >= pr.Duree && pr.Tenues >= pr.Seuil)
                {
                    pr.Etat = "tenue"; p.Mor = Clamp(p.Mor + 6, 5, 100); r.Conf = Clamp(r.Conf + 10, 0, 100); r.Gratitude = Math.Min(5, r.Gratitude + 1);
                    Souvenir(r, "promesse_tenue", "pos");
                    Annonce("tenue", h, 3, null, ("j", p.Nom));
                }
                else if (pr.Vues - pr.Tenues > pr.Duree - pr.Seuil)
                {
                    pr.Etat = "rompue"; p.Mor = Clamp(p.Mor - (8 + Math.Max(0, c.Ego - 10) * .8), 5, 100); r.Conf = Clamp(r.Conf - 18, 0, 100); r.Rancune = Math.Min(5, r.Rancune + 2);
                    Souvenir(r, "promesse_rompue", "neg");
                    if (r.Depart == null && (r.Conf < 30 || c.Ambition >= 15 || c.Loyaute <= 6))
                    {
                        r.Depart = S.Season;
                        Annonce("rompue_depart", h, 3, new ActionMessage { Type = "vest", Pid = p.Id, From = "depart" }, ("j", p.Nom));
                    }
                    else Annonce("rompue", h, 3, null, ("j", p.Nom));
                }
            }

            // rancune et gratitude s'effacent, la confiance revient lentement vers sa base
            foreach (var p in ps)
            {
                var r = Rel(p.Id);
                if (w % 5 == 0) { r.Rancune = Math.Max(0, r.Rancune - 1); r.Gratitude = Math.Max(0, r.Gratitude - 1); }
                r.Conf += (ConfBase(p) - r.Conf) * .03;
            }

            // dynamique du vestiaire (sans message) : leader, mécontents qui contaminent, egos qui se heurtent
            var leader = ps.Where(p => C[p.Id].Leadership >= 14).OrderByDescending(p => C[p.Id].Leadership).ThenBy(p => p.Id, StringComparer.Ordinal).FirstOrDefault();
            if (leader != null)
            {
                double d = leader.Mor >= 60 ? .6 : leader.Mor < 40 ? -.6 : 0;
                if (d != 0) foreach (var p in ps) if (p != leader) p.Mor = Clamp(p.Mor + d, 5, 100);
            }
            var grognons = ps.Where(p => p.Mor < 32 && (C[p.Id].Ego >= 12 || C[p.Id].Leadership >= 10)).ToList();
            if (grognons.Count > 0)
                foreach (var p in ps) { int n = grognons.Count(g => g != p); if (n > 0) p.Mor = Clamp(p.Mor - Math.Min(.8, .4 * n), 5, 100); }
            var stars = u.Starters.Select(Pl).Where(p => p != null && C.ContainsKey(p.Id) && C[p.Id].Ego >= 15).ToList();
            foreach (var a in stars) foreach (var b in stars)
                    if (string.CompareOrdinal(a.Id, b.Id) < 0) { double ch = Clamp(Chem(a, b.Id) - .8, 0, 100); a.Chem[b.Id] = ch; b.Chem[a.Id] = ch; }

            // un événement de vestiaire de temps en temps (1 à 3 par mois) : jamais deux semaines de suite, forcé après 4 semaines calmes
            int gap = w - v.DerEv;
            if (gap < EV_PAUSE || ps.Count == 0) return;
            var hv = Des("ev", w);
            if (gap < EV_FORCE && hv.Rnd() >= EV_CHANCE) return;
            var cands = Candidats(u, ps, C, w);
            double tot = cands.Sum(x => x.poids); if (tot <= 0) return;
            double t = hv.Rnd() * tot;
            foreach (var x in cands) { t -= x.poids; if (t <= 0) { x.faire(hv); break; } }
        }

        int DerType(string type) => Vest().DerType.Ou(type, -99);

        List<(double poids, Action<Hasard> faire)> Candidats(Equipe u, List<Joueur> ps, Dictionary<string, Caractere> C, int w)
        {
            var l = new List<(double, Action<Hasard>)>();
            bool Attend(Joueur p) => S.Inbox.Any(m => m.Act != null && m.Act.Type == "vest" && m.Act.Done != true && m.Act.Pid == p.Id);
            foreach (var p in ps)
            {
                var r = Rel(p.Id); var c = C[p.Id]; var q = p;
                if (Attend(p)) continue;
                if (r.Banc >= 3 && (c.Ambition >= 12 || c.Ego >= 13) && PromesseDe(p.Id) == null && Recents(r, "ev_temps", 6) == 0)
                    l.Add((3 + r.Banc * .5, h => { Souvenir(Rel(q.Id), "ev_temps", "neu"); Annonce("temps", h, 3, new ActionMessage { Type = "vest", Pid = q.Id, From = "temps" }, ("j", q.Nom), ("n", Rel(q.Id).Banc)); }));
                if (q.Ct != null && q.Ct.Sal < Ask(q) * .8 && (c.Ambition >= 11 || c.Ego >= 13) && q.Mor >= 40 && FormeRecente(q.Id) >= 0 && Recents(r, "ev_salaire", 10) == 0)
                {
                    double sal = Math.Max(q.Ct.Sal + 100, RoundJs(Ask(q) * .95 / 50) * 50);
                    l.Add((2, h => { Souvenir(Rel(q.Id), "ev_salaire", "neu"); Annonce("salaire", h, 3, new ActionMessage { Type = "vest", Pid = q.Id, From = "salaire", Sal = sal }, ("j", q.Nom), ("s", Eur(sal))); }));
                }
                if (r.Depart == null && (r.Conf < 25 || (q.Mor < 30 && c.Ambition >= 13)))
                    l.Add((4, h => { Rel(q.Id).Depart = S.Season; Souvenir(Rel(q.Id), "ev_depart", "neg"); Annonce("depart", h, 3, new ActionMessage { Type = "vest", Pid = q.Id, From = "depart" }, ("j", q.Nom)); }));
                if (q.Mor >= 78 && r.Conf >= 65 && Recents(r, "ev_merci", 10) == 0)
                    l.Add((1.5, h => { var rr = Rel(q.Id); rr.Conf = Clamp(rr.Conf + 2, 0, 100); Souvenir(rr, "ev_merci", "pos"); Annonce("merci", h, 3, null, ("j", q.Nom)); }));
            }
            var leader = ps.Where(p => C[p.Id].Leadership >= 14).OrderByDescending(p => C[p.Id].Leadership).ThenBy(p => p.Id, StringComparer.Ordinal).FirstOrDefault();
            if (leader != null && leader.Mor >= 60 && ps.Average(p => p.Mor) < 52 && w - DerType("leader") >= 8)
                l.Add((2, h => { Vest().DerType["leader"] = w; foreach (var p in ps) if (p != leader) p.Mor = Clamp(p.Mor + 4, 5, 100); Annonce("leader", h, 3, null, ("j", leader.Nom)); }));
            var stars = u.Starters.Select(Pl).Where(p => p != null && C.ContainsKey(p.Id) && C[p.Id].Ego >= 15).OrderBy(p => p.Id, StringComparer.Ordinal).ToList();
            if (stars.Count >= 2 && Chem(stars[0], stars[1].Id) < 60 && w - DerType("clash") >= 8)
                l.Add((2, h =>
                {
                    Vest().DerType["clash"] = w; var a = stars[0]; var b = stars[1];
                    double ch = Clamp(Chem(a, b.Id) - 6, 0, 100); a.Chem[b.Id] = ch; b.Chem[a.Id] = ch;
                    Annonce("clash", h, 3, null, ("j", a.Nom), ("k", b.Nom));
                }));
            var grognon = ps.Where(p => p.Mor < 32).OrderBy(p => p.Mor).ThenBy(p => p.Id, StringComparer.Ordinal).FirstOrDefault();
            if (grognon != null && ps.Count > 1 && w - DerType("contagion") >= 6)
                l.Add((2, h => { Vest().DerType["contagion"] = w; foreach (var p in ps) if (p != grognon) p.Mor = Clamp(p.Mor - 3, 5, 100); Annonce("contagion", h, 3, null, ("j", grognon.Nom)); }));
            if (ps.Count >= 2)
                l.Add((1, h =>
                {
                    Vest().DerType["vie"] = w;
                    var a = ps[(int)Math.Floor(h.Rnd() * ps.Count)]; var autres = ps.Where(p => p != a).ToList(); var b = autres[(int)Math.Floor(h.Rnd() * autres.Count)];
                    double ch = Clamp(Chem(a, b.Id) + 2, 0, 100); a.Chem[b.Id] = ch; b.Chem[a.Id] = ch; a.Mor = Clamp(a.Mor + 1, 5, 100); b.Mor = Clamp(b.Mor + 1, 5, 100);
                    Annonce("vie", h, 4, null, ("j", a.Nom), ("k", b.Nom));
                }));
            return l;
        }

        /// <summary>Nouvelle saison : on oublie les joueurs qui n'existent plus.</summary>
        void VestiaireNettoyer()
        {
            if (S.Vest == null) return;
            foreach (var id in S.Vest.Rel.Cles.ToList()) if (!S.Players.Contient(id)) S.Vest.Rel.Retirer(id);
            S.Vest.Prom.RemoveAll(x => x.Etat != "cours" && x.Debut < SemAbs - 2 * CAL.Length);
        }
    }
}
