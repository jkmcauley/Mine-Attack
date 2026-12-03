using UnityEngine;
using Project.Architecture;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private int _health = 50;

    private EnemyController _controller;

    private void Awake()
    {
        _controller = GetComponent<EnemyController>();
    }

    public void TakeDamage(int damageAmount)
    {
        if (_controller != null)
        {
            _controller.TakeDamage(damageAmount);
            return;
        }

        _health -= damageAmount;

        if (_health <= 0)
            Destroy(gameObject);
    }
}
