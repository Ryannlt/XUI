using System;
using UnityEngine;

namespace Xui.Shared.Game
{
    // Server callbacks only the logs read, raised by the host adapter as they come; reasons and channels arrive as their enum names.
    public sealed class GameFeed
    {
        // Killer id, victim id, the EntityHealthChangedReason name, the weapon or object named by the game.
        public event Action<int, int, string, string> Killed;

        // Player id, health before, health after, the EntityHealthChangedReason name.
        public event Action<int, float, float, string> Hurt;

        // Player id, the TextChatChannel name, the text.
        public event Action<int, string, string> Chatted;

        // Two players whose melee met: a block or a clash.
        public event Action<int, int> MeleeMet;

        // Player id, what they typed, what came back, whether it ran.
        public event Action<int, string, string, bool> RcRan;

        public event Action<int> RcLoggedIn;

        // The winning faction's name and the reason's name.
        public event Action<string, string> RoundEnded;

        // Owner id and the horse; -1 for a riderless horse.
        public event Action<int, GameObject> HorseSpawned;

        public void OnKilled(int killerId, int victimId, string reason, string details) => Killed?.Invoke(killerId, victimId, reason, details);

        public void OnHurt(int playerId, float oldHp, float newHp, string reason) => Hurt?.Invoke(playerId, oldHp, newHp, reason);

        public void OnChat(int playerId, string channel, string text) => Chatted?.Invoke(playerId, channel, text);

        public void OnMeleeMet(int first, int second) => MeleeMet?.Invoke(first, second);

        public void OnRc(int playerId, string input, string output, bool success) => RcRan?.Invoke(playerId, input, output, success);

        public void OnRcLogin(int playerId) => RcLoggedIn?.Invoke(playerId);

        public void OnRoundEnded(string winner, string reason) => RoundEnded?.Invoke(winner, reason);

        public void OnHorseSpawned(int ownerId, GameObject horse) => HorseSpawned?.Invoke(ownerId, horse);
    }
}
