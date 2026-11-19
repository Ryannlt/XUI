using Xui.Shared.Commands;

namespace Xui.Features.Panel
{
    // rc admin menu: the quiet rc the panel runs when the server doesn't know this player is an admin.
    // Its arrival proves the login to every mod at once, since any rc is proof, and it pushes XUI's pages back.
    public sealed class AdminMenuCommand : IConsoleCommand
    {
        public const string Word = "menu";
        private const string Usage = "Usage: rc admin menu";

        private readonly PanelServer _server;

        public AdminMenuCommand(PanelServer server)
        {
            _server = server;
        }

        public string Name => "admin";

        public bool Validate(string[] parameters, out string errorMessage)
        {
            bool valid = parameters.Length == 1 && parameters[0].Equals(Word, System.StringComparison.OrdinalIgnoreCase);
            errorMessage = valid ? string.Empty : Usage;
            return valid;
        }

        public void Execute(int playerId, string[] parameters) => _server.SendPages(playerId);
    }
}
