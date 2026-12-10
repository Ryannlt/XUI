using Holdfast.Modding;

namespace Xui.Shared.Panel.View
{
    // What the window needs from its owner beyond the presenter: the local console, for the focus switch and the quiet unlock rc, and the game's HUD sprites.
    public interface IPanelHost
    {
        // Null where there is no game, as in the Unity preview; the pad then stays off.
        IClientModQueries Queries { get; }

        // Null on a server and in the Unity preview; icons then fall back to letters and swatches.
        IModHud Hud { get; }

        void RunConsole(string command);

        void Unlock();
    }
}
