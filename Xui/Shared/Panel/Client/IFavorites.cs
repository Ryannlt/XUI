namespace Xui.Shared.Panel.Client
{
    // A player's pinned entries for one tab, kept on their own machine; the presenter only asks and toggles.
    public interface IFavorites
    {
        int Count { get; }

        bool Has(string key);

        void Toggle(string key);
    }
}
