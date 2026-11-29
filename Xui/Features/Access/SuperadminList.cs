using Xui.Shared.Access;
using Xui.Shared.Game;
using Xui.Shared.Logging;
using Xui.Shared.Players;
using Xui.Shared.Runtime;
using Xui.Shared.Storage;

namespace Xui.Features.Access
{
    // Adds a player to the server's own admins file, the list behind IsServerAdmin, then has the game read it again.
    // It only ever adds: taking someone off the list means editing the file on the server box.
    public sealed class SuperadminList
    {
        private const string Backup = ".bak";
        private const string Reload = "fileReloader serverAdmins";

        private readonly AccessStore _store;
        private readonly IRuntime _runtime;
        private readonly GameConsole _console;
        private readonly AdminRegistry _admins;
        private readonly Replies _replies;
        private readonly ModLog _log;

        public SuperadminList(AccessStore store, ModContext context)
        {
            _store = store;
            _runtime = context.Runtime;
            _console = context.Console;
            _admins = context.Admins;
            _replies = context.Replies;
            _log = context.Log.For("Access");
        }

        public string Path => _store.Book.AdminsFile;

        // The game takes the file's path on its command line (-serverAdminsFilePath), which a mod can't read, so it is set once by hand.
        public bool TrySetPath(string path, out string error) =>
            _store.TryEdit((AccessBook book, out string problem) =>
            {
                book.AdminsFile = path.Replace('\\', '/');
                problem = string.Empty;
                return true;
            }, out error);

        // The reply comes once the file is read, so the panel shows "Adding" and the result arrives as a message.
        public bool TryAdd(int adminId, Player player, out string reply)
        {
            IServerFiles files = _runtime.ServerFiles;
            reply = Refusal(player, files);
            if (reply.Length > 0) return false;

            files.Read(Path, text => Write(adminId, player, text));
            reply = $"Adding {player.Name} to the admin list.";
            return true;
        }

        private string Refusal(Player player, IServerFiles files)
        {
            if (player.SteamId == 0) return $"{player.Name} plays without Steam, and the admins file holds Steam ids. Put them in a group instead.";
            if (files == null) return "XUI's server part isn't loaded, so it can't reach the admins file.";

            return string.IsNullOrEmpty(Path) ? "XUI doesn't know where the admins file is. Set it once with rc admin superadmin file <path>, the path the server was started with." : string.Empty;
        }

        private void Write(int adminId, Player player, string text)
        {
            IServerFiles files = _runtime.ServerFiles;
            if (text == null) _replies.Send(adminId, $"Could not read {Path}. Check rc admin superadmin file.");
            else if (AdminsFileText.Lists(text, player.SteamId)) Promote(adminId, player, "is on the admin list already");
            else if (!files.Write(Path + Backup, text, out string error) || !files.Write(Path, AdminsFileText.WithAdmin(text, player.SteamId, $"{player.Name}, added from XUI by player {adminId}"), out error)) _replies.Send(adminId, $"Could not write {Path}: {error}");
            else Promote(adminId, player, "is a superadmin now");
        }

        private void Promote(int adminId, Player player, string result)
        {
            _console.Execute(Reload, adminId: adminId);
            _admins.OnAddedToList(player.PlayerId);
            _log.Info($"Player {adminId} added {player} ({player.SteamId}) to the admin list.");
            _replies.Send(adminId, $"{player.Name} {result}.");
        }
    }
}
