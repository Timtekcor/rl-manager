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
        public const int CASCADE_0 = 40, CASCADE_PAS = 35, CASCADE_MAX = 8;

        /// <summary>
        /// Entrée d'un écran : fondu et léger glissement. Dans la carrière, l'en-tête (rubriques) ne bouge pas : seul le contenu entre,
        /// de côté quand on change de sous-onglet dans la même rubrique (vers la gauche si l'onglet est à droite), du bas sinon.
        /// </summary>
        public static void Entree(VisualElement v, string avant, string apres)
        {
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
