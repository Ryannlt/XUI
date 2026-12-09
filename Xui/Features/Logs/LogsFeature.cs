using System;
using System.Collections;
using System.Collections.Generic;
using Xui.Features.Access;
using Xui.Features.Logs.Client;
using Xui.Features.Logs.View;
using Xui.Shared.Commands;
using Xui.Shared.Game;
using Xui.Shared.Logging;
using Xui.Shared.Panel;

namespace Xui.Features.Logs
{
    // XUI's Logs tab (phase 5): kills with their marks, damage, chat, joins, admin use and rounds, kept for a few rounds and in XUI's day files, plus the game's own log files.
    // On the server: capture, the book, the day files, the rc admin words and the tab. On a client: the tab's view.
    public sealed class LogsFeature : IDisposable
    {
        private const float ResendSeconds = 1f;
        private const float FlushSeconds = 30f;
        private const float DefaultsWaitSeconds = 1f;
        private const int DefaultsTries = 30;
        private const float ChatFileWaitSeconds = 5f;
        private const string RegimentChannel = "Regiment";

        private readonly ModContext _context;
        private readonly AccessStore _access;
        private readonly LogsParts _parts;
        private readonly LogSink _sink;
        private readonly LogsPages _pages;
        private readonly List<IDisposable> _captures = new();
        private readonly HashSet<LogMode> _changed = new();

        public LogsFeature(ModContext context, AccessStore access)
        {
            _context = context;
            _access = access;
            context.Config.Register(new HostConfigVariable(name => { if (_parts != null) _parts.Paths.FromLaunchConfig = name; }));
            if (!context.IsServer)
            {
                ClientView(context);
                return;
            }

            _parts = Parts(context);
            _sink = new LogSink(_parts.Book, context);
            _pages = new LogsPages(_parts);
            context.Panel.AddPages(_pages);
            AddCaptures();
            AddWords();
            Subscribe();
            StartRoutines();
        }

        private void StartRoutines()
        {
            _context.Routines.Start(LoadNextFrame(), "Logs load");
            _context.Routines.Start(ResendWhenChanged(), "Logs resend");
            _context.Routines.Start(FlushNow(), "Logs flush");
        }

        private void Subscribe()
        {
            _sink.Logged += OnLogged;
            _context.Round.RoundStarted += OnRoundStarted;
            _parts.Store.Changed += OnRulesChanged;
            _context.Players.IdFreed += _parts.Views.Forget;
        }

        // Other features read the server config by this name too (the Maps tab); false on a client and until logs.cfg is read.
        public bool IsHostConfigKnown => _parts != null && _parts.Store.IsLoaded;

        public string HostConfig => IsHostConfigKnown ? _parts.Paths.ConfigName : string.Empty;

        public void Dispose()
        {
            if (_parts == null) return;

            _sink.Logged -= OnLogged;
            _context.Round.RoundStarted -= OnRoundStarted;
            _parts.Store.Changed -= OnRulesChanged;
            _context.Players.IdFreed -= _parts.Views.Forget;
            foreach (IDisposable capture in _captures) capture.Dispose();
            _parts.Days.Flush();
        }

        private static void ClientView(ModContext context)
        {
            var presenter = new LogsPresenter(context.Panel.Presenter, context.Panel.AskForm);
            context.Panel.AddLayout(LogsData.Layout, (widgets, popup) => new LogsView(widgets, popup, presenter));
        }

        private static LogsParts Parts(ModContext context)
        {
            ModLog log = context.Log.For("Logs");
            var store = new LogStore(AccessFeature.SettingsStore(context, log), log);
            var days = new DayFiles(context.Runtime, log);
            var parts = new LogsParts
            {
                Context = context, Book = new LogBook(), Views = new LogViews(), Store = store, Rules = () => store.Rules, Days = days, DayRows = new DayRows(days),
                Access = new LogsAccess(context.Panel.Access, context.Access, context.Players),
            };
            parts.Files = new LogFiles(context.Runtime, parts.Rules, days);
            parts.Paths = new PathFinder(context.Runtime, store, log);
            return parts;
        }

        private void AddCaptures()
        {
            var horses = new Horses(_context.Feed, _context.Players, _context.Queries);
            _captures.Add(horses);
            _captures.Add(new CombatLog(_sink, _parts, horses.IsMounted));
            _captures.Add(new ServerLog(_sink, _parts));
        }

        private void AddWords()
        {
            var commands = new LogsCommands(_parts, _pages);
            Add("logs [view mode [scope] | set rule value]", commands.Logs);
            Add("chatlog", commands.ChatLog);
            Add("logfiles <output|chat|admin|players|scoreboard|yyyy-MM-dd> [page]", commands.LogFiles);
        }

        private void Add(string usage, Func<int, string[], WordReply> run) => _context.AdminWords.Add(new HandlerWord(usage, run, _context.Replies));

        // The [ServerOnly] part hands over file access from its own OnModLoaded, which may come after this mod's.
        private IEnumerator LoadNextFrame()
        {
            yield return null;
            _parts.Store.Load();
            _parts.Days.Open(_context.Clock.UtcNow, Restore);
            _context.Routines.Start(GiveDefaultsOnce(), "Logs defaults");
            _context.Routines.Start(FindFilesOnce(), "Logs files");
        }

        // Once the rules are read: fill empty game log paths and delete old day files, then bring in the regiment chat the game wrote before this load.
        private IEnumerator FindFilesOnce()
        {
            for (int i = 0; i < DefaultsTries && !_parts.Store.IsLoaded; i++) yield return Routines.Wait(DefaultsWaitSeconds);
            if (!_parts.Store.IsLoaded) yield break;

            _parts.Paths.FillEmpty();
            new DayFileSweep(_context.Runtime, _parts.Days, _context.Log.For("Logs")).Run(_context.Clock.UtcNow, _parts.Rules().Number(LogRules.KeepDays));
            yield return Routines.Wait(DefaultsWaitSeconds);
            ReadRegimentChat();
        }

        // The game writes its chat file at each round's reset, so the round before's regiment chat is read a little after the next one starts.
        private void OnRoundStarted(Xui.Shared.Rounds.RoundInfo round) => _context.Routines.Start(ReadRegimentChatSoon(), "Logs regiment chat");

        private IEnumerator ReadRegimentChatSoon()
        {
            yield return Routines.Wait(ChatFileWaitSeconds);
            ReadRegimentChat();
        }

        private void ReadRegimentChat() => _parts.Files.ReadChat(RegimentChannel, lines =>
        {
            if (_parts.Book.AddFromFile(lines) > 0) _changed.Add(LogMode.Chat);
        });

        // The first run with logs gives the seeded moderator group its Logs grants, once the groups are read too.
        private IEnumerator GiveDefaultsOnce()
        {
            for (int i = 0; i < DefaultsTries && !(_parts.Store.IsLoaded && _access.IsLoaded); i++) yield return Routines.Wait(DefaultsWaitSeconds);
            if (_parts.Store.WasFresh && _access.IsLoaded) _access.TryEdit(LogDefaults.TryApply, out _);
        }

        // Live rows go only to viewers looking at that mode of the round now, at most once a second.
        private IEnumerator ResendWhenChanged()
        {
            while (true)
            {
                yield return Routines.Wait(ResendSeconds);
                if (_changed.Count == 0) continue;

                foreach (int viewer in new List<int>(_parts.Views.Viewers))
                {
                    LogView view = _parts.Views.Of(viewer);
                    if (view.Scope.Length == 0 && _changed.Contains(view.Mode)) _context.Panel.Resend(_pages, viewer);
                }
                _changed.Clear();
            }
        }

        // Damage is pruned here too, since a round can run far longer than the minutes it is kept.
        private IEnumerator FlushNow()
        {
            while (true)
            {
                yield return Routines.Wait(FlushSeconds);
                _parts.Days.Flush();
                _parts.Book.PruneHurts(TimeSpan.FromMinutes(_parts.Rules().Number(LogRules.DamageMinutes)), _context.Clock.UtcNow);
                _changed.Add(LogMode.Damage);
            }
        }

        // A map change starts the mod over, so the day's earlier rounds come back from today's file.
        private void Restore(List<LogRow> earlier)
        {
            LogRules rules = _parts.Rules();
            _parts.Book.Restore(earlier);
            _parts.Book.Prune(rules.Number(LogRules.RoundsKept), TimeSpan.FromMinutes(rules.Number(LogRules.DamageMinutes)), _context.Clock.UtcNow);
            OnRulesChanged();
        }

        private void OnLogged(LogRow row)
        {
            _changed.Add(LogBook.ModeOf(row.Kind));
            if (_parts.Rules().Writes(row.Kind)) _parts.Days.Add(row);
        }

        private void OnRulesChanged()
        {
            foreach (LogMode mode in (LogMode[])Enum.GetValues(typeof(LogMode))) _changed.Add(mode);
        }
    }
}
