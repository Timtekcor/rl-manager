using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using NUnit.Framework;

namespace Kickdrive.Coeur.Tests
{
    /// <summary>
    /// Club › Installations, onglets Matériel et Lieu de vie (#371) : campAcheter, bootAller, bootRecup et trnFat de js/carriere/basecamp.js
    /// et entrainement.js, portés dans Kickdrive.Coeur. Les valeurs attendues sont celles que donne la version navigateur pour la même suite
    /// d'achats (script node lancé sur js/carriere/basecamp.js, voir la PR) : mêmes réponses, même état de S, mêmes lignes de finances.
    /// </summary>
    public class InstallationsTests
    {
        static Coeur.Carriere.Carriere Neuve(double budget) => new Coeur.Carriere.Carriere(11) { S = new Partie { Budget = budget } };

        [Test]
        public void MaterielCommeLeNavigateur()
        {
            var C = Neuve(300000);
            Assert.That(C.CampAcheter("pc", 1), Is.EqualTo((true, 6.0, 0.0)));
            Assert.That(C.CampAcheter("pc", 0), Is.EqualTo((false, 0.0, 0.0)));          // déjà mieux
            Assert.That(C.CampAcheter("chaise", 3), Is.EqualTo((true, 10.0, 0.0)));
            Assert.That(C.CampAcheter("ecran", 3), Is.EqualTo((false, 0.0, 160000.0)));  // il manque 160 k€
            Assert.That(C.CampAcheter("ecran", 2), Is.EqualTo((false, 0.0, 40000.0)));
            Assert.That((C.CampBrut(), C.CampBonus(), C.CampProg()), Is.EqualTo((16.0, 16.0, 8.0)));
            Assert.That(C.S.Budget, Is.EqualTo(60000));
            Assert.That(C.S.Camp.Cles, Is.EqualTo(new[] { "pc", "chaise" }));
            Assert.That(C.S.Camp["pc"], Is.EqualTo(1)); Assert.That(C.S.Camp["chaise"], Is.EqualTo(3));
        }

        [Test]
        public void LieuDeVieCommeLeNavigateur()
        {
            var C = Neuve(300000);
            C.CampAcheter("pc", 1); C.CampAcheter("chaise", 3);
            Assert.That(C.BootAller("loft"), Is.EqualTo((false, false, 140000.0)));
            Assert.That(C.BootAller("stade"), Is.EqualTo((false, false, 1440000.0)));
            Assert.That(C.BootAller("appart"), Is.EqualTo((false, false, 20000.0)));
            Assert.That(C.BootAller("garage"), Is.EqualTo((true, false, 0.0)));
            Assert.That((C.BootRecup(), C.TrnFat()), Is.EqualTo((0, 15)));
            C.S.Budget = 1000000;
            Assert.That(C.BootAller("loft"), Is.EqualTo((true, true, 0.0)));
            Assert.That(C.BootAller("villa"), Is.EqualTo((true, true, 0.0)));
            Assert.That((C.BootRecup(), C.TrnFat()), Is.EqualTo((30, 11)));
            Assert.That(C.BootAller("loft"), Is.EqualTo((true, false, 0.0)));            // déjà acheté : retour gratuit
            Assert.That((C.BootRecup(), C.TrnFat()), Is.EqualTo((20, 12)));
            Assert.That(C.BootAller("immeuble"), Is.EqualTo((false, false, 450000.0)));
            Assert.That(C.S.Budget, Is.EqualTo(350000));
            Assert.That(C.S.Autres["boot"].Ecrire(), Is.EqualTo("{\"own\":[\"garage\",\"loft\",\"villa\"],\"on\":\"loft\"}"));
            Assert.That(C.S.Fin.Log.Select(l => (l.Label, l.Amt)).Reverse(), Is.EqualTo(new[] {
                ("Base Camp : Vortan R5", -60000.0), ("Base Camp : Monarch Royale", -180000.0), ("Bootcamp : Le Loft", -200000.0), ("Bootcamp : La Villa", -450000.0) }));
        }
    }
}
