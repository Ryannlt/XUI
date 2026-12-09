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

        public bool Execute(int playerId, string[] parameters)
        {
            string verb = parameters[0].ToLowerInvariant();
            string[] args = parameters[1..];
            WordReply reply = verb switch
            {
                "list" => WordReply.Done(Describe(_store.Book)),
                "add" => Add(int.Parse(args[0]), args[1]),
                "set" => Save(new AccessMember(args[0], args[1], NameOf(args[0]))),
                _ => Remove(args[0]),
            };
            _replies.Send(playerId, reply.Text);
            return reply.Ran;
        }

        private WordReply Add(int targetId, string group)
        {
            if (_players.Find(targetId) is not Player player) return WordReply.Refused($"Nobody on the server has player id {targetId}.");
            if (_gate.IsSuperadmin(targetId)) return WordReply.Refused($"{player.Name} is a superadmin, which is above every group.");

            return Save(new AccessMember(player.BackendId, group, player.Name));
        }

        private WordReply Save(AccessMember member)
        {
            bool done = _store.TryEdit((AccessBook book, out string error) => book.TrySetMember(member.BackendId, member.Group, member.Name, out error), out string problem);
            return done ? WordReply.Done($"{Named(member.Name, member.BackendId)} is in {member.Group} now.") : WordReply.Refused(problem);
        }

        private WordReply Remove(string backendId)
        {
            string name = NameOf(backendId);
            bool done = _store.TryEdit((AccessBook book, out string error) => book.TryRemoveMember(backendId, out error), out string problem);
            return done ? WordReply.Done($"{Named(name, backendId)} is in no group now.") : WordReply.Refused(problem);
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
