using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Kickdrive.EnLigne
{
    /// <summary>Message « pas » (hôte → invité) : le journal complet des consignes rangées jusqu'à l'action N.</summary>
    public sealed class MessagePas { public int N; public bool Fin; public List<EntreeJournal> Journal = new List<EntreeJournal>(); }

    /// <summary>Message « ici » (invité → hôte) : où en est l'invité et ses demandes pas encore rangées.</summary>
    public sealed class MessageIci { public int N; public List<EntreeJournal> Demandes = new List<EntreeJournal>(); }

    /// <summary>
    /// Synchronisation d'un match en direct entre deux joueurs (portage du « lockstep » de js/cartes/enligne.js, étape 9).
    /// Les deux PC font tourner le même moteur avec la même graine ; seules les consignes circulent.
    /// L'hôte décide à quelle action chaque consigne s'applique ; l'invité ne joue l'action i qu'après le « pas » i.
    /// Indépendant du réseau : le transport (canal Vivox, Relay…) appelle Recevoir* et envoie ce que renvoient les méthodes.
    /// </summary>
    public sealed class JournalMatch
    {
        public const int AvanceMax = 2;          // l'hôte attend l'invité s'il a plus de 2 actions de retard
        public const long DelaiSilenceMs = 8000; // sans nouvelles pendant 8 s : on continue seul
        public const long DelaiRelanceMs = 2000; // on renvoie le dernier message toutes les 2 s

        public bool EstHote { get; }
        public int Action { get; private set; }      // prochaine action à jouer
        public bool Seul { get; private set; }       // l'autre ne répond plus
        public bool FinRecue { get; private set; }
        public IReadOnlyList<EntreeJournal> Journal => _journal;

        readonly List<EntreeJournal> _journal = new List<EntreeJournal>();
        readonly List<EntreeJournal> _file = new List<EntreeJournal>();        // hôte : à ranger
        readonly List<EntreeJournal> _demandes = new List<EntreeJournal>();    // invité : en attente
        readonly HashSet<string> _vus = new HashSet<string>();
        int _hoteN = -1, _inviteN;
        int _compteur;
        long _dernieresNouvelles, _debutAttente, _dernierEnvoi;
        object _dernierMessage;

        public event Action<object> AEnvoyer;      // MessagePas ou MessageIci à transmettre à l'autre
        public event Action<bool> AutreSilencieux; // vrai si c'est l'hôte qui se retrouve seul

        public JournalMatch(bool estHote, long maintenantMs) { EstHote = estHote; _dernieresNouvelles = maintenantMs; }

        /// <summary>Le joueur local donne une consigne.</summary>
        public void Demander(Consigne c, long maintenantMs)
        {
            c = Consigne.Nettoyer(c);
            if (c == null) return;
            var e = new EntreeJournal { Cote = EstHote ? 0 : 1, Consigne = c, Id = (EstHote ? "h" : "g") + (++_compteur) };
            if (EstHote) _file.Add(e);
            else { _demandes.Add(e); Envoyer(new MessageIci { N = Action, Demandes = _demandes.ToList() }, maintenantMs); }
        }

        public void Recevoir(object message, long maintenantMs)
        {
            _dernieresNouvelles = maintenantMs;
            if (EstHote && message is MessageIci ici)
            {
                _inviteN = Math.Max(_inviteN, ici.N);
                foreach (var d in (ici.Demandes ?? new List<EntreeJournal>()).Take(20))
                {
                    var c = Consigne.Nettoyer(d?.Consigne);
                    if (c == null || string.IsNullOrEmpty(d.Id) || !_vus.Add(d.Id)) continue;
                    _file.Add(new EntreeJournal { Cote = 1, Consigne = c, Id = d.Id });
                }
                if (Seul && _inviteN >= Action - AvanceMax) Seul = false;
            }
            else if (!EstHote && message is MessagePas pas && pas.Journal != null)
            {
                if (pas.N >= _hoteN && pas.Journal.Count >= _journal.Count)
                {
                    _hoteN = pas.N;
                    _journal.Clear();
                    _journal.AddRange(pas.Journal.Where(x => x != null));
                }
                if (pas.Fin) FinRecue = true;
                var ids = new HashSet<string>(_journal.Select(x => x.Id));
                _demandes.RemoveAll(x => ids.Contains(x.Id));
                if (Seul && _hoteN >= Action) Seul = false;
            }
        }

        /// <summary>Peut-on jouer l'action suivante ? (sinon, attendre l'autre)</summary>
        public bool PeutJouer(long maintenantMs)
        {
            if (Seul) return true;
            if (EstHote ? _inviteN >= Action - AvanceMax : _hoteN >= Action) { _debutAttente = 0; return true; }
            if (_debutAttente == 0) _debutAttente = maintenantMs;
            if (maintenantMs - _dernieresNouvelles > DelaiSilenceMs && maintenantMs - _debutAttente > DelaiSilenceMs)
            {
                Seul = true; _debutAttente = 0; AutreSilencieux?.Invoke(EstHote); return true;
            }
            return false;
        }

        /// <summary>Juste avant de jouer l'action : renvoie les consignes à appliquer maintenant.</summary>
        public List<EntreeJournal> AvantAction(long maintenantMs)
        {
            int i = Action;
            List<EntreeJournal> aAppliquer;
            if (EstHote)
            {
                foreach (var e in _file) { e.Action = i; _journal.Add(e); }
                aAppliquer = _file.ToList();
                _file.Clear();
                Envoyer(new MessagePas { N = i, Journal = _journal.ToList() }, maintenantMs);
            }
            else aAppliquer = _journal.Where(x => x.Action == i).ToList();
            Action++;
            if (!EstHote) Envoyer(new MessageIci { N = Action, Demandes = _demandes.ToList() }, maintenantMs);
            return aAppliquer;
        }

        /// <summary>Vitesse de rattrapage de l'invité en retard (×1, ×2, ×4).</summary>
        public int Rattrapage() { if (EstHote || Seul) return 1; int r = _hoteN - Action; return r >= 8 ? 4 : r >= 4 ? 2 : 1; }

        /// <summary>À appeler régulièrement : renvoie le dernier message si l'autre ne l'a peut-être pas reçu.</summary>
        public void Relancer(long maintenantMs) { if (_dernierMessage != null && maintenantMs - _dernierEnvoi > DelaiRelanceMs) Envoyer(_dernierMessage, maintenantMs); }

        /// <summary>Fin du match : libère l'autre.</summary>
        public void Terminer(long maintenantMs) =>
            Envoyer(EstHote ? (object)new MessagePas { N = Action, Fin = true, Journal = _journal.ToList() } : new MessageIci { N = 1_000_000_000 }, maintenantMs);

        void Envoyer(object m, long maintenantMs) { _dernierMessage = m; _dernierEnvoi = maintenantMs; AEnvoyer?.Invoke(m); }
    }

    /// <summary>
    /// Encodage texte compact des messages de match (pour un canal de discussion Vivox, limité en taille).
    /// Format : « P|n|fin|entrées » ou « I|n|entrées » ; entrée = action,côté,id,tempo,pressing,boost,démos,style ; « _ » = vide.
    /// </summary>
    public static class CodecMatch
    {
        public const string Prefixe = "KDM1:";

        public static string Encoder(object m)
        {
            var sb = new StringBuilder(Prefixe);
            if (m is MessagePas p) sb.Append("P|").Append(p.N).Append('|').Append(p.Fin ? 1 : 0).Append('|').Append(Entrees(p.Journal));
            else if (m is MessageIci i) sb.Append("I|").Append(i.N).Append('|').Append(Entrees(i.Demandes));
            else throw new ArgumentException("Message inconnu");
            return sb.ToString();
        }

        /// <summary>Le message décodé, ou null si le texte n'en est pas un (ou est trafiqué).</summary>
        public static object Decoder(string texte)
        {
            try
            {
                if (texte == null || !texte.StartsWith(Prefixe) || texte.Length > 4000) return null;
                var t = texte.Substring(Prefixe.Length).Split('|');
                if (t[0] == "P" && t.Length == 4) return new MessagePas { N = Int(t[1]), Fin = t[2] == "1", Journal = LireEntrees(t[3]) };
                if (t[0] == "I" && t.Length == 3) return new MessageIci { N = Int(t[1]), Demandes = LireEntrees(t[2]) };
            }
            catch (FormatException) { } catch (OverflowException) { }
            return null;
        }

        static string Entrees(List<EntreeJournal> l) => string.Join(";", (l ?? new List<EntreeJournal>()).Select(e =>
        {
            var c = e.Consigne ?? new Consigne();
            string v(int? x) => x.HasValue ? x.Value.ToString(CultureInfo.InvariantCulture) : "_";
            return string.Join(",", e.Action, e.Cote, Propre(e.Id), v(c.Tempo), v(c.Pressing), v(c.Boost), v(c.Demos), c.Style.HasValue ? ((int)c.Style.Value).ToString(CultureInfo.InvariantCulture) : "_");
        }));

        static List<EntreeJournal> LireEntrees(string s)
        {
            var r = new List<EntreeJournal>();
            if (string.IsNullOrEmpty(s)) return r;
            foreach (var x in s.Split(';').Take(500))
            {
                var f = x.Split(',');
                if (f.Length != 8) continue;
                int? v(string y) => y == "_" ? (int?)null : Int(y);
                var st = v(f[7]);
                r.Add(new EntreeJournal
                {
                    Action = Int(f[0]), Cote = Int(f[1]), Id = f[2],
                    Consigne = Consigne.Nettoyer(new Consigne { Tempo = v(f[3]), Pressing = v(f[4]), Boost = v(f[5]), Demos = v(f[6]), Style = st.HasValue ? (StyleJeu?)st.Value : null })
                });
            }
            return r;
        }

        static int Int(string s) => int.Parse(s, NumberStyles.Integer, CultureInfo.InvariantCulture);
        static string Propre(string id) => new string((id ?? "").Where(char.IsLetterOrDigit).Take(12).ToArray());
    }
}
