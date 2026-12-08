using Kickdrive.EnLigne.Serveur;
using Xunit;

public class TestsQuota
{
    [Fact]
    public void MatchsLimitesParHeure()
    {
        var q = new Quota();
        for (int i = 0; i < 30; i++) Assert.True(q.PrendreMatch(1000, 30));
        Assert.False(q.PrendreMatch(2000, 30));
        Assert.True(q.PrendreMatch(1000 + 3_600_000, 30));
    }

    [Fact]
    public void SignalementsLimitesParJour()
    {
        var q = new Quota();
        for (int i = 0; i < 10; i++) Assert.True(q.PrendreSignalement(5, 10));
        Assert.False(q.PrendreSignalement(6, 10));
        Assert.True(q.PrendreSignalement(5 + 86_400_000, 10));
    }
}
