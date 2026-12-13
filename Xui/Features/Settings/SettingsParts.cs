using Xui.Shared.Game;
using Xui.Shared.Logging;

namespace Xui.Features.Settings
{
    public sealed class SettingsParts
    {
        public SettingsIndex Index { get; set; }

        public SettingsState State { get; set; }

        public SettingsAccess Access { get; set; }

        public GameConsole Console { get; set; }

        public AdminFeed Feed { get; set; }

        public ModLog Log { get; set; }
    }
}
