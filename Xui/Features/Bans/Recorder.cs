using System;
using Xui.Shared.Game;
using Xui.Shared.Players;

namespace Xui.Features.Bans
{
    // Writes the record: XUI's own sanctions, every admin action the game reports (rc, the P menu, mods), and teleports run from the panel.
    // The game also reports the kicks and mutes XUI runs for its own sanctions, so those are kept quiet while XUI runs them.
    public sealed class Recorder
    {
        public const string ServerName = "Server";
        private const string Teleport = "teleport";
        private const string Me = "me";
        private const int TeleportWords = 3;
        private const int MovedWord = 1;
        private const int ToWord = 2;

        private readonly BanStore _store;
        private readonly BanAccess _access;
        private readonly PlayerRegistry _players;
        private readonly IClock _clock;
        private bool _quiet;

        public Recorder(BansParts parts)
        {
            _store = parts.Store;
            _access = parts.Rights;
            _players = parts.Context.Players;
            _clock = parts.Context.Clock;
        }

        // Fills in when and who from the actor.
        public void Add(int actorId, RecordEntry entry)
        {
            SanctionIssuer actor = _access.IssuerOf(actorId);
            entry.At = _clock.UtcNow;
            entry.Actor = actorId < 0 ? ServerName : actor.Name;
            entry.ActorGroup = actorId < 0 ? ServerName.ToLowerInvariant() : actor.Group;
            _store.Record.Add(entry);
            _store.SaveRecord();
        }

        // The game's own report of an admin action, by its ServerAdminAction name.
        public void OnAdminPlayerAction(int victimId, int adminId, string action, string reason)
        {
            if (_quiet || _players.Find(victimId) is not Player victim) return;

            (string label, RecordCategory category) = AdminActionNames.Of(action);
            Add(adminId, RecordEntry.Of(label, category, TargetOf(victim)).WithDetail(reason));
        }

        // A vanilla teleport the panel ran and the game carried out; teleporting oneself is left out.
        public void OnPanelRun(int actorId, string command)
        {
            string[] words = command.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length != TeleportWords || !string.Equals(words[0], Teleport, StringComparison.OrdinalIgnoreCase)) return;

            bool bring = words[ToWord] == Me;
            int moved = bring ? IdOf(words[MovedWord]) : IdOf(words[ToWord]);
            if (moved >= 0 && moved != actorId && _players.Find(moved) is Player player) Add(actorId, RecordEntry.Of(bring ? "Bring" : "Go to", RecordCategory.Teleport, TargetOf(player)));
        }

        public void Quietly(Action run)
        {
            _quiet = true;
            try
            {
                run();
            }
            finally
            {
                _quiet = false;
            }
        }

        public static SanctionTarget TargetOf(Player player) => new() { BackendId = player.BackendId, SteamId = player.SteamId, Name = player.Name };

        private static int IdOf(string word) => int.TryParse(word, out int id) ? id : -1;
    }
}
