using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Xui.Shared.Panel.Kit
{
    // Where each scrolling column of a screen stood, so drawing the same screen again never jumps a list back to the top.
    // A column keeps its place only under the same name on the same screen: a view names a column after what it shows (Options|<pick>) to start it at the top when that changes.
    public sealed class ScrollMemory
    {
        private readonly Dictionary<string, ScrollRect> _live = new();
        private Dictionary<string, float> _kept = new();
        private string _screen = string.Empty;

        // Read before the old columns are destroyed; they are only hidden until the end of the frame, so their scroll is still there.
        public void Begin(string screen)
        {
            _kept = new Dictionary<string, float>();
            if (screen == _screen)
            {
                foreach (KeyValuePair<string, ScrollRect> column in _live)
                {
                    if (column.Value != null) _kept[column.Key] = column.Value.content.anchoredPosition.y;
                }
            }
            _screen = screen;
            _live.Clear();
        }

        public ScrollRect Keep(string name, ScrollRect scroll)
        {
            _live[name] = scroll;
            return scroll;
        }

        // The scroll view clamps a kept place once the new content has its height.
        public void Restore()
        {
            foreach (KeyValuePair<string, float> column in _kept)
            {
                if (_live.TryGetValue(column.Key, out ScrollRect scroll) && scroll != null) scroll.content.anchoredPosition = new Vector2(0f, column.Value);
            }
        }
    }
}
