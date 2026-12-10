using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Shared.Panel.Client;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.View
{
    // The arenas option, as the nested mockup draws it: up to eight arenas a toggle each in its own color, wrapping onto new lines.
    // Past eight, a face naming the picked ranges opens a grid of checks that stays open while picking.
    // Every toggle and check shows its number, so a choice never rests on the arena's color alone.
    public sealed class ArenaControls
    {
        private const int ManyArenas = 8;
        private const int GridColumns = 4;
        private const int ShownSwatches = 6;
        private const float SwatchStep = 3f;
        private const float CheckBox = 18f;
        private const float CheckHeight = 30f;
        private const float CheckPad = 8f;
        private const float GridGap = 2f;
        private const float GridPad = 4f;

        // The popup list's own padding, both sides together.
        private const float PopupInset = 8f;
        private const string PickArenas = "Pick arenas";
        private const float Half = 0.5f;

        private readonly UiKit _kit;
        private readonly KitParts _w;
        private readonly Popup _popup;
        private readonly PanelPresenter _presenter;

        public ArenaControls(UiKit kit, PanelPresenter presenter)
        {
            _kit = kit;
            _w = kit.Parts;
            _popup = kit.Popup;
            _presenter = presenter;
        }

        // An arena whose color the server sent unreadable falls back to Dim.
        public static Dictionary<int, Color> ColorsOf(PanelPage page)
        {
            var colors = new Dictionary<int, Color>();
            foreach (PanelArena arena in page.Arenas) colors[arena.Number] = RichName.TryParseHex(arena.Color, out Color color) ? color : Palette.Dim;
            return colors;
        }

        public void Build(OptionContext ctx)
        {
            var picking = new Picking(ctx, ArenaList.Parse(_presenter.ValueOf(ctx.Entry, ctx.Option)), ColorsOf(ctx.Page));
            if (ctx.Page.Arenas.Count > ManyArenas) Face(picking);
            else Toggles(picking);
        }

        private void Toggles(Picking picking)
        {
            Transform control = picking.Ctx.Control;
            var flow = new Flow(_w, control, Sizes.OptionControl);
            foreach (PanelArena arena in picking.Ctx.Page.Arenas) flow.Add(Toggle(flow.Box, picking, arena.Number));
            KitParts.Size(control.gameObject, 0f, flow.Height);
        }

        private GameObject Toggle(Transform parent, Picking picking, int number)
        {
            Button button = null;
            Image underline = null;
            button = _kit.Buttons.Press(parent, new ButtonSpec(NumberText.Of(number), () =>
            {
                Commit(picking.Flip(number));
                ShowToggle(button, underline, picking.FillOf(number));
            }));
            KitParts.Size(button.gameObject, Sizes.Control + Sizes.Gap, Sizes.Control);
            underline = Underline(button.transform, picking.ColorOf(number));
            ShowToggle(button, underline, picking.FillOf(number));
            return button.gameObject;
        }

        private static void ShowToggle(Button button, Image underline, Color? fill)
        {
            bool on = fill.HasValue;
            button.targetGraphic.color = fill ?? Palette.Raised;
            underline.enabled = !on;
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
            label.color = on ? LabelColor.On(fill.Value) : Palette.Dim;
            label.fontStyle = on ? FontStyles.Bold : FontStyles.Normal;
        }

        // Inset from the slanted ends, so the line stays under the button's face.
        private Image Underline(Transform button, Color color)
        {
            GameObject line = _w.Node("Underline", button);
            line.AddComponent<LayoutElement>().ignoreLayout = true;
            var rect = (RectTransform)line.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(Half, 0f);
            rect.offsetMin = new Vector2(Sizes.Corner, 0f);
            rect.offsetMax = new Vector2(-Sizes.Slant, Sizes.Underline);
            Image image = line.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private void Face(Picking picking)
        {
            GameObject face = _w.Node("Dropdown", picking.Ctx.Control);
            KitParts.Grow(face, Sizes.Control);
            ChoiceFace shown = null;
            Transform strip = null;
            shown = _kit.Choices.Face(face, () => OpenGrid(picking, (RectTransform)face.transform, () => ShowFace(shown, strip, picking)));
            strip = Strip(face.transform);
            ShowFace(shown, strip, picking);
        }

        private Transform Strip(Transform face)
        {
            GameObject strip = _w.Node("Swatches", face);
            strip.AddComponent<LayoutElement>().ignoreLayout = true;
            var rect = (RectTransform)strip.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, Half);
            rect.anchoredPosition = new Vector2(Sizes.FaceInset, 0f);
            rect.sizeDelta = new Vector2(0f, Sizes.Swatch);
            return rect;
        }

        // The first few picked arenas' colors, then their numbers as ranges: "4-7, 9".
        private void ShowFace(ChoiceFace face, Transform strip, Picking picking)
        {
            KitParts.Clear(strip);
            int drawn = 0;
            foreach (int number in picking.Chosen)
            {
                if (drawn == ShownSwatches) break;
                var rect = (RectTransform)_w.Swatch(strip, picking.ColorOf(number)).transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, Half);
                rect.sizeDelta = new Vector2(Sizes.Swatch, Sizes.Swatch);
                rect.anchoredPosition = new Vector2(drawn * (Sizes.Swatch + SwatchStep), 0f);
                drawn++;
            }
            float width = drawn == 0 ? 0f : drawn * Sizes.Swatch + (drawn - 1) * SwatchStep;
            bool none = picking.Chosen.Count == 0;
            face.ShowBeside(none ? PickArenas : ArenaList.Ranges(picking.Chosen), none, width);
        }

        private void OpenGrid(Picking picking, RectTransform face, System.Action refreshFace)
        {
            RectTransform content = _popup.OpenBox(face);
            if (content == null) return;

            _presenter.Focus(picking.Ctx.Option);
            picking.Checks.Clear();
            picking.Refreshed = refreshFace;
            Tools(content, picking);
            Grid(content, face.rect.width, picking);
            _popup.Fit();
        }

        private void Tools(Transform content, Picking picking)
        {
            GameObject tools = _w.Node("Tools", content);
            _w.Row(tools, Sizes.Gap, KitParts.Even(GridPad));
            _w.Edge(tools.transform, Palette.Line, Side.Bottom);
            _kit.Buttons.Press(tools.transform, new ButtonSpec("All", () => SetAll(picking, true)));
            _kit.Buttons.Press(tools.transform, new ButtonSpec("None", () => SetAll(picking, false)));
            _kit.Buttons.Press(tools.transform, new ButtonSpec("Done", _popup.Close, true));
        }

        private void SetAll(Picking picking, bool on)
        {
            picking.Chosen.Clear();
            if (on) picking.Ctx.Page.Arenas.ForEach(a => picking.Chosen.Add(a.Number));
            Commit(picking);
            picking.Refresh();
        }

        private void Grid(Transform content, float width, Picking picking)
        {
            GameObject grid = _w.Node("Grid", content);
            var layout = grid.AddComponent<GridLayoutGroup>();
            layout.padding = KitParts.Even(GridPad);
            layout.spacing = new Vector2(GridGap, GridGap);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = GridColumns;
            float inner = width - PopupInset - GridPad - GridPad - GridGap * (GridColumns - 1);
            layout.cellSize = new Vector2(inner / GridColumns, CheckHeight);
            foreach (PanelArena arena in picking.Ctx.Page.Arenas) picking.Checks[arena.Number] = Check(grid.transform, picking, arena.Number);
        }

        private Image Check(Transform grid, Picking picking, int number)
        {
            GameObject item = _w.Node("Check", grid);
            _w.Row(item, Sizes.SwatchGap, new RectOffset((int)CheckPad, (int)CheckPad, 0, 0));
            _w.Hoverable(item, () =>
            {
                Commit(picking.Flip(number));
                picking.Refresh();
            });
            GameObject box = _w.Node("Box", item.transform);
            KitParts.Size(box, CheckBox, CheckBox);
            Image fill = _w.Box(box, Color.clear, Palette.Dim);
            fill.raycastTarget = false;
            _w.Text(item.transform, NumberText.Of(number), TextStyle.Body);
            fill.color = picking.CheckColor(number);
            return fill;
        }

        private void Commit(Picking picking) => _presenter.SetValue(picking.Ctx.Entry, picking.Ctx.Option, ArenaList.Join(picking.Chosen));

        // One arenas control's state while it is drawn: where it sits, the arenas picked, each arena's color, and the open grid's checks.
        private sealed class Picking
        {
            private readonly Dictionary<int, Color> _colors;

            public Picking(OptionContext ctx, SortedSet<int> chosen, Dictionary<int, Color> colors)
            {
                Ctx = ctx;
                Chosen = chosen;
                _colors = colors;
            }

            public OptionContext Ctx { get; }
            public SortedSet<int> Chosen { get; }
            public Dictionary<int, Image> Checks { get; } = new();

            // Redraws the control's face once a check in the open grid changes.
            public System.Action Refreshed { get; set; }

            public Color ColorOf(int number) => _colors.TryGetValue(number, out Color color) ? color : Palette.Dim;

            public Color? FillOf(int number) => Chosen.Contains(number) ? ColorOf(number) : (Color?)null;

            public Color CheckColor(int number) => FillOf(number) ?? Color.clear;

            public void Refresh()
            {
                foreach (KeyValuePair<int, Image> check in Checks) check.Value.color = CheckColor(check.Key);
                Refreshed?.Invoke();
            }

            public Picking Flip(int number)
            {
                if (!Chosen.Remove(number)) Chosen.Add(number);
                return this;
            }
        }
    }
}
