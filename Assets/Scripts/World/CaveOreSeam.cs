using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Paints a few gold tiles on the open rock around each sleeping cave goblin, so the pocket looks worth mining.
/// </summary>
public class CaveOreSeam : MonoBehaviour
{
    [SerializeField] private TileBase[] _gold;
    [SerializeField] private int _tilesPerCave = 4;
    [SerializeField] private int _reach = 6;

    private void Start()
    {
        if (_gold == null || _gold.Length == 0)
            return;

        Tilemap ores = GetComponent<Tilemap>();
        List<Tilemap> solid = SolidMaps();
        if (ores == null || solid.Count == 0)
            return;

        EnemyController[] enemies = Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
        for (int i = 0; i < enemies.Length; i++)
        {
            EnemyController enemy = enemies[i];
            if (enemy == null || !enemy.SleepsUntilSeen)
                continue;

            PaintAround(ores, solid, enemy.transform.position);
        }
    }

    private void PaintAround(Tilemap ores, List<Tilemap> solid, Vector3 world)
    {
        Vector3Int feet = solid[0].WorldToCell(world + Vector3.up * 0.15f);
        Vector3Int air = HasRock(solid, feet) ? feet + Vector3Int.up : feet;
        if (HasRock(solid, air))
            air += Vector3Int.up;

        var spots = new List<Vector3Int>();
        AddWall(spots, solid, air, -1);
        AddWall(spots, solid, air, 1);
        AddCeiling(spots, solid, air);

        int count = Mathf.Min(_tilesPerCave, spots.Count);
        for (int i = 0; i < count; i++)
        {
            if (ores.GetTile(spots[i]) != null)
                continue;

            TileBase tile = _gold[i % _gold.Length];
            if (tile != null)
                ores.SetTile(spots[i], tile);
        }
    }

    private void AddWall(List<Vector3Int> spots, List<Tilemap> solid, Vector3Int air, int direction)
    {
        for (int step = 1; step <= _reach; step++)
        {
            int x = air.x + direction * step;
            Vector3Int face = new Vector3Int(x, air.y, 0);
            if (!HasRock(solid, face))
                continue;

            spots.Add(face);
            Vector3Int upper = face + Vector3Int.up;
            if (HasRock(solid, upper))
                spots.Add(upper);
            return;
        }
    }

    private static void AddCeiling(List<Vector3Int> spots, List<Tilemap> solid, Vector3Int air)
    {
        for (int step = 1; step <= 3; step++)
        {
            Vector3Int face = new Vector3Int(air.x, air.y + step, 0);
            if (!HasRock(solid, face))
                continue;

            spots.Add(face);
            return;
        }
    }

    private static bool HasRock(List<Tilemap> solid, Vector3Int cell)
    {
        for (int i = 0; i < solid.Count; i++)
        {
            if (solid[i] != null && solid[i].GetTile(cell) != null)
                return true;
        }

        return false;
    }

    private static List<Tilemap> SolidMaps()
    {
        var maps = new List<Tilemap>();
        Tilemap[] found = Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
        for (int i = 0; i < found.Length; i++)
        {
            Tilemap map = found[i];
            if (map == null || map.name == "Ores" || map.name == "Decor" || map.name == "Water")
                continue;

            TilemapCollider2D collider = map.GetComponent<TilemapCollider2D>();
            if (collider != null && collider.enabled && !collider.isTrigger)
                maps.Add(map);
        }

        return maps;
    }
}
