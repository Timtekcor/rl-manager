using System;
using System.Collections.Generic;
using Kickdrive.Coeur.Moteur;
using UnityEngine;

namespace Kickdrive.Spectacle
{
    /// <summary>Lecture d'une manche à l'écran (RD et rdUpdate de js/spectacle/match2d.js) : chaque événement du moteur donne une place
    /// à chaque voiture et un trajet au ballon ; entre deux événements, les voitures roulent vers leur place et le ballon suit son trajet.
    /// Repère du terrain : X de -1 (but de votre équipe) à 1, Y de -1 à 1 ; Z est la hauteur du ballon. La vue 2D et le stade 3D lisent le même état.
    /// Rien ici ne tire au hasard du moteur.</summary>
    public sealed class Lecture
    {
        public sealed class Voiture
        {
            public float x, y, a, s, tx, ty, boost = 33;
            public bool vis = true, absent;
            public int team;
            public string nom = "";
            /// <summary>Vrai pendant un instant quand la voiture vient d'être démolie (pour l'effet d'explosion).</summary>
            public float demoA = -1;
        }

        public readonly Voiture[] V = new Voiture[6];
        public Vector2 Balle;
        public float Z;
        /// <summary>Vitesse de lecture (×1, ×2, ×4).</summary>
        public float Vitesse = 1;
        public bool CacheBalle;
        /// <summary>Kind du dernier événement et côté du dernier but (pour la caméra et les effets).</summary>
        public string Kind = "";
        public int ButCote = -1;
        public float ButA = -1;
        /// <summary>Une démo : position de la voiture démolie. Un but : côté qui marque et position du ballon dans le but.</summary>
        public event Action<Vector2, int> Demo;
        public event Action<int, Vector2> But;

        Vector2 b0, b1; float bt0, bdur = 1, bh;
        bool reset, premier = true;

        /* ---------- ralenti (G3.rec et G3.rp de js/spectacle/choregraphie.js) ---------- */
        sealed class Image { public float t, bx, by, bz; public readonly float[] c = new float[24]; }
        const int NB = 512;
        readonly Image[] rec = new Image[NB];
        int recDebut, recN;
        float rpA = -1, rpDe, rpLen, rpV;
        /// <summary>Vrai pendant le ralenti d'un but (rejoué depuis les 3 dernières secondes, à 0,55 de la vitesse).</summary>
        public bool Ralenti { get; private set; }
        /// <summary>Le ralenti suit les buts (coupé à la vitesse ×4, comme dans le navigateur).</summary>
        public bool AvecRalenti = true;
        /// <summary>Début et fin du ralenti, pour un fondu à l'écran.</summary>
        public event Action<bool> RalentiChange;
        /// <summary>Vrai tant qu'un ralenti est prévu ou en cours : le match attend avant le pas suivant.</summary>
        public bool RalentiPrevu(float now) => rpA >= 0 && now < rpA + rpLen;

        public Lecture()
        {
            for (int i = 0; i < 6; i++) V[i] = new Voiture { absent = true, vis = false, team = i < 3 ? 0 : 1 };
        }

        /// <summary>Places de l'engagement pour deux équipes, avant que la manche existe (kickPos du navigateur).</summary>
        public static Place[] Engagement(IList<string> a, IList<string> b)
        {
            var pos = new Place[6];
            var eq = new[] { a, b };
            for (int i = 0; i < 2; i++)
            {
                int si = i == 0 ? 1 : -1;
                for (int k = 0; k < Math.Min(3, eq[i].Count); k++)
                    pos[i * 3 + k] = new Place { X = -si * new[] { .5, .75, .92 }[k], Y = new[] { .5 * si, -.07 * si, 0 }[k], Vis = true, Team = i, Name = eq[i][k], Boost = 33 };
            }
            for (int i = 0; i < 6; i++)
                if (pos[i] == null) { int t = i < 3 ? 0 : 1, si = t == 0 ? 1 : -1; pos[i] = new Place { X = -si * .97, Y = .9 * si, Vis = false, Absent = true, Team = t }; }
            return pos;
        }

        /// <summary>rdSet : tout le monde en place, sans mouvement.</summary>
        public void Placer(Place[] pos)
        {
            for (int i = 0; i < 6; i++)
            {
                var q = pos[i]; var c = V[i];
                c.x = c.tx = (float)q.X; c.y = c.ty = (float)q.Y; c.s = 0; c.vis = !q.Absent && q.Vis; c.absent = q.Absent; c.team = q.Team; c.nom = q.Name ?? ""; c.boost = 33; c.demoA = -1;
                c.a = Mathf.Atan2(-c.y, -c.x);
            }
            Balle = b0 = b1 = Vector2.zero; Z = 0; bh = 0; ButA = -1; CacheBalle = false; reset = false; premier = true; Kind = "";
            recN = 0; rpA = -1; if (Ralenti) { Ralenti = false; RalentiChange?.Invoke(false); }
        }

        /// <summary>rdEvent : nouvelles cibles des voitures et nouveau trajet du ballon, pour un pas qui dure ms millisecondes.</summary>
        public void Evenement(Evenement ev, float ms, float now)
        {
            Kind = ev.Kind ?? "";
            if (ev.Kind == "kick" && ev.Pos != null && (reset || premier))
            {
                for (int i = 0; i < 6; i++) { var q = ev.Pos[i]; var c = V[i]; c.x = (float)q.X; c.y = (float)q.Y; c.s = 0; c.a = Mathf.Atan2(-c.y, -c.x); c.vis = !q.Absent; }
                Balle = Vector2.zero; b0 = b1 = Vector2.zero; Z = 0; CacheBalle = false; reset = false; ButCote = -1;
            }
            premier = false;
            if (ev.Pos != null)
                for (int i = 0; i < 6; i++)
                {
                    var q = ev.Pos[i]; var c = V[i];
                    c.tx = (float)q.X; c.ty = (float)q.Y; c.boost = (float)q.Boost; c.absent = q.Absent; c.nom = q.Name ?? c.nom; c.team = q.Team;
                    if (!q.Vis && c.vis) { c.demoA = now; Demo?.Invoke(new Vector2(c.x, c.y), i); }
                    if (q.Vis && !c.vis) { c.x = c.tx; c.y = c.ty; }
                    c.vis = q.Vis;
                }
            b0 = Balle; b1 = new Vector2((float)ev.Ball.X, (float)ev.Ball.Y); bt0 = now;
            bdur = ms / 1000f * (ev.Kind == "goal" ? .42f : .72f);
            bh = ev.Kind == "goal" ? (ev.Aer ? .22f : .07f) : ev.Kind == "save" ? .16f : ev.Kind == "prog" ? (ev.Aer ? .3f : .1f) : .05f;
            if (ev.Kind == "goal") { ButA = now + bdur; ButCote = ev.Goal; reset = true; }
        }

        /// <summary>Avance d'un instant : conduite des voitures, trajet du ballon, but quand le ballon arrive au fond.</summary>
        public void Tick(float dt, float now)
        {
            if (rpA >= 0 && now >= rpA)
            {
                if (now < rpA + rpLen) { if (!Ralenti) { Ralenti = true; CacheBalle = false; RalentiChange?.Invoke(true); } Rejouer(rpDe + (now - rpA) * rpV); return; }
                rpA = -1; Ralenti = false; CacheBalle = true; RalentiChange?.Invoke(false);
            }
            Avancer(dt, now);
            Enregistrer(now);
        }

        void Enregistrer(float now)
        {
            if (rpA >= 0) return;
            int i = (recDebut + recN) % NB;
            if (recN == NB) recDebut = (recDebut + 1) % NB; else recN++;
            var f = rec[i] ?? (rec[i] = new Image());
            f.t = now; f.bx = Balle.x; f.by = Balle.y; f.bz = Z;
            for (int k = 0; k < 6; k++) { var c = V[k]; f.c[k * 4] = c.x; f.c[k * 4 + 1] = c.y; f.c[k * 4 + 2] = c.a; f.c[k * 4 + 3] = c.vis ? c.s + 1 : 0; }
            while (recN > 2 && rec[recDebut].t < now - 5) { recDebut = (recDebut + 1) % NB; recN--; }
        }

        void Rejouer(float tt)
        {
            if (recN < 2) return;
            int j = 1;
            while (j < recN - 1 && rec[(recDebut + j) % NB].t < tt) j++;
            var a = rec[(recDebut + j - 1) % NB]; var b = rec[(recDebut + j) % NB];
            float u = b.t > a.t ? Mathf.Clamp01((tt - a.t) / (b.t - a.t)) : 1;
            Balle = new Vector2(Mathf.Lerp(a.bx, b.bx, u), Mathf.Lerp(a.by, b.by, u)); Z = Mathf.Lerp(a.bz, b.bz, u);
            for (int k = 0; k < 6; k++)
            {
                var c = V[k];
                c.x = Mathf.Lerp(a.c[k * 4], b.c[k * 4], u); c.y = Mathf.Lerp(a.c[k * 4 + 1], b.c[k * 4 + 1], u);
                c.a = a.c[k * 4 + 2] + Mathf.DeltaAngle(a.c[k * 4 + 2] * Mathf.Rad2Deg, b.c[k * 4 + 2] * Mathf.Rad2Deg) * Mathf.Deg2Rad * u;
                float v = b.c[k * 4 + 3]; c.vis = v > 0; c.s = Mathf.Max(0, v - 1) * rpV;
            }
        }

        void Avancer(float dt, float now)
        {
            float maxV = 1.6f * Vitesse;
            foreach (var c in V)
            {
                float dx = c.tx - c.x, dy = c.ty - c.y, d = Mathf.Sqrt(dx * dx + dy * dy);
                float ta = d > .03f ? Mathf.Atan2(dy, dx) : Mathf.Atan2(Balle.y - c.y, Balle.x - c.x);
                float da = Mathf.DeltaAngle(c.a * Mathf.Rad2Deg, ta * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                float tr = (Mathf.Abs(da) > 1.1f ? 5.2f : 3f) * Mathf.Max(1, Vitesse * .7f);
                c.a += Mathf.Clamp(da, -tr * dt, tr * dt);
                float want = d > .03f ? Mathf.Min(maxV, d * 3.4f) * (Mathf.Abs(da) > 1.4f ? .35f : .55f + .45f * Mathf.Cos(da)) : 0;
                c.s += (want - c.s) * Mathf.Min(1, dt * (want > c.s ? 2.4f : 3.6f));
                c.x = Mathf.Clamp(c.x + Mathf.Cos(c.a) * c.s * dt, -.97f, .97f);
                c.y = Mathf.Clamp(c.y + Mathf.Sin(c.a) * c.s * dt, -.95f, .95f);
            }
            float k = Mathf.Clamp01((now - bt0) / Mathf.Max(.01f, bdur)), e = 1 - Mathf.Pow(1 - k, 2.2f);
            Balle = Vector2.Lerp(b0, b1, e); Z = Mathf.Sin(k * Mathf.PI) * bh;
            if (ButA >= 0 && now >= ButA)
            {
                ButA = -1; CacheBalle = true;
                Enregistrer(now);
                But?.Invoke(ButCote, new Vector2(ButCote == 0 ? 1.02f : -1.02f, Balle.y));
                if (AvecRalenti && Vitesse < 4 && recN > 20) { rpA = now + 1.3f; rpDe = now - 3.1f; rpV = .55f; rpLen = 3.1f / rpV; }
            }
        }

        /// <summary>Vrai quand la voiture roule vite (flamme du boost).</summary>
        public bool Rapide(Voiture c) => c.s > 1.6f * Vitesse * .5f;
        /// <summary>Progression du ballon sur son trajet (0 au départ, 1 à l'arrivée).</summary>
        public float Avance(float now) => Mathf.Clamp01((now - bt0) / Mathf.Max(.01f, bdur));
    }
}
