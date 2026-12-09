using System;
using Xui.Shared.Game;

namespace Xui.Shared.Commands
{
    // One rc admin word whose handler checks access itself: checks its word count, then hands the rest to its handler and sends back the reply.
    // The router lets a group member's panel run reach it, so the handler must ask its feature's access rules.
    public sealed class HandlerWord : ISelfCheckedCommand
    {
        private readonly int _minWords;
        private readonly string _usage;
        private readonly Func<int, string[], WordReply> _run;
        private readonly Replies _replies;

        // usage is the word then its options, as "ban <id|ags> <length> <reason>".
        public HandlerWord(string usage, Func<int, string[], WordReply> run, Replies replies)
        {
            int space = usage.IndexOf(' ');
            Name = space < 0 ? usage : usage.Substring(0, space);
            _usage = space < 0 ? string.Empty : usage.Substring(space + 1);
            _minWords = CountRequired(_usage);
            _run = run;
            _replies = replies;
        }

        public string Name { get; }

        public bool ChecksAccess(string[] parameters) => true;

        public bool Validate(string[] parameters, out string errorMessage)
        {
            bool valid = parameters.Length >= _minWords;
            errorMessage = valid ? string.Empty : $"Usage: rc admin {Name} {_usage}";
            return valid;
        }

        public bool Execute(int playerId, string[] parameters)
        {
            WordReply reply = _run(playerId, parameters);
            _replies.Send(playerId, reply.Text);
            return reply.Ran;
        }

        // Words in <angle brackets> are required, up to the first [optional] part; a reason of several words counts once.
        private static int CountRequired(string usage)
        {
            int count = 0;
            foreach (string word in usage.Split(' '))
            {
                if (word.StartsWith("[", StringComparison.Ordinal)) break;
                if (word.StartsWith("<", StringComparison.Ordinal)) count++;
            }
            return count;
        }
    }
}
