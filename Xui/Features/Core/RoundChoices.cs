using System;
using System.Collections.Generic;
using Holdfast.Modding;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Players;
using Xui.Shared.Rounds;

namespace Xui.Features.Core
{
    // Narrows the Commands page's lists to this round before it goes out: faction pickers offer the map's two sides, and a bot's tag offers the regiments on the server.
    // Until the first round's details arrive the lists stay whole.
    public sealed class RoundChoices
    {
        private const string Draw = "None";

        public static readonly (string Entry, string Option)[] FactionPickers =
        {
            ("Spawn at", "faction"), ("Spawn one bot", "faction"), ("Spawn identical bots", "faction"), ("Spawn horses", "faction"), ("End round", "faction"),
        };

        public static readonly (string Entry, string Option) TagPicker = ("Spawn one bot", "tag");

        private readonly RoundTracker _round;
        private readonly PlayerRegistry _players;

        // Each picker's full list, kept on its first narrowing so a new round narrows from it again.
        private readonly Dictionary<PanelOption, List<PanelChoice>> _whole = new();

        public RoundChoices(RoundTracker round, PlayerRegistry players)
        {
            _round = round;
            _players = players;
        }

        public void Apply(PanelPage page)
        {
            RoundInfo round = _round.Current;
            if (round.AttackingFaction != FactionCountry.None)
            {
                foreach ((string entry, string option) in FactionPickers) Narrow(Find(page, entry, option), round);
            }
            PanelOption tag = Find(page, TagPicker.Entry, TagPicker.Option);
            if (tag != null) tag.Values = TagChoices(_players.All);
        }

        public static List<PanelChoice> TagChoices(IEnumerable<IPlayer> players)
        {
            var choices = new List<PanelChoice> { new() { Value = string.Empty, Label = "No tag" } };
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (IPlayer player in players)
            {
                string tag = player.RegimentTag ?? string.Empty;
                if (tag.Length > 0 && seen.Add(tag)) choices.Add(new PanelChoice { Value = tag, Label = tag });
            }
            return choices;
        }

        private void Narrow(PanelOption option, RoundInfo round)
        {
            if (option == null) return;
            if (!_whole.TryGetValue(option, out List<PanelChoice> whole)) _whole[option] = whole = option.Values;

            var sides = new[] { round.AttackingFaction.ToString(), round.DefendingFaction.ToString() };
            List<PanelChoice> narrowed = whole.FindAll(c => Array.Exists(sides, s => string.Equals(s, c.Value, StringComparison.OrdinalIgnoreCase)));
            if (narrowed.Count == 0) return;

            option.Values = whole.FindAll(c => c.Value == Draw || narrowed.Contains(c));
            if (option.Value.Length > 0 && !option.Values.Exists(c => c.Value == option.Value)) option.Value = sides[0];
        }

        public static PanelOption Find(PanelPage page, string entry, string option)
        {
            foreach (PanelGroup group in page.Groups)
            {
                PanelEntry found = group.Entries.Find(e => e.Label == entry);
                if (found != null) return found.Options.Find(o => o.Name == option);
            }
            return null;
        }
    }
}
