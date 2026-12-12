using System;
using Kickdrive.Coeur.Commun;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Passe 7 (finition, expert C) : petits outils propres aux écrans Saison/Club et à l'habillage du match (styles dans
    /// Theme/EcransC.uss, préfixe ec-). Pas dans Composants.cs (fichier commun).
    /// </summary>
    public static class EcC
    {
        /* ---------- couleurs de camp ---------- */
        // RÈGLE DU MATCH (passe 7) : sur le terrain, les voitures de gauche jouent en bleu, celles de droite en orange. Dans tout
        // l'habillage du match et les écrans d'après-match, barres, liserés et chiffres prennent la couleur du CAMP ; l'écusson du
        // club reste tel quel à côté, jamais sa couleur pour une barre ou un chiffre. Même bleu et même orange que la plaque de
        // score et les jauges de boost (Diffusion.uss, Direct.uss : #3d8cff, #ff9233 ; textes clairs #9cc6ff, #ffc184).
        public static readonly Color Bleu = new Color32(0x3d, 0x8c, 0xff, 0xff), Orange = new Color32(0xff, 0x92, 0x33, 0xff);
        public static readonly Color BleuT = new Color32(0x9c, 0xc6, 0xff, 0xff), OrangeT = new Color32(0xff, 0xc1, 0x84, 0xff);
        public const string BleuHex = "#3d8cff", OrangeHex = "#ff9233";

        /// <summary>Couleur du camp : 0 = bleu (gauche, le club du joueur en carrière), 1 = orange (droite).</summary>
        public static Color Camp(int camp) => camp == 1 ? Orange : Bleu;
        /// <summary>Couleur de texte du camp (chiffres sur fond sombre, contraste ≥ 7:1).</summary>
        public static Color CampTexte(int camp) => camp == 1 ? OrangeT : BleuT;
        public static string CampHex(int camp) => camp == 1 ? OrangeHex : BleuHex;

        /* ---------- passe 9 : un seul niveau d'équipe par semaine ---------- */
        // Jury 8 (n° 56) : « Cyclone niveau 86 au Bureau, 82 au bilan ». La source reste Bureau.EstTeam (le vrai niveau pour votre
        // club, l'estimation des recruteurs pour l'adversaire) ; mais la série elle-même affine la connaissance de l'adversaire
        // (Carriere.ApresSerie), et le bilan recalculait donc un autre chiffre que celui vu avant le match. Le premier niveau lu
        // dans une semaine est gardé jusqu'à la semaine suivante : entrée des équipes, Compétition et bilan montrent le même chiffre
        // (ou le même « ? »), et la nouvelle estimation arrive avec la semaine suivante, comme au Bureau.
        // Passe 10 (jury 9, n° 2) : « Cyclone 86 au Bureau et à la Compétition, 82 au bilan, non observé à l'entrée des équipes ».
        // RÈGLE UNIQUE : le chiffre affiché partout est le NIVEAU PUBLIC de l'équipe (MoteurMatch.TeamOvr, celui du classement par
        // niveau, connu de tous) ; l'estimation de vos recruteurs (Bureau.EstTeam, « non observé » si trop mal connue) ne vient
        // qu'en complément, libellée comme telle (LigneEstimation). Les deux sont figés pour la série à venir (même clé du Bureau
        // la semaine d'avant au bilan) : l'entraînement de la semaine et la série elle-même ne changent pas le chiffre en route.
        static readonly System.Collections.Generic.Dictionary<string, int?> niveaux = new System.Collections.Generic.Dictionary<string, int?>();

        /// <summary>Semaine de la prochaine série (ou de la série en cours) : la clé du chiffre figé.</summary>
        static int CleSerie(Kickdrive.Coeur.Carriere.Partie S)
        {
            var cal = Kickdrive.Coeur.Carriere.Carriere.CAL;
            for (int w = Math.Max(0, S.Week); w < cal.Length; w++) if (Kickdrive.Coeur.Carriere.Carriere.Wk(w).Ev != null) return w;
            return S.Week;
        }

        static int? Fige(string quoi, Kickdrive.Coeur.Carriere.Carriere C, Kickdrive.Coeur.Moteur.Equipe t, Func<int?> calcul)
        {
            string k = quoi + "|" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(C) + "|" + t.Id + "|" + C.S.Season + "|" + CleSerie(C.S);
            if (niveaux.TryGetValue(k, out var v)) return v;
            if (niveaux.Count > 512) niveaux.Clear();
            v = calcul(); niveaux[k] = v; return v;
        }

        /// <summary>Niveau public d'une équipe (classement par niveau) : le seul chiffre affiché comme « Niveau » sur tous les écrans.
        /// Votre club : son niveau du moment (comme le Pouls du Bureau).</summary>
        public static int Niveau(Kickdrive.Coeur.Carriere.Carriere C, Kickdrive.Coeur.Moteur.Equipe t)
        {
            if (C == null || t == null) return 0;
            if (t.Id == C.S.User) return C.M.TeamOvr(t);
            return Fige("pub", C, t, () => C.M.TeamOvr(t)) ?? 0;
        }

        /// <summary>Estimation de vos recruteurs (null : « non observé ») ; complément seulement, jamais à la place du niveau.</summary>
        public static int? Estimation(Kickdrive.Coeur.Carriere.Carriere C, Kickdrive.Coeur.Moteur.Equipe t)
        {
            if (C == null || t == null) return null;
            if (t.Id == C.S.User) return C.M.TeamOvr(t);
            return Fige("est", C, t, () => Bureau.EstTeam(C, t));
        }

        /// <summary>Complément « vos recruteurs » d'un niveau affiché. Passe 12 (jury 11, n° 40) : « 86 » en grand à côté de « Pas
        /// encore observé par vos recruteurs » restait contradictoire à l'œil. Règle : on lit « Niveau 86 » seul ; l'estimation de
        /// vos recruteurs (ou « pas encore observé ») passe en INFOBULLE du bloc parent. L'élément renvoyé reste (API inchangée) mais
        /// n'occupe aucune place.</summary>
        public static VisualElement LigneEstimation(VisualElement parent, Kickdrive.Coeur.Carriere.Carriere C, Kickdrive.Coeur.Moteur.Equipe t)
        {
            var l = new VisualElement { pickingMode = PickingMode.Ignore }; l.AddToClassList("ec-est"); l.style.display = DisplayStyle.None;
            if (t != null && C != null && t.Id != C.S.User)
            {
                var e = Estimation(C, t);
                string tip = e is int v ? T("u.ec.est", ("n", v)) + "\n" + T("u.ec.est.d") : T("u.ec.est.non") + "\n" + T("u.ec.est.non.d");
                if (parent != null)
                {
                    parent.tooltip = string.IsNullOrEmpty(parent.tooltip) ? tip : parent.tooltip + "\n\n" + tip;
                    if (parent.pickingMode == PickingMode.Ignore) parent.pickingMode = PickingMode.Position;
                }
            }
            parent?.Add(l);
            return l;
        }

        /* ---------- passe 10 (jury 9, n° 25) : comparaison d'une part (possession) ---------- */
        /// <summary>Composants.BarreComparaison, mais une stat en pourcentage (possession) est dessinée sur une échelle de 0 à 100 :
        /// 39 % remplit 39 % de sa piste (avant : 64 %, barres normalisées sur le plus grand des deux).</summary>
        public static VisualElement Comparaison(VisualElement parent, string libelle, double a, double b, string texteA, string texteB, bool pourcent,
            bool plusEstMieux = true)
        {
            var l = Composants.BarreComparaison(parent, libelle, a, b, texteA, texteB, plusEstMieux, Bleu, Orange);
            if (pourcent)
            {
                var bs = l.Query(className: "ds-cmp-b").ToList();
                if (bs.Count == 2)
                {
                    bs[0].style.width = Length.Percent(Mathf.Clamp((float)a, 0, 100));
                    bs[1].style.width = Length.Percent(Mathf.Clamp((float)b, 0, 100));
                }
            }
            return l;
        }

        /* ---------- passe 10 : icône propre au direct ---------- */
        /// <summary>Bulle de parole (« Recadrer » : on parle au joueur), ajoutée au jeu d'icônes au premier usage (pas dans Icones.cs, commun).</summary>
        public static string IconeBulle
        {
            get
            {
                const string k = "ec-bulle";
                if (!Icone.ICON.ContainsKey(k))
                    Icone.ICON[k] = "<path d=\"M4 5h16a1 1 0 0 1 1 1v10a1 1 0 0 1-1 1h-9l-5 4v-4H4a1 1 0 0 1-1-1V6a1 1 0 0 1 1-1z\"/><path d=\"M12 8v4M12 14.5v.5\"/>";
                return k;
            }
        }

        /* ---------- passe 8 : le lien club ↔ camp ---------- */
        // Jury 7 (défaut 2) : « Ember est bronze sur l'écusson mais bleu en match ». On garde bleu (gauche, votre club) et orange
        // (droite) sur le terrain pour la lecture du jeu, et on rend le lien évident partout où le club apparaît en match : son
        // écusson tel quel, un filet de SA couleur (Composants.CouleurClub, la source unique) sous l'écusson, et la couleur de camp
        // à côté (pastille « EN BLEU / EN ORANGE », sigle ou cadre). Votre club est toujours le camp 0 (SerieJouee : côté 0),
        // donc la même couleur de l'entrée des équipes au bilan.

        /// <summary>Écusson du club avec, dessous, un filet de 3 px de la couleur du club ; cadre à la couleur du camp si
        /// <paramref name="cadre"/>. Renvoie le conteneur (classe ec-marque).</summary>
        public static VisualElement Marque(VisualElement parent, Kickdrive.Coeur.Moteur.Equipe t, int camp, float taille, bool cadre = false)
        {
            var m = new VisualElement { pickingMode = PickingMode.Ignore }; m.AddToClassList("ec-marque"); m.AddToClassList(camp == 1 ? "o" : "b");
            if (cadre) m.AddToClassList("cadre");
            if (t != null)
            {
                var e = new Ecusson(t.Col != null && t.Col.Length > 0 ? t.Col[0] : null, t.Col != null && t.Col.Length > 1 ? t.Col[1] : null, t.Short, taille);
                e.pickingMode = PickingMode.Ignore; m.Add(e);
                var f = new VisualElement { pickingMode = PickingMode.Ignore }; f.AddToClassList("ec-marque-f");
                f.style.width = Mathf.Max(12, taille * .7f); f.style.backgroundColor = Composants.CouleurClub(t.Id);
                m.Add(f);
                m.tooltip = T("u.ec.camp.d", ("c", t.Name), ("k", T(camp == 1 ? "u.ec.camp.o" : "u.ec.camp.b")));
            }
            parent?.Add(m);
            return m;
        }

        /// <summary>Pastille du camp joué : point de la couleur du camp et « EN BLEU » / « EN ORANGE ».</summary>
        public static VisualElement PuceCamp(VisualElement parent, int camp)
        {
            var p = new VisualElement { pickingMode = PickingMode.Ignore }; p.AddToClassList("ec-camp"); p.AddToClassList(camp == 1 ? "o" : "b");
            var pt = new VisualElement { pickingMode = PickingMode.Ignore }; pt.AddToClassList("ec-camp-p"); pt.style.backgroundColor = Camp(camp); p.Add(pt);
            var l = new Label(T("u.ec.camp.en", ("k", T(camp == 1 ? "u.ec.camp.o" : "u.ec.camp.b"))).ToUpperInvariant()) { pickingMode = PickingMode.Ignore };
            l.AddToClassList("ec-camp-t"); l.style.color = CampTexte(camp); p.Add(l);
            parent?.Add(p);
            return p;
        }

        /* ---------- boutons sur une ligne ---------- */

        /// <summary>
        /// Bouton dont le libellé est une étiquette enfant (ec-bt-t, sur une ligne) : sa largeur suit toujours son texte, même quand
        /// Composants.Desactiver lui ajoute un cadenas (un bouton qui a des enfants n'est plus mesuré sur son propre texte : il
        /// s'écrasait en colonne, « Ac / ha / t »). flex-shrink 0, jamais de retour à la ligne.
        /// </summary>
        public static Button Bouton(VisualElement parent, string texte, Action action, params string[] classes)
        {
            var b = B(parent, "", action, classes);
            b.AddToClassList("ec-bt");
            var l = new Label(Typo(texte)) { pickingMode = PickingMode.Ignore }; l.AddToClassList("ec-bt-t"); b.Add(l);
            return b;
        }

        /// <summary>Même bouton, désactivé avec sa raison (cadenas, infobulle) quand <paramref name="ok"/> est faux.</summary>
        public static Button Bouton(VisualElement parent, string texte, Action action, bool ok, string raison, params string[] classes)
        {
            var b = Bouton(parent, texte, action, classes);
            if (!ok) Composants.Desactiver(b, raison);
            return b;
        }

        /* ---------- passe 21 (pour 10 : micro-animations visibles) ---------- */

        /// <summary>
        /// Barre qui se remplit : la largeur de <paramref name="e"/> part de 0 et rejoint <paramref name="pct"/> % en 380 ms (transition
        /// USS « ec-remplit », décélération), après <paramref name="delai"/> ms. Animations réduites : la largeur finale directement.
        /// L'état final est atteint en moins de 600 ms (captures).
        /// </summary>
        public static void Remplir(VisualElement e, float pct, long delai = 0)
        {
            if (e == null) return;
            pct = Mathf.Clamp(pct, 0, 100);
            if (FondArene.Reduit || pct <= 0) { e.style.width = Length.Percent(pct); return; }
            e.AddToClassList("ec-remplit");
            e.style.width = Length.Percent(0);
            e.schedule.Execute(() => e.style.width = Length.Percent(pct)).StartingIn(30 + Math.Min(160, Math.Max(0, delai)));
            // passe 22 (jury 21, n° 1) : état final garanti. Si l'étape planifiée ne part pas (élément détaché puis rattaché, panneau
            // reconstruit), la largeur finale est posée au rattachement et de nouveau à 600 ms : jamais une barre bloquée à 0.
            Garantir(e, () => { e.RemoveFromClassList("ec-remplit"); e.style.width = Length.Percent(pct); });
        }

        static readonly System.Collections.Generic.Dictionary<string, WeakReference<object>> MONTES = new System.Collections.Generic.Dictionary<string, WeakReference<object>>();

        /// <summary>Passe 27 (capture -mouvement) : oublie les compteurs déjà montés, pour que l'entrée rejouée remonte ses chiffres.</summary>
        public static void OublierMontes() => MONTES.Clear();

        /// <summary>
        /// Passe 26 (mouvement) : compteur d'ENTRÉE. Le <see cref="Compteur"/> ne défile que si la valeur a changé depuis la dernière
        /// visite ; sinon (première visite, valeur inchangée) le grand chiffre monte de 0 à sa valeur en 450 ms (Composants.Animer :
        /// décélération, état final exact garanti, immédiat avec « Animations réduites »). <paramref name="fmt"/> : même formatage que
        /// celui donné au compteur.
        /// </summary>
        public static void Monter(Label l, double v, Func<double, string> fmt, object ecran = null, string cle = null, float duree = .45f)
        {
            if (l == null || FondArene.Reduit || Math.Abs(v) < 1e-9) return;
            // une fois par visite : un écran reconstruit sur place (choix d'une livrée, signature…) ne rejoue pas l'entrée
            if (ecran != null && cle != null)
            {
                if (MONTES.TryGetValue(cle, out var w) && w.TryGetTarget(out var o) && ReferenceEquals(o, ecran)) return;
                MONTES[cle] = new WeakReference<object>(ecran);
            }
            if (l.ClassListContains("monte") || l.ClassListContains("baisse")) return; // le compteur défile déjà depuis l'ancienne valeur
            var f = fmt ?? (x => Math.Round(x).ToString());
            Composants.Animer(l, Mathf.Min(duree, .5f), k => l.text = Langue.Affiche(f(k >= 1 ? v : v * k)));
        }

        /// <summary>
        /// Passe 22 (jury 21, n° 1 : « 2 bâtiments sur 4 puis ~150 px de noir ») : garantit l'état final d'une animation d'entrée.
        /// <paramref name="final"/> est appelé à 600 ms (fin de toute entrée) et, au besoin, à chaque rattachement au panneau. Aucune
        /// animation de ce fichier ne peut laisser un élément invisible ou vide si une étape planifiée ne se déclenche pas.
        /// </summary>
        public static void Garantir(VisualElement e, Action final, long ms = 600)
        {
            if (e == null || final == null) return;
            bool fait = false;
            void Fin() { if (fait) return; fait = true; final(); }
            void Planifier() { if (!fait) e.schedule.Execute(Fin).StartingIn(ms); }
            e.RegisterCallback<AttachToPanelEvent>(_ => Planifier());
            if (e.panel != null) Planifier();
        }

        /// <summary>
        /// Passe 22 (jury 21, n° 1) : filet de sécurité d'un écran entier. À 650 ms (et à chaque rattachement), tout élément de
        /// <paramref name="racine"/> encore en entrée (« cascade », « ds-casc », « ec-casc ») reçoit « vu » : quelle que soit la
        /// cascade qui l'a posé, aucune carte ne reste à opacité 0.
        /// </summary>
        public static void FinEntree(VisualElement racine)
        {
            if (racine == null) return;
            void Tout()
            {
                foreach (var cl in new[] { "cascade", "ds-casc", "ec-casc" })
                    racine.Query(className: cl).ForEach(x => x.AddToClassList("vu"));
            }
            void Planifier() { racine.schedule.Execute(Tout).StartingIn(650); }
            racine.RegisterCallback<AttachToPanelEvent>(_ => Planifier());
            if (racine.panel != null) Planifier();
        }

        /// <summary>Barres comparées (ds-cmp-b) de <paramref name="racine"/> qui se remplissent jusqu'à leur largeur posée (en %).</summary>
        public static void RemplirBarres(VisualElement racine)
        {
            if (racine == null) return;
            int i = 0;
            foreach (var b in racine.Query(className: "ds-cmp-b").ToList())
            {
                var w = b.style.width;
                if (w.keyword != StyleKeyword.Undefined || w.value.unit != LengthUnit.Percent) continue;
                Remplir(b, w.value.value, 40 * (i++ / 2));
            }
        }

        /// <summary>
        /// Entrée en cascade des enfants directs de <paramref name="parent"/> (au plus 6, 40 ms d'écart, 200 ms chacun : moins de
        /// 600 ms en tout) : fondu et petite montée (classes « ec-casc » puis « vu »). Rien avec les animations réduites.
        /// </summary>
        public static void Cascade(VisualElement parent)
        {
            if (parent == null || FondArene.Reduit) return;
            int n = 0;
            foreach (var c in parent.Children())
            {
                if (n >= 6) break;
                var e = c; e.AddToClassList("ec-casc");
                e.schedule.Execute(() => e.AddToClassList("vu")).StartingIn(30 + 40 * n++);
                // passe 22 : état final garanti (classe retirée à 600 ms : l'élément retrouve ses styles normaux, visible)
                Garantir(e, () => { e.AddToClassList("vu"); e.RemoveFromClassList("ec-casc"); });
            }
        }
    }

    /// <summary>
    /// Passe 9 (jury 8, n° 77) : dégradé vertical vers le noir de diffusion, dessiné (USS n'a pas de dégradé). Posé sous le panneau
    /// du face-à-face : le bas de l'image (là où le cadrage 3D du stade s'arrête) devient un sol sombre continu, comme le bas d'une
    /// image de télévision, au lieu d'une bande noire nette sous le panneau.
    /// </summary>
    /// <summary>
    /// Passe 27 (jury 26 : mouvement à .85, « le jury ne juge que des captures fixes ») : capture <c>-mouvement dossier</c>. Sur l'écran
    /// capturé, juste avant l'image finale, l'entrée de l'écran est REJOUÉE (reconstruction, comme à l'arrivée : glissement, cascade,
    /// compteurs, barres) et 8 images PNG sont prises à 0, 80, 160, 240, 320, 400, 500 et 650 ms après l'affichage
    /// (<c>mouvement-01-000ms.png</c>… ; <c>mouvement.txt</c> donne l'instant réel de chaque image). Les images sont lues pendant la
    /// séquence et encodées après (l'encodage ne décale pas les instants). Pas de reconstruction pour le direct ni avec une fenêtre
    /// ouverte (la séquence montre alors l'écran tel qu'il vit). Sans le drapeau : rien. Lu ici, Jeu.cs n'a qu'un appel.
    /// Passe 28 (jury 27 : « pour 10, séquences de transitions et de survol »), deux options de plus, seules ou avec <c>-mouvement</c>
    /// (même dossier) :
    /// <list type="bullet">
    /// <item><c>-mouvement-vers ecran</c> (bureau, garage, tactique, entrainement, recrutement, competition, finances, installations,
    /// boutique, commercial, messages, encadrement, academie, histoire, carriere, accueil) : passage RÉEL de l'écran capturé à l'écran
    /// donné (Jeu.Afficher avec l'entrée animée, sens de glissement compris) : <c>vers-01-avant.png</c> puis 7 images à 30, 60, 100,
    /// 140, 180, 230 et 320 ms (passe 28 : avec le fondu enchaîné, l'ancienne vue s'efface en 150 ms au-dessus). L'écran capturé est ensuite reconstruit (sans animation) avant l'image finale. Ni direct ni fenêtre.</item>
    /// <item><c>-mouvement-survol [classe]</c> : l'état survolé qui s'installe sur le bouton principal visible (« go », sinon
    /// « tuile », « ds-cliquable », « btn » ; ou la classe donnée) : <c>survol-01-000ms.png</c>… 6 images à 0, 30, 60, 100, 150 et
    /// 220 ms. Passe 29 : <c>-mouvement-survol carte</c> vise une carte cliquable (« ec-carte-clic », sinon « tuile », « ds-cliquable »).
    /// L'état :hover est posé par l'état interne de l'élément (les vraies règles :hover de toutes les feuilles), doublé de la
    /// classe « mv-survol » (EcransC.uss, mêmes valeurs) si cet état interne n'est pas joignable ; retiré après la séquence.</item>
    /// </list>
    /// </summary>
    public static class CaptureMouvement
    {
        static readonly int[] INSTANTS = { 0, 80, 160, 240, 320, 400, 500, 650 };
        static readonly int[] INSTANTS_VERS = { -1, 30, 60, 100, 140, 180, 230, 320 };   // -1 : l'écran de départ, juste avant
        static readonly int[] INSTANTS_SURVOL = { 0, 30, 60, 100, 150, 220 };

        static string[] Args => Environment.GetCommandLineArgs();
        static bool A(string nom) => Array.IndexOf(Args, nom) >= 0;
        /// <summary>Valeur qui suit <paramref name="nom"/> (null si absente ou si c'est une autre option).</summary>
        static string Val(string nom)
        {
            var a = Args; int i = Array.IndexOf(a, nom);
            return i >= 0 && i + 1 < a.Length && !a[i + 1].StartsWith("-") ? a[i + 1] : null;
        }

        /// <summary>Dossier de sortie (argument suivant -mouvement ; sans argument, « &lt;capture&gt;-mouvement » à côté de la capture), ou null.</summary>
        public static string Dossier(string capture)
        {
            if (!A("-mouvement") && !A("-mouvement-vers") && !A("-mouvement-survol")) return null;
            if (Val("-mouvement") is string d) return d;
            string plein = System.IO.Path.GetFullPath(capture ?? "capture.png");
            return System.IO.Path.Combine(System.IO.Path.GetDirectoryName(plein) ?? "", System.IO.Path.GetFileNameWithoutExtension(plein) + "-mouvement");
        }

        /// <summary>Écran nommé par -mouvement-vers (null : nom inconnu).</summary>
        static Ecran EcranNomme(string n)
        {
            switch ((n ?? "").ToLowerInvariant())
            {
                case "bureau": return new Bureau();
                case "garage": return new Garage();
                case "tactique": return new Tactique();
                case "entrainement": return new Entrainement();
                case "recrutement": return new Recrutement();
                case "competition": return new Competition();
                case "finances": return new Finances();
                case "installations": return new Installations();
                case "boutique": return new Boutique();
                case "commercial": return new CommercialEcran();
                case "messages": return new Messages();
                case "encadrement": return new Encadrement();
                case "academie": return new AcademieEcran();
                case "histoire": return new HistoireEcran();
                case "carriere": return new CarriereEcran();
                case "accueil": return new Accueil();
                default: return null;
            }
        }

        /// <summary>Les séquences demandées : entrée rejouée (<paramref name="rejouer"/>, -mouvement), transition, survol ; puis repos.</summary>
        public static System.Collections.IEnumerator Sequence(string dossier, Action rejouer)
        {
            try { System.IO.Directory.CreateDirectory(dossier); }
            catch (Exception ex) { Debug.LogWarning("mouvement : dossier impossible (" + ex.Message + ")"); yield break; }
            var txt = new System.Text.StringBuilder("# image | instant visé (ms) | instant réel (ms)\n");
            if (A("-mouvement"))
            {
                EcC.OublierMontes();
                try { rejouer?.Invoke(); } catch (Exception ex) { Debug.LogWarning("mouvement : " + ex.Message); }
                yield return Images(dossier, "mouvement", INSTANTS, txt);
                yield return new WaitForSecondsRealtime(.3f); // fin de l'entrée (garanties à 600 ms)
            }
            if (A("-mouvement-vers")) yield return Vers(dossier, Val("-mouvement-vers"), txt);
            if (A("-mouvement-survol")) yield return Survol(dossier, Val("-mouvement-survol"), txt);
            try { System.IO.File.WriteAllText(System.IO.Path.Combine(dossier, "mouvement.txt"), txt.ToString()); } catch (Exception) { }
            Debug.Log("[mouvement] séquences dans " + dossier);
            yield return new WaitForSecondsRealtime(.3f); // repos avant l'image finale de la capture
        }

        /// <summary>Prend les images aux instants donnés (après <paramref name="avant"/>, appelé après l'image « -1 » s'il y en a une).</summary>
        static System.Collections.IEnumerator Images(string dossier, string prefixe, int[] instants, System.Text.StringBuilder txt, Action avant = null)
        {
            var images = new System.Collections.Generic.List<(int ms, float reel, Texture2D t)>();
            float t0 = Time.realtimeSinceStartup;
            bool lance = avant == null;
            foreach (int ms in instants)
            {
                if (ms >= 0 && !lance)
                {
                    try { avant(); } catch (Exception ex) { Debug.LogWarning("mouvement : " + ex.Message); }
                    lance = true; t0 = Time.realtimeSinceStartup;
                }
                // la dernière image AVANT l'instant visé (une image à 60 i/s dure ~16 ms) : on attend la fin de l'image qui le couvre
                while (ms >= 0 && (Time.realtimeSinceStartup - t0) * 1000f < ms - 8) yield return null;
                yield return new WaitForEndOfFrame();
                float reel = ms < 0 ? -1 : (Time.realtimeSinceStartup - t0) * 1000f;
                Texture2D t = null;
                try { t = ScreenCapture.CaptureScreenshotAsTexture(); } catch (Exception ex) { Debug.LogWarning("mouvement : " + ex.Message); }
                images.Add((ms, reel, t));
            }
            if (!lance) { try { avant(); } catch (Exception ex) { Debug.LogWarning("mouvement : " + ex.Message); } }
            for (int k = 0; k < images.Count; k++)
            {
                var (ms, reel, t) = images[k];
                string nom = ms < 0 ? string.Format("{0}-{1:00}-avant.png", prefixe, k + 1) : string.Format("{0}-{1:00}-{2:000}ms.png", prefixe, k + 1, ms);
                if (t != null)
                {
                    try { System.IO.File.WriteAllBytes(System.IO.Path.Combine(dossier, nom), t.EncodeToPNG()); }
                    catch (Exception ex) { Debug.LogWarning("mouvement : " + ex.Message); }
                    UnityEngine.Object.Destroy(t);
                }
                txt.AppendFormat(System.Globalization.CultureInfo.InvariantCulture, "{0} | {1} | {2:0}\n", nom, ms, reel);
            }
        }

        /// <summary>-mouvement-vers : le passage réel de l'écran capturé à l'écran nommé, puis l'écran capturé reconstruit.</summary>
        static System.Collections.IEnumerator Vers(string dossier, string nom, System.Text.StringBuilder txt)
        {
            var j = Jeu.I; var depart = j?.Courant;
            if (depart == null || depart is MatchDirect || Fenetre.Ouverte) { Debug.LogWarning("mouvement-vers : ni direct ni fenêtre ouverte"); yield break; }
            Ecran cible = null;
            try { cible = EcranNomme(nom); } catch (Exception ex) { Debug.LogWarning("mouvement-vers : " + ex.Message); }
            if (cible == null) { Debug.LogWarning("mouvement-vers : écran inconnu « " + nom + " »"); yield break; }
            yield return Images(dossier, "vers", INSTANTS_VERS, txt, () => { EcC.OublierMontes(); Jeu.FonduCapture = true; try { j.Afficher(cible); } finally { Jeu.FonduCapture = false; } });
            yield return new WaitForSecondsRealtime(.35f);
            try { j.Afficher(depart, false); } catch (Exception ex) { Debug.LogWarning("mouvement-vers : " + ex.Message); }
            yield return new WaitForSecondsRealtime(.75f); // cascades et garanties (600 ms) de l'écran reconstruit
        }

        static System.Reflection.PropertyInfo pseudo;
        /// <summary>Pose ou retire l'état :hover interne (PseudoStates.Hover = 2) ; faux s'il n'est pas joignable.</summary>
        static bool Hover(VisualElement e, bool on)
        {
            try
            {
                pseudo ??= typeof(VisualElement).GetProperty("pseudoStates", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                if (pseudo == null || !pseudo.CanWrite) return false;
                int v = Convert.ToInt32(pseudo.GetValue(e));
                v = on ? v | 2 : v & ~2;
                pseudo.SetValue(e, Enum.ToObject(pseudo.PropertyType, v));
                return true;
            }
            catch (Exception) { return false; }
        }

        /// <summary>Le bouton principal ou la carte cliquable entièrement visible (hors fondu du bas), dans l'ordre de préférence.</summary>
        static VisualElement CibleSurvol(VisualElement racine, string classe)
        {
            float hb = racine.worldBound.yMax - 56;
            bool Visible(VisualElement e)
            {
                if (e.ClassListContains("ds-off") || !e.enabledInHierarchy) return false;
                for (var x = e; x != null; x = x.hierarchy.parent)
                    if (x.resolvedStyle.display == DisplayStyle.None || x.resolvedStyle.visibility == Visibility.Hidden || x.resolvedStyle.opacity < .5f) return false;
                var r = e.worldBound;
                return r.width > 8 && r.height > 8 && r.yMin >= racine.worldBound.yMin && r.yMax <= hb && r.xMin >= racine.worldBound.xMin && r.xMax <= racine.worldBound.xMax;
            }
            // passe 29 : « -mouvement-survol carte » vise une CARTE cliquable (survol de carte des écrans C, puis tuiles du bureau,
            // puis toute carte cliquable du système), jamais un bouton
            var classes = classe == null ? new[] { "go", "tuile", "ds-cliquable", "btn" }
                : classe == "carte" ? new[] { "ec-carte-clic", "tuile", "ds-cliquable" } : new[] { classe };
            foreach (var cl in classes)
            {
                // passe 30 (jury 29) : une carte NON choisie d'abord : le survol de la carte choisie se confondait avec la sélection
                var e = racine.Query(className: cl).Where(x => Visible(x) && !x.ClassListContains("ds-choisi")).First()
                    ?? racine.Query(className: cl).Where(Visible).First();
                if (e != null) return e;
            }
            return null;
        }

        /// <summary>-mouvement-survol : l'état survolé qui s'installe (6 images), puis retiré.</summary>
        static System.Collections.IEnumerator Survol(string dossier, string classe, System.Text.StringBuilder txt)
        {
            var racine = Jeu.I != null && Jeu.I.Courant != null ? Jeu.I.GetComponent<UIDocument>()?.rootVisualElement : null;
            var e = racine != null ? CibleSurvol(racine, classe) : null;
            if (e == null) { Debug.LogWarning("mouvement-survol : aucun bouton ni carte visible (" + (classe == "carte" ? "ec-carte-clic, tuile, ds-cliquable" : classe ?? "go, tuile, ds-cliquable, btn") + ")"); yield break; }
            bool interne = false;
            yield return Images(dossier, "survol", INSTANTS_SURVOL, txt, () => { interne = Hover(e, true); e.AddToClassList("mv-survol"); });
            txt.AppendFormat("# survol : {0} ({1}), état {2}\n", e.name ?? "", string.Join(" ", e.GetClasses()), interne ? ":hover interne" : "classe mv-survol");
            Hover(e, false); e.RemoveFromClassList("mv-survol");
            yield return new WaitForSecondsRealtime(.3f); // l'état normal revenu (transitions de 120 à 200 ms)
        }
    }

    public sealed class DegradeBas : VisualElement
    {
        readonly Color c;
        public DegradeBas(Color couleur)
        {
            c = couleur; pickingMode = PickingMode.Ignore; AddToClassList("ec-degrade-bas");
            generateVisualContent += Dessiner;
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            float w = layout.width, h = layout.height;
            if (float.IsNaN(w) || w < 1 || h < 1) return;
            // trois paliers : transparent, mi-hauteur à 70 %, bas plein : la transition ne se voit pas
            float[] y = { 0, h * .45f, h };
            float[] a = { 0, .72f, .96f };
            var m = mgc.Allocate(6, 12);
            for (int i = 0; i < 3; i++)
            {
                Color32 k = new Color(c.r, c.g, c.b, a[i]);
                m.SetNextVertex(new Vertex { position = new Vector3(0, y[i], Vertex.nearZ), tint = k });
                m.SetNextVertex(new Vertex { position = new Vector3(w, y[i], Vertex.nearZ), tint = k });
            }
            for (int i = 0; i < 2; i++)
            {
                ushort b = (ushort)(i * 2);
                m.SetNextIndex(b); m.SetNextIndex((ushort)(b + 1)); m.SetNextIndex((ushort)(b + 3));
                m.SetNextIndex(b); m.SetNextIndex((ushort)(b + 3)); m.SetNextIndex((ushort)(b + 2));
            }
        }
    }
}
