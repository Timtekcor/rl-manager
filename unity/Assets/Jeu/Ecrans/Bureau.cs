using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Moteur;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Bureau provisoire (U3a) : de quoi jouer la boucle semaine après semaine avec la carrière C# et la sauvegarde.
    /// Le vrai Bureau (js/ecrans/bureau.js) et les autres rubriques arrivent dans les PR suivantes de U3.
    /// </summary>
    public sealed class Bureau : Ecran
    {
        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var S = C.S; var u = C.U();
            var racine = El("col"); racine.style.backgroundColor = (Color)new Color32(0x08, 0x0b, 0x11, 0xff);

            var ent = El(racine, "entete");
            ent.Add(new Ecusson(u.Col[0], u.Col[1], u.Short, 44));
            var en = El(ent, "col"); en.style.marginLeft = 12;
            L(en, u.Name, "titre-2").style.marginBottom = 0;
            L(en, T("u.bur.semaine", ("s", S.Season), ("w", S.Week + 1)), "mute", "petit");
            Sp(ent);
            B(ent, T("u.crea.menu"), () => j.Afficher(new Accueil()), "btn", "g", "s").style.marginRight = 10;
            var serie = C.UserMatch() != null;
            B(ent, (serie ? T("u.bur.simuler") : T("u.bur.suivante")) + "  →", () => { j.Avancer(); j.Afficher(this, false); }, "go").Focus();

            var ec = new ScrollView(); ec.AddToClassList("ecran"); racine.Add(ec);
            L(ec, T("u.bur.titre"), "tiny");
            if (S.Event != null) L(ec, T("u.bur.tournoi", ("n", S.Event.Name)), "para").style.marginTop = 8;

            var kpis = El(ec, "kpis");
            Kpi(kpis, T("u.bur.budget"), Carriere.Eur(S.Budget ?? 0));
            Kpi(kpis, T("u.bur.conf"), Carriere.NombreJs(System.Math.Round(S.Board?.Conf ?? 0)));
            Kpi(kpis, T("u.bur.rep"), Carriere.NombreJs(u.Rep));
            Kpi(kpis, T("u.bur.niveau"), C.M.TeamOvr(u).ToString());

            var deux = El(ec, "deux-col");
            var g = El(deux, "col"); g.style.marginRight = 16;
            var obj = El(g, "carte");
            L(obj, T("u.bur.objectif"), "tiny"); L(obj, S.Board?.Obj?.Text ?? "", "titre-2").style.marginTop = 6;
            var trio = El(g, "carte"); trio.style.marginTop = 16;
            L(trio, T("u.bur.trio"), "tiny");
            foreach (var id in u.Roster)
            {
                var p = S.Players[id]; var l = El(trio, "joueur");
                Note(l, MoteurMatch.Ovr(p));
                var c = El(l, "col"); c.style.marginLeft = 12;
                L(c, p.Nom).style.unityFontStyleAndWeight = FontStyle.Bold;
                L(c, $"{p.Role} · {p.Age} · {Carriere.Eur(p.Ct?.Sal ?? 0)}", "mute", "petit");
                Sp(l);
                if (u.Starters.Contains(id)) L(l, T("u.bur.titulaire"), "tag");
            }
            var msg = El(deux, "carte");
            L(msg, T("u.bur.messages"), "tiny");
            foreach (var m in S.Inbox.Where(m => m.Monde != true).Take(6))
            {
                var e = El(msg, "msg"); L(e, m.Title, "msg-t"); L(e, m.Body, "msg-b");
            }
            L(ec, T("u.bur.bientot"), "mute", "petit").style.marginTop = 16;
            return racine;
        }

        static void Kpi(VisualElement p, string k, string v)
        {
            var e = El(p, "kpi"); L(e, k, "tiny"); L(e, v, "kpi-v");
        }
    }
}
