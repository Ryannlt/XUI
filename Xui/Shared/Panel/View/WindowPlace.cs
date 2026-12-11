using UnityEngine;
using Xui.Shared.Panel.Kit;

namespace Xui.Shared.Panel.View
{
    // Where this player keeps the window: local to their machine, so PlayerPrefs (mod-storage-rule).
    // The window is clamped inside the screen on every move and restore, so a changed resolution never strands it off screen.
    public sealed class WindowPlace
    {
        private const float Half = 0.5f;
        private const float Edge = 24f;

        private readonly string _x;
        private readonly string _y;

        public WindowPlace(string prefix)
        {
            _x = $"{prefix}.Panel.X";
            _y = $"{prefix}.Panel.Y";
        }

        public void Restore(RectTransform window)
        {
            window.anchoredPosition = new Vector2(PlayerPrefs.GetFloat(_x, 0f), PlayerPrefs.GetFloat(_y, 0f));
        }

        public void Move(RectTransform window, RectTransform screen, Vector2 delta)
        {
            Vector2 room = (screen.rect.size - window.rect.size) * Half;
            Vector2 next = window.anchoredPosition + delta;
            window.anchoredPosition = new Vector2(Mathf.Clamp(next.x, -room.x, room.x), Mathf.Clamp(next.y, -room.y, room.y));
        }

        // One of nine spots in reading order, an Edge in from the screen's sides, then kept like a dragged spot.
        public void PlaceAt(RectTransform window, RectTransform screen, int spot)
        {
            Vector2 room = (screen.rect.size - window.rect.size) * Half - new Vector2(Edge, Edge);
            int column = spot % Pickers.SpotColumns, row = spot / Pickers.SpotColumns;
            window.anchoredPosition = new Vector2((column - 1) * Mathf.Max(0f, room.x), (1 - row) * Mathf.Max(0f, room.y));
            Save(window);
        }

        public void Save(RectTransform window)
        {
            PlayerPrefs.SetFloat(_x, window.anchoredPosition.x);
            PlayerPrefs.SetFloat(_y, window.anchoredPosition.y);
            PlayerPrefs.Save();
        }
    }
}
