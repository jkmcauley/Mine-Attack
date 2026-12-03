using System.Collections;
using UnityEngine;

public class WormTunnelTrigger : MonoBehaviour
{
    [SerializeField] private SpawnManager _spawner;
    [SerializeField] private float _delay = 2f;
    [SerializeField] private float _repeat = 60f;

    private bool _started;

    private void Reset()
    {
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box != null)
            box.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_started || _spawner == null)
            return;
        if (other.GetComponentInParent<PlayerController>() == null)
            return;

        _started = true;
        StartCoroutine(SpawnLoop());
    }

    private IEnumerator SpawnLoop()
    {
        yield return new WaitForSeconds(_delay);
        while (true)
        {
            _spawner.SpawnWorm(transform.position);
            yield return new WaitForSeconds(_repeat);
        }
    }
}
