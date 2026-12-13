using System.Collections.Generic;
using XUIExample.Shared.Panel.Join;
using XUIExample.Shared.Panel.Protocol;

namespace XUIExample.Features.Showcase
{
    // Rows inside rows, for things a player builds: here a patrol with its stops, where each stop can be changed, moved and removed.
    public sealed class ListsPage
    {
        private const int MostStops = 20;

        // Indented only to show what that looks like.
        private const int JoinedStop = 1;

        private readonly ModuleLink _xui;
        private readonly List<string> _stops = new() { "The bridge", "The church", "The hill" };
        private readonly ModuleCommand _add;
        private readonly ModuleCommand _rename;
        private bool _walking;

        public ListsPage(ModuleLink xui)
        {
            _xui = xui;
            _add = ShowcaseFeature.ForTab(xui, "addstop", Add).Text("name", "Place", "Where the patrol goes next.").Button("Add");
            _rename = ShowcaseFeature.ForTab(xui, "renamestop", Rename).Number("stop", "Stop", 1, new Limits(1, MostStops), "Which stop.").Text("name", "Place", "What to call it.").Button("Save");
            ShowcaseFeature.ForTab(xui, "removestop", Remove).Number("stop", "Stop", 1, new Limits(1, MostStops), "Which stop.");
            ShowcaseFeature.ForTab(xui, "walk", _ => _walking = true);
            ShowcaseFeature.ForTab(xui, "preview", call => call.Reply($"The patrol would visit {string.Join(", ", _stops)}."));
            ShowcaseFeature.ForTab(xui, "halt", _ => _walking = false);
            ShowcaseFeature.ForTab(xui, "clearstops", _ => _stops.Clear());
        }

        private void Add(CommandCall call)
        {
            if (call.Text("name").Length == 0) call.Refuse("Type a place first.");
            else if (_stops.Count == MostStops) call.Refuse($"A patrol has at most {MostStops} stops. Remove one first.");
            else _stops.Add(call.Text("name"));
        }

        private void Rename(CommandCall call)
        {
            if (call.Text("name").Length == 0) call.Refuse("Type a place first.");
            else if (TryStop(call, out int stop)) _stops[stop] = call.Text("name");
        }

        private void Remove(CommandCall call)
        {
            if (TryStop(call, out int stop)) _stops.RemoveAt(stop);
        }

        // The list may have changed since this player's page was drawn.
        private bool TryStop(CommandCall call, out int stop)
        {
            stop = (int)call.Number("stop") - 1;
            if (stop < _stops.Count) return true;

            call.Refuse($"There is no stop {stop + 1} any more.");
            return false;
        }

        public PanelPage Build()
        {
            var page = new PanelPage { Page = "Lists", Empty = "The patrol has no stops.", Groups = { new PanelGroup { Name = "Patrols", Entries = { Patrol() } } } };
            if (_walking) page.Status = new PanelStatus { Text = $"Patrol walking, {_stops.Count} stops.", Action = new PanelAction { Label = "Halt", Text = "example halt" } };
            return page;
        }

        // A parent folds its children. Its own buttons come from actions, and lines are listed under its help.
        private PanelEntry Patrol()
        {
            var patrol = new PanelEntry
            {
                Id = "patrol", Label = "Patrol", Meta = $"{_stops.Count} stops", Help = "Walks from stop to stop. Open it to change them.", Open = true,
                Actions = { new PanelAction { Label = "Walk", Text = "example walk" }, new PanelAction { Label = "Clear", Text = "example clearstops", Confirm = true } },
            };
            patrol.Lines.AddRange(_stops);
            for (int i = 0; i < _stops.Count; i++) patrol.Children.Add(Stop(i));
            PanelEntry add = _xui.RowOf(_add);
            (add.Label, add.Kind) = ("Add a stop", EntryKinds.Add);
            patrol.Children.Add(add);
            return patrol;
        }

        // prefix numbers a row, and indent shows one that belongs to the row above; more adds buttons after the main one, and secondary runs the same values another way.
        private PanelEntry Stop(int at)
        {
            PanelEntry row = _xui.RowOf(_rename);
            row.Id = string.Empty;
            (row.Label, row.Prefix, row.Indent) = (_stops[at], (at + 1).ToString(), at == JoinedStop ? 1 : 0);
            row.Command = string.Empty;
            row.Template = $"example renamestop {at + 1} {{name}}";
            row.Options.RemoveAt(0);
            row.Options[0].Value = _stops[at];
            row.Secondary = new PanelAction { Label = "Preview", Text = "example preview" };
            row.More.Add(new PanelAction { Label = "Remove", Text = $"example removestop {at + 1}", Confirm = true });
            return row;
        }
    }
}
