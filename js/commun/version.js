/* RL Manager · Numéro de version, écrit à un seul endroit (docs/PLAN-PRODUCTION.md) : MAJEUR.MINEUR.CORRECTIF.
   MINEUR monte à chaque jalon (0.2.0 tranche verticale, 0.5.0 alpha, 0.9.0 bêta, 1.0.0 sortie). Affiché sur l'accueil.
   Partie « commun » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
const VERSION='0.2.0';
/* Nom commercial (docs/JURIDIQUE.md J4), choisi par Tim le 7 déc. 2026 : écrit à un seul endroit.
   NOM_COURT sert aux panneaux du stade (même largeur que l'ancien « RL MANAGER »). */
const NOM_JEU='Kickdrive Manager',NOM_COURT='KICKDRIVE',NOM_LOGO='KICKDRIVE<b>MANAGER</b>';
document.title=NOM_JEU;
