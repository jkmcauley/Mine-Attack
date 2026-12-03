using System.Collections.Generic;
using UnityEngine;

namespace FleuffStudios.Sandbox
{
    /// <summary>
    /// A Fleuff Studios platformer tile set (Cozy Sandbox, Underwater Sea...): every tile sprite plus the joining rules the smart tiles use to pick the exact
    /// piece that fits their neighbours (edges, corners, slopes, half-block steps, cave ceilings...).
    /// You never need to edit this. There is one in Data/.
    /// </summary>
    public class FleuffSandboxSet : ScriptableObject
    {
        [Tooltip("Every tile sprite, by tile id.")]
        public Sprite[] sprites = new Sprite[0];
        public string[] tileKinds = new string[0];
        public string[] tileNames = new string[0];
        public bool[] tileCollides = new bool[0];
        [Tooltip("Cave wall tiles: bit 1 N, 2 E, 4 S, 8 W, 16 shadow.")]
        public int[] wallBits = new int[0];
        public string[] ruleKeys = new string[0];
        public int[] ruleValues = new int[0];
        public string[] profileKinds = new string[0];
        [Tooltip("N, E, S, W profile of each kind, four per kind.")]
        public string[] profileSides = new string[0];
        public int[] waterSurfaceFrames = new int[0];
        public int[] waterBodyFrames = new int[0];
        public float waterFps = 5f;
        [Tooltip("Cave wall kinds (e.g. dirt_wall, stone_wall).")]
        public string[] wallKinds = { "dirt_wall", "stone_wall" };
        [Tooltip("Full-block kinds that throw a shadow onto the cave wall below them.")]
        public string[] fullKinds = { "G", "B", "F", "W", "M", "S" };

        Dictionary<string, int> _rules;
        Dictionary<string, int> _profiles;
        Dictionary<string, int> _walls;

        void Build()
        {
            _rules = new Dictionary<string, int>(ruleKeys.Length);
            for (int i = 0; i < ruleKeys.Length; i++) _rules[ruleKeys[i]] = ruleValues[i];
            _profiles = new Dictionary<string, int>();
            for (int i = 0; i < profileKinds.Length; i++) _profiles[profileKinds[i]] = i;
            _walls = new Dictionary<string, int>();
            for (int i = 0; i < tileKinds.Length; i++)
                if (System.Array.IndexOf(wallKinds, tileKinds[i]) >= 0)
                    _walls[tileKinds[i] + "|" + wallBits[i]] = i;
        }

        void OnValidate() { _rules = null; }

        public bool IsBlockKind(string kind)
        {
            if (_rules == null) Build();
            return kind != null && _profiles.ContainsKey(kind);
        }

        /// <summary>The profile ("FULL", "EMPTY" or a shape kind) a block of this kind shows on one side (0 N, 1 E, 2 S, 3 W).</summary>
        public string Profile(string kind, int side)
        {
            if (_rules == null) Build();
            int k;
            return kind != null && _profiles.TryGetValue(kind, out k) ? profileSides[k * 4 + side] : "EMPTY";
        }

        /// <summary>Tile id for a block of `kind` with these neighbour profiles (same fallbacks as the Godot version).</summary>
        public int BlockTile(string kind, string n, string e, string s, string w, int variant)
        {
            if (_rules == null) Build();
            string b = kind + "|" + n + "|" + e + "|" + s + "|" + w + "|";
            int id;
            if (_rules.TryGetValue(b + variant, out id)) return id;
            if (_rules.TryGetValue(b + "0", out id)) return id;
            string[] side = { n, e, s, w };
            string full = kind, empty = kind;
            for (int i = 0; i < 4; i++)
            {
                bool shape = side[i] != "FULL" && side[i] != "EMPTY";
                full += "|" + (shape ? "FULL" : side[i]);
                empty += "|" + (shape ? "EMPTY" : side[i]);
            }
            if (_rules.TryGetValue(full + "|0", out id)) return id;
            if (_rules.TryGetValue(empty + "|0", out id)) return id;
            return -1;
        }

        public int WallTile(string kind, bool n, bool e, bool s, bool w, bool shadow)
        {
            if (_rules == null) Build();
            int bits = (n ? 1 : 0) | (e ? 2 : 0) | (s ? 4 : 0) | (w ? 8 : 0) | (shadow ? 16 : 0);
            int id;
            return _walls.TryGetValue(kind + "|" + bits, out id) ? id : -1;
        }
    }
}
