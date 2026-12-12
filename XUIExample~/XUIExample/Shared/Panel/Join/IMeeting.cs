using XUIExample.Shared.Panel.Protocol;

namespace XUIExample.Shared.Panel.Join
{
    // Where the servers of XUI and its modules find each other: the server's scene in the game, a stand-in in the unit tests.
    public interface IMeeting
    {
        bool TryFindHost(out uint id);

        void Announce(string entry);

        void Withdraw();

        PlayerRights RightsOf(int playerId);
    }

    public sealed class SceneMeeting : IMeeting
    {
        private readonly Rendezvous _rendezvous = new();

        public bool TryFindHost(out uint id) => _rendezvous.TryFindHost(out id);

        public void Announce(string entry) => _rendezvous.Announce(entry);

        public void Withdraw() => _rendezvous.Withdraw();

        public PlayerRights RightsOf(int playerId) => PlayerRights.OnServer(playerId);
    }
}
