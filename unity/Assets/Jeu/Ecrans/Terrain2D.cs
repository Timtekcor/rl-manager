using System;
using System.Collections.Generic;
using Kickdrive.Coeur.Moteur;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kickdrive.Ecrans
{
    /// <summary>Le match vu de haut (vue 2D de repli, RD et rdUpdate de js/spectacle/match2d.js) : les voitures roulent vers la place
    /// que leur donne chaque événement du moteur, le ballon suit son trajet, démos et buts ont leurs effets. Côté 0 en bleu, côté 1 en orange.
    /// Rien ici ne tire au hasard du moteur : un System.Random à part sert seulement aux étincelles.</summary>
    public sealed class Terrain2D : VisualElement
    {
        sealed class Voiture { public float x, y, a, s, tx, ty, boost = 33; public bool vis = true, absent; public int team; public string nom = ""; }
        struct Part { public Vector2 p, v; public float vie, max, taille; public Color c; }
        struct Anneau { public Vector2 p; public float r, max, vie; public Color c; }

        public static readonly Color[] Equipe = { new Color32(0x3d, 0x8c, 0xff, 0xff), new Color32(0xff, 0x92, 0x33, 0xff) };
        static readonly Color[] Clair = { new Color32(0x9c, 0xc6, 0xff, 0xff), new Color32(0xff, 0xcf, 0x9a, 0xff) };
        static readonly Color Gazon0 = new Color32(0x17, 0x63, 0x3a, 0xff), Gazon1 = new Color32(0x1b, 0x73, 0x43, 0xff), Bord = new Color32(0x0e, 0x2a, 0x1c, 0xff);

        readonly Voiture[] v = new Voiture[6];
        readonly Label[] noms = new Label[6];
        readonly List<Part> parts = new List<Part>();
        readonly List<Anneau> anneaux = new List<Anneau>();
        readonly List<Vector2> trace = new List<Vector2>();
        readonly System.Random rnd = new System.Random(4242);
        Vector2 balle, b0, b1; float bt0, bdur = 1, bh, z;
        float butA = -1, flash; int butCote; bool reset, cacheBalle, premier = true;
        float avant = -1;
        /// <summary>Vitesse de lecture (×1, ×2, ×4).</summary>
        public float Vitesse = 1;

        public Terrain2D()
        {
            AddToClassList("t2d");
            for (int i = 0; i < 6; i++)
            {
                v[i] = new Voiture { absent = true, vis = false, team = i < 3 ? 0 : 1 };
                var l = new Label(); l.AddToClassList("t2d-nom"); l.pickingMode = PickingMode.Ignore; l.style.position = Position.Absolute; noms[i] = l; Add(l);
            }
            generateVisualContent += Dessiner;
            schedule.Execute(Tick).Every(16);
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
                var q = pos[i]; var c = v[i];
                c.x = c.tx = (float)q.X; c.y = c.ty = (float)q.Y; c.s = 0; c.vis = !q.Absent && q.Vis; c.absent = q.Absent; c.team = q.Team; c.nom = q.Name ?? ""; c.boost = 33;
                c.a = Mathf.Atan2(-c.y, -c.x);
            }
            balle = b0 = b1 = Vector2.zero; z = 0; parts.Clear(); anneaux.Clear(); trace.Clear(); butA = -1; flash = 0; cacheBalle = false; reset = false; premier = true;
            MarkDirtyRepaint();
        }

        /// <summary>rdEvent : nouvelles cibles des voitures et nouveau trajet du ballon, pour un pas qui dure ms millisecondes.</summary>
        public void Evenement(Evenement ev, float ms)
        {
            float now = Time.unscaledTime;
            if (ev.Kind == "kick" && ev.Pos != null && (reset || premier))
            {
                for (int i = 0; i < 6; i++) { var q = ev.Pos[i]; var c = v[i]; c.x = (float)q.X; c.y = (float)q.Y; c.s = 0; c.a = Mathf.Atan2(-c.y, -c.x); c.vis = !q.Absent; }
                balle = Vector2.zero; parts.Clear(); trace.Clear(); cacheBalle = false; reset = false;
            }
            premier = false;
            if (ev.Pos != null)
                for (int i = 0; i < 6; i++)
                {
                    var q = ev.Pos[i]; var c = v[i];
                    c.tx = (float)q.X; c.ty = (float)q.Y; c.boost = (float)q.Boost; c.absent = q.Absent; c.nom = q.Name ?? c.nom; c.team = q.Team;
                    if (!q.Vis && c.vis)
                    {
                        Eclats(new Vector2(c.x, c.y), 40, .9f, new Color[] { new Color32(0xff, 0x8a, 0x1f, 0xff), new Color32(0xff, 0xd2, 0x5c, 0xff), new Color32(0x3a, 0x3f, 0x48, 0xff), Color.white });
                        anneaux.Add(new Anneau { p = new Vector2(c.x, c.y), r = 0, max = .12f, vie = .6f, c = new Color32(0xff, 0x8a, 0x1f, 0xff) });
                    }
                    if (q.Vis && !c.vis) { c.x = c.tx; c.y = c.ty; }
                    c.vis = q.Vis;
                }
            b0 = balle; b1 = new Vector2((float)ev.Ball.X, (float)ev.Ball.Y); bt0 = now;
            bdur = ms / 1000f * (ev.Kind == "goal" ? .42f : .72f);
            bh = ev.Kind == "goal" ? (ev.Aer ? .22f : .07f) : ev.Kind == "save" ? .16f : ev.Kind == "prog" ? (ev.Aer ? .3f : .1f) : .05f;
            if (ev.Kind == "goal") { butA = now + bdur; butCote = ev.Goal; reset = true; }
        }

        void Eclats(Vector2 p, int n, float pw, Color[] cols)
        {
            for (int i = 0; i < n && parts.Count < 700; i++)
            {
                float a = (float)(rnd.NextDouble() * Math.PI * 2), s = (float)(.2 + rnd.NextDouble()) * pw * .5f;
                float vie = .6f + (float)rnd.NextDouble() * .9f;
                parts.Add(new Part { p = p, v = new Vector2(Mathf.Cos(a) * s, Mathf.Sin(a) * s * .8f), vie = vie, max = vie, taille = .006f + (float)rnd.NextDouble() * .008f, c = cols[i % cols.Length] });
            }
        }

        void Tick()
        {
            float now = Time.unscaledTime;
            float dt = avant < 0 ? 0 : Mathf.Min(.05f, now - avant); avant = now;
            float maxV = 1.6f * Vitesse;
            foreach (var c in v)
            {
                float dx = c.tx - c.x, dy = c.ty - c.y, d = Mathf.Sqrt(dx * dx + dy * dy);
                float ta = d > .03f ? Mathf.Atan2(dy, dx) : Mathf.Atan2(balle.y - c.y, balle.x - c.x);
                float da = Mathf.DeltaAngle(c.a * Mathf.Rad2Deg, ta * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                float tr = (Mathf.Abs(da) > 1.1f ? 5.2f : 3f) * Mathf.Max(1, Vitesse * .7f);
                c.a += Mathf.Clamp(da, -tr * dt, tr * dt);
                float want = d > .03f ? Mathf.Min(maxV, d * 3.4f) * (Mathf.Abs(da) > 1.4f ? .35f : .55f + .45f * Mathf.Cos(da)) : 0;
                c.s += (want - c.s) * Mathf.Min(1, dt * (want > c.s ? 2.4f : 3.6f));
                c.x = Mathf.Clamp(c.x + Mathf.Cos(c.a) * c.s * dt, -.97f, .97f);
                c.y = Mathf.Clamp(c.y + Mathf.Sin(c.a) * c.s * dt, -.95f, .95f);
                if (c.vis && !c.absent && c.s > maxV * .5f && parts.Count < 700)
                {
                    float ca = Mathf.Cos(c.a), sa = Mathf.Sin(c.a);
                    parts.Add(new Part { p = new Vector2(c.x - ca * .04f, c.y - sa * .04f), v = new Vector2(-ca * .25f + ((float)rnd.NextDouble() - .5f) * .15f, -sa * .25f + ((float)rnd.NextDouble() - .5f) * .15f), vie = .28f, max = .28f, taille = .006f, c = Clair[c.team] });
                }
            }
            float k = Mathf.Clamp01((now - bt0) / Mathf.Max(.01f, bdur)), e = 1 - Mathf.Pow(1 - k, 2.2f);
            balle = Vector2.Lerp(b0, b1, e); z = Mathf.Sin(k * Mathf.PI) * bh;
            if (k < 1 && !cacheBalle) { trace.Add(balle); if (trace.Count > 14) trace.RemoveAt(0); } else if (trace.Count > 0) trace.RemoveAt(0);
            if (butA >= 0 && now >= butA)
            {
                butA = -1; flash = 1; cacheBalle = true;
                float gx = butCote == 0 ? 1.02f : -1.02f;
                Eclats(new Vector2(gx, balle.y), 170, 1.4f, new[] { Equipe[butCote], Clair[butCote], Color.white, (Color)new Color32(0xff, 0xe0, 0x7a, 0xff) });
                anneaux.Add(new Anneau { p = new Vector2(gx, balle.y), r = 0, max = .5f, vie = .9f, c = Equipe[butCote] });
            }
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                var p = parts[i]; p.p += p.v * dt; p.v *= Mathf.Max(0, 1 - dt * 1.5f); p.vie -= dt;
                if (p.vie <= 0) parts.RemoveAt(i); else parts[i] = p;
            }
            for (int i = anneaux.Count - 1; i >= 0; i--)
            {
                var a = anneaux[i]; a.vie -= dt; a.r += dt * a.max * 1.8f;
                if (a.vie <= 0) anneaux.RemoveAt(i); else anneaux[i] = a;
            }
            flash = Mathf.Max(0, flash - dt * 2.4f);
            PlacerNoms();
            MarkDirtyRepaint();
        }

        /* ---------- repère : le terrain garde ses proportions (51,2 × 41) au centre de l'élément ---------- */
        Rect Zone()
        {
            var r = contentRect; float mx = 60, mh = 72, mb = 64;
            float w = r.width - 2 * mx, h = r.height - mh - mb;
            float ratio = 1.25f * 1.08f;
            if (w / h > ratio) { float nw = h * ratio; return new Rect(r.x + (r.width - nw) / 2, r.y + mh, nw, h); }
            float nh = w / ratio; return new Rect(r.x + mx, r.y + mh + (h - nh) / 2, w, nh);
        }

        Vector2 P(Rect z, float fx, float fy) => new Vector2(z.center.x + fx * z.width / 2 / 1.08f, z.center.y + fy * z.height / 2);
        float Echelle(Rect z) => z.height / 2;

        void PlacerNoms()
        {
            var zr = Zone(); if (zr.width < 20) return;
            for (int i = 0; i < 6; i++)
            {
                var c = v[i]; var l = noms[i];
                bool on = c.vis && !c.absent && !string.IsNullOrEmpty(c.nom);
                l.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
                if (!on) continue;
                if (l.text != c.nom) l.text = c.nom;
                var p = P(zr, c.x, c.y);
                l.style.left = p.x - 60; l.style.top = p.y - Echelle(zr) * .1f - 20;
                l.style.color = Clair[c.team];
            }
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var zr = Zone(); if (zr.width < 20) return;
            var pt = mgc.painter2D; float S = Echelle(zr);
            Vector2 Q(float x, float y) => P(zr, x, y);
            void Poly(Color c, params Vector2[] pts) { pt.fillColor = c; pt.BeginPath(); pt.MoveTo(pts[0]); for (int i = 1; i < pts.Length; i++) pt.LineTo(pts[i]); pt.ClosePath(); pt.Fill(); }
            void Rond(Vector2 c, float r, Color col) { pt.fillColor = col; pt.BeginPath(); pt.Arc(c, r, 0, 360); pt.Fill(); }

            // abords, puis le terrain octogonal à bandes
            Poly(Bord, Q(-1.12f, -.8f), Q(-.98f, -1.08f), Q(.98f, -1.08f), Q(1.12f, -.8f), Q(1.12f, .8f), Q(.98f, 1.08f), Q(-.98f, 1.08f), Q(-1.12f, .8f));
            var F = new[] { Q(-1, -.72f), Q(-.9f, -1), Q(.9f, -1), Q(1, -.72f), Q(1, .72f), Q(.9f, 1), Q(-.9f, 1), Q(-1, .72f) };
            Poly(Gazon0, F);
            const int N = 14;
            for (int i = 0; i < N; i++) if (i % 2 == 1) { float a = -.9f + i * 1.8f / N, b = a + 1.8f / N; Poly(Gazon1, Q(a, -1), Q(b, -1), Q(b, 1), Q(a, 1)); }
            Poly(Dessin.A(Equipe[0], .035f), Q(-1, -.72f), Q(-.9f, -1), Q(0, -1), Q(0, 1), Q(-.9f, 1), Q(-1, .72f));
            Poly(Dessin.A(Equipe[1], .03f), Q(0, -1), Q(.9f, -1), Q(1, -.72f), Q(1, .72f), Q(.9f, 1), Q(0, 1));

            // lignes
            pt.strokeColor = new Color(1, 1, 1, .75f); pt.lineWidth = 2; pt.lineJoin = LineJoin.Round;
            pt.BeginPath(); pt.MoveTo(F[0]); for (int i = 1; i < F.Length; i++) pt.LineTo(F[i]); pt.ClosePath(); pt.Stroke();
            pt.strokeColor = new Color(1, 1, 1, .45f);
            pt.BeginPath(); pt.MoveTo(Q(0, -1)); pt.LineTo(Q(0, 1)); pt.Stroke();
            pt.BeginPath(); pt.Arc(Q(0, 0), S * .2f, 0, 360); pt.Stroke();
            Rond(Q(0, 0), 3, new Color(1, 1, 1, .6f));
            // surfaces de réparation et buts
            const float GW = .217f, GD = .07f;
            for (int i = 0; i < 2; i++)
            {
                float sx = i == 0 ? -1 : 1;
                pt.strokeColor = new Color(1, 1, 1, .35f);
                pt.BeginPath(); pt.MoveTo(Q(sx, -.42f)); pt.LineTo(Q(sx * .8f, -.42f)); pt.LineTo(Q(sx * .8f, .42f)); pt.LineTo(Q(sx, .42f)); pt.Stroke();
                var col = Equipe[i];
                Poly(Dessin.A(col, .35f), Q(sx, -GW), Q(sx * (1 + GD), -GW), Q(sx * (1 + GD), GW), Q(sx, GW));
                pt.strokeColor = col; pt.lineWidth = 3;
                pt.BeginPath(); pt.MoveTo(Q(sx, -GW)); pt.LineTo(Q(sx * (1 + GD), -GW)); pt.LineTo(Q(sx * (1 + GD), GW)); pt.LineTo(Q(sx, GW)); pt.Stroke();
                pt.lineWidth = 2;
            }
            // pastilles de boost
            foreach (var (bx, by) in new[] { (-.75f, -.82f), (-.75f, .82f), (.75f, -.82f), (.75f, .82f), (0f, -.9f), (0f, .9f), (-.95f, 0f), (.95f, 0f) })
            { Rond(Q(bx, by), S * .035f, new Color(1, .78f, .25f, .22f)); Rond(Q(bx, by), S * .016f, new Color(1, .84f, .4f, .9f)); }

            // anneaux et étincelles
            foreach (var a in anneaux)
            {
                pt.strokeColor = Dessin.A(a.c, Mathf.Clamp01(a.vie)); pt.lineWidth = 3;
                pt.BeginPath(); pt.Arc(Q(a.p.x, a.p.y), a.r * S * 2, 0, 360); pt.Stroke();
            }
            foreach (var p in parts) Rond(Q(p.p.x, p.p.y), p.taille * S * 2, Dessin.A(p.c, Mathf.Clamp01(p.vie / p.max)));

            // voitures
            for (int i = 0; i < 6; i++)
            {
                var c = v[i]; if (!c.vis || c.absent) continue;
                var o = Q(c.x, c.y); float L = S * .075f, W = S * .045f;
                Vector2 dir = new Vector2(Mathf.Cos(c.a), Mathf.Sin(c.a)), nor = new Vector2(-dir.y, dir.x);
                Vector2 R(float f, float l) => o + dir * (f * L) + nor * (l * W);
                Rond(o + new Vector2(2, 3), L * .62f, new Color(0, 0, 0, .28f));
                Rond(o, L * .95f, Dessin.A(Equipe[c.team], .16f));
                Poly(Equipe[c.team], R(.62f, 0), R(.35f, .5f), R(-.5f, .5f), R(-.55f, 0), R(-.5f, -.5f), R(.35f, -.5f));
                Poly(Dessin.A(Color.black, .35f), R(.18f, .32f), R(-.2f, .3f), R(-.2f, -.3f), R(.18f, -.32f));
                pt.strokeColor = new Color(1, 1, 1, .85f); pt.lineWidth = 1.5f;
                pt.BeginPath(); pt.MoveTo(R(.62f, 0)); pt.LineTo(R(.35f, .5f)); pt.LineTo(R(-.5f, .5f)); pt.LineTo(R(-.55f, 0)); pt.LineTo(R(-.5f, -.5f)); pt.LineTo(R(.35f, -.5f)); pt.ClosePath(); pt.Stroke();
                if (c.s > 1.6f * Vitesse * .5f) Poly(new Color(1, .85f, .45f, .9f), R(-.55f, .2f), R(-.95f, 0), R(-.55f, -.2f));
            }

            // ballon : ombre, trace, ballon (plus gros quand il est en l'air)
            if (!cacheBalle)
            {
                var bp = Q(balle.x, balle.y);
                for (int i = 0; i < trace.Count; i++) Rond(Q(trace[i].x, trace[i].y), S * .018f * (i + 1) / trace.Count, new Color(1, 1, 1, .25f * (i + 1) / trace.Count));
                Rond(bp + new Vector2(z * S * .6f, z * S * .9f), S * .03f, new Color(0, 0, 0, .35f));
                var bz = bp - new Vector2(0, z * S * .5f);
                Rond(bz, S * (.032f + z * .06f), new Color(1, 1, 1, .2f));
                Rond(bz, S * (.024f + z * .04f), Color.white);
                Rond(bz + new Vector2(-S * .006f, -S * .006f), S * .008f, new Color(.75f, .8f, .9f, 1));
            }

            if (flash > 0) Poly(Dessin.A(Equipe[butCote], flash * .22f), contentRect.min, new Vector2(contentRect.xMax, contentRect.yMin), contentRect.max, new Vector2(contentRect.xMin, contentRect.yMax));
        }
    }
}
