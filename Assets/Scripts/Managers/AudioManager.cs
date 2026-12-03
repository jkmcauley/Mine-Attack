using System.Collections;
using UnityEngine;
using Project.Architecture;

namespace Project.Managers
{
    public class AudioManager : PersistentSingleton<AudioManager>
    {
        [Header("Audio Channels")]
        [SerializeField] private AudioSource _musicSource;
        [SerializeField] private AudioSource _sfxSource;

        [Header("Music")]
        [SerializeField] private AudioClip _music;
        [SerializeField, Range(0f, 1f)] private float _musicVolume = 0.25f;

        [Header("Effects")]
        [SerializeField] private AudioClip _mining;
        [SerializeField] private AudioClip _rockslide;
        [SerializeField] private AudioClip _boulder;
        [SerializeField] private AudioClip _batChirp;
        [SerializeField] private AudioClip _slime;
        [SerializeField] private AudioClip _powerup;
        [SerializeField] private AudioClip _wormMove;
        [SerializeField] private AudioClip _shield;
        [SerializeField] private AudioClip _health;
        [SerializeField] private AudioClip _swordSwing;
        [SerializeField] private AudioClip _whoosh;
        [SerializeField] private AudioClip _playerHurt;
        [SerializeField] private AudioClip _bellow;
        [SerializeField] private AudioClip _grindstone;
        [SerializeField] private AudioClip _punch;

        public const string MutePref = "SoundMuted";

        AudioSource _miningSource;
        AudioSource _powerupSource;
        int _miningPlay;
        int _powerupPlay;

        public static bool SoundMuted => PlayerPrefs.GetInt(MutePref, 0) == 1;

        protected override void Awake()
        {
            base.Awake();
            if (Instance != this)
                return;

            if (FindAnyObjectByType<AudioListener>() == null)
            {
                Camera cam = Camera.main;
                if (cam != null)
                    cam.gameObject.AddComponent<AudioListener>();
                else
                    gameObject.AddComponent<AudioListener>();
            }

            if (_sfxSource == null)
                _sfxSource = gameObject.AddComponent<AudioSource>();
            if (_musicSource == null)
                _musicSource = gameObject.AddComponent<AudioSource>();

            Prepare(_sfxSource);
            Prepare(_musicSource);
            Load(_mining);
            Load(_rockslide);
            Load(_boulder);
            Load(_batChirp);
            Load(_slime);
            Load(_powerup);
            Load(_wormMove);
            Load(_shield);
            Load(_health);
            Load(_swordSwing);
            Load(_whoosh);
            Load(_playerHurt);
            Load(_bellow);
            Load(_grindstone);
            Load(_punch);
            AudioListener.volume = SoundMuted ? 0f : 1f;
        }

        private void Start()
        {
            if (Instance != this || _music == null)
                return;

            PlayMusic(_music);
        }

        public void PlayMining()
        {
            if (_mining == null)
                return;

            if (_miningSource == null)
            {
                _miningSource = gameObject.AddComponent<AudioSource>();
                Prepare(_miningSource);
            }

            _miningPlay++;
            int play = _miningPlay;
            Load(_mining);
            _miningSource.Stop();
            _miningSource.clip = _mining;
            _miningSource.time = 0f;
            _miningSource.Play();
            StartCoroutine(StopMiningPlay(play));
        }

        public void StopMining()
        {
            _miningPlay++;
            if (_miningSource != null)
                _miningSource.Stop();
        }

        public void PlayRockslide()
        {
            PlaySFX(_rockslide);
        }

        public void PlayBoulder()
        {
            PlaySFX(_boulder);
        }

        public void PlaySlime()
        {
            PlaySFX(_slime);
        }

        public void PlayShield()
        {
            PlaySFX(_shield);
        }

        public void PlayHealth()
        {
            PlaySFX(_health);
        }

        public void PlaySwordSwing()
        {
            PlaySFX(_swordSwing);
        }

        public void PlayWhoosh()
        {
            PlaySFX(_whoosh);
        }

        public void PlayPunch()
        {
            PlaySFX(_punch);
        }

        public void PlayPlayerHurt()
        {
            PlaySFX(_playerHurt);
        }

        public void PlayBellow(AudioSource source)
        {
            PlayLoop(_bellow, source);
        }

        public void PlayGrindstone(AudioSource source)
        {
            PlayLoop(_grindstone, source);
        }

        public void PlayBatChirp(AudioSource source)
        {
            if (_batChirp == null || source == null)
                return;

            if (source.isPlaying && source.clip == _batChirp)
                return;

            Load(_batChirp);
            source.clip = _batChirp;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.Play();
        }

        public void PlayPowerup(float duration)
        {
            if (_powerup == null || duration <= 0f)
                return;

            if (_powerupSource == null)
            {
                _powerupSource = gameObject.AddComponent<AudioSource>();
                Prepare(_powerupSource);
            }

            _powerupPlay++;
            int play = _powerupPlay;
            Load(_powerup);
            float length = _powerup.length;
            _powerupSource.Stop();
            _powerupSource.clip = _powerup;
            _powerupSource.loop = false;
            _powerupSource.pitch = length > 0.01f ? length / duration : 1f;
            _powerupSource.time = 0f;
            _powerupSource.Play();
            StartCoroutine(StopPowerupPlay(play, duration));
        }

        public void PlayWormMove(AudioSource source)
        {
            PlayLoop(_wormMove, source);
        }

        void PlayLoop(AudioClip clip, AudioSource source)
        {
            if (clip == null || source == null)
                return;

            if (source.isPlaying && source.clip == clip)
                return;

            Load(clip);
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.Play();
        }

        public void PlayMusic(AudioClip musicClip, bool loop = true)
        {
            if (musicClip == null || _musicSource == null)
                return;

            Load(musicClip);
            _musicSource.volume = _musicVolume;
            _musicSource.loop = loop;
            _musicSource.clip = musicClip;
            if (!_musicSource.isPlaying)
                _musicSource.Play();
        }

        public void PlaySFX(AudioClip sfxClip)
        {
            if (sfxClip == null || _sfxSource == null)
                return;

            Load(sfxClip);
            _sfxSource.PlayOneShot(sfxClip);
        }

        static void Prepare(AudioSource source)
        {
            if (source == null)
                return;

            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.loop = false;
        }

        static void Load(AudioClip clip)
        {
            if (clip != null && clip.loadState != AudioDataLoadState.Loaded)
                clip.LoadAudioData();
        }

        IEnumerator StopMiningPlay(int play)
        {
            yield return new WaitForSeconds(1f);
            if (play == _miningPlay && _miningSource != null)
                _miningSource.Stop();
        }

        IEnumerator StopPowerupPlay(int play, float duration)
        {
            yield return new WaitForSeconds(duration);
            if (play != _powerupPlay || _powerupSource == null)
                yield break;

            _powerupSource.Stop();
            _powerupSource.pitch = 1f;
        }

        public void SetMasterVolume(float volume)
        {
            AudioListener.volume = Mathf.Clamp01(volume);
        }

        public static void SetSoundMuted(bool muted)
        {
            PlayerPrefs.SetInt(MutePref, muted ? 1 : 0);
            AudioListener.volume = muted ? 0f : 1f;
        }

        public void ToggleSound()
        {
            SetSoundMuted(!SoundMuted);
        }
    }
}
