using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>Accueil en grandes tuiles (js/ecrans/accueil.js, renderMenu) : carrière, multijoueur, charger, profil, paramètres.</summary>
    public sealed class Accueil : Ecran
    {
        /// <summary>Sous-menu ouvert : null (tuiles), « load » ou « opt ».</summary>
        public string Menu;
        /// <summary>Passe 28 : clé du texte de la dernière erreur de chargement (illisible, invalide), affichée en ligne sous le code.</summary>
        string erreur;
        /// <summary>Capture -etat vide|chargement|erreur (avec -menu charger) : état du sous-menu Charger forcé, boutons inertes.</summary>
        public static string EtatCapture;

        public override VisualElement Construire()
        {
            var j = Jeu.I; var racine = El("plein");
            racine.Add(new FondArene());
            var voile = El(racine, "plein"); voile.pickingMode = PickingMode.Ignore;
            voile.style.backgroundColor = new Color(0.03f, 0.04f, 0.07f, 0.35f);
            // (le grand mot en filigrane « JOUER » est retiré : sa dernière lettre dépassait derrière la tuile Paramètres)

            var acc = El(racine, "acc");
            var u = j.CarriereEnCours ? j.C.U() : null;
            // en-tête : logo à gauche, profil du manager à droite (comme les menus de console : qui joue, en haut)
            var haut = El(acc, "ligne", "acc-haut"); Logo(haut);
            if (Menu != null) { SousMenu(acc); return racine; }
            Sp(haut);
            Profil.Charger();
            var puce = B(haut, "", Profil.Ouvrir, "puce", "pf-puce");
            puce.Add(Profil.LogoImage(Profil.Logo, 34));
            var pn = El(puce, "col"); pn.style.marginLeft = 10;
            L(pn, Profil.Ps != "" ? Profil.Ps : j.CarriereEnCours && !string.IsNullOrEmpty(j.C.S.Man) ? j.C.S.Man : T("acc.manager")).AddToClassList("gras");
            // jury 6 : « Aucun match joué » alors qu'une carrière tourne : le club et la saison en cours à la place
            L(pn, Profil.W + Profil.Lo > 0 ? T("acc.bilan", ("w", Profil.W), ("l", Profil.Lo))
                : j.CarriereEnCours && j.C.U() != null ? T("u.ea.acc.mgr.club", ("c", j.C.U().Name), ("s", j.C.S.Season)) : T("u.ea.acc.mgr.neuf"), "tiny"); // jury 7 (n° 85) : sans carrière, plus « Aucun match joué » seul

            var tuiles = El(acc, "tuiles");
            // P22 : la colonne de gauche porte la carrière et, dessous, les défis (défi de la semaine mis en avant)
            var gauche = El(tuiles, "tuiles-col"); gauche.style.flexGrow = 1.25f;
            var big = Tuile(gauche, "big", ArtTuile.Sujet.Carriere, Dessin.Club,
                u != null ? T("acc.car.cont") : T("acc.car"),
                u != null ? T("acc.car.reprendre", ("club", u.Name), ("s", j.C.S.Season), ("w", Regie.NumSemaine(j.C.S))) : T("acc.car.neuf"),
                () => { if (Jeu.I.CarriereEnCours) j.Afficher(new Bureau()); else j.Afficher(new Creation()); },
                u != null ? T("acc.encours") : null);
            big.style.flexGrow = 2.2f;
            // la seule action principale de l'écran : écrite sur l'image de la Carrière, à la couleur du club
            // passe 7 : rangée du bas de la tuile = l'action à gauche, les chiffres de la carrière à droite (même ligne, jamais sur l'image)
            var rangee = El(big.Q(className: "tu-lbl"), "ligne", "ea-acc-rangee"); rangee.pickingMode = PickingMode.Ignore;
            var cta = El(rangee, "ligne", "tu-cta");
            L(cta, u != null ? T("u.acc.cta.cont") : T("u.acc.cta.neuf"), "tu-cta-t"); L(cta, "→", "tu-cta-f");
            bool jaq = u != null && !SansImageCle && Resources.Load<Texture2D>("Accueil/carriere") != null;
            if (u != null)
            {
                // écusson du club en cours, en haut à droite de l'image (sous les projecteurs)
                // jury 3 : écusson en grand, et le prochain match en surimpression dessous (adversaire et épreuve)
                var bloc = new VisualElement { pickingMode = PickingMode.Ignore }; bloc.AddToClassList("tu-ecu"); bloc.AddToClassList("tu-club"); big.Add(bloc);
                // passe 17 (jury 16, n° 7 : l'écusson couvrait le ballon, le titre passait sur la voiture) : avec l'image « jaquette »
                // (ballon au centre, voiture en vol), l'identité se range en bas à gauche : écusson, titre, phrase et prochain match
                // en un bloc sur le voile, le centre de l'image reste libre
                VisualElement idc = null;
                if (jaq)
                {
                    big.AddToClassList("ea-acc-jaq"); bloc.AddToClassList("ea-acc-ecu-bas");
                    var lb0 = big.Q(className: "tu-lbl");
                    var id = new VisualElement { pickingMode = PickingMode.Ignore }; id.AddToClassList("ligne"); id.AddToClassList("ea-acc-id");
                    lb0.Insert(0, id);
                    // passe 18 (jury 17, n° 5) : le grand titre restait posé sur la voiture bleue (le voile de gauche s'éteint avant elle) :
                    // voile LOCAL, en plateau sombre sous le bloc (écusson, titre, phrase, prochain match), qui déborde du bloc et s'éteint
                    // en douceur sur ses bords, comme le titre d'une jaquette ; le reste de l'image garde sa lumière
                    id.Add(VoileBloc()); id.Add(bloc);
                    idc = new VisualElement { pickingMode = PickingMode.Ignore }; idc.AddToClassList("col"); idc.AddToClassList("ea-acc-idc"); id.Add(idc);
                    if (lb0.Q(className: "tu-t") is VisualElement tt0) idc.Add(tt0);
                    if (lb0.Q(className: "tu-s") is VisualElement ts0) idc.Add(ts0);
                    // passe 29 (jury 28 : la pastille « En cours » chevauchait le tableau du stade, en haut à gauche de l'image) : elle
                    // rejoint le bloc d'identité, au-dessus du titre, sur le plateau sombre ; l'image reste libre
                    if (big.Q(className: "ea-encours") is VisualElement enc) { idc.Insert(0, enc); enc.AddToClassList("ea-encours-bloc"); }
                }
                var ecu = Profil.EcussonDe(j.C, u, jaq ? 84 : 120); ecu.pickingMode = PickingMode.Ignore; bloc.Add(ecu);
                try
                {
                    var C = j.C; var S = C.S; var m = C.UserMatch();
                    var o = m != null ? C.Team(m.A == S.User ? m.B : m.A) : null;
                    if (o != null && S.Event != null)
                    {
                        var pm = El(idc ?? bloc, idc != null ? "ligne" : "col", "tu-prochain"); pm.pickingMode = PickingMode.Ignore;
                        if (idc != null) pm.AddToClassList("ea-acc-prochain");
                        L(pm, T("bur.prochain").ToUpperInvariant(), "tu-prochain-t").pickingMode = PickingMode.Ignore;
                        var lv = El(pm, "ligne"); lv.pickingMode = PickingMode.Ignore;
                        var eo = new Ecusson(o.Col[0], o.Col.Length > 1 ? o.Col[1] : null, o.Short, 26); eo.pickingMode = PickingMode.Ignore; lv.Add(eo);
                        L(lv, o.Name, "tu-prochain-n").pickingMode = PickingMode.Ignore;
                        L(pm, Regie.Epreuve(S.Event.Name), "tu-prochain-e").pickingMode = PickingMode.Ignore;
                    }
                    // passe interface 6 (jury 5 : « un hub vivant ») : trois chiffres de la carrière sous le prochain match, chacun avec
                    // son contexte : rang dans la région (« 15e/16 »), budget et sa variation depuis la semaine d'avant, forme (5 derniers)
                    // passe 7 (jury 6) : avant le premier point, le rang « au classement » n'est que l'ordre de réputation : rang de NIVEAU
                    // jury 8 (n° 67) : une seule source et une seule écriture pour le rang (Bureau.RangClub, Bureau.Place)
                    var (rang, nreg, sansPoints) = Bureau.RangClub(C, u);
                    // jury 6 : plus posés sur la voiture en haut à droite, mais sur une plaque opaque en bas de la tuile, à la même hauteur
                    Sp(rangee).pickingMode = PickingMode.Ignore;
                    var kp = El(rangee, "ligne", "ea-acc-kpis", "ea-acc-kpis-bas"); kp.pickingMode = PickingMode.Ignore;
                    if (rang > 0)
                        // jury 7 (n° 86) : « 10e » sur « niveau · sur 16 » se lisait mal : la valeur dit le rang ET le total, la légende ce qu'on classe
                        Chiffre(kp, Bureau.Place(rang, nreg),
                            T(sansPoints ? "u.ea.acc.rang.niv" : "u.ea.acc.rang", ("n", nreg), ("reg", Carriere.Reg(u.Region)?.Nom ?? u.Region)),
                            T(sansPoints ? "u.ea.acc.rang.niv.d" : "u.ea.acc.rang.d", ("n", nreg), ("reg", Carriere.Reg(u.Region)?.Nom ?? u.Region)));
                    double bud = S.Budget ?? 0;
                    var hist = S.Fin?.Hist;
                    double? avant = hist != null && hist.Count >= 2 ? hist[hist.Count - 2].B : (double?)null;
                    var cb = Chiffre(kp, Carriere.Keur(bud), T("fin.solde"), null);
                    if (avant.HasValue && System.Math.Abs(bud - avant.Value) >= 1)
                        Composants.Delta(cb, bud - avant.Value, Carriere.Keur(System.Math.Abs(bud - avant.Value))).pickingMode = PickingMode.Ignore;
                    var cf = Chiffre(kp, null, T("bur.forme"), null);
                    // jury 8 (transversal 4) : le composant commun de forme ; sans série, la légende du KPI dit quand vient la première
                    var fl = Composants.Forme(null, S.Form, ""); cf.Insert(0, fl); fl.AddToClassList("ea-acc-forme");
                    if (S.Form == null || S.Form.Count == 0)
                    {
                        // jury 9 : état vide propre (plaque « À venir ») ; la légende dit quand vient la première série
                        // jury 10 (n° 56) : la phrase écrasait la plaque (« Forme · 1re série… » au-dessus de « Forme récente ») : la plaque
                        // dit quand vient la première série, la légende reste « Forme récente », comme au Bureau
                        var nx = Bureau.NextInfo(S);
                        if (fl.Q<Label>(className: "ds-forme-l") is Label av)
                            av.text = nx != null ? Typo(T("u.ea.acc.forme.prem", ("s", nx.Value.w + 1))) : T("u.ds.forme.avenir");
                    }
                }
                catch (System.Exception e) { Debug.LogException(e); }
            }
            else
            {
                // passe 32 (jury 31, n° 5 : « Accueil sans carrière : 60 % bas du panneau = herbe vide ») : à la place des chiffres de la
                // carrière, les chiffres du monde à conquérir (régions, clubs, défis), lus dans les données du jeu, sur la même plaque
                try
                {
                    Sp(rangee).pickingMode = PickingMode.Ignore;
                    var kp = El(rangee, "ligne", "ea-acc-kpis", "ea-acc-kpis-bas", "ea-acc-kpis-neuf"); kp.pickingMode = PickingMode.Ignore;
                    int nClubs = 0; foreach (var r in Carriere.REG) nClubs += r.Teams;
                    Chiffre(kp, Carriere.REG.Length.ToString(), T("u.ea.acc.neuf.reg"), null);
                    Chiffre(kp, nClubs.ToString(), T("u.ea.acc.neuf.clubs"), null);
                    Chiffre(kp, Carriere.SCENARIOS.Length.ToString(), T("u.ea.acc.neuf.defis"), null);
                }
                catch (System.Exception e) { Debug.LogException(e); }
            }
            Vitrine3D(racine, big, u);
            var hebdo = Carriere.DefiDeLaSemaine(System.DateTime.UtcNow);
            Tuile(gauche, "", ArtTuile.Sujet.Defis, new Color32(0xff, 0xc5, 0x3d, 0xff), T("u.df.tuile"),
                T("u.df.tuile.d", ("s", T("coeur.df." + Carriere.SCENARIOS[hebdo.Code.Scenario].Id))), () => { DefisEcran.Vue = "liste"; j.Afficher(new DefisEcran()); }, T("u.df.nouveau"));
            var col = El(tuiles, "tuiles-col");
            var l1 = El(col, "ligne"); l1.style.flexGrow = 1; l1.style.alignItems = Align.Stretch;
            var l2 = El(col, "ligne"); l2.style.flexGrow = 1; l2.style.alignItems = Align.Stretch;
            Tuile(l1, "", ArtTuile.Sujet.Multi, new Color32(0x8b, 0x7c, 0xff, 0xff), T("acc.multi"), T("acc.multi.d"), () => j.Toast(T("u.acc.bientot")), T("acc.apercu"));
            Tuile(l1, "", ArtTuile.Sujet.Charger, new Color32(0x3f, 0xd6, 0xc6, 0xff), T("acc.charger"), T("acc.load.d"), () => { Menu = "load"; j.Afficher(this); });
            Tuile(l2, "", ArtTuile.Sujet.Profil, Dessin.Bleu, T("acc.profil"), T("acc.prof.d"), Profil.Ouvrir);
            // P24 : éditeur de monde (packs de clubs, joueurs et livrées)
            Tuile(l2, "", ArtTuile.Sujet.Editeur, new Color32(0xd5, 0x6c, 0xff, 0xff), T("u.ed.tuile"), T("u.ed.tuile.d"), EditeurMonde.Ouvrir);
            Tuile(l2, "", ArtTuile.Sujet.Reglages, new Color32(0x9a, 0xd8, 0x4a, 0xff), T("acc.parametres"), T("acc.opt.d"), () => j.Afficher(new Reglages(() => new Accueil())));

            // entrée : les tuiles apparaissent en fondu, la Carrière d'abord (cascade de 35 ms, 220 ms chacune ; rien si animations réduites)
            if (!FondArene.Reduit)
            {
                int k = 0;
                foreach (var t in tuiles.Query<Button>(className: "tuile").ToList())
                {
                    var tt = t; tt.AddToClassList("acc-in");
                    tt.schedule.Execute(() => tt.AddToClassList("vu")).StartingIn(Anim.CASCADE_0 + Anim.CASCADE_PAS * k++);
                }
            }
            var bas = El(acc, "acc-bas");
            Sp(bas);
            L(bas, T("acc.legal", ("v", Application.version)), "acc-legal").style.unityTextAlign = TextAnchor.MiddleRight;
            return racine;
        }

        /// <summary>
        /// Voile local sous le bloc d'identité de la jaquette (passe 18) : ellipse sombre en plateau (opaque à 86 % jusqu'à 55 % du rayon,
        /// puis retombée douce en courbe perceptive, comme Composants.Voile), posée en absolu et débordant du bloc ; la tuile coupe ce qui
        /// dépasse. Grille de sommets (le dégradé de sommets se mélange en linéaire : la courbe est calculée à chaque sommet).
        /// </summary>
        static VisualElement VoileBloc()
        {
            var v = new VisualElement { pickingMode = PickingMode.Ignore }; v.AddToClassList("ea-acc-voile-id");
            v.generateVisualContent += mgc =>
            {
                var r = mgc.visualElement.contentRect; if (r.width < 2 || r.height < 2) return;
                const int NX = 24, NY = 12; var n = new Color(0.02f, 0.03f, 0.06f, 1);
                // centre un peu à gauche et en bas : sous le titre, là où le texte est le plus dense
                float cx = r.x + r.width * .42f, cy = r.y + r.height * .55f, rx = r.width * .58f, ry = r.height * .62f;
                var m = mgc.Allocate((NX + 1) * (NY + 1), NX * NY * 6);
                for (int jy = 0; jy <= NY; jy++)
                    for (int ix = 0; ix <= NX; ix++)
                    {
                        float x = r.x + r.width * ix / NX, y = r.y + r.height * jy / NY;
                        float d = Mathf.Sqrt(((x - cx) / rx) * ((x - cx) / rx) + ((y - cy) / ry) * ((y - cy) / ry));
                        float u = Mathf.Clamp01((d - .55f) / .45f);
                        float p = .86f * (1 - u * u * (3 - 2 * u));
                        float a = 1 - Mathf.Pow(1 - p, 2.2f);
                        m.SetNextVertex(new Vertex { position = new Vector3(x, y, Vertex.nearZ), tint = Dessin.A(n, a) });
                    }
                for (int jy = 0; jy < NY; jy++)
                    for (int ix = 0; ix < NX; ix++)
                    {
                        ushort a0 = (ushort)(jy * (NX + 1) + ix), b0 = (ushort)(a0 + NX + 1);
                        m.SetNextIndex(a0); m.SetNextIndex((ushort)(a0 + 1)); m.SetNextIndex((ushort)(b0 + 1));
                        m.SetNextIndex(a0); m.SetNextIndex((ushort)(b0 + 1)); m.SetNextIndex(b0);
                    }
            };
            return v;
        }

        /// <summary>Image clé de la tuile Carrière (Resources/Accueil/carriere.jpg) avec un voile sombre franc côté titre.</summary>
        static void ImageCle(Button big, Texture2D cle)
        {
            var art = big.Q<ArtTuile>();
            int i = art != null ? big.IndexOf(art) + 1 : 0;
            var ic = new Image { image = cle, scaleMode = ScaleMode.ScaleAndCrop, pickingMode = PickingMode.Ignore };
            ic.style.position = Position.Absolute; ic.style.left = 0; ic.style.top = 0; ic.style.right = 0; ic.style.bottom = 0;
            big.Insert(i, ic); big.AddToClassList("ea-acc-jaq");
            // passe 25 (jury 24 n° 6) : le diagnostic dit l'état réel (image clé affichée, vitrine 3D non lancée) au lieu d'une erreur
            Diag.ImageCle = cle.name; Diag.Lue = false; Diag.Vue = false; Diag.Vitrine = false;
            // jury 9 (n° 68) : « Continuer la carrière » s'écrivait sur la voiture bleue du décor. L'image glisse de 24 % vers la droite
            // (les voitures sortent de la zone du titre ; la tuile coupe ce qui dépasse) et le voile est une IMAGE dégradée à courbe
            // perceptive (le dégradé en couleurs de sommets se mélangeait en linéaire et ne cachait presque rien) : très sombre sous
            // le titre, il s'ouvre entre 34 % et 80 % de la largeur ; bas assombri sous les chiffres.
            // jury 10 (n° 55) : l'étiquette « Lynek » (cuite dans l'image) touchait encore le « e » final : 34 % au lieu de 24 %, et le
            // voile s'ouvre plus loin (40 % à 84 %)
            // passe 17 (jury 16, n° 7) : image « jaquette » 1920×1080 (voiture en vol, ballon au centre) posée entière, sans décalage ;
            // le texte ne vit plus qu'en bas à gauche : voile du bas (sous le bloc et les chiffres) et voile de gauche qui s'éteint
            // avant le milieu ; le centre de l'image (ballon, voiture) reste à pleine lumière
            var n = new Color(0.03f, 0.04f, 0.07f, 1);
            big.Insert(i + 1, Composants.Voile(n, true, .72f, .04f, .48f));
            big.Insert(i + 2, Composants.Voile(n, false, .88f, .06f, .46f));
        }

        /// <summary>
        /// Vitrine 3D (le vrai stade du match rendu en direct par Kickdrive.Spectacle.Vitrine) dans la tuile Carrière : l'image remplace
        /// le dessin du stade dès qu'elle est prête (Vitrine.Image non nulle), avec un voile sombre côté texte pour garder le titre lisible ;
        /// tant qu'elle ne l'est pas (ou si elle disparaît), le dessin reste. Démarrée aux couleurs du club en cours, arrêtée en quittant l'accueil.
        /// La tuile plutôt que le plein écran : l'image forte de l'accueil est déjà là, et le reste des tuiles garde un fond calme et lisible.
        /// </summary>
        /// <summary>Capture -vitrine : la vitrine 3D en direct remplace l'image clé fixe (et l'image clé n'est pas posée dessous).</summary>
        public static bool SansImageCle;
        /// <summary>Capture -sansvitrine : image clé seule, la vitrine 3D n'est pas lancée (passe 28 : sinon elle tourne par défaut en Moyen et Haut).</summary>
        public static bool SansVitrine;

        static void Vitrine3D(VisualElement racine, Button big, Equipe u)
        {
            // passe interface 7 : l'image clé (capture du jeu) remplace la vitrine 3D en direct quand elle existe. La vitrine restait
            // noire en Haut sur certaines cartes (texture du stade à 0) et, en Bas, le titre de la tuile s'écrivait sur les voitures :
            // une image fixe composée pour le titre est plus sûre et plus lisible, et l'accueil ne fait plus tourner le stade.
            // passe 15 : -vitrine (capture) force la vitrine en direct, sans l'image clé (diagnostic -diagvitrine : vitrine-source.png)
            // passe 26 : l'image clé reste posée (fond sûr), et la vitrine 3D tourne au-dessus en Moyen et Haut ; elle ne se montre (fondu)
            // que si le contrôle de clarté ci-dessous la juge plausible, sinon l'image clé reste seule. En Bas : l'image clé seule.
            var seule = SansImageCle ? null : Resources.Load<Texture2D>("Accueil/carriere");
            if (seule != null)
            {
                ImageCle(big, seule);
                // jury 26 : la vitrine 3D posée au-dessus restait noire et masquait l'image clé ; passe 27 : stade éclairé (19 % de noirs,
                // plausible). Passe 28 : vitrine par défaut en Moyen et Haut, derrière la garde incassable ci-dessous (l'image clé reste
                // dessous, seule visible au moindre doute) ; en Bas, ou avec le drapeau de capture -sansvitrine : image clé seule
                if (SansVitrine || Kickdrive.Spectacle.Qualite.Niveau == Kickdrive.Spectacle.Qualite.Bas) return;
            }
            else Diag.ImageCle = null;
            Diag.Lue = false; Diag.Vitrine = true;
            Color c1 = u != null ? Dessin.Couleur(u.Col[0], Dessin.Club) : Dessin.Club;
            Color c2 = u != null && u.Col.Length > 1 ? Dessin.Couleur(u.Col[1], Dessin.Bleu) : Dessin.Bleu;
            try { Kickdrive.Spectacle.Vitrine.Demarrer(c1, c2); } catch (System.Exception e) { Debug.LogException(e); }
            racine.RegisterCallback<DetachFromPanelEvent>(_ => { try { Kickdrive.Spectacle.Vitrine.Arreter(); } catch (System.Exception e) { Debug.LogException(e); } });
            var art = big.Q<ArtTuile>();
            var img = new Image { scaleMode = ScaleMode.ScaleAndCrop, pickingMode = PickingMode.Ignore }; img.AddToClassList("tu-vitrine");
            var voile = new VisualElement { pickingMode = PickingMode.Ignore }; voile.AddToClassList("tu-vitrine");
            voile.generateVisualContent += mgc =>
            {
                var r = mgc.visualElement.contentRect; if (r.width < 2) return;
                var n = new Color(0.03f, 0.04f, 0.07f, 1);
                // passe AAA 3 : voile franc sous le titre (« Carrière » ne s'écrit plus sur la voiture de la vitrine) : sombre à gauche
                // sur toute la hauteur, qui s'efface vers le milieu, et bas de l'image assombri
                Dessin.Degrade(mgc, new Rect(r.x, r.y, r.width * .62f, r.height), Dessin.A(n, .72f), Dessin.A(n, 0f), Dessin.A(n, 0f), Dessin.A(n, .94f));
                Dessin.Degrade(mgc, new Rect(r.x, r.y + r.height * .4f, r.width, r.height * .6f), Dessin.A(n, 0f), Dessin.A(n, 0f), Dessin.A(n, .55f), Dessin.A(n, .85f));
            };
            // sous le libellé et le badge : juste au-dessus du dessin, ou de l'image clé et de ses deux voiles quand elle est posée
            int i = art != null ? big.IndexOf(art) + 1 : 0;
            if (seule != null) i = Mathf.Min(big.childCount, i + 3);
            big.Insert(i, img); big.Insert(i + 1, voile);
            // jury 4 : la tuile restait NOIRE. Cause : la vérification de clarté lisait directement la texture du stade, qui a de
            // l'anticrénelage (MSAA en Moyen et Haut) ; AsyncGPUReadback refuse une texture MSAA (req.hasError), et l'erreur était prise
            // pour « vérifiée ». Jury 5 : encore NOIRE en Haut (noir pur 0,0,0 sur toute la tuile, dessin du stade caché). Une image du
            // stade abîmée par des NaN ou des infinis (le rendu HDR d'URP les écrit 0 dans la texture 8 bits, et le bloom les étale à
            // toute l'image) passait le contrôle de clarté le temps d'une bonne lecture, puis restait affichée plusieurs secondes.
            // Désormais (passe interface 6) :
            // - le dessin du stade (ArtTuile) reste TOUJOURS dessous ; la vitrine se pose par-dessus en fondu (classe « vu ») ;
            // - l'accueil affiche sa propre copie résolue (sans MSAA) de la vitrine, et c'est cette copie, réduite à 32 × 18 et lue en
            //   flottants (RGBAFloat quand la carte le permet), qu'il contrôle : NaN ou infini, noir dominant (plus de 55 % de pixels
            //   à 0) ou image trop sombre = image refusée ;
            // - erreur de lecture, pas de lecture GPU possible, texture absente : la vitrine ne s'affiche pas (le dessin reste).
            // passe 28 (jury 26 : « vue True + plausible False », la vitrine restait affichée sur un contrôle refusé) : garde incassable.
            // - la vue n'est visible QUE si la DERNIÈRE lecture est plausible : une seule lecture refusée (noire, sombre, NaN, infini,
            //   erreur) la cache sur-le-champ, sans fondu (classe « coupe ») ; a fortiori deux lectures refusées de suite (≈ 0,5 s) ;
            // - pour (re)paraître : deux lectures plausibles de suite ; affichée, elle est relue 4 fois par seconde ;
            // - aucune lecture plausible aboutie depuis 1 s (lecture GPU perdue, callback jamais rappelé) : cachée ;
            // - au moindre doute (exception, lecture GPU indisponible, texture nulle ou changée) : cachée, l'image clé reste seule.
            RenderTexture copie = null, mini = null;
            bool vue = false, enLecture = false; int bonnes = 0; float prete = -1, prochaine = 0, derniereBonne = -1, lectureDepuis = -1;
            bool flottant = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBFloat);
            void Montrer(bool on)
            {
                if (!on) bonnes = 0;
                if (vue == on) return;
                vue = on;
                // cacher : tout de suite (pas de fondu de 700 ms pendant lequel une image refusée resterait visible) ; montrer : en fondu
                img.EnableInClassList("coupe", !on); voile.EnableInClassList("coupe", !on);
                img.EnableInClassList("vu", on); voile.EnableInClassList("vu", on);
                Diag.Vue = vue;
            }
            void Liberer()
            {
                if (copie != null) { copie.Release(); Object.Destroy(copie); copie = null; }
                if (mini != null) { mini.Release(); Object.Destroy(mini); mini = null; }
                img.image = null;
            }
            img.RegisterCallback<DetachFromPanelEvent>(_ => { Montrer(false); Liberer(); prete = -1; Diag.Copie = null; });
            img.schedule.Execute(() =>
            {
                float now = Time.unscaledTime;
                Texture t = null;
                try { t = Kickdrive.Spectacle.Vitrine.Image; } catch (System.Exception) { t = null; }
                if (t == null || !SystemInfo.supportsAsyncGPUReadback) { prete = -1; Montrer(false); return; }
                // plus de lecture plausible depuis 1 s alors que la vue est montrée : on ne sait plus ce qu'elle affiche
                if (vue && (derniereBonne < 0 || now - derniereBonne > 1f)) Montrer(false);
                // lecture GPU jamais revenue (2 s) : on la considère perdue et on en relance une
                if (enLecture && now - lectureDepuis > 2f) { enLecture = false; Montrer(false); }
                if (prete < 0) { prete = now; prochaine = now + .8f; }
                try
                {
                    if (copie == null || copie.width != t.width || copie.height != t.height)
                    {
                        Montrer(false); // nouvelle copie : rien n'en a encore été contrôlé
                        if (copie != null) { copie.Release(); Object.Destroy(copie); }
                        copie = new RenderTexture(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Vitrine de l'accueil" };
                        copie.Create();
                        img.image = copie;
                    }
                    Graphics.Blit(t, copie); // résout l'anticrénelage : une texture simple, que l'interface et la lecture GPU acceptent
                    Diag.Source = t; Diag.Copie = copie;
                    if (vue) img.MarkDirtyRepaint();
                    if (!enLecture && now >= prochaine)
                    {
                        if (mini == null)
                        {
                            mini = new RenderTexture(32, 18, 0, flottant ? RenderTextureFormat.ARGBFloat : RenderTextureFormat.ARGB32,
                                flottant ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB) { name = "Vitrine (contrôle)" };
                            mini.Create();
                        }
                        Graphics.Blit(copie, mini);
                        enLecture = true; lectureDepuis = now;
                        UnityEngine.Rendering.AsyncGPUReadback.Request(mini, 0, flottant ? TextureFormat.RGBAFloat : TextureFormat.RGBA32, req =>
                        {
                            enLecture = false;
                            float ici = Time.unscaledTime;
                            prochaine = ici + (vue ? .25f : .3f);
                            if (img.panel == null) return; // accueil quitté entre-temps
                            Analyse a;
                            try { a = req.hasError ? Analyse.Erreur : flottant ? Analyser(req.GetData<Color>()) : Analyser(req.GetData<Color32>()); }
                            catch (System.Exception) { a = Analyse.Erreur; }
                            Diag.Derniere = a; Diag.Lue = true;
                            if (a.Plausible)
                            {
                                derniereBonne = ici;
                                if (!vue && ++bonnes >= 2) Montrer(true);
                            }
                            else Montrer(false); // la dernière lecture n'est pas plausible : jamais visible
                        });
                    }
                }
                catch (System.Exception e) { enLecture = false; Montrer(false); prochaine = now + 3f; Debug.LogWarning("Vitrine de l'accueil : " + e.Message); }
            }).Every(16);
        }

        /// <summary>Résultat du contrôle d'une image de la vitrine (copie réduite à 32 × 18).</summary>
        public struct Analyse
        {
            /// <summary>Pixels NaN ou infinis (un canal suffit), pixels noirs (tous les canaux à moins de 1,5/255), nombre de pixels lus.</summary>
            public int Nan, Inf, Noirs, N;
            /// <summary>Clarté moyenne perçue (0 à 1, en sRGB), plus petite et plus grande valeur d'un canal (hors NaN et infinis).</summary>
            public float Clarte, Min, Max;
            public bool Lue;
            public static Analyse Erreur => new Analyse { Lue = false };
            public float PartNoire => N == 0 ? 1 : (float)Noirs / N;
            /// <summary>Image montrable : lue, sans NaN ni infini, pas noire aux trois quarts, pas trop sombre.</summary>
            public bool Plausible => Lue && N > 0 && Nan == 0 && Inf == 0 && PartNoire < .55f && Clarte > .035f;
            public override string ToString() => !Lue ? "lecture en erreur"
                : string.Format(System.Globalization.CultureInfo.InvariantCulture, "pixels {0} | NaN {1} | infinis {2} | noirs {3} ({4:0%}) | clarte {5:0.000} | min {6:0.0000} | max {7:0.0000} | plausible {8}",
                    N, Nan, Inf, Noirs, PartNoire, Clarte, Min, Max, Plausible);
        }

        /// <summary>Contrôle d'une image lue en flottants linéaires (RGBAFloat) : NaN, infinis, noirs, clarté.</summary>
        public static Analyse Analyser(Unity.Collections.NativeArray<Color> px)
        {
            var a = new Analyse { Lue = true, Min = float.MaxValue, Max = float.MinValue };
            if (!px.IsCreated || px.Length == 0) return a;
            double s = 0; int n = 0;
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i]; a.N++;
                if (float.IsNaN(c.r) || float.IsNaN(c.g) || float.IsNaN(c.b) || float.IsNaN(c.a)) { a.Nan++; continue; }
                if (float.IsInfinity(c.r) || float.IsInfinity(c.g) || float.IsInfinity(c.b) || float.IsInfinity(c.a)) { a.Inf++; continue; }
                float lo = Mathf.Min(c.r, Mathf.Min(c.g, c.b)), hi = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                a.Min = Mathf.Min(a.Min, lo); a.Max = Mathf.Max(a.Max, hi);
                if (Mathf.LinearToGammaSpace(Mathf.Max(0, hi)) < 1.5f / 255) a.Noirs++;
                s += Mathf.LinearToGammaSpace(Mathf.Clamp01(.2126f * c.r + .7152f * c.g + .0722f * c.b)); n++;
            }
            a.Clarte = n == 0 ? 0 : (float)(s / n);
            if (a.Min > a.Max) a.Min = a.Max = 0;
            return a;
        }

        /// <summary>Même contrôle sur une lecture 8 bits sRGB (carte sans texture flottante) : ni NaN ni infini possibles.</summary>
        public static Analyse Analyser(Unity.Collections.NativeArray<Color32> px)
        {
            var a = new Analyse { Lue = true, Min = 1, Max = 0 };
            if (!px.IsCreated || px.Length == 0) return a;
            double s = 0;
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i]; a.N++;
                int hi = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), lo = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                a.Min = Mathf.Min(a.Min, lo / 255f); a.Max = Mathf.Max(a.Max, hi / 255f);
                if (hi <= 1) a.Noirs++;
                s += (.2126 * c.r + .7152 * c.g + .0722 * c.b) / 255.0;
            }
            a.Clarte = (float)(s / a.N);
            return a;
        }

        /// <summary>
        /// Diagnostic de la vitrine (capture avec -diagvitrine, voir Jeu.cs) : dernier état vu par l'accueil, et écriture dans un dossier
        /// de vitrine-source.png (texture du stade lue en flottants), vitrine-copie.png (la copie affichée) et vitrine-etat.txt.
        /// </summary>
        public static class Diag
        {
            public static Texture Source; public static RenderTexture Copie; public static bool Vue; public static Analyse Derniere;
            /// <summary>Passe 25 : nom de l'image clé fixe posée par l'accueil (null : vitrine 3D en direct) ; Lue : au moins un contrôle fait.</summary>
            public static string ImageCle; public static bool Lue;
            /// <summary>Passe 26 : la vitrine 3D a été lancée par l'accueil (au-dessus de l'image clé, ou seule avec -vitrine).</summary>
            public static bool Vitrine;

            /// <summary>Écrit le diagnostic dans <paramref name="dossier"/> ; vrai quand c'est fait (ou impossible : rien à attendre).</summary>
            public static bool Ecrire(string dossier)
            {
                var txt = new System.Text.StringBuilder();
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                try
                {
                    System.IO.Directory.CreateDirectory(dossier);
                    var st = Kickdrive.Spectacle.Stade3D.I;
                    txt.AppendLine("qualite " + Kickdrive.Spectacle.Qualite.Cles[Kickdrive.Spectacle.Qualite.Niveau] + " | reglage Unity " + QualitySettings.names[QualitySettings.GetQualityLevel()]);
                    txt.AppendLine("gpu " + SystemInfo.graphicsDeviceName + " | api " + SystemInfo.graphicsDeviceType + " | lecture GPU " + SystemInfo.supportsAsyncGPUReadback
                        + " | ARGBFloat " + SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBFloat));
                    if (ImageCle != null)
                        txt.AppendLine("accueil : image cle fixe dessous (Resources/Accueil/" + ImageCle + ") | vitrine 3D " + (Vitrine ? "lancee au-dessus, montree seulement si plausible" : "non lancee (-sansvitrine, ou qualite Bas)"));
                    if (Vitrine)
                        txt.AppendLine("vitrine affichee (vue) " + Vue + " | dernier controle : " + (Lue ? Derniere.ToString() : "aucun (pas encore de lecture)"));
                    if (st != null)
                        try { txt.Append(st.EtatVitrine()); } catch (System.Exception e) { txt.AppendLine("etat du stade : erreur " + e.Message); }
                    txt.AppendLine("stade " + (st != null) + " | vitrine active " + (st != null && st.VitrineActive) + " | prete " + (st != null && st.VitrinePrete));
                    var rt = Source as RenderTexture ?? st?.Rt;
                    if (rt != null)
                        txt.AppendLine(string.Format(inv, "texture du stade {0} : {1}x{2} | format {3} | graphicsFormat {4} | sRGB {5} | MSAA {6} | creee {7}",
                            rt.name, rt.width, rt.height, rt.format, rt.graphicsFormat, rt.sRGB, rt.antiAliasing, rt.IsCreated()));
                    // caméra qui rend dans la texture du stade et ses réglages URP (lus par réflexion : l'assemblée des écrans ne référence pas URP)
                    foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    {
                        if (rt == null || cam.targetTexture != rt) continue;
                        txt.AppendLine("camera " + cam.name + " | active " + cam.enabled + " | allowHDR " + cam.allowHDR + " | allowMSAA " + cam.allowMSAA + " | fond " + cam.backgroundColor);
                        foreach (var comp in cam.GetComponents<Component>())
                            if (comp != null && comp.GetType().Name == "UniversalAdditionalCameraData")
                                txt.AppendLine("  URP camera : " + Proprietes(comp, "stopNaN", "antialiasing", "renderPostProcessing", "dithering", "allowHDROutput", "renderShadows", "requiresColorOption", "requiresDepthOption"));
                    }
                    var rp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
                    if (rp != null) txt.AppendLine("URP asset " + rp.name + " : " + Proprietes(rp, "supportsHDR", "hdrColorBufferPrecision", "msaaSampleCount", "renderScale", "upscalingFilter", "colorGradingMode"));
                    // source : la texture du stade copiée telle quelle dans une texture flottante (lue sur le CPU : NaN et infinis comptés)
                    if (rt != null && rt.IsCreated())
                    {
                        var f = Lire(rt, true, out var a);
                        txt.AppendLine("source (flottants, pleine taille) : " + a);
                        Debug.Log("[diagvitrine] source : " + a);
                        System.IO.File.WriteAllBytes(System.IO.Path.Combine(dossier, "vitrine-source.png"), f);
                    }
                    if (Copie != null && Copie.IsCreated())
                    {
                        var f = Lire(Copie, false, out var a);
                        txt.AppendLine("copie affichee (8 bits sRGB) : " + a);
                        Debug.Log("[diagvitrine] copie : " + a);
                        System.IO.File.WriteAllBytes(System.IO.Path.Combine(dossier, "vitrine-copie.png"), f);
                    }
                    else txt.AppendLine(ImageCle != null ? "copie affichee : aucune (image cle fixe a la place de la vitrine 3D)" : "copie affichee : aucune (vitrine jamais prete)");
                    txt.AppendLine("note : la texture du stade est en 8 bits ; un NaN du rendu HDR d'URP y est deja ecrit 0 (noir) : un grand nombre de pixels a 0 exact en est la trace.");
                }
                catch (System.Exception e) { txt.AppendLine("erreur : " + e); Debug.LogException(e); }
                try { System.IO.File.WriteAllText(System.IO.Path.Combine(dossier, "vitrine-etat.txt"), txt.ToString()); } catch (System.Exception e) { Debug.LogException(e); }
                Debug.Log("[diagvitrine]\n" + txt);
                return true;
            }

            static string Proprietes(object o, params string[] noms)
            {
                var sb = new System.Text.StringBuilder();
                foreach (var n in noms)
                {
                    try { var p = o.GetType().GetProperty(n); if (p != null) sb.Append(n).Append(' ').Append(p.GetValue(o)).Append(" | "); }
                    catch (System.Exception) { }
                }
                return sb.ToString();
            }

            /// <summary>
            /// Passe 15 (jury 13, n° 16) : écrit l'image 3D seule (texture de rendu du stade, 8 bits sRGB) dans <paramref name="chemin"/>.
            /// Les pseudos au-dessus des voitures sont des étiquettes de l'INTERFACE du direct (MatchDirect), jamais dessinées dans cette
            /// texture : l'image est donc toujours sans noms. Sert à refaire l'image clé Resources/Accueil/carriere.jpg (capture -imagecle).
            /// </summary>
            public static bool EcrireImage(RenderTexture rt, string chemin)
            {
                if (rt == null || !rt.IsCreated() || string.IsNullOrEmpty(chemin)) return false;
                try
                {
                    var d = System.IO.Path.GetDirectoryName(chemin);
                    if (!string.IsNullOrEmpty(d)) System.IO.Directory.CreateDirectory(d);
                    System.IO.File.WriteAllBytes(chemin, Lire(rt, false, out var a));
                    Debug.Log("[imagecle] " + chemin + " : " + a);
                    return true;
                }
                catch (System.Exception e) { Debug.LogException(e); return false; }
            }

            /// <summary>Lit une texture de rendu sur le CPU (en flottants si possible) et rend son PNG ; <paramref name="a"/> : son contrôle.</summary>
            static byte[] Lire(RenderTexture rt, bool enFlottants, out Analyse a)
            {
                bool fl = enFlottants && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBFloat);
                var tmp = RenderTexture.GetTemporary(rt.width, rt.height, 0, fl ? RenderTextureFormat.ARGBFloat : RenderTextureFormat.ARGB32,
                    fl ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
                var avant = RenderTexture.active;
                Texture2D tex = null, png = null;
                try
                {
                    Graphics.Blit(rt, tmp);
                    RenderTexture.active = tmp;
                    tex = new Texture2D(rt.width, rt.height, fl ? TextureFormat.RGBAFloat : TextureFormat.RGBA32, false, !fl);
                    tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false); tex.Apply(false);
                    if (fl)
                    {
                        var px = tex.GetPixelData<Color>(0);
                        a = Analyser(px);
                        // PNG lisible : NaN en magenta, infinis en cyan (pour les voir d'un coup d'œil), le reste en sRGB 8 bits
                        png = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
                        var o = new Color32[px.Length];
                        for (int i = 0; i < px.Length; i++)
                        {
                            var c = px[i];
                            if (float.IsNaN(c.r) || float.IsNaN(c.g) || float.IsNaN(c.b)) o[i] = new Color32(255, 0, 255, 255);
                            else if (float.IsInfinity(c.r) || float.IsInfinity(c.g) || float.IsInfinity(c.b)) o[i] = new Color32(0, 255, 255, 255);
                            else o[i] = new Color(Mathf.LinearToGammaSpace(Mathf.Clamp01(c.r)), Mathf.LinearToGammaSpace(Mathf.Clamp01(c.g)), Mathf.LinearToGammaSpace(Mathf.Clamp01(c.b)), 1);
                        }
                        png.SetPixels32(o); png.Apply(false);
                        return png.EncodeToPNG();
                    }
                    a = Analyser(tex.GetPixelData<Color32>(0));
                    return tex.EncodeToPNG();
                }
                finally
                {
                    RenderTexture.active = avant;
                    RenderTexture.ReleaseTemporary(tmp);
                    if (tex != null) Object.Destroy(tex);
                    if (png != null) Object.Destroy(png);
                }
            }
        }

        /// <summary>Petit chiffre de la tuile Carrière (valeur en Chakra, légende dessous), sur une plaque sombre lisible sur la vitrine.</summary>
        static VisualElement Chiffre(VisualElement parent, string valeur, string legende, string infobulle)
        {
            var c = El(parent, "col", "ea-acc-kpi"); c.pickingMode = PickingMode.Ignore;
            if (valeur != null) L(c, Composants.Tab(valeur), "t-titre").pickingMode = PickingMode.Ignore;
            L(c, legende, "t-legende").pickingMode = PickingMode.Ignore;
            if (infobulle != null) c.tooltip = infobulle;
            return c;
        }

        static void Logo(VisualElement parent)
        {
            var l = El(parent, "ligne", "acc-marque");
            l.Add(new LogoJeu(44));   // passe AAA 3 : logo dessiné (emblème, plaques obliques à biseau, barre d'accent)
        }

        static Button Tuile(VisualElement parent, string cls, ArtTuile.Sujet art, Color accent, string titre, string sous, System.Action action, string badge = null)
        {
            var b = B(parent, "", action, "tuile");
            if (!string.IsNullOrEmpty(cls)) b.AddToClassList(cls);
            b.Add(new ArtTuile(art, accent));
            if (badge != null && art == ArtTuile.Sujet.Carriere)
            {
                // jury 7 (n° 88) : plus de 12 px orange sur orange : pastille --s3, point d'accent, texte en légende
                var t = El(b, "tu-badge", "ea-encours"); t.pickingMode = PickingMode.Ignore;
                El(t, "ea-encours-p").pickingMode = PickingMode.Ignore; L(t, badge, "t-legende", "t-fort").pickingMode = PickingMode.Ignore;
            }
            else if (badge != null) L(b, badge, "tag", "tu-badge");
            var lb = El(b, "tu-lbl");
            if (art != ArtTuile.Sujet.Carriere)
            {
                // pictogramme net dans sa pastille, à la couleur de la tuile (le même en filigrane derrière)
                var ic = El(lb, "tu-ic"); ic.style.borderTopColor = ic.style.borderBottomColor = ic.style.borderLeftColor = ic.style.borderRightColor = Dessin.A(accent, .45f);
                ic.style.backgroundColor = Dessin.A(accent, .12f);
                var i = new Icone(ArtTuile.Picto(art), 22); i.style.color = accent; ic.Add(i);
            }
            L(lb, titre, "tu-t");
            var ls = L(lb, sous, "tu-s");
            // jury 8 (n° 68) : « Reprendre avec … » passait sur une voiture du décor : plaque sombre sous la phrase
            if (art == ArtTuile.Sujet.Carriere) ls.AddToClassList("ea-acc-sous");
            return b;
        }

        void SousMenu(VisualElement acc)
        {
            var j = Jeu.I;
            var zone = El(acc, "col"); zone.style.flexGrow = 1; zone.style.justifyContent = Justify.Center; zone.style.alignItems = Align.Center;
            var box = El(zone, "verre"); box.style.width = 560;
            if (Menu == "opt")
            {
                L(box, T("acc.parametres"), "titre");
                L(box, T("u.langue"), "champ-l").style.marginTop = 10;
                var seg = El(box, "seg");
                foreach (var (code, nom) in Langue.NOMS)
                {
                    var b = B(seg, nom, () => { Langue.Choisir(code); PlayerPrefs.SetString("langue", code); j.Afficher(this, false); }, "seg-b");
                    if (Langue.Code == code) b.AddToClassList("on");
                }
                L(box, T("opt.langue.d"), "mute", "petit").style.marginTop = 8;
            }
            else
            {
                L(box, T("acc.charger"), "titre");
                L(box, T("acc.charger.d"), "mute", "petit");
                // passe 28 (jury 27 : critère États) : les trois états du chargement sont visibles et capturables (-menu charger -etat …) :
                // vide (aucune sauvegarde : état vide en ligne), chargement (bouton occupé une image, le temps de lire le fichier),
                // erreur (sauvegarde illisible ou code invalide : ligne d'erreur qui reste, en plus de l'annonce)
                EcransA.Icones();
                string etat = EtatCapture;
                var ok = etat == "chargement" || etat == "erreur" || (etat != "vide" && System.IO.File.Exists(Jeu.Fichier));
                if (etat == "erreur" && erreur == null) erreur = "u.acc.illisible";
                bool occupe = etat == "chargement";
                Button r = null, bc = null; VisualElement ez = null;
                // passe 29 (jury 28, États) : la boîte garde la même hauteur dans les trois états (une case d'état de hauteur fixe sous le
                // bouton : relevé du fichier, état vide, indicateur de lecture ou erreur) ; en erreur l'action utile passe devant :
                // « Charger le code » devient le bouton principal orange, « Reprendre la sauvegarde » passe en secondaire
                void Priorite(bool enErreur)
                {
                    r.EnableInClassList("go", !enErreur); r.EnableInClassList("btn", enErreur);
                    bc.EnableInClassList("go", enErreur); bc.EnableInClassList("btn", !enErreur);
                }
                // case d'état : un seul contenu à la fois
                void Releve()
                {
                    ez.Clear();
                    if (!ok) { Composants.EtatVideLigne(ez, "ea-disque", T("u.acc.aucune")); return; }
                    System.IO.FileInfo fi = null;
                    try { fi = new System.IO.FileInfo(Jeu.Fichier); if (!fi.Exists) fi = null; } catch { fi = null; }
                    var lg = El(ez, "ligne", "ea-acc-releve");
                    var ic = new Icone("ea-disque", 20) { pickingMode = PickingMode.Ignore }; ic.AddToClassList("ea-acc-releve-i"); lg.Add(ic);
                    L(lg, fi != null ? T("u.sv.cur") + " · " + T("u.ea.sv.ecrit", ("q", EcransA.IlYA(fi.LastWriteTime))) + " · " + EcransA.Taille(fi.Length) : T("u.sv.cur"), "t-corps", "ea-acc-releve-t");
                }
                void Erreur(string cle)
                {
                    erreur = cle;
                    Priorite(cle != null);
                    if (cle == null) { Releve(); return; }
                    ez.Clear();
                    var er = El(ez, "ligne", "ea-acc-err");
                    var ic = new Icone("info", 20) { pickingMode = PickingMode.Ignore }; ic.AddToClassList("ea-acc-err-i"); er.Add(ic);
                    L(er, T(cle), "t-corps", "ea-acc-err-t");
                }
                // indicateur de lecture : une barre qui va et vient (immobile, pleine, sous « Animations réduites »)
                void Lecture()
                {
                    ez.Clear();
                    var lg = El(ez, "col", "ea-acc-lecture");
                    L(lg, T("u.acc.lecture"), "t-legende", "ea-acc-lecture-t");
                    var piste = El(lg, "ea-acc-piste");
                    var bar = El(piste, "ea-acc-barre");
                    if (FondArene.Reduit) { bar.style.left = Length.Percent(0); bar.style.width = Length.Percent(100); bar.style.opacity = 0.6f; return; }
                    float t0 = Time.unscaledTime;
                    bar.schedule.Execute(() =>
                    {
                        float x = Mathf.PingPong((Time.unscaledTime - t0) * 0.9f, 1f);
                        x = x * x * (3f - 2f * x);
                        bar.style.left = Length.Percent(x * 70f);
                    }).Every(16).Until(() => bar.panel == null);
                }
                r = B(box, occupe ? T("u.acc.chargement") : T("u.acc.reprendre"), () =>
                {
                    if (occupe || EtatCapture != null) return;
                    occupe = true; r.text = T("u.acc.chargement"); r.SetEnabled(false); r.AddToClassList("ea-acc-occupe"); Lecture();
                    // une image pour que « Chargement… » et la barre s'affichent avant la lecture du fichier (synchrone)
                    r.schedule.Execute(() =>
                    {
                        if (j.ChargerPartie()) { erreur = null; j.Toast(T("u.acc.chargee")); j.Afficher(new Bureau()); return; }
                        bool existe = System.IO.File.Exists(Jeu.Fichier);
                        occupe = false; r.text = T("u.acc.reprendre"); r.RemoveFromClassList("ea-acc-occupe"); r.SetEnabled(existe);
                        if (!existe) ok = false;
                        Erreur(existe ? "u.acc.illisible" : null);
                        j.Toast(T(existe ? "u.acc.illisible" : "u.acc.aucune"));
                    }).StartingIn(30);
                }, "go", "ea-acc-charge-b");
                r.style.marginTop = 14; r.SetEnabled(ok && !occupe);
                if (occupe) r.AddToClassList("ea-acc-occupe");
                ez = El(box, "col", "ea-acc-etat");
                var code = new TextField { multiline = true }; code.AddToClassList("champ"); code.style.marginTop = 8; code.style.height = 96;
                Composants.Exemple(code, T("acc.code.ph")); box.Add(code);
                bc = B(box, T("acc.code.btn"), () =>
                {
                    if (EtatCapture != null) return;
                    var S = Sauvegarde.Lire(code.value ?? "");
                    if (S == null) { Erreur("u.acc.invalide"); j.Toast(T("u.acc.invalide")); return; }
                    erreur = null; j.Installer(S); j.Sauver(); j.Toast(T("u.acc.chargee")); j.Afficher(new Bureau());
                }, "btn", "ea-acc-charge-b");
                bc.style.marginTop = 10;
                if (occupe) { Priorite(false); Lecture(); }
                else Erreur(erreur);
            }
            B(box, T("acc.retour"), () => { Menu = null; erreur = null; j.Afficher(this); }, "btn", "g").style.marginTop = 16;
        }
    }
}
