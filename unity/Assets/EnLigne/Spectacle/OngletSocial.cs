using UnityEngine.UIElements;

namespace Kickdrive.EnLigne.Spectacle
{
    /// <summary>Ce qui remplit l'onglet Social de la carrière : la vraie liste d'amis en ligne (ListeAmisVue, avec UGS) ou la démo hors ligne (ListeAmisDemo).
    /// L'écran Social reconstruit son arbre à chaque affichage et le donne à Brancher ; l'état (conversations, défi en cours) reste dans le composant.</summary>
    public interface IOngletSocial
    {
        bool Demo { get; }
        void Brancher(VisualElement racine);
    }
}
