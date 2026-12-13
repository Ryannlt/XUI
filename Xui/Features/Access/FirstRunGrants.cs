using System.Collections;
using Xui.Shared.Game;

namespace Xui.Features.Access
{
    // A feature's own file, which says whether this server runs the feature for the first time.
    public interface IFirstRun
    {
        bool IsLoaded { get; }

        bool WasFresh { get; }
    }

    public static class FirstRunGrants
    {
        private const float WaitSeconds = 1f;
        private const int Tries = 30;

        // Both files are read in their own time, so this waits for them, then gives the seeded groups the feature's grants once.
        public static IEnumerator Give(AccessStore access, IFirstRun feature, BookEdit grants)
        {
            for (int i = 0; i < Tries && !(feature.IsLoaded && access.IsLoaded); i++) yield return Routines.Wait(WaitSeconds);
            if (feature.WasFresh && access.IsLoaded) access.TryEdit(grants, out _);
        }
    }
}
