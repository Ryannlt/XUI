using System;
using System.Collections.Generic;

namespace Xui.Features.Logs
{
    public enum LogMode
    {
        Kills,
        Damage,
        Chat,
        Joins,
        Admin,
        Rounds,
        Files,
        Setup,
    }

    public sealed class RoundSummary
    {
        public int Id { get; set; }

        public string Map { get; set; } = string.Empty;

        public string Mode { get; set; } = string.Empty;

        public string Sides { get; set; } = string.Empty;

        public DateTime Start { get; set; }

        // Null while it runs.
        public DateTime? End { get; set; }

        public string Winner { get; set; } = string.Empty;
    }

    public sealed class LogBook
    {
        // A busy round can log thousands of hits, so the book never holds more than this, oldest dropped first.
        public const int MaxRows = 50000;
        private const string DetailSplit = ", ";
        private const int NoRound = -1;

        private readonly List<LogRow> _rows = new();

        // Whether a round of this load has started, so any round before that came from the day file.
        private bool _hasStarted;

        public List<RoundSummary> Rounds { get; } = new();

        public int Count => _rows.Count;

        public RoundSummary Current => Rounds.Count > 0 ? Rounds[^1] : null;

        public void Add(LogRow row)
        {
            _rows.Add(row);
            if (_rows.Count > MaxRows) _rows.RemoveRange(0, _rows.Count - MaxRows);
        }

        // Rows of the mode in that round, newest first, at most max.
        public List<LogRow> Rows(LogMode mode, int round, int max)
        {
            var rows = new List<LogRow>();
            for (int i = _rows.Count - 1; i >= 0 && rows.Count < max; i--)
            {
                LogRow row = _rows[i];
                if (row.Round == round && InMode(row.Kind, mode)) rows.Add(row);
            }
            return rows;
        }

        public static bool InMode(LogKind kind, LogMode mode) => mode switch
        {
            LogMode.Kills => kind == LogKind.Kill,
            LogMode.Damage => kind == LogKind.Hurt,
            LogMode.Chat => kind == LogKind.Chat,
            LogMode.Joins => kind == LogKind.Join || kind == LogKind.Leave,
            LogMode.Admin => kind == LogKind.Admin,
            _ => false,
        };

        public static LogMode ModeOf(LogKind kind) => kind switch
        {
            LogKind.Kill => LogMode.Kills,
            LogKind.Hurt => LogMode.Damage,
            LogKind.Chat => LogMode.Chat,
            LogKind.Admin => LogMode.Admin,
            LogKind.Round => LogMode.Rounds,
            _ => LogMode.Joins,
        };

        public RoundSummary StartRound(RoundSummary round)
        {
            if (!_hasStarted && IsBeforeRestart(round.Id)) ForgetEarlier();
            _hasStarted = true;
            RoundSummary same = Rounds.Find(r => r.Id == round.Id);
            if (same != null) return same;

            if (Current != null && Current.End == null) Current.End = round.Start;
            Rounds.Add(round);
            return round;
        }

        public void EndRound(string winner, DateTime at)
        {
            if (Current == null || Current.End != null) return;

            Current.End = at;
            Current.Winner = winner;
        }

        public void Prune(int roundsKept, TimeSpan damageLife, DateTime now)
        {
            if (Rounds.Count > roundsKept) Rounds.RemoveRange(0, Rounds.Count - roundsKept);
            _rows.RemoveAll(row => (Rounds.Count > 0 && !HasRound(row.Round)) || (row.Kind == LogKind.Hurt && now - row.At > damageLife));
        }

        // Hits older than damageLife go, so Damage holds only the last few minutes however long the round runs.
        public void PruneHurts(TimeSpan damageLife, DateTime now) => _rows.RemoveAll(row => row.Kind == LogKind.Hurt && now - row.At > damageLife);

        // Rows from today's day file, put back after a map change started the mod over: they go before what this load logged, with their rounds rebuilt.
        public void Restore(List<LogRow> earlier)
        {
            var kept = SinceRestart(earlier).FindAll(row => row.Kind != LogKind.Hurt);
            if (_hasStarted && kept.Exists(row => row.Kind == LogKind.Round && row.Round >= Rounds[0].Id)) return;

            _rows.InsertRange(0, kept);
            var rounds = new List<RoundSummary>();
            foreach (LogRow row in kept)
            {
                if (row.Kind == LogKind.Round && !HasRound(row.Round)) Rebuild(rounds, row);
            }
            Rounds.InsertRange(0, rounds);
            if (_rows.Count > MaxRows) _rows.RemoveRange(0, _rows.Count - MaxRows);
        }

        // The game numbers its rounds from 1 again after a server restart, so a round that starts at or below an earlier number has nothing to do with the lines before it.
        private static List<LogRow> SinceRestart(List<LogRow> rows)
        {
            int start = 0, last = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].Kind != LogKind.Round) continue;

                bool isStart = rows[i].Number == 0;
                if (isStart && rows[i].Round <= last) start = i;
                last = rows[i].Round;
            }
            return rows.GetRange(start, rows.Count - start);
        }

        private bool IsBeforeRestart(int startingId) => Rounds.Exists(round => round.Id >= startingId);

        private void ForgetEarlier()
        {
            Rounds.Clear();
            _rows.Clear();
        }

        // A round's first line names its map, mode and sides; its last, once ended, the winner and its length in seconds.
        private static void Rebuild(List<RoundSummary> rounds, LogRow row)
        {
            RoundSummary round = rounds.Find(r => r.Id == row.Round);
            if (round == null)
            {
                int comma = row.Detail.IndexOf(DetailSplit, StringComparison.Ordinal);
                rounds.Add(new RoundSummary { Id = row.Round, Map = row.Text, Start = row.At, Mode = comma < 0 ? row.Detail : row.Detail.Substring(0, comma), Sides = comma < 0 ? string.Empty : row.Detail.Substring(comma + DetailSplit.Length) });
                return;
            }
            round.End = row.At;
            round.Winner = row.Detail;
        }

        // Lines read from the game's own chat file, added once each in time order, each in the round it was said in.
        // The file keeps every day the server ever ran, so a line from before the oldest round the book holds is left out.
        public int AddFromFile(List<LogRow> lines)
        {
            // One pass over the book for the chat lines it holds, rather than one per file line: the book holds up to MaxRows.
            var held = new HashSet<string>();
            foreach (LogRow row in _rows)
            {
                if (row.Kind == LogKind.Chat) held.Add(LineKey(row));
            }
            int added = 0;
            foreach (LogRow line in lines)
            {
                int round = RoundAt(line.At);
                if (round < 0 || !held.Add(LineKey(line))) continue;

                line.Round = round;
                _rows.Insert(PlaceOf(line.At), line);
                added++;
            }
            return added;
        }

        private static string LineKey(LogRow row) =>
            $"{row.At.Ticks}|{row.Detail.ToUpperInvariant()}|{row.Actor.BackendId.ToUpperInvariant()}|{row.Text}";

        private int RoundAt(DateTime at)
        {
            for (int i = Rounds.Count - 1; i >= 0; i--)
            {
                if (Rounds[i].Start <= at) return Rounds[i].Id;
            }
            return NoRound;
        }

        private int PlaceOf(DateTime at)
        {
            int place = _rows.Count;
            while (place > 0 && _rows[place - 1].At > at) place--;
            return place;
        }

        public DateTime? LastLeave(string backendId)
        {
            for (int i = _rows.Count - 1; i >= 0; i--)
            {
                LogRow row = _rows[i];
                if (row.Kind == LogKind.Leave && string.Equals(row.Actor.BackendId, backendId, StringComparison.OrdinalIgnoreCase)) return row.At;
            }
            return null;
        }

        // Which join since then a player's next one is, 1 for the first; 0 when they never left, since the game announces everyone again on every map.
        public int NextJoin(string backendId, DateTime since)
        {
            int joins = 0;
            bool here = false;
            foreach (LogRow row in _rows)
            {
                if (row.At < since || !string.Equals(row.Actor.BackendId, backendId, StringComparison.OrdinalIgnoreCase)) continue;

                if (row.Kind == LogKind.Join && !here) joins++;
                if (row.Kind == LogKind.Join || row.Kind == LogKind.Leave) here = row.Kind == LogKind.Join;
            }
            return here ? 0 : joins + 1;
        }

        private bool HasRound(int id) => Rounds.Exists(r => r.Id == id);
    }
}
