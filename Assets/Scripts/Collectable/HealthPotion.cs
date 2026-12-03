using System.Collections;
using UnityEngine;

public class HealthPotion : MonoBehaviour, ICollectable
{
    [SerializeField] private bool _drifts;

    bool _used;

    public bool Drifts => _drifts;

    private void OnEnable()
    {
        _used = false;
    }

    public void Collect()
    {
        if (_used)
            return;

        PlayerHealth health = Object.FindFirstObjectByType<PlayerHealth>();
        if (health == null)
            return;

        _used = true;
        health.RestoreToMaximum();
        if (Project.Managers.AudioManager.Instance != null)
            Project.Managers.AudioManager.Instance.PlayHealth();
        StartCoroutine(HideAfterTouch());
    }

    private IEnumerator HideAfterTouch()
    {
        yield return new WaitForFixedUpdate();
        gameObject.SetActive(false);
    }
    
    

}
