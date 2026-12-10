using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.View;
using Object = UnityEngine.Object;

namespace Xui.Shared.Panel.Pad
{
    // The pad selection outlines the selected control in its own shape (Ryan, 2026-12-07): a slanted button's slant, a pill's pill, a thumb's circle, a box's rounded box.
    // The outline is a child of the control's own graphic, so it moves and scrolls with it and goes when a rebuild takes the control away.
    // It sits just inside the control's edge, since a column's mask clipped an outline drawn outside it (Ryan, 2026-12-07).
    // Only the outline is Gold, never the text in the control; a row's own label beside its only control turns Gold.
    public sealed class PadFrame
    {
        private const float PillRound = 1000f;

        private readonly KitParts _w;
        private readonly List<TextMeshProUGUI> _tinted = new();
        private readonly List<Color> _tintedFrom = new();
        private Selectable _for;
        private GameObject _ring;

        public PadFrame(KitParts parts)
        {
            _w = parts;
        }

        public void Show(Selectable selected)
        {
            if (selected == _for && _ring != null) return;
            Hide();
            if (selected == null) return;

            _for = selected;
            TintRowLabel(selected);
            Graphic shape = selected.targetGraphic != null ? selected.targetGraphic : selected.GetComponent<Graphic>();
            _ring = shape is SlantedGraphic slanted ? Ring(slanted.transform, outline => { outline.Lean = slanted.Lean; outline.Radius = slanted.Radius; }) : RoundRing(shape, selected.transform);
        }

        public void Hide()
        {
            Untint();
            if (_ring != null) Object.Destroy(_ring);
            _ring = null;
            _for = null;
        }

        // A pill or rounded box gets its ring as geometry too: a stretched one-pixel sprite landed on half pixels and lost its top edge (Ryan, 2026-12-10).
        // The ring rounds the same corners as the control's own sprite, so a box rounded only at the bottom gets square top corners.
        private GameObject RoundRing(Graphic shape, Transform fallback)
        {
            Sprite sprite = shape is Image image ? image.sprite : null;
            float radius = sprite == _w.Shapes.Pill ? PillRound : Sizes.Corner - Sizes.Ring;
            Corners corners = _w.Shapes.CornersOf(sprite);
            return Ring(shape != null ? shape.transform : fallback, outline => { outline.Radius = radius; outline.Boxed = true; outline.Rounded = corners; });
        }

        private GameObject Ring(Transform parent, System.Action<SlantedGraphic> shaped)
        {
            GameObject ring = Node(parent);
            ring.AddComponent<CanvasRenderer>();
            var outline = ring.AddComponent<SlantedGraphic>();
            shaped(outline);
            outline.Ring = Sizes.Ring;
            outline.color = Palette.Gold;
            outline.raycastTarget = false;
            return ring;
        }

        private GameObject Node(Transform parent)
        {
            GameObject ring = _w.Overlay("PadRing", parent);
            ring.transform.SetAsLastSibling();
            return ring;
        }

        private void TintRowLabel(Selectable selected)
        {
            Transform row = RowOf(selected.transform);
            if (row == null) return;
            foreach (TextMeshProUGUI text in row.GetComponentsInChildren<TextMeshProUGUI>(false))
            {
                if (text.transform.IsChildOf(selected.transform)) continue;
                _tinted.Add(text);
                _tintedFrom.Add(text.color);
                text.color = Palette.Gold;
            }
        }

        // The widest row around a control that still holds no other control: an option's label sits a level or two above its slider or switch.
        private static Transform RowOf(Transform control)
        {
            Transform row = null;
            for (Transform at = control.parent; at != null && at.GetComponent<HorizontalLayoutGroup>() != null; at = at.parent)
            {
                if (at.GetComponentsInChildren<Selectable>(false).Length != 1) break;
                row = at;
            }
            return row;
        }

        private void Untint()
        {
            for (int i = 0; i < _tinted.Count; i++)
                if (_tinted[i] != null) _tinted[i].color = _tintedFrom[i];
            _tinted.Clear();
            _tintedFrom.Clear();
        }
    }
}
