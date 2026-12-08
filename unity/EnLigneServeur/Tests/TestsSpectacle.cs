using System.Linq;
using Kickdrive.EnLigne;
using Kickdrive.EnLigne.Spectacle;
using Xunit;

public class TestsSpectacle
{
    static (EquipePubliee a, EquipePubliee b, ResultatMatch r) Match(long graine)
    {
        var a = Fabrique.Valide("Hote", 82, 76, 71); var b = Fabrique.Valide("Invite", 79, 80, 74);
        return (a, b, new MoteurSimplifie().Jouer(a, b, graine, null));
    }

    [Theory]
    [InlineData(1L)] [InlineData(42L)] [InlineData(987654321L)]
    public void ChaqueActionDonneDesPlacesValides(long graine)
    {
        var (a, b, r) = Match(graine);
        int fin = System.Math.Max(MoteurSimplifie.Actions, r.Evenements.Max(e => e.Action) + 1);
        var ms = new MiseEnScene(a, b, graine, 0);
        bool apresBut = true; int buts0 = 0, buts1 = 0;
        for (int k = 0; k < fin; k++)
        {
            var evs = r.Evenements.Where(e => e.Action == k).ToList();
            var images = ms.Action(k, evs, out var ligne);
            Assert.InRange(images.Count, 1, 2);
            if (apresBut) Assert.Equal("kick", images[0].Kind);
            foreach (var im in images)
            {
                Assert.Equal(6, im.Pos.Length);
                Assert.All(im.Pos, p => { Assert.InRange(p.X, -1, 1); Assert.InRange(p.Y, -1, 1); });
                Assert.Equal(3, im.Pos.Count(p => !p.Absent && p.Team == 0));
            }
            var but = images.Last();
            apresBut = but.Kind == "goal";
            if (apresBut) { if (but.Goal == 0) buts0++; else buts1++; Assert.True(ligne.But); }
        }
        Assert.Equal(r.Evenements.Count(e => e.Type == TypeEvenement.But && e.Cote == 0), buts0);
        Assert.Equal(r.Evenements.Count(e => e.Type == TypeEvenement.But && e.Cote == 1), buts1);
    }

    [Fact]
    public void LInviteVoitSonEquipeEnBleuEtLeMemeFilm()
    {
        var (a, b, r) = Match(7);
        var hote = new MiseEnScene(a, b, 7, 0); var invite = new MiseEnScene(a, b, 7, 1);
        Assert.Equal(a.Joueurs[0].Nom, hote.NomsEcran(0)[0]);
        Assert.Equal(b.Joueurs[0].Nom, invite.NomsEcran(0)[0]);
        for (int k = 0; k < MoteurSimplifie.Actions; k++)
        {
            var evs = r.Evenements.Where(e => e.Action == k).ToList();
            var h = hote.Action(k, evs, out _).Last(); var i = invite.Action(k, evs, out _).Last();
            Assert.Equal(h.Kind, i.Kind);
            if (h.Kind == "goal") Assert.Equal(h.Goal, 1 - i.Goal);
        }
    }
}
