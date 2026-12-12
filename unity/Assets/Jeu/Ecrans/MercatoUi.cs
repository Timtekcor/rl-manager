using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>Fond de l'affiche d'annonce officielle : diagonales aux couleurs du club, rayures de diffusion, halo de projecteur.</summary>
    public sealed class FondAffiche : VisualElement
    {
        readonly Color c0, c1;

        public FondAffiche(string col0, string col1)
        {
            c0 = Dessin.Couleur(col0, Dessin.Club); c1 = Dessin.Couleur(col1, Dessin.Bleu);
            pickingMode = PickingMode.Ignore; AddToClassList("plein");
            generateVisualContent += Dessiner;
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; if (r.width < 2) return; float w = r.width, h = r.height; var p = mgc.painter2D;
            var nuit = Dessin.Fond0;
            Dessin.Degrade(mgc, new Rect(0, 0, w, h), Color.Lerp(nuit, c0, .55f), Color.Lerp(nuit, c0, .25f), Color.Lerp(nuit, c1, .18f), Color.Lerp(nuit, c0, .4f));
            // grande diagonale de la deuxième couleur
            p.fillColor = Dessin.A(c1, .30f);
            p.BeginPath(); p.MoveTo(new Vector2(w * .38f, 0)); p.LineTo(new Vector2(w * .56f, 0)); p.LineTo(new Vector2(w * .36f, h)); p.LineTo(new Vector2(w * .18f, h)); p.ClosePath(); p.Fill();
            p.fillColor = Dessin.A(c1, .14f);
            p.BeginPath(); p.MoveTo(new Vector2(w * .60f, 0)); p.LineTo(new Vector2(w * .64f, 0)); p.LineTo(new Vector2(w * .44f, h)); p.LineTo(new Vector2(w * .40f, h)); p.ClosePath(); p.Fill();
            // halo derrière le visage
            for (int i = 6; i >= 1; i--)
            {
                p.fillColor = new Color(1, 1, 1, .018f);
                p.BeginPath(); p.Arc(new Vector2(w * .25f, h * .46f), h * (.16f + .06f * i), Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
            }
            // rayures de diffusion
            p.strokeColor = new Color(1, 1, 1, .03f); p.lineWidth = 1;
            for (float x = -h; x < w; x += 12) { p.BeginPath(); p.MoveTo(new Vector2(x, h)); p.LineTo(new Vector2(x + h, 0)); p.Stroke(); }
            // bandeau du bas, assombri
            Dessin.Degrade(mgc, new Rect(0, h * .82f, w, h * .18f), Dessin.A(nuit, 0), Dessin.A(nuit, 0), Dessin.A(nuit, .75f), Dessin.A(nuit, .75f));
            Dessin.Degrade(mgc, new Rect(0, h - 5, w, 5), c0, c1, c1, c0);
        }
    }

    /// <summary>
    /// Écrans du mercato (P13, #419, docs/GDD.md § 8) : fenêtre de négociation en plusieurs tours (club vendeur, puis agent),
    /// affiche d'annonce officielle, vues Rumeurs et Journal du Recrutement, compte à rebours de la fenêtre de transferts.
    /// </summary>
    public static class MercatoUi
    {
        static double Arr(double v, double pas) => Math.Round(v / pas) * pas;

        /* ---------- fenêtre de transferts ---------- */

        /// <summary>État de la fenêtre en une étiquette : ouverte (clôture dans n semaines), dernier jour, fermée (réouverture).</summary>
        public static Label Decompte(VisualElement parent, Carriere C)
        {
            int n = C.SemainesAvantCloture;
            if (n < 0)
            {
                int w = C.S.Week; int prochaine = -1;
                for (int k = 1; k <= Carriere.CAL.Length; k++) { int x = (w + k) % Carriere.CAL.Length; if (Carriere.Wk(x).Merc) { prochaine = x; break; } }
                var l = L(parent, T("u.mc.ferme"), "tag", "mc-decompte");
                if (prochaine >= 0) l.text += " · " + T("u.mc.reouverture", ("n", prochaine + 1));
                return l;
            }
            if (n == 0) return L(parent, T("u.mc.dernierjour"), "tag", "etat-warn", "mc-decompte");
            return L(parent, Composants.Tab(Typo(T(n > 1 ? "u.mc.cloture.n" : "u.mc.cloture.1", ("n", n)))), "tag", "etat-good", "mc-decompte"); // passe 32 : chiffre en Barlow
        }

        /* ---------- rumeurs ---------- */

        /// <summary>Fiabilité d'une rumeur : cinq crans, le mot (peu fiable, plausible, source sûre) et le pourcentage en bulle.</summary>
        public static VisualElement Fiabilite(VisualElement parent, int f)
        {
            var e = El(parent, "ligne", "mc-fiab");
            int niv = f >= 70 ? 3 : f >= 45 ? 2 : 1;
            e.AddToClassList("n" + niv);
            var cr = El(e, "ligne", "mc-fiab-c");
            for (int i = 1; i <= 5; i++) { var c = El(cr, "mc-fiab-k"); if (i <= Math.Max(1, (int)Math.Ceiling(f / 20.0))) c.AddToClassList("on"); }
            L(e, T(RumeurMercato.FiabCle(f)), "tiny", "mc-fiab-t");
            e.tooltip = T("presse.rumeur.fiab", ("n", f));
            return e;
        }

        /// <summary>Texte d'une rumeur dans la langue choisie.</summary>
        public static string Texte(Carriere C, RumeurMercato r) =>
            T(r.Cle, ("c", C.Team(r.Vers)?.Name ?? T("rec.libre")), ("j", r.Joueur), ("d", C.Team(r.De)?.Name ?? T("rec.libre")));

        /// <summary>Une rumeur : visage, texte, clubs, fiabilité, média ; un clic ouvre la fiche du joueur.</summary>
        public static Button LigneRumeur(VisualElement parent, Carriere C, RumeurMercato r, bool compacte)
        {
            var p = C.Pl(r.Pid); var pid = r.Pid;
            var b = B(parent, "", () => { if (C.Pl(pid) != null) FicheJoueur.Ouvrir(pid); }, "mc-rum", r.Club ? "me" : "x");
            var eq = p != null ? C.Team(p.Team) : null;
            b.Add(new Portrait(r.Joueur, eq?.Col[0] ?? "#3b4659", eq?.Col[1] ?? "#8e9bb1", compacte ? 36 : 48, p != null ? r.Pid : null));
            var col = El(b, "col", "mc-rum-c");
            L(col, Texte(C, r), compacte ? "petit" : "mc-rum-t", "pr-txt");
            var bas = El(col, "ligne", "mc-rum-b");
            if (!compacte)
            {
                bas.Add(PresseUi.Ecu(C, r.De, 18));
                L(bas, "→", "mute").style.marginLeft = 4;
                bas.Add(PresseUi.Ecu(C, r.Vers, 18)); bas[bas.childCount - 1].style.marginLeft = 4;
                L(bas, T("u.mc.rum.type." + r.Type), "tag").style.marginLeft = 8;
            }
            Fiabilite(bas, r.Fiab).style.marginLeft = compacte ? 0 : 10;
            Sp(bas);
            if (r.Media != null) { bas.Add(new LogoMedia(r.Media, 18)); L(bas, Carriere.MediaNom(r.Media), "tiny").style.marginLeft = 5; }
            if (r.Etat != "active") L(b, T("p13.etat." + r.Etat), "tag", r.Etat == "confirmee" ? "etat-good" : "etat-bad").style.marginLeft = 8;
            else if (r.Club) L(b, T("u.mc.rum.vous"), "tag", "on").style.marginLeft = 8;
            return b;
        }

        /// <summary>Filtre des rumeurs (tout, club, region) et du journal (tout, majeurs, club).</summary>
        public static string FRum = "tout", FJour = "tout";

        /// <summary>Recrutement › Rumeurs : actives d'abord (filtres), puis les dernières tranchées.</summary>
        public static void Rumeurs(VisualElement ec, Carriere C, Action redessiner)
        {
            var S = C.S; var u = C.U();
            var g = El(ec, "ligne-haut");
            var c = El(g, "carte", "mc-col-g");
            var t = Regie.Titre(c, T("u.mc.rum.actives").ToUpperInvariant());
            var seg = El(t, "seg", "cx-mini");
            foreach (var f in new[] { "tout", "club", "region" })
            {
                var ff = f;
                var b = B(seg, T("u.mc.rf." + f), () => { FRum = ff; redessiner(); }, "seg-b");
                if (FRum == f) b.AddToClassList("on");
            }
            var l = C.RumeursMercato(true, FRum == "region" ? u.Region : null).Where(r => FRum != "club" || r.Club || r.Vers == S.User).ToList();
            // aucune rumeur du tout (pas seulement sous ce filtre) : le dire, et pourquoi quand la fenêtre est fermée
            // passe 21 (jury 20) : états vides illustrés (icône, phrase, action)
            if (l.Count == 0) Eb.Vide(c, "msg", FRum != "tout" ? T("u.mc.rum.aucune") : C.FenetreMercato ? T("u.mc.rum.aucune.tout") : T("u.mc.rum.aucune.ferme"),
                FRum != "tout" ? T("u.eb.vide.tout") : null, FRum != "tout" ? () => { FRum = "tout"; redessiner(); } : (Action)null);
            foreach (var r in l.Take(30)) LigneRumeur(c, C, r, false);
            L(c, T("u.mc.rum.aide"), "tiny", "mute", "pr-txt").style.marginTop = 10;

            var d = El(g, "carte", "mc-col-d");
            Regie.Titre(d, T("u.mc.rum.tranchees").ToUpperInvariant());
            var fin = C.RumeursMercato(false).Where(r => r.Etat != "active").Take(12).ToList();
            if (fin.Count == 0) Eb.Vide(d, "msg", T("u.mc.rum.aucunetr"));
            foreach (var r in fin) LigneRumeur(d, C, r, true);
        }

        /* ---------- journal ---------- */

        /// <summary>Recrutement › Journal : bilan de la fenêtre, transferts (dernier jour marqué), affiches officielles.</summary>
        public static void Journal(VisualElement ec, Carriere C, Action redessiner)
        {
            var S = C.S;
            var bil = C.BilanMercato(S.Season);
            var kp = El(ec, "kpis"); kp.style.marginTop = 0;
            void Kpi(string v, string n) { var k = El(kp, "kpi"); L(k, v, "kpi-v"); L(k, n, "tiny"); }
            Kpi(bil.n.ToString(), T("u.mc.j.transferts", ("n", S.Season)));
            Kpi(bil.derniers.ToString(), T("u.mc.j.derniers"));
            Kpi(Carriere.Keur(bil.total), T("u.mc.j.total"));
            Kpi(bil.record != null ? Carriere.Keur(bil.record.Fee) : "—", bil.record != null ? T("u.mc.j.record", ("j", bil.record.Joueur)) : T("u.mc.j.record0"));

            var c = El(ec, "carte");
            var t = Regie.Titre(c, T("u.mc.v.journal").ToUpperInvariant());
            var seg = El(t, "seg", "cx-mini");
            foreach (var f in new[] { "tout", "majeurs", "club" })
            {
                var ff = f;
                var b = B(seg, T("u.mc.jf." + f), () => { FJour = ff; redessiner(); }, "seg-b");
                if (FJour == f) b.AddToClassList("on");
            }
            var annonces = C.AnnoncesMercato();
            var l = C.JournalMercato(null, FJour == "majeurs").Where(x => FJour != "club" || x.De == S.User || x.Vers == S.User).Take(50).ToList();
            if (l.Count == 0) Eb.Vide(c, "rec", T("u.mc.j.vide"), FJour != "tout" ? T("u.eb.vide.tout") : T("rec.v.recherche"),
                FJour != "tout" ? () => { FJour = "tout"; redessiner(); } : (Action)(() => { Recrutement.Vue = "recherche"; redessiner(); }));
            int semPrec = -1, sPrec = -1;
            foreach (var x in l)
            {
                if (x.W != semPrec || x.S != sPrec)
                {
                    semPrec = x.W; sPrec = x.S;
                    var sep = El(c, "ligne", "mc-j-sep");
                    L(sep, T("u.pr.quand", ("s", x.S), ("n", x.W + 1)).ToUpperInvariant(), "tiny");
                    if (x.Derniere) L(sep, T("u.mc.j.cloture"), "tag", "etat-warn").style.marginLeft = 8;
                }
                var li = El(c, "ligne", "mc-j");
                if (x.Majeur) li.AddToClassList("majeur");
                if (x.De == S.User || x.Vers == S.User) li.AddToClassList("me");
                var p = C.Pl(x.Pid); var eq = C.Team(x.Vers);
                li.Add(new Portrait(x.Joueur, eq?.Col[0] ?? "#3b4659", eq?.Col[1] ?? "#8e9bb1", 36, p != null ? x.Pid : null));
                var n = El(li, "col", "mc-j-n");
                L(n, x.Joueur, "gras", "petit");
                L(n, T("p13.type." + x.Type), "tiny");
                var cl = El(li, "ligne", "mc-j-cl");
                cl.Add(PresseUi.Ecu(C, x.De, 22)); L(cl, C.Team(x.De)?.Name ?? T("rec.libre"), "tiny", "mc-j-club");
                L(cl, "→", "mute").style.marginLeft = 6;
                var e2 = PresseUi.Ecu(C, x.Vers, 22); e2.style.marginLeft = 6; cl.Add(e2); L(cl, C.Team(x.Vers)?.Name ?? T("rec.libre"), "tiny", "mc-j-club");
                L(li, x.Fee > 0 ? Carriere.Keur(x.Fee) : T("p13.annonce.libre"), "mc-j-fee").style.whiteSpace = WhiteSpace.Normal; // passe 14 : « Free transfer » (EN) passe à la ligne au lieu de déborder
                var tags = El(li, "ligne", "mc-j-tags");
                if (x.Derniere) L(tags, T("u.mc.j.dj"), "tag", "etat-warn");
                var a = annonces.FirstOrDefault(y => y.Pid == x.Pid && y.S == x.S && y.W == x.W && y.Club == x.Vers);
                if (a != null) { var id = a.Id; B(tags, T("u.mc.aff.voir"), () => Affiche(id), "btn", "g", "s", "mc-aff-b").style.marginLeft = 6; }
            }
        }

        /* ---------- affiche d'annonce officielle ---------- */

        /// <summary>Affiche plein écran aux couleurs du club : visage, OFFICIEL, nom, clubs, montant, durée, citation, record.</summary>
        public static void Affiche(string id, Action apres = null)
        {
            var C = Jeu.I.C; var a = C.AnnonceMercato(id);
            if (a == null) return;
            var box = Fenetre.Ouvrir(() => Affiche(id, apres), "fen-mc-affiche");
            var club = C.Team(a.Club);
            string c0 = a.Col1 ?? club?.Col[0] ?? "#3b4659", c1 = a.Col2 ?? club?.Col[1] ?? "#8e9bb1";
            var aff = El(box, "mc-affiche");
            aff.Add(new FondAffiche(c0, c1));
            var fil = new Ecusson(c0, c1, club?.Short ?? "", 560); fil.AddToClassList("mc-aff-filigrane"); fil.pickingMode = PickingMode.Ignore; aff.Add(fil);
            // filigrane sans sigle : les lettres géantes (« EMB ») touchaient le « L » d'OFFICIEL ; l'écusson seul suffit
            var sigle = fil.Q<Label>(); if (sigle != null) sigle.style.display = DisplayStyle.None;

            var corps = El(aff, "ligne", "mc-aff-corps");
            var vis = El(corps, "col", "mc-aff-visage");
            var po = new Portrait(a.Joueur, c0, c1, 340, C.Pl(a.Pid) != null ? a.Pid : null); vis.Add(po);
            var ch = El(vis, "ligne", "mc-aff-note");
            Note(ch, a.Note).AddToClassList("mc-aff-ovr");
            if (a.Role != null) L(ch, T("p13.role." + a.Role), "tag", "mc-aff-role").style.marginLeft = 10;

            var d = El(corps, "col", "mc-aff-d");
            var h = El(d, "ligne", "mc-aff-club");
            h.Add(new Ecusson(c0, c1, club?.Short ?? "", 54));
            L(h, (a.NomClub ?? "").ToUpperInvariant(), "mc-aff-club-t");
            var tampon = L(d, T("p13.annonce.officiel"), "mc-aff-officiel");
            L(d, a.Joueur, "mc-aff-nom");
            L(d, T("u.mc.aff.profil", ("a", a.Age), ("n", a.Note)), "mc-aff-profil");
            if (a.Type != "prolong" && (a.De != null || a.NomDe != null))
            {
                var tr = El(d, "ligne", "mc-aff-tr");
                tr.Add(PresseUi.Ecu(C, a.De, 30)); L(tr, a.NomDe ?? T("rec.libre"), "mc-aff-tr-t");
                L(tr, "→", "mc-aff-fl");
                tr.Add(new Ecusson(c0, c1, club?.Short ?? "", 30)); L(tr, a.NomClub ?? "", "mc-aff-tr-t");
            }
            var chif = El(d, "ligne", "mc-aff-chiffres");
            void Chiffre(string v, string n) { var e = El(chif, "col", "mc-aff-ch"); L(e, v, "mc-aff-ch-v"); L(e, n.ToUpperInvariant(), "mc-aff-ch-n"); }
            Chiffre(a.Fee > 0 ? Carriere.Keur(a.Fee) : a.Type == "prolong" ? T("p13.type.prolong") : T("p13.annonce.libre"), T("u.mc.aff.montant"));
            Chiffre(T("u.mc.aff.saison", ("n", a.Fin)), T("u.mc.aff.contrat"));
            if (a.Record) L(d, "★ " + T("p13.annonce.record").ToUpperInvariant(), "mc-aff-record");
            if (a.Citation != null) L(d, T(a.Citation, ("c", a.NomClub ?? ""), ("d", a.NomDe ?? "")), "mc-aff-cit");

            var pied = El(aff, "ligne", "mc-aff-pied");
            L(pied, "@" + (a.NomClub ?? "").Replace(" ", "") + " · " + T("presse.flux"), "mc-aff-pied-t");
            Sp(pied);
            L(pied, T("u.pr.quand", ("s", a.S), ("n", a.W + 1)), "mc-aff-pied-t");

            var bar = El(box, "ligne", "mc-aff-bar");
            B(bar, T("u.mc.aff.enregistrer"), () => Jeu.I.StartCoroutine(Enregistrer(bar, a)), "btn", "g", "s");
            Sp(bar);
            var fe = B(bar, T("u.cer.fin") + "  →", () => { Fenetre.Fermer(); apres?.Invoke(); }, "go", "s");
            PresseUi.Focus(box, fe);

            // révélation : l'affiche arrive, le tampon OFFICIEL claque, puis les détails (200 à 250 ms) ; rien si animations réduites
            if (FondArene.Reduit) return;
            aff.AddToClassList("mc-aff-in");
            aff.schedule.Execute(() => aff.AddToClassList("vu")).StartingIn(20);
            tampon.AddToClassList("mc-aff-tampon");
            tampon.schedule.Execute(() => tampon.AddToClassList("vu")).StartingIn(180);
            int n0 = 0;
            foreach (var e in d.Children().Where(x => x != tampon).ToList()) VestiaireUi.Apparaitre(e, 260 + 40 * n0++);
            VestiaireUi.Apparaitre(vis, 120);
        }

        /// <summary>Enregistre l'affiche en image dans le dossier du jeu (rien n'est envoyé en ligne), sans la barre de boutons.</summary>
        static IEnumerator Enregistrer(VisualElement bar, AnnonceOfficielle a)
        {
            bar.style.visibility = Visibility.Hidden;
            yield return null; yield return new WaitForEndOfFrame();
            string dir = Path.Combine(Application.persistentDataPath, "affiches");
            string f = null;
            try
            {
                Directory.CreateDirectory(dir);
                string nom = new string((a.Joueur ?? "joueur").Where(char.IsLetterOrDigit).ToArray());
                f = Path.Combine(dir, $"officiel-{nom}-s{a.S}-w{a.W + 1}.png");
                ScreenCapture.CaptureScreenshot(f);
            }
            catch (Exception e) { Debug.LogWarning("Affiche non enregistrée : " + e.Message); f = null; }
            yield return null; yield return null;
            bar.style.visibility = Visibility.Visible;
            Jeu.I.Toast(f != null ? T("u.mc.aff.enregistree", ("f", f)) : T("u.mc.aff.echec"));
        }

        /* ---------- fenêtre de négociation en plusieurs tours ---------- */

        static string pid; static Negociation nego; static ResultatNego dernier; static OffreContrat brouillon; static double fee;
        static int toursVus;

        /// <summary>Négociation affichée (pour l'autopilote et les captures) : null si aucune.</summary>
        public static Negociation Nego => Fenetre.Ouverte ? nego : null;

        /// <summary>Ouvre (ou reprend) une négociation : recrutement (club vendeur puis agent) ou prolongation. Refus : bulle d'info.</summary>
        public static bool Ouvrir(string id, bool prolongation)
        {
            var j = Jeu.I; var C = j.C;
            var r = C.OuvrirNego(id, prolongation);
            if (!r.Ok) { j.Toast(T(r.Cle, r.Vals)); return false; }
            pid = id; nego = r.Nego; dernier = r; toursVus = 0;
            var p = C.Pl(id);
            brouillon = (nego.Demande ?? new OffreContrat()).Copie();
            // première offre : un peu sous la demande, pour laisser de la marge (le joueur ajuste)
            brouillon.Sal = Math.Max(50, Arr(brouillon.Sal * .94, 50));
            fee = nego.Etape == "club" ? Math.Min(C.S.Budget ?? 0, Arr(nego.FeeDemande * .85, 500)) : 0;
            j.Sauver();
            Fenetre_();
            return true;
        }

        /// <summary>Joue une action de négociation et rafraîchit (pour l'autopilote et les captures).</summary>
        public static void Proposer() { if (nego?.Etape == "club") Transfert(); else if (nego?.Etape == "joueur") Contrat(); }

        static Carriere Cr => Jeu.I.C;

        /// <summary>Pied d'actions fixe de la colonne droite (jury 9), rempli par FormClub et FormAgent.</summary>
        static VisualElement pied;

        static void Fenetre_()
        {
            var C = Cr; var p = C.Pl(pid);
            if (p == null || nego == null) { Fenetre.Fermer(); return; }
            var box = Fenetre.Ouvrir(Fenetre_, "fen-mc-nego");
            box.parent?.AddToClassList("eb-voile-dense"); // jury 7 : voile trop faible sur l'écran du dessous
            Eb.SousNavCentre(box); // jury 8 : la fenêtre ne chevauche plus la barre de navigation
            NavManette.Segments(box);
            var u = C.U(); var t = p.Team != null ? C.Team(p.Team) : null;
            string etape = nego.Etape;

            // tête : visage, nom, club, étapes
            var h = El(box, "ligne", "mc-tete");
            h.Add(new Portrait(p.Nom, t?.Col[0] ?? "#3b4659", t?.Col[1] ?? "#8e9bb1", 72, p.Id));
            var hc = El(h, "col"); hc.style.marginLeft = 14; hc.style.flexGrow = 1; hc.style.flexShrink = 1;
            L(hc, (nego.Prolong ? T("fen.neg.prol") : T("fen.neg")).ToUpperInvariant(), "b-surtitre");
            L(hc, p.Nom, "titre-2");
            var hl = El(hc, "ligne");
            Note(hl, MoteurMatch.Ovr(p)).AddToClassList("mini");
            L(hl, T("gar.ans", ("n", p.Age)) + " · " + Regie.Role(p.Role), "petit").style.marginLeft = 8;
            if (t != null) { hl.Add(PresseUi.Ecu(C, t.Id, 20)); hl[hl.childCount - 1].style.marginLeft = 10; L(hl, t.Name, "petit").style.marginLeft = 6; }
            else L(hl, T("rec.libre"), "tag", "etat-good").style.marginLeft = 10;
            if (!nego.Prolong && Carriere.IsImport(p, u)) L(hl, T("u.mc.importe"), "tag", "etat-warn").style.marginLeft = 8;
            var et = El(h, "ligne", "mc-etapes");
            var etapes = new List<string>(); if (nego.Club != null) etapes.Add("club"); etapes.Add("joueur"); etapes.Add("signee");
            // rompue : l'étape où les discussions ont cassé reste en avant, marquée d'une croix
            bool rompue = etape == "rompue";
            int ie = etapes.IndexOf(rompue ? (nego.Tours.LastOrDefault()?.Qui == "club" ? "club" : "joueur") : etape);
            for (int i = 0; i < etapes.Count; i++)
            {
                var e = El(et, "ligne", "mc-etape");
                if (i < ie || etape == "signee") e.AddToClassList("fait"); else if (i == ie) e.AddToClassList(rompue ? "rompu" : "on");
                L(e, i < ie || etape == "signee" ? "✓" : i == ie && rompue ? "✕" : (i + 1).ToString(), "mc-etape-i");
                L(e, T("u.mc.etape." + etapes[i]), "mc-etape-t");
            }
            Eb.Fixe(B(h, T("fen.fermer"), Fenetre.Fermer, "btn", "g", "s")).style.marginLeft = 12;

            var corps = El(box, "ligne-haut", "mc-corps");
            var g = El(corps, "col", "mc-gauche");
            Interlocuteur(g, C, p);
            Dialogue(g, C, p);
            // jury 5 : colonne gauche vide sur 380 px : les repères chiffrés de la négociation sous l'historique
            if (etape == "club" || etape == "joueur") Reperes(g, C, p);
            // étape club : ce qui suit, pour que le joueur sache que le contrat se négocie ensuite avec l'agent
            // jury 8 : ce texte passe DANS la carte Repères, qui s'étire jusqu'en bas : les deux colonnes finissent à la même hauteur
            var rep = g.Q(className: "eb-mc-rep");
            if (etape == "club") L(rep ?? g, T("u.mc.apres.club", ("j", p.Nom)), "tiny", "mute", "pr-txt", "mc-apres");
            if (rep != null) rep.style.flexGrow = 1;
            // colonne droite : défile dans la fenêtre si l'écran est trop bas (la fenêtre ne dépasse jamais l'écran)
            var dc = El(corps, "col", "mc-droite");
            var d = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Auto, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            d.AddToClassList("mc-droite-sv"); dc.Add(d);
            // jury 9 : « Abandonner » était coupé sous le chevron : les actions passent dans un pied fixe, sous la zone qui défile
            pied = El(dc, "col", "eb-mc-pied");
            Button focus;
            if (etape == "club") focus = FormClub(d, C, p);
            else if (etape == "joueur") focus = FormAgent(d, C, p);
            else focus = Issue(d, C, p);
            // la dernière carte de droite s'étire jusqu'au bas de la colonne de gauche (même bas des deux côtés)
            if (d.contentContainer.childCount > 0) d.contentContainer[d.contentContainer.childCount - 1].style.flexGrow = 1;
            // jury 17 (n° 6) : ~90 px vides entre la carte de demande et les boutons : le « min-height: 100% » du contenu ne prend
            // pas dans une ScrollView ; le contenu reçoit la hauteur visible, la dernière carte descend jusqu'au pied des boutons
            d.contentViewport.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                float vh = d.contentViewport.layout.height; if (float.IsNaN(vh) || vh <= 0) return;
                if (Mathf.Abs(d.contentContainer.style.minHeight.value.value - vh) > 1) d.contentContainer.style.minHeight = vh;
            });
            if (pied.childCount == 0) pied.style.display = DisplayStyle.None;
            PresseUi.Focus(box, focus);
        }

        /// <summary>En face : le club vendeur (écusson, patience) ou l'agent (style, commission, patience).</summary>
        static void Interlocuteur(VisualElement g, Carriere C, Joueur p)
        {
            var c = El(g, "ligne", "mc-inter", "eb-mc-inter"); // jury 6 : PATIENCE calé sur la ligne du surtitre, pas centré
            if (nego.Etape == "club")
            {
                var t = C.Team(nego.Club);
                c.Add(PresseUi.Ecu(C, nego.Club, 52));
                var col = El(c, "col"); col.style.marginLeft = 12; col.style.flexGrow = 1; col.style.flexShrink = 1;
                L(col, T("u.mc.club.vendeur").ToUpperInvariant(), "tiny");
                L(col, t?.Name ?? "", "gras");
                L(col, T("u.mc.club.d"), "tiny", "mute", "pr-txt");
                Patience(c, nego.PatClub, Carriere.PAT_CLUB, T("u.mc.pat.club"));
                return;
            }
            var ag = Agents.Par(nego.Agent);
            c.Add(new Portrait(ag?.Nom ?? T("u.mc.famille"), "#3b4659", "#8e9bb1", 52));
            var ac = El(c, "col"); ac.style.marginLeft = 12; ac.style.flexGrow = 1; ac.style.flexShrink = 1;
            if (ag == null)
            {
                L(ac, T("u.mc.famille").ToUpperInvariant(), "tiny");
                L(ac, T("p13.agent.aucun"), "gras", "pr-txt");
            }
            else
            {
                L(ac, T("u.mc.agent").ToUpperInvariant() + " · " + ag.Agence, "tiny");
                var n = El(ac, "ligne"); L(n, ag.Nom, "gras");
                var st = L(n, T("p13.style." + ag.Style), "tag", "mc-style", "s-" + ag.Style); st.style.marginLeft = 8; st.tooltip = T("p13.style." + ag.Style + ".d");
                L(ac, T("p13.style." + ag.Style + ".d"), "tiny", "mute", "pr-txt");
                L(ac, T("p13.agent.commission", ("n", ag.Commission)), "tiny");
            }
            Patience(c, nego.Patience, nego.PatienceMax, T("p13.nego.patience", ("n", Math.Max(0, nego.Patience)), ("m", nego.PatienceMax)));
        }

        /// <summary>Repères de la négociation : demande, valeur estimée, dernière offre (avec l'écart), budget disponible.</summary>
        static void Reperes(VisualElement g, Carriere C, Joueur p)
        {
            var c = El(g, "carte", "eb-mc-rep");
            Composants.Section(c, T("u.eb.mc.reperes"));
            bool club = nego.Etape == "club";
            double dem = club ? nego.FeeDemande : nego.Demande?.Sal ?? 0;
            var der = nego.Tours.LastOrDefault(t => t.Qui == "vous" && t.Offre != null && (club ? t.Offre.Fee > 0 : t.Offre.Sal > 0))?.Offre;
            double? off = der == null ? (double?)null : club ? der.Fee : der.Sal;
            void Ligne(string n, double v, string cl = null)
            {
                var l = El(c, "ligne", "eb-mc-rep-l"); var ln = Composants.Ellipse(L(l, n, "t-legende")); ln.style.flexShrink = 1; ln.style.minWidth = 0; Sp(l); // passe 14 : « Club's asking price » (EN) ne pousse plus le montant hors de la carte
                var m = Eb.Montant(l, v, "t-fort"); m.style.flexShrink = 0; m.style.marginLeft = 8; if (cl != null) m.AddToClassList(cl);
            }
            Ligne(club ? T("u.eb.mc.demande.club") : T("u.eb.mc.demande.sal"), dem);
            Ligne(T("fen.valeur"), Carriere.Value(p));
            if (off != null)
            {
                Ligne(T("u.eb.mc.derniere"), off.Value);
                if (dem > 0) { double e = (off.Value - dem) / dem * 100; var l = El(c, "ligne", "eb-mc-rep-l"); Sp(l); Composants.Delta(l, e, (e > 0 ? "+" : e < 0 ? "−" : "") + Math.Abs(Math.Round(e)) + " % " + T("u.eb.mc.vsdem"), true); }
            }
            else
            {
                // jury 7 : « Votre dernière offre : — », valeur à droite comme les autres lignes (plus de phrase sans valeur)
                var l = El(c, "ligne", "eb-mc-rep-l"); L(l, T("u.eb.mc.derniere"), "t-legende"); Sp(l);
                L(l, "—", "t-fort", "t-num").tooltip = T("u.eb.mc.aucune");
            }
            Ligne(T("trn.budgetclub"), C.S.Budget ?? 0, (C.S.Budget ?? 0) < (club ? dem : 0) ? "bad" : null);
        }

        /// <summary>Jauge de patience : un cran par tour qu'il reste avant la rupture (couleur + nombre en bulle).</summary>
        static void Patience(VisualElement parent, int reste, int max, string bulle)
        {
            var e = El(parent, "col", "mc-pat");
            L(e, T("u.mc.patience").ToUpperInvariant(), "tiny");
            var cr = El(e, "ligne", "mc-pat-c");
            for (int i = 1; i <= Math.Max(1, max); i++) { var k = El(cr, "mc-pat-k"); if (i <= reste) k.AddToClassList(reste <= 1 ? "bas" : "on"); }
            L(e, T("u.eb.mc.tours", ("n", Math.Max(0, reste))), "t-legende", "eb-mc-pat-t");
            e.tooltip = bulle;
        }

        static (string, object)[] Vals(Carriere C, Joueur p, TourNego tr)
        {
            int ferme = C.S.Merc != null ? Math.Max(1, C.S.Merc.Fermees.Ou(p.Id, C.SemAbs) - C.SemAbs) : 1;
            return new (string, object)[]
            {
                // mêmes montants que les pastilles des termes (format court k€)
                ("j", p.Nom), ("c", C.Team(nego.Club)?.Name ?? ""), ("e", Carriere.Keur(tr.Offre?.Fee ?? 0)), ("s", Carriere.Keur(tr.Offre?.Sal ?? 0)),
                ("n", tr.Cle == "p13.nego.rompue" ? ferme : nego.Patience), ("f", p.Ct?.End ?? C.S.Season), ("m", nego.PatienceMax),
            };
        }

        /// <summary>Historique des tours : vous à droite, l'agent ou le club à gauche, avec les termes en pastilles.</summary>
        static void Dialogue(VisualElement g, Carriere C, Joueur p)
        {
            var sv = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Auto, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            sv.AddToClassList("mc-dial"); g.Add(sv);
            var ag = Agents.Par(nego.Agent);
            VisualElement der = null; int n = 0;
            foreach (var tr in nego.Tours)
            {
                bool vous = tr.Qui == "vous";
                // classe préfixée « q- » : « club » seul est la tuile 25 % de l'écran de création (.club { width: 25% }),
                // c'est elle qui rétrécissait la ligne et serrait la bulle du club à quelques caractères
                var l = El(sv, "ligne-haut", "mc-tour", "q-" + tr.Qui);
                if (!vous) l.Add(tr.Qui == "club" ? PresseUi.Ecu(C, nego.Club, 34) : new Portrait(ag?.Nom ?? T("u.mc.famille"), "#3b4659", "#8e9bb1", 34));
                var col = El(l, "col", "mc-tour-c");
                L(col, vous ? T("u.pr.vous") : tr.Qui == "club" ? C.Team(nego.Club)?.Name ?? "" : ag?.Nom ?? T("u.mc.famille"), "tiny");
                var bu = El(col, "mc-bulle", Ton(tr.Cle));
                L(bu, T(tr.Cle, Vals(C, p, tr)), "pr-bulle-t");
                if (tr.Offre != null) Termes(col, tr.Offre, tr.Cle.StartsWith("p13.club") || tr.Cle == "p13.vous.fee" || tr.Cle == "p13.vous.clause");
                if (vous) l.Add(new Ecusson(C.U().Col[0], C.U().Col[1], C.U().Short, 34) { style = { marginLeft = 10 } });
                if (n++ >= toursVus) VestiaireUi.Apparaitre(l, 60 + 140 * (n - 1 - toursVus));
                der = l;
            }
            toursVus = nego.Tours.Count;
            // jury 10 : l'en-tête de la bulle (écusson, « Pixel ») était rogné par le haut de la zone : on cale le HAUT du dernier
            // message en haut de la zone (12 px d'air), jamais son bas, quand la zone est plus basse que lui
            if (der != null)
            {
                var dd = der;
                sv.schedule.Execute(() =>
                {
                    float vue = sv.contentViewport.layout.height, y = dd.layout.y, h = dd.layout.height;
                    if (float.IsNaN(vue) || float.IsNaN(y) || vue <= 0) { sv.ScrollTo(dd); return; }
                    float bas = Mathf.Max(0, y + h - vue);
                    sv.scrollOffset = new Vector2(0, Mathf.Min(bas, Mathf.Max(0, y - 12)));
                }).StartingIn(40);
            }
        }

        static string Ton(string cle) => cle.Contains("insulte") || cle.Contains("rompu") ? "neg" : cle.Contains("accord") || cle == "p13.club.clause" ? "pos" : "neu";

        /// <summary>Termes d'une offre en pastilles (indemnité seule à l'étape club).</summary>
        static void Termes(VisualElement parent, OffreContrat o, bool club)
        {
            var e = El(parent, "ligne", "mc-termes");
            void P(string t) => L(e, t, "mc-terme");
            if (club) { P(T("u.mc.t.fee", ("e", Carriere.Keur(o.Fee)))); return; }
            P(T("u.mc.parmois", ("s", Carriere.Keur(o.Sal))));
            P(T(o.Dur > 1 ? "fen.neg.saisons" : "fen.neg.saison", ("n", o.Dur)));
            if (o.Prime > 0) P(T("u.mc.t.prime", ("e", Carriere.Keur(o.Prime))));
            if (o.Clause > 0) P(T("u.mc.t.clause", ("e", Carriere.Keur(o.Clause))));
            if (o.Ind > 0) P(T("u.mc.t.ind", ("n", o.Ind)));
            if (o.Part > 0) P(T("u.mc.t.part", ("n", o.Part)));
            if (o.Role != null) P(T("p13.role." + o.Role));
        }

        /* --- étape club --- */

        static Button FormClub(VisualElement d, Carriere C, Joueur p)
        {
            var c = El(d, "carte", "mc-form");
            L(c, T("u.mc.club.demande").ToUpperInvariant(), "b-surtitre");
            // jury 5 : quatre formats de montants sur la même fenêtre : un seul format abrégé, la valeur exacte en infobulle
            Eb.Montant(c, nego.FeeDemande, "mc-gros");
            // jury 6 : la demande gagne un écart à la valeur estimée (rouge quand le club demande plus que la valeur)
            var vl = El(c, "ligne", "eb-mc-val");
            L(vl, T("u.mc.valeur", ("v", Carriere.Keur(Carriere.Value(p)))), "tiny");
            double val = Carriere.Value(p);
            if (val > 0 && nego.FeeDemande > 0)
            {
                double ev = (nego.FeeDemande - val) / val * 100;
                var dv = Composants.Delta(vl, ev, (ev > 0 ? "+" : ev < 0 ? "−" : "") + Math.Abs(Math.Round(ev)) + " %", false);
                dv.style.marginLeft = 8; dv.tooltip = T("u.eb.mc.vsval");
            }
            var cl = C.ClauseDe(p);
            var cz = El(c, "ligne", "mc-clause");
            var cc = El(cz, "col"); cc.style.flexGrow = 1; cc.style.flexShrink = 1;
            if (cl != null)
            {
                L(cc, T("u.mc.clause", ("e", Carriere.Keur(cl.Value))), "gras", "petit").tooltip = Carriere.Eur(cl.Value);
                L(cc, T("u.mc.clause.d"), "tiny", "mute", "pr-txt");
                var bc = B(cz, T("u.mc.payer"), () => Resultat(C.PayerClause(pid)), "btn", "s", "mc-clause-b");
                if (cl.Value > (C.S.Budget ?? 0)) Eb.Off(bc, T("u.eb.manque", ("c", Carriere.Keur(cl.Value - (C.S.Budget ?? 0)))));
            }
            else L(cc, T("u.mc.pasclause"), "tiny", "mute", "pr-txt");

            // l'offre se cale en bas de la carte, juste au-dessus des boutons ; jury 18 (n° 6) : la place libre (~80 px vides entre
            // l'encart bleu et « Votre offre ») porte l'échelle de l'offre : jusqu'où elle va face à la valeur estimée et à la demande
            var esp = El(c, "col", "eb-mc-esp"); esp.style.flexGrow = 1; esp.style.minHeight = 14; esp.style.justifyContent = Justify.Center;
            double val0 = Carriere.Value(p), haut = Math.Max(1, Math.Max(nego.FeeDemande, val0) * 1.15);
            var ech = El(esp, "eb-mc-ech"); ech.tooltip = T("u.eb.mc.ech.d");
            var piste = El(ech, "eb-mc-ech-p"); var rempli = El(piste, "eb-mc-ech-r");
            void Repere(double x, string nom, bool dessus)
            {
                float pc = (float)(Math.Min(1, x / haut) * 100);
                var t = El(piste, "eb-mc-ech-t"); t.style.left = Length.Percent(pc);
                var n = L(ech, nom, "t-legende", dessus ? "eb-mc-ech-h" : "eb-mc-ech-b"); n.style.left = Length.Percent(pc);
                n.style.translate = new Translate(Length.Percent(-50), 0);
            }
            if (nego.FeeDemande > 0) Repere(nego.FeeDemande, T("u.eb.mc.ech.dem"), true);
            if (val0 > 0) Repere(val0, T("u.eb.mc.ech.val"), false);
            L(c, T("u.mc.votre.fee"), "champ-l").style.marginTop = 0;
            Label mot = null, ecart = null; Button go = null;
            double pas = Math.Max(500, Arr(nego.FeeDemande * .03, 500));
            void Maj()
            {
                double q = nego.FeeDemande > 0 ? fee / nego.FeeDemande : 1;
                int niv = q >= 1 ? 3 : q >= Carriere.CLUB_INSULTE ? 2 : 1;
                rempli.style.width = Length.Percent((float)(Math.Min(1, fee / haut) * 100));
                rempli.style.backgroundColor = niv == 3 ? Regie.Bon : niv == 2 ? Regie.Moyen : Regie.Mauvais;
                mot.text = T("u.mc.clubrep." + niv); mot.EnableInClassList("good", niv == 3); mot.EnableInClassList("warn", niv == 2); mot.EnableInClassList("bad", niv == 1);
                // écart à la demande, en direct
                double e = nego.FeeDemande > 0 ? (fee - nego.FeeDemande) / nego.FeeDemande * 100 : 0;
                ecart.text = Typo(T("u.eb.mc.ecart", ("e", (e > 0 ? "+" : e < 0 ? "−" : "") + Math.Abs(Math.Round(e)) + " %")));
                ecart.EnableInClassList("good", e >= 0); ecart.EnableInClassList("warn", e < 0);
                go.text = T("u.mc.proposer", ("e", Carriere.Keur(fee)));
                go.SetEnabled(fee <= (C.S.Budget ?? 0) && fee > 0);
                go.tooltip = fee > (C.S.Budget ?? 0) ? T("u.eb.manque", ("c", Carriere.Keur(fee - (C.S.Budget ?? 0)))) : Carriere.Eur(fee);
            }
            Stepper(c, () => fee, v => fee = v, pas, 0, Math.Max(0, C.S.Budget ?? 0), v => Carriere.Keur(v), Maj);
            // jury 6 : la prévision et l'écart sortaient de la carte sur une seule ligne : la phrase passe à la ligne, l'écart en dessous
            var pv = El(c, "col", "eb-mc-prev");
            mot = L(pv, "", "petit", "gras", "mc-prevision"); ecart = L(pv, "", "t-legende", "t-num", "eb-mc-ecart");
            L(c, T("u.mc.budget", ("b", Carriere.Keur(C.S.Budget ?? 0))) + " · " + T("u.mc.argent"), "tiny", "mute", "pr-txt").tooltip = Carriere.Eur(C.S.Budget ?? 0);
            var ac = El(pied ?? c, "col", "mc-actions", "eb-mc-pied-a");
            go = B(ac, "", Transfert, "go");
            // les deux actions secondaires côte à côte : le pied reste bas (44 + 36 px)
            var ac2 = El(ac, "ligne", "eb-mc-pied-l");
            var acc = B(ac2, T("u.mc.accepter.club", ("e", Carriere.Keur(nego.FeeDemande))), () => Resultat(C.AccepterContreOffre(pid)), "btn", "s");
            if (nego.FeeDemande > (C.S.Budget ?? 0)) Eb.Off(acc, T("u.eb.manque", ("c", Carriere.Keur(nego.FeeDemande - (C.S.Budget ?? 0)))));
            B(ac2, T("u.mc.abandon"), Abandonner, "btn", "g", "s", "rouge");
            Maj();
            return go.enabledSelf ? go : acc;
        }

        static void Transfert() => Resultat(Cr.ProposerTransfert(pid, fee));

        /* --- étape agent --- */

        static Button FormAgent(VisualElement d, Carriere C, Joueur p)
        {
            var ag = Agents.Par(nego.Agent);
            // ce que demande l'agent, à accepter d'un bouton
            var dem = El(d, "carte", "mc-dem");
            L(dem, (ag != null ? T("u.mc.dem.agent") : T("u.mc.dem.famille")).ToUpperInvariant(), "b-surtitre");
            Termes(dem, nego.Demande, false);
            double coutDem = nego.FeeAccorde + nego.Demande.Prime + Agents.CommissionDe(ag, nego.Demande.Sal);
            var dl = El(dem, "ligne"); dl.style.marginTop = 10;
            var acc = B(dl, T("u.mc.accepter", ("e", Carriere.Keur(coutDem))), () => Resultat(C.AccepterContreOffre(pid)), "btn", "s", "mc-acc");
            if (coutDem > (C.S.Budget ?? 0)) Eb.Off(acc, T("u.eb.manque", ("c", Carriere.Keur(coutDem - (C.S.Budget ?? 0)))));
            B(dl, T("u.mc.reprendre"), () => { brouillon = nego.Demande.Copie(); Fenetre_(); }, "btn", "g", "s").style.marginLeft = 8;

            // votre offre
            var c = El(d, "carte", "mc-form"); c.style.marginTop = 12;
            L(c, T("u.mc.votre.offre").ToUpperInvariant(), "b-surtitre");
            VisualElement jauge = null; Label mot = null, cout = null; Button go = null;
            void Maj()
            {
                double sc = C.ScoreContrat(p, brouillon, nego.Prolong, ag), ecart = sc - nego.Ancre;
                int niv = ecart >= .05 ? 4 : ecart >= -.05 ? 3 : ecart >= -Carriere.INSULTE ? 2 : 1;
                float pct = Mathf.Clamp01((float)((ecart + Carriere.INSULTE) / (Carriere.INSULTE + .35)));
                jauge.style.width = Length.Percent(pct * 100);
                jauge.style.backgroundColor = niv >= 4 ? Regie.Bon : niv == 3 ? Regie.Moyen : Regie.Mauvais;
                mot.text = T("u.mc.conv." + niv);
                double com = Agents.CommissionDe(ag, brouillon.Sal), tot = nego.FeeAccorde + brouillon.Prime + com;
                cout.text = T("u.mc.cout", ("f", Carriere.Keur(nego.FeeAccorde)), ("p", Carriere.Keur(brouillon.Prime)), ("c", Carriere.Keur(com)), ("t", Carriere.Keur(tot)));
                cout.EnableInClassList("bad", tot > (C.S.Budget ?? 0));
                go.SetEnabled(tot <= (C.S.Budget ?? 0));
            }
            double a = Carriere.Ask(p), v = Carriere.Value(p);
            Rang(c, T("fen.neg.salaire"), r => Stepper(r, () => brouillon.Sal, x => brouillon.Sal = x, Math.Max(50, Arr(a * .03, 50)), 50, a * 3, x => T("u.mc.parmois", ("s", Carriere.Eur(x))), Maj));
            Rang(c, T("fen.neg.duree"), r => Seg(r, new[] { 1, 2, 3 }.Select(n => (n, T(n > 1 ? "fen.neg.saisons" : "fen.neg.saison", ("n", n)))).ToList(), () => brouillon.Dur, x => brouillon.Dur = x, Maj));
            Rang(c, T("u.mc.prime"), r => Stepper(r, () => brouillon.Prime, x => brouillon.Prime = x, Math.Max(500, Arr(a * .5, 500)), 0, a * 12, x => x > 0 ? Carriere.Keur(x) : T("fen.neg.aucune"), Maj));
            var clauses = new[] { 0, 1, 1.5, 2, 3 };
            Rang(c, T("u.mc.clauselib"), r => Seg(r, clauses.Select(k => (k, k == 0 ? T("fen.neg.aucune") : Carriere.Keur(Arr(v * k, 1000)))).ToList(),
                () => clauses.OrderBy(k => Math.Abs(Arr(v * k, 1000) - brouillon.Clause)).First(), x => brouillon.Clause = Arr(v * x, 1000), Maj), T("u.mc.clauselib.d"));
            Rang(c, T("fen.neg.ind"), r => Seg(r, Carriere.CLAUSE_IND.Select(n => (n, n > 0 ? T("fen.neg.mois", ("n", n)) : T("fen.neg.aucune"))).ToList(), () => brouillon.Ind, x => brouillon.Ind = x, Maj), T("fen.neg.ind.aide"));
            Rang(c, T("fen.neg.part"), r => Seg(r, Carriere.CLAUSE_PART.Select(n => (n, n > 0 ? n + " %" : T("fen.neg.aucune"))).ToList(), () => brouillon.Part, x => brouillon.Part = x, Maj), T("fen.neg.part.aide"));
            Rang(c, T("u.mc.role"), r => Seg(r, new[] { "titulaire", "rotation", "remplacant" }.Select(k => (k, T("u.mc.role." + k))).ToList(), () => brouillon.Role, x => brouillon.Role = x, Maj), T("u.mc.role.d"));

            // convaincu ou pas : ce que l'agent pense de votre offre (sans chiffre)
            var esp = El(c, "eb-mc-esp"); esp.style.flexGrow = 1; // jury 17 (n° 6) : le verdict et le coût se calent au-dessus des boutons
            var cv = El(c, "col", "mc-conv");
            var ch = El(cv, "ligne"); L(ch, T("u.mc.conv").ToUpperInvariant(), "tiny"); Sp(ch); mot = L(ch, "", "gras", "petit");
            var jz = El(cv, "jauge", "mc-conv-j"); jauge = El(jz, "jauge-i");
            if (FondArene.Reduit) jauge.style.transitionDuration = new List<TimeValue> { new TimeValue(0) };
            L(cv, T("u.mc.conv.d"), "tiny", "mute", "pr-txt");
            cout = L(c, "", "petit", "mc-cout");
            L(c, T("u.mc.budget", ("b", Carriere.Keur(C.S.Budget ?? 0))), "tiny", "mute").tooltip = Carriere.Eur(C.S.Budget ?? 0);
            var ac = El(pied ?? c, "ligne", "mc-actions-l", "eb-mc-pied-a");
            go = B(ac, T("fen.neg.envoyer"), Contrat, "go");
            Sp(ac);
            B(ac, T("u.mc.abandon"), Abandonner, "btn", "g", "s", "rouge");
            Maj();
            return go.enabledSelf ? go : acc;
        }

        static void Contrat() => Resultat(Cr.ProposerContrat(pid, brouillon));

        static void Rang(VisualElement c, string nom, Action<VisualElement> controle, string aide = null)
        {
            var r = El(c, "ligne", "mc-rang");
            var n = L(r, nom, "mc-rang-n"); if (aide != null) n.tooltip = aide;
            var z = El(r, "ligne", "mc-rang-v");
            controle(z);
        }

        static void Stepper(VisualElement parent, Func<double> get, Action<double> set, double pas, double min, double max, Func<double, string> fmt, Action maj)
        {
            // jury 5 : « – » et « + » de 30 px : 44 px, et le pas écrit à côté (± 1 k€)
            var s = El(parent, "ligne", "mc-step", "eb-step");
            Label val = null;
            var moins = B(s, "−", () => { set(Math.Max(min, get() - pas)); val.text = Langue.Affiche(fmt(get())); val.tooltip = Carriere.Eur(get()); maj(); }, "btn", "s", "mc-step-b", "eb-step-b");
            moins.tooltip = "− " + Carriere.Keur(pas);
            val = L(s, fmt(get()), "mc-step-v"); val.tooltip = Carriere.Eur(get());
            var plus = B(s, "+", () => { set(Math.Min(Math.Max(min, max), get() + pas)); val.text = Langue.Affiche(fmt(get())); val.tooltip = Carriere.Eur(get()); maj(); }, "btn", "s", "mc-step-b", "eb-step-b");
            plus.tooltip = "+ " + Carriere.Keur(pas);
            L(s, T("u.eb.mc.pas", ("p", Carriere.Keur(pas))), "t-legende", "eb-step-pas");
        }

        static void Seg<TV>(VisualElement parent, List<(TV v, string t)> opts, Func<TV> get, Action<TV> set, Action maj)
        {
            var s = El(parent, "seg", "mc-seg");
            var bs = new List<Button>();
            foreach (var (v, t) in opts)
            {
                var vv = v; Button b = null;
                b = B(s, t, () => { set(vv); foreach (var x in bs) x.EnableInClassList("on", x == b); maj(); }, "seg-b");
                if (EqualityComparer<TV>.Default.Equals(get(), vv)) b.AddToClassList("on");
                bs.Add(b);
            }
        }

        /* --- issue --- */

        static Button Issue(VisualElement d, Carriere C, Joueur p)
        {
            var c = El(d, "carte", "mc-issue", nego.Etape == "signee" ? "ok" : "ko");
            bool ok = nego.Etape == "signee";
            L(c, ok ? "✓" : "✕", "mc-issue-i");
            L(c, T(ok ? (nego.Prolong ? "u.mc.issue.prol" : "u.mc.issue.signe") : "u.mc.issue.rompue", ("j", p.Nom), ("f", p.Ct?.End ?? C.S.Season)), "titre-2", "mc-issue-t");
            if (dernier?.Cle != null) L(c, T(dernier.Cle, dernier.Vals), "mute", "pr-txt");
            var ac = El(c, "col", "mc-actions");
            if (ok && dernier?.Annonce != null) { var id = dernier.Annonce.Id; B(ac, T("u.mc.aff.voir"), () => Affiche(id), "btn", "s"); }
            return B(ac, T("fen.fermer"), Fenetre.Fermer, "go");
        }

        static void Abandonner()
        {
            var j = Jeu.I; j.C.AbandonnerNego(pid); j.Sauver();
            Fenetre.Fermer(); j.Toast(T("u.mc.abandon.t"));
            j.Afficher(j.Courant, false);
        }

        /// <summary>Après une action : bulle d'info si elle est refusée ; sinon on sauve et la fenêtre montre le tour suivant (ou l'affiche).</summary>
        static void Resultat(ResultatNego r)
        {
            var j = Jeu.I;
            if (r == null) return;
            if (!r.Ok) { j.Toast(T(r.Cle, r.Vals)); if (r.Cle == "p13.nego.parti" || r.Cle == "p13.nego.inconnu") Fenetre.Fermer(); return; }
            dernier = r; if (r.Nego != null) nego = r.Nego;
            if (r.Issue == "contre" && nego.Etape == "club") fee = Math.Min(j.C.S.Budget ?? 0, nego.FeeDemande);
            j.Sauver();
            j.Afficher(j.Courant, false); // l'écran du dessous (budget, effectif) à jour
            if (r.Issue == "signee" && r.Annonce != null) { var id = r.Annonce.Id; Kickdrive.Spectacle.Sons.Ui("recompense"); Affiche(id, () => Fenetre_()); return; } // P26 : son de la signature
            Fenetre_();
        }
    }
}
