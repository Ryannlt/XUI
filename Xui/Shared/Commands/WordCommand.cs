using System;
using System.Collections.Generic;

namespace Xui.Shared.Commands
{
    // One rc command whose first parameter picks a word that features add on their own, as rc admin menu and rc admin group do.
    public sealed class WordCommand : ISelfCheckedCommand
    {
        private readonly Dictionary<string, IConsoleCommand> _words = new(StringComparer.OrdinalIgnoreCase);

        public WordCommand(string name)
        {
            Name = name;
        }

        public string Name { get; }

        public void Add(IConsoleCommand word) => _words[word.Name] = word;

        public bool Validate(string[] parameters, out string errorMessage)
        {
            if (parameters.Length > 0 && _words.TryGetValue(parameters[0], out IConsoleCommand word)) return word.Validate(parameters[1..], out errorMessage);

            errorMessage = $"Usage: rc {Name} <{string.Join("|", _words.Keys)}> ...";
            return false;
        }

        public bool ChecksAccess(string[] parameters) =>
            parameters.Length > 0 && _words.TryGetValue(parameters[0], out IConsoleCommand word) && word is ISelfCheckedCommand self && self.ChecksAccess(parameters[1..]);

        public bool Execute(int playerId, string[] parameters) => _words[parameters[0]].Execute(playerId, parameters[1..]);
    }
}
