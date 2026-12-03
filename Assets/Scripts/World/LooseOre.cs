using Project.Managers;
using UnityEngine;

public class LooseOre : MonoBehaviour
{
    const float Reach = 2.6f;
    const float Height = 2.2f;

    [SerializeField] private string _kind = "";

    public static bool InFront(PlayerController player)
    {
        return Nearest(player) != null;
    }

    public static bool Strike(PlayerController player)
    {
        LooseOre ore = Nearest(player);
        if (ore == null)
            return false;

        string kind = ore.Kind();
        if (kind == "")
            return false;

        int points = GameManager.PointsFor(kind);
        if (points > 0 && GameManager.Instance != null)
            GameManager.Instance.AddScore(points, ore.transform.position, kind);

        Object.Destroy(ore.gameObject);
        return true;
    }

    string Kind()
    {
        if (!string.IsNullOrEmpty(_kind))
            return _kind;

        return KindFrom(name);
    }

    static LooseOre Nearest(PlayerController player)
    {
        if (player == null)
            return null;

        int facing = player.Facing < 0f ? -1 : 1;
        Collider2D body = player.GetComponent<Collider2D>();
        Vector2 origin = body != null ? (Vector2)body.bounds.center : (Vector2)player.transform.position;
        LooseOre[] piles = Object.FindObjectsByType<LooseOre>(FindObjectsSortMode.None);
        LooseOre best = null;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < piles.Length; i++)
        {
            LooseOre ore = piles[i];
            if (ore == null || !ore.isActiveAndEnabled)
                continue;
            if (!InSwing(ore, origin, facing, out float distance))
                continue;
            if (distance >= bestDistance)
                continue;

            bestDistance = distance;
            best = ore;
        }

        return best;
    }

    static bool InSwing(LooseOre ore, Vector2 origin, int facing, out float distance)
    {
        distance = float.MaxValue;
        SpriteRenderer sprite = ore.GetComponent<SpriteRenderer>();
        Bounds bounds = sprite != null ? sprite.bounds : new Bounds(ore.transform.position, Vector3.one * 0.8f);
        Vector2 closest = bounds.ClosestPoint(origin + Vector2.right * facing * 0.6f);
        Vector2 delta = closest - origin;
        float ahead = delta.x * facing;
        if (ahead < -0.35f || ahead > Reach)
            return false;
        if (Mathf.Abs(delta.y) > Height)
            return false;

        distance = delta.sqrMagnitude;
        return true;
    }

    static string KindFrom(string objectName)
    {
        if (string.IsNullOrEmpty(objectName))
            return "";

        string name = objectName.ToLowerInvariant().Replace(" ", "").Replace("_", "");
        if (name.Contains("diamond"))
            return "diamond";
        if (name.Contains("gold"))
            return "gold";
        if (name.Contains("silver"))
            return "silver";
        if (name.Contains("copper"))
            return "copper";
        if (name.Contains("iron"))
            return "iron";
        if (name.Contains("coal"))
            return "coal";

        return "";
    }
}
