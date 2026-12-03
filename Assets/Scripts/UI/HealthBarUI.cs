using UnityEngine;
using UnityEngine.UI;
using Project.Architecture;
using UIHealthAlchemy;

public class HealthBarUI : MonoBehaviour
{
    [SerializeField] HealthBarLogic _bar;
    [SerializeField] Image _ekg;

    private Material _ekgMaterial;
    private bool _alive = true;

    private void Awake()
    {
        if (_bar == null)
            _bar = GetComponent<HealthBarLogic>();

        if (_ekg == null)
        {
            var screen = transform.Find("screen");
            if (screen != null)
                _ekg = screen.GetComponent<Image>();
        }

        if (_ekg != null)
        {
            _ekgMaterial = _ekg.material;
            _ekgMaterial.SetFloat("_Playing", 1f);
        }
    }

    private void OnEnable()
    {
        GameEvents.OnPlayerHealthChanged += UpdateHealthVisuals;
        GameEvents.OnPlayerDeath += StopEkg;
        SyncFromPlayer();
    }

    private void OnDisable()
    {
        GameEvents.OnPlayerHealthChanged -= UpdateHealthVisuals;
        GameEvents.OnPlayerDeath -= StopEkg;
    }

    private void Start()
    {
        SyncFromPlayer();
    }

    private void SyncFromPlayer()
    {
        PlayerHealth health = FindAnyObjectByType<PlayerHealth>();
        if (health == null || health.Max <= 0)
        {
            Apply(1f);
            return;
        }

        UpdateHealthVisuals(health.Current, health.Max);
    }

    private void UpdateHealthVisuals(int currentHealth, int maxHealth)
    {
        if (maxHealth <= 0)
            return;

        Apply((float)currentHealth / maxHealth);

        if (currentHealth > 0)
            PlayEkg();
        else
            StopEkg();
    }

    private void PlayEkg()
    {
        if (_ekgMaterial == null)
            return;

        _alive = true;
        _ekgMaterial.SetFloat("_Playing", 1f);
    }

    private void StopEkg(int livesRemaining = 0)
    {
        if (!_alive || _ekgMaterial == null)
            return;

        _alive = false;
        _ekgMaterial.SetFloat("_FreezeTime", Time.timeSinceLevelLoad);
        _ekgMaterial.SetFloat("_Playing", 0f);
    }

    private void Apply(float amount)
    {
        if (_bar != null)
            _bar.Value = Mathf.Clamp01(amount);
    }
}
