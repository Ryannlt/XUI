using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Xui.Shared.Panel.Kit
{
    // A list of any length that draws only the rows near what is on screen: a few hundred rows are thousands of game objects, which take the game seconds to make.
    // Rows wait in blocks of a known height, so the scroll bar and a kept scroll place are right before a row is drawn.
    public sealed class LongList
    {
        private const int BlockRows = 12;
        private const float Margin = 300f;

        private readonly KitParts _p;
        private readonly ScrollRect _scroll;
        private readonly float _rowHeight;
        private readonly List<Block> _waiting = new();
        private Block _open;
        private bool _isPlaced;

        public LongList(KitParts parts, ScrollRect scroll, float rowHeight)
        {
            _p = parts;
            _scroll = scroll;
            _rowHeight = rowHeight;
        }

        public bool IsGone => _scroll == null;

        // One row of the list's height, drawn into the parent it is given once it comes near.
        public void Add(Action<Transform> draw)
        {
            if (_open == null || _open.Rows.Count == BlockRows)
            {
                _open = new Block(_p.Node(KitNames.Rows, _scroll.content));
                _waiting.Add(_open);
            }
            _open.Rows.Add(draw);
            KitParts.Size(_open.Node, 0f, _open.Rows.Count * _rowHeight);
        }

        // Where to draw what can't wait: a heading, or a row of another height.
        public Transform Now()
        {
            _open = null;
            return _scroll.content;
        }

        public void DrawNear()
        {
            if (_waiting.Count == 0) return;

            Place();
            float shown = _scroll.viewport.rect.height;
            float top = _scroll.content.anchoredPosition.y - Margin;
            float bottom = top + Margin + Margin + (shown > 0f ? shown : Sizes.Window.y);
            for (int i = _waiting.Count - 1; i >= 0; i--)
            {
                Block block = _waiting[i];
                if (block.Top > bottom || block.Bottom < top) continue;

                _waiting.RemoveAt(i);
                _p.Column(block.Node, 0f);
                foreach (Action<Transform> draw in block.Rows) draw(block.Node.transform);
            }
        }

        // The game would lay the list out only at the end of the frame, after its first picture.
        private void Place()
        {
            if (_isPlaced) return;

            _isPlaced = true;
            LayoutRebuilder.ForceRebuildLayoutImmediate(_scroll.content);
        }

        private sealed class Block
        {
            private readonly RectTransform _rect;

            public Block(GameObject node)
            {
                Node = node;
                _rect = (RectTransform)node.transform;
            }

            public GameObject Node { get; }

            public List<Action<Transform>> Rows { get; } = new();

            // Down from the top of the list.
            public float Top => -(_rect.localPosition.y + _rect.rect.yMax);

            public float Bottom => -(_rect.localPosition.y + _rect.rect.yMin);
        }
    }
}
