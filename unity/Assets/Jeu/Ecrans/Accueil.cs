using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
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
            var geant = L(racine, Menu == "load" ? T("acc.titre.load") : Menu == "opt" ? T("acc.titre.opt") : T("acc.titre.jouer"), "acc-geant"); geant.pickingMode = PickingMode.Ignore;

            var acc = El(racine, "acc");
            var haut = El(acc, "ligne"); Logo(haut);
            if (Menu != null) { SousMenu(acc); return racine; }

            var tuiles = El(acc, "tuiles");
            var u = j.CarriereEnCours ? j.C.U() : null;
            // P22 : la colonne de gauche porte la carrière et, dessous, les défis (défi de la semaine mis en avant)
            var gauche = El(tuiles, "tuiles-col"); gauche.style.flexGrow = 1.25f;
            var big = Tuile(gauche, "big", ArtTuile.Sujet.Carriere, new Color32(0x3a, 0x1d, 0x0c, 0xff), new Color32(0x10, 0x0c, 0x0a, 0xff),
                u != null ? T("acc.car.cont") : T("acc.car"),
                u != null ? T("acc.car.reprendre", ("club", u.Name), ("s", j.C.S.Season), ("w", j.C.S.Week + 1)) : T("acc.car.neuf"),
                () => { if (Jeu.I.CarriereEnCours) j.Afficher(new Bureau()); else j.Afficher(new Creation()); },
                u != null ? T("acc.encours") : null);
            big.style.flexGrow = 2.2f;
            var hebdo = Carriere.DefiDeLaSemaine(System.DateTime.UtcNow);
            Tuile(gauche, "", ArtTuile.Sujet.Defis, new Color32(0x14, 0x1c, 0x3c, 0xff), new Color32(0x0a, 0x0c, 0x16, 0xff), T("u.df.tuile"),
                T("u.df.tuile.d", ("s", T("coeur.df." + Carriere.SCENARIOS[hebdo.Code.Scenario].Id))), () => { DefisEcran.Vue = "liste"; j.Afficher(new DefisEcran()); }, T("u.df.nouveau"));
            var col = El(tuiles, "tuiles-col");
            var l1 = El(col, "ligne"); l1.style.flexGrow = 1; l1.style.alignItems = Align.Stretch;
            var l2 = El(col, "ligne"); l2.style.flexGrow = 1; l2.style.alignItems = Align.Stretch;
            Tuile(l1, "", ArtTuile.Sujet.Multi, new Color32(0x16, 0x1d, 0x3a, 0xff), new Color32(0x0b, 0x0d, 0x18, 0xff), T("acc.multi"), T("acc.multi.d"), () => j.Toast(T("u.acc.bientot")), T("acc.apercu"));
            Tuile(l1, "", ArtTuile.Sujet.Charger, new Color32(0x0c, 0x2a, 0x2d, 0xff), new Color32(0x07, 0x10, 0x12, 0xff), T("acc.charger"), T("acc.load.d"), () => { Menu = "load"; j.Afficher(this); });
            Tuile(l2, "", ArtTuile.Sujet.Profil, new Color32(0x12, 0x22, 0x44, 0xff), new Color32(0x08, 0x0c, 0x16, 0xff), T("acc.profil"), T("acc.prof.d"), Profil.Ouvrir);
            // P24 : éditeur de monde (packs de clubs, joueurs et livrées)
            Tuile(l2, "", ArtTuile.Sujet.Editeur, new Color32(0x2e, 0x16, 0x36, 0xff), new Color32(0x10, 0x09, 0x14, 0xff), T("u.ed.tuile"), T("u.ed.tuile.d"), EditeurMonde.Ouvrir);
            Tuile(l2, "", ArtTuile.Sujet.Reglages, new Color32(0x1c, 0x2a, 0x12, 0xff), new Color32(0x0a, 0x0e, 0x08, 0xff), T("acc.parametres"), T("acc.opt.d"), () => j.Afficher(new Reglages(() => new Accueil())));

            var bas = El(acc, "acc-bas");
            // profil (acc-prof) : logo, pseudo et bilan ; ouvre la fenêtre du profil
            Profil.Charger();
            var puce = B(bas, "", Profil.Ouvrir, "puce", "pf-puce");
            puce.Add(Profil.LogoImage(Profil.Logo, 34));
            var pn = El(puce, "col"); pn.style.marginLeft = 10;
            L(pn, Profil.Ps != "" ? Profil.Ps : j.CarriereEnCours && !string.IsNullOrEmpty(j.C.S.Man) ? j.C.S.Man : T("acc.manager")).AddToClassList("gras");
            L(pn, Profil.W + Profil.Lo > 0 ? T("acc.bilan", ("w", Profil.W), ("l", Profil.Lo)) : T("acc.aucun"), "tiny");
            if (u != null)
            {
                var pc = El(bas, "puce"); pc.style.marginLeft = 12;
                pc.Add(Profil.EcussonDe(j.C, u, 28));
                L(pc, $"{u.Name} · S{j.C.S.Season}").style.marginLeft = 8;
            }
            Sp(bas);
            L(bas, T("acc.legal", ("v", Application.version)), "acc-legal").style.unityTextAlign = TextAnchor.MiddleRight;
            return racine;
        }

        static void Logo(VisualElement parent)
        {
            var l = El(parent, "ligne");
            L(l, "KICKDRIVE", "acc-logo"); L(l, "MANAGER", "acc-logo", "acc-logo-b");
        }

        static Button Tuile(VisualElement parent, string cls, ArtTuile.Sujet art, Color haut, Color bas, string titre, string sous, System.Action action, string badge = null)
        {
            var b = B(parent, "", action, "tuile");
            if (!string.IsNullOrEmpty(cls)) b.AddToClassList(cls);
            b.Add(new ArtTuile(art, haut, bas));
            if (badge != null) { var t = L(b, badge, "tag", "tu-badge"); if (art == ArtTuile.Sujet.Carriere) t.AddToClassList("on"); }
            var lb = El(b, "tu-lbl");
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
