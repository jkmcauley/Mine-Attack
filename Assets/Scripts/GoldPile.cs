using UnityEngine;
using Project.Managers;

public class GoldPile : MonoBehaviour, ICollectable
{
    const int Points = 2000;

    bool _taken;

    void OnTriggerEnter2D(Collider2D other)
    {
        TryCollect(other);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        TryCollect(other);
    }

    void TryCollect(Collider2D other)
    {
        if (other == null || other.GetComponentInParent<PlayerController>() == null)
            return;

        Collect();
    }

    public void Collect()
    {
        if (_taken)
            return;

        _taken = true;
        if (GameManager.Instance != null)
            GameManager.Instance.AddScore(Points, transform.position, "gold");

        Destroy(gameObject);
    }
}
