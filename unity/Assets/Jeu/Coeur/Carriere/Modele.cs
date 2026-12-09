using System.Collections.Generic;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;

namespace Kickdrive.Coeur.Moteur
{
    /// <summary>Champs de carrière d'un joueur (js/carriere/generation.js).</summary>
    public sealed partial class Joueur
    {
        public int Age, Peak, Amb, Loy;
        public string Nat;
        public double Pot, Pop;
        public List<string> Traits = new List<string>();
        /// <summary>Club (id), null = agent libre.</summary>
        public string Team;
        /// <summary>Contrat, null = aucun.</summary>
        public Kickdrive.Coeur.Carriere.ContratJoueur Ct;
        /// <summary>Bruit de connaissance (nz), un par attribut.</summary>
        public double[] Nz = new double[Attr.Nombre];
        /// <summary>Paliers d'amélioration achetés (upg) et saison du dernier (upgS), absents au départ.</summary>
        public int? Upg, UpgS;
        /// <summary>Voitures achetées par le club (vg).</summary>
        public List<int> Vg;
    }

    /// <summary>Champs de carrière d'une équipe (js/carriere/monde.js).</summary>
    public sealed partial class Equipe
    {
        public string Name, Short;
        public double Rep, Budget;
        public string[] Col = new string[2];
        public Kickdrive.Coeur.Carriere.Points Pts = new Kickdrive.Coeur.Carriere.Points();
        /// <summary>Staff du club du joueur (null pour l'ordinateur).</summary>
        public Kickdrive.Coeur.Carriere.StaffClub Staff;
    }
}

namespace Kickdrive.Coeur.Carriere
{
    public sealed class ContratJoueur
    {
        public double Sal;
        public int End;
        /// <summary>Clauses (P4) : indemnité en mois de salaire, part des gains en % ; absentes pour l'ordinateur.</summary>
        public int? Ind, Part;
        /// <summary>Clause libératoire en € (P13) : 0 = aucune, null = jamais négociée (l'ordinateur en déduit une, voir ClauseDe).</summary>
        public double? Clause;
    }

    public sealed class Points { public double Sp, Ss; }

    public sealed class StaffClub
    {
        public string Coach, Assistant, Analyst, Psy;
        public List<string> Scouts = new List<string>();
    }

    /// <summary>Membre du staff (S.staff).</summary>
    public sealed class Staff
    {
        public string Id, Name, Role, Team, Reg;
        public int Skill, Judge, Age;
        public double Sal;
    }

    /// <summary>Action attachée à un message (offre de transfert, prolongation du manager).</summary>
    public sealed class ActionMessage
    {
        public string Type, Pid, From;
        public double Fee, Sal;
        public int Dur;
        public bool? Done;
    }

    /// <summary>Message de la boîte (S.inbox).</summary>
    public sealed class Message
    {
        public string Id, Title, Body;
        public int S, W;
        public bool Read;
        public ActionMessage Act;
        public bool? Monde;
    }

    public sealed class LigneHisto { public int S, W; public double B; }
    public sealed class LigneFinance { public int S, W; public string Label; public double Amt; }
    public sealed class Finances { public List<LigneHisto> Hist = new List<LigneHisto>(); public List<LigneFinance> Log = new List<LigneFinance>(); }

    public sealed class Objectif { public string Code, Text; public int I, N; }

    public sealed class Conseil
    {
        public double Conf;
        public Objectif Obj;
        public double? C0;
    }

    /// <summary>Bilan de la saison en cours (S.sb).</summary>
    public sealed class SaisonBilan
    {
        public int Open = 99;
        public bool Maj, Wq, Mwin, Wwin;
        public int? MajP, Gw;
        public bool? ObjOk;
    }

    public sealed class ContratManager
    {
        public int Dur, S;
        public double Sal;
        public bool? Attente;
    }

    /// <summary>Une rencontre d'un tableau.</summary>
    public sealed class Rencontre
    {
        public string A, B, W;
        public int Wa, Wb;
        public List<int[]> Games = new List<int[]>();
    }

    public sealed class Tableau
    {
        public List<List<Rencontre>> Rounds = new List<List<Rencontre>>();
        public int R, N;
        public string Type;
    }

    /// <summary>Tournoi en cours (S.event).</summary>
    public sealed class Tournoi
    {
        public string Type, Name;
        public bool Lan, Done;
        public Tableau Br;
        /// <summary>n : seulement pour les Opens (absent pour Major et Mondial).</summary>
        public int? N;
        /// <summary>Stats de saison de l'effectif au début du tournoi (bilan par format).</summary>
        public Ordre<StatsSaison> Ss0;
    }

    public sealed class DernierTournoi { public string Name, Type; public Tableau Br; }

    public sealed class Resultat { public int S, Place; public string Name; }

    public sealed class BilanJoueur { public string Nm; public int Gp, G, As, Sv, Mvp; }
    public sealed class BilanFormat { public int W, L, Gw, Gl; public Ordre<BilanJoueur> J = new Ordre<BilanJoueur>(); }

    public sealed class Chomage { public string From, Raison; public List<string> Offers = new List<string>(); public bool? Fin; }

    /// <summary>L'état de la partie (S dans la version navigateur), sauvegardé tel quel.</summary>
    public sealed class Partie
    {
        public int V = 2, Season = 1, Year = 2027, Week, Nid = 1;
        public Ordre<Equipe> Teams = new Ordre<Equipe>();
        public Ordre<Joueur> Players = new Ordre<Joueur>();
        public Ordre<Staff> Staff = new Ordre<Staff>();
        public Ordre<double> Know = new Ordre<double>();
        public List<string> Watch = new List<string>();
        public List<Message> Inbox = new List<Message>();
        public Finances Fin = new Finances();
        public Conseil Board;
        public Tournoi Event;
        public List<Resultat> Hist = new List<Resultat>();
        public List<string> Troph = new List<string>();
        public Ordre<bool> Names = new Ordre<bool>();
        public string User, Man = "";
        public List<string> Plan;
        public Ordre<string> Focus = new Ordre<string>();
        public SaisonBilan Sb;
        public double Neg;
        public bool Fired, Fictif = true;
        public double? Budget;
        public ContratManager Contrat;
        public long? Seed;
        public Ordre<double> FinS;
        public List<string> Form;
        /// <summary>Bilan par format (clé = joueurs par équipe : 3, 2, 1).</summary>
        public SortedDictionary<int, BilanFormat> Bilan;
        public DernierTournoi LastEvent;
        public Chomage Chomage;
        /// <summary>finContrat : true (non renouvelé) ou « refus », temporaire.</summary>
        public string FinContrat;
        public Ordre<int> Inst;
        public Ordre<int> Camp;
        /// <summary>Compos du joueur en 2c2 / 1c1 (S.picks).</summary>
        public Dictionary<int, List<string>> Picks;
        /// <summary>Circuit Kickdrive (P14) : villes des LAN, épreuves de la saison, palmarès ; null dans une sauvegarde d'avant P14.</summary>
        public EtatCircuit Circuit;
        /// <summary>Vestiaire (P11) : relations avec le manager, promesses, événements ; null tant que la carrière n'en a pas eu besoin.</summary>
        public Vestiaire Vest;
        /// <summary>Mercato (P13) : négociations, rumeurs, journal des transferts, annonces ; null tant que la carrière n'en a pas eu besoin.</summary>
        public EtatMercato Merc;
        /// <summary>Presse et fil Flux (P12) : posts, articles, rumeurs, conférences, rivalités, fans ; null tant que la carrière n'en a pas eu besoin.</summary>
        public EtatPresse Presse;
        /// <summary>Histoire et légendes (P21) : records, carnets, Hall of Fame, archives ; null tant que la carrière n'en a pas eu besoin.</summary>
        public EtatLegendes Leg;
        /// <summary>Le club qui grandit (P20) : fans, sponsors, créateurs, maison d'équipe ; null tant que la carrière n'en a pas eu besoin.</summary>
        public EtatClub Club;
        /// <summary>Carrière du manager (P19) : réputation, offres, palmarès, sélection ; null tant que la carrière n'en a pas eu besoin.</summary>
        public EtatManager Mgr;
        /// <summary>Formation et détection (P18) : académie, circuit et classement amateurs, rapports ; null tant que la carrière n'en a pas eu besoin.</summary>
        public EtatFormation Acad;
        /// <summary>Défi ou scénario (P22) : objectifs, durée, médaille ; null dans une carrière ordinaire.</summary>
        public EtatScenario Scen;
        /// <summary>Pack de monde (P24) appliqué au début de la carrière ; null = monde d'origine.</summary>
        public InfoPack Pack;
        /// <summary>Champs d'affichage ou d'écrans gardés tels quels (guide, tuto, bilanS, boot, trn, shop…).</summary>
        public JsonObjet Autres = new JsonObjet();
        /// <summary>Ordre des clés de la sauvegarde chargée, pour la réécrire à l'identique (null : ordre habituel).</summary>
        public List<string> OrdreCles;
    }
}
