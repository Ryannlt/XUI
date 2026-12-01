using System;
using System.Collections.Generic;
using Holdfast.Modding;
using UnityEngine;
using Xui.Features.Core;
using Xui.Shared.Game;
using Xui.Shared.Players;

namespace Xui.Features.Players.Moves
{
    // XUI's own teleports, rc admin toregiment and rc admin return, moved with the game's IModPlayer.Teleport and checked like any panel command.
    // Every teleport XUI makes or runs remembers where the player stood, which is what Return goes back to, as ULX's return does.
    // Replies name players, never places, so a group member learns nothing about where anyone is.
    public sealed class PlayerMoves
    {
        public const string ToRegimentWord = "toregiment";
        public const string ReturnWord = "return";
        private const string Me = "me";
        private const string Teleport = "teleport";
        private const int TeleportWords = 3;

        // Beside the member, not inside them.
        private static readonly Vector3 Beside = new(1f, 0f, 0f);

        private readonly IModPlayer _control;
        private readonly PlayerQueries _queries;
        private readonly PlayerRegistry _players;
        private readonly CoreAccess _access;
        private readonly Replies _replies;
        private readonly Dictionary<int, Vector3> _returns = new();

        public PlayerMoves(ModContext context, CoreAccess access)
        {
            _control = context.PlayerControl;
            _queries = context.Queries;
            _players = context.Players;
            _access = access;
            _replies = context.Replies;
            _players.IdFreed += id => _returns.Remove(id);
        }

        // A vanilla teleport run from the panel: remember where the moved player stood, before the game moves them.
        public void NoteTeleport(int actorId, string command)
        {
            string[] words = command.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length != TeleportWords || !string.Equals(words[0], Teleport, StringComparison.OrdinalIgnoreCase)) return;

            int moved = words[1] == Me ? actorId : int.TryParse(words[1], out int id) ? id : -1;
            if (moved >= 0 && _queries.TryGetPosition(moved, out Vector3 position)) _returns[moved] = position;
        }

        public void ToRegiment(int actorId, string who)
        {
            int id = IdOf(actorId, who);
            if (!Allowed(actorId, ToRegimentWord, id)) return;

            if (!TryPlace(id, out Placed target)) Say(actorId, $"{NameOf(id)} isn't alive, so they can't be moved. Revive them first.");
            else if (!RegimentSpot.TryFind(target, Others(id), out Vector3 spot)) Say(actorId, $"Nobody alive on {NameOf(id)}'s side to send them to.");
            else Say(actorId, TryMove(id, spot + Beside) ? $"Sent {NameOf(id)} to their regiment." : $"The game didn't move {NameOf(id)}.");
        }

        public void Return(int actorId, string who)
        {
            int id = IdOf(actorId, who);
            if (!Allowed(actorId, ReturnWord, id)) return;

            if (!_returns.TryGetValue(id, out Vector3 back)) Say(actorId, $"{NameOf(id)} hasn't been teleported by XUI, so there's nowhere to return them to.");
            else Say(actorId, TryMove(id, back) ? $"Returned {NameOf(id)}." : $"{NameOf(id)} isn't alive, so they can't be moved.");
        }

        private static int IdOf(int actorId, string who) => who == Me ? actorId : int.TryParse(who, out int parsed) ? parsed : -1;

        private bool Allowed(int actorId, string word, int id)
        {
            if (_players.Find(id) == null)
            {
                Say(actorId, "Nobody on the server has that player id.");
                return false;
            }

            RunVerdict verdict = _access.Check(actorId, $"admin {word} {id}");
            if (!verdict.IsAllowed) Say(actorId, verdict.Refusal);
            return verdict.IsAllowed;
        }

        private bool TryMove(int id, Vector3 to)
        {
            if (_control == null || !_queries.TryGetStatus(id, out QueryServerPlayerStatus status) || !status.Vitals.IsAlive) return false;
            if (!_control.Teleport(id, to)) return false;

            _returns[id] = status.Position;
            return true;
        }

        private bool TryPlace(int id, out Placed placed)
        {
            placed = default;
            if (!_queries.TryGetStatus(id, out QueryServerPlayerStatus status) || !status.Vitals.IsAlive) return false;

            placed = new Placed(id, new SpawnLook(_players.Find(id)?.RegimentTag, status.Faction, status.PlayerClass), status.Position);
            return true;
        }

        private List<Placed> Others(int id)
        {
            var others = new List<Placed>();
            foreach (IPlayer player in _players.All)
            {
                if (player.PlayerId != id && TryPlace(player.PlayerId, out Placed placed)) others.Add(placed);
            }
            return others;
        }

        private string NameOf(int id) => _players.Find(id)?.Name ?? $"Player {id}";

        private void Say(int actorId, string text) => _replies.Send(actorId, text);
    }
}
