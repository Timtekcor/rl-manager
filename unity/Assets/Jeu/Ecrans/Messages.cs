using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>Boîte de réception en deux colonnes, filtres par rubrique, actions dans le message (vMsg du navigateur).</summary>
    public sealed class Messages : Ecran
    {
        /// <summary>Message ouvert (UI.msgSel) et filtre (UI.msgF).</summary>
        public static string Sel, Filtre = "tous";
        static readonly string[] MSGF = { "tous", "nl", "Offre", "Mercato", "Compétition", "Équipe", "Vestiaire", "Presse", "Carrière", "Académie", "Commercial", "Histoire", "Finances", "Actu" };
        /// <summary>Réaction du joueur à la réponse donnée à un message de vestiaire (gardée le temps de la session, pour la bulle).</summary>
        public static readonly Dictionary<string, Reponse> Reactions = new Dictionary<string, Reponse>();
        string refusArme;

        static string FNom(string k) => k == "tous" ? T("msg.f.tous") : k == "nl" ? T("msg.f.nl") : k == "Offre" ? T("msg.f.offres") : k == "Actu" ? T("msg.f.actu") : Casse(Bureau.MsgCatNom(k));
        static string Casse(string s) => s.Length == 0 ? s : s.Substring(0, 1) + s.Substring(1).ToLowerInvariant();
        static bool Offre(Message m) => m.Act != null && m.Act.Type == "offer" && m.Act.Done != true;
        static List<Message> Liste(Partie S) => S.Inbox.Where(m => Filtre == "tous" || (Filtre == "nl" ? !m.Read : Bureau.MsgWho(m).cat == Filtre)).ToList();
        static string[] Liens(string c) => c == "Mercato" ? new[] { "rec", "squad" } : c == "Offre" ? new[] { "squad" } : c == "Compétition" ? new[] { "comp" } : c == "Équipe" ? new[] { "train", "squad" } : c == "Vestiaire" ? new[] { "squad" } : c == "Presse" ? new[] { "flux" } : c == "Finances" ? new[] { "fin" } : c == "Actu" ? new[] { "world" }
            : MessagesLotC.Onglet(c) is string lc ? new[] { lc } : new string[0];

        static void Ouvrir(Partie S, string id)
        {
            var m = S.Inbox.FirstOrDefault(x => x.Id == id); if (m == null) return;
            Sel = id; if (!m.Read) { m.Read = true; Jeu.I.Sauver(); }
        }

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var S = C.S; var u = C.U();
            var L0 = Liste(S);
            if (!L0.Any(m => m.Id == Sel) && L0.Count > 0) Ouvrir(S, L0[0].Id);
            var racine = El("col", "bureau");
            racine.focusable = true;
            Regie.Entete(racine, C, u, "msg");
            var ec = El(racine, "ecran", "col"); ec.style.overflow = Overflow.Hidden;

            int nl = S.Inbox.Count(m => !m.Read);
            var ph = El(ec, "ligne"); ph.style.marginBottom = 12;
            var pt = El(ph, "col"); pt.style.flexGrow = 1;
            L(pt, T("onglet.msg"), "titre");
            L(pt, T("msg.compte", ("n", S.Inbox.Count)) + " · " + T(nl > 1 ? "msg.nonlus" : "msg.nonlu1", ("n", nl)), "mute", "petit");
            if (nl > 0) B(ph, T("msg.touslus"), () => { foreach (var m in S.Inbox) m.Read = true; j.Sauver(); j.Afficher(new Messages(), false); }, "btn", "g", "s");

            var bf = El(ec, "ligne", "ms-f");
            foreach (var k in MSGF)
            {
                int c = k == "tous" ? S.Inbox.Count : k == "nl" ? nl : S.Inbox.Count(x => Bureau.MsgWho(x).cat == k);
                if (c == 0 && k != "tous") continue;
                var kk = k;
                var b = B(bf, "", () => { Filtre = kk; Sel = null; j.Afficher(new Messages(), false); }, "ms-fb");
                if (Filtre == k) b.AddToClassList("on");
                L(b, FNom(k)); L(b, c.ToString(), "ms-n");
            }

            var L1 = Liste(S);
            var boite = El(ec, "ligne-haut", "ms-boite");
            var liste = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden }; liste.AddToClassList("ms-liste"); liste.AddToClassList("carte"); boite.Add(liste);
            var m0 = S.Inbox.FirstOrDefault(x => x.Id == Sel && L1.Contains(x));
            Button actif = null;
            foreach (var x in L1)
            {
                var w = Bureau.MsgWho(x); var id = x.Id;
                var b = B(liste, "", () => { Ouvrir(S, id); j.Afficher(new Messages(), false); }, "ms-l");
                if (!x.Read) b.AddToClassList("nl");
                if (m0 != null && x.Id == m0.Id) { b.AddToClassList("on"); actif = b; }
                Visage(b, C, x, w, 34);
                var t = El(b, "col"); t.style.flexGrow = 1; t.style.flexShrink = 1; t.style.marginLeft = 10; t.style.overflow = Overflow.Hidden;
                var h = El(t, "ligne");
                var ti = L(h, Langue.Coeur(x.Title), "gras", "ms-t"); ti.style.flexGrow = 1; ti.style.flexShrink = 1;
                L(h, T("msg.date", ("s", x.S), ("n", x.W + 1)), "tiny").style.marginLeft = 8;
                var bas = El(t, "ligne"); bas.style.marginTop = 3;
                var cat = L(bas, Bureau.MsgCatNom(w.cat), "b-cat"); cat.style.color = w.couleur;
                L(bas, Bureau.MsgDeNom(w.de) + (Offre(x) || VestiaireUi.Attend(x) || PresseUi.Attend(C, x) || MessagesLotC.Attend(C, x) ? " · " + T("msg.reponse") : ""), "tiny").style.marginLeft = 8;
            }
            if (L1.Count == 0) L(liste, T("msg.aucun"), "mute").style.paddingTop = 12;
            if (actif != null) liste.schedule.Execute(() => liste.ScrollTo(actif)).StartingIn(20);

            var lect = El(boite, "carte", "ms-lect");
            if (m0 == null)
            {
                lect.AddToClassList("vide");
                L(lect, Filtre != "tous" ? T("msg.aucun.filtre") : T("msg.aucun"), "mute");
            }
            else Lecture(lect, C, m0);

            // haut/bas (flèches ou croix) quand la page a le focus : message précédent/suivant ; gauche/droite : vers les boutons
            NavManette.Liste(racine, d =>
            {
                var l = Liste(S); if (l.Count == 0) return false;
                int i = l.FindIndex(x => x.Id == Sel);
                var n = l[Math.Max(0, Math.Min(l.Count - 1, (i < 0 ? 0 : i) + d))].Id;
                if (n == Sel) return false;
                Ouvrir(S, n); j.Afficher(new Messages(), false); return true;
            });
            racine.schedule.Execute(() => racine.Focus()).StartingIn(30);
            return racine;
        }

        void Lecture(VisualElement c, Carriere C, Message m)
        {
            var j = Jeu.I; var S = C.S; var w = Bureau.MsgWho(m);
            c.Add(new FondBandeau(ColHex(w.couleur), "#121925"));
            var h = El(c, "ligne");
            var cat = L(h, Bureau.MsgCatNom(w.cat), "tag"); cat.style.color = w.couleur; cat.style.backgroundColor = Dessin.A(w.couleur, .16f);
            Sp(h);
            L(h, T("msg.datelong", ("s", m.S), ("n", m.W + 1)), "tiny");
            var de = El(c, "ligne", "ms-de");
            Visage(de, C, m, w, 44);
            var dn = El(de, "col"); dn.style.marginLeft = 12;
            L(dn, T("msg.de"), "tiny"); L(dn, Bureau.MsgDeNom(w.de), "gras");
            L(c, Langue.Coeur(m.Title), "titre-2", "ms-titre");
            L(c, Langue.Coeur(m.Body ?? ""), "ms-corps");

            if (m.Act != null && m.Act.Type == "mgrCtr")
            {
                if (m.Act.Done == true) L(c, T("msg.traitee"), "tiny");
                else
                {
                    var o = El(c, "ligne", "ms-offre");
                    var v = El(o, "col"); v.style.flexGrow = 1;
                    L(v, T("msg.prolong", ("n", m.Act.Dur)), "tiny");
                    L(v, T("msg.parmois", ("s", m.Act.Sal.ToString(System.Globalization.CultureInfo.InvariantCulture).Replace('.', ','))), "gx-v");
                    B(o, T("bur.prolonger", ("n", m.Act.Dur)), () => { C.ContratRepondre(m.Id, true); j.Sauver(); j.Afficher(new Messages(), false); }, "go", "s");
                    var non = B(o, T("bur.refuser"), null, "btn", "g", "s", "rouge"); non.style.marginLeft = 8;
                    non.clicked += () =>
                    {
                        if (refusArme != m.Id) { refusArme = m.Id; non.text = T("bur.confirmer"); return; }
                        C.ContratRepondre(m.Id, false); j.Sauver(); j.Afficher(new Messages(), false);
                    };
                }
            }
            if (m.Act != null && m.Act.Type == "vest")
            {
                var z = El(c, "ms-vest");
                if (Reactions.TryGetValue(m.Id, out var rep)) VestiaireUi.Reaction(z, C, rep);
                else if (VestiaireUi.Attend(m))
                {
                    L(z, T("u.p11.repondre").ToUpperInvariant(), "b-surtitre");
                    VestiaireUi.Choix(z, m, r => { Reactions[m.Id] = r; j.Afficher(new Messages(), false); });
                }
                else L(z, T("msg.traitee"), "tiny");
            }
            if (PresseUi.EstPresse(m)) PresseUi.Actions(c, C, m); // P12 : conférence de presse ou article à la une
            MessagesLotC.Actions(c, C, m, () => j.Afficher(new Messages(), false)); // lot C : offre d'emploi, sélection, académie, détection, sponsor, créateur
            if (Offre(m))
            {
                var o = El(c, "ligne", "ms-offre");
                var v = El(o, "col"); v.style.flexGrow = 1;
                L(v, T("msg.transfert"), "tiny");
                L(v, Carriere.Keur(m.Act.Fee), "gx-v");
                B(o, T("msg.accepter"), () => OffreOui(C, m), "go", "s");
                B(o, T("msg.refuser"), () => OffreNon(C, m), "btn", "g", "s").style.marginLeft = 8;
            }
            else if (m.Act != null && m.Act.Type == "offer") L(c, T("msg.traitee"), "tiny").style.marginTop = 10;

            Sp(c);
            var act = El(c, "ligne", "ms-act");
            foreach (var k in Liens(w.cat)) { var kk = k; B(act, T("msg.ouvrir", ("n", T("onglet." + k))) + "  →", () => Regie.Ouvrir(kk), "btn", "g", "s").style.marginRight = 8; }
            Sp(act);
            B(act, T("msg.nonlu"), () => { m.Read = false; j.Sauver(); j.Afficher(new Messages(), false); }, "btn", "g", "s");
        }

        /// <summary>offerYes : vente acceptée, sauf si elle casse la règle régionale.</summary>
        static void OffreOui(Carriere C, Message m)
        {
            var j = Jeu.I; var S = C.S; var u = C.U();
            var p = C.Pl(m.Act.Pid); var b = C.Team(m.Act.From);
            bool vend = p != null && p.Team == S.User && b != null;
            // P13 : la vente passe par le mercato (journal, presse, règle régionale) une seule fois
            var r = C.RepondreOffre(m.Id, true);
            if (r == "p13.offre.regle") { j.Toast(T("rec.regle.vente", ("j", p.Nom), ("n", Carriere.LOCAUX_MIN))); return; }
            if (r == null && vend) j.Toast(T("rec.part", ("j", p.Nom), ("e", b.Name)));
            m.Act.Done = true; m.Read = true; j.Sauver(); j.Afficher(new Messages(), false);
        }

        /// <summary>offerNo : un joueur ambitieux est déçu de rester.</summary>
        static void OffreNon(Carriere C, Message m)
        {
            var j = Jeu.I; var p = C.Pl(m.Act.Pid);
            if (p != null && p.Amb > 13) j.Toast(T("rec.decu", ("j", p.Nom)));
            C.RepondreOffre(m.Id, false); // P13 : déception (ambitieux) ou colère (joueur qui veut partir)
            m.Act.Done = true; m.Read = true; j.Sauver(); j.Afficher(new Messages(), false);
        }

        /// <summary>
        /// P26 : un visage ou un blason pour chaque message : le joueur qui écrit ou dont on parle (avec l'écusson du club qui fait l'offre),
        /// le média, le membre du staff qui signe (analyste, entraîneur, recruteur), le club pour le propriétaire ; sinon la pastille de la rubrique.
        /// </summary>
        static void Visage(VisualElement p, Carriere C, Message m, (string de, Color couleur, string cat) w, float t)
        {
            if (PresseUi.MediaDe(C, m) is string media) { p.Add(new LogoMedia(media, t)); return; }
            var j = m.Act?.Pid != null ? C.Pl(m.Act.Pid) : null;
            if (j != null) { var v = Medaillon.Joueur(j.Id, t); p.Add(m.Act.From != null && m.Act.From != C.S.User ? Medaillon.AvecClub(v, m.Act.From, t) : v); return; }
            if (m.Act?.From != null && C.Team(m.Act.From) != null) { p.Add(Medaillon.Club(m.Act.From, t)); return; }
            if (w.de == "Propriétaire" && C.U() != null) { p.Add(Medaillon.Club(C.S.User, t)); return; }
            var role = w.de == "Analyste" ? "analyst" : w.de == "Préparateur" || w.de == "Coach" ? "coach" : w.de == "Recruteur" ? "scout" : null;
            var s = role != null ? C.S.Staff.Valeurs().FirstOrDefault(x => x.Team == C.S.User && x.Role == role) : null;
            if (s != null) { p.Add(Medaillon.Staff(s.Id, t)); return; }
            Pastille(p, w.couleur, w.cat, t);
        }

        static void Pastille(VisualElement p, Color c, string cat, float t)
        {
            var e = El(p, "ms-pi"); e.style.width = t; e.style.height = t; e.style.backgroundColor = Dessin.A(c, .16f); e.style.borderTopColor = e.style.borderBottomColor = e.style.borderLeftColor = e.style.borderRightColor = Dessin.A(c, .5f);
            var l = L(e, (Bureau.MsgCatNom(cat) + " ").Substring(0, 1), "ms-pl"); l.style.color = c; l.style.fontSize = t * .45f;
        }

        static string ColHex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
    }
}
