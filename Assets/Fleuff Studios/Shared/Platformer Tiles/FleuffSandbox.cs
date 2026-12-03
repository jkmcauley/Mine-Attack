using UnityEngine;
using UnityEngine.Tilemaps;

namespace FleuffStudios.Sandbox
{
    /// <summary>
    /// Handy calls for game code (farming, digging, mining) for the Fleuff Studios platformer tilesets. Smart tiles fix their neighbours by themselves, so
    /// changing a cell is just SetTile:
    ///   ground.SetTile(cell, farmlandTile);   // till into farmland
    ///   ground.SetTile(cell, null);           // dig it out
    /// </summary>
    public static class FleuffSandbox
    {
        /// <summary>The kind of the block at a cell ("G", "F", "S45R"...), or "" when empty or not a smart tile.</summary>
        public static string KindAt(Tilemap map, Vector3Int cell)
        {
            var t = map.GetTile<FleuffSandboxTile>(cell);
            return t == null ? "" : t.kind;
        }

        static readonly string[] Climbable = { "ladder", "rope", "driftwood_ladder", "anchor_chain", "kelp" };

        /// <summary>True for climbable tiles: ladders and ropes (Cozy Sandbox), kelp, anchor chain, driftwood ladder (Underwater Sea).</summary>
        public static bool IsClimbable(Tilemap map, Vector3Int cell)
        {
            var t = map.GetTile(cell);
            if (t == null) return false;
            foreach (var c in Climbable) if (t.name.StartsWith(c + "_")) return true;
            return false;
        }

        /// <summary>The ore or treasure at a cell, or "". Cozy Sandbox: "coal", "iron", "copper", "silver", "gold", "diamond".
        /// Underwater Sea (on the Ores layer): "pearl", "sea_glass", "amethyst", "aquamarine", "gold", "red_coral".</summary>
        public static string OreAt(Tilemap map, Vector3Int cell)
        {
            var t = map.GetTile(cell);
            if (t == null) return "";
            if (t.name.Contains("_ore_")) return t.name.Substring(0, t.name.IndexOf("_ore_"));
            int u = t.name.LastIndexOf('_');
            if (map.name == "Ores" && u > 0 && char.IsDigit(t.name[t.name.Length - 1])) return t.name.Substring(0, u);
            return "";
        }
    }
}
