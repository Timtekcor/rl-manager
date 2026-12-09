using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Moteur;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kickdrive.Spectacle
{
    /// <summary>
    /// Mode « vitrine » du stade (fond animé de l'accueil, voir Vitrine.cs) : le Grand Dôme vide, la nuit, deux voitures aux couleurs du
    /// club garées au centre sous un projecteur, le ballon posé à côté, fumée légère et lyres qui balaient ; une caméra de cinéma
    /// enchaîne quatre plans lents (orbite basse, travelling au ras du sol, plongée qui tourne, grue large) séparés par un fondu au noir.
    /// Rien du match : une Lecture immobile, que personne ne fait avancer ; aucun public, aucun événement, aucun son.
    /// Un match qui active le stade (Activer avec sa Lecture) met fin à la vitrine tout seul, à l'image suivante.
    /// </summary>
    public sealed partial class Stade3D
    {
        Lecture lecVitrine;
        bool vitrine;
        float vitrineDebut;
        int vitrineImage, vitrinePlan = -1;
        Light projVitrine;
        // réglages du match mis de côté pendant la vitrine (rendus à l'arrêt, s'il n'y a pas de match entre-temps)
        string areneAvant; float remplAvant, fervAvant; Rect zoneAvant;

        /// <summary>La vitrine occupe le stade.</summary>
        public bool VitrineActive => vitrine && L != null && L == lecVitrine;
        /// <summary>La vitrine a rendu ses premières images (avant : texture vide, à ne pas montrer).</summary>
        public bool VitrinePrete => VitrineActive && Time.frameCount - vitrineImage > 2;

        // durée d'un plan, et leur ordre : orbite basse (0), travelling au ras du sol (2), plongée (3), grue large (1)
        const float VITRINE_PLAN = 10f;
        static readonly int[] VITRINE_ORDRE = { 0, 2, 3, 1 };
        // centre du sujet (les deux voitures et le ballon)
        static readonly Vector3 VITRINE_S = new Vector3(0, .9f, .5f);

        /// <summary>
        /// Démarre la vitrine (rendu en w × h, avant l'échelle de qualité) aux couleurs du club. Faux si le stade est pris par un match
        /// ou s'il n'y a pas de carte graphique. Déjà active : seules les couleurs changent.
        /// </summary>
        public bool DemarrerVitrine(Color club, Color club2, int w, int h)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return false;
            if (L != null && L != lecVitrine) return false;
            if (VitrineActive) { LivreeVitrine(club, club2); return true; }
            try
            {
                if (lecVitrine == null) lecVitrine = new Lecture();
                lecVitrine.Placer(PlacesVitrine());
                // voitures garées côte à côte, nez vers la caméra (côté −z du stade), la deuxième un peu de biais ; ballon posé devant à droite
                lecVitrine.V[0].a = Mathf.PI / 2; lecVitrine.V[1].a = Mathf.PI / 2 + .28f;
                lecVitrine.Balle = new Vector2(8.5f / FX, 3.6f / FZ);
                if (!vitrine) { areneAvant = Arene; remplAvant = Remplissage; fervAvant = Ferveur; zoneAvant = ZoneScore; }
                Arene = Arenes.Finale; Remplissage = 0; Ferveur = 0; ZoneScore = Rect.zero;
                var forcee = AreneForcee; AreneForcee = null;
                try { Activer(lecVitrine, w, h, club, club2); }
                finally { AreneForcee = forcee; }
                vitrine = true; vitrineDebut = Time.unscaledTime; vitrineImage = Time.frameCount; vitrinePlan = -1;
                LivreeVitrine(club, club2);
                AmbianceVitrine(true);
                CoupeAuNoir();
                return true;
            }
            catch (System.Exception e)
            {
                // l'accueil ne doit jamais tomber à cause de son fond : on rend le stade et on s'arrête là
                Debug.LogWarning("Vitrine : " + e.Message);
                FinVitrine();
                if (L == lecVitrine) Desactiver();
                return false;
            }
        }

        /// <summary>Arrête la vitrine et éteint le stade (sauf si un match l'a déjà pris).</summary>
        public void ArreterVitrine()
        {
            if (!vitrine) return;
            bool aMoi = L == null || L == lecVitrine;
            FinVitrine();
            if (aMoi && L != null) Desactiver();
        }

        /// <summary>Fin de la vitrine : effets éteints, réglages du match rendus s'il n'y a pas de match en cours.</summary>
        void FinVitrine()
        {
            if (!vitrine) return;
            vitrine = false; vitrinePlan = -1;
            AmbianceVitrine(false);
            if (L == null || L == lecVitrine) { Arene = areneAvant ?? Arenes.Studio; Remplissage = remplAvant; Ferveur = fervAvant; ZoneScore = zoneAvant; }
            // la qualité Bas ne rend qu'une image sur deux pendant la vitrine : un match qui a pris le stade rend toutes ses images
            else if (cam != null) cam.enabled = true;
        }

        static Place[] PlacesVitrine()
        {
            var p = new Place[6];
            // repère de la Lecture : x = X·FX, z = −Y·FZ ; voiture 0 à gauche, voiture 1 à droite un peu en retrait
            p[0] = new Place { X = -3.3 / FX, Y = 0, Vis = true, Team = 0, Boost = 100 };
            p[1] = new Place { X = 3.3 / FX, Y = -1.4 / FZ, Vis = true, Team = 0, Boost = 100 };
            for (int i = 2; i < 6; i++) p[i] = new Place { X = 0, Y = 0, Vis = false, Absent = true, Team = i < 3 ? 0 : 1 };
            return p;
        }

        /// <summary>Écart de couleur perçu (« redmean », 0 à 3 environ) entre deux couleurs.</summary>
        static float Ecart(Color a, Color b)
        {
            float rm = (a.r + b.r) / 2, dr = a.r - b.r, dg = a.g - b.g, db = a.b - b.b;
            return Mathf.Sqrt((2 + rm) * dr * dr + 4 * dg * dg + (3 - rm) * db * db);
        }

        /// <summary>
        /// Livrée de la vitrine (les deux voitures sont du côté 0) : carrosserie à la couleur du club (pas d'adversaire ici), même règle
        /// que le match pour le reste (passe 3) : bandes, toit et aileron en neutre ou nuance de la carrosserie (<see cref="LivreeNeutre"/>),
        /// seconde couleur du club en petit sur l'écusson et le filet. Peinture lisible sous le projecteur : clarté minimale, peu de
        /// métal (une peinture très métallique reflétait le Dôme noir et sortait brune), lueur propre qui garde la teinte, vernis.
        /// </summary>
        void LivreeVitrine(Color club, Color club2)
        {
            Color.RGBToHSV(club, out var h, out var s, out var v);
            // clarté minimale (un club marine ou bordeaux resterait noir dans la nuit du Dôme) ; un club presque blanc reste perle
            var kc = Color.HSVToRGB(h, s, Mathf.Max(v, s > .25f ? .62f : .3f));
            // orange et rouges orangés : même correction que la peinture du match (le vert s'écrase dans le tonemapping, tout vire au rouge)
            if (s > .4f && h * 360 > 15 && h * 360 < 45) kc = Color.HSVToRGB(Mathf.Min(h + 8f / 360, 45f / 360), s * .92f, Mathf.Max(v, .9f));
            Peindre(carrosserie[0], PeintureCompensee(kc), .18f, .88f, .16f);
            var k = LivreeNeutre(club, kc);
            livree[0]?.SetColor("_BaseColor", k);
            livree[0]?.SetFloat("_Metallic", .3f); livree[0]?.SetFloat("_Smoothness", .82f);
            Color.RGBToHSV(kc, out var hl, out var sl, out _);
            livreeLueur[0]?.SetColor("_EmissionColor", Color.HSVToRGB(hl, Mathf.Min(sl, .85f), 1) * 2.4f);
            // seconde couleur : sur l'écusson, éclaircie ou assombrie si elle se confond avec la carrosserie
            var k2 = club2;
            if (Ecart(kc, k2) < .35f) { Color.RGBToHSV(k2, out var h2, out var s2, out var v2); k2 = Color.HSVToRGB(h2, s2 * .6f, v2 > .5f ? v2 * .4f : Mathf.Min(1, v2 + .5f)); }
            clubVu[0] = k2;
            var acc = accentDonne[0]; accentDonne[0] = null;
            LivreeAccent(0, k);
            accentDonne[0] = acc;
        }

        /// <summary>Projecteur du centre, fumée et faisceaux (Moyen, Haut), lumière principale baissée : le terrain vide est dans la nuit.</summary>
        void AmbianceVitrine(bool on)
        {
            bool fx = on && Qualite.Niveau != Qualite.Bas;
            if (fx) CreerEffets();
            // à l'arrêt, si l'entrée des équipes d'un match a déjà allumé faisceaux et fumée (show LAN), on les lui laisse
            if (on || PlanEntree < 0)
            {
                if (faisceaux != null) faisceaux.SetActive(fx);
                if (fumee != null) { if (fx) { if (!fumee.isEmitting) fumee.Play(); } else fumee.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
            }
            if (on && projVitrine == null && racine != null)
            {
                var g = new GameObject("Projecteur de la vitrine"); g.layer = COUCHE; g.transform.SetParent(racine.transform, false);
                var p = new Vector3(0, 30, -6);
                g.transform.localPosition = p; g.transform.localRotation = Quaternion.LookRotation(VITRINE_S - p);
                projVitrine = g.AddComponent<Light>();
                projVitrine.type = LightType.Spot; projVitrine.range = 80; projVitrine.spotAngle = 38; projVitrine.innerSpotAngle = 16;
                projVitrine.color = new Color(1f, .96f, .9f); projVitrine.cullingMask = 1 << COUCHE; projVitrine.renderMode = LightRenderMode.ForcePixel;
                projVitrine.intensity = .85f * (VITRINE_S - p).sqrMagnitude;
            }
            if (projVitrine != null)
            {
                projVitrine.enabled = on;
                projVitrine.shadows = Qualite.Niveau == Qualite.Haut ? LightShadows.Soft : LightShadows.None;
            }
            // lumière principale à 55 % : la tache du projecteur se détache (rendue par la prochaine activation, QualiteArene)
            if (on && soleil != null) soleil.intensity *= .55f;
        }

        /// <summary>Caméra de la vitrine, à chaque image (à la place de celle du match) ; quatre plans en boucle, fondu au noir entre eux.</summary>
        void CamVitrine(float now, float dt)
        {
            float e = AnimReduites ? VITRINE_PLAN * .5f : now - vitrineDebut;
            int n = AnimReduites ? 0 : (int)(e / VITRINE_PLAN);
            float t = AnimReduites ? VITRINE_PLAN * .5f : e - n * VITRINE_PLAN;
            int plan = VITRINE_ORDRE[n % VITRINE_ORDRE.Length];
            if (plan != vitrinePlan)
            {
                if (vitrinePlan >= 0) couper = true;
                vitrinePlan = plan; noirCible = 0; coupeImage = Time.frameCount;
            }
            // fondu au noir dans la dernière demi-seconde du plan (pas avec les animations réduites : un seul plan fixe)
            if (!AnimReduites && t > VITRINE_PLAN - .45f) noirCible = 1;
            MajNoir(dt);
            float u = t / VITRINE_PLAN; u = .7f * u + .3f * u * u * (3 - 2 * u);
            PlanVitrine(plan, u, out var pos, out var voulu, out var fov);
            couper = false;
            camPos = pos; cible = voulu; camVit = Vector3.zero;
            cam.transform.localPosition = pos;
            cam.transform.LookAt(transform.TransformPoint(voulu));
            cam.fieldOfView = fov;
            if (faisceaux != null && faisceaux.activeSelf && !AnimReduites) faisceaux.transform.localRotation = Quaternion.Euler(0, now * 7f, 0);
            reglage.postExposure.value = expoBase - .15f + ExpoNoir;
            // profondeur de champ sur les voitures (bokeh en Haut, gaussien en Moyen), comme l'entrée des équipes
            MajObjectif(dt, 4, Vector3.Distance(pos, VITRINE_S));
            // qualité Bas : une image sur deux (fond d'écran, 30 images/s suffisent sur un portable modeste)
            cam.enabled = Qualite.Niveau != Qualite.Bas || (Time.frameCount & 1) == 0;
        }

        /// <summary>Un plan de la vitrine à l'avancée <paramref name="u"/> (0 à 1).</summary>
        static void PlanVitrine(int plan, float u, out Vector3 pos, out Vector3 voulu, out float fov)
        {
            var s = VITRINE_S;
            switch (plan)
            {
                case 1:
                    // grue large : tout le Dôme vide, les voitures petites dans la tache de lumière ; la grue descend et s'approche
                    pos = Vector3.Lerp(new Vector3(-34, 26, -64), new Vector3(-20, 15, -46), u);
                    voulu = s + Vector3.up * 2; fov = 44; break;
                case 2:
                    // travelling au ras du sol, de trois quarts avant de la voiture de gauche (mise au point sur elle)
                    pos = new Vector3(Mathf.Lerp(-17, -10, u), .85f, Mathf.Lerp(-7.5f, -6f, u));
                    voulu = new Vector3(-1.5f, .8f, .4f); fov = 30; break;
                case 3:
                {
                    // plongée qui tourne lentement au-dessus des voitures (rond central, ballon, capots)
                    float a = Mathf.Lerp(200, 245, u) * Mathf.Deg2Rad;
                    pos = s + new Vector3(Mathf.Cos(a) * 10, 17, Mathf.Sin(a) * 10);
                    voulu = s; fov = 40; break;
                }
                default:
                {
                    // orbite basse devant les voitures (elles regardent la caméra), de trois quarts gauche vers la face
                    float b = Mathf.Lerp(-38, 4, u) * Mathf.Deg2Rad;
                    pos = s + new Vector3(Mathf.Sin(b) * 13.5f, Mathf.Lerp(.9f, 1.5f, u), -Mathf.Cos(b) * 13.5f);
                    voulu = s + new Vector3(.8f, .3f, 0); fov = 34; break;
                }
            }
        }
    }
}
