using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Xui.Shared.Panel.View
{
    // uGUI calls these outside the game's mod guard, so the body is wrapped (HF0009) and a failure only loses that one event.
    // The wizard wants it on a GameObject in XUI's script scene, where it does nothing; the panel adds its own at runtime. Renaming the class breaks that placed copy.
    // Hovering an option row shows that option's help, as the mockup's right column does.
    public sealed class PointerRelay : MonoBehaviour, IPointerEnterHandler
    {
        public Action Entered;

        // Set only on a row the pad should pick without pressing it, such as a parent that a press would open.
        public Action Landed;

        public void OnPointerEnter(PointerEventData eventData)
        {
            try
            {
                Entered?.Invoke();
            }
            catch (Exception)
            {
                // The help column simply keeps what it showed.
            }
        }
    }
}
