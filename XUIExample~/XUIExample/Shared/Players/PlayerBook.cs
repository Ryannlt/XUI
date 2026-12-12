using System;
using System.Collections.Generic;
using Holdfast.Modding;
using XUIExample.Shared.Panel.Protocol;

namespace XUIExample.Shared.Players
{
    // Who is on the server, from the join, spawn and leave callbacks. Bots never join, so they aren't in it.
    public sealed class PlayerBook
    {
        private readonly Dictionary<int, PanelPlayer> _players = new();

        public ICollection<int> Ids => _players.Keys;

        public List<PanelPlayer> All => new(_players.Values);

        public bool Has(int playerId) => _players.ContainsKey(playerId);

        public string NameOf(int playerId) => _players.TryGetValue(playerId, out PanelPlayer player) ? player.Name : string.Empty;

        // The game's name already starts with the regiment tag, as "[45e] Hal" with the tag "[45e]", and XUI puts the tag in front itself.
        public void OnJoined(int playerId, string name, string tag)
        {
            string start = $"{tag} ";
            string bare = !string.IsNullOrEmpty(tag) && name.StartsWith(start, StringComparison.Ordinal) ? name.Substring(start.Length) : name;
            _players[playerId] = new PanelPlayer { Id = playerId, Name = bare, Tag = tag ?? string.Empty };
        }

        public void OnSpawned(int playerId, FactionCountry faction, PlayerClass playerClass)
        {
            if (!_players.TryGetValue(playerId, out PanelPlayer player)) return;

            player.Faction = faction.ToString();
            player.PlayerClass = playerClass.ToString();
        }

        // Ids are reused, so nothing about this player may stay for the next one.
        public void OnLeft(int playerId) => _players.Remove(playerId);
    }
}
