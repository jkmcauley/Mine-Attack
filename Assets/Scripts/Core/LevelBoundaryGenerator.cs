using UnityEngine;
using UnityEngine.Tilemaps;

public class LevelBoundaryGenerator : MonoBehaviour
{
    [Header("Tilemap References")]
    [SerializeField] private Tilemap _groundTilemap;
    [SerializeField] private TileBase _boundaryTile;

    [Header("Level Dimensions")]
    [SerializeField] private Vector2Int _levelOrigin = new Vector2Int(0, -13);
    [SerializeField] private int _levelWidth = 90;
    [SerializeField] private int _levelHeight = 12;
    [SerializeField] private int _padding = 1;

    private void Start()
    {
        GenerateBoundaries();
    }

    public void GenerateBoundaries()
    {
        if (_groundTilemap == null || _boundaryTile == null)
        {
            Debug.LogError("Boundary Generator: Missing Tilemap or TileBase reference.");
            return;
        }

        int minX = _levelOrigin.x - _padding;
        int minY = _levelOrigin.y - _padding;
        int maxX = _levelOrigin.x + _levelWidth - 1 + _padding;
        int maxY = _levelOrigin.y + _levelHeight - 1 + _padding;

        for (int x = minX; x <= maxX; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                // Sides and floor only. The top row was a grey stone ceiling over the cave.
                if (y == maxY)
                    continue;

                if (x == minX || x == maxX || y == minY)
                {
                    // Tilemaps use Vector3Int to locate specific cells on the grid mathematically
                    Vector3Int tilePosition = new Vector3Int(x, y, 0);

                    // Programmatically paint the tile into the scene
                    _groundTilemap.SetTile(tilePosition, _boundaryTile);
                }
            }
        }
    }
}
