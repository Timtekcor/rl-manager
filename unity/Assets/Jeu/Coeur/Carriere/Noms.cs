using System;
using System.Collections.Generic;
using Kickdrive.Coeur.Commun;

namespace Kickdrive.Coeur.Carriere
{
    /* =====================================================================================================================
       Registre commun des noms de personnes inventées (défaut de la 3e vérification : « Jonas Bernard » à la fois journaliste
       et manager). Staff recruté en carrière, managers des clubs de l'ordinateur (P19), managers du circuit (P14), sélectionneurs
       (Coupe des nations) et journalistes des conférences (P12) passent par NomUnique : un nom déjà porté par quelqu'un d'autre
       est remplacé par la première combinaison prénom + nom libre, dans un ordre tiré d'une empreinte du nom (jamais le hasard
       principal H : les tirages du monde ne bougent pas, le tirage d'origine est fait comme avant puis seulement corrigé).
       Le monde de départ n'est pas touché (MondeDeDepartIdentique : il reste celui du navigateur).
       ===================================================================================================================== */
    public sealed partial class Carriere
    {
        /// <summary>Noms portés dans le monde : vous, le staff, les managers (IA et circuit), les sélectionneurs et, sauf
        /// <paramref name="sansJournalistes"/>, les journalistes des conférences.</summary>
        /// <param name="sansCircuit">Club dont le manager du circuit n'est pas compté (c'est la personne qu'on nomme).</param>
        public HashSet<string> NomsPortes(bool sansJournalistes = false, string sansCircuit = null)
        {
            var l = new HashSet<string>(StringComparer.Ordinal);
            if (!string.IsNullOrEmpty(S.Man)) l.Add(S.Man);
            foreach (var x in S.Staff.Valeurs()) if (x?.Name != null) l.Add(x.Name);
            if (S.Mgr != null)
            {
                foreach (var m in S.Mgr.Ia.Valeurs()) if (m?.Nom != null) l.Add(m.Nom);
                foreach (var c in S.Mgr.Coupes) foreach (var k in c.Selectionneurs.Cles) if (c.Selectionneurs[k] != null) l.Add(c.Selectionneurs[k]);
            }
            if (S.Circuit != null) foreach (var k in S.Circuit.Managers.Cles) if (k != sansCircuit && S.Circuit.Managers[k] != null) l.Add(S.Circuit.Managers[k]);
            if (!sansJournalistes && S.Presse != null) foreach (var c in S.Presse.Confs) if (c.Journaliste != null) l.Add(c.Journaliste);
            return l;
        }

        /// <summary>Registre et noms en cours d'attribution (sélectionneurs d'une coupe en construction).</summary>
        HashSet<string> NomsAvec(Ordre<string> autres)
        {
            var l = NomsPortes();
            foreach (var k in autres.Cles) if (autres[k] != null) l.Add(autres[k]);
            return l;
        }

        /// <summary>Le nom tiré s'il est libre, sinon une autre combinaison libre (déterministe : empreinte du nom et du sel).</summary>
        public string NomUnique(string nom, string sel, HashSet<string> pris = null)
        {
            pris ??= NomsPortes();
            if (string.IsNullOrEmpty(nom) || !pris.Contains(nom)) return nom;
            int n = FIRST.Length * LAST.Length;
            uint e = Personnalites.Empreinte(nom + "|" + sel);
            // 7919 est premier avec n : le parcours passe par toutes les combinaisons
            for (int k = 0; k < n; k++)
            {
                int i = (int)((e + (ulong)k * 7919UL) % (ulong)n);
                string c = FIRST[i % FIRST.Length] + " " + LAST[i / FIRST.Length];
                if (!pris.Contains(c)) return c;
            }
            return nom;
        }
    }
}
