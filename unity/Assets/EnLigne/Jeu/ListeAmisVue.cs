using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Kickdrive.EnLigne.Spectacle;

namespace Kickdrive.EnLigne.Jeu
{
    /// <summary>
    /// Onglet Liste d'amis (UI Toolkit) : amis, demandes, bloqués, et conversation en bulles avec défi en direct.
    /// À poser sur le même objet qu'un UIDocument qui affiche UI/ListeAmis.uxml.
    /// Textes en français ici pour le prototype ; à passer dans Langues/fr.json et en.json lors de l'intégration.
    /// </summary>
    public sealed class ListeAmisVue : MonoBehaviour, IOngletSocial
    {
        enum Onglet { Amis, Demandes, Bloques }

        VisualElement _racine, _colListe, _colConv, _menu, _rapides, _pastille;
        ScrollView _liste, _bulles;
        Label _moi, _etat, _note, _convNom, _convActivite, _convStatut;
        TextField _champAjout, _champMessage;
        Button _ongletAmis, _ongletDemandes, _ongletBloques, _defi;
        Onglet _onglet = Onglet.Amis;
        string _amiOuvert;
        bool _etroit;

        ServicesEnLigne S => ServicesEnLigne.Instance;

        public bool Demo => false;
        bool _abonne;

        /// <summary>Seul (scène d'essai avec un UIDocument) ou dans l'onglet Social du jeu (Brancher appelé par l'écran à chaque affichage).</summary>
        void OnEnable() { var doc = GetComponent<UIDocument>(); if (doc != null) Brancher(doc.rootVisualElement); }

        public void Brancher(VisualElement racine)
        {
            _racine = racine;
            T(out _colListe, "colonne-liste"); T(out _colConv, "colonne-conversation"); T(out _menu, "menu-ami");
            T(out _rapides, "rapides"); T(out _pastille, "conv-pastille");
            T(out _liste, "liste"); T(out _bulles, "bulles");
            T(out _moi, "mon-pseudo"); T(out _etat, "etat-enligne"); T(out _note, "note-liste");
            T(out _convNom, "conv-nom"); T(out _convActivite, "conv-activite"); T(out _convStatut, "conv-statut");
            T(out _champAjout, "champ-ajout"); T(out _champMessage, "champ-message");
            T(out _ongletAmis, "onglet-amis"); T(out _ongletDemandes, "onglet-demandes"); T(out _ongletBloques, "onglet-bloques"); T(out _defi, "bouton-defi");

            _ongletAmis.clicked += () => ChoisirOnglet(Onglet.Amis);
            _ongletDemandes.clicked += () => ChoisirOnglet(Onglet.Demandes);
            _ongletBloques.clicked += () => ChoisirOnglet(Onglet.Bloques);
            _racine.Q<Button>("bouton-ajout").clicked += Ajouter;
            _champAjout.RegisterCallback<KeyDownEvent>(e => { if (EstEntree(e)) { e.StopImmediatePropagation(); Ajouter(); } }, TrickleDown.TrickleDown);
            _racine.Q<Button>("bouton-envoyer").clicked += () => Envoyer(_champMessage.value, false);
            _champMessage.RegisterCallback<KeyDownEvent>(e => { if (EstEntree(e)) { e.StopImmediatePropagation(); Envoyer(_champMessage.value, false); _champMessage.Focus(); } }, TrickleDown.TrickleDown);
            _racine.Q<Button>("bouton-retour").clicked += FermerConversation;
            _racine.Q<Button>("bouton-menu").clicked += () => _menu.ToggleInClassList("cache");
            _racine.Q<Button>("menu-signaler").clicked += Signaler;
            _racine.Q<Button>("menu-bloquer").clicked += async () => { _menu.AddToClassList("cache"); await S.Amis.Bloquer(_amiOuvert); FermerConversation(); };
            _racine.Q<Button>("menu-retirer").clicked += async () => { _menu.AddToClassList("cache"); await S.Amis.Retirer(_amiOuvert); FermerConversation(); };
            _defi.clicked += Defier;
            _racine.RegisterCallback<GeometryChangedEvent>(_ => { _etroit = _racine.resolvedStyle.width < 720; Disposer(); });

            foreach (var m in FiltreMessages.MessagesRapides)
            {
                var b = new Button(() => Envoyer(m, true)) { text = m };
                b.AddToClassList("rapide");
                _rapides.Add(b);
            }

            if (S == null) { _etat.text = "Services en ligne absents de la scène."; return; }
            if (!_abonne)
            {
                _abonne = true;
                S.EtatChange += _ => Rafraichir();
                S.Amis.Change += Rafraichir;
                S.Chat.ConversationChange += id => { if (id == _amiOuvert) AfficherBulles(); Rafraichir(); };
                S.Defis.Change += AfficherStatutDefi;
            }
            Rafraichir();
        }

        void T<V>(out V v, string nom) where V : VisualElement => v = _racine.Q<V>(nom);

        // ---------- colonne de gauche ----------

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
            if (S == null) return;
            bool co = S.Etat == EtatEnLigne.Connecte;
            _moi.text = co ? S.MonPseudo : "—";
            _etat.text = S.Message;
            _champAjout.SetEnabled(co);
            int dem = co ? S.Amis.DemandesRecues.Count : 0;
            _ongletDemandes.text = dem > 0 ? $"Demandes ({dem})" : "Demandes";
            _liste.Clear();
            if (!co) { _note.text = "Le jeu en ligne demande Steam et votre accord (Paramètres › Jeu en ligne)."; return; }

            switch (_onglet)
            {
                case Onglet.Amis:
                    foreach (var a in S.Amis.Amis) _liste.Add(LigneAmi(a));
                    _note.text = S.Amis.Amis.Count == 0 ? "Aucun ami pour l'instant. Ajoutez-en un avec son pseudo en ligne (ex. Turbo_77#4821)." : $"Votre pseudo en ligne : {S.MonPseudo}";
                    break;
                case Onglet.Demandes:
                    foreach (var a in S.Amis.DemandesRecues) _liste.Add(LigneAction(a, "veut être votre ami", ("Accepter", () => S.Amis.Accepter(a.Id)), ("Refuser", () => S.Amis.Refuser(a.Id))));
                    foreach (var a in S.Amis.DemandesEnvoyees) _liste.Add(LigneAction(a, "demande envoyée", ("Annuler", () => S.Amis.AnnulerDemande(a.Id))));
                    _note.text = dem == 0 && S.Amis.DemandesEnvoyees.Count == 0 ? "Aucune demande en attente." : "";
                    break;
                case Onglet.Bloques:
                    foreach (var a in S.Amis.Bloques) _liste.Add(LigneAction(a, "bloqué", ("Débloquer", () => S.Amis.Debloquer(a.Id))));
                    _note.text = "Un joueur bloqué ne peut ni vous écrire ni vous inviter.";
                    break;
            }
        }

        VisualElement LigneAmi(Ami a)
        {
            var l = new VisualElement(); l.AddToClassList("ligne-ami");
            if (a.Id == _amiOuvert) l.AddToClassList("on");
            l.Add(Pastille(a.Dispo));
            var t = new VisualElement(); t.AddToClassList("ligne-texte");
            t.Add(Lbl(a.Pseudo, "ligne-nom"));
            var dern = S.Chat.Avec(a.Id).Derniere;
            t.Add(Lbl(a.Activite ?? (a.Dispo == Dispo.HorsLigne ? "Hors ligne" : "En ligne") + (dern != null ? " · " + Couper(dern.Texte, 28) : ""), "ligne-sous"));
            l.Add(t);
            int n = S.Chat.Avec(a.Id).NonLus;
            if (n > 0) l.Add(Lbl(n > 99 ? "99+" : n.ToString(), "non-lus"));
            l.RegisterCallback<ClickEvent>(_ => OuvrirConversation(a));
            return l;
        }

        VisualElement LigneAction(Ami a, string sous, params (string texte, Func<System.Threading.Tasks.Task> action)[] boutons)
        {
            var l = new VisualElement(); l.AddToClassList("ligne-ami");
            var t = new VisualElement(); t.AddToClassList("ligne-texte");
            t.Add(Lbl(a.Pseudo, "ligne-nom")); t.Add(Lbl(sous, "ligne-sous"));
            l.Add(t);
            foreach (var (texte, action) in boutons)
            {
                var b = new Button(async () => { try { await action(); } catch (Exception e) { _note.text = e.Message; } Rafraichir(); }) { text = texte };
                b.AddToClassList("btn"); b.AddToClassList("amis-petit");
                l.Add(b);
            }
            return l;
        }

        async void Ajouter()
        {
            var msg = await S.Amis.AjouterParPseudo(_champAjout.value);
            _note.text = msg; _champAjout.value = "";
        }

        // ---------- conversation ----------

        async void OuvrirConversation(Ami a)
        {
            _amiOuvert = a.Id;
            _convNom.text = a.Pseudo;
            _convActivite.text = a.Activite ?? (a.Dispo == Dispo.HorsLigne ? "Hors ligne" : "En ligne");
            _pastille.ClearClassList(); _pastille.AddToClassList("amis-pastille"); _pastille.AddToClassList(ClassePresence(a.Dispo));
            _colConv.RemoveFromClassList("cache");
            _champMessage.SetEnabled(ChatEnLigne.ChatLibre);
            _champMessage.tooltip = ChatEnLigne.ChatLibre ? "" : "Chat libre désactivé dans les paramètres";
            Disposer();
            AfficherBulles();
            try { await S.Chat.ChargerHistorique(a.Id); } catch (Exception) { }
            S.Chat.MarquerLu(a.Id);
            Rafraichir();
        }

        void FermerConversation() { _amiOuvert = null; _colConv.AddToClassList("cache"); _menu.AddToClassList("cache"); Disposer(); Rafraichir(); }

        /// <summary>Sur petit écran (téléphone, Steam Deck en portrait), une seule colonne à la fois.</summary>
        void Disposer() { if (_colListe == null) return; _colListe.style.display = _etroit && _amiOuvert != null ? DisplayStyle.None : DisplayStyle.Flex; }

        void AfficherBulles()
        {
            _bulles.Clear();
            if (_amiOuvert == null) return;
            long maintenant = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var decalage = TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow);
            var conv = S.Chat.Avec(_amiOuvert);
            var liste = conv.Bulles;
            for (int i = 0; i < liste.Count; i++)
            {
                var b = liste[i];
                if (conv.NouveauJour(i, decalage)) _bulles.Add(Lbl(Conversation.Jour(b.HeureMs, maintenant, decalage), "separateur-jour"));
                var rangee = new VisualElement(); rangee.AddToClassList("rangee"); rangee.AddToClassList(b.DeMoi ? "moi" : "lui");
                if (b.DebutGroupe) rangee.AddToClassList("debut");
                var col = new VisualElement(); col.AddToClassList("colonne-bulle");
                if (b.DebutGroupe) col.Add(Lbl(HeureSeule(b.HeureMs, decalage), "bulle-heure"));
                col.Add(b.Type == TypeBulle.Defi ? BulleDefi(b, maintenant) : BulleTexte(b));
                if (b.DeMoi && i == liste.Count - 1 && b.Type != TypeBulle.Defi) col.Add(Lbl("Envoyé", "bulle-etat"));
                rangee.Add(col);
                _bulles.Add(rangee);
            }
            _bulles.schedule.Execute(() => _bulles.scrollOffset = new Vector2(0, float.MaxValue));   // descend au dernier message
        }

        static VisualElement BulleTexte(Bulle b)
        {
            var l = Lbl(TexteBulle.Preparer(b.Texte), "msg-bulle");
            if (b.FinGroupe) l.AddToClassList("fin");
            if (b.Type == TypeBulle.Rapide) l.AddToClassList("rapide-bulle");
            return l;
        }

        VisualElement BulleDefi(Bulle b, long maintenant)
        {
            var c = new VisualElement(); c.AddToClassList("bulle-defi");
            c.Add(Lbl("⚡ Défi en direct", "defi-titre"));
            c.Add(Lbl(TexteBulle.Preparer(b.Texte), "defi-texte"));
            var inv = b.Defi;
            bool ouvert = inv.Etat == EtatDefi.Envoye && maintenant < inv.ExpireMs;
            if (!b.DeMoi && ouvert)
            {
                var r = new VisualElement(); r.AddToClassList("boutons");
                var ok = new Button(async () => { _convStatut.text = await S.Defis.Accepter(_amiOuvert, inv) ?? ""; }) { text = "Accepter" };
                ok.AddToClassList("btn"); ok.AddToClassList("b");
                var non = new Button(async () => await S.Defis.Refuser(_amiOuvert, inv)) { text = "Refuser" };
                non.AddToClassList("btn"); non.AddToClassList("g");
                r.Add(ok); r.Add(non); c.Add(r);
            }
            else c.Add(Lbl(inv.Etat switch
            {
                EtatDefi.Accepte => "Accepté",
                EtatDefi.Refuse => "Refusé",
                EtatDefi.Annule => "Annulé",
                _ => ouvert ? "En attente de réponse…" : "Expiré"
            }, "etat"));
            return c;
        }

        async void Envoyer(string texte, bool rapide)
        {
            if (string.IsNullOrWhiteSpace(texte)) return;   // champ vide : rien à envoyer, pas de message d'erreur
            if (_amiOuvert == null) return;
            var refus = await S.Chat.Envoyer(_amiOuvert, texte, rapide);
            _convStatut.text = refus ?? "";
            if (refus == null && !rapide) _champMessage.value = "";
        }

        async void Defier()
        {
            if (_amiOuvert == null) return;
            _convStatut.text = await S.Defis.Inviter(_amiOuvert) ?? "Défi envoyé.";
        }

        async void Signaler()
        {
            _menu.AddToClassList("cache");
            var extrait = string.Join("\n", S.Chat.Avec(_amiOuvert).Bulles.Where(b => !b.DeMoi).TakeLast(5).Select(b => b.Texte));
            try { await S.Serveur.Signaler(_amiOuvert, MotifSignalement.Insulte, extrait); _convStatut.text = "Merci : la conversation a été signalée à l'équipe de modération."; }
            catch (Exception e) { _convStatut.text = "Signalement impossible : " + e.Message; }
        }

        // ---------- fenêtre du match en direct (3D ou vue de haut) ----------
        FenetreMatch _fenetre;
        int _actionsVues;
        bool _finVue, _resultatVu, _finAdverseVue;

        void FenetreDefi()
        {
            var d = S.Defis;
            if (d.Etape == EtapeDefi.EnMatch && _fenetre == null && d.Hote != null)
            {
                _fenetre = new FenetreMatch(d.Hote, d.Invite, d.Graine, d.EstHote ? 0 : 1, DefisEnLigne.SecondesParAction, c => d.Consigne(c), () => _fenetre = null, d.DemanderFin);
                _racine.Add(_fenetre);
                _actionsVues = 0; _finVue = _resultatVu = _finAdverseVue = false;
            }
            if (_fenetre == null) return;
            if (d.FinAdverse && !_finAdverseVue) { _finAdverseVue = true; if (!d.FinDemandee) _fenetre.FinDemandeeParAdversaire(); }
            if (d.Accelere) _fenetre.Rapide();
            if (d.Etape == EtapeDefi.EnMatch && d.MatchEnCours != null)
                for (; _actionsVues < d.ActionCourante; _actionsVues++)
                {
                    int k = _actionsVues;
                    _fenetre.Jouer(k, d.MatchEnCours.Evenements.Where(e => e.Action == k).ToList());
                }
            if (d.Etape == EtapeDefi.Fini && d.MatchEnCours != null && !_finVue)
            {
                _finVue = true;
                var m = d.MatchEnCours;
                _fenetre.Finir(d.EstHote ? m.ButsA : m.ButsB, d.EstHote ? m.ButsB : m.ButsA, d.EstHote ? "Résultat envoyé au serveur…" : "L'hôte fait valider le résultat par le serveur.");
            }
            if (d.Etape == EtapeDefi.Fini && d.ResultatFinal != null && !_resultatVu)
            {
                _resultatVu = true;
                var rf = d.ResultatFinal;
                _fenetre.Finir(rf.ButsMoi, rf.ButsAdversaire, $"Résultat validé · niveau {rf.AncienNiveau} → {rf.NouveauNiveau}");
            }
        }

        void AfficherStatutDefi()
        {
            FenetreDefi();
            var d = S.Defis;
            if (d.Etape == EtapeDefi.EnMatch && d.MatchEnCours != null)
            {
                int moi = d.EstHote ? d.MatchEnCours.ButsA : d.MatchEnCours.ButsB, lui = d.EstHote ? d.MatchEnCours.ButsB : d.MatchEnCours.ButsA;
                _convStatut.text = $"En match · {moi} - {lui} · action {d.ActionCourante}/{MoteurSimplifie.Actions}";
            }
            else if (d.Etape == EtapeDefi.Fini && d.ResultatFinal != null)
                _convStatut.text = $"{(d.ResultatFinal.Victoire ? "Victoire" : "Défaite")} {d.ResultatFinal.ButsMoi} - {d.ResultatFinal.ButsAdversaire} · niveau {d.ResultatFinal.AncienNiveau} → {d.ResultatFinal.NouveauNiveau}";
            else _convStatut.text = d.Statut;
        }

        /// <summary>Entrée (ou Entrée du pavé)  : écoutée avant le champ (TrickleDown), qui sinon la garde pour lui dans Unity 6.</summary>
        static bool EstEntree(KeyDownEvent e) => e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter;

        // ---------- outils ----------

        static string HeureSeule(long ms, TimeSpan dec) => DateTimeOffset.FromUnixTimeMilliseconds(ms).ToOffset(dec).ToString("HH:mm");
        static Label Lbl(string texte, string classe) { var l = new Label(texte); if (classe != null) l.AddToClassList(classe); return l; }
        static VisualElement Pastille(Dispo d) { var p = new VisualElement(); p.AddToClassList("amis-pastille"); p.AddToClassList(ClassePresence(d)); return p; }
        static string ClassePresence(Dispo d) => d switch { Dispo.EnLigne => "en-ligne", Dispo.EnMatch => "en-match", Dispo.Absent => "absent", _ => "hors-ligne" };
        static string Couper(string t, int n) => string.IsNullOrEmpty(t) || t.Length <= n ? t : t.Substring(0, n - 1) + "…";
    }
}
