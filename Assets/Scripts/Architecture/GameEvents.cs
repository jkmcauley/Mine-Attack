using System;
using UnityEngine;

namespace Project.Architecture
{
    public static class GameEvents
    {
        // Broadcasts current health and maximum health.
        public static event Action<int, int> OnPlayerHealthChanged;
        public static event Action<int> OnPlayerScoreChanged;

        // Lives remaining after the player loses a life.
        public static event Action<int> OnPlayerDeath;

        public static void TriggerPlayerHealthChanged(int currentHealth, int maxHealth)
        {
            OnPlayerHealthChanged?.Invoke(currentHealth, maxHealth);
        }
        public static void TriggerPlayerScoreChanged(int currentScore)
        {
            OnPlayerScoreChanged?.Invoke(currentScore);
        }

        public static void TriggerPlayerDeath(int livesRemaining)
        {
            OnPlayerDeath?.Invoke(livesRemaining);
        }
    }
}
