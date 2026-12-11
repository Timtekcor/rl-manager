using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Kickdrive.Coeur.Commun;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// SYSTÈME DE DESIGN (passe AAA, guide complet : /home/user/equipe/systeme-design.md ; styles : Theme/Composants.uss).
    /// Composants communs à tous les écrans. Règles : jamais de taille de texte en dur (classes t-* ou variables --t-* de
    /// Theme/Kickdrive.uss) ; un KPI a toujours un contexte (delta, rang ou série) ; un état vide a une icône, une phrase et une action ;
    /// un contrôle désactivé dit pourquoi (cadenas et infobulle) ; tout ce qui se clique est atteignable au clavier et à la manette.
    ///
    ///   Composants.Kpi(parent, "46,5", "Budget", unite: "k€", delta: +1.2, deltaTexte: "+1,2 k€ cette semaine", rang: "3e/16", serie: s);
    ///   Composants.EtatVide(parent, "vide", "Aucun match joué : la forme apparaîtra après votre premier match.", "Jouer", () => ...);
    ///   Composants.Section(carte, "Pouls de l'équipe", "Tout voir", () => ...);      // surtitre en capitales + action à droite
    ///   parent.Add(new Sparkline(valeurs));                                            // 48 × 16, dernier point marqué
    ///   Composants.PastilleNote(parent, 82);                                           // note sur 99 : ≥ 80 vert, 65-79 encre, < 65 gris
    ///   Composants.BarreComparaison(parent, "Tirs", 12, 8, "12", "8");                // barres en miroir, la valeur gagnante en gras
    ///   Composants.Delta(parent, -2.3, "−2,3 k€", hausseBonne: true);                  // ▼ −2,3 k€ en --bad
    ///   Composants.Onglets(parent, "fin.vue", new[] { "Mois", "Saison" }, actif, i => ...); // un seul composant d'onglets
    ///   Composants.Cliquable(carte, () => ...); Composants.Choisir(carte, vrai);        // survol, focus, sélection cohérents
    ///   Composants.Desactiver(bouton, "Budget insuffisant (il manque 3 k€)");          // cadenas + infobulle, contraste ≥ 3:1
    ///   L(parent, Composants.Tab("1 250"), "t-num");                                   // chiffres à chasse fixe
    ///   Composants.Forme(parent, S.Form);                                              // forme récente : 5 pastilles V/N/D, la plus récente à droite
    ///   Composants.Ellipse(label);                                                     // une ligne, texte complet en infobulle
    ///   var sv = Composants.Defilement(parent);                                        // zone qui défile : fondu haut/bas + barre fine (auto sur toute ScrollView)
    ///   Composants.Segmente(parent, new[] { "Tout", "Mon club" }, actif, i => ...);    // bouton segmenté, sélection à l'accent
    ///   var r = Composants.Rangee(parent); El(r, "carte"); El(r, "carte", "ds-x2");   // cartes de même hauteur et largeur, alignées en haut
    /// Profondeur (élévation 1 à 3), anneau de focus et infobulles sont posés automatiquement (Ui.El, Anim.Entree) : rien à appeler.
    /// Densité automatique (passe 13, Densite dans Defilement.cs) : la ScrollView « .ecran » de chaque écran se serre seule quand son
    /// contenu dépasse (.ds-auto-1 puis .ds-auto-2, puis rangée coupée repoussée sous le pli) : ajouter dans SON USS des règles
    /// « .ds-auto-1 .mon-bloc { … } » pour ses blocs hauts (héros, graphiques, lignes de tableau) ; Densite.Sur(sv, "cle") pour une
    /// fenêtre ou un tiroir qui défile ; classe « ds-auto-non » sur la ScrollView pour refuser.
    /// </summary>
    public static class Composants
    {
        /// <summary>
        /// Mise en page compacte (passe 11, jury 10) : vrai quand le panneau fait moins de 900 px LOGIQUES de haut (1280×720 et
        /// fenêtres basses ; 1600×900 n'est pas compact). La racine porte alors la classe <c>compact</c> (Jeu.TaillePanneau) :
        /// préférer les règles USS <c>.compact .ma-classe</c>, qui suivent un redimensionnement ; ce booléen sert aux choix de
        /// construction (nombre de lignes montrées…), relus à la prochaine construction de l'écran.
        /// </summary>
        public static bool Compact => Jeu.I?.Calque?.ClassListContains("compact") == true;

        /* ---------- chiffres ---------- */

        static readonly Regex CHIFFRES = new Regex(@"<[^>]*>|\d+");

        /// <summary>Chiffres à chasse fixe (USS n'a pas font-feature-settings) : chaque suite de chiffres passe en &lt;mspace&gt;, les
        /// séparateurs gardent leur largeur. Pour les colonnes de nombres et les compteurs (pas de tremblement quand la valeur change).</summary>
        /// Idempotent et sûr partout (jury 6 : « <mspace=0.58em>0 » affiché en brut dans la Boutique, Tab appliqué deux fois réécrivait
        /// les chiffres DE LA BALISE) : un texte déjà balisé ressort tel quel, et les chiffres à l'intérieur d'une balise ne sont jamais touchés.
        public static string Tab(string s)
        {
            if (string.IsNullOrEmpty(s) || s.IndexOf("<mspace", StringComparison.Ordinal) >= 0) return s;
            return CHIFFRES.Replace(s, m => m.Value[0] == '<' ? m.Value : "<mspace=0.58em>" + m.Value + "</mspace>");
        }

        /// <summary>Le texte sans ses balises de texte riche (infobulles, mesures).</summary>
        public static string SansBalises(string s) => string.IsNullOrEmpty(s) || s.IndexOf('<') < 0 ? s : BALISES.Replace(s, "");
        static readonly Regex BALISES = new Regex(@"</?(mspace|b|i|color|size|alpha|u|s|sup|sub|mark|noparse|nobr|cspace|voffset|font-weight)(=[^>]*)?>");

        /// <summary>Label de chiffres à chasse fixe : texte enrichi toujours actif (sinon la balise s'afficherait en brut).</summary>
        public static Label LabelTab(string s) => new Label(Tab(s)) { enableRichText = true };

        /// <summary>Une seule ligne, ellipse si le texte ne tient pas, et le texte complet en infobulle (souris ou focus manette).</summary>
        static readonly Regex ELI_DU = new Regex(@"\b([Dd])e (Major|Mondial)\b"), ELI_AU = new Regex(@"\b([Àà]) (Major|Mondial)\b"),
            ELI_OPEN = new Regex(@"\b([Dd])e (Open)\b"), ELI_LE = new Regex(@"\b([Ll])e (Open)\b");
        /// <summary>
        /// Jury 11 (n° 61) : les textes générés posent le nom d'une épreuve derrière « de » (« champion de {e} ») et donnaient « champion de
        /// Major de printemps ». En français : « du Major », « au Mondial », « de l’Open 1 », « l’Open 2c2 ». Sans effet dans une autre langue.
        /// </summary>
        public static string Elision(string t)
        {
            if (string.IsNullOrEmpty(t) || Langue.Code != "fr") return t;
            if (t.IndexOf("Major", StringComparison.Ordinal) < 0 && t.IndexOf("Mondial", StringComparison.Ordinal) < 0 && t.IndexOf("Open", StringComparison.Ordinal) < 0) return t;
            t = ELI_DU.Replace(t, m => (m.Groups[1].Value == "D" ? "Du " : "du ") + m.Groups[2].Value);
            t = ELI_AU.Replace(t, m => (m.Groups[1].Value == "À" ? "Au " : "au ") + m.Groups[2].Value);
            t = ELI_OPEN.Replace(t, m => m.Groups[1].Value + "e l’" + m.Groups[2].Value);
            return ELI_LE.Replace(t, m => m.Groups[1].Value + "’" + m.Groups[2].Value);
        }

        public static Label Ellipse(Label l)
        {
            if (l == null) return null;
            l.AddToClassList("t-une-ligne"); l.tooltip = SansBalises(l.text);
            return l;
        }

        /* ---------- couleurs d'équipe ---------- */

        /// <summary>
        /// LA source unique de la couleur d'un club (celle de son écusson : Medaillon.Couleurs, blason choisi compris pour le vôtre).
        /// Tout liseré, filet ou fond aux couleurs d'un club la prend ici, jamais dans Equipe.Col directement.
        /// </summary>
        public static Color CouleurClub(string equipe, bool seconde = false)
        {
            var (c0, c1, _) = Medaillon.Couleurs(equipe);
            return Dessin.Couleur(seconde ? c1 : c0, seconde ? Dessin.Bleu : Dessin.Club);
        }

        /* ---------- forme récente ---------- */

        /// <summary>
        /// LE composant de forme récente (jury 8, transversal 4 : carrés vides au Bureau, ronds en Compétition, carrés rouges en
        /// Conférence) : <paramref name="n"/> pastilles carrées V / N / D (lettre ET couleur : --victoire, --mute, --defaite), de la
        /// plus ancienne à la plus récente (à droite, soulignée). Sans série jouée : n cases vides et <paramref name="vide"/> à droite
        /// (par défaut « Pas encore de série jouée »). <paramref name="forme"/> : S.Form (« V »/« N »/« D », la plus récente en
        /// premier). <paramref name="petite"/> : 22 px au lieu de 28 (lignes de tableau, en-têtes de fenêtre).
        /// </summary>
        public static VisualElement Forme(VisualElement parent, IList<string> forme, string vide = null, int n = 5, bool petite = false)
        {
            var f = new VisualElement(); f.AddToClassList("ds-forme"); if (petite) f.AddToClassList("ds-forme-p");
            f.pickingMode = PickingMode.Ignore;
            var racine = f;
            var l = new List<string>();
            if (forme != null) for (int i = Math.Min(n, forme.Count) - 1; i >= 0; i--) l.Add(forme[i]);
            if (l.Count == 0)
            {
                // jury 9 (n° 68, Accueil et Bureau) : plus de rangée de n carrés vides (« forme cassée ») : un état vide propre, une
                // plaque à la hauteur des pastilles avec le pictogramme des compétitions et la phrase qui dit quand vient la première série
                f.AddToClassList("ds-forme-vide");
                var pl = new VisualElement(); pl.AddToClassList("ds-forme-attente"); pl.pickingMode = PickingMode.Ignore; f.Add(pl);
                var ic = new Icone("comp", 16); ic.pickingMode = PickingMode.Ignore; ic.AddToClassList("ds-forme-ic"); pl.Add(ic);
                f = pl;
                var lg = new Label(Typo(vide ?? T("u.ds.forme.vide"))); lg.AddToClassList("t-legende"); lg.AddToClassList("ds-forme-l"); lg.pickingMode = PickingMode.Ignore;
                f.Add(lg);
            }
            else
            {
                f.pickingMode = PickingMode.Position;
                f.tooltip = T("u.ds.forme.info", ("n", l.Count));
                for (int i = 0; i < l.Count; i++)
                {
                    string r = l[i] == "V" || l[i] == "W" ? "v" : l[i] == "N" ? "n" : "d";
                    var c = new Label(T("u.ds.forme.l" + r)); c.AddToClassList("ds-fm"); c.AddToClassList(r);
                    if (i == l.Count - 1) c.AddToClassList("dernier");
                    c.pickingMode = PickingMode.Ignore;
                    f.Add(c);
                }
            }
            parent?.Add(racine);
            return racine;
        }

        /* ---------- delta, KPI ---------- */


        /// <summary>
        /// Delta coloré avec sa forme (jamais la couleur seule) : ▲ en --good si la hausse est bonne, ▼ en --bad, = en --mute pour 0.
        /// <paramref name="hausseBonne"/> faux pour une dépense, une fatigue, un rang (une hausse y est mauvaise).
        /// </summary>
        public static Label Delta(VisualElement parent, double delta, string texte, bool hausseBonne = true)
        {
            string forme = delta > 0 ? "▲" : delta < 0 ? "▼" : "=";
            string cl = delta == 0 ? "ds-delta-nul" : (delta > 0) == hausseBonne ? "ds-delta-bon" : "ds-delta-mauvais";
            var l = new Label(forme + " " + Langue.Affiche(texte ?? "")) { enableRichText = true };
            l.AddToClassList("ds-delta"); l.AddToClassList(cl);
            parent?.Add(l);
            return l;
        }

        /// <summary>
        /// KPI de carte : surtitre, valeur en Chakra Petch (chasse fixe) avec son unité en gris, puis UNE ligne de contexte :
        /// delta (▲▼), rang (« 3e/16 ») et/ou tendance (sparkline des 5 dernières valeurs). Sans aucun contexte, le KPI affiche
        /// « — » en contexte : écrire plutôt une phrase (<paramref name="note"/>). <paramref name="heros"/> : afficheur (un par écran).
        /// </summary>
        public static VisualElement Kpi(VisualElement parent, string valeur, string libelle, string unite = null, double? delta = null,
            string deltaTexte = null, bool hausseBonne = true, string rang = null, IList<double> serie = null, string note = null, bool heros = false)
        {
            var k = El("ds-kpi"); Profondeur.Poser(k, 1);
            var s = new Label(Typo(libelle ?? "").ToUpperInvariant()); s.AddToClassList("t-surtitre"); s.AddToClassList("ds-kpi-l"); k.Add(s);
            s.tooltip = Typo(libelle ?? ""); // libellé sur UNE ligne (jury 6, D2) : s'il est coupé quand même, le texte complet reste en infobulle
            var lv = El(k, "ds-kpi-ligne");
            var v = LabelTab(Langue.Affiche(valeur ?? "—")); v.AddToClassList(heros ? "t-affiche" : "t-ecran"); v.AddToClassList("ds-kpi-v"); lv.Add(v);
            if (!string.IsNullOrEmpty(unite)) { var u = new Label(unite); u.AddToClassList("ds-kpi-u"); lv.Add(u); }
            var ctx = El(k, "ds-kpi-ctx");
            bool rien = true;
            if (delta.HasValue) { Delta(ctx, delta.Value, deltaTexte ?? Langue.Affiche(delta.Value.ToString("+0.#;−0.#;0")), hausseBonne); rien = false; }
            if (!string.IsNullOrEmpty(rang)) { var r = LabelTab(rang); r.AddToClassList("ds-kpi-rang"); ctx.Add(r); rien = false; }
            if (serie != null && serie.Count >= 2) { var sp = new Sparkline(serie); sp.AddToClassList("ds-kpi-sp"); ctx.Add(sp); rien = false; }
            if (!string.IsNullOrEmpty(note)) { var n = new Label(Typo(note)); n.AddToClassList("t-legende"); n.AddToClassList("ds-kpi-note"); ctx.Add(n); rien = false; }
            if (rien) ctx.style.display = DisplayStyle.None;
            parent?.Add(k);
            return k;
        }

        /* ---------- états vides ---------- */

        /// <summary>
        /// État vide (marqueur 11) : pictogramme de 48 px (clé de Icone.ICON : « vide », « oeil-barre », « cadenas », « info »,
        /// ou une clé d'onglet), une phrase qui dit POURQUOI c'est vide, et l'action qui le remplit. Jamais « Aucune donnée ».
        /// </summary>
        public static VisualElement EtatVide(VisualElement parent, string icone, string phrase, string action = null, Action quoi = null)
        {
            var e = El("ds-vide");
            var ic = new Icone(string.IsNullOrEmpty(icone) ? "vide" : icone, 48); ic.AddToClassList("ds-vide-i"); e.Add(ic);
            var l = new Label(Typo(phrase ?? "")); l.AddToClassList("t-corps"); l.AddToClassList("ds-vide-t"); e.Add(l);
            if (!string.IsNullOrEmpty(action) && quoi != null) B(e, action, quoi, "btn", "s", "ds-vide-b");
            parent?.Add(e);
            return e;
        }

        /* ---------- en-tête de section ---------- */

        /// <summary>
        /// Exemple (placeholder) d'un champ de texte, toujours en gris (passe 13, jury 12 n° 25 et 50 : « Tapez votre pseudo » blanc
        /// comme une valeur saisie) : la classe « ds-champ-vide » suit la valeur, quel que soit le nom de classe interne d'Unity.
        /// </summary>
        public static TextField Exemple(TextField tf, string texte)
        {
            if (tf == null) return null;
            tf.textEdition.placeholder = texte;
            void Maj() => tf.EnableInClassList("ds-champ-vide", string.IsNullOrEmpty(tf.value));
            Maj(); tf.RegisterValueChangedCallback(_ => Maj());
            return tf;
        }

        /// <summary>En-tête de section ou de carte : surtitre (16, capitales espacées, gris), filet, et une action discrète à droite.</summary>
        public static VisualElement Section(VisualElement parent, string titre, string action = null, Action quoi = null)
        {
            var t = El("ds-section");
            var l = new Label(Typo(titre ?? "").ToUpperInvariant()); l.AddToClassList("t-surtitre"); l.AddToClassList("ds-section-t"); t.Add(l);
            El(t, "ds-section-filet");
            if (!string.IsNullOrEmpty(action) && quoi != null) B(t, action + " →", quoi, "lien", "ds-section-a");
            parent?.Add(t);
            return t;
        }

        /* ---------- notes ---------- */

        /// <summary>Pastille de note (sur 99) : ≥ 80 --good, 65 à 79 --ink, sous 65 --mute ; chiffres à chasse fixe.</summary>
        public static Label PastilleNote(VisualElement parent, int note, bool grande = false)
        {
            var l = LabelTab(note.ToString());
            l.AddToClassList("ds-note"); l.AddToClassList(note >= 80 ? "ds-note-haut" : note >= 65 ? "ds-note-moy" : "ds-note-bas");
            if (grande) l.AddToClassList("ds-note-g");
            parent?.Add(l);
            return l;
        }

        /* ---------- comparaison ---------- */

        /// <summary>
        /// Ligne de comparaison en miroir (fin de manche, comparaison de joueurs) : valeur A, barre A qui part du centre vers la gauche,
        /// libellé au centre, barre B vers la droite, valeur B. La valeur gagnante en encre et en gras, l'autre en gris.
        /// <paramref name="plusEstMieux"/> faux pour des buts encaissés, des démolitions subies.
        /// </summary>
        public static VisualElement BarreComparaison(VisualElement parent, string libelle, double a, double b, string texteA = null, string texteB = null,
            bool plusEstMieux = true, Color? couleurA = null, Color? couleurB = null)
        {
            var l = El("ds-cmp");
            double max = Math.Max(Math.Abs(a), Math.Abs(b)); if (max <= 0) max = 1;
            bool aGagne = plusEstMieux ? a > b : a < b, bGagne = plusEstMieux ? b > a : b < a;
            var va = LabelTab(texteA ?? Langue.Affiche(a.ToString("0.#"))); va.AddToClassList("ds-cmp-v"); va.AddToClassList("ds-cmp-va"); if (aGagne) va.AddToClassList("ds-cmp-gagne"); l.Add(va);
            var ga = El(l, "ds-cmp-piste", "ds-cmp-pa");
            var ba = El(ga, "ds-cmp-b"); ba.style.width = Length.Percent((float)(Math.Abs(a) / max * 100)); ba.style.backgroundColor = couleurA ?? Regie.Bon;
            if (!aGagne) ba.AddToClassList("ds-cmp-perd");
            var lb = new Label(Typo(libelle ?? "")); lb.AddToClassList("ds-cmp-l"); l.Add(lb);
            var gb = El(l, "ds-cmp-piste");
            var bb = El(gb, "ds-cmp-b"); bb.style.width = Length.Percent((float)(Math.Abs(b) / max * 100)); bb.style.backgroundColor = couleurB ?? new Color32(0xa9, 0xb4, 0xc8, 0xff);
            if (!bGagne) bb.AddToClassList("ds-cmp-perd");
            var vb = LabelTab(texteB ?? Langue.Affiche(b.ToString("0.#"))); vb.AddToClassList("ds-cmp-v"); if (bGagne) vb.AddToClassList("ds-cmp-gagne"); l.Add(vb);
            parent?.Add(l);
            return l;
        }

        /* ---------- onglets ---------- */

        static readonly Dictionary<string, int> ONGLET_VU = new Dictionary<string, int>();

        /// <summary>
        /// LE composant d'onglets (troisième niveau de navigation interdit : au-delà, des filtres en pastilles). Onglets en texte,
        /// indicateur souligné qui glisse de l'ancien onglet au nouveau en 200 ms (même après une reconstruction de l'écran : la
        /// position est retenue par <paramref name="cle"/>). Un compteur facultatif par onglet (<paramref name="comptes"/>).
        /// </summary>
        public static VisualElement Onglets(VisualElement parent, string cle, IList<string> noms, int actif, Action<int> choix, IList<int> comptes = null)
        {
            var o = El("ds-onglets");
            var boutons = new List<Button>();
            for (int i = 0; i < noms.Count; i++)
            {
                int ii = i;
                var b = B(o, noms[i], () => { if (ii != actif) choix?.Invoke(ii); }, "ds-onglet");
                if (comptes != null && i < comptes.Count && comptes[i] > 0) { var n = LabelTab(comptes[i].ToString()); n.AddToClassList("ds-onglet-n"); b.Add(n); }
                if (i == actif) b.AddToClassList("on");
                boutons.Add(b);
            }
            var ind = El(o, "ds-onglets-ind"); ind.pickingMode = PickingMode.Ignore; ind.usageHints = UsageHints.DynamicTransform;
            int avant = cle != null && ONGLET_VU.TryGetValue(cle, out var av) ? av : actif;
            if (cle != null) ONGLET_VU[cle] = actif;
            bool place = false;
            o.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                if (actif < 0 || actif >= boutons.Count) { ind.style.display = DisplayStyle.None; return; }
                var cible = boutons[actif].layout; if (float.IsNaN(cible.width) || cible.width <= 0) return;
                ind.style.width = cible.width;
                if (!place && avant != actif && avant >= 0 && avant < boutons.Count && !FondArene.Reduit)
                {
                    // part de l'ancien onglet, puis glisse (transition sur translate, Theme/Composants.uss)
                    ind.AddToClassList("fixe"); ind.style.translate = new Translate(boutons[avant].layout.x, 0);
                    ind.schedule.Execute(() => { ind.RemoveFromClassList("fixe"); ind.style.translate = new Translate(boutons[actif].layout.x, 0); }).StartingIn(16);
                }
                else ind.style.translate = new Translate(cible.x, 0);
                place = true;
            });
            parent?.Add(o);
            return o;
        }

        /// <summary>
        /// LE bouton segmenté (choix exclusif dans un écran : vue, filtre, réglage) : style .seg unique, sélection à la couleur
        /// d'accent du thème (fond --club 14 %, liseré --club, texte --ink), comme les onglets et les pastilles de filtre ;
        /// gauche/droite passent d'un choix à l'autre à la manette (NavManette.Segments). Rend le conteneur .seg.
        /// </summary>
        public static VisualElement Segmente(VisualElement parent, IList<string> noms, int actif, Action<int> choix, params string[] classes)
        {
            var s = El("seg");
            foreach (var c in classes) s.AddToClassList(c);
            for (int i = 0; i < noms.Count; i++)
            {
                int ii = i;
                var b = B(s, noms[i], () => { if (ii != actif) choix?.Invoke(ii); }, "seg-b");
                if (i == actif) b.AddToClassList("on");
            }
            parent?.Add(s);
            return s;
        }

        /// <summary>
        /// Zone qui défile verticalement, SIGNALÉE : fondu en bas tant qu'il reste du contenu (en haut une fois défilé), barre fine à
        /// droite, jamais de barre horizontale ni de barre native. Rend la ScrollView (ajouter le contenu dedans).
        /// Les ScrollView verticales existantes le reçoivent aussi automatiquement (FonduDefilement.Poser) ; Defiler(sv) le force.
        /// </summary>
        public static ScrollView Defilement(VisualElement parent, params string[] classes)
        {
            var sv = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            sv.AddToClassList("ds-defil");
            foreach (var c in classes) sv.AddToClassList(c);
            parent?.Add(sv);
            return FonduDefilement.Sur(sv);
        }

        static readonly Dictionary<string, Texture2D> voiles = new Dictionary<string, Texture2D>();

        /// <summary>
        /// Voile dégradé en IMAGE (jury 9 : un dégradé en couleurs de sommets se mélange en espace linéaire et ne se voit presque pas) :
        /// texture 64 px générée en code, couleur <paramref name="c"/>, Bilinear, Clamp. <paramref name="sombre"/> = assombrissement
        /// PERÇU visé (0 à 1) : plein de 0 à <paramref name="debut"/>, puis il s'efface en douceur jusqu'à <paramref name="fin"/>
        /// (fractions mesurées depuis le bord de départ : la gauche si <paramref name="horizontal"/>, sinon le BAS). Renvoie une Image
        /// en position absolue sur tout le parent (pickingMode Ignore), à insérer où il faut.
        /// </summary>
        public static Image Voile(Color c, bool horizontal, float sombre, float debut, float fin)
        {
            Color32 k = c;
            string cle = $"{k.r},{k.g},{k.b},{horizontal},{sombre:F3},{debut:F3},{fin:F3}";
            if (!voiles.TryGetValue(cle, out var t) || t == null)
            {
                const int N = 64;
                t = new Texture2D(horizontal ? N : 1, horizontal ? 1 : N, TextureFormat.RGBA32, false, false)
                { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave, name = "Voile" };
                var px = new Color32[N];
                for (int i = 0; i < N; i++)
                {
                    // horizontal : i = 0 à gauche ; vertical : i = 0 en BAS (convention des textures), donc dans les deux cas depuis le bord
                    float x = (i + .5f) / N;
                    float u = Mathf.Clamp01((x - debut) / Mathf.Max(.001f, fin - debut));
                    float p = sombre * (1 - u * u * (3 - 2 * u));
                    float a = 1 - Mathf.Pow(1 - Mathf.Clamp01(p), 2.2f);
                    px[i] = new Color32(k.r, k.g, k.b, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255));
                }
                t.SetPixels32(px); t.Apply(false, true);
                voiles[cle] = t;
            }
            var im = new Image { image = t, scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore };
            im.style.position = Position.Absolute; im.style.left = 0; im.style.top = 0; im.style.right = 0; im.style.bottom = 0;
            return im;
        }

        /// <summary>Pose le signal de défilement sur une ScrollView existante (barres natives masquées).</summary>
        public static ScrollView Defiler(ScrollView sv)
        {
            if (sv == null) return null;
            sv.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            return FonduDefilement.Sur(sv);
        }

        /// <summary>
        /// Rangée de cartes de même hauteur et de même largeur, alignées en haut, 16 px entre elles (classe .ds-rangee) : y mettre
        /// des El(..., "carte") ; une carte qui doit compter double reçoit la classe .ds-x2.
        /// </summary>
        public static VisualElement Rangee(VisualElement parent, params string[] classes)
        {
            var r = El(parent, "ds-rangee");
            foreach (var c in classes) r.AddToClassList(c);
            return r;
        }

        /* ---------- états des contrôles ---------- */

        /// <summary>
        /// Rend un élément (carte, ligne de liste) cliquable de façon cohérente : survol (fond --s3, monte de 2 px, 150 ms), appui
        /// (0,98), focus clavier et manette (anneau blanc automatique), validation par clic, Entrée ou bouton A.
        /// </summary>
        public static VisualElement Cliquable(VisualElement e, Action action)
        {
            if (e == null) return null;
            e.AddToClassList("ds-cliquable"); e.focusable = true; e.tabIndex = 0;
            e.RegisterCallback<ClickEvent>(_ => { if (e.enabledInHierarchy) { Kickdrive.Spectacle.Sons.Ui("clic"); action?.Invoke(); } });
            e.RegisterCallback<NavigationSubmitEvent>(ev => { if (e.enabledInHierarchy) { Kickdrive.Spectacle.Sons.Ui("clic"); action?.Invoke(); ev.StopPropagation(); } });
            return e;
        }

        /// <summary>Sélection (distincte du focus) : barre d'accent --club de 3 px à gauche et fond --club à 12 %.</summary>
        public static void Choisir(VisualElement e, bool oui) => e?.EnableInClassList("ds-choisi", oui);

        /// <summary>
        /// Désactive un bouton en disant pourquoi : cadenas devant le texte, gris lisible (≥ 3:1, pas une simple opacité) et la raison
        /// en infobulle au survol ou au focus. À la place de SetEnabled(false) seul.
        /// </summary>
        public static Button Desactiver(Button b, string raison)
        {
            if (b == null) return null;
            b.SetEnabled(false); b.AddToClassList("ds-off");
            if (!string.IsNullOrEmpty(raison)) b.tooltip = Typo(raison);
            if (b.Q(className: "ds-cadenas") == null) { var c = new Icone("cadenas", 16); c.AddToClassList("ds-cadenas"); b.Insert(0, c); }
            return b;
        }

        /* ---------- installation automatique (appelée par Anim.Entree) ---------- */

        /// <summary>Pose une fois par panneau l'anneau de focus et les infobulles (à l'affichage du premier écran).</summary>
        public static void Installer(VisualElement v)
        {
            var racine = v?.panel?.visualTree; if (racine == null || racine.Q(className: "ds-couche") != null) return;
            var couche = new VisualElement { pickingMode = PickingMode.Ignore }; couche.AddToClassList("ds-couche"); couche.AddToClassList("plein");
            racine.Add(couche);
            AnneauFocus.Installer(racine, couche);
            Infobulle.Installer(racine, couche);
        }
    }

    /// <summary>
    /// Ombre et matière sans box-shadow (playbook §2.4) : élévation 1 (carte posée : ombre courte), 2 (carte en relief, panneau
    /// héros, carte survolée) et 3 (fenêtre, toast, menu : ombre large). Dessinée par generateVisualContent en « neuf tranches »
    /// (anneaux de sommets dont l'alpha décroît vers l'extérieur, plus long sous la carte que dessus), plus un dégradé de lumière
    /// léger dans le haut de la carte. Rien à poser à la main : Ui.El le fait pour .carte (1), .verre et .elev-2 (2), .fen-box (3).
    /// Le liseré clair du haut et sombre du bas sont en USS (--lis-haut, --lis-bas).
    /// </summary>
    public static class Profondeur
    {
        /// <summary>Élévation d'après les classes d'un élément tout juste créé (0 : aucune).</summary>
        public static int Niveau(IEnumerable<string> classes)
        {
            int n = 0;
            foreach (var c in classes)
            {
                if (c == "fen-box" || c == "elev-3") return 3;
                if (c == "verre" || c == "elev-2") n = Math.Max(n, 2);
                else if (c == "carte" || c == "elev-1") n = Math.Max(n, 1);
            }
            return n;
        }

        /// <summary>Pose la profondeur (idempotent). Le niveau peut changer ensuite par les classes elev-1/2/3.</summary>
        public static void Poser(VisualElement e, int niveau)
        {
            if (e == null || niveau <= 0 || e.ClassListContains("elev")) return;
            e.AddToClassList("elev"); e.AddToClassList("elev-" + niveau);
            e.generateVisualContent += Peindre;
        }

        static void Peindre(MeshGenerationContext mgc)
        {
            var e = mgc.visualElement; if (e == null) return;
            float w = e.layout.width, h = e.layout.height;
            if (float.IsNaN(w) || float.IsNaN(h) || w < 8 || h < 8) return;
            int n = e.ClassListContains("elev-3") ? 3 : e.ClassListContains("elev-2") ? 2 : 1;
            var rs = e.resolvedStyle;
            float rTL = R(rs.borderTopLeftRadius, w, h), rTR = R(rs.borderTopRightRadius, w, h), rBR = R(rs.borderBottomRightRadius, w, h), rBL = R(rs.borderBottomLeftRadius, w, h);
            // étendue, opacité au bord, décalage vers le bas
            float et = n == 3 ? 30 : n == 2 ? 16 : 8, a = n == 3 ? .55f : n == 2 ? .36f : .22f, d = n == 3 ? 10 : n == 2 ? 6 : 3;
            if (rs.opacity > 0) Ombre(mgc, w, h, rTL, rTR, rBR, rBL, et, a, d);
            Lumiere(mgc, w, h, rTL, rTR, Mathf.Max(1, rs.borderTopWidth));
        }

        static float R(float r, float w, float h) => float.IsNaN(r) ? 0 : Mathf.Clamp(r, 0, Mathf.Min(w, h) / 2);

        const int SEG = 6;
        static readonly float[] ANNEAUX = { 0f, .3f, 1f }, ALPHAS = { 1f, .42f, 0f };

        static void Ombre(MeshGenerationContext mgc, float w, float h, float rTL, float rTR, float rBR, float rBL, float et, float a, float d)
        {
            // contour : 4 coins de SEG+1 points, normales sortantes (coin carré : éventail arrondi quand même, l'ombre reste douce)
            int m = 4 * (SEG + 1), k = ANNEAUX.Length;
            var pts = new Vector2[m]; var nor = new Vector2[m];
            int i = 0;
            void Coin(Vector2 c, float r, float a0)
            {
                for (int s = 0; s <= SEG; s++)
                {
                    float t = (a0 + 90f * s / SEG) * Mathf.Deg2Rad; var nn = new Vector2(Mathf.Cos(t), Mathf.Sin(t));
                    pts[i] = c + nn * r; nor[i] = nn; i++;
                }
            }
            Coin(new Vector2(rTL, rTL), rTL, 180); Coin(new Vector2(w - rTR, rTR), rTR, 270);
            Coin(new Vector2(w - rBR, h - rBR), rBR, 0); Coin(new Vector2(rBL, h - rBL), rBL, 90);
            var md = mgc.Allocate(m * k, m * (k - 1) * 6);
            for (int r = 0; r < k; r++)
                for (int j = 0; j < m; j++)
                {
                    float f = ANNEAUX[r]; var nn = nor[j];
                    // plus long sous la carte (lumière du haut), plus court au-dessus
                    float ey = nn.y > 0 ? et + d : Mathf.Max(2, et - d);
                    var p = pts[j] + new Vector2(nn.x * et * f, nn.y * ey * f);
                    md.SetNextVertex(new Vertex { position = new Vector3(p.x, p.y, Vertex.nearZ), tint = new Color(0, 0, 0, a * ALPHAS[r]) });
                }
            for (int r = 0; r < k - 1; r++)
                for (int j = 0; j < m; j++)
                {
                    int j2 = (j + 1) % m;
                    ushort p0 = (ushort)(r * m + j), p1 = (ushort)(r * m + j2), p2 = (ushort)((r + 1) * m + j2), p3 = (ushort)((r + 1) * m + j);
                    md.SetNextIndex(p0); md.SetNextIndex(p1); md.SetNextIndex(p2);
                    md.SetNextIndex(p0); md.SetNextIndex(p2); md.SetNextIndex(p3);
                }
        }

        /// <summary>Dégradé de lumière dans le haut de la carte (blanc 5 % → 0 sur 55 % de la hauteur), qui suit les coins arrondis.</summary>
        static void Lumiere(MeshGenerationContext mgc, float w, float h, float rTL, float rTR, float bord)
        {
            float y0 = bord, y1 = Mathf.Min(h * .55f, 220);
            if (y1 <= y0 + 2) return;
            var ys = new List<float> { y0 };
            float rc = Mathf.Max(rTL, rTR);
            for (int s = 1; s <= 4; s++) { float y = rc * s / 4f; if (y > y0 && y < y1) ys.Add(y); }
            ys.Add(y1);
            var md = mgc.Allocate(ys.Count * 2, (ys.Count - 1) * 6);
            foreach (var y in ys)
            {
                float al = .05f * (1 - (y - y0) / (y1 - y0));
                float xg = Retrait(rTL, y) + bord, xd = w - Retrait(rTR, y) - bord;
                if (xd < xg) xd = xg;
                md.SetNextVertex(new Vertex { position = new Vector3(xg, y, Vertex.nearZ), tint = new Color(1, 1, 1, al) });
                md.SetNextVertex(new Vertex { position = new Vector3(xd, y, Vertex.nearZ), tint = new Color(1, 1, 1, al) });
            }
            for (int s = 0; s < ys.Count - 1; s++)
            {
                ushort a = (ushort)(s * 2), b = (ushort)(s * 2 + 1), c = (ushort)(s * 2 + 3), dd = (ushort)(s * 2 + 2);
                md.SetNextIndex(a); md.SetNextIndex(b); md.SetNextIndex(c);
                md.SetNextIndex(a); md.SetNextIndex(c); md.SetNextIndex(dd);
            }
        }

        static float Retrait(float r, float y) { if (r <= 0 || y >= r) return 0; float dy = r - y; return r - Mathf.Sqrt(Mathf.Max(0, r * r - dy * dy)); }
    }

    /// <summary>
    /// Anneau de focus (playbook §2.5, XAG 113) : USS n'a pas d'outline, donc UN anneau de 2 px --focus, décalé de 3 px, posé sur
    /// une couche au-dessus de tout et qui suit l'élément qui a le focus. Visible seulement quand on navigue au clavier ou à la
    /// manette (pas après un clic de souris). Suit aussi le défilement (vérifié toutes les 50 ms, un seul élément).
    /// </summary>
    static class AnneauFocus
    {
        static VisualElement anneau, cible;
        static bool clavier;

        public static void Installer(VisualElement racine, VisualElement couche)
        {
            anneau = new VisualElement { pickingMode = PickingMode.Ignore }; anneau.AddToClassList("ds-anneau");
            anneau.usageHints = UsageHints.DynamicTransform; anneau.style.display = DisplayStyle.None;
            // passe 16 (jury 15 : « focus clavier peu visible ») : anneau d'accent de 3 px doublé d'un filet sombre intérieur
            // (lisible sur un fond clair comme sur une carte sombre) et d'un halo extérieur léger (Composants.uss)
            var halo = new VisualElement { pickingMode = PickingMode.Ignore }; halo.AddToClassList("ds-anneau-halo"); anneau.Add(halo);
            var filet = new VisualElement { pickingMode = PickingMode.Ignore }; filet.AddToClassList("ds-anneau-i"); anneau.Add(filet);
            couche.Add(anneau);
            racine.RegisterCallback<FocusInEvent>(e => { cible = e.target as VisualElement; Maj(); }, TrickleDown.TrickleDown);
            racine.RegisterCallback<FocusOutEvent>(e => { if (e.target == cible) { cible = null; Maj(); } }, TrickleDown.TrickleDown);
            racine.RegisterCallback<NavigationMoveEvent>(_ => { clavier = true; Maj(); }, TrickleDown.TrickleDown);
            racine.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Tab || e.keyCode == KeyCode.UpArrow || e.keyCode == KeyCode.DownArrow || e.keyCode == KeyCode.LeftArrow || e.keyCode == KeyCode.RightArrow || e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { clavier = true; Maj(); } }, TrickleDown.TrickleDown);
            racine.RegisterCallback<PointerDownEvent>(_ => { clavier = false; Maj(); }, TrickleDown.TrickleDown);
            anneau.schedule.Execute(Maj).Every(50);
        }

        static void Maj()
        {
            if (anneau == null) return;
            var c = cible;
            bool voir = c != null && c.panel != null && (clavier || Jeu.ManetteActive) && c.resolvedStyle.display != DisplayStyle.None && c.resolvedStyle.visibility == Visibility.Visible;
            Rect wb = voir ? c.worldBound : default;
            if (voir && (float.IsNaN(wb.width) || wb.width < 2 || wb.height < 2)) voir = false;
            if (!voir) { if (anneau.style.display != DisplayStyle.None) anneau.style.display = DisplayStyle.None; return; }
            var hg = anneau.parent.WorldToLocal(wb.min); var bd = anneau.parent.WorldToLocal(wb.max);
            anneau.style.display = DisplayStyle.Flex;
            anneau.style.left = hg.x - 5; anneau.style.top = hg.y - 5;
            anneau.style.width = bd.x - hg.x + 10; anneau.style.height = bd.y - hg.y + 10;
            float r = c.resolvedStyle.borderTopLeftRadius; if (float.IsNaN(r)) r = 0;
            r += 5;
            anneau.style.borderTopLeftRadius = r; anneau.style.borderTopRightRadius = r; anneau.style.borderBottomLeftRadius = r; anneau.style.borderBottomRightRadius = r;
            foreach (var x in anneau.Children())
            {
                float rx = x.ClassListContains("ds-anneau-halo") ? r + 4 : Mathf.Max(0, r - 3);
                x.style.borderTopLeftRadius = rx; x.style.borderTopRightRadius = rx; x.style.borderBottomLeftRadius = rx; x.style.borderBottomRightRadius = rx;
            }
        }
    }

    /// <summary>
    /// Infobulles en jeu (UI Toolkit n'affiche la propriété tooltip que dans l'éditeur) : tout élément qui a un tooltip le montre
    /// après 450 ms de survol, ou tout de suite quand il reçoit le focus au clavier ou à la manette. Bulle sous l'élément (au-dessus
    /// s'il n'y a pas la place), tenue dans le panneau ; marche aussi sur un bouton désactivé (la raison du cadenas).
    /// </summary>
    static class Infobulle
    {
        static Label bulle; static VisualElement source; static IVisualElementScheduledItem attente;

        public static void Installer(VisualElement racine, VisualElement couche)
        {
            bulle = new Label { pickingMode = PickingMode.Ignore, enableRichText = true }; bulle.AddToClassList("ds-bulle"); bulle.style.display = DisplayStyle.None;
            couche.Add(bulle);
            racine.RegisterCallback<PointerOverEvent>(e => Survol(e.target as VisualElement), TrickleDown.TrickleDown);
            racine.RegisterCallback<PointerDownEvent>(_ => Cacher(), TrickleDown.TrickleDown);
            racine.RegisterCallback<FocusInEvent>(e => { if (Jeu.ManetteActive) Montrer(Porteur(e.target as VisualElement)); else Cacher(); }, TrickleDown.TrickleDown);
            racine.RegisterCallback<FocusOutEvent>(_ => { if (Jeu.ManetteActive) Cacher(); }, TrickleDown.TrickleDown);
            // la source disparaît (écran changé) : la bulle aussi
            bulle.schedule.Execute(() => { if (source != null && source.panel == null) Cacher(); }).Every(200);
        }

        static VisualElement Porteur(VisualElement v)
        {
            for (int n = 0; v != null && n < 12; v = v.parent, n++) if (!string.IsNullOrEmpty(v.tooltip)) return v;
            return null;
        }

        static void Survol(VisualElement v)
        {
            var p = Porteur(v);
            if (p == source) return;
            Cacher();
            if (p == null) return;
            source = p;
            attente = bulle.schedule.Execute(() => Montrer(p)); attente.ExecuteLater(450);
        }

        static void Montrer(VisualElement p)
        {
            attente?.Pause();
            if (p == null || p.panel == null || bulle?.parent == null) { Cacher(); return; }
            source = p;
            bulle.text = p.tooltip;
            bulle.style.display = DisplayStyle.Flex;
            bulle.style.left = -9999; bulle.style.top = -9999;
            // placée quand sa taille est connue (une image plus tard)
            bulle.schedule.Execute(() =>
            {
                if (source != p || p.panel == null) return;
                var wb = p.worldBound; var cadre = bulle.parent.layout;
                var hg = bulle.parent.WorldToLocal(new Vector2(wb.center.x, wb.yMax)); var haut = bulle.parent.WorldToLocal(new Vector2(wb.center.x, wb.yMin));
                float bw = bulle.layout.width, bh = bulle.layout.height; if (float.IsNaN(bw)) bw = 200; if (float.IsNaN(bh)) bh = 40;
                float x = Mathf.Clamp(hg.x - bw / 2, 8, Mathf.Max(8, cadre.width - bw - 8));
                float y = hg.y + 8 + bh > cadre.height - 8 ? haut.y - 8 - bh : hg.y + 8;
                bulle.style.left = x; bulle.style.top = Mathf.Max(8, y);
            }).StartingIn(16);
        }

        static void Cacher()
        {
            attente?.Pause(); attente = null; source = null;
            if (bulle != null) bulle.style.display = DisplayStyle.None;
        }
    }

    /// <summary>Tendance sur quelques valeurs (playbook : 48 × 16 px) : trait de 1,5 px, dernier point plus gros et coloré selon la
    /// pente (▲ --good, ▼ --bad). <paramref name="hausseBonne"/> faux pour une fatigue, une dépense.</summary>
    public sealed class Sparkline : VisualElement
    {
        readonly float[] v; readonly bool hausseBonne;

        public Sparkline(IList<double> valeurs, float largeur = 48, float hauteur = 16, bool hausseBonne = true)
        {
            AddToClassList("ds-sparkline"); pickingMode = PickingMode.Ignore;
            v = new float[valeurs?.Count ?? 0];
            for (int i = 0; i < v.Length; i++) v[i] = (float)valeurs[i];
            this.hausseBonne = hausseBonne;
            style.width = largeur; style.height = hauteur; style.flexShrink = 0;
            generateVisualContent += Dessiner;
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; if (v.Length < 2 || r.width < 4 || r.height < 4) return;
            float mn = float.MaxValue, mx = float.MinValue; foreach (var x in v) { mn = Mathf.Min(mn, x); mx = Mathf.Max(mx, x); }
            if (mx - mn < 1e-3f) { mn -= 1; mx += 1; }
            float m = 2.5f;
            Vector2 P(int i) => new Vector2(m + (r.width - 2 * m) * i / (v.Length - 1), r.height - m - (r.height - 2 * m) * (v[i] - mn) / (mx - mn));
            var p = mgc.painter2D;
            p.lineWidth = 1.5f; p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round; p.strokeColor = new Color(0.66f, 0.71f, 0.78f, .85f);
            p.BeginPath(); p.MoveTo(P(0)); for (int i = 1; i < v.Length; i++) p.LineTo(P(i)); p.Stroke();
            float pente = v[v.Length - 1] - v[v.Length - 2];
            p.fillColor = pente == 0 ? new Color(0.66f, 0.71f, 0.78f) : (pente > 0) == hausseBonne ? Regie.Bon : Regie.Mauvais;
            p.BeginPath(); p.Arc(P(v.Length - 1), 2.5f, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
        }
    }
}
