using UnityEngine;
using Project.Architecture;
using Project.Managers;
using Project.Settings;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    [Header("Health Settings")]
    [SerializeField] private int _maxHealth = 100;
    [SerializeField] private PlayerShield _playerShield;

    private int _currentHealth;
    private int _resolvedFrame = -1;
    private bool _shopBoostApplied;

    public int Current => _currentHealth;
    public int Max => _maxHealth;

    private void Start()
    {
        _currentHealth = _maxHealth;
        GameEvents.TriggerPlayerHealthChanged(_currentHealth, _maxHealth);
    }

    public void TakeDamage(int damageAmount)
    {
        if (_currentHealth <= 0 || damageAmount <= 0 || PlayerCollector.IsPowered)
            return;

        if (_resolvedFrame == Time.frameCount)
            return;

        _resolvedFrame = Time.frameCount;
        if (_playerShield != null && _playerShield.TryBlockHit())
            return;

        int amount = LevelDifficulty.ScalePlayerDamage(damageAmount);
        _currentHealth -= amount;
        _currentHealth = Mathf.Max(_currentHealth, 0);

        GameEvents.TriggerPlayerHealthChanged(_currentHealth, _maxHealth);

        var player = GetComponent<PlayerController>();
        if (_currentHealth == 0)
            Die(player);
        else
            player?.EnterHurt();
    }

    public void RestoreToMaximum()
    {
        if (_currentHealth <= 0)
            return;

        _currentHealth = _maxHealth;
        GameEvents.TriggerPlayerHealthChanged(_currentHealth, _maxHealth);
    }

    public void Revive()
    {
        _currentHealth = _maxHealth;
        GameEvents.TriggerPlayerHealthChanged(_currentHealth, _maxHealth);
    }

    public void LoseLife()
    {
        if (_currentHealth <= 0)
            return;

        _currentHealth = 0;
        GameEvents.TriggerPlayerHealthChanged(_currentHealth, _maxHealth);
        Die(GetComponent<PlayerController>());
    }

    public void ApplyShopBoost()
    {
        if (_shopBoostApplied)
            return;

        _shopBoostApplied = true;
        _maxHealth += 40;
        _currentHealth = _maxHealth;
        GameEvents.TriggerPlayerHealthChanged(_currentHealth, _maxHealth);
    }

    private void Die(PlayerController player)
    {
        int lives = GameManager.Instance != null ? GameManager.Instance.Lives : 3;
        GameEvents.TriggerPlayerDeath(Mathf.Max(0, lives - 1));

        if (player != null)
            player.EnterDeath();
        else if (GameManager.Instance != null)
            GameManager.Instance.ContinueAfterDeath();
        else
            gameObject.SetActive(false);
    }
}
