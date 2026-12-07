using System;
using System.Collections.Generic;
using UnityEngine;
using Xui.Shared.Game;
using Xui.Shared.Players;

namespace Xui.Features.Logs
{
    // Who is on horseback, for the multicharge mark: a cavalry class whose own horse stands where they do.
    // The server has no mounted flag, so a rider counts as mounted while their horse is within a few meters; a rider whose horse the game never reported counts by class alone.
    public sealed class Horses : IDisposable
    {
        private const float SaddleMeters = 3f;
        private static readonly string[] CavalryWords = { "Hussar", "Dragoon", "Cuirassier", "Lancer", "Cavalry", "Uhlan" };

        private readonly Dictionary<int, GameObject> _horses = new();
        private readonly GameFeed _feed;
        private readonly PlayerRegistry _players;
        private readonly PlayerQueries _queries;

        public Horses(GameFeed feed, PlayerRegistry players, PlayerQueries queries)
        {
            _feed = feed;
            _players = players;
            _queries = queries;
            _feed.HorseSpawned += OnHorseSpawned;
            _players.IdFreed += Forget;
        }

        public void Dispose()
        {
            _feed.HorseSpawned -= OnHorseSpawned;
            _players.IdFreed -= Forget;
        }

        public static bool IsCavalryClass(string className)
        {
            foreach (string word in CavalryWords)
            {
                if (className.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }

        public bool IsMounted(int playerId)
        {
            IPlayer player = _players.Find(playerId);
            if (player?.Spawn == null || !player.IsAlive || !IsCavalryClass(player.Spawn.PlayerClass.ToString())) return false;
            if (!_horses.TryGetValue(playerId, out GameObject horse)) return true;

            return horse != null && _queries.TryGetPosition(playerId, out Vector3 at) && (horse.transform.position - at).sqrMagnitude <= SaddleMeters * SaddleMeters;
        }

        private void OnHorseSpawned(int ownerId, GameObject horse)
        {
            if (ownerId >= 0 && horse != null) _horses[ownerId] = horse;
        }

        private void Forget(int playerId) => _horses.Remove(playerId);
    }
}
