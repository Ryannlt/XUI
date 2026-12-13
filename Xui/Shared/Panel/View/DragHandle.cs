using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Xui.Shared.Panel.View
{
    // uGUI calls these outside the game's mod guard, so the body is wrapped (HF0009) and a failure only loses that one event.
    // HBox's Script Wizard wants it on a GameObject in XUI's script scene, where it does nothing; the panel adds its own at runtime.
    // Renaming the class breaks that placed copy.
    public sealed class DragHandle : MonoBehaviour, IDragHandler, IEndDragHandler
    {
        public Action<Vector2> Dragged;
        public Action Released;

        public void OnDrag(PointerEventData eventData)
        {
            try
            {
                Dragged?.Invoke(eventData.delta);
            }
            catch (Exception)
            {
                // The window stays where it was.
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            try
            {
                Released?.Invoke();
            }
            catch (Exception)
            {
                // The position just isn't saved this time.
            }
        }
    }
}
