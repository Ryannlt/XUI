using System.Collections.Generic;
using XUIExample.Shared.Panel.Join;
using XUIExample.Shared.Panel.Protocol;
using XUIExample.Shared.Players;

namespace XUIExample.Features.Greeter
{
    // The small mod: three commands and three settings, with no tab of its own. Copy this one when that is all your mod needs.
    public sealed class GreeterFeature
    {
        private const string NameMark = "{name}";

        private readonly ModuleLink _xui;
        private readonly ModuleSetting _onSpawn;
        private readonly ModuleSetting _text;
        private readonly ModuleSetting _delay;
        private readonly PlayerBook _players;
        private readonly HashSet<int> _greeted = new();
        private readonly Dictionary<int, float> _dueAt = new();
        private float _now;

        public GreeterFeature(ModuleLink xui, PlayerBook players)
        {
            _xui = xui;
            _players = players;
            xui.Command("greet", "Greet a player", call => GreetOne(call, call.Player("player")))
                .Describe("Sends one player the greeting set in Settings, Mods.").Player("player", "Player", "Who gets the greeting.").Button("Greet");
            xui.Command("greetall", "Greet everyone", GreetAll)
                .Describe("Sends the greeting to every player on the server.").Button("Greet all", confirm: true);
            xui.Command("mine", "Show my greeting", call => GreetOne(call, call.PlayerId))
                .Describe("Shows you the greeting new players get.").Button("Show").For(ModuleAccess.Everyone);

            _onSpawn = xui.Switch("onspawn", "Greet on spawn", true, "Greets each player the first time they spawn on a map.");
            _text = xui.Text("text", "Greeting", "Welcome, {name}.", "What the player reads. {name} becomes their name.");
            _delay = xui.Number("delay", "Delay", 3, new Limits(0, 30), "How long after the spawn the greeting shows.").Unit("s");
        }

        // Ids are reused, so nothing about this player may stay for the next one.
        public void OnLeft(int playerId)
        {
            _greeted.Remove(playerId);
            _dueAt.Remove(playerId);
        }

        // Bots spawn too, but only players are in the book.
        public void OnSpawned(int playerId)
        {
            if (_onSpawn.IsOn && _players.Has(playerId) && _greeted.Add(playerId)) _dueAt[playerId] = _now + (float)_delay.Number;
        }

        public void Tick(float seconds)
        {
            _now = seconds;
            if (_dueAt.Count == 0) return;

            foreach (int playerId in new List<int>(_dueAt.Keys))
            {
                if (_dueAt[playerId] > seconds) continue;

                _dueAt.Remove(playerId);
                Greet(playerId);
            }
        }

        private void GreetOne(CommandCall call, int playerId)
        {
            if (!_players.Has(playerId))
            {
                call.Refuse($"Nobody on the server has the id {playerId}.");
                return;
            }

            Greet(playerId);
            call.Reply($"Greeted {_players.NameOf(playerId)}.");
        }

        private void GreetAll(CommandCall call)
        {
            foreach (int playerId in _players.Ids) Greet(playerId);
            call.Reply($"Greeted {_players.Ids.Count} players.");
        }

        private void Greet(int playerId) => _xui.Tell(playerId, _text.Value.Replace(NameMark, _players.NameOf(playerId)));
    }
}
