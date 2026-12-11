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
    /// Création de carrière en 4 étapes (js/ecrans/accueil.js, renderSetup, #146) : le manager, le club, l'offre du président, la signature.
    /// La négociation utilise un hasard d'affichage (Math.random dans le navigateur), jamais celui de la partie.
    /// </summary>
    public sealed class Creation : Ecran
    {
        sealed class Nego { public string Tid; public int Pat = 3, Dur; public double Sal, Conf = 60; public HashSet<string> Done = new HashSet<string>(); public List<(char w, string t)> Log = new List<(char, string)>(); }

        public int Etape = 1;
        /// <summary>Capture des PR : nom de manager déjà saisi.</summary>
        public bool Demo;
        /// <summary>Capture des PR (P24) : un pack proposé au choix du monde sans passer par le dossier Packs.</summary>
        public PackMonde PackDemo;
        string man = "", reg = "EU", tid, nom = "";
        bool signe;
        Nego neg;
        static readonly System.Random alea = new System.Random();

        Carriere C => Jeu.I.C;

        List<Equipe> Clubs() => C.S.Teams.Valeurs().Where(t => t.Region == reg).OrderBy(t => t.Rep).Take(8).ToList();

        Equipe Club()
        {
            var ts = Clubs();
            if (tid == null || !ts.Any(t => t.Id == tid)) tid = ts[1].Id;
            return C.S.Teams[tid];
        }

        static string Virg(double v) { var s = Carriere.NombreJs(v); return Langue.Code == "fr" ? s.Replace('.', ',') : s; }
        string NomM => string.IsNullOrWhiteSpace(man) ? T("acc.manager") : man.Trim();
        string NomC(Equipe t) => string.IsNullOrWhiteSpace(nom) ? t.Name : nom.Trim();
        string Saisons(int n) => n > 1 ? T("u.crea.saisons", ("n", n)).Replace("(s)", "s") : T("u.crea.saison1");

        Nego Neg(Equipe t)
        {
            if (neg != null && neg.Tid == t.Id) return neg;
            neg = new Nego { Tid = t.Id, Dur = t.Rep < 30 ? 1 : 2, Sal = Carriere.SalMgr(t.Rep) };
            neg.Log.Add(('p', T("u.crea.bienvenue", ("c", NomC(t)))));
            return neg;
        }

        double ConfDepart(Nego n) => n.Conf + (n.Done.Count > 0 ? 0 : 5);

        void Demander(string k)
        {
            var t = Club(); var n = Neg(t); if (n.Pat <= 0 || n.Done.Contains(k)) return;
            n.Pat--; n.Done.Add(k); n.Log.Add(('m', T(k == "sal" ? "u.crea.ask.sal" : "u.crea.ask.dur")));
            bool ok = alea.NextDouble() < (k == "sal" ? .5 : .6) + n.Pat * .08;
            if (ok && k == "sal") { n.Sal = System.Math.Round(n.Sal * 1.2 * 10, System.MidpointRounding.AwayFromZero) / 10; n.Conf -= 4; n.Log.Add(('p', T("u.crea.ok.sal", ("s", Virg(n.Sal))))); }
            else if (ok) { n.Dur = System.Math.Min(3, n.Dur + 1); n.Conf -= 3; n.Log.Add(('p', T("u.crea.ok.dur", ("d", n.Dur)))); }
            else { n.Conf -= 2; n.Log.Add(('p', T(k == "sal" ? "u.crea.non.sal" : "u.crea.non.dur"))); }
            if (n.Pat <= 0) n.Log.Add(('p', T("u.crea.fin")));
            Rafraichir();
        }

        /// <summary>La carrière commence (formulaire « setup » du navigateur) : startCareer avec le contrat négocié.</summary>
        public void Commencer()
        {
            if (Demo && string.IsNullOrEmpty(man)) man = "Tim";
            var t = Club(); var n = Neg(t);
            C.StartCareer(t.Id, new OptionsCarriere { Man = NomM, Name = (nom ?? "").Trim(), Conf = ConfDepart(n), Contrat = new ContratManager { Dur = n.Dur, Sal = n.Sal, S = C.S.Season } });
            Jeu.I.Sauver();
        }

        void Aller(int k) { Etape = k; Jeu.I.Afficher(this); }

        public override VisualElement Construire()
        {
            if (Demo && string.IsNullOrEmpty(man)) man = "Tim";
            if (PackDemo != null && C.S.Pack == null && !Jeu.I.CarriereEnCours) Jeu.I.MondeAvecPack(PackDemo);
            var racine = El("plein");
            var fond = new FondArene(); racine.Add(fond);
            // passe interface 6 (jury : le filigrane « CARRIÈRE » passait sous le bord de la fenêtre) : plus de mot géant
            var crea = El(racine, "crea");
            var box = El(crea, "verre", "crea-box");

            var haut = El(box, "ligne");
            haut.Add(new LogoJeu(26));
            Sp(haut);
            B(haut, T("u.crea.menu"), () => Jeu.I.Afficher(new Accueil()), "btn", "g", "s");

            var et = El(box, "crea-et");
            string[] noms = { T("u.crea.et1"), T("u.crea.et2"), T("u.crea.et3"), T("u.crea.et4") };
            for (int i = 0; i < 4; i++)
            {
                int k = i + 1; VisualElement e;
                if (k < Etape && !signe) e = B(et, "", () => Aller(k), "et"); else e = El(et, "et");
                e.AddToClassList(k < Etape ? "fait" : k == Etape ? "on" : "a-venir");
                // étape faite : coche ; chaque étape dit son état sous son nom (fait, en cours, à venir)
                L(e, k < Etape ? "✓" : k.ToString(), "et-n");
                var tx = El(e, "col", "ea-crea-et-t"); tx.style.flexShrink = 1; tx.style.minWidth = 0;
                Composants.Ellipse(L(tx, noms[i], "et-l"));
                L(tx, T(k < Etape ? "u.ea.crea.fait" : k == Etape ? "u.ea.crea.encours" : "u.ea.crea.avenir"), "t-legende", "ea-crea-et-e");
            }

            var corps = El(box, "crea-corps");
            var t = Club();
            if (Etape == 1) Etape1(corps);
            else if (Etape == 2) Etape2(corps, t);
            else if (Etape == 3) Etape3(corps, t);
            else Etape4(corps, t, racine);
            return racine;
        }

        VisualElement Nav(VisualElement p, int prec, int suiv, string lbl)
        {
            var n = El(p, "crea-nav");
            if (prec > 0) B(n, T("u.crea.retour"), () => Aller(prec), "btn", "g");
            Sp(n);
            if (suiv > 0)
            {
                var go = B(n, lbl + "  →", () => Aller(suiv), "go"); NavManette.FocusDiffere(go);
                // sans souris : bas dans un champ de texte (nom du manager, du club) mène au bouton suivant
                foreach (var tf in p.Query<TextField>().ToList()) NavManette.SortieChamp(tf, go);
            }
            return n;
        }

        void Etape1(VisualElement p)
        {
            var dc = El(p, "deux-col", "ea-crea-dc");
            var g = El(dc, "col", "ea-crea-g"); // jury 7 (n° 103) : formulaire centré dans la hauteur de la licence
            L(g, T("u.crea.qui"), "titre");
            L(g, T("u.crea.qui.d"), "mute");
            L(g, T("u.crea.nom"), "champ-l").style.marginTop = 18;
            var champ = new TextField { value = man, maxLength = 24 }; champ.AddToClassList("champ"); Composants.Exemple(champ, T("u.crea.nom.ph")); g.Add(champ);
            L(g, T("u.crea.region"), "champ-l").style.marginTop = 18;
            var seg = El(g, "seg");
            foreach (var r in new[] { "EU", "NA" })
            {
                var b = B(seg, T("u.reg." + r), () => { reg = r; tid = null; Rafraichir(); }, "seg-b");
                if (reg == r) b.AddToClassList("on");
            }

            Monde(g);
            // jury 8 : colonne gauche vide sous 680 px : la suite du parcours en trois repères (club, offre, signature)
            var suite = El(g, "col", "ea-crea-suite");
            L(suite, T("u.ea.crea.suite").ToUpperInvariant(), "t-surtitre");
            for (int k = 2; k <= 4; k++)
            {
                var r = El(suite, "ligne", "ea-crea-suite-l");
                L(r, k.ToString(), "ea-crea-suite-n");
                // passe 27 (diag : 4 textes de deux lignes dans des boîtes de 37–40 px) : une ligne courte, la phrase complète en
                // infobulle ; la rangée ne rétrécit plus en hauteur (elle prend toujours la hauteur de son texte)
                var sl = L(r, T("u.ea.crea.suite." + k + ".c"), "t-legende", "t-retour"); sl.style.flexShrink = 1; sl.style.minWidth = 0;
                r.tooltip = T("u.ea.crea.suite." + k);
            }

            // licence de manager : un héros (blason de 96 px, nom en titre d'écran), surtitre en capitales
            var lic = El(dc, "licence", "ea-licence");
            var lh = El(lic, "ligne", "ea-lic-tete"); lh.Add(new Ecusson("#2f80ff", "#151c28", "", 96));
            var lt = El(lh, "col", "ea-lic-t");
            L(lt, T("u.crea.licence").ToUpperInvariant(), "t-surtitre");
            var ln = L(lt, string.IsNullOrEmpty(man) ? T("u.crea.votrenom") : man, "lic-nom");
            L(lt, T("u.ea.crea.lic.d"), "t-legende");
            // passe 27 (jury 26 : point focal) : le nom du manager est le héros de l'étape, en afficheur (56 px) tant qu'il est court
            // (≤ 10 caractères, une ligne dans la licence) ; plus long, il garde le titre d'écran (36 px) et passe sur deux lignes
            void Taille() => ln.EnableInClassList("ea-lic-nom-xl", !string.IsNullOrEmpty(man) && man.Trim().Length <= 10);
            Taille();
            champ.RegisterValueChangedCallback(e => { man = e.newValue; ln.text = string.IsNullOrEmpty(man) ? T("u.crea.votrenom") : man; Taille(); });
            Ligne(lic, T("u.crea.l.region"), T("u.reg." + reg));
            Ligne(lic, T("u.crea.l.exp"), T("u.crea.debutant"));
            Ligne(lic, T("u.crea.l.monde"), C.S.Pack != null ? C.S.Pack.Nom : T("u.crea.monde.origine"));
            var rr = Ligne(lic, T("u.crea.l.rep"), ""); rr.Remove(rr[1]); var et = new Etoiles(1, 5, 16); rr.Add(et); rr.AddToClassList("ea-cc-centre");
            // jury 6 : la moitié droite était vide sous la licence : aperçu de la région choisie (clubs, niveau, premier tournoi)
            var dansReg = C.S.Teams.Valeurs().Where(x => x.Region == reg).ToList();
            if (dansReg.Count > 0)
            {
                Ligne(lic, T("u.ea.crea.l.clubs"), dansReg.Count.ToString());
                Ligne(lic, T("u.ea.crea.l.niveau"), T("u.ea.crea.niveau", ("a", dansReg.Min(x => C.M.TeamOvr(x))), ("b", dansReg.Max(x => C.M.TeamOvr(x)))));
            }
            var nx = Bureau.NextInfo(C.S);
            if (nx != null) Ligne(lic, T("u.ea.crea.l.tournoi"), T("u.ea.crea.tournoi", ("e", Regie.Semaine(nx.Value.i.L)), ("s", nx.Value.w + 1)));
            // jury 9 (n° 70) : 180 px vides sous « Premier tournoi » : les trois favoris de la région (écusson, nom, niveau d'équipe,
            // le même chiffre qu'au Bureau), ceux qu'il faudra aller chercher
            if (dansReg.Count >= 3)
            {
                var fv = El(lic, "col", "ea-lic-fav");
                Composants.Section(fv, T("u.ea.crea.favoris"));
                foreach (var x in dansReg.OrderByDescending(x => C.M.TeamOvr(x)).Take(3))
                {
                    var r = El(fv, "ligne", "ea-lic-fav-l");
                    r.Add(new Ecusson(x.Col[0], x.Col[1], x.Short, 28));
                    var nm = Composants.Ellipse(L(r, x.Name, "t-corps")); nm.style.flexGrow = 1; nm.style.flexShrink = 1; nm.style.marginLeft = 10;
                    // jury 10 (n° 31) : 81 ici, 86 au Bureau : même source (TeamOvr), mais avant le mercato des IA ; la date est écrite
                    Composants.PastilleNote(r, C.M.TeamOvr(x)); r.tooltip = T("u.ea.crea.niveau.bulle");
                }
                // jury 11 (n° 41) : 81 ici et 86 au Bureau restait contradictoire avec la seule infobulle : l'écart est écrit sous la liste
                // passe 26 : une ligne courte (la phrase complète en infobulle de la liste)
                L(fv, T("u.ea.crea.niveau.mercato.c"), "t-legende", "t-retour", "ea-lic-merc").tooltip = T("u.ea.crea.niveau.mercato");
                fv.tooltip = T("u.ea.crea.niveau.mercato");
            }
            Nav(p, 0, 2, T("u.crea.choisir"));
        }

        /// <summary>
        /// Choix du monde (P24) : le monde d'origine ou un pack valide du dossier Packs. Le monde est refait avec la même graine puis le pack
        /// appliqué, avant le choix du club ; un pack refusé laisse le monde d'origine et dit pourquoi.
        /// </summary>
        void Monde(VisualElement g)
        {
            var options = new List<PackMonde> { null };
            if (PackDemo != null) options.Add(PackDemo);
            options.AddRange(PacksLocaux.Packs().Where(f => f.Valide).Select(f => f.Pack));
            int i = C.S.Pack == null ? 0 : Math.Max(0, options.FindIndex(x => x != null && x.Id == C.S.Pack.Id && x.Empreinte() == C.S.Pack.Empreinte));
            void Choisir(int d)
            {
                var pk = options[((i + d) % options.Count + options.Count) % options.Count];
                var err = Jeu.I.MondeAvecPack(pk);
                if (err.Count > 0) Jeu.I.Toast(err[0].Texte());
                tid = null; Rafraichir();
            }
            L(g, T("u.crea.monde"), "champ-l").style.marginTop = 18;
            var l = El(g, "ligne", "crea-monde");
            // jury 6 : les pictos « ◀ ▶ » n'existaient pas dans la police (illisibles) : chevrons dessinés de 20 px
            EcransA.Icones();
            var moins = B(l, "", () => Choisir(-1), "btn", "g", "s", "ea-chev"); moins.Add(new Icone("ea-chev-g", 20));
            var n = El(l, "col"); n.style.flexGrow = 1; n.style.marginLeft = 10; n.style.marginRight = 10;
            var pc = options[i];
            L(n, pc == null ? T("u.crea.monde.origine") : pc.Nom, "gras");
            L(n, pc == null ? T("u.crea.monde.origine.d") : T("u.crea.monde.pack", ("c", pc.Clubs.Count), ("j", pc.Joueurs.Count)), "tiny");
            var plus = B(l, "", () => Choisir(1), "btn", "g", "s", "ea-chev"); plus.Add(new Icone("ea-chev-d", 20));
            moins.tooltip = T("u.ea.crea.monde.prec"); plus.tooltip = T("u.ea.crea.monde.suiv");
            // jury 7 (n° 102) : chevron seul (plus de cadenas collé au chevron dans 34 px) ; le cadenas va sur le monde lui-même
            if (options.Count <= 1)
            {
                foreach (var b in new[] { moins, plus }) { b.SetEnabled(false); b.AddToClassList("ds-off"); b.AddToClassList("ea-chev-off"); b.tooltip = T("u.ea.crea.monde.seul"); }
                l.tooltip = T("u.ea.crea.monde.seul");
                // jury 8 : le cadenas seul dans le coin ne disait rien : la raison écrite sous le sélecteur, cadenas en tête de ligne
                var why = El(g, "ligne", "ea-crea-why");
                var cad = new Icone("cadenas", 16); cad.AddToClassList("ea-crea-why-i"); why.Add(cad);
                var wl = L(why, T("u.ea.crea.monde.seul.c"), "t-legende", "t-retour"); wl.style.flexShrink = 1; wl.style.minWidth = 0;
                why.tooltip = T("u.ea.crea.monde.seul");
            }
        }

        /// <summary>Texte en gras (texte enrichi d'UI Toolkit) ; les chevrons tapés par le joueur sont neutralisés.</summary>
        static string G(string v) => "<b>" + (v ?? "").Replace("<", "<noparse><</noparse>") + "</b>";

        static VisualElement Ligne(VisualElement p, string k, string v)
        {
            var l = El(p, "cc-l"); L(l, k, "cc-k"); L(l, v, "cc-v"); return l;
        }

        void Etape2(VisualElement p, Equipe sel)
        {
            var ts = Clubs();
            L(p, T("u.crea.club"), "titre");
            L(p, T("u.crea.club.d", ("n", ts.Count)), "mute");
            var grille = El(p, "clubs");
            int i = 0;
            foreach (var c in ts)
            {
                var id = c.Id;
                var b = B(grille, "", () => { tid = id; Rafraichir(); }, "club");
                var cin = El(b, "club-in");
                if (c.Id == sel.Id) { b.AddToClassList("on"); var col = Dessin.Couleur(c.Col[0], Dessin.Club); cin.style.borderTopColor = col; cin.style.borderBottomColor = col; cin.style.borderLeftColor = col; cin.style.borderRightColor = col; }
                var h = El(cin, "ligne"); h.Add(new Ecusson(c.Col[0], c.Col[1], c.Short, 48)); Sp(h); Note(h, C.M.TeamOvr(c));
                L(cin, c.Name, "club-n");
                L(cin, T("u.crea.rep", ("r", c.Rep)) + " · " + T("u.crea.budget", ("b", Carriere.Keur(c.Budget))), "tiny").style.letterSpacing = 0;
                L(cin, string.Join(" · ", c.Starters.Select(x => C.S.Players[x].Nom)), "petit").style.marginTop = 6;
                L(cin, Langue.Coeur(C.ObjFor(c).Text), "club-obj");
                // cascade d'entrée (30 ms)
                if (!FondArene.Reduit) { b.style.opacity = 0; int d = 30 * i; b.schedule.Execute(() => b.style.opacity = 1).StartingIn(20 + d); b.style.transitionProperty = new List<StylePropertyName> { "opacity" }; b.style.transitionDuration = new List<TimeValue> { new TimeValue(200, TimeUnit.Millisecond) }; }
                i++;
            }
            L(p, T("u.crea.renommer"), "champ-l").style.marginTop = 6;
            var champ = new TextField { value = nom, maxLength = 28 }; champ.AddToClassList("champ"); Composants.Exemple(champ, T("u.crea.garder", ("n", sel.Name))); p.Add(champ);
            champ.RegisterValueChangedCallback(e => nom = e.newValue);
            Nav(p, 1, 3, T("u.crea.president"));
            // sans souris : haut dans le champ du nom remonte au club choisi (#385)
            var choisi = grille.Query<Button>(className: "on").First() ?? grille.Query<Button>().First();
            NavManette.SortieChamp(champ, null, choisi);
        }

        void Etape3(VisualElement p, Equipe t)
        {
            var n = Neg(t); bool fin = n.Pat <= 0;
            var dc = El(p, "deux-col");
            var chat = El(dc, "chat");
            var h = El(chat, "ligne"); h.Add(new Ecusson(t.Col[0], t.Col[1], t.Short, 48));
            var hn = El(h, "col"); hn.style.marginLeft = 12;
            L(hn, T("u.crea.pres.de", ("c", NomC(t)))).AddToClassList("gras");
            var pat = El(hn, "ligne"); L(pat, T("u.crea.patience"), "tiny").style.letterSpacing = 0;
            for (int i = 0; i < 3; i++) { var d = El(pat, "pat"); if (i < n.Pat) d.AddToClassList("on"); }
            var log = new ScrollView(ScrollViewMode.Vertical); log.AddToClassList("chat-log"); chat.Add(log);
            for (int i = 0; i < n.Log.Count; i++)
            {
                var (w, txt) = n.Log[i];
                var bl = L(log, txt, "bulle", w == 'm' ? "m" : "p");
                if (i >= n.Log.Count - 2 && n.Log.Count > 1 && !FondArene.Reduit) { bl.AddToClassList("neuf"); int d = (i - (n.Log.Count - 2)) * 350; bl.schedule.Execute(() => bl.RemoveFromClassList("neuf")).StartingIn(30 + d); }
            }
            log.schedule.Execute(() => log.scrollOffset = new Vector2(0, 99999)).StartingIn(40);
            var act = El(chat, "ligne", "chat-act");
            B(act, T("u.crea.btn.sal"), () => Demander("sal"), "btn", "g").SetEnabled(!fin && !n.Done.Contains("sal"));
            B(act, T("u.crea.btn.dur"), () => Demander("dur"), "btn", "g").SetEnabled(!fin && !n.Done.Contains("dur"));

            var of = El(dc, "offre");
            L(of, T("u.crea.offre"), "tiny"); L(of, NomC(t), "titre-2");
            Ligne(of, T("u.crea.l.duree"), Saisons(n.Dur));
            Ligne(of, T("u.crea.l.salaire"), T("u.crea.kmois", ("s", Virg(n.Sal))));
            Ligne(of, T("u.crea.l.budget"), Carriere.Keur(t.Budget));
            Ligne(of, T("u.crea.l.objectif"), Langue.Coeur(C.ObjFor(t).Text));
            double conf = ConfDepart(n);
            var cr = El(of, "ligne"); cr.style.marginTop = 14; L(cr, T("u.crea.confiance"), "petit"); Sp(cr); L(cr, Carriere.NombreJs(conf), "chiffre");
            var barre = El(of, "barre"); var bi = El(barre, "barre-in"); bi.style.width = Length.Percent((float)conf);
            if (conf < 50) bi.style.backgroundColor = (Color)new Color32(0xff, 0xc5, 0x3d, 0xff);
            L(of, (n.Done.Count > 0 ? T("u.crea.conf.use") : T("u.crea.conf.bonus")) + " " + T("u.crea.conf.seuil"), "mute", "petit");
            Nav(p, 2, 4, T("u.crea.accepter"));
        }

        void Etape4(VisualElement p, Equipe t, VisualElement racine)
        {
            var n = Neg(t);
            var ct = El(p, "contrat");
            var h = El(ct, "ligne"); h.Add(new Ecusson(t.Col[0], t.Col[1], t.Short, 56));
            var hn = El(h, "col"); hn.style.marginLeft = 14; L(hn, T("u.crea.contrat"), "ct-t"); L(hn, NomC(t), "ct-c");
            Sp(h); L(h, T("u.crea.saison", ("s", C.S.Season)), "ct-t");
            L(ct, T("u.crea.entre", ("c", G(NomC(t))), ("m", G(NomM))), "ct-p").style.marginTop = 16;
            L(ct, "1. " + T("u.crea.art1", ("d", G(Saisons(n.Dur)))), "ct-p");
            L(ct, "2. " + T("u.crea.art2", ("s", G(Virg(n.Sal)))), "ct-p");
            L(ct, "3. " + T("u.crea.art3", ("b", G(Carriere.Keur(t.Budget)))), "ct-p");
            L(ct, "4. " + T("u.crea.art4", ("o", G(Langue.Coeur(C.ObjFor(t).Text)))), "ct-p");
            var sig = El(ct, "ct-sig");
            var s1 = El(sig, "col"); var z1 = El(s1, "sig-z"); var sigM = L(z1, NomM, "sig"); L(s1, T("u.crea.le.manager"), "ct-t").style.marginTop = 4;
            var s2 = El(sig, "col"); var z2 = El(s2, "sig-z"); var sigP = L(z2, T("u.crea.le.president"), "sig"); L(s2, T("u.crea.pour.club"), "ct-t").style.marginTop = 4;
            var tampon = L(ct, T("u.crea.officiel"), "tampon"); tampon.pickingMode = PickingMode.Ignore;

            var nav = El(p, "crea-nav");
            if (!signe)
            {
                B(nav, T("u.crea.retour"), () => Aller(3), "btn", "g"); Sp(nav);
                NavManette.FocusDiffere(B(nav, T("u.crea.signer"), Signer, "go"));
                return;
            }
            Sp(nav);
            var go = B(nav, T("u.crea.commencer") + "  →", () => { Commencer(); Jeu.I.Afficher(new Bureau()); }, "go");
            bool r = FondArene.Reduit;
            void Plus(VisualElement e, string c, int ms) { if (r) e.AddToClassList(c); else e.schedule.Execute(() => e.AddToClassList(c)).StartingIn(ms); }
            Plus(sigM, "vue", 60); Plus(sigP, "vue", 520); Plus(tampon, "vu", 1050);
            var flash = L(racine, T("u.crea.flash", ("m", NomM), ("c", NomC(t))), "flash"); flash.pickingMode = PickingMode.Ignore;
            Plus(flash, "vu", 1400);
            flash.schedule.Execute(() => flash.RemoveFromClassList("vu")).StartingIn(r ? 2500 : 3800);
            if (!r) racine.schedule.Execute(() => racine.Add(new Confettis(Dessin.Couleur(t.Col[0], Dessin.Club), Dessin.Couleur(t.Col[1], Dessin.Bleu)))).StartingIn(1400);
            NavManette.FocusDiffere(go);
        }

        /// <summary>Signature : animation du stylo, du tampon et des confettis, puis « Commencer la carrière ».</summary>
        public void Signer() { signe = true; Rafraichir(); }
    }
}
