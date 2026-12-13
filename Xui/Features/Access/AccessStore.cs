using System;
using System.Collections.Generic;
using Xui.Shared.Access;
using Xui.Shared.Logging;
using Xui.Shared.Storage;

namespace Xui.Features.Access
{
    public delegate bool BookEdit(AccessBook book, out string error);

    public sealed class AccessStore
    {
        // A moderator enforces the rules with nothing that lasts past a day, which BanDefaults and LogDefaults add to.
        // An admin gets every command but the server's log files, which can show positions.
        public const string Seed =
            "group moderator user 50\n" +
            "grant moderator core.serverAdmin.kick\n" +
            "grant moderator core.serverAdmin.slay\n" +
            "grant moderator core.serverAdmin.slap\n" +
            "grant moderator core.serverAdmin.revive\n" +
            "grant moderator core.serverAdmin.chatMute\n" +
            "grant moderator core.serverAdmin.chatUnmute\n" +
            "grant moderator core.serverAdmin.voipMute\n" +
            "grant moderator core.serverAdmin.voipUnmute\n" +
            "grant moderator core.serverAdmin.privateMessage\n" +
            "grant moderator core.broadcast\n" +
            "grant moderator core.admin.toregiment\n" +
            "grant moderator core.admin.return\n" +
            "group admin moderator 80\n" +
            "grant admin core.@Players\n" +
            "grant admin core.@Weapons\n" +
            "grant admin core.@Teleport\n" +
            "grant admin core.@Fun\n" +
            "grant admin core.@Chat\n" +
            "grant admin core.@Round\n" +
            "grant admin core.@World\n" +
            "grant admin core.@Bots\n" +
            "grant admin core.@Ships\n" +
            "grant admin core.@Horses\n" +
            "grant admin core.@Server\n" +
            "grant admin core.@Bans\n" +
            "grant admin core.@Maps\n" +
            "grant admin settings.*\n" +
            "grant admin mds.*\n" +
            "grant admin circle.*\n";

        private const string Backup = ".bak";
        private const string NotLoaded = "The groups are still loading. Try again in a moment.";

        private readonly AccessRules _rules;
        private readonly ISettingsStore _store;
        private readonly ModLog _log;
        private Dictionary<string, string> _lastTexts = new();

        // The first of the cfgs that is there but couldn't be read; null when all is well.
        private string _unreadable;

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
            else if (_unreadable != null) error = UnreadableCfg.Refusal(_unreadable);
            else if (edit(_rules.Book, out error)) return TrySave(out error);

            return false;
        }

        private void OnRead(Dictionary<string, string> texts)
        {
            _unreadable = Array.Find(AccessText.Files, _store.IsUnreadable);
            if (_unreadable != null) _log.Warning(UnreadableCfg.Refusal(_unreadable));
            bool fresh = texts.Count == 0 && _unreadable == null;
            var problems = new List<string>();
            AccessBook book = AccessText.Read(fresh ? Seed : AccessFiles.Joined(texts), problems);
            foreach (string problem in problems) _log.Warning(problem);
            _lastTexts = texts;
            IsLoaded = true;
            _rules.Book = book;
            _log.Info($"Groups loaded: {book.Groups.Count} groups, {book.MemberCount} members{(fresh ? ", from the starting set" : string.Empty)}.");
            if (fresh) TrySave(out _);
        }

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
