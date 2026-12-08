using System;
using System.Linq;
using System.Text.RegularExpressions;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Profil du joueur (profHtml / profModal de js/ecrans/profil-amis.js) : logo, pseudo, écusson du club et statistiques de carrière.
    /// Le profil (PROF) est gardé sur l'ordinateur, à part de la partie (PlayerPrefs « rlm_prof », comme localStorage dans le navigateur) ;
    /// l'écusson choisi (S.ck) est gardé dans la sauvegarde de la carrière. S'ouvre en fenêtre depuis l'accueil et l'en-tête.
    /// </summary>
    public static class Profil
    {
        /// <summary>PROF : pseudo, logo, matchs gagnés et perdus, manches gagnées et perdues, buts marqués et encaissés.</summary>
        public static string Ps = ""; public static int Logo, W, Lo, Gw, Gl, Bp, Bc;
        /// <summary>PLOGO : couleur de chaque logo (le dessin est dans Resources/Logos, exporté du navigateur).</summary>
        static readonly string[] COUL = { "#ff8a1f", "#ffc53d", "#ffd76a", "#2f80ff", "#ff4d6a", "#8ea3c4", "#2fd17c", "#b46cff", "#00d1d1", "#ff6a1f" };
        public static int NbLogos => COUL.Length;
        static readonly Regex PS_OK = new Regex(@"^[\p{L}\p{N}_.-]{3,16}$");
        static bool charge;
        /// <summary>Captures et autopilote : profil neuf, jamais écrit (le vrai profil de l'ordinateur ne bouge pas).</summary>
        static bool ephemere;

        public static void Charger()
        {
            if (charge) return; charge = true;
            ephemere = Array.Exists(Environment.GetCommandLineArgs(), a => a == "-capture" || a == "-autopilote");
            if (ephemere) return;
            try
            {
                if (!(JsonNoeud.Lire(PlayerPrefs.GetString("rlm_prof", "{}")) is JsonObjet o)) return;
                int N(string k) => o.Get(k) is JsonNombre n ? (int)n.Nombre : 0;
                Ps = o.Get("ps") is JsonTexte t ? t.V : ""; Logo = Math.Max(0, Math.Min(NbLogos - 1, N("logo")));
                W = N("w"); Lo = N("l"); Gw = N("gw"); Gl = N("gl"); Bp = N("bp"); Bc = N("bc");
            }
            catch (Exception) { }
        }

        static void Sauver()
        {
            if (ephemere) return;
            var o = new JsonObjet();
            o["ps"] = JsonNoeud.De(Ps); o["logo"] = JsonNoeud.De(Logo); o["w"] = JsonNoeud.De(W); o["l"] = JsonNoeud.De(Lo);
            o["gw"] = JsonNoeud.De(Gw); o["gl"] = JsonNoeud.De(Gl); o["bp"] = JsonNoeud.De(Bp); o["bc"] = JsonNoeud.De(Bc);
            PlayerPrefs.SetString("rlm_prof", o.Ecrire()); PlayerPrefs.Save();
        }

        /// <summary>profRecord : une série jouée par l'équipe du joueur = un match ; sc[0] = buts de son équipe dans chaque manche.</summary>
        public static void Enregistrer(System.Collections.Generic.IEnumerable<int[]> manches, bool gagne)
        {
            Charger();
            if (gagne) W++; else Lo++;
            foreach (var sc in manches) { Bp += sc[0]; Bc += sc[1]; if (sc[0] > sc[1]) Gw++; else Gl++; }
            Sauver();
        }

        /// <summary>plogo : le logo n° i, à la taille voulue.</summary>
        public static VisualElement LogoImage(int i, float taille)
        {
            var e = new VisualElement(); e.AddToClassList("pf-logo-i"); e.pickingMode = PickingMode.Ignore;
            e.style.width = taille; e.style.height = taille; e.style.flexShrink = 0;
            var tex = Resources.Load<Texture2D>("Logos/" + Math.Max(0, Math.Min(NbLogos - 1, i)));
            if (tex != null) e.style.backgroundImage = new StyleBackground(tex);
            return e;
        }

        /// <summary>Écusson affiché pour une équipe : le nôtre peut prendre celui d'un autre club (S.ck, choisi dans le profil).</summary>
        public static Ecusson EcussonDe(Carriere C, Equipe t, float taille)
        {
            var S = C?.S; var o = t;
            if (S != null && t.Id == S.User && S.Autres.Get("ck") is JsonTexte ck && S.Teams.Ou(ck.V) is Equipe x) o = x;
            return new Ecusson(o.Col[0], o.Col[1], o.Short, taille);
        }

        public static void Ouvrir()
        {
            Charger();
            var j = Jeu.I; var box = Fenetre.Ouvrir(Ouvrir, "fen-profil");
            var sv = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden }; sv.AddToClassList("pf-sv"); box.Add(sv);
            Fenetre.Tete(sv, T("acc.profil"));
            int m = W + Lo, pct = m > 0 ? (int)Outils.RoundJs(W * 100.0 / m) : 0;

            var h = El(sv, "ligne", "pf-tete");
            h.Add(LogoImage(Logo, 84));
            var hn = El(h, "col"); hn.style.marginLeft = 16;
            L(hn, T("u.pf.votre"), "tiny", "mute");
            L(hn, T("u.logo." + Logo), "pf-nom");
            L(hn, m > 0 ? T(m > 1 ? "u.pf.joues" : "u.pf.joue", ("n", m), ("p", pct)) : T("u.pf.aucun"), "petit", "mute");

            L(sv, T("u.pf.pseudo"), "petit", "mute", "pf-l");
            var ps = new TextField { maxLength = 16, value = Ps }; ps.AddToClassList("champ"); ps.AddToClassList("pf-ps");
            ps.textEdition.placeholder = T("u.pf.pseudo.ph"); sv.Add(ps);
            ps.RegisterCallback<FocusOutEvent>(_ => ValiderPseudo(ps));
            ps.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) ValiderPseudo(ps); });

            L(sv, T("u.pf.choisir"), "petit", "mute", "pf-l");
            var lg = El(sv, "ligne", "pf-logos");
            for (int i = 0; i < NbLogos; i++)
            {
                int k = i;
                var b = B(lg, "", () => { Logo = k; Sauver(); Fenetre.Refaire(); }, "pf-b");
                if (i == Logo) b.AddToClassList("on");
                b.Add(LogoImage(i, 46)); L(b, T("u.logo." + i), "tiny", "pf-bn");
            }

            Ecussons(sv, j.CarriereEnCours ? j.C : null);

            L(sv, T("u.pf.stats"), "petit", "mute", "pf-l");
            var kp = El(sv, "kpis", "pf-kpis");
            Kpi(kp, W.ToString(), T("u.pf.gagnes"), "good");
            Kpi(kp, Lo.ToString(), T("u.pf.perdus"), "bad");
            Kpi(kp, m > 0 ? (Bp / (double)m).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace(".", Langue.Code == "en" ? "." : ",") : "0", T("u.pf.moyenne"), null);
            Kpi(kp, Bp.ToString(), T("u.pf.total"), null);
            L(sv, T("u.pf.manches", ("gw", Gw), ("gws", Gw > 1 ? "s" : ""), ("gl", Gl), ("gls", Gl > 1 ? "s" : ""), ("bc", Bc)), "tiny", "mute", "pf-txt");
        }

        static void ValiderPseudo(TextField f)
        {
            var v = (f.value ?? "").Trim(); if (v == Ps) return;
            if (v.Length > 0 && !PS_OK.IsMatch(v)) { Jeu.I.Toast(T("u.pf.pserr")); f.SetValueWithoutNotify(Ps); return; }
            Ps = v; Sauver(); if (v.Length > 0) Jeu.I.Toast(T("u.pf.psok"));
        }

        /// <summary>profCrests : écusson d'origine, puis les clubs de la région du joueur les plus réputés (8).</summary>
        static void Ecussons(VisualElement sv, Carriere C)
        {
            var u = C?.U();
            if (u == null) { L(sv, T("u.pf.ecu.sans"), "petit", "mute", "pf-l"); return; }
            L(sv, T("u.pf.ecu"), "petit", "mute", "pf-l");
            var S = C.S; string cur = S.Autres.Get("ck") is JsonTexte t && S.Teams.Contient(t.V) ? t.V : "";
            var fict = S.Teams.Cles.Select(k => S.Teams.Ou(k)).Where(x => x.Id != u.Id && x.Region == u.Region).OrderByDescending(x => x.Rep).Take(8).ToList();
            var lg = El(sv, "ligne", "pf-logos");
            void Bouton(string id, Equipe e, string nom)
            {
                var b = B(lg, "", () => { if (id == "") S.Autres.Retirer("ck"); else S.Autres["ck"] = JsonNoeud.De(id); Jeu.I.Sauver(); var ec = Jeu.I.Courant; Jeu.I.Afficher(ec, false); Ouvrir(); }, "pf-b");
                if (id == cur) b.AddToClassList("on");
                b.Add(new Ecusson(e.Col[0], e.Col[1], e.Short, 46)); L(b, nom, "tiny", "pf-bn");
            }
            Bouton("", u, T("u.pf.origine"));
            foreach (var x in fict) Bouton(x.Id, x, x.Name);
            L(sv, T("u.pf.ecu.d"), "tiny", "mute").style.marginTop = 6;
        }

        static void Kpi(VisualElement kp, string v, string n, string cls)
        {
            var k = El(kp, "kpi"); var l = L(k, v, "kpi-v"); if (cls != null) l.AddToClassList(cls); L(k, n, "tiny");
        }
    }
}
