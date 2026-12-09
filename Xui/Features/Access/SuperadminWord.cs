using System;
using Xui.Shared.Commands;
using Xui.Shared.Game;
using Xui.Shared.Players;

namespace Xui.Features.Access
{
    public sealed class SuperadminWord : IConsoleCommand
    {
        public const string Word = "superadmin";
        private const string Usage = "Usage: rc admin superadmin add <playerId> | file <path to the server's admins file>";
        private const int VerbAndOne = 2;

        private readonly SuperadminList _list;
        private readonly PlayerRegistry _players;
        private readonly Replies _replies;

        public SuperadminWord(SuperadminList list, PlayerRegistry players, Replies replies)
        {
            _list = list;
            _players = players;
            _replies = replies;
        }

        public string Name => Word;

        public bool Validate(string[] parameters, out string errorMessage)
        {
            bool valid = (IsVerb(parameters, "add") && parameters.Length == VerbAndOne && int.TryParse(parameters[1], out _)) || (IsVerb(parameters, "file") && parameters.Length >= VerbAndOne);
            errorMessage = valid ? string.Empty : Usage;
            return valid;
        }

        public bool Execute(int playerId, string[] parameters)
        {
            bool done;
            string reply;
            if (IsVerb(parameters, "file"))
            {
                string path = string.Join(" ", parameters, 1, parameters.Length - 1);
                done = _list.TrySetPath(path, out string error);
                reply = done ? $"The admins file is {path}." : error;
            }
            else if (_players.Find(int.Parse(parameters[1])) is Player player) done = _list.TryAdd(playerId, player, out reply);
            else (done, reply) = (false, $"Nobody on the server has player id {parameters[1]}.");

            _replies.Send(playerId, reply);
            return done;
        }

        private static bool IsVerb(string[] parameters, string verb) => parameters.Length > 0 && parameters[0].Equals(verb, StringComparison.OrdinalIgnoreCase);
    }
}
