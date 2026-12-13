using Holdfast.Modding;

namespace Xui.Shared.Panel.View
{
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
