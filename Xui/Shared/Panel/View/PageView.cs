using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Shared.Panel.Client;
using Xui.Shared.Panel.Kit;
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
        private const string Run = "Run";

        private readonly UiKit _kit;
        private readonly KitParts _w;
        private readonly PanelPresenter _presenter;
        private readonly OptionControls _controls;
        private readonly EntryList _list;
        private readonly ScrollMemory _scrolls = new();
        private TextMeshProUGUI _applyLabel;
        private Transform _detail;

        public PageView(UiKit kit, PanelPresenter presenter, OptionControls controls)
        {
            _kit = kit;
            _w = kit.Parts;
            _presenter = presenter;
            _controls = controls;
            _list = new EntryList(kit, presenter);
        }

        // The options and help keep their place only while the same entry stays picked, so they are named after it.
        public void Build(Transform columns, PanelPage page)
        {
            _scrolls.Begin($"{page.Module}|{page.Tab}|{page.PageIndex}");
            _detail = null;
            BuildList(Column(columns, new ColumnSpec(ListName, Sizes.ListColumn, true, false), ListName), page);
            string pick = _presenter.PickedKey;
            Transform options = Column(columns, new ColumnSpec(OptionsName, Sizes.OptionColumn), $"{OptionsName}|{pick}");
            Transform detail = Column(columns, new ColumnSpec(DetailName, 0f), $"{DetailName}|{pick}");
            PanelEntry picked = _presenter.PickedEntry();
            if (picked != null)
            {
                BuildOptions(options, page, picked);
                _detail = detail;
                BuildDetail(picked);
            }
            _scrolls.Restore();
        }

        // A form block (2.1): one entry's rows and buttons in a column of its own, with no list or help column.
        // On a staged page the apply block holds Apply and Revert, so a form keeps only the entry's own actions.
        public void Form(Transform parent, PanelPage page, PanelEntry entry)
        {
            foreach (PanelOption option in entry.Options)
            {
                if (_presenter.Shows(entry, option)) OptionRow(parent, new OptionContext(null, page, entry, option));
            }
            Actions(parent, page, entry, true);
        }

        // The apply block (2.1): the staged page's Apply and Revert, then the page's own buttons after them.
        public void ApplyButtons(Transform parent, IReadOnlyList<ButtonSpec> extra)
        {
            GameObject box = _w.Node("Actions", parent);
            _w.Column(box, 0f);
            var flow = new Flow(_w, box.transform, Sizes.OptionInner);
            StagedButtons(flow);
            foreach (ButtonSpec spec in extra) Add(flow, spec);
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

            KitParts.Clear(_detail);
            BuildDetail(picked);
        }

        private Transform Column(Transform columns, ColumnSpec spec, string kept) => _scrolls.Keep(kept, _kit.Frames.Column(columns, spec)).content;

        private void BuildList(Transform list, PanelPage page)
        {
            if (page.Status != null) Status(list, page.Status);
            if (page.Groups.Count == 0) _kit.Frames.Empty(list, page.Empty);
            _list.Build(list, page);
        }

        private void Status(Transform list, PanelStatus status)
        {
            ButtonSpec? action = status.Action != null ? ActionSpec(status.Action, false) : null;
            _kit.Frames.Status(list, status.Text, action);
        }

        // A child names its parent above its own heading, as the mockup's crumb does.
        private void BuildOptions(Transform options, PanelPage page, PanelEntry entry)
        {
            PanelEntry parent = _presenter.ParentOf(entry);
            if (parent != null) _w.Text(options, parent.Label, TextStyle.SmallDim);
            _w.Text(options, _presenter.LabelOf(entry), TextStyle.Heading);
            foreach (PanelOption option in entry.Options)
            {
                if (_presenter.Shows(entry, option)) OptionRow(options, new OptionContext(null, _presenter.PageOf(entry), entry, option));
            }
            Actions(options, page, entry, false);
        }

        // The buttons wrap onto new lines inside the column, never past it into the help.
        // An entry with no command and no actions only informs, as the Groups tab's superadmin row does, so it gets no Run button.
        private void Actions(Transform options, PanelPage page, PanelEntry entry, bool inForm)
        {
            bool runs = entry.Actions.Count > 0 || entry.More.Count > 0 || (!page.Staged && (entry.Template.Length > 0 || entry.Command.Length > 0));
            if (inForm && !runs) return;

            GameObject box = _w.Node("Actions", options);
            _w.Column(box, 0f, new RectOffset(0, 0, (int)Sizes.Group, 0));
            var flow = new Flow(_w, box.transform, Sizes.OptionInner);
            if (page.Staged && !inForm) StagedButtons(flow);
            else if (entry.Actions.Count > 0) entry.Actions.ForEach(a => Add(flow, ActionSpec(a, entry.Actions.IndexOf(a) == 0, entry)));
            else if (!page.Staged && (entry.Template.Length > 0 || entry.Command.Length > 0)) RunButtons(flow, entry);
            entry.More.ForEach(a => Add(flow, ActionSpec(a, false, entry)));
        }

        // The label wraps in its 130 px, as in the mockup, and the row grows with it; hovering shows the option's help.
        // The color square needs the whole width, so its label goes on a line above.
        private void OptionRow(Transform options, OptionContext ctx)
        {
            bool isWide = ctx.Option.Type == OptionTypes.Color;
            if (isWide && ctx.Option.Label.Length > 0) _w.Text(options, ctx.Option.Label, TextStyle.BodyDim);
            GameObject row = _w.Node("Option", options);
            _w.Row(row, Sizes.Group).childAlignment = TextAnchor.MiddleLeft;
            KitParts.Size(row, 0f, 0f).minHeight = Sizes.Control;
            row.AddComponent<Image>().color = Color.clear;
            KitParts.OnHover(row, () => _presenter.Focus(ctx.Option));
            Color ink = _presenter.IsStaged(ctx.Entry) && ctx.Page.Staged ? Palette.Gold : Palette.Dim;
            if (!isWide && ctx.Option.Label.Length > 0) KitParts.Size(_w.Paragraph(row.transform, ctx.Option.Label, TextStyle.Body.Colored(ink)).gameObject, Sizes.Label, 0f);
            GameObject control = _w.Node("Control", row.transform);
            _w.Row(control, Sizes.Gap);
            KitParts.Grow(control, Sizes.Control);
            _controls.Build(ctx.With(control.transform));
        }

        private void RunButtons(Flow flow, PanelEntry entry)
        {
            string run = entry.Run.Length > 0 ? entry.Run : Run;
            Add(flow, new ButtonSpec(run, () => _presenter.Run(entry), true, ConfirmKey(entry.Confirm, run)));
            if (entry.Secondary != null) Add(flow, new ButtonSpec(entry.Secondary.Label, () => _presenter.RunSecondary(entry)));
        }

        private void StagedButtons(Flow flow)
        {
            Button apply = _kit.Buttons.Press(flow.Box, new ButtonSpec(ApplyText(), _presenter.Apply, true));
            _applyLabel = apply.GetComponentInChildren<TextMeshProUGUI>();
            flow.Add(apply.gameObject);
            Add(flow, new ButtonSpec("Revert", _presenter.Revert));
        }

        private string ApplyText() => ApplySpec.LabelFor(_presenter.StagedCount);

        private void Add(Flow flow, ButtonSpec spec) => flow.Add(_kit.Buttons.Press(flow.Box, spec).gameObject);

        private ButtonSpec ActionSpec(PanelAction action, bool primary, PanelEntry entry = null) =>
            new(action.Label, () => _presenter.RunAction(action, entry), primary, ConfirmKey(action.Confirm, action.Label));

        // The pick plus the label, so the same label on another entry never shares an arming.
        private string ConfirmKey(bool confirms, string label) => confirms ? $"{_presenter.PickedKey}|{label}" : string.Empty;

        // A child with no lines of its own shows its parent's, so a drill's help still lists the whole program.
        private void BuildDetail(PanelEntry entry)
        {
            if (entry.Help.Length > 0) _w.Paragraph(_detail, entry.Help, TextStyle.Body);
            _kit.Frames.Facts(_detail, _presenter.FactsOf(entry));
            PanelOption focused = entry.Options.Find(o => o.Name == _presenter.FocusedOption);
            if (focused != null && _presenter.Shows(entry, focused)) Info(entry, focused);
            PanelEntry parent = _presenter.ParentOf(entry);
            List<string> lines = entry.Lines.Count > 0 || parent == null ? entry.Lines : parent.Lines;
            if (lines.Count == 0) return;

            _w.Text(_detail, "Lines", TextStyle.Heading);
            foreach (string line in lines) _w.Paragraph(_detail, line, TextStyle.Small);
        }

        // The mockup's info block: a Line rule, the option's name and description, its current choice's description, and the rc word.
        private void Info(PanelEntry entry, PanelOption option)
        {
            GameObject block = _w.Node("Info", _detail);
            _w.Column(block, Sizes.Gap, new RectOffset(0, 0, (int)Sizes.Group, (int)Sizes.Group));
            _w.Edge(block.transform, Palette.Line, Side.Top);
            _w.Text(block.transform, option.Label, TextStyle.Heading);
            if (option.Description.Length > 0) _w.Paragraph(block.transform, option.Description, TextStyle.Body);
            string choice = ChoiceLine(option, _presenter.ValueOf(entry, option));
            if (choice.Length > 0) _w.Paragraph(block.transform, choice, TextStyle.Body);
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
