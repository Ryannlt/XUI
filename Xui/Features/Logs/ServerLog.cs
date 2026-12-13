using System;
using Xui.Features.Core;
using Xui.Features.Modules;
using Xui.Shared.Access;
using Xui.Shared.Game;
using Xui.Shared.Players;
using Xui.Shared.Rounds;

namespace Xui.Features.Logs
{
    public sealed class ServerLog : IDisposable
    {
        private const string Done = "Done.";
        private const string ServerName = "Server";
        private static readonly TimeSpan QuickRejoin = TimeSpan.FromMinutes(2);
        private static readonly TimeSpan PanelEcho = TimeSpan.FromSeconds(2);
        private const int ManyJoins = 3;

        private readonly LogSink _sink;
        private readonly LogBook _book;
        private readonly ModContext _context;
        private readonly Func<LogRules> _rules;
        private (int Player, string Command, DateTime At) _lastPanelRun;

        public ServerLog(LogSink sink, LogsParts parts)
        {
            ModContext context = parts.Context;
            _sink = sink;
            _book = parts.Book;
            _context = context;
            _rules = parts.Rules;
            context.Feed.Chatted += OnChat;
            context.Feed.RcRan += OnRc;
            context.Feed.RcLoggedIn += OnLogin;
            context.Feed.RoundEnded += OnRoundEnded;
            context.Panel.PartRan += OnPanelPart;
            context.Panel.ModuleRunHeard += OnModuleRun;
            context.Panel.Runner.Running += OnPanelRunning;
            context.AdminActed += OnAdminAction;
            context.Players.PlayerJoined += OnJoined;
            context.Players.PlayerLeft += OnLeft;
            context.Round.RoundStarted += OnRoundStarted;
        }

        public void Dispose()
        {
            _context.Feed.Chatted -= OnChat;
            _context.Feed.RcRan -= OnRc;
            _context.Feed.RcLoggedIn -= OnLogin;
            _context.Feed.RoundEnded -= OnRoundEnded;
            _context.Panel.PartRan -= OnPanelPart;
            _context.Panel.ModuleRunHeard -= OnModuleRun;
            _context.Panel.Runner.Running -= OnPanelRunning;
            _context.AdminActed -= OnAdminAction;
            _context.Players.PlayerJoined -= OnJoined;
            _context.Players.PlayerLeft -= OnLeft;
            _context.Round.RoundStarted -= OnRoundStarted;
        }

        // What came back is shown only for commands whose output the catalog marks safe, since some print positions or IPs and moderators read this log.
        // A command whose password was hidden never shows its reply either, since a reply may repeat the value.
        public static string ShownReply(CommandRule rule, string shown, string reply) =>
            rule.IsOutputSafe && !AdminText.IsHidden(shown) && !string.IsNullOrWhiteSpace(reply) ? reply.Trim() : Done;

        // Why it was refused is worth reading, but the game's own answer to a command with unsafe output may name a place or an IP.
        public static string ShownRefusal(CommandRule rule, string reply) => rule.IsOutputSafe ? reply : IpMask.Hide(AdminText.WithoutPlaces(reply));

        private void OnChat(int playerId, string channel, string text)
        {
            if (playerId < 0 || string.IsNullOrWhiteSpace(text)) return;

            _sink.Add(new LogRow { Kind = LogKind.Chat, Actor = _sink.PersonOf(playerId), Text = text.Trim(), Detail = channel });
        }

        // Noted before a vanilla command runs, since the game may report it as an rc command while it runs.
        private void OnPanelRunning(int playerId, string command) => _lastPanelRun = (playerId, command.Trim(), _sink.Now);

        private void OnPanelPart(int playerId, string command, bool ran, string reply)
        {
            OnPanelRunning(playerId, command);
            string shown = AdminText.Shown(command);
            if (shown == null) return;

            CommandRule rule = _context.CommandRules.For(command);
            string kind = ran ? AdminKinds.Command : AdminKinds.Refused;
            _sink.Add(AdminRow(playerId, shown, AdminKinds.Join(kind, ran ? ShownReply(rule, shown, reply) : ShownRefusal(rule, reply))));
        }

        // Only a player with a rank: what everyone may press, such as a look of their own, would bury real admin use.
        // The module answers the player itself, so the row says the command was sent and never that it ran.
        private void OnModuleRun(int playerId, string module, string command)
        {
            ModuleRegistry modules = _context.Panel.Modules;
            string shown = AdminText.Shown(command);
            if (shown == null || AccessBook.IsUser(_context.Access.GroupOf(playerId)) || !modules.Modules.ContainsKey(module) || modules.IsForEveryone(module, command)) return;

            LogRow row = AdminRow(playerId, shown, AdminKinds.Join(AdminKinds.Command, $"Sent to {modules.TitleOf(module)}."));
            row.IsOursAlone = true;
            _sink.Add(row);
        }

        // A panel run the game also reports as an rc command is logged once.
        private void OnRc(int playerId, string input, string output, bool success)
        {
            string command = (input ?? string.Empty).Trim();
            string shown = AdminText.Shown(command);
            if (shown == null || IsPanelEcho(playerId, command)) return;

            string kind = success ? AdminKinds.Command : AdminKinds.Refused;
            _sink.Add(AdminRow(playerId, shown, AdminKinds.Join(kind, success ? ShownReply(_context.CommandRules.For(command), shown, output) : Done)));
        }

        private bool IsPanelEcho(int playerId, string command) =>
            _lastPanelRun.Player == playerId && _sink.Now - _lastPanelRun.At <= PanelEcho && string.Equals(_lastPanelRun.Command, command, StringComparison.OrdinalIgnoreCase);

        private void OnLogin(int playerId) => _sink.Add(AdminRow(playerId, "rc login", AdminKinds.Join(AdminKinds.Login, "Logged in")));

        private void OnAdminAction(int victimId, int adminId, string action, string reason)
        {
            LogRow row = AdminRow(adminId, CombatLog.Spaced(action), AdminKinds.Join(AdminKinds.Action, reason ?? string.Empty));
            row.Target = _sink.PersonOf(victimId);
            _sink.Add(row);
        }

        private LogRow AdminRow(int playerId, string text, string detail)
        {
            LogPerson actor = playerId < 0 ? new LogPerson { Name = ServerName } : _sink.PersonOf(playerId);
            return new LogRow { Kind = LogKind.Admin, Actor = actor, Text = text, Detail = detail };
        }

        private void OnJoined(Player player)
        {
            var row = new LogRow { Kind = LogKind.Join, Actor = _sink.PersonOf(player.PlayerId), Text = player.Platform.ToString() };
            row.Detail = JoinNote(player.BackendId);
            if (row.Detail.Length > 0) row.Marks = LogMarks.Flagged.ToString();
            _sink.Add(row);
        }

        // A quick rejoin or many joins in a day is worth an admin's look.
        private string JoinNote(string backendId)
        {
            DateTime now = _sink.Now;
            DateTime? left = _book.LastLeave(backendId);
            if (left.HasValue && now - left.Value <= QuickRejoin) return $"Rejoined after {(int)(now - left.Value).TotalSeconds} s";

            int joins = _book.NextJoin(backendId, now.Date);
            return joins >= ManyJoins ? $"Join {joins} today" : string.Empty;
        }

        private void OnLeft(IPlayer player)
        {
            if (player is Player) _sink.Add(new LogRow { Kind = LogKind.Leave, Actor = LogSink.PersonOf(player) });
        }

        private void OnRoundStarted(RoundInfo info)
        {
            LogRules rules = _rules();
            var summary = new RoundSummary
            {
                Id = info.RoundId, Map = info.MapName, Mode = CombatLog.Spaced(info.GameMode.ToString()), Start = _sink.Now,
                Sides = $"{FactionResolver.DisplayName(info.AttackingFaction)} against {FactionResolver.DisplayName(info.DefendingFaction)}",
            };
            if (_book.StartRound(summary) != summary) return;

            _book.Prune(rules.Number(LogRules.RoundsKept), TimeSpan.FromMinutes(rules.Number(LogRules.DamageMinutes)), _sink.Now);
            _sink.Add(new LogRow { Kind = LogKind.Round, Text = summary.Map, Detail = $"{summary.Mode}, {summary.Sides}" });
        }

        private void OnRoundEnded(string winner, string reason)
        {
            RoundSummary round = _book.Current;
            if (round == null || round.End != null) return;

            string text = $"{winner} won: {CombatLog.Spaced(reason)}";
            _book.EndRound(text, _sink.Now);
            _sink.Add(new LogRow { Kind = LogKind.Round, Text = round.Map, Detail = text, Number = (int)(_sink.Now - round.Start).TotalSeconds });
        }
    }
}
