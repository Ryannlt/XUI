using XUIExample.Shared.Panel.Join;
using XUIExample.Shared.Panel.Protocol;

namespace XUIExample.Features.Showcase
{
    // Forms whose changes wait for one Apply. staged on the page holds them, and each form is an entry of the page's groups, named by its label.
    public sealed class StagedPage
    {
        private static readonly (string Name, string Rgb, string Swatch)[] Colors = { ("Red", "255,60,60", "#FF3C3C"), ("Blue", "60,140,255", "#3C8CFF"), ("Gold", "217,179,101", "#D9B365") };

        private readonly ModuleLink _xui;
        private readonly ModuleCommand _badge;
        private readonly ModuleCommand _banner;
        private readonly PanelOption _color = new() { Name = "color", Label = "Color", Type = OptionTypes.Color, Value = Colors[0].Rgb, Description = "The badge's color." };
        private readonly PanelOption _size = new() { Name = "size", Label = "Size", Type = OptionTypes.Number, Min = 10, Max = 100, Step = 5, Typed = true, Value = "40", Description = "In pixels." };
        private readonly PanelOption _words = new() { Name = "words", Label = "Words", Type = OptionTypes.Text, Value = "Welcome", Description = "What the banner says." };

        public StagedPage(ModuleLink xui)
        {
            _xui = xui;
            _badge = Form("badge", "Badge").Option(_color).Option(_size);
            _banner = Form("banner", "Banner").Option(_words);
            ShowcaseFeature.ForTab(xui, "paint", call => _color.Value = call.Text("color")).Option(new PanelOption { Name = "color", Label = "Color", Type = OptionTypes.Color });
            ShowcaseFeature.ForTab(xui, "resetforms", _ => Reset());
        }

        // Applying a form keeps its values here, so the page that goes back shows them.
        private ModuleCommand Form(string name, string label)
        {
            ModuleCommand command = null;
            command = new ModuleCommand(name, label, call => command.Options.ForEach(option => option.Value = call.Text(option.Name))).For(ModuleAccess.AdminsOnly).OnlyInTab();
            return _xui.Command(command);
        }

        private void Reset() => (_color.Value, _size.Value, _words.Value) = (Colors[0].Rgb, "40", "Welcome");

        public PanelPage Build()
        {
            var left = new PanelBlock { Type = BlockTypes.Column, Items = { new PanelBlock { Type = BlockTypes.Heading, Text = "Ready-made" }, Swatches(), FormBlock("Badge") } };
            var right = new PanelBlock
            {
                Type = BlockTypes.Column,
                Items =
                {
                    FormBlock("Banner"), new PanelBlock { Type = BlockTypes.Heading, Text = "Changes" },
                    new PanelBlock { Type = BlockTypes.Note, Text = "Changed rows turn gold and wait for Apply.", Tone = "staged" },
                    new PanelBlock { Type = BlockTypes.Apply, Actions = { new PanelAction { Label = "Start over", Text = "example resetforms", Confirm = true } } },
                },
            };
            return new PanelPage
            {
                Page = "Staged", Layout = BlockTypes.Layout, Staged = true, Blocks = { new PanelBlock { Type = BlockTypes.Columns, Items = { left, right } } },
                Groups = { new PanelGroup { Name = "Forms", Entries = { _xui.RowOf(_badge), _xui.RowOf(_banner) } } },
            };
        }

        private static PanelBlock FormBlock(string label) => new() { Type = BlockTypes.Form, Id = label, Label = label };

        // A swatch acts at once, unlike the forms beside it.
        private PanelBlock Swatches()
        {
            var swatches = new PanelBlock { Type = BlockTypes.Swatches };
            foreach ((string name, string rgb, string swatch) in Colors) swatches.Items.Add(new PanelBlock { Label = name, Swatch = swatch, Run = $"example paint {rgb}", On = _color.Value == rgb });
            return swatches;
        }
    }
}
