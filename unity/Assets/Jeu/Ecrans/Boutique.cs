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
    /// <summary>Une livrée de club inventé (SKINS de js/ecrans/boutique.js, #313) : noms, sigles et couleurs créés pour le jeu.</summary>
    public sealed class Livree { public string Id, N, Sigle, C0, C1; public int Tier; }

    /// <summary>
    /// Rubrique Club › Boutique (vShop de js/ecrans/boutique.js) : les 23 livrées par finition, la vitrine de la livrée choisie,
    /// achat en crédits ou sur le budget du club (50 k€, Payer du cœur), équiper ou retirer. S.shop = {cr, own, eq} reste dans Partie.Autres.
    /// </summary>
    public sealed class Boutique : Ecran
    {
        public static readonly Livree[] SKINS = new (string, string, string, string, string, int)[]
        {
            ("L01", "Cobalt Aurora", "CBA", "#3d7bff", "#0d1a3a", 0), ("L02", "Pulsar Royal", "PLR", "#c04dff", "#220b33", 0), ("L03", "Ember Vanguard", "EMB", "#ff6a3d", "#2e0f06", 1),
            ("L04", "Nordlys Drift", "NDD", "#47e0c8", "#08251f", 1), ("L05", "Atlas Circuit", "ATC", "#e8e2d0", "#3a3a46", 1), ("L06", "Verdant Kite", "VKT", "#63d15a", "#0f2a0c", 2),
            ("L07", "Orbite Sept", "OR7", "#ff4fa3", "#2e0a1d", 2), ("L08", "Halcyon Forge", "HLF", "#7fb6ff", "#3a1d0a", 2), ("L09", "Lakeshore Comets", "LSC", "#29b6f6", "#0a2230", 0),
            ("L10", "Mesa Thunder", "MST", "#ffb02e", "#2c1a04", 0), ("L11", "Granite Pilots", "GRP", "#a9b4c2", "#1b2027", 1), ("L12", "Harbor Volts", "HBV", "#f5e663", "#1a2a44", 1),
            ("L13", "Prairie Sparks", "PRS", "#ff7b54", "#1e2b14", 1), ("L14", "Summit Arcs", "SMA", "#b8a1ff", "#14102c", 2), ("L15", "Dune Mirage", "DNM", "#e0b25a", "#2b1d08", 0),
            ("L16", "Oasis Pulse", "OAP", "#2ed1a6", "#3a240c", 1), ("L17", "Selva Turbo", "SLV", "#3ddc84", "#0a2418", 0), ("L18", "Andes Raio", "ADR", "#ffd43b", "#1c2b4a", 1),
            ("L19", "Costa Brisa", "CSB", "#4fc3f7", "#2b1430", 2), ("L20", "Kumo Strike", "KMS", "#ff5c5c", "#1d1d2b", 1), ("L21", "Reef Runners", "RFR", "#00c2d1", "#08262a", 1),
            ("L22", "Southern Lantern", "STL", "#ffa94d", "#1a1530", 1), ("L23", "Savanna Bolt", "SVB", "#f2c94c", "#2d1b0b", 1),
        }.Select(x => new Livree { Id = x.Item1, N = x.Item2, Sigle = x.Item3, C0 = x.Item4, C1 = x.Item5, Tier = x.Item6 }).ToArray();
        /// <summary>SKCR : prix d'une livrée en crédits (SKEUR, le prix en euros, est dans le cœur).</summary>
        public const int SKCR = 1500;
        /// <summary>Livrée choisie dans la liste (UI.skSel).</summary>
        public static string Sel;
        /// <summary>Passe 15 : finition affichée dans la grille (0 chrome, 1 perle, 2 satin) ; null = celle de la livrée choisie.</summary>
        public static int? Filtre;

        /* ---------- S.shop ---------- */
        static JsonObjet SH(Carriere C)
        {
            if (C.S.Autres.Get("shop") is JsonObjet o) return o;
            o = new JsonObjet(); o["cr"] = JsonNoeud.De(0); o["own"] = new JsonTableau(); o["eq"] = JsonNoeud.De((string)null);
            C.S.Autres["shop"] = o; return o;
        }
        static double Credits(JsonObjet sh) => sh.Get("cr") is JsonNombre n ? n.Nombre : 0;
        static List<string> Own(JsonObjet sh) => sh.Get("own") is JsonTableau t ? t.Elements.OfType<JsonTexte>().Select(x => x.V).ToList() : new List<string>();
        static string Eq(JsonObjet sh) => sh.Get("eq") is JsonTexte t ? t.V : null;

        /// <summary>skinEq : la livrée équipée (null si aucune).</summary>
        public static Livree Equipee(Carriere C)
        {
            var eq = C?.S?.Autres.Get("shop") is JsonObjet sh ? Eq(sh) : null;
            return eq == null ? null : SKINS.FirstOrDefault(x => x.Id == eq);
        }

        /// <summary>Finition de SKTIER[t][2] (Chrome, Perle, Satin) : x = métal, y = lissé (1 − rugosité).</summary>
        public static Vector2 Finition(int t) => t == 0 ? new Vector2(.92f, .84f) : t == 1 ? new Vector2(.62f, .74f) : new Vector2(.5f, .64f);

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var u = C.U();
            var racine = El("col", "bureau", "ec-sk-ecran"); // passe 26 : classe racine propre (règles USS préfixées)
            // l'atelier 3D et ses vignettes restent le temps de la Boutique (elle se reconstruit à chaque choix) ; libérés en la quittant
            racine.RegisterCallback<DetachFromPanelEvent>(_ => { if (!(Jeu.I.Courant is Boutique)) Liberer(); });
            Regie.Entete(racine, C, u, "fin");
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            ec.AddToClassList("ecran"); racine.Add(ec);
            var sh = SH(C); double cash = C.S.Budget ?? 0; var own = Own(sh); string eq = Eq(sh);

            L(ec, T("onglet.shop"), "titre").tooltip = T("u.shop.d");
            L(ec, T("u.shop.d"), "t-legende", "ec-aide-720"); // passe 21 : en 1280×720, l'aide passe en infobulle du titre
            // passe 21 (pour 10 : héros visuel au niveau du Bilan de série) : bandeau aux couleurs de la livrée équipée (celles du club
            // sans livrée). Le grand chiffre est la collection (compteur animé), avec la vitrine des 23 écussons (possédées en couleur,
            // les autres éteintes) ; crédits et budget restent en pastilles à droite, mêmes chiffres et même source qu'avant
            var kEq = SKINS.FirstOrDefault(x => x.Id == eq);
            var hero = El(ec, "carte", "ligne", "ec-sk-heros");
            hero.Add(kEq != null ? new FondBandeau(kEq.C0, kEq.C1, .5f) : new FondBandeau(u.Col[0], u.Col.Length > 1 ? u.Col[1] : null, .5f));
            var hg = El(hero, "col", "ec-sk-heros-g");
            double cr = Credits(sh);
            if (!SKINS.Any(x => x.Id == Sel)) Sel = eq ?? SKINS[0].Id;
            var hv = El(hg, "ligne", "ec-sk-heros-v");
            // passe 22 (jury 21, n° 5) : à zéro, « 0 / 23 » ne disait rien. Toutes les livrées ont le même prix (SKEUR, SKCR) : le héros
            // met en vedette la livrée choisie si elle est à votre portée, sinon la part du prix déjà réunie (le meilleur des deux
            // moyens de paiement) et ce qui manque. Mêmes sources que les boutons d'achat
            string zeroNote = null;
            if (own.Count == 0)
            {
                hero.AddToClassList("ec-sk-heros-zero");
                double pe = cash / Math.Max(1, Carriere.SKEUR), pc = cr / SKCR;
                if (pe >= 1 || pc >= 1)
                {
                    hg.Insert(0, L(T("u.ec.sk.z.t").ToUpperInvariant(), "b-surtitre"));
                    L(hv, SKINS.First(x => x.Id == Sel).N, "t-titre", "ec-sk-heros-nom");
                    zeroNote = T("u.ec.sk.z.ok", ("e", Carriere.Keur(Carriere.SKEUR)), ("c", CrTxt(SKCR)));
                }
                else
                {
                    hg.Insert(0, L(T("u.ec.sk.z.t2").ToUpperInvariant(), "b-surtitre"));
                    // passe 23 (jury 22, n° 4) : « 92 % » pour 46,5 / 50 k€ (0,93 en virgule flottante = 0,9299…, tronqué) : arrondi au plus
                    // proche comme partout ailleurs (Math.Round), plafonné à 99 % tant que le prix n'est pas réuni
                    int pct = Math.Min(99, (int)Math.Round(Math.Max(pe, pc) * 100, MidpointRounding.AwayFromZero));
                    var cz = new Compteur("sk-pct", pct); cz.AddToClassList("t-affiche"); cz.AddToClassList("t-num"); hv.Add(cz); EcC.Monter(cz, pct, null, this, "sk-pct");
                    L(hv, "%", "ec-sk-heros-u");
                    zeroNote = T("u.ec.sk.z.p", ("m", pe >= pc ? Carriere.Keur(Math.Round(Carriere.SKEUR - cash)) : CrTxt(SKCR - cr)));
                }
            }
            else
            {
                hg.Insert(0, L(T("u.shop.possedees").ToUpperInvariant(), "b-surtitre"));
                var cpo = new Compteur("sk-own", own.Count); cpo.AddToClassList("t-affiche"); cpo.AddToClassList("t-num"); hv.Add(cpo); EcC.Monter(cpo, own.Count, null, this, "sk-own");
                L(hv, "/ " + SKINS.Length, "ec-sk-heros-u");
            }
            // la vitrine des 23 écussons sur deux rangées, à droite du grand chiffre (pas de hauteur en plus) ; la livrée équipée dessous
            var col = El(hv, "ligne", "ec-sk-coll");
            foreach (var x in SKINS)
            {
                var id = x.Id;
                var pe = El(col, "ec-sk-coll-e"); var e = new Ecusson(x.C0, x.C1, x.Sigle, 22); e.pickingMode = PickingMode.Ignore; pe.Add(e);
                if (eq == x.Id) pe.AddToClassList("eq"); else if (own.Contains(x.Id)) pe.AddToClassList("own"); else pe.AddToClassList("non");
                pe.tooltip = x.N + (eq == x.Id ? " · " + T("u.shop.equipee") : own.Contains(x.Id) ? " · " + T("u.shop.possedee") : "");
                Composants.Cliquable(pe, () => { Sel = id; Filtre = x.Tier; j.Afficher(this, false); });
            }
            var hn0 = L(hg, zeroNote ?? (kEq != null ? T("u.ec.sk.eq", ("n", kEq.N)) : T("u.ec.sk.aucune")), "t-legende", "ec-sk-heros-n");
            hg.tooltip = hn0.text; // passe 22 : en 1280×720 (héros sur une ligne) la phrase reste lisible en infobulle
            var kp = El(hero, "ligne", "ec-sk-kpis");
            // passe 7 : valeur en texte simple (le libellé du KPI n'est pas en texte enrichi : « <mspace=…> » s'affichait brut)
            int ncr = (int)(cr / SKCR);
            var k1 = Composants.Kpi(kp, ((int)cr).ToString("N0", System.Globalization.CultureInfo.GetCultureInfo(Langue.Code == "en" ? "en-US" : "fr-FR")), T("u.shop.kcredits"),
                note: ncr > 0 ? T("u.ec.sk.cr", ("n", ncr)) : T("u.ec.sk.cr0", ("p", CrTxt(SKCR))));
            k1.tooltip = T("u.shop.info", ("cr", CrTxt(SKCR)), ("e", Carriere.Keur(Carriere.SKEUR)));
            // passe 8 (jury 7, n° 111) : « 0 livrée sur le budget au plus » devient la raison, avec le prix
            int neur = (int)(cash / Math.Max(1, Carriere.SKEUR));
            var k2 = Composants.Kpi(kp, Carriere.Keur(Math.Round(cash)), T("u.shop.budget"),
                note: neur > 0 ? T("u.ec.sk.eur", ("n", neur)) : T("u.ec.sk.eur0", ("p", Carriere.Keur(Carriere.SKEUR))));
            k2.AddToClassList("dernier");
            // passe 22 (jury 21, n° 4) : en 1280×720 le héros tient sur une ligne ; la note de chaque pastille passe en infobulle
            foreach (var kx in kp.Children()) { var nt = kx.Q<Label>(className: "ds-kpi-note"); if (nt != null) kx.tooltip = string.IsNullOrEmpty(kx.tooltip) ? nt.text : nt.text + "\n" + kx.tooltip; }
            var ach = El(ec, "ligne", "ec-sk-ach");
            hero.tooltip = T("u.ec.sk.prixunique", ("e", Carriere.Keur(Carriere.SKEUR)), ("c", CrTxt(SKCR))); // passe 21 : lu aussi en 1280×720
            // passe 9 (jury 8, n° 74) : « Élite » et « Pro » au même prix laissaient croire à une erreur. Le prix est unique dans le
            // cœur (SKEUR, SKCR) : les trois rangées ne sont pas des gammes mais des FINITIONS (chrome, perle, satin), et l'écran le dit
            L(ach, T("u.ec.sk.prixunique", ("e", Carriere.Keur(Carriere.SKEUR)), ("c", CrTxt(SKCR))), "t-legende", "ec-sk-pu").style.flexGrow = 1;
            EcC.Bouton(ach, T("u.shop.ferme"), null, false, T("u.ec.sk.ferme.d"), "btn", "s", "sk-ferme");

            var k = SKINS.First(x => x.Id == Sel);
            var rx = El(ec, "ligne-haut", "sk-rx");
            var liste = El(rx, "carte", "rx-g", "sk-liste");
            // passe 15 (jury 13, n° 1) : les trois finitions (6, 12 et 5 livrées) défilaient dans une liste interne dont le fondu noyait
            // la deuxième rangée : une finition à la fois, choisie par des pastilles de filtre (avec leur nombre), au plus deux rangées
            // de six, sans défilement interne ni fondu
            int tf = Math.Max(0, Math.Min(2, Filtre ?? k.Tier));
            var fh = El(liste, "ligne", "ec-sk-filtres");
            LotC.Seg(fh, Enumerable.Range(0, 3).Select(t => (t.ToString(), T("u.shop.fin." + t) + " · " + SKINS.Count(x => x.Tier == t))), tf.ToString(),
                v => { Filtre = int.Parse(v); j.Afficher(this, false); }, "ec-sk-seg");
            L(fh, T("u.ec.sk.rangee", ("f", T("u.shop.fin." + tf).ToLowerInvariant()), ("d", T("u.ec.sk.rangee." + tf))), "t-legende", "ec-sk-fd");
            var sv = El(liste, "col", "ec-sk-plat");
            // jury 5 : une grille de vignettes (voiture peinte, nom, état, prix) au lieu d'une liste de noms
            for (int ti = tf; ti <= tf; ti++)
            {
                var gr = El(sv, "ec-sk-grille");
                foreach (var x in SKINS.Where(s2 => s2.Tier == ti))
                {
                    var id = x.Id;
                    var b = El(gr, "col", "ec-sk-tuile", "ec-carte-clic"); // passe 29 : survol de carte lisible (EcransC.uss)
                    Composants.Cliquable(b, () => { Sel = id; j.Afficher(this, false); });
                    Composants.Choisir(b, x.Id == Sel);
                    var vi = El(b, "ec-sk-vi");
                    // passe 11 (jury 10, n° 10) : vignette 3D de la voiture du match peinte à la livrée (Spectacle.Atelier) ; si le rendu
                    // n'est pas possible ou sort noir, l'aplat et la silhouette 2D de la finition restent
                    var tx = Vignette(x);
                    if (tx != null) { vi.AddToClassList("ec-sk-vi-3d"); vi.style.backgroundImage = new StyleBackground(Background.FromTexture2D(tx)); vi.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover); }
                    else
                    {
                        vi.style.backgroundColor = Dessin.A(Dessin.Couleur(x.C0, Dessin.Club), .14f);
                        var vo = new Voiture(Voiture.CarrosserieDeFinition(x.Tier), x.C0, x.C1, 150, x.Tier); vo.pickingMode = PickingMode.Ignore; vi.Add(vo);
                    }
                    var nl = El(b, "ligne", "ec-sk-nl");
                    var ecu = new Ecusson(x.C0, x.C1, x.Sigle, 22); ecu.pickingMode = PickingMode.Ignore; ecu.AddToClassList("ec-sk-ecu"); nl.Add(ecu);
                    var nn = L(nl, x.N, "t-corps", "t-fort", "ec-sk-n"); nn.pickingMode = PickingMode.Ignore; b.tooltip = x.N; // passe 7 / 31 : nom sur deux lignes au plus, jamais coupé ni « Lakeshore Com… »
                    var et = El(b, "ligne", "ec-sk-et");
                    if (eq == x.Id) L(et, "✓ " + T("u.shop.equipee"), "tag", "etat-good");
                    else if (own.Contains(x.Id)) L(et, T("u.shop.possedee"), "tag");
                    // passe 22 (jury 21, n° 3) : en 1280×720 la vignette est étroite : le prix sur deux lignes (euros, puis crédits)
                    // passe 31 (jury 30, n° 1 : « 50 k€ · 1 500 crédits » débordait de la vignette en 720p) : deux libellés l'un sous l'autre,
                    // à toute taille (« 50 k€ » puis « 1 500 crédits »), espaces insécables entre nombre et unité : jamais coupés, jamais rognés
                    else
                    {
                        var px = El(et, "col", "ec-sk-pxl", cash >= Carriere.SKEUR || cr >= SKCR ? "ec-sk-px" : "ec-sk-px-non");
                        L(px, Carriere.Keur(Carriere.SKEUR).Replace(' ', '\u00A0'), "t-legende", "ec-sk-px-l");
                        L(px, CrTxt(SKCR).Replace(' ', '\u00A0'), "t-legende", "ec-sk-px-l");
                    }
                    foreach (var q in b.Query<VisualElement>().ToList()) if (q != b) q.pickingMode = PickingMode.Ignore;
                }
                // passe 32 (jury 31, n° 5 : ~25 px vides sous les noms en 1600×900) : la deuxième ligne du nom n'est réservée que si un nom
                // de la grille en a besoin ; après la première mise en page, si aucun nom ne passe à la ligne, la boîte du nom se resserre
                EventCallback<GeometryChangedEvent> une = null;
                var grille = gr;
                une = _ =>
                {
                    grille.UnregisterCallback(une);
                    bool deux = false;
                    grille.Query<Label>(className: "ec-sk-n").ForEach(n =>
                    {
                        float fs = n.resolvedStyle.fontSize;
                        if (float.IsNaN(fs) || fs <= 0 || float.IsNaN(n.layout.height) || n.layout.height > fs * 1.7f) deux = true;
                    });
                    if (!deux) grille.AddToClassList("ec-sk-1l");
                };
                gr.RegisterCallback(une);
                // passe 16 (jury 15, n° 10) : une finition d'une seule rangée (chrome 6, satin 5) laissait ~220 px vides sous la grille :
                // vignettes plus hautes et, dessous, les livrées des deux autres finitions (écusson, nom en infobulle, état) : un clic
                // choisit la livrée et passe à sa finition
                if (SKINS.Count(s2 => s2.Tier == ti) <= 6)
                {
                    gr.AddToClassList("ec-sk-grille-1");
                    var au0 = El(sv, "col", "ec-sk-autres");
                    L(au0, T("u.ec.sk.autres").ToUpperInvariant(), "t-surtitre");
                    // passe 22 (jury 21, n° 3 : « Satin · 5 » rogné sous la rangée de cartes) : les deux autres finitions côte à côte, sur
                    // UNE rangée (écussons plus petits) : plus de deuxième rangée coupée par le bas de la carte
                    var au = El(au0, "ligne", "ec-sk-au-r");
                    for (int t2 = 0; t2 < 3; t2++)
                    {
                        if (t2 == ti) continue;
                        int tt = t2;
                        var rg = El(au, "ligne", "ec-sk-au-l", "ds-pli");
                        L(rg, T("u.shop.fin." + tt) + " · " + SKINS.Count(x => x.Tier == tt), "t-legende", "ec-sk-au-n");
                        foreach (var x in SKINS.Where(s2 => s2.Tier == tt))
                        {
                            var id = x.Id;
                            var pe = El(rg, "ec-sk-au-e");
                            pe.Add(new Ecusson(x.C0, x.C1, x.Sigle, 26));
                            if (eq == x.Id) pe.AddToClassList("eq"); else if (own.Contains(x.Id)) pe.AddToClassList("own");
                            if (Sel == x.Id) pe.AddToClassList("sel"); // passe 31 (jury 30) : la livrée de l'aperçu reste marquée hors de sa finition
                            pe.tooltip = x.N + (eq == x.Id ? " · " + T("u.shop.equipee") : own.Contains(x.Id) ? " · " + T("u.shop.possedee") : "");
                            Composants.Cliquable(pe, () => { Sel = id; Filtre = tt; j.Afficher(this, false); });
                            foreach (var q in pe.Query<VisualElement>().ToList()) if (q != pe) q.pickingMode = PickingMode.Ignore;
                        }
                    }
                }
            }

            // vitrine
            var ap = El(rx, "carte", "rx-d", "rx-ap", "sk-ap"); if (eq == k.Id) ap.AddToClassList("on");
            var h = El(ap, "ligne", "rx-h");
            h.Add(new Ecusson(k.C0, k.C1, k.Sigle, Composants.Compact ? 44 : 64)); // passe 22 : plus petit en 1280×720 (« Acheter » au-dessus du pli)
            var hn = El(h, "col"); hn.style.marginLeft = 14; hn.style.flexShrink = 1;
            L(hn, T("u.ec.sk.livree", ("f", T("u.shop.fin." + k.Tier).ToLowerInvariant())).ToUpperInvariant(), "b-surtitre");
            L(hn, k.N, "titre-2"); // passe 11 (jury 10, n° 12) : même casse que la carte (« Cobalt Aurora »)
            // passe 11 (jury 10, n° 11) : grand aperçu 3D qui tourne lentement, finition visible (reflets) ; secours : silhouette 2D
            var vit = El(ap, "sk-v");
            if (Apercu(k)) Tourne(vit);
            else { vit.Add(new Voiture(Voiture.CarrosserieDeFinition(k.Tier), k.C0, k.C1, 300, k.Tier)); vit.style.backgroundColor = Dessin.A(Dessin.Couleur(k.C0, Dessin.Club), .16f); }
            // passe 7 : état puis boutons d'achat l'un sous l'autre, en pleine largeur du panneau, chacun sur une ligne (EcC.Bouton)
            var etv = El(ap, "ligne", "ec-sk-etat"); Etat(etv, k, own, eq); if (etv.childCount == 0) etv.style.display = DisplayStyle.None;
            var ac = El(ap, "col", "ec-sk-ac");
            if (own.Contains(k.Id))
            {
                bool on = eq == k.Id;
                EcC.Bouton(ac, on ? T("u.shop.retirer") : T("u.shop.equiper"), () => { SH(C)["eq"] = JsonNoeud.De(on ? null : k.Id); j.Sauver(); j.Afficher(this, false); }, on ? new[] { "btn", "g", "ec-sk-b" } : new[] { "go", "ec-sk-b" });
            }
            else
            {
                // jury 5 : deux boutons « Acheter » qui disent avec quoi ; celui qui n'est pas possible est désactivé avec la raison
                bool okE = cash >= Carriere.SKEUR, okC = Credits(sh) >= SKCR;
                // passe 8 (jury 7, n° 110) : un achat impossible le DIT ; passe 11 (jury 10, n° 13) : au-dessus des boutons, jamais coupé
                if (!okE || !okC)
                {
                    var pq = El(ac, "col", "ec-sk-pq");
                    if (!okE) L(pq, T("u.ec.sk.pq.eur", ("c", Carriere.Keur(Math.Round(Carriere.SKEUR - cash)))), "t-legende", "ec-sk-pq-l");
                    if (!okC) L(pq, T("u.ec.sk.pq.cr", ("n", CrTxt(SKCR - Credits(sh)))), "t-legende", "ec-sk-pq-l");
                    // passe 12 (jury 11, n° 73) : la phrase d'aide passe en infobulle, le bouton « Acheter » remonte au-dessus du pli
                    if (!okE && !okC) pq.tooltip = T("u.ec.sk.pq.d");
                }
                EcC.Bouton(ac, T("u.ec.sk.acheter", ("p", Carriere.Keur(Carriere.SKEUR))), () => Acheter(C, k, false), okE,
                    T("u.ec.manque", ("c", Carriere.Keur(Math.Round(Carriere.SKEUR - cash)))), okE ? "go" : "btn", "ec-sk-b", "sk-eur");
                EcC.Bouton(ac, T("u.ec.sk.acheter", ("p", CrTxt(SKCR))), () => Acheter(C, k, true), okC,
                    T("u.ec.sk.crmanque", ("n", CrTxt(SKCR - Credits(sh)))), okC && !okE ? "go" : "btn", "ec-sk-b", "sk-cr");
                // passe 22 (jury 21, n° 3 : « Acheter » sous le pli en 1280×720) : les boutons d'abord, ce qui manque dessous
                var pq0 = ac.Q(className: "ec-sk-pq"); if (pq0 != null && Composants.Compact) pq0.BringToFront();
            }
            L(ap, T("u.shop.portee"), "t-legende", "mute", "ec-sk-portee");
            ap.tooltip = T("u.shop.portee"); // passe 22 : en 1280×720 la phrase passe en infobulle (.compact .ec-sk-portee masqué)
            Regie.Cascade(racine);
            EcC.FinEntree(racine); // passe 22 (jury 21, n° 1) : aucune carte ne reste invisible si une étape de la cascade ne part pas
            return racine;
        }

        /* ---------- rendu 3D des livrées (passe 11, jury 10 n° 10 et 11) ---------- */
        static Kickdrive.Spectacle.Atelier atelier;
        static bool atelierEssaye;
        static readonly Dictionary<string, Texture2D> vignettes = new Dictionary<string, Texture2D>();
        static string apercuDe; static bool apercuOk;
        /// <summary>Taille des vignettes (rendues au double puis réduites) et du grand aperçu, en pixels.</summary>
        const int VW = 384, VH = 180, AW = 704, AH = 380;

        static Kickdrive.Spectacle.Atelier Atelier()
        {
            if (atelier == null && !atelierEssaye) { atelierEssaye = true; atelier = Kickdrive.Spectacle.Atelier.Ouvrir(); }
            return atelier;
        }

        /// <summary>Modèle 3D d'une finition : le modèle du match de la carrosserie de la silhouette 2D (même voiture en 2D et en 3D).</summary>
        static int Modele3D(Livree x) => Kickdrive.Spectacle.Stade3D.DE_CONCESSION[Voiture.CarrosserieDeFinition(x.Tier)];

        /// <summary>Vignette 3D d'une livrée, rendue une fois puis gardée ; null si l'atelier n'est pas disponible ou si l'image sort noire.</summary>
        static Texture2D Vignette(Livree x)
        {
            if (vignettes.TryGetValue(x.Id, out var t)) return t;
            var a = Atelier(); if (a == null) return null;
            t = a.Vignette(Modele3D(x), Dessin.Couleur(x.C0, Dessin.Club), Dessin.Couleur(x.C1, Dessin.Bleu), Finition(x.Tier), VW, VH);
            vignettes[x.Id] = t; // null gardé aussi : pas de nouvel essai à chaque reconstruction
            return t;
        }

        static bool Apercu(Livree k)
        {
            if (apercuDe == k.Id) return apercuOk;
            var a = Atelier(); if (a == null) return false;
            apercuDe = k.Id;
            apercuOk = a.PreparerApercu(Modele3D(k), Dessin.Couleur(k.C0, Dessin.Club), Dessin.Couleur(k.C1, Dessin.Bleu), Finition(k.Tier), AW, AH);
            return apercuOk;
        }

        /// <summary>Grand aperçu : la texture de l'atelier, plateau qui tourne lentement (9° par seconde ; fixe avec les animations réduites).</summary>
        static void Tourne(VisualElement vit)
        {
            vit.AddToClassList("ec-sk-v3d");
            vit.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(atelier.Apercu));
            vit.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            if (FondArene.Reduit) return;
            float t0 = Time.unscaledTime;
            vit.schedule.Execute(() =>
            {
                if (atelier == null || atelier.Apercu == null || vit.panel == null) return;
                atelier.Tourner(-(Time.unscaledTime - t0) * 9f);
                vit.MarkDirtyRepaint();
            }).Every(33);
        }

        /// <summary>Libère l'atelier, ses textures et les vignettes (en quittant la Boutique).</summary>
        static void Liberer()
        {
            foreach (var t in vignettes.Values) if (t != null) UnityEngine.Object.Destroy(t);
            vignettes.Clear();
            atelier?.Liberer(); atelier = null; atelierEssaye = false; apercuDe = null; apercuOk = false;
        }

        static void Etat(VisualElement p, Livree x, List<string> own, string eq)
        {
            if (eq == x.Id) L(p, T("u.shop.equipee"), "tag", "etat-good");
            else if (own.Contains(x.Id)) L(p, T("u.shop.possedee"), "tag");
        }

        /// <summary>skinBuy : en crédits ou sur le budget du club (acheterLivree = payer(SKEUR, « Boutique : livrée … »)), puis équipée.</summary>
        void Acheter(Carriere C, Livree k, bool credits)
        {
            var j = Jeu.I; var sh = SH(C); var own = Own(sh);
            if (own.Contains(k.Id)) return;
            if (credits) { if (Credits(sh) < SKCR) { j.Toast(T("u.shop.pascredits")); return; } sh["cr"] = JsonNoeud.De(Credits(sh) - SKCR); }
            else if (!C.Payer(Carriere.SKEUR, $"Boutique : livrée {k.N}")) { j.Toast(T("u.shop.pasbudget")); return; }
            if (!(sh.Get("own") is JsonTableau t)) { t = new JsonTableau(); sh["own"] = t; }
            t.Add(JsonNoeud.De(k.Id)); sh["eq"] = JsonNoeud.De(k.Id);
            j.Sauver(); j.Afficher(this, false); j.Toast(T("u.shop.ok", ("n", k.N)));
        }

        static string CrTxt(double n) { var t = n.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture); return T("u.shop.credits", ("n", Langue.Code == "en" ? t : t.Replace(",", "\u00A0"))); }

        internal static void Kpi(VisualElement kp, string v, string n) { var k = El(kp, "kpi"); L(k, v, "kpi-v"); L(k, n, "tiny"); }
    }

    /// <summary>
    /// Rubrique Club › Concession (vDealer de js/ecrans/boutique.js, #131) : les 4 voitures et l'aperçu de la voiture choisie,
    /// achat pour un joueur (AcheterVehicule du cœur) ou retour au volant d'une voiture déjà achetée.
    /// </summary>
    public sealed class Concession : Ecran
    {
        /// <summary>Voiture choisie dans la liste (UI.vhSel).</summary>
        public static int Sel;

        /// <summary>vehOf : voiture conduite, celle achetée et choisie (p.vh), sinon la voiture d'origine tirée du pseudo (hs de rendu3d.js).</summary>
        public static int VehOf(Joueur p) => p.Vh != null && p.Vh >= 0 && p.Vh < Carriere.VEH.Length ? p.Vh.Value : (int)(Hs(p.Nom) % (uint)Carriere.VEH.Length);
        static uint Hs(string s) { uint h = 7; unchecked { for (int n = 0; n < s.Length; n++) { int c = char.IsSurrogatePair(s, n) ? char.ConvertToUtf32(s[n], s[++n]) : s[n]; h = h * 31 + (uint)c; } } return h; }
        static bool Own(Joueur p, int i) => p.Vg != null && p.Vg.Contains(i);

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var u = C.U();
            var racine = El("col", "bureau");
            Regie.Entete(racine, C, u, "fin");
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            ec.AddToClassList("ecran"); racine.Add(ec);
            double cash = C.S.Budget ?? 0; var ps = u.Roster.Select(C.Pl).ToList();
            string c0 = u.Col?[0] ?? "#2f80ff", c1 = u.Col?[1] ?? "#ff8a1f";

            L(ec, T("onglet.dealer"), "titre");
            L(ec, T("u.dealer.d"), "mute", "petit");
            var kp = El(ec, "kpis");
            Boutique.Kpi(kp, Carriere.Keur(cash), T("u.shop.budget"));
            Boutique.Kpi(kp, ps.Sum(p => p.Vg?.Count ?? 0).ToString(), T("u.dealer.achetees"));
            Boutique.Kpi(kp, ps.Count(p => p.Vh != null) + " / " + ps.Count, T("u.dealer.equipes"));
            L(ec, T("u.dealer.note"), "tiny", "mute", "sk-txt").style.marginTop = 0;

            if (Sel < 0 || Sel >= Carriere.VEH.Length) Sel = 0;
            var rx = El(ec, "ligne-haut", "sk-rx");
            var liste = El(rx, "carte", "rx-g", "sk-liste");
            var en = El(liste, "rx-l", "rx-en");
            Col(en, T("u.dealer.voiture"), 0, true); Col(en, T("u.dealer.type"), 220); Col(en, T("u.dealer.prix"), 120); Col(en, T("u.dealer.volant"), 110);
            for (int i = 0; i < Carriere.VEH.Length; i++)
            {
                var v = Carriere.VEH[i]; int k = i;
                var b = B(liste, "", () => { Sel = k; j.Afficher(this, false); }, "rx-l", "gx-l", "vh-l");
                if (i == Sel) b.AddToClassList("on");
                L(b, v.N, "gras").style.flexGrow = 1;
                var t = L(b, T("u.veh." + i + ".t"), "petit", "mute"); t.style.width = 220;
                var pr = L(b, Carriere.Keur(v.Prix), "petit"); pr.style.width = 120;
                int n = ps.Count(p => p.Vh == k); var nv = L(b, n > 0 ? n.ToString() : "", "petit"); nv.style.width = 110;
            }

            // aperçu de la voiture choisie
            var vs = Carriere.VEH[Sel];
            var ap = El(rx, "carte", "rx-d", "rx-ap", "sk-ap");
            L(ap, vs.N, "gras", "vh-n");
            L(ap, T("u.veh." + Sel + ".t") + " · " + Carriere.Keur(vs.Prix), "tiny", "mute");
            var vit = El(ap, "sk-v"); vit.Add(new Voiture(Sel, c0, c1, 340)); vit.style.backgroundColor = Dessin.A(Dessin.Couleur(c0, Dessin.Club), .12f);
            L(ap, T("u.veh." + Sel + ".d"), "petit", "sk-txt");
            L(ap, T("u.dealer.enmatch", ("b", string.Join(" · ", vs.B.Select(x => "+" + x.Item2 + " " + T("u.attr." + Attr.Cles[x.Item1]))))), "tiny", "good").style.marginBottom = 8;
            foreach (var p in ps)
            {
                var l = El(ap, "ligne", "vh-j");
                bool on = p.Vh == Sel, own = Own(p, Sel), nat = p.Vh == null && VehOf(p) == Sel;
                var nm = El(l, "ligne"); nm.style.flexGrow = 1; nm.style.flexShrink = 1;
                L(nm, p.Nom, "petit");
                if (nat) L(nm, " · " + T("u.dealer.origine"), "tiny", "mute");
                var pid = p.Id; int vi = Sel;
                if (on) L(l, T("u.dealer.volant"), "tag", "etat-good");
                else if (own) B(l, T("u.dealer.prendre"), () => { var q = C.Pl(pid); if (q == null || q.Team != C.S.User || !Own(q, vi)) return; q.Vh = vi; j.Sauver(); j.Afficher(this, false); }, "btn", "g", "s", "vh-b");
                else { var bb = B(l, T("u.dealer.acheter", ("c", Carriere.Keur(vs.Prix))), () => Acheter(C, pid, vi), "go", "s", "vh-b"); if (cash < vs.Prix) Composants.Desactiver(bb, T("u.ec.manque", ("c", Carriere.Keur(Math.Round(vs.Prix - cash))))); }
            }
            Regie.Cascade(racine);
            return racine;
        }

        static Label Col(VisualElement l, string t, float w, bool flex = false)
        {
            var c = L(l, t, "tiny"); if (flex) c.style.flexGrow = 1; else { c.style.width = w; c.style.flexShrink = 0; }
            return c;
        }

        /// <summary>vehBuy : AcheterVehicule du cœur (« Concession : … pour … »), le joueur prend le volant.</summary>
        void Acheter(Carriere C, string pid, int i)
        {
            var j = Jeu.I; var p = C.Pl(pid); var c = Carriere.VEH[i];
            if (p == null || p.Team != C.S.User || Own(p, i)) return;
            if (!C.AcheterVehicule(p, i)) { j.Toast(T("u.shop.pasbudget")); return; }
            j.Sauver(); j.Afficher(this, false); j.Toast(T("u.dealer.ok", ("j", p.Nom), ("v", c.N)));
        }
    }

    /// <summary>
    /// Voiture vue de côté, dessinée comme dans le navigateur : livrée de la Boutique (skinCar, index -1)
    /// ou profil d'une carrosserie de la Concession (vehSvg : lignes de caisse et de toit de CARV, js/spectacle/rendu3d.js).
    /// </summary>
    public sealed class Voiture : VisualElement
    {
        /// <summary>CARV, vu de côté : caisse (b, bas yb), toit (c, bas cb), aileron (x, y, corde) et couleur des jantes.</summary>
        static readonly (float[] b, float yb, float[] c, float cb, float wx, float wy, float wc, string rim)[] CARV =
        {
            (new[] { 1.86f, .3f, 1.66f, .42f, 1.3f, .55f, .9f, .65f, .5f, .72f, 0f, .78f, -.5f, .82f, -1.0f, .82f, -1.42f, .76f, -1.68f, .56f }, .23f,
             new[] { .62f, .74f, .28f, .96f, -.22f, 1.08f, -.72f, 1.05f, -1.15f, .9f, -1.42f, .8f }, .7f, -1.42f, 1.08f, .44f, "#c8cdd4"),
            (new[] { 1.78f, .4f, 1.68f, .58f, 1.4f, .72f, .95f, .8f, .45f, .86f, -.15f, .9f, -.75f, .94f, -1.25f, .93f, -1.58f, .84f, -1.74f, .62f }, .27f,
             new[] { .5f, .84f, .22f, 1.1f, -.28f, 1.26f, -.85f, 1.25f, -1.28f, 1.1f, -1.52f, .98f }, .82f, -1.3f, 1.2f, .34f, "#2a2f37"),
            (new[] { 1.94f, .26f, 1.72f, .36f, 1.32f, .47f, .85f, .55f, .35f, .61f, -.25f, .66f, -.85f, .68f, -1.35f, .65f, -1.72f, .5f }, .22f,
             new[] { .45f, .58f, .15f, .78f, -.3f, .88f, -.75f, .84f, -1.05f, .72f, -1.25f, .66f }, .55f, -1.6f, .88f, .38f, "#c8cdd4"),
            (new[] { 1.95f, .26f, 1.75f, .36f, 1.45f, .48f, 1.05f, .58f, .6f, .66f, .2f, .74f, -.3f, .84f, -.8f, .9f, -1.25f, .88f, -1.6f, .8f, -1.78f, .58f }, .22f,
             new[] { .55f, .7f, .25f, .9f, -.2f, 1.02f, -.7f, .98f, -1.2f, .86f, -1.55f, .8f }, .62f, -1.5f, 1.2f, .52f, "#15181c"),
        };

        readonly int i, fin; readonly Color a, b;
        readonly float vw, vh;

        /// <summary>Passe 10 (jury 9, n° 74) : silhouette d'une livrée de la Boutique selon sa finition (0 chrome : GT basse,
        /// 1 perle : coupé, 2 satin : break surélevé), au lieu de la même voiture pour les 23 livrées.</summary>
        public static int CarrosserieDeFinition(int tier) => tier == 0 ? 2 : tier == 1 ? 0 : 1;

        /// <param name="finition">Finition de la livrée (0 chrome, 1 perle, 2 satin) : reflet dessiné sur la caisse ; −1 : aucun.</param>
        public Voiture(int carrosserie, string col0, string col1, float largeur, int finition = -1)
        {
            i = carrosserie; fin = finition; a = Dessin.Couleur(col0, Dessin.Club); b = Dessin.Couleur(col1, Dessin.Bleu);
            vw = i < 0 ? 200 : 220; vh = i < 0 ? 84 : 96;
            style.width = largeur; style.height = largeur * vh / vw; style.flexShrink = 0; pickingMode = PickingMode.Ignore;
            generateVisualContent += Dessiner;
        }

        static readonly Color Sombre = new Color32(0x0b, 0x11, 0x1b, 0xff), Pneu = new Color32(0x15, 0x18, 0x1d, 0xff), Trait = new Color(0, 0, 0, .53f);

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; if (r.width < 2) return;
            float k = r.width / vw; var p = mgc.painter2D;
            Vector2 P(float x, float y) => new Vector2(x * k, y * k);
            void Ellipse(float cx, float cy, float rx, float ry, Color f)
            {
                const float m = .5523f; p.fillColor = f; p.BeginPath();
                p.MoveTo(P(cx + rx, cy));
                p.BezierCurveTo(P(cx + rx, cy + ry * m), P(cx + rx * m, cy + ry), P(cx, cy + ry));
                p.BezierCurveTo(P(cx - rx * m, cy + ry), P(cx - rx, cy + ry * m), P(cx - rx, cy));
                p.BezierCurveTo(P(cx - rx, cy - ry * m), P(cx - rx * m, cy - ry), P(cx, cy - ry));
                p.BezierCurveTo(P(cx + rx * m, cy - ry), P(cx + rx, cy - ry * m), P(cx + rx, cy));
                p.ClosePath(); p.Fill();
            }
            void Rond(float cx, float cy, float rr, Color f, Color? s = null, float sw = 0)
            {
                p.BeginPath(); p.Arc(P(cx, cy), rr * k, Angle.Degrees(0), Angle.Degrees(360)); p.fillColor = f; p.Fill();
                if (s != null) { p.strokeColor = s.Value; p.lineWidth = sw * k; p.Stroke(); }
            }
            void Ligne(float x0, float y0, float x1, float y1, Color c, float w, LineCap cap = LineCap.Butt)
            {
                p.BeginPath(); p.MoveTo(P(x0, y0)); p.LineTo(P(x1, y1)); p.strokeColor = c; p.lineWidth = w * k; p.lineCap = cap; p.Stroke(); p.lineCap = LineCap.Butt;
            }
            void Forme(Vector2[] pts, Color f, Color? s = null, float sw = 0)
            {
                p.BeginPath(); p.MoveTo(P(pts[0].x, pts[0].y)); for (int n = 1; n < pts.Length; n++) p.LineTo(P(pts[n].x, pts[n].y)); p.ClosePath();
                p.fillColor = f; p.Fill(); if (s != null) { p.strokeColor = s.Value; p.lineWidth = sw * k; p.Stroke(); }
            }

            if (i < 0)
            {
                // skinCar (viewBox 200 × 84)
                Ellipse(100, 76, 86, 5, new Color(0, 0, 0, .4f));
                // courbes Q du SVG en cubiques (points de contrôle aux 2/3)
                void Q(float x0, float y0, float qx, float qy, float x1, float y1) => p.BezierCurveTo(P(x0 + (qx - x0) * 2 / 3f, y0 + (qy - y0) * 2 / 3f), P(x1 + (qx - x1) * 2 / 3f, y1 + (qy - y1) * 2 / 3f), P(x1, y1));
                p.BeginPath(); p.MoveTo(P(14, 58)); p.LineTo(P(18, 44)); Q(18, 44, 30, 38, 60, 36); p.LineTo(P(82, 22)); Q(82, 22, 96, 18, 124, 20);
                p.LineTo(P(150, 34)); Q(150, 34, 178, 37, 186, 46); p.LineTo(P(188, 58)); p.ClosePath();
                p.fillColor = a; p.Fill(); p.strokeColor = Trait; p.lineWidth = 1.2f * k; p.Stroke();
                p.BeginPath(); p.MoveTo(P(86, 25)); Q(86, 25, 98, 22, 122, 23); p.LineTo(P(142, 35)); p.LineTo(P(74, 35)); p.ClosePath(); p.fillColor = Sombre; p.Fill();
                Ligne(18, 50, 186, 50, b, 5);
                Ligne(20, 48, 80, 47, new Color(1, 1, 1, .55f), 1.6f);
                Forme(new[] { new Vector2(10, 31), new Vector2(42, 31), new Vector2(40, 37), new Vector2(14, 37) }, b);
                Ligne(28, 37, 28, 42, b, 3);
                foreach (var x in new[] { 50f, 154f }) { Rond(x, 62, 13, Pneu); Rond(x, 62, 7, new Color32(0xcf, 0xd5, 0xdd, 0xff), a, 2); }
                Forme(new[] { new Vector2(182, 42), new Vector2(187, 42), new Vector2(187, 47), new Vector2(182, 47) }, new Color32(0xff, 0xf6, 0xc8, 0xff));
                return;
            }
            // vehSvg (viewBox 220 × 96) : x et y de CARV en mètres, nez à droite
            var v = CARV[i];
            float X(float x) => 110 + x * 50; float Y(float y) => 78 - y * 50;
            Vector2[] Profil(float[] pts, float bas)
            {
                var l = new List<Vector2>(); for (int n = 0; n < pts.Length; n += 2) l.Add(new Vector2(X(pts[n]), Y(pts[n + 1])));
                l.Add(new Vector2(X(pts[pts.Length - 2]), Y(bas))); l.Add(new Vector2(X(pts[0]), Y(bas))); return l.ToArray();
            }
            Ellipse(110, 80, 98, 5, new Color(0, 0, 0, .4f));
            Forme(Profil(v.c, v.cb), Sombre, Trait, 1);
            Forme(Profil(v.b, v.yb), a, Trait, 1.2f);
            // reflet de la finition le long du haut de la caisse : chrome net et brillant, perle large et doux, satin à peine
            if (fin >= 0 && fin <= 2)
            {
                float al = fin == 0 ? .8f : fin == 1 ? .38f : .14f, lw = fin == 0 ? 2.2f : fin == 1 ? 5f : 3f, dy = fin == 1 ? .09f : .06f;
                p.BeginPath();
                for (int n = 2; n < v.b.Length - 2; n += 2)
                {
                    var q = P(X(v.b[n]), Y(v.b[n + 1] - dy));
                    if (n == 2) p.MoveTo(q); else p.LineTo(q);
                }
                p.strokeColor = new Color(1, 1, 1, al); p.lineWidth = lw * k; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; p.Stroke(); p.lineCap = LineCap.Butt;
                if (fin == 0) Ligne(X(v.b[2]) + 6, Y(v.yb + .3f), X(v.b[2]) + 40, Y(v.yb + .3f), new Color(1, 1, 1, .55f), 1.6f, LineCap.Round);
            }
            Ligne(X(v.b[0] - .1f), Y(v.yb + .14f), X(v.b[v.b.Length - 2] + .1f), Y(v.yb + .14f), b, 4);
            Ligne(X(v.wx - v.wc), Y(v.wy), X(v.wx - v.wc) + v.wc * 100, Y(v.wy), b, 4, LineCap.Round);
            Ligne(X(v.wx - v.wc * .4f), Y(v.wy), X(v.wx - v.wc * .4f), Y(v.wy - .34f), Sombre, 3);
            var jante = Dessin.Couleur(v.rim, Color.gray);
            foreach (var x in new[] { .95f, -.92f }) { Rond(X(x), Y(.3f), 15, Pneu); Rond(X(x), Y(.3f), 8, jante, a, 2); }
        }
    }
}
