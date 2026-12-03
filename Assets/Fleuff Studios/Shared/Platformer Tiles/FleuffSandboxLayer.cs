using UnityEngine;
using UnityEngine.Tilemaps;

namespace FleuffStudios.Sandbox
{
    /// <summary>
    /// Put this on your cave wall Tilemap and add your Ground and Stone Tilemaps to Block Layers: the walls then get
    /// a soft shadow under the rock above, and update by themselves when you paint or dig the ground.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Tilemap))]
    public class FleuffSandboxLayer : MonoBehaviour
    {
        [Tooltip("The block Tilemaps in front of these cave walls (Ground, Stone).")]
        public Tilemap[] blockLayers = new Tilemap[0];

        Tilemap _walls;

        void OnEnable()
        {
            _walls = GetComponent<Tilemap>();
            Tilemap.tilemapTileChanged += OnTilesChanged;
            _walls.RefreshAllTiles();
        }

        void OnDisable() { Tilemap.tilemapTileChanged -= OnTilesChanged; }

        void OnValidate()
        {
#if UNITY_EDITOR
            // refresh just after OnValidate (changing tiles inside it isn't allowed)
            UnityEditor.EditorApplication.delayCall += () => { if (this != null && _walls != null) _walls.RefreshAllTiles(); };
#endif
        }

        void OnTilesChanged(Tilemap map, Tilemap.SyncTile[] tiles)
        {
            if (_walls == null || System.Array.IndexOf(blockLayers, map) < 0) return;
            foreach (var t in tiles)
            {
                _walls.RefreshTile(t.position);
                _walls.RefreshTile(t.position + Vector3Int.down);
            }
        }
    }
}
