using System;
using Xui.Shared.Commands;

namespace Xui.Features.Players.Moves
{
    // rc admin toregiment <id|me> and rc admin return <id|me>: one player each, the work done by PlayerMoves.
    public sealed class MoveWord : ISelfCheckedCommand
    {
        private readonly Action<int, string> _run;

        public MoveWord(string word, Action<int, string> run)
        {
            Name = word;
            _run = run;
        }

        public string Name { get; }

        public bool Validate(string[] parameters, out string errorMessage)
        {
            bool valid = parameters.Length == 1;
            errorMessage = valid ? string.Empty : $"Usage: rc admin {Name} <player id|me>";
            return valid;
        }

        // PlayerMoves asks CoreAccess before every move.
        public bool ChecksAccess(string[] parameters) => true;

        public void Execute(int playerId, string[] parameters) => _run(playerId, parameters[0]);
    }
}
