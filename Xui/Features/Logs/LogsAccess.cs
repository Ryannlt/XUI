using System.Collections.Generic;
using Xui.Features.Core;
using Xui.Shared.Access;
using Xui.Shared.Players;

namespace Xui.Features.Logs
{
    // Who may see which log, and what each row's buttons may run on whom (Ryan, 2026-12-02).
    // Moderator and up see every log by default, both sides' chat included; the game's own files are superadmin only until a group is granted them.
    public sealed class LogsAccess
    {
        public const string ViewAccess = CommandRule.AccessPrefix + "admin.logs";
        public const string ChatAccess = CommandRule.AccessPrefix + "admin.chatlog";
        public const string FilesAccess = CommandRule.AccessPrefix + "admin.logfiles";
        public const string Category = "Logs";
        private const string SampleText = "x";
        private const string AdminChannel = "Admin";

        // Each LogAction's run text, checked per viewer and target as the Players tab does.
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

        // Admin chat is only for those logged in with rc or on the admin list, whatever a group is granted (Ryan, 2026-12-02).
        public bool MaySeeAdminChat(int viewerId) => _gate.IsAdmin(viewerId) || _gate.IsSuperadmin(viewerId);

        // The rows this viewer may read: admin chat is taken out for everyone below rc admin.
        public List<LogRow> Visible(int viewerId, List<LogRow> rows) => MaySeeAdminChat(viewerId) ? rows : rows.FindAll(row => !IsAdminChat(row));

        public static bool IsAdminChat(LogRow row) => row.Kind == LogKind.Chat && string.Equals(row.Detail, AdminChannel, System.StringComparison.OrdinalIgnoreCase);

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

        // The players these rows name who are still on, each with the actions this viewer may run on them.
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
