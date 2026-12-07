using System;
using System.Collections.Generic;
using Xui.Shared.Logging;
using Xui.Shared.Storage;

namespace Xui.Features.Logs
{
    // logs.cfg in the XUI folder: the Logs tab's Setup, read once and rewritten after every change.
    public sealed class LogStore
    {
        private readonly ISettingsStore _store;
        private readonly ModLog _log;

        public LogStore(ISettingsStore store, ModLog log)
        {
            _store = store;
            _log = log;
        }

        public event Action Changed;

        public LogRules Rules { get; private set; } = new();

        public bool IsLoaded { get; private set; }

        // There was no logs.cfg yet: the first run with logs.
        public bool WasFresh { get; private set; }

        public void Load() => _store.Prepare(() => _store.Read(LogRules.FileName, OnRead));

        public bool Save()
        {
            bool saved = _store.Write(LogRules.FileName, Rules.Write());
            if (!saved) _log.Warning($"Could not save {LogRules.FileName}.");
            Changed?.Invoke();
            return saved;
        }

        private void OnRead(string text)
        {
            var problems = new List<string>();
            Rules = LogRules.Read(text, problems);
            foreach (string problem in problems) _log.Warning(problem);
            WasFresh = text == null;
            IsLoaded = true;
            if (WasFresh) Save();
            else Changed?.Invoke();
        }
    }
}
