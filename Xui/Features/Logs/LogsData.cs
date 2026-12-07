using System.Collections.Generic;

namespace Xui.Features.Logs
{
    // What a row's buttons can run, one bit each in LogTarget.Allowed.
    public enum LogAction
    {
        Warn,
        Kick,
        Ban,
        Slay,
        Revive,
        ToRegiment,
    }

    // The Logs tab's page data (mockup Mockups\XUI\logs.html), built per viewer for the mode and round they look at.
    // Rows carry no positions or IPs, so they may go to any group member allowed the log.
    public sealed class LogsData
    {
        public const string Layout = "logs";

        // Server time in Unix seconds.
        public long Now { get; set; }

        public LogsAbilities May { get; set; } = new();

        public LogMode Mode { get; set; }

        // The current round's id, a past round's id, or a day file as yyyy-MM-dd.
        public string Scope { get; set; } = string.Empty;

        public int CurrentRound { get; set; }

        public List<LogRow> Rows { get; set; } = new();

        public List<RoundSummary> Rounds { get; set; } = new();

        // Days whose XUI file the picker offers, newest first.
        public List<string> Days { get; set; } = new();

        // Players on the server now that some row names, with what this viewer may run on each.
        public List<LogTarget> Targets { get; set; } = new();

        // Setup's rules as name and value; empty unless the viewer may change them.
        public List<KeyValuePair<string, string>> Rules { get; set; } = new();

        public LogsFileView File { get; set; } = new();
    }

    public sealed class LogsAbilities
    {
        public bool Logs { get; set; }

        public bool Chat { get; set; }

        public bool Files { get; set; }

        public bool Setup { get; set; }

        // Admin chat stays with rc admins and superadmins, whatever a group is granted (Ryan, 2026-12-02).
        public bool AdminChat { get; set; }
    }

    public sealed class LogTarget
    {
        public int PlayerId { get; set; }

        public string BackendId { get; set; } = string.Empty;

        public int Allowed { get; set; }

        public bool May(LogAction action) => (Allowed & (1 << (int)action)) != 0;
    }

    // The Server files mode: which file, which page, and its lines.
    public sealed class LogsFileView
    {
        // A GameLog's name, or a day for XUI's own file.
        public string Source { get; set; } = string.Empty;

        public string Path { get; set; } = string.Empty;

        public int Page { get; set; }

        public int Pages { get; set; } = 1;

        public string Problem { get; set; } = string.Empty;

        public List<string> Lines { get; set; } = new();

        // Each game log's path as set in Setup, empty while not set, in GameLog order.
        public List<string> Paths { get; set; } = new();
    }
}
