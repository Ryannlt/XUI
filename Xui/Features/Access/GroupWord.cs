using System;
using System.Text;
using Xui.Shared.Access;
using Xui.Shared.Commands;
using Xui.Shared.Game;

namespace Xui.Features.Access
{
    public sealed class GroupWord : IConsoleCommand
    {
        public const string Word = "group";
        private const int NameAndVerb = 2;
        private const int MostCreateArgs = 2;
        private const int SetArgs = 2;
        private const int MinRestrictArgs = 2;
        private const string Usage = "Usage: rc admin group list | rc admin group <name> <create [parent] [immunity]|set <parent> <immunity>|rename <new>|delete|grant <access>|revoke <access>|restrict <access> <self [on|off]|max <option> <number|none>|only <option> <values>|except <option> <values>|all <option>>>";
        private const string List = "list";
        private const int DefaultImmunity = 10;

        private readonly AccessStore _store;
        private readonly GrantCatalog _grants;
        private readonly Replies _replies;

        public GroupWord(AccessStore store, GrantCatalog grants, Replies replies)
        {
            _store = store;
            _grants = grants;
            _replies = replies;
        }

        public string Name => Word;

        public bool Validate(string[] parameters, out string errorMessage)
        {
            bool valid = IsList(parameters) || (parameters.Length >= NameAndVerb && HasRightCount(parameters[1].ToLowerInvariant(), parameters.Length - NameAndVerb));
            errorMessage = valid ? string.Empty : Usage;
            return valid;
        }

        public bool Execute(int playerId, string[] parameters)
        {
            if (IsList(parameters))
            {
                _replies.Send(playerId, Describe(_store.Book));
                return true;
            }

            string name = parameters[0];
            bool done = _store.TryEdit(EditFor(name, parameters[1].ToLowerInvariant(), parameters[NameAndVerb..]), out string error);
            _replies.Send(playerId, done ? $"Saved group {name}." : error);
            return done;
        }

        private BookEdit EditFor(string name, string verb, string[] args) => verb switch
        {
            "create" => (AccessBook book, out string error) => book.TryCreate(name, ArgOr(args, 0, AccessBook.UserGroup), ImmunityOr(args, 1, DefaultImmunity), out error),
            "set" => (AccessBook book, out string error) => book.TrySet(name, args[0], ImmunityOr(args, 1, -1), out error),
            "rename" => (AccessBook book, out string error) => book.TryRename(name, args[0], out error),
            "delete" => (AccessBook book, out string error) => book.TryDelete(name, out error),
            "grant" => (AccessBook book, out string error) => _grants.IsGrant(args[0], out error) && book.TryGrant(name, args[0], out error),
            "restrict" => (AccessBook book, out string error) => book.TryRestrict(name, args[0], args[1..], out error),
            _ => (AccessBook book, out string error) => book.TryRevoke(name, args[0], out error),
        };

        private static bool HasRightCount(string verb, int args) => verb switch
        {
            "create" => args <= MostCreateArgs,
            "set" => args == SetArgs,
            "rename" or "grant" or "revoke" => args == 1,
            "restrict" => args >= MinRestrictArgs,
            "delete" => args == 0,
            _ => false,
        };

        private static bool IsList(string[] parameters) => parameters.Length == 1 && parameters[0].Equals(List, StringComparison.OrdinalIgnoreCase);

        private static string ArgOr(string[] args, int index, string fallback) => args.Length > index ? args[index] : fallback;

        // A word that isn't a number gives -1, which the book refuses.
        private static int ImmunityOr(string[] args, int index, int fallback)
        {
            if (args.Length <= index) return fallback;
            return int.TryParse(args[index], out int value) ? value : -1;
        }

        private static string Describe(AccessBook book)
        {
            if (book.Groups.Count == 0) return "No groups. Only admins can use XUI.";

            var text = new StringBuilder();
            foreach (AccessGroup group in book.Groups)
            {
                if (text.Length > 0) text.Append(" | ");
                text.Append($"{group.Name} ({group.Parent}, {group.Immunity}): {(group.Grants.Count > 0 ? string.Join(", ", group.Grants) : "nothing")}");
            }
            return text.ToString();
        }
    }
}
