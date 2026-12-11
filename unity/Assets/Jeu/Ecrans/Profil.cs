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

        /// <summary>Écusson affiché pour une équipe : le nôtre peut prendre une variante générique (S.ck, choisie dans le profil).</summary>
        public static Ecusson EcussonDe(Carriere C, Equipe t, float taille)
        {
            var (c0, c1, sigle) = Blason(C, t);
            return new Ecusson(c0, c1, sigle, taille);
        }

        /// <summary>
        /// Variantes GÉNÉRIQUES de l'écusson du club (jury 9, n° 71 : le profil proposait les écussons des clubs adverses, Vortex,
        /// Cyclone…) : votre sigle sur 9 jeux de couleurs propres au jeu, rangés dans S.ck sous la forme « g:n ».
        /// </summary>
        public static readonly (string c0, string c1)[] VARIANTES =
        {
            ("hsl(28 96% 56%)", "hsl(222 22% 14%)"), ("hsl(200 90% 62%)", "hsl(210 50% 16%)"), ("hsl(148 64% 50%)", "hsl(150 48% 12%)"),
            ("hsl(262 92% 70%)", "hsl(262 40% 14%)"), ("hsl(42 100% 62%)", "hsl(38 44% 12%)"), ("hsl(350 100% 65%)", "hsl(345 48% 12%)"),
            ("hsl(216 24% 78%)", "hsl(216 22% 13%)"), ("hsl(174 72% 48%)", "hsl(176 52% 10%)"), ("hsl(12 100% 67%)", "hsl(14 40% 12%)"),
        };

        /// <summary>Couleurs et sigle affichés pour une équipe (variante choisie pour le club du joueur ; ancien choix d'un club gardé).</summary>
        public static (string c0, string c1, string sigle) Blason(Carriere C, Equipe t)
        {
            var S = C?.S;
            if (t == null) return (null, null, null);
            if (S != null && t.Id == S.User && S.Autres.Get("ck") is JsonTexte ck && ck.V != null)
            {
                if (ck.V.StartsWith("g:") && int.TryParse(ck.V.Substring(2), out int n) && n >= 0 && n < VARIANTES.Length) return (VARIANTES[n].c0, VARIANTES[n].c1, t.Short);
                if (S.Teams.Ou(ck.V) is Equipe x) return (x.Col[0], x.Col[1], x.Short); // sauvegarde d'avant (écusson d'un club)
            }
            return (t.Col[0], t.Col[1], t.Short);
        }

        public static void Ouvrir()
        {
            Charger();
            var j = Jeu.I; var box = Fenetre.Ouvrir(Ouvrir, "fen-profil");
            // jury 6 : barre de défilement horizontale visible : la fenêtre ne défile qu'en hauteur
            // jury 10 (n° 45) : la barre de défilement longeait le bouton Fermer : l'en-tête reste fixe, seul le contenu défile
            Fenetre.Tete(box, T("acc.profil"));
            var sv = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            sv.AddToClassList("pf-sv"); box.Add(sv);
            int m = W + Lo, pct = m > 0 ? (int)Outils.RoundJs(W * 100.0 / m) : 0;

            var h = El(sv, "ligne", "pf-tete");
            h.Add(LogoImage(Logo, 64)); // jury 10 (n° 44) : en-tête et grille plus bas, les écussons tiennent entiers
            var hn = El(h, "col"); hn.style.marginLeft = 16;
            L(hn, T("u.pf.votre"), "tiny", "mute");
            L(hn, T("u.logo." + Logo), "pf-nom");
            L(hn, m > 0 ? T(m > 1 ? "u.pf.joues" : "u.pf.joue", ("n", m), ("p", pct)) : T("u.pf.aucun"), "petit", "mute");

            // passe interface 6 : surtitres de section ; l'exemple de pseudo passe en légende sous le champ (en blanc dans le champ,
            // il ressemblait à une valeur saisie)
            // jury 11 (n° 69) : la 2e rangée d'écussons, sans nom, était coupée par le bas de la fenêtre : le pseudo passe à droite du
            // logo, dans l'en-tête, et les deux grilles tiennent entières
            var pc = El(h, "col", "ea-pf-pseudo");
            Composants.Section(pc, T("u.pf.pseudo")).AddToClassList("pf-l");
            var ps = new TextField { maxLength = 16, value = Ps }; ps.AddToClassList("champ"); ps.AddToClassList("pf-ps");
            pc.Add(ps);
            // champ vide : une indication en gris dans le champ, et le focus dessus pour taper tout de suite
            Composants.Exemple(ps, T("u.ea.pf.ps.ph"));
            if (string.IsNullOrEmpty(Ps)) ps.schedule.Execute(() => ps.Focus()).StartingIn(60);
            L(pc, T("u.ea.pf.ps.aide"), "t-legende", "t-retour").style.marginTop = 4;
            ps.RegisterCallback<FocusOutEvent>(_ => ValiderPseudo(ps));
            ps.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) ValiderPseudo(ps); });

            // passe 15 (jury 13, n° 15 : « Statistiques de carrière = une carte vide sous le pli ») : les statistiques remontent sous
            // l'en-tête et montrent la carrière en cours (même source que l'écran Carrière : PalmaresDuManager)
            Stats(sv, j.CarriereEnCours ? j.C : null, m, pct);

            Composants.Section(sv, T("u.pf.choisir")).AddToClassList("pf-l");
            var lg = El(sv, "ligne", "pf-logos", "ea-pf-grille");
            for (int i = 0; i < NbLogos; i++)
            {
                int k = i;
                var b = B(El(lg, "ea-pf-cell"), "", () => { Logo = k; Sauver(); Fenetre.Refaire(); }, "pf-b");
                if (i == Logo) b.AddToClassList("on");
                b.AddToClassList("ea-pf-b");
                b.Add(LogoImage(i, 40)); Composants.Ellipse(L(b, T("u.logo." + i), "t-legende", "pf-bn"));
            }

            Ecussons(sv, j.CarriereEnCours ? j.C : null);

        }

        /// <summary>
        /// Statistiques de carrière : la carrière en cours (séries gagnées / jouées, meilleure série, titres, saisons : mêmes chiffres et
        /// mêmes mots que l'écran Carrière) ; sans carrière, les matchs joués sur cet ordinateur ; sinon une ligne qui dit quoi faire.
        /// </summary>
        static void Stats(VisualElement sv, Carriere C, int m, int pct)
        {
            Composants.Section(sv, T("u.pf.stats")).AddToClassList("pf-l");
            var pm = C?.PalmaresDuManager();
            if (pm != null && C.Mgr() != null)
            {
                var r = pm.Records;
                var kc = El(sv, "ligne", "pf-kpis", "ea-kpis");
                Composants.Kpi(kc, r.SeriesGagnees + "/" + r.SeriesJouees, T("u.mg.k.series"),
                    note: r.SeriesJouees > 0 ? T("u.ea.pf.taux", ("p", LotC.Dec(r.PctVictoires))) : T("u.ea.pf.aucune"));
                Composants.Kpi(kc, r.MeilleureSerie.ToString(), T("u.mg.k.serie"),
                    note: r.MeilleureSerie > 0 ? T("u.mg.k.serie.d", ("s", r.MeilleureSerieS), ("c", r.MeilleureSerieClub ?? "")) : T("u.ea.pf.serie0"));
                Composants.Kpi(kc, r.Titres.ToString(), T("u.mg.k.titres"), note: T("u.ea.pf.majors", ("m", r.Majors), ("w", r.Mondiaux)));
                Composants.Kpi(kc, r.Saisons.ToString(), T("u.ea.mg.k.saisons", ("n", r.Saisons)), note: T("u.ea.pf.clubs", ("n", Math.Max(1, r.Clubs)), ("s", C.S.Season)));
                return;
            }
            if (m == 0)
            {
                // une ligne (plus une carte vide) : ce qu'il faut faire pour voir les chiffres
                L(sv, T("u.ea.pf.vide"), "t-legende", "t-retour", "ea-pf-vide");
                return;
            }
            var kp = El(sv, "ligne", "pf-kpis", "ea-kpis");
            int manches = Gw + Gl;
            Composants.Kpi(kp, W.ToString(), T("u.pf.gagnes"), note: T("u.ea.pf.taux", ("p", pct)));
            Composants.Kpi(kp, Lo.ToString(), T("u.pf.perdus"), note: T("u.ea.pf.sur", ("n", m)));
            Composants.Kpi(kp, Langue.Nombre(Bp / (double)m, 1), T("u.pf.moyenne"), note: T("u.ea.pf.encaisses", ("v", Langue.Nombre(Bc / (double)m, 1))));
            Composants.Kpi(kp, Gw.ToString(), T("u.ea.pf.manches"), rang: manches > 0 ? Gw + " / " + manches : null, note: T("u.ea.pf.buts", ("b", Bp), ("c", Bc)));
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
            Composants.Section(sv, T("u.pf.ecu")).AddToClassList("pf-l");
            if (u == null) { L(sv, T("u.pf.ecu.sans"), "t-legende", "t-retour"); return; }
            var S = C.S; string cur = S.Autres.Get("ck") is JsonTexte t ? t.V ?? "" : "";
            // jury 9 (n° 71) : plus d'écussons d'autres clubs : l'écusson d'origine puis 9 variantes génériques de VOTRE sigle (deux
            // rangées de 5, plus de case vide)
            var lg = El(sv, "ligne", "pf-logos", "ea-pf-grille");
            void Bouton(string id, string c0, string c1, string nom)
            {
                var b = B(El(lg, "ea-pf-cell"), "", () => { if (id == "") S.Autres.Retirer("ck"); else S.Autres["ck"] = JsonNoeud.De(id); Jeu.I.Sauver(); var ec = Jeu.I.Courant; Jeu.I.Afficher(ec, false); Ouvrir(); }, "pf-b");
                if (id == cur || (id == "" && !cur.StartsWith("g:"))) b.AddToClassList("on");
                b.AddToClassList("ea-pf-b");
                b.Add(new Ecusson(c0, c1, u.Short, 40)); Composants.Ellipse(L(b, nom, "t-legende", "pf-bn"));
            }
            Bouton("", u.Col[0], u.Col[1], T("u.pf.origine"));
            for (int i = 0; i < VARIANTES.Length; i++) Bouton("g:" + i, VARIANTES[i].c0, VARIANTES[i].c1, T("u.ea.pf.var." + (i + 1)));
            L(sv, T("u.pf.ecu.d"), "t-legende", "t-retour").style.marginTop = 4;
        }
    }
}
