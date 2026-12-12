using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Xui.Shared.Panel.Client;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.View;

namespace Xui.Shared.Panel.Pad
{
    // The window's parts the pad works on, set once the frame is built.
    public sealed class PadParts
    {
        public RectTransform Window;
        public RectTransform Layer;
        public Transform Overlay;
        public RectTransform HintBar;
        public GameObject Close;
        public Popup Popup;
        public KitParts Parts;
        public GameSheets Sheets;
    }

    // Drives the panel from a pad without touching how any tab looks: a selection the navigator keeps itself, the Gold outline, the keyboard and the wire strip's hints.
    // Nothing is ever selected in the event system, so a text field never wakes by being passed over, and the game's own navigation is switched off while the pad drives.
    // The selection is held by key, not by the object, since every change rebuilds the page: after a rebuild it goes back to the control with the same key (PadZones).
    public sealed class PadNavigator : IDisposable
    {
        private readonly PadReader _pad;
        private readonly PanelPresenter _presenter;
        private readonly Popup _popup;
        private readonly PadParts _parts;
        private readonly PadScope _scope;
        private readonly PadSections _sections;
        private readonly PadZones _zones;
        private readonly PadFrame _frame;
        private readonly PadKeyboard _keyboard;
        private readonly PadGlyphs _glyphs = new();
        private readonly PadHintBar _hints;
        private readonly PadScroll _scroll;
        private readonly string _pill;
        private readonly string _entryRow;
        private readonly string _entrySlot;
        private readonly string _picked;
        private readonly HoldRepeat _repeat = new();
        private readonly Stack<string> _trail = new();
        private readonly Dictionary<string, string> _remembered = new();
        private readonly List<NavItem> _items = new();
        private Selectable _selected;
        private PadSpot _spot;
        private PadSpot _windowSpot;
        private PadMode _mode;
        private string _pageKey = string.Empty;
        private string _hintKey = string.Empty;
        private string _pendingGroup = string.Empty;
        private EventSystem _events;
        private bool _savedNavigation;
        private bool _moved;

        // A grabbed two-way control (the color square, the spot grid) takes the d-pad until A or B lets go.
        private bool _grabbed;

        // The hold that opened the panel is still down when it appears, so moves wait for a let-go first.
        private bool _waitForLetGo = true;

        public PadNavigator(PadReader pad, PanelPresenter presenter, PadParts parts)
        {
            _pad = pad;
            _presenter = presenter;
            _popup = parts.Popup;
            _parts = parts;
            string prefix = parts.Parts.Prefix;
            _scope = new PadScope(prefix);
            _sections = new PadSections(prefix, (KitNames.Sections, KitNames.Picked));
            _zones = new PadZones(prefix);
            _frame = new PadFrame(parts.Parts);
            _keyboard = new PadKeyboard(parts.Parts);
            _hints = new PadHintBar(parts.Parts, pad, (_glyphs, parts.Sheets));
            _scroll = new PadScroll(_scope);
            _pill = prefix + KitNames.Pill;
            _entryRow = prefix + KitNames.Row;
            _entrySlot = prefix + KitNames.Entry;
            _picked = prefix + KitNames.Picked;
        }

        public void Step()
        {
            if (!_pad.IsActive || _parts.Window == null)
            {
                Release();
                return;
            }

            Stand();
            ShowClose(false);
            _pad.Poll();
            Gather();
            Settle();
            EnsureSelection();
            if (!HandleButtons()) HandleMove();
            _scroll.ByStick(_selected, _pad.ScrollAxis());
            Show();
        }

        // Read while the panel is closed too, for the window's hand-back of the player's controls.
        public bool IsBackHeld()
        {
            _pad.Poll();
            return _pad.Held(PadButton.Back);
        }

        public void Dispose()
        {
            Release();
            _glyphs.Dispose();
        }

        // The window's frame was built again (a new look), so the hints are drawn afresh on its new wire strip; the selection finds its way back by key.
        public void Refresh() => _hintKey = string.Empty;

        // Hands navigation back to the game and takes the outline away: on close, when the mouse is picked up, and on unload.
        public void Release()
        {
            if (_events != null) _events.sendNavigationEvents = _savedNavigation;
            _events = null;
            ShowClose(true);
            if (_keyboard.IsOpen) _keyboard.Cancel();
            _frame.Hide();
            _selected = null;
            _trail.Clear();
            _pageKey = string.Empty;
            _waitForLetGo = true;
            _grabbed = false;
            ClearHints();
        }

        // On a pad the back button closes the panel, so the X only stands for the mouse (Ryan, 2026-12-07).
        private void ShowClose(bool shown)
        {
            if (_parts.Close != null && _parts.Close.activeSelf != shown) _parts.Close.SetActive(shown);
        }

        private void Stand()
        {
            if (_events != null || EventSystem.current == null) return;
            _events = EventSystem.current;
            _savedNavigation = _events.sendNavigationEvents;
            _events.sendNavigationEvents = false;
            _events.SetSelectedGameObject(null);
        }

        private void Gather()
        {
            if (_keyboard.HasLostField) _keyboard.Close();
            PadMode mode = _keyboard.IsOpen ? PadMode.Keyboard : _popup.IsOpen ? PadMode.Popup : PadMode.Window;
            if (mode != _mode) ChangeMode(mode);
            _zones.Use(_parts.Window, _parts.Overlay, _keyboard.Root);
            if (_mode == PadMode.Keyboard) _scope.Gather(_keyboard.Root, _parts.Overlay);
            else if (_mode == PadMode.Popup) _scope.Gather(_parts.Overlay, null);
            else _scope.Gather(_parts.Window, null);
            _sections.Use(_scope.Sections);
        }

        // Leaving the window for a list or the keyboard keeps the spot to come back to.
        private void ChangeMode(PadMode mode)
        {
            if (_mode == PadMode.Window) _windowSpot = _spot;
            _mode = mode;
            _selected = null;
            _spot = mode == PadMode.Window ? _windowSpot : default;
        }

        // A rebuilt page is only laid out at the end of the frame, so its new controls still sit at the origin; it is laid out now, before the selection finds its way back.
        private void Settle()
        {
            if (_scope.Contains(_selected) || _mode != PadMode.Window) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(_parts.Window);
            Gather();
        }

        private void EnsureSelection()
        {
            string pageKey = $"{_presenter.CurrentTabKey}/{PageIndex()}";
            bool newPage = pageKey != _pageKey;
            bool newTab = !pageKey.StartsWith(_presenter.CurrentTabKey + "/") || !_pageKey.StartsWith(_presenter.CurrentTabKey + "/");
            if (newPage) _trail.Clear();
            _pageKey = pageKey;
            if (!newPage && _scope.Contains(_selected) && _pendingGroup.Length == 0) return;

            Selectable next = FirstInPendingGroup() ?? (newTab ? null : Find(_spot, !newPage)) ?? _scope.First();
            _selected = null;
            Select(next);
        }

        private int PageIndex()
        {
            PanelTab tab = _presenter.State == PanelState.Loaded ? _presenter.CurrentTab() : null;
            return tab != null ? _presenter.PageIndex(tab) : 0;
        }

        // The same key first, then the same place for a control whose label changed (List to Split), then the nearest spot; a new page of the same tab takes only the same key (Logs kinds).
        // Two controls can share a key (the same label twice in a column), so the one nearest the old spot wins.
        private Selectable Find(PadSpot spot, bool nearby)
        {
            if (spot.Key == null) return null;
            Selectable byKey = null;
            Selectable bySlot = null;
            float nearest = float.MaxValue;
            foreach (Selectable control in _scope.Found)
            {
                if (bySlot == null && _zones.SlotOf(control) == spot.Slot) bySlot = control;
                if (_zones.KeyOf(control) != spot.Key) continue;
                float distance = (CenterOf(control) - spot.Point).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                byKey = control;
            }
            return byKey ?? (nearby ? bySlot ?? _scope.Closest(spot.Point) : null);
        }

        private Vector2 CenterOf(Selectable control)
        {
            NavBox box = _scope.BoxOf(control);
            return new Vector2(box.CenterX, box.CenterY);
        }

        // Opening a group selects its first command (Ryan, 2026-12-07).
        private Selectable FirstInPendingGroup()
        {
            if (_pendingGroup.Length == 0) return null;
            string zone = _pendingGroup;
            _pendingGroup = string.Empty;
            Selectable first = null;
            NavBox firstBox = default;
            foreach (Selectable control in _scope.Found)
            {
                if (_zones.ZoneOf(control) != zone) continue;
                NavBox box = _scope.BoxOf(control);
                if (first != null && !NavPick.ReadsBefore(box, firstBox)) continue;
                first = control;
                firstBox = box;
            }
            return first;
        }

        private bool HandleButtons()
        {
            if (_grabbed && (_pad.Pressed(PadButton.Back) || _pad.Pressed(PadButton.Press))) LetGo();
            else if (_pad.Pressed(PadButton.Back)) Back();
            else if (_pad.Pressed(PadButton.Press)) Press();
            else if (_mode == PadMode.Keyboard) return HandleKeyboard();
            else if (_mode == PadMode.Popup) return false;
            else if (_pad.Pressed(PadButton.PreviousTab)) _presenter.CycleTab(-1);
            else if (_pad.Pressed(PadButton.NextTab)) _presenter.CycleTab(1);
            else if (_pad.Pressed(PadButton.PreviousSection)) StepSection(-1);
            else if (_pad.Pressed(PadButton.NextSection)) StepSection(1);
            else if (_pad.Pressed(PadButton.Find)) Select(_scope.FirstField() ?? _selected);
            else if (_pad.Pressed(PadButton.Delete)) PressPin();
            else return false;
            return true;
        }

        // The same press a click on that section makes, so L2 and R2 reach only the sections this player was drawn.
        private void StepSection(int step)
        {
            Selectable next = _sections.Next(step);
            if (next != null) Submit(next);
        }

        private bool HandleKeyboard()
        {
            if (_pad.Pressed(PadButton.Delete)) _keyboard.Delete();
            else if (_pad.Pressed(PadButton.Space)) _keyboard.Space();
            else if (_pad.Pressed(PadButton.Shift)) _keyboard.Shift();
            else if (_pad.Pressed(PadButton.Run)) _keyboard.Done();
            else return false;
            return true;
        }

        private void Back()
        {
            switch (BackStep.Decide(Layers()))
            {
                case BackAction.CloseKeyboard: _keyboard.Cancel(); break;
                case BackAction.ClosePopup: _popup.Close(); break;
                case BackAction.LeaveColumn: Select(Remembered(_trail.Pop())); break;
                case BackAction.CloseGroup: CloseGroup(); break;
                default: _presenter.Close(); break;
            }
        }

        private OpenLayers Layers()
        {
            OpenLayers open = OpenLayers.None;
            if (_keyboard.IsOpen) open |= OpenLayers.Keyboard;
            if (_popup.IsOpen) open |= OpenLayers.Popup;
            if (_trail.Count > 0) open |= OpenLayers.LaterColumn;
            if (_spot.Zone != null && _zones.IsGroupZone(_spot.Zone)) open |= OpenLayers.Group;
            return open;
        }

        // The selection moves to the pill before it is pressed, so the folded group stays selected (Ryan, 2026-12-07).
        private void CloseGroup()
        {
            Selectable pill = _selected != null ? _zones.OpenGroupAbove(_selected) : null;
            if (pill == null) return;
            Select(pill);
            Submit(pill);
        }

        private void PressPin()
        {
            Selectable pin = _selected != null ? _zones.PinOf(_selected) : null;
            if (pin != null) Submit(pin);
        }

        private void Press()
        {
            if (_selected == null || _keyboard.TryPress(_selected.gameObject)) return;
            if (_parts.Parts.TryPlaneOf(_selected.gameObject, out _))
            {
                _grabbed = true;
                return;
            }

            TMP_InputField field = _selected.GetComponent<TMP_InputField>();
            if (field != null)
            {
                if (PadKeyboard.IsWanted) _keyboard.Open(_parts.Layer, field);
                else field.ActivateInputField();
                return;
            }

            if (_selected.name == _pill && _zones.OpensOf(_selected).Length == 0) _pendingGroup = _zones.ZoneOpenedBy(_selected);
            Submit(_selected);
        }

        private static void Submit(Selectable control) =>
            ExecuteEvents.Execute(control.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);

        private void HandleMove()
        {
            int direction = _pad.Direction();
            if (_waitForLetGo)
            {
                _waitForLetGo = direction >= 0;
                return;
            }

            if (!_repeat.Due(direction, Time.unscaledTime) || _selected == null) return;

            int dx = direction == (int)PadButton.Left ? -1 : direction == (int)PadButton.Right ? 1 : 0;
            int dy = direction == (int)PadButton.Up ? 1 : direction == (int)PadButton.Down ? -1 : 0;
            if (TryPlane(dx, dy) || dx != 0 && TrySlide(dx)) return;
            Move((dx, dy));
        }

        private void Move((int X, int Y) way)
        {
            int from = BuildItems();
            if (from < 0) return;
            int next = NavMove.Next(_items, new NavStep(from, way), RememberedIndex);
            if (next < 0) return;

            string fromZone = _items[from].Zone;
            string toZone = _items[next].Zone;
            if (_mode == PadMode.Window && toZone != fromZone && !NavMove.SameArea(_items[from], _items[next])) Trail(fromZone, toZone, way.X);
            Select(_scope.Found[next]);
        }

        // Crossing right into another zone remembers where it came from, so Back returns there; crossing back left forgets it.
        private void Trail(string fromZone, string toZone, int dx)
        {
            if (dx > 0) _trail.Push(fromZone);
            else if (_trail.Count > 0 && _trail.Peek() == toZone) _trail.Pop();
        }

        private int BuildItems()
        {
            _items.Clear();
            int from = -1;
            for (int i = 0; i < _scope.Found.Count; i++)
            {
                _items.Add(_zones.ItemOf(_scope.Found[i], _scope.Boxes[i]));
                if (_scope.Found[i] == _selected) from = i;
            }
            return from;
        }

        private int RememberedIndex(string zone)
        {
            if (!_remembered.TryGetValue(zone, out string key)) return -1;
            for (int i = 0; i < _scope.Found.Count; i++)
                if (_items[i].Zone == zone && _zones.KeyOf(_scope.Found[i]) == key) return i;
            return -1;
        }

        private Selectable Remembered(string zone)
        {
            BuildItems();
            int index = RememberedIndex(zone);
            return index >= 0 ? _scope.Found[index] : null;
        }

        // A grabbed plane takes every direction; an ungrabbed one that steps takes left and right, and up and down still move on.
        private bool TryPlane(int dx, int dy)
        {
            if (!_parts.Parts.TryPlaneOf(_selected.gameObject, out PlaneSpec plane)) return false;
            if (_grabbed)
            {
                plane.Moved?.Invoke(dx, dy);
                return true;
            }
            if (dx == 0 || plane.Stepped == null) return false;
            plane.Stepped(dx);
            return true;
        }

        private void LetGo()
        {
            _grabbed = false;
            if (_selected != null && _parts.Parts.TryPlaneOf(_selected.gameObject, out PlaneSpec plane)) plane.Released?.Invoke();
        }

        // Left and right change a slider, as under the game's own menus; a step the slider snaps back from is pushed further until it moves.
        private bool TrySlide(int dx)
        {
            var slider = _selected.GetComponent<Slider>();
            if (slider == null || slider.direction != Slider.Direction.LeftToRight) return false;

            float before = slider.value;
            float step = SliderStep.Of(slider.minValue, slider.maxValue, slider.wholeNumbers);
            for (float push = step; slider.value == before && push <= slider.maxValue - slider.minValue; push += step)
                slider.value = Mathf.Clamp(before + dx * push, slider.minValue, slider.maxValue);
            return true;
        }

        private void Select(Selectable next)
        {
            if (next == null || next == _selected) return;
            _selected = next;
            string zone = _zones.ZoneOf(next);
            string key = _zones.KeyOf(next);
            if (key != _spot.Key) _grabbed = false;
            _spot = new PadSpot(key, _zones.SlotOf(next), zone, CenterOf(next));
            _remembered[zone] = _spot.Key;
            _moved = true;
            next.GetComponentInParent<PointerRelay>()?.Entered?.Invoke();
            if (_mode == PadMode.Window) PickCommand(next);
        }

        private void Show()
        {
            if (_moved) _scroll.KeepInMiddle(_selected);
            _moved = false;
            _frame.Show(_selected);

            // Between a pick and its rebuild the old row is already hidden, and the hints read from it would flash.
            if (_selected != null && !_selected.isActiveAndEnabled) return;
            PanelTab tab = _presenter.State == PanelState.Loaded ? _presenter.CurrentTab() : null;
            BackAction back = BackStep.Decide(Layers());
            var context = new PadHintContext(_mode, _grabbed ? PressKind.Held : PressOf(_selected), back, tab != null && _sections.CanStep);
            bool canPin = _mode == PadMode.Window && _selected != null && _zones.PinOf(_selected) != null;
            string key = $"{_mode}/{context.Press}/{back}/{context.HasSections}/{canPin}";
            if (key == _hintKey) return;
            _hintKey = key;
            List<PadHint> hints = PadHints.For(context);
            if (canPin) hints.Insert(1, new PadHint(PadHints.FavoriteWord, PadButton.Delete));
            _hints.Show(_parts.HintBar, hints);
        }

        private PressKind PressOf(Selectable selected)
        {
            if (selected == null) return PressKind.Press;
            if (_parts.Parts.TryPlaneOf(selected.gameObject, out _)) return PressKind.Grab;
            if (selected.GetComponent<Slider>() != null) return PressKind.Slide;
            return selected.GetComponent<TMP_InputField>() != null ? PressKind.Type : PressKind.Press;
        }

        private void ClearHints()
        {
            _hintKey = string.Empty;
            if (_parts.HintBar != null) KitParts.Clear(_parts.HintBar);
        }

        // Landing on a command in the list picks it, so its options show while the d-pad walks the list (Ryan, 2026-12-07).
        // A picked row carries the kit's Picked marker, and picking it again would fold its options away, so only an unpicked row is pressed.
        private void PickCommand(Selectable selected)
        {
            if (selected == null || selected.name != _entryRow || selected.transform.parent.name != _entrySlot) return;
            if (selected.transform.Find(_picked) != null) return;

            Action landed = selected.GetComponent<PointerRelay>()?.Landed;
            if (landed != null) landed();
            else Submit(selected);
        }
    }

    // Where the selection is, in terms that survive a rebuild.
    public readonly struct PadSpot
    {
        public PadSpot(string key, string slot, string zone, Vector2 point)
        {
            Key = key;
            Slot = slot;
            Zone = zone;
            Point = point;
        }

        public string Key { get; }
        public string Slot { get; }
        public string Zone { get; }
        public Vector2 Point { get; }
    }
}
