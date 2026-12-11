using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.Kit
{
    // A dropdown's list on the window's overlay layer, since a column's mask would clip it.
    // As in the mockup: Rail with a Dim border, each choice its label and a wrapped description, the current one in Accent, scrolling past 380.
    public sealed class Popup
    {
        private const float MaxHeight = 380f;
        private const float ItemPadX = 12f;
        private const float ItemPadY = 6f;
        private const float ListPad = 4f;
        private const float Half = 0.5f;
        private const int CornerCount = 4;

        private readonly KitParts _w;
        private Transform _overlay;
        private RectTransform _list;
        private RectTransform _anchor;
        private RectTransform _content;

        public Popup(KitParts parts)
        {
            _w = parts;
        }

        public bool IsOpen => _overlay != null && _overlay.childCount > 0;

        public void Attach(Transform overlay) => _overlay = overlay;

        public void Close()
        {
            if (_overlay == null) return;
            for (int i = _overlay.childCount - 1; i >= 0; i--) Object.Destroy(_overlay.GetChild(i).gameObject);
        }

        public void Open(RectTransform anchor, PopupRequest request)
        {
            RectTransform content = OpenBox(anchor);
            if (content == null) return;

            foreach (PanelChoice choice in request.Choices) AddItem(content, choice, request);
            Fit();
        }

        // An empty list under the anchor for the caller to fill, then Fit; null when this press closed an open list instead.
        // A second press on the same face closes the list rather than stacking another.
        public RectTransform OpenBox(RectTransform anchor)
        {
            bool wasOpen = IsOpen;
            Close();
            if (wasOpen || _overlay == null) return null;

            Catcher();
            GameObject list = _w.Node("List", _overlay);
            _w.Box(list, Palette.Rail, Palette.Dim);
            _list = (RectTransform)list.transform;
            _anchor = anchor;
            Place(MaxHeight);
            ScrollRect scroll = _w.Scroll(list, ListPad);
            _w.Column(scroll.content.gameObject, 0f);
            _content = scroll.content;
            return _content;
        }

        // The open list under this anchor emptied for new rows, as typing in a find field needs; otherwise a fresh list.
        public RectTransform Refill(RectTransform anchor)
        {
            if (!IsOpen || _anchor != anchor) return OpenBox(anchor);

            KitParts.Clear(_content);
            return _content;
        }

        // Measured once the list has its width, so the wrapped descriptions give their real height.
        public void Fit()
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
            Place(Mathf.Min(MaxHeight, LayoutUtility.GetPreferredHeight(_content) + ListPad + ListPad));
        }

        // Covers the window behind the list, so a click anywhere else closes it. It has no hover, or the whole window would light up under the pointer.
        private void Catcher()
        {
            GameObject catcher = _w.Node("Catcher", _overlay);
            KitParts.Stretch((RectTransform)catcher.transform, 0f);
            _w.Blocker(catcher, Close);
        }

        private void AddItem(Transform list, PanelChoice choice, PopupRequest request)
        {
            GameObject row = _w.Node("Item", list);
            _w.Column(row, 0f, new RectOffset((int)ItemPadX, (int)ItemPadX, (int)ItemPadY, (int)ItemPadY));
            _w.Hoverable(row, () =>
            {
                Close();
                request.Picked(choice.Value);
            });
            bool current = choice.Value == request.Current;
            GameObject head = _w.Node("Head", row.transform);
            _w.Row(head, Sizes.SwatchGap);
            if (request.Strips.TryGetValue(choice.Value, out Color[] strip)) _w.ColorStrip(head.transform, strip);
            else if (request.Colors.TryGetValue(choice.Value, out Color color)) _w.Swatch(head.transform, color);
            TextMeshProUGUI label = _w.Paragraph(head.transform, choice.Label, TextStyle.Body.Colored(current ? Palette.Accent : Palette.Ink));
            KitParts.Size(label.gameObject, 0f, 0f).flexibleWidth = 1f;
            if (choice.Description.Length > 0) _w.Paragraph(row.transform, choice.Description, TextStyle.SmallDim);
        }

        // The list hangs under its anchor, or above it when there is no room below.
        private void Place(float height)
        {
            var host = (RectTransform)_overlay;
            var corners = new Vector3[CornerCount];
            _anchor.GetWorldCorners(corners);
            Vector2 below = host.InverseTransformPoint(corners[0]);
            Vector2 above = host.InverseTransformPoint(corners[1]);
            bool fitsBelow = below.y - height > -host.rect.height * Half;

            _list.anchorMin = _list.anchorMax = new Vector2(Half, Half);
            _list.pivot = new Vector2(0f, fitsBelow ? 1f : 0f);
            _list.sizeDelta = new Vector2(_anchor.rect.width, height);
            _list.anchoredPosition = fitsBelow ? below : above;
        }
    }
}
