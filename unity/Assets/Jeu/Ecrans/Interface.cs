using System.Collections.Generic;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Moteur;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// P26 (#432) : visages et blasons partout, avec des tailles communes. Un joueur ou un membre du staff a son portrait (visage, avatar
    /// dessiné, ou initiales sur la couleur de son club) ; un club a son écusson (sigle sur ses deux couleurs) ; sans club connu, des
    /// initiales sur fond neutre. Toujours dessinés par le jeu (docs/JURIDIQUE.md) : jamais de logo ni de photo réels.
    /// </summary>
    /// <summary>
    /// Portrait dessiné quand il n'y a pas de photo libre (5e vérification : les avatars dessinés « emoji » de l'Académie et du Hall
    /// of Fame juraient à côté des photos) : un portrait de profil de diffusion, sans traits du visage, comme une photo d'équipe pas
    /// encore prise : fond aux couleurs du club, maillot du club avec col, cou et tête au teint tiré de l'id, cheveux (coupe tirée de
    /// l'id). Procédural, stable d'une partie à l'autre, jamais de visage caricatural.
    /// </summary>
    public sealed class PortraitDessine : VisualElement
    {
        static readonly Color[] PEAU = { Hex("#f1cfb4"), Hex("#e2b493"), Hex("#c99673"), Hex("#a9764f"), Hex("#7f5235"), Hex("#583824") };
        static readonly Color[] CHEVEUX = { Hex("#16161a"), Hex("#2b1d15"), Hex("#4d3020"), Hex("#7a5130"), Hex("#b8915c"), Hex("#d9d3c4") };
        readonly Color fond, maillot, col, peau, cheveux;
        readonly int coupe; readonly float tete, epaules;

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        public PortraitDessine(string id, Color c0, Color c1)
        {
            pickingMode = PickingMode.Ignore;
            uint x = Visages.Hsh("pd" + (id ?? "")); if (x == 0) x = 7;
            uint Tirer(uint n) { x ^= x << 13; x ^= x >> 17; x ^= x << 5; return x % n; }
            peau = PEAU[Tirer((uint)PEAU.Length)]; cheveux = CHEVEUX[Tirer((uint)CHEVEUX.Length)];
            coupe = (int)Tirer(4); tete = 15 + Tirer(4); epaules = 34 + Tirer(6);
            fond = Color.Lerp(c1, Dessin.Fond0, .62f); maillot = c0; col = Color.Lerp(c1, Color.white, .25f);
            generateVisualContent += Dessiner;
        }

        void Dessiner(MeshGenerationContext m)
        {
            var r = contentRect; float k = Mathf.Min(r.width, r.height) / 100f; if (k <= 0) return;
            var o = new Vector2(r.x + (r.width - 100 * k) / 2, r.y + (r.height - 100 * k) / 2);
            Vector2 P(float a, float b) => o + new Vector2(a, b) * k;
            var p = m.painter2D;
            p.fillColor = fond; p.BeginPath(); p.MoveTo(P(0, 0)); p.LineTo(P(100, 0)); p.LineTo(P(100, 100)); p.LineTo(P(0, 100)); p.ClosePath(); p.Fill();
            // halo derrière la tête (lumière de studio)
            p.fillColor = new Color(1, 1, 1, .06f); p.BeginPath(); p.Arc(P(50, 46), 34 * k, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
            // cou
            var cou = Color.Lerp(peau, Color.black, .18f);
            p.fillColor = cou; p.BeginPath(); p.MoveTo(P(43, 52)); p.LineTo(P(57, 52)); p.LineTo(P(58, 74)); p.LineTo(P(42, 74)); p.ClosePath(); p.Fill();
            // maillot et col
            float e = epaules;
            p.fillColor = maillot; p.BeginPath(); p.MoveTo(P(50 - e - 8, 104)); p.BezierCurveTo(P(50 - e - 6, 80), P(50 - e + 6, 70), P(50, 70)); p.BezierCurveTo(P(50 + e - 6, 70), P(50 + e + 6, 80), P(50 + e + 8, 104)); p.ClosePath(); p.Fill();
            p.strokeColor = col; p.lineWidth = 3.2f * k; p.BeginPath(); p.MoveTo(P(41, 70.5f)); p.LineTo(P(50, 81)); p.LineTo(P(59, 70.5f)); p.Stroke();
            p.fillColor = new Color(0, 0, 0, .18f); p.BeginPath(); p.MoveTo(P(50 - e - 8, 104)); p.BezierCurveTo(P(50 - e - 6, 86), P(50 - e, 80), P(50 - e + 8, 79)); p.LineTo(P(50 - e + 10, 104)); p.ClosePath(); p.Fill();
            // tête (ovale : deux arcs) et cheveux
            float t = tete;
            p.fillColor = peau; p.BeginPath(); p.Arc(P(50, 40), t * k, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
            p.BeginPath(); p.Arc(P(50, 46), (t - 2) * k, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
            p.fillColor = new Color(0, 0, 0, .10f); p.BeginPath(); p.Arc(P(50, 46), (t - 2) * k, Angle.Degrees(20), Angle.Degrees(160)); p.Fill();
            p.fillColor = cheveux;
            if (coupe == 0) { p.BeginPath(); p.Arc(P(50, 39), (t + 1) * k, Angle.Degrees(180), Angle.Degrees(360)); p.ClosePath(); p.Fill(); }
            else if (coupe == 1) { p.BeginPath(); p.Arc(P(50, 40), (t + 1.5f) * k, Angle.Degrees(160), Angle.Degrees(380)); p.ClosePath(); p.Fill(); }
            else if (coupe == 2) { p.BeginPath(); p.Arc(P(50, 37), (t - 1) * k, Angle.Degrees(190), Angle.Degrees(350)); p.ClosePath(); p.Fill(); }
            else { p.BeginPath(); p.Arc(P(50, 38), (t + 2) * k, Angle.Degrees(150), Angle.Degrees(390)); p.LineTo(P(50 + t + 1, 58)); p.LineTo(P(50 - t - 1, 58)); p.ClosePath(); p.Fill();
                   p.fillColor = peau; p.BeginPath(); p.Arc(P(50, 46), (t - 4) * k, Angle.Degrees(0), Angle.Degrees(360)); p.Fill(); }
        }
    }

    public static class Medaillon
    {
        /// <summary>Tailles communes : ligne dense (XS), ligne de liste (S), liste aérée (M), en-tête d'aperçu (L), fiche (XL).</summary>
        public const float XS = 20, S = 28, M = 36, L = 56, XL = 96;
        /// <summary>Couleurs neutres (sans club), reconnues par Portrait pour l'avatar dessiné.</summary>
        public const string N0 = "#3b4659", N1 = "#8e9bb1";

        static Carriere C => Jeu.I?.C;

        /// <summary>Couleurs et sigle d'un club (le blason choisi par le joueur pour son propre club), neutres si inconnu.</summary>
        public static (string c0, string c1, string sigle) Couleurs(string equipe)
        {
            var c = C; var t = equipe != null ? c?.Team(equipe) : null;
            if (t == null) return (N0, N1, null);
            if (t.Id == c.S.User && c.S.Autres.Get("ck") is Kickdrive.Coeur.Commun.JsonTexte ck && c.S.Teams.Ou(ck.V) is Equipe x) t = x;
            return (t.Col[0], t.Col[1], t.Short);
        }

        /// <summary>Portrait d'un joueur (par son id) aux couleurs de son club ; joueur inconnu : initiales de <paramref name="nom"/>.</summary>
        public static VisualElement Joueur(string pid, float taille, string nom = null)
        {
            var p = pid != null ? C?.Pl(pid) : null;
            var (c0, c1, _) = Couleurs(p?.Team);
            return Marquer(new Portrait(p?.Nom ?? nom, c0, c1, taille, p != null ? pid : null));
        }

        /// <summary>Portrait d'un membre du staff (par son id), aux couleurs de son club.</summary>
        public static VisualElement Staff(string sid, float taille, string nom = null)
        {
            var s = sid != null && C != null && C.S.Staff.Contient(sid) ? C.S.Staff[sid] : null;
            var (c0, c1, _) = Couleurs(s?.Team);
            return Marquer(new Portrait(s?.Name ?? nom, c0, c1, taille, s != null ? sid : null));
        }

        /// <summary>Médaillon à initiales sur la couleur d'un club (manager, journaliste, agent : pas de visage attribué).</summary>
        public static VisualElement Personne(string nom, string equipe, float taille)
        {
            var (c0, c1, _) = Couleurs(equipe);
            return Marquer(new Portrait(nom, c0, c1, taille));
        }

        /// <summary>Écusson d'un club (par son id) ; club inconnu : écusson neutre aux initiales de <paramref name="nom"/>.</summary>
        public static VisualElement Club(string equipe, float taille, string nom = null)
        {
            var (c0, c1, sg) = Couleurs(equipe);
            if (sg == null) sg = Sigle(nom);
            var e = new Ecusson(c0, c1, sg, taille); e.AddToClassList("med"); e.pickingMode = PickingMode.Ignore;
            return e;
        }

        /// <summary>Id d'un club d'après son nom affiché (archives, palmarès qui ne gardent que le nom), null si aucun club ne le porte plus.</summary>
        public static string ClubParNom(string nom)
        {
            if (string.IsNullOrEmpty(nom) || C == null) return null;
            foreach (var t in C.S.Teams.Valeurs()) if (t.Name == nom) return t.Id;
            return null;
        }

        /// <summary>Portrait avec le petit écusson de son club en pastille, en bas à droite (joueur d'un autre club, transfert).</summary>
        public static VisualElement AvecClub(VisualElement portrait, string equipe, float taille)
        {
            var boite = new VisualElement { pickingMode = PickingMode.Ignore }; boite.AddToClassList("med-duo");
            boite.style.width = taille; boite.style.height = taille;
            boite.Add(portrait);
            if (equipe != null && C?.Team(equipe) != null)
            {
                var e = Club(equipe, Mathf.Max(14, Mathf.Round(taille * .46f)));
                e.AddToClassList("med-badge"); boite.Add(e);
            }
            return boite;
        }

        static VisualElement Marquer(VisualElement v) { v.AddToClassList("med"); v.pickingMode = PickingMode.Ignore; return v; }

        /// <summary>Sigle de repli : les initiales des deux premiers mots (« Nova Rush » → « NR »), ou les trois premières lettres.</summary>
        public static string Sigle(string nom)
        {
            if (string.IsNullOrWhiteSpace(nom)) return "?";
            var m = nom.Trim().Split(' ');
            if (m.Length >= 2 && m[0].Length > 0 && m[1].Length > 0) return (m[0].Substring(0, 1) + m[1].Substring(0, 1)).ToUpperInvariant();
            return m[0].Substring(0, Mathf.Min(3, m[0].Length)).ToUpperInvariant();
        }
    }

    /// <summary>
    /// P26 (#432) : le mouvement de l'interface, en un seul endroit. Durées de 150 à 250 ms (entrée d'écran 220 ms, cartes 220 ms en
    /// cascade de 35 ms, compteurs 250 ms), décélérées ; seulement opacity et translate (transitions USS, Theme/Interface.uss).
    /// Animations réduites (FondArene.Reduit) : rien ne bouge, tout est là tout de suite.
    /// </summary>
    public static class Anim
    {
        /// <summary>Durée des compteurs, jauges et anneaux qui se remplissent (secondes).</summary>
        public const float DUREE = .25f;
        /// <summary>Cascade des cartes : premier délai, pas entre deux cartes, nombre de pas au plus (au-delà, les cartes arrivent ensemble).</summary>
        public const int CASCADE_0 = 40, CASCADE_PAS = 35, CASCADE_MAX = 5;   // au plus 6 cartes en cascade (playbook §3)


        /// <summary>
        /// Entrée d'un écran : fondu et léger glissement. Dans la carrière, l'en-tête (rubriques) ne bouge pas : seul le contenu entre,
        /// de côté quand on change de sous-onglet dans la même rubrique (vers la gauche si l'onglet est à droite), du bas sinon.
        /// </summary>
        public static void Entree(VisualElement v, string avant, string apres)
        {
            Composants.Installer(v); // anneau de focus et infobulles, une fois par panneau
            if (FondArene.Reduit || v == null) return;

            string sens = "entree";
            if (avant != null && apres != null && avant != apres)
            {
                int r0 = Regie.RubDe(avant), r1 = Regie.RubDe(apres);
                if (r0 >= 0 && r0 == r1)
                {
                    var ss = Regie.RUBS[r0].ss;
                    sens = System.Array.IndexOf(ss, apres) > System.Array.IndexOf(ss, avant) ? "entree-d" : "entree-g";
                }
                else if (r0 >= 0 && r1 >= 0) sens = r1 > r0 ? "entree-d" : "entree-g";
            }
            var cibles = new List<VisualElement>();
            if (v.Q(className: "entete") != null)
            {
                foreach (var e in v.Children()) if (!e.ClassListContains("entete") && !e.ClassListContains("sous")) cibles.Add(e);
            }
            if (cibles.Count == 0) cibles.Add(v);
            foreach (var e in cibles)
            {
                e.AddToClassList("entree"); if (sens != "entree") e.AddToClassList(sens);
                var x = e; x.schedule.Execute(() => x.AddToClassList("vu")).StartingIn(16);
            }
        }

        /// <summary>Petit rebond d'un élément qui vient de changer (compteur, pastille) : 200 ms, rien si les animations sont réduites.</summary>
        public static void Pouls(VisualElement e)
        {
            if (FondArene.Reduit || e == null) return;
            e.AddToClassList("pouls");
            e.schedule.Execute(() => e.RemoveFromClassList("pouls")).StartingIn(200);
        }
    }
}
