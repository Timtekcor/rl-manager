using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kickdrive.Spectacle
{
    /// <summary>Sons du match synthétisés à la volée (SND de js/spectacle/sons.js) : nappe de foule, clameur des buts, moteurs,
    /// souffle du boost, et sons courts (touche de balle, explosion, bip d'engagement, sons d'interface). Aucun fichier audio :
    /// tout est calculé dans OnAudioFilterRead, sur le fil audio. Les réglages (son, volume, sons d'interface) sont gardés dans PlayerPrefs.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class Sons : MonoBehaviour
    {
        public static Sons I;
        public static bool Actif = true, Interface = true;
        public static float Volume = 1;
        /// <summary>Plus fort échantillon produit depuis le lancement (vérification des captures).</summary>
        public static float Crete;

        /// <summary>Filtre biquad (RBJ), comme les BiquadFilter de WebAudio.</summary>
        struct Biquad
        {
            float b0, b1, b2, a1, a2, x1, x2, y1, y2;
            public void Regler(bool passeBande, float f, float q, float sr)
            {
                float w = 2 * Mathf.PI * Mathf.Min(f, sr * .45f) / sr, cs = Mathf.Cos(w), al = Mathf.Sin(w) / (2 * Mathf.Max(.0001f, q)), a0 = 1 + al;
                if (passeBande) { b0 = al / a0; b1 = 0; b2 = -al / a0; }
                else { b0 = (1 - cs) / 2 / a0; b1 = (1 - cs) / a0; b2 = b0; }
                a1 = -2 * cs / a0; a2 = (1 - al) / a0;
            }
            public float Pas(float x)
            {
                float y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x; y2 = y1; y1 = y; return y;
            }
        }

        /// <summary>Un son court : une note qui glisse (tone) ou un bruit filtré (burst), avec une décroissance exponentielle.</summary>
        sealed class Voix
        {
            public bool Bruit; public int Forme; // 0 sinus, 1 triangle, 2 carré, 3 dent de scie
            public float f0, f1, dur, vol, t, phase, retard; public int pos; public Biquad F;
        }

        float sr = 48000;
        readonly System.Random R = new System.Random();
        float[] bruit;
        int pf, pr, pb;
        Biquad fFoule, fClameur, fMoteur, fBoost;
        float phMoteur;
        // cibles écrites par le jeu, valeurs lissées sur le fil audio
        volatile float cFoule, cMoteur, cFreq = 70, cBoost, cMaitre;
        float gFoule, gMoteur, freq = 70, gBoost, gMaitre, gClameur;
        float clameurMax, clameurDur, clameurT = 999, clameurMonte = .25f;
        readonly List<Voix> voix = new List<Voix>(), attente = new List<Voix>();
        readonly object verrou = new object();

        void Awake()
        {
            I = this;
            Actif = PlayerPrefs.GetInt("son", 1) == 1;
            Interface = PlayerPrefs.GetInt("son-ui", 1) == 1;
            Volume = PlayerPrefs.GetFloat("volume", 1);
            sr = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 48000;
            // bruit rose approché (même recette que la version navigateur), 3 secondes en boucle
            int n = (int)sr * 3; bruit = new float[n]; float b0 = 0, b1 = 0, b2 = 0;
            for (int i = 0; i < n; i++)
            {
                float w = (float)(R.NextDouble() * 2 - 1);
                b0 = .99765f * b0 + w * .099f; b1 = .963f * b1 + w * .2965f; b2 = .57f * b2 + w * 1.0526f;
                bruit[i] = (b0 + b1 + b2 + w * .18f) * .2f;
            }
            fFoule.Regler(true, 700, .6f, sr); fClameur.Regler(true, 1500, 1.2f, sr);
            fMoteur.Regler(false, 380, .7f, sr); fBoost.Regler(true, 2600, .8f, sr);
            var src = GetComponent<AudioSource>();
            src.playOnAwake = true; src.loop = true; src.spatialBlend = 0; src.volume = 1;
            if (!src.isPlaying) src.Play();
        }

        void Update() { cMaitre = Actif ? .9f * Volume : 0; }

        /// <summary>Réglages du son, gardés pour la prochaine partie.</summary>
        public static void Regler(bool actif, float volume, bool ui)
        {
            Actif = actif; Volume = Mathf.Clamp01(volume); Interface = ui;
            PlayerPrefs.SetInt("son", actif ? 1 : 0); PlayerPrefs.SetFloat("volume", Volume); PlayerPrefs.SetInt("son-ui", ui ? 1 : 0);
        }

        /// <summary>frame() : ambiance continue pendant une manche (foule selon le danger, moteurs selon la vitesse, souffle du boost).</summary>
        public void Ambiance(bool direct, float boost, float vitesse, float danger)
        {
            cFoule = direct ? .05f + danger * .09f : 0;
            cMoteur = direct ? .012f + Mathf.Min(.03f, vitesse * .0004f) : 0;
            cFreq = 55 + Mathf.Min(90, vitesse * .9f);
            cBoost = direct ? Mathf.Min(.06f, boost * .012f) : 0;
        }

        /// <summary>swell() : la clameur monte en un quart de seconde puis s'éteint en dur secondes.</summary>
        public void Clameur(float a, float dur) { lock (verrou) { clameurMax = a; clameurDur = dur; clameurT = 0; } }

        void Ajouter(Voix v) { if (!Actif) return; lock (verrou) attente.Add(v); }
        public void Note(float f0, float f1, float dur, float vol, int forme = 0, float retard = 0) => Ajouter(new Voix { f0 = f0, f1 = Mathf.Max(20, f1), dur = dur, vol = vol, Forme = forme, retard = retard });
        public void Souffle(float f, float q, float dur, float vol, bool passeBande, float retard = 0)
        {
            var v = new Voix { Bruit = true, dur = dur, vol = vol, retard = retard, pos = R.Next(bruit?.Length ?? 1) };
            v.F.Regler(passeBande, f, q, sr); Ajouter(v);
        }

        public void Touche(float v) { Note(140, 45, .18f, .35f * v); Souffle(2400, .7f, .06f, .25f * v, true); }
        public void Boum(float v, float retard = 0) { Note(90, 30, .7f, .5f * v, 0, retard); Souffle(500, .5f, .9f, .6f * v, false, retard); }
        public void Pop() { Souffle(3000, .6f, .25f, .18f, true); Note(500 + (float)R.NextDouble() * 400, 200, .15f, .05f, 1); }
        public void Bip(bool go) { float f = go ? 990 : 660; Note(f, f, go ? .45f : .18f, .12f, 2); }
        public void Carillon() => Note(1400, 1800, .12f, .04f, 1);
        public void Vent() => Souffle(1200, .4f, .5f, .15f, true);
        public void But() { Boum(1); Boum(.6f, .12f); Clameur(.42f, 5); }

        /// <summary>Sons d'interface : très courts et discrets.</summary>
        public static void Ui(string k)
        {
            if (I == null || !Actif || !Interface) return;
            if (k == "valider") { I.Note(880, 1320, .07f, .035f, 1); I.Note(1320, 1760, .06f, .025f, 1, .055f); }
            else if (k == "onglet") I.Note(1250, 1500, .045f, .022f);
            else if (k == "refus") I.Note(320, 240, .09f, .03f, 1);
            else I.Note(1900, 1300, .03f, .02f, 1);
        }

        void OnAudioFilterRead(float[] data, int canaux)
        {
            if (bruit == null) return;
            float dt = 1f / sr;
            lock (verrou) { voix.AddRange(attente); attente.Clear(); }
            int n = bruit.Length;
            // lissage des cibles (setTargetAtTime) : constantes de temps .4 s foule, .2 s moteur, .1 s boost, .05 s volume
            float kF = 1 - Mathf.Exp(-dt / .4f), kM = 1 - Mathf.Exp(-dt / .2f), kB = 1 - Mathf.Exp(-dt / .1f), kV = 1 - Mathf.Exp(-dt / .05f);
            float tf = cFoule, tm = cMoteur, tq = cFreq, tb = cBoost, tv = cMaitre;
            for (int i = 0; i < data.Length; i += canaux)
            {
                gFoule += (tf - gFoule) * kF; gMoteur += (tm - gMoteur) * kM; freq += (tq - freq) * kM; gBoost += (tb - gBoost) * kB; gMaitre += (tv - gMaitre) * kV;
                float s = fFoule.Pas(bruit[pf]) * gFoule;
                pf = (pf + 1) % n;
                // clameur : bruit lu plus lentement (playbackRate .7)
                pr = (pr + 7) % (n * 10);
                if (clameurT < clameurDur + 1)
                {
                    clameurT += dt;
                    gClameur = clameurT < clameurMonte ? clameurMax * clameurT / clameurMonte : clameurMax * Mathf.Pow(.001f / Mathf.Max(.001f, clameurMax), (clameurT - clameurMonte) / Mathf.Max(.01f, clameurDur - clameurMonte));
                }
                else gClameur = 0;
                s += fClameur.Pas(bruit[pr / 10]) * gClameur;
                phMoteur += freq * dt; if (phMoteur >= 1) phMoteur -= 1;
                s += fMoteur.Pas(phMoteur * 2 - 1) * gMoteur;
                s += fBoost.Pas(bruit[pb]) * gBoost; pb = (pb + 3) % n;
                for (int v = voix.Count - 1; v >= 0; v--)
                {
                    var x = voix[v];
                    if (x.retard > 0) { x.retard -= dt; continue; }
                    float k = x.t / x.dur, env = x.vol * Mathf.Pow(.001f / Mathf.Max(.001f, x.vol), Mathf.Min(1, k));
                    float y;
                    if (x.Bruit) { y = x.F.Pas(bruit[x.pos]); x.pos = (x.pos + 1) % n; }
                    else
                    {
                        float f = x.f0 * Mathf.Pow(x.f1 / x.f0, Mathf.Min(1, k));
                        x.phase += f * dt; x.phase -= Mathf.Floor(x.phase);
                        float p = x.phase;
                        y = x.Forme == 0 ? Mathf.Sin(p * 2 * Mathf.PI) : x.Forme == 1 ? 1 - 4 * Mathf.Abs(p - .5f) : x.Forme == 2 ? (p < .5f ? 1 : -1) : p * 2 - 1;
                    }
                    s += y * env;
                    x.t += dt;
                    if (x.t > x.dur + .05f) voix.RemoveAt(v);
                }
                s *= gMaitre;
                s = s / (1 + Mathf.Abs(s)); // limiteur doux
                if (s > Crete) Crete = s;
                for (int c = 0; c < canaux; c++) data[i + c] = s;
            }
        }
    }
}
