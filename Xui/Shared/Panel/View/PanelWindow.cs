using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Xui.Shared.Panel.Client;
using Xui.Shared.Panel.Pad;
using Xui.Shared.Panel.Protocol;
using Object = UnityEngine.Object;

namespace Xui.Shared.Panel.View
{
    // The panel's window on its own root canvas: a child of the game's Main Canvas could never draw over the escape menu.
    // It rebuilds from the presenter on every structural change and never holds a value of its own.
    public sealed class PanelWindow : IDisposable
    {
        private const int SortingOrder = 30000;
        private const string GameCanvas = "Main Canvas";
        private const int TabPadding = 14;
        private const int PagePadding = 16;
        private const float Half = 0.5f;
        private const int FramesAfterLetGo = 2;

        private readonly PanelPresenter _presenter;
        private readonly Widgets _w;
        private readonly Popup _popup;
        private readonly PageView _page;
        private readonly PlayerFinder _finder;
        private readonly InputFocus _focus;
        private readonly Shapes _shapes;
        private readonly IPanelHost _host;
        private readonly WindowPlace _place;
        private readonly Dictionary<string, ILayoutView> _layouts = new();
        private readonly PadParts _padParts = new();
        private readonly PadNavigator _pad;
        private int _framesLetGo = -1;
        private GameObject _root;
        private GameObject _window;
        private Transform _tabs;
        private Transform _body;
        private TextMeshProUGUI _wire;
        private CanvasScaler _scaler;

        public PanelWindow(PanelPresenter presenter, IPanelHost host, string prefix)
        {
            _presenter = presenter;
            _host = host;
            _focus = new InputFocus(command => { host.RunConsole(command); return true; });
            _focus.Reset();
            _shapes = new Shapes();
            Font = new PanelFont(prefix);
            _w = new Widgets(_shapes, Font, prefix);
            _popup = new Popup(_w);
            var controls = new OptionControls(_w, _popup, presenter);
            _finder = controls.Players;
            _page = new PageView(_w, presenter, controls);
            _place = new WindowPlace(prefix);
            _padParts.Popup = _popup;
            _padParts.Widgets = _w;
            _pad = new PadNavigator(new PadReader(host.Queries), presenter, _padParts);
            _presenter.Changed += Redraw;
            _presenter.ValueChanged += _page.RefreshStaged;
            _presenter.FocusChanged += _page.RefreshDetail;
            _presenter.ConfirmEnded += _page.ResetConfirms;
        }

        public PanelFont Font { get; }

        // A view for pages that name this layout; make gets the window's own widgets and popup.
        public void AddLayout(string layout, Func<Widgets, Popup, ILayoutView> make) => _layouts[layout] = make(_w, _popup);

        public void Dispose()
        {
            _presenter.Changed -= Redraw;
            _presenter.ValueChanged -= _page.RefreshStaged;
            _presenter.FocusChanged -= _page.RefreshDetail;
            _presenter.ConfirmEnded -= _page.ResetConfirms;
            _pad.Dispose();
            _focus.Reset();
            _w.ReleaseAllListeners();
            if (_root != null) Object.Destroy(_root);
            _root = null;
            _shapes.Dispose();
        }

        // Every frame while open: the game resets the cursor whenever its own state changes, and Escape closes a dropdown only.
        // The player stands still while the panel is up: the game has no state with a free cursor and live movement (Walk mode was dropped 2026-11-18; the ask for one is drafted in Tools\reports\hbox-discord-bug-reports.md).
        public void Step()
        {
            if (Font.TryFind() && _root != null) Redraw();
            if (!_presenter.IsOpen)
            {
                ReleaseAfterLetGo();
                return;
            }

            _framesLetGo = -1;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _focus.Take();
            if (Input.GetKeyDown(KeyCode.Escape) && _popup.IsOpen) _popup.Close();
            _pad.Step();
        }

        private void Redraw()
        {
            if (!_presenter.IsOpen)
            {
                Hide();
                return;
            }

            EnsureBuilt();
            _window.SetActive(true);
            _popup.Close();
            _w.ReleaseContentListeners();
            Widgets.Clear(_tabs);
            Widgets.Clear(_body);
            DrawTabs();
            DrawBody();
            DrawWire();
        }

        private void Hide()
        {
            _popup.Close();
            if (_window != null) _window.SetActive(false);
            _pad.Release();
            if (_pad.IsBackHeld()) _framesLetGo = 0;
            else _focus.Release();
        }

        // The pad's back button is also the game's crouch, so a panel it closed keeps the player still until it has been let go for a couple of frames.
        // Released in the same frame, the game read the button and crouched (Ryan, 2026-12-07).
        private void ReleaseAfterLetGo()
        {
            if (_framesLetGo < 0) return;
            _framesLetGo = _pad.IsBackHeld() ? 0 : _framesLetGo + 1;
            if (_framesLetGo < FramesAfterLetGo) return;
            _framesLetGo = -1;
            _focus.Release();
        }

        private void DrawTabs()
        {
            PanelTab current = _presenter.CurrentTab();
            foreach (PanelTab tab in _presenter.Book.Visible()) Tab(tab, tab == current);
        }

        // The mockup's pop-out tabs: Rail with a Line border, the current one taller, Window-colored and Dim-bordered, joined to the body.
        // Each runs a corner's height below the bar, where the bar's mask cuts it off, so only its top corners are rounded.
        private void Tab(PanelTab tab, bool current)
        {
            GameObject node = _w.Node("Tab", _tabs);
            Widgets.Size(node, 0f, (current ? Sizes.TabBar : Sizes.Tab) + Sizes.Corner);
            _w.Box(node, current ? Palette.Window : Palette.Rail, current ? Palette.Dim : Palette.Line);
            _w.Hoverable(node, () => _presenter.SelectTab(tab));
            _w.Row(node, Sizes.Gap + Sizes.Gap, new RectOffset(TabPadding, TabPadding, 0, (int)Sizes.Corner)).childForceExpandHeight = true;
            TabIcon(node.transform, tab.Icon);
            _w.Text(node.transform, tab.Name, current ? TextStyle.Small : TextStyle.SmallDim);
        }

        // The tab's row stretches its children to full height so every label sits on one line; the icon keeps its square in a slot of its own.
        private void TabIcon(Transform tab, string letter)
        {
            GameObject slot = _w.Node("IconSlot", tab);
            Widgets.Size(slot, Sizes.Icon, 0f);
            GameObject icon = _w.Node("Icon", slot.transform);
            var rect = (RectTransform)icon.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(Half, Half);
            rect.sizeDelta = new Vector2(Sizes.Icon, Sizes.Icon);
            _w.Box(icon, Color.clear, Palette.Line);
            Widgets.Stretch(_w.Text(icon.transform, letter, new TextStyle(Sizes.IconSmall, Palette.Dim, TextAlignmentOptions.Center)).rectTransform, 0f);
        }

        private void DrawBody()
        {
            PanelState state = _presenter.State;
            if (state == PanelState.Waiting) Note("Waiting for the server.");
            else if (state == PanelState.Locked) Locked();
            else Loaded(_presenter.CurrentTab());
        }

        private void Loaded(PanelTab tab)
        {
            if (tab.HasPageStrip) PageStrip(tab);
            PanelPage page = tab.PageAt(_presenter.PageIndex(tab));
            if (!_layouts.ContainsKey(page.Layout)) _finder.Bar(_body, page);
            GameObject columns = _w.Node("Columns", _body);
            _w.Row(columns, 0f).childForceExpandHeight = true;
            Widgets.Size(columns, 0f, 0f).flexibleHeight = 1f;
            if (_layouts.TryGetValue(page.Layout, out ILayoutView layout)) layout.Build(columns.transform, page);
            else _page.Build(columns.transform, page);
        }

        // Smaller than the top tabs and underlined rather than raised, so a module's own pages never look like another module.
        private void PageStrip(PanelTab tab)
        {
            GameObject strip = _w.Node("Pages", _body);
            strip.AddComponent<Image>().color = Palette.Rail;
            _w.Edge(strip.transform, Palette.Line, Side.Bottom);
            _w.Row(strip, 0f, new RectOffset((int)Sizes.Pad, (int)(Sizes.Close + Sizes.Group), 0, 0));
            Widgets.Size(strip, 0f, Sizes.PageStrip);
            for (int i = 0; i < tab.Pages.Count; i++) PageTab(strip.transform, tab, i);
        }

        private void PageTab(Transform strip, PanelTab tab, int index)
        {
            bool current = index == _presenter.PageIndex(tab);
            string name = tab.Pages[index].Page;
            GameObject node = _w.Node("Page", strip);
            Widgets.Size(node, 0f, Sizes.PageStrip);
            node.AddComponent<Image>().color = Color.clear;
            _w.Hoverable(node, () => _presenter.SelectPage(index));
            _w.Row(node, 0f, new RectOffset(PagePadding, PagePadding, 0, 0)).childForceExpandHeight = true;
            _w.Text(node.transform, name, current ? TextStyle.Small : TextStyle.SmallDim);
            if (current) Underline(node.transform);
        }

        private void Underline(Transform page)
        {
            GameObject line = _w.Node("Underline", page);
            line.AddComponent<LayoutElement>().ignoreLayout = true;
            var rect = (RectTransform)line.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(Half, 0f);
            rect.sizeDelta = new Vector2(0f, Sizes.Underline);
            line.AddComponent<Image>().color = Palette.Accent;
        }

        // A panel with nothing usable shows one view explaining how to get access (holdfast-ui-design).
        private void Locked()
        {
            GameObject box = Note("Admin tools are locked. If you are an admin, Unlock proves your login to the server. Otherwise log in with rc login first.");
            _w.Press(box.transform, new ButtonSpec("Unlock", () => _presenter.Unlock(_host.Unlock), true));
        }

        private GameObject Note(string text)
        {
            GameObject box = _w.Node("Note", _body);
            _w.Column(box, Sizes.Group, Widgets.Even(Sizes.Pad));
            Widgets.Size(box, 0f, 0f).flexibleHeight = 1f;
            _w.Paragraph(box.transform, text, TextStyle.BodyDim);
            return box;
        }

        private void DrawWire()
        {
            _wire.text = _presenter.WireText;
            _wire.color = WireColor(_presenter.Wire);
        }

        private static Color WireColor(WireState state) => state switch
        {
            WireState.Ok => Palette.Ok,
            WireState.Refused => Palette.Accent,
            WireState.Sent => Palette.Dim,
            _ => Palette.Faint,
        };

        private void EnsureBuilt()
        {
            if (_root != null) return;

            _root = new GameObject(_w.Prefix + "Panel");
            Canvas canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            _scaler = _root.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = Sizes.Reference;
            _scaler.matchWidthOrHeight = 1f;
            MatchGameScale();
            _root.AddComponent<GraphicRaycaster>();
            _root.AddComponent<InputFocusGuard>().Focus = _focus;
            EnsureEventSystem();
            _w.BuildingFrame = true;
            BuildFrame();
            _w.BuildingFrame = false;
        }

        // Drawn body first, then tabs, so the current tab covers the body's top border where they join.
        private void BuildFrame()
        {
            _window = _w.Node("Window", _root.transform);
            var rect = (RectTransform)_window.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(Half, Half);
            rect.sizeDelta = Sizes.Window;
            _place.Restore(rect);
            BuildBody();
            BuildTabBar();
            BuildWire();
            BuildClose();
            GameObject overlay = _w.Node("Overlay", _window.transform);
            Widgets.Stretch((RectTransform)overlay.transform, 0f);
            _popup.Attach(overlay.transform);
            GameObject padLayer = _w.Node("PadLayer", _window.transform);
            _padParts.Window = rect;
            _padParts.Layer = Widgets.Stretch((RectTransform)padLayer.transform, 0f);
            _padParts.Overlay = overlay.transform;
        }

        private void BuildTabBar()
        {
            GameObject tabs = _w.Node("Tabs", _window.transform);
            Band((RectTransform)tabs.transform, 1f, Sizes.TabBar + Sizes.Border);
            tabs.AddComponent<RectMask2D>();
            tabs.AddComponent<Image>().color = Color.clear;
            HorizontalLayoutGroup row = _w.Row(tabs, -Sizes.Border, new RectOffset(0, 0, 0, -(int)(Sizes.Corner - Sizes.Border)));
            row.childAlignment = TextAnchor.LowerLeft;
            Draggable(tabs);
            _tabs = tabs.transform;
        }

        private void BuildBody()
        {
            GameObject body = _w.Node("Body", _window.transform);
            _w.Frame(body, Corners.TopRight);
            RectTransform rect = Widgets.Stretch((RectTransform)body.transform, 0f);
            rect.offsetMax = new Vector2(0f, -Sizes.TabBar);
            rect.offsetMin = new Vector2(0f, Sizes.Wire - Sizes.Border);
            _w.Column(body, 0f, new RectOffset((int)Sizes.Border, (int)Sizes.Border, (int)Sizes.Border, (int)Sizes.Border));
            _body = body.transform;
        }

        // The wire strip: the last command and its answer. Square on top where it meets the body, rounded only below, as in the mockup.
        private void BuildWire()
        {
            GameObject wire = _w.Node("Wire", _window.transform);
            _w.Frame(wire, Corners.Bottom);
            Band((RectTransform)wire.transform, 0f, Sizes.Wire);
            _w.Row(wire, Sizes.Group, new RectOffset((int)Sizes.Pad, (int)Sizes.Pad, 0, 0));
            _wire = _w.Text(wire.transform, string.Empty, TextStyle.Small.Colored(Palette.Faint));
            Widgets.Size(_wire.gameObject, 0f, Sizes.Wire).flexibleWidth = 1f;
            GameObject hints = _w.Node("PadHints", wire.transform);
            _w.Row(hints, Sizes.Gap).childAlignment = TextAnchor.MiddleRight;
            _padParts.HintBar = (RectTransform)hints.transform;
            Draggable(wire);
        }

        // The X sits inside the panel's top-right corner, never as a tab (Ryan, 2026-11-17), and wholly inside the page row so no line runs through it (2026-11-18).
        private void BuildClose()
        {
            GameObject close = _w.Node("Close", _window.transform);
            var rect = (RectTransform)close.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.sizeDelta = new Vector2(Sizes.Close, Sizes.Close);
            // The same gap from the top and the right edge, so the X sits square in the corner (Ryan, 2026-12-02).
            float gap = Sizes.Border + (Sizes.PageStrip - Sizes.Border - Sizes.Close) * Half;
            rect.anchoredPosition = new Vector2(-gap, -(Sizes.TabBar + gap));
            _w.Box(close, Palette.Rail, Palette.Line);
            _w.Hoverable(close, _presenter.Close);
            _padParts.Close = close;
            Widgets.Stretch(_w.Text(close.transform, "X", TextStyle.BodyDim.Aligned(TextAlignmentOptions.Center)).rectTransform, 0f);
        }

        // Dragging the tab bar's free space or the wire strip moves the window; it stays on screen, and the spot is kept for next time.
        private void Draggable(GameObject handle)
        {
            var drag = handle.AddComponent<DragHandle>();
            drag.Dragged = delta => _place.Move((RectTransform)_window.transform, (RectTransform)_root.transform, delta / RootScale());
            drag.Released = () => _place.Save((RectTransform)_window.transform);
        }

        private float RootScale() => _root.GetComponent<Canvas>().scaleFactor;

        // A full-width strip pinned to the top (y 1) or bottom (y 0) of the window.
        private static void Band(RectTransform rect, float y, float height)
        {
            rect.anchorMin = new Vector2(0f, y);
            rect.anchorMax = new Vector2(1f, y);
            rect.pivot = new Vector2(Half, y);
            rect.sizeDelta = new Vector2(0f, height);
            rect.anchoredPosition = Vector2.zero;
        }

        // Standing on its own canvas costs the player's UI scale, so the game's own scaler is copied.
        private void MatchGameScale()
        {
            GameObject game = GameObject.Find(GameCanvas);
            CanvasScaler theirs = game != null ? game.GetComponent<CanvasScaler>() : null;
            if (theirs == null || theirs.referenceResolution.x <= 0f) return;

            _scaler.referenceResolution = theirs.referenceResolution;
            _scaler.matchWidthOrHeight = theirs.matchWidthOrHeight;
        }

        private void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;

            GameObject events = _w.Node("Events", _root.transform);
            events.AddComponent<EventSystem>();
            events.AddComponent<StandaloneInputModule>();
        }
    }
}
