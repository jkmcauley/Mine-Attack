using Project.Architecture;
using Project.Managers;
using UnityEngine;

public class MinecartPatrol : MonoBehaviour, IDamager
{
    [SerializeField, Min(0f)] private float _distance = 2f;
    [SerializeField, Min(0f)] private float _speed = 1.5f;
    [SerializeField, Min(0)] private int _damage = 10;

    private Vector3 _startPosition;
    private float _distanceTraveled;

    public int Damage => _damage;

    private void Awake()
    {
        _startPosition = transform.localPosition;
    }

    private void Update()
    {
        if (GameManager.WaitingToStart || _distance <= 0f)
            return;

        _distanceTraveled += _speed * Time.deltaTime;
        float offset = Mathf.PingPong(_distanceTraveled, _distance);
        transform.localPosition = _startPosition + Vector3.right * offset;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null)
            return;

        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player == null)
            return;

        player.TakeDamage(_damage);
    }
}
