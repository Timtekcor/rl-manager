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
    ///
    /// MOUVEMENT ET HÉROS (passe 21, objectif 10/10 ; état final TOUJOURS atteint en moins de 600 ms, tout est coupé par « Animations
    /// réduites » : l'état final est alors posé tout de suite ; aucun de ces appels ne change une donnée) :
    ///   Composants.Cascade(ligne1, ligne2, …);                                        // entrée en cascade de lignes NON .carte (les cartes l'ont
    ///                                                                                  //   déjà, Regie.Cascade) : 200 ms, 40 ms de pas, 6 pas au plus
    ///   Composants.CascadeEnfants(liste);                                              // idem sur les enfants directs d'un conteneur
    ///   Composants.Jauge(parent, 72, Regie.Bon, "Moral");                              // barre 0-100 qui se remplit (scale, 400 ms), infobulle
    ///   parent.Add(new CourbeTracee(valeurs, min: 0, max: 100, couleur: Dessin.Bleu, hauteur: 64, reference: 50)); // courbe qui se trace
    ///   Composants.Animer(el, 0.45f, k => { … k de 0 à 1 … });                          // moteur sûr pour un dessin progressif maison
    ///   Composants.Heros(parent, "Saison 3", "1er", unite: null, contexte: "▲ 2 places", icone: "comp");  // bloc héros d'écran de gestion
    ///     (720p : une ligne ; contexteCourt: pour la version 720p ; zero: new Composants.HerosZero { Valeur = "7", Unite = "buts",
    ///     Contexte = "…", Progression = .7, Action = "…", Quoi = … } met la prochaine étape en vedette quand le chiffre vaut 0)
    ///   Composants.EtatVide(...) est illustré (pictogramme dans une plaque à halo) ; Composants.EtatVideLigne(parent, "vide", "phrase")
    ///   en version basse (une ligne, 44 px) pour une carte étroite.
    /// Focus : l'anneau (accent orange 3 px, filet sombre dedans) suit tout élément focusable ; une ligne qui se clique passe par
    /// Composants.Cliquable pour être focusable (jamais RegisterCallback&lt;ClickEvent&gt; seul).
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
            // passe 21 (état vide illustré) : le pictogramme dans une plaque ronde à halo (anneau, disque teinté), qui entre en douceur
            var pl = El(e, "ds-vide-plaque"); pl.pickingMode = PickingMode.Ignore;
            El(pl, "ds-vide-halo").pickingMode = PickingMode.Ignore;
            var ic = new Icone(string.IsNullOrEmpty(icone) ? "vide" : icone, 48); ic.AddToClassList("ds-vide-i"); pl.Add(ic);
            Cascade(pl);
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

        /* ---------- mouvement (passe 21 : micro-animations visibles, sûres) ---------- */

        /// <summary>Durée d'une entrée en cascade (ms), pas entre deux éléments, nombre de pas au plus : 200 + 5 × 40 = 400 ms au total.</summary>
        public const int CASC_DUREE = 200, CASC_PAS = 40, CASC_MAX = 5;

        /// <summary>
        /// Entrée en cascade de lignes ou de blocs qui ne sont pas des cartes (les .carte ont déjà la leur, Regie.Cascade) : fondu et
        /// montée de 8 px, 200 ms ease-out-cubic, 40 ms de pas, 6 pas au plus (les suivants arrivent avec le 6e). Sûr : sans panneau ou
        /// avec les animations réduites, rien ne bouge ; un élément déjà en cascade est ignoré ; à 600 ms la classe est retirée (état
        /// normal garanti même si la transition ne part pas).
        /// </summary>
        public static void Cascade(params VisualElement[] elements) => Cascade((IEnumerable<VisualElement>)elements);

        public static void Cascade(IEnumerable<VisualElement> elements)
        {
            if (elements == null || FondArene.Reduit) return;
            int k = 0;
            foreach (var e in elements)
            {
                if (e == null || e.ClassListContains("cascade") || e.ClassListContains("ds-casc")) continue;
                e.AddToClassList("ds-casc");
                int d = 16 + CASC_PAS * Math.Min(k++, CASC_MAX);
                var x = e;
                x.schedule.Execute(() => x.AddToClassList("vu")).StartingIn(d);
                // passe 22 (jury 21, n° 1) : l'état final est garanti par trois filets indépendants : « ds-casc-fin » (opacité 1,
                // translate 0, sans transition) à 450 ms, retrait de la classe à 600 ms, et retrait immédiat si l'élément quitte son
                // panneau avant (un élément reconstruit ou déplacé ne revient jamais à opacité 0)
                x.schedule.Execute(() => x.AddToClassList("ds-casc-fin")).StartingIn(450);
                x.schedule.Execute(() => { x.RemoveFromClassList("ds-casc"); x.RemoveFromClassList("ds-casc-fin"); }).StartingIn(600);
                x.RegisterCallback<DetachFromPanelEvent>(_ => { x.RemoveFromClassList("ds-casc"); x.RemoveFromClassList("ds-casc-fin"); });
            }
        }

        /// <summary>Cascade sur les enfants directs d'un conteneur (liste de lignes).</summary>
        public static void CascadeEnfants(VisualElement conteneur)
        {
            if (conteneur == null) return;
            var l = new List<VisualElement>(); foreach (var c in conteneur.Children()) l.Add(c);
            Cascade(l);
        }

        /// <summary>
        /// Moteur d'un dessin progressif : appelle <paramref name="pas"/> avec k de 0 à 1 (ease-out-cubic) pendant <paramref name="duree"/>
        /// secondes (au plus 0,55 s), puis une dernière fois avec 1 exactement. Animations réduites : pas(1) tout de suite.
        /// </summary>
        public static void Animer(VisualElement porteur, float duree, Action<float> pas)
        {
            if (pas == null) return;
            if (porteur == null || FondArene.Reduit) { pas(1); return; }
            duree = Mathf.Clamp(duree, .05f, .55f);
            pas(0);
            float t0 = -1; bool fini = false;
            porteur.schedule.Execute(() =>
            {
                if (fini) return;
                if (t0 < 0) t0 = Time.unscaledTime;
                float q = Mathf.Clamp01((Time.unscaledTime - t0) / duree);
                if (q >= 1) { fini = true; pas(1); return; }
                pas(1 - Mathf.Pow(1 - q, 3));
            }).Every(16).Until(() => fini);
            // filet de sécurité : l'état final est posé même si l'horloge s'arrête (capture, pause)
            porteur.schedule.Execute(() => { if (!fini) { fini = true; pas(1); } }).StartingIn((long)(duree * 1000) + 120);
        }

        /// <summary>
        /// Jauge 0-100 qui se remplit (piste --s4 de 6 px, remplissage à la couleur donnée, en scale depuis la gauche : 400 ms, pas de
        /// mise en page). <paramref name="info"/> : infobulle (« Moral 72/100 »). Rend la piste (classe ds-jauge2 ; le remplissage :
        /// ds-jauge2-r).
        /// </summary>
        public static VisualElement Jauge(VisualElement parent, double valeur, Color? couleur = null, string info = null)
        {
            var p = El("ds-jauge2"); p.pickingMode = string.IsNullOrEmpty(info) ? PickingMode.Ignore : PickingMode.Position;
            if (!string.IsNullOrEmpty(info)) p.tooltip = Typo(info);
            float v = Mathf.Clamp((float)valeur, 0, 100);
            var r = El(p, "ds-jauge2-r"); r.pickingMode = PickingMode.Ignore;
            r.style.width = Length.Percent(v);
            r.style.backgroundColor = couleur ?? Regie.Bon;
            Remplir(r);
            parent?.Add(p);
            return p;
        }

        /// <summary>Fait se remplir un élément (barre) en scale horizontal, 400 ms ; rien avec les animations réduites.</summary>
        public static void Remplir(VisualElement remplissage)
        {
            if (remplissage == null || FondArene.Reduit) return;
            remplissage.AddToClassList("ds-jauge-r");
            remplissage.schedule.Execute(() => remplissage.AddToClassList("vu")).StartingIn(60);
            remplissage.schedule.Execute(() => remplissage.AddToClassList("vu")).StartingIn(500);
        }

        /* ---------- héros d'écran de gestion (passe 21, au niveau du Bilan de série) ---------- */

        /// <summary>
        /// Mode « zéro » d'un héros (passe 22, jury 21 n° 5 : « 0 record du monde », « 0 / 20 » en grand ne disent rien) : quand le
        /// chiffre du héros vaut 0, l'appelant met en vedette À LA PLACE la prochaine étape, avec de vraies données :
        /// <list type="bullet">
        /// <item><see cref="Valeur"/> : le grand chiffre de remplacement (« 7 », « 3 / 5 ») ; <see cref="Unite"/> : son unité (« buts ») ;</item>
        /// <item><see cref="Surtitre"/> : surtitre de remplacement (« Prochain record à portée ») ; null garde celui du héros ;</item>
        /// <item><see cref="Contexte"/> : la phrase (« record du monde : 9 buts en une manche ») ; <see cref="ContexteCourt"/> : sa version
        ///   720p (une ligne) ;</item>
        /// <item><see cref="Progression"/> : 0 à 1, jauge vers le premier palier (null : pas de jauge) ;</item>
        /// <item><see cref="Action"/> + <see cref="Quoi"/> : bouton de la prochaine action, à droite (facultatif).</item>
        /// </list>
        /// Le héros porte alors la classe « ds-heros-zero » ; le zéro lui-même passe dans l'infobulle du héros (<see cref="Bulle"/>).
        /// </summary>
        public sealed class HerosZero
        {
            public string Valeur, Unite, Surtitre, Contexte, ContexteCourt, Action, Bulle;
            public double? Progression;
            public System.Action Quoi;
        }

        /// <summary>
        /// Bloc héros en tête d'un écran de gestion : un pictogramme de 48 px dans un disque à halo (ou <paramref name="visuel"/>),
        /// un surtitre, UN grand chiffre (--t-affiche, compteur qui défile si <paramref name="cleCompteur"/> et une valeur numérique),
        /// son unité, une ligne de contexte (▲▼ ou phrase) et, à droite, des éléments libres (rend le conteneur « ds-heros-d »
        /// via <c>heros.Q("ds-heros-d")</c>). Carte de niveau 2, fond légèrement teinté par <paramref name="accent"/>.
        /// Compact (720p, passe 22, jury 21 n° 4) : UNE ligne de 56 px au plus : pictogramme 36 px, surtitre, chiffre en --t-titre, unité,
        /// puis <paramref name="contexteCourt"/> (ou le contexte) sur la même ligne ; le contexte complet passe en infobulle.
        /// <paramref name="zero"/> : mode « zéro » (voir <see cref="HerosZero"/>), appliqué quand le chiffre vaut 0
        /// (<paramref name="nombre"/> == 0, ou <paramref name="valeur"/> « 0 » / « 0 / n »).
        /// </summary>
        public static VisualElement Heros(VisualElement parent, string surtitre, string valeur, string unite = null, string contexte = null,
            string icone = null, Color? accent = null, VisualElement visuel = null, double? nombre = null, string cleCompteur = null,
            Func<double, string> format = null, string classeContexte = null, HerosZero zero = null, string contexteCourt = null)
        {
            var h = El("carte", "verre", "ds-heros");
            var ac = accent ?? Dessin.Club;
            h.style.borderLeftColor = ac;
            bool compact = Compact;
            bool estZero = zero != null && !string.IsNullOrEmpty(zero.Valeur) && (nombre.HasValue ? Math.Abs(nombre.Value) < 1e-9 : EstZero(valeur));
            if (estZero)
            {
                h.AddToClassList("ds-heros-zero");
                if (!string.IsNullOrEmpty(zero.Bulle)) h.tooltip = Typo(zero.Bulle);
                if (zero.Surtitre != null) surtitre = zero.Surtitre;
                valeur = zero.Valeur; unite = zero.Unite; contexte = zero.Contexte; contexteCourt = zero.ContexteCourt;
                nombre = null; classeContexte = null;
            }
            var vis = El(h, "ds-heros-vis");
            if (visuel != null) vis.Add(visuel);
            else
            {
                var disque = El(vis, "ds-heros-disque"); disque.style.borderTopColor = disque.style.borderBottomColor = disque.style.borderLeftColor = disque.style.borderRightColor = Dessin.A(ac, .55f);
                disque.style.backgroundColor = Dessin.A(ac, .14f);
                var ic = new Icone(string.IsNullOrEmpty(icone) ? "info" : icone, compact ? 24 : 48); ic.AddToClassList("ds-heros-ic"); ic.style.color = ac; disque.Add(ic);
            }
            var t = El(h, "col", "ds-heros-t");
            if (!string.IsNullOrEmpty(surtitre)) { var s = new Label(Typo(surtitre).ToUpperInvariant()); s.AddToClassList("t-surtitre"); s.AddToClassList("ds-heros-s"); t.Add(s); }
            var lv = El(t, "ds-heros-ligne");
            Label v;
            if (nombre.HasValue && cleCompteur != null) { v = new Compteur(cleCompteur, nombre.Value, format) { enableRichText = true }; }
            else v = LabelTab(Langue.Affiche(valeur ?? "—"));
            v.AddToClassList("t-affiche"); v.AddToClassList("ds-heros-v"); lv.Add(v);
            if (!string.IsNullOrEmpty(unite)) { var u = new Label(Typo(unite)); u.AddToClassList("ds-heros-u"); lv.Add(u); }
            string ctx = compact && !string.IsNullOrEmpty(contexteCourt) ? contexteCourt : contexte;
            if (!string.IsNullOrEmpty(ctx))
            {
                var c = new Label(Typo(ctx)) { enableRichText = true }; c.AddToClassList("t-corps"); c.AddToClassList("ds-heros-c");
                if (!string.IsNullOrEmpty(classeContexte)) c.AddToClassList(classeContexte);
                if (compact && ctx != contexte && !string.IsNullOrEmpty(contexte)) c.tooltip = SansBalises(Typo(contexte));
                t.Add(c);
            }
            if (estZero && zero.Progression.HasValue)
            {
                var j = Jauge(t, Mathf.Clamp01((float)zero.Progression.Value) * 100, ac);
                j.AddToClassList("ds-heros-j");
            }
            var d = El(h, "ds-heros-d");
            if (estZero && !string.IsNullOrEmpty(zero.Action) && zero.Quoi != null) B(d, zero.Action, zero.Quoi, "btn", "s", "ds-heros-b");
            if (compact) HerosSansChevauchement(h, t);
            parent?.Add(h);
            return h;
        }

        /// <summary>
        /// Passe 23 (jury 22 n° 1 et 2 : en 720p titre, grand chiffre et contexte superposés ou coupés en hauteur) : garantie STRUCTURELLE
        /// du héros compact. Surtitre, chiffre (+ unité) et contexte sont des enfants flex d'une rangée (aucune position absolue, aucune
        /// marge négative) ; le chiffre ne rétrécit jamais ; le surtitre peut passer sur deux lignes, jamais d'ellipse. Mesure après mise
        /// en page (GeometryChangedEvent) : si le contexte ne tient pas en entier, ou s'il oblige le surtitre à se replier, il se retire
        /// et passe en infobulle du héros ; il revient dès que la place le permet (8 px d'hystérésis, pas d'oscillation).
        /// </summary>
        static void HerosSansChevauchement(VisualElement h, VisualElement t)
        {
            var s = t.Q<Label>(className: "ds-heros-s");
            var c = t.Q<Label>(className: "ds-heros-c");
            if (c == null) return;
            string bulleHeros = h.tooltip, bulleCtx = !string.IsNullOrEmpty(c.tooltip) ? c.tooltip : SansBalises(c.text);
            bool retire = false;
            float Naturelle(Label l) => l == null || string.IsNullOrEmpty(l.text) ? 0
                : l.MeasureTextSize(l.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x;
            float Large(VisualElement e) => e == null || e.resolvedStyle.display == DisplayStyle.None ? 0
                : e.layout.width + e.resolvedStyle.marginLeft + e.resolvedStyle.marginRight;
            void Retirer(bool oui)
            {
                if (oui == retire) return;
                retire = oui;
                c.style.display = oui ? DisplayStyle.None : StyleKeyword.Null;
                h.EnableInClassList("ds-heros-sans-ctx", oui);
                h.tooltip = oui ? (string.IsNullOrEmpty(bulleHeros) ? bulleCtx : bulleHeros + "\n" + bulleCtx) : bulleHeros;
            }
            t.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                float lt = t.contentRect.width;
                if (float.IsNaN(lt) || lt <= 1) return;
                float ns = Naturelle(s), nc = Naturelle(c);
                if (!retire)
                {
                    bool ctxCoupe = c.contentRect.width + 1 < nc;
                    bool titrePlie = s != null && s.contentRect.width + 1 < ns;
                    if (ctxCoupe || titrePlie) Retirer(true);
                }
                else
                {
                    // place libre si le contexte revenait : largeur du contenu moins le surtitre entier et les autres enfants visibles
                    float autres = 0;
                    foreach (var e in t.Children()) if (e != c && e != s) autres += Large(e);
                    float ms = s == null ? 0 : s.resolvedStyle.marginLeft + s.resolvedStyle.marginRight;
                    float libre = lt - ns - ms - autres - 16; // 16 : marge gauche du contexte compact
                    if (nc + 8 <= libre) Retirer(false);
                }
            });
        }

        /// <summary>« 0 », « 0 / 20 », « 0 % » : le chiffre d'un héros vaut zéro.</summary>
        static bool EstZero(string valeur)
        {
            var x = SansBalises(valeur ?? "").Trim();
            if (x.Length == 0 || x[0] != '0') return false;
            return x.Length == 1 || !char.IsDigit(x[1]) && x[1] != ',' && x[1] != '.';
        }

        /// <summary>
        /// État vide en version basse (une ligne de 44 px : pictogramme 24 px dans sa pastille, phrase, action facultative) pour une
        /// carte étroite ou une colonne où l'état vide complet (EtatVide, 48 px + phrase centrée) prendrait trop de hauteur.
        /// </summary>
        public static VisualElement EtatVideLigne(VisualElement parent, string icone, string phrase, string action = null, Action quoi = null)
        {
            var e = El("ds-vide-ligne");
            var p = El(e, "ds-vide-ligne-p"); var ic = new Icone(string.IsNullOrEmpty(icone) ? "vide" : icone, 24); ic.pickingMode = PickingMode.Ignore; p.Add(ic);
            var l = new Label(Typo(phrase ?? "")); l.AddToClassList("t-corps"); l.AddToClassList("ds-vide-ligne-t"); e.Add(l);
            if (!string.IsNullOrEmpty(action) && quoi != null) B(e, action, quoi, "btn", "s", "ds-vide-ligne-b");
            parent?.Add(e);
            return e;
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
            Chiffres.Veiller(racine);   // passe 30 : petits chiffres en Barlow 600 partout (un seul dessin)
        }
    }

    /// <summary>
    /// Passe 30 (jury 29, « chiffres 6/8 : un seul dessin ») : en Chakra Petch 700, le 6 et le 8 ont la même boucle fermée et carrée à
    /// petit corps (« +644 € » lu « +844 € »). RÈGLE COMMUNE : tout chiffre affiché à moins de 20 px réels (taille logique &lt; 23 px,
    /// soit --t-etiq, --t-compteur, --t-legende, --t-corps) est dessiné en Barlow 600 (6 ouvert en haut, 8 à deux boucles rondes) ;
    /// Chakra reste pour les grands chiffres (--t-titre et au-delà : titres, KPI, afficheurs). Un « chiffre » : un texte passé par
    /// Composants.Tab (balise &lt;mspace&gt;), un élément .t-num / .chiffre / .ds-note / .ds-cmp-v, ou un texte fait seulement de chiffres et
    /// de signes (montant, score, rang). La chasse fixe vient de &lt;mspace=0.58em&gt; (avance imposée, indépendante de la police) :
    /// l'alignement tabulaire et à droite ne bouge pas. Posé d'office sur tout le panneau (Composants.Installer) et à chaque écran
    /// (Jeu.Afficher) : rien à appeler dans un écran. Seul l'affichage change (style en ligne de la police, retiré si le corps grandit).
    /// </summary>
    public static class Chiffres
    {
        /// <summary>Taille logique sous laquelle un chiffre passe en Barlow 600 (24 px = --t-titre, 20,5 px réels à 1600×900, reste en Chakra).</summary>
        public const float SEUIL = 23f;
        const string MARQUE = "num-barlow";
        static FontDefinition? barlow;
        static readonly Regex NUMERIQUE = new Regex(@"^[\s\d+\-−–.,:/%€$£k×x#°'’()▲▼=]*\d[\s\d+\-−–.,:/%€$£k×x#°'’()▲▼=]*$");

        /// <summary>Unifie tout de suite (après la première mise en page) les chiffres d'une vue.</summary>
        public static void Poser(VisualElement v)
        {
            if (v == null) return;
            EventCallback<GeometryChangedEvent> une = null;
            une = _ => { v.UnregisterCallback(une); Unifier(v); };
            v.RegisterCallback(une);
        }

        /// <summary>Veille sur tout le panneau (fenêtres, bandeaux, textes réécrits en place) : un passage toutes les 400 ms.</summary>
        public static void Veiller(VisualElement racine)
        {
            if (racine == null) return;
            racine.schedule.Execute(() => Unifier(racine)).Every(400);
        }

        static string NomPolice(FontDefinition fd)
            => fd.font != null ? fd.font.name : fd.fontAsset != null ? fd.fontAsset.name : "";

        /// <summary>Barlow 600 telle que la feuille de style la charge (prise sur un bouton ou une légende déjà affichés).</summary>
        static bool TrouverBarlow(VisualElement racine)
        {
            if (barlow.HasValue) return true;
            racine.Query<TextElement>().ForEach(t =>
            {
                if (barlow.HasValue) return;
                var fd = t.resolvedStyle.unityFontDefinition;
                if (NomPolice(fd).IndexOf("Barlow-600", StringComparison.OrdinalIgnoreCase) >= 0) barlow = fd;
            });
            // passe 32 (jury 31, n° 1) : un écran sans légende ni texte en Barlow 600 laissait tout petit chiffre en Chakra : une sonde
            // invisible (.t-fort, Barlow 600 par la feuille) est posée une fois ; le passage suivant (≤ 400 ms) la trouve
            if (!barlow.HasValue && racine.Q(className: "num-sonde") == null)
            {
                var sonde = new Label("0") { pickingMode = PickingMode.Ignore };
                sonde.AddToClassList("t-fort"); sonde.AddToClassList("num-sonde");
                sonde.style.position = Position.Absolute; sonde.style.visibility = Visibility.Hidden; sonde.style.left = -9999;
                racine.Add(sonde);
            }
            return barlow.HasValue;
        }

        static bool EstChiffre(TextElement t)
        {
            string s = t.text;
            if (string.IsNullOrEmpty(s)) return false;
            if (s.IndexOf("<mspace", StringComparison.Ordinal) >= 0) return true;
            bool chiffre = false;
            foreach (char c in s) if (c >= '0' && c <= '9') { chiffre = true; break; }
            if (!chiffre) return false;
            if (t.ClassListContains("t-num") || t.ClassListContains("chiffre") || t.ClassListContains("ds-note") || t.ClassListContains("ds-cmp-v")) return true;
            // passe 31 (jury 30, n° 2 : « 11e/16 », « 1er », « 2e » gardaient le 6 de Chakra) : un rang ordinal compte comme un chiffre
            return NUMERIQUE.IsMatch(ORDINAL.Replace(Composants.SansBalises(s), "$1"));
        }
        static readonly Regex ORDINAL = new Regex(@"(\d)(?:ères?|ème|ers?|res?|es?|st|nd|rd|th|ᵉ)(?![A-Za-zÀ-ÿ])");

        /// <summary>Police déjà au bon dessin : Barlow 600 (toute autre, Chakra ou Barlow 500, passe en Barlow 600 sous le seuil).</summary>
        static bool EstBarlow600(TextElement t) => NomPolice(t.resolvedStyle.unityFontDefinition).IndexOf("Barlow-600", StringComparison.OrdinalIgnoreCase) >= 0;

        /// <summary>Un passage : chaque texte chiffré de petit corps en Chakra passe en Barlow 600 ; un texte marqué qui a grandi ou
        /// cessé d'être un chiffre retrouve la police de sa feuille.</summary>
        public static void Unifier(VisualElement racine)
        {
            if (racine?.panel == null || !TrouverBarlow(racine)) return;
            var b = barlow.Value;
            racine.Query<TextElement>().ForEach(t =>
            {
                if (t is TextField || t.parent is TextField) return;
                bool marque = t.ClassListContains(MARQUE);
                float fs = t.resolvedStyle.fontSize;
                if (marque)
                {
                    if (float.IsNaN(fs) || fs >= SEUIL || !EstChiffre(t))
                    { t.RemoveFromClassList(MARQUE); t.style.unityFontDefinition = StyleKeyword.Null; t.style.unityFontStyleAndWeight = StyleKeyword.Null; }
                    return;
                }
                if (float.IsNaN(fs) || fs <= 0 || fs >= SEUIL) return;
                // passe 31 (jury 30, n° 2) : pastilles de note des classements et rangs « 11e/16 » : toute police autre que Barlow 600
                // (Chakra, Barlow 500 du corps, graisse synthétique) passe au même dessin, en graisse normale
                bool bon = EstBarlow600(t) && t.resolvedStyle.unityFontStyleAndWeight == FontStyle.Normal;
                if (bon && !t.ClassListContains("ds-note")) return;
                if (!EstChiffre(t)) return;
                t.AddToClassList(MARQUE);
                t.style.unityFontDefinition = b;
                t.style.unityFontStyleAndWeight = FontStyle.Normal;
            });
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
            bool modeClavier = clavier || Jeu.ManetteActive;
            // passe 21 : la racine dit si le focus vient du clavier ou de la manette (liseré d'accent USS sur l'élément focalisé, en plus
            // de l'anneau) ; la couche de l'anneau repasse au premier plan si une fenêtre a été ajoutée par-dessus
            var rac = anneau.parent?.parent;
            var cal = Jeu.I?.Calque;
            if (cal != null && cal.ClassListContains("ds-focus-clavier") != modeClavier) cal.EnableInClassList("ds-focus-clavier", modeClavier);
            if (modeClavier && rac != null && anneau.parent.parent == rac && rac.IndexOf(anneau.parent) != rac.childCount - 1) anneau.parent.BringToFront();
            bool voir = c != null && c.panel != null && modeClavier && c.resolvedStyle.display != DisplayStyle.None && c.resolvedStyle.visibility == Visibility.Visible;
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
            // passe 21 : la tendance se trace (350 ms) ; l'état final est sûr (Composants.Animer)
            Composants.Animer(this, .35f, x => { k = x; MarkDirtyRepaint(); });
        }

        float k = 1;

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; if (v.Length < 2 || r.width < 4 || r.height < 4) return;
            float mn = float.MaxValue, mx = float.MinValue; foreach (var x in v) { mn = Mathf.Min(mn, x); mx = Mathf.Max(mx, x); }
            if (mx - mn < 1e-3f) { mn -= 1; mx += 1; }
            float m = 2.5f;
            Vector2 P(int i) => new Vector2(m + (r.width - 2 * m) * i / (v.Length - 1), r.height - m - (r.height - 2 * m) * (v[i] - mn) / (mx - mn));
            var p = mgc.painter2D;
            p.lineWidth = 1.5f; p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round; p.strokeColor = new Color(0.66f, 0.71f, 0.78f, .85f);
            float n = (v.Length - 1) * Mathf.Clamp01(k); int nE = Mathf.FloorToInt(n);
            p.BeginPath(); p.MoveTo(P(0)); for (int i = 1; i <= nE; i++) p.LineTo(P(i));
            if (nE < v.Length - 1) p.LineTo(Vector2.Lerp(P(nE), P(nE + 1), n - nE));
            p.Stroke();
            if (k < 1) return;
            float pente = v[v.Length - 1] - v[v.Length - 2];
            p.fillColor = pente == 0 ? new Color(0.66f, 0.71f, 0.78f) : (pente > 0) == hausseBonne ? Regie.Bon : Regie.Mauvais;
            p.BeginPath(); p.Arc(P(v.Length - 1), 2.5f, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
        }
    }

    /// <summary>
    /// Courbe qui se trace (passe 21, commun) : ligne de 2 px et aire à 14 %, ligne de référence pointillée facultative (moyenne,
    /// objectif), points aux relevés, dernier point plus gros. Se trace de gauche à droite en 450 ms (Composants.Animer : état final
    /// garanti, immédiat en animations réduites). <paramref name="largeur"/> ≤ 0 : toute la largeur du parent. Moins de deux valeurs :
    /// un tiret centré (le parent doit alors dire pourquoi, ex. EtatVideLigne).
    /// </summary>
    public sealed class CourbeTracee : VisualElement
    {
        readonly float[] v; readonly float min, max; readonly Color col; readonly float? reference; float k = 1;

        public CourbeTracee(IList<double> valeurs, double min, double max, Color couleur, float largeur = 0, float hauteur = 64, double? reference = null, float duree = .45f)
        {
            AddToClassList("ds-courbe"); pickingMode = PickingMode.Ignore;
            v = new float[valeurs?.Count ?? 0];
            for (int i = 0; i < v.Length; i++) v[i] = (float)valeurs[i];
            this.min = (float)min; this.max = (float)Math.Max(min + 1e-3, max); col = couleur;
            this.reference = reference.HasValue ? (float?)reference.Value : null;
            if (largeur > 0) style.width = largeur; else style.alignSelf = Align.Stretch;
            style.height = hauteur; style.flexShrink = 0;
            generateVisualContent += Dessiner;
            Composants.Animer(this, duree, x => { k = x; MarkDirtyRepaint(); });
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; if (r.width < 8 || r.height < 8) return;
            var p = mgc.painter2D; const float m = 4;
            float Y(float x) => m + (r.height - 2 * m) * (1 - Mathf.Clamp01((x - min) / (max - min)));
            if (reference.HasValue)
            {
                p.strokeColor = new Color(1, 1, 1, .22f); p.lineWidth = 1;
                float y = Y(reference.Value);
                for (float x = 0; x < r.width; x += 8) { p.BeginPath(); p.MoveTo(new Vector2(x, y)); p.LineTo(new Vector2(Mathf.Min(r.width, x + 4), y)); p.Stroke(); }
            }
            if (v.Length < 2)
            {
                p.strokeColor = new Color(1, 1, 1, .25f); p.lineWidth = 2; p.lineCap = LineCap.Round;
                p.BeginPath(); p.MoveTo(new Vector2(r.width * .4f, r.height / 2)); p.LineTo(new Vector2(r.width * .6f, r.height / 2)); p.Stroke();
                return;
            }
            Vector2 Pt(int i) => new Vector2(m + (r.width - 2 * m) * i / (v.Length - 1), Y(v[i]));
            float n = (v.Length - 1) * Mathf.Clamp01(k); int nE = Mathf.FloorToInt(n);
            var pts = new List<Vector2>();
            for (int i = 0; i <= nE; i++) pts.Add(Pt(i));
            if (nE < v.Length - 1) pts.Add(Vector2.Lerp(Pt(nE), Pt(nE + 1), n - nE));
            if (pts.Count < 2) return;
            p.fillColor = Dessin.A(col, .14f);
            p.BeginPath(); p.MoveTo(new Vector2(pts[0].x, r.height)); foreach (var q in pts) p.LineTo(q); p.LineTo(new Vector2(pts[pts.Count - 1].x, r.height)); p.ClosePath(); p.Fill();
            p.strokeColor = col; p.lineWidth = 2; p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round;
            p.BeginPath(); p.MoveTo(pts[0]); for (int i = 1; i < pts.Count; i++) p.LineTo(pts[i]); p.Stroke();
            p.fillColor = col;
            for (int i = 0; i <= nE; i++) { p.BeginPath(); p.Arc(Pt(i), i == v.Length - 1 ? 4.5f : 2.5f, Angle.Degrees(0), Angle.Degrees(360)); p.Fill(); }
        }
    }
}
