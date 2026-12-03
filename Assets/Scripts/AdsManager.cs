using System;
using System.Runtime.InteropServices;
using Project.Managers;
using Project.Settings;
using Unity.Services.LevelPlay;
using UnityEngine;

public class AdsManager : MonoBehaviour
{
    public const int RewardPoints = 500;

    [Header("LevelPlay")]
    [SerializeField] private string _androidAppKey = "2a0ca678d";
    [SerializeField] private string _iosAppKey = "2a0cada9d";
    [SerializeField] private string _androidRewardedAdUnitId = "86xbf4zw8td6ha7v";
    [SerializeField] private string _iosRewardedAdUnitId = "48i3ef11j65zbqaf";
    [SerializeField] private string _androidInterstitialAdUnitId = "a5k9x4ze0oil54tz";
    [SerializeField] private string _iosInterstitialAdUnitId = "95rfgbvgs25d1gud";

    string AppKey => Choose(_androidAppKey, _iosAppKey);

    string RewardedAdUnitId => Choose(_androidRewardedAdUnitId, _iosRewardedAdUnitId);

    string InterstitialAdUnitId => Choose(_androidInterstitialAdUnitId, _iosInterstitialAdUnitId);

    static string Choose(string android, string ios)
    {
#if UNITY_IOS
        return string.IsNullOrEmpty(ios) ? android : ios;
#else
        return string.IsNullOrEmpty(android) ? ios : android;
#endif
    }

    LevelPlayRewardedAd _rewardedAd;
    LevelPlayInterstitialAd _interstitialAd;
    Action _afterInterstitial;
    bool _listening;
    bool _trackingRequested;

    static bool SdkReady;
    static bool InitRequested;

    public static event System.Action PointsRewarded;

    void Start()
    {
        if (string.IsNullOrEmpty(AppKey))
        {
            Debug.LogWarning("AdsManager has no LevelPlay app key.");
            return;
        }

        if (!AdsConsent.HasChoice)
        {
            PrivacyPolicy.ShowConsent(granted =>
            {
                AdsConsent.Set(granted);
                BeginInit();
            });
            return;
        }

        BeginInit();
    }

    void BeginInit()
    {
        LevelPlayPrivacySettings.SetGDPRConsent(AdsConsent.Granted);
        LevelPlayPrivacySettings.SetCCPA(!AdsConsent.Granted);

        if (SdkReady)
        {
            CreateAndLoad();
            return;
        }

#if UNITY_IOS && !UNITY_EDITOR
        if (AdsConsent.Granted && !_trackingRequested)
        {
            _trackingRequested = true;
            MineAttackRequestTrackingAuthorization();
            return;
        }
#endif

        InitSdk();
    }

    public void OnTrackingAuthorization(string status)
    {
        InitSdk();
    }

    void InitSdk()
    {
        if (SdkReady)
        {
            CreateAndLoad();
            return;
        }

        if (InitRequested)
            return;

        InitRequested = true;
        _listening = true;
        LevelPlay.OnInitSuccess += OnInitialized;
        LevelPlay.OnInitFailed += OnInitFailed;
        LevelPlay.Init(AppKey);
    }

    void OnInitialized(LevelPlayConfiguration configuration)
    {
        SdkReady = true;
        CreateAndLoad();
    }

    void CreateAndLoad()
    {
        if (_rewardedAd != null || _interstitialAd != null)
            return;

        if (!string.IsNullOrEmpty(RewardedAdUnitId))
        {
            _rewardedAd = new LevelPlayRewardedAd(RewardedAdUnitId);
            _rewardedAd.OnAdLoadFailed += OnRewardedAdLoadFailed;
            _rewardedAd.OnAdRewarded += OnRewardedAdRewarded;
            _rewardedAd.OnAdClosed += OnRewardedAdClosed;
            _rewardedAd.LoadAd();
        }

        if (!string.IsNullOrEmpty(InterstitialAdUnitId))
        {
            _interstitialAd = new LevelPlayInterstitialAd(InterstitialAdUnitId);
            _interstitialAd.OnAdLoadFailed += OnInterstitialLoadFailed;
            _interstitialAd.OnAdDisplayFailed += OnInterstitialDisplayFailed;
            _interstitialAd.OnAdClosed += OnInterstitialClosed;
            _interstitialAd.LoadAd();
        }
    }

    void OnInitFailed(LevelPlayInitError error)
    {
        InitRequested = false;
        Debug.LogError("LevelPlay failed to initialize: " + error);
    }

    public bool ShowRewardedAd()
    {
        if (_rewardedAd != null && _rewardedAd.IsAdReady())
        {
            _rewardedAd.ShowAd();
            return true;
        }

        return false;
    }

    void OnRewardedAdLoadFailed(LevelPlayAdError error)
    {
        Debug.LogError("Rewarded ad failed to load: " + error);
    }

    void OnRewardedAdRewarded(LevelPlayAdInfo adInfo, LevelPlayReward reward)
    {
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("Rewarded ad finished, but GameManager is missing.");
            return;
        }

        Vector3 at = Vector3.zero;
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null)
            at = player.transform.position;

        GameManager.Instance.AddScore(RewardPoints, at, "");
        PointsRewarded?.Invoke();
    }

    void OnRewardedAdClosed(LevelPlayAdInfo adInfo)
    {
        _rewardedAd.LoadAd();
    }

    public bool ShowInterstitialThen(Action onFinished)
    {
        if (onFinished == null || _afterInterstitial != null)
            return false;

        if (_interstitialAd == null || !_interstitialAd.IsAdReady())
            return false;

        _afterInterstitial = onFinished;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        _interstitialAd.ShowAd();
        return true;
    }

    void OnInterstitialLoadFailed(LevelPlayAdError error)
    {
        Debug.LogError("Interstitial failed to load: " + error);
    }

    void OnInterstitialDisplayFailed(LevelPlayAdInfo adInfo, LevelPlayAdError error)
    {
        Debug.LogError("Interstitial failed to display: " + error);
        if (_interstitialAd != null)
            _interstitialAd.LoadAd();
        FinishInterstitial();
    }

    void OnInterstitialClosed(LevelPlayAdInfo adInfo)
    {
        if (_interstitialAd != null)
            _interstitialAd.LoadAd();
        FinishInterstitial();
    }

    void FinishInterstitial()
    {
        Action done = _afterInterstitial;
        _afterInterstitial = null;
        if (done == null)
            return;

        AudioListener.pause = false;
        done.Invoke();
    }

    void OnDestroy()
    {
        if (_listening)
        {
            LevelPlay.OnInitSuccess -= OnInitialized;
            LevelPlay.OnInitFailed -= OnInitFailed;
            _listening = false;
            if (!SdkReady)
                InitRequested = false;
        }

        if (_rewardedAd != null)
        {
            _rewardedAd.OnAdLoadFailed -= OnRewardedAdLoadFailed;
            _rewardedAd.OnAdRewarded -= OnRewardedAdRewarded;
            _rewardedAd.OnAdClosed -= OnRewardedAdClosed;
            _rewardedAd.Dispose();
        }

        if (_interstitialAd != null)
        {
            _interstitialAd.OnAdLoadFailed -= OnInterstitialLoadFailed;
            _interstitialAd.OnAdDisplayFailed -= OnInterstitialDisplayFailed;
            _interstitialAd.OnAdClosed -= OnInterstitialClosed;
            _interstitialAd.Dispose();
        }
    }

#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")]
    static extern void MineAttackRequestTrackingAuthorization();
#endif
}
