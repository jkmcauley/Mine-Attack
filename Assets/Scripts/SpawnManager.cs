using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using FleuffStudios.Sandbox;
using Project.Managers;
using Project.Settings;

public class SpawnManager : MonoBehaviour
{
    [SerializeField] private ObjectPool _batPool;
    [SerializeField] private ObjectPool _wormPool;
    [SerializeField] private ObjectPool _slimePool;
    [SerializeField, Min(0)] private int _slimeMaxAlive = 3;
    [SerializeField] private float _slimeRefillDelay = 20f;
    [SerializeField] private StarPowerup _starPrefab;
    [SerializeField] private HealthPotion _potionPrefab;
    [SerializeField] private ShieldPickup _shieldPrefab;
    [SerializeField] private float _spawnInterval = 4f;

    private const float StarEvery = 23f;
    private const float PotionEvery = StarEvery * 2f;
    private const float ShieldEvery = StarEvery;
    private const float StarSpeed = 2.5f;
    private const float StarFromRight = 12f;
    private const float StarTravel = 26f;
    private const float MineTop = -6.5f;
    private const float MineBottom = -12.5f;
    private const float PotionHigh = -1f;
    private const float ShieldHigh = 2f;
    private const float MouthClearance = 8f;
    private const float SlimeSpacing = 12f;
    private const float PlayerClearance = 8f;
    private const float BlockedRetry = 2f;
    private const float FirstBat = 4f;
    private const int MinBandWidth = 8;
    private const int MiddleShift = 13;

    private float _starInterval = StarEvery;
    private float _potionInterval = PotionEvery;
    private float _shieldInterval = ShieldEvery;
    private float _nextSpawn;
    private float _nextSlimeTime;
    private int _trackedSlimes = -1;
    private bool _slimeCapReached;
    private readonly List<float> _slimeXs = new();
    private readonly List<float> _mouthXs = new();
    private readonly List<Vector2Int> _bands = new();
    private readonly List<Vector2Int> _spawnBands = new();
    private float _nextStar = 1f;
    private float _starLeftLimit;
    private float _starY;
    private StarPowerup _star;
    private float _nextPotion = PotionEvery;
    private float _potionLeftLimit;
    private float _potionY;
    private HealthPotion _potion;
    private float _nextShield = 10f;
    private bool _clocksArmed;
    private float _shieldLeftLimit;
    private float _shieldY;
    private ShieldPickup _shield;

    private void Awake()
    {
        CopyMode();
    }

    private void CopyMode()
    {
        LevelDifficulty level = LevelDifficulty.Current;
        if (level == null)
            return;

        _slimeMaxAlive = level.SurfaceSlimes;
        _slimeRefillDelay = level.SlimeRefill;
        _starInterval = level.StarInterval;
        _potionInterval = level.PotionInterval;
        _shieldInterval = level.ShieldInterval;
        _spawnInterval = level.BatInterval;
    }

    private void ArmClocks()
    {
        CopyMode();
        _nextSpawn = Time.time + FirstBat;
        _nextStar = Time.time + _starInterval;
        _nextPotion = Time.time + _potionInterval;
        _nextShield = Time.time + _shieldInterval;
        _nextSlimeTime = Time.time;
        _clocksArmed = true;
    }

    private void Update()
    {
        if (GameManager.WaitingToStart)
            return;

        if (!_clocksArmed)
            ArmClocks();

        MaintainSlimes();

        if (_batPool != null && Time.timeScale > 0f && Time.time >= _nextSpawn)
        {
            _nextSpawn = Time.time + _spawnInterval;
            SpawnBat();
        }

        MaintainStar();
        MaintainPotion();
        MaintainShield();
    }

    private void LateUpdate()
    {
        if (GameManager.WaitingToStart)
            return;

        Drift(_star, _starY, _starLeftLimit);
        Drift(_potion, _potionY, _potionLeftLimit);
        Drift(_shield, _shieldY, _shieldLeftLimit);
    }

    private void MaintainStar()
    {
        if (_starPrefab == null)
            return;

        if (_star == null)
        {
            _star = Instantiate(_starPrefab, transform.position, Quaternion.identity);
            _star.gameObject.SetActive(false);
            HoldStill(_star.gameObject);
        }

        if (_star.gameObject.activeInHierarchy || Traveling(_potion))
            return;

        if (Time.time < _nextStar)
            return;

        if (!TryStartStar())
            _nextStar = Time.time + 1f;
    }

    private void MaintainPotion()
    {
        if (_potionPrefab == null)
            return;

        if (_potion == null)
        {
            _potion = Instantiate(_potionPrefab, transform.position, Quaternion.identity);
            _potion.transform.localScale = Vector3.one * 0.25f;
            _potion.gameObject.SetActive(false);
            HoldStill(_potion.gameObject);
        }

        if (_potion.gameObject.activeInHierarchy || Traveling(_star))
            return;

        if (Time.time < _nextPotion)
            return;

        if (!TryStartPotion())
            _nextPotion = Time.time + 1f;
    }

    private bool TryStartStar()
    {
        PlayerController player = Object.FindAnyObjectByType<PlayerController>();
        float originX = player != null ? player.transform.position.x : transform.position.x;
        float y = Random.Range(MineBottom, MineTop);
        float x = originX + StarFromRight;
        if (TryOpenDepth(x, y, out float openY))
            y = openY;

        _starY = y;
        _starLeftLimit = originX - (StarTravel - StarFromRight);
        _star.transform.position = new Vector3(x, y, 0f);
        _star.gameObject.SetActive(true);
        HoldStill(_star.gameObject);
        _nextStar = Time.time + _starInterval;
        return true;
    }

    private bool TryStartPotion()
    {
        PlayerController player = Object.FindAnyObjectByType<PlayerController>();
        float originX = player != null ? player.transform.position.x : transform.position.x;
        float y = Random.Range(MineBottom, PotionHigh);
        float x = originX + StarFromRight;
        if (TryOpenDepth(x, y, PotionHigh, MineBottom, out float openY))
            y = openY;

        _potionY = y;
        _potionLeftLimit = originX - (StarTravel - StarFromRight);
        _potion.transform.position = new Vector3(x, y, 0f);
        _potion.gameObject.SetActive(true);
        HoldStill(_potion.gameObject);
        _nextPotion = Time.time + _potionInterval;
        return true;
    }

    private void MaintainShield()
    {
        if (_shieldPrefab == null)
            return;

        if (_shield == null)
        {
            _shield = Instantiate(_shieldPrefab, transform.position, Quaternion.identity);
            _shield.gameObject.SetActive(false);
            HoldStill(_shield.gameObject);
        }

        if (_shield.gameObject.activeInHierarchy)
            return;

        if (Time.time < _nextShield)
            return;

        if (!TryStartShield())
            _nextShield = Time.time + 1f;
    }

    private bool TryStartShield()
    {
        PlayerController player = Object.FindAnyObjectByType<PlayerController>();
        float originX = player != null ? player.transform.position.x : transform.position.x;
        float y = Random.Range(MineBottom, ShieldHigh);
        float x = originX + StarFromRight;
        if (Blocked(new Vector3(x, y, 0f)) && TryNearestOpen(x, y, out float openY))
            y = openY;

        _shieldY = y;
        _shieldLeftLimit = originX - (StarTravel - StarFromRight);
        _shield.transform.position = new Vector3(x, y, 0f);
        _shield.gameObject.SetActive(true);
        HoldStill(_shield.gameObject);
        _nextShield = Time.time + _shieldInterval;
        return true;
    }

    private static bool TryNearestOpen(float x, float y, out float openY)
    {
        openY = y;
        for (float depth = y; depth >= MineBottom; depth -= 1f)
        {
            if (Blocked(new Vector3(x, depth, 0f)))
                continue;

            openY = depth;
            return true;
        }

        for (float depth = y; depth <= ShieldHigh; depth += 1f)
        {
            if (Blocked(new Vector3(x, depth, 0f)))
                continue;

            openY = depth;
            return true;
        }

        return false;
    }

    private static bool TryOpenDepth(float x, float y, out float openY)
    {
        return TryOpenDepth(x, y, MineTop, MineBottom, out openY);
    }

    private static bool TryOpenDepth(float x, float y, float high, float low, out float openY)
    {
        openY = y;
        if (!Blocked(new Vector3(x, y, 0f)))
            return true;

        for (float depth = high; depth >= low; depth -= 1f)
        {
            if (Blocked(new Vector3(x, depth, 0f)))
                continue;

            openY = depth;
            return true;
        }

        return false;
    }

    private static bool Traveling(MonoBehaviour pickup)
    {
        return pickup != null && pickup.gameObject.activeInHierarchy;
    }

    private static void Drift(MonoBehaviour pickup, float y, float leftLimit)
    {
        if (!Traveling(pickup))
            return;

        HoldStill(pickup.gameObject);
        Vector3 pos = pickup.transform.position;
        pos.x -= StarSpeed * Time.deltaTime;
        pos.y = y;
        pickup.gameObject.SetActive(pos.x > leftLimit);
        if (!pickup.gameObject.activeSelf)
            return;

        pickup.transform.position = pos;
    }

    private static void HoldStill(GameObject body)
    {
        Benjathemaker.SimpleGemsAnim gem = body.GetComponent<Benjathemaker.SimpleGemsAnim>();
        if (gem == null)
            return;

        gem.isFloating = false;
        gem.enabled = false;
    }

    private static bool Blocked(Vector3 world)
    {
        Tilemap[] maps = Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
        for (int i = 0; i < maps.Length; i++)
        {
            Tilemap map = maps[i];
            if (map == null || map.name == "Ores" || map.name == "Decor")
                continue;

            Vector3Int cell = map.WorldToCell(world);
            if (!map.HasTile(cell))
                continue;
            if (map.name == "Water")
                return true;

            FleuffSandboxTile smart = map.GetTile<FleuffSandboxTile>(cell);
            if (smart != null && smart.type == FleuffSandboxTile.TileType.Water)
                return true;
            if (map.GetColliderType(cell) != Tile.ColliderType.None)
                return true;
        }

        return false;
    }

    private void SpawnBat()
    {
        if (CountActiveBats() >= 2)
            return;

        PlayerController player = Object.FindAnyObjectByType<PlayerController>();
        Vector3 origin = player != null ? player.transform.position : transform.position;
        float side = Random.value < 0.5f ? -1f : 1f;
        if (!TryBatSpot(origin, side, out Vector3 position) && !TryBatSpot(origin, -side, out position))
        {
            Vector3 above = origin + Vector3.up * 1.2f;
            position = Blocked(above) ? origin : above;
        }

        _batPool.Spawn(position, Quaternion.identity);
    }

    private static int CountActiveBats()
    {
        return Object.FindObjectsByType<BatController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length;
    }

    // The old height sat above the cave roof, off camera, and the rock blocked the dive.
    private bool TryBatSpot(Vector3 origin, float side, out Vector3 spot)
    {
        spot = origin;
        for (int step = 3; step <= 6; step++)
        {
            for (int up = 2; up >= 0; up--)
            {
                Vector3 candidate = origin + new Vector3(side * step, up, 0f);
                if (Blocked(candidate))
                    continue;

                spot = candidate;
                return true;
            }
        }

        return false;
    }

    public PooledObject SpawnWorm(Vector3 tunnel)
    {
        if (_wormPool == null)
            return null;

        Tilemap ground = GroundMap();
        Tilemap water = MapNamed("Water");
        if (ground == null)
            return null;

        float side = Random.value < 0.5f ? -1f : 1f;
        if (!SurfaceBeside(ground, water, tunnel.x, side, out Vector3 spot)
            && !SurfaceBeside(ground, water, tunnel.x, -side, out spot))
            return null;

        return _wormPool.Spawn(spot, Quaternion.identity);
    }

    private void MaintainSlimes()
    {
        if (_slimePool == null)
            return;

        int alive = CountActiveSlimes();
        if (_trackedSlimes < 0)
            _trackedSlimes = alive;

        if (_slimeCapReached && alive < _trackedSlimes)
            _nextSlimeTime = Time.time + _slimeRefillDelay;

        _trackedSlimes = alive;
        if (alive >= SlimeCap() || Time.time < _nextSlimeTime)
            return;

        if (!TrySpawnSlime())
        {
            _nextSlimeTime = Time.time + BlockedRetry;
            return;
        }

        _trackedSlimes = alive + 1;
        if (_trackedSlimes >= SlimeCap())
            _slimeCapReached = true;

        _nextSlimeTime = _slimeCapReached ? Time.time + _slimeRefillDelay : Time.time;
    }

    private bool TrySpawnSlime()
    {
        Tilemap ground = GroundMap();
        if (ground == null || _slimePool == null)
            return false;

        if (!TryPickPost(ground, MapNamed("Water"), out Vector3 spot))
            return false;

        _slimePool.Spawn(spot, Quaternion.identity);
        return true;
    }

    private bool TryPickPost(Tilemap ground, Tilemap water, out Vector3 spot)
    {
        spot = default;
        int surfaceY = SurfaceRow(ground);
        if (surfaceY == int.MinValue)
            return false;

        BuildBands(ground);
        ChooseBands(SlimeCap());
        if (_spawnBands.Count == 0)
            return false;

        CollectSlimeX();
        float playerX = PlayerX();

        for (int i = 0; i < _spawnBands.Count; i++)
        {
            if (BandOccupied(ground, _spawnBands[i]))
                continue;
            if (TrySpotInBand(ground, water, _spawnBands[i], surfaceY, playerX, out spot))
                return true;
        }

        return false;
    }

    private void BuildBands(Tilemap ground)
    {
        _mouthXs.Clear();
        _bands.Clear();
        WormTunnelTrigger[] triggers = Object.FindObjectsByType<WormTunnelTrigger>(FindObjectsSortMode.None);
        for (int i = 0; i < triggers.Length; i++)
        {
            if (triggers[i] != null)
                _mouthXs.Add(triggers[i].transform.position.x);
        }

        _mouthXs.Sort();
        int clearance = Mathf.Max(1, Mathf.RoundToInt(MouthClearance / Mathf.Max(0.01f, ground.cellSize.x)));
        BoundsInt bounds = ground.cellBounds;
        int cursor = bounds.xMin;
        for (int i = 0; i < _mouthXs.Count; i++)
        {
            int mouth = ground.WorldToCell(new Vector3(_mouthXs[i], 0f, 0f)).x;
            int left = mouth - clearance;
            int right = mouth + clearance;
            if (left - cursor >= MinBandWidth)
                _bands.Add(new Vector2Int(cursor, left));
            if (right > cursor)
                cursor = right;
        }

        if (bounds.xMax - cursor >= MinBandWidth)
            _bands.Add(new Vector2Int(cursor, bounds.xMax));
    }

    private int SlimeCap()
    {
        LevelDifficulty level = LevelDifficulty.Current;
        return level != null ? level.SurfaceSlimes : _slimeMaxAlive;
    }

    private void ChooseBands(int count)
    {
        _spawnBands.Clear();
        if (count <= 0 || _bands.Count == 0)
            return;

        int middle = -1;
        if (_bands.Count >= 3)
        {
            int minStart = int.MaxValue;
            int maxEnd = int.MinValue;
            for (int i = 0; i < _bands.Count; i++)
            {
                minStart = Mathf.Min(minStart, _bands[i].x);
                maxEnd = Mathf.Max(maxEnd, _bands[i].y);
            }

            for (int i = 0; i < _bands.Count; i++)
            {
                if (_bands[i].x != minStart && _bands[i].y != maxEnd)
                    middle = i;
            }
        }

        if (middle >= 0)
            _spawnBands.Add(_bands[middle]);

        for (int i = 0; i < _bands.Count && _spawnBands.Count < count; i++)
        {
            if (i == middle)
                continue;

            _spawnBands.Add(_bands[i]);
        }
    }

    private bool TrySpotInBand(Tilemap ground, Tilemap water, Vector2Int band, int surfaceY, float playerX, out Vector3 spot)
    {
        spot = default;
        float centerCell = (band.x + band.y - 1) * 0.5f;
        float bestClearance = -1f;
        float bestCenter = float.MaxValue;
        bool found = false;

        for (int x = band.x; x < band.y; x++)
        {
            Vector3 center = ground.GetCellCenterWorld(new Vector3Int(x, surfaceY, 0));
            if (!TopDirt(ground, center.x, out Vector3Int cell) || cell.y > surfaceY)
                continue;
            if (!TrySpot(ground, water, center.x, surfaceY, out Vector3 candidate))
                continue;
            if (!float.IsNaN(playerX) && Mathf.Abs(candidate.x - playerX) < PlayerClearance)
                continue;

            float clearance = NearestMouth(candidate.x);
            if (clearance < MouthClearance || NearSlime(candidate.x))
                continue;

            float fromCenter = Mathf.Abs(x - centerCell);
            bool clearer = clearance > bestClearance + 0.05f;
            bool tied = Mathf.Abs(clearance - bestClearance) <= 0.05f && fromCenter < bestCenter;
            if (!clearer && !tied)
                continue;

            bestClearance = clearance;
            bestCenter = fromCenter;
            spot = candidate;
            found = true;
        }

        if (found && IsMiddleBand(band))
            NudgeRightOnFlat(ground, water, surfaceY, ref spot);

        return found;
    }

    private bool IsMiddleBand(Vector2Int band)
    {
        if (_bands.Count < 3)
            return false;

        int minStart = int.MaxValue;
        int maxEnd = int.MinValue;
        for (int i = 0; i < _bands.Count; i++)
        {
            minStart = Mathf.Min(minStart, _bands[i].x);
            maxEnd = Mathf.Max(maxEnd, _bands[i].y);
        }

        return band.x != minStart && band.y != maxEnd;
    }

    private void NudgeRightOnFlat(Tilemap ground, Tilemap water, int surfaceY, ref Vector3 spot)
    {
        int start = ground.WorldToCell(spot).x;
        int goal = start + MiddleShift;
        int limit = ground.cellBounds.xMax - 1;

        for (int x = goal; x <= limit; x++)
        {
            Vector3 center = ground.GetCellCenterWorld(new Vector3Int(x, surfaceY, 0));
            if (!TopDirt(ground, center.x, out Vector3Int cell) || cell.y != surfaceY)
                continue;
            if (!TrySpot(ground, water, center.x, surfaceY, out Vector3 candidate))
                continue;
            if (NearSlime(candidate.x))
                continue;

            spot = candidate;
            return;
        }
    }

    private bool BandOccupied(Tilemap ground, Vector2Int band)
    {
        if (band.y <= band.x)
            return false;

        float min = ground.GetCellCenterWorld(new Vector3Int(band.x, 0, 0)).x - ground.cellSize.x * 0.5f;
        float max = ground.GetCellCenterWorld(new Vector3Int(band.y - 1, 0, 0)).x + ground.cellSize.x * 0.5f;
        for (int i = 0; i < _slimeXs.Count; i++)
        {
            if (_slimeXs[i] >= min && _slimeXs[i] <= max)
                return true;
        }

        return false;
    }

    private float NearestMouth(float worldX)
    {
        float nearest = float.MaxValue;
        for (int i = 0; i < _mouthXs.Count; i++)
            nearest = Mathf.Min(nearest, Mathf.Abs(worldX - _mouthXs[i]));
        return nearest;
    }

    private bool NearSlime(float worldX)
    {
        for (int i = 0; i < _slimeXs.Count; i++)
        {
            if (Mathf.Abs(worldX - _slimeXs[i]) < SlimeSpacing)
                return true;
        }

        return false;
    }

    private void CollectSlimeX()
    {
        _slimeXs.Clear();
        if (_slimePool == null)
            return;

        Transform root = _slimePool.transform;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (!child.gameObject.activeInHierarchy || child.GetComponent<PooledObject>() == null)
                continue;

            _slimeXs.Add(child.position.x);
        }
    }

    private int CountActiveSlimes()
    {
        if (_slimePool == null)
            return 0;

        int count = 0;
        Transform root = _slimePool.transform;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child.gameObject.activeInHierarchy && child.GetComponent<PooledObject>() != null)
                count++;
        }

        return count;
    }

    private static float PlayerX()
    {
        PlayerController player = Object.FindAnyObjectByType<PlayerController>();
        return player != null ? player.transform.position.x : float.NaN;
    }

    private static int SurfaceRow(Tilemap ground)
    {
        BoundsInt bounds = ground.cellBounds;
        Dictionary<int, int> counts = new();
        for (int x = bounds.xMin; x < bounds.xMax; x++)
        {
            Vector3 center = ground.GetCellCenterWorld(new Vector3Int(x, 0, 0));
            if (!TopDirt(ground, center.x, out Vector3Int cell))
                continue;

            counts.TryGetValue(cell.y, out int count);
            counts[cell.y] = count + 1;
        }

        int surfaceY = int.MinValue;
        int best = 0;
        foreach (KeyValuePair<int, int> pair in counts)
        {
            if (pair.Value <= best)
                continue;

            best = pair.Value;
            surfaceY = pair.Key;
        }

        return surfaceY;
    }

    private static bool SurfaceBeside(Tilemap ground, Tilemap water, float entranceX, float side, out Vector3 spot)
    {
        spot = default;
        int surfaceY = int.MinValue;
        Vector3Int cell;
        for (int dx = -12; dx <= 12; dx++)
        {
            if (TopDirt(ground, entranceX + dx, out cell))
                surfaceY = Mathf.Max(surfaceY, cell.y);
        }

        if (surfaceY == int.MinValue)
            return false;

        float x = entranceX + side * 3f;
        if (!TrySpot(ground, water, x, surfaceY, out spot))
        {
            for (int step = 1; step <= 5; step++)
            {
                if (step == 3)
                    continue;
                if (TrySpot(ground, water, entranceX + side * step, surfaceY, out spot))
                    return true;
            }

            return false;
        }

        return true;
    }

    private static bool TrySpot(Tilemap ground, Tilemap water, float x, int surfaceY, out Vector3 spot)
    {
        spot = default;
        if (!TopDirt(ground, x, out Vector3Int cell) || cell.y < surfaceY - 1 || WaterBelow(water, cell))
            return false;

        Vector3 center = ground.GetCellCenterWorld(cell);
        float top = center.y + ground.cellSize.y * 0.5f;
        spot = new Vector3(center.x, top + 0.2f, 0f);
        return true;
    }

    private static bool TopDirt(Tilemap ground, float worldX, out Vector3Int cell)
    {
        cell = default;
        for (float y = 8f; y >= -8f; y -= 1f)
        {
            Vector3Int candidate = ground.WorldToCell(new Vector3(worldX, y, 0f));
            if (!ground.HasTile(candidate))
                continue;
            if (ground.GetColliderType(candidate) == Tile.ColliderType.None)
                continue;

            cell = candidate;
            return true;
        }

        return false;
    }

    private static bool WaterBelow(Tilemap water, Vector3Int surface)
    {
        if (water == null)
            return false;

        for (int down = 1; down <= 6; down++)
        {
            FleuffSandboxTile tile = water.GetTile<FleuffSandboxTile>(surface + new Vector3Int(0, -down, 0));
            if (tile != null && tile.type == FleuffSandboxTile.TileType.Water)
                return true;
        }

        return false;
    }

    private static Tilemap GroundMap()
    {
        return MapNamed("Ground");
    }

    private static Tilemap MapNamed(string mapName)
    {
        Tilemap[] maps = Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
        for (int i = 0; i < maps.Length; i++)
        {
            if (maps[i] != null && maps[i].name == mapName)
                return maps[i];
        }

        return null;
    }
}
