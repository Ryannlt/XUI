using System;
using System.Collections.Generic;
using System.Globalization;
using Xui.Shared.Commands;
using Xui.Shared.Game;
using Xui.Shared.Logging;
using Xui.Shared.Players;

namespace Xui.Features.Maps
{
    // Queue checks its own grant, so a group member's panel run reaches it; one adminLog line credits the player in the admin feed and file.
    public sealed class MapsCommands
    {
        public const string Word = "maps";
        public const string QueueWord = "queue";
        public const string ClearWord = "clear";
        public const string Usage = Word + " [" + QueueWord + " <number|" + ClearWord + "> [attacking defending]]";
        private const string AdminLog = "serverAdmin adminLog ";
        private const int NumberAt = 1;
        private const int AttackingAt = 2;
        private const int DefendingAt = 3;

        private readonly MapsState _state;
        private readonly MapsAccess _access;
        private readonly GameConsole _console;
        private readonly PlayerRegistry _players;
        private readonly ModLog _log;

        public MapsCommands(MapsState state, MapsAccess access, (GameConsole Console, PlayerRegistry Players, ModLog Log) game)
        {
            _state = state;
            _access = access;
            _console = game.Console;
            _players = game.Players;
            _log = game.Log;
        }

        public event Action Changed;

        public WordReply Maps(int actorId, string[] words)
        {
            if (words.Length == 0) return List(actorId);
            if (!string.Equals(words[0], QueueWord, StringComparison.OrdinalIgnoreCase) || words.Length <= NumberAt) return WordReply.Refused($"Usage: rc admin {Usage}");

            return Queue(actorId, words);
        }

        private WordReply List(int actorId)
        {
            if (!_access.Of(actorId).Any) return WordReply.Refused("Your group can't change maps.");
            if (_state.Status != ConfigStatus.Found) return WordReply.Refused("XUI hasn't found the server config, so it can't list the rotations.");

            var names = new List<string>();
            foreach (MapRotation rotation in _state.Config.Rotations) names.Add($"{rotation.Number} {MapsRules.TitleOf(rotation)}");
            string now = _state.Current > 0 ? $"Now {_state.Current}" : $"Now {_state.LoadedMap}, not a rotation";
            string next = _state.Rotation(_state.Next) is MapRotation upcoming ? $", next {upcoming.Number}{(_state.Queued != null ? " (queued)" : string.Empty)}" : string.Empty;
            return WordReply.Done($"{now}{next}. Rotations: {string.Join(", ", names)}.");
        }

        private WordReply Queue(int actorId, string[] words)
        {
            if (!_access.MayQueue(actorId)) return WordReply.Refused("Your group can't queue rotations.");
            if (_state.Config.HasMapVoting) return WordReply.Refused("Map voting is on, so the players pick the next map. Queue is off.");
            if (string.Equals(words[NumberAt], ClearWord, StringComparison.OrdinalIgnoreCase)) return Clear(actorId);

            if (!TryRead(words, out QueuedRotation queued, out string error)) return WordReply.Refused(error);

            _state.Queued = queued;
            Audit(actorId, $"queued rotation {queued.Number}{(queued.HasSides ? $", {queued.Attacking} vs {queued.Defending}" : string.Empty)}");
            Changed?.Invoke();
            return WordReply.Done($"Rotation {queued.Number}, {MapsRules.TitleOf(_state.Rotation(queued.Number))}, plays when this round ends.");
        }

        private WordReply Clear(int actorId)
        {
            if (_state.Queued == null) return WordReply.Refused("Nothing is queued.");

            _state.Queued = null;
            Audit(actorId, "cleared the queued rotation");
            Changed?.Invoke();
            return WordReply.Done($"Queue cleared. Rotation {_state.Next} plays next.");
        }

        private bool TryRead(string[] words, out QueuedRotation queued, out string error)
        {
            queued = null;
            MapRotation rotation = int.TryParse(words[NumberAt], NumberStyles.Integer, CultureInfo.InvariantCulture, out int number) ? _state.Rotation(number) : null;
            error = rotation == null ? $"There is no rotation {words[NumberAt]}. The config has {_state.Count}." : string.Empty;
            if (rotation == null) return false;

            queued = new QueuedRotation { Number = number };
            if (words.Length <= AttackingAt) return true;

            error = "Give both factions, or neither.";
            if (words.Length <= DefendingAt) return false;

            error = MapsRules.CheckSides((rotation.Mode, _state.Config.IsFrontlines), (words[AttackingAt], words[DefendingAt]), out (string Attacking, string Defending) sides);
            if (error.Length > 0) return false;

            queued.Attacking = sides.Attacking;
            queued.Defending = sides.Defending;
            return true;
        }

        private void Audit(int actorId, string what)
        {
            string who = _players.Find(actorId)?.Name ?? $"player {actorId}";
            string line = $"XUI: {who} {what}";
            _console.Execute(AdminLog + line.Replace(';', ','));
            _log.Info(line);
        }
    }
}
