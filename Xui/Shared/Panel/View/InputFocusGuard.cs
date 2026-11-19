using System;
using UnityEngine;

namespace Xui.Shared.Panel.View
{
    // Rides on the panel root, so Unity's teardown releases the flag when a disconnect unloads the scene with no callback to the mod.
    public sealed class InputFocusGuard : MonoBehaviour
    {
        public InputFocus Focus;

        private void OnDestroy()
        {
            try
            {
                Focus?.Release();
            }
            catch (Exception)
            {
                // Teardown order isn't ours; the console may already be gone.
            }
        }
    }
}
