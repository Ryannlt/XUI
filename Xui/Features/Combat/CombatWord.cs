using System;
using Xui.Shared.Commands;
using Xui.Shared.Game;

namespace Xui.Features.Combat
{
    public sealed class CombatWord : ISelfCheckedCommand
    {
        private readonly Func<int, string, string[], WordReply> _run;
        private readonly Replies _replies;

        public CombatWord(string word, Func<int, string, string[], WordReply> run, Replies replies)
        {
            Name = word;
            _run = run;
            _replies = replies;
        }

        public string Name { get; }

        public bool Validate(string[] parameters, out string errorMessage)
        {
            errorMessage = CombatOrders.Parse(Name, parameters).Error;
            return errorMessage.Length == 0;
        }

        // Strikes asks CoreAccess before every order.
        public bool ChecksAccess(string[] parameters) => true;

        public bool Execute(int playerId, string[] parameters)
        {
            WordReply reply = _run(playerId, Name, parameters);
            _replies.Send(playerId, reply.Text);
            return reply.Ran;
        }
    }
}
