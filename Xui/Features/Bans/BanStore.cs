using System;
using System.Collections.Generic;
using Xui.Shared.Logging;
using Xui.Shared.Storage;

namespace Xui.Features.Bans
{
    // bans.cfg and record.cfg in the XUI folder, read once and rewritten after every change; bans.cfg keeps a .bak of its last text.
    public sealed class BanStore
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

        // After a load or any saved change, so pages and enforcement follow.
        public event Action Changed;

        public bool IsLoaded { get; private set; }

        // There was no bans.cfg yet: the first run with bans.
        public bool WasFresh { get; private set; }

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

        private void OnRead(string bans, string record, DateTime now)
        {
            var problems = new List<string>();
            Book = BanText.Read(bans, problems);
            foreach (string problem in problems) _log.Warning(problem);
            Record = RecordLog.Read(record);
            _lastBans = bans;
            WasFresh = bans == null;
            IsLoaded = true;
            _log.Info($"Bans loaded: {Book.Sanctions.Count} bans, mutes and warnings, {Record.Entries.Count} record lines.");
            bool pruned = Book.Prune(now) | Record.Prune(now);
            if (bans == null || pruned) SaveBans();
            else Changed?.Invoke();
            if (pruned) SaveRecord();
        }
    }
}
