using FleuffStudios.Sandbox;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Shared solid-tile rules for player mining and enemy burrow.
/// </summary>
public static class MineableTiles
{
    static bool _groundReady;

    public static bool IsMineable(Tilemap map, Vector3Int cell, out bool solid)
    {
        solid = false;
        if (map == null || map.GetTile(cell) == null || FleuffSandbox.IsClimbable(map, cell))
            return false;

        FleuffSandboxTile smart = map.GetTile<FleuffSandboxTile>(cell);
        if (smart != null && smart.type == FleuffSandboxTile.TileType.Water)
            return false;

        solid = map.GetComponent<TilemapCollider2D>() != null;
        if (smart == null && !solid)
            return false;

        if (smart == null && map.GetColliderType(cell) == Tile.ColliderType.None && FleuffSandbox.OreAt(map, cell) == "")
            return false;

        return true;
    }

    public static bool TryAt(Vector2 world, out Tilemap map, out Vector3Int cell)
    {
        map = null;
        cell = default;
        Tilemap[] maps = Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
        bool foundSolid = false;

        for (int i = 0; i < maps.Length; i++)
        {
            Tilemap candidateMap = maps[i];
            if (candidateMap == null)
                continue;

            Vector3Int candidate = candidateMap.WorldToCell(world);
            if (!IsMineable(candidateMap, candidate, out bool solid))
                continue;

            if (map != null && foundSolid)
                continue;

            map = candidateMap;
            cell = candidate;
            foundSolid = solid;
            if (solid)
                return true;
        }

        return map != null;
    }

    public static void Clear(Tilemap map, Vector3Int cell)
    {
        if (map == null || map.GetTile(cell) == null)
            return;

        map.SetTileFlags(cell, TileFlags.None);
        map.SetColor(cell, Color.white);
        map.SetTile(cell, null);
        ClearOreOverlay(map, cell);
        map.RefreshTile(cell + Vector3Int.up);
        map.RefreshTile(cell + Vector3Int.down);
        map.RefreshTile(cell + Vector3Int.left);
        map.RefreshTile(cell + Vector3Int.right);
    }

    public static void Wear(Tilemap map, Vector3Int cell, float amount)
    {
        if (map == null || map.GetTile(cell) == null)
            return;

        map.SetTileFlags(cell, TileFlags.None);
        map.SetColor(cell, Color.Lerp(Color.white, new Color(0.55f, 0.42f, 0.32f), Mathf.Clamp01(amount)));
    }

    public static void RestoreColor(Tilemap map, Vector3Int cell)
    {
        if (map == null || map.GetTile(cell) == null)
            return;

        map.SetTileFlags(cell, TileFlags.None);
        map.SetColor(cell, Color.white);
    }

    /// <summary>
    /// Moves solid, non-water tilemaps onto the Ground layer so enemy probes ignore the player, water, and other enemies.
    /// </summary>
    public static void UseGroundLayer()
    {
        if (_groundReady)
            return;

        int ground = LayerMask.NameToLayer("Ground");
        if (ground < 0)
            return;

        Tilemap[] maps = Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
        if (maps.Length == 0)
            return;

        _groundReady = true;
        int mask = 1 << ground;
        Camera[] cameras = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] != null)
                cameras[i].cullingMask |= mask;
        }

        for (int i = 0; i < maps.Length; i++)
        {
            Tilemap map = maps[i];
            if (map == null || map.gameObject.layer != 0 || IsWaterMap(map))
                continue;

            TilemapCollider2D collider = map.GetComponent<TilemapCollider2D>();
            if (collider == null || !collider.enabled || collider.isTrigger)
                continue;

            map.gameObject.layer = ground;
        }
    }

    static void ClearOreOverlay(Tilemap broken, Vector3Int cell)
    {
        Tilemap[] maps = Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
        for (int i = 0; i < maps.Length; i++)
        {
            if (maps[i] == null || maps[i] == broken)
                continue;

            if (FleuffSandbox.OreAt(maps[i], cell) == "")
                continue;

            maps[i].SetTile(cell, null);
        }
    }

    static bool IsWaterMap(Tilemap map)
    {
        int waterLayer = LayerMask.NameToLayer("Water");
        if (waterLayer >= 0 && map.gameObject.layer == waterLayer)
            return true;

        if (map.name.IndexOf("water", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return true;

        int seen = 0;
        int water = 0;
        int scanned = 0;
        foreach (Vector3Int pos in map.cellBounds.allPositionsWithin)
        {
            if (++scanned > 4000)
                break;

            FleuffSandboxTile smart = map.GetTile<FleuffSandboxTile>(pos);
            if (smart == null)
                continue;

            seen++;
            if (smart.type == FleuffSandboxTile.TileType.Water)
                water++;

            if (seen >= 24)
                break;
        }

        return seen > 0 && water * 2 >= seen;
    }
}
