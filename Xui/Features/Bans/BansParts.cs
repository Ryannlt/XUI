namespace Xui.Features.Bans
{
    // What the Bans feature's server classes share, built once by BansFeature.
    public sealed class BansParts
    {
        public ModContext Context { get; set; }

        public BanStore Store { get; set; }

        public BanAccess Rights { get; set; }

        public GameBanList GameList { get; set; }

        public RecentPlayers Recent { get; set; }

        public Recorder Recorder { get; set; }
    }
}
