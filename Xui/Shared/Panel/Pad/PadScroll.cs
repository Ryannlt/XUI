using UnityEngine;
using UnityEngine.UI;

namespace Xui.Shared.Panel.Pad
{
    // Scrolls the selection's column: to keep it in view as the d-pad moves, and by the right stick.
    public sealed class PadScroll
    {
        private const float Thirds = 3f;
        private const float StickSpeed = 900f;
        private const float StickDeadZone = 0.3f;

        private readonly PadScope _scope;

        public PadScroll(PadScope scope)
        {
            _scope = scope;
        }

        // Keeps the selection in the middle third of its column, so the rows around it show too (Ryan, 2026-12-07); once per move, so the right stick can still scroll away.
        public void KeepInMiddle(Selectable selected)
        {
            ScrollRect scroll = selected != null ? selected.GetComponentInParent<ScrollRect>() : null;
            if (scroll == null || scroll.viewport == null) return;

            NavBox item = _scope.BoxOf(selected);
            NavBox view = _scope.BoxOf(scroll.viewport);
            float third = (view.YMax - view.YMin) / Thirds;
            float shift = item.CenterY > view.YMax - third ? item.CenterY - (view.YMax - third) : item.CenterY < view.YMin + third ? item.CenterY - (view.YMin + third) : 0f;
            if (shift == 0f) return;
            float room = Mathf.Max(0f, scroll.content.rect.height - scroll.viewport.rect.height);
            Vector2 position = scroll.content.anchoredPosition;
            position.y = Mathf.Clamp(position.y - shift / scroll.viewport.lossyScale.y, 0f, room);
            scroll.content.anchoredPosition = position;
        }

        // The right stick scrolls the column the selection is in, without moving the selection.
        public void ByStick(Selectable selected, float axis)
        {
            ScrollRect scroll = selected != null ? selected.GetComponentInParent<ScrollRect>() : null;
            if (scroll == null || Mathf.Abs(axis) < StickDeadZone) return;

            float room = scroll.content.rect.height - scroll.viewport.rect.height;
            if (room <= 0f) return;
            scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition + axis * StickSpeed * Time.unscaledDeltaTime / room);
        }
    }
}
