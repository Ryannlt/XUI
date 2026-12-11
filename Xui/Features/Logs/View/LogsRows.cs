using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Logs.Client;
using Xui.Shared.Panel.Kit;

namespace Xui.Features.Logs.View
{
    // The list half of the Logs tab: a header and one line per row, and under a picked row its one-line dropdown of buttons.
    // Kills read like the game's kill feed: killer left with a quick Slay outside the name, marks and weapon in the middle, victim right with a quick Revive.
    public sealed class LogsRows
    {
        private static readonly char[] FeedMarks = { LogMarks.Teamkill, LogMarks.Melee, LogMarks.Multicharge };
        internal const float Time = 76f;
        internal const float FeedWeight = 1.5f;
        private const float BadgeWidth = 84f;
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
        private const float RowButton = 22f;
        private const int HourMinute = 5;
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

        private readonly UiKit _kit;
        private readonly KitParts _w;
        private readonly LogsPresenter _presenter;
        private readonly LogsDrop _drop;

        public LogsRows(UiKit kit, LogsPresenter presenter)
        {
            _kit = kit;
            _w = kit.Parts;
            _presenter = presenter;
            _drop = new LogsDrop(kit, presenter);
        }

        public ScrollRect Build(Transform screen)
        {
            Header(screen, Columns[_presenter.Mode]);
            ScrollRect scroll = _kit.Frames.List(screen);
            if (_presenter.Mode == LogMode.Rounds) Rounds(scroll.content);
            else Rows(scroll.content);
            return scroll;
        }

        private void Header(Transform screen, Column[] columns)
        {
            GameObject header = _kit.Tables.Header(screen);
            foreach (Column c in columns)
            {
                TextStyle style = TextStyle.SmallDim.Aligned(c.Right ? TextAlignmentOptions.Right : TextAlignmentOptions.Left);
                _kit.Tables.Cell(header.transform, new CellSpec(c.Label.ToUpperInvariant(), c.Width, style, c.Weight));
            }
        }

        private void Rows(Transform list)
        {
            List<LogRow> shown = _presenter.Shown();
            if (shown.Count == 0) _kit.Frames.Empty(list, EmptyText());
            foreach (LogRow row in shown)
            {
                string key = LogsPresenter.KeyOf(row);
                bool picked = _presenter.Picked == key;
                GameObject line = _kit.Tables.Line(list, Sizes.Row, KitNames.Row);
                // Only a kill has a dropdown (Ryan, 2026-12-02); the other logs are for reading.
                if (row.Kind == LogKind.Kill) _kit.Tables.Pickable(line, picked, () => _presenter.Pick(key));
                if (row.Has(LogMarks.Teamkill)) _kit.Tables.Stripe(line.transform, Palette.Refused);
                Cells(line.transform, row);
                if (picked) _drop.Build(list, row, key);
            }
        }

        private void Cells(Transform line, LogRow row)
        {
            _kit.Tables.Cell(line, new CellSpec(Clock(row.At), Time, TextStyle.SmallDim));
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
            _kit.Tables.Name(killer, new CellSpec(row.Actor.Name, 0f, TextStyle.Small.Aligned(TextAlignmentOptions.Left)), row.Actor.IsBot);
            Feed(Area(line, FeedWeight, TextAnchor.MiddleCenter), row);
            Transform victim = Area(line, 1f, TextAnchor.MiddleRight);
            if (row.Target.Id == row.Actor.Id) _kit.Tables.Cell(victim, new CellSpec("Themselves", 0f, TextStyle.SmallDim.Aligned(TextAlignmentOptions.Right)));
            else
            {
                _kit.Tables.Name(victim, new CellSpec(row.Target.Name, 0f, TextStyle.Small.Aligned(TextAlignmentOptions.Right)), row.Target.IsBot);
                Quick(victim, row.Target, LogAction.Revive);
            }
        }

        // The marks, then the weapon and range, centered between the names.
        private void Feed(Transform area, LogRow row)
        {
            foreach (char mark in FeedMarks)
            {
                if (row.Has(mark)) Badge(area, mark);
            }
            TextMeshProUGUI weapon = _kit.Tables.Cell(area, new CellSpec(row.Text, 0f, TextStyle.Small.Aligned(TextAlignmentOptions.Center)));
            LayoutElement size = weapon.GetComponent<LayoutElement>();
            size.preferredWidth = KitParts.WidthOf(weapon, row.Text);
            size.flexibleWidth = 0f;
            if (row.Number > 0) _kit.Tables.Cell(area, new CellSpec($"{row.Number} m", 0f, TextStyle.SmallDim)).GetComponent<LayoutElement>().flexibleWidth = 0f;
        }

        private void Hurt(Transform line, LogRow row)
        {
            _kit.Tables.Name(line, new CellSpec(row.Actor.Name, 0f, TextStyle.Small.Aligned(TextAlignmentOptions.Left)), row.Actor.IsBot);
            bool died = row.Has(LogMarks.Died);
            _kit.Tables.Cell(line, new CellSpec(died ? "Died" : string.Empty, Died, TextStyle.SmallDim));
            _kit.Tables.Cell(line, new CellSpec(row.Number.ToString(CultureInfo.InvariantCulture), Lost, died ? TextStyle.Small.Colored(Palette.Refused) : TextStyle.Small));
            _kit.Tables.Cell(line, new CellSpec(row.Text, 0f, TextStyle.Small));
        }

        private void Chat(Transform line, LogRow row)
        {
            _kit.Tables.Cell(line, new CellSpec(LogFilters.ChannelLabel(row.Detail), Channel, TextStyle.SmallDim));
            _kit.Tables.Name(line, new CellSpec(row.Actor.Name, Speaker, TextStyle.Small.Aligned(TextAlignmentOptions.Left)), row.Actor.IsBot);
            _kit.Tables.Cell(line, new CellSpec(row.Text, 0f, TextStyle.Small));
        }

        private void Join(Transform line, LogRow row)
        {
            bool joined = row.Kind == LogKind.Join;
            _kit.Tables.Cell(line, new CellSpec(joined ? "Joined" : "Left", Event, joined ? TextStyle.Small.Colored(Palette.Ok) : TextStyle.SmallDim));
            _kit.Tables.Name(line, new CellSpec(row.Actor.Name, 0f, TextStyle.Small.Aligned(TextAlignmentOptions.Left)), row.Actor.IsBot);
            _kit.Tables.Cell(line, new CellSpec(row.Text, Platform, TextStyle.SmallDim));
            _kit.Tables.Cell(line, new CellSpec(row.Detail.Length > 0 ? row.Detail : "-", 0f, row.Detail.Length > 0 ? TextStyle.Small : TextStyle.SmallDim));
        }

        private void Admin(Transform line, LogRow row)
        {
            (string kind, string reply) = AdminKinds.Parts(row.Detail);
            _kit.Tables.Name(line, new CellSpec(row.Actor.Name, AdminName, TextStyle.Small.Aligned(TextAlignmentOptions.Left)), row.Actor.IsBot);
            _kit.Tables.Cell(line, new CellSpec(kind, AdminKind, kind == AdminKinds.Refused ? TextStyle.Small.Colored(Palette.Refused) : TextStyle.SmallDim));
            string what = row.Target.IsKnown ? $"{row.Text}: {row.Target.Name}" : row.Text;
            _kit.Tables.Cell(line, new CellSpec(what, 0f, TextStyle.Small, WhatWeight));
            _kit.Tables.Cell(line, new CellSpec(reply.Length > 0 ? reply : "-", 0f, kind == AdminKinds.Refused ? TextStyle.Small : TextStyle.SmallDim, ReplyWeight));
        }

        private void Rounds(Transform list)
        {
            List<RoundSummary> rounds = _presenter.Data.Rounds;
            if (rounds.Count == 0) _kit.Frames.Empty(list, "No rounds yet since the server started.");
            for (int i = rounds.Count - 1; i >= 0; i--)
            {
                RoundCells(_kit.Tables.Line(list, Sizes.Row, "Round").transform, rounds[i]);
            }
        }

        private void RoundCells(Transform line, RoundSummary round)
        {
            _kit.Tables.Cell(line, new CellSpec(round.Id.ToString(CultureInfo.InvariantCulture), RoundId, TextStyle.Small));
            _kit.Tables.Cell(line, new CellSpec(round.Map, 0f, TextStyle.Small));
            _kit.Tables.Cell(line, new CellSpec(round.Mode, 0f, TextStyle.SmallDim));
            _kit.Tables.Cell(line, new CellSpec(Clock(round.Start).Substring(0, HourMinute), Started, TextStyle.SmallDim));
            string length = round.End.HasValue ? $"{(int)(round.End.Value - round.Start).TotalMinutes} min" : "Running";
            _kit.Tables.Cell(line, new CellSpec(length, Length, round.End.HasValue ? TextStyle.Small : TextStyle.SmallDim));
            _kit.Tables.Cell(line, new CellSpec(round.Winner.Length > 0 ? round.Winner : "-", 0f, TextStyle.Small));
        }

        // A quick button outside a name, or an empty slot of the same width so names line up.
        private void Quick(Transform area, LogPerson person, LogAction action)
        {
            if (!_presenter.May(person, action)) return;

            string key = action == LogAction.Slay ? $"logs/quick/{action}/{person.Id}" : string.Empty;
            string run = LogsDrop.RunText(action, person.Id, string.Empty);
            _kit.Buttons.Row(area, new ButtonSpec(action.ToString(), () => _presenter.Run(run), false, key), RowButton);
        }

        private Transform Area(Transform line, float weight, TextAnchor align) => Area(_w, line, (weight, align, Sizes.Gap));

        // A share of a kill row, the killer's, the feed's or the victim's; the drop under a picked row splits the same way, so its buttons sit under the names.
        internal static Transform Area(KitParts w, Transform line, (float Weight, TextAnchor Align, float Gap) at)
        {
            GameObject area = w.Node("Area", line);
            KitParts.Share(area, at.Weight, Sizes.Row);
            w.Row(area, at.Gap).childAlignment = at.Align;
            return area.transform;
        }

        // TK in Accent, Melee Dim, Spacing (multicharge) Ink: the word says which, the color only helps.
        private void Badge(Transform area, char mark)
        {
            string text = mark == LogMarks.Teamkill ? "TK" : mark == LogMarks.Melee ? "Melee" : "Spacing";
            Color ink = mark == LogMarks.Teamkill ? Palette.Refused : mark == LogMarks.Melee ? Palette.Dim : Palette.Ink;
            _kit.Tables.Badge(area, (text, ink), BadgeWidth);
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
