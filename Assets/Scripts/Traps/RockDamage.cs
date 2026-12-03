using UnityEngine;
using Project.Architecture;

public class RockDamage : MonoBehaviour, IDamager
{
    [SerializeField] int _damage = 25;

    public int Damage => _damage;

    bool _dealt;

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (_dealt)
            return;

        var target = collision.collider.GetComponentInParent<IDamageable>();
        if (target == null)
            return;

        _dealt = true;
        target.TakeDamage(Damage);
    }
}
