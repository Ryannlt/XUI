using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Shared.Panel.Client;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.View
{
    // A page's three columns, as the mockup draws them: the accordion list on Rail, the picked entry's options, and on the right the entry's help with the focused option's own help below it.
    // Each column scrolls, and keeps its place when the same page is drawn again, so changing an option never jumps the list back to the top.
    public sealed class PageView
    {
        private const string ListName = "List";
        private const string OptionsName = "Options";
        private const string DetailName = "Detail";

        private readonly Widgets _w;
        private readonly PanelPresenter _presenter;
        private readonly OptionControls _controls;
        private readonly EntryList _list;
        private readonly Dictionary<string, ScrollRect> _scrolls = new();
        private readonly List<(Button Button, ButtonSpec Spec)> _confirms = new();
        private string _shownPage = string.Empty;
        private string _shownPick = string.Empty;
        private TextMeshProUGUI _applyLabel;
        private Transform _detail;

        public PageView(Widgets widgets, PanelPresenter presenter, OptionControls controls)
        {
            _w = widgets;
            _presenter = presenter;
            _controls = controls;
            _list = new EntryList(widgets, presenter);
        }

        public void Build(Transform columns, PanelPage page)
        {
            string pageId = $"{page.Module}|{page.Tab}|{page.PageIndex}";
            Dictionary<string, float> kept = KeptScroll(pageId);
            Forget(pageId);
            BuildList(Column(columns, ListName, Sizes.ListColumn), page);
            Transform options = Column(columns, OptionsName, Sizes.OptionColumn);
            Transform detail = Column(columns, DetailName, 0f);
            PanelEntry picked = _presenter.PickedEntry();
            if (picked != null)
            {
                BuildOptions(options, page, picked);
                _detail = detail;
                BuildDetail(picked);
            }
            Restore(kept);
        }

        private void Forget(string pageId)
        {
            _shownPage = pageId;
            _shownPick = _presenter.PickedKey;
            _scrolls.Clear();
            _confirms.Clear();
            _detail = null;
        }

        // Called when only a value changed, so the Apply button can count staged rows without a rebuild.
        public void RefreshStaged()
        {
            if (_applyLabel != null) _applyLabel.text = ApplyText();
        }

        // Called when the focused option changed: only the right column is drawn again.
        public void RefreshDetail()
        {
            PanelEntry picked = _presenter.PickedEntry();
            if (_detail == null || picked == null) return;

            Widgets.Clear(_detail);
            BuildDetail(picked);
        }

        // The old columns are hidden but not yet destroyed, so their scroll is still there to read.
        // The list keeps its place on the same page; the options and help only while the same entry stays picked.
        private Dictionary<string, float> KeptScroll(string pageId)
        {
            var kept = new Dictionary<string, float>();
            if (pageId != _shownPage) return kept;

            foreach (KeyValuePair<string, ScrollRect> column in _scrolls)
            {
                if (column.Value == null || (column.Key != ListName && _presenter.PickedKey != _shownPick)) continue;
                kept[column.Key] = column.Value.content.anchoredPosition.y;
            }
            return kept;
        }

        // The scroll view clamps a kept place once the new content has its height.
        private void Restore(Dictionary<string, float> kept)
        {
            foreach (KeyValuePair<string, float> column in kept)
            {
                if (_scrolls.TryGetValue(column.Key, out ScrollRect scroll)) scroll.content.anchoredPosition = new Vector2(0f, column.Value);
            }
        }

        // A width of zero takes whatever room is left. Every column after the list has a Line border on its left.
        private Transform Column(Transform columns, string name, float width)
        {
            GameObject node = _w.Node(name, columns);
            bool isList = name == ListName;
            if (isList) node.AddComponent<Image>().color = Palette.Rail;
            else _w.Edge(node.transform, Palette.Line, Side.Left);
            LayoutElement size = Widgets.Size(node, width, 0f);
            size.flexibleHeight = 1f;
            if (width <= 0f) size.flexibleWidth = 1f;
            ScrollRect scroll = _w.Scroll(node, 0f);
            _scrolls[name] = scroll;
            var padding = isList ? new RectOffset(0, 0, (int)Sizes.Gap, (int)Sizes.Gap) : Widgets.Even(Sizes.Pad);
            _w.Column(scroll.content.gameObject, isList ? 0f : Sizes.Gap, padding);
            return scroll.content;
        }

        private void BuildList(Transform list, PanelPage page)
        {
            if (page.Status != null) Status(list, page.Status);
            if (page.Groups.Count == 0) Padded(list, page.Empty);
            _list.Build(list, page);
        }

        private void Padded(Transform list, string text)
        {
            GameObject note = _w.Node("Note", list);
            _w.Column(note, 0f, Widgets.Even(Sizes.Pad));
            _w.Paragraph(note.transform, text, TextStyle.BodyDim);
        }

        private void Status(Transform list, PanelStatus status)
        {
            GameObject row = _w.Node("Status", list);
            _w.Row(row, Sizes.Gap, new RectOffset((int)Sizes.Pad, (int)Sizes.Pad, (int)Sizes.Gap, (int)Sizes.Gap));
            _w.Edge(row.transform, Palette.Line, Side.Bottom);
            Widgets.Size(_w.Paragraph(row.transform, status.Text, TextStyle.Small.Colored(Palette.Ok)).gameObject, 0f, 0f).flexibleWidth = 1f;
            if (status.Action != null) Action(row.transform, status.Action, false);
        }

        // A child names its parent above its own heading, as the mockup's crumb does.
        private void BuildOptions(Transform options, PanelPage page, PanelEntry entry)
        {
            PanelEntry parent = _presenter.ParentOf(entry);
            if (parent != null) _w.Text(options, parent.Label, TextStyle.SmallDim);
            _w.Text(options, entry.Label, TextStyle.Heading);
            foreach (PanelOption option in entry.Options)
            {
                if (_presenter.Shows(entry, option)) OptionRow(options, new OptionContext(null, page, entry, option));
            }
            Actions(options, page, entry);
        }

        // The buttons wrap onto new lines inside the column, never past it into the help.
        // An entry with no command and no actions only informs, as the Groups tab's superadmin row does, so it gets no Run button.
        private void Actions(Transform options, PanelPage page, PanelEntry entry)
        {
            GameObject box = _w.Node("Actions", options);
            _w.Column(box, 0f, new RectOffset(0, 0, (int)Sizes.Group, 0));
            var flow = new Flow(_w, box.transform, Sizes.OptionInner);
            if (page.Staged) StagedButtons(flow);
            else if (entry.Actions.Count > 0) entry.Actions.ForEach(a => flow.Add(Action(flow.Box, a, entry.Actions.IndexOf(a) == 0)));
            else if (entry.Template.Length > 0 || entry.Command.Length > 0) RunButtons(flow, entry);
            entry.More.ForEach(a => flow.Add(Action(flow.Box, a, false)));
        }

        // The label wraps in its 130 px, as in the mockup, and the row grows with it; hovering shows the option's help.
        private void OptionRow(Transform options, OptionContext ctx)
        {
            GameObject row = _w.Node("Option", options);
            _w.Row(row, Sizes.Group).childAlignment = TextAnchor.MiddleLeft;
            Widgets.Size(row, 0f, 0f).minHeight = Sizes.Control;
            row.AddComponent<Image>().color = Color.clear;
            row.AddComponent<PointerRelay>().Entered = () => _presenter.Focus(ctx.Option);
            Color ink = _presenter.IsStaged(ctx.Entry) && ctx.Page.Staged ? Palette.Gold : Palette.Dim;
            Widgets.Size(_w.Paragraph(row.transform, ctx.Option.Label, TextStyle.Body.Colored(ink)).gameObject, Sizes.Label, 0f);
            GameObject control = _w.Node("Control", row.transform);
            _w.Row(control, Sizes.Gap);
            Widgets.Size(control, 0f, Sizes.Control).flexibleWidth = 1f;
            _controls.Build(new OptionContext(control.transform, ctx.Page, ctx.Entry, ctx.Option));
        }

        private void RunButtons(Flow flow, PanelEntry entry)
        {
            string run = entry.Run.Length > 0 ? entry.Run : "Run";
            flow.Add(Confirmable(flow.Box, new ButtonSpec(run, () => _presenter.Run(entry), true, entry.Confirm)));
            if (entry.Secondary != null) flow.Add(Confirmable(flow.Box, new ButtonSpec(entry.Secondary.Label, () => _presenter.RunSecondary(entry))));
        }

        private void StagedButtons(Flow flow)
        {
            Button apply = _w.Press(flow.Box, new ButtonSpec(ApplyText(), _presenter.Apply, true));
            _applyLabel = apply.GetComponentInChildren<TextMeshProUGUI>();
            flow.Add(apply.gameObject);
            flow.Add(_w.Press(flow.Box, new ButtonSpec("Revert", _presenter.Revert)).gameObject);
        }

        private string ApplyText() => _presenter.StagedCount > 0 ? $"Apply {_presenter.StagedCount}" : "Apply";

        private GameObject Action(Transform parent, PanelAction action, bool primary) =>
            Confirmable(parent, new ButtonSpec(action.Label, () => _presenter.RunAction(action), primary, action.Confirm));

        // The presenter keeps the arming, so a rebuild while armed still shows it and its timer puts the label back.
        private GameObject Confirmable(Transform parent, ButtonSpec spec)
        {
            if (!spec.Confirm) return _w.Press(parent, spec).gameObject;

            string key = $"{_presenter.PickedKey}|{spec.Label}";
            Button button = null;
            button = _w.Press(parent, new ButtonSpec(spec.Label, () => PressConfirm(key, button, spec), spec.Primary));
            _confirms.Add((button, spec));
            if (_presenter.IsArmed(key)) Widgets.Arm(button, spec, true);
            return button.gameObject;
        }

        private void PressConfirm(string key, Button button, ButtonSpec spec)
        {
            if (_presenter.PressConfirm(key)) spec.Clicked();
            else Widgets.Arm(button, spec, true);
        }

        public void ResetConfirms()
        {
            foreach ((Button button, ButtonSpec spec) in _confirms)
            {
                if (button != null) Widgets.Arm(button, spec, false);
            }
        }

        // A child with no lines of its own shows its parent's, so a drill's help still lists the whole program.
        private void BuildDetail(PanelEntry entry)
        {
            if (entry.Help.Length > 0) _w.Paragraph(_detail, entry.Help, TextStyle.Body);
            PanelOption focused = entry.Options.Find(o => o.Name == _presenter.FocusedOption);
            if (focused != null && _presenter.Shows(entry, focused)) Info(entry, focused);
            PanelEntry parent = _presenter.ParentOf(entry);
            List<string> lines = entry.Lines.Count > 0 || parent == null ? entry.Lines : parent.Lines;
            if (lines.Count == 0) return;

            _w.Text(_detail, "Lines", TextStyle.Heading);
            foreach (string line in lines) _w.Paragraph(_detail, line, TextStyle.Small);
        }

        // The mockup's info block: a Line rule, the option's name and description, its current choice's description in Gold, and the rc word.
        private void Info(PanelEntry entry, PanelOption option)
        {
            GameObject block = _w.Node("Info", _detail);
            _w.Column(block, Sizes.Gap, new RectOffset(0, 0, (int)Sizes.Group, (int)Sizes.Group));
            _w.Edge(block.transform, Palette.Line, Side.Top);
            _w.Text(block.transform, option.Label, TextStyle.Heading);
            if (option.Description.Length > 0) _w.Paragraph(block.transform, option.Description, TextStyle.Body);
            string choice = ChoiceLine(option, _presenter.ValueOf(entry, option));
            if (choice.Length > 0) _w.Paragraph(block.transform, choice, TextStyle.Body.Colored(Palette.Gold));
            string rc = option.Setting.Length > 0 ? $"rc: {option.Name}, default from {option.Setting}" : $"rc: {option.Name}";
            _w.Paragraph(block.transform, rc, TextStyle.SmallDim);
        }

        private static string ChoiceLine(PanelOption option, string value)
        {
            bool isDefault = value.Length == 0;
            string lookup = isDefault ? option.SettingValue : value;
            PanelChoice choice = option.Values.Find(c => string.Equals(c.Value, lookup, System.StringComparison.OrdinalIgnoreCase));
            if (choice == null || choice.Description.Length == 0) return string.Empty;
            return isDefault ? $"Default, {choice.Label}: {choice.Description}" : $"{choice.Label}: {choice.Description}";
        }
    }
}
