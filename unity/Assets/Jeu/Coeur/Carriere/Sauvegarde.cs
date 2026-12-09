using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;

namespace Kickdrive.Coeur.Carriere
{
    /// <summary>
    /// Sauvegarde (js/commun/sauvegarde.js) : la partie s'écrit dans le même JSON que JSON.stringify(S) de la version navigateur,
    /// mêmes clés dans le même ordre. Une sauvegarde du navigateur (code ou fichier) se charge donc telle quelle dans Unity.
    /// </summary>
    public static class Sauvegarde
    {
        public const int VERSION = 2;

        static JsonNoeud N(double v) => JsonNoeud.De(v);
        static JsonNoeud N(double? v) => v.HasValue ? JsonNoeud.De(v.Value) : JsonNul.Valeur;
        static JsonNoeud T(string v) => JsonNoeud.De(v);
        static JsonNoeud B(bool v) => JsonNoeud.De(v);
        static JsonTableau Textes(IEnumerable<string> l) { var t = new JsonTableau(); foreach (var x in l) t.Add(T(x)); return t; }
        static JsonTableau Nombres(IEnumerable<double> l) { var t = new JsonTableau(); foreach (var x in l) t.Add(N(x)); return t; }
        static JsonObjet Carte<V>(Ordre<V> o, Func<V, JsonNoeud> f) { var j = new JsonObjet(); if (o != null) foreach (var k in o.Cles) j[k] = f(o[k]); return j; }

        /* ---------- écrire ---------- */
        public static string Ecrire(Partie S) => EnJson(S).Ecrire();

        public static JsonObjet EnJson(Partie S)
        {
            var o = new JsonObjet();
            o["v"] = N(S.V); o["season"] = N(S.Season); o["year"] = N(S.Year); o["week"] = N(S.Week);
            o["teams"] = Carte(S.Teams, EquipeJson); o["players"] = Carte(S.Players, JoueurJson); o["staff"] = Carte(S.Staff, StaffJson);
            o["know"] = Carte(S.Know, N); o["watch"] = Textes(S.Watch);
            var ib = new JsonTableau(); foreach (var m in S.Inbox) ib.Add(MessageJson(m)); o["inbox"] = ib;
            var fin = new JsonObjet();
            var h = new JsonTableau(); foreach (var x in S.Fin.Hist) { var l = new JsonObjet(); l["s"] = N(x.S); l["w"] = N(x.W); l["b"] = N(x.B); h.Add(l); }
            var lg = new JsonTableau(); foreach (var x in S.Fin.Log) { var l = new JsonObjet(); l["s"] = N(x.S); l["w"] = N(x.W); l["label"] = T(x.Label); l["amt"] = N(x.Amt); lg.Add(l); }
            fin["hist"] = h; fin["log"] = lg; o["fin"] = fin;
            o["board"] = S.Board == null ? (JsonNoeud)JsonNul.Valeur : ConseilJson(S.Board);
            o["event"] = S.Event == null ? (JsonNoeud)JsonNul.Valeur : TournoiJson(S.Event);
            var hi = new JsonTableau(); foreach (var r in S.Hist) { var l = new JsonObjet(); l["s"] = N(r.S); l["name"] = T(r.Name); l["place"] = N(r.Place); hi.Add(l); }
            o["hist"] = hi; o["troph"] = Textes(S.Troph); o["nid"] = N(S.Nid);
            o["names"] = Carte(S.Names, b => N(1));
            o["user"] = T(S.User); o["man"] = T(S.Man); o["plan"] = S.Plan == null ? (JsonNoeud)JsonNul.Valeur : Textes(S.Plan);
            o["focus"] = Carte(S.Focus, T);
            o["sb"] = S.Sb == null ? (JsonNoeud)JsonNul.Valeur : SbJson(S.Sb);
            o["neg"] = N(S.Neg); o["fired"] = B(S.Fired); o["fictif"] = B(S.Fictif);
            if (S.Seed.HasValue) o["seed"] = N(S.Seed.Value);
            if (S.Budget.HasValue) o["budget"] = N(S.Budget.Value);
            if (S.Contrat != null) o["contrat"] = ContratJson(S.Contrat);
            if (S.FinS != null) o["finS"] = Carte(S.FinS, N);
            if (S.Form != null) o["form"] = Textes(S.Form);
            if (S.Bilan != null)
            {
                var b = new JsonObjet();
                foreach (var kv in S.Bilan)
                {
                    var f = new JsonObjet(); f["w"] = N(kv.Value.W); f["l"] = N(kv.Value.L); f["gw"] = N(kv.Value.Gw); f["gl"] = N(kv.Value.Gl);
                    f["j"] = Carte(kv.Value.J, x => { var j = new JsonObjet(); j["nm"] = T(x.Nm); j["gp"] = N(x.Gp); j["g"] = N(x.G); j["as"] = N(x.As); j["sv"] = N(x.Sv); j["mvp"] = N(x.Mvp); return j; });
                    b[kv.Key.ToString()] = f;
                }
                o["bilan"] = b;
            }
            if (S.LastEvent != null) { var l = new JsonObjet(); l["name"] = T(S.LastEvent.Name); l["br"] = TableauJson(S.LastEvent.Br); l["type"] = T(S.LastEvent.Type); o["lastEvent"] = l; }
            if (S.Chomage != null)
            {
                var c = new JsonObjet(); c["from"] = T(S.Chomage.From); c["raison"] = T(S.Chomage.Raison); c["offers"] = Textes(S.Chomage.Offers);
                if (S.Chomage.Fin.HasValue) c["fin"] = B(S.Chomage.Fin.Value);
                o["chomage"] = c;
            }
            if (S.FinContrat != null) o["finContrat"] = S.FinContrat == "true" ? B(true) : T(S.FinContrat);
            if (S.Inst != null) o["inst"] = Carte(S.Inst, x => N(x));
            if (S.Camp != null) o["camp"] = Carte(S.Camp, x => N(x));
            if (S.Picks != null) { var p = new JsonObjet(); foreach (var kv in S.Picks) p[kv.Key.ToString()] = Textes(kv.Value); o["picks"] = p; }
            if (S.Circuit != null) o["circuit"] = EtatCircuit.EnJson(S.Circuit);
            if (S.Vest != null) o["vest"] = VestJson(S.Vest);
            if (S.Merc != null) o["merc"] = EtatMercato.EnJson(S.Merc);
            if (S.Presse != null) o["presse"] = EtatPresse.EnJson(S.Presse);
            if (S.Leg != null) o["leg"] = EtatLegendes.EnJson(S.Leg);
            if (S.Club != null) o["club"] = EtatClub.EnJson(S.Club);
            if (S.Mgr != null) o["mgr"] = EtatManager.EnJson(S.Mgr);
            if (S.Acad != null) o["acad"] = EtatFormation.EnJson(S.Acad);
            if (S.Scen != null) o["scen"] = EtatScenario.EnJson(S.Scen);
            if (S.Pack != null) o["pack"] = InfoPack.EnJson(S.Pack);
            foreach (var k in S.Autres.Cles) o[k] = S.Autres[k];
            return Ranger(o, (IEnumerable<string>)S.OrdreCles ?? ORDRE);
        }

        /// <summary>Ordre des clés de S dans une partie du navigateur (celui de leur première écriture dans une carrière ordinaire).</summary>
        static readonly string[] ORDRE =
        {
            "v", "season", "year", "week", "teams", "players", "staff", "know", "watch", "inbox", "fin", "board", "event", "hist", "troph", "nid", "names", "user", "man",
            "plan", "focus", "sb", "neg", "fired", "fictif", "seed", "budget", "contrat", "guide", "tuto", "finS", "form", "bilan", "lastEvent", "bilanS",
        };

        static JsonObjet Ranger(JsonObjet o, IEnumerable<string> ordre)
        {
            var r = new JsonObjet();
            foreach (var k in ordre) if (o.A(k)) r[k] = o.Get(k);
            foreach (var k in o.Cles) if (!r.A(k)) r[k] = o.Get(k);
            return r;
        }

        static JsonObjet EquipeJson(Equipe t)
        {
            var o = new JsonObjet();
            o["id"] = T(t.Id); o["name"] = T(t.Name); o["short"] = T(t.Short); o["region"] = T(t.Region); o["rep"] = N(t.Rep); o["budget"] = N(t.Budget);
            o["col"] = Textes(t.Col); o["roster"] = Textes(t.Roster); o["starters"] = Textes(t.Starters);
            var tac = new JsonObjet(); tac["tempo"] = N(t.Tac.Tempo); tac["press"] = N(t.Tac.Press); tac["boost"] = N(t.Tac.Boost); tac["style"] = T(t.Tac.Style); tac["demo"] = N(t.Tac.Demo); tac["kick"] = T(t.Tac.Kick);
            o["tac"] = tac;
            var role = new JsonObjet(); foreach (var kv in t.Role) role[kv.Key] = T(kv.Value); o["role"] = role;
            var pts = new JsonObjet(); pts["sp"] = N(t.Pts.Sp); pts["ss"] = N(t.Pts.Ss); o["pts"] = pts;
            o["staffQ"] = N(t.StaffQ);
            if (t.Staff == null) o["staff"] = JsonNul.Valeur;
            else
            {
                var s = new JsonObjet(); s["coach"] = T(t.Staff.Coach); s["assistant"] = T(t.Staff.Assistant); s["analyst"] = T(t.Staff.Analyst); s["psy"] = T(t.Staff.Psy); s["scouts"] = Textes(t.Staff.Scouts);
                o["staff"] = s;
            }
            return o;
        }

        internal static JsonObjet JoueurJson(Joueur p)
        {
            var o = new JsonObjet();
            o["id"] = T(p.Id); o["name"] = T(p.Nom); o["age"] = N(p.Age); o["nat"] = T(p.Nat); o["region"] = T(p.Region); o["role"] = T(p.Role);
            var a = new JsonObjet(); for (int k = 0; k < Attr.Nombre; k++) a[Attr.Cles[k]] = N(p.A[k]); o["a"] = a;
            o["pot"] = N(p.Pot); o["peak"] = N(p.Peak); o["amb"] = N(p.Amb); o["loy"] = N(p.Loy); o["tilt"] = N(p.Tilt); o["traits"] = Textes(p.Traits);
            o["team"] = T(p.Team);
            if (p.Ct == null) o["ct"] = JsonNul.Valeur;
            else
            {
                var c = new JsonObjet(); c["sal"] = N(p.Ct.Sal); c["end"] = N(p.Ct.End);
                if (p.Ct.Ind.HasValue) c["ind"] = N(p.Ct.Ind.Value);
                if (p.Ct.Part.HasValue) c["part"] = N(p.Ct.Part.Value);
                if (p.Ct.Clause.HasValue) c["cl"] = N(p.Ct.Clause.Value);
                o["ct"] = c;
            }
            o["mor"] = N(p.Mor); o["fat"] = N(p.Fat); o["pop"] = N(p.Pop);
            var ch = new JsonObjet(); foreach (var kv in p.Chem) ch[kv.Key] = N(kv.Value); o["chem"] = ch;
            o["nz"] = Nombres(p.Nz);
            var ss = new JsonObjet(); ss["gp"] = N(p.Ss.Gp); ss["g"] = N(p.Ss.G); ss["as"] = N(p.Ss.As); ss["sv"] = N(p.Ss.Sv); ss["sh"] = N(p.Ss.Sh); ss["mvp"] = N(p.Ss.Mvp); o["ss"] = ss;
            var car = new JsonObjet(); car["gp"] = N(p.Car.Gp); car["g"] = N(p.Car.G); car["t"] = N(p.Car.T); o["car"] = car;
            if (p.Vh.HasValue) o["vh"] = N(p.Vh.Value);
            if (p.Vg != null) o["vg"] = Nombres(p.Vg.Select(x => (double)x));
            if (p.Upg.HasValue) o["upg"] = N(p.Upg.Value);
            if (p.UpgS.HasValue) o["upgS"] = N(p.UpgS.Value);
            return o;
        }

        static JsonObjet StaffJson(Staff s)
        {
            var o = new JsonObjet();
            o["id"] = T(s.Id); o["name"] = T(s.Name); o["role"] = T(s.Role); o["skill"] = N(s.Skill); o["judge"] = N(s.Judge); o["sal"] = N(s.Sal);
            o["team"] = T(s.Team); o["reg"] = T(s.Reg); o["age"] = N(s.Age);
            return o;
        }

        static JsonObjet MessageJson(Message m)
        {
            var o = new JsonObjet();
            o["id"] = T(m.Id); o["s"] = N(m.S); o["w"] = N(m.W); o["title"] = T(m.Title); o["body"] = T(m.Body); o["read"] = B(m.Read);
            if (m.Act == null) o["act"] = JsonNul.Valeur;
            else
            {
                var a = new JsonObjet(); a["type"] = T(m.Act.Type);
                if (m.Act.Type == "offer") { a["pid"] = T(m.Act.Pid); a["from"] = T(m.Act.From); a["fee"] = N(m.Act.Fee); }
                else if (m.Act.Type == "presse") { a["pid"] = T(m.Act.Pid); a["from"] = T(m.Act.From); }
                else if (m.Act.Type == "mgrOffre" || m.Act.Type == "mgrNat") { a["pid"] = T(m.Act.Pid); a["from"] = T(m.Act.From); }
                else if (m.Act.Type == "acad" || m.Act.Type == "detect" || m.Act.Type == "sponsor" || m.Act.Type == "createur") { a["pid"] = T(m.Act.Pid); a["from"] = T(m.Act.From); a["fee"] = N(m.Act.Fee); } // lot C : sinon la réponse est perdue au chargement
                else if (m.Act.Type == "vest") { a["pid"] = T(m.Act.Pid); a["from"] = T(m.Act.From); a["sal"] = N(m.Act.Sal); }
                else { a["dur"] = N(m.Act.Dur); a["sal"] = N(m.Act.Sal); }
                if (m.Act.Done.HasValue) a["done"] = B(m.Act.Done.Value);
                o["act"] = a;
            }
            if (m.Monde.HasValue) o["monde"] = B(m.Monde.Value);
            return o;
        }

        /// <summary>Vestiaire (P11) : clé « vest », absente des parties qui n'en ont pas (navigateur, vieilles sauvegardes).</summary>
        static JsonObjet VestJson(Vestiaire v)
        {
            var o = new JsonObjet(); o["g"] = N(v.Graine); o["der"] = N(v.DerEv); o["evs"] = Nombres(v.Evs.Select(x => (double)x));
            o["dt"] = Carte(v.DerType, x => N(x));
            o["rel"] = Carte(v.Rel, r =>
            {
                var j = new JsonObjet(); j["c"] = N(r.Conf); j["r"] = N(r.Rancune); j["gr"] = N(r.Gratitude); j["dd"] = N(r.DerDisc); j["b"] = N(r.Banc);
                if (r.Depart.HasValue) j["dep"] = N(r.Depart.Value);
                var sv = new JsonTableau();
                foreach (var s in r.Souv) { var x = new JsonObjet(); x["s"] = N(s.S); x["w"] = N(s.W); x["k"] = T(s.Sujet); x["t"] = T(s.Ton); sv.Add(x); }
                j["sv"] = sv; return j;
            });
            var pr = new JsonTableau();
            foreach (var p in v.Prom)
            {
                var j = new JsonObjet(); j["pid"] = T(p.Pid); j["type"] = T(p.Type); j["etat"] = T(p.Etat); j["d"] = N(p.Debut); j["n"] = N(p.Duree); j["seuil"] = N(p.Seuil); j["vues"] = N(p.Vues); j["ten"] = N(p.Tenues);
                pr.Add(j);
            }
            o["prom"] = pr;
            return o;
        }

        static Vestiaire LireVest(JsonObjet o)
        {
            var v = new Vestiaire { Graine = (long)Nb(o, "g", 1), DerEv = Ent(o, "der", -99) };
            if (v.Graine < 1) v.Graine = 1;
            if (Present(o, "evs")) v.Evs = o.Get("evs").Tableau.Elements.Select(x => x.Entier).ToList();
            if (Obj(o, "dt") is JsonObjet dt) foreach (var k in dt.Cles) v.DerType[k] = Ent(dt, k);
            if (Obj(o, "rel") is JsonObjet rel)
                foreach (var k in rel.Cles)
                {
                    var j = rel.Get(k).Objet;
                    var r = new Relation { Conf = Nb(j, "c", 50), Rancune = Ent(j, "r"), Gratitude = Ent(j, "gr"), DerDisc = Ent(j, "dd", -99), Banc = Ent(j, "b"), Depart = EntOu(j, "dep") };
                    if (Present(j, "sv")) foreach (var x in j.Get("sv").Tableau.Elements) { var s = x.Objet; r.Souv.Add(new Souvenir { S = Ent(s, "s"), W = Ent(s, "w"), Sujet = Txt(s, "k"), Ton = Txt(s, "t") }); }
                    v.Rel[k] = r;
                }
            if (Present(o, "prom"))
                foreach (var x in o.Get("prom").Tableau.Elements)
                {
                    var j = x.Objet;
                    v.Prom.Add(new Promesse { Pid = Txt(j, "pid"), Type = Txt(j, "type"), Etat = Txt(j, "etat") ?? "cours", Debut = Ent(j, "d"), Duree = Ent(j, "n"), Seuil = Ent(j, "seuil", 3), Vues = Ent(j, "vues"), Tenues = Ent(j, "ten") });
                }
            return v;
        }

        static JsonObjet ConseilJson(Conseil c)
        {
            var o = new JsonObjet(); o["conf"] = N(c.Conf);
            if (c.Obj == null) o["obj"] = JsonNul.Valeur;
            else { var b = new JsonObjet(); b["code"] = T(c.Obj.Code); b["i"] = N(c.Obj.I); b["n"] = N(c.Obj.N); b["text"] = T(c.Obj.Text); o["obj"] = b; }
            if (c.C0.HasValue) o["c0"] = N(c.C0.Value);
            return o;
        }

        static JsonObjet SbJson(SaisonBilan s)
        {
            var o = new JsonObjet(); o["open"] = N(s.Open); o["maj"] = B(s.Maj); o["wq"] = B(s.Wq); o["mwin"] = B(s.Mwin); o["wwin"] = B(s.Wwin);
            if (s.MajP.HasValue) o["majP"] = N(s.MajP.Value);
            if (s.Gw.HasValue) o["gw"] = N(s.Gw.Value);
            if (s.ObjOk.HasValue) o["objOk"] = B(s.ObjOk.Value);
            return o;
        }

        static JsonObjet ContratJson(ContratManager c)
        {
            var o = new JsonObjet(); o["dur"] = N(c.Dur); o["sal"] = N(c.Sal); o["s"] = N(c.S);
            if (c.Attente.HasValue) o["attente"] = B(c.Attente.Value);
            return o;
        }

        static JsonObjet TableauJson(Tableau br)
        {
            var o = new JsonObjet(); var rs = new JsonTableau();
            foreach (var r in br.Rounds)
            {
                var t = new JsonTableau();
                foreach (var m in r)
                {
                    var j = new JsonObjet(); j["a"] = T(m.A); j["b"] = T(m.B); j["w"] = T(m.W); j["wa"] = N(m.Wa); j["wb"] = N(m.Wb);
                    var g = new JsonTableau(); foreach (var x in m.Games) g.Add(Nombres(x.Select(v => (double)v))); j["games"] = g;
                    t.Add(j);
                }
                rs.Add(t);
            }
            o["rounds"] = rs; o["R"] = N(br.R); o["type"] = T(br.Type); o["n"] = N(br.N);
            return o;
        }

        static JsonObjet TournoiJson(Tournoi e)
        {
            var o = new JsonObjet(); o["type"] = T(e.Type); o["name"] = T(e.Name); o["lan"] = B(e.Lan); o["br"] = TableauJson(e.Br); o["done"] = B(e.Done);
            if (e.N.HasValue) o["n"] = N(e.N.Value);
            if (e.Ss0 != null) o["ss0"] = Carte(e.Ss0, s => { var j = new JsonObjet(); j["gp"] = N(s.Gp); j["g"] = N(s.G); j["as"] = N(s.As); j["sv"] = N(s.Sv); j["sh"] = N(s.Sh); j["mvp"] = N(s.Mvp); return j; });
            return o;
        }

        /* ---------- lire ---------- */
        static bool Present(JsonObjet o, string k) => o.A(k) && !o.Get(k).EstNul;
        static string Txt(JsonObjet o, string k) => o.A(k) ? o.Get(k).Texte : null;
        static double Nb(JsonObjet o, string k, double d = 0) => Present(o, k) && o.Get(k) is JsonNombre n ? n.V : d;
        static int Ent(JsonObjet o, string k, int d = 0) => (int)Nb(o, k, d);
        static int? EntOu(JsonObjet o, string k) => Present(o, k) ? (int?)Ent(o, k) : null;
        static bool Vrai(JsonObjet o, string k) => Present(o, k) && (o.Get(k) is JsonBool b ? b.V : o.Get(k) is JsonNombre n ? n.V != 0 : o.Get(k) is JsonTexte t && t.V.Length > 0);
        static List<string> Liste(JsonObjet o, string k) => Present(o, k) ? o.Get(k).Tableau.Elements.Select(x => x.Texte).ToList() : new List<string>();
        static JsonObjet Obj(JsonObjet o, string k) => Present(o, k) ? o.Get(k).Objet : null;

        /// <summary>Champs de S que la partie connaît ; les autres vont tels quels dans Partie.Autres.</summary>
        static readonly HashSet<string> CONNUS = new HashSet<string>
        {
            "v", "season", "year", "week", "teams", "players", "staff", "know", "watch", "inbox", "fin", "board", "event", "hist", "troph", "nid", "names", "user", "man",
            "plan", "focus", "sb", "neg", "fired", "fictif", "seed", "budget", "contrat", "finS", "form", "bilan", "lastEvent", "chomage", "finContrat", "inst", "camp", "picks", "circuit", "vest", "merc", "presse",
            "leg",
            "club", "acad", "mgr",
            "scen",
            "pack",
        };

        /// <summary>Lit une sauvegarde (texte JSON). Null si ce n'est pas une partie valide (saveOk) ou si elle vient d'une version plus récente.</summary>
        public static Partie Lire(string texte)
        {
            JsonObjet o;
            try { o = JsonNoeud.Lire(texte) as JsonObjet; } catch (Exception) { return null; }
            if (o == null || !(o.Get("v") is JsonNombre v) || v.V != Math.Floor(v.V) || v.V < 1 || v.V > VERSION) return null;
            var tm = Obj(o, "teams"); string user = Txt(o, "user");
            if (string.IsNullOrEmpty(user) || tm == null || Obj(o, "players") == null || !tm.A(user)) return null;
            Migrer(o);
            return DepuisJson(o);
        }

        /// <summary>migrer : met une ancienne sauvegarde au format courant (SAUV.migr).</summary>
        static void Migrer(JsonObjet o)
        {
            int v = Ent(o, "v");
            while (v < VERSION)
            {
                if (v == 1 && Obj(o, "shop") is JsonObjet shop) MigrerV1(shop);
                v++;
            }
            o["v"] = N(v);
        }

        static readonly Dictionary<string, string> LIVREES = new Dictionary<string, string>
        {
            ["30lug0"] = "L01", ["1yqdgbg"] = "L02", ["aiw8rv"] = "L03", ["s90jyv"] = "L04", ["rpkr7s"] = "L05", ["21l3mg"] = "L06", ["blupch"] = "L07", ["957osx"] = "L08",
            ["s0yn2o"] = "L09", ["18n78l1"] = "L10", ["1fslc9m"] = "L11", ["g4c6jw"] = "L12", ["1v2d88g"] = "L13", ["ugq968"] = "L14", ["1dme6bi"] = "L15", ["9z6hvu"] = "L16",
            ["1wqauea"] = "L17", ["n5dc7d"] = "L18", ["1qfqij9"] = "L19", ["19jn3u0"] = "L20", ["1anjf72"] = "L21", ["h6zbf3"] = "L22", ["16pfmkz"] = "L23",
        };

        /// <summary>hNom : empreinte FNV-1a d'un nom, en base 36.</summary>
        public static string HNom(string t)
        {
            uint x = 2166136261;
            for (int i = 0; i < t.Length; i++)
            {
                int c = char.ConvertToUtf32(t, i); if (char.IsHighSurrogate(t[i])) i++;
                x ^= (uint)c; x = unchecked(x * 16777619);
            }
            const string chiffres = "0123456789abcdefghijklmnopqrstuvwxyz";
            if (x == 0) return "0";
            var s = ""; while (x > 0) { s = chiffres[(int)(x % 36)] + s; x /= 36; }
            return s;
        }

        static void MigrerV1(JsonObjet shop)
        {
            string F(string k) => LIVREES.TryGetValue(HNom(k), out var l) ? l : k;
            var own = new JsonTableau(); foreach (var x in Liste(shop, "own")) own.Add(T(F(x))); shop["own"] = own;
            if (Present(shop, "eq") && shop.Get("eq") is JsonTexte eq) shop["eq"] = T(F(eq.V));
        }

        public static Partie DepuisJson(JsonObjet o)
        {
            var S = new Partie
            {
                V = Ent(o, "v", 2), Season = Ent(o, "season", 1), Year = Ent(o, "year", 2027), Week = Ent(o, "week"), Nid = Ent(o, "nid", 1),
                User = Txt(o, "user"), Man = Txt(o, "man") ?? "", Neg = Nb(o, "neg"), Fired = Vrai(o, "fired"), Fictif = !o.A("fictif") || Vrai(o, "fictif"),
            };
            if (Obj(o, "teams") is JsonObjet tm) foreach (var k in tm.Cles) S.Teams[k] = LireEquipe(tm.Get(k).Objet);
            if (Obj(o, "players") is JsonObjet pl) foreach (var k in pl.Cles) S.Players[k] = LireJoueur(pl.Get(k).Objet);
            if (Obj(o, "staff") is JsonObjet st) foreach (var k in st.Cles) S.Staff[k] = LireStaff(st.Get(k).Objet);
            if (Obj(o, "know") is JsonObjet kn) foreach (var k in kn.Cles) S.Know[k] = Nb(kn, k);
            S.Watch = Liste(o, "watch");
            if (Present(o, "inbox")) foreach (var m in o.Get("inbox").Tableau.Elements) S.Inbox.Add(LireMessage(m.Objet));
            if (Obj(o, "fin") is JsonObjet fin)
            {
                if (Present(fin, "hist")) foreach (var x in fin.Get("hist").Tableau.Elements) { var l = x.Objet; S.Fin.Hist.Add(new LigneHisto { S = Ent(l, "s"), W = Ent(l, "w"), B = Nb(l, "b") }); }
                if (Present(fin, "log")) foreach (var x in fin.Get("log").Tableau.Elements) { var l = x.Objet; S.Fin.Log.Add(new LigneFinance { S = Ent(l, "s"), W = Ent(l, "w"), Label = Txt(l, "label"), Amt = Nb(l, "amt") }); }
            }
            if (Obj(o, "board") is JsonObjet bd)
            {
                S.Board = new Conseil { Conf = Nb(bd, "conf"), C0 = Present(bd, "c0") ? (double?)Nb(bd, "c0") : null };
                if (Obj(bd, "obj") is JsonObjet ob) S.Board.Obj = new Objectif { Code = Txt(ob, "code"), I = Ent(ob, "i"), N = Ent(ob, "n"), Text = Txt(ob, "text") };
            }
            if (Obj(o, "event") is JsonObjet ev)
            {
                S.Event = new Tournoi { Type = Txt(ev, "type"), Name = Txt(ev, "name"), Lan = Vrai(ev, "lan"), Done = Vrai(ev, "done"), Br = LireTableau(Obj(ev, "br")), N = EntOu(ev, "n") };
                if (Obj(ev, "ss0") is JsonObjet s0) { S.Event.Ss0 = new Ordre<StatsSaison>(); foreach (var k in s0.Cles) S.Event.Ss0[k] = LireSs(s0.Get(k).Objet); }
            }
            if (Present(o, "hist")) foreach (var x in o.Get("hist").Tableau.Elements) { var l = x.Objet; S.Hist.Add(new Resultat { S = Ent(l, "s"), Name = Txt(l, "name"), Place = Ent(l, "place") }); }
            S.Troph = Liste(o, "troph");
            if (Obj(o, "names") is JsonObjet nm) foreach (var k in nm.Cles) S.Names[k] = true;
            S.Plan = Present(o, "plan") ? Liste(o, "plan") : null;
            if (Obj(o, "focus") is JsonObjet fo) foreach (var k in fo.Cles) S.Focus[k] = Txt(fo, k);
            if (Obj(o, "sb") is JsonObjet sb)
                S.Sb = new SaisonBilan { Open = Ent(sb, "open", 99), Maj = Vrai(sb, "maj"), Wq = Vrai(sb, "wq"), Mwin = Vrai(sb, "mwin"), Wwin = Vrai(sb, "wwin"), MajP = EntOu(sb, "majP"), Gw = EntOu(sb, "gw"), ObjOk = Present(sb, "objOk") ? (bool?)Vrai(sb, "objOk") : null };
            if (Present(o, "seed")) S.Seed = (long)Nb(o, "seed");
            if (Present(o, "budget")) S.Budget = Nb(o, "budget");
            if (Obj(o, "contrat") is JsonObjet ct) S.Contrat = new ContratManager { Dur = Ent(ct, "dur"), Sal = Nb(ct, "sal"), S = Ent(ct, "s"), Attente = Present(ct, "attente") ? (bool?)Vrai(ct, "attente") : null };
            if (Obj(o, "finS") is JsonObjet fs) { S.FinS = new Ordre<double>(); foreach (var k in fs.Cles) S.FinS[k] = Nb(fs, k); }
            if (Present(o, "form")) S.Form = Liste(o, "form");
            if (Obj(o, "bilan") is JsonObjet bi)
            {
                S.Bilan = new SortedDictionary<int, BilanFormat>();
                foreach (var k in bi.Cles)
                {
                    var f = bi.Get(k).Objet; var b = new BilanFormat { W = Ent(f, "w"), L = Ent(f, "l"), Gw = Ent(f, "gw"), Gl = Ent(f, "gl") };
                    if (Obj(f, "j") is JsonObjet j) foreach (var id in j.Cles) { var x = j.Get(id).Objet; b.J[id] = new BilanJoueur { Nm = Txt(x, "nm"), Gp = Ent(x, "gp"), G = Ent(x, "g"), As = Ent(x, "as"), Sv = Ent(x, "sv"), Mvp = Ent(x, "mvp") }; }
                    S.Bilan[int.Parse(k)] = b;
                }
            }
            if (Obj(o, "lastEvent") is JsonObjet le) S.LastEvent = new DernierTournoi { Name = Txt(le, "name"), Type = Txt(le, "type"), Br = LireTableau(Obj(le, "br")) };
            if (Obj(o, "chomage") is JsonObjet ch) S.Chomage = new Chomage { From = Txt(ch, "from"), Raison = Txt(ch, "raison"), Offers = Liste(ch, "offers"), Fin = Present(ch, "fin") ? (bool?)Vrai(ch, "fin") : null };
            if (Present(o, "finContrat")) S.FinContrat = o.Get("finContrat") is JsonTexte fc ? fc.V : (Vrai(o, "finContrat") ? "true" : null);
            if (Obj(o, "inst") is JsonObjet ins) { S.Inst = new Ordre<int>(); foreach (var k in ins.Cles) S.Inst[k] = Ent(ins, k); }
            if (Obj(o, "camp") is JsonObjet cp) { S.Camp = new Ordre<int>(); foreach (var k in cp.Cles) S.Camp[k] = Ent(cp, k); }
            if (Obj(o, "picks") is JsonObjet pk) { S.Picks = new Dictionary<int, List<string>>(); foreach (var k in pk.Cles) S.Picks[int.Parse(k)] = Liste(pk, k); }
            if (Obj(o, "circuit") is JsonObjet ci) S.Circuit = EtatCircuit.DepuisJson(ci);
            if (Obj(o, "vest") is JsonObjet ve) S.Vest = LireVest(ve);
            if (Obj(o, "merc") is JsonObjet me) S.Merc = EtatMercato.DepuisJson(me);
            if (Obj(o, "presse") is JsonObjet pr) S.Presse = EtatPresse.DepuisJson(pr);
            if (Obj(o, "leg") is JsonObjet lg) S.Leg = EtatLegendes.DepuisJson(lg);
            if (Obj(o, "club") is JsonObjet cl) S.Club = EtatClub.DepuisJson(cl);
            if (Obj(o, "mgr") is JsonObjet mg) S.Mgr = EtatManager.DepuisJson(mg);
            if (Obj(o, "acad") is JsonObjet ac) S.Acad = EtatFormation.DepuisJson(ac);
            if (Obj(o, "scen") is JsonObjet scn) S.Scen = EtatScenario.DepuisJson(scn);
            if (Obj(o, "pack") is JsonObjet pa) S.Pack = InfoPack.DepuisJson(pa);
            Carriere.RumeursPresseVersMercato(S);
            foreach (var k in o.Cles) if (!CONNUS.Contains(k)) S.Autres[k] = o.Get(k);
            S.OrdreCles = o.Cles.ToList();
            return S;
        }

        static Equipe LireEquipe(JsonObjet o)
        {
            var t = new Equipe
            {
                Id = Txt(o, "id"), Name = Txt(o, "name"), Short = Txt(o, "short"), Region = Txt(o, "region"), Rep = Nb(o, "rep"), Budget = Nb(o, "budget"),
                Roster = Liste(o, "roster"), Starters = Liste(o, "starters"), StaffQ = Nb(o, "staffQ"),
            };
            var col = Liste(o, "col"); t.Col = new[] { col.ElementAtOrDefault(0), col.ElementAtOrDefault(1) };
            if (Obj(o, "tac") is JsonObjet tac)
                t.Tac = new Tactique { Tempo = Ent(tac, "tempo", 1), Press = Ent(tac, "press", 1), Boost = Ent(tac, "boost", 1), Style = Txt(tac, "style") ?? "mix", Demo = Ent(tac, "demo", 1), Kick = Txt(tac, "kick") ?? "std" };
            if (Obj(o, "role") is JsonObjet r) foreach (var k in r.Cles) t.Role[k] = Txt(r, k);
            if (Obj(o, "pts") is JsonObjet p) t.Pts = new Points { Sp = Nb(p, "sp"), Ss = Nb(p, "ss") };
            if (Obj(o, "staff") is JsonObjet s)
                t.Staff = new StaffClub { Coach = Txt(s, "coach"), Assistant = Txt(s, "assistant"), Analyst = Txt(s, "analyst"), Psy = Txt(s, "psy"), Scouts = Liste(s, "scouts") };
            return t;
        }

        static StatsSaison LireSs(JsonObjet s) => s == null ? new StatsSaison() : new StatsSaison { Gp = Ent(s, "gp"), G = Ent(s, "g"), As = Ent(s, "as"), Sv = Ent(s, "sv"), Sh = Ent(s, "sh"), Mvp = Ent(s, "mvp") };

        internal static Joueur LireJoueur(JsonObjet o)
        {
            var p = new Joueur
            {
                Id = Txt(o, "id"), Nom = Txt(o, "name"), Age = Ent(o, "age"), Nat = Txt(o, "nat"), Region = Txt(o, "region"), Role = Txt(o, "role"),
                Pot = Nb(o, "pot"), Peak = Ent(o, "peak"), Amb = Ent(o, "amb"), Loy = Ent(o, "loy"), Tilt = Nb(o, "tilt"), Traits = Liste(o, "traits"),
                Team = Txt(o, "team"), Mor = Nb(o, "mor"), Fat = Nb(o, "fat"), Pop = Nb(o, "pop"), Vh = EntOu(o, "vh"), Upg = EntOu(o, "upg"), UpgS = EntOu(o, "upgS"),
            };
            if (Obj(o, "a") is JsonObjet a) for (int k = 0; k < Attr.Nombre; k++) p.A[k] = Nb(a, Attr.Cles[k]);
            if (Obj(o, "ct") is JsonObjet c) p.Ct = new ContratJoueur { Sal = Nb(c, "sal"), End = Ent(c, "end"), Ind = EntOu(c, "ind"), Part = EntOu(c, "part"), Clause = Present(c, "cl") ? (double?)Nb(c, "cl") : null };
            if (Obj(o, "chem") is JsonObjet ch) foreach (var k in ch.Cles) p.Chem[k] = Nb(ch, k);
            if (Present(o, "nz")) { var nz = o.Get("nz").Tableau; for (int k = 0; k < Attr.Nombre && k < nz.Count; k++) p.Nz[k] = nz[k].Nombre; }
            p.Ss = LireSs(Obj(o, "ss"));
            if (Obj(o, "car") is JsonObjet car) p.Car = new StatsCarriere { Gp = Ent(car, "gp"), G = Ent(car, "g"), T = Ent(car, "t") };
            if (Present(o, "vg")) p.Vg = o.Get("vg").Tableau.Elements.Select(x => x.Entier).ToList();
            return p;
        }

        static Staff LireStaff(JsonObjet o) => new Staff
        {
            Id = Txt(o, "id"), Name = Txt(o, "name"), Role = Txt(o, "role"), Skill = Ent(o, "skill"), Judge = Ent(o, "judge"), Sal = Nb(o, "sal"),
            Team = Txt(o, "team"), Reg = Txt(o, "reg"), Age = Ent(o, "age"),
        };

        static Message LireMessage(JsonObjet o)
        {
            var m = new Message { Id = Txt(o, "id"), S = Ent(o, "s"), W = Ent(o, "w"), Title = Txt(o, "title"), Body = Txt(o, "body"), Read = Vrai(o, "read"), Monde = Present(o, "monde") ? (bool?)Vrai(o, "monde") : null };
            if (Obj(o, "act") is JsonObjet a)
                m.Act = new ActionMessage { Type = Txt(a, "type"), Pid = Txt(a, "pid"), From = Txt(a, "from"), Fee = Nb(a, "fee"), Dur = Ent(a, "dur"), Sal = Nb(a, "sal"), Done = Present(a, "done") ? (bool?)Vrai(a, "done") : null };
            return m;
        }

        static Tableau LireTableau(JsonObjet o)
        {
            if (o == null) return null;
            var br = new Tableau { R = Ent(o, "R"), N = Ent(o, "n", 3), Type = Txt(o, "type") };
            if (Present(o, "rounds"))
                foreach (var r in o.Get("rounds").Tableau.Elements)
                {
                    var l = new List<Rencontre>();
                    foreach (var x in r.Tableau.Elements)
                    {
                        var m = x.Objet;
                        var re = new Rencontre { A = Txt(m, "a"), B = Txt(m, "b"), W = Txt(m, "w"), Wa = Ent(m, "wa"), Wb = Ent(m, "wb") };
                        if (Present(m, "games")) foreach (var g in m.Get("games").Tableau.Elements) re.Games.Add(g.Tableau.Elements.Select(y => y.Entier).ToArray());
                        l.Add(re);
                    }
                    br.Rounds.Add(l);
                }
            return br;
        }
    }
}
