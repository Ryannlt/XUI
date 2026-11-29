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

        public void Execute(int playerId, string[] parameters)
        {
            if (IsVerb(parameters, "file"))
            {
                string path = string.Join(" ", parameters, 1, parameters.Length - 1);
                _replies.Send(playerId, _list.TrySetPath(path, out string error) ? $"The admins file is {path}." : error);
                return;
            }

            int targetId = int.Parse(parameters[1]);
            if (_players.Find(targetId) is not Player player) _replies.Send(playerId, $"Nobody on the server has player id {targetId}.");
            else
            {
                _list.TryAdd(playerId, player, out string reply);
                _replies.Send(playerId, reply);
            }
        }

        private static bool IsVerb(string[] parameters, string verb) => parameters.Length > 0 && parameters[0].Equals(verb, StringComparison.OrdinalIgnoreCase);
    }
}
