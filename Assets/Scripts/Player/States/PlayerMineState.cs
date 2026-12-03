using System.Collections.Generic;
using FleuffStudios.Sandbox;
using UnityEngine;
using UnityEngine.Tilemaps;
using Project.Architecture;
using Project.Managers;

public class PlayerMineState : PlayerState
{
    private const int HitsToBreak = 3;
    private const float SwingReach = 2.4f;
    private const float HeadHeight = 2.45f;

    private static readonly Dictionary<string, int> Damage = new Dictionary<string, int>();
    private static Sprite[] _crackSprites;
    private static SpriteRenderer _crackOverlay;

    private bool _hitThisSwing;
    private bool _hitLoose;
    private bool _soundThisSwing;
    private bool _aimHigh;
    private bool _hasTarget;
    private Tilemap _targetMap;
    private Vector3Int _targetCell;

    public PlayerMineState(PlayerController player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        _hitThisSwing = false;
        _hitLoose = false;
        _soundThisSwing = false;
        _hasTarget = false;
        Aim(player.MineHighInput);
        if (!_hasTarget && LooseOre.InFront(player))
        {
            if (player.Anim != null)
                player.Anim.Play("Mine", 0, 0f);
        }

        _hitLoose = LooseOre.Strike(player);
    }

    public override void Exit()
    {
        if (player.Anim != null)
            player.Anim.SetBool("MineHigh", false);

        if (AudioManager.Instance != null)
            AudioManager.Instance.StopMining();

        _aimHigh = false;
        _soundThisSwing = false;
        base.Exit();
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (!player.MineInput)
        {
            stateMachine.ChangeState(player.IsGrounded() ? player.StateForCurrentMove() : player.JumpState);
            return;
        }

        if (!_hitLoose)
            _hitLoose = LooseOre.Strike(player);

        if (player.Anim == null)
            return;

        AnimatorStateInfo swing = player.Anim.GetCurrentAnimatorStateInfo(0);
        bool overhead = swing.IsName("MineHigh");
        if (!overhead && !swing.IsName("Mine"))
            return;

        float time = Mathf.Repeat(swing.normalizedTime, 1f);
        float resetBefore = overhead ? 0.25f : 0.35f;
        if (time < resetBefore)
        {
            if (!_soundThisSwing)
            {
                _soundThisSwing = true;
                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlayMining();
            }

            _hitThisSwing = false;
            Aim(player.MineHighInput);
            return;
        }

        _soundThisSwing = false;

        float hitStart = overhead ? 0.45f : 0.4f;
        float hitEnd = overhead ? 0.85f : 0.7f;
        if (_hitThisSwing || time < hitStart || time > hitEnd)
            return;

        if (!_hasTarget)
            return;

        _hitThisSwing = true;
        if (_hasTarget)
            Strike(_targetMap, _targetCell);
    }

    public override void PhysicsUpdate()
    {
        if (player.RB == null)
            return;

        // Star power still lets the player walk out of a held mine swing.
        if (PlayerCollector.IsPowered && Mathf.Abs(player.InputX) > 0.1f)
        {
            player.RB.linearVelocity = new Vector2(player.InputX * player.BaseSpeed, player.RB.linearVelocity.y);
            return;
        }

        player.RB.linearVelocity = new Vector2(0f, player.RB.linearVelocity.y);
    }

    private void Aim(bool preferHigh)
    {
        if (!TrySelect(preferHigh, out Tilemap map, out Vector3Int cell, out bool high))
        {
            _hasTarget = false;
            return;
        }

        _hasTarget = true;
        _targetMap = map;
        _targetCell = cell;

        if (player.Anim == null)
            return;

        string stateName = high ? "MineHigh" : "Mine";
        if (high == _aimHigh && player.Anim.GetCurrentAnimatorStateInfo(0).IsName(stateName))
            return;

        _aimHigh = high;
        _hitThisSwing = false;
        player.Anim.SetBool("MineHigh", high);
        player.Anim.Play(stateName, 0, 0f);
    }

    private void Strike(Tilemap map, Vector3Int cell)
    {
        if (map == null || map.GetTile(cell) == null)
            return;

        if (PlayerCollector.IsPowered)
        {
            Damage.Remove(CellKey(map, cell));
            HideCrack(map, cell);
            AwardOre(map, cell);
            BreakAllAt(map, cell);
            WaterPoolDrain.TryStart(player, map, cell);
            return;
        }

        string key = CellKey(map, cell);
        int hitsNeeded = player.HasMiningBoost ? 1 : HitsToBreak;
        int hits = Damage.TryGetValue(key, out int previous) ? previous + 1 : 1;
        Damage[key] = hits;

        if (hits >= hitsNeeded)
        {
            Damage.Remove(key);
            HideCrack(map, cell);
            AwardOre(map, cell);
            MineableTiles.Clear(map, cell);
            WaterPoolDrain.TryStart(player, map, cell);
            return;
        }

        map.SetTileFlags(cell, TileFlags.None);
        float worn = hits / (float)hitsNeeded;
        map.SetColor(cell, Color.Lerp(Color.white, new Color(0.55f, 0.42f, 0.32f), worn));
        ShowCrack(map, cell, hits - 1);
    }

    private bool TrySelect(bool preferHigh, out Tilemap map, out Vector3Int cell, out bool high)
    {
        map = null;
        cell = default;
        high = false;

        Transform sprite = player.Anim != null ? player.Anim.transform : player.transform;
        int facing = sprite.localScale.x < 0f ? -1 : 1;
        Vector2 pivot = sprite.position;
        Tilemap[] maps = Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None);

        // Half-tile steps so the band from the waist up to the head is not skipped.
        const float heightStart = 0.35f;
        const float heightEnd = 3.7f;
        const float heightStep = 0.45f;
        int heightCount = Mathf.FloorToInt((heightEnd - heightStart) / heightStep) + 1;
        float bestLow = float.PositiveInfinity;
        float bestHigh = float.PositiveInfinity;
        bool lowSolid = false;
        bool highSolid = false;
        Tilemap lowMap = null;
        Tilemap highMap = null;
        Vector3Int lowCell = default;
        Vector3Int highCell = default;

        for (int h = 0; h < heightCount; h++)
        {
            Vector2 origin = pivot + new Vector2(0.2f * facing, heightStart + h * heightStep);
            for (float distance = 0.2f; distance <= SwingReach; distance += 0.2f)
            {
                Vector2 point = origin + Vector2.right * facing * distance;
                for (int i = 0; i < maps.Length; i++)
                {
                    if (!TryMineable(maps[i], pivot, facing, point, out Vector3Int candidate, out bool solid))
                        continue;

                    float tileHeight = maps[i].GetCellCenterWorld(candidate).y - pivot.y;
                    bool overhead = tileHeight >= HeadHeight;
                    if (overhead)
                    {
                        bool closer = distance < bestHigh - 0.05f;
                        bool sameButSolid = Mathf.Abs(distance - bestHigh) <= 0.05f && solid && !highSolid;
                        if (!closer && !sameButSolid)
                            continue;

                        bestHigh = distance;
                        highSolid = solid;
                        highMap = maps[i];
                        highCell = candidate;
                    }
                    else
                    {
                        bool closer = distance < bestLow - 0.05f;
                        bool sameButSolid = Mathf.Abs(distance - bestLow) <= 0.05f && solid && !lowSolid;
                        if (!closer && !sameButSolid)
                            continue;

                        bestLow = distance;
                        lowSolid = solid;
                        lowMap = maps[i];
                        lowCell = candidate;
                    }
                }
            }
        }

        ConsiderOreUnderfoot(pivot, ref bestLow, ref lowSolid, ref lowMap, ref lowCell, ref bestHigh, ref highSolid, ref highMap, ref highCell);

        bool haveLow = lowMap != null;
        bool haveHigh = highMap != null;
        if ((preferHigh && haveHigh) || (!haveLow && haveHigh))
        {
            map = highMap;
            cell = highCell;
            high = true;
            return true;
        }

        if (!haveLow)
            return false;

        map = lowMap;
        cell = lowCell;
        return true;
    }

    private static bool TryMineable(Tilemap map, Vector2 pivot, int facing, Vector2 point, out Vector3Int cell, out bool solid)
    {
        cell = default;
        solid = false;
        if (map == null)
            return false;

        cell = map.WorldToCell(point);
        Vector3Int stand = map.WorldToCell(pivot);
        if ((cell.x - stand.x) * facing <= 0)
            return false;

        return MineableTiles.IsMineable(map, cell, out solid);
    }

    // The swing looks ahead, so ore in the tile under the feet is only reachable from here.
    // The bottom row stays put: it is the floor of the cave, and it has no ore.
    private void ConsiderOreUnderfoot(
        Vector2 pivot,
        ref float bestLow,
        ref bool lowSolid,
        ref Tilemap lowMap,
        ref Vector3Int lowCell,
        ref float bestHigh,
        ref bool highSolid,
        ref Tilemap highMap,
        ref Vector3Int highCell)
    {
        Collider2D body = player.GetComponent<Collider2D>();
        if (body == null)
            return;

        Vector2 probe = new Vector2(body.bounds.center.x, body.bounds.min.y - 0.06f);
        if (!MineableTiles.TryAt(probe, out Tilemap stood, out Vector3Int feet))
            return;

        int top = feet.y + 4;
        for (int y = feet.y; y <= top; y++)
        {
            Vector3Int at = new Vector3Int(feet.x, y, 0);
            if (!CellHasOre(at))
                continue;

            if (y == feet.y && !RestsAboveBottom(stood, at))
                continue;

            Vector3 world = stood.GetCellCenterWorld(at);
            if (!MineableTiles.TryAt(world, out Tilemap hit, out Vector3Int hitCell) || hitCell != at)
                continue;

            float tileHeight = world.y - pivot.y;
            bool overhead = tileHeight >= HeadHeight;
            // The tile being stood on is closer than any forward sample, so the ore there is the swing.
            float distance = y == feet.y ? 0.15f : Mathf.Max(0.2f, Mathf.Abs(tileHeight));
            if (overhead)
            {
                if (distance >= bestHigh - 0.05f)
                    continue;

                bestHigh = distance;
                highSolid = true;
                highMap = hit;
                highCell = hitCell;
            }
            else if (distance < bestLow - 0.05f)
            {
                bestLow = distance;
                lowSolid = true;
                lowMap = hit;
                lowCell = hitCell;
            }
        }
    }

    private static bool RestsAboveBottom(Tilemap map, Vector3Int cell)
    {
        Vector3 under = map.GetCellCenterWorld(cell + Vector3Int.down);
        Vector3 belowThat = map.GetCellCenterWorld(cell + Vector3Int.down + Vector3Int.down);
        return MineableTiles.TryAt(under, out _, out _) && MineableTiles.TryAt(belowThat, out _, out _);
    }

    private static bool CellHasOre(Vector3Int cell)
    {
        Tilemap[] maps = Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
        for (int i = 0; i < maps.Length; i++)
        {
            if (maps[i] != null && FleuffSandbox.OreAt(maps[i], cell) != "")
                return true;
        }

        return false;
    }

    private static void ShowCrack(Tilemap map, Vector3Int cell, int stage)
    {
        EnsureCracks();
        _crackOverlay.transform.position = map.GetCellCenterWorld(cell);
        _crackOverlay.sprite = _crackSprites[Mathf.Clamp(stage, 0, _crackSprites.Length - 1)];
        _crackOverlay.enabled = true;
    }

    private static void HideCrack(Tilemap map, Vector3Int cell)
    {
        if (_crackOverlay == null || !_crackOverlay.enabled)
            return;

        if (Vector3.Distance(_crackOverlay.transform.position, map.GetCellCenterWorld(cell)) > 0.2f)
            return;

        _crackOverlay.enabled = false;
    }

    private static void EnsureCracks()
    {
        if (_crackSprites != null)
            return;

        _crackSprites = new[]
        {
            MakeCrackSprite(false),
            MakeCrackSprite(true)
        };

        var overlay = new GameObject("Mine Crack");
        Object.DontDestroyOnLoad(overlay);
        _crackOverlay = overlay.AddComponent<SpriteRenderer>();
        _crackOverlay.sortingOrder = 20;
        _crackOverlay.enabled = false;
    }

    private static Sprite MakeCrackSprite(bool heavy)
    {
        var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        var pixels = new Color[16 * 16];
        var clear = new Color(0f, 0f, 0f, 0f);
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = clear;

        var ink = new Color(0.12f, 0.08f, 0.06f, 0.95f);
        void Plot(int x, int y)
        {
            if ((uint)x > 15 || (uint)y > 15)
                return;
            pixels[y * 16 + x] = ink;
        }

        for (int i = 2; i <= 13; i++)
            Plot(i, i);

        if (heavy)
        {
            for (int i = 2; i <= 13; i++)
            {
                Plot(i, 15 - i);
                Plot(8, i);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, 16f, 16f), new Vector2(0.5f, 0.5f), 16f);
    }

    private static void AwardOre(Tilemap struck, Vector3Int cell)
    {
        if (struck == null || GameManager.Instance == null)
            return;

        Tilemap[] maps = Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
        for (int i = 0; i < maps.Length; i++)
        {
            if (maps[i] == null)
                continue;

            string ore = FleuffSandbox.OreAt(maps[i], cell);
            int points = GameManager.PointsFor(ore);
            if (points <= 0)
                continue;

            GameManager.Instance.AddScore(points, struck.GetCellCenterWorld(cell), ore);
            return;
        }
    }

    private static void BreakAllAt(Tilemap struck, Vector3Int cell)
    {
        Vector3 world = struck.GetCellCenterWorld(cell);
        Tilemap[] maps = Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
        for (int i = 0; i < maps.Length; i++)
        {
            Tilemap map = maps[i];
            if (map == null)
                continue;

            Vector3Int at = map.WorldToCell(world);
            if (map.GetTile(at) == null)
                continue;
            if (!MineableTiles.IsMineable(map, at, out _))
                continue;

            MineableTiles.Clear(map, at);
        }
    }

    private static string CellKey(Tilemap map, Vector3Int cell)
    {
        return map.GetInstanceID() + ":" + cell.x + ":" + cell.y;
    }
}
