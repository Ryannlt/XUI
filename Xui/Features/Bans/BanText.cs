using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Xui.Features.Bans
{
    // bans.cfg in the XUI folder: one sanction per line, its fields split by " | " so names and reasons may hold spaces.
    // Rule lines read rule <name> <value>, and each reason line one reason offered in the form.
    public static class BanText
    {
        public const string FileName = "bans.cfg";
        public const string TimeFormat = "yyyy-MM-dd HH:mm";
        // Kept to the second, so a ban read back after a map change ends when it should; older lines without seconds still read.
        private const string StoredFormat = "yyyy-MM-dd HH:mm:ss";
        private static readonly string[] ReadFormats = { StoredFormat, TimeFormat };
        private const string Separator = " | ";
        private const char Comment = '#';
        // A mute's kind field: mute and its scope.
        private const int MuteWords = 2;
        private const string Header =
            "# XUI bans, mutes and warnings. The panel and rc admin rewrite this file; a hand edit is read at map load.\n" +
            "# kind | AGS id | Steam id | name | given (UTC) | length | by | by group | by AGS id | reason | details | game | lifted (UTC) | lifted by\n";

        private enum Field
        {
            Kind, BackendId, SteamId, Name, At, Length, By, ByGroup, ById, Reason, Details, Flags, LiftedAt, LiftedBy, Count,
        }

        public static BanBook Read(string text, List<string> problems)
        {
            var book = new BanBook();
            foreach (string raw in (text ?? string.Empty).Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == Comment) continue;

                if (!TryReadLine(book, line)) problems.Add($"{FileName}: skipped '{line}', which isn't a sanction, rule or reason line.");
            }
            if (book.Rules.Reasons.Count == 0) book.Rules.Reasons.AddRange(BanRules.DefaultReasons);
            return book;
        }

        public static string Write(BanBook book)
        {
            var text = new StringBuilder(Header);
            RuleLines.Write(text, book.Rules);
            text.Append('\n');
            foreach (Sanction sanction in book.Sanctions) text.Append(LineOf(sanction)).Append('\n');
            return text.ToString();
        }

        // Kept out of every field, since it splits them.
        public static string Clean(string text) => (text ?? string.Empty).Replace('|', '/').Replace('\n', ' ').Replace('\r', ' ').Trim();

        private static bool TryReadLine(BanBook book, string line)
        {
            if (RuleLines.TryRead(book.Rules, line)) return true;
            if (!TryReadSanction(line, out Sanction sanction)) return false;

            book.Add(sanction);
            return true;
        }

        private static bool TryReadSanction(string line, out Sanction sanction)
        {
            sanction = null;
            string[] fields = line.Split(new[] { Separator.Trim() }, StringSplitOptions.None);
            if (fields.Length < (int)Field.Reason || !TryKind(At(fields, Field.Kind), out SanctionKind kind, out MuteScope scope)) return false;
            if (!TryTime(At(fields, Field.At), out DateTime at) || !SanctionLength.TryParse(At(fields, Field.Length), out TimeSpan length)) return false;

            sanction = new Sanction
            {
                Kind = kind, Scope = scope, At = at, Length = length, Reason = At(fields, Field.Reason), Details = At(fields, Field.Details),
                Target = new SanctionTarget { BackendId = At(fields, Field.BackendId), SteamId = ulong.TryParse(At(fields, Field.SteamId), out ulong steam) ? steam : 0, Name = At(fields, Field.Name) },
                Issuer = new SanctionIssuer { Name = At(fields, Field.By), Group = At(fields, Field.ByGroup), BackendId = At(fields, Field.ById) },
                InGameList = At(fields, Field.Flags) == "game", LiftedBy = At(fields, Field.LiftedBy),
            };
            if (TryTime(At(fields, Field.LiftedAt), out DateTime lifted)) sanction.LiftedAt = lifted;
            return sanction.Target.BackendId.Length > 0;
        }

        private static string LineOf(Sanction s)
        {
            var fields = new string[(int)Field.Count];
            fields[(int)Field.Kind] = KindWord(s);
            fields[(int)Field.BackendId] = s.Target.BackendId;
            fields[(int)Field.SteamId] = s.Target.SteamId.ToString(CultureInfo.InvariantCulture);
            fields[(int)Field.Name] = Clean(s.Target.Name);
            fields[(int)Field.At] = Stored(s.At);
            fields[(int)Field.Length] = s.Kind == SanctionKind.Warning ? "-" : SanctionLength.Word(s.Length);
            fields[(int)Field.By] = Clean(s.Issuer.Name);
            fields[(int)Field.ByGroup] = Clean(s.Issuer.Group);
            fields[(int)Field.ById] = s.Issuer.BackendId;
            fields[(int)Field.Reason] = Clean(s.Reason);
            fields[(int)Field.Details] = Clean(s.Details);
            fields[(int)Field.Flags] = s.InGameList ? "game" : string.Empty;
            fields[(int)Field.LiftedAt] = s.LiftedAt.HasValue ? Stored(s.LiftedAt.Value) : string.Empty;
            fields[(int)Field.LiftedBy] = Clean(s.LiftedBy);
            return string.Join(Separator, fields).TrimEnd(' ', '|');
        }

        private static string KindWord(Sanction s) => s.Kind switch
        {
            SanctionKind.Ban => "ban",
            SanctionKind.Mute => "mute " + ScopeWord(s.Scope),
            _ => "warn",
        };

        public static string ScopeWord(MuteScope scope) => scope switch
        {
            MuteScope.Chat => "chat",
            MuteScope.Voice => "voice",
            _ => "both",
        };

        public static bool TryScope(string word, out MuteScope scope)
        {
            scope = word?.Trim().ToLowerInvariant() switch
            {
                "chat" => MuteScope.Chat,
                "voice" => MuteScope.Voice,
                "both" => MuteScope.Both,
                _ => MuteScope.None,
            };
            return scope != MuteScope.None;
        }

        private static bool TryKind(string word, out SanctionKind kind, out MuteScope scope)
        {
            scope = MuteScope.None;
            kind = SanctionKind.Warning;
            string[] words = word.Split(' ');
            if (words[0] == "ban") kind = SanctionKind.Ban;
            else if (words[0] == "mute" && words.Length == MuteWords && TryScope(words[1], out scope)) kind = SanctionKind.Mute;
            else if (words[0] != "warn") return false;

            return true;
        }

        // A warning's length field is "-", which reads as for good and is never used.
        private static string At(string[] fields, Field field)
        {
            string value = (int)field < fields.Length ? fields[(int)field].Trim() : string.Empty;
            return field == Field.Length && value == "-" ? SanctionLength.Forever : value;
        }

        public static string Time(DateTime time) => time.ToString(TimeFormat, CultureInfo.InvariantCulture);

        public static string Stored(DateTime time) => time.ToString(StoredFormat, CultureInfo.InvariantCulture);

        public static bool TryTime(string text, out DateTime time) =>
            DateTime.TryParseExact(text, ReadFormats, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out time);
    }
}
