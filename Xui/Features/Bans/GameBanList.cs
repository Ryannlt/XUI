using System;
using System.Collections.Generic;
using Xui.Shared.Game;
using Xui.Shared.Logging;
using Xui.Shared.Runtime;
using Xui.Shared.Storage;

namespace Xui.Features.Bans
{
    // Its path is only on the server's command line (-bannedPlayersFilePath), so the rules hold it once a superadmin sets it.
    public sealed class GameBanList
    {
        private const string Backup = ".bak";
        private const string Reload = "fileReloader bannedPlayers";

        private readonly IRuntime _runtime;
        private readonly GameConsole _console;
        private readonly Func<string> _path;
        private readonly ModLog _log;

        public GameBanList(ModContext context, Func<string> path, ModLog log)
        {
            _runtime = context.Runtime;
            _console = context.Console;
            _path = path;
            _log = log;
        }

        public event Action Read;

        public List<GameBan> Lines { get; private set; } = new();

        public bool IsKnown => Files != null && FullPath.Length > 0;

        private IServerFiles Files => _runtime.ServerFiles;

        private string FullPath
        {
            get
            {
                string path = (_path() ?? string.Empty).Replace('\\', '/');
                if (path.Length == 0 || Files == null) return path;

                return path.StartsWith("/", StringComparison.Ordinal) || path.Contains(":") ? path : $"{Files.Folder}/{path}";
            }
        }

        public void Refresh()
        {
            if (!IsKnown)
            {
                Lines = new List<GameBan>();
                Read?.Invoke();
                return;
            }
            Files.Read(FullPath, text =>
            {
                Lines = GameBanText.Read(text);
                Read?.Invoke();
            });
        }

        public void Add(SanctionTarget target, Action<string> done) => Change(text => GameBanText.With(text, target), done);

        public void Remove(SanctionTarget target, Action<string> done)
        {
            string[] ids = target.SteamId == 0 ? new[] { target.BackendId } : new[] { target.BackendId, target.SteamId.ToString() };
            Change(text => GameBanText.Without(text, ids), done);
        }

        // done gets an empty text once written, else what went wrong.
        // A missing file is made, but one that is there and can't be read is left alone, or the write would empty it.
        private void Change(Func<string, string> edit, Action<string> done)
        {
            if (!IsKnown)
            {
                done("XUI doesn't know where the game's ban list is. Set it in the Bans tab's Rules, the path the server was started with.");
                return;
            }
            Files.Read(FullPath, text =>
            {
                if (Files.IsUnreadable(FullPath)) done($"Could not read {FullPath}, so it was left as it is.");
                else Write(text ?? string.Empty, edit(text ?? string.Empty), done);
            });
        }

        private void Write(string old, string text, Action<string> done)
        {
            if (text == old)
            {
                done(string.Empty);
                return;
            }
            if (old.Length > 0) Files.Write(FullPath + Backup, old, out _);
            if (!Files.Write(FullPath, text, out string error))
            {
                _log.Warning($"Could not write the game's ban list {FullPath}: {error}");
                done($"Could not write {FullPath}: {error}");
                return;
            }
            _console.Execute(Reload);
            Lines = GameBanText.Read(text);
            Read?.Invoke();
            done(string.Empty);
        }
    }
}
