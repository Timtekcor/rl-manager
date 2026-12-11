using System;
using System.Collections.Generic;
using Kickdrive.Coeur.Commun;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Passe interface 6 (expert C) : plaque de diffusion à coins coupés (playbook §2.3 : pans à 45° plutôt que des arrondis, « régie »).
    /// Fond plein dessiné par Painter2D (coin haut gauche et coin bas droit coupés), liseré clair facultatif sur le bord haut.
    /// Composant propre à l'habillage du match (pas dans Composants.cs, fichier commun) : styles dans Theme/EcransC.uss (préfixe ec-).
    /// </summary>
    public sealed class PlaqueCoupee : VisualElement
    {
        Color fond, lisere;
        readonly float pan;

        public PlaqueCoupee(Color fond, float pan = 18, Color? lisere = null)
        {
            this.fond = fond; this.pan = pan; this.lisere = lisere ?? new Color(1, 1, 1, 0);
            AddToClassList("ec-plaque");
            generateVisualContent += Peindre;
        }

        public void Couleurs(Color f, Color? l = null) { fond = f; if (l.HasValue) lisere = l.Value; MarkDirtyRepaint(); }

        void Peindre(MeshGenerationContext mgc)
        {
            float w = layout.width, h = layout.height;
            if (float.IsNaN(w) || float.IsNaN(h) || w < 4 || h < 4) return;
            float c = Mathf.Min(pan, h * .45f);
            var p = mgc.painter2D;
            p.fillColor = fond;
            p.BeginPath();
            p.MoveTo(new Vector2(c, 0)); p.LineTo(new Vector2(w, 0)); p.LineTo(new Vector2(w, h - c));
            p.LineTo(new Vector2(w - c, h)); p.LineTo(new Vector2(0, h)); p.LineTo(new Vector2(0, c));
            p.ClosePath(); p.Fill();
            if (lisere.a > 0)
            {
                p.strokeColor = lisere; p.lineWidth = 3; p.lineCap = LineCap.Butt;
                p.BeginPath(); p.MoveTo(new Vector2(c + 1, 1.5f)); p.LineTo(new Vector2(w, 1.5f)); p.Stroke();
            }
        }
    }

    /// <summary>
    /// Carton de but façon diffusion e-sport (jury 5, D11 : « plat posé au centre » remplacé). Placé dans le tiers haut de l'image,
    /// juste sous le score TV, compact (passe 7 : il descendait jusqu'au centre) ; le bandeau du commentaire est masqué pendant le carton. Quatre temps :
    ///   1. éclair de la couleur du camp sur toute l'image (120 ms, opacité 0,25 au plus) et pouls du score (MatchDirect) ;
    ///   2. plaque à coins coupés qui glisse de la gauche (260 ms, ease-out-cubic), écusson du club et sigle ;
    ///   3. « BUT » révélé lettre par lettre (45 ms par lettre, chaque lettre de 1,4 à 1 en ease-out-back) ;
    ///   4. bandeau du buteur qui se déroule sous la plaque (filet d'accent 200 ms, puis le nom et la passe 250 ms) ;
    /// puis sortie en 180 ms (ease-in). Avec les animations réduites : l'état final directement, sortie sans mouvement.
    /// Une démolition utilise la même plaque en petit, sans éclair ni lettres.
    /// </summary>
    public sealed class CartonBut
    {
        readonly VisualElement scene, racine, eclair, bande, filet, lettres, score;
        readonly Label scA, scB;
        readonly PlaqueCoupee plaque;
        readonly VisualElement ecu;
        readonly Label sigle, nom, detail;
        readonly List<IVisualElementScheduledItem> prevus = new List<IVisualElementScheduledItem>();
        float fin = -1;

        /// <summary>Vrai tant que le carton est à l'écran (les pseudos des voitures sont alors coupés).</summary>
        public bool Visible => racine.style.display == DisplayStyle.Flex;

        public CartonBut(VisualElement scene)
        {
            this.scene = scene;
            eclair = new VisualElement { pickingMode = PickingMode.Ignore }; eclair.AddToClassList("ec-eclair"); scene.Add(eclair);
            racine = new VisualElement { pickingMode = PickingMode.Ignore }; racine.AddToClassList("ec-but");
            racine.usageHints = UsageHints.DynamicTransform;
            racine.style.display = DisplayStyle.None;
            plaque = new PlaqueCoupee(new Color(.05f, .07f, .1f, 1), 22); plaque.pickingMode = PickingMode.Ignore; plaque.AddToClassList("ec-but-pl");
            // passe 8 (jury 7, n° 117) : plaque et bandeau du buteur dans un même bloc, de même largeur et au même bord gauche
            // (chacun était centré à part : le bandeau, plus large, commençait 20 px plus à gauche que « BUT »)
            var bloc = new VisualElement { pickingMode = PickingMode.Ignore }; bloc.AddToClassList("ec-but-bloc"); racine.Add(bloc);
            bloc.Add(plaque);
            ecu = new VisualElement { pickingMode = PickingMode.Ignore }; ecu.AddToClassList("ec-but-ecu"); plaque.Add(ecu);
            sigle = new Label { pickingMode = PickingMode.Ignore }; sigle.AddToClassList("ec-but-sigle"); plaque.Add(sigle);
            lettres = new VisualElement { pickingMode = PickingMode.Ignore }; lettres.AddToClassList("ec-but-lettres"); plaque.Add(lettres);
            // passe 21 : le score d'après le but, à droite de « BUT » (le chiffre du camp qui marque allumé)
            score = new VisualElement { pickingMode = PickingMode.Ignore }; score.AddToClassList("ec-but-score"); plaque.Add(score);
            scA = new Label { pickingMode = PickingMode.Ignore }; scA.AddToClassList("ec-but-sc"); score.Add(scA);
            var tiret = new Label("–") { pickingMode = PickingMode.Ignore }; tiret.AddToClassList("ec-but-sc-t"); score.Add(tiret);
            scB = new Label { pickingMode = PickingMode.Ignore }; scB.AddToClassList("ec-but-sc"); score.Add(scB);
            bande = new VisualElement { pickingMode = PickingMode.Ignore }; bande.AddToClassList("ec-but-bande"); bloc.Add(bande);
            filet = new VisualElement { pickingMode = PickingMode.Ignore }; filet.AddToClassList("ec-but-filet"); bande.Add(filet);
            var txt = new VisualElement { pickingMode = PickingMode.Ignore }; txt.AddToClassList("ec-but-txt"); bande.Add(txt);
            nom = new Label { pickingMode = PickingMode.Ignore }; nom.AddToClassList("ec-but-nom"); txt.Add(nom);
            detail = new Label { pickingMode = PickingMode.Ignore, enableRichText = true }; detail.AddToClassList("ec-but-det"); txt.Add(detail);
            scene.Add(racine);
        }

        void Prevoir(VisualElement e, long ms, Action a) { var s = e.schedule.Execute(a); s.ExecuteLater(ms); prevus.Add(s); }

        void Annuler() { foreach (var s in prevus) s.Pause(); prevus.Clear(); }

        /// <summary>
        /// Montre le carton. <paramref name="camp"/> : 0 bleu, 1 orange (couleur du camp sur le terrain), −1 neutre (démolition).
        /// <paramref name="mot"/> : « BUT » ; <paramref name="nomJ"/> : buteur ; <paramref name="ligne"/> : passe, type de tir, score.
        /// <paramref name="duree"/> : secondes à l'écran (sortie comprise).
        /// </summary>
        public void Montrer(int camp, string mot, string nomJ, string ligne, string club, string sigleClub, float duree, int[] sc = null)
        {
            Annuler();
            bool petit = camp < 0;
            bool reduit = FondArene.Reduit;
            racine.EnableInClassList("petit", petit);
            racine.EnableInClassList("b", camp == 0); racine.EnableInClassList("o", camp == 1);
            Color fond = camp == 0 ? new Color32(0x1c, 0x56, 0xc4, 0xf5) : camp == 1 ? new Color32(0xc8, 0x62, 0x10, 0xf5) : new Color32(0x0b, 0x0f, 0x17, 0xf5);
            Color lis = camp == 0 ? new Color32(0x9c, 0xc6, 0xff, 0xff) : camp == 1 ? new Color32(0xff, 0xc1, 0x84, 0xff) : new Color32(0xff, 0x4b, 0x6e, 0xff);
            plaque.Couleurs(fond, lis);
            // écusson du club (couleur unique d'un club : Composants.CouleurClub) et sigle, toujours avec la couleur du camp
            ecu.Clear();
            if (!string.IsNullOrEmpty(club))
            {
                var (c0, c1, _) = Medaillon.Couleurs(club);
                var e = new Ecusson(c0, c1, sigleClub ?? "", petit ? 32 : 48); e.pickingMode = PickingMode.Ignore; ecu.Add(e);
                // passe 8 : filet de la couleur du club sous l'écusson (le lien club ↔ camp, comme sur la plaque de score)
                var fc = new VisualElement { pickingMode = PickingMode.Ignore }; fc.AddToClassList("ec-marque-f");
                fc.style.width = petit ? 22 : 34; fc.style.backgroundColor = Composants.CouleurClub(club); ecu.Add(fc);
                ecu.style.display = DisplayStyle.Flex;
                filet.style.backgroundColor = camp >= 0 ? EcC.Camp(camp) : lis; // passe 7 : filet à la couleur du camp, l'écusson reste tel quel
            }
            else { ecu.style.display = DisplayStyle.None; filet.style.backgroundColor = lis; }
            sigle.text = sigleClub ?? ""; sigle.style.display = string.IsNullOrEmpty(sigleClub) ? DisplayStyle.None : DisplayStyle.Flex;
            // « BUT » lettre par lettre (révélation glyphe par glyphe sans PostProcessTextVertices : une étiquette par lettre)
            lettres.Clear();
            var ls = new List<Label>();
            foreach (char ch in (mot ?? "").ToUpperInvariant())
            {
                var l = new Label(ch == ' ' ? " " : ch.ToString()) { pickingMode = PickingMode.Ignore };
                l.AddToClassList("ec-but-l"); lettres.Add(l); ls.Add(l);
            }
            bool avecScore = sc != null && sc.Length >= 2 && camp >= 0;
            score.style.display = avecScore ? DisplayStyle.Flex : DisplayStyle.None;
            if (avecScore)
            {
                scA.text = sc[0].ToString(); scB.text = sc[1].ToString();
                scA.EnableInClassList("on", camp == 0); scB.EnableInClassList("on", camp == 1);
            }
                        nom.text = nomJ ?? ""; nom.style.display = string.IsNullOrEmpty(nomJ) ? DisplayStyle.None : DisplayStyle.Flex;
            detail.text = Typo(ligne ?? ""); detail.style.display = string.IsNullOrEmpty(ligne) ? DisplayStyle.None : DisplayStyle.Flex;
            bande.style.display = string.IsNullOrEmpty(nomJ) && string.IsNullOrEmpty(ligne) ? DisplayStyle.None : DisplayStyle.Flex;

            foreach (var c in new[] { "vu", "out" }) { racine.RemoveFromClassList(c); bande.RemoveFromClassList(c); }
            foreach (var l in ls) l.RemoveFromClassList("vu");
            racine.style.display = DisplayStyle.Flex;
            racine.BringToFront();
            SousLeScore();
            // passe 7 : un seul bandeau à la fois : le commentaire s'efface tant que le carton est là (Theme/EcransC.uss, .ec-but-on)
            scene.AddToClassList("ec-but-on");
            fin = Kickdrive.Spectacle.Lecture.Maintenant + duree; // passe 14 : heure du direct (Lecture.Maintenant)
            if (reduit)
            {
                racine.AddToClassList("vu"); bande.AddToClassList("vu"); foreach (var l in ls) l.AddToClassList("vu");
                return;
            }
            // temps 1 : éclair (la couleur du camp, 120 ms) ; neutre pour une démolition : pas d'éclair
            if (!petit)
            {
                eclair.style.backgroundColor = new Color(fond.r, fond.g, fond.b, 1);
                eclair.RemoveFromClassList("on"); eclair.AddToClassList("on");
                Prevoir(eclair, 120, () => eclair.RemoveFromClassList("on"));
            }
            // temps 2 : la plaque glisse
            Prevoir(racine, 16, () => racine.AddToClassList("vu"));
            // temps 3 : lettres
            for (int i = 0; i < ls.Count; i++) { var l = ls[i]; Prevoir(l, (petit ? 60 : 140) + 45 * i, () => l.AddToClassList("vu")); }
            // temps 4 : bandeau du buteur
            Prevoir(bande, (petit ? 160 : 380) + 45 * ls.Count, () => bande.AddToClassList("vu"));
        }

        /// <summary>
        /// Passe 22 (jury 21, n° 9 : « le carton de but chevauche un peu le tableau des scores ») : le haut du carton est posé
        /// 16 px sous le bas réel du score TV (plaque « md-bug » avec sa ligne de série et l'élan, mesurés), jamais plus haut que
        /// la position de la feuille de style (11 % de l'image). Si rien n'est mesurable, la feuille de style reste seule juge.
        /// </summary>
        void SousLeScore()
        {
            var s = scene.worldBound;
            if (float.IsNaN(s.height) || s.height < 1) { racine.style.top = StyleKeyword.Null; return; }
            float bas = 0;
            void Bas(VisualElement e)
            {
                if (e == null || e.resolvedStyle.display == DisplayStyle.None) return;
                var r = e.worldBound; if (float.IsNaN(r.height) || r.height < 1) return;
                bas = Mathf.Max(bas, r.yMax - s.yMin);
            }
            Bas(scene.Q(className: "md-bug"));
            Bas(scene.Q(className: "dx-elan"));
            if (bas <= 0 || bas > s.height * .4f) { racine.style.top = StyleKeyword.Null; return; }
            racine.style.top = Mathf.Max(bas + 16, s.height * .11f);
        }

        /// <summary>À chaque image : sortie du carton à l'heure prévue.</summary>
        public void Tick(float now)
        {
            if (fin < 0 || now < fin) return;
            fin = -1;
            Cacher(!FondArene.Reduit);
        }

        /// <summary>Retire le carton (sortie de 180 ms, ou tout de suite).</summary>
        public void Cacher(bool anime = false)
        {
            Annuler(); fin = -1;
            eclair.RemoveFromClassList("on");
            scene.RemoveFromClassList("ec-but-on");
            if (!Visible) return;
            if (!anime) { racine.style.display = DisplayStyle.None; return; }
            racine.AddToClassList("out");
            Prevoir(racine, 200, () => { racine.style.display = DisplayStyle.None; racine.RemoveFromClassList("out"); });
        }
    }
}
