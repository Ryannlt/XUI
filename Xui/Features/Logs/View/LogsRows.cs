using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Logs.Client;
using Xui.Shared.Panel.View;

namespace Xui.Features.Logs.View
{
    // The list half of the Logs tab: a header and one line per row, and under a picked row its one-line dropdown of buttons.
    // Kills read like the game's kill feed: killer left with a quick Slay outside the name, marks and weapon in the middle, victim right with a quick Revive.
    public sealed class LogsRows
    {
        private const float HeaderHeight = 30f;
        private const float Time = 76f;
        private const float FeedWeight = 1.5f;
        private const float BadgeWidth = 64f;
        private const float Died = 100f;
        private const float Lost = 70f;
        private const float Channel = 110f;
        private const float Speaker = 220f;
        private const float Event = 80f;
        private const float Platform = 110f;
        private const float AdminName = 170f;
        private const float AdminKind = 90f;
        private const float WhatWeight = 1.6f;
        private const float ReplyWeight = 1.3f;
        private const float RoundId = 70f;
        private const float Started = 90f;
        private const float Length = 90f;
        private const float Half = 0.5f;
        private const int HourMinute = 5;
        private const int EmptyPad = 24;
        private const string TimeFormat = "HH:mm:ss";

        private static readonly Dictionary<LogMode, Column[]> Columns = new()
        {
            { LogMode.Kills, new[] { new Column("Time", Time), new Column("Killer", 0f), new Column(string.Empty, 0f, FeedWeight), new Column("Victim", 0f, 1f, true) } },
            { LogMode.Damage, new[] { new Column("Time", Time), new Column("Player", 0f), new Column(string.Empty, Died), new Column("Lost", Lost), new Column("Cause", 0f) } },
            { LogMode.Chat, new[] { new Column("Time", Time), new Column("Channel", Channel), new Column("Player", Speaker), new Column("Message", 0f) } },
            { LogMode.Joins, new[] { new Column("Time", Time), new Column(string.Empty, Event), new Column("Player", 0f), new Column("Platform", Platform), new Column("Note", 0f) } },
            { LogMode.Admin, new[] { new Column("Time", Time), new Column("Admin", AdminName), new Column(string.Empty, AdminKind), new Column("What", 0f, WhatWeight), new Column("Came back", 0f, ReplyWeight) } },
            { LogMode.Rounds, new[] { new Column("Round", RoundId), new Column("Map", 0f), new Column("Mode", 0f), new Column("Started", Started), new Column("Length", Length), new Column("Winner", 0f) } },
        };

        private readonly LogsKit _kit;
        private readonly Widgets _w;
        private readonly LogsPresenter _presenter;
        private readonly LogsDrop _drop;

        public LogsRows(LogsKit kit, LogsPresenter presenter)
        {
            _kit = kit;
            _w = kit.W;
            _presenter = presenter;
            _drop = new LogsDrop(kit, presenter);
        }

        public ScrollRect Build(Transform screen)
        {
            Header(screen, Columns[_presenter.Mode]);
            GameObject area = _w.Node("Scroll", screen);
            Widgets.Size(area, 0f, 0f).flexibleHeight = 1f;
            ScrollRect scroll = _w.Scroll(area, 0f);
            _w.Column(scroll.content.gameObject, 0f);
            if (_presenter.Mode == LogMode.Rounds) Rounds(scroll.content);
            else Rows(scroll.content);
            return scroll;
        }

        private void Header(Transform screen, Column[] columns)
        {
            GameObject header = _kit.Line(screen, "Header", HeaderHeight);
            _w.Edge(header.transform, Palette.Line, Side.Bottom);
            foreach (Column c in columns)
            {
                TextStyle style = TextStyle.SmallDim.Aligned(c.Right ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft);
                _kit.Cell(header.transform, c.Label.ToUpperInvariant(), c.Width, style, c.Weight);
            }
        }

        private void Rows(Transform list)
        {
            List<LogRow> shown = _presenter.Shown();
            if (shown.Count == 0) Empty(list, EmptyText());
            foreach (LogRow row in shown)
            {
                string key = LogsPresenter.KeyOf(row);
                bool picked = _presenter.Picked == key;
                GameObject line = _kit.Line(list, "Row", Sizes.Row);
                // Only a kill has a dropdown (Ryan, 2026-12-02); the other logs are for reading.
                if (row.Kind == LogKind.Kill) _w.Clickable(line, picked ? Palette.AccentFill : Color.clear, () => _presenter.Pick(key));
                if (row.Has(LogMarks.Teamkill)) Stripe(line.transform);
                Cells(line.transform, row);
                if (picked) _drop.Build(list, row, key);
            }
        }

        private void Cells(Transform line, LogRow row)
        {
            _kit.Cell(line, Clock(row.At), Time, TextStyle.SmallDim);
            switch (row.Kind)
            {
                case LogKind.Kill: Kill(line, row); break;
                case LogKind.Hurt: Hurt(line, row); break;
                case LogKind.Chat: Chat(line, row); break;
                case LogKind.Join:
                case LogKind.Leave: Join(line, row); break;
                default: Admin(line, row); break;
            }
        }

        private void Kill(Transform line, LogRow row)
        {
            Transform killer = Area(line, 1f, TextAnchor.MiddleLeft);
            Quick(killer, row.Actor, LogAction.Slay);
            _kit.Name(killer, row.Actor, 0f, TextAlignmentOptions.MidlineLeft);
            Feed(Area(line, FeedWeight, TextAnchor.MiddleCenter), row);
            Transform victim = Area(line, 1f, TextAnchor.MiddleRight);
            if (row.Target.Id == row.Actor.Id) _kit.Cell(victim, "Themselves", 0f, TextStyle.SmallDim.Aligned(TextAlignmentOptions.MidlineRight));
            else
            {
                _kit.Name(victim, row.Target, 0f, TextAlignmentOptions.MidlineRight);
                Quick(victim, row.Target, LogAction.Revive);
            }
        }

        // The marks, then the weapon and range, centered between the names.
        private void Feed(Transform area, LogRow row)
        {
            foreach (char mark in new[] { LogMarks.Teamkill, LogMarks.Melee, LogMarks.Multicharge })
            {
                if (row.Has(mark)) Badge(area, mark);
            }
            TextMeshProUGUI weapon = _kit.Cell(area, row.Text, 0f, TextStyle.Small.Aligned(TextAlignmentOptions.Center));
            LayoutElement size = weapon.GetComponent<LayoutElement>();
            size.preferredWidth = weapon.GetPreferredValues(row.Text).x;
            size.flexibleWidth = 0f;
            if (row.Number > 0) _kit.Cell(area, $"{row.Number} m", 0f, TextStyle.SmallDim).GetComponent<LayoutElement>().flexibleWidth = 0f;
        }

        private void Hurt(Transform line, LogRow row)
        {
            _kit.Name(line, row.Actor, 0f, TextAlignmentOptions.MidlineLeft);
            bool died = row.Has(LogMarks.Died);
            _kit.Cell(line, died ? "Died" : string.Empty, Died, TextStyle.SmallDim);
            _kit.Cell(line, row.Number.ToString(CultureInfo.InvariantCulture), Lost, died ? TextStyle.Small.Colored(Palette.Accent) : TextStyle.Small);
            _kit.Cell(line, row.Text, 0f, TextStyle.Small);
        }

        private void Chat(Transform line, LogRow row)
        {
            _kit.Cell(line, LogFilters.ChannelLabel(row.Detail), Channel, TextStyle.SmallDim);
            _kit.Name(line, row.Actor, Speaker, TextAlignmentOptions.MidlineLeft);
            _kit.Cell(line, row.Text, 0f, TextStyle.Small);
        }

        private void Join(Transform line, LogRow row)
        {
            bool joined = row.Kind == LogKind.Join;
            _kit.Cell(line, joined ? "Joined" : "Left", Event, joined ? TextStyle.Small.Colored(Palette.Ok) : TextStyle.SmallDim);
            _kit.Name(line, row.Actor, 0f, TextAlignmentOptions.MidlineLeft);
            _kit.Cell(line, row.Text, Platform, TextStyle.SmallDim);
            _kit.Cell(line, row.Detail.Length > 0 ? row.Detail : "-", 0f, row.Detail.Length > 0 ? TextStyle.Small.Colored(Palette.Gold) : TextStyle.SmallDim);
        }

        private void Admin(Transform line, LogRow row)
        {
            (string kind, string reply) = AdminKinds.Parts(row.Detail);
            _kit.Name(line, row.Actor, AdminName, TextAlignmentOptions.MidlineLeft);
            _kit.Cell(line, kind, AdminKind, kind == AdminKinds.Refused ? TextStyle.Small.Colored(Palette.Accent) : TextStyle.SmallDim);
            string what = row.Target.IsKnown ? $"{row.Text}: {row.Target.Name}" : row.Text;
            _kit.Cell(line, what, 0f, TextStyle.Small, WhatWeight);
            _kit.Cell(line, reply.Length > 0 ? reply : "-", 0f, kind == AdminKinds.Refused ? TextStyle.Small.Colored(Palette.Gold) : TextStyle.SmallDim, ReplyWeight);
        }

        private void Rounds(Transform list)
        {
            List<RoundSummary> rounds = _presenter.Data.Rounds;
            if (rounds.Count == 0) Empty(list, "No rounds yet since the server started.");
            for (int i = rounds.Count - 1; i >= 0; i--)
            {
                RoundCells(_kit.Line(list, "Round", Sizes.Row).transform, rounds[i]);
            }
        }

        private void RoundCells(Transform line, RoundSummary round)
        {
            _kit.Cell(line, round.Id.ToString(CultureInfo.InvariantCulture), RoundId, TextStyle.Small);
            _kit.Cell(line, round.Map, 0f, TextStyle.Small);
            _kit.Cell(line, round.Mode, 0f, TextStyle.SmallDim);
            _kit.Cell(line, Clock(round.Start).Substring(0, HourMinute), Started, TextStyle.SmallDim);
            string length = round.End.HasValue ? $"{(int)(round.End.Value - round.Start).TotalMinutes} min" : "Running";
            _kit.Cell(line, length, Length, round.End.HasValue ? TextStyle.Small : TextStyle.SmallDim);
            _kit.Cell(line, round.Winner.Length > 0 ? round.Winner : "-", 0f, TextStyle.Small);
        }

        // A quick button outside a name, or an empty slot of the same width so names line up.
        private void Quick(Transform area, LogPerson person, LogAction action)
        {
            if (!_presenter.May(person, action)) return;

            string key = $"logs/quick/{action}/{person.Id}";
            bool armed = _presenter.IsArmed(key);
            string run = LogsDrop.RunText(action, person.Id, string.Empty);
            _kit.Button(area, armed ? "Confirm" : action.ToString(), armed, () => _presenter.Run(key, run, action == LogAction.Slay), LogsKit.RowButtonHeight);
        }

        private Transform Area(Transform line, float weight, TextAnchor align)
        {
            GameObject area = _w.Node("Area", line);
            LogsKit.Fit(area, 0f, weight);
            _w.Row(area, Sizes.Gap).childAlignment = align;
            return area.transform;
        }

        // TK outlined in Accent, Melee on Raised, Spacing (multicharge) solid Accent, as the mockup marks them.
        private void Badge(Transform area, char mark)
        {
            string text = mark == LogMarks.Teamkill ? "TK" : mark == LogMarks.Melee ? "Melee" : "Spacing";
            Color ink = mark == LogMarks.Teamkill ? Palette.Accent : Palette.Ink;
            Color fill = mark == LogMarks.Teamkill ? Color.clear : mark == LogMarks.Melee ? Palette.Raised : Palette.Accent;
            GameObject box = _w.Node("Mark", area);
            Widgets.Size(box, BadgeWidth, LogsKit.RowButtonHeight);
            _w.Box(box, fill, fill == Color.clear ? ink : Color.clear);
            Widgets.Stretch(_w.Text(box.transform, text, new TextStyle(Sizes.Tiny, ink, TextAlignmentOptions.Center, true)).rectTransform, 0f);
        }

        private void Stripe(Transform row)
        {
            GameObject stripe = _w.Node("Stripe", row);
            stripe.AddComponent<Image>().color = Palette.Accent;
            stripe.AddComponent<LayoutElement>().ignoreLayout = true;
            var rect = (RectTransform)stripe.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(Sizes.Underline, 0f);
            rect.anchoredPosition = new Vector2(Sizes.Underline * Half, 0f);
        }

        private void Empty(Transform list, string text)
        {
            GameObject box = _w.Node("Empty", list);
            _w.Column(box, 0f, new RectOffset(LogsKit.Inset, LogsKit.Inset, EmptyPad, EmptyPad));
            _kit.Note(box.transform, text, TextStyle.SmallDim);
        }

        private string EmptyText()
        {
            if (_presenter.Search.Length > 0 || _presenter.Data.Rows.Count > 0) return "Nothing matches. Clear the search or turn on the chips above.";

            return _presenter.Mode switch
            {
                LogMode.Kills => "No kills in this round.",
                LogMode.Damage => "No one has been hurt lately. Damage is kept a few minutes.",
                LogMode.Chat => "No chat in this round.",
                LogMode.Joins => "No one joined or left in this round.",
                _ => "No admin has done anything in this round.",
            };
        }

        private static string Clock(DateTime at) => at.ToString(TimeFormat, CultureInfo.InvariantCulture);

        private readonly struct Column
        {
            public Column(string label, float width, float weight = 1f, bool right = false)
            {
                Label = label;
                Width = width;
                Weight = weight;
                Right = right;
            }

            public string Label { get; }

            // 0 grows with Weight.
            public float Width { get; }

            public float Weight { get; }

            public bool Right { get; }
        }
    }
}
