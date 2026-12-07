using System;
using System.Collections.Generic;

namespace Xui.Features.Logs
{
    // Rows of past days read back from XUI's day files for the tab's day picker; a day is read once a viewer picks it, and again for today.
    public sealed class DayRows
    {
        private const int DaysKept = 3;

        private readonly DayFiles _files;
        private readonly Dictionary<string, List<LogRow>> _days = new();
        private readonly List<string> _order = new();

        public DayRows(DayFiles files)
        {
            _files = files;
        }

        // Rows of that day and mode, newest first; empty until Load has read the day.
        public List<LogRow> Rows(string day, LogMode mode, int max)
        {
            var rows = new List<LogRow>();
            if (!_days.TryGetValue(day, out List<LogRow> all)) return rows;

            for (int i = all.Count - 1; i >= 0 && rows.Count < max; i--)
            {
                if (LogBook.InMode(all[i].Kind, mode)) rows.Add(all[i]);
            }
            return rows;
        }

        // Reads the day, then runs done; only the last few days read stay in memory.
        public void Load(string day, Action done)
        {
            if (!LogFileText.TryDay(day, out DateTime date))
            {
                done();
                return;
            }
            _files.ReadDay(date, rows =>
            {
                Keep(day, rows);
                done();
            });
        }

        private void Keep(string day, List<LogRow> rows)
        {
            _days[day] = rows;
            _order.Remove(day);
            _order.Add(day);
            if (_order.Count <= DaysKept) return;

            _days.Remove(_order[0]);
            _order.RemoveAt(0);
        }
    }
}
