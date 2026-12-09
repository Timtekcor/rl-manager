using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /* =====================================================================================================================
       P23 · Carte de fin de saison (#429, docs/GDD.md § 22) : ce que l'image à partager raconte d'une saison finie, tiré de son
       archive P21 (rien de neuf n'est sauvegardé) : club et couleurs, rang et points du circuit, titres, joueur de la saison,
       chiffres clés et note du manager sur 10. La mise en page (blocs en pixels pour 1080×1350 et 1920×1080) est calculée ici
       pour être testée sans Unity ; l'écran (Ecrans/CarteSaisonUi.cs) ne fait que poser les éléments dans ces blocs.
       ===================================================================================================================== */

    /// <summary>Format de la carte : portrait 4:5 (fil d'un réseau social) ou paysage 16:9 (écran, vidéo).</summary>
    public enum FormatCarte { Portrait, Paysage }

    /// <summary>Un bloc de la carte, en pixels (origine en haut à gauche).</summary>
    public sealed class BlocCarte
    {
        public string Cle;
        public int X, Y, L, H;
        public bool Recouvre(BlocCarte b) => X < b.X + b.L && b.X < X + L && Y < b.Y + b.H && b.Y < Y + H;
    }

    /// <summary>Données de la carte d'une saison.</summary>
    public sealed class DonneesCarte
    {
        public int Saison, Annee;
        public string Club, NomClub, Court, Region, Manager, Couleur0, Couleur1;
        /// <summary>Rang dans le circuit de la région (0 : inconnu), points, séries gagnées et perdues.</summary>
        public int Rang, Points, V, D;
        /// <summary>Classement final (5 premiers, et le club s'il n'y est pas) : V = points.</summary>
        public List<ArchiveNom> Classement = new List<ArchiveNom>();
        /// <summary>Titres de la saison (noms d'épreuves en français, traduits par Langue.Coeur à l'affichage).</summary>
        public List<string> Titres = new List<string>();
        /// <summary>Meilleure place hors titres (nom d'épreuve, place), si aucun titre.</summary>
        public ArchiveNom MeilleurResultat;
        public bool ChampionDuMonde, MeilleurManager;
        public string Objectif;
        public bool? ObjectifAtteint;
        /// <summary>Joueur de la saison du club (V = note du classement mondial ou buts), son identifiant s'il joue encore, et pourquoi
        /// lui : « mvp » (MVP de la saison), « top » (dans les meilleurs du monde), « buteur » (meilleur buteur du club).</summary>
        public ArchiveNom Joueur;
        public string JoueurPid, JoueurRaison;
        public ArchiveNom Buteur;
        public int Records;
        /// <summary>Note du manager sur 10 (pas de 0,5).</summary>
        public double Note;
        /// <summary>Titres de toute la carrière du manager (au moment où la carte est faite).</summary>
        public int TitresCarriere;
        public int PctVictoires => V + D > 0 ? (int)Math.Round(100.0 * V / (V + D)) : 0;
    }

    public static class CarteSaison
    {
        public const int CLASSEMENT = 5;

        /// <summary>Taille en pixels d'un format.</summary>
        public static (int l, int h) Taille(FormatCarte f) => f == FormatCarte.Portrait ? (1080, 1350) : (1920, 1080);

        /// <summary>
        /// Note du manager sur 10 : 5 de base ; objectif du propriétaire +2 (manqué −1,5) ; part de séries gagnées (−1 à +1,5) ;
        /// rang du circuit (1er +1, 2e–3e +0,5, au-delà du 8e −0,5) ; +1 par titre (au plus +2) ; champion du monde +1 ;
        /// meilleur manager +0,5. Bornée de 1 à 10, arrondie au demi-point.
        /// </summary>
        public static double NoteManager(bool? objectif, int v, int d, int rang, int titres, bool mondial, bool meilleurManager)
        {
            double n = 5;
            if (objectif == true) n += 2; else if (objectif == false) n -= 1.5;
            if (v + d > 0) n += (double)v / (v + d) * 2.5 - 1;
            if (rang == 1) n += 1; else if (rang >= 2 && rang <= 3) n += .5; else if (rang > 8) n -= .5;
            n += Math.Min(2, titres);
            if (mondial) n += 1;
            if (meilleurManager) n += .5;
            n = Clamp(n, 1, 10);
            return Math.Round(n * 2, MidpointRounding.AwayFromZero) / 2;
        }

        /// <summary>Texte coupé à <paramref name="max"/> caractères (avec « … »), pour qu'un long nom de club ne déborde pas.</summary>
        public static string Couper(string s, int max)
        {
            if (string.IsNullOrEmpty(s) || s.Length <= max) return s ?? "";
            return max <= 1 ? "…" : s.Substring(0, max - 1).TrimEnd() + "…";
        }

        /// <summary>
        /// Blocs de la carte : « tete » (blason, club, saison), « note » (note du manager), « classement », « palmares »,
        /// « joueur » (joueur de la saison), « stats » (chiffres clés), « pied » (nom du jeu, manager, région). Marges de 64 px
        /// (portrait) ou 72 px (paysage), 24 à 32 px entre les blocs, aucun recouvrement.
        /// </summary>
        public static List<BlocCarte> Disposition(FormatCarte f)
        {
            var l = new List<BlocCarte>();
            void B(string k, int x, int y, int w, int h) => l.Add(new BlocCarte { Cle = k, X = x, Y = y, L = w, H = h });
            if (f == FormatCarte.Portrait)
            {
                // 1080 × 1350 : marge 64, colonne 952
                B("tete", 64, 64, 712, 200);
                B("note", 800, 64, 216, 200);
                B("joueur", 64, 292, 952, 300);
                B("classement", 64, 620, 464, 420);
                B("palmares", 552, 620, 464, 420);
                B("stats", 64, 1068, 952, 150);
                B("pied", 64, 1242, 952, 44);
            }
            else
            {
                // 1920 × 1080 : marge 72 ; à gauche le club et le joueur, à droite le classement et le palmarès
                B("tete", 72, 72, 1008, 200);
                B("note", 1104, 72, 264, 200);
                B("joueur", 72, 304, 1296, 300);
                B("stats", 72, 636, 1296, 300);
                B("classement", 1400, 72, 448, 532);
                B("palmares", 1400, 636, 448, 300);
                B("pied", 72, 964, 1776, 44);
            }
            return l;
        }
    }

    public sealed partial class Carriere
    {
        /// <summary>Données de la carte d'une saison archivée (null si la saison n'a pas d'archive ou pas de parcours du club).</summary>
        public DonneesCarte CarteDeSaison(int saison)
        {
            var a = Archive(saison);
            var p = a?.Parcours;
            if (p == null) return null;
            var eq = Team(p.Club);
            var d = new DonneesCarte
            {
                Saison = a.S, Annee = a.Annee, Club = p.Club, NomClub = p.NomClub ?? eq?.Name ?? "?", Court = eq?.Short ?? "?", Region = p.Region,
                Manager = string.IsNullOrEmpty(p.Manager) ? S.Man : p.Manager,
                Couleur0 = eq?.Col?[0] ?? "#ff8a1f", Couleur1 = eq?.Col?[1] ?? "#2f80ff",
                Rang = p.Rang, Points = p.Pts, V = p.V, D = p.D, Objectif = p.Objectif, ObjectifAtteint = p.ObjectifAtteint,
                MeilleurManager = p.MeilleurManager, Buteur = p.Buteur, Records = a.Records.Count,
            };
            d.ChampionDuMonde = a.Champion != null && a.Champion == p.Club;
            d.Titres = p.Resultats.Where(r => (int)r.V == 1).Select(r => r.Nom).Where(n => !string.IsNullOrEmpty(n)).ToList();
            if (d.Titres.Count == 0) d.MeilleurResultat = p.Resultats.Where(r => r.V >= 1).OrderBy(r => r.V).FirstOrDefault();
            // classement : les 5 premiers, puis le club s'il est plus bas (l'archive garde les 8 premiers et le club)
            for (int i = 0; i < a.Classement.Count && d.Classement.Count < CarteSaison.CLASSEMENT; i++) d.Classement.Add(a.Classement[i]);
            var moi = a.Classement.FirstOrDefault(x => x.Nom == d.NomClub);
            if (moi != null && !d.Classement.Contains(moi)) d.Classement.Add(moi);
            // joueur de la saison : le MVP s'il est du club, sinon le mieux classé du club dans le monde, sinon le meilleur buteur
            if (a.Mvp != null && a.Mvp.Club == d.NomClub) { d.Joueur = a.Mvp; d.JoueurRaison = "mvp"; }
            else if (a.Meilleurs.FirstOrDefault(x => x.Club == d.NomClub) is ArchiveNom top) { d.Joueur = top; d.JoueurRaison = "top"; }
            else if (p.Buteur != null) { d.Joueur = p.Buteur; d.JoueurRaison = "buteur"; }
            if (d.Joueur != null)
            {
                var j = S.Players.Valeurs().Where(x => x.Nom == d.Joueur.Nom).OrderBy(x => x.Team == p.Club ? 0 : 1).ThenBy(x => x.Id, StringComparer.Ordinal).FirstOrDefault();
                d.JoueurPid = j?.Id;
            }
            d.Note = CarteSaison.NoteManager(p.ObjectifAtteint, p.V, p.D, p.Rang, d.Titres.Count, d.ChampionDuMonde, p.MeilleurManager);
            d.TitresCarriere = Mgr()?.Titres.Count ?? S.Troph.Count;
            return d;
        }

        /// <summary>Dernière saison qui a une carte (la saison finie la plus récente), 0 s'il n'y en a pas.</summary>
        public int DerniereSaisonCarte() => Archives().FirstOrDefault(x => x.Parcours != null)?.S ?? 0;
    }
}
