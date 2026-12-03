using System.Collections;
using System.Collections.Generic;
using FleuffStudios.Sandbox;
using UnityEngine;
using UnityEngine.Tilemaps;

public class WaterPoolDrain : MonoBehaviour
{
    const float FadeDuration = 2.4f;

    static readonly HashSet<string> Draining = new HashSet<string>();
    static readonly Vector3Int[] Neighbors =
    {
        Vector3Int.up,
        Vector3Int.down,
        Vector3Int.left,
        Vector3Int.right
    };

    Tilemap _map;
    readonly List<Vector3Int> _cells = new List<Vector3Int>();
    readonly List<SpriteRenderer> _fakes = new List<SpriteRenderer>();
    GameObject _leak;

    public static void TryStart(PlayerController player, Tilemap broken, Vector3Int mined)
    {
        if (player == null || broken == null)
            return;

        Tilemap[] maps = Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
        var seeds = new List<Vector3Int>();
        Tilemap waterMap = null;
        for (int i = 0; i < maps.Length; i++)
        {
            Tilemap map = maps[i];
            if (map == null)
                continue;

            Vector3Int floor = mined + Vector3Int.up;
            if (!IsWater(map, floor))
                continue;

            waterMap = map;
            if (!seeds.Contains(floor))
                seeds.Add(floor);
        }

        if (waterMap == null || seeds.Count == 0)
            return;

        var pool = new List<Vector3Int>();
        var seen = new HashSet<Vector3Int>();
        var queue = new Queue<Vector3Int>(seeds);
        while (queue.Count > 0)
        {
            Vector3Int cell = queue.Dequeue();
            if (!seen.Add(cell) || !IsWater(waterMap, cell))
                continue;

            string key = Key(waterMap, cell);
            if (Draining.Contains(key))
                continue;

            pool.Add(cell);
            for (int n = 0; n < Neighbors.Length; n++)
                queue.Enqueue(cell + Neighbors[n]);
        }

        if (pool.Count == 0)
            return;

        for (int i = 0; i < pool.Count; i++)
            Draining.Add(Key(waterMap, pool[i]));

        var host = new GameObject("Water Pool Drain");
        var drain = host.AddComponent<WaterPoolDrain>();
        drain.Begin(player.WaterLeakPrefab, waterMap, pool, waterMap.GetCellCenterWorld(mined));
    }

    void Begin(GameObject leakPrefab, Tilemap map, List<Vector3Int> cells, Vector3 leakPoint)
    {
        _map = map;
        _cells.AddRange(cells);

        TilemapRenderer tileRenderer = map.GetComponent<TilemapRenderer>();
        for (int i = 0; i < _cells.Count; i++)
        {
            Vector3Int cell = _cells[i];
            Sprite sprite = map.GetSprite(cell);
            map.SetTile(cell, null);

            if (sprite == null)
                continue;

            var fake = new GameObject("Fading Water");
            fake.transform.SetParent(transform, false);
            fake.transform.position = map.GetCellCenterWorld(cell);
            var renderer = fake.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            if (tileRenderer != null)
            {
                renderer.sortingLayerID = tileRenderer.sortingLayerID;
                renderer.sortingOrder = tileRenderer.sortingOrder;
            }

            _fakes.Add(renderer);
        }

        if (leakPrefab != null)
        {
            _leak = Instantiate(leakPrefab, leakPoint, Quaternion.Euler(90f, 0f, 0f));
            _leak.transform.localScale = Vector3.one * 0.1f;
        }

        StartCoroutine(Fade());
    }

    IEnumerator Fade()
    {
        float elapsed = 0f;
        while (elapsed < FadeDuration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Clamp01(1f - elapsed / FadeDuration);
            for (int i = 0; i < _fakes.Count; i++)
            {
                if (_fakes[i] == null)
                    continue;

                Color color = _fakes[i].color;
                color.a = alpha;
                _fakes[i].color = color;
            }

            yield return null;
        }

        RevealPotions();

        if (_leak != null)
        {
            ParticleSystem[] systems = _leak.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < systems.Length; i++)
                systems[i].Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Destroy(_leak, 0.6f);
        }

        for (int i = 0; i < _cells.Count; i++)
            Draining.Remove(Key(_map, _cells[i]));

        Destroy(gameObject);
    }

    void RevealPotions()
    {
        if (_map == null)
            return;

        HealthPotion[] potions = Object.FindObjectsByType<HealthPotion>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        for (int i = 0; i < potions.Length; i++)
        {
            HealthPotion potion = potions[i];
            if (potion == null || potion.Drifts || potion.gameObject.activeSelf)
                continue;

            Vector3 position = potion.transform.position;
            if (!CoversCell(position) && !NearDrainedCell(position))
                continue;

            potion.gameObject.SetActive(true);
        }
    }

    bool CoversCell(Vector3 position)
    {
        return _cells.Contains(_map.WorldToCell(position));
    }

    bool NearDrainedCell(Vector3 position)
    {
        const float maxDistance = 0.5f;
        float maxSqr = maxDistance * maxDistance;
        for (int i = 0; i < _cells.Count; i++)
        {
            Vector3 center = _map.GetCellCenterWorld(_cells[i]);
            Vector3 delta = position - center;
            delta.z = 0f;
            if (delta.sqrMagnitude <= maxSqr)
                return true;
        }

        return false;
    }

    static bool IsWater(Tilemap map, Vector3Int cell)
    {
        FleuffSandboxTile tile = map.GetTile<FleuffSandboxTile>(cell);
        return tile != null && tile.type == FleuffSandboxTile.TileType.Water;
    }

    static string Key(Tilemap map, Vector3Int cell)
    {
        return map.GetInstanceID() + ":" + cell.x + ":" + cell.y;
    }
}
