using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// Fills the view with the five cave layers. Far layers stay with the camera; near layers lag behind it.
[ExecuteAlways]
[DefaultExecutionOrder(10000)]
public class CaveParallaxBackground : MonoBehaviour
{
    [SerializeField] Camera _camera;
    [Tooltip("World pixels per unit. Matches the tile art so these layers stay crisp.")]
    [SerializeField] float _pixelsPerUnit = 16f;
    [Tooltip("0 stays glued to the camera. 1 stays locked in the world. One value per layer, back to front.")]
    [SerializeField] float[] _depth = { 0.02f, 0.16f, 0.34f, 0.55f, 0.78f };

    readonly List<SpriteRenderer> _templates = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> _copies = new List<SpriteRenderer>();

    void OnEnable()
    {
        if (_camera == null) _camera = Camera.main;
        RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        Fit(_camera);
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
        for (int i = _copies.Count - 1; i >= 0; i--)
        {
            if (_copies[i] == null) continue;
            if (Application.isPlaying) Destroy(_copies[i].gameObject);
            else DestroyImmediate(_copies[i].gameObject);
        }
        _copies.Clear();
    }

    void LateUpdate() { Fit(_camera); }

    void OnBeginCamera(ScriptableRenderContext context, Camera cam)
    {
        if (cam == _camera) Fit(cam);
    }

    void Fit(Camera cam)
    {
        if (cam == null || !cam.orthographic) return;
        CollectTemplates();

        float viewH = cam.orthographicSize * 2f;
        float viewW = viewH * Mathf.Max(cam.aspect, 0.01f);
        Vector3 camPos = cam.transform.position;

        for (int i = 0; i < _templates.Count; i++)
        {
            SpriteRenderer template = _templates[i];
            if (template == null || template.sprite == null) continue;

            float scale = template.sprite.pixelsPerUnit / Mathf.Max(_pixelsPerUnit, 1f);
            Vector2 size = template.sprite.bounds.size * scale;
            if (size.x < 0.01f || size.y < 0.01f) continue;

            float depth = i < _depth.Length ? _depth[i] : 0f;
            float anchorX = camPos.x * depth;
            float anchorY = camPos.y * depth;
            int nx = Mathf.Max(1, Mathf.CeilToInt(viewW / size.x) + 2);
            int ny = Mathf.Max(1, Mathf.CeilToInt(viewH / size.y) + 2);
            int ix0 = Mathf.FloorToInt((camPos.x - anchorX) / size.x) - nx / 2;
            int iy0 = Mathf.FloorToInt((camPos.y - anchorY) / size.y) - ny / 2;

            var tiles = TilesFor(template, nx * ny);
            Vector3 center = template.sprite.bounds.center * scale;
            int n = 0;
            for (int iy = 0; iy < ny; iy++)
            {
                for (int ix = 0; ix < nx; ix++)
                {
                    SpriteRenderer tile = tiles[n++];
                    float x = anchorX + (ix0 + ix) * size.x;
                    float y = anchorY + (iy0 + iy) * size.y;
                    tile.enabled = true;
                    tile.transform.position = new Vector3(x - center.x, y - center.y, 0f);
                    tile.transform.localScale = new Vector3(scale, scale, 1f);
                    tile.sortingOrder = template.sortingOrder;
                }
            }
            HideUnused(template, tiles);
        }
    }

    void HideUnused(SpriteRenderer template, List<SpriteRenderer> used)
    {
        for (int i = 0; i < _copies.Count; i++)
        {
            SpriteRenderer copy = _copies[i];
            if (copy == null || copy.sprite != template.sprite) continue;
            if (!used.Contains(copy)) copy.enabled = false;
        }
    }

    void CollectTemplates()
    {
        _templates.Clear();
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (_copies.Contains(renderers[i])) continue;
            _templates.Add(renderers[i]);
        }
        _templates.Sort((a, b) => a.sortingOrder.CompareTo(b.sortingOrder));
    }

    List<SpriteRenderer> TilesFor(SpriteRenderer template, int count)
    {
        var tiles = new List<SpriteRenderer>(count) { template };
        template.enabled = true;
        int made = 1;
        for (int i = 0; i < _copies.Count && made < count; i++)
        {
            SpriteRenderer copy = _copies[i];
            if (copy == null || copy.sprite != template.sprite) continue;
            copy.enabled = true;
            tiles.Add(copy);
            made++;
        }
        while (tiles.Count < count)
        {
            var go = Instantiate(template.gameObject, transform);
            go.name = template.name + " Tile";
            go.hideFlags = HideFlags.DontSave;
            var copy = go.GetComponent<SpriteRenderer>();
            _copies.Add(copy);
            tiles.Add(copy);
        }
        return tiles;
    }
}
