using System.Collections.Generic;
using Xui.Features.Core;
using Xui.Shared.Access;
using Xui.Shared.Players;

namespace Xui.Features.Logs
{
    // Moderator and up see every log by default, both sides' chat included; the game's own files are for admins until a group is granted them, which is the server owner's call since they can show positions.
    public sealed class LogsAccess
    {
        public const string ViewAccess = CommandRule.AccessPrefix + "admin.logs";
        public const string ChatAccess = CommandRule.AccessPrefix + "admin.chatlog";
        public const string FilesAccess = CommandRule.AccessPrefix + "admin.logfiles";
        public const string Category = "Logs";
        private const string SampleText = "x";
        private const string AdminChannel = "Admin";

        private static readonly string[] Templates =
        {
            "admin warn {id} " + SampleText, "admin kick {id} " + SampleText, "admin ban {id} 10m " + SampleText, "serverAdmin slay {id}", "serverAdmin revive {id}",
            "admin toregiment {id}",
        };

        private readonly CoreAccess _core;
        private readonly AccessGate _gate;
        private readonly PlayerRegistry _players;

        public LogsAccess(CoreAccess core, AccessGate gate, PlayerRegistry players)
        {
            _core = core;
            _gate = gate;
            _players = players;
        }

        public bool IsSuperadmin(int viewerId) => _gate.IsSuperadmin(viewerId);

        public bool MayView(int viewerId) => _gate.MayRun(viewerId, ViewAccess, Category);

        public bool MaySeeChat(int viewerId) => _gate.MayRun(viewerId, ChatAccess, Category);

        public bool MaySeeFiles(int viewerId) => _gate.MayRun(viewerId, FilesAccess, Category);

        // Admin chat is only for those logged in with rc or on the admin list, whatever a group is granted.
        public bool MaySeeAdminChat(int viewerId) => _gate.IsAdmin(viewerId);

        public List<LogRow> Visible(int viewerId, List<LogRow> rows) => MaySeeAdminChat(viewerId) ? rows : rows.FindAll(row => !IsAdminChat(row));

        public static bool IsAdminChat(LogRow row) => row.Kind == LogKind.Chat && string.Equals(row.Detail, AdminChannel, System.StringComparison.OrdinalIgnoreCase);

        // The same for a line of a chat file, the game's or XUI's own.
        public bool MaySeeLine(int viewerId, string line) => MaySeeAdminChat(viewerId) || !IsAdminChatLine(line);

        public static bool IsAdminChatLine(string line) =>
            line.IndexOf(AdminChannel, System.StringComparison.OrdinalIgnoreCase) >= 0
            && (GameChatFile.Read(line, AdminChannel).Count > 0 || LogFileText.Read(line, System.DateTime.UnixEpoch).Exists(IsAdminChat));

        public bool MaySee(int viewerId, LogMode mode) => mode switch
        {
            LogMode.Chat => MaySeeChat(viewerId),
            LogMode.Files => MaySeeFiles(viewerId),
            LogMode.Setup => IsSuperadmin(viewerId),
            _ => MayView(viewerId),
        };

        public LogsAbilities Abilities(int viewerId) => new()
        {
            Logs = MayView(viewerId), Chat = MaySeeChat(viewerId), Files = MaySeeFiles(viewerId), Setup = IsSuperadmin(viewerId), AdminChat = MaySeeAdminChat(viewerId),
        };

        public List<LogTarget> TargetsOf(int viewerId, List<LogRow> rows)
        {
            var targets = new List<LogTarget>();
            foreach (LogRow row in rows)
            {
                Add(targets, viewerId, row.Actor);
                Add(targets, viewerId, row.Target);
            }
            return targets;
        }

        private void Add(List<LogTarget> targets, int viewerId, LogPerson person)
        {
            if (person.Id < 0 || person.IsBot || targets.Exists(t => t.PlayerId == person.Id)) return;
            if (_players.Find(person.Id) is not Player player || player.BackendId != person.BackendId) return;

            var target = new LogTarget { PlayerId = person.Id, BackendId = person.BackendId };
            for (int i = 0; i < Templates.Length; i++)
            {
                if (_core.Check(viewerId, Templates[i].Replace("{id}", person.Id.ToString())).IsAllowed) target.Allowed |= 1 << i;
            }
            targets.Add(target);
        }
    }
}
