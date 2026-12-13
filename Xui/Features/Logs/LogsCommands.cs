using System;
using System.Collections.Generic;
using System.Text;
using Xui.Shared.Commands;
using Xui.Shared.Panel;

namespace Xui.Features.Logs
{
    // Each checks its own grant, so a group member's panel run reaches it.
    public sealed class LogsCommands
    {
        private const int TextLines = 10;
        private const int ModeWord = 1;
        private const int ScopeWord = 2;
        private const int RuleWord = 1;
        private const int ValueWord = 2;

        private readonly LogsParts _parts;
        private readonly IPageSource _pages;

        public LogsCommands(LogsParts parts, IPageSource pages)
        {
            _parts = parts;
            _pages = pages;
        }

        public WordReply Logs(int actorId, string[] words)
        {
            string first = words.Length > 0 ? words[0].ToLowerInvariant() : string.Empty;
            if (first == "view") return View(actorId, words);
            if (first == "set") return Set(actorId, words);
            if (!_parts.Access.MayView(actorId)) return WordReply.Refused("Your group can't see the logs.");

            return WordReply.Done(Lines(actorId, LogMode.Kills, "No kills this round."));
        }

        public WordReply ChatLog(int actorId, string[] words) =>
            _parts.Access.MaySeeChat(actorId) ? WordReply.Done(Lines(actorId, LogMode.Chat, "No chat this round.")) : WordReply.Refused("Your group can't see the chat log.");

        // logfiles <output|chat|admin|players|scoreboard|yyyy-MM-dd> [page]
        public WordReply LogFiles(int actorId, string[] words)
        {
            if (!_parts.Access.MaySeeFiles(actorId)) return WordReply.Refused("Your group can't read the server's log files.");

            string source = words[0];
            int page = words.Length > 1 && int.TryParse(words[1], out int number) ? Math.Max(0, number - 1) : 0;
            LogView view = _parts.Views.Of(actorId);
            view.Mode = LogMode.Files;
            view.FileSource = source;
            view.FilePage = page;
            _parts.Files.Read((source, page), line => _parts.Access.MaySeeLine(actorId, line), tail =>
            {
                view.File = tail;
                _parts.Context.Panel.Resend(_pages, actorId);
            });
            return WordReply.Done($"Reading {source}, page {page + 1}.");
        }

        private WordReply View(int actorId, string[] words)
        {
            if (words.Length <= ModeWord || int.TryParse(words[ModeWord], out _) || !Enum.TryParse(words[ModeWord], true, out LogMode mode)) return WordReply.Refused("Usage: rc admin logs view <kills|damage|chat|joins|admin|rounds|files|setup> [now|round id|today|yyyy-MM-dd]");
            if (!_parts.Access.MaySee(actorId, mode)) return WordReply.Refused($"Your group can't see {mode.ToString().ToLowerInvariant()}.");
            if (!LogViews.TryScope(words.Length > ScopeWord ? words[ScopeWord] : string.Empty, _parts.Context.Clock.UtcNow, out string scope)) return WordReply.Refused("Pick now, a round id, today or a date as yyyy-MM-dd.");

            LogView view = _parts.Views.Of(actorId);
            view.Mode = mode;
            view.Scope = scope;
            if (view.IsDay) _parts.DayRows.Load(scope, () => _parts.Context.Panel.Resend(_pages, actorId));
            else _parts.Context.Panel.Resend(_pages, actorId);
            return WordReply.Done($"Showing {mode.ToString().ToLowerInvariant()}, {(scope.Length == 0 ? "this round" : scope)}.");
        }

        // set <rule> <value...>, superadmins only.
        private WordReply Set(int actorId, string[] words)
        {
            if (!_parts.Access.IsSuperadmin(actorId)) return WordReply.Refused("Only superadmins change the logs' Setup.");
            if (words.Length <= RuleWord) return WordReply.Refused($"Usage: rc admin logs set <rule> <value>. Rules: {string.Join(", ", LogRules.Names())}.");

            if (_parts.Store.Problem.Length > 0) return WordReply.Refused(_parts.Store.Problem);

            string value = words.Length > ValueWord ? string.Join(" ", words, ValueWord, words.Length - ValueWord) : string.Empty;
            if (!_parts.Rules().TrySet(words[RuleWord], value, out string error)) return WordReply.Refused(error);

            _parts.Store.Save();
            if (string.Equals(words[RuleWord], LogRules.HostConfig, StringComparison.OrdinalIgnoreCase)) _parts.Paths.FillEmpty();
            return WordReply.Done($"{words[RuleWord]} is now {(value.Length > 0 ? value : "empty")}.");
        }

        private string Lines(int actorId, LogMode mode, string none)
        {
            List<LogRow> rows = _parts.Access.Visible(actorId, _parts.Book.Rows(mode, _parts.Context.Round.Current.RoundId, TextLines));
            if (rows.Count == 0) return none;

            var text = new StringBuilder();
            for (int i = rows.Count - 1; i >= 0; i--) text.Append(i == rows.Count - 1 ? string.Empty : "\n").Append(LogText.Line(rows[i]));
            return text.ToString();
        }
    }
}
