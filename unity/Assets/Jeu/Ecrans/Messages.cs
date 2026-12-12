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
    /// <summary>Boîte de réception en deux colonnes, filtres par rubrique, actions dans le message (vMsg du navigateur).</summary>
    public sealed class Messages : Ecran
    {
        /// <summary>Message ouvert (UI.msgSel) et filtre (UI.msgF).</summary>
        public static string Sel, Filtre = "tous";
        /// <summary>Couleur de rubrique lisible sur fond sombre : une rubrique grise (Actu, Info) passe en blanc cassé (contraste ≥ 4,5:1).</summary>
        static Color Lisible(Color c)
        {
            Color.RGBToHSV(c, out _, out float sat, out float val);
            return sat < 0.2f ? new Color32(0xdf, 0xe6, 0xf2, 0xff) : Color.Lerp(c, Color.white, 0.12f);
        }

        static readonly string[] MSGF = { "tous", "nl", "Offre", "Mercato", "Compétition", "Équipe", "Vestiaire", "Presse", "Carrière", "Académie", "Commercial", "Histoire", "Finances", "Info", "Actu", "autres" };
        /// <summary>Jury 8 (n° 34) : les filtres de rubrique totalisent « Tous » : une rubrique sans filtre à elle tombe dans « Autres ».</summary>
        static bool Autre(string cat) => cat == "autres" || Array.IndexOf(MSGF, cat) < 2;
        static bool Dans(Message m, string f) { var c = Bureau.MsgWho(m).cat; return f == "autres" ? Autre(c) : c == f; }
        /// <summary>Jury 8 (n° 36) : une couleur par rubrique, même pour celles qui étaient grises (Actu, Info).</summary>
        static Color CouleurCat((string de, Color couleur, string cat) w) =>
            w.cat == "Actu" ? new Color32(0x8f, 0xb3, 0xff, 0xff) : w.cat == "Info" ? new Color32(0xd6, 0xb9, 0x7a, 0xff) : w.couleur;
        /// <summary>Réaction du joueur à la réponse donnée à un message de vestiaire (gardée le temps de la session, pour la bulle).</summary>
        public static readonly Dictionary<string, Reponse> Reactions = new Dictionary<string, Reponse>();
        string refusArme;

        static string FNom(string k) => k == "tous" ? T("msg.f.tous") : k == "nl" ? T("msg.f.nl") : k == "Offre" ? T("msg.f.offres") : k == "Actu" ? T("msg.f.actu") : k == "autres" ? T("u.ea.ms.autres") : Casse(Bureau.MsgCatNom(k));
        static string Casse(string s) => s.Length == 0 ? s : s.Substring(0, 1) + s.Substring(1).ToLowerInvariant();
        static bool Offre(Message m) => m.Act != null && m.Act.Type == "offer" && m.Act.Done != true;
        /// <summary>Le message attend une réponse du joueur (offre, vestiaire, presse, messages du lot C).</summary>
        static bool Attend(Carriere C, Message x) => Offre(x) || VestiaireUi.Attend(x) || PresseUi.Attend(C, x) || MessagesLotC.Attend(C, x);
        static List<Message> Liste(Partie S) => S.Inbox.Where(m => Filtre == "tous" || (Filtre == "nl" ? !m.Read : Dans(m, Filtre)))
            .Select((x, i) => (x, i)).OrderBy(y => Jeu.I?.C != null && Attend(Jeu.I.C, y.x) ? 0 : !y.x.Read || lusIci.Contains(y.x.Id) ? 1 : 2).ThenBy(y => y.i).Select(y => y.x).ToList();
        static string[] Liens(string c) => c == "Mercato" ? new[] { "rec", "squad" } : c == "Offre" ? new[] { "squad" } : c == "Compétition" ? new[] { "comp" } : c == "Équipe" ? new[] { "train", "squad" } : c == "Vestiaire" ? new[] { "squad" } : c == "Presse" ? new[] { "flux" } : c == "Finances" ? new[] { "fin" } : c == "Actu" ? new[] { "world" }
            : MessagesLotC.Onglet(c) is string lc ? new[] { lc } : new string[0];

        static void Ouvrir(Partie S, string id)
        {
            var m = S.Inbox.FirstOrDefault(x => x.Id == id); if (m == null) return;
            Sel = id; if (!m.Read) { m.Read = true; lusIci.Add(id); Jeu.I.Sauver(); }
        }
        /// <summary>Messages lus pendant cette visite : ils restent à leur place (groupe des non lus) jusqu'à la sortie de l'écran.</summary>
        static readonly HashSet<string> lusIci = new HashSet<string>();

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var S = C.S; var u = C.U();
            var L0 = Liste(S);
            if (!L0.Any(m => m.Id == Sel) && L0.Count > 0) Ouvrir(S, L0[0].Id);
            var racine = El("col", "bureau", "ms-ecran");
            racine.focusable = true;
            racine.RegisterCallback<DetachFromPanelEvent>(_ => { if (!(Jeu.I?.Courant is Messages)) lusIci.Clear(); });
            Regie.Entete(racine, C, u, "msg");
            var ec = El(racine, "ecran", "col"); ec.style.overflow = Overflow.Hidden;

            int nl = S.Inbox.Count(m => !m.Read);
            var ph = El(ec, "ligne"); ph.style.marginBottom = 12;
            var pt = El(ph, "col"); pt.style.flexGrow = 1;
            // passe 26 (jury 25 : « dense, peu de hiérarchie ») : le compte (déjà sur les pastilles « Tous » et « Non lus ») passe en infobulle
            // du titre ; le message ouvert reste le point focal
            L(pt, T("onglet.msg"), "titre").tooltip = T("msg.compte", ("n", S.Inbox.Count)) + " · " + T(nl > 1 ? "msg.nonlus" : "msg.nonlu1", ("n", nl));
            if (nl > 0) B(ph, T("msg.touslus"), () => { foreach (var m in S.Inbox) m.Read = true; j.Sauver(); j.Afficher(new Messages(), false); }, "btn", "g", "s");

            var bf = El(ec, "ligne", "ms-f");
            foreach (var k in MSGF)
            {
                int c = k == "tous" ? S.Inbox.Count : k == "nl" ? nl : S.Inbox.Count(x => Dans(x, k));
                if (c == 0 && k != "tous") continue;
                var kk = k;
                var b = B(bf, "", () => { Filtre = kk; Sel = null; j.Afficher(new Messages(), false); }, "ms-fb");
                if (Filtre == k) b.AddToClassList("on");
                L(b, FNom(k)); L(b, c.ToString(), "ms-n");
            }

            // passe 13 (jury 12, n° 36) : « Qui attend une réponse ? » : les messages à répondre en tête, puis les non lus, puis les lus
            // (tri stable : l'ordre d'arrivée est gardé dans chaque groupe)
            var L1 = Liste(S);
            var boite = El(ec, "ligne-haut", "ms-boite");
            var liste = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden }; liste.AddToClassList("ms-liste"); liste.AddToClassList("carte"); boite.Add(liste);
            Densite.Sur(liste, "ms-liste"); // passe 15 (jury 13) : la liste s'arrête sur un message entier, le fondu commence sous lui
            var m0 = S.Inbox.FirstOrDefault(x => x.Id == Sel && L1.Contains(x));
            Button actif = null;
            // passe interface 6 (jury 5) : les actus du monde d'une même semaine (« Officiel : … rejoint … ») sont regroupées en un fil :
            // la plus récente reste, les autres tiennent en une ligne « + n autres actus » qui ouvre le filtre Actu
            var fils = new Dictionary<(int, int), int>();
            if (Filtre == "tous")
                foreach (var g in L1.Where(x => Bureau.MsgWho(x).cat == "Actu").GroupBy(x => (x.S, x.W)))
                    if (g.Count() >= 3) fils[g.Key] = 0;
            foreach (var x in L1)
            {
                var w = Bureau.MsgWho(x); var id = x.Id;
                if (w.cat == "Actu" && fils.TryGetValue((x.S, x.W), out var vus) && !(m0 != null && x.Id == m0.Id))
                {
                    fils[(x.S, x.W)] = vus + 1;
                    if (vus == 1)
                    {
                        int reste = L1.Count(y => y.S == x.S && y.W == x.W && Bureau.MsgWho(y).cat == "Actu") - 1;
                        var fb = B(liste, "", () => { Filtre = "Actu"; Sel = null; j.Afficher(new Messages(), false); }, "ms-l", "ea-ms-fil");
                        var pi = El(fb, "ea-ms-fil-i"); pi.Add(new Icone("world", 16));
                        // jury 7 (n° 34) : même gabarit que les autres lignes (date sur la ligne du titre, sous-texte d'une ligne)
                        var ft = El(fb, "col"); ft.style.flexGrow = 1; ft.style.flexShrink = 1; ft.style.marginLeft = 10; ft.style.overflow = Overflow.Hidden;
                        var fh = El(ft, "ligne", "ea-ms-h");
                        var fti = L(fh, T("u.ea.ms.fil", ("n", reste)), "t-corps", "t-fort", "t-une-ligne"); fti.style.flexGrow = 1;
                        L(fh, DateRel(S, x), "t-legende", "ea-ms-date");
                        Composants.Ellipse(L(ft, T("u.ea.ms.fil.d"), "t-legende", "t-une-ligne")).style.marginTop = 3;
                    }
                    if (vus >= 1) continue;
                }
                var b = B(liste, "", () => { Ouvrir(S, id); j.Afficher(new Messages(), false); }, "ms-l");
                if (!x.Read) b.AddToClassList("nl");
                if (m0 != null && x.Id == m0.Id) { b.AddToClassList("on"); actif = b; }
                // non lu : point de 8 px et titre en gras (le liseré orange reste à la sélection seule)
                var pt8 = El(b, "ea-ms-point"); if (x.Read) pt8.AddToClassList("lu"); else pt8.tooltip = T("msg.f.nl");
                Visage(b, C, x, w, 36);
                var t = El(b, "col"); t.style.flexGrow = 1; t.style.flexShrink = 1; t.style.marginLeft = 10; t.style.overflow = Overflow.Hidden;
                var h = El(t, "ligne", "ea-ms-h");
                // passe 7 (jury 6 : « Officiel : Lumus88 rejoint Cobal… ») : le sujet passe sur 2 lignes au plus, sans couper le nom propre
                // jury 8 (n° 35) : lignes de 80 et 60 px selon que le titre passait à la ligne : le sujet tient sur UNE ligne de toute la
                // largeur (texte complet en infobulle et dans la lecture), la date passe sur la ligne de la rubrique
                var ti = Composants.Ellipse(L(h, Composants.Elision(Langue.Coeur(x.Title)), "gras", "ms-t")); ti.style.flexGrow = 1; ti.style.flexShrink = 1;
                var bas = El(t, "ligne", "ea-ms-bas"); bas.style.marginTop = 4;
                // badge de rubrique en pastille teintée, texte éclairci (jury 6 : « ACTU » gris sur gris, environ 2,5:1)
                // jury 8 (n° 36) : UN style de pastille (fond teinté léger, liseré et texte de la couleur de la rubrique)
                var cc = CouleurCat(w);
                var cat = L(bas, Bureau.MsgCatNom(w.cat), "b-cat", "ea-ms-cat"); cat.style.color = Lisible(cc); cat.style.backgroundColor = Dessin.A(cc, .12f);
                cat.style.borderTopColor = cat.style.borderBottomColor = cat.style.borderLeftColor = cat.style.borderRightColor = Dessin.A(cc, .55f);
                // jury 7 (n° 35) : nom court de l'expéditeur dans la liste (« Commercial »), le nom complet en infobulle
                // jury 9 (n° 36) : « COMMERCIAL Co… » : l'expéditeur qui répète la rubrique ne s'écrit plus (nom complet en infobulle de
                // la pastille) ; un autre expéditeur garde sa place, la pastille « À répondre » ne le coupe plus (il cède en premier
                // seulement s'il est long)
                string dc = DeCourt(w.de);
                if (string.Equals(dc?.Trim(), Bureau.MsgCatNom(w.cat)?.Trim(), StringComparison.OrdinalIgnoreCase)) cat.tooltip = Bureau.MsgDeNom(w.de);
                else { var de = Composants.Ellipse(L(bas, dc, "tiny", "ea-ms-de")); de.tooltip = Bureau.MsgDeNom(w.de); }
                // « réponse attendue » ne se coupe plus en bout de ligne (« réponse atte ») : une étiquette courte qui garde sa largeur
                if (Attend(C, x))
                    L(bas, T("u.ea.ms.arep"), "tiny", "ea-ms-arep").tooltip = T("msg.reponse");
                Sp(bas);
                var dl = L(bas, DateRel(S, x), "t-legende", "ea-ms-date"); dl.tooltip = T("msg.datelong", ("s", x.S), ("n", x.W + 1));
            }
            // passe 29 (jury 28, États : « Aucun message. » en double, bloc gris vide, aucune aide) : liste vide = UN état vide illustré,
            // centré dans la zone de lecture (icône, phrase utile, action) ; la liste vide ne s'affiche pas et la lecture perd son fond
            if (L1.Count == 0) liste.style.display = DisplayStyle.None;
            if (actif != null) liste.schedule.Execute(() => liste.ScrollTo(actif)).StartingIn(20);

            // passe 30 (jury 29, « bande grise orpheline ») : boîte vide = pas de carte du tout (la classe .carte posait l'ombre et le
            // dégradé de lumière de Profondeur, dessinés sans fond ni cadre : une bande grise flottante) ; l'état vide est posé seul
            var lect = L1.Count == 0 && m0 == null ? El(boite, "ms-lect") : El(boite, "carte", "ms-lect");
            if (m0 == null)
            {
                lect.AddToClassList("vide");
                if (L1.Count == 0)
                {
                    lect.AddToClassList("ms-lect-seul");
                    VisualElement ev;
                    if (Filtre != "tous") ev = Composants.EtatVide(lect, "msg", T("msg.aucun.filtre"), T("u.ea.ms.tous"), () => { Filtre = "tous"; Sel = null; j.Afficher(new Messages(), false); });
                    // passe 30 (jury 29) : « Aller au Bureau » pointait sur la rubrique courante : l'action utile est de passer une semaine
                    // (même appel que « Une semaine » du Bureau, seulement quand aucun match ni tournoi n'attend), retour ici ensuite
                    else if (C.UserMatch() == null && S.Event == null)
                        ev = Composants.EtatVide(lect, "msg", T("u.msg.vide"), T("u.msg.vide.sem"), () => j.AvancerPuis(() => Ceremonie.Ou(() => new Messages())));
                    else ev = Composants.EtatVide(lect, "msg", T("u.msg.vide"), T("u.msg.vide.b"), () => j.Afficher(new Bureau()));
                    // passe 31 (jury 30, n° 5) : la seule action de la boîte vide (« Passer une semaine ») est le bouton principal (orange plein)
                    var evb = ev.Q<Button>(className: "ds-vide-b");
                    if (evb != null) { evb.RemoveFromClassList("btn"); evb.RemoveFromClassList("s"); evb.AddToClassList("go"); }
                }
                // des messages, aucun ouvert : une invitation courte, sans redire l'état vide de la liste
                else Composants.EtatVide(lect, "msg", T("u.msg.choisir"));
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
            c.Add(new FondBandeau(ColHex(w.couleur), "#121925", .6f));   // jury 3 : barres au milieu, plus sous la date
            // en-tête riche (passe AAA 2) : grand médaillon de l'expéditeur, son nom et sa rubrique, la date ; puis le titre,
            // ce dont parle le message (joueurs et clubs cités, cliquables) et le corps ; les actions suivent le contenu
            var tete = El(c, "ligne", "ms-tete");
            // jury 7 (n° 36) : un message de la rédaction porte le pictogramme du journal, plus la photo du joueur dont il parle
            // jury 10 (n° 73) : l'icône grise de document détonnait parmi les portraits et écussons : logo de la rédaction du jeu,
            // monogramme sur plaque, du même dessin que les logos des médias (LogoMedia)
            if (w.de == "Rédaction" && PresseUi.MediaDe(C, m) == null) LogoRedaction(tete, 72);
            else Visage(tete, C, m, w, 72);
            var dn = El(tete, "col", "ms-tete-n");
            L(dn, T("msg.de"), "tiny");
            L(dn, Bureau.MsgDeNom(w.de), "ms-exp");
            var tg = El(dn, "ligne"); tg.style.marginTop = 6;
            var cat = L(tg, Bureau.MsgCatNom(w.cat), "tag"); cat.style.color = Lisible(w.couleur); cat.style.backgroundColor = Dessin.A(w.couleur, .16f);
            if (!m.Read) L(tg, T("msg.f.nl"), "tag", "on").style.marginLeft = 6;
            Sp(tete);
            L(tete, T("msg.datelong", ("s", m.S), ("n", m.W + 1)), "tiny").style.alignSelf = Align.FlexStart;
            L(c, Composants.Elision(Langue.Coeur(m.Title)), "titre-2", "ms-titre");
            var (js, cs) = Mentions(C, m);
            if (js.Count + cs.Count > 0)
            {
                var cz = El(c, "ligne", "ms-cites");
                L(cz, T("u.msg.concerne").ToUpperInvariant(), "tiny").style.marginRight = 10;
                foreach (var pj in js.Take(3))
                {
                    var pid = pj.Id;
                    var b = B(cz, "", () => FicheJoueur.Ouvrir(pid), "ms-cite");
                    b.Add(pj.Team != null && pj.Team != S.User ? Medaillon.AvecClub(Medaillon.Joueur(pj.Id, 34), pj.Team, 34) : Medaillon.Joueur(pj.Id, 34));   // jury 3 : 34 px (écussons lisibles)
                    var tx = El(b, "col"); tx.style.marginLeft = 8;
                    L(tx, pj.Nom, "petit", "gras");
                    // passe 13 (jury 12, n° 38) : « Cobalt RC · Électron libre » se lisait comme un statut de contrat : le rôle est nommé
                    L(tx, (pj.Team != null ? C.Team(pj.Team)?.Name : T("rec.libre")) + " · " + T("u.a13.ms.role", ("r", Regie.Role(pj.Role))), "tiny");
                }
                foreach (var eq in cs.Take(3))
                {
                    var tid = eq.Id;
                    var b = B(cz, "", () => { Competition.WSel = tid; Competition.Region = eq.Region; Competition.Vue = "monde"; Regie.Ouvrir("world"); }, "ms-cite");
                    b.Add(Medaillon.Club(eq.Id, 34));
                    var tx = El(b, "col"); tx.style.marginLeft = 8;
                    L(tx, eq.Name, "petit", "gras");
                    L(tx, tid == S.User ? T("u.bur.vous") : T("u.msg.club", ("r", Coeur.Carriere.Carriere.Reg(eq.Region)?.Nom ?? eq.Region)), "tiny");
                }
            }
            L(c, Composants.Elision(Langue.Coeur(m.Body ?? "")), "ms-corps");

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

            // jury 3 : la lecture prend toute la hauteur ; entre le message et les actions (en bas), le fil des messages liés
            // (mêmes joueurs ou mêmes clubs cités), cliquables, au lieu d'un grand vide
            // passe 15 (jury 13, n° 4 : carte Lyrion qui se chevauche, dernière ligne coupée) : un message qui attend une décision
            // garde toute la hauteur pour sa carte et « Pour décider » ; le fil lié (qui se coupait au bas) cède sa place
            if (MessagesLotC.Attend(C, m) || Offre(m)) { c.AddToClassList("ea-ms-decision"); El(c, "ea-ms-ressort"); }
            else Lies(c, C, m, js, cs);
            var act = El(c, "ligne", "ms-act");
            // actions du contexte : la fiche (et le suivi) du joueur cité, puis les écrans de la rubrique
            var pc = js.FirstOrDefault();
            if (pc != null)
            {
                var pid = pc.Id;
                B(act, T("u.msg.fiche", ("j", pc.Nom)) + "  →", () => FicheJoueur.Ouvrir(pid), "btn", "s").style.marginRight = 8;
                if (pc.Team != S.User && !S.Watch.Contains(pid) && S.Watch.Count < 8)
                    B(act, T("rec.suivre"), () => { S.Watch.Add(pid); j.Sauver(); j.Toast(T("u.msg.suivi", ("j", pc.Nom))); j.Afficher(new Messages(), false); }, "btn", "g", "s").style.marginRight = 8;
            }
            foreach (var k in Liens(w.cat)) { var kk = k; B(act, T("u.ea.ms.ouvrir", ("n", T("onglet." + k))) + "  →" /* jury 11 (n° 60) : « Ouvrir Monde » */, () => Regie.Ouvrir(kk), "btn", "g", "s").style.marginRight = 8; }
            Sp(act);
            B(act, T("msg.nonlu"), () => { m.Read = false; j.Sauver(); j.Afficher(new Messages(), false); }, "btn", "g", "s");
        }

        /// <summary>
        /// Jury 3 : jusqu'à quatre autres messages qui citent les mêmes joueurs ou clubs (les plus récents d'abord, parmi les 80 derniers),
        /// chacun ouvrable d'un clic ; sinon une ligne qui le dit. Occupe la place libre entre le message et ses actions.
        /// </summary>
        static void Lies(VisualElement c, Carriere C, Message m, List<Joueur> js, List<Equipe> cs)
        {
            var z = El(c, "col", "ms-lies");
            L(z, T("u.msg.lies").ToUpperInvariant(), "tiny", "ms-lies-t");
            var lies = new List<Message>();
            if (js.Count + cs.Count > 0)
                foreach (var x in C.S.Inbox.Take(80))
                {
                    if (x == null || x.Id == m.Id) continue;
                    var (jx, cx) = Mentions(C, x);
                    if (jx.Any(js.Contains) || cx.Any(cs.Contains)) lies.Add(x);
                    if (lies.Count >= 4) break;
                }
            if (lies.Count == 0) { Composants.EtatVide(z, "msg", T("u.msg.lies.aucun")).AddToClassList("ea-ms-vide"); return; }
            foreach (var x in lies)
            {
                var id = x.Id; var w = Bureau.MsgWho(x);
                var b = B(z, "", () => { Ouvrir(C.S, id); Jeu.I.Afficher(new Messages(), false); }, "ms-lie");
                if (!x.Read) b.AddToClassList("nl");
                Visage(b, C, x, w, 30);
                var t = El(b, "col"); t.style.flexGrow = 1; t.style.flexShrink = 1; t.style.marginLeft = 10; t.style.overflow = Overflow.Hidden;
                L(t, Composants.Elision(Langue.Coeur(x.Title)), "petit", "gras", "ms-t");
                var cat = L(t, Bureau.MsgCatNom(w.cat) + " · " + Bureau.MsgDeNom(w.de), "tiny"); cat.style.color = w.couleur;
                L(b, DateRel(C.S, x), "t-legende").style.marginLeft = 8;
            }
        }

        /// <summary>Date relative en semaines de jeu (« cette semaine », « sem. dernière », « il y a 3 sem. ») ; une autre saison : « saison 1 ».</summary>
        static string DateRel(Partie S, Message m)
        {
            if (m.S != S.Season) return T("u.ea.ms.saison", ("s", m.S));
            int d = Math.Max(0, S.Week - m.W);
            return d == 0 ? T("u.ea.ms.cette") : d == 1 ? T("u.ea.ms.derniere") : T("u.ea.ms.ilya", ("n", d));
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
            // passe 13 (jury 12, n° 37) : un message de la rédaction porte son logo dans la liste comme dans la lecture
            if (w.de == "Rédaction" && PresseUi.MediaDe(C, m) == null) { LogoRedaction(p, t); return; }
            if (PresseUi.MediaDe(C, m) is string media) { p.Add(new LogoMedia(media, t)); return; }
            var j = m.Act?.Pid != null ? C.Pl(m.Act.Pid) : null;
            if (j != null) { var v = Medaillon.Joueur(j.Id, t); p.Add(m.Act.From != null && m.Act.From != C.S.User ? Medaillon.AvecClub(v, m.Act.From, t) : v); return; }
            if (m.Act?.From != null && C.Team(m.Act.From) != null) { p.Add(Medaillon.Club(m.Act.From, t)); return; }
            if (w.de == "Propriétaire" && C.U() != null) { p.Add(Medaillon.Club(C.S.User, t)); return; }
            var role = w.de == "Analyste" ? "analyst" : w.de == "Préparateur" || w.de == "Coach" ? "coach" : w.de == "Recruteur" ? "scout" : null;
            var s = role != null ? C.S.Staff.Valeurs().FirstOrDefault(x => x.Team == C.S.User && x.Role == role) : null;
            if (s != null) { p.Add(Medaillon.Staff(s.Id, t)); return; }
            // passe AAA 2 : plus d'avatars-lettres (« A », « I ») : le joueur ou le club dont parle le message (actu du monde, vie de groupe),
            // le blason du club pour la direction, sinon le pictogramme de la rubrique
            var (js, cs) = Mentions(C, m);
            if (js.Count > 0) { var v = Medaillon.Joueur(js[0].Id, t); p.Add(js[0].Team != null && js[0].Team != C.S.User ? Medaillon.AvecClub(v, js[0].Team, t) : v); return; }
            if (cs.Count > 0) { p.Add(Medaillon.Club(cs[0].Id, t)); return; }
            if (w.de == "Direction" && C.U() != null) { p.Add(Medaillon.Club(C.S.User, t)); return; }
            Pastille(p, w.couleur, w.cat, t);
        }

        /// <summary>Nom court de l'expéditeur pour la liste (u.ea.ms.de.court.&lt;clé&gt; quand il existe).</summary>
        static string DeCourt(string w)
        {
            var nom = Bureau.MsgDeNom(w);
            return w == "Manager commercial" && Langue.Existe("u.ea.ms.de.commercial") ? T("u.ea.ms.de.commercial") : nom;
        }

        /// <summary>Logo de la rédaction (actus du monde) : plaque « pr-logo » comme les médias, monogramme « Ré ».</summary>
        internal static VisualElement LogoRedaction(VisualElement p, float t)
        {
            var e = El(p, "pr-logo", "ea-logo-redac"); e.style.width = t; e.style.height = t; e.style.flexShrink = 0;
            float r = Mathf.Max(4, t * .22f);
            e.style.borderTopLeftRadius = r; e.style.borderTopRightRadius = r; e.style.borderBottomLeftRadius = r; e.style.borderBottomRightRadius = r;
            // jury 11 (n° 59) : le monogramme « Ré » se lisait comme des initiales (seul expéditeur sans visuel) : pictogramme de journal
            e.style.alignItems = Align.Center; e.style.justifyContent = Justify.Center;
            e.Add(new Icone("journal", Mathf.Round(t * .56f)));
            e.tooltip = Bureau.MsgDeNom("Rédaction");
            return e;
        }

        static void Pastille(VisualElement p, Color c, string cat, float t, string icone)
        {
            var e = El(p, "ms-pi"); e.style.width = t; e.style.height = t; e.style.backgroundColor = Dessin.A(c, .16f); e.style.borderTopColor = e.style.borderBottomColor = e.style.borderLeftColor = e.style.borderRightColor = Dessin.A(c, .5f);
            var i = new Icone(icone, Mathf.Round(t * .5f)); i.style.color = c; e.Add(i);
        }

        static void Pastille(VisualElement p, Color c, string cat, float t)
        {
            var e = El(p, "ms-pi"); e.style.width = t; e.style.height = t; e.style.backgroundColor = Dessin.A(c, .16f); e.style.borderTopColor = e.style.borderBottomColor = e.style.borderLeftColor = e.style.borderRightColor = Dessin.A(c, .5f);
            var i = new Icone(PICTOS.TryGetValue(cat, out var ic) ? ic : "msg", Mathf.Round(t * .5f)); i.style.color = c; e.Add(i);
        }

        static readonly Dictionary<string, string> PICTOS = new Dictionary<string, string>
        {
            ["Actu"] = "world", ["Info"] = "home", ["Compétition"] = "comp", ["Mercato"] = "rec", ["Offre"] = "rec", ["Finances"] = "fin", ["Équipe"] = "train",
            ["Vestiaire"] = "squad", ["Presse"] = "flux", ["Carrière"] = "carr", ["Académie"] = "acad", ["Commercial"] = "com", ["Histoire"] = "hist",
        };

        /// <summary>
        /// Joueurs et clubs dont parle un message : ceux de son action (joueur, club qui fait l'offre), puis les noms cités dans le titre
        /// et le corps (pseudo ou nom de club en mot entier, les plus longs d'abord). Gardé par message le temps de la session.
        /// </summary>
        static readonly Dictionary<string, (List<Joueur>, List<Equipe>)> mentions = new Dictionary<string, (List<Joueur>, List<Equipe>)>();
        static Carriere mentionsDe;

        static (List<Joueur> js, List<Equipe> cs) Mentions(Carriere C, Message m)
        {
            if (mentionsDe != C) { mentions.Clear(); mentionsDe = C; }
            string cle = m.Id + "|" + (m.Title ?? "").Length;
            if (mentions.TryGetValue(cle, out var r)) return r;
            var js = new List<Joueur>(); var cs = new List<Equipe>();
            if (m.Act?.Pid != null && C.Pl(m.Act.Pid) is Joueur pa) js.Add(pa);
            if (m.Act?.From != null && C.Team(m.Act.From) is Equipe ea) cs.Add(ea);
            string txt = " " + (m.Title ?? "") + " " + (m.Body ?? "") + " ";
            bool Mot(string nom)
            {
                if (string.IsNullOrEmpty(nom) || nom.Length < 3) return false;
                int i = txt.IndexOf(nom, StringComparison.Ordinal);
                while (i >= 0)
                {
                    char a = txt[i - 1], b = i + nom.Length < txt.Length ? txt[i + nom.Length] : ' ';
                    if (!char.IsLetterOrDigit(a) && !char.IsLetterOrDigit(b)) return true;
                    i = txt.IndexOf(nom, i + 1, StringComparison.Ordinal);
                }
                return false;
            }
            try
            {
                foreach (var t in C.S.Teams.Valeurs().OrderByDescending(x => x.Name?.Length ?? 0))
                    if (cs.Count < 3 && !cs.Contains(t) && Mot(t.Name)) { cs.Add(t); txt = txt.Replace(t.Name, " "); }
                foreach (var p in C.S.Players.Valeurs())
                    if (js.Count < 3 && !js.Contains(p) && Mot(p.Nom)) js.Add(p);
            }
            catch (Exception e) { Debug.LogException(e); }
            r = (js, cs); mentions[cle] = r;
            return r;
        }

        static string ColHex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
    }
}
