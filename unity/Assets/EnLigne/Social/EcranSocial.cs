using System.Linq;
using Kickdrive.EnLigne.Jeu;
using Kickdrive.EnLigne.Spectacle;
using Kickdrive.Ecrans;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.EnLigne.Social
{
    /// <summary>
    /// Onglet « Social » de la carrière (proposition #358) : un écran du jeu comme les autres (Ecran, en-tête Regie.Entete),
    /// qui affiche la liste d'amis, les conversations en bulles et les défis en direct (fenêtre du match sur le stade 3D du jeu).
    /// Avec les services en ligne (ListeAmisVue posée dans la scène), c'est la vraie liste ; sinon la démo hors ligne.
    /// Il s'inscrit tout seul dans l'en-tête (Regie.Social) : Kickdrive.Ecrans ne dépend pas du mode en ligne.
    /// </summary>
    public sealed class EcranSocial : Ecran
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Inscrire() => Regie.Social = () => new EcranSocial();

        static IOngletSocial _onglet;

        public override VisualElement Construire()
        {
            var j = Kickdrive.Ecrans.Jeu.I; var C = j.C;   // « Jeu » seul désigne ici l'espace de noms Kickdrive.EnLigne.Jeu
            var racine = El("col", "bureau");
            Regie.Entete(racine, C, C.U(), "social");
            var ec = El(racine, "ecran", "col"); ec.style.overflow = Overflow.Hidden; ec.style.flexGrow = 1;
            var modele = Resources.Load<VisualTreeAsset>("EnLigne/ListeAmis");
            if (modele == null) { L(ec, "ListeAmis.uxml introuvable (Resources/EnLigne)."); return racine; }
            var corps = modele.Instantiate(); corps.style.flexGrow = 1;
            ec.Add(corps);
            Onglet().Brancher(corps);
            return racine;
        }

        /// <summary>La vraie liste d'amis si elle est dans la scène, sinon la démo hors ligne (créée une fois, gardée entre les écrans).</summary>
        static IOngletSocial Onglet()
        {
            if (_onglet is Object o && o != null && !_onglet.Demo) return _onglet;
            var vrai = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).OfType<IOngletSocial>().FirstOrDefault(x => !x.Demo);
            if (vrai != null) return _onglet = vrai;
            if (_onglet is Object d && d != null) return _onglet;
            var go = new GameObject("Social (démo hors ligne)");
            Object.DontDestroyOnLoad(go);
            return _onglet = go.AddComponent<ListeAmisDemo>();
        }
    }
}
