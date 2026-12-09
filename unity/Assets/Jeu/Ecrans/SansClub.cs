using System;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>Après un licenciement, un contrat non renouvelé ou un départ : offres des autres clubs, ou fin de carrière (renderChomage du navigateur).</summary>
    public sealed class SansClub : Ecran
    {
        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var S = C.S; var c = S.Chomage;
            var old = c.From != null ? C.Team(c.From) : null;
            int saisons = Math.Max(1, S.Season - 1);
            var racine = El("col", "bureau");
            racine.Add(new FondArene());
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden }; ec.AddToClassList("ecran"); ec.AddToClassList("ch-ecran"); racine.Add(ec);
            var box = El(ec, "col", "ch-box");

            string club = old?.Name ?? T("u.ch.votreclub");
            if (c.Fin == true)
            {
                L(box, T("u.ch.fin.titre").ToUpperInvariant(), "b-surtitre");
                L(box, T("u.ch.fin"), "ch-titre");
                L(box, T(saisons > 1 ? "u.ch.fin.d.n" : "u.ch.fin.d.1", ("m", S.Man ?? ""), ("n", saisons)), "mute");
            }
            else
            {
                L(box, (c.Raison == "refus" ? T("u.ch.depart") : c.Raison != null ? T("u.ch.contrat") : T("u.ch.licencie")).ToUpperInvariant(), "b-surtitre");
                L(box, c.Raison == "refus" ? T("u.ch.depart") : c.Raison != null ? T("u.ch.contrat") : T("u.ch.licencie"), "ch-titre");
                string d = c.Raison == "refus" ? T("u.ch.depart.d", ("c", club)) : c.Raison != null ? T("u.ch.contrat.d", ("c", club)) : T("u.ch.licencie.d", ("c", club));
                L(box, d + " " + (c.Offers.Count > 0 ? T("u.ch.offres") : T("u.ch.aucune")), "mute");
            }

            var kp = El(box, "kpis");
            foreach (var (v, n) in new[] { (saisons.ToString(), T(saisons > 1 ? "u.ch.saisons" : "u.ch.saison")), (S.Troph.Count.ToString(), T(S.Troph.Count > 1 ? "u.ch.trophees" : "u.ch.trophee")), (old?.Name ?? "—", T("u.ch.dernier")) })
            {
                // passe 7 : le nom du dernier club (long) tient sur une ligne, en entier dans l'infobulle
                var k = El(kp, "kpi"); Composants.Ellipse(L(k, v, "kpi-v")); L(k, n, "tiny");
            }
            if (S.Troph.Count > 0) L(box, string.Join(" · ", S.Troph), "petit", "mute");

            if (c.Fin != true && c.Offers.Count > 0)
            {
                var g = El(box, "ligne-haut", "ch-offres");
                foreach (var id in c.Offers)
                {
                    var t = C.Team(id); if (t == null) continue;
                    var o = El(g, "carte", "ch-offre");
                    o.Add(new FondBandeau(t.Col[0], t.Col[1]));
                    var h = El(o, "ligne");
                    h.Add(new Ecusson(t.Col[0], t.Col[1], t.Short, 54));
                    var hn = El(h, "col"); hn.style.marginLeft = 12; hn.style.flexShrink = 1;
                    L(hn, t.Name, "titre-2");
                    L(hn, (Carriere.Reg(t.Region)?.Nom ?? t.Region) + " · " + T("u.ch.rep", ("r", Math.Round(t.Rep))) + " · " + T("u.ch.budget", ("b", Carriere.Keur(t.Budget))), "tiny", "rx-txt");
                    L(o, T("u.ch.objectif", ("o", Langue.Coeur(C.ObjFor(t).Text))), "petit", "rx-txt").style.marginTop = 10;
                    var tid = id;
                    // un bouton ne passe jamais à la ligne : « Signer » (le club est en titre de la carte), la phrase complète en infobulle
                    var sg = B(o, T("u.ea.ch.signer"), () => { C.PrendrePoste(tid); j.Sauver(); j.Afficher(new Bureau()); }, "go", "s"); sg.style.marginTop = 12; sg.style.alignSelf = Align.FlexStart; sg.tooltip = T("u.ch.signer", ("c", t.Name));
                }
            }

            var bas = El(box, "ligne"); bas.style.marginTop = 20;
            if (c.Fin == true)
            {
                B(bas, T("u.sv.new"), () => j.NouvelleCarriere(), "go");
            }
            else B(bas, T("u.ch.terminer"), () => { C.FinCarriere(); j.Sauver(); j.Afficher(new SansClub(), false); }, "btn", "g");
            B(bas, T("u.crea.menu"), () => j.Afficher(new Accueil()), "btn", "g").style.marginLeft = 10;
            return racine;
        }
    }
}
