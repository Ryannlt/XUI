namespace Xui.Shared.Panel.Client
{
    public interface IFavorites
    {
        int Count { get; }

        bool Has(string key);

        void Toggle(string key);
    }
}
