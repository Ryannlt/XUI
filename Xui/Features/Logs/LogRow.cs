using System;

namespace Xui.Features.Logs
{
    public enum LogKind
    {
        Kill,
        Hurt,
        Chat,
        Join,
        Leave,
        Admin,
        Round,
    }

    // How a kill or hurt was dealt, from the game's reason name, so a reason HBox adds later still lands in a group.
    public enum HarmKind
    {
        Ranged,
        Melee,
        Artillery,
        Other,
    }

    // What an Admin row is.
    public static class AdminKinds
    {
        public const string Command = "Command";
        public const string Action = "Action";
        public const string Login = "Login";
        public const string Refused = "Refused";
        private const string Split = ": ";

        // An Admin row's Detail is its kind, then what came back.
        public static string Join(string kind, string reply) => kind + Split + (reply ?? string.Empty);

        public static (string Kind, string Reply) Parts(string detail)
        {
            int split = (detail ?? string.Empty).IndexOf(Split, System.StringComparison.Ordinal);
            return split < 0 ? (detail ?? string.Empty, string.Empty) : (detail.Substring(0, split), detail.Substring(split + Split.Length));
        }
    }

    // Letters in a row's marks.
    public static class LogMarks
    {
        public const char Teamkill = 't';
        public const char Melee = 'm';
        public const char Multicharge = 'c';
        public const char Flagged = 'f';
        public const char Died = 'd';

        // Only in day files, where the bot flags have no field of their own.
        public const char ActorBot = 'B';
        public const char TargetBot = 'V';
    }

    // One logged event, in one shape for every kind so the book, the day files and the wire share it.
    // Actor is who did it (killer, speaker, admin, joiner); Target who it was done to (victim).
    // No field ever holds a position or an IP.
    public sealed class LogRow
    {
        public LogKind Kind { get; set; }

        public DateTime At { get; set; }

        public int Round { get; set; }

        public LogPerson Actor { get; set; } = LogPerson.None;

        public LogPerson Target { get; set; } = LogPerson.None;

        // Kill and hurt: the weapon or reason. Chat: the message. Admin: what ran. Round: the map. Join: the platform.
        public string Text { get; set; } = string.Empty;

        // Kill and hurt: the harm kind. Chat: the channel. Admin: its kind, then what came back. Round: the mode, then the winner.
        public string Detail { get; set; } = string.Empty;

        // Kill: meters. Hurt: health lost. Round: seconds it ran.
        public int Number { get; set; }

        public string Marks { get; set; } = string.Empty;

        // The game never hears of it, as a run sent to a mod, so its own log files can't have it.
        public bool IsOursAlone { get; set; }

        public bool Has(char mark) => Marks.IndexOf(mark) >= 0;
    }

    public sealed class LogPerson
    {
        public static LogPerson None => new();

        // The id while the event happened; ids are reused, so the AGS id says who it was.
        public int Id { get; set; } = -1;

        public string BackendId { get; set; } = string.Empty;

        // As the game gives it, regiment tag first.
        public string Name { get; set; } = string.Empty;

        // The faction's name, or empty.
        public string Faction { get; set; } = string.Empty;

        public bool IsBot { get; set; }

        public bool IsKnown => Id >= 0 || Name.Length > 0;
    }
}
