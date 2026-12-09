using System;
using System.Linq;
using System.Text.RegularExpressions;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Messages des systèmes du lot C dans la boîte de réception : rubrique et auteur (Bureau.MsgWho), boutons d'action selon le type
    /// (Act.Type) que le cœur écrit : mgrOffre (offre d'emploi), mgrNat (sélection nationale), acad (offre pour un jeune), detect (rapport
    /// de recruteur), sponsor (offre ou inquiétude d'une marque), createur (polémique d'un créateur) ; et l'onglet à ouvrir.
    /// </summary>
    public static class MessagesLotC
    {
        static readonly Color Or = new Color32(0xff, 0xc5, 0x3d, 0xff), Menthe = new Color32(0x5e, 0xe0, 0xc0, 0xff), Vert = new Color32(0x2f, 0xd1, 0x7c, 0xff), Lilas = new Color32(0xc9, 0xa7, 0xff, 0xff);
        static readonly string[] TYPES = { "mgrOffre", "mgrNat", "acad", "detect", "sponsor", "createur" };

        /* titres français des messages du cœur sans action (traduits à l'affichage) : rubrique d'après le titre */
        static readonly Regex RX_ACAD = new Regex("académie|Circuit amateur|une pépite|veut sa chance chez les pros|rafle "),
            RX_CARR = new Regex("Coupe des nations|Sélection nationale|sélectionneur|Approche discrète|Entretien avec|Offre de contrat de|Votre téléphone sonne|Vous démissionnez|choisit un autre manager|vos contacts avec"),
            RX_COM = new Regex("sponsoring|partenariat|arrête de créer pour le club"),
            RX_HIST = new Regex("Hall of Fame|raccroche|Le maillot de .* est retiré|se reconvertit");

        /// <summary>Rubriques ajoutées à la boîte (filtres de Messages) et l'onglet de chacune.</summary>
        public static readonly string[] CATS = { "Carrière", "Académie", "Commercial", "Histoire" };
        public static string Onglet(string cat) => cat == "Carrière" ? "carr" : cat == "Académie" ? "acad" : cat == "Commercial" ? "com" : cat == "Histoire" ? "hist" : null;

        /// <summary>Qui écrit et dans quelle rubrique, pour un message du lot C (null sinon).</summary>
        internal static (string de, Color couleur, string cat)? Qui(Message m)
        {
            var a = m.Act?.Type;
            if (a == "mgrOffre") return ("Agent", Or, "Carrière");
            if (a == "mgrNat") return ("Fédération", Or, "Carrière");
            if (a == "acad") return ("Formateur", Menthe, "Académie");
            if (a == "detect") return (Jeu.I?.C?.Rapports().FirstOrDefault(r => r.Id == m.Act.From)?.ScoutNom ?? "Recruteur", Menthe, "Académie");
            if (a == "sponsor" || a == "createur") return ("Manager commercial", Vert, "Commercial");
            if (a != null) return null;
            string t = m.Title ?? "";
            if (RX_CARR.IsMatch(t)) return ("Direction", Or, "Carrière");
            if (RX_ACAD.IsMatch(t)) return ("Formateur", Menthe, "Académie");
            if (RX_COM.IsMatch(t)) return ("Manager commercial", Vert, "Commercial");
            if (RX_HIST.IsMatch(t)) return ("Rédaction", Lilas, "Histoire");
            return null;
        }

        /// <summary>Le message attend-il une réponse du joueur ?</summary>
        public static bool Attend(Carriere C, Message m)
        {
            var a = m?.Act; if (a == null || Array.IndexOf(TYPES, a.Type) < 0 || a.Done == true) return false;
            if (a.Type == "mgrOffre") { var o = C.OffreDuMessage(m.Id); return o != null && (o.Etape == "approche" || o.Etape == "entretien" || o.Etape == "offre") && o.Msg == m.Id; }
            if (a.Type == "mgrNat") { var s = C.SelectionDuManager(); return s != null && s.Attente && s.Msg == m.Id; }
            if (a.Type == "acad") return C.JeuneDe(a.Pid) != null;
            if (a.Type == "sponsor") return C.SponsorParId(a.Pid)?.Etat == "offre";
            return false;
        }

        /// <summary>Boutons d'action dans le message ouvert (Messages.Lecture).</summary>
        public static void Actions(VisualElement c, Carriere C, Message m, Action rafraichir)
        {
            var a = m.Act; if (a == null || Array.IndexOf(TYPES, a.Type) < 0) return;
            var z = El(c, "col", "lc-msg");
            Action apres = () => { m.Read = true; Jeu.I.Sauver(); rafraichir(); };
            switch (a.Type)
            {
                case "mgrOffre":
                {
                    var o = C.OffreDuMessage(m.Id);
                    if (Attend(C, m)) CarriereEcran.CarteOffre(z, C, o, apres);
                    else Traite(z, o != null ? T("mgr.etape." + o.Etape) : null);
                    break;
                }
                case "mgrNat":
                {
                    var s = C.SelectionDuManager();
                    if (Attend(C, m))
                    {
                        L(z, T("u.mg.sel.proposition", ("p", LotC.Pays(s.Nat)), ("s", s.Saison)), "petit");
                        var act = El(z, "ligne", "lc-actions");
                        B(act, T("u.mg.sel.accepter"), () => LotC.Res(C.RepondreSelection(true), () => { Jeu.I.Toast(T("u.mg.sel.nomme", ("p", LotC.Pays(s.Nat)))); apres(); }), "go", "s").style.marginRight = 8;
                        LotC.Confirmer(act, T("u.mg.sel.decliner"), () => LotC.Res(C.RepondreSelection(false), apres));
                    }
                    else
                    {
                        Traite(z, null);
                        if (s != null && !s.Attente && C.CoupeDeLaSaison(s.Saison) == null)
                            B(z, T("u.mg.sel.choisir.b") + "  →", () => LotC.Aller("carr", () => CarriereEcran.Vue = "selection"), "btn", "s").style.alignSelf = Align.FlexStart;
                    }
                    break;
                }
                case "acad":
                {
                    var y = C.JeuneDe(a.Pid); var t = C.Team(a.From);
                    if (a.Done != true && y != null)
                    {
                        var o = El(z, "ligne", "ms-offre");
                        var v = El(o, "col"); v.style.flexGrow = 1;
                        L(v, T("u.ac.offre", ("c", t?.Name ?? "—"), ("j", y.J.Nom)), "tiny");
                        L(v, Carriere.Keur(a.Fee), "gx-v");
                        B(o, T("u.ac.fiche"), () => AcademieUi.FicheJeune(y.J.Id), "btn", "g", "s").style.marginRight = 8;
                        B(o, T("msg.accepter"), () => LotC.Res(C.RepondreOffreJeune(m.Id, true), "u.ac.vendu", apres), "go", "s").style.marginRight = 8;
                        B(o, T("msg.refuser"), () => LotC.Res(C.RepondreOffreJeune(m.Id, false), "u.ac.garde", apres), "btn", "g", "s");
                    }
                    else Traite(z, null);
                    break;
                }
                case "detect":
                {
                    var r = C.Rapports().FirstOrDefault(x => x.Id == a.From);
                    var act = El(z, "ligne", "lc-actions");
                    if (r != null) B(act, T("u.ac.lire"), () => { C.RapportLu(r.Id); apres(); AcademieUi.Rapport(r.Id); }, "go", "s").style.marginRight = 8;
                    if (C.ProspectDe(a.Pid) != null)
                    {
                        bool suivi = C.ProspectsSuivis().Contains(a.Pid);
                        if (!suivi) B(act, T("u.ac.suivre"), () => LotC.Res(C.SuivreProspect(a.Pid, true), "u.ac.suivi.ok", apres), "btn", "s").style.marginRight = 8;
                        B(act, T("u.ac.voir.prospect"), () => AcademieUi.FicheProspect(a.Pid), "btn", "g", "s");
                    }
                    else L(act, T("u.ac.parti"), "tiny");
                    break;
                }
                case "sponsor":
                {
                    var o = C.SponsorParId(a.Pid);
                    if (o != null && o.Etat == "offre") CommercialEcran.Offre(z, C, o, apres);
                    else if (o != null && o.Etat == "actif")
                    {
                        L(z, T("u.com.msg.actif", ("m", o.Marque), ("s", T(Carriere.SatisfactionCle(o)))), "petit");
                        var act = El(z, "ligne", "lc-actions");
                        B(act, T("u.com.activer"), () => LotC.Res(C.ActiverSponsor(o.Id), apres), "go", "s").style.marginRight = 8;
                    }
                    else Traite(z, null);
                    break;
                }
                case "createur":
                {
                    var cr = C.Createurs().FirstOrDefault(x => x.Id == a.Pid);
                    if (cr != null && a.Done != true)
                    {
                        L(z, T("u.com.polemique", ("a", cr.Nom), ("n", cr.Fiab)), "petit");
                        var act = El(z, "ligne", "lc-actions");
                        B(act, T("u.com.garder"), () => { a.Done = true; apres(); }, "btn", "s").style.marginRight = 8;
                        LotC.Confirmer(act, T("u.com.separer", ("f", Carriere.Keur(cr.Sal * 4))), () => { a.Done = true; LotC.Res(C.LibererCreateur(cr.Id), apres); });
                    }
                    else Traite(z, null);
                    break;
                }
            }
        }

        static void Traite(VisualElement z, string etat) => L(z, etat != null ? T("msg.traitee") + " · " + etat : T("msg.traitee"), "tiny").style.marginTop = 6;

        /// <summary>Petit bouton du briefing du Bureau : ouvre le message dans la boîte.</summary>
        public static void Briefing(VisualElement bs, Message m)
        {
            B(bs, T("u.lc.repondre"), () => { Messages.Sel = m.Id; Messages.Filtre = "tous"; Regie.Ouvrir("msg"); }, "btn", "s");
        }
    }
}
