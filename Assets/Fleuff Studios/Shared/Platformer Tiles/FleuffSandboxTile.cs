using UnityEngine;
using UnityEngine.Tilemaps;

namespace FleuffStudios.Sandbox
{
    /// <summary>
    /// A smart platformer tile (Fleuff Studios Cozy Sandbox, Underwater Sea...). Paint it like any tile: it turns into the exact piece that fits its neighbours
    /// (grass edges, corners, slopes, half-block steps, the grass under a slope, farmland beside grass, cave
    /// ceilings, cave wall edges, the water surface...). Collision shapes come with every piece.
    /// </summary>
    [CreateAssetMenu(menuName = "Fleuff Studios/Sandbox Smart Tile", fileName = "New Sandbox Tile")]
    public class FleuffSandboxTile : TileBase
    {
        public enum TileType { Block, CaveWall, Water }

        public FleuffSandboxSet set;
        public TileType type = TileType.Block;
        [Tooltip("Block kind, e.g. G, B, S, slopes (G45R ...), half blocks (GH ...). Cave walls: e.g. dirt_wall, stone_wall, " +
                 "sand_wall, rock_wall. Water: water. Each pack's README lists its kinds.")]
        public string kind = "G";
        [Tooltip("Sprite shown in the Tile Palette.")]
        public Sprite previewSprite;
        [Tooltip("Looks like the normal tile, but the player can pass through it.")]
        public bool noCollider;

        static readonly Vector3Int[] Sides = { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };

        /// <summary>The grass texture variant for a cell (4 textures, spread so neighbours differ).</summary>
        public static int Variant(Vector3Int c)
        {
            int y = -c.y; // same pattern as the Godot version (its rows count downwards)
            int m = ((y * c.x) % 5 + 5) % 5;
            return (((y * 7 + c.x * 13 + m) % 4) + 4) % 4;
        }

        public override void RefreshTile(Vector3Int position, ITilemap tilemap)
        {
            tilemap.RefreshTile(position);
            foreach (var d in Sides) tilemap.RefreshTile(position + d);
        }

        public int TileId(Vector3Int p, ITilemap tilemap)
        {
            if (set == null) return -1;
            switch (type)
            {
                case TileType.Block:
                    {
                        var s = new string[4];
                        for (int i = 0; i < 4; i++)
                        {
                            var n = tilemap.GetTile<FleuffSandboxTile>(p + Sides[i]);
                            s[i] = n != null && n.type == TileType.Block ? set.Profile(n.kind, i) : "EMPTY";
                        }
                        return set.BlockTile(kind, s[0], s[1], s[2], s[3], kind == "G" ? Variant(p) : 0);
                    }
                case TileType.CaveWall:
                    {
                        var same = new bool[4];
                        for (int i = 0; i < 4; i++)
                        {
                            var n = tilemap.GetTile<FleuffSandboxTile>(p + Sides[i]);
                            same[i] = n != null && n.type == TileType.CaveWall && n.kind == kind;
                        }
                        bool open = true, rockAbove = false;
                        var layer = tilemap.GetComponent<FleuffSandboxLayer>();
                        if (layer != null)
                            foreach (var bl in layer.blockLayers)
                            {
                                if (bl == null) continue;
                                if (bl.GetTile(p) != null) open = false;
                                var above = bl.GetTile<FleuffSandboxTile>(p + Vector3Int.up);
                                if (above != null && System.Array.IndexOf(set.fullKinds, above.kind) >= 0) rockAbove = true;
                            }
                        return set.WallTile(kind, same[0], same[1], same[2], same[3], open && rockAbove);
                    }
                default:
                    {
                        var up = tilemap.GetTile<FleuffSandboxTile>(p + Vector3Int.up);
                        bool surface = up == null || up.type != TileType.Water;
                        var frames = surface ? set.waterSurfaceFrames : set.waterBodyFrames;
                        return frames.Length > 0 ? frames[0] : -1;
                    }
            }
        }

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            int id = TileId(position, tilemap);
            tileData.sprite = id >= 0 && id < set.sprites.Length ? set.sprites[id] : previewSprite;
            tileData.color = Color.white;
            tileData.transform = Matrix4x4.identity;
            tileData.flags = TileFlags.LockTransform | TileFlags.LockColor;
            tileData.colliderType = !noCollider && id >= 0 && set.tileCollides[id] ? Tile.ColliderType.Sprite : Tile.ColliderType.None;
        }

        public override bool GetTileAnimationData(Vector3Int position, ITilemap tilemap, ref TileAnimationData tileAnimationData)
        {
            if (type != TileType.Water || set == null) return false;
            var up = tilemap.GetTile<FleuffSandboxTile>(position + Vector3Int.up);
            bool surface = up == null || up.type != TileType.Water;
            var frames = surface ? set.waterSurfaceFrames : set.waterBodyFrames;
            var sprites = new Sprite[frames.Length];
            for (int i = 0; i < frames.Length; i++) sprites[i] = set.sprites[frames[i]];
            tileAnimationData.animatedSprites = sprites;
            tileAnimationData.animationSpeed = set.waterFps;
            tileAnimationData.animationStartTime = 0f;
            return sprites.Length > 1;
        }
    }
}
