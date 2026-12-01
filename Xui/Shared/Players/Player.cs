using Holdfast.Modding;

namespace Xui.Shared.Players
{
    public sealed class Player : PlayerBase
    {
        public Player(int playerId, ulong steamId, string backendId)
            : base(playerId)
        {
            SteamId = steamId;
            BackendId = backendId ?? string.Empty;
        }

        // 0 off Steam, so console players are known by BackendId alone.
        public ulong SteamId { get; }

        // The same on every platform, which is why group membership is kept by it and never by the reused player id.
        public string BackendId { get; }

        // None until the join callback names it.
        public PlayerPlatform Platform { get; private set; }

        public override bool IsBot => false;

        public override bool KeptAcrossRounds => true;

        public void SetPlatform(PlayerPlatform platform) => Platform = platform;

        public override string ToString() => $"player {PlayerId} '{RegimentTag} {Name}'";
    }
}
