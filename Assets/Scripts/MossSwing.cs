using UnityEngine;

public class MossSwing : MonoBehaviour
{
    const int Damage = 20;

    MossGiant _giant;
    bool _used;

    void Awake()
    {
        _giant = GetComponentInParent<MossGiant>();
    }

    public void Arm()
    {
        _used = false;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (_used || _giant == null)
            return;
        if (other.GetComponentInParent<MossGiant>() == _giant)
            return;

        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player == null)
            return;

        _used = true;
        if (PlayerCollector.IsPowered)
        {
            _giant.TakeDamage(999);
            return;
        }

        player.TakeDamage(Damage);
    }
}
