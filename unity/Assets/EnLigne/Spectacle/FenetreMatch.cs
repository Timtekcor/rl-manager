using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Kickdrive.Spectacle;
using Kickdrive.Ecrans;

namespace Kickdrive.EnLigne.Spectacle
{
    using VueEv = Kickdrive.Coeur.Moteur.Evenement;
    using Place = Kickdrive.Coeur.Moteur.Place;
    using Point = Kickdrive.Coeur.Moteur.Point;

    /// <summary>
    /// La fenêtre du défi en direct, comme l'écran du match du jeu, avec le stade 3D du jeu (Kickdrive.Spectacle.Stade3D, la même Lecture)
    /// ou sa vue de haut (Kickdrive.Ecrans.Terrain2D) : le score et le chrono,
    /// le choix de la vue et de la caméra, les consignes en direct et le fil du match. Elle s'ouvre par-dessus l'onglet Liste d'amis.
    /// On lui donne chaque action jouée (Jouer), puis la fin du match (Finir).
    /// </summary>
    public sealed class FenetreMatch : VisualElement
    {
        static bool _vue3D = true;
        static string _camVue = "tv";
        static int _camVoiture = -1;

        readonly Lecture _lec = new Lecture();
        readonly MiseEnScene _scene;
        readonly float _secParAction;
        readonly Action<Consigne> _consigne;
        readonly Action _fermer;
        readonly Action _finirManche;
        Button _finirBouton;
        bool _rapide;
        readonly string _pseudoMoi, _pseudoLui;

        VisualElement _zone, _image3D, _cameras, _feed;
        Terrain2D _terrain;
        readonly Label[] _noms3D = new Label[6];
        Label _scoreMoi, _scoreLui, _chrono, _chronoSous, _banniere;
        Button _fermerBouton;
        VisualElement _consignes;
        int _butsMoi, _butsLui, _derniere = -1;
        float _avant = -1, _banFin;
        readonly List<(float quand, VueEv ev, float ms)> _attente = new List<(float, VueEv, float)>();

        /// <param name="monCote">0 si je suis l'hôte, 1 si je suis l'invité.</param>
        public FenetreMatch(EquipePubliee hote, EquipePubliee invite, long graine, int monCote, float secParAction, Action<Consigne> consigne, Action fermer, Action finirManche = null)
        {
            _finirManche = finirManche;
            _scene = new MiseEnScene(hote, invite, graine, monCote);
            _secParAction = secParAction; _consigne = consigne; _fermer = fermer;
            _pseudoMoi = (monCote == 0 ? hote : invite)?.Pseudo ?? "Moi";
            _pseudoLui = (monCote == 0 ? invite : hote)?.Pseudo ?? "Adversaire";
            _lec.AvecRalenti = false;   // en ligne, le match ne s'arrête pas pour un ralenti : on ne raterait la suite
            var css = Resources.Load<StyleSheet>("FenetreMatch"); if (css != null) styleSheets.Add(css);
            AddToClassList("fm-racine");
            Construire();
            _lec.Placer(_scene.Engagement());
            schedule.Execute(Boucle).Every(16);
            RegisterCallback<DetachFromPanelEvent>(_ => { if (Stade3D.I != null && Stade3D.I.L == _lec) Stade3D.I.Desactiver(); });
        }

        void Construire()
        {
            Clear();
            var cadre = El(this, "fm-cadre");

            // bandeau : titre, puis le score façon diffusion
            var haut = El(cadre, "fm-haut");
            Lbl(haut, "DÉFI EN DIRECT", "fm-titre");
            var bug = El(haut, "fm-bug");
            Lbl(bug, Court(_pseudoMoi), "fm-eq", "b");
            _scoreMoi = Lbl(bug, _butsMoi.ToString(), "fm-score");
            var c = El(bug, "fm-centre"); _chrono = Lbl(c, "5:00", "fm-chrono"); _chronoSous = Lbl(c, "", "fm-chrono-sous");
            _scoreLui = Lbl(bug, _butsLui.ToString(), "fm-score");
            Lbl(bug, Court(_pseudoLui), "fm-eq", "o");
            _fermerBouton = new Button(() => { RemoveFromHierarchy(); _fermer?.Invoke(); }) { text = "Fermer" };
            _fermerBouton.AddToClassList("btn"); _fermerBouton.AddToClassList("fm-fermer"); _fermerBouton.style.display = DisplayStyle.None;
            haut.Add(_fermerBouton);
            // « Finir la manche » (comme dans le jeu) : le reste du match se joue d'un coup, le score final s'affiche
            if (_finirManche != null)
            {
                _finirBouton = new Button(() => { _finirBouton.SetEnabled(false); _finirBouton.text = "Fin demandée…"; _finirManche(); }) { text = "Finir la manche" };
                _finirBouton.AddToClassList("fm-finir");
                haut.Add(_finirBouton);
            }

            var corps = El(cadre, "fm-corps");
            _zone = El(corps, "fm-scene");
            _banniere = Lbl(_zone, "", "fm-ban"); _banniere.style.display = DisplayStyle.None;
            ChoisirVue(_vue3D);

            var cote = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            cote.AddToClassList("fm-cote"); corps.Add(cote);

            Lbl(cote, "VUE", "fm-sous-titre");
            var seg = El(cote, "fm-seg");
            Button b3 = null, b2 = null;
            b3 = Bouton(seg, "3D", () => { ChoisirVue(true); b3.EnableInClassList("on", _vue3D); b2.EnableInClassList("on", !_vue3D); });
            b2 = Bouton(seg, "Vue de haut", () => { ChoisirVue(false); b3.EnableInClassList("on", _vue3D); b2.EnableInClassList("on", !_vue3D); });
            b3.EnableInClassList("on", _vue3D); b2.EnableInClassList("on", !_vue3D);

            _cameras = El(cote, "fm-groupe");
            Lbl(_cameras, "CAMÉRA", "fm-sous-titre");
            var sc = El(_cameras, "fm-seg", "fm-seg-col");
            var bs = new List<Button>();
            void Cam(string txt, string vue, int k)
            {
                Button b = null;
                b = Bouton(sc, txt, () =>
                {
                    _camVue = vue; _camVoiture = k;
                    if (Stade3D.I != null) { Stade3D.I.Vue = vue; Stade3D.I.CamVoiture = k; }
                    foreach (var x in bs) x.EnableInClassList("on", x == b);
                });
                b.EnableInClassList("on", _camVue == vue && (vue == "tv" || _camVoiture == k));
                bs.Add(b);
            }
            Cam("Diffusion", "tv", -1);
            var noms = _scene.NomsEcran(0);
            for (int i = 0; i < noms.Length; i++) Cam("Derrière " + noms[i], "voiture", i);
            _cameras.style.display = _image3D != null ? DisplayStyle.Flex : DisplayStyle.None;

            if (_consigne != null)
            {
                _consignes = El(cote, "fm-groupe");
                Lbl(_consignes, "CONSIGNES EN DIRECT", "fm-sous-titre");
                Reglage(_consignes, "Tempo", new[] { "Calme", "Normal", "Rapide" }, 1, v => new Consigne { Tempo = v });
                Reglage(_consignes, "Pressing", new[] { "Bas", "Moyen", "Haut" }, 1, v => new Consigne { Pressing = v });
                Reglage(_consignes, "Boost", new[] { "Économe", "Normal", "À fond" }, 1, v => new Consigne { Boost = v });
                Reglage(_consignes, "Démos", new[] { "Rares", "Normales", "Souvent" }, 1, v => new Consigne { Demos = v });
                Reglage(_consignes, "Style", new[] { "Passes", "Mixte", "Solo", "Aérien", "Long" }, 1, v => new Consigne { Style = (StyleJeu)v });
            }

            Lbl(cote, "FIL DU MATCH", "fm-sous-titre");
            _feed = El(cote, "fm-feed");
            Fil("Coup d'envoi !", -1, false);
        }

        void Reglage(VisualElement p, string nom, string[] choix, int defaut, Func<int, Consigne> faire)
        {
            var l = El(p, "fm-reglage");
            Lbl(l, nom, "fm-reglage-nom");
            var seg = El(l, "fm-seg", "fm-seg-petit");
            var bs = new List<Button>();
            for (int i = 0; i < choix.Length; i++)
            {
                int v = i; Button b = null;
                b = Bouton(seg, choix[i], () =>
                {
                    _consigne?.Invoke(faire(v));
                    foreach (var x in bs) x.EnableInClassList("on", x == b);
                });
                b.EnableInClassList("on", i == defaut);
                bs.Add(b);
            }
        }

        /// <summary>3D (si la machine et le projet le permettent) ou vue de haut.</summary>
        void ChoisirVue(bool en3D)
        {
            _vue3D = en3D;
            _image3D?.RemoveFromHierarchy(); _image3D = null;
            _terrain?.RemoveFromHierarchy(); _terrain = null;
            var st = en3D && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null ? Stade3D.I : null;   // le stade du jeu (posé dans la scène)
            if (st != null)
            {
                _image3D = new VisualElement(); _image3D.AddToClassList("fm-3d"); _zone.Insert(0, _image3D);
                for (int i = 0; i < 6; i++)
                {
                    var l = new Label(); l.AddToClassList("t2d-nom"); l.style.position = Position.Absolute; l.pickingMode = PickingMode.Ignore; l.style.display = DisplayStyle.None;
                    _noms3D[i] = l; _image3D.Add(l);
                }
                st.Vue = _camVue; st.CamVoiture = _camVoiture;
                _image3D.RegisterCallback<GeometryChangedEvent>(_ => Dimensionner(st));
            }
            else
            {
                if (Stade3D.I != null && Stade3D.I.L == _lec) Stade3D.I.Desactiver();
                _terrain = new Terrain2D(_lec); _zone.Insert(0, _terrain);
                if (en3D) Fil("La 3D n'est pas disponible ici : vue de haut.", -1, false);
            }
            if (_cameras != null) _cameras.style.display = _image3D != null ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void Dimensionner(Stade3D st)
        {
            if (_image3D?.panel == null) return;
            var r = _image3D.worldBound; float k = Screen.width / Mathf.Max(1, _image3D.panel.visualTree.layout.width);
            int w = Mathf.RoundToInt(r.width * k), h = Mathf.RoundToInt(r.height * k);
            if (w < 64 || h < 64) return;
            if (st.L != _lec) st.Activer(_lec, w, h); else st.Taille(w, h);
            _image3D.style.backgroundImage = Background.FromRenderTexture(st.Rt);
        }

        /// <summary>Une action vient d'être jouée : on la met en scène (une fois par action, dans l'ordre).</summary>
        public void Jouer(int action, IList<Evenement> evs)
        {
            if (action <= _derniere) return;
            _derniere = action;
            var images = _scene.Action(action, evs, out var ligne);
            if (_rapide) { if (images.Count > 0) _lec.Placer(images[images.Count - 1].Pos); images.Clear(); }   // fin de manche : plus d'animation, les voitures vont à leur place, seulement le fil et le score
            float now = Time.unscaledTime, ms = _secParAction * 1000f / Mathf.Max(1, images.Count);
            for (int i = 0; i < images.Count; i++) _attente.Add((now + i * ms / 1000f, images[i], ms));
            if (ligne != null)
            {
                Fil(ligne.Texte, ligne.Cote, ligne.But);
                if (ligne.But)
                {
                    if (ligne.Cote == 0) _butsMoi++; else _butsLui++;
                    _scoreMoi.text = _butsMoi.ToString(); _scoreLui.text = _butsLui.ToString();
                    if (!_rapide) Banniere("BUT !", ligne.Cote == 0 ? "b" : "o", 2.2f);
                }
            }
            Chrono(action + 1);
        }

        /// <summary>Fin du match : bannière, score définitif (celui que le serveur valide) et bouton Fermer.</summary>
        public void Finir(int butsMoi, int butsLui, string texte)
        {
            _butsMoi = butsMoi; _butsLui = butsLui;
            _scoreMoi.text = butsMoi.ToString(); _scoreLui.text = butsLui.ToString();
            _chrono.text = "FIN"; _chronoSous.text = "";
            bool gagne = butsMoi > butsLui;
            Banniere(gagne ? "VICTOIRE" : "DÉFAITE", gagne ? "b" : "o", 0);
            if (!string.IsNullOrEmpty(texte)) Fil(texte, -1, false);
            if (_consignes != null) _consignes.SetEnabled(false);
            _fermerBouton.style.display = DisplayStyle.Flex;
            if (_finirBouton != null) _finirBouton.style.display = DisplayStyle.None;
        }

        /// <summary>L'adversaire demande la fin de manche : on le dit dans le fil et sur le bouton.</summary>
        public void FinDemandeeParAdversaire()
        {
            Fil("Votre adversaire veut finir la manche.", 1, false);
            if (_finirBouton != null && _finirBouton.enabledSelf) _finirBouton.text = "Finir la manche (demandé)";
        }

        /// <summary>Fin de manche acceptée : le reste du match défile sans animation.</summary>
        public void Rapide()
        {
            if (_rapide) return;
            _rapide = true; _attente.Clear();
            Banniere("FIN DE MANCHE…", "b", 0);
            if (_finirBouton != null) _finirBouton.style.display = DisplayStyle.None;
            if (_consignes != null) _consignes.SetEnabled(false);
        }

        /// <summary>Un message d'état (adversaire silencieux, résultat validé…) dans le fil.</summary>
        public void Info(string texte) { if (!string.IsNullOrEmpty(texte)) Fil(texte, -1, false); }

        void Chrono(int fait)
        {
            int n = MoteurSimplifie.Actions, s;
            if (fait <= n) { s = Mathf.Max(0, (n - fait) * 300 / n); _chrono.text = $"{s / 60}:{s % 60:00}"; _chronoSous.text = ""; }
            else { s = (fait - n) * 300 / n; _chrono.text = $"+{s / 60}:{s % 60:00}"; _chronoSous.text = "PROLONGATION"; }
        }

        void Banniere(string texte, string classe, float duree)
        {
            _banniere.text = texte;
            _banniere.RemoveFromClassList("b"); _banniere.RemoveFromClassList("o"); _banniere.AddToClassList(classe);
            _banniere.style.display = DisplayStyle.Flex;
            _banFin = duree > 0 ? Time.unscaledTime + duree : 0;
        }

        void Fil(string texte, int cote, bool but)
        {
            var l = new Label(texte); l.AddToClassList("fm-ligne");
            if (cote == 0) l.AddToClassList("b"); else if (cote == 1) l.AddToClassList("o");
            if (but) l.AddToClassList("but");
            _feed.Insert(0, l);
            while (_feed.childCount > 40) _feed.RemoveAt(_feed.childCount - 1);
        }

        void Boucle()
        {
            float now = Time.unscaledTime;
            float dt = _avant < 0 ? 0 : Mathf.Min(.05f, now - _avant); _avant = now;
            for (int i = 0; i < _attente.Count;)
            {
                if (_attente[i].quand <= now) { _lec.Evenement(_attente[i].ev, _attente[i].ms, now); _attente.RemoveAt(i); }
                else i++;
            }
            _lec.Tick(dt, now);
            if (_banFin > 0 && now > _banFin) { _banniere.style.display = DisplayStyle.None; _banFin = 0; }
            if (_image3D != null && Stade3D.I != null && Stade3D.I.L == _lec)
            {
                var r = _image3D.contentRect;
                for (int i = 0; i < 6; i++)
                {
                    var l = _noms3D[i]; var c = _lec.V[i];
                    if (Stade3D.I.Ecran(i, out var p) && !string.IsNullOrEmpty(c.nom))
                    {
                        if (l.text != c.nom) l.text = c.nom;
                        l.style.left = p.x * r.width - 60; l.style.top = p.y * r.height - 18;
                        l.style.color = i < 3 ? (Color)new Color32(0x9c, 0xc6, 0xff, 0xff) : (Color)new Color32(0xff, 0xcf, 0x9a, 0xff);
                        l.style.display = DisplayStyle.Flex;
                    }
                    else l.style.display = DisplayStyle.None;
                }
            }
        }

        // ---------- outils ----------
        static string Court(string pseudo)
        {
            if (string.IsNullOrEmpty(pseudo)) return "?";
            int d = pseudo.IndexOf('#'); var p = d > 0 ? pseudo.Substring(0, d) : pseudo;
            return p.Length > 14 ? p.Substring(0, 13) + "…" : p;
        }
        static VisualElement El(VisualElement p, params string[] classes) { var e = new VisualElement(); foreach (var c in classes) e.AddToClassList(c); p.Add(e); return e; }
        static Label Lbl(VisualElement p, string t, params string[] classes) { var l = new Label(t); foreach (var c in classes) l.AddToClassList(c); p.Add(l); return l; }
        static Button Bouton(VisualElement p, string t, Action a) { var b = new Button(a) { text = t }; b.AddToClassList("fm-seg-b"); p.Add(b); return b; }
    }
}
