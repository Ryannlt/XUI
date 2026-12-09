using Xui.Shared.Commands;

namespace Xui.Features.Panel
{
    // rc admin menu: the quiet rc the panel runs when the server doesn't know this player is an admin.
    // Its arrival proves the login to every mod at once, since any rc is proof, and it pushes XUI's pages back.
    public sealed class MenuWord : IConsoleCommand
    {
        public const string Word = "menu";
        private const string Usage = "Usage: rc admin menu";

        private readonly PanelServer _server;

        public MenuWord(PanelServer server)
        {
            _server = server;
        }

        public string Name => Word;

        public bool Validate(string[] parameters, out string errorMessage)
        {
            bool valid = parameters.Length == 0;
            errorMessage = valid ? string.Empty : Usage;
            return valid;
        }

        public bool Execute(int playerId, string[] parameters)
        {
            _server.SendPages(playerId);
            return true;
        }
    }
}
