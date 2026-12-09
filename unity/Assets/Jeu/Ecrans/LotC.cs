using System;
using System.Collections.Generic;
using System.Globalization;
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
    /// Morceaux communs aux écrans du lot C (Académie P18, Carrière P19, Club commercial P20, Histoire P21) : réponses du cœur en bulle,
    /// états vides, sélecteurs de vues, chiffres clés, fourchette d'étoiles, courbe, bouton à confirmer, noms des régions et des pays.
    /// </summary>
    public static class LotC
    {
        /* ---------- réponses du cœur ---------- */

        /// <summary>Bulle d'info d'une réponse du cœur (texte p18.*, p20.*, mgr.*), puis sauvegarde et rafraîchissement si c'est fait.</summary>
        public static bool Res(bool ok, string cle, (string, object)[] vals, Action apres = null)
        {
            var j = Jeu.I;
            if (!string.IsNullOrEmpty(cle) && Langue.Existe(cle)) j.Toast(T(cle, vals ?? new (string, object)[0]), ok ? "notif" : "erreur");
            else if (!ok) Kickdrive.Spectacle.Sons.Ui("erreur");
            if (ok) { j.Sauver(); apres?.Invoke(); }
            return ok;
        }
        public static bool Res(ResultatFormation r, string okCle = null, Action apres = null) => Res(r.Ok, r.Ok ? okCle : r.Cle, r.Ok && r.Joueur != null ? new (string, object)[] { ("j", r.Joueur.Nom) } : r.Vals, apres);
        public static bool Res(ResultatClub r, Action apres = null) => Res(r.Ok, r.Cle, r.Vals, apres);
        public static bool Res(ResultatManager r, Action apres = null) => Res(r.Ok, r.Ok ? null : r.Raison, null, apres);

        /* ---------- textes ---------- */

        /// <summary>Nom d'une région (u.reg.EU…), ou sa clé.</summary>
        public static string Region(string cle) => cle != null && Langue.Existe("u.reg." + cle) ? T("u.reg." + cle) : cle ?? "—";
        /// <summary>Nom d'un pays (coeur.nation.FR…).</summary>
        public static string Pays(string code) => code != null && Langue.Existe("coeur.nation." + code) ? T("coeur.nation." + code) : code ?? "—";
        /// <summary>Nombre à une décimale, virgule en français.</summary>
        public static string Dec(double v) { var s = Math.Round(v, 1).ToString("0.#", CultureInfo.InvariantCulture); return Langue.Code == "fr" ? s.Replace('.', ',') : s; }
        /// <summary>Points signés à une décimale (« +2,5 », « −1 »).</summary>
        public static string Signe(double v) => (v > 0 ? "+" : v < 0 ? "−" : "") + Dec(Math.Abs(v));
        /// <summary>Fourchette d'étoiles en mots (« 2,5 à 4 étoiles »).</summary>
        public static string Etoiles(EstimationPotentiel e) => e == null ? "?" : e.Exacte ? T("p18.etoiles.exact", ("a", Dec(e.EtoilesMin))) : T("p18.etoiles", ("a", Dec(e.EtoilesMin)), ("b", Dec(e.EtoilesMax)));
        /// <summary>Note en fourchette (« 54–61 »), ou exacte.</summary>
        public static string Note(EstimationPotentiel e) => e == null ? "?" : e.OvrMin == e.OvrMax ? e.OvrMin.ToString() : e.OvrMin + "–" + e.OvrMax;
        public static string Semaines(int n) => T(n > 1 ? "u.lc.semaines" : "u.lc.semaine", ("n", n));

        /* ---------- éléments ---------- */

        /// <summary>En-tête d'un écran du lot C : titre, sous-titre, et à droite le sélecteur de vues (premier .seg de la page : sous-onglets pour l'autopilote).</summary>
        public static VisualElement Tete(VisualElement ec, string titre, string sous, IEnumerable<(string k, string nom)> vues, string actif, Action<string> choisir)
        {
            var ph = El(ec, "ligne", "lc-tete");
            var pt = El(ph, "col"); pt.style.flexGrow = 1; pt.style.flexShrink = 1;
            L(pt, titre, "titre");
            if (!string.IsNullOrEmpty(sous)) L(pt, sous, "mute", "petit");
            if (vues != null) Seg(ph, vues, actif, choisir, "lc-vues");
            return ph;
        }

        /// <summary>Sélecteur (.seg) : un bouton par choix, l'actif en « on » ; gauche/droite passent d'un choix à l'autre (NavManette.Segments).</summary>
        public static VisualElement Seg(VisualElement parent, IEnumerable<(string k, string nom)> choix, string actif, Action<string> choisir, params string[] classes)
        {
            var s = El(parent, "seg", "lc-seg"); foreach (var c in classes) s.AddToClassList(c);
            foreach (var (k, n) in choix)
            {
                var kk = k;
                var b = B(s, n, () => choisir(kk), "seg-b");
                if (k == actif) b.AddToClassList("on");
            }
            return s;
        }

        /// <summary>État vide soigné : icône dans une pastille, une phrase, une aide, et un bouton d'action facultatif.</summary>
        public static VisualElement Vide(VisualElement parent, string icone, string titre, string aide, string action = null, Action faire = null)
        {
            var v = El(parent, "col", "lc-vide");
            var ic = El(v, "lc-vide-ic"); ic.Add(new Icone(icone, 30));
            L(v, titre, "gras", "lc-vide-t");
            if (!string.IsNullOrEmpty(aide)) L(v, aide, "mute", "petit", "lc-vide-a");
            if (action != null && faire != null) B(v, action, faire, "btn", "s").style.marginTop = 12;
            return v;
        }

        /// <summary>Carte avec un titre (.ch du navigateur) ; rend la carte.</summary>
        public static VisualElement Carte(VisualElement parent, string titre, string droite = null, params string[] classes)
        {
            var c = El(parent, "carte", "lc-carte"); foreach (var k in classes) c.AddToClassList(k);
            var t = Regie.Titre(c, titre.ToUpperInvariant());
            if (droite != null) L(t, droite, "tiny");
            return c;
        }

        /// <summary>Rangée de chiffres clés (.kpis).</summary>
        public static VisualElement Kpis(VisualElement parent) => El(parent, "kpis", "lc-kpis");
        public static VisualElement Kpi(VisualElement kp, string v, string n, string aide = null)
        {
            // étiquette toujours en capitales (même casse partout : NOTE, PROGRÈS, CONNAISSANCE, MORAL)
            var e = El(kp, "kpi"); L(e, v, "kpi-v"); L(e, (n ?? "").ToUpperInvariant(), "tiny");
            if (aide != null) L(e, aide, "tiny", "mute").style.marginTop = 2;
            return e;
        }

        /// <summary>Ligne libellé / valeur (fiches et détails).</summary>
        public static Label Kv(VisualElement parent, string nom, string val, string classe = null)
        {
            var l = El(parent, "ligne", "lc-kv");
            L(l, nom, "petit", "mute").style.flexGrow = 1;
            var v = L(l, val, "gras", "petit"); if (classe != null) v.AddToClassList(classe);
            return v;
        }

        /// <summary>Étiquette d'état colorée (bon, moyen, mauvais) ; suit le mode daltonien (couleurs de la Régie).</summary>
        public static Label Etat(VisualElement parent, string texte, int niveau)
        {
            var l = L(parent, texte, "tag", niveau > 0 ? "etat-good" : niveau == 0 ? "etat-warn" : "etat-bad");
            var c = niveau > 0 ? Regie.Bon : niveau == 0 ? Regie.Moyen : Regie.Mauvais;
            l.style.color = c; l.style.backgroundColor = Dessin.A(c, .16f);
            return l;
        }

        /// <summary>Bouton à confirmer d'un second appui (libérer, rompre, démissionner) : le premier change le texte en « Confirmer ».</summary>
        public static Button Confirmer(VisualElement parent, string texte, Action faire, params string[] classes)
        {
            bool arme = false;
            var b = B(parent, texte, null, classes.Length > 0 ? classes : new[] { "btn", "g", "s", "rouge" });
            b.clicked += () =>
            {
                if (!arme) { arme = true; b.text = T("bur.confirmer"); b.AddToClassList("lc-arme"); return; }
                faire();
            };
            b.RegisterCallback<BlurEvent>(_ => { if (arme) { arme = false; b.text = texte; b.RemoveFromClassList("lc-arme"); } });
            return b;
        }

        /// <summary>Petits pas (niveau, patience) : n allumés sur total.</summary>
        public static VisualElement Pips(VisualElement parent, int n, int total, Color? c = null)
        {
            var p = El(parent, "pips", "lc-pips");
            for (int i = 0; i < total; i++) { var x = El(p, "pip"); if (i < n) { x.AddToClassList("on"); if (c != null) x.style.backgroundColor = c.Value; } }
            return p;
        }

        /// <summary>
        /// Passe interface 6 : jauge continue de 6 px (patience, confiance) avec son libellé « n/total » et une couleur à paliers
        /// (≥ 60 % bon, ≥ 30 % moyen, sinon mauvais), à la place des petits traits de 12 × 4 px illisibles.
        /// </summary>
        public static VisualElement Jauge(VisualElement parent, int n, int total, float largeur = 120)
        {
            var j = El(parent, "ligne", "ec-jauge");
            double f = total > 0 ? Math.Max(0, Math.Min(1, n / (double)total)) : 0;
            var c = f >= .6 ? Regie.Bon : f >= .3 ? Regie.Moyen : Regie.Mauvais;
            var piste = El(j, "ec-jauge-p"); piste.style.width = largeur;
            var r = El(piste, "ec-jauge-r"); r.style.width = Length.Percent((float)(f * 100)); r.style.backgroundColor = c;
            var l = L(j, Composants.Tab(n + "/" + total), "t-legende", "t-num", "ec-jauge-v"); l.style.color = c;
            return j;
        }

        /// <summary>Écusson d'un club du monde (ou pastille neutre).</summary>
        public static VisualElement Ecu(Carriere C, string club, float t)
        {
            var e = club != null ? C.Team(club) : null;
            return e != null ? new Ecusson(e.Col[0], e.Col[1], e.Short, t) : new Ecusson("#3b4659", "#8e9bb1", "?", t);
        }

        static object ecranVu; static int ecranIdx = -1;

        /// <summary>
        /// Focus d'un écran du lot C : à l'arrivée, le sélecteur de vues (gauche/droite changent de vue) ; après un clic qui reconstruit
        /// le même écran (Rafraichir), le bouton appuyé reprend le focus et la page défile jusqu'à lui, au lieu de remonter en haut.
        /// </summary>
        public static void FocusEcran(Ecran e, VisualElement racine)
        {
            int i = ecranVu == e ? ecranIdx : -1;
            if (ecranVu != e) { ecranVu = e; ecranIdx = -1; }
            racine.RegisterCallback<FocusInEvent>(ev =>
            {
                if (ev.target is Button b) ecranIdx = racine.Query<Button>().ToList().IndexOf(b);
            }, TrickleDown.TrickleDown);
            racine.schedule.Execute(() =>
            {
                if (Fenetre.Ouverte) return;
                var l = racine.Query<Button>().ToList();
                var b = i >= 0 && i < l.Count && l[i].enabledInHierarchy ? l[i] : NavManette.SousOngletActif(racine);
                if (b == null) return;
                b.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(b);
                b.Focus();
            }).StartingIn(60);
        }

        static string focusFen; static int focusIdx = -1;

        /// <summary>
        /// Garde le focus d'une fenêtre reconstruite après un clic (Fenetre.Refaire) : le bouton appuyé (ou son voisin à la même place)
        /// reprend le focus, au lieu du premier bouton de la fenêtre ; indispensable à la manette (pas +/−, réponses).
        /// </summary>
        public static void FocusMemo(VisualElement box, string cle, Button defaut = null)
        {
            if (focusFen != cle) { focusFen = cle; focusIdx = -1; }
            box.RegisterCallback<FocusInEvent>(e =>
            {
                if (e.target is Button b) focusIdx = box.Query<Button>().ToList().IndexOf(b);
            }, TrickleDown.TrickleDown);
            int i = focusIdx;
            box.schedule.Execute(() =>
            {
                var l = box.Query<Button>().ToList();
                var b = i >= 0 && i < l.Count && l[i].enabledInHierarchy ? l[i] : defaut;
                b?.Focus();
            }).StartingIn(80);
        }

        /// <summary>Ouvre un onglet de la Régie sur une vue donnée (Messages → écrans du lot C).</summary>
        public static void Aller(string onglet, Action vue = null) { vue?.Invoke(); Regie.Ouvrir(onglet); }
    }

    /// <summary>
    /// Fourchette de potentiel en étoiles, dessinée : étoiles sûres pleines, étoiles possibles en contour doré, le reste éteint.
    /// Lisible sans la couleur (plein / contour / vide) ; une estimation exacte n'a pas de contour.
    /// </summary>
    public sealed class EtoilesFourchette : VisualElement
    {
        readonly double mn, mx; readonly float t;

        public EtoilesFourchette(EstimationPotentiel e, float taille = 16)
        {
            mn = e?.EtoilesMin ?? 0; mx = e?.EtoilesMax ?? 0; t = taille;
            style.width = 5 * (taille + 2); style.height = taille; style.flexShrink = 0;
            pickingMode = PickingMode.Ignore;
            tooltip = LotC.Etoiles(e);
            generateVisualContent += Dessiner;
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var p = mgc.painter2D; var or = new Color32(0xff, 0xc5, 0x3d, 0xff);
            for (int i = 0; i < 5; i++)
            {
                var c = new Vector2(i * (t + 2) + t / 2, t / 2);
                double plein = Math.Max(0, Math.Min(1, mn - i)), possible = Math.Max(0, Math.Min(1, mx - i));
                Etoile(p, c, t);
                p.fillColor = new Color(1, 1, 1, .12f); p.Fill();
                if (possible > 0)
                {
                    // contour doré : potentiel possible mais pas sûr
                    Etoile(p, c, t); p.strokeColor = Dessin.A(or, .9f); p.lineWidth = 1.4f; p.Stroke();
                }
                if (plein > 0)
                {
                    // demi-étoile : on remplit la moitié gauche (triangle de découpe approximé par une étoile réduite en largeur)
                    Etoile(p, c, t, plein >= 1 ? 1f : .5f); p.fillColor = or; p.Fill();
                }
            }
        }

        static void Etoile(Painter2D p, Vector2 c, float t, float part = 1f)
        {
            p.BeginPath();
            for (int k = 0; k < 10; k++)
            {
                float a = -Mathf.PI / 2 + k * Mathf.PI / 5, rr = k % 2 == 0 ? t / 2 : t * .21f;
                var v = new Vector2(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr);
                if (part < 1f && v.x > 0) v.x = 0; // moitié gauche seulement
                v += c;
                if (k == 0) p.MoveTo(v); else p.LineTo(v);
            }
            p.ClosePath();
        }
    }

    /// <summary>
    /// Courbe simple (réputation du manager, base de fans) : ligne et aire légère, point à la dernière valeur, valeurs haute et basse
    /// en texte à gauche. Hauteur fixe, largeur celle de la carte : le dessin suit la taille réelle de l'élément (GeometryChangedEvent),
    /// jamais une taille supposée, et ne sort pas de son cadre. Échelle : au moins ecartMin (part de la valeur haute) entre le bas et
    /// le haut, pour qu'une variation de 0,3 % ne ressemble pas à une envolée. Pas d'animation.
    /// </summary>
    public sealed class CourbeLotC : VisualElement
    {
        readonly IList<double> v; readonly Color c; readonly double bas, haut;
        const float G = 52; // marge gauche des graduations

        public CourbeLotC(IList<double> valeurs, Color couleur, float largeur, float hauteur, double? min = null, double? max = null, double ecartMin = 0, Func<double, string> graduation = null)
        {
            v = valeurs ?? new List<double>(); c = couleur;
            bas = min ?? (v.Count > 0 ? v.Min() : 0); haut = max ?? (v.Count > 0 ? v.Max() : 1);
            // échelle minimale : on élargit autour des valeurs (sans descendre sous zéro)
            double ecart = Math.Abs(haut) * ecartMin;
            if (haut - bas < ecart) { double m = (haut + bas) / 2; bas = Math.Max(min ?? 0, m - ecart / 2); haut = bas + ecart; }
            if (haut - bas < 1e-6) { haut = bas + 1; }
            AddToClassList("lc-courbe");
            // hauteur fixe ; pas de flex-grow : dans une carte (colonne), il ferait grandir la courbe en hauteur, hors de la carte
            style.height = hauteur; style.minHeight = hauteur; style.flexShrink = 0; style.flexGrow = 0; style.overflow = Overflow.Hidden;
            if (largeur > 0) style.width = largeur; else style.alignSelf = Align.Stretch;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Dessiner;
            RegisterCallback<GeometryChangedEvent>(_ => MarkDirtyRepaint());
            if (graduation != null)
                foreach (var (val, haut0) in new[] { (haut, true), (bas, false) })
                {
                    var l = new Label(Langue.Affiche(graduation(val))) { pickingMode = PickingMode.Ignore };
                    l.AddToClassList("tiny"); l.style.position = Position.Absolute; l.style.left = 0; l.style.width = G - 8; l.style.unityTextAlign = TextAnchor.MiddleRight;
                    if (haut0) l.style.top = 0; else l.style.bottom = 0;
                    Add(l);
                }
            gauche = graduation != null ? G : 0;
            // un seul point (ou des points tous égaux, pris la même semaine) : un point seul et un mot, pas une ligne plate sur toute la largeur
            seul = v.Count < 2 || v.All(x => Math.Abs(x - v[0]) < 1e-9);
            if (seul && v.Count > 0)
            {
                var m = new Label(Ui.T("u.courbe.peu")) { pickingMode = PickingMode.Ignore };
                m.AddToClassList("tiny"); m.AddToClassList("lc-courbe-peu");
                m.style.position = Position.Absolute; m.style.left = gauche + 12; m.style.right = 12; m.style.bottom = 8; m.style.unityTextAlign = TextAnchor.MiddleCenter;
                Add(m);
            }
        }

        readonly float gauche;
        readonly bool seul;

        void Dessiner(MeshGenerationContext mgc)
        {
            // taille réelle de l'élément (layout), en coordonnées locales
            float w = layout.width, hgt = layout.height;
            if (float.IsNaN(w) || float.IsNaN(hgt) || w < gauche + 16 || hgt < 16) return;
            var r = new Rect(gauche, 0, w - gauche, hgt);
            var p = mgc.painter2D;
            // lignes de repère
            p.strokeColor = new Color(1, 1, 1, .06f); p.lineWidth = 1;
            for (int i = 0; i <= 4; i++) { float y = r.y + 6 + (r.height - 12) * i / 4f; p.BeginPath(); p.MoveTo(new Vector2(r.x, y)); p.LineTo(new Vector2(r.xMax, y)); p.Stroke(); }
            if (v.Count == 0) return;
            if (seul)
            {
                float f0 = Mathf.Clamp01((float)((v[v.Count - 1] - bas) / (haut - bas)));
                var q = new Vector2(r.x + r.width / 2, r.y + 6 + (r.height - 12) * (1 - f0));
                p.fillColor = Dessin.A(c, .25f); p.BeginPath(); p.Arc(q, 9, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
                p.fillColor = c; p.BeginPath(); p.Arc(q, 4.5f, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
                return;
            }
            Vector2 Pt(int i)
            {
                float f = Mathf.Clamp01((float)((v[i] - bas) / (haut - bas)));
                return new Vector2(r.x + 6 + (r.width - 12) * (v.Count == 1 ? .5f : i / (float)(v.Count - 1)), r.y + 6 + (r.height - 12) * (1 - f));
            }
            // aire
            p.fillColor = Dessin.A(c, .12f);
            p.BeginPath(); p.MoveTo(new Vector2(Pt(0).x, r.yMax - 6)); for (int i = 0; i < v.Count; i++) p.LineTo(Pt(i)); p.LineTo(new Vector2(Pt(v.Count - 1).x, r.yMax - 6)); p.ClosePath(); p.Fill();
            // ligne
            p.strokeColor = c; p.lineWidth = 2.5f; p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round;
            p.BeginPath(); p.MoveTo(Pt(0)); for (int i = 1; i < v.Count; i++) p.LineTo(Pt(i)); p.Stroke();
            p.fillColor = c;
            p.BeginPath(); p.Arc(Pt(v.Count - 1), 4, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
        }
    }

    /// <summary>
    /// Logo d'une marque inventée (P20) : passe AAA 3, logo généré à partir du nom de la marque (Logo : rond, hexagone, losange,
    /// carré arrondi ou badge, avec son motif) à la couleur de sa catégorie, et son monogramme (une ou deux initiales).
    /// </summary>
    public sealed class LogoMarque : VisualElement
    {
        static readonly Dictionary<string, string> CAT = new Dictionary<string, string>
        {
            ["boisson"] = "#2c8a5a", ["peripherique"] = "#3a4fb8", ["banque"] = "#1f6a8a", ["telecom"] = "#7a3fb0", ["auto"] = "#a8432f",
            ["mode"] = "#b03f78", ["alimentation"] = "#b07a2c", ["assurance"] = "#3f7d8f", ["ligue"] = "#3a4660",
        };
        readonly Color c0, c1; readonly Logo.Forme forme; readonly Logo.Motif motif;

        public LogoMarque(string marque, string cat, float taille)
        {
            AddToClassList("lc-marque"); AddToClassList("c-" + (cat ?? "x")); AddToClassList("logo-gen");
            style.width = taille; style.height = taille; style.flexShrink = 0;
            c0 = Dessin.Couleur(CAT.TryGetValue(cat ?? "", out var h) ? h : "#3a4660", Dessin.Bleu);
            uint g = Logo.Graine(marque ?? "?");
            // seconde couleur : un ton clair ou sombre de la catégorie, tiré de la graine (deux marques d'une même catégorie diffèrent)
            c1 = g % 2 == 0 ? Color.Lerp(c0, Color.white, .5f) : Color.Lerp(c0, Color.black, .45f);
            (forme, motif) = Logo.Tirer(g, false);
            if (cat == "ligue") { forme = Logo.Forme.Hexagone; motif = Logo.Motif.Etoile; }
            generateVisualContent += Dessiner;
            var m = (marque ?? "?").Split(' ').Where(x => x.Length > 0 && char.IsUpper(x[0])).Select(x => x[0]).Take(2).ToArray();
            var (dy, k) = Logo.Place(forme);
            var l = new Label(m.Length > 0 ? new string(m) : "?") { pickingMode = PickingMode.Ignore };
            l.AddToClassList("lc-marque-t"); Logo.Monogramme(l);
            l.style.position = Position.Absolute; l.style.left = 0; l.style.right = 0; l.style.top = taille * (.15f + dy); l.style.bottom = taille * (.15f - dy);
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            l.style.fontSize = Mathf.Max(9, taille * k * (m.Length > 1 ? .3f : .38f)); Add(l);
            pickingMode = PickingMode.Ignore; tooltip = marque;
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = new Rect(0, 0, layout.width, layout.height); if (float.IsNaN(r.width)) return;
            Logo.Dessiner(mgc.painter2D, r, forme, motif, c0, c1);
        }
    }
}
