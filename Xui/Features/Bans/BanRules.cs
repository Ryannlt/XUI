using System;
using System.Collections.Generic;

namespace Xui.Features.Bans
{
    public sealed class BanRules
    {
        private const int DefaultKickAt = 3;
        private const int DefaultBanAt = 5;
        private const int DefaultWarningDays = 7;

        public static readonly string[] DefaultReasons = { "Teamkilling", "Toxic chat", "Mic spam", "Spawn camping", "Ghosting", "Ignoring event rules", "Cheating", "Other" };

        // How many active warnings kick and how many ban; 0 never does it on its own.
        public int KickAt { get; set; } = DefaultKickAt;

        public int BanAt { get; set; } = DefaultBanAt;

        public TimeSpan LadderBan { get; set; } = TimeSpan.FromDays(1);

        public int WarningDays { get; set; } = DefaultWarningDays;

        // A permanent ban also goes in the game's ban list, so it holds without XUI.
        public bool MirrorPermanent { get; set; } = true;

        public string Appeal { get; set; } = string.Empty;

        // The game's bannedplayers file, whose path is only on the server's command line, so it is set once by hand.
        public string GameList { get; set; } = string.Empty;

        public List<string> Reasons { get; set; } = new(DefaultReasons);

        public TimeSpan WarningLife => TimeSpan.FromDays(WarningDays);
    }
}
