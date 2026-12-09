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
            /// <summary>Décalage d'affichage (repère du terrain) ajouté par la séparation visuelle (<see cref="Separer"/>) : x et y le
            /// contiennent ; la conduite vers la place du moteur se fait sans lui.</summary>
            internal float ox, oy;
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
        float rpA = -1, rpLen;
        /// <summary>
        /// Ralenti multi-angles (P16) : chaque plan rejoue une fenêtre qui finit au but (src secondes, à la vitesse v) sous un angle :
        /// 0 derrière le buteur (2,6 s à 0,5), 1 caméra latérale (1,8 s à 0,4), 2 caméra du but (1,2 s à 0,3). Trois plans à ×1, un à ×2.
        /// </summary>
        static readonly (float src, float v)[] PLANS = { (2.6f, .5f), (1.8f, .4f), (1.2f, .3f) };
        /// <summary>Chaque plan du ralenti continue un peu après le but (secondes de jeu) : l'explosion se voit.</summary>
        const float APRES = .9f;
        static float Duree(int i) => (PLANS[i].src + APRES) / PLANS[i].v;
        float rpBut, rpV = .5f; int rpPremier, rpN, voletIdx;
        /// <summary>Durée d'un volet (transition au logo) avant chaque coupe du ralenti : l'image change sous le volet.</summary>
        public const float VOLET = .24f;
        /// <summary>Vrai pendant le ralenti d'un but.</summary>
        public bool Ralenti { get; private set; }
        /// <summary>Angle du ralenti en cours (0 derrière le buteur, 1 latéral, 2 but), −1 hors ralenti ; nombre de plans du ralenti.</summary>
        public int RalentiAngle { get; private set; } = -1;
        public int RalentiPlans => rpN;
        /// <summary>Changement d'angle du ralenti (nouvel angle, −1 à la fin).</summary>
        public event Action<int> AngleChange;
        /// <summary>Un volet commence : la coupe (début, changement d'angle, fin du ralenti) a lieu VOLET secondes plus tard.</summary>
        public event Action Volet;
        /// <summary>Index de la voiture qui a marqué le dernier but (−1 inconnue), pour la caméra derrière le buteur.</summary>
        public int Buteur = -1;
        /// <summary>Passe 11 (jury 10, n° 48) : position du ballon au moment du tir du dernier but (repère du terrain) ; la caméra
        /// « derrière le buteur » se pose sur l'axe tir → but. <see cref="TirConnu"/> faux sans but (captures -ralenti).</summary>
        public Vector2 TirBalle;
        public bool TirConnu;
        /// <summary>Premier angle du ralenti d'un but (0 d'habitude ; les captures -angle n commencent à l'angle n).</summary>
        public int PremierAngle;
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
                c.x = c.tx = (float)q.X; c.y = c.ty = (float)q.Y; c.s = 0; c.vis = !q.Absent && q.Vis; c.absent = q.Absent; c.team = q.Team; c.nom = q.Name ?? ""; c.boost = 33; c.demoA = -1; c.ox = c.oy = 0;
                c.a = Mathf.Atan2(-c.y, -c.x);
            }
            Balle = b0 = b1 = Vector2.zero; Z = 0; bh = 0; ButA = -1; CacheBalle = false; reset = false; premier = true; Kind = "";
            recN = 0; rpA = -1; Buteur = -1; TirConnu = false; if (Ralenti) { Ralenti = false; RalentiAngle = -1; RalentiChange?.Invoke(false); AngleChange?.Invoke(-1); }
        }

        /// <summary>rdEvent : nouvelles cibles des voitures et nouveau trajet du ballon, pour un pas qui dure ms millisecondes.</summary>
        public void Evenement(Evenement ev, float ms, float now)
        {
            Kind = ev.Kind ?? "";
            if (ev.Kind == "kick" && ev.Pos != null && (reset || premier))
            {
                for (int i = 0; i < 6; i++) { var q = ev.Pos[i]; var c = V[i]; c.x = (float)q.X; c.y = (float)q.Y; c.s = 0; c.a = Mathf.Atan2(-c.y, -c.x); c.vis = !q.Absent; c.ox = c.oy = 0; }
                Balle = Vector2.zero; b0 = b1 = Vector2.zero; Z = 0; CacheBalle = false; reset = false; ButCote = -1;
            }
            premier = false;
            if (ev.Pos != null)
                for (int i = 0; i < 6; i++)
                {
                    var q = ev.Pos[i]; var c = V[i];
                    c.tx = (float)q.X; c.ty = (float)q.Y; c.boost = (float)q.Boost; c.absent = q.Absent; c.nom = q.Name ?? c.nom; c.team = q.Team;
                    if (!q.Vis && c.vis) { c.demoA = now; Demo?.Invoke(new Vector2(c.x, c.y), i); }
                    if (q.Vis && !c.vis) { c.x = c.tx; c.y = c.ty; c.ox = c.oy = 0; }
                    c.vis = q.Vis;
                }
            b0 = Balle; b1 = new Vector2((float)ev.Ball.X, (float)ev.Ball.Y); bt0 = now;
            bdur = ms / 1000f * (ev.Kind == "goal" ? .42f : .72f);
            bh = ev.Kind == "goal" ? (ev.Aer ? .22f : .07f) : ev.Kind == "save" ? .16f : ev.Kind == "prog" ? (ev.Aer ? .3f : .1f) : .05f;
            if (ev.Kind == "goal")
            {
                ButA = now + bdur; ButCote = ev.Goal; reset = true; Buteur = -1;
                TirBalle = b0; TirConnu = true;
                string bn = ev.Act?.P?.Nom;
                if (ev.Pos != null && bn != null) for (int i = 0; i < 6; i++) if (ev.Pos[i] != null && ev.Pos[i].Name == bn) Buteur = i;
            }
        }

        /// <summary>Avance d'un instant : conduite des voitures, trajet du ballon, but quand le ballon arrive au fond.</summary>
        public void Tick(float dt, float now)
        {
            if (rpA >= 0)
            {
                // volet avant chaque coupe : début, changement de plan, fin
                float b = rpA; for (int k = 0; k < voletIdx && k < rpN; k++) b += Duree(rpPremier + k);
                if (voletIdx <= rpN && now >= b - VOLET) { voletIdx++; Volet?.Invoke(); }
            }
            if (rpA >= 0 && now >= rpA)
            {
                if (now < rpA + rpLen)
                {
                    if (!Ralenti) { Ralenti = true; CacheBalle = false; foreach (var v in V) v.ox = v.oy = 0; RalentiChange?.Invoke(true); }
                    float e = now - rpA; int k = 0;
                    while (k < rpN - 1 && e >= Duree(rpPremier + k)) { e -= Duree(rpPremier + k); k++; }
                    var p = PLANS[rpPremier + k];
                    if (RalentiAngle != rpPremier + k) { RalentiAngle = rpPremier + k; foreach (var v in V) v.ox = v.oy = 0; AngleChange?.Invoke(RalentiAngle); }
                    rpV = p.v; Rejouer(rpBut - p.src + e * p.v);
                    // les images enregistrées sont déjà séparées ; on garde la séparation entre deux images interpolées
                    for (int q = 0; q < 6; q++) { V[q].x += V[q].ox; V[q].y += V[q].oy; }
                    Separer(dt);
                    return;
                }
                rpA = -1; Ralenti = false; RalentiAngle = -1; CacheBalle = true; RalentiChange?.Invoke(false); AngleChange?.Invoke(-1);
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
            // la conduite se fait depuis la position sans le décalage de séparation (rajouté ensuite par Separer)
            foreach (var c in V) { c.x -= c.ox; c.y -= c.oy; }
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
            foreach (var c in V) { c.x += c.ox; c.y += c.oy; }
            Separer(dt);
            if (ButA >= 0 && now >= ButA)
            {
                ButA = -1; CacheBalle = true;
                Enregistrer(now);
                But?.Invoke(ButCote, new Vector2(ButCote == 0 ? 1.02f : -1.02f, Balle.y));
                if (AvecRalenti && Vitesse < 4 && recN > 20) LancerRalenti(now, 1.3f, Vitesse < 2 ? 3 : 1, PremierAngle);
            }
        }

        /// <summary>
        /// Prépare le ralenti des dernières secondes enregistrées (le but est à <paramref name="now"/>), qui commence
        /// <paramref name="delai"/> secondes plus tard, avec <paramref name="plans"/> angles à partir de <paramref name="premier"/>.
        /// Aussi pour les captures (-ralenti), sans but.
        /// </summary>
        public void LancerRalenti(float now, float delai, int plans, int premier = 0)
        {
            if (recN < 2) return;
            rpPremier = Mathf.Clamp(premier, 0, PLANS.Length - 1); rpN = Mathf.Clamp(plans, 1, PLANS.Length - rpPremier);
            rpBut = now; rpA = now + delai; voletIdx = 0; rpLen = 0;
            for (int k = 0; k < rpN; k++) rpLen += Duree(rpPremier + k);
        }

        /* ---------- séparation visuelle des voitures (jury AAA n°3 : « les voitures se traversent ») ---------- */
        /// <summary>Demi-longueur et demi-largeur du terrain en mètres (Stade3D.FX et FZ) : la séparation se calcule en mètres.</summary>
        const float MX = 51.2f, MY = 41f;
        /// <summary>Chaque voiture = deux cercles de rayon RC, à ±DC mètres de son centre le long de son cap (≈ 4,7 × 2,4 m) ;
        /// ballon de rayon RB (Stade3D.BR) ; hauteur sous laquelle le ballon touche les voitures (m, centre au-dessus du rayon).</summary>
        // passe 12 (jury 11, n° 45 et 48) : « voiture orange et voiture bleue l'une dans l'autre » au but et au ralenti : rayon de
        // collision visuel élargi au gabarit réel des modèles (aileron et pare-chocs compris, ≈ 5,2 × 2,8 m), correction entière à
        // chaque passe (plus seulement 30 % par image : à vitesse ×2 les caisses se croisaient avant d'être séparées), une passe
        // de plus et un décalage permis plus grand
        const float RC = 1.4f, DC = 1.25f, RB = 1.45f, H_CONTACT = 1.5f, DECAL_MAX = 9f;
        /// <summary>Demi-largeur de la bouche du but (Stade3D.GW) et marge autour des montants (rayon du poteau et du nez de la voiture).</summary>
        const float GW = 8.9f, MARGE_POTEAU = 1.5f;

        /// <summary>
        /// Répulsion douce entre les voitures affichées, et des voitures avec le ballon bas : un décalage (ox, oy) qui pousse les
        /// caisses hors l'une de l'autre en quelques images et revient doucement à zéro quand elles s'écartent. Purement visuel : les
        /// places, le ballon, les événements et le score du moteur ne changent pas ; la conduite vers la place du moteur l'ignore.
        /// Calculé avant l'enregistrement : le ralenti rejoue des voitures déjà séparées.
        /// </summary>
        void Separer(float dt)
        {
            if (dt <= 0) return;
            float dec = Mathf.Exp(-dt * 1.2f), f = 1;
            foreach (var c in V)
            {
                float nx = c.ox * dec, ny = c.oy * dec;
                c.x += nx - c.ox; c.y += ny - c.oy; c.ox = nx; c.oy = ny;
            }
            bool ballon = !CacheBalle && Z * 46 < H_CONTACT;
            float bxm = Balle.x * MX, bym = Balle.y * MY;
            for (int it = 0; it < 4; it++)
            {
                for (int i = 0; i < 6; i++)
                {
                    var a = V[i]; if (!a.vis || a.absent) continue;
                    float ca = Mathf.Cos(a.a) * DC, sa = Mathf.Sin(a.a) * DC, ax = a.x * MX, ay = a.y * MY;
                    for (int j = i + 1; j < 6; j++)
                    {
                        var b = V[j]; if (!b.vis || b.absent) continue;
                        float bx = b.x * MX, by = b.y * MY;
                        if ((ax - bx) * (ax - bx) + (ay - by) * (ay - by) > 36) continue;
                        float cb = Mathf.Cos(b.a) * DC, sb = Mathf.Sin(b.a) * DC;
                        // paire de cercles la plus proche (avant/arrière de chaque voiture)
                        float best = float.MaxValue, dx = 0, dy = 0;
                        for (int u = -1; u <= 1; u += 2)
                            for (int w = -1; w <= 1; w += 2)
                            {
                                float ex = ax + u * ca - (bx + w * cb), ey = ay + u * sa - (by + w * sb), d2 = ex * ex + ey * ey;
                                if (d2 < best) { best = d2; dx = ex; dy = ey; }
                            }
                        if (best >= 4 * RC * RC) continue;
                        float d = Mathf.Sqrt(best);
                        if (d < 1e-3f) { dx = ax - bx; dy = ay - by; d = Mathf.Sqrt(dx * dx + dy * dy); if (d < 1e-3f) { dx = i - j; dy = .5f; d = Mathf.Sqrt(dx * dx + dy * dy); } }
                        float p = (2 * RC - Mathf.Min(d, 2 * RC)) * .5f * f / d;
                        Decaler(a, dx * p, dy * p); Decaler(b, -dx * p, -dy * p);
                        ax = a.x * MX; ay = a.y * MY;
                    }
                    if (!ballon) continue;
                    // ballon bas : la voiture s'arrête contre lui au lieu de le traverser (le ballon garde son trajet)
                    float best2 = float.MaxValue, gx = 0, gy = 0;
                    for (int u = -1; u <= 1; u += 2)
                    {
                        float ex = ax + u * ca - bxm, ey = ay + u * sa - bym, d2 = ex * ex + ey * ey;
                        if (d2 < best2) { best2 = d2; gx = ex; gy = ey; }
                    }
                    float rr = RC + RB * .9f;
                    if (best2 >= rr * rr) continue;
                    float dd = Mathf.Sqrt(best2);
                    if (dd < 1e-3f) { gx = -Mathf.Cos(a.a); gy = -Mathf.Sin(a.a); dd = 1; }
                    float q = (rr - Mathf.Min(dd, rr)) * f / dd;
                    Decaler(a, gx * q, gy * q);
                }
            }
            // passe 12 (jury 11, n° 46) : une voiture hors de la bouche du but ne traverse ni le mur du fond ni les montants : son
            // nez (centre + DC + RC le long de x) reste avant la ligne de but ; dans la bouche, elle peut y entrer comme avant
            foreach (var c in V)
            {
                if (!c.vis || c.absent) continue;
                float xm = c.x * MX, ym = Mathf.Abs(c.y * MY);
                if (ym < GW - MARGE_POTEAU) continue;
                float nez = Mathf.Abs(Mathf.Cos(c.a)) * (DC + RC) + Mathf.Abs(Mathf.Sin(c.a)) * RC, lim = MX - nez;
                if (Mathf.Abs(xm) <= lim) continue;
                // contre le mur du fond ou un montant : recul jusqu'à la ligne (décalage d'affichage seulement)
                Decaler(c, (Mathf.Sign(xm) * lim - xm), 0);
            }
        }

        /// <summary>
        /// Passe 12 (jury 11, n° 46) : hauteur d'affichage maximale d'une voiture (mètres, sous son châssis) à la position <paramref name="x"/>,
        /// <paramref name="y"/> du terrain : près d'un but et dans sa largeur, le toit reste sous la barre transversale (Stade3D.GH, moins le
        /// rayon de la barre et la hauteur de la caisse) ; ailleurs, pas de limite. Purement visuel.
        /// </summary>
        public static float HauteurMax(float x, float y)
        {
            const float GH = 6.6f, RP = .19f, CAISSE = 1.6f, PRES = 7f;
            float xm = Mathf.Abs(x * MX), ym = Mathf.Abs(y * MY);
            if (xm < MX - PRES || ym > GW + 2.5f) return float.MaxValue;
            return GH - RP - CAISSE;
        }

        /// <summary>Ajoute un décalage en mètres à une voiture (borné, toujours dans le terrain).</summary>
        static void Decaler(Voiture c, float mx, float my)
        {
            float nx = Mathf.Clamp(c.ox + mx / MX, -DECAL_MAX / MX, DECAL_MAX / MX), ny = Mathf.Clamp(c.oy + my / MY, -DECAL_MAX / MY, DECAL_MAX / MY);
            float x = Mathf.Clamp(c.x - c.ox + nx, -.97f, .97f), y = Mathf.Clamp(c.y - c.oy + ny, -.95f, .95f);
            c.ox += x - c.x; c.oy += y - c.y; c.x = x; c.y = y;
        }

        /// <summary>Le joueur saute le ralenti (A / Entrée) : il finit à l'image suivante, après un dernier volet.</summary>
        public void SauterRalenti(float now)
        {
            if (rpA < 0) return;
            if (now < rpA) { rpA = -1; return; }
            rpLen = Mathf.Min(rpLen, now - rpA + VOLET); voletIdx = rpN + 1; Volet?.Invoke();
        }

        /// <summary>Le ballon et les voitures sont enregistrés depuis assez longtemps pour un ralenti (captures).</summary>
        public bool PeutRalentir => recN > 20 && rpA < 0;

        /// <summary>Vrai quand la voiture roule vite (flamme du boost).</summary>
        public bool Rapide(Voiture c) => c.s > 1.6f * Vitesse * .5f;
        /// <summary>Progression du ballon sur son trajet (0 au départ, 1 à l'arrivée).</summary>
        public float Avance(float now) => Mathf.Clamp01((now - bt0) / Mathf.Max(.01f, bdur));
    }
}
