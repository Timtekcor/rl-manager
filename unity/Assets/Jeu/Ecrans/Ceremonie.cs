using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Cérémonie des trophées de fin de saison (P14, #420, docs/GDD.md § 9) : au début de la nouvelle saison, les trophées de la saison
    /// finie sont révélés un par un, comme une remise de prix télévisée : MVP, révélation, meilleur manager, équipe-type, top 10, puis
    /// le champion du monde en dernier. A / Entrée : trophée suivant ; B / Échap ou « Passer » : on saute tout. Revoir depuis le Palmarès.
    /// </summary>
    public sealed class Ceremonie : Ecran
    {
        readonly TropheesSaison t;
        readonly Func<Ecran> ensuite;
        readonly List<string> etapes = new List<string>();
        int i;

        /// <summary>Étape affichée (pour l'autopilote) et nombre d'étapes.</summary>
        public int Etape => i;
        public int Nombre => etapes.Count;

        public Ceremonie(TropheesSaison trophees, Func<Ecran> ensuite, int depart = 0)
        {
            t = trophees; this.ensuite = ensuite;
            if (t.Mvp != null) etapes.Add("mvp");
            if (t.Revelation != null) etapes.Add("rev");
            if (t.Manager != null) etapes.Add("man");
            if (t.EquipeType.Count > 0) etapes.Add("type");
            if (t.Top10.Count > 0) etapes.Add("top10");
            if (t.ChampionNom != null) etapes.Add("champion");
            i = Mathf.Clamp(depart, 0, Math.Max(0, etapes.Count - 1));
        }

        /* ---------- quand la montrer ---------- */
        static int Vue(Carriere C) => C?.S?.Autres.Get("ceremonie") is JsonNombre n ? (int)n.V : 0;

        /// <summary>Trophées de la saison qui vient de finir pas encore montrés (début de saison seulement).</summary>
        public static TropheesSaison AMontrer(Carriere C)
        {
            if (C?.S?.User == null || C.S.Chomage != null || C.S.Week > 1) return null;
            var t = C.DerniersTrophees();
            return t != null && Vue(C) < t.Saison ? t : null;
        }

        /// <summary>La cérémonie si elle est due, sinon l'écran suivant.</summary>
        public static Ecran Ou(Func<Ecran> suite)
        {
            // P21 : la cérémonie du Hall of Fame suit celle des trophées
            var t = AMontrer(Jeu.I.C);
            return t != null ? new Ceremonie(t, () => CeremonieHof.Ou(suite)) : CeremonieHof.Ou(suite);
        }

        static void Marquer(Carriere C, int saison)
        {
            if (C?.S == null || Vue(C) >= saison) return;
            C.S.Autres["ceremonie"] = JsonNoeud.De(saison);
            Jeu.I.Sauver();
        }

        /// <summary>Trophée suivant, ou la fin.</summary>
        public void Suivant() { if (i < etapes.Count - 1) { i++; Rafraichir(); } else Passer(); }

        /// <summary>Saute la cérémonie (B, Échap, « Passer ») ou la termine.</summary>
        public void Passer() { Marquer(Jeu.I.C, t.Saison); Jeu.I.Afficher(ensuite()); }

        public override VisualElement Construire()
        {
            var C = Jeu.I.C;
            var racine = El("col", "cer");
            racine.Add(new FondCeremonie());
            var haut = El(racine, "ligne", "cer-haut");
            var ti = El(haut, "col"); ti.style.flexGrow = 1;
            L(ti, T("circuit.nom").ToUpperInvariant(), "b-surtitre");
            L(ti, T("circuit.tr.titre", ("n", t.Saison)) + " · " + t.Annee, "titre");
            // texte et badge de touche côte à côte dans le bouton (le texte propre du bouton passerait sous le badge)
            var passer = B(haut, "", Passer, "btn", "g", "s", "cer-passer");
            L(passer, T("u.cer.passer"), "cer-passer-t");
            L(passer, "B", "cer-kbd");

            var scene = El(racine, "cer-scene");
            if (etapes.Count == 0) L(scene, T("circuit.pal.vide"), "mute");
            else
            {
                string k = etapes[i];
                var carte = El(scene, "col", "cer-carte");
                L(carte, Titre(k).ToUpperInvariant(), "cer-cat");
                if (k == "mvp" || k == "rev") Joueur(carte, C, k == "mvp" ? t.Mvp : t.Revelation, k == "rev");
                else if (k == "man") Manager(carte, C, t.Manager);
                else if (k == "type") Groupe(carte, C, t.EquipeType, true);
                else if (k == "top10") Groupe(carte, C, t.Top10, false);
                else Champion(carte, C);
                Animer(carte);
                if (k == "champion" || k == "mvp") Kickdrive.Spectacle.Sons.Ui("recompense"); // P26 : sons des mises en scène
            }

            var bas = El(racine, "ligne", "cer-bas");
            var pips = El(bas, "ligne", "cer-pips");
            for (int n = 0; n < etapes.Count; n++) { var p = El(pips, "cer-pip"); if (n < i) p.AddToClassList("fait"); if (n == i) p.AddToClassList("on"); }
            Sp(bas);
            // P23 : la carte de fin de saison à partager (on revient au même trophée)
            if (C.CarteDeSaison(t.Saison) != null)
            {
                int ici = i;
                B(bas, T("partage.carte.bouton"), () => Jeu.I.Afficher(new CarteSaisonUi(t.Saison, () => new Ceremonie(t, ensuite, ici))), "btn", "g").style.marginRight = 12;
            }
            bool fin = i >= etapes.Count - 1;
            var go = B(bas, (fin ? T("u.cer.fin") : T("u.cer.suivant", ("t", Titre(etapes[i + 1])))) + "  →", Suivant, "go", "cer-go");
            go.schedule.Execute(() => go.Focus()).StartingIn(60);
            return racine;
        }

        static string Titre(string k) => k == "mvp" ? T("circuit.tr.mvp") : k == "rev" ? T("circuit.tr.rev") : k == "man" ? T("circuit.tr.man") : k == "type" ? T("circuit.tr.type") : k == "top10" ? T("circuit.tr.top10") : T("circuit.tr.champion");

        /// <summary>Révélation : la carte arrive, puis le nom, puis les détails (200 à 250 ms, cascades de 40 à 120 ms) ; rien si les animations sont réduites.</summary>
        internal static void Animer(VisualElement carte)
        {
            int n = 0;
            foreach (var e in carte.Children().ToList())
            {
                e.AddToClassList("cer-rev");
                if (FondArene.Reduit) { e.AddToClassList("vu"); continue; }
                long d = 60 + (n < 3 ? 120 * n : 240 + 40 * (n - 2)); n++;
                e.schedule.Execute(() => e.AddToClassList("vu")).StartingIn(d);
            }
        }

        static (string c0, string c1, string sigle) Couleurs(Carriere C, string equipe)
        {
            var e = equipe != null ? C.Team(equipe) : null;
            return e != null ? (e.Col[0], e.Col[1], e.Short) : ("#3b4659", "#8e9bb1", "?");
        }

        static void Mien(VisualElement parent, Carriere C, string equipe)
        {
            if (equipe != null && equipe == C.S.User) L(parent, T("u.cer.votreclub"), "tag", "on", "cer-mien");
        }

        static void Joueur(VisualElement carte, Carriere C, JoueurClasse j, bool rev)
        {
            var (c0, c1, sg) = Couleurs(C, j.Equipe);
            var v = El(carte, "cer-visage"); v.Add(new Portrait(j.Nom, c0, c1, 190, j.Pid));
            L(carte, j.Nom, "cer-nom");
            var eq = El(carte, "ligne", "cer-eq");
            eq.Add(new Ecusson(c0, c1, sg, 28)); L(eq, j.NomEquipe, "petit").style.marginLeft = 8;
            if (j.Role != null) L(eq, Regie.Role(j.Role), "tag", "r-" + j.Role).style.marginLeft = 10;
            var st = El(carte, "ligne", "cer-stats");
            Stat(st, j.Rang.ToString(), T("u.cer.rang"));
            // stats de saison lues comme sur un site de stats d'e-sport : manches jouées et moyennes par manche (les totaux de
            // 150 manches et plus, Opens compris, ne parlent à personne) ; mêmes définitions que la fiche joueur
            Stat(st, j.Gp.ToString(), T("u.cer.manches"));
            Stat(st, ParManche(j.G, j.Gp), T("u.cer.butsm"));
            Stat(st, ParManche(j.As, j.Gp), T("u.cer.passesm"));
            Stat(st, rev ? T("fen.ans", ("n", j.Age)) : Math.Round(j.Score).ToString(), rev ? T("u.cer.age") : T("circuit.top.score"));
            Mien(carte, C, j.Equipe);
        }

        /// <summary>Moyenne par manche à deux décimales (« 1,48 »), séparateur décimal de la langue.</summary>
        public static string ParManche(int n, int gp) => gp <= 0 ? "—" : Langue.Nombre(n / (double)gp, 2);

        internal static void Stat(VisualElement st, string v, string n) { var s = El(st, "col", "cer-stat"); L(s, v, "cer-stat-v"); L(s, n, "tiny"); }

        static void Manager(VisualElement carte, Carriere C, ManagerPrime m)
        {
            var (c0, c1, sg) = Couleurs(C, m.Equipe);
            var v = El(carte, "cer-visage"); v.Add(new Ecusson(c0, c1, sg, 170));
            L(carte, m.Nom, "cer-nom");
            var eq = El(carte, "ligne", "cer-eq"); L(eq, m.NomEquipe, "petit");
            L(carte, T("circuit.tr.attendu", ("a", m.Attendu), ("b", m.Obtenu)), "cer-sous");
            Mien(carte, C, m.Equipe);
        }

        static void Groupe(VisualElement carte, Carriere C, List<JoueurClasse> l, bool grand)
        {
            var g = El(carte, grand ? "cer-type" : "cer-top");
            int n = 0;
            foreach (var j in l)
            {
                var (c0, c1, sg) = Couleurs(C, j.Equipe);
                var e = El(g, grand ? "col" : "ligne", grand ? "cer-type-j" : "cer-top-j");
                if (j.Equipe == C.S.User) e.AddToClassList("me");
                if (!grand) L(e, j.Rang.ToString(), "cer-top-r", j.Rang <= 3 ? "r" + j.Rang : "rx");
                e.Add(new Portrait(j.Nom, c0, c1, grand ? 130 : 40, j.Pid));
                var tx = El(e, "col"); tx.style.flexShrink = 1;
                if (!grand) { tx.style.marginLeft = 12; tx.style.flexGrow = 1; }
                L(tx, j.Nom, grand ? "cer-type-n" : "gras");
                var eq = El(tx, "ligne"); if (grand) eq.style.justifyContent = Justify.Center;
                eq.Add(new Ecusson(c0, c1, sg, 18)); L(eq, j.NomEquipe, "tiny").style.marginLeft = 6;
                if (!grand) L(e, Math.Round(j.Score).ToString(), "cer-top-s");
                // cascade des joueurs (40 ms) après l'arrivée de la carte
                e.AddToClassList("cer-rev");
                if (FondArene.Reduit) e.AddToClassList("vu");
                else { var ee = e; ee.schedule.Execute(() => ee.AddToClassList("vu")).StartingIn(200 + 40 * n++); }
            }
        }

        void Champion(VisualElement carte, Carriere C)
        {
            var (c0, c1, sg) = Couleurs(C, t.Champion);
            var v = El(carte, "cer-visage", "cer-or"); v.Add(new Ecusson(c0, c1, sg, 200));
            L(carte, t.ChampionNom, "cer-nom", "cer-champ");
            var m = t.Epreuves.FirstOrDefault(x => x.Cle == "mondial");
            if (m != null)
            {
                string lieu = m.Ville != null ? T("coeur.ville." + m.Ville) : T("circuit.lieu.enligne");
                L(carte, Regie.Epreuve(m.Nom) + " · " + lieu + (m.Public > 0 ? " · " + T("circuit.lieu.public", ("n", Carriere.Milliers(m.Public))) : ""), "cer-sous");
                if (m.FinalisteNom != null) L(carte, T("u.cer.finale", ("e", m.FinalisteNom)), "tiny");
            }
            Mien(carte, C, t.Champion);
        }
    }

    /// <summary>Fond de la cérémonie : nuit, faisceaux de projecteurs et confettis immobiles (rien ne bouge : aucune gêne si les animations sont réduites).</summary>
    public sealed class FondCeremonie : VisualElement
    {
        public FondCeremonie() { pickingMode = PickingMode.Ignore; AddToClassList("plein"); generateVisualContent += Dessiner; }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; if (r.width < 2) return; float w = r.width, h = r.height; var p = mgc.painter2D;
            var fond = new Color32(0x08, 0x0b, 0x11, 0xff);
            Dessin.Degrade(mgc, new Rect(0, 0, w, h), Color.Lerp(fond, Dessin.Club, .16f), Color.Lerp(fond, Dessin.Bleu, .16f), fond, fond);
            // faisceaux depuis le haut
            foreach (var (x, dx, c) in new[] { (.2f, .18f, Dessin.Club), (.5f, 0f, Color.white), (.8f, -.18f, Dessin.Bleu) })
            {
                p.fillColor = Dessin.A(c, .05f);
                p.BeginPath(); p.MoveTo(new Vector2(w * x - 10, 0)); p.LineTo(new Vector2(w * x + 10, 0));
                p.LineTo(new Vector2(w * (x + dx) + w * .14f, h)); p.LineTo(new Vector2(w * (x + dx) - w * .14f, h)); p.ClosePath(); p.Fill();
            }
            // confettis (positions fixes, tirées d'une suite simple)
            uint s = 7;
            for (int i = 0; i < 70; i++)
            {
                s = s * 1103515245 + 12345; float x = (s >> 8) % 1000 / 1000f * w;
                s = s * 1103515245 + 12345; float y = (s >> 8) % 1000 / 1000f * h * .55f;
                p.fillColor = Dessin.A(i % 3 == 0 ? Dessin.Club : i % 3 == 1 ? Dessin.Bleu : (Color)new Color32(0xff, 0xc5, 0x3d, 0xff), .35f);
                p.BeginPath(); p.Arc(new Vector2(x, y), 2 + i % 3, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
            }
        }
    }
}
