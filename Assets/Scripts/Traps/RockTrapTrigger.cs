using System.Collections;
using UnityEngine;
using Project.Managers;

public class RockTrapTrigger : MonoBehaviour
{
    [SerializeField] Transform _spawnPoint;
    [SerializeField] GameObject _godRayPrefab;
    [SerializeField] GameObject _fallStonePrefab;
    [SerializeField] float _fallDelay = 2f;

    static readonly Color RayBrown = new Color(0.55f, 0.32f, 0.14f, 1f);

    bool _used;

    void Reset()
    {
        var box = GetComponent<BoxCollider2D>();
        if (box != null)
            box.isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (_used)
            return;
        if (other.GetComponentInParent<PlayerController>() == null)
            return;

        _used = true;
        var box = GetComponent<BoxCollider2D>();
        if (box != null)
            box.enabled = false;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayRockslide();

        StartCoroutine(Fall());
    }

    IEnumerator Fall()
    {
        Vector3 point = _spawnPoint != null ? _spawnPoint.position : transform.position;
        GameObject ray = SpawnRay(point);

        yield return new WaitForSeconds(_fallDelay);

        GameObject stone = null;
        if (_fallStonePrefab != null)
        {
            stone = Instantiate(_fallStonePrefab, point, Quaternion.identity);
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayBoulder();
        }

        if (ray != null)
            StartCoroutine(RemoveWhenRayFinishes(ray));
        if (stone != null)
            StartCoroutine(RemoveWhenStoneLands(stone));
    }

    GameObject SpawnRay(Vector3 point)
    {
        if (_godRayPrefab == null)
            return null;

        // The cone emits along local forward. The prefab is pitched 45 degrees, so another
        // 45 degrees of pitch aims that axis straight down.
        var ray = Instantiate(_godRayPrefab, point, Quaternion.Euler(90f, 0f, 0f));
        var systems = ray.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < systems.Length; i++)
        {
            var main = systems[i].main;
            main.loop = false;
            Color color = main.startColor.color;
            color.r = RayBrown.r;
            color.g = RayBrown.g;
            color.b = RayBrown.b;
            main.startColor = color;
            systems[i].Play(true);
        }

        return ray;
    }

    IEnumerator RemoveWhenRayFinishes(GameObject ray)
    {
        var systems = ray.GetComponentsInChildren<ParticleSystem>(true);
        float limit = 12f;
        while (limit > 0f)
        {
            bool alive = false;
            for (int i = 0; i < systems.Length; i++)
            {
                if (systems[i] != null && systems[i].IsAlive(true))
                {
                    alive = true;
                    break;
                }
            }

            if (!alive)
                break;

            limit -= Time.deltaTime;
            yield return null;
        }

        if (ray != null)
            Destroy(ray);
    }

    IEnumerator RemoveWhenStoneLands(GameObject stone)
    {
        var body = stone.GetComponent<Rigidbody2D>();
        float limit = 8f;
        bool fell = false;
        while (limit > 0f && body != null)
        {
            if (body.linearVelocity.sqrMagnitude > 0.25f)
                fell = true;
            if (fell && body.linearVelocity.sqrMagnitude < 0.02f)
                break;

            limit -= Time.deltaTime;
            yield return null;
        }

        yield return new WaitForSeconds(1.5f);
        if (stone != null)
            Destroy(stone);
    }
}
