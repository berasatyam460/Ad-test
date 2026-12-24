
using System;
using System.Collections;
using TMPro;
using Unity.Services.LevelPlay;
using UnityEngine;

public class AdsManager : MonoBehaviour
{
    public static AdsManager instance;

    [Header("LevelPlay Settings")]
    [SerializeField] private string appKey;
    [SerializeField] private string rewardedAdUnitId;
    [SerializeField] private string interstitialAdUnitId;
    [SerializeField] private string bannerAdUnitId;

    [Header("Debug UI")]
    [SerializeField] private TMP_Text tMP_Text;
    [SerializeField] private TMP_Text tMP_Text1;
    [SerializeField] private TMP_Text tMP_Text2;
    [SerializeField] private TMP_Text bannerStatusText;

    private LevelPlayBannerAd bannerAd;
    private LevelPlayInterstitialAd levelPlayInterstitialAd;
    private LevelPlayRewardedAd levelPlayRewardedAd;

    private bool isInitialized;
    private bool initializationStarted;

    private bool isRewardedLoading;
    private bool isInterstitialLoading;

    private Coroutine rewardedRetryCoroutine;
    private Coroutine interstitialRetryCoroutine;

    private int rewardedRetryCount;
    private int interstitialRetryCount;

    private const int MaxRetryAttempts = 5;
    private const float RetryDelay = 30f;

    public Action onRewadedCompleted;

    // ---------------- AWAKE ----------------

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
    }

    // ---------------- INITIALIZATION ----------------

    private void Start()
    {
        if (initializationStarted)
            return;

        if (string.IsNullOrEmpty(appKey))
        {
            SetText(tMP_Text, "LevelPlay App Key is missing!");
            Debug.LogError("LevelPlay App Key is missing!");
            return;
        }

        initializationStarted = true;

        LevelPlay.OnInitSuccess += OnInitSuccess;
        LevelPlay.OnInitFailed += OnInitFailed;

        SetText(tMP_Text, "Starting LevelPlay initialization...");

        Debug.Log("Starting LevelPlay initialization...");

        LevelPlay.Init(appKey);
    }

    private void OnInitSuccess(LevelPlayConfiguration configuration)
    {
        if (isInitialized)
            return;

        isInitialized = true;

        SetText(tMP_Text, "LevelPlay Initialized Successfully!");

        Debug.Log("LevelPlay Initialized Successfully!");

        CreateRewardedAd();
        CreateInterstitialAd();
        CreateBannerAd();

        LoadRewardedAd();
        LoadInterstitialAd();
        LoadBannerAd();
    }

    private void OnInitFailed(LevelPlayInitError error)
    {
        isInitialized = false;

        string message =
            $"Initialization Failed: {error.ErrorCode} - {error.ErrorMessage}";

        SetText(tMP_Text, message);

        Debug.LogError(message);
    }

    // ==================================================
    // INTERSTITIAL ADS
    // ==================================================

    private void CreateInterstitialAd()
    {
        levelPlayInterstitialAd =
            new LevelPlayInterstitialAd(interstitialAdUnitId);

        levelPlayInterstitialAd.OnAdLoaded += InterstitialAdLoaded;
        levelPlayInterstitialAd.OnAdLoadFailed += InterstitialAdFailed;
        levelPlayInterstitialAd.OnAdClosed += InterstitialAdClose;
    }

    private void LoadInterstitialAd()
    {
        if (!isInitialized || levelPlayInterstitialAd == null)
            return;

        if (levelPlayInterstitialAd.IsAdReady() || isInterstitialLoading)
            return;

        isInterstitialLoading = true;

        Debug.Log("Loading Interstitial Ad...");

        levelPlayInterstitialAd.LoadAd();
    }

    private bool CanShowInterstitialAd()
    {
        return isInitialized &&
               levelPlayInterstitialAd != null &&
               levelPlayInterstitialAd.IsAdReady();
    }

    public void ShowInterstitialAd()
    {
        if (!CanShowInterstitialAd())
        {
            SetText(tMP_Text1, "Interstitial Ad is not ready.");
            Debug.Log("Interstitial Ad is not ready.");
            return;
        }

        levelPlayInterstitialAd.ShowAd();
    }

    private void InterstitialAdLoaded(LevelPlayAdInfo info)
    {
        isInterstitialLoading = false;
        interstitialRetryCount = 0;

        SetText(tMP_Text1, "Interstitial Ad Loaded");

        Debug.Log("Interstitial Ad Loaded");
    }

    private void InterstitialAdFailed(LevelPlayAdError error)
    {
        isInterstitialLoading = false;

        string message =
            $"Interstitial Failed: {error.ErrorCode} - {error.ErrorMessage}";

        SetText(tMP_Text1, message);

        Debug.LogError(message);

        ScheduleInterstitialRetry();
    }

    private void InterstitialAdClose(LevelPlayAdInfo info)
    {
        Debug.Log("Interstitial Ad Closed");

        LoadInterstitialAd();
    }

    private void ScheduleInterstitialRetry()
    {
        if (interstitialRetryCoroutine != null)
            return;

        if (interstitialRetryCount >= MaxRetryAttempts)
        {
            Debug.LogWarning("Interstitial retry limit reached.");
            return;
        }

        interstitialRetryCoroutine =
            StartCoroutine(RetryInterstitialAd());
    }

    private IEnumerator RetryInterstitialAd()
    {
        interstitialRetryCount++;

        yield return new WaitForSecondsRealtime(RetryDelay);

        interstitialRetryCoroutine = null;

        LoadInterstitialAd();
    }

    // ==================================================
    // REWARDED ADS
    // ==================================================

    private void CreateRewardedAd()
    {
        levelPlayRewardedAd =
            new LevelPlayRewardedAd(rewardedAdUnitId);

        levelPlayRewardedAd.OnAdLoaded += RewardedLoaded;
        levelPlayRewardedAd.OnAdLoadFailed += RewardedLoadFailed;
        levelPlayRewardedAd.OnAdRewarded += RewardedCompleted;
        levelPlayRewardedAd.OnAdClosed += RewardedClosed;
    }

    private void LoadRewardedAd()
    {
        if (!isInitialized || levelPlayRewardedAd == null)
            return;

        if (levelPlayRewardedAd.IsAdReady() || isRewardedLoading)
            return;

        isRewardedLoading = true;

        Debug.Log("Loading Rewarded Ad...");

        levelPlayRewardedAd.LoadAd();
    }

    private bool IsRewardedReady()
    {
        return isInitialized &&
               levelPlayRewardedAd != null &&
               levelPlayRewardedAd.IsAdReady();
    }

    public void ShowRewardedAds()
    {
        ShowRewarded(GrantReward);
    }

    public void GrantReward()
    {
        Debug.Log("Reward Granted!");
    }

    public void ShowRewarded(Action rewardCallback)
    {
        if (!IsRewardedReady())
        {
            SetText(tMP_Text2, "Rewarded Ad is not ready.");

            Debug.LogWarning("Rewarded Ad is not ready.");

            return;
        }

        onRewadedCompleted = rewardCallback;

        Debug.Log("Showing Rewarded Ad...");

        levelPlayRewardedAd.ShowAd();
    }

    private void RewardedLoaded(LevelPlayAdInfo info)
    {
        isRewardedLoading = false;
        rewardedRetryCount = 0;

        SetText(tMP_Text2, "Rewarded Ad Loaded");

        Debug.Log("Rewarded Ad Loaded");
    }

    private void RewardedLoadFailed(LevelPlayAdError error)
    {
        isRewardedLoading = false;

        string message =
            $"Rewarded Failed: {error.ErrorCode} - {error.ErrorMessage}";

        SetText(tMP_Text2, message);

        Debug.LogError(message);

        ScheduleRewardedRetry();
    }

    private void RewardedCompleted(
        LevelPlayAdInfo info,
        LevelPlayReward reward)
    {
        Debug.Log(
            $"Reward Earned: {reward.Name}, Amount: {reward.Amount}"
        );

        onRewadedCompleted?.Invoke();

        onRewadedCompleted = null;
    }

    private void RewardedClosed(LevelPlayAdInfo info)
    {
        Debug.Log("Rewarded Ad Closed");

        onRewadedCompleted = null;

        LoadRewardedAd();
    }

    private void ScheduleRewardedRetry()
    {
        if (rewardedRetryCoroutine != null)
            return;

        if (rewardedRetryCount >= MaxRetryAttempts)
        {
            Debug.LogWarning("Rewarded retry limit reached.");
            return;
        }

        rewardedRetryCoroutine =
            StartCoroutine(RetryRewardedAd());
    }

    private IEnumerator RetryRewardedAd()
    {
        rewardedRetryCount++;

        yield return new WaitForSecondsRealtime(RetryDelay);

        rewardedRetryCoroutine = null;

        LoadRewardedAd();
    }

    // ==================================================
    // BANNER ADS
    // ==================================================

    private void CreateBannerAd()
    {
        if (string.IsNullOrEmpty(bannerAdUnitId))
        {
            SetText(bannerStatusText, "Banner Ad Unit ID is missing!");
            Debug.LogError("Banner Ad Unit ID is missing!");
            return;
        }

        // Default size: 320 x 50
        // Default position: Bottom Center
        // Automatically displays when loaded.

        bannerAd = new LevelPlayBannerAd(bannerAdUnitId);

        // Subscribe banner events

        bannerAd.OnAdLoaded += BannerAdLoaded;
        bannerAd.OnAdLoadFailed += BannerAdLoadFailed;
        bannerAd.OnAdDisplayed += BannerAdDisplayed;
        bannerAd.OnAdDisplayFailed += BannerAdDisplayFailed;
        bannerAd.OnAdClicked += BannerAdClicked;

        Debug.Log("Banner Ad Created");
    }

    private void LoadBannerAd()
    {
        if (!isInitialized || bannerAd == null)
            return;

        SetText(bannerStatusText, "Loading Banner Ad...");

        Debug.Log("Loading Banner Ad...");

        bannerAd.LoadAd();
    }

    private void BannerAdLoaded(LevelPlayAdInfo info)
    {
        SetText(bannerStatusText, "Banner Ad Loaded");

        Debug.Log("Banner Ad Loaded");
    }

    private void BannerAdLoadFailed(LevelPlayAdError error)
    {
        string message =
            $"Banner Load Failed: {error.ErrorCode} - {error.ErrorMessage}";

        SetText(bannerStatusText, message);

        Debug.LogError(message);
    }

    private void BannerAdDisplayed(LevelPlayAdInfo info)
    {
        SetText(bannerStatusText, "Banner Ad Displayed");

        Debug.Log("Banner Ad Displayed");
    }

    private void BannerAdDisplayFailed(
        LevelPlayAdInfo info,
        LevelPlayAdError error)
    {
        string message =
            $"Banner Display Failed: {error.ErrorCode} - {error.ErrorMessage}";

        SetText(bannerStatusText, message);

        Debug.LogError(message);
    }

    private void BannerAdClicked(LevelPlayAdInfo info)
    {
        Debug.Log("Banner Ad Clicked");
    }

    // Show banner
    public void ShowBannerAd()
    {
        if (bannerAd == null)
            return;

        bannerAd.ShowAd();

        Debug.Log("Showing Banner Ad");
    }

    // Hide banner
    public void HideBannerAd()
    {
        if (bannerAd == null)
            return;

        bannerAd.HideAd();

        Debug.Log("Hiding Banner Ad");
    }

    // Pause banner auto refresh
    public void PauseBannerRefresh()
    {
        if (bannerAd == null)
            return;

        bannerAd.PauseAutoRefresh();
    }

    // Resume banner auto refresh
    public void ResumeBannerRefresh()
    {
        if (bannerAd == null)
            return;

        bannerAd.ResumeAutoRefresh();
    }

    // Permanently destroy banner
    public void DestroyBannerAd()
    {
        if (bannerAd == null)
            return;

        bannerAd.OnAdLoaded -= BannerAdLoaded;
        bannerAd.OnAdLoadFailed -= BannerAdLoadFailed;
        bannerAd.OnAdDisplayed -= BannerAdDisplayed;
        bannerAd.OnAdDisplayFailed -= BannerAdDisplayFailed;
        bannerAd.OnAdClicked -= BannerAdClicked;

        bannerAd.DestroyAd();

        bannerAd = null;

        Debug.Log("Banner Ad Destroyed");
    }

    // ==================================================
    // HELPERS
    // ==================================================

    private void SetText(TMP_Text target, string message)
    {
        if (target != null)
            target.text = message;
    }

    // ==================================================
    // CLEANUP
    // ==================================================

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;

        LevelPlay.OnInitSuccess -= OnInitSuccess;
        LevelPlay.OnInitFailed -= OnInitFailed;

        if (rewardedRetryCoroutine != null)
            StopCoroutine(rewardedRetryCoroutine);

        if (interstitialRetryCoroutine != null)
            StopCoroutine(interstitialRetryCoroutine);

        if (levelPlayInterstitialAd != null)
        {
            levelPlayInterstitialAd.OnAdLoaded -= InterstitialAdLoaded;
            levelPlayInterstitialAd.OnAdLoadFailed -= InterstitialAdFailed;
            levelPlayInterstitialAd.OnAdClosed -= InterstitialAdClose;
        }

        if (levelPlayRewardedAd != null)
        {
            levelPlayRewardedAd.OnAdLoaded -= RewardedLoaded;
            levelPlayRewardedAd.OnAdLoadFailed -= RewardedLoadFailed;
            levelPlayRewardedAd.OnAdRewarded -= RewardedCompleted;
            levelPlayRewardedAd.OnAdClosed -= RewardedClosed;
        }

        if (bannerAd != null)
        {
            bannerAd.OnAdLoaded -= BannerAdLoaded;
            bannerAd.OnAdLoadFailed -= BannerAdLoadFailed;
            bannerAd.OnAdDisplayed -= BannerAdDisplayed;
            bannerAd.OnAdDisplayFailed -= BannerAdDisplayFailed;
            bannerAd.OnAdClicked -= BannerAdClicked;

            bannerAd.DestroyAd();
            bannerAd = null;
        }
    }
}
