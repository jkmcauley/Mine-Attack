using System.Collections;
using UnityEngine;

public class LandingDust : MonoBehaviour
{
    private const float FrameTime = 1f / 12f;
    private const int FrameSize = 80;

    private static Sprite[] _frames;

    public static void Play(PlayerController player)
    {
        if (player == null)
            return;

        Sprite[] frames = Frames();
        if (frames == null || frames.Length == 0)
            return;

        Transform visual = player.Anim != null ? player.Anim.transform : player.transform;
        SpriteRenderer body = visual.GetComponent<SpriteRenderer>();
        Vector3 scale = visual.lossyScale;
        float facing = scale.x < 0f ? -1f : 1f;
        float height = body != null ? body.bounds.min.y : visual.position.y;
        float center = body != null ? body.bounds.center.x : visual.position.x;

        var puff = new GameObject("LandingDust");
        puff.transform.position = new Vector3(center, height, visual.position.z);
        puff.transform.localScale = new Vector3(Mathf.Abs(scale.x) * facing, Mathf.Abs(scale.y), 1f);

        var renderer = puff.AddComponent<SpriteRenderer>();
        renderer.sprite = frames[0];
        if (body != null)
        {
            renderer.sharedMaterial = body.sharedMaterial;
            renderer.sortingLayerID = body.sortingLayerID;
            renderer.sortingOrder = body.sortingOrder + 1;
        }

        puff.AddComponent<LandingDust>().StartCoroutine(PlayOnce(renderer, frames, puff));
    }

    private static Sprite[] Frames()
    {
        if (_frames != null && _frames.Length > 1)
            return _frames;

        Sprite[] loaded = Resources.LoadAll<Sprite>("LandingDust");
        if (loaded != null && loaded.Length > 1)
        {
            System.Array.Sort(loaded, (a, b) => string.CompareOrdinal(a.name, b.name));
            _frames = loaded;
            return _frames;
        }

        Texture2D texture = Resources.Load<Texture2D>("LandingDust");
        if (texture == null || !texture.isReadable || texture.width < FrameSize)
            return null;

        int count = texture.width / FrameSize;
        var sliced = new Sprite[count];
        for (int i = 0; i < count; i++)
        {
            sliced[i] = Sprite.Create(
                texture,
                new Rect(i * FrameSize, 0f, FrameSize, FrameSize),
                new Vector2(0.5f, 0f),
                32f);
        }

        _frames = sliced;
        return _frames;
    }

    private static IEnumerator PlayOnce(SpriteRenderer renderer, Sprite[] frames, GameObject puff)
    {
        for (int i = 0; i < frames.Length; i++)
        {
            if (renderer == null)
                yield break;

            renderer.sprite = frames[i];
            yield return new WaitForSeconds(FrameTime);
        }

        if (puff != null)
            Object.Destroy(puff);
    }
}
