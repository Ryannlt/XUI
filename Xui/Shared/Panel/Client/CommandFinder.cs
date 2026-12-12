using System;
using System.Collections.Generic;
using System.Globalization;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Players;

namespace Xui.Shared.Panel.Client
{
    // The Commands tab's player finder and list filters.
    // One picked player fills every command's own Player option, so the panel never lists every player: a few typed letters bring up who matches.
    public sealed class CommandFinder
    {
        public const int MatchesShown = 8;
        public const string TargetOption = "player";
        private const int NoPlayer = -1;

        private int _playerId = NoPlayer;
        private string _playerName = string.Empty;

        public string Search { get; private set; } = string.Empty;

        public bool PlayerCommandsOnly { get; private set; }

        // The Mods chip: only the mods' own pills, which otherwise sit below XUI's twelve.
        public bool ModsOnly { get; private set; }

        // The name goes with the id, since a player who leaves frees their id for the next one to join.
        public void Pick(int playerId, string name)
        {
            _playerId = playerId;
            _playerName = name ?? string.Empty;
        }

        public void Drop() => Pick(NoPlayer, string.Empty);

        public void SetSearch(string text) => Search = (text ?? string.Empty).Trim();

        public void TogglePlayerCommandsOnly() => PlayerCommandsOnly = !PlayerCommandsOnly;

        public void ToggleModsOnly() => ModsOnly = !ModsOnly;

        // The picked player while the page still offers them; one who left, or whom the viewer may no longer act on, drops out.
        public PanelPlayer PlayerOn(PanelPage page) =>
            _playerId == NoPlayer || page == null ? null : page.Players.Find(p => p.Id == _playerId && p.Name == _playerName);

        public string ValueOn(PanelPage page)
        {
            PanelPlayer player = PlayerOn(page);
            return player == null ? string.Empty : IdText(player);
        }

        // A drawn page with any command that takes a player gets the finder bar; a module's pages never have one.
        public static bool Serves(PanelPage page) => page != null && page.Layout.Length == 0 && page.Groups.Exists(g => g.Entries.Exists(TakesPlayer));

        public static bool TakesPlayer(PanelEntry entry) => entry.Options.Exists(o => o.Type == OptionTypes.Player);

        // Only the option named player: Send to player's To and Bot healing's Healed pick their own.
        public static bool Fills(PanelOption option) => option.Type == OptionTypes.Player && option.Name == TargetOption;

        // Every typed word must be in the label, so "bring me" finds Bring to me.
        public bool Lists(PanelEntry entry)
        {
            if (PlayerCommandsOnly && !TakesPlayer(entry)) return false;

            string label = TextFold.Fold(entry.Label);
            foreach (string word in Search.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (!label.Contains(TextFold.Fold(word))) return false;
            }
            return true;
        }

        // The exact id first, then every name or regiment tag holding what was typed, folded as the Players tab folds it.
        public static List<PanelPlayer> Matches(List<PanelPlayer> players, string typed)
        {
            string folded = TextFold.Fold(typed);
            if (folded.Length == 0) return new List<PanelPlayer>();

            string id = typed.Trim();
            List<PanelPlayer> matches = players.FindAll(p => IdText(p) == id);
            matches.AddRange(players.FindAll(p => IdText(p) != id && (TextFold.Fold(p.Name).Contains(folded) || TextFold.Fold(p.Tag).Contains(folded))));
            return matches;
        }

        public static string IdText(PanelPlayer player) => player.Id.ToString(CultureInfo.InvariantCulture);

        public static string LabelOf(PanelPlayer player) => player.Tag.Length > 0 ? $"{player.Tag} {player.Name}" : player.Name;
    }
}
