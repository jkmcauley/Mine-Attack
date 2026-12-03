using UnityEngine;
using Project.Managers;

/// <summary>
/// Loops a station sound while the player is nearby, then stops it as they leave.
/// </summary>
public class NearbyStationSound : MonoBehaviour
{
    public enum Kind
    {
        Bellow,
        Grindstone
    }

    const float Near = 4.5f;
    const float Far = 5.5f;

    [SerializeField] Kind _kind;

    AudioSource _source;
    Transform _player;
    bool _playing;

    void Awake()
    {
        _source = gameObject.AddComponent<AudioSource>();
        _source.playOnAwake = false;
        _source.loop = true;
        _source.spatialBlend = 0f;
    }

    void OnDisable()
    {
        _playing = false;
        if (_source != null)
            _source.Stop();
    }

    void Update()
    {
        if (GameManager.WaitingToStart || AudioManager.Instance == null || _source == null)
            return;

        if (_player == null)
        {
            PlayerController player = FindAnyObjectByType<PlayerController>();
            if (player == null)
                return;
            _player = player.transform;
        }

        float gap = Vector2.Distance(transform.position, _player.position);
        bool near = _playing ? gap <= Far : gap <= Near;
        if (!near)
        {
            _playing = false;
            if (_source.isPlaying)
                _source.Stop();
            return;
        }

        if (_kind == Kind.Bellow)
            AudioManager.Instance.PlayBellow(_source);
        else
            AudioManager.Instance.PlayGrindstone(_source);

        float closeness = 1f - Mathf.Clamp01(gap / Far);
        _source.volume = Mathf.Lerp(0.2f, 0.55f, closeness);
        _playing = true;
    }
}
