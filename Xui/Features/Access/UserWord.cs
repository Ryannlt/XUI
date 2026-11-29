using System.Text;
using Xui.Shared.Access;
using Xui.Shared.Commands;
using Xui.Shared.Game;
using Xui.Shared.Players;

namespace Xui.Features.Access
{
    // Members are kept by backend id, so add takes a player on the server now and the rest work for anyone, here or not.
    public sealed class UserWord : IConsoleCommand
    {
        public const string Word = "user";
        private const string Usage = "Usage: rc admin user list | add <playerId> <group> | set <backendId> <group> | remove <backendId>";
        private const int VerbAndOne = 2;
        private const int VerbAndTwo = 3;

        private readonly AccessStore _store;
        private readonly AccessGate _gate;
        private readonly PlayerRegistry _players;
        private readonly Replies _replies;

        public UserWord(AccessStore store, ModContext context)
        {
            _store = store;
            _gate = context.Access;
            _players = context.Players;
            _replies = context.Replies;
        }

        public string Name => Word;

        public bool Validate(string[] parameters, out string errorMessage)
        {
            string verb = parameters.Length > 0 ? parameters[0].ToLowerInvariant() : string.Empty;
            bool valid = verb switch
            {
                "list" => parameters.Length == 1,
                "add" => parameters.Length == VerbAndTwo && int.TryParse(parameters[1], out _),
                "set" => parameters.Length == VerbAndTwo,
                "remove" => parameters.Length == VerbAndOne,
                _ => false,
            };
            errorMessage = valid ? string.Empty : Usage;
            return valid;
        }

        public void Execute(int playerId, string[] parameters)
        {
            string verb = parameters[0].ToLowerInvariant();
            string[] args = parameters[1..];
            if (verb == "list") _replies.Send(playerId, Describe(_store.Book));
            else if (verb == "add") Add(playerId, int.Parse(args[0]), args[1]);
            else if (verb == "set") Save(playerId, new AccessMember(args[0], args[1], NameOf(args[0])));
            else Remove(playerId, args[0]);
        }

        private void Add(int playerId, int targetId, string group)
        {
            if (_players.Find(targetId) is not Player player) _replies.Send(playerId, $"Nobody on the server has player id {targetId}.");
            else if (_gate.IsSuperadmin(targetId)) _replies.Send(playerId, $"{player.Name} is a superadmin, which is above every group.");
            else Save(playerId, new AccessMember(player.BackendId, group, player.Name));
        }

        private void Save(int playerId, AccessMember member)
        {
            bool done = _store.TryEdit((AccessBook book, out string error) => book.TrySetMember(member.BackendId, member.Group, member.Name, out error), out string problem);
            _replies.Send(playerId, done ? $"{Named(member.Name, member.BackendId)} is in {member.Group} now." : problem);
        }

        private void Remove(int playerId, string backendId)
        {
            string name = NameOf(backendId);
            bool done = _store.TryEdit((AccessBook book, out string error) => book.TryRemoveMember(backendId, out error), out string problem);
            _replies.Send(playerId, done ? $"{Named(name, backendId)} is in no group now." : problem);
        }

        // A player on the server now gives the cfg their current name.
        private string NameOf(string backendId)
        {
            foreach (IPlayer player in _players.All)
            {
                if (player is Player human && human.BackendId == backendId) return human.Name;
            }
            return _store.Book.MemberOf(backendId)?.Name ?? string.Empty;
        }

        private static string Named(string name, string backendId) => string.IsNullOrEmpty(name) ? backendId : name;

        private static string Describe(AccessBook book)
        {
            if (book.MemberCount == 0) return "Nobody is in a group.";

            var text = new StringBuilder();
            foreach (AccessMember member in book.Members)
            {
                if (text.Length > 0) text.Append(" | ");
                text.Append($"{Named(member.Name, member.BackendId)} ({member.BackendId}): {member.Group}");
            }
            return text.ToString();
        }
    }
}
