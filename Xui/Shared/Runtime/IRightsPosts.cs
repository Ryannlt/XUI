namespace Xui.Shared.Runtime
{
    // Where each ranked player's rights entry sits for the modules' servers to read: the server's scene, or a dictionary in the unit tests.
    public interface IRightsPosts
    {
        void Put(int playerId, string entry);

        void Remove(int playerId);

        void Clear();
    }
}
