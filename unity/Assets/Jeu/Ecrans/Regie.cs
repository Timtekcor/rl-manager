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
    /// <summary>Ce que partagent les rubriques de la carrière : en-tête avec les onglets, rôles, couleurs d'état.</summary>
    public static class Regie
    {
        public static readonly Dictionary<string, string> ROLES = new Dictionary<string, string> { ["PM"] = "Playmaker", ["FI"] = "Finisseur", ["AN"] = "Ancre défensive", ["EL"] = "Électron libre", ["PO"] = "Polyvalent" };
        public static string Role(string r) => r != null && ROLES.ContainsKey(r) ? T("u.role." + r) : r;
        /// <summary>Nom d'une semaine du calendrier ou d'un tournoi (CAL), traduit : « Intersaison », « Mondial », « Open 2c2 »… ; « Open 3 » ou « Major 1 » restent tels quels.</summary>
        public static string Semaine(string l) => l != null && Langue.Existe("u.cal." + l) ? T("u.cal." + l) : l;
        /// <summary>Nom d'un poste du staff (STAFFR), traduit.</summary>
        public static string Staff(string r) => Langue.Existe("u.staffr." + r) ? T("u.staffr." + r) : Carriere.STAFFR.TryGetValue(r, out var n) ? n : r;
        public static readonly Color Bon = new Color32(0x2f, 0xd1, 0x7c, 0xff), Moyen = new Color32(0xff, 0xc5, 0x3d, 0xff), Mauvais = new Color32(0xff, 0x4d, 0x6a, 0xff);
        static readonly string[] ONGLETS = { "home", "squad", "tac", "train", "staff", "rec", "comp", "fin", "msg" };

        /// <summary>Écran d'un onglet, ou null s'il n'est pas encore porté.</summary>
        static Ecran Ecran(string cle) => cle == "home" ? new Bureau() : cle == "squad" ? new Garage() : cle == "tac" ? new Tactique() : cle == "train" ? new Entrainement() : cle == "staff" ? new Encadrement()
            : cle == "rec" || cle == "ctr" ? new Recrutement() : cle == "comp" || cle == "world" ? new Competition() : cle == "fin" ? new Finances() : cle == "inst" ? new Installations() : cle == "shop" ? new Boutique() : cle == "dealer" ? new Concession() : cle == "msg" ? new Messages() : (Ecran)null;

        /// <summary>Ouvre un onglet (allerA du navigateur) ; un onglet pas encore porté le dit dans une bulle.</summary>
        public static void Ouvrir(string cle)
        {
            // sous-onglets du navigateur : Contrats dans Recrutement, Monde dans Compétition
            if (cle == "ctr") Recrutement.Vue = "contrats"; else if (cle == "rec" && Recrutement.Vue == "contrats") Recrutement.Vue = "recherche";
            if (cle == "world") Competition.Vue = "monde"; else if (cle == "comp" && Competition.Vue == "monde") Competition.Vue = "tournoi";
            var e = Ecran(cle);
            if (e != null) Jeu.I.Afficher(e);
            else Jeu.I.Toast(T("u.bur.bientot.onglet", ("o", T("onglet." + cle))));
        }

        /// <summary>Onglet « Social » (amis, messages, défis en ligne), fourni par Assets/EnLigne s'il est présent ; null = pas d'onglet.</summary>
        public static Func<Ecran> Social;

        /// <summary>Onglet de la Régie à l'écran (null hors de la carrière) : sert aux raccourcis Q/E et LB/RB.</summary>
        public static string Actif;

        /// <summary>Onglet précédent ou suivant (Q/E, LB/RB).</summary>
        public static void Voisin(int d)
        {
            int i = Array.IndexOf(ONGLETS, Actif == "ctr" ? "rec" : Actif == "world" ? "comp" : Actif);
            if (i < 0) return;
            Ouvrir(ONGLETS[(i + d + ONGLETS.Length) % ONGLETS.Length]);
        }

        /// <summary>Onglet de l'en-tête : icône au trait de la rubrique puis son nom, comme les rubriques du navigateur (ic() de js/ecrans/base.js).</summary>
        static Button OngletIc(VisualElement nav, string icone, string nom, Action action)
        {
            var b = B(nav, "", action, "onglet", "avec-ic");
            b.Add(new Icone(icone, 16)); L(b, nom, "onglet-t");
            return b;
        }

        /// <summary>Nom affiché d'un onglet de l'en-tête (le texte est dans un Label, à côté de l'icône).</summary>
        public static string NomOnglet(Button b) => !string.IsNullOrEmpty(b.text) ? b.text : b.Q<Label>(className: "onglet-t")?.text;

        public static void Entete(VisualElement racine, Carriere C, Equipe u, string actif)
        {
            Actif = actif;
            var j = Jeu.I; var S = C.S;
            Entrainement.Finir(C); // entraînements individuels finis depuis la dernière visite

            NavManette.Segments(racine);
            var ent = El(racine, "entete");
            ent.Add(Profil.EcussonDe(C, u, 46));
            var en = El(ent, "col"); en.style.marginLeft = 12; en.style.marginRight = 24;
            L(en, u.Name, "titre-2").style.marginBottom = 0;
            var info = Carriere.Wk(Math.Min(S.Week, Carriere.CAL.Length - 1));
            L(en, T("u.bur.semaine", ("s", S.Season), ("w", S.Week + 1)) + " · " + Semaine(info.L), "tiny");

            var nav = El(ent, "onglets");
            int nl = S.Inbox.Count(m => !m.Read);
            foreach (var cle in ONGLETS)
            {
                var k = cle;
                var b = OngletIc(nav, k, T("onglet." + k), () => { if (k != actif) Ouvrir(k); });
                if (k == actif) b.AddToClassList("on");
                if (Ecran(k) == null) b.AddToClassList("plus-tard");
                if (k == "msg" && nl > 0) L(nav, nl.ToString(), "pastille");
            }
            if (Social != null)
            {
                // icône du bouton « Liste d’amis » du navigateur (profil-amis.js)
                var bs = OngletIc(nav, "squad", T("u.onglet.social"), () => { if (actif != "social") j.Afficher(Social()); });
                if (actif == "social") bs.AddToClassList("on");
            }
            Sp(ent);
            var bud = El(ent, "puce-kpi");
            L(bud, T("u.bur.budget"), "tiny");
            var bv = new Compteur("budget", S.Budget ?? 0, x => Carriere.Keur(Math.Round(x))); bv.AddToClassList("puce-v"); bud.Add(bv);
            if ((S.Budget ?? 0) < 0) bv.AddToClassList("bad");
            var rep = El(ent, "puce-kpi");
            L(rep, T("u.bur.rep"), "tiny");
            var rv = new Compteur("rep", u.Rep); rv.AddToClassList("puce-v"); rep.Add(rv);
            var ec = j.Courant;
            Profil.Charger();
            var pf = B(ent, "", Profil.Ouvrir, "btn", "g", "s", "pf-entete"); pf.style.marginLeft = 16;
            pf.Add(Profil.LogoImage(Profil.Logo, 22)); L(pf, T("acc.profil")).style.marginLeft = 6;
            B(ent, T("acc.parametres"), () => { if (!(ec is Reglages)) j.Afficher(new Reglages(() => ec)); }, "btn", "g", "s").style.marginLeft = 8;
            B(ent, T("u.crea.menu"), () => j.Afficher(new Accueil()), "btn", "g", "s").style.marginLeft = 8;
        }

        /// <summary>Sous-onglets de la rubrique Club (Finances, Installations, Boutique, Concession), comme la barre .sub du navigateur.</summary>
        public static readonly string[] CLUB = { "fin", "inst", "shop", "dealer" };

        public static void SousClub(VisualElement ec, string actif)
        {
            var seg = El(ec, "seg", "club-nav");
            foreach (var k in CLUB)
            {
                var cle = k;
                var b = B(seg, T("onglet." + cle), () => { if (cle != actif) { var e = Ecran(cle); if (e != null) Jeu.I.Afficher(e, false); } }, "seg-b");
                if (cle == actif) b.AddToClassList("on");
            }
        }

        /// <summary>Entrée en cascade des cartes d'un écran.</summary>
        public static void Cascade(VisualElement racine)
        {
            if (FondArene.Reduit) return;
            int k = 0;
            foreach (var carte in racine.Query(className: "carte").ToList())
            {
                carte.AddToClassList("cascade"); int d = 60 + 45 * k++;
                carte.schedule.Execute(() => carte.AddToClassList("vu")).StartingIn(d);
            }
        }

        /// <summary>Titre de carte (.ch du navigateur).</summary>
        public static VisualElement Titre(VisualElement c, string texte)
        {
            var t = El(c, "ch");
            L(t, texte, "ch-t");
            Sp(t);
            return t;
        }
    }
}
