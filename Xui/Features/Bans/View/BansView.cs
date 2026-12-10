using System.Collections.Generic;
using UnityEngine;
using Xui.Features.Bans.Client;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Bans.View
{
    // The Bans tab (mockup Mockups\XUI\bans.html): a top bar of modes, search and New, then one list, with a picked row's details or the form sliding in on the right.
    // It draws what the presenter holds and sends every click back to it; the list keeps its scroll through a redraw.
    public sealed class BansView : ILayoutView
    {
        private const float SideWidth = 430f;
        private const string NewLabel = "New";

        private static readonly (BansMode Mode, string Label)[] ModeLabels =
        {
            (BansMode.Bans, "Bans"), (BansMode.Mutes, "Mutes"), (BansMode.Warnings, "Warnings"), (BansMode.Record, "Record"), (BansMode.Rules, "Rules"),
        };

        private readonly UiKit _kit;
        private readonly BansPresenter _presenter;
        private readonly BansLists _lists;
        private readonly BansSide _side;
        private readonly BansRulesView _rules;
        private readonly ScrollMemory _scrolls = new();

        public BansView(UiKit kit, BansPresenter presenter)
        {
            _kit = kit;
            _presenter = presenter;
            _lists = new BansLists(kit, presenter);
            _side = new BansSide(kit, presenter);
            _rules = new BansRulesView(kit, presenter);
        }

        public void Build(Transform body, PanelPage page)
        {
            _presenter.Show(page);
            _scrolls.Begin(_presenter.Mode.ToString());
            Transform screen = _kit.Frames.Screen(body, "Bans");
            Bar(screen);
            if (_presenter.Mode == BansMode.Rules) _rules.Build(screen);
            else Content(screen);
            _scrolls.Restore();
        }

        private void Bar(Transform screen)
        {
            Transform bar = _kit.Frames.Bar(screen, KitNames.ModeBar);
            _kit.Choices.Sections(bar, ModeSpecs());
            if (_presenter.Mode == BansMode.Rules) return;

            // The search takes the room up to New, which sits at the right end, so its hint is never cut short (Ryan, 2026-12-10).
            KitParts.Grow(_kit.Fields.Search(bar, new FieldSpec(_presenter.Search, SearchHint()), _presenter.SetSearch).gameObject);
            if (_presenter.MayAct) _kit.Buttons.Press(bar, new ButtonSpec(NewLabel, () => _presenter.OpenForm(DefaultKind(), null), true));
        }

        private List<ButtonSpec> ModeSpecs()
        {
            var specs = new List<ButtonSpec>();
            foreach (BansMode mode in _presenter.Modes())
            {
                int count = _presenter.CountIn(mode);
                string label = Label(mode) + (count >= 0 ? $" {count}" : string.Empty);
                specs.Add(new ButtonSpec(label, () => _presenter.SetMode(mode), _presenter.Mode == mode));
            }
            return specs;
        }

        private void Content(Transform screen)
        {
            Transform split = _kit.Frames.Split(screen);
            _scrolls.Keep("List", _lists.Build(_kit.Frames.Pane(split, "List"), Narrow));
            if (Narrow) _side.Build(_kit.Frames.Column(split, new ColumnSpec("Side", SideWidth)).content);
        }

        private bool Narrow => _presenter.Form != null || _presenter.Picked.Length > 0;

        private OrderKind DefaultKind()
        {
            List<OrderKind> kinds = _presenter.Kinds();
            OrderKind wanted = _presenter.Mode == BansMode.Mutes ? OrderKind.Mute : _presenter.Mode == BansMode.Warnings ? OrderKind.Warn : OrderKind.Ban;
            return kinds.Contains(wanted) ? wanted : kinds[0];
        }

        private string SearchHint() => _presenter.Mode == BansMode.Record ? "Search: player, admin or action, Enter" : "Search: name, AGS id or Steam id, Enter";

        private static string Label(BansMode mode)
        {
            foreach ((BansMode m, string label) in ModeLabels)
            {
                if (m == mode) return label;
            }
            return mode.ToString();
        }
    }
}
