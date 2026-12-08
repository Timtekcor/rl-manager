using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Kickdrive.EnLigne.Spectacle;

namespace Kickdrive.EnLigne.Jeu
{
    /// <summary>
    /// Démonstration HORS LIGNE de l'onglet Liste d'amis : faux amis, fausses réponses, faux défi joué en local.
    /// Aucun compte, aucune connexion : sert à voir et régler l'interface (UI/ListeAmis.uxml) sans Steam ni UGS.
    /// À poser à la place de ListeAmisVue sur l'objet qui porte l'UIDocument. Ne pas livrer dans le jeu.
    /// </summary>
    public sealed class ListeAmisDemo : MonoBehaviour, IOngletSocial
    {
        sealed class FauxAmi { public string Id, Pseudo, Activite; public Dispo Dispo; }
        enum Onglet { Amis, Demandes, Bloques }

        readonly List<FauxAmi> _amis = new List<FauxAmi>
        {
            new FauxAmi { Id = "a1", Pseudo = "Nova_12#2048", Dispo = Dispo.EnLigne, Activite = "Dans les menus" },
            new FauxAmi { Id = "a2", Pseudo = "Turbo_77#4821", Dispo = Dispo.EnMatch, Activite = "En match contre Orbit" },
            new FauxAmi { Id = "a3", Pseudo = "Kestrel#0931", Dispo = Dispo.Absent, Activite = "Absent" },
            new FauxAmi { Id = "a4", Pseudo = "Pixel.Fox#7710", Dispo = Dispo.HorsLigne },
        };
        readonly List<FauxAmi> _demandes = new List<FauxAmi> { new FauxAmi { Id = "d1", Pseudo = "Rafale#5555" } };
        readonly List<FauxAmi> _envoyees = new List<FauxAmi>();
        readonly List<FauxAmi> _bloques = new List<FauxAmi>();
        readonly Dictionary<string, Conversation> _conv = new Dictionary<string, Conversation>();
        readonly List<(float quand, Action quoi)> _plus_tard = new List<(float, Action)>();
        readonly LimiteDebit _limite = new LimiteDebit(5, 10_000);
        readonly IMoteurMatch _moteur = new MoteurSimplifie();
        readonly EquipePubliee _moi = Equipe("Moi", 82, 76, 71, "Vortex", "Blaze", "Orion"), _lui = Equipe("Ami", 79, 80, 74, "Comet", "Rook", "Zephyr");

        VisualElement _racine, _colListe, _colConv, _menu, _rapides, _pastille;
        ScrollView _liste, _bulles;
        Label _moiLbl, _etat, _note, _convNom, _convActivite, _convStatut;
        TextField _champAjout, _champMessage;
        Button _ongletAmis, _ongletDemandes, _ongletBloques;
        Onglet _onglet = Onglet.Amis;
        string _ouvert;
        bool _etroit;
        int _n;
        string _ecrit;   // ami en train d'« écrire » (démo)

        // faux match en direct
        ResultatMatch _match; long _graine; int _action = -1; float _prochaine; string _matchAmi;
        FenetreMatch _fenetre;
        bool _accelere;
        readonly List<EntreeJournal> _journalDemo = new List<EntreeJournal>();

        static long Maintenant() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        string NouvelId() => "m" + (++_n);

        public bool Demo => true;
        bool _pret;

        /// <summary>Seul (scène de démo avec un UIDocument) ou dans l'onglet Social du jeu (Brancher appelé par l'écran à chaque affichage ;
        /// les conversations et le défi en cours restent d'un affichage à l'autre).</summary>
        void OnEnable() { var doc = GetComponent<UIDocument>(); if (doc != null) Brancher(doc.rootVisualElement); }

        public void Brancher(VisualElement racine)
        {
            _racine = racine;
            _colListe = Q<VisualElement>("colonne-liste"); _colConv = Q<VisualElement>("colonne-conversation"); _menu = Q<VisualElement>("menu-ami");
            _rapides = Q<VisualElement>("rapides"); _pastille = Q<VisualElement>("conv-pastille");
            _liste = Q<ScrollView>("liste"); _bulles = Q<ScrollView>("bulles");
            _moiLbl = Q<Label>("mon-pseudo"); _etat = Q<Label>("etat-enligne"); _note = Q<Label>("note-liste");
            _convNom = Q<Label>("conv-nom"); _convActivite = Q<Label>("conv-activite"); _convStatut = Q<Label>("conv-statut");
            _champAjout = Q<TextField>("champ-ajout"); _champMessage = Q<TextField>("champ-message");
            _ongletAmis = Q<Button>("onglet-amis"); _ongletDemandes = Q<Button>("onglet-demandes"); _ongletBloques = Q<Button>("onglet-bloques");

            _ongletAmis.clicked += () => ChoisirOnglet(Onglet.Amis);
            _ongletDemandes.clicked += () => ChoisirOnglet(Onglet.Demandes);
            _ongletBloques.clicked += () => ChoisirOnglet(Onglet.Bloques);
            Q<Button>("bouton-ajout").clicked += Ajouter;
            Q<Button>("bouton-envoyer").clicked += () => Envoyer(_champMessage.value, false);
            _champMessage.RegisterCallback<KeyDownEvent>(e => { if (EstEntree(e)) { e.StopImmediatePropagation(); Envoyer(_champMessage.value, false); _champMessage.Focus(); } }, TrickleDown.TrickleDown);
            Q<Button>("bouton-retour").clicked += Fermer;
            Q<Button>("bouton-menu").clicked += () => _menu.ToggleInClassList("cache");
            Q<Button>("menu-signaler").clicked += () => { _menu.AddToClassList("cache"); _convStatut.text = "Démo : la conversation serait signalée à la modération."; };
            Q<Button>("menu-bloquer").clicked += () => { _menu.AddToClassList("cache"); var a = _amis.First(x => x.Id == _ouvert); _amis.Remove(a); _bloques.Add(a); Fermer(); };
            Q<Button>("menu-retirer").clicked += () => { _menu.AddToClassList("cache"); _amis.RemoveAll(x => x.Id == _ouvert); Fermer(); };
            Q<Button>("bouton-defi").clicked += Defier;
            _racine.RegisterCallback<GeometryChangedEvent>(_ => { _etroit = _racine.resolvedStyle.width < 720; Disposer(); });
            foreach (var m in FiltreMessages.MessagesRapides) { var b = new Button(() => Envoyer(m, true)) { text = m }; b.AddToClassList("rapide"); _rapides.Add(b); }

            _moiLbl.text = "Moi#0001";
            _etat.text = "Démonstration hors ligne (aucune connexion)";
            if (_pret)
            {
                Rafraichir();
                var a0 = _amis.FirstOrDefault(x => x.Id == _ouvert); _ouvert = null; if (a0 != null) Ouvrir(a0);
                if (_fenetre != null) _racine.Add(_fenetre);   // défi en cours : la fenêtre du match revient
                return;
            }
            _pret = true;

            // conversations de départ
            long t = Maintenant();
            var c1 = Avec("a1");
            c1.Ajouter(new Bulle { Id = NouvelId(), Texte = "Salut ! Tu as vu la nouvelle saison ?", HeureMs = t - 3_600_000 });
            c1.Ajouter(new Bulle { Id = NouvelId(), Texte = "Oui, mon équipe est prête 😄", HeureMs = t - 3_550_000, DeMoi = true });
            c1.Ajouter(new Bulle { Id = NouvelId(), Texte = "On se fait un match ce soir ?", HeureMs = t - 3_540_000 });
            c1.Ajouter(new Bulle { Id = "defi-NOVA42", Type = TypeBulle.Defi, HeureMs = t - 60_000, Texte = "Nova_12 vous défie en match en direct !", Defi = InvitationDefi.Nouvelle("NOVA42", "Nova_12", t) });
            var c2 = Avec("a2");
            c2.Ajouter(new Bulle { Id = NouvelId(), Texte = "GG", Type = TypeBulle.Rapide, HeureMs = t - 86_400_000 - 600_000 });
            c2.Ajouter(new Bulle { Id = NouvelId(), Texte = "Revanche ?", Type = TypeBulle.Rapide, HeureMs = t - 86_400_000, DeMoi = true });
            c2.MarquerLu(t);

            _moiLbl.text = "Moi#0001";
            _etat.text = "Démonstration hors ligne (aucune connexion)";
            Rafraichir();
        }

        T Q<T>(string nom) where T : VisualElement => _racine.Q<T>(nom);
        Conversation Avec(string id) { if (!_conv.TryGetValue(id, out var c)) _conv[id] = c = new Conversation(id); return c; }
        void PlusTard(float s, Action a) => _plus_tard.Add((Time.unscaledTime + s, a));

        void Update()
        {
            for (int i = _plus_tard.Count - 1; i >= 0; i--)
                if (Time.unscaledTime >= _plus_tard[i].quand) { var a = _plus_tard[i].quoi; _plus_tard.RemoveAt(i); a(); }
            if (_match != null && Time.unscaledTime >= _prochaine) AvancerMatch();
        }

        // ---------- liste ----------

        void ChoisirOnglet(Onglet o)
        {
            _onglet = o;
            _ongletAmis.EnableInClassList("on", o == Onglet.Amis);
            _ongletDemandes.EnableInClassList("on", o == Onglet.Demandes);
            _ongletBloques.EnableInClassList("on", o == Onglet.Bloques);
            Rafraichir();
        }

        void Rafraichir()
        {
            _ongletDemandes.text = _demandes.Count > 0 ? $"Demandes ({_demandes.Count})" : "Demandes";
            _liste.Clear();
            switch (_onglet)
            {
                case Onglet.Amis:
                    foreach (var a in _amis.OrderBy(x => x.Dispo).ThenBy(x => x.Pseudo)) _liste.Add(LigneAmi(a));
                    _note.text = "Démo : écrivez, utilisez les messages rapides, défiez Nova_12 ou acceptez son défi.";
                    break;
                case Onglet.Demandes:
                    foreach (var a in _demandes.ToList()) _liste.Add(LigneAction(a, "veut être votre ami",
                        ("Accepter", () => { _demandes.Remove(a); a.Dispo = Dispo.EnLigne; a.Activite = "Dans les menus"; _amis.Add(a); }),
                        ("Refuser", () => _demandes.Remove(a))));
                    foreach (var a in _envoyees.ToList()) _liste.Add(LigneAction(a, "demande envoyée", ("Annuler", () => _envoyees.Remove(a))));
                    _note.text = _demandes.Count + _envoyees.Count == 0 ? "Aucune demande en attente." : "";
                    break;
                case Onglet.Bloques:
                    foreach (var a in _bloques.ToList()) _liste.Add(LigneAction(a, "bloqué", ("Débloquer", () => { _bloques.Remove(a); _amis.Add(a); })));
                    _note.text = "Un joueur bloqué ne peut ni vous écrire ni vous inviter.";
                    break;
            }
        }

        VisualElement LigneAmi(FauxAmi a)
        {
            var l = new VisualElement(); l.AddToClassList("ligne-ami"); if (a.Id == _ouvert) l.AddToClassList("on");
            l.Add(Pastille(a.Dispo));
            var t = new VisualElement(); t.AddToClassList("ligne-texte");
            t.Add(Lbl(a.Pseudo, "ligne-nom"));
            var d = Avec(a.Id).Derniere;
            t.Add(Lbl((a.Activite ?? "Hors ligne") + (d != null ? " · " + Couper(d.Texte, 28) : ""), "ligne-sous"));
            l.Add(t);
            int n = Avec(a.Id).NonLus; if (n > 0) l.Add(Lbl(n.ToString(), "non-lus"));
            l.RegisterCallback<ClickEvent>(_ => Ouvrir(a));
            return l;
        }

        VisualElement LigneAction(FauxAmi a, string sous, params (string texte, Action action)[] boutons)
        {
            var l = new VisualElement(); l.AddToClassList("ligne-ami");
            var t = new VisualElement(); t.AddToClassList("ligne-texte"); t.Add(Lbl(a.Pseudo, "ligne-nom")); t.Add(Lbl(sous, "ligne-sous")); l.Add(t);
            foreach (var (texte, action) in boutons) { var b = new Button(() => { action(); Rafraichir(); }) { text = texte }; b.AddToClassList("btn"); b.AddToClassList("amis-petit"); l.Add(b); }
            return l;
        }

        void Ajouter()
        {
            var nom = (_champAjout.value ?? "").Trim();
            _champAjout.value = "";
            var base_ = nom.Split('#')[0];
            if (!Pseudo.EstValide(base_)) { _note.text = Pseudo.Erreur; return; }
            var a = new FauxAmi { Id = NouvelId(), Pseudo = nom.Contains("#") ? nom : nom + "#" + UnityEngine.Random.Range(1000, 9999) };
            _envoyees.Add(a); _note.text = $"Demande envoyée à {a.Pseudo}. (Démo : il accepte dans 3 s.)";
            PlusTard(3f, () => { if (_envoyees.Remove(a)) { a.Dispo = Dispo.EnLigne; a.Activite = "Dans les menus"; _amis.Add(a); Rafraichir(); } });
            Rafraichir();
        }

        // ---------- conversation ----------

        void Ouvrir(FauxAmi a)
        {
            _ouvert = a.Id;
            _convNom.text = a.Pseudo; _convActivite.text = a.Activite ?? "Hors ligne";
            _pastille.ClearClassList(); _pastille.AddToClassList("amis-pastille"); _pastille.AddToClassList(Classe(a.Dispo));
            _colConv.RemoveFromClassList("cache");
            _convStatut.text = "";
            Avec(a.Id).MarquerLu(Maintenant());
            Disposer(); AfficherBulles(); Rafraichir();
        }

        void Fermer() { _ouvert = null; _colConv.AddToClassList("cache"); _menu.AddToClassList("cache"); Disposer(); Rafraichir(); }
        void Disposer() { if (_colListe != null) _colListe.style.display = _etroit && _ouvert != null ? DisplayStyle.None : DisplayStyle.Flex; }

        void AfficherBulles()
        {
            _bulles.Clear();
            if (_ouvert == null) return;
            long m = Maintenant(); var dec = TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow);
            var conv = Avec(_ouvert);
            var liste = conv.Bulles;
            for (int i = 0; i < liste.Count; i++)
            {
                var b = liste[i];
                if (conv.NouveauJour(i, dec)) _bulles.Add(Lbl(Conversation.Jour(b.HeureMs, m, dec), "separateur-jour"));
                var r = new VisualElement(); r.AddToClassList("rangee"); r.AddToClassList(b.DeMoi ? "moi" : "lui"); if (b.DebutGroupe) r.AddToClassList("debut");
                var col = new VisualElement(); col.AddToClassList("colonne-bulle");
                if (b.DebutGroupe) col.Add(Lbl(DateTimeOffset.FromUnixTimeMilliseconds(b.HeureMs).ToOffset(dec).ToString("HH:mm"), "bulle-heure"));
                if (b.Type == TypeBulle.Defi) col.Add(BulleDefi(b, m));
                else { var l = Lbl(TexteBulle.Preparer(b.Texte), "msg-bulle"); if (b.FinGroupe) l.AddToClassList("fin"); if (b.Type == TypeBulle.Rapide) l.AddToClassList("rapide-bulle"); col.Add(l); }
                if (b.DeMoi && i == liste.Count - 1 && b.Type != TypeBulle.Defi) col.Add(Lbl(_ecrit == _ouvert ? "Vu" : "Envoyé", "bulle-etat"));
                r.Add(col); _bulles.Add(r);
            }
            if (_ecrit == _ouvert)
            {
                var r = new VisualElement(); r.AddToClassList("rangee"); r.AddToClassList("lui"); r.AddToClassList("debut");
                var col = new VisualElement(); col.AddToClassList("colonne-bulle");
                var l = Lbl("écrit…", "msg-bulle"); l.AddToClassList("ecrit"); l.AddToClassList("fin"); col.Add(l);
                r.Add(col); _bulles.Add(r);
            }
            _bulles.schedule.Execute(() => _bulles.scrollOffset = new Vector2(0, float.MaxValue));
        }

        VisualElement BulleDefi(Bulle b, long m)
        {
            var c = new VisualElement(); c.AddToClassList("bulle-defi");
            c.Add(Lbl("⚡ Défi en direct", "defi-titre")); c.Add(Lbl(TexteBulle.Preparer(b.Texte), "defi-texte"));
            var inv = b.Defi; bool ouvert = inv.Etat == EtatDefi.Envoye && m < inv.ExpireMs;
            if (!b.DeMoi && ouvert)
            {
                var r = new VisualElement(); r.AddToClassList("boutons");
                var ok = new Button(() => { inv.Etat = EtatDefi.Accepte; LancerMatch(_ouvert); AfficherBulles(); }) { text = "Accepter" }; ok.AddToClassList("btn"); ok.AddToClassList("b");
                var non = new Button(() => { inv.Etat = EtatDefi.Refuse; AfficherBulles(); }) { text = "Refuser" }; non.AddToClassList("btn"); non.AddToClassList("g");
                r.Add(ok); r.Add(non); c.Add(r);
            }
            else c.Add(Lbl(inv.Etat == EtatDefi.Accepte ? "Accepté" : inv.Etat == EtatDefi.Refuse ? "Refusé" : ouvert ? "En attente de réponse…" : "Expiré", "etat"));
            return c;
        }

        void Envoyer(string texte, bool rapide)
        {
            if (string.IsNullOrWhiteSpace(texte)) return;   // champ vide : rien à envoyer, pas de message d'erreur
            if (_ouvert == null) return;
            string raison = null;
            var propre = rapide ? texte : FiltreMessages.Preparer(texte, out raison);
            if (propre == null) { _convStatut.text = raison ?? ""; return; }
            if (!_limite.Autoriser(Maintenant())) { _convStatut.text = "Doucement : attendez quelques secondes."; return; }
            _convStatut.text = "";
            if (!rapide) _champMessage.value = "";
            var ami = _ouvert;
            Avec(ami).Ajouter(new Bulle { Id = NouvelId(), Texte = propre, DeMoi = true, HeureMs = Maintenant(), Type = rapide ? TypeBulle.Rapide : TypeBulle.Texte });
            AfficherBulles(); Rafraichir();
            var a = _amis.FirstOrDefault(x => x.Id == ami);
            if (a == null || a.Dispo == Dispo.HorsLigne) return;
            string[] reponses = { "Haha bien vu !", "Carrément.", "J'arrive dans 5 min.", "GG", "Revanche ?", "Ok ça marche 👍" };
            PlusTard(0.5f, () => { _ecrit = ami; if (_ouvert == ami) AfficherBulles(); });
            PlusTard(1.8f, () =>
            {
                _ecrit = null;
                var rep = reponses[UnityEngine.Random.Range(0, reponses.Length)];
                Avec(ami).Ajouter(new Bulle { Id = NouvelId(), Texte = rep, HeureMs = Maintenant(), Type = FiltreMessages.MessagesRapides.Contains(rep) ? TypeBulle.Rapide : TypeBulle.Texte });
                if (_ouvert == ami) { Avec(ami).MarquerLu(Maintenant()); AfficherBulles(); }
                Rafraichir();
            });
        }

        // ---------- faux défi ----------

        void Defier()
        {
            if (_ouvert == null) return;
            if (_match != null) { _convStatut.text = "Un défi est déjà en cours."; return; }
            var ami = _ouvert; var inv = InvitationDefi.Nouvelle("DEMO" + UnityEngine.Random.Range(10, 99), "Moi", Maintenant());
            Avec(ami).Ajouter(new Bulle { Id = "defi-" + inv.CodeSalon, Type = TypeBulle.Defi, DeMoi = true, Defi = inv, HeureMs = Maintenant(), Texte = "Vous avez lancé un défi." });
            _convStatut.text = "En attente de votre ami…";
            AfficherBulles();
            var a = _amis.FirstOrDefault(x => x.Id == ami);
            if (a == null || a.Dispo != Dispo.EnLigne) { PlusTard(3f, () => { inv.Etat = EtatDefi.Expire; if (_ouvert == ami) { _convStatut.text = "Votre ami n'est pas disponible."; AfficherBulles(); } }); return; }
            PlusTard(2f, () => { inv.Etat = EtatDefi.Accepte; LancerMatch(ami); if (_ouvert == ami) AfficherBulles(); });
        }

        void LancerMatch(string ami)
        {
            _matchAmi = ami; _graine = UnityEngine.Random.Range(1, int.MaxValue);
            _journalDemo.Clear(); _accelere = false;
            _lui.Pseudo = _amis.FirstOrDefault(x => x.Id == ami)?.Pseudo ?? "Ami";
            _match = _moteur.Jouer(_moi, _lui, _graine, _journalDemo);
            _action = 0; _prochaine = Time.unscaledTime + 2f;
            _convStatut.text = "Coup d'envoi dans 2 s…";
            // la fenêtre du match (3D ou vue de haut), comme pour un vrai défi ; les consignes rejouent le match (moteur déterministe)
            _fenetre?.RemoveFromHierarchy();
            _fenetre = new FenetreMatch(_moi, _lui, _graine, 0, Rythme.SecondesParAction, c =>
            {
                if (_match == null) return;
                _journalDemo.Add(new EntreeJournal { Action = _action, Cote = 0, Consigne = c, Id = NouvelId() });
                _match = _moteur.Jouer(_moi, _lui, _graine, _journalDemo);
            }, () => _fenetre = null, () =>
            {
                // démo : l'ami accepte la fin de manche au bout d'une seconde, puis le reste du match défile
                PlusTard(1f, () => { if (_match == null) return; _fenetre?.Rapide(); _accelere = true; _prochaine = Time.unscaledTime; });
            });
            _racine.Add(_fenetre);
        }

        void AvancerMatch()
        {
            _prochaine = Time.unscaledTime + (_accelere ? 0.05f : Rythme.SecondesParAction);
            int fin = _match.Evenements.Count == 0 ? MoteurSimplifie.Actions : Math.Max(MoteurSimplifie.Actions, _match.Evenements.Max(e => e.Action) + 1);
            int jouee = _action;
            _fenetre?.Jouer(jouee, _match.Evenements.Where(e => e.Action == jouee).ToList());
            _action++;
            int a = _match.Evenements.Count(e => e.Action < _action && e.Type == TypeEvenement.But && e.Cote == 0);
            int b = _match.Evenements.Count(e => e.Action < _action && e.Type == TypeEvenement.But && e.Cote == 1);
            if (_action < fin) { _convStatut.text = $"En match · {a} - {b} · action {_action}/{MoteurSimplifie.Actions}"; return; }
            var (g, p) = _match.Vainqueur == 0 ? Elo.Calculer(1000, 1000) : Elo.Calculer(1000, 1000);
            _fenetre?.Finir(_match.ButsA, _match.ButsB, $"Démo : niveau 1000 → {(_match.Vainqueur == 0 ? g : p)}");
            _convStatut.text = $"{(_match.Vainqueur == 0 ? "Victoire" : "Défaite")} {_match.ButsA} - {_match.ButsB} · niveau 1000 → {(_match.Vainqueur == 0 ? g : p)}";
            Avec(_matchAmi).Ajouter(new Bulle { Id = NouvelId(), Texte = _match.Vainqueur == 0 ? "GG" : "Bien joué !", Type = TypeBulle.Rapide, HeureMs = Maintenant() });
            if (_ouvert == _matchAmi) AfficherBulles();
            _match = null; Rafraichir();
        }

        /// <summary>Entrée (ou Entrée du pavé)  : écoutée avant le champ (TrickleDown), qui sinon la garde pour lui dans Unity 6.</summary>
        static bool EstEntree(KeyDownEvent e) => e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter;

        // ---------- outils ----------

        static EquipePubliee Equipe(string p, int a, int m, int d, string na, string nm, string nd)
        {
            var e = new EquipePubliee { Pseudo = p, Joueurs = new List<JoueurCarte> {
                new JoueurCarte { Nom = na, Note = a, Poste = Poste.Attaquant },
                new JoueurCarte { Nom = nm, Note = m, Poste = Poste.Milieu },
                new JoueurCarte { Nom = nd, Note = d, Poste = Poste.Defenseur } } };
            ValidationEquipe.Valider(e);
            return e;
        }

        static Label Lbl(string t, string c) { var l = new Label(t); if (c != null) l.AddToClassList(c); return l; }
        static VisualElement Pastille(Dispo d) { var p = new VisualElement(); p.AddToClassList("amis-pastille"); p.AddToClassList(Classe(d)); return p; }
        static string Classe(Dispo d) => d == Dispo.EnLigne ? "en-ligne" : d == Dispo.EnMatch ? "en-match" : d == Dispo.Absent ? "absent" : "hors-ligne";
        static string Couper(string t, int n) => string.IsNullOrEmpty(t) || t.Length <= n ? t : t.Substring(0, n - 1) + "…";
    }
}
