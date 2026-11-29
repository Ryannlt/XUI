using System;
using System.Collections.Generic;
using Xui.Shared.Access;
using Xui.Shared.Logging;
using Xui.Shared.Storage;

namespace Xui.Features.Access
{
    public delegate bool BookEdit(AccessBook book, out string error);

    // Loads the groups once, and writes the whole cfg after every change, the old text kept as a .bak first.
    public sealed class AccessStore
    {
        public const string Seed =
            "group moderator user 50\n" +
            "grant moderator core.serverAdmin.kick\n" +
            "grant moderator core.serverAdmin.slay\n" +
            "grant moderator core.serverAdmin.chatMute\n" +
            "grant moderator core.serverAdmin.chatUnmute\n" +
            "grant moderator core.serverAdmin.voipMute\n" +
            "grant moderator core.serverAdmin.voipUnmute\n" +
            "grant moderator core.serverAdmin.privateMessage\n" +
            "grant moderator core.broadcast\n" +
            "group admin moderator 80\n" +
            "grant admin core.@Players\n" +
            "grant admin core.@Chat\n" +
            "grant admin core.@Round\n" +
            "grant admin core.@Maps\n" +
            "grant admin mds.*\n";

        private const string Backup = ".bak";
        private const string NotLoaded = "The groups are still loading. Try again in a moment.";

        private readonly AccessRules _rules;
        private readonly ISettingsStore _store;
        private readonly ModLog _log;
        private Dictionary<string, string> _lastTexts = new();

        public AccessStore(AccessRules rules, ISettingsStore store, ModLog log)
        {
            _rules = rules;
            _store = store;
            _log = log;
        }

        // After every saved change, so modules reading the same cfg know to read it again.
        public event Action Saved;

        public bool IsLoaded { get; private set; }

        public AccessBook Book => _rules.Book;

        // Until the cfgs are read, the book is empty, so only superadmins can do anything.
        public void Load() => _store.Prepare(() => AccessFiles.ReadAll(_store, OnRead));

        public bool TryEdit(BookEdit edit, out string error)
        {
            if (!IsLoaded) error = NotLoaded;
            else if (edit(_rules.Book, out error)) return TrySave(out error);

            return false;
        }

        private void OnRead(Dictionary<string, string> texts)
        {
            bool fresh = texts.Count == 0;
            var problems = new List<string>();
            AccessBook book = AccessText.Read(fresh ? Seed : AccessFiles.Joined(texts), problems);
            foreach (string problem in problems) _log.Warning(problem);
            _lastTexts = texts;
            IsLoaded = true;
            _rules.Book = book;
            _log.Info($"Groups loaded: {book.Groups.Count} groups, {book.MemberCount} members{(fresh ? ", from the starting set" : string.Empty)}.");
            if (fresh) TrySave(out _);
        }

        // Only a file whose text changed is written, its old text kept as a .bak first.
        private bool TrySave(out string error)
        {
            error = string.Empty;
            foreach ((string name, string text) in AccessText.Write(_rules.Book))
            {
                if (_lastTexts.TryGetValue(name, out string old) && old == text) continue;
                if (old != null) _store.Write(name + Backup, old);
                if (!_store.Write(name, text)) error = $"Could not save {name}.";
                else _lastTexts[name] = text;
            }
            if (error.Length > 0) return false;

            Saved?.Invoke();
            _rules.NotifyChanged();
            return true;
        }
    }
}
