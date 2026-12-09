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
    /// <summary>
    /// Petit visage d'humeur dessiné (5 niveaux, Personnalites.HumeurCle) : la bouche et les sourcils disent l'humeur autant que la couleur
    /// (lisible par un daltonien), le mot est dans la bulle d'info.
    /// </summary>
    public sealed class Humeur : VisualElement
    {
        readonly int niv;

        public Humeur(double mor, float taille = 18)
        {
            niv = Niveau(mor);
            AddToClassList("vs-humeur");
            style.width = taille; style.height = taille; style.flexShrink = 0;
            tooltip = T("u.p11.etiq", ("l", T("p11.humeur")), ("v", T(Personnalites.HumeurCle(mor))));
            pickingMode = PickingMode.Position;
            generateVisualContent += Dessiner;
        }

        /// <summary>Visage d'un niveau donné (1 à 5) quand l'échelle n'est pas celle du moral d'un joueur (humeur des fans, jury 9 n° 75).</summary>
        public Humeur(int niveau, float taille, string infobulle) : this(50, taille)
        {
            niv = Mathf.Clamp(niveau, 1, 5);
            if (infobulle != null) tooltip = infobulle;
        }

        /// <summary>1 (furieux) à 5 (ravi).</summary>
        public static int Niveau(double mor) { var k = Personnalites.HumeurCle(mor); return k[k.Length - 1] - '0'; }

        public static Color Couleur(int niv) => niv >= 4 ? Regie.Bon : niv == 3 ? Regie.Moyen : Regie.Mauvais;

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; if (r.width < 2) return;
            float s = Mathf.Min(r.width, r.height); var c = r.center; var p = mgc.painter2D; var col = Couleur(niv);
            p.fillColor = Dessin.A(col, .18f); p.strokeColor = col; p.lineWidth = Mathf.Max(1.2f, s * .09f); p.lineCap = LineCap.Round;
            p.BeginPath(); p.Arc(c, s * .45f, Angle.Degrees(0), Angle.Degrees(360)); p.Fill(); p.Stroke();
            p.fillColor = col;
            foreach (float dx in new[] { -.16f, .16f }) { p.BeginPath(); p.Arc(c + new Vector2(dx * s, -.1f * s), s * .055f, Angle.Degrees(0), Angle.Degrees(360)); p.Fill(); }
            p.BeginPath();
            if (niv >= 4) p.Arc(c + new Vector2(0, (niv == 5 ? -.02f : .02f) * s), s * (niv == 5 ? .24f : .2f), Angle.Degrees(25), Angle.Degrees(155));
            else if (niv == 3) { p.MoveTo(c + new Vector2(-.16f * s, .16f * s)); p.LineTo(c + new Vector2(.16f * s, .16f * s)); }
            else p.Arc(c + new Vector2(0, .34f * s), s * .2f, Angle.Degrees(215), Angle.Degrees(325));
            p.Stroke();
            if (niv == 1)
            {
                // sourcils froncés : furieux
                p.BeginPath(); p.MoveTo(c + new Vector2(-.26f * s, -.26f * s)); p.LineTo(c + new Vector2(-.08f * s, -.18f * s)); p.Stroke();
                p.BeginPath(); p.MoveTo(c + new Vector2(.26f * s, -.26f * s)); p.LineTo(c + new Vector2(.08f * s, -.18f * s)); p.Stroke();
            }
        }
    }

    /// <summary>
    /// Écrans du vestiaire (P11, #417, règles : docs/GDD.md § 19) : bloc « Caractère » de la fiche joueur, fenêtre de convocation,
    /// bulle de réaction d'un joueur (convocation ou réponse à un message), encart du Bureau, réponses aux messages « vest ».
    /// Le caractère se montre en mots, jamais en chiffres.
    /// </summary>
    public static class VestiaireUi
    {
        /// <summary>Dernière réponse d'une convocation : la fenêtre la montre quand elle se rouvre sur ce joueur.</summary>
        public static Reponse Derniere;

        /// <summary>Niveau 1 à 5 d'une clé « p11.niv.n », « p11.rel.n » ou « p11.hum.n ».</summary>
        static int Niv(string cle) => cle[cle.Length - 1] - '0';

        /* ---------- petits morceaux ---------- */

        /// <summary>Portrait du caractère (archétype) : étiquette, la description en bulle d'info.</summary>
        public static Label Archetype(VisualElement parent, Caractere c)
        {
            var l = L(parent, T("p11.arch." + c.Archetype), "tag", "vs-arch-t");
            l.tooltip = T("p11.arch." + c.Archetype + ".d");
            return l;
        }

        /// <summary>Cinq crans (sans chiffre) : niveau d'une facette ou de la relation.</summary>
        static VisualElement Crans(VisualElement parent, int n, string classe = null)
        {
            // jury 5 : cinq traits de 12 × 4 px illisibles : une barre continue de 6 px, remplie à n/5, avec des repères discrets
            var e = El(parent, "vs-crans", "eb-crans"); if (classe != null) e.AddToClassList(classe);
            var i0 = El(e, "eb-crans-i"); i0.style.width = Length.Percent(Mathf.Clamp(n, 0, 5) * 20f);
            for (int i = 1; i < 5; i++) { var r = El(e, "eb-crans-r"); r.style.left = Length.Percent(i * 20f); }
            return e;
        }

        /// <summary>Texte d'une promesse : « Titulaire au moins 3 semaines sur 4 » et son suivi.</summary>
        public static string PromTexte(Promesse pr) => T("p11.prom." + pr.Type, ("s", pr.Seuil), ("n", pr.Duree));
        public static string PromSuivi(Promesse pr) => T("p11.prom.suivi", ("t", pr.Tenues), ("v", pr.Vues), ("r", Math.Max(0, pr.Duree - pr.Vues)));

        /// <summary>Promesses en cours envers un joueur qui n'est pas titulaire cette semaine (avertissement du Garage et du Bureau).</summary>
        public static List<(Joueur p, Promesse pr)> PromessesEnDanger(Carriere C, Equipe u)
        {
            var l = new List<(Joueur, Promesse)>();
            if (C.S.Vest == null) return l;
            foreach (var pr in C.S.Vest.Prom.Where(x => x.Etat == "cours"))
            {
                var p = C.Pl(pr.Pid);
                if (p != null && p.Team == C.S.User && !u.Starters.Contains(p.Id)) l.Add((p, pr));
            }
            return l;
        }

        /// <summary>Apparition courte (200 ms) avec un délai, rien si les animations sont réduites.</summary>
        internal static void Apparaitre(VisualElement e, long delai)
        {
            e.AddToClassList("vs-anim");
            if (FondArene.Reduit) { e.AddToClassList("vu"); return; }
            e.schedule.Execute(() => e.AddToClassList("vu")).StartingIn(delai);
        }

        /// <summary>Badges d'un de nos joueurs : rancune, gratitude, veut partir, promesse en cours (couleur + mot).</summary>
        public static VisualElement Badges(VisualElement parent, Carriere C, Joueur p)
        {
            var r = C.Rel(p.Id); var b = El(parent, "ligne", "vs-badges");
            if (r.Rancune > 0) L(b, T("p11.rancune"), "tag", "etat-bad");
            if (r.Gratitude > 0) L(b, T("p11.gratitude"), "tag", "etat-good");
            if (C.VeutPartir(p.Id)) L(b, T("p11.veut_partir"), "tag", "etat-warn");
            if (C.PromesseDe(p.Id) is Promesse pr) { var t = L(b, T("u.p11.promis"), "tag", "vs-prom-p"); t.tooltip = PromTexte(pr) + " · " + PromSuivi(pr); }
            return b;
        }

        /* ---------- fiche joueur : bloc « Caractère » ---------- */

        /// <summary>Bloc « Caractère » de la fiche : portrait, mots-clés, facettes en mots ; pour nos joueurs, humeur, relation, forme, promesse, souvenirs.</summary>
        public static void BlocFiche(VisualElement corps, Carriere C, Joueur p, bool mine, double know)
        {
            var c = El(corps, "carte", "fi-car");
            var h = El(c, "ligne"); h.style.marginBottom = 10;
            L(h, T("p11.caractere").ToUpperInvariant(), "t-surtitre"); // jury 6 : surtitre unique (capitales, gris)
            Sp(h);
            if (mine) Eb.Fixe(B(h, T("p11.convoquer"), () => Convoquer(p.Id, () => FicheJoueur.Ouvrir(p.Id)), "btn", "s", "vs-convoquer"));
            if (!mine && know < 40) { L(c, T("u.p11.inconnu"), "mute", "petit"); return; }
            var k = Personnalites.De(p);
            var g = El(c, "ligne-haut");
            var gauche = El(g, "col", "fi-moitie");
            var a = El(gauche, "ligne"); a.style.flexWrap = Wrap.Wrap;
            L(a, T("p11.arch." + k.Archetype), "vs-arch");
            // jury 10 : les mots-clés (« Fidèle », « Modeste ») passaient sous le pli après la citation : ils suivent le titre
            var tg = El(gauche, "ligne", "vs-tags", "eb-fi-tags");
            foreach (var t in k.Tags) { var e = L(tg, T("p11.tag." + t), "tag"); e.tooltip = T("p11.tag." + t + ".d"); }
            L(gauche, "« " + T("p11.arch." + k.Archetype + ".d") + " »", "vs-citation");
            foreach (var (nom, niveau) in Personnalites.Facettes(k))
            {
                var l = El(gauche, "ligne", "vs-fac");
                L(l, T(nom), "vs-fac-n");
                Crans(l, Niv(niveau));
                L(l, T(niveau), "vs-fac-v");
            }
            if (!mine) return;

            var droite = El(g, "col", "fi-moitie");
            var r = C.Rel(p.Id);
            Ligne(droite, T("p11.humeur"), T(Personnalites.HumeurCle(p.Mor)), new Humeur(p.Mor, 22));
            var rl = Ligne(droite, T("p11.relation"), T(Personnalites.RelationCle(r.Conf)), null);
            Crans(rl, Niv(Personnalites.RelationCle(r.Conf)), "vs-crans-rel").SendToBack();
            Ligne(droite, T("u.p11.forme"), Eb.FormeTexte(C, p), null); // jury 7 : « pas encore de match » avant le premier match
            Badges(droite, C, p).style.marginTop = 6;
            if (C.PromesseDe(p.Id) is Promesse pr)
            {
                var pe = El(droite, "vs-prom");
                L(pe, T("p11.promesses").ToUpperInvariant(), "t-surtitre");
                L(pe, PromTexte(pr), "gras", "petit");
                L(pe, PromSuivi(pr), "tiny");
            }
            L(droite, T("p11.souvenirs").ToUpperInvariant(), "t-surtitre").style.marginTop = 12;
            if (r.Souv.Count == 0) L(droite, T("u.p11.souv.aucun"), "tiny", "mute");
            foreach (var s in r.Souv)
            {
                var l = El(droite, "ligne", "vs-souv");
                El(l, "vs-point", "ton-" + s.Ton);
                L(l, Langue.Existe("p11.souv." + s.Sujet) ? T("p11.souv." + s.Sujet) : s.Sujet, "petit").style.flexGrow = 1;
                L(l, T("msg.date", ("s", s.S), ("n", s.W + 1)), "tiny");
            }
        }

        static VisualElement Ligne(VisualElement parent, string nom, string valeur, VisualElement icone)
        {
            var l = El(parent, "ligne", "vs-kv");
            L(l, nom, "vs-kv-n");
            var v = El(l, "ligne"); v.style.flexGrow = 1; v.style.justifyContent = Justify.FlexEnd;
            if (icone != null) { icone.style.marginRight = 8; v.Add(icone); }
            L(v, valeur, "gras", "petit");
            return v;
        }

        /* ---------- fenêtre de convocation ---------- */

        /// <summary>Convoque un de nos joueurs : sujets possibles (grisés avec la raison), puis sa réponse en bulle. <paramref name="retour"/> : bouton « Retour à la fiche ».</summary>
        public static void Convoquer(string pid, Action retour = null)
        {
            var j = Jeu.I; var C = j.C; var p = C.Pl(pid); var u = C.U();
            if (p == null || u == null || p.Team != C.S.User) { Fenetre.Fermer(); return; }
            var box = Fenetre.Ouvrir(() => Convoquer(pid, retour), "fen-conv");
            Fenetre.Tete(box, T("u.p11.conv.titre", ("j", p.Nom)));
            var sv = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            sv.AddToClassList("vs-conv-sv"); box.Add(sv);

            // qui est en face : visage, portrait, humeur, relation
            var k = Personnalites.De(p); var r = C.Rel(pid);
            var h = El(sv, "ligne", "vs-conv-h");
            h.Add(new Portrait(p.Nom, u.Col[0], u.Col[1], 84, p.Id, true));
            var hc = El(h, "col"); hc.style.marginLeft = 16; hc.style.flexGrow = 1; hc.style.flexShrink = 1;
            var a = El(hc, "ligne"); a.style.flexWrap = Wrap.Wrap;
            Archetype(a, k);
            L(a, Regie.Role(u.RoleDe(pid) ?? p.Role), "tag", "r-" + (u.RoleDe(pid) ?? p.Role)).style.marginLeft = 6;
            var e = El(hc, "ligne", "vs-etat");
            e.Add(new Humeur(p.Mor, 20));
            L(e, T(Personnalites.HumeurCle(p.Mor)), "petit").style.marginLeft = 6;
            L(e, "·", "mute").style.marginLeft = 8;
            L(e, T("u.p11.etiq", ("l", T("p11.relation")), ("v", T(Personnalites.RelationCle(r.Conf)))), "petit").style.marginLeft = 8;
            Badges(hc, C, p).style.marginTop = 4;

            // la réponse qu'il vient de donner
            Button focus = null;
            if (Derniere != null && Derniere.Pid == pid)
            {
                Reaction(sv, C, Derniere);
                var ac = El(sv, "ligne", "vs-conv-ac");
                if (retour != null) focus = B(ac, "← " + T("u.p11.conv.fiche"), () => { Derniere = null; retour(); }, "btn", "g", "s");
                var f = B(ac, T("fen.fermer"), () => { Derniere = null; Fenetre.Fermer(); }, "btn", "s");
                if (retour != null) f.style.marginLeft = 8;
                focus = focus ?? f;
                // après une réponse : seulement la réplique, les effets et les boutons (les sujets, tous bloqués 2 semaines, n'ont plus rien à dire)
                if (Derniere.Ok) { var fr = focus; box.schedule.Execute(() => fr.Focus()).StartingIn(90); return; }
            }

            // sujets
            var sujets = C.Sujets(pid);
            L(sv, T("u.p11.conv.sujets").ToUpperInvariant(), "t-surtitre").style.marginTop = 16;
            var tous = sujets.All(x => !x.Ok) && sujets.Select(x => x.Pourquoi).Distinct().Count() == 1 ? sujets[0].Pourquoi : null;
            if (tous != null) L(sv, T(tous), "tag", "etat-warn", "vs-bloque");
            var g = El(sv, "vs-sujets");
            foreach (var s in sujets)
            {
                var sj = s.Sujet;
                var b = B(g, "", () => Parler(pid, sj, retour), "vs-sujet");
                L(b, T("p11.sujet." + sj), "gras");
                L(b, T("p11.sujet." + sj + ".d"), "tiny", "vs-sujet-d");
                if (!s.Ok)
                {
                    Eb.Off(b, T(s.Pourquoi));
                    if (tous == null) L(b, T(s.Pourquoi), "tiny", "warn", "vs-sujet-d");
                }
                else if (focus == null) focus = b;
            }
            L(sv, T("u.p11.conv.aide"), "tiny", "mute").style.marginTop = 12;
            var fo = focus;
            if (fo != null) box.schedule.Execute(() => fo.Focus()).StartingIn(90);
        }

        static void Parler(string pid, string sujet, Action retour)
        {
            var j = Jeu.I; var C = j.C;
            Derniere = C.Convoquer(pid, sujet);
            j.Sauver();
            // l'écran du dessous montre le moral à jour, puis la fenêtre revient avec la réponse
            j.Afficher(j.Courant, false);
            Convoquer(pid, retour);
        }

        /* ---------- réaction du joueur (convocation, message, Bureau) ---------- */

        /// <summary>Bulle de dialogue du joueur (son visage, sa phrase colorée par le ton) et les effets en pastilles qui apparaissent l'une après l'autre.</summary>
        public static VisualElement Reaction(VisualElement parent, Carriere C, Reponse rep)
        {
            var z = El(parent, "ligne-haut", "vs-rep", "ton-" + (rep.Ok ? rep.Ton ?? "neu" : "neu"));
            if (!rep.Ok) { L(z, T(rep.Cle), "petit", "warn"); return z; }
            var p = C.Pl(rep.Pid); var u = C.U();
            string c0 = u?.Col[0] ?? "#3b4659", c1 = u?.Col[1] ?? "#8e9bb1";
            var po = new Portrait(p?.Nom, c0, c1, 64, rep.Pid); z.Add(po);
            var col = El(z, "col", "vs-rep-c");
            var hd = El(col, "ligne");
            L(hd, p?.Nom ?? "", "gras", "petit");
            L(hd, T("u.p11.ton." + rep.Ton), "tag", "vs-ton").style.marginLeft = 8;
            var bulle = El(col, "vs-bulle");
            L(bulle, T(rep.Cle), "vs-bulle-t");
            Apparaitre(bulle, 40);
            var ef = El(col, "ligne", "vs-effets");
            int n = 0;
            void Eff(string texte, string cls) { var e = L(ef, texte, "vs-eff", cls); Apparaitre(e, 220 + 60 * n++); }
            if (rep.DMor > 0) Eff("▲ " + T("p11.eff.mor.plus"), "plus"); else if (rep.DMor < 0) Eff("▼ " + T("p11.eff.mor.moins"), "moins");
            if (rep.DConf > 0) Eff("▲ " + T("p11.eff.conf.plus"), "plus"); else if (rep.DConf < 0) Eff("▼ " + T("p11.eff.conf.moins"), "moins");
            if (rep.DMor == 0 && rep.DConf == 0) Eff(T("p11.eff.rien"), "neutre");
            if (rep.Promesse != null) Eff(T("u.p11.promis") + " · " + PromTexte(rep.Promesse), "neutre");
            if (rep.Depart) Eff(T("p11.eff.depart"), "moins");
            if (rep.Note != null) L(col, T(rep.Note), "tiny", "mute").style.marginTop = 6;
            return z;
        }

        /// <summary>Petite fenêtre avec la réaction (réponse à un message depuis le Bureau).</summary>
        public static void FenetreReponse(Carriere C, Reponse rep)
        {
            var box = Fenetre.Ouvrir(null, "fen-rep");
            var p = C.Pl(rep.Pid);
            Fenetre.Tete(box, T("u.p11.rep.titre", ("j", p?.Nom ?? "")));
            Reaction(box, C, rep);
            if (p != null && p.Team == C.S.User)
            {
                var ac = El(box, "ligne", "vs-conv-ac");
                B(ac, T("gar.fiche"), () => FicheJoueur.Ouvrir(p.Id), "btn", "g", "s");
            }
        }

        /* ---------- messages « vest » : réponses ---------- */

        /// <summary>Message de vestiaire qui attend une réponse.</summary>
        public static bool Attend(Message m) => m?.Act != null && m.Act.Type == "vest" && m.Act.Done != true && Carriere.ChoixMessage(m).Length > 0;

        /// <summary>Boutons de réponse d'un message de vestiaire (titre et conséquence de chaque choix).</summary>
        public static void Choix(VisualElement parent, Message m, Action<Reponse> apres, bool compact = false)
        {
            var j = Jeu.I; var C = j.C;
            var g = El(parent, compact ? "vs-choix-l" : "vs-choix");
            foreach (var ch in Carriere.ChoixMessage(m))
            {
                var cc = ch;
                Action rep = () => { var r = C.RepondreVestiaire(m.Id, cc); j.Sauver(); apres(r); };
                if (compact) B(g, T("p11.sujet." + ch), rep, "btn", "s", "vs-choix-b");
                else
                {
                    var b = B(g, "", rep, "vs-sujet", "vs-choix-b");
                    L(b, T("p11.sujet." + ch), "gras");
                    L(b, T("p11.sujet." + ch + ".d"), "tiny", "vs-sujet-d");
                }
            }
        }

        /* ---------- Bureau : encart « Vestiaire » ---------- */

        /// <summary>Humeur générale, promesses en cours (et celles en danger), joueurs qui veulent partir. Une ligne mène à la fiche du joueur.</summary>
        public static void Encart(VisualElement col, Carriere C, Equipe u)
        {
            var ro = u.Roster.Select(C.Pl).Where(p => p != null).ToList();
            var c = El(col, "carte", "vs-encart"); c.style.marginTop = 16;
            var t = Regie.Titre(c, T("u.p11.vestiaire"));
            double moy = ro.Count > 0 ? ro.Average(p => p.Mor) : 50;
            t.Add(new Humeur(moy, 22));
            L(t, T(Personnalites.HumeurCle(moy)), "petit").style.marginLeft = 6;
            var prom = C.S.Vest?.Prom.Where(x => x.Etat == "cours" && C.Pl(x.Pid)?.Team == C.S.User).ToList() ?? new List<Promesse>();
            var partir = ro.Where(p => C.VeutPartir(p.Id)).ToList();
            if (prom.Count == 0 && partir.Count == 0) { L(c, T("u.p11.calme"), "mute", "petit"); return; }
            foreach (var pr in prom)
            {
                var p = C.Pl(pr.Pid); bool danger = !u.Starters.Contains(p.Id);
                var l = Rang(c, u, p);
                var tx = El(l, "col"); tx.style.flexGrow = 1; tx.style.flexShrink = 1; tx.style.marginLeft = 10;
                L(tx, p.Nom, "gras", "petit");
                L(tx, PromTexte(pr) + " · " + PromSuivi(pr), "tiny", "vs-txt");
                Eb.Fixe(L(l, danger ? T("u.p11.pastit") : T("u.p11.promis"), "tag", danger ? "etat-warn" : "vs-prom-p"));
            }
            foreach (var p in partir)
            {
                var l = Rang(c, u, p);
                var tx = El(l, "col"); tx.style.flexGrow = 1; tx.style.flexShrink = 1; tx.style.minWidth = 0; tx.style.marginLeft = 10;
                L(tx, p.Nom, "gras", "petit");
                L(tx, T(Personnalites.RelationCle(C.Rel(p.Id).Conf)), "tiny");
                Eb.Fixe(L(l, T("p11.veut_partir"), "tag", "etat-bad"));
            }
        }

        static Button Rang(VisualElement c, Equipe u, Joueur p)
        {
            var id = p.Id;
            var l = B(c, "", () => FicheJoueur.Ouvrir(id), "vs-l");
            l.Add(new Portrait(p.Nom, u.Col[0], u.Col[1], 34, p.Id));
            return l;
        }
    }
}
