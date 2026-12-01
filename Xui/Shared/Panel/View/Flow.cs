using System;
using UnityEngine;
using UnityEngine.UI;

namespace Xui.Shared.Panel.View
{
    // Lays items left to right and starts a new line when the next would pass the width, since uGUI has no wrapping layout group.
    // Every item is one control tall, so the flow's height follows from its line count.
    public sealed class Flow
    {
        private readonly Widgets _w;
        private readonly float _width;
        private Transform _line;
        private float _used;
        private int _lines;

        public Flow(Widgets widgets, Transform parent, float width)
        {
            _w = widgets;
            _width = width;
            GameObject box = widgets.Node("Flow", parent);
            widgets.Column(box, Sizes.Gap);
            Box = box.transform;
        }

        // Items are made here, then Add moves each onto its line.
        public Transform Box { get; }

        // One control tall unless a compact flow sets less before adding items.
        public float LineHeight { get; set; } = Sizes.Control;

        public float Height => _lines * LineHeight + Math.Max(0, _lines - 1) * Sizes.Gap;

        public void Add(GameObject item)
        {
            float width = LayoutUtility.GetPreferredWidth((RectTransform)item.transform);
            float needed = _line == null ? width : _used + Sizes.Gap + width;
            if (_line == null || needed > _width) NewLine();
            else _used += Sizes.Gap;
            item.transform.SetParent(_line, false);
            _used += width;
        }

        private void NewLine()
        {
            GameObject line = _w.Node("Line", Box);
            _w.Row(line, Sizes.Gap);
            Widgets.Size(line, 0f, LineHeight);
            _line = line.transform;
            _used = 0f;
            _lines++;
        }
    }
}
