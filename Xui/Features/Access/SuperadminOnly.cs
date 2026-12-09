using Xui.Shared.Access;
using Xui.Shared.Commands;
using Xui.Shared.Game;

namespace Xui.Features.Access
{
    // Wraps an rc admin word that changes groups or the admin list, which only a superadmin may do.
    // The router lets any admin through, so an rc login alone would otherwise reach these words.
    public sealed class SuperadminOnly : IConsoleCommand
    {
        private const string Refusal = "Only a superadmin, on the server's admin list, can change groups or add superadmins.";

        private readonly IConsoleCommand _word;
        private readonly AccessGate _gate;
        private readonly Replies _replies;

        public SuperadminOnly(IConsoleCommand word, AccessGate gate, Replies replies)
        {
            _word = word;
            _gate = gate;
            _replies = replies;
        }

        public string Name => _word.Name;

        public bool Validate(string[] parameters, out string errorMessage) => _word.Validate(parameters, out errorMessage);

        public bool Execute(int playerId, string[] parameters)
        {
            if (_gate.IsSuperadmin(playerId)) return _word.Execute(playerId, parameters);

            _replies.Send(playerId, Refusal);
            return false;
        }
    }
}
