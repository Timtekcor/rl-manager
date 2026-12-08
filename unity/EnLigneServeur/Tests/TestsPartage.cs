using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.EnLigne;
using Xunit;

public class TestsHasard
{
    [Fact]
    public void MemeSuiteQueLaVersionNavigateur()
    {
        // js : seed = seed*16807 % 2147483647 avec seed = 11 → 184877, 1663867957, ...
        var h = new Hasard(11);
        Assert.Equal(184877, h.Suivant());
        Assert.Equal(184877L * 16807 % 2147483647, h.Suivant());
    }

    [Fact]
    public void EntierResteDansLesBornes()
    {
        var h = new Hasard(4242);
        for (int i = 0; i < 10000; i++) { var v = h.Entier(7); Assert.InRange(v, 0, 6); }
    }
}

public class TestsPseudoEtFiltre
{
    [Theory]
    [InlineData("Turbo_77", true)]
    [InlineData("Élodie.R", true)]
    [InlineData("ab", false)]
    [InlineData("dix-sept-caracter", false)]
    [InlineData("avec espace", false)]
    [InlineData("connard", false)]
    public void Pseudo_(string p, bool ok) => Assert.Equal(ok, Pseudo.EstValide(p));

    [Theory]
    [InlineData("GG bien joué", false)]
    [InlineData("espèce de c0nnard", true)]
    [InlineData("c o n n a r d", true)]
    [InlineData("ENCULÉÉÉ", true)]
    [InlineData("on se refait un match ?", false)]
    [InlineData("tu es une salope", true)]
    public void MotsInterdits(string t, bool interdit) => Assert.Equal(interdit, FiltreMessages.ContientMotInterdit(t));

    [Fact]
    public void LiensEtLongueurRefuses()
    {
        Assert.Null(FiltreMessages.Preparer("viens sur https://exemple.com", out var r1)); Assert.NotNull(r1);
        Assert.Null(FiltreMessages.Preparer(new string('a', 300), out _));
        Assert.Equal("Salut !", FiltreMessages.Preparer("  Salut !  ", out var r3)); Assert.Null(r3);
    }

    [Fact]
    public void LimiteDeDebit()
    {
        var l = new LimiteDebit(3, 10_000);
        Assert.True(l.Autoriser(0)); Assert.True(l.Autoriser(1)); Assert.True(l.Autoriser(2));
        Assert.False(l.Autoriser(3));
        Assert.True(l.Autoriser(10_001));
    }
}

public class TestsEquipe
{
    [Fact]
    public void LeServeurRecalculeNoteEtChimie()
    {
        var e = Fabrique.Equipe("Turbo_77", 80, 70, 60);
        e.Note = 99; e.Chimie = 9;   // valeurs annoncées par un client trafiqué
        Assert.Null(ValidationEquipe.Valider(e));
        Assert.Equal(70, e.Note);
        Assert.Equal(9, e.Chimie);
    }

    [Fact]
    public void EquipesInvalides()
    {
        var e = Fabrique.Equipe("Turbo_77", 80, 70, 120);
        Assert.NotNull(ValidationEquipe.Valider(e));
        var f = Fabrique.Equipe("Turbo_77", 80, 70, 60); f.Joueurs.RemoveAt(0);
        Assert.NotNull(ValidationEquipe.Valider(f));
        var g = Fabrique.Equipe("Turbo_77", 80, 70, 60); g.Joueurs[1].Nom = g.Joueurs[0].Nom;
        Assert.NotNull(ValidationEquipe.Valider(g));
    }
}

public class TestsMoteur
{
    readonly IMoteurMatch _m = new MoteurSimplifie();

    [Fact]
    public void MemeGrainememeMatch()
    {
        var a = Fabrique.Valide("Alpha", 85, 75, 70); var b = Fabrique.Valide("Bravo", 70, 80, 78);
        var j = new List<EntreeJournal> { new EntreeJournal { Action = 10, Cote = 0, Id = "h1", Consigne = new Consigne { Tempo = 2 } } };
        var r1 = _m.Jouer(a, b, 987654, j); var r2 = _m.Jouer(a, b, 987654, j);
        Assert.Equal(r1.Empreinte(), r2.Empreinte());
        Assert.NotEqual(r1.ButsA, r1.ButsB);
    }

    [Fact]
    public void LesConsignesChangentLeMatch()
    {
        var a = Fabrique.Valide("Alpha", 85, 75, 70); var b = Fabrique.Valide("Bravo", 70, 80, 78);
        var sans = _m.Jouer(a, b, 11, null);
        var avec = _m.Jouer(a, b, 11, new List<EntreeJournal> { new EntreeJournal { Action = 0, Cote = 1, Id = "g1", Consigne = new Consigne { Pressing = 2, Demos = 2 } } });
        Assert.NotEqual(sans.Empreinte(), avec.Empreinte());
    }

    [Fact]
    public void LaMeilleureEquipeGagneLePlusSouvent()
    {
        var fort = Fabrique.Valide("Fort", 92, 90, 90); var faible = Fabrique.Valide("Faible", 55, 55, 55);
        int v = Enumerable.Range(1, 500).Count(g => _m.Jouer(fort, faible, g * 7919, null).Vainqueur == 0);
        Assert.InRange(v, 350, 500);
        // et les scores restent plausibles
        var buts = Enumerable.Range(1, 500).Select(g => { var r = _m.Jouer(fort, faible, g * 7919, null); return r.ButsA + r.ButsB; }).Average();
        Assert.InRange(buts, 2, 12);
    }
}

public class TestsElo
{
    [Fact]
    public void GagnerContreMeilleurRapportePlus()
    {
        var (g1, _) = Elo.Calculer(1000, 1400);
        var (g2, _) = Elo.Calculer(1400, 1000);
        Assert.True(g1 - 1000 > g2 - 1400);
        Assert.Equal(10, Elo.Division(1000));
        Assert.Equal(0, Elo.Division(2000));
    }
}

public class TestsJournalMatch
{
    /// <summary>Simule un match en direct entre deux PC, avec des messages perdus, et vérifie que les deux voient le même match.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(30)]
    public void DeuxPcMemeMatch(int pertesPourCent)
    {
        var alea = new Random(5);
        var a = Fabrique.Valide("Hote", 82, 76, 70); var b = Fabrique.Valide("Invite", 78, 80, 74);
        long t = 0;
        var hote = new JournalMatch(true, t); var inv = new JournalMatch(false, t);
        var versInvite = new Queue<string>(); var versHote = new Queue<string>();
        hote.AEnvoyer += m => { if (alea.Next(100) >= pertesPourCent) versInvite.Enqueue(CodecMatch.Encoder(m)); };
        inv.AEnvoyer += m => { if (alea.Next(100) >= pertesPourCent) versHote.Enqueue(CodecMatch.Encoder(m)); };
        var appliqueH = new List<EntreeJournal>(); var appliqueI = new List<EntreeJournal>();

        for (int pas = 0; pas < 5000 && (hote.Action < MoteurSimplifie.Actions || inv.Action < MoteurSimplifie.Actions); pas++)
        {
            t += 100;
            if (pas == 5) hote.Demander(new Consigne { Tempo = 2 }, t);
            if (pas == 12) inv.Demander(new Consigne { Style = StyleJeu.Aerien, Demos = 0 }, t);
            if (pas == 20) inv.Demander(new Consigne { Pressing = 2 }, t);
            while (versInvite.Count > 0) inv.Recevoir(CodecMatch.Decoder(versInvite.Dequeue()), t);
            while (versHote.Count > 0) hote.Recevoir(CodecMatch.Decoder(versHote.Dequeue()), t);
            if (hote.Action < MoteurSimplifie.Actions && hote.PeutJouer(t)) appliqueH.AddRange(hote.AvantAction(t));
            if (inv.Action < MoteurSimplifie.Actions && inv.PeutJouer(t)) appliqueI.AddRange(inv.AvantAction(t));
            hote.Relancer(t); inv.Relancer(t);
        }

        Assert.False(hote.Seul); Assert.False(inv.Seul);
        Assert.Equal(3, hote.Journal.Count);
        var cle = new Func<EntreeJournal, string>(e => $"{e.Action}/{e.Cote}/{e.Id}");
        Assert.Equal(appliqueH.Select(cle), appliqueI.Select(cle));
        // le serveur rejoue le même match à partir du journal
        var moteur = new MoteurSimplifie();
        Assert.Equal(moteur.Jouer(a, b, 4242, hote.Journal).Empreinte(), moteur.Jouer(a, b, 4242, inv.Journal).Empreinte());
    }

    [Fact]
    public void ContinueSeulSiLAutreSeTait()
    {
        long t = 0; var hote = new JournalMatch(true, t);
        bool prevenu = false; hote.AutreSilencieux += _ => prevenu = true;
        for (int i = 0; i < 3; i++) { Assert.True(hote.PeutJouer(t)); hote.AvantAction(t); }
        Assert.False(hote.PeutJouer(t += 100));
        Assert.True(hote.PeutJouer(t += 9000) || hote.PeutJouer(t += 9000));
        Assert.True(prevenu); Assert.True(hote.Seul);
    }

    [Fact]
    public void CodecRefuseLesMessagesTrafiques()
    {
        Assert.Null(CodecMatch.Decoder("bonjour"));
        Assert.Null(CodecMatch.Decoder("KDM1:P|abc|0|"));
        var m = (MessageIci)CodecMatch.Decoder("KDM1:I|3|4,1,g1,9,_,_,_,_");   // tempo 9 : valeur inconnue
        Assert.Null(m.Demandes[0].Consigne);
    }
}

public class TestsConversation
{
    [Fact]
    public void BullesTrieesSansDoublonEtNonLus()
    {
        var c = new Conversation("ami");
        Assert.True(c.Ajouter(new Bulle { Id = "2", HeureMs = 2000, Texte = "deux" }));
        Assert.True(c.Ajouter(new Bulle { Id = "1", HeureMs = 1000, Texte = "un" }));
        Assert.False(c.Ajouter(new Bulle { Id = "1", HeureMs = 1000, Texte = "un" }));
        Assert.Equal(new[] { "un", "deux" }, c.Bulles.Select(b => b.Texte));
        Assert.Equal(2, c.NonLus);
        c.Ajouter(new Bulle { Id = "3", HeureMs = 3000, DeMoi = true, Texte = "réponse" });
        Assert.Equal(0, c.NonLus);
    }

    [Fact]
    public void RegroupementDesBulles()
    {
        var c = new Conversation("ami");
        c.Ajouter(new Bulle { Id = "a", HeureMs = 0 });
        c.Ajouter(new Bulle { Id = "b", HeureMs = 30_000 });
        c.Ajouter(new Bulle { Id = "c", HeureMs = 60_000, DeMoi = true });
        var b = c.Bulles;
        Assert.True(b[0].DebutGroupe); Assert.False(b[0].FinGroupe);
        Assert.False(b[1].DebutGroupe); Assert.True(b[1].FinGroupe);
        Assert.True(b[2].DebutGroupe && b[2].FinGroupe);
    }

    [Fact]
    public void InvitationDefi()
    {
        var inv = Kickdrive.EnLigne.InvitationDefi.Nouvelle("ABCD12", "Turbo_77", 0);
        Assert.True(inv.EstValide(1000));
        Assert.False(inv.EstValide(Kickdrive.EnLigne.InvitationDefi.DureeMs + 1));
        var c = new Conversation("ami");
        c.Ajouter(new Bulle { Id = "d", Type = TypeBulle.Defi, Defi = inv });
        Assert.True(c.MajDefi("ABCD12", EtatDefi.Accepte));
        Assert.Equal(EtatDefi.Accepte, c.Bulles[0].Defi.Etat);
    }
}

public class TestsJours
{
    [Fact]
    public void SeparateursDeJour()
    {
        var dec = System.TimeSpan.FromHours(1);
        long maintenant = new System.DateTimeOffset(2026, 12, 8, 14, 0, 0, dec).ToUnixTimeMilliseconds();
        Assert.Equal("Aujourd'hui", Conversation.Jour(maintenant - 3_600_000, maintenant, dec));
        Assert.Equal("Hier", Conversation.Jour(maintenant - 86_400_000, maintenant, dec));
        Assert.Equal("3 déc.", Conversation.Jour(maintenant - 5 * 86_400_000L, maintenant, dec));
        var c = new Conversation("ami");
        c.Ajouter(new Bulle { Id = "1", HeureMs = maintenant - 86_400_000 });
        c.Ajouter(new Bulle { Id = "2", HeureMs = maintenant - 86_000_000 });
        c.Ajouter(new Bulle { Id = "3", HeureMs = maintenant });
        Assert.True(c.NouveauJour(0, dec)); Assert.False(c.NouveauJour(1, dec)); Assert.True(c.NouveauJour(2, dec));
    }
}
