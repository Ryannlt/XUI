using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Bans.Client;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Bans.View
{
    // The Bans tab (mockup Mockups\XUI\bans.html): a top bar of modes, search and New, then one list, with a picked row's details or the form sliding in on the right.
    // It draws what the presenter holds and sends every click back to it; the list keeps its scroll through a redraw.
    public sealed class BansView : ILayoutView
    {
        private const float BarHeight = 54f;
        private const float SideWidth = 430f;
        private const float NewWidth = 90f;
        private const int BarPadding = 10;
        private const string NewLabel = "New";

        private static readonly (BansMode Mode, string Label)[] ModeLabels =
        {
            (BansMode.Bans, "Bans"), (BansMode.Mutes, "Mutes"), (BansMode.Warnings, "Warnings"), (BansMode.Record, "Record"), (BansMode.Rules, "Rules"),
        };

        private readonly Widgets _w;
        private readonly BansPresenter _presenter;
        private readonly Segments _segments;
        private readonly BansLists _lists;
        private readonly BansSide _side;
        private readonly BansRulesView _rules;
        private ScrollRect _scroll;
        private float _kept;
        private BansMode _keptMode;

        public BansView(BansCells cells, BansPresenter presenter)
        {
            _w = cells.W;
            _presenter = presenter;
            _segments = cells.Segments;
            _lists = new BansLists(cells, presenter);
            _side = new BansSide(cells, presenter);
            _rules = new BansRulesView(cells, presenter);
        }

        public void Build(Transform body, PanelPage page)
        {
            float kept = _scroll != null && _keptMode == _presenter.Mode ? _scroll.content.anchoredPosition.y : 0f;
            _presenter.Show(page);
            GameObject screen = _w.Node("Bans", body);
            Widgets.Size(screen, 0f, 0f).flexibleWidth = 1f;
            _w.Column(screen, 0f).childForceExpandHeight = false;
            Bar(screen.transform);
            if (_presenter.Mode == BansMode.Rules) _rules.Build(screen.transform);
            else Content(screen.transform);
            _keptMode = _presenter.Mode;
            if (_scroll != null) _scroll.content.anchoredPosition = new Vector2(0f, kept);
        }

        private void Bar(Transform screen)
        {
            GameObject bar = _w.Node("Bar", screen);
            Widgets.Size(bar, 0f, BarHeight);
            bar.AddComponent<Image>().color = Palette.Rail;
            _w.Edge(bar.transform, Palette.Line, Side.Bottom);
            _w.Row(bar, BansCells.Spacing, new RectOffset((int)Sizes.Pad, (int)(Sizes.Close + Sizes.Gap + Sizes.Group), BarPadding, BarPadding)).childAlignment = TextAnchor.MiddleLeft;
            _segments.Row(bar.transform, ModeSpecs());
            if (_presenter.Mode == BansMode.Rules) return;

            TMP_InputField search = _w.Field(bar.transform, SearchHint(), _presenter.SetSearch);
            search.SetTextWithoutNotify(_presenter.Search);
            if (!_presenter.MayAct) return;

            Button add = _w.Press(bar.transform, new ButtonSpec(NewLabel, () => _presenter.OpenForm(DefaultKind(), null), true));
            Widgets.Size(add.gameObject, NewWidth, Segments.Height);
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
            GameObject split = _w.Node("Split", screen);
            Widgets.Size(split, 0f, 0f).flexibleHeight = 1f;
            _w.Row(split, 0f).childForceExpandHeight = true;
            GameObject list = _w.Node("List", split.transform);
            LayoutElement size = Widgets.Size(list, 0f, 0f);
            size.flexibleWidth = 1f;
            size.flexibleHeight = 1f;
            _w.Column(list, 0f).childForceExpandHeight = false;
            _scroll = _lists.Build(list.transform, Narrow);
            if (Narrow) SideColumn(split.transform);
        }

        private void SideColumn(Transform split)
        {
            GameObject side = _w.Node("Side", split);
            Widgets.Size(side, SideWidth, 0f).flexibleHeight = 1f;
            _w.Edge(side.transform, Palette.Line, Side.Left);
            GameObject area = _w.Node("Scroll", side.transform);
            Widgets.Stretch((RectTransform)area.transform, 0f);
            ScrollRect scroll = _w.Scroll(area, 0f);
            _w.Column(scroll.content.gameObject, Sizes.Gap, Widgets.Even(Sizes.Pad));
            _side.Build(scroll.content);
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
