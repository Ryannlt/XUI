using System;
using System.Collections.Generic;
using Xui.Features.Access;
using Xui.Shared.Logging;
using Xui.Shared.Storage;

namespace Xui.Features.Bans
{
    public sealed class BanStore : IFirstRun
    {
        private const string Backup = ".bak";

        private readonly ISettingsStore _store;
        private readonly ModLog _log;
        private string _lastBans;

        public BanStore(ISettingsStore store, ModLog log)
        {
            _store = store;
            _log = log;
        }

        public event Action Changed;

        public bool IsLoaded { get; private set; }

        // There was no bans.cfg yet: the first run with bans.
        public bool WasFresh { get; private set; }

        // Why nothing may be saved, empty when it may.
        public string Problem { get; private set; } = string.Empty;

        public BanBook Book { get; private set; } = new();

        public RecordLog Record { get; private set; } = new();

        public void Load(DateTime now) => _store.Prepare(() => _store.Read(BanText.FileName, bans => _store.Read(RecordLog.FileName, record => OnRead(bans, record, now))));

        public bool SaveBans()
        {
            string text = BanText.Write(Book);
            if (_lastBans != null && _lastBans != text) _store.Write(BanText.FileName + Backup, _lastBans);
            bool saved = _store.Write(BanText.FileName, text);
            if (saved) _lastBans = text;
            else _log.Warning($"Could not save {BanText.FileName}.");
            Changed?.Invoke();
            return saved;
        }

        public void SaveRecord()
        {
            if (!_store.Write(RecordLog.FileName, Record.Write())) _log.Warning($"Could not save {RecordLog.FileName}.");
        }

        // Logged as well, since nobody may look at the tab; empty when the file is fine.
        private string ProblemWith(string file)
        {
            if (!_store.IsUnreadable(file)) return string.Empty;

            _log.Warning(UnreadableCfg.Refusal(file));
            return UnreadableCfg.Refusal(file);
        }

        private void OnRead(string bans, string record, DateTime now)
        {
            var problems = new List<string>();
            Book = BanText.Read(bans, problems);
            foreach (string problem in problems) _log.Warning(problem);
            Record = RecordLog.Read(record);
            _lastBans = bans;
            Problem = ProblemWith(BanText.FileName);
            ProblemWith(RecordLog.FileName);
            WasFresh = bans == null && Problem.Length == 0;
            IsLoaded = true;
            _log.Info($"Bans loaded: {Book.Sanctions.Count} bans, mutes and warnings, {Record.Entries.Count} record lines.");
            bool pruned = Book.Prune(now) | Record.Prune(now);
            if (WasFresh || pruned) SaveBans();
            else Changed?.Invoke();
            if (pruned) SaveRecord();
        }
    }
}
