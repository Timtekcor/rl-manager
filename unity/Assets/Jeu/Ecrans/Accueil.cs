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
            L(pn, Profil.W + Profil.Lo > 0 ? T("acc.bilan", ("w", Profil.W), ("l", Profil.Lo)) : T("acc.aucun"), "tiny");

            var tuiles = El(acc, "tuiles");
            // P22 : la colonne de gauche porte la carrière et, dessous, les défis (défi de la semaine mis en avant)
            var gauche = El(tuiles, "tuiles-col"); gauche.style.flexGrow = 1.25f;
            var big = Tuile(gauche, "big", ArtTuile.Sujet.Carriere, Dessin.Club,
                u != null ? T("acc.car.cont") : T("acc.car"),
                u != null ? T("acc.car.reprendre", ("club", u.Name), ("s", j.C.S.Season), ("w", j.C.S.Week + 1)) : T("acc.car.neuf"),
                () => { if (Jeu.I.CarriereEnCours) j.Afficher(new Bureau()); else j.Afficher(new Creation()); },
                u != null ? T("acc.encours") : null);
            big.style.flexGrow = 2.2f;
            // la seule action principale de l'écran : écrite sur l'image de la Carrière, à la couleur du club
            var cta = El(big.Q(className: "tu-lbl"), "ligne", "tu-cta");
            L(cta, u != null ? T("u.acc.cta.cont") : T("u.acc.cta.neuf"), "tu-cta-t"); L(cta, "→", "tu-cta-f");
            if (u != null)
            {
                // écusson du club en cours, en haut à droite de l'image (sous les projecteurs)
                // jury 3 : écusson en grand, et le prochain match en surimpression dessous (adversaire et épreuve)
                var bloc = new VisualElement { pickingMode = PickingMode.Ignore }; bloc.AddToClassList("tu-ecu"); bloc.AddToClassList("tu-club"); big.Add(bloc);
                var ecu = Profil.EcussonDe(j.C, u, 120); ecu.pickingMode = PickingMode.Ignore; bloc.Add(ecu);
                try
                {
                    var C = j.C; var S = C.S; var m = C.UserMatch();
                    var o = m != null ? C.Team(m.A == S.User ? m.B : m.A) : null;
                    if (o != null && S.Event != null)
                    {
                        var pm = El(bloc, "col", "tu-prochain"); pm.pickingMode = PickingMode.Ignore;
                        L(pm, T("bur.prochain").ToUpperInvariant(), "tu-prochain-t").pickingMode = PickingMode.Ignore;
                        var lv = El(pm, "ligne"); lv.pickingMode = PickingMode.Ignore;
                        var eo = new Ecusson(o.Col[0], o.Col.Length > 1 ? o.Col[1] : null, o.Short, 26); eo.pickingMode = PickingMode.Ignore; lv.Add(eo);
                        L(lv, o.Name, "tu-prochain-n").pickingMode = PickingMode.Ignore;
                        L(pm, Regie.Epreuve(S.Event.Name), "tu-prochain-e").pickingMode = PickingMode.Ignore;
                    }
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
        /// Vitrine 3D (le vrai stade du match rendu en direct par Kickdrive.Spectacle.Vitrine) dans la tuile Carrière : l'image remplace
        /// le dessin du stade dès qu'elle est prête (Vitrine.Image non nulle), avec un voile sombre côté texte pour garder le titre lisible ;
        /// tant qu'elle ne l'est pas (ou si elle disparaît), le dessin reste. Démarrée aux couleurs du club en cours, arrêtée en quittant l'accueil.
        /// La tuile plutôt que le plein écran : l'image forte de l'accueil est déjà là, et le reste des tuiles garde un fond calme et lisible.
        /// </summary>
        static void Vitrine3D(VisualElement racine, Button big, Equipe u)
        {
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
            img.style.display = voile.style.display = DisplayStyle.None;
            // sous le libellé et le badge : juste au-dessus du dessin
            int i = art != null ? big.IndexOf(art) + 1 : 0;
            big.Insert(i, img); big.Insert(i + 1, voile);
            // jury 3 : la tuile restait noire (image de la vitrine prête mais encore sombre, ou rendue noire). L'image ne remplace le
            // dessin du stade qu'une fois vérifiée : une lecture de la texture (asynchrone, une seule fois si tout va bien) dit si
            // elle est assez claire ; sinon on garde le dessin et on revérifie toutes les 3 s.
            bool verifiee = false, enLecture = false; float prete = -1, prochaine = 0;
            img.schedule.Execute(() =>
            {
                Texture t = null;
                try { t = Kickdrive.Spectacle.Vitrine.Image; } catch (System.Exception) { }
                float now = Time.unscaledTime;
                if (t == null) prete = -1;
                else if (prete < 0) prete = now;
                if (t != null && !verifiee && !enLecture && now - prete > 1.2f && now >= prochaine)
                {
                    if (!SystemInfo.supportsAsyncGPUReadback) verifiee = true;
                    else
                    {
                        enLecture = true;
                        try
                        {
                            UnityEngine.Rendering.AsyncGPUReadback.Request(t, 0, TextureFormat.RGBA32, req =>
                            {
                                enLecture = false;
                                if (req.hasError) { verifiee = true; return; }
                                if (Clarte(req.GetData<Color32>()) > .045f) verifiee = true;
                                else prochaine = Time.unscaledTime + 3f;
                            });
                        }
                        catch (System.Exception) { enLecture = false; verifiee = true; }
                    }
                }
                bool on = t != null && verifiee;
                if (img.image != t) img.image = t;
                var d = on ? DisplayStyle.Flex : DisplayStyle.None;
                if (img.style.display != d) { img.style.display = d; voile.style.display = d; if (art != null) art.style.display = on ? DisplayStyle.None : DisplayStyle.Flex; }
                if (on) img.MarkDirtyRepaint(); // image rendue en direct : redessinée à chaque passage
            }).Every(33);
        }

        /// <summary>Clarté moyenne (0 à 1) d'une image lue sur le GPU, sur un pixel sur 37 (assez pour dire « noire » ou non).</summary>
        static float Clarte(Unity.Collections.NativeArray<Color32> px)
        {
            if (!px.IsCreated || px.Length == 0) return 0;
            double s = 0; int n = 0;
            for (int i = 0; i < px.Length; i += 37) { var c = px[i]; s += .2126 * c.r + .7152 * c.g + .0722 * c.b; n++; }
            return n == 0 ? 0 : (float)(s / n / 255.0);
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
            if (badge != null) { var t = L(b, badge, "tag", "tu-badge"); if (art == ArtTuile.Sujet.Carriere) t.AddToClassList("on"); }
            var lb = El(b, "tu-lbl");
            if (art != ArtTuile.Sujet.Carriere)
            {
                // pictogramme net dans sa pastille, à la couleur de la tuile (le même en filigrane derrière)
                var ic = El(lb, "tu-ic"); ic.style.borderTopColor = ic.style.borderBottomColor = ic.style.borderLeftColor = ic.style.borderRightColor = Dessin.A(accent, .45f);
                ic.style.backgroundColor = Dessin.A(accent, .12f);
                var i = new Icone(ArtTuile.Picto(art), 22); i.style.color = accent; ic.Add(i);
            }
            L(lb, titre, "tu-t"); L(lb, sous, "tu-s");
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
                var ok = System.IO.File.Exists(Jeu.Fichier);
                var r = B(box, T("u.acc.reprendre"), () =>
                {
                    if (j.ChargerPartie()) { j.Toast(T("u.acc.chargee")); j.Afficher(new Bureau()); } else j.Toast(T("u.acc.aucune"));
                }, "go");
                r.style.marginTop = 14; r.SetEnabled(ok);
                if (!ok) L(box, T("u.acc.aucune"), "mute", "petit").style.marginTop = 6;
                var code = new TextField { multiline = true }; code.AddToClassList("champ"); code.style.marginTop = 16; code.style.height = 96;
                code.textEdition.placeholder = T("acc.code.ph"); box.Add(code);
                B(box, T("acc.code.btn"), () =>
                {
                    var S = Sauvegarde.Lire(code.value ?? "");
                    if (S == null) { j.Toast(T("u.acc.invalide")); return; }
                    j.Installer(S); j.Sauver(); j.Toast(T("u.acc.chargee")); j.Afficher(new Bureau());
                }, "btn").style.marginTop = 10;
            }
            B(box, T("acc.retour"), () => { Menu = null; j.Afficher(this); }, "btn", "g").style.marginTop = 16;
        }
    }
}
