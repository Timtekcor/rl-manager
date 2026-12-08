// Les trois types du moteur du jeu (unity/Assets/Jeu/Coeur/Moteur/Match.cs) dont MiseEnScene a besoin, réduits aux champs utilisés, pour tester sans Unity.
namespace Kickdrive.Coeur.Moteur
{
    public struct Point { public double X, Y; }
    public sealed class Place { public double X, Y, Boost; public bool Vis, Absent; public int Team; public string Name = ""; }
    public sealed class Evenement { public string Kind = "", Sub; public int Goal = -1; public bool Aer; public Point Ball; public Place[] Pos; }
}
