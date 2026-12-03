using UnityEngine;

namespace FleuffStudios
{
    /// <summary>
    /// Keeps pixel art crisp: sizes an orthographic camera so every art pixel is a whole number of screen
    /// pixels (no uneven or blurry pixels), using the biggest zoom that still shows the wanted area.
    /// Works in the Built-in pipeline, URP and HDRP. Add it to your camera and set the view size.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public class FleuffPixelCamera : MonoBehaviour
    {
        [Tooltip("Pixels per unit of the sprites (16 for every Fleuff Studios pack).")]
        public int pixelsPerUnit = 16;
        [Tooltip("How many world units the camera should show at least, across and up.")]
        public Vector2 minimumView = new Vector2(24f, 13.5f);

        Camera _camera;

        void OnEnable()
        {
            _camera = GetComponent<Camera>();
            _camera.orthographic = true;
        }

        void LateUpdate()
        {
            Apply(_camera.pixelWidth, _camera.pixelHeight);
        }

        /// <summary>Sets the orthographic size for a screen of the given size in pixels.</summary>
        public void Apply(int screenWidth, int screenHeight)
        {
            if (_camera == null) _camera = GetComponent<Camera>();
            if (screenWidth <= 0 || screenHeight <= 0) return;
            float zoomX = screenWidth / (minimumView.x * pixelsPerUnit);
            float zoomY = screenHeight / (minimumView.y * pixelsPerUnit);
            int zoom = Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(zoomX, zoomY)));
            _camera.orthographicSize = screenHeight / (2f * pixelsPerUnit * zoom);
        }
    }
}
