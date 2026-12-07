using Xui.Shared.Game;
using Xui.Shared.Logging;
using Xui.Shared.Players;

namespace Xui.Features.Settings
{
    // What the Settings feature's server classes share, built once by SettingsFeature.
    public sealed class SettingsParts
    {
        public SettingsIndex Index { get; set; }

        public SettingsState State { get; set; }

        public SettingsAccess Access { get; set; }

        public GameConsole Console { get; set; }

        public PlayerRegistry Players { get; set; }

        public ModLog Log { get; set; }
    }
}
