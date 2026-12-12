using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>Logo d'un média inventé (P12) : pastille aux couleurs du média (classes USS pr-logo.m-&lt;clé&gt;) et monogramme.</summary>
    public sealed class LogoMedia : VisualElement
    {
        /// <param name="rond">Rond comme les avatars du fil Flux (sinon carré arrondi, comme sur un mur de logos).</param>
        public LogoMedia(string media, float taille, bool rond = false)
        {
            AddToClassList("pr-logo"); AddToClassList("m-" + (media ?? "x"));
            style.width = taille; style.height = taille; style.flexShrink = 0;
            float r = rond ? taille / 2 : Mathf.Max(4, taille * .22f);
            style.borderTopLeftRadius = r; style.borderTopRightRadius = r; style.borderBottomLeftRadius = r; style.borderBottomRightRadius = r;
            var l = new Label(Monogramme(Carriere.MediaNom(media))) { pickingMode = PickingMode.Ignore };
            l.AddToClassList("pr-logo-t"); l.style.fontSize = Mathf.Max(9, taille * .38f); Add(l);
            pickingMode = PickingMode.Ignore;
            tooltip = Carriere.MediaNom(media);
            // jury 12 (n° 65) : plus d'initiales sur aplat, un emblème maison par média (formes simples inventées, dessinées), à la
            // couleur que prenait le monogramme ; le monogramme reste pour un média inconnu
            if (Embleme(null, media, Color.clear, Rect.zero))
            {
                l.style.visibility = Visibility.Hidden;
                generateVisualContent += mgc => Embleme(mgc.painter2D, media, l.resolvedStyle.color, contentRect);
            }
        }

        /// <summary>
        /// Emblème inventé d'un média (aucune marque réelle) : Kickoff Daily ballon lancé, Le Cercle Turbo anneau et cœur, Boost Hebdo
        /// double chevron, Overtime Report horloge, Plein Boost éclair, Aerial Weekly aile delta, Midfield Pulse terrain, Tribune Nitro
        /// gradins. Renvoie faux pour un média sans emblème (et ne dessine rien avec un peintre nul).
        /// </summary>
        static bool Embleme(Painter2D p, string media, Color c, Rect r)
        {
            switch (media) { case "kickoff": case "cercle": case "boosthebdo": case "overtime": case "pleinboost": case "aerial": case "midfield": case "tribune": break; default: return false; }
            if (p == null || r.width < 4) return true;
            float u = Mathf.Min(r.width, r.height) * .3f;
            var o = r.center;
            Vector2 P(float x, float y) => o + new Vector2(x, y) * u;
            p.fillColor = c; p.strokeColor = c; p.lineWidth = Mathf.Max(1.5f, u * .2f); p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round;
            void Rond(float x, float y, float rr) { p.BeginPath(); p.Arc(P(x, y), rr * u, Angle.Degrees(0), Angle.Degrees(360)); p.ClosePath(); p.Fill(); }
            void Anneau(float rr) { p.BeginPath(); p.Arc(o, rr * u, Angle.Degrees(0), Angle.Degrees(360)); p.ClosePath(); p.Stroke(); }
            void Trait(params float[] xy) { p.BeginPath(); p.MoveTo(P(xy[0], xy[1])); for (int i = 2; i + 1 < xy.Length; i += 2) p.LineTo(P(xy[i], xy[i + 1])); p.Stroke(); }
            void Forme(params float[] xy) { p.BeginPath(); p.MoveTo(P(xy[0], xy[1])); for (int i = 2; i + 1 < xy.Length; i += 2) p.LineTo(P(xy[i], xy[i + 1])); p.ClosePath(); p.Fill(); }
            switch (media)
            {
                case "kickoff": Rond(.3f, 0, .6f); Trait(-1, -.35f, -.45f, -.35f); Trait(-1.1f, .05f, -.4f, .05f); Trait(-.9f, .45f, -.45f, .45f); break;
                case "cercle": Anneau(.9f); Rond(0, 0, .35f); break;
                case "boosthebdo": p.lineWidth = Mathf.Max(2f, u * .26f); Trait(-.7f, .1f, 0, -.55f, .7f, .1f); Trait(-.7f, .75f, 0, .1f, .7f, .75f); break;
                case "overtime": Anneau(.9f); Trait(0, -.55f, 0, 0, .4f, .25f); break;
                case "pleinboost": Forme(.25f, -1, -.55f, .15f, -.05f, .15f, -.25f, 1, .55f, -.2f, .05f, -.2f); break;
                case "aerial": Forme(0, -.95f, .9f, .7f, 0, .35f, -.9f, .7f); break;
                case "midfield":
                    p.lineWidth = Mathf.Max(1.5f, u * .15f);
                    p.BeginPath(); p.MoveTo(P(-1, -.65f)); p.LineTo(P(1, -.65f)); p.LineTo(P(1, .65f)); p.LineTo(P(-1, .65f)); p.ClosePath(); p.Stroke();
                    Trait(0, -.65f, 0, .65f); Anneau(.3f); break;
                case "tribune": Forme(-.95f, .8f, -.4f, .8f, -.4f, .2f, -.95f, .2f); Forme(-.28f, .8f, .28f, .8f, .28f, -.3f, -.28f, -.3f); Forme(.4f, .8f, .95f, .8f, .95f, -.8f, .4f, -.8f); break;
            }
            return true;
        }

        /// <summary>« Kickoff Daily » → KD, « Le Cercle Turbo » → CT : initiales des deux premiers mots en majuscule.</summary>
        public static string Monogramme(string nom)
        {
            var m = (nom ?? "?").Split(' ').Where(x => x.Length > 0 && char.IsUpper(x[0]) && x != "Le" && x != "La").Take(2).Select(x => x[0]).ToArray();
            return m.Length > 0 ? new string(m) : "?";
        }

        /// <summary>Clé du média d'après son nom (les posts gardent le nom de l'auteur).</summary>
        public static string CleDe(string nom) { foreach (var m in Carriere.MEDIAS) if (m.nom == nom) return m.cle; return null; }
    }

    /// <summary>Micros de la conférence de presse, dessinés : trois micros qui convergent vers le pupitre, bonnettes aux couleurs du jeu.</summary>
    public sealed class Micros : VisualElement
    {
        public Micros() { pickingMode = PickingMode.Ignore; AddToClassList("pr-micros"); generateVisualContent += Dessiner; }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; if (r.width < 2) return; var p = mgc.painter2D; float w = r.width, h = r.height;
            var cols = new[] { Dessin.Bleu, (Color)new Color32(0xee, 0xf3, 0xfa, 0xff), Dessin.Club };
            for (int i = 0; i < 3; i++)
            {
                float x0 = w * (.18f + .32f * i), ang = (i - 1) * .22f;
                var bas = new Vector2(w * .5f + (i - 1) * w * .06f, h);
                var tete = new Vector2(x0, h * .28f);
                // tige
                p.strokeColor = new Color(.55f, .6f, .7f, .9f); p.lineWidth = 3; p.lineCap = LineCap.Round;
                p.BeginPath(); p.MoveTo(bas); p.LineTo(tete + new Vector2(0, h * .16f)); p.Stroke();
                // bonnette du média (cube) puis grille du micro
                var c = cols[i];
                p.fillColor = Dessin.A(c, .95f);
                p.BeginPath(); p.MoveTo(tete + new Vector2(-9, h * .1f)); p.LineTo(tete + new Vector2(9, h * .1f)); p.LineTo(tete + new Vector2(9, h * .22f)); p.LineTo(tete + new Vector2(-9, h * .22f)); p.ClosePath(); p.Fill();
                p.fillColor = new Color(.13f, .16f, .21f, 1);
                p.BeginPath(); p.Arc(tete, 9, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
                p.strokeColor = new Color(1, 1, 1, .25f); p.lineWidth = 1;
                p.BeginPath(); p.MoveTo(tete + new Vector2(-6, -2 + ang)); p.LineTo(tete + new Vector2(6, -2 - ang)); p.Stroke();
                p.BeginPath(); p.MoveTo(tete + new Vector2(-6, 3)); p.LineTo(tete + new Vector2(6, 3)); p.Stroke();
            }
        }
    }

    /// <summary>
    /// Écrans de la presse (P12, #418, docs/GDD.md § 20) : logos des médias, fenêtre de conférence de presse, article, cartes du Bureau
    /// et réponses aux messages « presse ». Le fil Flux est l'écran <see cref="Flux"/>.
    /// </summary>
    public static class PresseUi
    {
        /// <summary>Texte d'un post, d'un article ou d'une question (Carriere.Rendu) avec l'élision française des épreuves (jury 11, n° 61 :
        /// « champion du Major de printemps », pas « champion de Major de printemps »).</summary>
        internal static string Rendu(string cle, Ordre<string> vals) => Composants.Elision(Carriere.Rendu(cle, vals));

        /* ---------- petits morceaux ---------- */

        /// <summary>Points signés : « +3 », « -1,5 » (virgule en français).</summary>
        public static string Signe(double v)
        {
            string s = Math.Round(Math.Abs(v), 1).ToString("0.#", CultureInfo.InvariantCulture);
            if (Langue.Code == "fr") s = s.Replace('.', ',');
            return (v > 0 ? "+" : v < 0 ? "-" : "") + s;
        }

        /// <summary>1 234 → « 1,2 k » (j'aime, partages).</summary>
        public static string Compte(int n) => n >= 1000 ? (Math.Round(n / 100.0) / 10).ToString("0.#", CultureInfo.InvariantCulture).Replace('.', Langue.Code == "fr" ? ',' : '.') + " k" : n.ToString();

        static (string c0, string c1, string sg) Couleurs(Carriere C, string club)
        {
            var e = club != null ? C.Team(club) : null;
            return e != null ? (e.Col[0], e.Col[1], e.Short) : ("#3b4659", "#8e9bb1", "");
        }

        /// <summary>Écusson d'un club (ou pastille « libre »).</summary>
        public static VisualElement Ecu(Carriere C, string club, float t)
        {
            var (c0, c1, sg) = Couleurs(C, club);
            return new Ecusson(c0, c1, sg, t);
        }

        /// <summary>Apparition courte (200 ms) avec un délai, rien si les animations sont réduites (même règle que le vestiaire).</summary>
        static void Apparaitre(VisualElement e, long delai) => VestiaireUi.Apparaitre(e, delai);

        /// <summary>Focus différé sur un bouton de fenêtre (après celui que Fenetre donne au premier bouton, et après celui de l'écran du dessous).</summary>
        internal static void Focus(VisualElement box, Button b) { if (b != null) box.schedule.Execute(() => b.Focus()).StartingIn(120); }

        /* ---------- fenêtre de conférence de presse ---------- */

        /// <summary>Dernière réponse donnée (affichée avec la relance du journaliste et les effets avant la question suivante).</summary>
        static ReponsePresse derniere; static int derniereQ = -1; static string derniereConf;

        /// <summary>Ouvre la conférence (en attente si confId est null). Une conférence finie se relit (questions et tons choisis).</summary>
        public static void Conference(string confId = null)
        {
            var j = Jeu.I; var C = j.C;
            var c = confId != null ? C.Conference(confId) : C.ConferenceEnAttente();
            if (c == null || C.U() == null) { Fenetre.Fermer(); return; }
            var box = Fenetre.Ouvrir(() => Conference(c.Id), "fen-pr-conf");
            // passe interface 6 (jury 5 : « le bureau reste lisible derrière ») : voile plus dense pour la conférence
            box.parent?.AddToClassList("ea-voile-dense");
            bool montrer = derniere != null && derniereConf == c.Id && derniereQ >= 0 && derniereQ < c.Q.Count;
            int i = c.Q.FindIndex(q => q.Choix == null);

            // tête : média, journaliste, épreuve, adversaire
            var t = El(box, "ligne", "pr-conf-tete");
            t.Add(new LogoMedia(c.Media, 52));
            var tc = El(t, "col", "ea-pr-conf-tc"); tc.style.marginLeft = 14; tc.style.flexGrow = 1; tc.style.flexShrink = 1;
            // passe 16 (jury 15, n° 6) : le surtitre long passait sous la pastille « Face à » : colonne rétrécissable, surtitre sur deux lignes
            // passe 29 (jury 28 : « RIVALITÉ » seul en 2e ligne) : surtitre court, sur une ligne : le contexte seul (la fenêtre est la
            // conférence ; « Conférence de presse » reste en infobulle avec le journaliste)
            L(tc, Contexte(c).ToUpperInvariant(), "b-surtitre", "ea-pr-conf-sur", "ea-pr-conf-sur1");
            L(tc, Regie.Epreuve(c.Event) ?? "", "titre-2");
            // jury 11 (n° 71) : pastilles d'effet coupées par le bas de la fenêtre : « Questions de Jade Fontaine, Plein Boost » répétait le
            // bloc de la question ; en infobulle du titre, la place revient aux cartes de réponse
            tc.tooltip = T("presse.conf.titre") + " · " + T("u.pr.conf.par", ("j", c.Journaliste), ("m", Carriere.MediaNom(c.Media)));
            if (c.Adv != null && C.Team(c.Adv) is Equipe adv)
            {
                var a = El(t, "ligne", "pr-conf-adv");
                L(a, T("u.pr.conf.face"), "tiny");
                a.Add(Ecu(C, adv.Id, 34));
                L(a, adv.Name, "gras", "petit").style.marginLeft = 8;
                if (C.EstRival(adv.Id)) L(a, T("u.pr.rival"), "tag", "etat-bad").style.marginLeft = 8;
            }
            B(t, T("fen.fermer"), Fenetre.Fermer, "btn", "g", "s").style.marginLeft = 12;

            // la salle : mur des médias, micros, flashs discrets
            Salle(box, C, c);

            var sv = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            sv.AddToClassList("pr-conf-sv"); box.Add(sv);

            // progression des questions
            var pr = El(sv, "ligne", "pr-conf-pr");
            for (int n = 0; n < c.Q.Count; n++)
            {
                var pip = El(pr, "cer-pip");
                if (c.Q[n].Choix != null) pip.AddToClassList("fait");
                if (n == (montrer ? derniereQ : i)) pip.AddToClassList("on");
            }
            int k = montrer ? derniereQ : i < 0 ? c.Q.Count - 1 : i;
            L(pr, T("presse.conf.question", ("n", k + 1), ("m", c.Q.Count)), "tiny").style.marginLeft = 8;
            Sp(pr);
            L(pr, T("presse.conf.etat." + c.Etat), "tag", c.Etat == "attente" ? "etat-warn" : c.Etat == "manquee" ? "etat-bad" : "etat-good");

            Button focus = null;
            if (montrer)
            {
                var q = c.Q[derniereQ];
                Question(sv, C, c, q, false);
                Echange(sv, C, c, q, derniere);
                var ac = El(sv, "ligne", "pr-conf-ac");
                Sp(ac);
                if (c.Etat == "attente" && i >= 0)
                    focus = B(ac, T("u.pr.conf.suivante") + "  →", () => { derniere = null; Conference(c.Id); }, "go", "s");
                else
                {
                    var art = ArticleDeConference(C, c);
                    if (art != null) B(ac, T("u.pr.art.lire"), () => { derniere = null; Article(art.Id); }, "btn", "g", "s").style.marginRight = 8;
                    focus = B(ac, T("u.pr.conf.quitter"), () => { derniere = null; Fenetre.Fermer(); }, "go", "s");
                }
            }
            else if (c.Etat == "attente" && i >= 0)
            {
                var q = c.Q[i];
                Question(sv, C, c, q, true);
                // passe 17 (jury 16, n° 2) : effets des réponses coupés par le bas de la fenêtre : l'aide passe à droite du surtitre
                // (une ligne de moins), les pastilles d'effet se rangent en ligne (entières, sans retour dans une pastille)
                var ch = El(sv, "ligne", "ea-pr-choisir");
                L(ch, T("u.pr.conf.choisir").ToUpperInvariant(), "b-surtitre");
                // passe 28 (jury 27 : Conférence à 9,0, « dense, peu de hiérarchie ») : l'aide (effets immédiats, chaque joueur réagit
                // selon son caractère) passe en infobulle du surtitre et des réponses ; la question devient le point focal
                ch.tooltip = T("u.pr.conf.aide");
                var g = El(sv, "pr-reps");
                g.tooltip = T("u.pr.conf.aide");
                foreach (var ton in Carriere.TONS)
                {
                    var b = Choix(g, C, c, i, q, ton);
                    if (focus == null) focus = b;
                }
            }
            else Resume(sv, C, c);
            Focus(box, focus ?? box.Q<Button>());
        }

        /// <summary>
        /// La salle de presse (passe interface 6, jury 5 : plan de 24 logos de 28 px et étiquettes de 9 px qui se croisaient) :
        /// une rangée de 5 médias présents en médaillons de 48 px avec leur nom, le média qui vous interroge en premier et marqué,
        /// et le pupitre aux couleurs du club. Plus de flashs en boucle (rien ne bouge sur un écran de repos).
        /// </summary>
        static void Salle(VisualElement box, Carriere C, ConferencePresse c)
        {
            var s = El(box, "pr-salle", "ea-pr-salle");
            var u = C.U();
            int m0 = Math.Max(0, Array.FindIndex(Carriere.MEDIAS, m => m.cle == c.Media));
            var rang = El(s, "ligne", "ea-pr-rang");
            for (int n = 0; n < Math.Min(5, Carriere.MEDIAS.Length); n++)
            {
                var md = Carriere.MEDIAS[(m0 + n) % Carriere.MEDIAS.Length];
                // passe 17 (jury 16, n° 2) : médaillon et nom côte à côte (la salle perd ~45 px, les effets des réponses tiennent)
                var e = El(rang, "ligne", "ea-pr-media"); if (n == 0) e.AddToClassList("ea-pr-pose");
                e.Add(new LogoMedia(md.cle, 36));
                var ec = El(e, "col", "ea-pr-media-c");
                Composants.Ellipse(L(ec, Carriere.MediaNom(md.cle), "t-legende"));
                if (n == 0) L(ec, T("u.ea.pr.pose"), "t-etiq", "ea-pr-pose-t");
            }
            var pup = El(s, "ligne", "ea-pr-pupitre");
            pup.Add(Ecu(C, u.Id, 28));
            L(pup, T("u.pr.conf.micro", ("c", u.Name)).ToUpperInvariant(), "t-surtitre").style.marginLeft = 10;
        }

        /// <summary>La question du journaliste en bulle (et le joueur visé, s'il y en a un).</summary>
        static void Question(VisualElement parent, Carriere C, ConferencePresse c, QuestionPresse q, bool anim)
        {
            var z = El(parent, "ligne-haut", "pr-q");
            z.Add(new Portrait(c.Journaliste, "#3b4659", "#8e9bb1", 56, "presse:" + c.Journaliste) /* jury 6 : un portrait dessiné, plus les initiales « Ja » */);
            var col = El(z, "col", "pr-q-c");
            var hd = El(col, "ligne");
            L(hd, c.Journaliste, "gras", "petit");
            L(hd, Carriere.MediaNom(c.Media), "tiny").style.marginLeft = 8;
            var bulle = El(col, "pr-bulle", "pr-bulle-j");
            L(bulle, PresseUi.Rendu(q.Cle, q.Vals), "pr-bulle-t");
            if (anim) { bulle.AddToClassList("ea-pr-q-focal"); Apparaitre(bulle, 60); } // passe 28 : la question en cours, point focal
            var p = q.Pid != null ? C.Pl(q.Pid) : null; var u = C.U();
            if (p != null)
            {
                var v = El(col, "ligne", "pr-q-vise");
                v.Add(new Portrait(p.Nom, u.Col[0], u.Col[1], 30, p.Id));
                L(v, T("u.pr.conf.vise", ("j", p.Nom)), "petit").style.marginLeft = 8;
                v.Add(new Humeur(p.Mor, 18) { style = { marginLeft = 8 } });
                VestiaireUi.Archetype(v, Personnalites.De(p)).style.marginLeft = 8;
            }
        }

        /// <summary>Risque d'un ton pour ce sujet, de 1 (faible) à 3 (élevé) : ce qui peut se retourner contre vous.</summary>
        public static int Risque(string sujet, string ton, bool cible)
        {
            if (!Carriere.EFFETS_PRESSE.TryGetValue(sujet + "." + ton, out var e)) return 1;
            int r = 0;
            if (e.fans < 0) r++; if (e.proprio < 0) r++; if (e.eq < 0) r++; if (e.rel < 0) r++;
            if (e.motiv >= 4) r++; if (e.riv >= 8) r++; if (e.place == 1) r++;
            if (cible && ton == "piquant") r += 2;
            return r >= 3 ? 3 : r >= 1 ? 2 : 1;
        }

        /// <summary>Un bouton de réponse : ton, risque, ce qu'il provoque d'habitude (bulle) et un aperçu des effets.</summary>
        static Button Choix(VisualElement g, Carriere C, ConferencePresse c, int i, QuestionPresse q, string ton)
        {
            var b = B(g, "", () => Repondre(c.Id, i, ton), "pr-rep", "t-" + ton);
            var h = El(b, "ligne");
            L(h, T("presse.ton." + ton), "pr-rep-ton");
            Sp(h);
            int rq = Risque(q.Sujet, ton, q.Pid != null);
            L(h, T("u.pr.risque." + rq), "tag", rq == 3 ? "etat-bad" : rq == 2 ? "etat-warn" : "etat-good");
            var bulle = El(b, "pr-rep-bulle");
            L(bulle, T("presse.ton." + ton + ".d"), "tiny", "pr-rep-d");
            // jury 7 (n° 107 et 108) : une pastille d'effet par ligne, 8 px d'écart, jamais collées ni coupées ; toutes les cartes
            // réservent autant de lignes que la plus chargée : les blocs de texte ont la même hauteur, sans vide sous le plus court
            var ap = El(b, "col", "pr-apercu", "ea-pr-apercu");
            // passe 29 (jury 28, « pastilles d'effet sur une rangée pour les trois réponses ») : UNE rangée par réponse, à la même
            // hauteur dans les trois cartes : les effets chiffrés en pastille courte (pictogramme + valeur, le nom en infobulle), les
            // effets de récit (promesse, rivalité, adversaire piqué) en une pastille neutre, la liste complète en infobulle
            ap.AddToClassList("ea-pr-rangee");
            var mes = Effets(c, q, ton);
            if (Carriere.EFFETS_PRESSE.TryGetValue(q.Sujet + "." + ton, out var e))
            {
                void Chiffre(string ic, string nom, double v)
                {
                    if (v == 0) return;
                    var pu = El(ap, "ligne", "pr-puce", "ea-pr-puce", "ea-pr-puce-c", v > 0 ? "plus" : "moins");
                    pu.tooltip = nom + " " + Signe(v);
                    var i = new Icone(ic, 16) { pickingMode = PickingMode.Ignore }; i.AddToClassList("ea-pr-puce-i"); pu.Add(i);
                    L(pu, Signe(v), "ea-pr-puce-v").pickingMode = PickingMode.Ignore;
                }
                Chiffre("jaime", T("u.pr.eff.fans"), e.fans);
                Chiffre("fin", T("u.pr.eff.proprio"), e.proprio);
                Chiffre("squad", T("u.pr.eff.groupe"), e.eq);
                var recit = new List<string>();
                if (e.place > 0) recit.Add(T("u.pr.eff.promesse." + e.place));
                if (c.Adv != null && e.riv > 0) recit.Add(T("u.pr.eff.riv"));
                if (c.Adv != null && e.motiv > 0) recit.Add(T("u.pr.eff.motiv"));
                if (recit.Count > 0)
                {
                    string court = e.place > 0 ? T("u.pr.eff.court.promesse." + e.place) : c.Adv != null && e.riv > 0 ? T("u.pr.eff.court.riv") : T("u.pr.eff.court.motiv");
                    L(ap, court, "pr-puce", "ea-pr-puce", "neutre").tooltip = string.Join(" · ", recit);
                }
            }
            if (mes.Count == 0) L(ap, T("u.pr.eff.calme"), "pr-puce", "ea-pr-puce", "neutre");
            // jury 10 (n° 51) : le 3e effet de « Piquant » passait sous le pli : effets en ligne (retour à la ligne permis) ; les cartes
            // de la rangée s'étirent à la même hauteur, la bulle prend le reste (plus de lignes cachées réservées)
            return b;
        }

        /// <summary>Aperçu des effets d'un ton (texte de la pastille, classe plus / moins / neutre).</summary>
        static List<(string texte, string cls)> Effets(ConferencePresse c, QuestionPresse q, string ton)
        {
            var l = new List<(string, string)>();
            if (!Carriere.EFFETS_PRESSE.TryGetValue(q.Sujet + "." + ton, out var e)) return l;
            void Puce(string texte, double v) { if (v != 0) l.Add(((v > 0 ? "▲ " : "▼ ") + texte + " " + Signe(v), v > 0 ? "plus" : "moins")); }
            Puce(T("u.pr.eff.fans"), e.fans);
            Puce(T("u.pr.eff.proprio"), e.proprio);
            Puce(T("u.pr.eff.groupe"), e.eq);
            if (c.Adv != null && e.motiv > 0) l.Add((T("u.pr.eff.motiv"), "moins"));
            if (c.Adv != null && e.riv > 0) l.Add((T("u.pr.eff.riv"), "neutre"));
            if (e.place > 0) l.Add((T("u.pr.eff.promesse." + e.place), "neutre"));
            return l;
        }

        /// <summary>Répond à la question i sur ce ton, puis rouvre la fenêtre avec la relance et les effets (aussi pour les captures).</summary>
        public static void Repondre(string confId, int i, string ton)
        {
            var j = Jeu.I; var C = j.C;
            var r = C.RepondreConference(confId, i, ton);
            if (!r.Ok) { j.Toast(T(r.Raison)); return; }
            derniere = r; derniereQ = i; derniereConf = confId;
            j.Sauver();
            // l'écran du dessous montre le moral et les fans à jour, puis la fenêtre revient avec la relance et les effets
            j.Afficher(j.Courant, false);
            Conference(confId);
        }

        /// <summary>Votre réponse, la relance du journaliste, puis les effets en pastilles qui apparaissent l'une après l'autre.</summary>
        static void Echange(VisualElement parent, Carriere C, ConferencePresse c, QuestionPresse q, ReponsePresse r)
        {
            var u = C.U();
            var v = El(parent, "ligne-haut", "pr-vous", "t-" + r.Ton);
            var vc = El(v, "col", "pr-vous-c");
            var vh = El(vc, "ligne"); vh.style.justifyContent = Justify.FlexEnd;
            L(vh, T("presse.ton." + r.Ton), "tag", "pr-ton-tag");
            L(vh, C.S.Man ?? T("u.pr.vous"), "gras", "petit").style.marginLeft = 8;
            var bv = El(vc, "pr-bulle", "pr-bulle-v");
            L(bv, PresseUi.Rendu(r.Cle, q.Vals), "pr-bulle-t");
            Apparaitre(bv, 40);
            v.Add(new Ecusson(u.Col[0], u.Col[1], u.Short, 48) { style = { marginLeft = 12 } });

            var jz = El(parent, "ligne-haut", "pr-q");
            jz.style.marginTop = 14;   // la relance ne colle plus à votre réponse
            jz.Add(new Portrait(c.Journaliste, "#3b4659", "#8e9bb1", 44, "presse:" + c.Journaliste));
            var jc = El(jz, "col", "pr-q-c");
            var bj = El(jc, "pr-bulle", "pr-bulle-j", "pr-relance");
            L(bj, PresseUi.Rendu(r.Reaction, q.Vals), "pr-bulle-t");
            Apparaitre(bj, 200);

            L(parent, T("u.pr.conf.effets").ToUpperInvariant(), "b-surtitre").style.marginTop = 14;
            var ef = El(parent, "ligne", "pr-effets");
            int n = 0;
            void Eff(VisualElement e) { Apparaitre(e, 320 + 60 * n++); }
            foreach (var pid in r.Moral.Cles)
            {
                var p = C.Pl(pid); if (p == null) continue; double d = r.Moral[pid];
                var e = El(ef, "ligne", "pr-eff", d > 0 ? "plus" : "moins");
                e.Add(new Portrait(p.Nom, u.Col[0], u.Col[1], 24, p.Id));
                L(e, (d > 0 ? "▲ " : "▼ ") + T("presse.eff.moral", ("j", p.Nom), ("v", Signe(d))), "pr-eff-t");
                Eff(e);
            }
            // la flèche suit le sens de la valeur ; la couleur dit si c'est bon pour vous (ton), par défaut le même sens
            void Txt(string texte, double d, string ton = null) { var e = L(ef, (d > 0 ? "▲ " : d < 0 ? "▼ " : "") + texte, "pr-eff", "pr-eff-t", ton ?? (d > 0 ? "plus" : d < 0 ? "moins" : "neutre")); Eff(e); }
            if (r.Fans != 0) Txt(T("presse.eff.fans", ("v", Signe(r.Fans))), r.Fans);
            if (r.Proprio != 0) Txt(T("presse.eff.proprio", ("v", Signe(r.Proprio))), r.Proprio);
            var adv = C.Team(c.Adv);
            // rivalité qui monte : flèche vers le haut, couleur neutre (ni bonne ni mauvaise) ; adversaire piqué au vif : sa motivation monte, mauvais pour vous
            if (adv != null && r.Rivalite != 0) Txt(T("presse.eff.rivalite", ("a", adv.Name), ("v", Signe(r.Rivalite))), r.Rivalite, "neutre");
            if (adv != null && r.Motivation > 0) Txt(T("presse.eff.motivation", ("a", adv.Name)), 1, "moins");
            if (n == 0) Txt(T("p11.eff.rien"), 0);
            if (r.Finie) L(parent, T("u.pr.conf.finie"), "petit", "mute").style.marginTop = 10;
        }

        /// <summary>Conférence finie ou manquée, relue depuis un message : chaque question et le ton choisi.</summary>
        static void Resume(VisualElement parent, Carriere C, ConferencePresse c)
        {
            if (c.Etat == "manquee") { L(parent, T("u.pr.conf.manquee"), "petit", "warn").style.marginTop = 12; return; }
            foreach (var q in c.Q)
            {
                var l = El(parent, "ligne-haut", "pr-res");
                var col = El(l, "col"); col.style.flexGrow = 1; col.style.flexShrink = 1;
                L(col, PresseUi.Rendu(q.Cle, q.Vals), "petit", "pr-txt");
                if (q.Reponse != null) L(col, "« " + PresseUi.Rendu(q.Reponse, q.Vals).Trim('«', '»', ' ', '"') + " »", "tiny", "pr-txt");
                L(l, q.Choix != null ? T("presse.ton." + q.Choix) : T("u.pr.conf.sansrep"), "tag", "pr-ton-tag", "t-" + (q.Choix ?? "x")).style.marginLeft = 10;
            }
            var art = ArticleDeConference(C, c);
            if (art != null)
            {
                var ac = El(parent, "ligne", "pr-conf-ac"); Sp(ac);
                B(ac, T("u.pr.art.lire"), () => Article(art.Id), "btn", "s");
            }
        }

        /// <summary>L'article publié à la fin de cette conférence (type conf_*, même semaine), s'il est encore gardé.</summary>
        static ArticlePresse ArticleDeConference(Carriere C, ConferencePresse c) =>
            c.Etat == "faite" ? C.Articles().FirstOrDefault(a => a.Type != null && a.Type.StartsWith("conf_") && a.S == c.S && a.W >= c.W && a.W <= c.W + 1) : null;

        /* ---------- article ---------- */

        /// <summary>Un article en pleine page : média, date, titre, chapeau, club concerné.</summary>
        public static void Article(string id)
        {
            var C = Jeu.I.C; var a = C.ArticleDe(id);
            if (a == null) { Jeu.I.Toast(T("u.pr.art.perdu")); return; }
            var box = Fenetre.Ouvrir(null, "fen-pr-art");
            var t = El(box, "ligne", "pr-art-tete");
            t.Add(new LogoMedia(a.Media, 56));
            var tc = El(t, "col"); tc.style.marginLeft = 14; tc.style.flexGrow = 1; tc.style.flexShrink = 1;
            L(tc, Carriere.MediaNom(a.Media), "pr-art-media");
            L(tc, T("u.pr.quand", ("s", a.S), ("n", a.W + 1)) + " · " + T("u.pr.art.type." + a.Type), "tiny");
            if (a.Une) L(t, T("presse.une").ToUpperInvariant(), "tag", "pr-une").style.marginRight = 12;
            B(t, T("fen.fermer"), Fenetre.Fermer, "btn", "g", "s");
            El(box, "pr-art-filet");
            var titre = L(box, PresseUi.Rendu(a.Cle + ".t", a.Vals), "pr-art-titre");
            var chap = L(box, PresseUi.Rendu(a.Cle + ".c", a.Vals), "pr-art-chapeau");
            Apparaitre(titre, 40); Apparaitre(chap, 120);
            var eq = a.Club != null ? C.Team(a.Club) : null;
            // corps de l'article : un paragraphe de la rédaction selon le type (avant : le chapeau seul, une phrase)
            if (Langue.Existe("u.pr.art.corps." + a.Type))
            {
                var corps = L(box, T("u.pr.art.corps." + a.Type, ("c", eq?.Name ?? ""), ("m", Carriere.MediaNom(a.Media)), ("man", C.S.Man ?? T("u.pr.vous"))), "pr-art-corps");
                Apparaitre(corps, 200);
            }
            if (eq != null)
            {
                var il = El(box, "ligne", "pr-art-club");
                il.Add(Ecu(C, eq.Id, 40));
                var ic = El(il, "col"); ic.style.marginLeft = 10; ic.style.flexGrow = 1; ic.style.flexShrink = 1;
                var nl = El(ic, "ligne"); L(nl, eq.Name, "gras");
                if (eq.Id == C.S.User) L(nl, T("u.cer.votreclub"), "tag", "on").style.marginLeft = 10;
                // le point sur le club : rang dans sa région et, pour votre club, sa forme (les mêmes pastilles que le Bureau)
                var rows = C.S.Teams.Valeurs().Where(t => t.Region == eq.Region).OrderByDescending(t => t.Pts.Ss).ThenByDescending(t => t.Rep).ToList();
                int rang = rows.FindIndex(t => t.Id == eq.Id) + 1;
                if (rang > 0) L(ic, T("u.pr.art.rang", ("n", rang), ("t", rows.Count), ("r", Carriere.Reg(eq.Region)?.Nom ?? eq.Region)), "tiny", "mute");
                if (eq.Id == C.S.User && C.S.Form != null && C.S.Form.Count > 0) Composants.Forme(il, C.S.Form); // jury 8 : le composant commun
            }
            L(box, T("u.pr.art.signe", ("m", Carriere.MediaNom(a.Media))), "tiny", "mute").style.marginTop = 16;
        }

        /// <summary>Contexte d'une conférence : « rivalite » se dit avant le match (« Match de rivalité ») ou après une élimination par un
        /// rival (4e vérification : un surtitre d'avant-match coiffait « Que s'est-il passé sur … ? »).</summary>
        static string Contexte(ConferencePresse c) => T(c.Moment == "apres" && c.Contexte == "rivalite" ? "presse.conf.ctx.rivalite.apres" : "presse.conf.ctx." + c.Contexte);

        /* ---------- Bureau ---------- */

        /// <summary>Bandeau « Vous êtes attendu en conférence de presse » (s'il y en a une en attente).</summary>
        public static void BureauConference(VisualElement parent, Carriere C)
        {
            var c = C.ConferenceEnAttente(); if (c == null) return;
            var e = El(parent, "carte", "pr-b-conf");
            var ic = El(e, "pr-b-conf-i"); ic.Add(new Icone("micro", 30));
            var col = El(e, "col"); col.style.flexGrow = 1; col.style.flexShrink = 1; col.style.marginLeft = 14;
            L(col, (T("presse.conf.titre") + " · " + Contexte(c)).ToUpperInvariant(), "b-surtitre");
            L(col, T("u.pr.conf.attendu", ("e", Regie.Epreuve(c.Event) ?? "")), "b-tt");
            L(col, T("u.pr.conf.attendu.d", ("j", c.Journaliste), ("m", Carriere.MediaNom(c.Media)), ("n", c.Q.Count)), "mute", "petit");
            e.Add(new LogoMedia(c.Media, 44) { style = { marginRight = 14 } });
            B(e, T("u.pr.conf.entrer") + "  →", () => Conference(c.Id), "btn", "pr-conf-b");
        }

        /// <summary>Carte « À la une » : le dernier article à la une (titre, chapeau, média).</summary>
        public static void BureauUne(VisualElement parent, Carriere C)
        {
            var a = C.Articles(une: true).FirstOrDefault(); if (a == null) return;
            var c = El(parent, "carte", "pr-b-une"); c.style.marginTop = 16;
            var t = Regie.Titre(c, T("presse.une").ToUpperInvariant());
            L(t, T("u.pr.quand", ("s", a.S), ("n", a.W + 1)), "tiny");
            var h = El(c, "ligne-haut");
            h.Add(new LogoMedia(a.Media, 40));
            var col = El(h, "col"); col.style.marginLeft = 12; col.style.flexShrink = 1; col.style.flexGrow = 1;
            L(col, Carriere.MediaNom(a.Media), "tiny");
            L(col, PresseUi.Rendu(a.Cle + ".t", a.Vals), "pr-une-t");
            L(col, PresseUi.Rendu(a.Cle + ".c", a.Vals), "mute", "petit", "pr-txt");
            var ac = El(c, "ligne"); ac.style.marginTop = 10;
            B(ac, T("u.pr.art.lire"), () => Article(a.Id), "btn", "s", "pr-une-b");
            Sp(ac);
            B(ac, T("onglet.flux") + "  →", () => Regie.Ouvrir("flux"), "lien");
        }

        /* ---------- messages « presse » ---------- */

        /// <summary>Message de presse : conférence (Act.From == "conf") ou article à la une (Act.From == "article").</summary>
        public static bool EstPresse(Message m) => m?.Act != null && m.Act.Type == "presse";

        /// <summary>Conférence qui attend encore le manager.</summary>
        public static bool Attend(Carriere C, Message m) => EstPresse(m) && m.Act.From == "conf" && C.Conference(m.Act.Pid)?.Etat == "attente";

        /// <summary>Le média d'un message de presse (pour son logo).</summary>
        public static string MediaDe(Carriere C, Message m) =>
            !EstPresse(m) ? null : m.Act.From == "conf" ? C.Conference(m.Act.Pid)?.Media : C.ArticleDe(m.Act.Pid)?.Media;

        /// <summary>Boutons d'un message de presse : entrer en conférence, la relire, ou lire l'article.</summary>
        public static void Actions(VisualElement parent, Carriere C, Message m)
        {
            var z = El(parent, "ligne", "ms-offre", "pr-ms");
            if (m.Act.From == "conf")
            {
                var c = C.Conference(m.Act.Pid);
                var v = El(z, "col"); v.style.flexGrow = 1; v.style.flexShrink = 1;
                if (c == null) { L(v, T("msg.traitee"), "tiny"); return; }
                L(v, T("presse.conf.titre").ToUpperInvariant(), "tiny");
                L(v, T("presse.conf.etat." + c.Etat), "gras");
                if (c.Etat == "attente") B(z, T("u.pr.conf.entrer") + "  →", () => Conference(c.Id), "go", "s");
                else B(z, T("u.pr.conf.relire"), () => Conference(c.Id), "btn", "g", "s");
            }
            else if (m.Act.From == "article")
            {
                var a = C.ArticleDe(m.Act.Pid);
                if (a != null) z.Add(new LogoMedia(a.Media, 36) { style = { marginRight = 12 } });
                var v = El(z, "col"); v.style.flexGrow = 1; v.style.flexShrink = 1;
                L(v, T("presse.une").ToUpperInvariant(), "tiny");
                L(v, a != null ? Carriere.MediaNom(a.Media) : T("u.pr.art.perdu"), "gras");
                if (a != null) B(z, T("u.pr.art.lire"), () => Article(a.Id), "btn", "s");
            }
        }
    }

    /// <summary>
    /// Bureau › Flux (P12) : le fil du réseau social inventé « Flux » (fans, joueurs, médias, casters de Glint), filtres, humeur et attentes
    /// des fans en mots, rivalités, rumeurs du mercato avec leur fiabilité et derniers articles. Rien ne se publie ailleurs que dans le jeu.
    /// </summary>
    public sealed class Flux : Ecran
    {
        /// <summary>Filtre du fil (tout, club, joueurs, medias) et nombre de posts affichés.</summary>
        public static string Filtre = "tout";
        static int nAff = 30;
        static readonly string[] FILTRES = { "tout", "club", "joueurs", "medias" };

        static List<PostFlux> Posts(Carriere C)
        {
            var l = C.Fil();
            if (Filtre == "club") return l.Where(p => p.Club == C.S.User || (p.Pid != null && C.Pl(p.Pid)?.Team == C.S.User)).ToList();
            if (Filtre == "joueurs") return l.Where(p => p.Auteur == "joueur").ToList();
            if (Filtre == "medias") return l.Where(p => p.Auteur == "media" || p.Auteur == "journaliste" || p.Auteur == "caster").ToList();
            return l;
        }

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var u = C.U();
            var racine = El("col", "bureau");
            racine.focusable = true;
            Regie.Entete(racine, C, u, "flux");
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            ec.AddToClassList("ecran"); racine.Add(ec);

            var ph = El(ec, "ligne"); ph.style.marginBottom = 14;
            var pt = El(ph, "col"); pt.style.flexGrow = 1; pt.style.flexShrink = 1;
            var ti = El(pt, "ligne");
            ti.Add(new Icone("flux", 30) { style = { marginRight = 10 } });
            L(ti, T("onglet.flux"), "titre");
            L(pt, T("u.pr.flux.d"), "mute", "petit");
            var seg = El(ph, "seg", "pr-filtres");
            var tous = C.Fil();
            foreach (var f in FILTRES)
            {
                var ff = f;
                var b = B(seg, T("u.pr.f." + f), () => { Filtre = ff; nAff = 30; j.Afficher(new Flux(), false); }, "seg-b");
                if (Filtre == f) b.AddToClassList("on");
            }

            var g = El(ec, "ligne-haut", "pr-grille");
            var fil = El(g, "col", "pr-fil");
            PresseUi.BureauConference(fil, C);
            var ps = Posts(C);
            if (ps.Count == 0)
            {
                // passe 21 : état vide illustré commun (plaque à halo, phrase)
                var v = El(fil, "carte", "pr-vide");
                Composants.EtatVide(v, "flux", tous.Count == 0 ? T("presse.vide") : T("u.pr.vide.filtre"));
                // passe 30 (jury 29, « Flux vide : 400 px vides sous la carte ») : une aide utile sous l'état vide, ce qui fait réagir le fil
                // passe 31 (jury 30, n° 5 : « Flux vide : ~175 px vides sous l'aide, bas des colonnes non alignés ») : en fil vide, la
                // colonne de gauche s'étire à la hauteur de la colonne de droite et l'aide remplit le reste (lignes plus aérées, EcransA.uss)
                g.AddToClassList("pr-grille-vide");
                var aide = El(fil, "carte", "pr-aide");
                Composants.Section(aide, T("u.pr.aide.t"));
                foreach (var (ic, cle) in new[] { ("comp", "u.pr.aide.res"), ("rec", "u.pr.aide.transf"), ("micro", "u.pr.aide.conf"), ("duel", "u.pr.aide.riv") })
                {
                    var r = El(aide, "ligne", "pr-aide-l");
                    var ico = new Icone(ic, 24); ico.AddToClassList("pr-aide-i"); r.Add(ico);
                    L(r, T(cle), "t-corps", "pr-aide-t");
                }
            }
            int n = 0;
            var vus = new List<VisualElement>();
            foreach (var p in ps.Take(nAff)) vus.Add(Post(fil, C, p, n++));
            Etaler(ec, vus);
            if (ps.Count > nAff) B(fil, T("u.pr.plus", ("n", ps.Count - nAff)), () => { nAff += 30; j.Afficher(new Flux(), false); }, "btn", "g", "pr-plus");

            var cote = El(g, "col", "pr-cote");
            Ambiance(cote, C);
            Rivalites(cote, C);
            Rumeurs(cote, C);
            Articles(cote, C);

            // haut/bas depuis la page : premier bouton ; entre les posts, la navigation choisit le voisin et fait défiler (NavManette)
            NavManette.Liste(racine, d => false);
            racine.schedule.Execute(() => { if (!Fenetre.Ouverte) (NavManette.SousOngletActif(racine) ?? (VisualElement)racine).Focus(); }).StartingIn(30);
            Regie.Cascade(racine);
            return racine;
        }

        /// <summary>Un post : visage ou logo, nom, @pseudo, badge certifié, rôle de l'auteur, texte, j'aime, partages et ton (couleur + mot).</summary>
        /// <summary>
        /// passe 19 (jury 18, n° 6 : ~120 px vides sous le dernier post, le suivant repoussé sous le pli par la densité) : les posts
        /// entiers au-dessus du pli se partagent le vide qui reste, en espacement régulier (+ 28 px au plus par intervalle, le même pour
        /// tout le fil) : le dernier post visible finit au bord du fondu. Calcul sur la mise en page à l'espacement de base (10 px),
        /// donc stable d'une mesure à l'autre ; la page en haut seulement.
        /// </summary>
        static void Etaler(ScrollView sv, List<VisualElement> posts)
        {
            const float BASE = 10, MAXI = 28, BANDE = 56;
            if (sv == null || posts.Count < 2) return;
            float mCour = BASE;
            float Y(VisualElement e) { float y = 0; for (var x = e; x != null && x != sv.contentContainer; x = x.hierarchy.parent) y += x.layout.y; return y; }
            void Mesurer()
            {
                if (sv.panel == null || sv.scrollOffset.y > 1) return;
                float vue = sv.contentViewport.layout.height;
                if (float.IsNaN(vue) || vue < 200) return;
                float vb = vue - BANDE, bas = -1; int n = 0;
                for (int i = 0; i < posts.Count; i++)
                {
                    var e = posts[i];
                    if (float.IsNaN(e.layout.height) || e.ClassListContains("ds-sous-pli")) break;
                    float b = Y(e) - i * (mCour - BASE) + e.layout.height;
                    if (b > vb) break;
                    bas = b; n = i + 1;
                }
                if (n < 2 || n >= posts.Count) return;
                float m = BASE + Mathf.Min(MAXI, Mathf.Max(0, vb - bas) / (n - 1));
                if (Mathf.Abs(m - mCour) < 1) return;
                mCour = m;
                foreach (var e in posts) e.style.marginBottom = m;
            }
            sv.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => Mesurer());
            if (posts.Count > 0) posts[0].parent?.RegisterCallback<GeometryChangedEvent>(_ => Mesurer());
        }

        static VisualElement Post(VisualElement parent, Carriere C, PostFlux p, int rang)
        {
            var joueur = p.Pid != null ? C.Pl(p.Pid) : null;
            // passe 13 (jury 12, n° 52) : « Critique » et liseré rouge pour « Cyclone méritait. Rien à dire… » : le ton négatif d'un fan
            // ou d'un joueur est une déception (orange, « Déçu ») ; « Critique » reste aux médias, journalistes et casters
            string ton = p.Ton ?? "neu";
            if (ton == "neg" && (p.Auteur == "fan" || p.Auteur == "joueur" || p.Auteur == "club")) ton = "decu";
            var b = B(parent, "", joueur != null ? () => FicheJoueur.Ouvrir(joueur.Id) : (Action)null, "pr-post", "ton-" + ton);
            if (p.Club != null && p.Club == C.S.User) b.AddToClassList("me");
            b.Add(Avatar(C, p, joueur, 48));
            var col = El(b, "col", "pr-post-c");
            var h = El(col, "ligne", "pr-post-h");
            L(h, p.Nom, "gras", "pr-nom");
            if (p.Certifie) { var ce = L(h, "✓", "pr-certif"); ce.tooltip = T("presse.certifie"); }
            L(h, p.Handle, "tiny", "pr-handle");
            // passe 17 (jury 16, n° 5 : ~150 px vides sous le 3e post, le 4e repoussé sous le pli) : le rôle et le club passent sur la
            // ligne du nom (une rangée de moins par post) : un post de plus tient entier au-dessus du pli
            var r = El(h, "ligne", "pr-post-r", "ea-pr-post-r");
            L(r, T("presse.auteur." + p.Auteur), "tag", "pr-auteur", "a-" + p.Auteur);
            // jury 11 (n° 62) : un caster ou un média n'appartient à aucun club : l'écusson du club cité restait dans son identité,
            // comme s'il en était ; il n'est plus montré que pour un fan ou un joueur
            if (p.Club != null && p.Auteur != "caster" && p.Auteur != "media" && C.Team(p.Club) is Equipe e)
            {
                r.Add(PresseUi.Ecu(C, e.Id, 16) );
                L(r, e.Name, "tiny").style.marginLeft = 5;
            }
            Sp(h);
            L(h, T("u.pr.quand", ("s", p.S), ("n", p.W + 1)), "tiny");
            L(col, PresseUi.Rendu(p.Cle, p.Vals), "pr-texte");
            var f = El(col, "ligne", "pr-post-f");
            var lj = El(f, "ligne", "pr-stat"); lj.Add(new Icone("jaime", 16)); L(lj, PresseUi.Compte(p.Jaime), "pr-stat-n"); lj.tooltip = T("presse.jaime", ("n", p.Jaime));
            var lp = El(f, "ligne", "pr-stat"); lp.Add(new Icone("partage", 16)); L(lp, PresseUi.Compte(p.Partages), "pr-stat-n"); lp.tooltip = T("presse.partages", ("n", p.Partages));
            Sp(f);
            L(f, ton == "decu" ? T("u.a13.pr.ton.decu") : T("u.pr.ton." + ton), "tag", "pr-ton");
            if (rang < 8) VestiaireUi.Apparaitre(b, 40 + 40 * rang);
            return b;
        }

        /// <summary>Joueur : son visage ; média : son logo ; caster : initiales et badge Glint ; fan : initiales aux couleurs de son club.</summary>
        static VisualElement Avatar(Carriere C, PostFlux p, Joueur joueur, float t)
        {
            if (p.Auteur == "media" || p.Auteur == "journaliste")
            {
                var m = LogoMedia.CleDe(p.Nom);
                if (m != null) return new LogoMedia(m, t, true);
            }
            if (p.Auteur == "club" && p.Club != null) return PresseUi.Ecu(C, p.Club, t);
            var eq = joueur != null ? C.Team(joueur.Team) : p.Club != null ? C.Team(p.Club) : null;
            string c0 = eq?.Col[0] ?? "#3b4659", c1 = eq?.Col[1] ?? "#8e9bb1";
            var a = El("pr-av"); a.style.width = t; a.style.height = t;
            // passe interface 6 : un joueur garde son visage ; les autres comptes (fans, casters) ont un avatar généré, plus d'initiales
            if (joueur != null) a.Add(new Portrait(p.Nom, c0, c1, t, joueur.Id));
            // jury 10 (n° 74) : les casters avaient un micro générique : portrait de diffusion dessiné, propre au pseudo, aux couleurs de
            // la chaîne (violet Glint), rogné en disque comme les visages des joueurs
            else if (p.Auteur == "caster")
            {
                var pd = new PortraitDessine("caster|" + p.Nom, new Color32(0x6d, 0x4a, 0xd8, 0xff), new Color32(0xb9, 0xa4, 0xff, 0xff));
                pd.style.position = Position.Absolute; pd.style.left = 0; pd.style.top = 0; pd.style.right = 0; pd.style.bottom = 0;
                var disque = new VisualElement { pickingMode = PickingMode.Ignore }; disque.style.width = t; disque.style.height = t;
                disque.style.overflow = Overflow.Hidden;
                disque.style.borderTopLeftRadius = t / 2; disque.style.borderTopRightRadius = t / 2; disque.style.borderBottomLeftRadius = t / 2; disque.style.borderBottomRightRadius = t / 2;
                disque.Add(pd); a.Add(disque);
            }
            else a.Add(new AvatarFlux(p.Nom, eq?.Col[0], eq?.Col[1], p.Auteur == "caster" ? "micro" : p.Auteur == "journaliste" || p.Auteur == "media" ? "flux" : "jaime", t));
            if (p.Auteur == "caster") L(a, "G", "pr-glint").tooltip = T("presse.auteur.caster");
            return a;
        }

        /// <summary>Humeur et attentes des fans : visage et mot, crans et mot.</summary>
        static void Ambiance(VisualElement cote, Carriere C)
        {
            var P = C.Presse();
            var c = El(cote, "carte", "pr-amb");
            Regie.Titre(c, T("u.pr.fans").ToUpperInvariant());
            var l1 = El(c, "ligne", "pr-jauge");
            // jury 9 (n° 75) : « Partagés 41/100 » sous un visage rouge triste : le visage et la barre suivent le palier des FANS
            // (HumeurFansCle, 1 à 5 : 3 = partagés = visage neutre, couleur --warn), plus l'échelle du moral d'un joueur
            var cleFans = C.HumeurFansCle(); int nivFans = cleFans[cleFans.Length - 1] - '0';
            var hu = new Humeur(nivFans, 34, T(cleFans)); l1.Add(hu);
            var c1 = El(l1, "col"); c1.style.flexGrow = 1; c1.style.marginLeft = 12;
            var t1 = El(c1, "ligne"); L(t1, T("presse.fans"), "tiny"); Sp(t1); L(t1, T(C.HumeurFansCle()), "gras");
            // la valeur chiffrée de l'humeur, sur 100 (jury 5)
            L(t1, Composants.Tab(Math.Round(P.Fans) + "/100"), "t-legende", "t-num").style.marginLeft = 8;
            // passe 13 (jury 12, Flux) : « Partagés 41/100 » sans tendance : écart avec le relevé de la semaine précédente (Bureau.Releve)
            var u = C.U();
            var sf = u != null ? Bureau.Serie(Bureau.Releve(C, u), "fa") : new List<double>();
            if (sf.Count >= 2)
            {
                double d = sf[sf.Count - 1] - sf[sf.Count - 2];
                var dl = Composants.Delta(t1, d, d == 0 ? "=" : LotC.Signe(d)); dl.style.marginLeft = 8; dl.tooltip = T("u.a13.pr.fans.delta");
            }
            c1.Add(new Barre(P.Fans, Humeur.Couleur(nivFans)));
            var l2 = El(c, "ligne", "pr-jauge");
            var crans = El(l2, "pr-att"); int na = C.AttentesCle()[C.AttentesCle().Length - 1] - '0';
            for (int i = 1; i <= 5; i++) { var k = El(crans, "pr-att-c"); k.style.height = 8 + 5 * i; if (i <= na) k.AddToClassList("on"); }
            var c2 = El(l2, "col"); c2.style.flexGrow = 1; c2.style.marginLeft = 12;
            var t2 = El(c2, "ligne"); L(t2, T("presse.att"), "tiny"); Sp(t2); L(t2, T(C.AttentesCle()), "gras");
            L(c2, T("u.pr.att.d." + na), "tiny", "mute", "pr-txt");
        }

        static void Rivalites(VisualElement cote, Carriere C)
        {
            var c = El(cote, "carte", "pr-riv"); c.style.marginTop = 16;
            Regie.Titre(c, T("presse.riv").ToUpperInvariant());
            var l = C.Rivalites();
            if (l.Count == 0) { var ev = Composants.EtatVide(c, "duel", T("u.pr.riv.aucune")); ev.AddToClassList("ea-vide-court"); ev.AddToClassList("ea-vide-ligne"); return; } // jury 6 : état vide compact, Rumeurs remonte
            foreach (var (club, r) in l.Take(4))
            {
                var e = C.Team(club); if (e == null) continue;
                var li = El(c, "ligne", "pr-riv-l");
                li.Add(PresseUi.Ecu(C, club, 40));
                var col = El(li, "col"); col.style.flexGrow = 1; col.style.flexShrink = 1; col.style.marginLeft = 10;
                L(col, e.Name, "gras", "petit");
                L(col, T("presse.riv.bilan", ("v", r.Victoires), ("d", r.Defaites)) + " · " + T("presse.riv.nee", ("n", r.Nee)), "tiny");
                col.Add(new Barre(r.Score, Regie.Mauvais));
            }
        }

        /// <summary>Rumeurs actives du mercato (seule source) : joueur, clubs, fiabilité (crans et mot), média.</summary>
        static void Rumeurs(VisualElement cote, Carriere C)
        {
            var c = El(cote, "carte", "pr-rum"); c.style.marginTop = 16;
            var t = Regie.Titre(c, T("u.pr.rumeurs").ToUpperInvariant());
            var l = C.RumeursActives();
            // compteur seulement s'il y a des rumeurs : une pastille orange « 0 » attirait l'œil pour rien
            if (l.Count > 0) L(t, l.Count.ToString(), "b-cpt");
            if (l.Count == 0)
            {
                Composants.EtatVide(c, "rec", T("u.pr.rum.aucune"), T("u.ea.fx.mercato"), () => { Recrutement.Vue = "rumeurs"; Regie.Ouvrir("rec"); }).AddToClassList("ea-vide-court");
                return;
            }
            foreach (var r in l.Take(5)) MercatoUi.LigneRumeur(c, C, r, true);
            B(c, T("u.mc.v.rumeurs") + "  →", () => { Recrutement.Vue = "rumeurs"; Regie.Ouvrir("rec"); }, "lien").style.alignSelf = Align.FlexEnd;
        }

        static void Articles(VisualElement cote, Carriere C)
        {
            var l = C.Articles(max: 5);
            if (l.Count == 0) return;
            var c = El(cote, "carte", "pr-arts"); c.style.marginTop = 16;
            Regie.Titre(c, T("presse.articles").ToUpperInvariant());
            foreach (var a in l)
            {
                var id = a.Id;
                var b = B(c, "", () => PresseUi.Article(id), "pr-art-l");
                b.Add(new LogoMedia(a.Media, 28));
                var col = El(b, "col"); col.style.flexGrow = 1; col.style.flexShrink = 1; col.style.marginLeft = 10;
                L(col, PresseUi.Rendu(a.Cle + ".t", a.Vals), "petit", "gras", "pr-txt");
                L(col, Carriere.MediaNom(a.Media) + " · " + T("u.pr.quand", ("s", a.S), ("n", a.W + 1)), "tiny");
                if (a.Une) L(b, T("presse.une"), "tag", "pr-une").style.marginLeft = 6;
            }
        }
    }
}
