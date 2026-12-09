using UnityEngine;

namespace Kickdrive.Spectacle
{
    /// <summary>
    /// Caméra du match (réalisation « triple A ») et assiette des voitures, présentation seulement : rien ici ne change une position
    /// décidée par le moteur, ni la Lecture.
    /// - Diffusion : caméra latérale basse sur un rail derrière la ligne de touche (sous le liseré du haut du mur), qui panote avec le
    ///   jeu, anticipe le ballon (vitesse lissée) et règle sa focale pour cadrer le ballon et le plus proche joueur de chaque équipe
    ///   (zoom arrière vif, zoom avant lent, comme un cadreur) ; après un but, elle pousse vers la cage et le buteur.
    /// - Voiture : caméra de poursuite accrochée à la voiture (aucun retard de position : la voiture reste à sa place dans l'image,
    ///   au tiers bas), cap lissé vers le ballon, focale qui s'ouvre avec la vitesse.
    /// - Coupes : fondu au noir (changement de caméra, engagement après un but, retour d'une voiture détruite), jamais de saut.
    /// - Assiette : roulis en virage, tangage à l'accélération et au freinage, compression et rebond à l'atterrissage (ressorts).
    /// </summary>
    public sealed partial class Stade3D
    {
        // rail de la caméra de diffusion : sous le liseré du haut du mur (WH = 20), qui reste ainsi sur l'horizon et ne barre pas le terrain
        const float RAIL_Y = 19f, RAIL_Z = -FZ - 19f;
        const float FOV_MIN = 21f, FOV_MAX = 42f;

        Lecture lecCam;
        string vueAppliquee = "tv";
        int voitureAppliquee = -1;
        bool bascule, balleCacheePrec, suivieVisible;
        /// <summary>Part de noir à l'image (0 à 1) et sa cible : fondu au noir des coupes.</summary>
        float noir, noirCible;
        Vector3 balleAvant, vitBalle, visee;
        float lacet;
        int coupeImage = -10;
        readonly Vector3[] cadre = new Vector3[5];

        /// <summary>Coupe franche sous un noir : l'image repart du noir et s'éclaire en ~0,3 s (entrée des équipes, engagement).</summary>
        void CoupeAuNoir() { couper = true; noir = 1; noirCible = 0; }

        /// <summary>Fondu au noir : descend vers sa cible, remonte un peu plus lentement. Appelé à chaque image (match, entrée, ralenti).</summary>
        void MajNoir(float dt)
        {
            float v = noirCible > noir ? 1 / .18f : 1 / .3f;
            noir = Mathf.MoveTowards(noir, noirCible, dt * v);
        }

        /// <summary>Exposition de l'image : base de l'arène, éclair du but, et le noir des coupes (−9 EV ≈ noir).</summary>
        float ExpoNoir => -9f * noir * noir;

        /// <summary>Caméra du match : diffusion le long du terrain, ou derrière une voiture de votre équipe ; tremblement « trauma ».</summary>
        void CameraDuMatch(float dt, Vector3 bw)
        {
            // nouvelle Lecture (nouveau match) : on prend la vue demandée sans fondu
            if (lecCam != L) { lecCam = L; vueAppliquee = Vue; voitureAppliquee = CamVoiture; bascule = false; couper = true; noirCible = 0; balleCacheePrec = L.CacheBalle; vitBalle = Vector3.zero; balleAvant = bw; }
            // changement de caméra demandé : fondu au noir, la coupe se fait dans le noir, puis l'image revient
            if (!bascule && (Vue != vueAppliquee || CamVoiture != voitureAppliquee)) { bascule = true; noirCible = 1; }
            if (bascule && noir >= .999f) { vueAppliquee = Vue; voitureAppliquee = CamVoiture; bascule = false; couper = true; noirCible = 0; }
            // engagement après un but (sans ralenti, ou après lui) : voitures et ballon se replacent d'un coup, la caméra coupe au noir
            if (balleCacheePrec && !L.CacheBalle && !bascule) CoupeAuNoir();
            balleCacheePrec = L.CacheBalle;
            MajNoir(dt);

            // vitesse du ballon (lissée) pour anticiper ; un saut (engagement, ralenti) remet tout à zéro
            var db = bw - balleAvant; balleAvant = bw;
            if (couper || db.sqrMagnitude > 30 * 30 || dt <= 0) vitBalle = Vector3.zero;
            else vitBalle = Vector3.Lerp(vitBalle, db / dt, 1 - Mathf.Exp(-dt * 4));

            Vector3 voulu, pos; float fov;
            int k = voitureAppliquee;
            bool voiture = vueAppliquee == "voiture" && k >= 0 && k < 6 && !L.V[k].absent;
            if (voiture)
            {
                bool vis = L.V[k].vis;
                // la voiture suivie revient après une destruction (elle réapparaît ailleurs) : coupe au noir
                if (vis && !suivieVisible && !couper) CoupeAuNoir();
                suivieVisible = vis;
                if (vis) CamPoursuite(k, bw, dt, out pos, out voulu, out fov);
                // voiture détruite : la caméra reste où elle est et regarde le ballon
                else { pos = camPos; voulu = bw; fov = cam.fieldOfView; }
                if (couper) { camPos = pos; cible = voulu; camVit = Vector3.zero; cam.fieldOfView = fov; couper = false; coupeImage = Time.frameCount; }
                // accrochée à la voiture : pas de retard de position, seule la visée est un peu lissée
                camPos = pos;
                cible = Vector3.Lerp(cible, voulu, 1 - Mathf.Exp(-dt * 9));
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 1 - Mathf.Exp(-dt * 3));
            }
            else
            {
                suivieVisible = false;
                CamDiffusion(bw, out pos, out voulu);
                if (couper) { camPos = pos; cible = voulu; camVit = Vector3.zero; couper = false; coupeImage = Time.frameCount; }
                cible = Vector3.Lerp(cible, voulu, 1 - Mathf.Exp(-dt * 3.4f));
                camPos = Vector3.SmoothDamp(camPos, pos, ref camVit, .55f, Mathf.Infinity, dt);
            }
            // tremblement « trauma » : décalage = trauma² × amplitude, bruit de Perlin continu (pas de saut d'une image à l'autre)
            float tt = Time.unscaledTime * 22, a2 = secousse * secousse * (voiture ? .7f : 1.1f);
            var sh = secousse > 0 ? new Vector3(Mathf.PerlinNoise(tt, 1.3f) - .5f, Mathf.PerlinNoise(4.7f, tt) - .5f, Mathf.PerlinNoise(tt, 9.1f) - .5f) * 2 * a2 : Vector3.zero;
            // diffusion : très léger flottement de tête de caméra (cadreur), coupé avec les animations réduites
            var vie = Vector3.zero;
            if (!voiture && !AnimReduites)
            {
                float u = Time.unscaledTime * .35f;
                vie = new Vector3(Mathf.PerlinNoise(u, 3.1f) - .5f, Mathf.PerlinNoise(7.3f, u) - .5f, 0) * .5f;
            }
            cam.transform.localPosition = camPos + sh;
            cam.transform.LookAt(transform.TransformPoint(cible + vie));
            if (!voiture)
            {
                // focale : cadrer le ballon et le plus proche joueur de chaque équipe (zoom arrière vif, zoom avant lent)
                fov = FocaleDiffusion(bw);
                float taux = fov > cam.fieldOfView ? 2.4f : .8f;
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 1 - Mathf.Exp(-dt * taux));
            }
            secousse = Mathf.Max(0, secousse - dt * 1.4f);
            eclair = Mathf.Max(0, eclair - dt * 1.8f);
            reglage.postExposure.value = expoBase + eclair * 1.1f + ExpoNoir;
            MajObjectif(dt, voiture ? 2 : 1, Vector3.Distance(camPos, cible));
        }

        /// <summary>
        /// Diffusion : point visé = ballon anticipé (vitesse × 0,4 s, au plus 12 m), tiré un peu vers le duel ; après un but, la cage
        /// et le buteur. La caméra glisse sur son rail (x) et avance un peu quand le jeu passe du côté opposé.
        /// </summary>
        void CamDiffusion(Vector3 bw, out Vector3 pos, out Vector3 voulu)
        {
            Vector3 f;
            if (L.CacheBalle && L.ButCote >= 0)
            {
                // après un but, avant le ralenti : la caméra pousse vers la cage, le buteur dans le cadre
                var cage = new Vector3((L.ButCote == 0 ? 1 : -1) * FX, 2, 0);
                int b = L.Buteur;
                f = b >= 0 && b < 6 && voitures[b].gameObject.activeSelf ? Vector3.Lerp(cage, voitures[b].localPosition, .4f) : cage;
            }
            else
            {
                var av = new Vector3(vitBalle.x, 0, vitBalle.z) * .4f;
                if (av.sqrMagnitude > 144) av = av.normalized * 12;
                f = bw + av;
                // le duel : le plus proche joueur de chaque équipe tire un peu la visée (on voit qui va jouer le ballon)
                int pa = PlusProche(0, bw), pb = PlusProche(1, bw);
                if (pa >= 0 && pb >= 0) f = Vector3.Lerp(f, (voitures[pa].localPosition + voitures[pb].localPosition) * .5f, .2f);
                f.y = 1.2f + bw.y * .45f;
            }
            f.x = Mathf.Clamp(f.x, -FX * .92f, FX * .92f); f.z = Mathf.Clamp(f.z, -FZ * .9f, FZ * .9f);
            visee = f;
            voulu = f;
            float loin = Mathf.Clamp01((f.z + FZ * .2f) / (FZ * 1.1f));
            pos = new Vector3(Mathf.Clamp(f.x * .8f, -42f, 42f), RAIL_Y, RAIL_Z + loin * 9f);
        }

        /// <summary>Voiture visible de l'équipe <paramref name="eq"/> (0 bleue : 0 à 2, 1 orange : 3 à 5) la plus proche du ballon, −1 s'il n'y en a pas.</summary>
        int PlusProche(int eq, Vector3 bw)
        {
            int best = -1; float bd = float.MaxValue;
            for (int i = eq * 3; i < eq * 3 + 3; i++)
            {
                var c = L.V[i];
                if (!c.vis || c.absent || !voitures[i].gameObject.activeSelf) continue;
                var d = voitures[i].localPosition - bw; d.y = 0;
                if (d.sqrMagnitude < bd) { bd = d.sqrMagnitude; best = i; }
            }
            return best;
        }

        /// <summary>
        /// Focale de la diffusion : l'angle vertical qui cadre le ballon, le point visé, le plus proche joueur de chaque équipe et,
        /// près d'un but, la cage, en gardant la bande du score (haut) et du commentaire (bas) libres. Plus le ballon va vite, plus large.
        /// </summary>
        float FocaleDiffusion(Vector3 bw)
        {
            int n = 0;
            cadre[n++] = bw; cadre[n++] = visee;
            int pa = PlusProche(0, bw), pb = PlusProche(1, bw);
            if (pa >= 0) cadre[n++] = voitures[pa].localPosition + Vector3.up;
            if (pb >= 0) cadre[n++] = voitures[pb].localPosition + Vector3.up;
            if (Mathf.Abs(bw.x) > FX * .55f && !L.CacheBalle) cadre[n++] = new Vector3(Mathf.Sign(bw.x) * FX, GH * .5f, 0);
            var ct = cam.transform; float asp = Mathf.Max(.5f, cam.aspect), tv = 0;
            for (int i = 0; i < n; i++)
            {
                var q = ct.InverseTransformPoint(transform.TransformPoint(cadre[i]));
                if (q.z < 2) continue;
                // marges : en hauteur l'image utile est ~66 % (bandeau du score, sous-titres), en largeur ~84 % (jauges de boost)
                tv = Mathf.Max(tv, (Mathf.Abs(q.y) + 2.5f) / q.z / .66f, (Mathf.Abs(q.x) + 3f) / q.z / asp / .84f);
            }
            float fov = 2 * Mathf.Atan(tv) * Mathf.Rad2Deg;
            float vit = new Vector2(vitBalle.x, vitBalle.z).magnitude;
            float min = FOV_MIN + Mathf.Clamp01(vit / 60f) * 7f;
            if (L.CacheBalle && L.ButCote >= 0) { min = FOV_MIN - 3; fov = 0; }
            return Mathf.Clamp(Mathf.Max(fov, min), FOV_MIN - 3, FOV_MAX);
        }

        /// <summary>
        /// Poursuite : derrière la voiture, sur la droite qui va du ballon à la voiture (cap lissé), à 14,5 m et 5,4 m de haut ; visée devant
        /// la voiture, qui remonte quand le ballon est haut. La voiture reste au tiers bas de l'image, le ballon au-dessus d'elle.
        /// </summary>
        void CamPoursuite(int k, Vector3 bw, float dt, out Vector3 pos, out Vector3 voulu, out float fov)
        {
            var c = L.V[k];
            var v = Monde(c.x, c.y, 0);
            var vb = bw - v; vb.y = 0;
            float d = vb.magnitude;
            var avant = new Vector3(Mathf.Cos(c.a), 0, -Mathf.Sin(c.a));
            // ballon tout près (ou dessus) : le cap vers le ballon tournerait d'un coup ; on garde le cap (ballon collé), ou l'on
            // mêle celui de la voiture quand le ballon est devant elle (jamais derrière : le ballon passerait entre caméra et voiture)
            var dir = d > 4 ? vb / d : avant;
            if (d > 4 && d < 9 && Vector3.Dot(vb, avant) > 0) dir = Vector3.Slerp(avant, dir, (d - 4) / 5f);
            float voulu0 = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            if (couper) lacet = voulu0;
            else if (d > 4) lacet = Mathf.LerpAngle(lacet, voulu0, 1 - Mathf.Exp(-dt * 4.5f));
            float r = lacet * Mathf.Deg2Rad;
            var cap = new Vector3(Mathf.Sin(r), 0, Mathf.Cos(r));
            float vit = Mathf.Clamp01(c.s / Mathf.Max(.1f, 1.6f * L.Vitesse));
            float dist = 14.5f + vit * 1.5f;
            pos = v - cap * dist + Vector3.up * (5.4f + hauteur[k] * .6f);
            // reste dans l'arène : derrière une voiture collée à son mur, la caméra passait derrière le mur et l'image restait vide (QA #367)
            pos.x = Mathf.Clamp(pos.x, -FX + 2, FX - 2); pos.z = Mathf.Clamp(pos.z, -FZ + 2, FZ - 2);
            pos = DansLesCoins(pos);
            float haut = Mathf.Clamp(bw.y - 3f, 0, 30);
            voulu = v + cap * 14f + Vector3.up * (1.6f + hauteur[k] * .5f + haut * .5f);
            // sensation de vitesse : la focale s'ouvre quand la voiture file
            fov = 60f + vit * 8f;
        }

        /// <summary>
        /// Garde la caméra dans l'octogone : le rectangle seul la laissait passer derrière les pans coupés des coins, et l'image
        /// était vue à travers la vitre teintée et ses liserés bleus. Bord du pan coupé : |z|/FZ + 2,8·|x|/FX ≤ 3,52 (marge comprise).
        /// </summary>
        static Vector3 DansLesCoins(Vector3 p)
        {
            float u = Mathf.Abs(p.x) / FX, w = Mathf.Abs(p.z) / FZ, e = w + 2.8f * u - 3.38f;
            if (e <= 0) return p;
            u -= 2.8f * e / 8.84f; w -= e / 8.84f;
            return new Vector3(Mathf.Sign(p.x) * u * FX, p.y, Mathf.Sign(p.z) * w * FZ);
        }

        /* ---------- assiette des voitures (présentation) ---------- */

        // par voiture : position et vitesse au sol de l'image précédente, ressorts du roulis, du tangage et de la hauteur de caisse
        readonly Vector3[] solPrec = new Vector3[6], vitSol = new Vector3[6];
        readonly float[] roulis = new float[6], roulisV = new float[6], tang = new float[6], tangV = new float[6], caisse = new float[6], caisseV = new float[6], hautAvant = new float[6];
        readonly bool[] assietteVue = new bool[6];

        /// <summary>
        /// Pose la voiture i : position du moteur (<paramref name="sol"/>, hauteur comprise), cap <paramref name="dir"/>, et par-dessus
        /// l'assiette — roulis vers l'extérieur du virage, cabré à l'accélération, plongée au freinage, cabré du saut, compression et
        /// rebond à l'atterrissage. Ressorts amortis (~1,8 Hz) : la voiture a du poids, elle dépasse un peu puis se pose.
        /// La rotation se fait autour du centre de la caisse (0,7 m), pas du sol.
        /// </summary>
        void Poser(int i, Transform t, Vector3 sol, Vector3 dir, bool saute, float dt)
        {
            var sol0 = new Vector3(sol.x, 0, sol.z);
            if (!assietteVue[i] || dt <= 0 || (sol0 - solPrec[i]).sqrMagnitude > 12 * 12)
            {
                // première image, ou saut de position (engagement, début d'un plan du ralenti) : rien à amortir
                assietteVue[i] = true; solPrec[i] = sol0; vitSol[i] = Vector3.zero;
                roulis[i] = roulisV[i] = tang[i] = tangV[i] = caisse[i] = caisseV[i] = 0; hautAvant[i] = sol.y;
            }
            var vit = (sol0 - solPrec[i]) / Mathf.Max(dt, 1e-4f);
            solPrec[i] = sol0;
            var vitAvant = vitSol[i];
            vitSol[i] = Vector3.Lerp(vitSol[i], vit, 1 - Mathf.Exp(-dt * 10));
            var acc = (vitSol[i] - vitAvant) / Mathf.Max(dt, 1e-4f);
            var droite = Vector3.Cross(Vector3.up, dir);
            float lat = Vector3.Dot(acc, droite), lon = Vector3.Dot(acc, dir);
            bool enLAir = sol.y > .5f;
            // cibles : au sol, roulis (degrés, + = penche à gauche) et tangage (− = nez en haut) selon l'accélération ; en l'air, cabré
            float roulisC = enLAir ? 0 : Mathf.Clamp(lat * .03f, -5f, 5f);
            float tangC = saute ? -18f : enLAir ? -6f : Mathf.Clamp(-lon * .022f, -4f, 3.5f) - Mathf.Clamp01(vitSol[i].magnitude / 70f) * 1.2f;
            // atterrissage : la caisse s'écrase puis rebondit, le nez pique un peu
            if (hautAvant[i] > .8f && sol.y < .35f) { caisseV[i] -= Mathf.Clamp(hautAvant[i], 1, 6) * .9f; tangV[i] += 28f; }
            hautAvant[i] = sol.y;
            float caisseC = enLAir ? 0 : -Mathf.Clamp(Mathf.Abs(lat) * .0007f + Mathf.Max(0, -lon) * .0005f, 0, .06f);
            Ressort(ref roulis[i], ref roulisV[i], roulisC, 120, 8, dt);
            Ressort(ref tang[i], ref tangV[i], tangC, saute ? 60 : 120, saute ? 11 : 8, dt);
            Ressort(ref caisse[i], ref caisseV[i], caisseC, 160, 9, dt);
            caisse[i] = Mathf.Clamp(caisse[i], -.32f, .18f);
            var lacetR = Quaternion.LookRotation(dir);
            var rot = lacetR * Quaternion.Euler(tang[i], 0, roulis[i]);
            const float CENTRE = .7f;
            t.localRotation = rot;
            t.localPosition = sol + lacetR * (Vector3.up * CENTRE) - rot * (Vector3.up * CENTRE) + Vector3.up * caisse[i];
        }

        /// <summary>Ressort amorti (raideur k, amortissement a) vers la cible, intégré par petits pas (stable même à 20 images/s).</summary>
        static void Ressort(ref float x, ref float v, float cible, float k, float a, float dt)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt(dt / (1 / 120f)), 1, 8);
            float h = dt / n;
            for (int s = 0; s < n; s++) { v += (-k * (x - cible) - a * v) * h; x += v * h; }
            if (float.IsNaN(x) || float.IsNaN(v)) { x = cible; v = 0; }
        }
    }
}
