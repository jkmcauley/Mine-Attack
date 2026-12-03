using UnityEngine;
using UnityEngine.Rendering;

public class PlayerShield : MonoBehaviour
{
    [SerializeField] private SpriteRenderer _playerSprite;
    [SerializeField] private Material _shieldMaterial;
    [SerializeField, Range(0.05f, 1f)] private float _size = 0.5f;
    [SerializeField, Min(0f)] private float _padding = 0.45f;
    [SerializeField, Min(1)] private int _hitsPerShield = 5;

    public int HitsRemaining { get; private set; }

    public bool IsActive => HitsRemaining > 0;

    Transform _bubble;
    MeshRenderer _bubbleRenderer;

    private void Awake()
    {
        if (_playerSprite == null)
            _playerSprite = GetComponentInChildren<SpriteRenderer>();

        CreateBubble();
    }

    public void ActivateShield()
    {
        int hits = Project.Settings.LevelDifficulty.Current != null
            ? Project.Settings.LevelDifficulty.Current.ShieldHits
            : _hitsPerShield;
        HitsRemaining = Mathf.Max(1, hits);
        SetBubbleVisible(true);
    }

    public bool TryBlockHit()
    {
        if (HitsRemaining == 0)
            return false;

        HitsRemaining--;
        if (HitsRemaining == 0)
            SetBubbleVisible(false);

        return true;
    }

    private void LateUpdate()
    {
        if (!IsActive)
            return;

        FitBubble();
    }

    private void CreateBubble()
    {
        GameObject bubble = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bubble.name = "ShieldBubble";

        Collider solid = bubble.GetComponent<Collider>();
        if (solid != null)
        {
            solid.enabled = false;
            Destroy(solid);
        }

        bubble.layer = 2;
        bubble.transform.SetParent(transform, false);
        _bubble = bubble.transform;
        _bubbleRenderer = bubble.GetComponent<MeshRenderer>();
        _bubbleRenderer.shadowCastingMode = ShadowCastingMode.Off;
        _bubbleRenderer.receiveShadows = false;
        if (_shieldMaterial != null)
            _bubbleRenderer.sharedMaterial = _shieldMaterial;

        MatchSpriteSorting();
        bubble.SetActive(false);
    }

    private void SetBubbleVisible(bool visible)
    {
        if (_bubble == null)
            CreateBubble();

        _bubble.gameObject.SetActive(visible);
        if (visible)
            FitBubble();
    }

    private void FitBubble()
    {
        if (_bubble == null || _playerSprite == null)
            return;

        MatchSpriteSorting();

        Bounds bounds = _playerSprite.bounds;
        Vector3 center = bounds.center;
        center.y -= 0.3f;
        _bubble.localPosition = transform.InverseTransformPoint(center);
        _bubble.localRotation = Quaternion.identity;

        Vector3 lossy = transform.lossyScale;
        float scaleX = Mathf.Max(0.0001f, Mathf.Abs(lossy.x));
        float scaleY = Mathf.Max(0.0001f, Mathf.Abs(lossy.y));
        float diameter = (Mathf.Max(bounds.size.x, bounds.size.y) + _padding) * _size;
        _bubble.localScale = new Vector3(diameter / scaleX, diameter / scaleY, diameter / scaleX);
        _bubble.localPosition = new Vector3(_bubble.localPosition.x, _bubble.localPosition.y, 0.2f);
    }

    private void MatchSpriteSorting()
    {
        if (_bubbleRenderer == null || _playerSprite == null)
            return;

        _bubbleRenderer.sortingLayerID = _playerSprite.sortingLayerID;
        _bubbleRenderer.sortingOrder = _playerSprite.sortingOrder - 1;
    }
}
