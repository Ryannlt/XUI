using System;
using System.Collections.Generic;

namespace Xui.Features.Logs
{
    // What one viewer looks at in the Logs tab, so each gets only that mode's rows: a busy round's logs together would pass the 64 KB message cap.
    public sealed class LogView
    {
        public LogMode Mode { get; set; }

        // Empty for the round now, a round's id, or a day as yyyy-MM-dd.
        public string Scope { get; set; } = string.Empty;

        // A GameLog's name, or a day for XUI's own file.
        public string FileSource { get; set; } = string.Empty;

        public int FilePage { get; set; }

        public FileTail File { get; set; }

        public bool IsDay => LogFileText.TryDay(Scope, out _);
    }

    public sealed class LogViews
    {
        private readonly Dictionary<int, LogView> _views = new();

        public LogView Of(int viewerId)
        {
            if (!_views.TryGetValue(viewerId, out LogView view)) _views[viewerId] = view = new LogView();
            return view;
        }

        public void Forget(int viewerId) => _views.Remove(viewerId);

        public IEnumerable<int> Viewers => _views.Keys;

        // The scope words rc admin logs view takes: now, a round id, today or a date.
        public static bool TryScope(string word, DateTime now, out string scope)
        {
            scope = string.Empty;
            string text = (word ?? string.Empty).Trim();
            if (text.Length == 0 || text.Equals("now", StringComparison.OrdinalIgnoreCase)) return true;
            if (text.Equals("today", StringComparison.OrdinalIgnoreCase)) text = LogFileText.DayText(now);
            if ((int.TryParse(text, out int round) && round >= 0) || LogFileText.TryDay(text, out _))
            {
                scope = text;
                return true;
            }
            return false;
        }
    }
}
