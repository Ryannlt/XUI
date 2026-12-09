using System;
using Xui.Shared.Commands;
using Xui.Shared.Game;

namespace Xui.Features.Players.Moves
{
    // rc admin toregiment <id|me> and rc admin return <id|me>: one player each, the work done by PlayerMoves.
    public sealed class MoveWord : ISelfCheckedCommand
    {
        private readonly Func<int, string, WordReply> _run;
        private readonly Replies _replies;

        public MoveWord(string word, Func<int, string, WordReply> run, Replies replies)
        {
            Name = word;
            _run = run;
            _replies = replies;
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

        public bool Execute(int playerId, string[] parameters)
        {
            WordReply reply = _run(playerId, parameters[0]);
            _replies.Send(playerId, reply.Text);
            return reply.Ran;
        }
    }
}
