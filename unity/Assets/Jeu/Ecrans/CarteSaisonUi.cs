using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// P23 : carte de fin de saison (docs/GDD.md § 22). L'écran montre la carte en réduction (portrait 1080×1350 ou paysage 1920×1080)
    /// et l'enregistre en PNG : la même carte est construite dans un panneau UI Toolkit hors écran (PanelSettings.targetTexture) à sa
    /// taille réelle, lue une fois dessinée, puis écrite sur un fil de fond. Données et blocs : Coeur/Carriere/CarteSaison.cs.
    /// Ouverte depuis la cérémonie des trophées et Saison › Histoire › Archives.
    /// </summary>
    public sealed class CarteSaisonUi : Ecran
    {
        public static FormatCarte Format = FormatCarte.Portrait;
        readonly int saison;
        readonly Func<Ecran> retour;
        static bool rendu;

        public CarteSaisonUi(int saison, Func<Ecran> retour) { this.saison = saison; this.retour = retour; }

        public void Retour() => Jeu.I.Afficher(retour());

        public override VisualElement Construire()
        {
            var C = Jeu.I.C;
            var d = C.CarteDeSaison(saison);
            var racine = El("col", "bureau", "pc");
            var ec = El(racine, "col", "pc-ecran");
            var haut = El(ec, "ligne", "pc-haut");
            var ti = El(haut, "col"); ti.style.flexGrow = 1;
            L(ti, T("partage.carte.surtitre").ToUpperInvariant(), "b-surtitre");
            L(ti, T("partage.carte.titre", ("s", saison)), "titre");
            L(ti, T("partage.carte.d"), "petit", "mute");
            var seg = El(haut, "seg", "pc-seg");
            foreach (var (f, k) in new[] { (FormatCarte.Portrait, "partage.carte.portrait"), (FormatCarte.Paysage, "partage.carte.paysage") })
            {
                var ff = f;
                var b = B(seg, T(k), () => { Format = ff; Rafraichir(); }, "seg-b");
                if (Format == f) b.AddToClassList("on");
            }
            B(haut, T("acc.retour"), Retour, "btn", "g").style.marginLeft = 16;

            var zone = El(ec, "pc-zone");
            if (d == null) { L(zone, T("partage.carte.aucune"), "mute"); return racine; }
            var (w, h) = CarteSaison.Taille(Format);
            // réduction : la carte garde sa vraie taille (mêmes blocs que le PNG), mise à l'échelle depuis son coin haut gauche
            float k0 = Format == FormatCarte.Portrait ? 600f / h : 940f / w;
            var cadre = El(zone, "pc-cadre"); cadre.style.width = w * k0; cadre.style.height = h * k0;
            var carte = Carte(C, d, Format);
            carte.style.transformOrigin = new TransformOrigin(0, 0);
            carte.style.scale = new Scale(new Vector3(k0, k0, 1));
            cadre.Add(carte);

            var bas = El(ec, "ligne", "pc-bas");
            L(bas, T("partage.local"), "tiny", "mute").style.flexGrow = 1;
            B(bas, T("partage.ouvrir"), () => Partage.OuvrirDossier(), "btn", "g", "s").style.marginRight = 10;
            B(bas, T("partage.carte.deux"), () => Enregistrer(d, FormatCarte.Portrait, FormatCarte.Paysage), "btn", "g").style.marginRight = 10;
            var go = B(bas, T("partage.carte.enregistrer", ("f", Format == FormatCarte.Portrait ? "1080 × 1350" : "1920 × 1080")), () => Enregistrer(d, Format), "go");
            go.schedule.Execute(() => go.Focus()).StartingIn(60);
            Regie.Cascade(racine);
            return racine;
        }

        /// <summary>Enregistre la carte dans un ou plusieurs formats (les uns après les autres).</summary>
        public static void Enregistrer(DonneesCarte d, params FormatCarte[] formats)
        {
            if (rendu || d == null || Jeu.I == null) return;
            Jeu.I.StartCoroutine(Rendre(d, formats));
        }

        /// <summary>Vrai pendant un rendu hors écran (captures).</summary>
        public static bool EnRendu => rendu;

        static IEnumerator Rendre(DonneesCarte d, FormatCarte[] formats)
        {
            rendu = true;
            var src = Jeu.I.GetComponent<UIDocument>().panelSettings;
            var chemins = new System.Collections.Generic.List<string>();
            int reste = formats.Length;
            foreach (var f in formats)
            {
                var (w, h) = CarteSaison.Taille(f);
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "CarteSaison" };
                rt.Create();
                var ps = ScriptableObject.CreateInstance<PanelSettings>();
                ps.themeStyleSheet = src.themeStyleSheet; ps.textSettings = src.textSettings;
                ps.scaleMode = PanelScaleMode.ConstantPixelSize; ps.scale = 1;
                ps.targetTexture = rt; ps.clearColor = true; ps.colorClearValue = new Color32(0x08, 0x0b, 0x11, 0xff);
                ps.sortingOrder = -100;
                // objet inactif le temps de régler le panneau : le document s'installe dans son panneau à l'activation
                var go = new GameObject("CarteSaison") { hideFlags = HideFlags.DontSave };
                go.SetActive(false);
                var doc = go.AddComponent<UIDocument>();
                doc.panelSettings = ps;
                go.SetActive(true);
                var root = doc.rootVisualElement;
                root.style.width = w; root.style.height = h;
                // la carte du joueur (taille du texte normale, couleurs du club) ; daltonien : mêmes couleurs que l'écran
                root.EnableInClassList("daltonien", Regie.Daltonien);
                root.Add(Carte(Jeu.I.C, d, f));
                // trois images : mise en page, polices, dessins ; puis lecture à la fin de l'image
                for (int i = 0; i < 3; i++) yield return null;
                yield return new WaitForEndOfFrame();
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var avant = RenderTexture.active; RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                RenderTexture.active = avant;
                var px = Partage.Octets(tex.GetPixels32());
                UnityEngine.Object.Destroy(tex);
                UnityEngine.Object.Destroy(go); UnityEngine.Object.Destroy(ps);
                rt.Release(); UnityEngine.Object.Destroy(rt);
                string chemin = Partage.Chemin("carte", "png", d.Saison, d.Court, w + "x" + h);
                chemins.Add(chemin);
                // un seul avis à la fin, qui cite tous les fichiers écrits (les deux formats)
                bool dernier = --reste == 0;
                if (dernier) Partage.EnFond(() => Partage.EcrirePng(chemin, px, w, h), chemin, formats.Length > 1 ? "partage.carte.ok.deux" : "partage.carte.ok", null, chemins.ToArray());
                else Partage.EnFond(() => Partage.EcrirePng(chemin, px, w, h), chemin, null);
            }
            rendu = false;
        }

        /* ---------- la carte (taille réelle, en pixels) ---------- */

        static string Fr(double v) => v.ToString(v % 1 == 0 ? "0" : "0.0", Langue.Code == "fr" ? CultureInfo.GetCultureInfo("fr-FR") : CultureInfo.InvariantCulture);

        /// <summary>La carte complète, à sa taille réelle : chaque bloc de CarteSaison.Disposition est posé en absolu.</summary>
        public static VisualElement Carte(Carriere C, DonneesCarte d, FormatCarte f)
        {
            var (w, h) = CarteSaison.Taille(f);
            var c = El("pc-carte", f == FormatCarte.Portrait ? "pc-portrait" : "pc-paysage");
            c.style.width = w; c.style.height = h;
            c.Add(new FondCarte(d.Couleur0, d.Couleur1));
            bool large = f == FormatCarte.Paysage;
            foreach (var b in CarteSaison.Disposition(f))
            {
                var e = El(c, "pc-bloc", "pc-" + b.Cle);
                e.style.position = Position.Absolute; e.style.left = b.X; e.style.top = b.Y; e.style.width = b.L; e.style.height = b.H;
                switch (b.Cle)
                {
                    case "tete": Tete(e, d, large); break;
                    case "note": Note(e, d); break;
                    case "joueur": Joueur(e, d); break;
                    case "classement": Classement(e, d); break;
                    case "palmares": Palmares(e, d); break;
                    case "stats": Stats(e, d, large); break;
                    default: Pied(e, d); break;
                }
            }
            return c;
        }

        static void Tete(VisualElement e, DonneesCarte d, bool large)
        {
            e.AddToClassList("ligne");
            e.Add(new Ecusson(d.Couleur0, d.Couleur1, d.Court, 176));
            var t = El(e, "col", "pc-tete-t");
            L(t, T("partage.carte.bilan", ("a", d.Annee)).ToUpperInvariant(), "pc-sur");
            L(t, CarteSaison.Couper(d.NomClub, large ? 26 : 20), "pc-club");
            L(t, T("partage.carte.sous", ("s", d.Saison), ("m", d.Manager ?? "")), "pc-sous");
        }

        static void Note(VisualElement e, DonneesCarte d)
        {
            e.AddToClassList("col");
            var anneau = El(e, "pc-note-a"); anneau.style.borderTopColor = anneau.style.borderRightColor = anneau.style.borderBottomColor = anneau.style.borderLeftColor = Dessin.Couleur(d.Couleur0, Dessin.Club);
            var n = El(anneau, "ligne", "pc-note-n");
            L(n, Fr(d.Note), "pc-note-v");
            L(n, "/10", "pc-note-s");
            L(e, T("partage.carte.note").ToUpperInvariant(), "pc-etiq");
        }

        static void Joueur(VisualElement e, DonneesCarte d)
        {
            e.AddToClassList("ligne");
            if (d.Joueur == null) { L(e, T("partage.carte.sansjoueur"), "pc-vide"); return; }
            var v = El(e, "pc-visage"); v.Add(new Portrait(d.Joueur.Nom, d.Couleur0, d.Couleur1, 236, d.JoueurPid));
            var t = El(e, "col", "pc-joueur-t");
            L(t, T("partage.carte.joueur").ToUpperInvariant(), "pc-etiq");
            L(t, CarteSaison.Couper(d.Joueur.Nom, 22), "pc-joueur-n");
            string pourquoi = d.JoueurRaison == "buteur" ? T("partage.carte.joueur.buteur", ("n", (int)d.Joueur.V))
                : d.JoueurRaison == "mvp" ? T("partage.carte.joueur.mvp", ("v", Math.Round(d.Joueur.V)))
                : T("partage.carte.joueur.top", ("v", Math.Round(d.Joueur.V)));
            L(t, pourquoi, "pc-joueur-r");
            if (d.Buteur != null && d.JoueurRaison != "buteur") L(t, T("partage.carte.buteur", ("j", d.Buteur.Nom), ("n", (int)d.Buteur.V)), "pc-joueur-b");
        }

        static void Classement(VisualElement e, DonneesCarte d)
        {
            e.AddToClassList("pc-panneau");
            L(e, T("partage.carte.classement").ToUpperInvariant(), "pc-etiq");
            if (d.Classement.Count == 0) { L(e, "—", "pc-vide"); return; }
            for (int i = 0; i < d.Classement.Count; i++)
            {
                var x = d.Classement[i];
                bool moi = x.Nom == d.NomClub;
                int rang = moi && d.Rang > 0 ? d.Rang : i + 1;
                var l = El(e, "ligne", "pc-cl");
                if (moi) { l.AddToClassList("moi"); l.style.borderLeftColor = Dessin.Couleur(d.Couleur0, Dessin.Club); }
                L(l, rang.ToString(), "pc-cl-r");
                L(l, CarteSaison.Couper(x.Nom, 18), "pc-cl-n").style.flexGrow = 1;
                L(l, ((int)x.V).ToString(), "pc-cl-p");
            }
        }

        static void Palmares(VisualElement e, DonneesCarte d)
        {
            e.AddToClassList("pc-panneau");
            L(e, T("partage.carte.palmares").ToUpperInvariant(), "pc-etiq");
            if (d.ChampionDuMonde) Ligne(e, T("partage.carte.mondial"), true);
            foreach (var t in d.Titres.Take(4)) Ligne(e, CarteSaison.Couper(Regie.Epreuve(t), 26), true);
            if (d.Titres.Count == 0 && !d.ChampionDuMonde)
                Ligne(e, d.MeilleurResultat != null ? T("partage.carte.meilleur", ("e", CarteSaison.Couper(Regie.Epreuve(d.MeilleurResultat.Nom), 20)), ("p", T("u.hi.place", ("n", (int)d.MeilleurResultat.V)))) : T("partage.carte.aucuntitre"), false);
            if (d.MeilleurManager) Ligne(e, T("partage.carte.meilleurmanager"), true);
            if (d.Objectif != null)
                L(e, (d.ObjectifAtteint == true ? "✓ " : d.ObjectifAtteint == false ? "✗ " : "") + T("partage.carte.objectif", ("o", CarteSaison.Couper(Langue.Coeur(d.Objectif), 40))), "pc-obj", d.ObjectifAtteint == true ? "ok" : d.ObjectifAtteint == false ? "ko" : "nc");
            L(e, T("partage.carte.carriere", ("n", d.TitresCarriere)), "pc-carr");
        }

        static void Ligne(VisualElement e, string texte, bool or)
        {
            var l = El(e, "ligne", "pc-pal");
            L(l, or ? "★" : "·", or ? "pc-pal-o" : "pc-pal-x");
            L(l, texte, "pc-pal-t");
        }

        static void Stats(VisualElement e, DonneesCarte d, bool large)
        {
            e.AddToClassList(large ? "pc-stats-g" : "ligne");
            void S(string v, string n) { var s = El(e, "col", "pc-stat"); L(s, v, "pc-stat-v"); L(s, n.ToUpperInvariant(), "pc-etiq"); }
            S(d.V + "–" + d.D, T("partage.carte.series"));
            S(d.PctVictoires + " %", T("partage.carte.pct"));
            S(d.Rang > 0 ? "#" + d.Rang : "—", T("partage.carte.rang"));
            S(d.Points.ToString(), T("partage.carte.points"));
            if (large) { S(d.Records.ToString(), T("partage.carte.records")); S(d.TitresCarriere.ToString(), T("partage.carte.titres")); }
        }

        static void Pied(VisualElement e, DonneesCarte d)
        {
            e.AddToClassList("ligne");
            L(e, T("partage.filigrane").ToUpperInvariant(), "pc-marque");
            Sp(e);
            L(e, T("partage.carte.slogan"), "pc-slogan");
        }
    }

    /// <summary>Fond de la carte : nuit, deux bandes obliques aux couleurs du club, lueur sous le joueur et grille d'arène très légère.</summary>
    public sealed class FondCarte : VisualElement
    {
        readonly Color c0, c1;
        public FondCarte(string col0, string col1)
        {
            c0 = Dessin.Couleur(col0, Dessin.Club); c1 = Dessin.Couleur(col1, Dessin.Bleu);
            pickingMode = PickingMode.Ignore; AddToClassList("plein"); generateVisualContent += Dessiner;
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; if (r.width < 2) return; float w = r.width, h = r.height;
            var f = Dessin.Fond0;
            Dessin.Degrade(mgc, new Rect(0, 0, w, h), Color.Lerp(f, c0, .30f), Color.Lerp(f, c1, .12f), f, Color.Lerp(f, c0, .10f));
            var p = mgc.painter2D;
            // bandes obliques (couleurs du club), du coin haut droit vers le bas
            foreach (var (x, e, c, a) in new[] { (.62f, .10f, c0, .55f), (.75f, .04f, c1, .45f) })
            {
                p.fillColor = Dessin.A(c, a);
                p.BeginPath(); p.MoveTo(new Vector2(w * x, 0)); p.LineTo(new Vector2(w * (x + e), 0));
                p.LineTo(new Vector2(w * (x + e) - h * .45f, h)); p.LineTo(new Vector2(w * x - h * .45f, h)); p.ClosePath(); p.Fill();
            }
            // grille d'arène
            p.strokeColor = new Color(1, 1, 1, .035f); p.lineWidth = 1;
            for (float y = h * .55f; y < h; y += 36) { p.BeginPath(); p.MoveTo(new Vector2(0, y)); p.LineTo(new Vector2(w, y)); p.Stroke(); }
            // cadre fin aux couleurs du club
            p.strokeColor = Dessin.A(c0, .8f); p.lineWidth = 6;
            p.BeginPath(); p.MoveTo(new Vector2(3, 3)); p.LineTo(new Vector2(w - 3, 3)); p.LineTo(new Vector2(w - 3, h - 3)); p.LineTo(new Vector2(3, h - 3)); p.ClosePath(); p.Stroke();
        }
    }
}
