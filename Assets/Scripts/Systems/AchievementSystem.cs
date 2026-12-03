using UnityEngine;
using Project.Architecture;

public class AchievementSystem : MonoBehaviour
{
    private bool _hasDiedOnce;

    private void OnEnable()
    {
        GameEvents.OnPlayerDeath += UnlockDeathAchievement;
    }

    private void OnDisable()
    {
        GameEvents.OnPlayerDeath -= UnlockDeathAchievement;
    }

    private void UnlockDeathAchievement(int livesRemaining)
    {
        if (_hasDiedOnce)
            return;

        _hasDiedOnce = true;
    }
}
