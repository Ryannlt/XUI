using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Shared.Panel.Kit;
using Object = UnityEngine.Object;

namespace Xui.Features.KeyHint
{
    // XUI's line among the game's own beside the compass, a child of their panel, so it moves, scales and hides with them.
    public sealed class KeyHintLine : IDisposable
    {
        private const string Name = "XuiKeyHint";
        private const string KeyboardSheet = "KeyBoard-Filled";
        private const int KeyPicture = 40;
        private const string PadPicture = "DPad-Down";
        private const float Height = 40f;
        private const float IconSize = 32f;
        private const float IconInset = 4f;
        private const float Half = 0.5f;

        // A window with a solid title bar and two lines in it, its strokes and gaps two pixels wide as the game's own hint icons are.
        private const string Window = "1.5 3.5 14.5 3.5 14.5 13.5 1.5 13.5 1.5 3.5 | 1.5 4.5 14.5 4.5 | 1.5 5.5 14.5 5.5 | 4.5 8.5 11.5 8.5 | 4.5 10.5 8.5 10.5";

        private readonly Shapes _shapes;
        private Sprite _icon;
        private TextMeshProUGUI _label;

        public KeyHintLine(Shapes shapes)
        {
            _shapes = shapes;
        }

        public void Dispose()
        {
            if (_label != null) Object.Destroy(_label.gameObject);
        }

        public void Hide()
        {
            if (_label != null && _label.gameObject.activeSelf) _label.gameObject.SetActive(false);
        }

        public void Show(GameHints game, bool pad)
        {
            if (_label == null) Build(game);
            if (!_label.gameObject.activeSelf) _label.gameObject.SetActive(true);
            // Setting it makes the label draw itself again, even to the same sheet.
            if (_label.spriteAsset != game.Model.spriteAsset) _label.spriteAsset = game.Model.spriteAsset;
            string text = HintText.Of(pad, PictureOf(pad));
            if (_label.text != text)
            {
                _label.text = text;
                _label.rectTransform.sizeDelta = new Vector2(_label.GetPreferredValues(text).x, Height);
            }
            Place(game);
        }

        // The pad sheets name their pictures; the keyboard one only numbers them, in the game's own key table.
        private int PictureOf(bool pad)
        {
            TMP_SpriteAsset sheet = _label.spriteAsset;
            if (sheet == null) return HintText.NoPicture;
            if (pad) return sheet.GetSpriteIndexFromName(PadPicture);
            return sheet.name.StartsWith(KeyboardSheet, StringComparison.Ordinal) ? KeyPicture : HintText.NoPicture;
        }

        private void Place(GameHints game)
        {
            (bool left, bool bottom) = game.Corner();
            HintPlace place = HintPlace.After(game.Lines, left, bottom);
            RectTransform rect = _label.rectTransform;
            rect.anchorMin = rect.anchorMax = place.Corner;
            rect.pivot = new Vector2(place.Corner.x, Half);
            rect.anchoredPosition = place.Position;
        }

        private void Build(GameHints game)
        {
            TextMeshProUGUI model = game.Model;
            var node = new GameObject(Name);
            node.transform.SetParent(game.Root, false);
            _label = node.AddComponent<TextMeshProUGUI>();
            _label.font = model.font;
            _label.fontSharedMaterial = model.fontSharedMaterial;
            _label.fontSize = model.fontSize;
            _label.color = model.color;
            _label.alignment = model.alignment;
            _label.enableWordWrapping = false;
            _label.raycastTarget = false;
            _label.margin = new Vector4(IconSize + IconInset + IconInset, 0f, 0f, 0f);
            Icon(node.transform);
        }

        private void Icon(Transform line)
        {
            var node = new GameObject(Name + "Icon");
            node.transform.SetParent(line, false);
            var image = node.AddComponent<Image>();
            image.sprite = _icon ??= StrokeIcon.Draw(_shapes, Window, StrokeIcon.Fine);
            image.raycastTarget = false;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, Half);
            rect.sizeDelta = new Vector2(IconSize, IconSize);
            rect.anchoredPosition = new Vector2(IconInset, 0f);
        }
    }
}
