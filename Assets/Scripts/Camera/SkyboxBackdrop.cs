using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Fills the orthographic view with a cubemap horizon. The 2D renderer does not draw a skybox.
/// </summary>
[ExecuteAlways]
[DefaultExecutionOrder(10000)]
public class SkyboxBackdrop : MonoBehaviour
{
    [SerializeField] Camera _camera;
    [SerializeField] Transform _quad;

    void OnEnable()
    {
        if (_camera == null)
            _camera = GetComponent<Camera>();
        RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        Fit(_camera);
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
    }

    void LateUpdate()
    {
        Fit(_camera);
    }

    void OnBeginCamera(ScriptableRenderContext context, Camera cam)
    {
        if (cam == _camera)
            Fit(cam);
    }

    void Fit(Camera cam)
    {
        if (cam == null || _quad == null)
            return;

        float height = cam.orthographic ? cam.orthographicSize * 2f : 10f;
        float width = height * Mathf.Max(cam.aspect, 0.01f);
        float distance = cam.nearClipPlane + 0.05f;
        _quad.localRotation = Quaternion.Euler(0f, 180f, 0f);
        _quad.localPosition = new Vector3(0f, 0f, distance);
        _quad.localScale = new Vector3(width, height, 1f);
    }
}
