using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Shared.Panel.Client;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.View
{
    // Find a player, in the Commands tab's top bar and in a command's Player option: a field whose matches drop down while the player types, eight at most.
    // Once picked, the player shows as a chip with an X; the bar's chip reads Acting on, as in the mockup.
    public sealed class PlayerFinder
    {
        private const string Hint = "Find a player: name, tag or id";
        private const string SearchHint = "Search commands, Enter";
        private const string ActingOn = "Acting on";
        private const float FieldWidth = 300f;
        private const float IdWidth = 40f;
        private const int MatchPadX = 12;
        private const int MatchPadY = 6;

        private readonly UiKit _kit;
        private readonly KitParts _w;
        private readonly Popup _popup;
        private readonly PanelPresenter _presenter;

        public PlayerFinder(UiKit kit, PanelPresenter presenter)
        {
            _kit = kit;
            _w = kit.Parts;
            _popup = kit.Popup;
            _presenter = presenter;
        }

        // Above the columns, on a page with commands that take a player: the player they act on, then the command search.
        public void Bar(Transform body, PanelPage page)
        {
            if (!CommandFinder.Serves(page)) return;

            Transform bar = _kit.Frames.Bar(body, "Finder");
            PanelPlayer target = _presenter.Target();
            if (target != null) _w.Text(_kit.Choices.Taken(bar, CommandFinder.LabelOf(target), _presenter.DropTarget).transform, ActingOn, TextStyle.SmallDim).transform.SetAsFirstSibling();
            else KitParts.Size(Field(bar, page, p => _presenter.PickTarget(p.Id, p.Name)), FieldWidth, Sizes.Control).flexibleWidth = 0f;
            _kit.Fields.Text(bar, new FieldSpec(_presenter.Finder.Search, SearchHint), _presenter.SearchCommands);
        }

        // The command's own Player option is the bar's player; any other (Send to player's To) keeps its own pick.
        public void Option(OptionContext ctx)
        {
            if (CommandFinder.Fills(ctx.Option)) Target(ctx);
            else Own(ctx);
        }

        private void Target(OptionContext ctx)
        {
            PanelPlayer target = _presenter.Target();
            if (target != null) _kit.Choices.Taken(ctx.Control, Described(target), _presenter.DropTarget);
            else Field(ctx.Control, ctx.Page, p => _presenter.PickTarget(p.Id, p.Name));
        }

        private void Own(OptionContext ctx)
        {
            string value = _presenter.ValueOf(ctx.Entry, ctx.Option);
            PanelPlayer chosen = value.Length == 0 ? null : ctx.Page.Players.Find(p => CommandFinder.IdText(p) == value);
            if (chosen != null) _kit.Choices.Taken(ctx.Control, Described(chosen), () => Choose(ctx, string.Empty));
            else Field(ctx.Control, ctx.Page, p => Choose(ctx, CommandFinder.IdText(p)));
        }

        private void Choose(OptionContext ctx, string value)
        {
            _presenter.SetValue(ctx.Entry, ctx.Option, value);
            _presenter.Refresh();
        }

        private static string Described(PanelPlayer player) => $"{CommandFinder.LabelOf(player)} ({player.Id})";

        // Enter picks the only match; with several, the player clicks one.
        private GameObject Field(Transform parent, PanelPage page, Action<PanelPlayer> picked)
        {
            TMP_InputField field = _kit.Fields.Text(parent, new FieldSpec(string.Empty, Hint), null);
            var anchor = (RectTransform)field.transform;
            _kit.Fields.Typed(field, text => ShowMatches(anchor, CommandFinder.Matches(page.Players, text), picked));
            _kit.Fields.Submitted(field, text =>
            {
                List<PanelPlayer> matches = CommandFinder.Matches(page.Players, text);
                if (matches.Count == 1) picked(matches[0]);
            });
            return field.gameObject;
        }

        // Typing nothing closes the list; typing on refills the open one in place, so the field keeps its caret.
        private void ShowMatches(RectTransform anchor, List<PanelPlayer> matches, Action<PanelPlayer> picked)
        {
            TMP_InputField field = anchor.GetComponent<TMP_InputField>();
            if (field.text.Trim().Length == 0)
            {
                _popup.Close();
                return;
            }
            RectTransform list = _popup.Refill(anchor);
            if (list == null) return;

            for (int i = 0; i < matches.Count && i < CommandFinder.MatchesShown; i++) Match(list, matches[i], picked);
            if (matches.Count == 0) Note(list, "Nobody matches. Try part of the name, the tag or the id.");
            else if (matches.Count > CommandFinder.MatchesShown) Note(list, $"{matches.Count - CommandFinder.MatchesShown} more, keep typing");
            _popup.Fit();
        }

        private void Match(Transform list, PanelPlayer player, Action<PanelPlayer> picked)
        {
            GameObject row = _w.Node("Match", list);
            _w.Row(row, Sizes.Gap, new RectOffset(MatchPadX, MatchPadX, MatchPadY, MatchPadY)).childAlignment = TextAnchor.MiddleLeft;
            _w.Hoverable(row, () =>
            {
                _popup.Close();
                picked(player);
            });
            KitParts.Size(_w.Text(row.transform, CommandFinder.IdText(player), TextStyle.SmallDim).gameObject, IdWidth, 0f);
            KitParts.Grow(_w.Text(row.transform, player.Name, TextStyle.Body).gameObject, 0f);
        }

        private void Note(Transform list, string text)
        {
            GameObject row = _w.Node("Note", list);
            _w.Column(row, 0f, new RectOffset(MatchPadX, MatchPadX, MatchPadY, MatchPadY));
            _w.Paragraph(row.transform, text, TextStyle.SmallDim);
        }
    }
}
