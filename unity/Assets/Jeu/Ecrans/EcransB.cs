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
    /// Passe interface 6 (écrans d'équipe et de mercato : Garage, fiche joueur, Tactique, Entraînement, Staff, Recrutement,
    /// négociation) : petits composants qui manquaient au système de design commun (Composants.cs), styles dans Theme/EcransB.uss.
    ///   Eb.Noter(C) / Eb.Serie(C, id, "o")   relevé hebdomadaire par joueur (note, moral, fraîcheur, valeur), pour les tendances
    ///   Eb.Tendance(parent, serie)          sparkline, ou un tiret expliqué en infobulle tant qu'il n'y a qu'un relevé
    ///   Eb.FormeEquipe(parent, C)           5 pastilles V/D des dernières séries du club
    ///   Eb.Montant(parent, eur)             un seul format abrégé (« 25 k€ »), la valeur exacte en infobulle
    ///   Eb.EnTete(...)                      en-tête de tableau triable (flèche ▲▼ sur la colonne active)
    ///   Eb.Jauge(parent, v, max, seuil)     jauge épaisse avec repère de seuil
    ///   Eb.Empilee(parent, segments)        barre empilée (apports d'une activité)
    ///   Eb.Progression(parent, n, m)        barre de progression vers un palier, avec « 2/5 »
    ///   new Silhouette(taille)              poste vacant (gris, sans visage)
    /// Rien ici ne touche à la simulation : le relevé est de l'affichage, gardé dans Partie.Autres (« eb.suivi »).
    /// </summary>
    public static class Eb
    {
        /* ---------- relevé hebdomadaire par joueur ---------- */

        const string CLE = "eb.suivi";
        const int RELEVES = 8;

        /// <summary>
        /// Note la semaine en cours pour chaque joueur de votre effectif : note (o), moral (m), fraîcheur (f), valeur (v).
        /// Une ligne par semaine (la même semaine est remplacée), 8 semaines au plus ; les joueurs partis sont retirés.
        /// </summary>
        public static void Noter(Carriere C)
        {
            var S = C?.S; var u = C?.U(); if (S == null || u == null) return;
            var o = S.Autres.Get(CLE) as JsonObjet;
            if (o == null) { o = new JsonObjet(); S.Autres[CLE] = o; }
            int cle = S.Season * 100 + S.Week;
            var w = Liste(o, "w");
            bool meme = w.Count > 0 && (int)w[w.Count - 1] == cle;
            if (!meme) { w.Add(cle); Ecrire(o, "w", w); }
            var ids = new HashSet<string>();
            foreach (var id in u.Roster)
            {
                var p = C.Pl(id); if (p == null) continue;
                ids.Add(id);
                Ajouter(o, id + ".o", MoteurMatch.Ovr(p, u.RoleDe(id)), meme);
                Ajouter(o, id + ".m", Math.Round(p.Mor), meme);
                Ajouter(o, id + ".f", Math.Round(100 - p.Fat), meme);
                Ajouter(o, id + ".v", Math.Round(Carriere.Value(p)), meme);
            }
            foreach (var k in o.Cles.ToList())
            {
                int i = k.LastIndexOf('.');
                if (k != "w" && i > 0 && !ids.Contains(k.Substring(0, i))) o.Retirer(k);
            }
        }

        static void Ajouter(JsonObjet o, string k, double v, bool remplacer)
        {
            var l = Liste(o, k);
            if (remplacer && l.Count > 0) l[l.Count - 1] = v; else l.Add(v);
            Ecrire(o, k, l);
        }

        static List<double> Liste(JsonObjet o, string k)
        {
            var l = new List<double>();
            if (o?.Get(k) is JsonTableau t) foreach (var n in t.Elements) if (n is JsonNombre x) l.Add(x.V);
            return l;
        }

        static void Ecrire(JsonObjet o, string k, List<double> l)
        {
            var t = new JsonTableau();
            foreach (var v in l.Skip(Math.Max(0, l.Count - RELEVES))) t.Add(JsonNoeud.De(v));
            o[k] = t;
        }

        /// <summary>Série relevée d'un joueur (o : note, m : moral, f : fraîcheur, v : valeur), la plus ancienne d'abord.
        /// Le moral reprend aussi le relevé du Bureau (« pouls ») s'il est plus long.</summary>
        public static List<double> Serie(Carriere C, string pid, string k)
        {
            var l = Liste(C?.S?.Autres.Get(CLE) as JsonObjet, pid + "." + k);
            if (k == "m")
            {
                var b = Liste(C?.S?.Autres.Get("pouls") as JsonObjet, "j." + pid);
                if (b.Count > l.Count) l = b;
            }
            return l;
        }

        /// <summary>Écart entre les deux derniers relevés (null s'il n'y en a qu'un).</summary>
        public static double? Ecart(List<double> s) => s != null && s.Count >= 2 ? s[s.Count - 1] - s[s.Count - 2] : (double?)null;

        /// <summary>Écart depuis le premier relevé (null s'il n'y en a qu'un).</summary>
        public static double? Depuis(List<double> s) => s != null && s.Count >= 2 ? s[s.Count - 1] - s[0] : (double?)null;

        /// <summary>Sparkline de la série, ou un tiret gris qui dit en infobulle pourquoi il n'y a pas encore de tendance.</summary>
        public static VisualElement Tendance(VisualElement parent, List<double> serie, bool hausseBonne = true, float largeur = 48, float hauteur = 16)
        {
            VisualElement e;
            if (serie != null && serie.Count >= 2) { e = new Sparkline(serie, largeur, hauteur, hausseBonne); e.tooltip = T("u.eb.tendance", ("n", serie.Count)); e.pickingMode = PickingMode.Position; }
            else
            {
                var l = new Label("—"); l.AddToClassList("eb-tend-vide"); l.style.width = largeur;
                l.tooltip = T("u.eb.tendance.vide"); e = l;
            }
            parent?.Add(e);
            return e;
        }

        /* ---------- forme du club ---------- */

        /// <summary>5 dernières séries du club en pastilles V/D (la plus récente à droite) ; état vide expliqué sinon.</summary>
        public static VisualElement FormeEquipe(VisualElement parent, Carriere C, int n = 5)
        {
            var e = El("ligne", "eb-forme");
            var f = C?.S?.Form;
            if (f == null || f.Count == 0)
            {
                var l = L(e, T("u.eb.forme.vide"), "t-legende"); l.AddToClassList("eb-forme-vide");
            }
            else
            {
                foreach (var r in f.Take(n).Reverse())
                {
                    var p = L(e, r == "V" ? T("u.eb.v") : T("u.eb.d"), "eb-fp", r == "V" ? "eb-fp-v" : "eb-fp-d");
                    p.tooltip = r == "V" ? T("u.eb.victoire") : T("u.eb.defaite");
                }
            }
            parent?.Add(e);
            return e;
        }

        /* ---------- montants ---------- */

        /// <summary>Montant au format abrégé unique (« 25 k€ »), valeur exacte (« 25 000 € ») en infobulle.</summary>
        public static Label Montant(VisualElement parent, double eur, params string[] classes)
        {
            var l = L(Composants.Tab(Carriere.Keur(eur)), classes);
            l.AddToClassList("t-num"); l.enableRichText = true;
            l.tooltip = Carriere.Eur(eur);
            parent?.Add(l);
            return l;
        }

        /// <summary>Sépare un montant abrégé en valeur et unité pour un KPI : « 83 k€ » → (« 83 », « k€ »).</summary>
        public static (string v, string u) Unite(string montant)
        {
            if (string.IsNullOrEmpty(montant)) return ("—", null);
            // Carriere.Keur sépare le chiffre et l'unité par une espace insécable (jury 16 : « 2,4 k€ {s}/mois » quand on ne cherchait que ' ')
            int i = montant.LastIndexOfAny(new[] { ' ', '\u00A0', '\u202F' });
            return i > 0 ? (montant.Substring(0, i), montant.Substring(i + 1)) : (montant, null);
        }

        /* ---------- tableau triable ---------- */

        /// <summary>Colonne d'un tableau : libellé, largeur (0 = souple), clé de tri (null = non triable), alignement à droite.</summary>
        public struct Colonne
        {
            public string Nom, Tri; public float L; public bool Droite, Bulle;
            public Colonne(string nom, float l, string tri = null, bool droite = false) { Nom = nom; L = l; Tri = tri; Droite = droite; Bulle = false; }
        }

        /// <summary>En-tête de tableau : colonnes triables au clic (flèche ▲▼ sur la colonne active, focusables au clavier).</summary>
        public static VisualElement EnTete(VisualElement parent, IList<Colonne> cols, string tri, bool desc, Action<string> trier, params string[] classes)
        {
            var en = El(parent, "eb-th");
            foreach (var c in classes) en.AddToClassList(c);
            foreach (var c in cols)
            {
                VisualElement cell;
                if (c.Tri != null && trier != null)
                {
                    var k = c.Tri;
                    // jury 15 (n° 13) : la flèche de tri d'une colonne de chiffres se place AVANT le titre : le mot finit au bord droit
                    // des chiffres (« ▼ Moral » au-dessus de « 59 »), au lieu d'être repoussé à gauche par la flèche
                    string fl = tri == k ? (desc ? "▼" : "▲") : null;
                    // passe 18 (jury 17, n° 1 et 10 : « Nive… » au Garage liste) : titre et flèche sont deux étiquettes ; le titre ne se
                    // rogne jamais (pas d'ellipse), la flèche a sa propre place et le titre d'une colonne de chiffres peut déborder
                    // un peu vers la colonne voisine plutôt que d'être coupé (Composants.uss, .eb-th-tri)
                    var b = B(en, "", () => trier(k), "eb-th-b", "eb-th-tri");
                    if (fl != null && c.Droite) L(b, fl, "eb-th-fl").pickingMode = PickingMode.Ignore;
                    L(b, c.Nom, "eb-th-n").pickingMode = PickingMode.Ignore;
                    if (fl != null && !c.Droite) L(b, fl, "eb-th-fl", "eb-th-fl-d").pickingMode = PickingMode.Ignore;
                    if (tri == k) b.AddToClassList("on");
                    b.tooltip = T("u.eb.trier", ("c", c.Nom));
                    cell = b;
                }
                else cell = L(en, c.Nom, "eb-th-l");
                if (c.Droite) cell.AddToClassList("eb-droite");
                cell.style.marginLeft = 0; cell.style.marginRight = 0; // jury 17 (n° 9) : aucune marge de bouton ne décale l'en-tête de sa colonne
                if (c.L <= 0) { cell.style.flexGrow = 1; cell.style.flexShrink = 1; cell.style.flexBasis = 0; }
                else { cell.style.width = c.L; cell.style.flexShrink = 0; }
            }
            return en;
        }

        /// <summary>
        /// Jury 17 (n° 1) : « Nive… » : l'en-tête trié perdait sa fin derrière la flèche. Largeur d'une colonne fixe qui garde TOUJOURS
        /// la place de la flèche de tri (« ▼ » + espace) et du texte entier (estimation large de la police des en-têtes, --t-legende
        /// 17 px : 9,5 px par lettre), quelle que soit la langue ; jamais moins que la largeur voulue.
        /// </summary>
        public static float LargeurCol(string nom, float voulue, bool triable = true, float retrait = 4)
        {
            float t = (nom?.Length ?? 0) * 9.5f + (triable ? 24 : 0) + 4 + retrait;
            return Mathf.Max(voulue, Mathf.Ceil(t));
        }

        /// <summary>Cellule de largeur fixe d'une ligne de tableau (alignée à droite pour les chiffres).</summary>
        public static VisualElement Cellule(VisualElement ligne, float l, bool droite = false)
        {
            var c = El(ligne, "eb-td"); c.style.width = l; c.style.flexShrink = 0;
            if (droite) { c.AddToClassList("eb-droite"); c.style.justifyContent = Justify.FlexEnd; } // chiffre collé au bord droit (jury 17, n° 9)
            return c;
        }

        /* ---------- jauges ---------- */

        /// <summary>Jauge épaisse (0 à max) avec un repère vertical au seuil (fatigue critique, demande du club…) et sa légende.</summary>
        public static VisualElement Jauge(VisualElement parent, double v, double max, Color col, double? seuil = null, string seuilTexte = null)
        {
            var z = El(parent, "eb-jauge");
            var i = El(z, "eb-jauge-i");
            float p = Mathf.Clamp01((float)(max > 0 ? v / max : 0)) * 100;
            Remplir(i, p); i.style.backgroundColor = col; // passe 21 : se remplit à l'entrée
            if (seuil != null && max > 0)
            {
                var s = El(z, "eb-jauge-s");
                s.style.left = Length.Percent(Mathf.Clamp01((float)(seuil.Value / max)) * 100);
                if (seuilTexte != null) { s.tooltip = seuilTexte; s.pickingMode = PickingMode.Position; }
            }
            return z;
        }

        /// <summary>Barre empilée : un segment par apport (valeur, couleur, nom), largeur proportionnelle à <paramref name="max"/>.</summary>
        public static VisualElement Empilee(VisualElement parent, IList<(double v, Color c, string nom)> segs, double max)
        {
            var z = El(parent, "eb-empile");
            var tip = new List<string>();
            foreach (var (v, c, nom) in segs)
            {
                if (v <= 0) continue;
                var s = El(z, "eb-empile-s");
                Remplir(s, Mathf.Clamp01((float)(max > 0 ? v / max : 0)) * 100); s.style.backgroundColor = c;
                tip.Add(nom + " " + Math.Round(v * 100) + " %");
            }
            z.tooltip = tip.Count > 0 ? string.Join(" · ", tip) : T("u.eb.trn.rien");
            return z;
        }

        /// <summary>Progression vers le dernier palier : barre continue et « n/m » à droite.</summary>
        public static VisualElement Progression(VisualElement parent, int n, int m, string bulle = null)
        {
            var z = El(parent, "ligne", "eb-prog");
            var piste = El(z, "eb-prog-p");
            var i = El(piste, "eb-prog-i"); Remplir(i, m > 0 ? 100f * Mathf.Clamp(n, 0, m) / m : 0);
            L(z, Composants.Tab(n + "/" + m), "eb-prog-t", "t-num");
            if (bulle != null) z.tooltip = bulle;
            return z;
        }

        /// <summary>Petit badge « ! » ou mot coloré dans une cellule (fatigue critique, contrat qui finit…), toujours avec une forme.</summary>
        public static Label Alerte(VisualElement parent, string texte, string classe, string bulle = null)
        {
            var l = L(parent, texte, "tag", classe); if (bulle != null) l.tooltip = bulle;
            return l;
        }

        /// <summary>Rang d'une valeur dans une liste (1 = la plus haute).</summary>
        public static int Rang(IEnumerable<double> tous, double v) => 1 + tous.Count(x => x > v);

        /// <summary>« 2e/4 » (anglais : « 2nd/4 »).</summary>
        public static string RangTexte(int r, int n, bool exAequo = false) => T(exAequo ? "u.eb.rang.eg" : "u.eb.rang", ("r", r), ("n", n));

        /// <summary>Jury 10 : « 1er/4 » pour une note à égalité avec un autre jeune : vrai quand la valeur est partagée.</summary>
        public static bool ExAequo(IEnumerable<double> tous, double v) => tous.Count(x => Math.Abs(x - v) < 1e-9) > 1;

        /// <summary>Rang écrit, égalités comprises (« 1er ex æquo/4 »).</summary>
        public static string RangDe(IEnumerable<double> tous, double v)
        {
            var l = tous.ToList();
            return RangTexte(Rang(l, v), l.Count, ExAequo(l, v));
        }

        /* ---------- boutons (passe 7 : un bouton ne passe jamais à la ligne) ---------- */

        /// <summary>Bouton qui garde son texte sur une ligne : largeur = texte, jamais écrasé par ses voisins.</summary>
        public static T Fixe<T>(T b) where T : VisualElement
        {
            if (b == null) return null;
            b.AddToClassList("eb-b"); b.style.flexShrink = 0; b.style.whiteSpace = WhiteSpace.NoWrap;
            return b;
        }

        /// <summary>
        /// Composants.Desactiver, puis le texte du bouton passe dans un Label enfant : un bouton qui a un enfant (le cadenas)
        /// ne se mesure plus sur son propre texte, qui se cassait lettre par lettre (« Pr / om / vo / ir », jury 6, académie).
        /// Sans effet si le texte est déjà dans un enfant.
        /// </summary>
        public static Button Off(Button b, string raison)
        {
            if (b == null) return null;
            bool texte = !string.IsNullOrEmpty(b.text);
            Composants.Desactiver(b, raison);
            if (!texte) return b; // bouton-carte (titre et description en enfants) : il garde ses retours à la ligne
            if (!string.IsNullOrEmpty(b.text) && b.childCount > 0)
            {
                var l = new Label(b.text) { pickingMode = PickingMode.Ignore };
                l.AddToClassList("eb-b-t");
                b.text = ""; b.Add(l);
            }
            return Fixe(b);
        }

        /// <summary>KPI inconnu (jury 6) : un cadenas à la place du « — », la phrase de seuil reste dessous.</summary>
        public static VisualElement Verrou(VisualElement kpi)
        {
            var v = kpi?.Q<Label>(className: "ds-kpi-v"); if (v == null) return kpi;
            v.style.display = DisplayStyle.None;
            var ic = new Icone("cadenas", 24); ic.AddToClassList("eb-verrou"); v.parent.Insert(0, ic);
            kpi.AddToClassList("eb-kpi-verrou");
            return kpi;
        }

        /* ---------- passe 8 (jury 7) ---------- */

        /// <summary>
        /// Tiroir de fiche à droite (fiche joueur, jeune de l'académie) : posé SOUS la barre de navigation (jury 7 : il coupait
        /// « SOCIAL » et le bouton Profil), voile plus sombre sur l'écran du dessous, fondu en bas de sa zone qui défile.
        /// </summary>
        public static void Tiroir(VisualElement box)
        {
            var v = box?.parent; if (v == null) return;
            v.AddToClassList("fen-droite"); v.AddToClassList("eb-tiroir");
            box.AddToClassList("eb-tiroir-box");
            v.RegisterCallback<GeometryChangedEvent>(_ => SousNav(v));
            // jury 10 (transversal 3) : ombre portée de 24 px à 40 % sur le bord gauche du tiroir (UI Toolkit n'a pas de box-shadow :
            // un dégradé dessiné, frère de la boîte, recalé sur elle à chaque changement de géométrie)
            var ombre = new VisualElement { pickingMode = PickingMode.Ignore };
            ombre.AddToClassList("eb-tiroir-ombre");
            ombre.style.position = Position.Absolute; ombre.style.width = OMBRE;
            ombre.generateVisualContent += m =>
            {
                var r = ombre.contentRect; if (r.width <= 0 || r.height <= 0) return;
                Dessin.Degrade(m, r, Color.clear, new Color(0, 0, 0, .40f), new Color(0, 0, 0, .40f), Color.clear);
            };
            v.Insert(0, ombre);
            // jury 11 (transversal 43) : « aucun voile sur la zone recouverte » : le voile commun (0,62 en espace linéaire, ≈ 35 %
            // perçu) passait inaperçu ; un second voile plein cadre l'amène vers 50 % perçus, le tiroir reste seul en pleine lumière
            var assombri = new VisualElement { pickingMode = PickingMode.Ignore };
            assombri.AddToClassList("eb-tiroir-voile");
            v.Insert(0, assombri);
            box.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                var l = box.layout; if (float.IsNaN(l.x) || l.height <= 0) return;
                ombre.style.left = l.x - OMBRE; ombre.style.top = l.y; ombre.style.height = l.height;
                ombre.MarkDirtyRepaint();
            });
            box.schedule.Execute(() => FonduDefilement.Poser(box)).StartingIn(0);
        }

        const float OMBRE = 24;

        static void SousNav(VisualElement v)
        {
            var ent = v.panel?.visualTree?.Query(className: "entete").Where(e => e.resolvedStyle.display != DisplayStyle.None && e.worldBound.height > 0).First();
            if (ent == null) return;
            float y = ent.worldBound.yMax - v.worldBound.y;
            if (float.IsNaN(y) || y < 0 || y > v.worldBound.height * .5f) return;
            if (Math.Abs(v.resolvedStyle.paddingTop - y) > .5f) v.style.paddingTop = y;
        }

        /// <summary>
        /// Fenêtre centrée (négociation, jury 8) : le voile garde la barre de navigation hors de la zone où la fenêtre se centre ;
        /// elle ne chevauche plus les libellés « ÉQUIPE · MERCATO ». Le voile, lui, couvre toujours toute la page.
        /// </summary>
        public static void SousNavCentre(VisualElement box)
        {
            var v = box?.parent; if (v == null) return;
            v.RegisterCallback<GeometryChangedEvent>(_ => SousNav(v));
        }

        /// <summary>Forme récente en mots ; « pas encore de match » tant que ni le club ni le joueur n'ont joué (jury 7 : « Forme correcte » sans match).</summary>
        public static string FormeTexte(Carriere C, Joueur p)
        {
            bool rien = (C?.S?.Form == null || C.S.Form.Count == 0) && (p?.Ss == null || p.Ss.Gp == 0);
            return rien ? T("u.eb.forme.aucun") : T(Personnalites.FormeCle(C.FormeRecente(p.Id)));
        }

        /// <summary>Jauge de 5 crans (8 px de haut) pour une valeur de 0 à 100 (connaissance) : lisible d'un coup d'œil, même vide.</summary>
        public static VisualElement Crans5(VisualElement parent, double v)
        {
            var z = El(parent, "ligne", "eb-crans5");
            int n = v <= 0 ? 0 : Math.Max(1, (int)Math.Round(Math.Min(100, v) / 20));
            for (int i = 0; i < 5; i++) El(z, "eb-cran5", i < n ? "on" : "off");
            return z;
        }

        /// <summary>Nom d'attribut court pour les colonnes étroites (« Méca. avancées »), le nom complet en infobulle.</summary>
        public static Label NomAttr(VisualElement parent, int a, params string[] classes)
        {
            string k = Attr.Cles[a], plein = T("u.attr." + k);
            var l = L(parent, Langue.Existe("u.eb.attr.court." + k) ? T("u.eb.attr.court." + k) : plein, classes);
            l.tooltip = plein;
            return l;
        }

        /* ---------- passe 25 (jury 24) : une ligne, jamais d'ellipse, forme courte quand la place manque ---------- */

        /// <summary>Largeur naturelle d'un texte dans un libellé (retrait et bordure compris), mesurée sans tenir compte de sa boîte actuelle.</summary>
        public static float LargeurTexte(TextElement l, string texte)
        {
            if (l == null || string.IsNullOrEmpty(texte)) return 0;
            float t = l.MeasureTextSize(texte, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x;
            if (float.IsNaN(t)) return 0;
            var r = l.resolvedStyle;
            return t + r.paddingLeft + r.paddingRight + r.borderLeftWidth + r.borderRightWidth + 1;
        }

        /// <summary>
        /// Le libellé prend la première de ses <paramref name="formes"/> (de la plus longue à la plus courte) qui tient dans la place
        /// donnée par <paramref name="dispo"/> (par défaut : sa propre largeur, pour un libellé étiré par flex-grow) ; la forme la plus
        /// longue reste en infobulle. Recalculé à chaque changement de taille du libellé et de son parent ; la mesure porte toujours
        /// sur le texte de chaque forme, jamais sur la boîte actuelle : pas d'oscillation. Classe « eb-court » quand une forme courte est prise, « eb-min » quand c'est la plus courte (sigle).
        /// </summary>
        public static Label FormeAjustee(Label l, Func<float> dispo, params string[] formes)
        {
            if (l == null || formes == null || formes.Length == 0) return l;
            var fs = formes.Where(f => !string.IsNullOrEmpty(f)).Distinct().ToArray();
            if (fs.Length == 0) return l;
            l.text = fs[0];
            if (string.IsNullOrEmpty(l.tooltip)) l.tooltip = fs[0];
            l.style.whiteSpace = WhiteSpace.NoWrap;
            l.style.textOverflow = TextOverflow.Clip;
            void Choisir()
            {
                if (l.panel == null) return;
                float d = dispo != null ? dispo() : (float.IsNaN(l.layout.width) ? 0 : l.layout.width);
                if (float.IsNaN(d) || d <= 0) return;
                int i = 0;
                while (i < fs.Length - 1 && LargeurTexte(l, fs[i]) > d) i++;
                if (l.text != fs[i]) l.text = fs[i];
                l.EnableInClassList("eb-court", i > 0);
                l.EnableInClassList("eb-min", i > 0 && i == fs.Length - 1);
            }
            l.RegisterCallback<GeometryChangedEvent>(_ => Choisir());
            VisualElement suivi = null;
            l.RegisterCallback<AttachToPanelEvent>(_ =>
            {
                var p = l.hierarchy.parent;
                if (p != null && p != suivi) { suivi = p; p.RegisterCallback<GeometryChangedEvent>(_ => Choisir()); }
                l.schedule.Execute(Choisir).StartingIn(0);
            });
            return l;
        }

        /// <summary>Place laissée à <paramref name="l"/> dans son parent en rangée : largeur intérieure du parent moins les autres enfants visibles.</summary>
        public static float PlaceDansRangee(VisualElement l)
        {
            var p = l?.hierarchy.parent; if (p == null) return 0;
            float w = p.contentRect.width; if (float.IsNaN(w)) return 0;
            if (p.resolvedStyle.flexDirection == FlexDirection.Column || p.resolvedStyle.flexDirection == FlexDirection.ColumnReverse)
                return w - l.resolvedStyle.marginLeft - l.resolvedStyle.marginRight;
            foreach (var c in p.Children())
            {
                if (c == l || c.resolvedStyle.display == DisplayStyle.None || float.IsNaN(c.layout.width)) continue;
                if (c.resolvedStyle.position == Position.Absolute) continue;
                w -= c.layout.width + c.resolvedStyle.marginLeft + c.resolvedStyle.marginRight;
            }
            return w - l.resolvedStyle.marginLeft - l.resolvedStyle.marginRight;
        }

        /// <summary>Nom court lisible d'un rôle (« Ancre », « Électron ») ; le nom entier s'il n'a pas de forme courte.</summary>
        public static string RoleCourt(string r) => Langue.Existe("u.eb.role.court." + r) ? T("u.eb.role.court." + r) : Regie.Role(r);

        /// <summary>
        /// Jury 24 (n° 1) : pastille de rôle sur UNE ligne, largeur auto : le nom entier (« Ancre défensive ») s'il tient dans sa rangée,
        /// puis le nom court lisible (« Ancre », « Électron » : jury 25, sigle cryptique), et seulement en dernier recours le sigle (« AN »),
        /// toujours avec le nom complet en infobulle. Plus jamais de pastille sur deux lignes qui désaligne les cartes.
        /// </summary>
        public static Label PastilleRole(VisualElement parent, string r, params string[] classes)
        {
            var l = L(parent, Regie.Role(r), "tag", "r-" + r, "eb-role");
            foreach (var c in classes) l.AddToClassList(c);
            l.tooltip = Regie.Role(r);
            return FormeAjustee(l, () => PlaceDansRangee(l), Regie.Role(r), RoleCourt(r), r);
        }

        /// <summary>
        /// Jury 24 (n° 2) : nom d'attribut qui ne colle jamais à sa note : nom entier, puis court (« Méca. avancées »), puis mini
        /// (« Méca. », « Boost ») selon la place du libellé ; nom complet en infobulle.
        /// </summary>
        public static Label NomAttrAjuste(VisualElement parent, int a, params string[] classes)
        {
            string k = Attr.Cles[a], plein = T("u.attr." + k);
            var l = NomAttr(parent, a, classes);
            string court = Langue.Existe("u.eb.attr.court." + k) ? T("u.eb.attr.court." + k) : null;
            string mini = Langue.Existe("u.eb.attr.mini." + k) ? T("u.eb.attr.mini." + k) : null;
            // libellé étiré (flex-grow, deux colonnes en compact) : sa largeur est la place ; sinon il garde sa largeur naturelle (nom entier)
            return FormeAjustee(l, () => l.resolvedStyle.flexGrow > 0 ? l.layout.width : float.MaxValue, plein, court, mini);
        }

        /* ---------- passe 10 (jury 9) ---------- */

        /// <summary>
        /// Synergie du trio décomposée avec la formule du moteur (MoteurMatch.TrioSyn, qui fait foi pour le total) :
        /// ententes = moyenne des 3 paires × 0,75 ; rôles = +12 / +4 / −10 ; communication = moyenne × 1,1 ; −7 sans ancre ni polyvalent.
        /// Jury 9 : « 55 » à côté de paires à 41, 58 et 51 ; la carte dit maintenant d'où vient chaque point. Affichage seulement.
        /// </summary>
        public struct SynDetail { public int Total, Ententes, Roles, Com, Malus, NbRoles; public double Moyenne, MoyenneAff, ComMoy; public bool Plafond; public List<(string a, string b, double v)> Paires; public List<string> RolesJoues; }

        public static SynDetail Synergie(Carriere C, Equipe u)
        {
            var d = new SynDetail { Paires = new List<(string, string, double)>(), RolesJoues = new List<string>() };
            var ids = u?.Starters; if (ids == null || ids.Count < 3) return d;
            var js = ids.Take(3).Select(id => C.M.Jr(u, id)).ToList(); if (js.Any(x => x == null)) return d;
            double somme = 0;
            foreach (var (a, b) in new[] { (0, 1), (0, 2), (1, 2) })
            {
                double ch = js[a].Chem.TryGetValue(ids[b], out var x) ? x : 15; somme += ch;
                // jury 13 : 41, 58, 51 affichés pour une moyenne de 50,3 : les ententes au dixième, la moyenne écrite = moyenne des
                // valeurs AFFICHÉES (le calcul visible tombe juste) ; le total reste celui du moteur
                d.Paires.Add((js[a].Nom, js[b].Nom, Math.Round(ch, 1)));
            }
            d.Moyenne = somme / 3;
            d.MoyenneAff = Math.Round(d.Paires.Sum(p => p.v) / 3, 1);
            d.RolesJoues = ids.Take(3).Select((id, i) => u.RoleDe(id) ?? js[i].Role).ToList();
            int nd = d.RolesJoues.Distinct().Count(); d.NbRoles = nd;
            d.Total = C.M.TrioSyn(u);
            d.Ententes = (int)Outils.RoundJs(d.MoyenneAff * .75); // sur la moyenne écrite : « 50,3 × 0,75 → 38 » se vérifie à l'œil
            d.Roles = nd == 3 ? 12 : nd == 2 ? 4 : -10;
            d.Malus = !d.RolesJoues.Contains("AN") && !d.RolesJoues.Contains("PO") ? -7 : 0;
            d.ComMoy = js.Average(p => p.A[Attr.Com]);
            int com = (int)Outils.RoundJs(d.ComMoy * 1.1), reste = d.Total - d.Ententes - d.Roles - d.Malus;
            // l'arrondi se reporte sur la communication (les parts font toujours le total affiché) ; au-delà, le total est plafonné (0 à 100)
            if (Math.Abs(reste - com) <= 1) d.Com = reste; else { d.Com = com; d.Plafond = true; }
            return d;
        }

        static string Signe(int v) => v > 0 ? "+" + v : v < 0 ? "−" + (-v) : "0";

        /// <summary>
        /// Passe 11 (jury 10) : UNE présentation de la synergie, la même au Garage et à la Tactique. Le total est celui du moteur
        /// (MoteurMatch.TrioSyn) ; sa décomposition ligne à ligne écrit la pondération (« moyenne des paires 50 × 0,75 → 38 »),
        /// et les paires sont libellées comme des ententes sur 100 (plus de « Moyenne 50 » qui semblait contredire « ententes 38 »).
        /// <paramref name="large"/> : paires et calcul côte à côte (Garage) ; sinon l'un sous l'autre (Tactique).
        /// </summary>
        /// <summary>Largeur sous laquelle ententes et calcul de la synergie passent l'un sous l'autre (min-width USS : paires 260 + marge 20 + calcul 300).</summary>
        public const float SYN_LARGE_MIN = 580;

        public static VisualElement SynergieTrio(VisualElement parent, Carriere C, Equipe u, bool large)
        {
            var d = Synergie(C, u);
            if (d.Paires == null || d.Paires.Count == 0) return null;
            var z = El(parent, "col", "eb-syn-trio"); // côte à côte : classe eb-syn-large (USS), selon la largeur mesurée
            if (large) z.AddToClassList("eb-syn-large");
            // jury 15 (n° 1) : à 1280×720 la colonne du calcul tombait à ~15 px (une lettre par ligne) : côte à côte seulement si la
            // zone a la largeur des deux colonnes à leur largeur minimale (SYN_LARGE_MIN), sinon le calcul passe sous les ententes
            if (large) z.RegisterCallback<GeometryChangedEvent>(e =>
            {
                float w = e.newRect.width; if (float.IsNaN(w) || w <= 0) return;
                bool cote = w >= SYN_LARGE_MIN;
                if (cote != z.ClassListContains("eb-syn-large")) z.EnableInClassList("eb-syn-large", cote);
            });
            // ententes par paire (sur 100)
            var pz = El(z, "col", "eb-syn-pz");
            // passe 22 (jury 21, n° 6 : titre orphelin en bas de page) : chaque titre forme un bloc insécable (ds-pli) avec sa première
            // ligne : le pli propre les garde ensemble au-dessus du pli, ou les repousse ensemble dessous
            var tp = El(pz, "col", "ds-pli", "eb-syn-tete");
            L(tp, T("u.eb.syn.paires2").ToUpperInvariant(), "t-surtitre", "eb-syn-sur");
            bool premiere = true;
            var parNom = new Dictionary<string, Joueur>();
            foreach (var id in u.Starters) { var jp = C.Pl(id); if (jp != null && !parNom.ContainsKey(jp.Nom)) parNom[jp.Nom] = jp; }
            foreach (var (a, b, ch) in d.Paires)
            {
                var pl = El(premiere ? tp : pz, "ligne", "eb-syn-p"); premiere = false;
                var pp = El(pl, "ligne", "eb-syn-pp");
                foreach (var nm in new[] { a, b }) if (parNom.TryGetValue(nm, out var jp)) { var po = new Portrait(jp.Nom, u.Col[0], u.Col[1], 28, jp.Id); po.AddToClassList("eb-syn-po"); pp.Add(po); }
                Composants.Ellipse(L(pl, a + " – " + b, "t-legende", "t-fort", "eb-syn-n"));
                var bp = new Barre(ch, Dessin.Bleu); bp.AddToClassList("eb-syn-b"); pl.Add(bp);
                L(pl, Composants.Tab(Langue.Nombre(ch, 1)), "t-num", "eb-syn-v");
            }
            // calcul du total : une ligne par part, chiffres alignés à droite, total souligné
            var dz = El(z, "col", "eb-syn-dz");
            var td = El(dz, "col", "ds-pli", "eb-syn-tete");
            L(td, T("u.eb.syn.calcul").ToUpperInvariant(), "t-surtitre", "eb-syn-sur");
            SynLigne(td, T("u.eb.syn.l.ent"), T("u.eb.syn.l.ent.d", ("m", Langue.Nombre(d.MoyenneAff, 1))), d.Ententes.ToString());
            SynLigne(dz, T("u.eb.syn.l.roles"), T("u.eb.syn.l.roles." + Math.Max(1, Math.Min(3, d.NbRoles))), Signe(d.Roles));
            SynLigne(dz, T("u.eb.syn.l.com"), T("u.eb.syn.l.com.d", ("m", Langue.Nombre(d.ComMoy, 1))), "+" + d.Com);
            if (d.Malus != 0) SynLigne(dz, T("u.eb.syn.l.malus"), T("u.eb.syn.l.malus.d"), Signe(d.Malus));
            var tl = SynLigne(dz, T("u.eb.syn.l.total"), d.Plafond ? T("u.eb.syn.plafond") : null, d.Total + " / 100");
            tl.AddToClassList("eb-syn-tot");
            z.tooltip = T("u.eb.syn.formule.d", ("m", Langue.Nombre(d.MoyenneAff, 1)));
            return z;
        }

        /// <summary>
        /// Jury 16 (n° 3) : à 1280×720 le calcul de la synergie passait sous le pli (on n'en voyait que le titre). Forme courte de la
        /// même décomposition (mêmes chiffres que <see cref="SynergieTrio"/>, total du moteur) : les trois ententes côte à côte, puis le
        /// calcul en équation posée sur une ligne (« 38 + 4 + 13 = 55 », le libellé sous chaque terme, le détail en infobulle).
        /// Affichée seulement en compact (classe eb-compact, USS) ; la forme longue reste à 1600×900.
        /// </summary>
        public static VisualElement SynergieCourte(VisualElement parent, Carriere C, Equipe u)
        {
            var d = Synergie(C, u);
            if (d.Paires == null || d.Paires.Count == 0) return null;
            var z = El(parent, "col", "eb-sync");
            // passe 22 (jury 21, n° 6) : « Calcul de la synergie » restait seul en bas à 720p : chaque titre et sa rangée forment un
            // bloc insécable (ds-pli), visible en entier ou repoussé en entier sous le pli
            var bp1 = El(z, "col", "ds-pli", "eb-syn-tete");
            L(bp1, T("u.eb.syn.paires2").ToUpperInvariant(), "t-surtitre", "eb-syn-sur");
            var pr = El(bp1, "ligne", "eb-sync-p");
            foreach (var (a, b, ch) in d.Paires)
            {
                var c = El(pr, "col", "eb-sync-pc");
                L(c, a + " – " + b, "t-legende", "t-fort", "eb-sync-pn").style.whiteSpace = WhiteSpace.Normal;
                var vl = El(c, "ligne", "eb-sync-pv");
                var bp = new Barre(ch, Dessin.Bleu); bp.AddToClassList("eb-sync-b"); vl.Add(bp);
                L(vl, Composants.Tab(Langue.Nombre(ch, 1)), "t-num", "eb-sync-v");
            }
            var bp2 = El(z, "col", "ds-pli", "eb-syn-tete");
            L(bp2, T("u.eb.syn.calcul").ToUpperInvariant(), "t-surtitre", "eb-syn-sur", "eb-sync-sur2");
            var eq = El(bp2, "ligne", "eb-sync-eq");
            void Terme(int v, string nom, string bulle, bool premier)
            {
                if (!premier) L(eq, v < 0 ? "−" : "+", "eb-sync-op");
                var t = El(eq, "col", "eb-sync-t");
                L(t, Composants.Tab((premier && v < 0 ? "−" : "") + Math.Abs(v)), "t-num", "eb-sync-tv");
                L(t, nom, "t-legende", "eb-sync-tn");
                if (bulle != null) t.tooltip = nom + " : " + bulle;
            }
            Terme(d.Ententes, T("u.eb.syn.l.ent"), T("u.eb.syn.l.ent.d", ("m", Langue.Nombre(d.MoyenneAff, 1))), true);
            Terme(d.Roles, T("u.eb.syn.l.roles"), T("u.eb.syn.l.roles." + Math.Max(1, Math.Min(3, d.NbRoles))), false);
            Terme(d.Com, T("u.eb.syn.l.com"), T("u.eb.syn.l.com.d", ("m", Langue.Nombre(d.ComMoy, 1))), false);
            if (d.Malus != 0) Terme(d.Malus, T("u.eb.syn.l.malus"), T("u.eb.syn.l.malus.d"), false);
            L(eq, "=", "eb-sync-op");
            var tt = El(eq, "col", "eb-sync-t", "eb-sync-tot");
            L(tt, Composants.Tab(d.Total.ToString()), "t-num", "eb-sync-tv");
            L(tt, T("u.eb.syn.l.total") + " / 100", "t-legende", "eb-sync-tn");
            if (d.Plafond) tt.tooltip = T("u.eb.syn.plafond");
            z.tooltip = T("u.eb.syn.formule.d", ("m", Langue.Nombre(d.MoyenneAff, 1)));
            return z;
        }

        static VisualElement SynLigne(VisualElement parent, string nom, string detail, string valeur)
        {
            var l = El(parent, "ligne", "eb-syn-l");
            L(l, nom, "t-legende", "t-fort", "eb-syn-ln");
            var dl = L(l, detail ?? "", "t-legende", "eb-syn-ld"); dl.style.whiteSpace = WhiteSpace.Normal;
            L(l, Composants.Tab(valeur), "t-num", "eb-syn-lv");
            return l;
        }

        /// <summary>« 55 = ententes 38 + rôles +4 + communication 13 », la formule complète en infobulle.</summary>
        public static Label SynergieFormule(VisualElement parent, SynDetail d)
        {
            if (d.Paires == null || d.Paires.Count == 0) return null;
            string s = T("u.eb.syn.formule", ("t", d.Total), ("e", d.Ententes), ("r", Signe(d.Roles)), ("c", d.Com));
            if (d.Malus != 0) s += " " + T("u.eb.syn.malus", ("m", Signe(d.Malus)));
            if (d.Plafond) s += " " + T("u.eb.syn.plafond");
            var l = L(parent, s, "t-legende", "eb-syn-formule");
            l.style.whiteSpace = WhiteSpace.Normal;
            l.tooltip = T("u.eb.syn.formule.d", ("m", Langue.Nombre(d.MoyenneAff, 1)));
            return l;
        }

        /// <summary>Alerte quand deux (ou trois) titulaires jouent le même rôle : pastille « ! » et phrase, null s'il n'y a pas de doublon.</summary>
        public static VisualElement AlerteRoles(VisualElement parent, SynDetail d)
        {
            if (d.RolesJoues == null || d.RolesJoues.Count < 3) return null;
            var g = d.RolesJoues.GroupBy(x => x).OrderByDescending(x => x.Count()).First();
            if (g.Count() < 2) return null;
            var z = El(parent, "ligne", "eb-alerte-roles");
            L(z, "!", "eb-alerte-i");
            var l = L(z, T(g.Count() >= 3 ? "u.eb.gar.syn.trois" : "u.eb.gar.syn.deux", ("r", Regie.Role(g.Key))), "t-legende", "eb-alerte-t");
            l.style.whiteSpace = WhiteSpace.Normal; l.style.flexShrink = 1;
            return z;
        }

        /// <summary>
        /// Ordre de l'effectif sur tous les écrans d'équipe (jury 10 : Lumux, Keven, Lynek à la Tactique, Keven, Lynek, Lumux au
        /// Garage) : titulaires d'abord, puis note dans le rôle joué décroissante, puis nom.
        /// </summary>
        public static List<string> Ordre(Carriere C, Equipe u) =>
            u.Roster.Where(id => C.Pl(id) != null)
                .OrderByDescending(id => u.Starters.Contains(id) ? 1 : 0)
                .ThenByDescending(id => MoteurMatch.Ovr(C.Pl(id), u.RoleDe(id)))
                .ThenBy(id => C.Pl(id).Nom, StringComparer.Ordinal).ToList();

        /* ---------- passe 11 (jury 10) : mise en page compacte (1280×720) ---------- */

        /// <summary>Dernier état mesuré : l'écran suivant se construit d'emblée à la bonne taille (pas de saut à l'ouverture).</summary>
        public static bool EstCompact;
        /// <summary>Hauteur logique du panneau sous laquelle les écrans d'équipe passent en compact (1280×720 donne environ 840).</summary>
        public const float SEUIL_COMPACT = 880;

        /// <summary>
        /// Classe locale « eb-compact » sur la racine d'un écran quand la hauteur réelle du panneau est sous <see cref="SEUIL_COMPACT"/>
        /// (mesurée à chaque GeometryChangedEvent) ; <paramref name="change"/> reçoit le nouvel état pour ce que le style ne peut pas
        /// faire (taille d'un radar ou d'un portrait dessinés). En attendant la classe racine commune de l'expert A.
        /// </summary>
        public static void Compact(VisualElement racine, Action<bool> change = null)
        {
            if (racine == null) return;
            racine.EnableInClassList("eb-compact", EstCompact);
            racine.RegisterCallback<GeometryChangedEvent>(e =>
            {
                float h = racine.panel?.visualTree?.layout.height ?? 0;
                if (float.IsNaN(h) || h <= 0) h = e.newRect.height;
                if (float.IsNaN(h) || h <= 0) return;
                bool c = h < SEUIL_COMPACT;
                EstCompact = c;
                if (c == racine.ClassListContains("eb-compact")) return;
                racine.EnableInClassList("eb-compact", c);
                change?.Invoke(c);
            });
        }

        /* ---------- passe 13 (jury 12) : rien de coupé par le pli ---------- */

        /// <summary>
        /// La rangée <paramref name="rangee"/> prend exactement la hauteur visible de la page <paramref name="ec"/> sous sa position
        /// (moins <paramref name="bas"/> px, la bande pleine du fondu), jamais moins de <paramref name="min"/> px : ses colonnes
        /// défilent dans cette hauteur au lieu de passer sous le pli. Recalculé à chaque changement de taille.
        /// </summary>
        /// <remarks>Passe 14 : la rangée tenue au pli et la densité commune (Densite) cherchaient toutes deux à faire tenir la page : la densité
        /// serrait marges et titres en vain (ce qui dépasse est voulu sous le pli, la rangée se recalait ensuite). La page tenue au pli
        /// refuse la densité de page (« ds-auto-non ») ; le pli propre commun s'applique dans chaque colonne (ColonneDefilante).</remarks>
        public static void TenirAuPli(ScrollView ec, VisualElement rangee, float bas = 44, float min = 470)
        {
            if (ec == null || rangee == null) return;
            ec.AddToClassList("ds-auto-non");
            void Ajuster()
            {
                float vh = ec.contentViewport.layout.height;
                if (float.IsNaN(vh) || vh <= 0 || float.IsNaN(rangee.layout.y)) return;
                float h = Mathf.Max(min, vh - rangee.layout.y - bas);
                if (Mathf.Abs(rangee.layout.height - h) > 1) rangee.style.height = h;
                // passe 22 (jury 21, n° 9 : radar du Garage coupé, 9e ligne du Recrutement sous le pli) : le fondu de la page (96 px)
                // couvrait les 52 px du bas de la rangée : il commence maintenant juste sous elle (40 px, sa bande pleine), page en haut
                if (rangee.layout.y + h <= vh) FonduDefilement.Plafond(ec, rangee.layout.y + h + 4);
            }
            ec.RegisterCallback<GeometryChangedEvent>(_ => Ajuster());
            rangee.RegisterCallback<GeometryChangedEvent>(_ => Ajuster());
        }

        /// <summary>
        /// Passe 29 (jury 28 : chevron sur « Constance » au Garage, dernière ligne du Recrutement-720 coupée net) : une liste qui défile
        /// dans sa carte se termine sur une ligne ENTIÈRE. La page en haut, le fondu commun commence 6 px sous la dernière ligne de
        /// <paramref name="lignes"/> visible en entier au-dessus de sa hauteur minimale (40 px) : la ligne suivante est dans le fondu,
        /// le chevron dans sa bande pleine, donc sous la dernière ligne lisible, jamais sur un texte. Annulé dès que le joueur défile.
        /// </summary>
        /// <remarks>
        /// Passe 30 (jury 29 : au Garage, dans le fondu enchaîné Finances → Garage, « Constance » et « Professionnalisme » lisibles sous
        /// le chevron à 188 ms ; en entrée directe, une fine bande de « Professionnalisme » sous le masque à 237 ms). Deux causes :
        /// (1) le plafond ne se pose qu'au GeometryChangedEvent qui suit la mise en page : dans un chemin où la mise en page finale
        /// arrive plus tard (fondu enchaîné), le contenu s'affiche avant lui ; (2) le fondu commence 6 px sous la dernière ligne
        /// entière : le haut de la ligne suivante et sa partie dans le dégradé restent lisibles. Avec <paramref name="tenir"/> :
        /// le conteneur <paramref name="tenir"/> reste transparent (classe « eb-fin-attente ») jusqu'au premier ajustement fait sur une
        /// vraie mise en page (filet : 500 ms), et chaque ligne qui ne tient pas en entier au-dessus du fondu reçoit « eb-sous-pli »
        /// (transparente) jusqu'à ce que le joueur défile : rien n'est jamais lisible sous le masque, quel que soit le chemin d'entrée.
        /// </remarks>
        public static void FinirSurLigne(ScrollView sv, Func<IEnumerable<VisualElement>> lignes, VisualElement tenir = null)
        {
            if (sv == null || lignes == null) return;
            var cc = sv.contentContainer;
            bool defile = false;
            float Y(VisualElement e) { float y = 0; for (var x = e; x != null && x != cc; x = x.hierarchy.parent) y += x.layout.y; return y; }
            void Liberer() { tenir?.RemoveFromClassList("eb-fin-attente"); }
            void Montrer() { if (tenir == null) return; foreach (var e in lignes()) e.RemoveFromClassList("eb-sous-pli"); }
            void Ajuster()
            {
                if (sv.panel == null) return;
                if (defile || sv.scrollOffset.y > 1) { Montrer(); Liberer(); return; }
                float vue = sv.contentViewport.layout.height, tout = cc.layout.height;
                if (float.IsNaN(vue) || float.IsNaN(tout) || vue < 1) return;
                if (vue < 120 || tout <= vue + 4) { Montrer(); Liberer(); return; }
                float limite = vue - 40 - 6, bas = 0;
                foreach (var e in lignes())
                {
                    if (e.resolvedStyle.display == DisplayStyle.None || float.IsNaN(e.layout.height) || e.layout.height < 1) continue;
                    float b = Y(e) + e.layout.height;
                    if (b <= limite) bas = Mathf.Max(bas, b);
                    if (tenir != null) e.EnableInClassList("eb-sous-pli", b > limite);
                }
                if (bas > 0) FonduDefilement.Plafond(sv, bas + 6);
                Liberer();
            }
            FonduDefilement.Sur(sv); // masque posé dès la construction (pas au premier passage de la surveillance, 400 ms)
            if (tenir != null)
            {
                tenir.AddToClassList("eb-fin-attente");
                tenir.schedule.Execute(Liberer).StartingIn(500);
                sv.verticalScroller.valueChanged += v => { if (v > 1 && !defile) { defile = true; Montrer(); } };
            }
            sv.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => Ajuster());
            cc.RegisterCallback<GeometryChangedEvent>(_ => Ajuster());
            if (tenir != null) tenir.RegisterCallback<GeometryChangedEvent>(_ => Ajuster());
        }

        /// <summary>Colonne défilante d'une rangée tenue au pli (TenirAuPli) : hauteur de la rangée, fondu commun en bas.</summary>
        public static ScrollView ColonneDefilante(VisualElement rangee, params string[] classes)
        {
            var sv = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            foreach (var c in classes) sv.AddToClassList(c);
            sv.AddToClassList("eb-col-defil");
            rangee.Add(sv);
            FonduDefilement.Sur(sv);
            Densite.Sur(sv, "eb-col-" + rangee.childCount); // passe 14 : carte coupée au bas de la colonne repoussée sous son pli (commun)
            return sv;
        }

        /// <summary>Ce qu'apporte un poste du staff (« Vidéo, rapports » : même mot que la carte Vidéo de l'Entraînement).</summary>
        public static string ImpStaff(string r) => Langue.Existe("u.eb.stf.imp." + r) ? T("u.eb.stf.imp." + r) : T("stf.imp." + r);

        /* ---------- portraits du staff accordés au prénom ---------- */

        /// <summary>Portraits de Resources/Visages qui montrent une femme (planche relue à l'œil, passe 12).</summary>
        static readonly HashSet<int> VISAGES_F = new HashSet<int> { 5, 13, 47, 61, 64, 65, 67, 77, 95, 96 };
        /// <summary>Prénoms féminins de la liste des noms du staff (Carriere.FIRST) ; « Alex » reste épicène.</summary>
        static readonly HashSet<string> PRENOMS_F = new HashSet<string> { "Sofia", "Nina", "Lena", "Inès", "Sara", "Clara", "Jade", "Eva", "Paula" };

        /// <summary>
        /// Jury 11 : « Léo Jansen » avait le portrait d'une femme. Le Cœur ne stocke pas de genre ; le visage est choisi par
        /// Visages.De (un numéro libre tiré du hash de l'id, mémorisé dans Partie.Autres « vis », donnée d'affichage). Ici, un membre
        /// du staff dont le portrait ne va pas avec le prénom reçoit un autre visage libre qui lui va ; rien d'autre ne change.
        /// </summary>
        public static void AccorderVisages(Carriere C)
        {
            var S = C?.S; if (S == null) return;
            foreach (var s in S.Staff.Valeurs())
            {
                if (s == null || string.IsNullOrEmpty(s.Name)) continue;
                var prenom = s.Name.Split(' ')[0];
                if (prenom == "Alex") continue;
                int n = Visages.De(s.Id); if (n <= 0) continue;
                bool f = PRENOMS_F.Contains(prenom);
                if (VISAGES_F.Contains(n) == f) continue;
                if (!(S.Autres.Get("vis") is JsonObjet V)) continue;
                var pris = new HashSet<int>();
                foreach (var k in V.Cles) if (V.Get(k) is JsonNombre x) pris.Add(x.Entier);
                long h = Visages.Hsh("v" + s.Id);
                for (int i = 0; i < Visages.N; i++)
                {
                    int c = (int)((h + i) % Visages.N) + 1;
                    if (pris.Contains(c) || VISAGES_F.Contains(c) != f) continue;
                    V[s.Id] = JsonNoeud.De(c); break;
                }
            }
        }

        /* ---------- comparaison au poste ---------- */

        /// <summary>
        /// Moyenne Offensif / Défensif / Mécanique et note des titulaires du monde qui jouent ce rôle (référence de la fiche),
        /// et leur nombre. Affichage seulement.
        /// </summary>
        public static (int[] st, int ovr, int n) MoyennePoste(Carriere C, string role)
        {
            var S = C.S; var acc = new double[3]; double ovr = 0; int n = 0;
            foreach (var t in S.Teams.Valeurs())
            {
                if (t?.Starters == null) continue;
                foreach (var id in t.Starters)
                {
                    var p = C.Pl(id); if (p == null) continue;
                    var r = t.RoleDe(id) ?? p.Role; if (r != role) continue;
                    var s = Carriere.Stats3(p, t.RoleDe(id));
                    for (int i = 0; i < 3 && i < s.Length; i++) acc[i] += s[i];
                    ovr += MoteurMatch.Ovr(p, t.RoleDe(id)); n++;
                }
            }
            if (n == 0) return (null, 0, 0);
            return (acc.Select(x => (int)Math.Round(x / n)).ToArray(), (int)Math.Round(ovr / n), n);
        }

        /* ---------- passe 21 (jury 20, objectif 10) : héros d'écran, compteurs et barres animés ---------- */

        /// <summary>Durée d'un remplissage ou d'un compteur d'entrée (s) : avec la cascade (≤ 215 ms), tout est en place avant 600 ms.</summary>
        public const float DUREE_ENTREE = .32f;

        /// <summary>
        /// Barre qui se remplit de 0 à <paramref name="pct"/> % (décélération, <see cref="DUREE_ENTREE"/>) ; tout de suite à sa place
        /// avec « Animations réduites ». Ne pas l'utiliser pour une barre qui suit un réglage en direct.
        /// </summary>
        public static void Remplir(VisualElement i, float pct)
        {
            if (i == null) return;
            pct = Mathf.Clamp(pct, 0, 100);
            if (FondArene.Reduit || pct <= 0) { i.style.width = Length.Percent(pct); return; }
            i.style.width = Length.Percent(0);
            float t0 = -1; bool fini = false;
            i.schedule.Execute(() =>
            {
                if (fini) return;
                if (t0 < 0) t0 = Time.unscaledTime;
                float q = Mathf.Min(1, (Time.unscaledTime - t0) / DUREE_ENTREE), e = 1 - Mathf.Pow(1 - q, 3);
                i.style.width = Length.Percent(pct * e);
                if (q >= 1) fini = true;
            }).Every(16).Until(() => fini);
            // passe 22 (jury 21, n° 1) : l'état final est garanti même si le pas animé ne tourne pas (horloge figée, image prise tôt)
            Garantir(i, () => { if (fini) return; fini = true; i.style.width = Length.Percent(pct); });
        }

        /// <summary>Fin d'une animation d'entrée garantie : <paramref name="fin"/> est appliqué au plus tard <see cref="FIN_MS"/> ms après
        /// la pose (et de nouveau à chaque rattachement au panneau), quel que soit le sort des pas animés.</summary>
        public static void Garantir(VisualElement e, Action fin)
        {
            if (e == null || fin == null) return;
            e.schedule.Execute(fin).StartingIn(FIN_MS);
            e.RegisterCallback<AttachToPanelEvent>(_ => e.schedule.Execute(fin).StartingIn(FIN_MS));
        }

        /// <summary>Délai (ms) après lequel toute entrée animée d'un écran d'équipe est à son état final (cascade ≤ 215 ms + 220 ms).</summary>
        public const int FIN_MS = 560;

        /// <summary>
        /// Passe 22 (jury 21, n° 1 : « zones réservées, lignes absentes ») : filet de sécurité de la cascade d'entrée (Regie.Cascade, carte
        /// à opacité 0 jusqu'à sa classe « vu ») : à <see cref="FIN_MS"/> ms, à chaque rattachement et à chaque changement de taille
        /// passé ce délai, toute carte encore en attente reçoit « vu ». Aucune carte ne peut rester invisible.
        /// </summary>
        public static void EtatFinal(VisualElement racine)
        {
            if (racine == null) return;
            float t0 = Time.unscaledTime;
            void Finir() { racine.Query(className: "cascade").ForEach(c => { if (!c.ClassListContains("vu")) c.AddToClassList("vu"); }); }
            Garantir(racine, Finir);
            racine.RegisterCallback<GeometryChangedEvent>(_ => { if (Time.unscaledTime - t0 > FIN_MS / 1000f) Finir(); });
        }

        static readonly HashSet<string> CHIFFRES_VUS = new HashSet<string>();

        /// <summary>
        /// Grand chiffre d'un héros : le Compteur commun (qui défile quand la valeur change) ; à sa première apparition de la
        /// session, il monte de 0 à sa valeur en <see cref="DUREE_ENTREE"/>. Rien ne bouge avec « Animations réduites ».
        /// </summary>
        public static Compteur Chiffre(VisualElement parent, string cle, double v, Func<double, string> fmt = null, params string[] classes)
        {
            var c = new Compteur(cle, v, fmt);
            foreach (var k in classes) c.AddToClassList(k);
            parent?.Add(c);
            if (CHIFFRES_VUS.Add(cle) && !FondArene.Reduit && Math.Abs(v) > 0)
            {
                var brut = fmt ?? (x => Math.Round(x).ToString());
                float t0 = -1; bool fini = false;
                c.text = Langue.Affiche(brut(0));
                c.schedule.Execute(() =>
                {
                    if (fini) return;
                    if (t0 < 0) t0 = Time.unscaledTime;
                    float q = Mathf.Min(1, (Time.unscaledTime - t0) / DUREE_ENTREE), e = 1 - Mathf.Pow(1 - q, 3);
                    c.text = Langue.Affiche(brut(q >= 1 ? v : v * e));
                    if (q >= 1) fini = true;
                }).Every(16).Until(() => fini);
                Garantir(c, () => { if (fini) return; fini = true; c.text = Langue.Affiche(brut(v)); });
            }
            return c;
        }

        /// <summary>
        /// Héros en tête d'un écran d'équipe (jury 20 : « au niveau du Bilan de série ») : bandeau aux couleurs du club, titre de
        /// l'écran et sa phrase à gauche, UN grand chiffre (afficheur, animé à l'entrée) avec son libellé et son contexte, un visuel
        /// (forme, jauge, étoiles…) et les bascules de vue à droite. Il remplace la ligne de titre : à 1280×720 (eb-compact ou
        /// compact commun) la phrase passe en infobulle du titre et le chiffre à --t-ecran : même hauteur que l'ancienne ligne.
        /// </summary>
        /// <remarks>Passe 23 (jury 22, n° 1 et 2) : en compact, titre, chiffre, contexte, visuel et bascules sont des blocs en rangée
        /// qui ne se recouvrent jamais (aucune marge négative ni hauteur plafonnée) ; <paramref name="titreCourt"/> remplace le titre
        /// (« Académie » sans le nom du club) ; le contexte qui ne tient pas passe en infobulle du chiffre, les bascules qui ne tiennent
        /// pas passent sur la ligne de sous-navigation, sinon sur une seconde rangée du héros (HerosEb.Ajuster, à chaque mesure).</remarks>
        public static HerosEb Heros(VisualElement parent, Equipe u, string titre, string phrase, string cle, double v, Func<double, string> fmt, string unite, string libelle, string titreCourt = null)
        {
            var h = El(parent, "carte", "eb-heros");
            h.Add(new FondBandeau(u?.Col?.Length > 0 ? u.Col[0] : "#3b4659", u?.Col?.Length > 1 ? u.Col[1] : "#8e9bb1", .5f));
            var id = El(h, "col", "eb-heros-id");
            var lt = L(id, titre, "titre", "eb-heros-t");
            Label tc = null;
            if (!string.IsNullOrEmpty(titreCourt) && titreCourt != titre) { lt.AddToClassList("eb-heros-tl"); tc = L(id, titreCourt, "titre", "eb-heros-t", "eb-heros-tc"); tc.tooltip = titre; }
            Label lp = null;
            if (phrase != null) { lp = L(id, phrase, "mute", "petit", "eb-heros-ph"); lp.style.whiteSpace = WhiteSpace.Normal; if (phrase != "") { lt.tooltip = phrase; if (tc != null) tc.tooltip = titre + " · " + phrase; } }
            var ch = El(h, "col", "eb-heros-ch");
            var lv = El(ch, "ligne", "eb-heros-v");
            var n = Chiffre(lv, "eb-heros." + cle, v, fmt, "t-affiche", "t-num", "eb-heros-n");
            if (!string.IsNullOrEmpty(unite)) L(lv, unite, "eb-heros-u");
            // libellé et contexte sur UNE ligne sous le chiffre : le héros ne dépasse pas ~96 px à 1600×900
            var bas = El(ch, "ligne", "eb-heros-bas");
            L(bas, libelle.ToUpperInvariant(), "t-surtitre", "eb-heros-l");
            var ctx = El(bas, "ligne", "eb-heros-ctx");
            var vis = El(h, "col", "eb-heros-vis");
            var act = El(h, "ligne", "eb-heros-act");
            var hr = new HerosEb { Racine = h, Id = id, Phrase = lp, Chiffre = n, Contexte = ctx, Visuel = vis, Actions = act, Bloc = ch };
            foreach (var e in new[] { h, ctx, act, vis }) e.RegisterCallback<GeometryChangedEvent>(_ => hr.Ajuster());
            return hr;
        }

        /// <summary>Note d'une équipe : moyenne des notes de ses titulaires dans leur rôle (0 sans titulaire). Affichage seulement.</summary>
        public static double NoteEquipe(Carriere C, Equipe t)
        {
            if (t?.Starters == null) return 0;
            var l = t.Starters.Select(C.Pl).Where(p => p != null).Select(p => (double)MoteurMatch.Ovr(p, t.RoleDe(p.Id))).ToList();
            return l.Count == 0 ? 0 : l.Average();
        }

        /// <summary>« Rang 3e/16 · Europe » : rang de votre club dans sa région selon <paramref name="f"/> (clubs à 0 exclus).</summary>
        public static string RangRegion(Carriere C, Equipe u, Func<Equipe, double> f)
        {
            var tous = C.S.Teams.Valeurs().Where(t => t != null && t.Region == u.Region).Select(f).Where(x => x > 0).ToList();
            double v = f(u); if (!tous.Contains(v)) tous.Add(v);
            return T("u.eb.h.rang", ("r", RangDe(tous, v)), ("reg", Carriere.Reg(u.Region)?.Nom ?? u.Region ?? ""));
        }

        /// <summary>Contexte d'un héros : une légende, colorée en bon / mauvais si besoin (« 3e/12 du championnat »).</summary>
        public static Label Contexte(HerosEb h, string texte, string classe = null) => Contexte(h, texte, null, classe);

        /// <summary>
        /// Contexte avec sa forme courte (passe 23, jury 22 n° 8 : « Vacant : Analyste, Préparateur » sur deux lignes à 720p) :
        /// la forme longue à 1600×900, la courte en compact (USS), la longue en infobulle de la courte. Rend la forme longue.
        /// </summary>
        public static Label Contexte(HerosEb h, string texte, string court, string classe)
        {
            var l = L(h.Contexte, texte, "t-legende", "eb-heros-cx");
            if (classe != null) l.AddToClassList(classe);
            if (!string.IsNullOrEmpty(court) && court != texte)
            {
                l.AddToClassList("eb-heros-cx-l");
                var c = L(h.Contexte, court, "t-legende", "eb-heros-cx", "eb-heros-cx-c");
                if (classe != null) c.AddToClassList(classe);
                c.tooltip = texte;
            }
            return l;
        }

        /// <summary>
        /// État vide illustré en une rangée (jury 20 : icône + phrase + action partout où une liste peut être vide) : pour les
        /// listes secondaires d'une carte, là où l'EtatVide commun (48 px d'icône, colonne centrée) pousserait la page sous le pli.
        /// </summary>
        public static VisualElement Vide(VisualElement parent, string icone, string phrase, string action = null, Action quoi = null)
        {
            var v = El(parent, "ligne", "eb-vide-m");
            var ic = new Icone(string.IsNullOrEmpty(icone) ? "vide" : icone, 28); ic.AddToClassList("eb-vide-m-i"); v.Add(ic);
            var t = L(v, phrase ?? "", "t-legende", "eb-vide-m-t"); t.style.whiteSpace = WhiteSpace.Normal;
            if (!string.IsNullOrEmpty(action) && quoi != null) Fixe(B(v, action, quoi, "btn", "s", "eb-vide-m-b"));
            return v;
        }
    }

    /// <summary>Parties d'un héros d'écran (Eb.Heros) que l'écran remplit : chiffre, contexte, visuel, bascules.</summary>
    public sealed class HerosEb
    {
        public VisualElement Racine, Id, Contexte, Visuel, Actions; public Compteur Chiffre; public Label Phrase;
        /// <summary>Bloc du chiffre (chiffre, unité, libellé, contexte) : porte l'infobulle du contexte quand il ne tient pas.</summary>
        public VisualElement Bloc;
        bool fini, ctxBulle, actSous, act2l; string bulleAvant; VisualElement icBulle;

        /// <summary>À appeler une fois l'héros rempli : les emplacements restés vides ne prennent pas de place (USS n'a pas :empty).</summary>
        public void Fin()
        {
            foreach (var e in new[] { Contexte, Visuel, Actions }) e.style.display = e.childCount > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            fini = true;
            Ajuster();
        }

        static bool EnCompact(VisualElement e)
        {
            for (var p = e; p != null; p = p.hierarchy.parent)
                if (p.ClassListContains("eb-compact") || p.ClassListContains("compact")) return true;
            return false;
        }

        static float Larg(VisualElement e) => e.resolvedStyle.display == DisplayStyle.None || float.IsNaN(e.layout.width) ? 0
            : e.layout.width + e.resolvedStyle.marginLeft + e.resolvedStyle.marginRight;

        /// <summary>Largeur naturelle d'une question de sous-navigation (texte entier, marges, retrait et liseré compris).</summary>
        static float LargQuestion(VisualElement c)
        {
            if (c.resolvedStyle.display == DisplayStyle.None) return 0;
            float t = c is TextElement te && !string.IsNullOrEmpty(te.text)
                ? te.MeasureTextSize(te.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x : Larg(c);
            if (float.IsNaN(t)) t = Larg(c);
            var r = c.resolvedStyle;
            return t + r.paddingLeft + r.paddingRight + r.borderLeftWidth + r.borderRightWidth + r.marginLeft + r.marginRight + 2;
        }

        /// <summary>Ligne de sous-navigation de l'écran (Regie.Entete : fil d'Ariane, question, sous-onglets), s'il y en a une.</summary>
        VisualElement Sous()
        {
            for (var p = Racine.hierarchy.parent; p != null; p = p.hierarchy.parent)
                foreach (var c in p.Children()) if (c.ClassListContains("sous")) return c;
            return null;
        }

        /// <summary>
        /// Passe 23 (jury 22, n° 1 et 2) : en compact, mesure après chaque GeometryChangedEvent. 1) Le contexte qui ne tient pas
        /// sur sa ligne passe en infobulle du chiffre (jamais coupé ni recouvert). 2) Les bascules de vue qui sortent du bandeau
        /// passent sur la ligne de sous-navigation si elle a la place, sinon sur une seconde rangée du héros. À 1600×900 tout
        /// reprend sa place. Les décisions ne vont que dans un sens tant que l'écran reste compact (pas d'oscillation).
        /// </summary>
        public void Ajuster()
        {
            if (!fini || Racine?.panel == null) return;
            if (!EnCompact(Racine)) { Retablir(); return; }
            float w = Racine.layout.width;
            if (float.IsNaN(w) || w <= 0) return;

            if (!ctxBulle && Contexte.childCount > 0 && Contexte.resolvedStyle.display != DisplayStyle.None && !float.IsNaN(Contexte.layout.width))
            {
                float besoin = 0;
                foreach (var c in Contexte.Children()) besoin += Larg(c);
                if (besoin > Contexte.layout.width + 1)
                {
                    ctxBulle = true;
                    var mots = Contexte.Query<Label>().ToList().Where(l => l.resolvedStyle.display != DisplayStyle.None && !string.IsNullOrEmpty(l.text))
                        .Select(l => string.IsNullOrEmpty(l.tooltip) || l.tooltip == l.text ? l.text : l.text + " (" + l.tooltip + ")");
                    bulleAvant = Bloc.tooltip;
                    Bloc.tooltip = string.Join(" · ", mots);
                    Contexte.style.display = DisplayStyle.None;
                    Racine.AddToClassList("eb-heros-bulle");
                    // repère discret : le contexte existe, au survol du chiffre
                    var rv = Bloc.Q(className: "eb-heros-v");
                    if (rv != null) { icBulle = new Icone("info", 16); icBulle.AddToClassList("eb-heros-i"); icBulle.tooltip = Bloc.tooltip; rv.Add(icBulle); }
                    return; // nouvelle mesure au prochain GeometryChangedEvent
                }
            }

            if (!actSous && !act2l && Actions.childCount > 0 && Actions.resolvedStyle.display != DisplayStyle.None && !float.IsNaN(Actions.layout.width))
            {
                float bord = w - Racine.resolvedStyle.paddingRight - Racine.resolvedStyle.borderRightWidth;
                if (Actions.layout.xMax + Actions.resolvedStyle.marginRight > bord + 1)
                {
                    var sous = Sous();
                    float libre = -1;
                    if (sous != null && !float.IsNaN(sous.layout.width))
                    {
                        libre = sous.layout.width - sous.resolvedStyle.paddingLeft - sous.resolvedStyle.paddingRight;
                        foreach (var c in sous.Children())
                        {
                            if (c.ClassListContains("sp")) continue;
                            // jury 23 (n° 4) : la question cédait sa place aux bascules (« Quels jeun… » à 720p) : elle compte pour
                            // sa largeur ENTIÈRE (texte non coupé) ; sans place pour les deux, les bascules vont en seconde rangée
                            if (c.ClassListContains("question")) { libre -= LargQuestion(c); continue; }
                            libre -= Larg(c);
                        }
                    }
                    if (libre >= Actions.layout.width + 24)
                    {
                        actSous = true;
                        Actions.AddToClassList("eb-heros-act-sous");
                        var so = sous.Q(className: "sous-o");
                        if (so != null && so.parent == sous) sous.Insert(sous.IndexOf(so), Actions); else sous.Add(Actions);
                    }
                    else { act2l = true; Racine.AddToClassList("eb-heros-2l"); }
                }
            }
        }

        void Retablir()
        {
            if (ctxBulle)
            {
                ctxBulle = false; Bloc.tooltip = bulleAvant;
                Contexte.style.display = Contexte.childCount > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                Racine.RemoveFromClassList("eb-heros-bulle");
                icBulle?.RemoveFromHierarchy(); icBulle = null;
            }
            if (actSous) { actSous = false; Actions.RemoveFromClassList("eb-heros-act-sous"); Racine.Add(Actions); }
            if (act2l) { act2l = false; Racine.RemoveFromClassList("eb-heros-2l"); }
        }
    }

    /// <summary>
    /// Fourchette d'étoiles des écrans d'équipe (jury 9 : « 0,5 à 2,5 étoiles » se dessinait comme 3 étoiles dorées) :
    /// le minimum sûr en or plein (demi-étoile vraiment coupée en deux), la part seulement possible en contour or (jury 12),
    /// le reste en gris. La fourchette en mots reste en infobulle.
    /// </summary>
    public sealed class EtoilesEb : VisualElement
    {
        readonly double mn, mx; readonly float t;
        
        public EtoilesEb(EstimationPotentiel e, float taille = 16)
        {
            mn = e?.EtoilesMin ?? 0; mx = e?.EtoilesMax ?? 0; t = Mathf.Max(16, taille);
            style.width = 5 * (t + 2); style.height = t; style.flexShrink = 0;
            pickingMode = PickingMode.Position;
            tooltip = LotC.Etoiles(e);
            generateVisualContent += Dessiner;
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var p = mgc.painter2D;
            for (int i = 0; i < 5; i++)
            {
                var c = new Vector2(i * (t + 2) + t / 2, t / 2);
                double sur = Math.Max(0, Math.Min(1, mn - i)), possible = Math.Max(0, Math.Min(1, mx - i));
                Remplir(p, c, 1, new Color(1, 1, 1, .10f));
                // jury 12 : l'or pâle se lisait comme des étoiles pleines : la part seulement possible est un CONTOUR or
                // jury 19 (n° 5) : à 14 px le contour fin se confondait avec le plein : bas de fourchette en couleur d'accent pleine,
                // haut de fourchette en accent atténué net (aplat à 38 %, liseré à 70 %), étoiles de 16 px au moins
                // jury 20 : écart encore trop faible : comme les fourchettes de Football Manager, le sûr est un plein orange VIF
                // (sans transparence), le possible une teinte très claire (16 %) cernée d'un contour net à pleine couleur
                if (possible > sur) Remplir(p, c, (float)possible, Dessin.A(Dessin.Club, .16f), Dessin.Club, 1.6f);
                if (sur > 0) Remplir(p, c, (float)sur, Dessin.Club);
            }
        }

        /// <summary>Étoile remplie sur la fraction gauche <paramref name="part"/> (découpe verticale exacte, Sutherland-Hodgman).</summary>
        void Remplir(Painter2D p, Vector2 c, float part, Color col, Color? contour = null, float epaisseur = 1.2f)
        {
            var pts = new List<Vector2>();
            for (int k = 0; k < 10; k++)
            {
                float a = -Mathf.PI / 2 + k * Mathf.PI / 5, rr = k % 2 == 0 ? t / 2 : t * .21f;
                pts.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr);
            }
            if (part < .999f)
            {
                float xc = c.x - t / 2 + t * part; var o = new List<Vector2>();
                for (int k = 0; k < pts.Count; k++)
                {
                    var a = pts[k]; var b = pts[(k + 1) % pts.Count];
                    bool ina = a.x <= xc, inb = b.x <= xc;
                    if (ina) o.Add(a);
                    if (ina != inb) { float q = (xc - a.x) / (b.x - a.x); o.Add(new Vector2(xc, a.y + q * (b.y - a.y))); }
                }
                pts = o;
            }
            if (pts.Count < 3) return;
            p.fillColor = col; p.BeginPath(); p.MoveTo(pts[0]); for (int k = 1; k < pts.Count; k++) p.LineTo(pts[k]); p.ClosePath(); p.Fill();
            if (contour is Color cc) { p.strokeColor = cc; p.lineWidth = epaisseur; p.lineJoin = LineJoin.Round; p.Stroke(); }
        }
    }

    /// <summary>Silhouette grise d'un poste vacant (tête et épaules), dans un médaillon au contour pointillé.</summary>
    public sealed class Silhouette : VisualElement
    {
        public Silhouette(float taille)
        {
            AddToClassList("eb-silhouette");
            style.width = taille; style.height = taille; style.flexShrink = 0;
            style.borderTopLeftRadius = taille / 2; style.borderTopRightRadius = taille / 2; style.borderBottomLeftRadius = taille / 2; style.borderBottomRightRadius = taille / 2;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Dessiner;
        }

        void Dessiner(MeshGenerationContext m)
        {
            var r = contentRect; float k = Mathf.Min(r.width, r.height) / 100f; if (k <= 0) return;
            var p = m.painter2D; var c = new Color(0.66f, 0.71f, 0.78f, .35f);
            Vector2 P(float x, float y) => new Vector2(r.x + x * k, r.y + y * k);
            p.fillColor = c;
            p.BeginPath(); p.Arc(P(50, 40), 17 * k, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
            p.BeginPath(); p.MoveTo(P(20, 92)); p.BezierCurveTo(P(22, 70), P(36, 62), P(50, 62)); p.BezierCurveTo(P(64, 62), P(78, 70), P(80, 92)); p.ClosePath(); p.Fill();
        }
    }
}

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Radar d'attributs des écrans d'équipe (jury 7 : le libellé « Lecture du jeu » chevauchait le polygone et « Défense » touchait
    /// le bas de la carte). Même dessin que le Radar commun, mais le cercle tient dans un carré de <c>taille</c> px et chaque libellé
    /// est posé à 12 px du sommet extérieur, aligné vers l'extérieur (à gauche des sommets de gauche, à droite de ceux de droite),
    /// dans une marge latérale réservée : il ne peut plus toucher le dessin.
    /// </summary>
    public sealed class RadarEb : VisualElement
    {
        // jury 19 (n° 1) : « Frappe », « Lecture du jeu » rognés en bas : boîte du libellé = texte (17) + 9 px
        const float ECART = 12, LIB_H = 26;
        readonly double[] v; readonly Color col; float taille, marge; float k;
        readonly List<Label> libs = new List<Label>();

        public RadarEb(double[] valeurs, string[] axes, Color c, float taille = 260, float margeLaterale = 120)
        {
            v = valeurs; col = c; k = FondArene.Reduit ? 1 : 0;
            AddToClassList("eb-radar");
            style.flexShrink = 0;
            generateVisualContent += Dessiner;
            foreach (var ax in axes)
            {
                var l = new Label(ax); l.AddToClassList("radar-l"); l.AddToClassList("eb-radar-l"); l.pickingMode = PickingMode.Ignore;
                l.style.position = Position.Absolute; l.style.height = LIB_H; l.style.whiteSpace = WhiteSpace.NoWrap; l.style.overflow = Overflow.Visible;
                libs.Add(l); Add(l);
            }
            Taille(taille, margeLaterale);
            if (k < 1)
            {
                float t0 = -1;
                schedule.Execute(() => { if (t0 < 0) t0 = Time.unscaledTime; float q = Mathf.Min(1, (Time.unscaledTime - t0) / Anim.DUREE); k = 1 - Mathf.Pow(1 - q, 3); MarkDirtyRepaint(); }).Every(16).Until(() => k >= 1);
                Eb.Garantir(this, () => { k = 1; MarkDirtyRepaint(); }); // passe 22 : le radar finit toujours tracé
            }
        }

        /// <summary>
        /// Change la taille du radar (passe 11 : mise en page compacte à 1280×720) : carré de <paramref name="t"/> px, marges
        /// latérales de <paramref name="m"/> px pour les libellés, replacés autour du cercle.
        /// </summary>
        public void Taille(float t, float m)
        {
            taille = t; marge = m;
            style.width = taille + 2 * marge; style.height = taille;
            int n = libs.Count; float R = Rayon, cx = marge + taille / 2, cy = taille / 2;
            for (int i = 0; i < n; i++)
            {
                var l = libs[i];
                float a = -Mathf.PI / 2 + i * 2 * Mathf.PI / n, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                float px = cx + cs * (R + ECART), py = cy + sn * (R + ECART);
                if (Mathf.Abs(cs) < .2f)
                {
                    // sommet du haut ou du bas : centré, au-dessus ou au-dessous
                    l.style.width = 2 * marge; l.style.left = px - marge; l.style.unityTextAlign = TextAnchor.MiddleCenter;
                    l.style.top = sn < 0 ? py - LIB_H : py;
                }
                else if (cs > 0) { l.style.left = px; l.style.width = taille + 2 * marge - px - 4; l.style.top = py - LIB_H / 2; l.style.unityTextAlign = TextAnchor.MiddleLeft; }
                else { float w = px - 4; l.style.left = 4; l.style.width = w; l.style.top = py - LIB_H / 2; l.style.unityTextAlign = TextAnchor.MiddleRight; }
            }
            MarkDirtyRepaint();
        }

        /// <summary>Rayon du cercle extérieur : la place des libellés du haut et du bas est réservée dans le carré.</summary>
        float Rayon => taille / 2 - ECART - LIB_H;

        void Dessiner(MeshGenerationContext mgc)
        {
            var c = new Vector2(marge + taille / 2, taille / 2); float R = Rayon; var p = mgc.painter2D; int n = v.Length;
            if (R <= 0 || n < 3) return;
            Vector2 Pt(int i, float f) { float a = -Mathf.PI / 2 + i * 2 * Mathf.PI / n; return c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * R * f; }
            p.lineWidth = 1; p.strokeColor = new Color(1, 1, 1, .08f);
            foreach (var f in new[] { .25f, .5f, .75f, 1f }) { p.BeginPath(); p.MoveTo(Pt(0, f)); for (int i = 1; i < n; i++) p.LineTo(Pt(i, f)); p.ClosePath(); p.Stroke(); }
            for (int i = 0; i < n; i++) { p.BeginPath(); p.MoveTo(c); p.LineTo(Pt(i, 1)); p.Stroke(); }
            p.fillColor = Dessin.A(col, .28f); p.strokeColor = col; p.lineWidth = 2;
            p.BeginPath(); p.MoveTo(Pt(0, Mathf.Clamp01((float)v[0] / 20f) * k)); for (int i = 1; i < n; i++) p.LineTo(Pt(i, Mathf.Clamp01((float)v[i] / 20f) * k)); p.ClosePath(); p.Fill(); p.Stroke();
            p.fillColor = col;
            for (int i = 0; i < n; i++) { p.BeginPath(); p.Arc(Pt(i, Mathf.Clamp01((float)v[i] / 20f) * k), 3, Angle.Degrees(0), Angle.Degrees(360)); p.Fill(); }
        }
    }
}
