using System.Collections.Generic;
using UnityEngine;
using Xui.Features.Logs.Client;
using Xui.Shared.Panel.View;

namespace Xui.Features.Logs.View
{
    // A picked row's dropdown: one line of compact buttons in the row's tint, with no notes, labels or names (Ryan, 2026-12-02).
    // A kill's buttons sit under the people they act on: the killer's discipline and Slay left, both at once in the middle, the victim's revives right.
    public sealed class LogsDrop
    {
        private const float DropHeight = 38f;
        private const float Time = 76f;
        private const float FeedWeight = 1.5f;
        private const int DropPad = 4;
        private const float ButtonGap = 3f;
        private const string Teamkilling = "Teamkilling";
        private const string Multicharge = "Multicharge";
        private const string RuleBreak = "Rule break";

        private readonly LogsKit _kit;
        private readonly Widgets _w;
        private readonly LogsPresenter _presenter;

        public LogsDrop(LogsKit kit, LogsPresenter presenter)
        {
            _kit = kit;
            _w = kit.W;
            _presenter = presenter;
        }

        public void Build(Transform list, LogRow row, string key)
        {
            GameObject line = Line(list);
            _kit.Cell(line.transform, string.Empty, Time, TextStyle.SmallDim);
            Buttons(Area(line.transform, 1f, TextAnchor.MiddleLeft), new RowTarget(row.Actor, ReasonOf(row)), new[] { LogAction.Warn, LogAction.Kick, LogAction.Ban, LogAction.Slay });
            Both(Area(line.transform, FeedWeight, TextAnchor.MiddleCenter), row, key);
            if (row.Target.Id != row.Actor.Id) Buttons(Area(line.transform, 1f, TextAnchor.MiddleRight), new RowTarget(row.Target, RuleBreak), new[] { LogAction.Revive, LogAction.ToRegiment });
        }

        private static string ReasonOf(LogRow row)
        {
            if (row.Has(LogMarks.Teamkill)) return Teamkilling;
            return row.Has(LogMarks.Multicharge) ? Multicharge : RuleBreak;
        }

        private void Buttons(Transform area, RowTarget target, IEnumerable<LogAction> actions)
        {
            foreach (LogAction action in actions)
            {
                if (!_presenter.May(target.Person, action) || (action == LogAction.ToRegiment && !_presenter.May(target.Person, LogAction.Revive))) continue;

                string key = $"logs/drop/{action}/{target.Person.Id}";
                bool armed = _presenter.IsArmed(key);
                _kit.Button(area, armed ? "Confirm" : LabelOf(action), armed, () => Press(key, action, target));
            }
        }

        private void Press(string key, LogAction action, RowTarget target)
        {
            switch (action)
            {
                case LogAction.Ban: _presenter.OpenBanForm(target.Person); break;
                default: _presenter.Run(key, RunText(action, target.Person.Id, target.Reason), action == LogAction.Kick || action == LogAction.Slay); break;
            }
        }

        // Who a button acts on, and the reason a warn or kick gives them.
        private readonly struct RowTarget
        {
            public RowTarget(LogPerson person, string reason)
            {
                Person = person;
                Reason = reason;
            }

            public LogPerson Person { get; }

            public string Reason { get; }
        }

        // Slay the killer and revive the victim in one run, asked twice.
        private void Both(Transform area, LogRow row, string rowKey)
        {
            if (row.Target.Id == row.Actor.Id || !_presenter.May(row.Actor, LogAction.Slay) || !_presenter.May(row.Target, LogAction.Revive)) return;

            string key = $"logs/both/{rowKey}";
            bool armed = _presenter.IsArmed(key);
            string run = $"serverAdmin slay {row.Actor.Id}; serverAdmin revive {row.Target.Id}";
            _kit.Button(area, armed ? "Confirm" : "Slay killer and revive victim", armed, () => _presenter.Run(key, run, true));
        }

        public static string RunText(LogAction action, int id, string reason) => action switch
        {
            LogAction.Warn => $"admin warn {id} {reason}",
            LogAction.Kick => $"admin kick {id} {reason}",
            LogAction.Slay => $"serverAdmin slay {id}",
            LogAction.Revive => $"serverAdmin revive {id}",
            LogAction.ToRegiment => $"serverAdmin revive {id}; admin toregiment {id}",
            _ => string.Empty,
        };

        private static string LabelOf(LogAction action) => action switch
        {
            LogAction.ToRegiment => "Revive + Reg TP",
            _ => action.ToString(),
        };

        private GameObject Line(Transform list)
        {
            GameObject line = _kit.Line(list, "Actions", DropHeight, new RectOffset(LogsKit.Inset, LogsKit.Inset, DropPad, DropPad));
            _w.Box(line, Palette.Raised, Color.clear);
            return line;
        }

        private Transform Area(Transform line, float weight, TextAnchor align)
        {
            GameObject area = _w.Node("Area", line);
            LogsKit.Fit(area, 0f, weight);
            _w.Row(area, ButtonGap).childAlignment = align;
            return area.transform;
        }
    }
}
