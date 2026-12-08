using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Shared.Panel.View;
using Object = UnityEngine.Object;

namespace Xui.Shared.Panel.Pad
{
    // A mod can't call the game's own pad keyboard or a system one on PC, so the panel draws its own; a console opens its system keyboard from the field itself.
    // Each key change reaches the field at once, so a find field shows its matches while the player types; Back puts the old text back.
    // The keys carry no listeners: only the navigator presses them, and the keyboard closes when the player picks up the mouse.
    public sealed class PadKeyboard
    {
        private const float Width = 860f;
        private const float KeyHeight = 44f;
        private const float Gap = 6f;
        private const float WideKey = 2.2f;
        private const float Bottom = 50f;
        private const int Padding = 16;
        private const float Half = 0.5f;
        private const string Caret = "_";

        private readonly Widgets _w;
        private readonly Dictionary<GameObject, Action> _keys = new();
        private readonly List<(TextMeshProUGUI Label, char Key)> _letters = new();
        private GameObject _root;
        private TMP_InputField _field;
        private string _before;
        private PadTyping _typing;
        private TextMeshProUGUI _shown;

        public PadKeyboard(Widgets widgets)
        {
            _w = widgets;
        }

        public static bool IsWanted => !TouchScreenKeyboard.isSupported;

        public bool IsOpen => _root != null;

        // A pick that rebuilt the page took the field away.
        public bool HasLostField => _root != null && _field == null;

        public Transform Root => _root != null ? _root.transform : null;

        public void Open(Transform layer, TMP_InputField field)
        {
            Close();
            _field = field;
            _before = field.text;
            _typing = new PadTyping(field.text);
            Build(layer, Title(field));
            Show();
        }

        public bool TryPress(GameObject key)
        {
            if (!_keys.TryGetValue(key, out Action action)) return false;
            action();
            return true;
        }

        public void Delete() => Change(_typing.Delete);

        public void Space() => Change(() => _typing.Type(' '));

        public void Shift() => Change(_typing.ToggleShift);

        // The same path Enter takes in a field, so a field that commits on submit or end-edit commits this too.
        public void Done()
        {
            TMP_InputField field = _field;
            string text = _typing.Text;
            Close();
            if (field == null) return;
            field.onSubmit.Invoke(text);
            field.onEndEdit.Invoke(text);
        }

        public void Cancel()
        {
            TMP_InputField field = _field;
            string before = _before;
            Close();
            if (field != null && field.text != before) field.text = before;
        }

        public void Close()
        {
            if (_root != null) Object.Destroy(_root);
            _root = null;
            _field = null;
            _keys.Clear();
            _letters.Clear();
        }

        private static string Title(TMP_InputField field)
        {
            var hint = field.placeholder as TMP_Text;
            return hint != null && hint.text.Length > 0 ? hint.text : "Type";
        }

        private void Change(Action change)
        {
            change();
            Show();
            if (_field != null && _field.text != _typing.Text) _field.text = _typing.Text;
        }

        private void Show()
        {
            if (_shown == null) return;
            bool hidden = _field != null && _field.contentType == TMP_InputField.ContentType.Password;
            _shown.text = (hidden ? new string('*', _typing.Text.Length) : _typing.Text) + Caret;
            foreach ((TextMeshProUGUI label, char key) in _letters) label.text = _typing.KeyLabel(key);
        }

        private void Build(Transform layer, string title)
        {
            _root = _w.Node("Keyboard", layer);
            _w.Box(_root, Palette.Rail, Palette.Dim);
            var rect = (RectTransform)_root.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(Half, 0f);
            rect.anchoredPosition = new Vector2(0f, Bottom);
            _w.Column(_root, Gap, Widgets.Even(Padding));
            _root.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            rect.sizeDelta = new Vector2(Width, 0f);
            _w.Text(_root.transform, title, TextStyle.SmallDim);
            Typed();
            foreach (string row in _typing.Rows) KeyRow(row);
            Controls();
        }

        private void Typed()
        {
            GameObject box = _w.Node("Typed", _root.transform);
            _w.Box(box, Palette.Raised, Palette.Dim);
            Widgets.Size(box, 0f, KeyHeight);
            _shown = _w.Text(box.transform, string.Empty, TextStyle.Body);
            Widgets.Inset(_shown.rectTransform, Padding);
        }

        private void KeyRow(string keys)
        {
            GameObject line = Line();
            foreach (char key in keys)
            {
                char typed = key;
                TextMeshProUGUI label = Key(line.transform, key.ToString(), () => Change(() => _typing.Type(typed)));
                if (char.IsLetter(key)) _letters.Add((label, key));
            }
        }

        // Rebuilt when the page changes, since the rows themselves change.
        private void Controls()
        {
            GameObject line = Line();
            Wide(Key(line.transform, "Shift", Shift));
            Wide(Key(line.transform, _typing.ShowsSymbols ? "abc" : "Symbols", FlipPage));
            Wide(Key(line.transform, "Space", Space));
            Wide(Key(line.transform, "Delete", Delete));
            Wide(Key(line.transform, "Clear", () => Change(_typing.Clear)));
            Primary(Wide(Key(line.transform, "Done", Done)));
        }

        private static TextMeshProUGUI Wide(TextMeshProUGUI label)
        {
            label.transform.parent.GetComponent<LayoutElement>().flexibleWidth = WideKey;
            return label;
        }

        private static void Primary(TextMeshProUGUI label)
        {
            label.color = Palette.OnAccent;
            label.transform.parent.GetComponent<Image>().color = Palette.Accent;
        }

        private void FlipPage()
        {
            _typing.ToggleSymbols();
            Transform layer = _root.transform.parent;
            TMP_InputField field = _field;
            string before = _before;
            PadTyping typing = _typing;
            Close();
            _field = field;
            _before = before;
            _typing = typing;
            Build(layer, Title(field));
            Show();
        }

        private GameObject Line()
        {
            GameObject line = _w.Node("Keys", _root.transform);
            _w.Row(line, Gap).childForceExpandHeight = true;
            Widgets.Size(line, 0f, KeyHeight);
            return line;
        }

        private TextMeshProUGUI Key(Transform line, string label, Action pressed)
        {
            GameObject key = _w.Node("Key", line);
            Image fill = _w.Box(key, Palette.Raised, Color.clear);
            var button = key.AddComponent<Button>();
            button.targetGraphic = fill;
            button.transition = Selectable.Transition.None;
            Widgets.Size(key, 0f, KeyHeight).flexibleWidth = 1f;
            _keys[key] = pressed;
            TextMeshProUGUI text = _w.Text(key.transform, label, TextStyle.Body.Aligned(TextAlignmentOptions.Center));
            Widgets.Stretch(text.rectTransform, 0f);
            return text;
        }
    }
}
